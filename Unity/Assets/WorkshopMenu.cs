using UnityEngine;
using StarGate.World;

public sealed partial class TrialHud
{
    int action=6,batches=1;
    bool confirm;
    CraftResult? feedback;
    static readonly string[] Chinese={"木柄 × 2","石鎬","青晶鎬","修復石鎬","修復青晶鎬"};
    static readonly string[] English={"Handles × 2","Stone pick","Jade pick","Repair stone pick","Repair jade pick"};
    static readonly string[] StatusZh={"無效操作","材料或工具不足","背包空間不足","耐久已滿","再按一次，使用 1 青晶","青晶限單件製造","完成，已更新背包"};
    static readonly string[] StatusEn={"Invalid","Missing item or material","Pack full","Already repaired","Confirm use of 1 jade","Single craft only","Done. Pack updated."};
    public void SelectRecipe(int delta,int amount)
    {
        action=5+(action-5+delta+5)%5;
        batches=delta!=0||action>=7?1:Mathf.Clamp(batches+amount,1,8);
        confirm=false;feedback=null;
    }
    public void Make(ValeGrid grid)
    {
        feedback=grid.Craft(action,batches,confirm);
        confirm=feedback==CraftResult.Confirm;
    }
    bool Button(Rect r,string label,bool selected=false)
    {
        Color old=GUI.backgroundColor;
        GUI.backgroundColor=selected?new Color(.15f,.72f,.72f):new Color(.32f,.45f,.49f);
        bool hit=GUI.Button(r,GUIContent.none);
        GUI.backgroundColor=old;
        GUI.Label(r,selected?"[   "+label+"   ]":label,centerBodyStyle);
        return hit;
    }
    public void DrawWorkshop(ValeGrid grid,bool zh,bool pad)
    {
        EnsureInit();
        var pack=grid.Pack;
        float scale=Mathf.Min(Screen.width/800f,Screen.height/540f,1.5f);
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-scale*720)/2,(Screen.height-scale*470)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
        DrawPanel(new Rect(0,0,720,470));
        DrawPanel(new Rect(0,0,720,470));
        GUI.Label(new Rect(20,14,680,36),grid.EchoPlan?(zh?"隨身製造 · 回聲鎬圖紙已套用":"Workshop · Echo pick plan active"):(zh?"隨身製造":"Field workshop"),centerTitleStyle);
        GUI.Label(new Rect(20,56,680,28),string.Format(zh?"砂岩 {0}     赤木 {1}     青晶 {2}     木柄 {3}     背包 {4} / 8":"Stone {0}    Wood {1}    Jade {2}    Handles {3}    Slots {4} / 8",pack.Count(2),pack.Count(3),pack.Count(4),pack.Count(5),pack.Slots),centerBodyStyle);
        for(int i=0;i<5;i++)
            if(Button(new Rect(26,104+51*i,198,44),i==2&&grid.EchoPlan?(zh?"回聲鎬":"Echo pick"):(zh?Chinese:English)[i],i+5==action))SelectRecipe(i+5-action,0);
        GUI.Label(new Rect(250,100,442,32),string.Format((zh?"石鎬 ×{0}   耐久 {1}/12     青晶鎬 ×{2}   耐久 {3}/24":"Stone ×{0}   {1}/12      Jade ×{2}   {3}/24").Replace("青晶鎬",grid.EchoPlan?"回聲鎬":"青晶鎬").Replace("Jade",grid.EchoPlan?"Echo":"Jade"),pack.Count(6),pack.Life(6),pack.Count(7),pack.Life(7)),centerBodyStyle);
        int handles=action==6||action==7?Mathf.Min(pack.Count(5),batches):0;
        int wood=action==5?batches:action<=7?(batches-handles+1)/2:0;
        int stone=action==6?2*batches:action==8?1:0;
        int jade=action==7||action==9?1:0;
        GUI.Label(new Rect(242,146,456,30),string.Format(zh?"消耗    砂岩 {0}    赤木 {1}    青晶 {2}    木柄 {3}":"Cost    Stone {0}   Wood {1}   Jade {2}   Handles {3}",stone,wood,jade,handles),centerBodyStyle);
        GUI.Label(new Rect(238,178,464,26),zh?"自動補做木柄，多出的會放進背包":"Extra handles are kept in your pack.",centerBodyStyle);
        if(action<7)
        {
            if(Button(new Rect(346,218,48,36),"-"))SelectRecipe(0,-1);
            if(Button(new Rect(546,218,48,36),"+"))SelectRecipe(0,1);
            GUI.Label(new Rect(400,218,140,36),batches+(zh?" 批":" batch(es)"),centerBodyStyle);
        }
        if(Button(new Rect(292,268,356,46),confirm?(zh?"確認使用青晶":"Confirm jade"):action>=8?(zh?"修復":"Repair"):(zh?"立即製造":"Craft"),true))Make(grid);
        if(feedback.HasValue)
        {
            var result=feedback.Value;
            string message=(zh?StatusZh:StatusEn)[(int)result];
            if(result==CraftResult.Done&&action<=7)message=(zh?"已製造  ":"Made  ")+(action==7&&grid.EchoPlan?(zh?"回聲鎬":"Echo pick"):(zh?Chinese:English)[action-5])+"  ("+batches+(zh?" 批)":" batch(es))");
            GUI.Label(new Rect(246,324,448,32),message,centerBodyStyle);
        }
        GUI.Label(new Rect(14,364,692,28),grid.GaleSpent?ValleyView.RuneText(grid,zh):zh?"挖砂岩與青晶時自動用鎬，耐久歸零就會損壞消失":"Picks auto-equip on stone and jade. They break at zero.",centerBodyStyle);
        GUI.Label(new Rect(14,392,692,28),zh?"製造或修復後，無法撤銷先前的挖掘與放置":"Crafting and repair clear terrain undo history.",centerBodyStyle);
        GUI.Label(new Rect(14,426,692,28),pad?(zh?"X 下一項    LB 加量    A 確定    RB 關閉":"X Next    LB More    A OK    RB Close"):(zh?"上下 選擇    左右 批量    Enter 確定    E 關閉":"Up/Down Select    Left/Right Amount    Enter OK    E Close"),centerBodyStyle);
        GUI.matrix=old;
    }
}
