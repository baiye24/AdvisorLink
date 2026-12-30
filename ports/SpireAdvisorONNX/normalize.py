import onnx,numpy as np
def fix(path):
 m=onnx.load(path)
 for v in list(m.graph.input)+list(m.graph.value_info)+list(m.graph.output):
  t=v.type.tensor_type
  if t.elem_type==5:t.elem_type=6
 def promote(t):
  if t.data_type==5:t.CopyFrom(onnx.numpy_helper.from_array(onnx.numpy_helper.to_array(t).astype(np.int32),t.name))
 for t in m.graph.initializer:promote(t)
 for n in m.graph.node:
  for a in n.attribute:
   if a.name=='to' and a.i==5:a.i=6
   if a.HasField('t'):promote(a.t)
 constants={n.output[0]:n.attribute[0].t for n in m.graph.node if n.op_type=='Constant'}
 for n in m.graph.node:
  if n.op_type=='Reshape' and n.input[1] in constants:
   t=constants[n.input[1]]
   if onnx.numpy_helper.to_array(t).tolist() in ([28,1],[96,1]) and n.name=='/net/Reshape_22':
    t.CopyFrom(onnx.numpy_helper.from_array(np.array([-1,1],np.int64)))
 for t in constants.values():
  if list(t.dims)==[2] and onnx.numpy_helper.to_array(t).tolist() in ([28,6],[96,6]):
   t.CopyFrom(onnx.numpy_helper.from_array(np.array([-1,6],np.int64)))
 typed=onnx.shape_inference.infer_shapes(m)
 types={v.name:v.type.tensor_type.elem_type for v in typed.graph.value_info}
 nodes=[]
 for n in m.graph.node:
  if n.op_type=='Where' and types.get(n.output[0])==9:
   for j in (1,2):
    out=n.name+'_v'+str(j)
    nodes.append(onnx.helper.make_node('Cast',[n.input[j]],[out],to=6))
    n.input[j]=out
   orig=n.output[0];n.output[0]=orig+'_i'
   nodes.extend([n,onnx.helper.make_node('Cast',[n.output[0]],[orig],to=9)])
  else:nodes.append(n)
 del m.graph.node[:];m.graph.node.extend(nodes)
 onnx.save(m,path)
