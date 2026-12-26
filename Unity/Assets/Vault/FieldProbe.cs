using UnityEngine;
using System.IO;
namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        void SaveField(string title)
        {
            var snap=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Application.dataPath,"..",title+".png"),snap.EncodeToPNG());
            Destroy(snap);
        }
        void WalkTo(Vector3 goal,bool harvest=false)
        {
            for(int j=0;j<240;j++)
            {
                var d=Flat(goal-(pos-valley));
                if(d.magnitude<.1f)break;
                FieldStep(.02f,new Vector2(d.x,d.z).normalized,false,false,false,false);
            }
            if(harvest)for(int j=0;j<65;j++)FieldStep(.02f,Vector2.zero,true,false,false,false);
        }
        bool CheckField()
        {
            bool ok=outside && !Build();
            WalkTo(nodes[0]+Vector3.back,true);
            WalkTo(nodes[1]+Vector3.back,true);
            ok &= wood==12 && !Build();
            WalkTo(new Vector3(0,0,-2));
            for(int j=0;j<5;j++)
            {
                ok &= Build();
                WalkTo(new Vector3(0,0,j-1));
            }
            ok &= wood==7 && built==5 && !Build();
            Debug.Log("C028 bridge "+ok+" wood="+wood+" built="+built);
            return ok;
        }
        bool CrossField()
        {
            WalkTo(new Vector3(0,0,5));
            WalkTo(nodes[2],true);WalkTo(nodes[3],true);
            WalkTo(gate);
            FieldStep(.02f,Vector2.zero,false,false,false,true);
            bool ok=!outside && pack.Count(rock.Ore)==4 && MakeWard() && Worn==ward;
            EnterValley();
            ok &= built==5 && Resource()==-1 && !caches[3].gameObject.activeSelf;
            EnterCave();
            Debug.Log("C028 portal "+ok);
            return ok;
        }
    }
}
