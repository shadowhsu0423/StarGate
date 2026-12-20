using UnityEngine;
using StarGate.World;

public sealed partial class ValleyView
{
    static readonly Vector3 Forge=new Vector3(ValeGrid.ForgeX+.5f,ValeGrid.ForgeY,ValeGrid.ForgeZ+.5f);
    Transform workshop,carrier,cloak,trim,clasp;
    readonly Transform[] lanterns=new Transform[LampOrder.Target],guides=new Transform[3];
    float lampTime;
    int selection,shown;
    bool orderOpen;
    const float Interval=.26f;

    void CreateLighting()
    {
        var dark=Paint("303140");var copper=Paint("B35A29");
        var gold=Paint("F5B94F");var core=Paint("FFEC8A");
        workshop=new GameObject("Foundry").transform;
        for(int side=0;side<=4;side+=4)
        {
            var origin=Forge+Vector3.right*side;
            Metal(workshop,origin+Vector3.up*.5f,new Vector3(.74f,1,.74f),dark);
            for(int i=0;i<3;i++)
                Metal(workshop,origin+Vector3.up*(.12f+i*.42f),new Vector3(.94f,.12f,.94f),copper);
            Metal(workshop,origin+Vector3.up*.75f,new Vector3(.78f,.19f,.78f),gold);
            if(side!=0)continue;
            for(int i=-1;i<=1;i+=2)
                Metal(workshop,origin+new Vector3(0,1.65f,.4f*i),new Vector3(.18f,1.45f,.18f),copper);
            Metal(workshop,origin+Vector3.up*2.35f,new Vector3(.55f,.19f,1.2f),gold);
            Metal(workshop,origin+Vector3.up*1.95f,Vector3.one*.38f,core).localRotation=Quaternion.Euler(45,0,45);
        }
        for(int i=0;i<3;i++)
            guides[i]=Metal(workshop,Forge+new Vector3(1+i,.025f,0),new Vector3(.7f,.04f,.17f),gold);
        carrier=Metal(workshop,Forge,Vector3.one*.55f,dark);
        Metal(carrier,Vector3.up*.3f,new Vector3(1.1f,.62f,1.1f),core);
        for(int i=0;i<lanterns.Length;i++)
        {
            var post=new GameObject("Lantern").transform;
            post.SetParent(workshop,false);
            Metal(post,Vector3.up*.81f,new Vector3(.14f,1.62f,.14f),dark);
            Metal(post,Vector3.up*.16f,new Vector3(.42f,.32f,.42f),copper);
            Metal(post,Vector3.up*1.8f,new Vector3(.39f,.54f,.39f),core);
            Metal(post,Vector3.up*2.12f,new Vector3(.64f,.13f,.64f),copper);
            Metal(post,Vector3.up*2.24f,new Vector3(.29f,.13f,.29f),gold);
            lanterns[i]=post;
        }
        cloak=new GameObject("Wayfarer").transform;
        cloak.SetParent(actor.transform,false);
        Metal(cloak,new Vector3(0,1.45f,-.52f),new Vector3(.96f,1.84f,.09f),Paint("611A33")).localRotation=Quaternion.Euler(10,0,0);
        trim=Metal(cloak,new Vector3(0,.6f,-.68f),new Vector3(.98f,.14f,.12f),gold);
        clasp=Metal(cloak,new Vector3(0,2.12f,-.47f),Vector3.one*.25f,Paint("29DCD6"));
    }
    void ResetLighting()
    {
        lampTime=0;shown=-1;
        workshop.gameObject.SetActive(world.Pack!=null);
        UpdateLighting();
    }
    void UpdateLighting()
    {
        cloak.gameObject.SetActive(world.HasCloak&&avatar.activeSelf);
        if(world.HasCloak)
        {
            cloak.localRotation=Quaternion.Euler(0,yaw,0);
            trim.gameObject.SetActive(world.Lamps.Complete);
            clasp.gameObject.SetActive(world.Guard.Won);
        }
        if(world.Pack==null)return;
        var o=world.Lamps;
        carrier.gameObject.SetActive(o.Pending>0);
        carrier.position=Forge+new Vector3(o.Step,1.31f,0);
        if(shown==o.Delivered)return;
        shown=o.Delivered;
        for(int i=0;i<3;i++)
            guides[i].gameObject.SetActive(!world.RoadTile(20+i)&&world.Block(20+i,12,8)==0);
        for(int i=0;i<lanterns.Length;i++)
        {
            int x=i%2==0?14:18,z=10+i/2*3,y=31;
            while(y>0&&world.Block(x,y,z)==0)y--;
            lanterns[i].position=new Vector3(x+.5f,y+1,z+.5f);
            lanterns[i].gameObject.SetActive(i<shown);
        }
    }
    bool AtForge()
    {
        if(world.Pack==null||world.Guard.Active||view==2||canRing)return false;
        Vector3 head=actor.transform.position+Vector3.up*EyeHeight;
        Vector3 point=Forge+Vector3.up*1.8f;
        return Vector3.Distance(head,point)<3.85f&&!Physics.Linecast(head,point,Terrain);
    }
    void LampFrame(float dt)
    {
        var o=world.Lamps;
        if(o.Started&&!o.Paused&&!o.Complete)
        {
            lampTime+=dt;
            while(lampTime>=Interval&&!o.Complete)
            {
                lampTime-=Interval;
                world.TickLamps();
                if(o.Complete)Tell("20 盞送達！旅人披風添上金邊","20 delivered! Cloak trimmed in gold");
            }
        }
        UpdateLighting();
        if(AtForge()&&(Input.GetKeyDown(KeyCode.F)||pad.Interact))
        {
            CancelAction();orderOpen=true;selection=0;Cursor.lockState=CursorLockMode.None;
        }
    }
    void OrderInput()
    {
        if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.F)||pad.Interact||pad.Pause)OrderAction(4);
        else if(Input.GetKeyDown(KeyCode.UpArrow))selection=(selection+4)%5;
        else if(Input.GetKeyDown(KeyCode.DownArrow)||pad.Build)selection=(selection+1)%5;
        else if(Input.GetKeyDown(KeyCode.Return)||pad.Confirm)OrderAction(selection);
    }
    void OrderAction(int index)
    {
        var o=world.Lamps;
        if(index==0&&o.Toggle())index=4;
        if(index==1)world.SupplyLamps(world.SupplyCost);
        if(index==2||index==3)o.MoveStock(index==2);
        if(index==4)
        {
            orderOpen=false;releaseButtons=true;Cursor.lockState=CursorLockMode.Locked;
        }
        UpdateLighting();
    }
    string LampStatus()
    {
        var o=world.Lamps;
        if(o.Complete)return chinese?"已結單 · 旅人披風獲得金邊":"Complete · Gold trim earned";
        if(!o.Started)return chinese?"路燈工坊 · 自選委託":"Lantern works · Optional job";
        if(o.Paused)return chinese?"停機中，開啟工單繼續":"Paused · Reopen to resume";
        if(o.Held>0&&o.Pending==0)return chinese?"暫停後歸還保管的燈":"Pause to return held lamps";
        if(world.RoadGaps>0)return chinese?"銅台間補滿三格，上方留空":"Fill 3 gaps, keep tops clear";
        if(o.Pending==0&&o.Stone<2)return chinese?"缺料，請補砂岩":"Out of stone · Restock";
        return chinese?"運送中":"In transit";
    }
    bool DrawLampHint()
    {
        if(!AtForge())return false;
        var o=world.Lamps;
        string key=pad.Connected?(chinese?"十字右":"D-right"):"F";
        hud.EventHint(key+"   "+LampStatus()+(o.Started?"    "+o.Delivered+"/20":""));
        return true;
    }

    void LampPreview(int ticks)
    {
        world=new ValeGrid(true);
        for(int x=20;x<=22;x++)world.Edit(x*8,96,64,8,2);
        world.Lamps.Toggle();
        for(int i=0;i<ticks;i++)world.TickLamps();
        Reload();
        actor.enabled=false;actor.transform.position=new Vector3(19,12.02f,5.2f);actor.enabled=true;
        view=0;yaw=34;pitch=18;PositionCamera();UpdateLighting();
    }
    void TestLighting()
    {
        LampPreview(14);
        if(!AtForge()||world.Lamps.Delivered!=3||!lanterns[2].gameObject.activeSelf||lanterns[3].gameObject.activeSelf)
            throw new System.Exception("Lamp arrival");
        world.Edit(168,96,64,8,0);
        LampFrame(.32f);
        if(world.Lamps.Step!=2||!carrier.gameObject.activeSelf)throw new System.Exception("Lost cargo");
        world.Undo();LampFrame(.6f);
        if(world.Lamps.Delivered!=4)throw new System.Exception("Road repair");
        Debug.Log("LIGHT_PASS station, road cut, cargo, repair");
    }
}

