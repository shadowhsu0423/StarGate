using UnityEngine;
using StarGate.World;
using System.IO;

public sealed partial class ValleyView
{
    Transform crossing,wagon,loadOre,fireBox,outputGem,heldBlock;
    Material[] samples;
    readonly Transform[] trackBoards=new Transform[6];
    CartState cartState;
    bool atForge,aimBridge;
    float waitBridge;
    static readonly Vector3 Anvil=new Vector3(16.5f,13.35f,1.98f);

    void CreateBridge()
    {
        crossing=Anchor("Foundry crossing",null,Vector3.zero);
        wagon=Anchor("Single ore cart",crossing,Vector3.zero);
        var iron=Paint("303042");var copper=Paint("AE5532");
        samples=new[]{iron,Paint("865731"),Paint("D4A358"),Paint("934325"),quartz};
        heldBlock=Metal(eye.transform,new Vector3(.385f,-.207f,.52f),Vector3.one*.126f,samples[3]);
        if(world.BridgeMap)eye.fieldOfView=82;
        for(int i=0;i<6;i++)
        {
            var plank=trackBoards[i]=Anchor("Sleepers",crossing,new Vector3(16.5f,12.012f,i+2.5f));
            for(int j=-1;j<=1;j++)
            {
                Metal(plank,new Vector3(0,0,j*.33f),new Vector3(.996f,.024f,.305f),j==0?copper:samples[3]);
                for(int side=-1;side<=1;side+=2)
                    Metal(plank,new Vector3(side*.403f,.019f,j*.33f),new Vector3(.054f,.022f,.054f),brass);
            }
            for(int side=-1;side<=1;side+=2)
                Metal(plank,new Vector3(side*.32f,.026f,0),new Vector3(.046f,.039f,.992f),iron);
        }
        for(int i=-1;i<=1;i+=2)
        {
            Metal(heldBlock,new Vector3(0,i*.165f,-.503f),new Vector3(.98f,.035f,.02f),iron);
            Metal(heldBlock,new Vector3(i*.5f,i*.165f,0),new Vector3(.022f,.035f,.99f),iron);
        }
        var bumper=wagon.gameObject.AddComponent<BoxCollider>();
        bumper.center=Vector3.up*.51f;bumper.size=new Vector3(.85f,1,.78f);
        Metal(wagon,Vector3.up*.48f,new Vector3(.78f,.48f,.72f),iron);
        Metal(wagon,Vector3.up*.73f,new Vector3(.9f,.12f,.83f),brass);
        loadOre=Anchor("Raw ore",wagon,Vector3.up*.81f);
        for(int i=-1;i<=1;i++)
            Metal(loadOre,new Vector3(i*.21f,i==0?.09f:0,i*.08f),Vector3.one*.29f,quartz).localRotation=Quaternion.Euler(40,20+i*45,35);
        for(int i=-1;i<=1;i+=2)
        {
            for(int j=-1;j<=1;j+=2)
            {
                Metal(wagon,new Vector3(i*.4f,.19f,j*.22f),new Vector3(.12f,.27f,.27f),copper).localRotation=Quaternion.Euler(45,0,0);
                Metal(wagon,new Vector3(i*.3f,.48f,j*.38f),new Vector3(.07f,.5f,.055f),brass);
            }
        }
        Transform kiln=Anchor("Kiln",crossing,new Vector3(16.5f,12,1.2f));
        Metal(kiln,Vector3.up*.9f,new Vector3(1.82f,1.8f,1.15f),iron);
        Metal(kiln,Vector3.up*2.3f,new Vector3(.79f,1.22f,.81f),copper);
        Metal(kiln,Vector3.up*2.9f,new Vector3(.94f,.21f,.97f),iron);
        for(int i=-1;i<=1;i+=2)
        {
            Metal(kiln,new Vector3(.78f*i,.92f,.55f),new Vector3(.26f,1.84f,.31f),copper);
            Metal(kiln,new Vector3(0,.92f+i*.72f,.57f),new Vector3(1.92f,.14f,.24f),brass);
        }
        fireBox=Anchor("Fire",kiln,new Vector3(0,.82f,.61f));
        Metal(fireBox,Vector3.zero,new Vector3(1.22f,1,.06f),hot);
        Torch(fireBox,Vector3.forward*.7f,new Color(1,.35f,.09f),4,4);
        outputGem=Metal(crossing,Anvil,Vector3.one*.47f,quartz);
        for(int i=-2;i<=2;i++)
            Metal(kiln,new Vector3(i*.226f,.71f,.65f),new Vector3(.068f,.86f,.05f),copper);
        for(int i=-1;i<=1;i+=2)
        {
            Metal(kiln,new Vector3(i*.78f,1.94f,0),new Vector3(.34f,.43f,1.28f),iron);
            Metal(kiln,new Vector3(i*.78f,1.93f,.66f),Vector3.one*.18f,brass).localRotation=Quaternion.Euler(0,0,45);
        }
        var kilnBox=kiln.gameObject.AddComponent<BoxCollider>();
        kilnBox.center=Vector3.up*.9f;kilnBox.size=new Vector3(1.8f,1.8f,1.15f);
    }
    void RefreshBoards()
    {
        for(int i=0;i<6;i++)
            trackBoards[i].gameObject.SetActive(world.Block(16,11,i+2)==3&&world.Block(16,12,i+2)==0);
    }
    void ResetBridge()
    {
        crossing.gameObject.SetActive(world.BridgeMap);
        atForge=aimBridge=false;waitBridge=0;heldBlock.gameObject.SetActive(false);
        if(!world.BridgeMap)return;
        RefreshBoards();
        wagon.position=new Vector3(16.5f,12,world.CartZ);
        loadOre.gameObject.SetActive(!world.Arrived);
        outputGem.gameObject.SetActive(world.Arrived&&!world.CargoTaken);
        fireBox.gameObject.SetActive(world.Arrived);
        cartState=world.AdvanceCart(0,0,0,0);
    }
    bool NearBridge()
    {
        var p=actor.transform.position;
        return world.BridgeMap&&!world.CargoTaken&&Mathf.Abs(p.x-16.5f)<5&&p.z>=0&&p.z<10&&p.y>9&&p.y<16;
    }
    void BridgeFrame(float dt)
    {
        if(!world.BridgeMap)return;
        Vector3 p=actor.transform.position,head=p+Vector3.up*EyeHeight;
        CartState previous=cartState;
        cartState=world.AdvanceCart(dt,p.x,p.y,p.z);
        RefreshBoards();
        wagon.position=new Vector3(16.5f,12,world.CartZ);
        loadOre.gameObject.SetActive(!world.Arrived);
        fireBox.gameObject.SetActive(world.Arrived);
        outputGem.gameObject.SetActive(world.Arrived&&!world.CargoTaken);
        outputGem.rotation=Quaternion.Euler(45,Time.time*90,45);
        if(previous!=cartState&&NearBridge()&&dt>0)PlayPulse(world.Arrived?1.75f:cartState==CartState.Moving?1.1f:.65f);
        atForge=view!=2&&world.Arrived&&!world.CargoTaken&&Vector3.Distance(head,Anvil)<4.3f&&
            Vector3.Dot(eye.transform.forward,(Anvil-head).normalized)>.55f&&!Physics.Linecast(head,Anvil,Terrain);
        if(dt>0&&atForge&&(Input.GetKeyDown(KeyCode.F)||pad.Interact))
        {
            try
            {
                if(world.TakeCargo(RewardPath))
                {
                    outputGem.gameObject.SetActive(false);atForge=false;PlayPulse(1.55f);
                    Tell(pad.Connected?"青晶 +1 · RB 製造":"青晶 +1 · E 製造",pad.Connected?"Jade +1 · RB Craft":"Jade +1 · E Craft");
                }
                else Tell("背包已滿，青晶會留在爐邊","Pack full. Jade stays here.");
            }
            catch(System.Exception ex){Debug.LogWarning(ex.Message);Tell("未能儲存，請再領取","Save failed. Try again.");}
        }
        RaycastHit hit;Vector3Int a,n;
        aimBridge=view!=2&&cartState==CartState.Gap&&Pick(new Ray(eye.transform.position,eye.transform.forward),head,out hit,out a,out n)
            &&(a+n)==new Vector3Int(16,11,5);
        bool show=NearBridge()&&view==0&&world.Pack.Count(material)>0&&!world.Arrived;
        heldBlock.gameObject.SetActive(show);
        if(show)
        {
            for(int i=0;i<heldBlock.childCount;i++)heldBlock.GetChild(i).gameObject.SetActive(material==3);
            heldBlock.GetComponent<Renderer>().sharedMaterial=samples[material];
            heldBlock.localRotation=Quaternion.Euler(aimBridge?28:8,36,0);
        }
        waitBridge=NearBridge()?waitBridge+dt:0;
    }
    bool BridgeHint()
    {
        if(!NearBridge()||view==2)return false;
        string label="";
        if(wasMining||currentHand==HandAction.Windup||currentHand==HandAction.Tap)
            label=wasMining?(chinese?"挖掘中 · 放開停止":"Digging · Release to stop"):(pad.Connected?(chinese?"按住 RT 挖掘":"Hold RT to dig"):(chinese?"按住左鍵挖掘":"Hold LMB to dig"));
        else if(atForge)label=(pad.Connected?(chinese?"十字右":"D-right"):"F")+(chinese?"　取出青晶":"  Take jade");
        else if(world.Arrived)label=chinese?"爐火亮了，靠近爐子取青晶":"The kiln is lit. Approach it for jade.";
        else if(cartState==CartState.Player)label=chinese?"讓出車道，礦車就能通過":"Step off the track to let the cart pass";
        else if(cartState==CartState.Obstacle)label=chinese?"車道被擋住了，移開障礙物":"Clear the cart track";
        else if(cartState==CartState.Gap)
        {
            if(aimBridge&&world.Pack.Count(material)>0)
                label=(pad.Connected?"LT":chinese?"右鍵":"RMB")+(chinese?"　放上":"  Place ")+Label();
            else if(world.Pack.Count(material)==0)label=pad.Connected?(chinese?"X　換材料":"X  Change material"):(chinese?"滾輪　換材料":"Wheel  Change material");
            else if(waitBridge>4)label=world.Block(16,11,5)==0?
                (chinese?"看向缺口對面的木板側面":"Aim at the far edge of the gap"):
                (chinese?"礦車前方的路斷了":"There is a gap in the track");
        }
        if(label.Length>0)hud.EventHint(label);
        return true;
    }
    void TestBridge()
    {
        world=new ValeGrid(true,true);view=0;material=3;yaw=180;pitch=38.5f;
        Reload();PositionCamera();Physics.SyncTransforms();BridgeFrame(0);
        if(!aimBridge)throw new System.Exception("Bridge aim "+actor.transform.position+" "+eye.transform.forward);
        var head=actor.transform.position+Vector3.up*EyeHeight;
        Act(new Ray(eye.transform.position,eye.transform.forward),head,false,true,.04f);
        CancelAction();
        if(world.Block(16,11,5)!=3||world.Pack.Count(3)!=1)throw new System.Exception("Place plank");
        EchoMove(new Vector3(16.5f,12.03f,6.25f),180,30);
        for(int i=0;i<15;i++)BridgeFrame(.05f);
        if(cartState!=CartState.Player)throw new System.Exception("Cart brake "+cartState);
        EchoMove(new Vector3(16.5f,12.03f,8.5f),180,38.5f);
        for(int i=0;i<95;i++)BridgeFrame(.05f);
        if(!world.Arrived||!outputGem.gameObject.activeSelf)throw new System.Exception("Delivery "+cartState);
        EchoMove(new Vector3(16.5f,12.03f,4.5f),180,24);BridgeFrame(0);
        if(!atForge)throw new System.Exception("Kiln interaction");
        Debug.Log("BRIDGE_PASS initial aim, place, cart, kiln");
    }
}
