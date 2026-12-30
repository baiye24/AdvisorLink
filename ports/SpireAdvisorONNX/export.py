import torch,sys,os,json,numpy as np,hashlib, warnings
from pathlib import Path
from infer import load_model
import spire.model as sm
from spire.tokenize import Ent,Sample,history_width,_native_params
import onnxruntime as ort
torch.set_num_threads(1)
d=Path(__file__).resolve().parent
models=d/'weights'
files=sorted(models.glob('*-ema.pt'))
assert len(files)==7
m=load_model(files[int(sys.argv[1])],device=torch.device('cpu'),vocab_dir=d/'vocab')
def make(t,k,v,a):
 n=t+k+v+a
 ty=np.array([int(Ent.GLOBAL),int(Ent.DECISION)]+[int(Ent.CARD)]*(t-2)+[int(Ent.POWER)]*k+[int(Ent.VAR)]*v+[int(Ent.ACTION)]*a,np.int8)
 return m.tok.collate([Sample(ty,np.zeros((n,m.tok.width),np.int16),np.full((n,3),-1,np.int16),np.zeros((0,3),np.int16),np.array([0,1,2,0,0,0],np.int16),(t,k,v,a),np.zeros(history_width(m.tok.width),np.int16))])
b=make(22,4,4,7)
print([(k,list(v.shape)) for k,v in b.items()],flush=True)
name=m.effective_character+('_DREAD' if m.is_dread else '')
from spire.proto import parse_frame
def check(frame):
 sample=m.tok.encode(parse_frame(frame))
 batch=m.tok.collate([sample])
 with torch.no_grad():o=m.net(batch)
 return batch,o['logits'],o['pwin_logit']
path=d/'frames'/name
fixtures=[(f.name,*check(f.read_bytes())) for f in path.glob('*.bin')]
b=make(22,4,4,7)
class Wrapper(torch.nn.Module):
 def __init__(self):
  super().__init__()
  self.net=m.net
 def forward(self,*xs):
  q=self.net(dict(zip(b,xs)))
  return q['logits'],q['pwin_logit']
sm.embedding_bag_sum=lambda ids,table,atomic:(table[ids]*(ids!=0).unsqueeze(-1)).sum(1)
scatter=torch.Tensor.scatter_
def scatter_value(x,dim,index,src,*args,**kwargs):
 if isinstance(src,bool):src=torch.full_like(index,int(src),dtype=x.dtype)
 return scatter(x,dim,index,src,*args,**kwargs)
torch.Tensor.scatter_=scatter_value
for op in ['__and__','__or__','__rand__','__ror__']:
 base=getattr(torch.Tensor,op)
 def logic(x,y,fn=base):
  return fn(x,torch.tensor(y,device=x.device) if isinstance(y,bool) else y)
 setattr(torch.Tensor,op,logic)
def unfold(x,dimension,size,step):
 assert step==1
 return torch.stack([x.narrow(dimension,i,x.shape[dimension]-size+1) for i in range(size)],-1)
torch.Tensor.unfold=unfold
def bor(g,x,y):
 if x.type().scalarType()=='Bool':return g.op("Or",x,y)
 return g.op("BitwiseOr",x,g.op("CastLike",y,x))
for op in ['__or__','__or_','bitwise_or']:torch.onnx.register_custom_op_symbolic('aten::'+op,bor,18)
header=''.join('static const int64_t '+key+'[]={'+','.join(map(str,arr))+'};\n' for key,arr in zip(['params','prog','progn','poly'],_native_params(m.tok)))
hdr=d/'layout.h'
if hdr.exists():assert hdr.read_text()==header
else:hdr.write_text(header)
from torch.onnx import symbolic_helper as helper
def add_index(g,x,dim,idx,src,alpha=None):
 dim=helper._get_const(dim,'i','dim')
 assert dim==0,dim
 if alpha is not None:assert helper._get_const(alpha,'f','alpha')==1
 ix=g.op('Unsqueeze',idx,g.op('Constant',value_t=torch.tensor([1])))
 return g.op('ScatterND',x,ix,src,reduction_s='add')
torch.onnx.register_custom_op_symbolic('aten::index_add',add_index,18)
def invert(g,x):return g.op("Not" if x.type().scalarType()=="Bool" else "BitwiseNot",x)
for op in ['bitwise_not','__not_']:torch.onnx.register_custom_op_symbolic('aten::'+op,invert,18)
w=Wrapper().eval()
dest=d/'models'
dest.mkdir(exist_ok=True)
name=m.effective_character+('_DREAD' if m.is_dread else '')
path=dest/(name+'.onnx')
axes={k:{0:'M'} for k in ('types','raw','dest','rel')}
axes.update(tok_mask={1:'T'},act_mask={1:'A'},kid_mask={0:'K'},var_mask={0:'V'},edges={0:'E'},logits={1:'A'})
with torch.no_grad():
 if not path.exists() or path.stat().st_size<1000:
  torch.onnx.export(w,tuple(b.values()),str(path),opset_version=18,dynamo=False,input_names=list(b),output_names=['logits','win'],dynamic_axes=axes)
  import normalize; normalize.fix(path)
 op=ort.SessionOptions();op.intra_op_num_threads=1
 s=ort.InferenceSession(str(path),op)
 for file,batch,xx,yy in fixtures:
  out=s.run(None,{x.name:batch[x.name].numpy().astype(np.int32) if x.type=='tensor(int32)' else batch[x.name].numpy() for x in s.get_inputs()})
  print(file,xx.argmax().item(),out[0].argmax(),float(abs(yy.item()-out[1].item())),flush=True)
  for x,y in zip(out,(xx,yy)):np.testing.assert_allclose(x,y.numpy(),rtol=.0005,atol=.0005)
 print('OK',name,path.stat().st_size)
