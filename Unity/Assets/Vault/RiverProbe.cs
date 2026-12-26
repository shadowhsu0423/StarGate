using UnityEngine;
using System.Collections;
using System.IO;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        bool WallCycles(bool threshold)
        {
            ResetRun();
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.layer=9;wall.GetComponent<MeshRenderer>().enabled=false;
            wall.transform.localScale=new Vector3(15,10,.25f);
            wall.transform.position=new Vector3(70,1,0);
            Physics.SyncTransforms();
            yaw=pitch=0;radius=zoom=5.35f;
            int changes=0,baseline=0;
            bool single=false;
            bool ok=true;
            for(int cycle=0;cycle<10;cycle++)
            {
                int before=changes;
                for(int j=0;j<160;j++)
                {
                    float d=j<50?Mathf.Lerp(5,2.4f,j/49f):
                        j<110?threshold?2.64f+Mathf.Sin(j*.24f)*.112f:2.53f+Mathf.Sin(j*.36f)*.105f:Mathf.Lerp(2.45f,5,(j-110)/49f);
                    pos=new Vector3(70+Mathf.Sin(j*.08f),0,d);
                    bool old=closeCamera;
                    CameraTick(1f/60);
                    if(old!=closeCamera)changes++;
                    if(single!=(radius<2.18f))baseline++;
                    single=radius<2.18f;
                    ok &= eye.transform.position.z>.12f && closeCamera==((eye.cullingMask & (1<<10))==0);
                }
                ok &= changes-before==2 && !closeCamera;
            }
            Destroy(wall);
            Debug.Log("C029 wall cycles=10 threshold="+threshold+" single="+baseline+" dual="+changes+" valid="+ok);
            ResetRun();
            return ok;
        }
        bool CheckWorks()
        {
            EnterValley();
            WalkTo(new Vector3(0,0,7));
            WalkTo(new Vector3(-4,0,7));
            var a=new Vector2Int(-4,8);
            var b=new Vector2Int(-4,9);
            bool ok=!Modify(WorkCell(pos-valley),true) && !Modify(Tower,true) && !TakeTreasure();
            FieldStep(.02f,Vector2.zero,false,true,false,false);
            ok &= Height(a)==1;
            for(int j=0;j<34;j++)FieldStep(.02f,Vector2.zero,true,false,false,false);
            ok &= Height(a)==0 && wood==7;
            ok &= Modify(a,true);
            for(int pass=0;pass<2;pass++)
            {
                for(int j=0;j<42;j++)
                    FieldStep(.02f,j>=4 && j<15?Vector2.up:Vector2.zero,false,false,j==0,false);
                if(pass==0)ok &= pos.y==StepHeight && Modify(b,true) && Modify(b,true);
            }
            ok &= AtChest() && TakeTreasure() && !TakeTreasure() && pack.Count(rock.Ore)==6 && wood==4;
            Debug.Log("C029 tower "+ok+" pos="+(pos-valley)+" ore="+pack.Count(rock.Ore)+" wood="+wood);
            pitch=24;yaw=-18;FieldCamera();
            return ok;
        }
        IEnumerator ReflectionProbe()
        {
            Application.targetFrameRate=-1;
            var timing=new FrameTiming[1];
            foreach(bool off in new[]{false,true})
            {
                lens.skipMirror=off;
                var samples=new System.Collections.Generic.List<double>();
                var intervals=new System.Collections.Generic.List<float>();
                ulong previous=0;
                for(int i=0;i<400 && samples.Count<300;i++)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    if(i<40)continue;
                    if(intervals.Count<300)intervals.Add(Time.unscaledDeltaTime*1000);
                    if(FrameTimingManager.GetLatestTimings(1,timing)>0 && timing[0].gpuFrameTime>0 &&
                        timing[0].frameStartTimestamp!=previous)
                    {
                        samples.Add(timing[0].gpuFrameTime);
                        previous=timing[0].frameStartTimestamp;
                    }
                }
                intervals.Sort();samples.Sort();
                Debug.Log("C029 mirror="+!off+" frameMs median="+intervals[149]+" p95="+intervals[284]+
                    " gpuCount="+samples.Count+(samples.Count==0?"":" gpuMs median="+samples[(samples.Count-1)/2]+" p95="+samples[(samples.Count-1)*95/100]));
            }
            Application.Quit(0);
        }
    }
}
