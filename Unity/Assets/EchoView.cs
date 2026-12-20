using UnityEngine;
using System.IO;
using System.Collections.Generic;
using StarGate.World;

public sealed partial class ValleyView
{
    static readonly Vector3 ChestSpot=new Vector3(ValeGrid.ChestX+.5f,ValeGrid.ChestY,ValeGrid.ChestZ+.5f);
    readonly Transform[] tracks=new Transform[2],stairs=new Transform[7];
    Transform vault,chest,lid,prism,oreFlare,stepGlow;
    Material quartz;
    AudioSource resonance;
    float chargeFlash;
    void PlayPulse(float pitchScale)
    {
        resonance.pitch=pitchScale;
        resonance.Play();
    }
    float nextRing,surge,pingTime,shine;
    int oreKey=-1;
    bool canClaim;
    string RewardPath {get{return Path.Combine(Application.persistentDataPath,sparring?"vale-practice-reward-p1.dat":world.BridgeMap?"vale-strike-reward-p1.dat":"vale-hunt-reward-p1.dat");}}
    string ReadPath()
    {
        if(world.Pack!=null&&File.Exists(RewardPath)&&(!File.Exists(SavePath)||
            File.GetLastWriteTimeUtc(RewardPath)>File.GetLastWriteTimeUtc(SavePath)))return RewardPath;
        if(world.BridgeMap)
        {
            if(!sparring&&!File.Exists(SavePath))
            {
                string manual18=Path.Combine(Application.persistentDataPath,"vale-bridge-p1.dat");
                string auto18=Path.Combine(Application.persistentDataPath,"vale-bridge-reward-p1.dat");
                if(File.Exists(auto18)&&(!File.Exists(manual18)||File.GetLastWriteTimeUtc(auto18)>File.GetLastWriteTimeUtc(manual18)))return auto18;
                if(File.Exists(manual18))return manual18;
            }
            return SavePath;
        }
        if(world.Pack!=null&&!File.Exists(SavePath))
        {
            string manual=Path.Combine(Application.persistentDataPath,"vale-gale-p1.dat");
            string reward=Path.Combine(Application.persistentDataPath,"vale-gale-reward-p1.dat");
            if(File.Exists(reward)&&(!File.Exists(manual)||File.GetLastWriteTimeUtc(reward)>File.GetLastWriteTimeUtc(manual)))return reward;
            if(File.Exists(manual))return manual;
            string old=Path.Combine(Application.persistentDataPath,"vale-echo-p1.dat");
            string auto=Path.Combine(Application.persistentDataPath,"vale-echo-reward-p1.dat");
            if(File.Exists(auto)&&(!File.Exists(old)||File.GetLastWriteTimeUtc(auto)>File.GetLastWriteTimeUtc(old)))return auto;
            if(File.Exists(old))return old;
        }
        foreach(string path in new[]{SavePath,LightingPath,BasinPath,KeeperPath,DiscoveryPath,WorkshopPath,CampPath})
            if(File.Exists(path))return path;
        return LegacyPath;
    }
    static Transform Anchor(string name,Transform parent,Vector3 pos)
    {
        Transform t=new GameObject(name).transform;
        t.SetParent(parent,false);t.localPosition=pos;return t;
    }
    static Transform Torch(Transform parent,Vector3 pos,Color color,float radius,float power)
    {
        Transform t=Anchor("Light",parent,pos);
        Light light=t.gameObject.AddComponent<Light>();
        light.type=LightType.Point;light.color=color;light.range=radius;light.intensity=power;
        light.shadows=LightShadows.None;
        return t;
    }
    void CreateEcho()
    {
        Material basalt=Paint("243040"),wood=Paint("803823");
        quartz=Paint("83FFFF");
        if(quartz.HasProperty("_EmissionColor"))
        {
            quartz.EnableKeyword("_EMISSION");
            quartz.SetColor("_EmissionColor",new Color(.04f,.72f,.88f));
        }
        for(int i=0;i<tracks.Length;i++)
        {
            tracks[i]=Anchor("Inlay",null,new Vector3(22.5f+i,12.04f,17.5f));
            for(int s=-1;s<=1;s+=2)
                Metal(tracks[i],new Vector3(0,0,s*.14f),new Vector3(.52f,.055f,.085f),brass).localRotation=Quaternion.Euler(0,s*32,0);
        }
        vault=Anchor("Echo chamber",null,Vector3.zero);
        for(int i=0;i<7;i++)
        {
            stairs[i]=Anchor("Tread",vault,new Vector3(24.5f+i,11.035f-i,17));
            for(int side=-1;side<=1;side+=2)
            {
                Metal(stairs[i],new Vector3(0,0,side*.83f),new Vector3(.85f,.055f,.10f),quartz);
                Metal(stairs[i],new Vector3(.35f,0,side*.67f),new Vector3(.11f,.055f,.23f),brass);
            }
        }
        for(int s=-1;s<=1;s+=2)
        {
            for(int i=0;i<3;i++)
            {
                Vector3 p=new Vector3(30.4f+i*1.85f,5,17+s*2.7f);
                Metal(vault,p+Vector3.up*2.5f,new Vector3(.36f,5,.36f),basalt);
                for(int j=0;j<3;j++)Metal(vault,p+Vector3.up*(.24f+2.24f*j),new Vector3(.57f,.16f,.57f),brass);
                Metal(vault,p+new Vector3(0,2.15f,-s*.23f),new Vector3(.12f,2.8f,.09f),quartz);
            }
            for(int j=0;j<4;j++)
                Metal(vault,new Vector3(31+j*.83f,5.04f,16.5f+s*.85f),new Vector3(.59f,.05f,.07f),brass);
        }
        // Broken ring set into the rear wall, following the silhouette of the valley arch.
        for(int i=0;i<24;i++)
        {
            if(i==0||i==12)continue;
            var rot=Quaternion.Euler(i*15,0,0);
            var rim=new Vector3(34.89f,7.32f,16.5f)+rot*Vector3.up*1.88f;
            Metal(vault,rim,new Vector3(.2f,.35f,.46f),i%3==0?brass:basalt).localRotation=rot;
            Metal(vault,rim-rot*Vector3.up*.21f,new Vector3(.24f,.066f,.385f),quartz).localRotation=rot;
        }
        for(int i=-1;i<=1;i++)
            Metal(vault,new Vector3(34.72f,8.78f-.15f*Mathf.Abs(i),16.5f+i*.44f),new Vector3(.18f,.28f,.28f),brass).localRotation=Quaternion.Euler(45,0,0);
        resonance=gameObject.AddComponent<AudioSource>();
        resonance.playOnAwake=false;resonance.volume=.28f;
        float[] note=new float[22050];
        for(int i=0;i<note.Length;i++)
        {
            float t=i/22050f;
            note[i]=Mathf.Min(1,t*130)*Mathf.Exp(-5*t)*(.51f*Mathf.Sin(2765*t)+.24f*Mathf.Sin(4147*t)+.15f*Mathf.Sin(5529*t));
        }
        resonance.clip=AudioClip.Create("Resonant ore",note.Length,1,22050,false);
        resonance.clip.SetData(note,0);
        stepGlow=Torch(vault,new Vector3(27,10,17),new Color(.1f,.76f,1),6,2.2f);
        Torch(vault,new Vector3(32,8,17),new Color(1,.6f,.24f),7,3f);
        chest=Anchor("Sealed cache",vault,ChestSpot);
        Metal(chest,Vector3.up*.42f,new Vector3(.9f,.8f,1.4f),wood);
        for(int i=-1;i<=1;i+=2)
            Metal(chest,new Vector3(0,.44f,i*.51f),new Vector3(.96f,.85f,.12f),brass);
        Metal(chest,new Vector3(-.49f,.78f,0),Vector3.one*.24f,quartz);
        lid=Anchor("Hinge",chest,new Vector3(.46f,.85f,0));
        Metal(lid,new Vector3(-.46f,.13f,0),new Vector3(.98f,.29f,1.48f),basalt);
        Metal(lid,new Vector3(-.46f,.28f,0),new Vector3(1,.055f,1.53f),brass);
        prism=Metal(chest,Vector3.up*1.62f,Vector3.one*.39f,quartz);
        oreFlare=Metal(null,Vector3.zero,Vector3.one*.18f,quartz);
        oreFlare.gameObject.SetActive(false);
    }
    void ClearEcho()
    {
        canClaim=false;nextRing=surge=pingTime=shine=chargeFlash=0;resonance.Stop();oreKey=-1;
        EchoFrame(0);
    }
    void OpenStair()
    {
        var dirty=new HashSet<Vector2Int>();
        Mark(dirty,24,16);Mark(dirty,33,16);
        Refresh(dirty);
        surge=1.1f;CancelAction();PlayPulse(.5f);
        Tell("回聲向下，階梯亮了","Echo below! Follow the lit stairs.");
    }
    void EchoPulse(Vector3 source)
    {
        if(!world.EchoPick)return;
        oreKey=world.EchoOre(Mathf.FloorToInt(source.x),Mathf.FloorToInt(source.y),Mathf.FloorToInt(source.z));
        pingTime=3.8f;
    }
    void ClaimChest(string file)
    {
        if(!canClaim)return;
        try
        {
            var result=world.ClaimEcho(file);
            if(result==EchoResult.Full)Tell("請先騰出 4 公斤與青晶空間","Make room for 4 kg of jade");
            if(result!=EchoResult.Claimed)return;
            PlayPulse(1.5f);shine=2.3f;
            Tell("青晶 ×4 · 回聲鎬圖紙 · 已存檔","4 jade + Echo pick plan · Saved");
            until=Time.unscaledTime+5;
            EchoPulse(ChestSpot);
        }
        catch(System.Exception e)
        {
            Debug.LogWarning(e.Message);
            Tell("存檔失敗，寶物仍在箱中","Save failed. Loot remains inside.");
        }
    }
    void EchoFrame(float dt)
    {
        chargeFlash=Mathf.Max(0,chargeFlash-dt);
        bool open=world.VaultOpen;
        vault.gameObject.SetActive(open);
        surge=Mathf.Max(0,surge-dt);shine=Mathf.Max(0,shine-dt);
        pingTime=Mathf.Max(0,pingTime-dt);
        bool pulse=pingTime>0&&world.EchoPick&&oreKey>=0;
        oreFlare.gameObject.SetActive(pulse);
        Vector3 head=actor.transform.position+Vector3.up*EyeHeight;
        if(pulse)
        {
            Vector3 dir=(OrePosition()-head).normalized;
            oreFlare.position=head+dir*.86f;
            oreFlare.localScale=Vector3.one*(.052f+.013f*Mathf.Sin(Time.time*12));
            oreFlare.rotation=Quaternion.Euler(45,Time.time*100,45);
        }
        for(int i=0;i<2;i++)
        {
            byte b=world.Block(22+i,12,17);
            tracks[i].gameObject.SetActive(world.BellExposed&&world.Block(22+i,11,17)!=0&&world.Block(22+i,13,17)==0);
            tracks[i].position=new Vector3(22.5f+i,b==0?12.04f:13.04f,17.5f);
            Material tint=b==2?quartz:b!=0?hot:rang&&Mathf.Sin(Time.time*5-i)>0?glow:brass;
            for(int j=0;j<2;j++)tracks[i].GetChild(j).GetComponent<Renderer>().sharedMaterial=tint;
        }
        canClaim=false;
        if(!open)return;
        bool clear=world.Block(33,5,16)==0&&world.Block(33,6,16)==0;
        chest.gameObject.SetActive(clear);
        float advance=1-surge/1.1f;
        stepGlow.position=new Vector3(24.5f+advance*4,13-advance*4,17);
        for(int i=0;i<7;i++)
            stairs[i].gameObject.SetActive(advance*7>=i&&world.Block(24+i,10-i,16)!=0&&world.Block(24+i,10-i,17)!=0);
        lid.localRotation=Quaternion.Euler(0,0,world.EchoPlan?-105:0);
        prism.gameObject.SetActive(!world.EchoPlan||shine>0);
        prism.localPosition=Vector3.up*(1.65f+.14f*Mathf.Sin(Time.time*2)+(shine>0?2.3f-shine:0));
        prism.localRotation=Quaternion.Euler(45,Time.time*60,45);
        Vector3 lockPoint=ChestSpot+Vector3.up*.85f;
        canClaim=clear&&!world.EchoPlan&&!canRing&&view!=2&&Vector3.Distance(head,lockPoint)<4.4f&&!Physics.Linecast(head,lockPoint,Terrain);
        if(dt>0&&canClaim&&(Input.GetKeyDown(KeyCode.F)||pad.Interact))
        {
            CancelAction();ClaimChest(RewardPath);
        }
    }
    Vector3 OrePosition()
    {
        return new Vector3(ValeGrid.X(oreKey)+.5f,oreKey%32+.5f,ValeGrid.Z(oreKey)+.5f);
    }
    bool EchoHint()
    {
        if(GaleHint())return true;
        var p=actor.transform.position;
        string key=pad.Connected?(chinese?"十字右":"D-right"):"F";
        if(canClaim&&!world.EchoPlan)hud.EventHint(key+(chinese?"   開啟回聲秘匣（自動存檔）":"   Open cache (autosave)"));
        else if(chargeFlash>0)hud.EventHint(chinese?"震盪核心 · 第三擊加速！":"Pulse core · Third dig boosted!");
        else if(pingTime>0&&world.EchoPick)
        {
            if(oreKey<0)hud.EventHint(chinese?"回聲消散 · 附近沒有天然青晶":"No jade echoes nearby");
            else
            {
                Vector3 delta=OrePosition()-p;
                Vector3 local=Quaternion.Euler(0,-yaw,0)*delta;
                float angle=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
                string dir=Mathf.Abs(angle)>135?(chinese?"身後":"behind"):angle>30?(chinese?"右方":"right"):angle< -30?(chinese?"左方":"left"):(chinese?"前方":"ahead");
                hud.EventHint((chinese?"青晶 · ":"Jade · ")+dir+"   "+Mathf.RoundToInt(delta.magnitude)+" m   "+(delta.y<-.5f?(chinese?"下方":"below"):delta.y>1?(chinese?"上方":"above"):""));
            }
        }
        else if(world.EchoPlan&&(p-ChestSpot).sqrMagnitude<30)
            hud.EventHint(world.EchoPick?(chinese?"回聲鎬 · 採礦感應青晶    R 回家":"Echo pick · Mine to locate jade    R Home"):(chinese?"E 製造青晶鎬，自動套用圖紙    R 回家":"Craft a jade pick with E for Echo    R Home"));
        else if(world.VaultOpen&&!world.EchoPlan&&(p-ChestSpot).sqrMagnitude<25&&!chest.gameObject.activeSelf)
            hud.EventHint(chinese?"秘匣被方塊蓋住了，先清開":"Clear the blocks over the cache");
        else if(world.VaultOpen&&!world.EchoPlan&&(p-new Vector3(25,11,17)).sqrMagnitude<36)
            hud.EventHint(chinese?"沿青光下樓，尋找秘匣":"Follow the cyan steps down to the cache");
        else if(!world.VaultOpen&&world.BellExposed&&(p-bell.position).sqrMagnitude<40&&(rang||world.BellDiscovered||world.EchoStones==2))
        {
            if(world.EchoStones==2)hud.EventHint(canRing?key+(chinese?"   敲鐘，讓震波沿刻痕傳導":"   Ring the bell to channel the wave"):(chinese?"回到古鐘旁敲鐘":"Return to the bell"));
            else if((world.Block(22,12,17)!=0&&world.Block(22,12,17)!=2)||(world.Block(23,12,17)!=0&&world.Block(23,12,17)!=2))
                hud.EventHint(chinese?"紅色刻痕上的材料要換成砂岩":"Replace the red marked block with sandstone");
            else hud.EventHint((chinese?"鐘東兩道刻痕各放砂岩，再敲鐘  ":"Place sandstone on both east marks, ring again  ")+world.EchoStones+"/2");
        }
        else return false;
        return true;
    }

