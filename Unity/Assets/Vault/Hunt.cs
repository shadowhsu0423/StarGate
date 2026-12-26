using UnityEngine;
using StarGate.Business.Depths;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        public TextAsset echoWisp;
        Transform scout,halo,aimCircle;
        Windup wind;
        Alert alert;
        bool hunting,huntDone;
        int wave,hp;
        Vector3 foe,target;
        float ready;

        void ResetHunt()
        {
            if(!scout)
            {
                scout=Anchor("Echo hunter",Vector3.zero);
                var face=Part(echoWisp,252,scout);
                face.localPosition=Vector3.zero;
                halo=Part(echoCrown,192,scout);
                halo.localPosition=Vector3.zero;
                aimCircle=Ring(transform,1,ember);
                for(int i=-1;i<=1;i+=2)
                    Piece(scout,new Vector3(.56f*i,.1f,0),new Vector3(.32f,.86f,.35f),shell,-36*i,true);
            }
            scout.gameObject.SetActive(false);
            aimCircle.gameObject.SetActive(false);
            huntDone=hunting=false;
        }
        void BeginHunt()
        {
            if(awake || hunting || huntDone || exploring)return;
            hunting=true;chosenBoss=false;
            first=false;zoom=5.6f;pitch=22;follow=0;
            mining.Cancel();holdingOre=false;
            SpawnScout(0);
        }
        void SpawnScout(int stage)
        {
            wave=stage;hp=3+wave;
            foe=new Vector3(pos.x<0?.6f:-.8f,0,wave==0?-3.4f:-1.8f);
            yaw=Angle(foe-Flat(pos));
            alert=new Alert(1300,1700);
            wind=new Windup();
            ready=t+.85f;
            scout.gameObject.SetActive(true);
            halo.gameObject.SetActive(wave==1);
            scout.position=foe+Vector3.up;
            scout.localScale=Vector3.one*(wave==0?.75f:1);
        }
        long ClockMs => (long)(t*1000);
        void HuntTick(float dt)
        {
            TickChips(dt);
            arc.gameObject.SetActive(attack>.27f);
            arc.SetPositionAndRotation(pos+Vector3.up,Quaternion.Euler(0,heading+(attack-.35f)*180,0));
            Vector3 diff=Flat(pos)-foe;
            float distance=diff.magnitude;
            bool near=alert.Observe(Mathf.RoundToInt(distance*100),ClearStrike(foe));
            if(wind.Pending)
            {
                if(wind.Resolve(wind.Sequence,ClockMs))
                {
                    if(life>0 && dash<=0 && !airborne && ClearStrike(foe) &&
                        Flat(pos-target).magnitude<(wave==0?1.75f:1.25f))Hurt();
                    ready=t+1;
                    aimCircle.gameObject.SetActive(false);
                    Play(4,.45f);
                }
            }
            else if(life>0)
            {
                if(!near || distance>(wave==0?1.68f:6))
                    foe=Flat(Move(foe+Vector3.up*Ground(foe),diff.normalized*(wave==0?3.3f:2)*dt));
                else if(t>=ready && wind.Start(wind.Sequence+1,ClockMs,wave==0?710:980))
                {
                    target=wave==0?foe:Flat(pos);
                    aimCircle.position=target+Vector3.up*(Ground(target)+.12f);
                    float radius=wave==0?1.75f:1.25f;
                    aimCircle.localScale=new Vector3(radius,1,radius);
                    aimCircle.gameObject.SetActive(true);
                    Play(6,.29f);
                }
            }
            scout.position=foe+Vector3.up*(Ground(foe)+1.58f+.14f*Mathf.Sin(4*t));
            scout.rotation=Quaternion.Euler(0,Angle(diff)+180,wind.Pending?Mathf.Sin(t*28)*12:0);
            halo.localRotation=Quaternion.Euler(90,t*100,0);
        }
        void StrikeScout()
        {
            var d=foe-Flat(pos);
            if(d.magnitude>2.95f || Vector3.Dot(d.normalized,Quaternion.Euler(0,yaw,0)*Vector3.forward)<.25f || !ClearStrike(foe))return;
            heading=Angle(d);
            TriggerBurst(d.normalized);
            burst.transform.position=scout.position-d.normalized*.32f;
            if(Interrupt.Try(wind,wind.Sequence,ClockMs,1,wave+1))
            {ready=t+.8f;aimCircle.gameObject.SetActive(false);}
            if(--hp>0)return;
            pack.Add(rock.Ore,2);
            aimCircle.gameObject.SetActive(false);
            Play(5,.38f);
            if(wave==0){SpawnScout(1);return;}
            scout.gameObject.SetActive(false);
            hunting=false;huntDone=true;
        }
        void HuntHud(Color sand)
        {
            Text(wave==0?"雙影   1 / 2     裂爪":"雙影   2 / 2     燼眼    ·    已得 2 晶礦",34,23,sand);
            Box(644,86,312,7,Color.black);
            Box(645,87,310f*hp/(3+wave),5,new Color(1,.35f,.1f));
            for(int i=0;i<5;i++)Box(713+36*i,812,30,6,i<life?aqua:Color.gray);
            Text(wind.Pending?(wave==0?"左鍵攻擊打斷撲擊":"離開腳下紅圈，或按右鍵閃避"):"靠近後面向敵人，按住左鍵揮槍",835,21,sand);
        }
        bool CheckHunt()
        {
            ResetRun();BeginHunt();
            for(int i=0;i<160 && !wind.Pending;i++)Step(.02f,Vector2.zero,false,false,false);
            bool ok=wind.Pending;
            Swing();
            ok &= !wind.Pending && hp==2;
            Swing();Swing();
            ok &= wave==1 && pack.Count(rock.Ore)==2;
            for(int i=0;i<160 && life==5;i++)Step(.02f,Vector2.zero,false,false,false);
            ok &= life==4;
            pos=foe+Vector3.back*1.5f;yaw=0;
            for(int i=0;i<4;i++)Swing();
            ok &= huntDone && !hunting && pack.Count(rock.Ore)==4;
            BeginHunt();
            ok &= !hunting && CreateItem(ward,charm) && CreateItem(fang,bladePlan);
            ok &= gear.Equip("ring",fang) && Worn==fang && !Recycle(fang) && !Recycle(ward) && Recycle(ward) && !Recycle(ward);
            ok &= CreateItem(tonic,healPlan) && Drink() && !Drink() && life==5;
            Step(.02f,Vector2.zero,false,false,false);
            ok &= !awake;
            chosenBoss=true;
            Step(.02f,Vector2.zero,false,false,false);
            ok &= awake;
            Debug.Log("C027 hunt and bag "+ok+" wave="+wave+" hp="+hp+" life="+life+" ore="+pack.Count(rock.Ore));
            ResetRun();
            return ok && Worn==null && !hunting && !huntDone;
        }
    }
}
