using System;
using System.IO;
using StarGate.Proposals.G063;

namespace StarGate.World
{
    public sealed partial class ValeGrid
    {
        // One optional dry ruin. Knowledge persists through rebuilding and undo.
        static readonly RuinConfig Seal=new RuinConfig("vale.arch","jade.etching",32,0,11,2);
        RuinState ruin=SecretClueMachine.CreateInitial(0,13);
        public int Discovery {get{return (int)ruin.Status;}}
        public bool VeinPresent {get{return Block(10,10,16)==4;}}
        void InspectSeal(int previousStage)
        {
            if(Pack==null||previousStage==2)return;
            int depth=Block(12,13,14)!=0?0:Block(12,12,14)!=0?1:2;
            var result=SecretClueMachine.Evaluate(Seal,ruin,new RuinInput{
                LocalX=12,LocalZ=14,BaseWaterY=0,BaseTerrainY=13,TerrainDeltaY=-depth
            });
            if(result.Error!=RuinError.None)throw new InvalidOperationException("Invalid seal configuration");
            ruin=result.State;
        }
        void RestoreDiscovery(int stage)
        {
            if(stage<0||stage>2)throw new InvalidDataException();
            if(stage>0)
            {
                ruin.HasClue=true;
                ruin.RetainedClueKey=Seal.ClueKey;
                ruin.Status=(RuinStatus)stage;
            }
            InspectSeal(stage);
        }
    }
}