    void EchoSetup(bool open)
    {
        world=new ValeGrid(true);
        world.Edit(168,96,120,8,0);
        Reload();view=0;
        EchoMove(new Vector3(19.6f,12.03f,15.9f),63,28);
        PoolFrame(0);RingBell();
        if(!world.BellDiscovered||world.VaultOpen)throw new System.Exception("First bell");
        for(int x=22;x<=23;x++)
            if(!BlockWork.Attach(world,x,11,17,0,1,0,2,false))throw new System.Exception("Echo placement");
        Changed(new Vector3Int(22,12,17));
        PoolFrame(1.3f);
        if(!open)return;
        RingBell();PoolFrame(1.5f);
        if(!world.VaultOpen)throw new System.Exception("Resonance failed");
        EchoMove(new Vector3(30.3f,5.03f,16.54f),90,16);
        PoolFrame(0);
    }
    void EchoMove(Vector3 p,float angle,float down)
    {
        actor.enabled=false;actor.transform.position=p;actor.enabled=true;
        yaw=angle;pitch=down;PositionCamera();Physics.SyncTransforms();
    }
    void TestEcho()
    {
        EchoSetup(true);
        if(!canClaim||!chest.gameObject.activeInHierarchy)throw new System.Exception("Chest unreachable");
        for(int i=0;i<8;i++)
        {
            RaycastHit hit;
            if(!Physics.Raycast(new Vector3(24.5f+i,Mathf.Max(11-i,5)+2,16.5f),Vector3.down,out hit,3,Terrain)||
                Mathf.Abs(hit.point.y-ValeGrid.StepTop(24+i))>.05f)throw new System.Exception("Step "+i);
        }
        // Walk the actual controller along the unblocked side, with normal gravity.
        EchoMove(new Vector3(23.25f,12.04f,16.5f),90,24);
        float speed=0;
        for(int f=0;f<155;f++)
        {
            speed=actor.isGrounded?-2f:Mathf.Max(-35,speed-20f/60);
            actor.Move(new Vector3(f<98?5:0,speed,0)/60f);
        }
        PoolFrame(0);
        if(!canClaim||!actor.isGrounded||Mathf.Abs(actor.transform.position.y-5)>.2f)
            throw new System.Exception("Stair descent "+actor.transform.position);
        string tmp=Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid().ToString("N")+".dat");
        try
        {
            ClaimChest(tmp);PoolFrame(0);
            if(!world.EchoPlan||canClaim||!ValeGrid.Load(tmp).EchoPlan)throw new System.Exception("Reward");
            if(world.Craft(7,1,true)!=CraftResult.Done)throw new System.Exception("Pick");
            EchoPulse(ChestSpot);PoolFrame(0);
            if(!oreFlare.gameObject.activeSelf)throw new System.Exception("No ore signal");
        }
        finally{File.Delete(tmp);}
        Debug.Log("ECHO_PASS re-ring, collision, walk, chest, reload, ore");
    }
}
