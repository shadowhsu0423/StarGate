using UnityEngine;
using StarGate.Business.Forge;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        bool outside;
        int wood, built, gathering;
        float chop;
        static readonly Vector3 gate=new Vector3(0,0,10);
        BuildGrid bridgeGrid;
        void NewValley()
        {
            if(daylight==null)Landscape();
            ResetWorks();ResetQuarry();
            wood=built=0;gathering=-1;chop=0;
            bridgeGrid=new BuildGrid(new Cell(0,0,-2));
            foreach(var part in decks)part.gameObject.SetActive(false);
            foreach(var part in caches)part.gameObject.SetActive(true);
            EnterValley();
        }
        void EnterValley()
        {
            outside=true;lens.skipMirror=true;
            pos=valley+new Vector3(0,0,-9);
            heading=yaw=0;pitch=6;zoom=radius=5.8f;
            dash=attack=dy=follow=0;airborne=false;first=false;
            eye.farClipPlane=95;
            eye.cullingMask |= 1<<10;
            Pose(0);FieldCamera();
        }
        void EnterCave()
        {
            outside=false;lens.skipMirror=false;marker.gameObject.SetActive(false);breaking=0;
            pos=start;yaw=0;heading=22.9183f;pitch=-3.405f;
            zoom=radius=7.73f;eye.fieldOfView=38.48f;eye.farClipPlane=78;
            speed=dy=dash=attack=0;airborne=false;first=true;
            gathering=-1;chop=0;Pose(0);CameraTick(0);
        }
        int Resource()
        {
            var p=Flat(pos-valley);
            for(int i=0;i<nodes.Length;i++)
                if(caches[i].gameObject.activeSelf && (p-nodes[i]).sqrMagnitude<=5.76f)return i;
            return -1;
        }
        bool Build()
        {
            if(wood<=0 || built>=5 || airborne)return false;
            var p=Flat(pos-valley);
            if((p-new Vector3(0,0,built-1)).sqrMagnitude>5.76f)return false;
            var cell=new Cell(0,0,built-1);
            if(!bridgeGrid.CanPlace(new Cell(0,0,built-2),cell,System.Array.Empty<Cell>()))return false;
            bridgeGrid.Attach(cell);
            decks[built++].gameObject.SetActive(true);
            wood--;Play(2,.58f);
            return true;
        }
        void FieldCamera()
        {
            var rot=Quaternion.Euler(Mathf.Clamp(pitch,-28,53),yaw,0);
            var pivot=pos+Vector3.up*1.64f+Quaternion.Euler(0,yaw,0)*Vector3.right*.8f;
            var point=pivot-rot*Vector3.forward*zoom;
            point.y=Mathf.Max(point.y,.25f);
            eye.transform.SetPositionAndRotation(point,rot);
            eye.fieldOfView=57;
            Shader.SetGlobalVector("_WalkShadow",new Vector4(pos.x,pos.z,Mathf.Max(0,pos.y),0));
        }
        bool FloorAt(Vector3 p)
        {
            return p.z<=-1.5f || p.z>=3.5f || (Mathf.Abs(p.x)<.9f && p.z<built-1.5f);
        }
        void FieldStep(float dt,Vector2 walk,bool harvest,bool place,bool jump,bool use)
        {
            t+=dt;
            var dir=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(walk.x,0,walk.y),1);
            var p=pos-valley;
            if(jump && !airborne){dy=6;airborne=true;}
            var q=p+dir*dt*4.6f;
            q.x=Mathf.Clamp(q.x,-5.8f,5.8f);q.z=Mathf.Clamp(q.z,-11,12);
            if(!airborne && !FloorAt(q))
            {
                q.z=p.z;
                if(!FloorAt(q))q.x=p.x;
            }
            if(RockAt(WorkCell(q)) || SurfaceY(q)>q.y+.01f){q.x=p.x;q.z=p.z;}
            if(q.y>SurfaceY(q)+.01f)airborne=true;
            if(airborne)
            {
                dy-=17*dt;q.y+=dy*dt;
                if(q.y<=SurfaceY(q))
                {
                    if(!FloorAt(q))q=new Vector3(0,0,p.z>3.3f && built==5?4:-2);
                    q.y=SurfaceY(q);dy=0;airborne=false;
                }
            }
            pos=valley+q;
            speed=dir.magnitude;stride+=speed*dt*11;
            if(speed>.1f)heading=Angle(dir);
            int next=FirstRock();
            var i=Resource();
            if(i!=gathering || !harvest || airborne || next>=0)chop=0;
            gathering=i;
            attack=Mathf.Max(0,attack-dt);
            Drill(next,harvest,dt);
            ClaimCache();
            if(next<0 && i>=0 && harvest && !airborne && Height(AimCell())==0)
            {
                heading=Angle(nodes[i]-Flat(q));
                if(attack<=0){attack=.42f;Play(2,.4f);}
                chop+=dt;
                if(chop>=1 && (i<2 || pack.Add(rock.Ore,2)))
                {
                    if(i<2)wood+=6;
                    caches[i].gameObject.SetActive(false);
                    chop=0;Play(5,.32f);
                }
            }
            if(built==5)WorksTick(dt,harvest && next<0,place,use);
            else if(place)Build();
            if(use && Flat(q-gate).magnitude<2.2f){EnterCave();return;}
            dial.Rotate(0,dt*54,0);
            Pose(dt);FieldCamera();
        }
        void ValleyHud(Color sand)
        {
            var p=Flat(pos-valley);
            int i=Resource();
            Box(476,26,648,67,new Color(.02f,.055f,.09f,.84f));
            Text("落日溪谷     /     木料 "+wood+"     ·     木橋 "+built+" / 5     ·     晶礦 "+pack.Count(rock.Ore),37,22,sand);
            string line=foundCache && p.z>10 && p.x>2.5f?"已找到礦藏   ·   晶礦 +3   ·   原路返回星門":
                FirstRock()>=0?(pack.Count(bit)==0 && pack.Count(iron)>=2?"按 B 製作鐵鑿，加快開採   ·   按住左鍵繼續挖":"面向鐵礦，按住左鍵鑿穿岩壁   ·   鐵礦 × "+pack.Count(iron)):
                lodeCache.gameObject.activeSelf?"走近礦脈深處的藍晶，取回 3 顆晶礦":
                (p-gate).magnitude<2.2f?"按 E 穿過星門，攜帶材料進入暗室":
                AtChest() || Height(AimCell())>0?WorksTip():
                i>=0?(i<2?"按住左鍵採集木料   +6":"按住左鍵採集晶礦   +2"):
                built<5?(wood==0?"走近河岸兩堆木材，按住左鍵採集":"走到橋頭，按右鍵鋪一段橋，往前走再鋪下一段"):
                WorksTip();
            Box(355,745,890,111,new Color(.02f,.05f,.09f,.84f));
            Text(line,753,24,Color.white);
            Text("WASD  移動    ·    空白鍵  跳躍    ·    B  行囊    ·    V  直接進暗室",798,18,sand);
            if(drilling>0)Box(355,852,890*drilling/1.2f,4,sand);
            if(breaking>0)Box(355,852,890*breaking/.65f,4,aqua);
            if(chop>0)Box(355,852,890*chop,4,aqua);
        }
    }
}
