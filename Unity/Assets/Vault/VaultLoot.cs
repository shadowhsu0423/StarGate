using UnityEngine;
using StarGate.Business.Loot;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        public TextAsset echoStand;
        static readonly AffixDef[] Pool={
            new AffixDef("ward","ward",4,CrystalQuality.Common,1,1),
            new AffixDef("stride","stride",3,CrystalQuality.Common,12,22),
            new AffixDef("dash","dash",3,CrystalQuality.Common,18,32)
        };
        Transform stand,offering;
        RollResult pending,equipped;
        string dropLabel,gearLabel;
        int challenge,shield;
        float haste,recovery;
        uint seed;
        readonly DropReceipt<RollResult> receipt=new DropReceipt<RollResult>();
        long round;
        bool CollectOnce() => receipt.PickUp(round,"echo",true)==DropStep.Collected;
        void CreateReliquary()
        {
            seed=autoTest?177u:unchecked((uint)System.Environment.TickCount);
            stand=Part(echoStand,364,transform);
            stand.localScale=Vector3.one*.78f;
            offering=Part(echoShard,136,stand);
        }
        void ResetDrop()
        {
            stand.gameObject.SetActive(false);
            pending=null;
            receipt.Begin(++round,"echo",GenerateLoot);
            dropLabel=null;
            haste=recovery=0;
            shield=0;
            if(equipped==null)return;
            foreach(var a in equipped.Affixes)
            {
                if(a.Id=="ward")shield=a.Value;
                if(a.Id=="stride")haste=a.Value*.01f;
                if(a.Id=="dash")recovery=a.Value*.01f;
            }
        }
        static string Describe(RollResult roll)
        {
            string s=roll.Affixes.Count==3?"傳奇":roll.Affixes.Count==2?"稀有":"普通";
            foreach(var a in roll.Affixes)
                s+="   ·   "+(a.Id=="ward"?"抵擋一次傷害":a.Id=="stride"?"移速 +"+a.Value+"%":"閃避冷卻 −"+a.Value+"%");
            return s;
        }
        void RollDrop()
        {
            if(receipt.Defeated(round,"echo")!=DropStep.Spawned)return;
            pending=receipt.Snapshot;
            dropLabel=pending!=null && pending.Ok?Describe(pending):"普通碎晶  ·  無加成";
        }
        RollResult GenerateLoot()
        {
            // The first victory always offers two distinct bonuses. Retry keeps the seed.
            var tier=challenge>0 && seed%4==0?CrystalQuality.Epic:CrystalQuality.Rare;
            return CrystalRoll.Roll(seed,"echo",tier,1,Pool);
        }
        void EquipAndReturn()
        {
            if(!activated || !receipt.Collected || pending==null || !pending.Ok)return;
            equipped=pending;
            gearLabel=dropLabel;
            challenge++;
            ResetRun();
            Play(5,.47f);
        }
        void TickReliquary()
        {
            if(!activated || pending==null)return;
            if(!stand.gameObject.activeSelf)stand.gameObject.SetActive(true);
            stand.position=center+Vector3.up*(1.98f-.86f*pulse*pulse);
            offering.localPosition=Vector3.up*(1.76f+.09f*Mathf.Sin(3*t));
            offering.localRotation=Quaternion.Euler(0,t*84,0);
        }
        static int Bonus(RollResult item,string key)
        {
            foreach(var a in item.Affixes)if(a.Id==key)return a.Value;
            return 0;
        }
        string Comparison()
        {
            var changes="";
            foreach(string key in new[]{"stride","dash","ward"})
            {
                int diff=Bonus(pending,key)-Bonus(equipped,key);
                if(diff==0)continue;
                changes+="    "+(key=="ward"?(diff>0?"獲得護盾":"失去護盾"):
                    (key=="stride"?"移速":"冷卻縮減")+(diff>0?" +":" ")+diff+"%");
            }
            return changes==""?"與目前裝備相同":"換裝後"+changes;
        }
        void LootHud(Color sand)
        {
            if(won && pending!=null)
            {
                Box(380,29,840,activated && equipped!=null?128:91,new Color(.016f,.025f,.065f,.88f));
                Text(activated?"祭壇  /  新碎晶":claimed?"已拾取  /  回聲碎晶":"掉落  /  回聲碎晶",31,18,sand);
                Text(dropLabel,68,22,new Color(.36f,1,.93f));
                if(activated && equipped!=null)Text(Comparison(),105,17,Color.white);
            }
            else if(equipped!=null)
                Text("已裝備   "+(shield>0?gearLabel:gearLabel.Replace("抵擋一次傷害","護盾已消耗")),
                    awake || hunting || exploring?92:35,18,sand);
            if(awake && !won && cooldown>0)
                Box(713,823,174*Mathf.Clamp01(1-cooldown/(.82f*(1-recovery))),3,sand);
        }
    }
}