public sealed partial class TrialHud
{
    public int DrawOrder(ValeGrid grid,string status,bool zh,bool pad,int focus)
    {
        EnsureInit();
        float scale=Mathf.Min(Screen.width/800f,Screen.height/540f,1.5f);
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-scale*720)/2,(Screen.height-scale*468)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
        DrawPanel(new Rect(0,0,720,468));
        DrawPanel(new Rect(0,0,720,468));
        var o=grid.Lamps;
        GUI.Label(new Rect(10,14,700,34),(zh?"谷道照明    ":"Valley lights    ")+o.Delivered+" / 20",centerTitleStyle);
        GUI.Label(new Rect(10,54,700,24),status,centerBodyStyle);
        GUI.Label(new Rect(10,86,700,24),zh?"兩座銅台間放三格方塊，上方留空。送達 20 盞獲得旅人披風。":"Place three blocks between the stands. Deliver 20 for the cloak.",centerBodyStyle);
        GUI.Label(new Rect(10,116,700,24),string.Format(zh?"每盞耗 2 砂岩、1 赤木     工坊餘料   砂岩 {0}    赤木 {1}     背包砂岩 {2}":"Each costs 2 stone + 1 wood     Stock {0} stone / {1} wood     Pack {2} stone",o.Stone,o.Wood,grid.Pack.Count(2)),centerBodyStyle);
        GUI.Label(new Rect(10,146,700,24),string.Format(zh?"製成 {0}     待送 {1}/5（含在途）    暫領 {2}      路面缺口或阻塞 {3}":"Made {0}    Queued {1}/5 incl. transit    Held {2}    Road issues {3}",o.Produced,o.Pending,o.Held,grid.RoadGaps),centerBodyStyle);
        int cost=grid.SupplyCost;
        string[] labels=zh?new[]{"接單開工","投入砂岩 × "+cost,"暫領 1 盞","歸還 1 盞","關閉"}:
            new[]{"Start order","Spend "+cost+" stone","Hold 1 lamp","Return 1 lamp","Close"};
        if(o.Started)labels[0]=o.Paused?(zh?"復工":"Resume"):(zh?"暫停工單":"Pause");
        bool[] enabled={!o.Complete,cost>0,o.Paused&&o.Stored>0,o.Paused&&o.Held>0&&o.Pending<5,true};
        int click=-1;
        for(int i=0;i<5;i++)
        {
            var box=new Rect(i==4?198:30+i%2*336,187+i/2*53,324,45);
            if(enabled[i]){if(Button(box,labels[i],focus==i))click=i;}
            else GUI.Label(box,i==1?(zh?"無需或無法補料":"No restock available"):i==0?(zh?"已完成":"Complete"):labels[i]+"  —",centerBodyStyle);
        }
        GUI.Label(new Rect(10,352,700,26),zh?"工坊備妥前 15 盞。補料會扣除顯示數量並清除挖填撤銷紀錄。":"Stock covers 15 lamps. Restocking spends stone and clears undo.",centerBodyStyle);
        GUI.Label(new Rect(10,383,700,26),zh?"暫停可暫領或歸還庫存，暫領品由工單保管。關閉面板後運轉。":"Pause to hold or return stored lamps. Close the panel to run.",centerBodyStyle);
        GUI.Label(new Rect(10,423,700,26),pad?(zh?"X 選擇    A 確定    十字右 關閉":"X Select   A OK   D-right Close"):(zh?"上下 選擇    Enter 確定    F 關閉":"Up/Down Select   Enter OK   F Close"),centerBodyStyle);
        GUI.matrix=old;
        return click;
    }
}
