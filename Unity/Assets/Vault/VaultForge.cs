using UnityEngine;
using StarGate.Business.Forge;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        public TextAsset echoOre;
        Transform vein;
        readonly Vector3 orePoint=new Vector3(-.14f,0,-5.72f);
        readonly MiningHold mining=new MiningHold(1200);
        Bag pack;
        Deposit rock;
        Recipe charm;
        Item ward;
        float remainder, breakNotice;
        bool holdingOre;

        void ResetForge()
        {
            if(!vein)
            {
                var basePoint=orePoint+Vector3.up*Ground(orePoint);
                vein=Anchor("Resonant ore",basePoint);
                for(int i=-1;i<=1;i++)
                {
                    var gem=Part(echoOre,16,vein);
                    gem.localPosition=new Vector3(i*.24f,i==0?.43f:.25f,.08f*i);
                    gem.localRotation=Quaternion.Euler(10,i*38,-i*32);
                    gem.localScale=new Vector3(.47f,.78f,.47f)*(i==0?1:.65f);
                }
            }
            var catalog=new Catalog();
            pack=new Bag(catalog,12);
            iron=catalog.Define("iron",12);
            bit=catalog.Define("iron_bit",1);
            bitPlan=Recipe.Create(new[]{new Amount(iron,2)},new Amount(bit,1));
            gear=new Equipment(pack);
            bagOpen=false; dismantle=null; ResetHunt();
            var ore=catalog.Define("echo_ore",4);
            ward=catalog.Define("ward",1,1,"ring");
            fang=catalog.Define("fang",1,0,"ring");
            tonic=catalog.Define("tonic",4);
            bladePlan=Recipe.Create(new[]{new Amount(ore,2)},new Amount(fang,1));
            healPlan=Recipe.Create(new[]{new Amount(ore,1)},new Amount(tonic,1));
            rock=new Deposit(seed,1,ore,2,2,"crystal");
            charm=Recipe.Create(new[]{new Amount(ore,2)},new Amount(ward,1));
            vein.gameObject.SetActive(true);
            vein.localScale=Vector3.one;
            mining.Cancel();
            holdingOre=false;
            remainder=breakNotice=0;
        }

        bool NearOre()
        {
            var d=Flat(orePoint-pos);
            return !rock.Empty && !hunting && !awake && life>0 && dash<=0 && !airborne &&
                d.sqrMagnitude<5.76f && Vector3.Dot(d.normalized,Quaternion.Euler(0,yaw,0)*Vector3.forward)>.5f &&
                ClearStrike(orePoint);
        }

        bool MakeWard()
        {
            if(awake || hunting || life<=0 || !CreateItem(ward,charm)) return false;
            Play(6,.42f);
            return true;
        }

        bool Mine(float dt,bool held)
        {
            breakNotice=Mathf.Max(0,breakNotice-dt);
            if(!held) holdingOre=false;
            if(!held || !NearOre())
            {
                remainder=0;
                mining.Cancel();
                vein.localScale=Vector3.one;
                return holdingOre && !awake && !hunting;
            }
            holdingOre=true;
            remainder+=dt*1000;
            int ms=(int)remainder;
            remainder-=ms;
            int previous=mining.Progress;
            bool done=mining.Advance(rock,true,ms);
            if(previous==0 || (!done && previous/400!=mining.Progress/400))
            {
                heading=Angle(Flat(orePoint-pos));
                attack=.4f;
                Play(2,.35f);
                originHit=vein.position+Vector3.up*.65f;
                scatter=.35f;
                chips.rotation=Quaternion.Euler(0,heading,0);
            }
            vein.localScale=Vector3.one*(1-.12f*(mining.Progress/400));
            if(done && rock.Collect(pack))
            {
                Play(6,.36f);
                vein.gameObject.SetActive(false);
            }
            return true;
        }

        void ForgeHud(Color sand)
        {
            Text("B  背包與製作    ·    Q  喝藥 × "+pack.Count(tonic)+(Worn==fang?"    ·    迅牙已裝備":""),610,18,Color.white);
            if(won || hunting || exploring || huntDone) return;
            string tip=breakNotice>0?"護符碎裂   ·   已擋下一擊":
                Worn==ward?"護符已裝備   ·   可擋一次傷害":
                awake || hunting || Worn==fang?null:rock.Empty && pack.Count(rock.Ore)==2 && pack.Count(ward)==0?"背包  晶礦 × 2     ·     按 E 製作護符，抵擋一次傷害":
                NearOre()?"按住左鍵採集晶礦     ·     也可直接向前挑戰守衛":null;
            if(tip==null)return;
            Box(485,685,630,53,new Color(.015f,.025f,.06f,.85f));
            Text(tip,689,21,sand);
            if(mining.Progress>0)Box(485,734,630f*mining.Progress/1200,4,new Color(.25f,1,.94f));
        }

        bool CheckForge()
        {
            bool ok=true;
            foreach(int rate in new[]{30,60,144})
            {
                ResetRun();
                float dt=1f/rate;
                // Allow the traveller to land on the baked floor before pressing.
                for(int i=0;i<rate;i++) Step(dt,Vector2.zero,false,false,false);
                ok &= !MakeWard();
                for(int i=0;i<rate/2;i++) Step(dt,Vector2.zero,true,false,false);
                Debug.Log("C026 rate="+rate+" half="+mining.Progress+" position="+pos);
                ok &= mining.Progress>450 && !rock.Empty;
                Step(dt,Vector2.zero,false,false,false);
                ok &= mining.Progress==0;
                for(int i=0;i<rate*2;i++) Step(dt,Vector2.zero,true,false,false);
                ok &= rock.Empty && pack.Count(rock.Ore)==2 && pack.Count(ward)==0 && !rock.Collect(pack);
                ok &= MakeWard() && Worn==ward && !MakeWard() && pack.Count(rock.Ore)==0;
                Hurt();
                ok &= life==5 && pack.Count(ward)==0;
                Hurt();
                ok &= life==4;
                Debug.Log("C026 craft="+ok+" life="+life+" empty="+rock.Empty+" used="+pack.Used);
            }
            ResetRun();
            Debug.Log("C026 mining craft block "+ok);
            return ok && pack.Used==0 && !rock.Empty;
        }
    }
}
