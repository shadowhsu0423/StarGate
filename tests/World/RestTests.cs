using System;
using System.IO;
using StarGate.World;
using StarGate.Proposals.G025;
using StarGate.Proposals.G048;

class RestTests
{
    static void Expect(bool value,string name){if(!value)throw new Exception(name);}
    static void Main()
    {
        var w=new ValeGrid(true);
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".dat");
        try
        {
            w.Save(file);
            Expect(!ValeGrid.Load(file).Camp.Bound,"legacy");
            Expect(!w.Camp.Pitch(-32,12,12,true),"boundary");
            Expect(w.Camp.Pitch(16,12,12,false),"bed");
            Expect(!w.Edit(128,96,96,8,2),"occupied");
            Expect(w.Edit(136,112,96,8,2),"low ceiling");
            var safe=w.Camp.Resolve();
            Expect(safe.Found&&safe.UsedBed&&safe.Position.X==15,"3 cells required");
            w.Save(file);
            var saved=ValeGrid.Load(file);
            Expect(saved.Camp.Bound&&saved.Camp.Resolve().UsedBed&&saved.Pack.Count(2)==4,"round trip");
            Expect(!ValeGrid.Load(file+".previous").Camp.Bound,"legacy backup");
            Expect(saved.Edit(128,88,96,8,0)&&!saved.Camp.Bound&&!saved.Camp.Resolve().UsedBed,"support removed");
            Expect(!saved.Camp.Pitch(16,12,12,false),"gap");
            Expect(saved.Camp.Pitch(18,12,9,true),"relocate");
            saved.Camp.Fold();Expect(!saved.Camp.Resolve().UsedBed,"fold");
        }
        finally{File.Delete(file);File.Delete(file+".previous");}
        var config=new JumpConfig(.105f,.125f,.18f);
        JumpStepResult step;
        JumpWindow.TryStep(JumpWindow.CreateInitialState(),config,new JumpInput(true,false,.02f),out step);
        JumpWindow.TryStep(step.NextState,config,new JumpInput(false,true,.06f),out step);
        Expect(step.JumpTriggered,"late jump");
        JumpWindow.TryStep(step.NextState,config,new JumpInput(false,true,.02f),out step);
        Expect(!step.JumpTriggered,"no double jump");
        var cfg=new StaminaConfig(100,15,22,30,.55f);
        StaminaState state;StaminaRun.TryCreateInitial(cfg,out state);
        for(int i=0;i<420;i++)state=StaminaRun.Step(state,cfg,true,true,1f/60).State;
        Expect(state.IsExhausted&&!state.IsSprinting,"exhaust");
        state=StaminaRun.Step(state,cfg,false,false,3).State;
        Expect(!state.IsExhausted&&state.Current>=30,"recover");
        Console.WriteLine("PASS 3-cell spawn, broken bed, file migration, running, jump");
    }
}
