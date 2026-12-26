using UnityEngine;
using StarGate.Business.Forge;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        Equipment gear;
        Item fang,tonic,dismantle;
        Recipe bladePlan,healPlan;
        bool bagOpen;
        Item Worn => gear.At("ring").Type;

        bool CreateItem(Item item,Recipe recipe)
        {
            if(item!=tonic && (Worn==item || pack.Count(item)>0))return false;
            if(!Workbench.Craft(pack,recipe))return false;
            if(item!=tonic && Worn==null)gear.Equip("ring",item);
            return true;
        }
        bool Drink()
        {
            if(life<=0 || life>=5 || !pack.Remove(tonic))return false;
            life=Mathf.Min(5,life+2);
            Play(5,.25f);
            return true;
        }
        bool Recycle(Item item)
        {
            if(item==null || item==Worn || pack.Count(item)==0)return false;
            if(dismantle!=item){dismantle=item;return false;}
            dismantle=null;
            return Salvage.Define(item,new Amount(rock.Ore,1)).Try(pack,item);
        }
        static readonly Color aqua=new Color(.38f,.97f,.91f);
        void Caption(float x,float y,string words,int size,Color color)
        {
            label.alignment=TextAnchor.MiddleLeft;
            label.fontSize=size;
            label.normal.textColor=color;
            GUI.Label(new Rect(x,y,720,46),words,label);
            label.alignment=TextAnchor.MiddleCenter;
        }
        bool ActionAt(float x,float y,float width,string words,bool active=true)
        {
            var area=new Rect(x,y,width,46);
            bool hover=active && area.Contains(Event.current.mousePosition);
            Box(x,y,width,46,hover?new Color(.12f,.42f,.45f):new Color(.08f,.16f,.22f));
            label.fontSize=19;
            label.normal.textColor=active?aqua:Color.gray;
            GUI.Label(area,words,label);
            return active && GUI.Button(area,GUIContent.none,GUIStyle.none);
        }
        void Entry(float y,Item item,string title,string effect,Recipe plan)
        {
            Box(370,y,860,86,new Color(.055f,.088f,.145f));
            Caption(398,y+1,title,22,Worn==item?aqua:Color.white);
            Caption(398,y+37,effect,17,new Color(.68f,.76f,.85f));
            int cost=plan.Required(rock.Ore);
            bool held=pack.Count(item)>0;
            if(Worn==item)
            {
                if(ActionAt(985,y+20,215,"已裝備   ·   卸下")){gear.Return("ring");dismantle=null;}
            }
            else if(item!=tonic && held)
            {
                if(ActionAt(822,y+20,142,"裝備")){gear.Equip("ring",item);dismantle=null;}
                if(ActionAt(980,y+20,220,dismantle==item?"確認分解   +1 晶礦":"分解預覽"))Recycle(item);
            }
            else
            {
                if(item==tonic && ActionAt(822,y+20,142,"飲用",held && life<5))Drink();
                bool enough=pack.Count(rock.Ore)>=cost;
                if(ActionAt(980,y+20,220,(enough?"製作   −":"需要  ")+cost+" 晶礦",enough))
                {CreateItem(item,plan);dismantle=null;Play(6,.3f);}
            }
        }
        void BagPanel(Color sand)
        {
            Box(-800,0,3200,900,new Color(.01f,.015f,.045f,.66f));
            Box(338,102,924,696,new Color(.018f,.036f,.078f,.98f));
            Box(338,102,924,3,sand);
            Caption(378,128,"旅人行囊",32,sand);
            Caption(826,130,"生命  "+life+" / 5       晶礦  × "+pack.Count(rock.Ore)+"       背包  "+pack.Used+" / 12",21,aqua);
            Caption(378,190,equipped==null?"碎晶槽   /   擊敗守衛，登上祭壇後按 F 鑲嵌":"碎晶槽   /   "+gearLabel,18,Color.white);
            Caption(378,242,"飾品只能佩戴一件   ·   空槽自動裝備   ·   重開清除本局用品",18,sand);
            Entry(296,ward,"護心符","擋下一次傷害後碎裂",charm);
            Entry(392,fang,"迅牙指環","揮槍速度提高 35%",bladePlan);
            Entry(488,tonic,"回復藥   × "+pack.Count(tonic),"恢復 2 點生命   ·   戰鬥中按 Q",healPlan);
            Caption(378,600,outside?"落日溪谷   /   木料 × "+wood+"   ·   過橋向右找鐵礦":exploring?"折光謎窟   /   靠近鏡柱按 E 轉向":huntDone?"雙影試煉完成":hunting?"試煉進行中":awake?"下次進入暗室時可在入口挑戰雙影":"雙影試煉   /   連戰兩名敵人，每名掉落 2 顆晶礦",19,sand);
            if(ActionAt(992,600,210,"開始試煉",!outside && !exploring && !awake && !hunting && !huntDone))
            {BeginHunt();bagOpen=false;Lock(true);}
            if(outside)
            {
                Caption(378,651,"鐵礦  × "+pack.Count(iron)+"     ·     鐵鑿使採礦速度加倍",18,Color.white);
                if(ActionAt(992,651,210,pack.Count(bit)>0?"鐵鑿已裝備":"製作鐵鑿   −2 鐵礦",pack.Count(bit)==0 && pack.Count(iron)>=2))UpgradeBit();
            }
            if(ActionAt(370,704,270,"B   返回遊戲")){bagOpen=false;Lock(true);}
            if(activated && ActionAt(940,704,260,"裝上新碎晶並再戰")){EquipAndReturn();Lock(true);}
            else if(!activated) Caption(768,704,"開啟行囊時戰鬥暫停",17,Color.white);
        }
    }
}
