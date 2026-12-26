using System.Collections.Generic;
using UnityEngine;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        const float StepHeight=.75f;
        readonly Dictionary<Vector2Int,int> stacks=new Dictionary<Vector2Int,int>();
        readonly Transform[] beams=new Transform[7];
        Transform chest, lid, marker, beacon;
        bool opened;
        float breaking;
        Vector2Int previous;
        static readonly Vector2Int Tower=new Vector2Int(-4,10);
        static Vector2Int WorkCell(Vector3 p)=>new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z));
        static Vector3 At(Vector2Int cell)=>new Vector3(cell.x,0,cell.y);
        int Height(Vector2Int cell)=>stacks.TryGetValue(cell,out int count)?count:0;
        float SurfaceY(Vector3 p)=>StepHeight*(WorkCell(p)==Tower?3:Height(WorkCell(p)));
        Vector2Int AimCell()=>WorkCell(pos-valley+Quaternion.Euler(0,yaw,0)*Vector3.forward*1.36f);
        bool WorkSite(Vector2Int cell)
        {
            if(LodeIndex(cell)>=0 || built!=5 || cell==Tower || Mathf.Abs(cell.x)>5 || cell.y<5 || cell.y>12 ||
                (At(cell)-gate).sqrMagnitude<4 || WorkCell(pos-valley)==cell || airborne)return false;
            for(int i=2;i<4;i++)if(caches[i].gameObject.activeSelf && WorkCell(nodes[i])==cell)return false;
            var p=pos-valley;
            if(Flat(p-At(cell)).sqrMagnitude>4.84f)return false;
            for(int i=1;i<8;i++)
            {
                var mid=Vector3.Lerp(p,At(cell),i/8f);
                if(WorkCell(mid)!=cell && SurfaceY(mid)>p.y+1.35f)return false;
            }
            return true;
        }
        void CreateWorks()
        {
            for(int i=0;i<7;i++)
            {
                for(int j=0;j<3;j++)Block(0,.125f+j*.25f,0,.99f,.235f,.99f,j==1?0x8f4823:0xc48342);
                for(int sign=-1;sign<=1;sign+=2)
                    Block(sign*.36f,.375f,0,.09f,.76f,1.01f,0x3c4c58);
                beams[i]=Bake("Salvaged beam");
            }
            for(int j=0;j<6;j++)Block(-4,.1875f+.375f*j,10,j%2==0?.92f:1,.37f,.99f,0x556175);
            Block(-4,2.46f,10,.91f,.42f,.7f,0x8d3116);
            for(int s=-1;s<=1;s+=2)Block(-4+s*.3f,2.49f,10,.08f,.45f,.75f,0xf4b53c);
            chest=Bake("Bell tower");
            Block(-4,2.78f,10,.98f,.21f,.77f,0xf0a437);
            Block(-4,2.63f,9.59f,.17f,.25f,.08f,0xffdf66);
            lid=Bake("Treasure");
            beacon=Part(echoShard,136,transform);
            beacon.position=valley+At(Tower)+Vector3.up*3.5f;
            marker=Part(echoOre,16,transform);
            marker.localScale=new Vector3(.085f,.14f,.085f);
        }
        void ResetWorks()
        {
            if(!chest)CreateWorks();
            stacks.Clear();opened=false;breaking=0;
            foreach(var b in beams)b.gameObject.SetActive(false);
            lid.gameObject.SetActive(true);beacon.gameObject.SetActive(true);
            marker.gameObject.SetActive(false);
        }
        void Rebuild()
        {
            int used=0;
            foreach(var pair in stacks)
                for(int j=0;j<pair.Value;j++)
                {
                    var b=beams[used++];
                    b.position=valley+At(pair.Key)+Vector3.up*(j*StepHeight);
                    b.gameObject.SetActive(true);
                }
            for(;used<beams.Length;used++)beams[used].gameObject.SetActive(false);
        }
        bool Modify(Vector2Int cell,bool add)
        {
            if(!WorkSite(cell))return false;
            int h=Height(cell);
            if(add?(wood<=0 || h>=3 || h*StepHeight>pos.y+1.6f):h==0)return false;
            int next=h+(add?1:-1);
            if(next==0)stacks.Remove(cell);else stacks[cell]=next;
            wood+=add?-1:1;
            Rebuild();Play(2,.4f);
            return true;
        }
        bool AtChest()=>!opened && !airborne && pos.y>=1.49f && Flat(pos-valley-At(Tower)).magnitude<=1.48f;
        bool TakeTreasure()
        {
            if(!AtChest() || !pack.Add(rock.Ore,4))return false;
            opened=true;lid.gameObject.SetActive(false);beacon.gameObject.SetActive(false);
            Play(5,.55f);return true;
        }
        void WorksTick(float dt,bool harvest,bool place,bool use)
        {
            var cell=AimCell();
            bool valid=WorkSite(cell);
            marker.gameObject.SetActive(valid);
            beacon.Rotate(0,60*dt,0);
            if(use && TakeTreasure())return;
            if(previous!=cell || !valid || !harvest)breaking=0;
            previous=cell;
            if(!valid)return;
            if(place){Modify(cell,true);breaking=0;}
            else if(harvest && Height(cell)>0)
            {
                if(attack<=0)attack=.42f;
                breaking+=dt;
                if(breaking>=.65f){Modify(cell,false);breaking=0;}
            }
            marker.position=valley+At(cell)+Vector3.up*(Height(cell)*StepHeight+.16f);
        }
        string WorksTip()
        {
            if(AtChest())return "E   打開塔頂寶箱";
            if(opened)return "寶箱已開   ·   右鍵可繼續搭建，或走向星門";
            if(pos.z<4.5f)return "左側搭木階開寶箱   ·   右側長按左鍵開採鐵礦";
            if(Height(AimCell())>0)return "右鍵疊木塊   ·   按住左鍵拆回   ·   空白鍵跳上去";
            return "左側石塔有寶箱    ·    面向金色落點，右鍵搭階梯，跳上去開箱";
        }
    }
}
