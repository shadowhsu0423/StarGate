using UnityEngine;
using StarGate.World;

public sealed partial class ValleyView
{
    Transform beam,contactDot,grooves,pier,bell,calf;
    readonly Transform[] marks=new Transform[3],water=new Transform[9],legs=new Transform[4];
    Material brass,glow;
    TracePath currentTrace;
    AudioSource chime;
    float waterLevel,journey;
    bool rang,canRing;

    void CreateEvents()
    {
        brass=Paint("DDA14F");glow=Paint("FFE298");
        beam=Metal(null,Vector3.zero,Vector3.one,hot);
        contactDot=Metal(null,Vector3.zero,Vector3.one*.14f,glow);
        grooves=new GameObject("Resonance channel").transform;
        for(int i=0;i<3;i++)
        {
            marks[i]=new GameObject("Rune").transform;
            marks[i].SetParent(grooves,false);
            marks[i].position=new Vector3(10.5f,12.035f,15.5f-i);
            for(int side=-1;side<=1;side+=2)
                Metal(marks[i],new Vector3(side*.14f,0,0),new Vector3(.1f,.04f,.52f),brass).localRotation=Quaternion.Euler(0,side*36,0);
        }
        HideSignals();
        Material pool=Paint("15848C"),rim=Paint("59D3C6"),iron=Paint("413E46");
        for(int i=0;i<9;i++)
        {
            water[i]=Metal(null,new Vector3(20.5f+i%3,12,16.5f+i/3),new Vector3(1,.1f,1),pool);
            Metal(water[i],new Vector3((i%2-.5f)*.31f,.53f,i%3*.21f-.22f),new Vector3(.48f,.045f,.035f),rim);
            for(int side=-1;side<=1;side+=2)
            {
                if(i%3==1+side)Metal(water[i],new Vector3(side*.48f,0,0),new Vector3(.05f,1.08f,1),iron);
                if(i/3==1+side)Metal(water[i],new Vector3(0,0,side*.48f),new Vector3(1,1.08f,.05f),iron);
            }
        }
        pier=Metal(null,new Vector3(21.5f,12.5f,15.5f),new Vector3(1.02f,.16f,1.02f),brass);
        bell=new GameObject("Tide bell").transform;
        bell.position=new Vector3(21.5f,12,17.5f);
        for(int i=0;i<4;i++)
        {
            float span=.8f-.12f*i;
            var tier=Metal(bell,Vector3.up*(.115f+i*.195f),new Vector3(span,.2f,span),i==1?iron:brass);
            tier.localRotation=Quaternion.Euler(0,45,0);
        }
        Metal(bell,Vector3.up*.87f,Vector3.one*.17f,glow);
        calf=new GameObject("Quartz fawn").transform;
        Material hide=Paint("B26A45");
        Metal(calf,new Vector3(0,.52f,0),new Vector3(.43f,.4f,.75f),hide);
        Metal(calf,new Vector3(0,.79f,.33f),new Vector3(.4f,.36f,.4f),brass);
        for(int s=-1;s<=1;s+=2)
        {
            Metal(calf,new Vector3(.13f*s,.81f,.54f),new Vector3(.065f,.09f,.05f),iron);
            Metal(calf,new Vector3(.16f*s,1.04f,.28f),new Vector3(.1f,.34f,.1f),cold).localRotation=Quaternion.Euler(25,0,-30*s);
        }
        for(int i=0;i<4;i++)legs[i]=Metal(calf,new Vector3(i%2==0?-.14f:.14f,.21f,i<2?-.24f:.24f),new Vector3(.1f,.42f,.115f),iron);
        for(int i=0;i<3;i++)Metal(calf,new Vector3(0,.78f,-.28f+i*.16f),new Vector3(.13f,.3f,.13f),cold).localRotation=Quaternion.Euler(-28,45,0);
        chime=bell.gameObject.AddComponent<AudioSource>();
        float[] wave=new float[44100];
        for(int i=0;i<wave.Length;i++)
        {
            float t=i/22050f;
            wave[i]=(.45f*Mathf.Sin(2073*t)+.19f*Mathf.Sin(4181*t)+.12f*Mathf.Sin(6327*t))*Mathf.Exp(-2.8f*t)*Mathf.Min(1,t*160);
        }
        chime.clip=AudioClip.Create("Bronze",wave.Length,1,22050,false);
        chime.clip.SetData(wave,0);chime.volume=.38f;chime.playOnAwake=false;
    }
    void HideSignals()
    {
        if(beam==null)return;
        beam.gameObject.SetActive(false);contactDot.gameObject.SetActive(false);
        grooves.gameObject.SetActive(false);currentTrace=TracePath.Outside;
    }
    void ShowSignals(Quarry guard,TracePath trace,Vector3 end)
    {
        currentTrace=guard.Warning?trace:TracePath.Outside;
        var line=end-Sentinel;
        bool show=guard.Warning&&line.sqrMagnitude>.001f;
        beam.gameObject.SetActive(show);contactDot.gameObject.SetActive(show);
        if(show)
        {
            beam.position=(Sentinel+end)*.5f;
            beam.rotation=Quaternion.LookRotation(line);
            beam.localScale=new Vector3(.033f,.033f,line.magnitude);
            contactDot.position=end;
        }
        grooves.gameObject.SetActive(!guard.Won);
        bool conducting=true;
        for(int i=0;i<3;i++)
        {
            var m=marks[i];
            bool present=world.Block(10,11,15-i)!=0;
            m.gameObject.SetActive(present&&world.Block(10,12,15-i)==0);
            conducting&=present;
            bool reverse=trace==TracePath.Return||guard.Reflected||(trace==TracePath.Outside&&world.Block(10,11,15-i)==2);
            m.localRotation=Quaternion.Euler(0,reverse?180:0,0);
            bool lit=conducting&&guard.Warning&&trace!=TracePath.Outside&&guard.Elapsed*3/Quarry.Windup==(reverse?2-i:i);
            for(int j=0;j<2;j++)m.GetChild(j).GetComponent<Renderer>().sharedMaterial=lit?glow:reverse?cold:brass;
        }
    }
    void ResetPool()
    {
        rang=canRing=false;journey=0;
        waterLevel=world.Dammed?1:0;
        PoolFrame(0);
    }
    void RingBell()
    {
        if(nextRing>0||!canRing||!world.BellExposed)return;
        nextRing=.75f;
        chime.Play();rang=true;
        var result=world.RingVault();
        if(result==EchoResult.Opened)OpenStair();
        else if(result==EchoResult.BedInWay)Tell("階梯下有床，請先收床","Pack the bed above the stair first");
        else if(result==EchoResult.Locked)Tell("留意晶獸與鐘東兩道刻痕","Watch the fawn and two east marks");
        else Tell("熟悉的鐘聲再次響起","The familiar chime returns.");
        EchoPulse(bell.position);
    }
    void PoolFrame(float dt)
    {
        nextRing=Mathf.Max(0,nextRing-dt);
        bool gather=world.Pack!=null;
        bool full=world.Dammed;
        waterLevel=Mathf.MoveTowards(waterLevel,full?1:0,dt*.85f);
        for(int i=0;i<9;i++)
        {
            int x=20+i%3,z=16+i/3;
            var tile=water[i];
            tile.gameObject.SetActive(gather&&waterLevel>.025f&&world.Block(x,11,z)!=0&&world.Block(x,12,z)==0);
            tile.localScale=new Vector3(1,waterLevel,1);
            tile.position=new Vector3(x+.5f,12+waterLevel*.5f,z+.5f);
        }
        pier.gameObject.SetActive(gather&&full);
        bell.gameObject.SetActive(world.BellExposed);
        Vector3 focus=bell.position+Vector3.up*.55f;
        Vector3 head=actor.transform.position+Vector3.up*EyeHeight;
        canRing=world.BellExposed&&waterLevel<.05f&&Vector3.Distance(head,focus)<Reach&&!Physics.Linecast(head,focus,Terrain);
        if(dt>0&&canRing&&(Input.GetKeyDown(KeyCode.F)||pad.Interact))RingBell();
        if(!world.BellExposed){rang=false;journey=0;}
        EchoFrame(dt);
        bool path=rang;
        for(int x=18;path&&x<=20;x++)
            path=world.Block(x,11,17)!=0&&world.Block(x,12,17)==0&&world.Block(x,13,17)==0;
        calf.gameObject.SetActive(path);
        if(path)
        {
            journey=Mathf.Min(1,journey+dt*.45f);
            calf.position=new Vector3(20.5f-2*journey,12.02f,17.5f);
            calf.rotation=Quaternion.Euler(0,-90,0);
            float stride=journey<1?Mathf.Sin(journey*25)*26:0;
            for(int i=0;i<4;i++)legs[i].localRotation=Quaternion.Euler(i==0||i==3?stride:-stride,0,0);
        }
    }
    void DrawEventHint()
    {
        if(world.Pack==null)return;
        if(world.Guard.Active)
        {
            if(world.Guard.Reflected)
            {
                string seconds=((Quarry.ReflectedOpen-world.Guard.Elapsed)/1000f).ToString("0.0");
                hud.EventHint((chinese?"回震破防！瞄準青核反擊  ":"Guard broken! Strike cyan core  ")+seconds+" s");
            }
            else if(currentTrace==TracePath.Live)hud.EventHint(chinese?"挖斷地面金色刻痕，阻斷震波":"Dig through a gold chevron to cut the wave");
            else if(currentTrace==TracePath.Cut)hud.EventHint(chinese?"用砂岩補好刻痕，讓震波折返":"Fill the cut with sandstone to reflect the wave");
            return;
        }
        if(EchoHint())return;
        if((actor.transform.position-pier.position).sqrMagnitude>42)return;
        if(world.Dammed&&world.Block(21,12,15)==3)hud.EventHint(chinese?"銅箍下刻著「去木，聽鐘」":"Bronze inscription • Remove the timber to hear the bell");
        else if(world.Dammed)hud.EventHint(chinese?"打開銅箍上的水閘":"Remove the banded sluice block");
        else if(canRing&&!rang)hud.EventHint((pad.Connected?(chinese?"十字右":"D-right"):"F")+(chinese?"   敲響古鐘":"  Ring the bell"));
        else if(rang&&!calf.gameObject.activeSelf)hud.EventHint(chinese?"鐘西側需要三格平坦的通道":"Clear a level path west of the bell");
        else if(rang&&journey>=1&&world.Block(18,9,17)==4)hud.EventHint(chinese?"晶獸停下的地方，地下傳來共鳴":"The ground hums beneath the fawn");
    }
    void TestSignals()
    {
        if(beam.gameObject.activeSelf)throw new System.Exception("Lingering beam");
        var saved=world;world=new ValeGrid(true);
        world.Edit(96,104,112,8,0);world.Edit(96,96,112,8,0);
        Reload();MoveToKeeper();GuardFrame(.05f);
        if(!beam.gameObject.activeSelf||currentTrace!=TracePath.Live)throw new System.Exception("Scan");
        world.Edit(80,88,112,8,0);GuardFrame(.05f);
        if(currentTrace!=TracePath.Cut)throw new System.Exception("Cut");
        world.Edit(80,88,112,8,2);
        for(int i=0;i<14;i++)GuardFrame(.1f);
        if(!world.Guard.Reflected||world.Guard.Resolve!=3)throw new System.Exception("Reflect");
        if(!world.Edit(168,96,120,8,0))throw new System.Exception("Sluice");
        Reload();actor.enabled=false;actor.transform.position=new Vector3(19.5f,12,15.5f);actor.enabled=true;
        PoolFrame(.01f);RingBell();
        for(int i=0;i<25;i++)PoolFrame(.1f);
        if(!world.BellDiscovered||!rang||journey!=1||!calf.gameObject.activeSelf||world.Block(18,9,17)!=4)throw new System.Exception("Bell");
        if(!world.Edit(168,96,120,8,3))throw new System.Exception("Close sluice");
        PoolFrame(.1f);
        if(!world.BellDiscovered||calf.gameObject.activeSelf||rang)throw new System.Exception("Reset");
        world=saved;
        Debug.Log("TRACE_PASS scan cut reflect bell fawn reset");
    }
}
