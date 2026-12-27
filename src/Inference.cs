using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Linq;
using HarmonyLib;
using SpireAdvisor.Advisor;

namespace AdvisorLink;

public static partial class Bridge
{
    static void InstallInference()
    {
        Hook(typeof(PreferenceReader),"Read",trans:nameof(DeckOwner));
        var lib=typeof(FrameSource).Assembly;
        var obs=lib.GetType("SpireAdvisor.Local.Observation",true);
        var tok=lib.GetType("SpireAdvisor.Local.Tokenizer",true);
        h.Patch(AccessTools.PropertyGetter(obs,"CharacterId"),prefix:new HarmonyMethod(Own(nameof(ActiveCharacter))));
        h.Patch(AccessTools.Constructor(obs,new[]{typeof(byte[])}),
            transpiler:new HarmonyMethod(Own(nameof(ValidateObservation))));
        h.Patch(AccessTools.Constructor(tok,new[]{obs,typeof(IReadOnlyList<int>)}),
            postfix:new HarmonyMethod(Own(nameof(EncodeRoster))));
        observationWords=AccessTools.Field(obs,"words")??throw new MissingFieldException("words");
    }

    // For duplicate-card preferences the upstream reader compares Card.Seat with zero.
    // Substitute a relative seat so the original branch compares to the active seat.
    static IEnumerable<CodeInstruction> DeckOwner(IEnumerable<CodeInstruction> instructions)
    {
        var code=instructions.ToList();
        int hits=0;
        for(int i=3;i<code.Count;i++)
        {
            if(code[i].operand is not MethodInfo m || m.Name!="Get" || m.DeclaringType.Name!="Observation" ||
               !code[i-3].LoadsConstant(1) || !code[i-1].LoadsConstant(1)) continue;
            hits++;
            code.InsertRange(i+1,new[]{new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Call,Own(nameof(FrameSeat))),new CodeInstruction(OpCodes.Sub)});
            i+=3;
        }
        if(hits!=1)throw new InvalidProgramException("Card preference seat count="+hits);
        return code;
    }
    static int FrameSeat(byte[] frame)=>BitConverter.ToInt32(frame,(GlobalBase+5)*4);

    // SpireAdvisorONNX 0.4.2 verifies all OBS table lengths and offsets first.
    // Preserve every such check. Only change the solo-only seat predicate.
    static IEnumerable<CodeInstruction> ValidateObservation(IEnumerable<CodeInstruction> instructions,MethodBase original)
    {
        var list=instructions.ToList();
        int error=list.FindIndex(c=>c.opcode==OpCodes.Ldstr && (string)c.operand=="Unsupported character or player count");
        int start=list.FindIndex(c=>c.operand is MethodInfo m && m.Name=="Global")-2;
        int end=list.FindIndex(c=>c.operand is MethodInfo m && m.Name=="get_CharacterId")-1;
        if(start<0 || end<=start || error<=end || list[start].opcode!=OpCodes.Ldarg_0 ||
            !list[start+1].LoadsConstant(2) || list[end].opcode!=OpCodes.Ldarg_0 ||
            list[start+4].opcode!=OpCodes.Bne_Un_S || list[start+4].operand is not Label || list.Skip(start+1).Take(end-start-1).Any(i=>i.labels.Count!=0 || i.blocks.Count!=0))
            throw new InvalidProgramException("Unexpected observation layout");
        var words=AccessTools.Field(original.DeclaringType,"words");
        var branchError=(Label)list[start+4].operand;
        list.RemoveRange(start+1,end-start-1);
        list.InsertRange(start+1,new[]{
            new CodeInstruction(OpCodes.Ldfld,words),
            new CodeInstruction(OpCodes.Call,Own(nameof(ValidOwner))),
            new CodeInstruction(OpCodes.Brfalse,branchError)
        });
        return list;
    }

    // OBS1 / Calc6r4. Globals begin at word 16. Table descriptors begin at 80.
    // The worker runs off the game thread; only read its own immutable snapshot.
    const int GlobalBase=16, FirstTable=80, Seats=160, SeatWidth=32, ActionTable=FirstTable+15*5;
    static FieldInfo observationWords;
    static int SeatId(int[] words,int seat)=>words[Seats+seat*SeatWidth+1];
    static bool ValidOwner(int[] words)
    {
        int count=words[GlobalBase+2], acting=words[GlobalBase+5];
        if(count<1 || count>4 || words[FirstTable+1]!=count || (uint)acting>=(uint)count)return false;
        if(count==1)return true;
        if(words[GlobalBase+3]!=1 || words[GlobalBase+4]!=acting)return false;
        for(int i=0;i<count;i++)if(words[Seats+i*SeatWidth]!=i)return false;
        int offset=words[ActionTable+3]/4, width=words[ActionTable+2];
        for(int row=0;row<words[ActionTable+1];row++)
            if(words[offset+row*width+1]!=acting)return false;
        return true;
    }
    static bool ActiveCharacter(int[] ___words,ref int __result)
    {
        __result=SeatId(___words,___words[GlobalBase+5]);
        return false;
    }
    static void EncodeRoster(object __0,long[] ___cond)
    {
        int[] words=(int[])observationWords.GetValue(__0);
        int count=words[GlobalBase+2];
        if(count==1)return;
        ___cond[1]=count;
        for(int i=0;i<count;i++)___cond[2+i]=SeatId(words,i);
    }
}
