using UnityEngine;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        bool exploring,solved,chosenBoss;
        Transform optics;
        readonly Transform[] mirrors=new Transform[3], rays=new Transform[3];
        readonly int[] turns=new int[3];
        readonly Vector3[] sites={new Vector3(1.65f,0,-2.8f),new Vector3(-1.55f,0,.25f),new Vector3(1.35f,0,2.7f)};
        int linked;
        void HidePaths(){optics.gameObject.SetActive(false);}
        void ResetPaths()
        {
            if(!optics)
            {
                optics=Anchor("Star relay",Vector3.zero);
                for(int i=0;i<3;i++)
                {
                    Vector3 foot=sites[i]+Vector3.up*Ground(sites[i]);
                    var stand=Part(echoStand,364,optics);
                    stand.position=foot;
                    stand.localScale=Vector3.one*.62f;
                    var disk=Part(echoRings,128,optics);
                    mirrors[i]=disk;
                    disk.position=foot+Vector3.up*1.27f;
                    disk.localScale=Vector3.one*.68f;
                    var core=Part(echoOre,16,optics);
                    core.position=disk.position;
                    core.localScale=Vector3.one*.32f;
                    rays[i]=Piece(optics,Vector3.zero,Vector3.one,ember);
                }
            }
            linked=0;
            exploring=solved=chosenBoss=false;
            HidePaths();
        }
        void BeginPaths()
        {
            if(exploring || hunting || awake || huntDone)return;
            exploring=true;chosenBoss=false;
            optics.gameObject.SetActive(true);
            first=false;zoom=5.6f;pitch=16;follow=0;
            for(int i=0;i<3;i++)turns[i]=1+(int)((seed%3+(uint)i)%3);
            PathTick();
        }
        int Nearby()
        {
            for(int i=0;i<3;i++)
                if(Flat(pos-sites[i]).magnitude<1.52f && ClearStrike(sites[i]))return i;
            return -1;
        }
        void TurnMirror()
        {
            int i=Nearby();
            if(i<0 || solved || !exploring || turns[i]==0)return;
            turns[i]=(turns[i]+1)%4;
            Play(turns[i]==0?5:2,.38f);
            PathTick();
        }
        void PathTick()
        {
            TickChips(Time.deltaTime);
            arc.gameObject.SetActive(false);
            if(solved)return;
            linked=0;
            for(int i=0;i<3;i++)
            {
                var startPoint=mirrors[i].position;
                Vector3 end=i==2?center+Vector3.up*5.38f:mirrors[i+1].position;
                var delta=end-startPoint;
                bool aligned=turns[i]==0;
                if(aligned)linked++;
                else delta=Quaternion.Euler(0,90*turns[i],0)*Flat(delta).normalized*1.45f;
                var facing=Quaternion.LookRotation(delta);
                mirrors[i].rotation=facing*Quaternion.Euler(90,0,0);
                rays[i].SetPositionAndRotation(startPoint+delta*.5f,facing);
                rays[i].localScale=new Vector3(.035f,.035f,delta.magnitude);
                rays[i].GetComponentInChildren<MeshRenderer>().sharedMaterial=aligned?flash:ember;
            }
            if(linked==3 && pack.Add(rock.Ore,4))
            {
                solved=true;pulse=1;Play(5,.62f);
            }
        }
        void PathHud(Color sand)
        {
            Text(solved?"星門已接通    ·    獲得 4 顆晶礦":"折光謎窟     /     已接通 "+linked+" · 3",32,24,sand);
            int i=Nearby();
            Text(solved?"B  製作    ·    3  繼續挑戰守衛    ·    R  回到入口":
                i<0?"沿水面找三座金色鏡柱，讓光束依序通向星門":
                turns[i]==0?"藍光已鎖定，尋找下一座金色鏡柱":"按 E 旋轉鏡柱，讓橙光對準下一座鏡柱或星門",814,22,Color.white);
        }
        bool PathCheck()
        {
            ResetRun();
            for(int i=0;i<110 && !exploring;i++) Step(.02f,i<38?Vector2.right:Vector2.up,false,false,false);
            bool ok=exploring && !awake;
            for(int i=0;i<3;i++)
            {
                for(int k=0;k<150 && Nearby()!=i;k++)
                {
                    var dir=Flat(sites[i]-pos).normalized;
                    Step(.02f,new Vector2(dir.x,dir.z),false,false,false);
                }
                for(int n=0;n<4;n++)TurnMirror();
                ok &= turns[i]==0 && !awake;
            }
            ok &= solved && pack.Count(rock.Ore)==4;
            Debug.Log("C027 mirrors "+ok+" links="+linked+" position="+pos);
            ResetRun();
            for(int i=0;i<65 && !hunting;i++)Step(.02f,Vector2.up,false,false,false);
            ok &= hunting && !awake;
            Debug.Log("C027 left entrance "+hunting);
            ResetRun();
            return ok;
        }
    }
}
