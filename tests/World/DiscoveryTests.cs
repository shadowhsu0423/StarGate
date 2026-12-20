using System;
using System.IO;
using StarGate.World;
using StarGate.Proposals.G022;

class DiscoveryTests
{
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    static void Main()
    {
        var g=new ValeGrid(true);
        Check(g.Discovery==0&&g.VeinPresent,"initial");
        Check(g.Edit(96,104,112,8,0)&&g.Discovery==1,"inspect");
        g.Undo();
        Check(g.Discovery==1&&g.Pack.Count(4)==0,"retain but no free jade");
        Check(g.Edit(96,104,112,8,0)&&g.Edit(96,96,112,8,0)&&g.Discovery==2,"uncover");
        g.Undo();g.Undo();
        Check(g.Discovery==2&&g.Pack.Count(4)==0&&g.Pack.Count(2)==5,"knowledge only");
        string path=Path.GetTempFileName();
        try
        {
            g.Save(path);
            g=ValeGrid.Load(path);
            Check(g.Discovery==2&&g.Count==0,"reburied save");
            Check(g.Edit(96,104,112,8,0)&&g.Discovery==2&&g.Pack.Count(4)==1,"no duplicate");
            var payload=SaveEnvelope.Unwrap(File.ReadAllBytes(path));
            payload[45]=3;
            File.WriteAllBytes(path,SaveEnvelope.Wrap(payload));
            bool rejected=false;
            try{ValeGrid.Load(path);}catch(InvalidDataException){rejected=true;}
            Check(rejected,"invalid stage");
            var old=new byte[payload.Length-1];
            Array.Copy(payload,old,45);Array.Copy(payload,46,old,45,payload.Length-46);
            old[0]=3;
            File.WriteAllBytes(path,SaveEnvelope.Wrap(old));
            Check(ValeGrid.Load(path).Discovery==0,"C010 save");
        }
        finally{File.Delete(path);File.Delete(path+".previous");}
        // G082-S01: raw ray distance minus radius and wall margin.
        var config=new CameraRigConfig{MaxDistance=28,CollisionPadding=.4f,RecoverDelay=.2f,RecoverSpeed=4};
        CameraRigState state,next;
        string error;
        Check(CameraRig.TryCreateState(5,config,out state,out error),"init");
        var input=new CameraRigInput{Mode=CameraViewMode.ThirdPerson,DesiredDistance=5,HasOcclusion=true,HitDistance=2.4f,DeltaTime=.05f};
        Check(CameraRig.TryStep(state,input,config,out next,out error)&&Math.Abs(next.CurrentDistance-2)<.001f,"pull");
        state=next;input.HitDistance=float.NaN;
        Check(!CameraRig.TryStep(state,input,config,out next,out error)&&next.CurrentDistance==state.CurrentDistance,"invalid hit");
        // G082-S02 and S03: hold for 200 ms, recover monotonically and interrupt.
        input.HasOcclusion=false;input.HitDistance=0;
        var intervals=new[]{.1f,.1f,.25f,.25f,.5f};
        var expected=new[]{2f,2f,3f,4f,5f};
        for(int i=0;i<intervals.Length;i++)
        {
            input.DeltaTime=intervals[i];
            Check(CameraRig.TryStep(state,input,config,out next,out error)&&Math.Abs(next.CurrentDistance-expected[i])<.001f,"recovery");
            state=next;
        }
        state.CurrentDistance=2;state.RecoverTimer=.2f;
        input.DeltaTime=.25f;
        Check(CameraRig.TryStep(state,input,config,out next,out error)&&next.CurrentDistance==3,"resume");
        state=next;input.HasOcclusion=true;input.HitDistance=1.8f;input.DeltaTime=.05f;
        Check(CameraRig.TryStep(state,input,config,out next,out error)&&Math.Abs(next.CurrentDistance-1.4f)<.001f,"interrupt");
        state=next;input.HasOcclusion=false;input.DeltaTime=.1f;
        Check(CameraRig.TryStep(state,input,config,out next,out error)&&next.CurrentDistance==state.CurrentDistance,"reset delay");
        Console.WriteLine("DISCOVERY_TEST_PASS");
    }
}
