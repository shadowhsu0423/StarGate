using UnityEngine;
using StarGate.Business.Forge;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        readonly Transform[] lode=new Transform[9];
        Transform lodeCache;
        Item iron,bit;
        Recipe bitPlan;
        float drilling;
        int face=-1;
        bool foundCache;

        static Vector2Int QuarryCell(int i)=>new Vector2Int(3+i%3,10+i/3);
        static int LodeIndex(Vector2Int cell)
        {
            if(cell.x<3 || cell.x>5 || cell.y<10 || cell.y>12)return -1;
            return (cell.y-10)*3+cell.x-3;
        }
        bool RockAt(Vector2Int cell)
        {
            int i=LodeIndex(cell);
            return i>=0 && lode[i].gameObject.activeSelf;
        }
        void ResetQuarry()
        {
            if(!lodeCache)
            {
                for(int i=0;i<9;i++)
                {
                    var p=At(QuarryCell(i));
                    for(int j=0;j<5;j++)
                    {
                        float w=.96f-.04f*((i+j)%3);
                        Block(p.x,.25f+j*.5f,p.z,w,.493f,.98f,(i+j)%2==0?0x3c424d:0x51576a);
                        for(int k=0;k<3;k++)
                        {
                            float u=(i*11+j*5+k*3)%7*.093f;
                            Block(p.x-.34f+u,.22f+j*.5f+.06f*k,p.z-.497f,.13f,.09f,.055f,k==1?0xffb343:0xbf5b21,255,27);
                        }
                        Block(p.x-.48f,.19f+j*.5f,p.z+.13f,.06f,.16f,.22f,0xdd892e);
                    }
                    Block(p.x,2.56f,p.z,.94f,.13f,.91f,0x748c34);
                    lode[i]=Bake("Iron seam");
                }
                lodeCache=Part(echoShard,136,transform);
                lodeCache.position=valley+At(QuarryCell(7))+Vector3.up;
            }
            foreach(var rockWall in lode)rockWall.gameObject.SetActive(true);
            lodeCache.gameObject.SetActive(false);
            face=-1;drilling=0;foundCache=false;
        }
        int FirstRock()
        {
            if(airborne || pos.z<6)return -1;
            var p=pos-valley;
            var forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            for(int step=1;step<=23;step++)
            {
                var c=WorkCell(p+forward*(step*.1f));
                if(RockAt(c))return LodeIndex(c);
                if(Height(c)>0 && Height(c)*StepHeight>p.y+.65f)return -1;
            }
            return -1;
        }
        bool ClaimCache()
        {
            if(foundCache || !lodeCache.gameObject.activeSelf || Flat(pos-lodeCache.position).magnitude>1.18f ||
               !pack.Add(rock.Ore,3))return false;
            foundCache=true;
            lodeCache.gameObject.SetActive(false);
            Play(5,.5f);
            return true;
        }
        bool UpgradeBit()
        {
            if(pack.Count(bit)!=0 || !Workbench.Craft(pack,bitPlan))return false;
            Play(6,.42f);
            return true;
        }
        void Drill(int next,bool held,float dt)
        {
            if(next!=face || !held || next<0)drilling=0;
            face=next;
            if(!held || face<0)return;
            heading=yaw;
            if(attack<=0){attack=.42f;Play(2,.38f);}
            drilling+=dt*(pack.Count(bit)>0?2:1);
            if(drilling<1.2f)return;
            drilling=0;
            if(!pack.Add(iron))return;
            lode[face].gameObject.SetActive(false);
            if(face==7)lodeCache.gameObject.SetActive(true);
            Play(6,.3f);
            face=-1;
        }
        bool QuarryTest()
        {
            ResetRun();NewValley();
            pos=valley+new Vector3(4,0,8.4f);
            yaw=0;
            bool ok=FirstRock()==1 && !UpgradeBit();
            for(int j=0;j<20;j++)FieldStep(.02f,Vector2.up,true,false,false,false);
            ok &= pos.z<9.5f && drilling>0;
            FieldStep(.02f,Vector2.zero,false,false,false,false);
            ok &= drilling==0 && pack.Count(iron)==0;
            for(int j=0;j<63;j++)FieldStep(.02f,Vector2.zero,true,false,false,false);
            ok &= !RockAt(QuarryCell(1)) && pack.Count(iron)==1;
            WalkTo(At(QuarryCell(1)));
            for(int j=0;j<63;j++)FieldStep(.02f,Vector2.zero,true,false,false,false);
            ok &= pack.Count(iron)==2 && UpgradeBit() && !UpgradeBit() && pack.Count(iron)==0;
            for(int j=0;j<32;j++)FieldStep(.02f,Vector2.zero,true,false,false,false);
            ok &= !RockAt(QuarryCell(7)) && !ClaimCache();
            WalkTo(At(QuarryCell(7)));
            ok &= foundCache && !ClaimCache() && pack.Count(rock.Ore)==3 && pack.Count(iron)==1;
            Debug.Log("C030 quarry "+ok+" iron="+pack.Count(iron)+" ore="+pack.Count(rock.Ore)+" pos="+(pos-valley));
            pos=valley+new Vector3(3.15f,0,7);
            pitch=17;yaw=3;zoom=4;Pose(0);FieldCamera();
            return ok;
        }
    }
}
