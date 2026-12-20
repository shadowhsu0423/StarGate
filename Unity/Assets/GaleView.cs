using UnityEngine;
using StarGate.World;
using System.IO;
using System.Collections.Generic;
using Rune=StarGate.World.Rune;

public sealed partial class ValleyView
{
    static readonly Vector3 SealPoint=new Vector3(33.5f,5.5f,19.94f);
    static readonly Vector3 RunePoint=new Vector3(33.5f,6.4f,27.5f);
    Transform sealMark,windRoom,runeGem;
    readonly Transform[] beams=new Transform[3],valves=new Transform[3],stamps=new Transform[3];
    float windClock,confirmTime;
    bool nearSeal,nearRune;

    void CreateGale()
    {
        var dark=Paint("212332");
        sealMark=Anchor("Echo seal",null,SealPoint);
        for(int i=-1;i<=1;i++)
            Metal(sealMark,new Vector3(.28f*i,.28f*Mathf.Abs(i),0),Vector3.one*.15f,quartz).localRotation=Quaternion.Euler(0,0,45);
        windRoom=Anchor("Wind vault",null,Vector3.zero);
        for(int i=0;i<3;i++)
        {
            Vector3 p=new Vector3(30.02f,5.5f,ValeGrid.VentZ(i)+.5f);
            valves[i]=Anchor("Valve",windRoom,p);
            for(int k=0;k<8;k++)
            {
                var r=Quaternion.Euler(k*45,0,0);
                Metal(valves[i],r*Vector3.up*.4f,new Vector3(.15f,.11f,.30f),brass).localRotation=r;
            }
            for(int j=-1;j<=1;j++)
                Metal(valves[i],new Vector3(.05f,j*.17f,0),new Vector3(.1f,.05f,.46f),hot);
            stamps[i]=Metal(windRoom,p+Vector3.up*1.1f,Vector3.one*.26f,quartz);
            beams[i]=Anchor("Draft",windRoom,p);
            for(int j=-1;j<=1;j++)
                Metal(beams[i],new Vector3(.5f,j*.19f,j*.14f),new Vector3(1,.045f,.04f),j==0?hot:quartz);
            Torch(windRoom,p+new Vector3(1,1,0),new Color(.1f,.65f,1),4,1.7f);
        }
        for(int j=0;j<4;j++)
            Metal(windRoom,RunePoint+Vector3.down*(1.27f-j*.26f),new Vector3(1.5f-.22f*j,.26f,1.5f-.22f*j),j%2==0?dark:brass);
        runeGem=Metal(windRoom,RunePoint,Vector3.one*.5f,glow);
        Torch(windRoom,RunePoint+Vector3.up,new Color(1,.42f,.12f),6,4);
    }
    static string RuneName(Rune r,bool zh)
    {
        if(r==Rune.Shale)return zh?"砂岩採速 +40%":"Stone speed +40%";
        if(r==Rune.Crystal)return zh?"青晶採速 +55%":"Jade speed +55%";
        return zh?"疾跑速度 +18%":"Sprint +18%";
    }
    public static string RuneText(ValeGrid g,bool zh)
    {
        return (g.EchoPick?(zh?"回聲鎬 · ":"Echo · "):(zh?"重製青晶鎬生效 · ":"Recraft jade pick · "))+
            RuneName(g.Primary,zh)+(g.RuneCount==2?" / "+RuneName(g.Bonus,zh):"");
    }
    void GaleMesh()
    {
        var dirty=new HashSet<Vector2Int>();
        Mark(dirty,30,24);Mark(dirty,35,24);Refresh(dirty);
    }
    void GaleInteract(string path)
    {
        CancelAction();
        if(nearSeal&&world.GaleReady)
        {
            var open=world.UnsealGale();
            if(open==GaleResult.MoveBed)Tell("先移開風室上方的床","Move the bed above the room");
            if(open!=GaleResult.Open)return;
            GaleMesh();PlayPulse(.62f);
            Tell("風壓遺室 · 當心橫風","Wind vault · Watch the crosswind");
            return;
        }
        if(!nearRune)return;
        try
        {
            var result=world.TakeRunes(path,confirmTime>0);
            if(result==GaleResult.Confirm){confirmTime=5;PlayPulse(.8f);return;}
            if(result!=GaleResult.Single&&result!=GaleResult.Double)return;
            confirmTime=0;PlayPulse(1.75f);
            Tell(result==GaleResult.Double?"雙詞綴已存檔 · E 查看":"單詞綴已存檔 · E 查看","Runes saved · E to inspect");
        }
        catch(IOException){Tell("儲存失敗，請再領一次","Save failed. Claim again.");}
        catch(System.UnauthorizedAccessException){Tell("無法寫入，獎勵仍在","Cannot save. Reward retained.");}
    }
    bool GaleFrame(float dt)
    {
        Vector3 p=actor.transform.position,head=p+Vector3.up*EyeHeight;
        nearSeal=world.EchoPick&&!world.GaleOpen&&view!=2&&p.z<20&&
            Vector3.Distance(head,SealPoint)<4.7f&&!Physics.Linecast(head,SealPoint,Terrain);
        sealMark.gameObject.SetActive(world.EchoPick&&!world.GaleOpen);
        windRoom.gameObject.SetActive(world.GaleOpen);
        bool inside=world.GaleOpen&&ValeGrid.InGale(p.x,p.y,p.z);
        nearRune=inside&&!world.GaleSpent&&view!=2&&Vector3.Distance(head,RunePoint)<3.3f&&
            !Physics.Linecast(head,RunePoint,Terrain);
        confirmTime=nearRune&&world.SealedVents==2?Mathf.Max(0,confirmTime-dt):0;
        if(dt>0&&(nearSeal||nearRune)&&(Input.GetKeyDown(KeyCode.F)||pad.Interact))GaleInteract(RewardPath);
        windClock=inside?(windClock+dt)%3.6f:0;
        if(!world.GaleOpen)return false;
        sealMark.gameObject.SetActive(false);
        windRoom.gameObject.SetActive(true);
        runeGem.gameObject.SetActive(!world.GaleSpent);
        runeGem.localRotation=Quaternion.Euler(45,Time.time*65,45);
        bool hit=false;
        for(int i=0;i<3;i++)
        {
            float phase=(windClock+3.6f-i*.55f)%3.6f;
            int span=world.WindEnd(i)-30;
            bool blast=phase>=1.25f&&phase<1.7f;
            valves[i].gameObject.SetActive(span>0);
            stamps[i].localRotation=Quaternion.Euler(span>0?Time.time*120:45,0,0);
            stamps[i].GetComponent<Renderer>().sharedMaterial=span>0?hot:quartz;
            beams[i].gameObject.SetActive(span>0&&phase<1.7f);
            beams[i].GetChild(0).gameObject.SetActive(blast);
            beams[i].GetChild(2).gameObject.SetActive(blast);
            float width=blast?1.6f:.42f+.6f*phase;
            beams[i].localScale=new Vector3(span,width,width);
            if(dt>0&&blast&&world.InJet(i,p.x,p.y,p.z)&&p.x<36.55f)
            {
                actor.Move(Vector3.right*Mathf.Min(36.55f-p.x,dt*8));
                CancelAction();PositionCamera();hit=true;
            }
        }
        return hit;
    }
    bool GaleHint()
    {
        string f=pad.Connected?(chinese?"十字右":"D-right"):"F";
        var p=actor.transform.position;
        if(world.GaleOpen&&p.z>=19&&p.z<21&&Mathf.Abs(p.x-33.5f)<1.5f&&p.y<9)hud.EventHint(chinese?"穿過窄門 · 留意橫風":"Through the gap · Watch the wind");
        else if(nearSeal)hud.EventHint(world.GaleReady?f+(chinese?"  開啟風壓遺室":"  Open wind vault"):
            (chinese?"挖開青光標記下的青晶":"Mine the jade at the cyan seal"));
        else if(world.GaleOpen&&ValeGrid.InGale(p.x,p.y,p.z))
        {
            int n=world.SealedVents;
            if(world.GaleSpent)hud.EventHint(chinese?"詞綴已刻入圖紙 · E 查看   R 回家":"Runes bound · E Inspect   R Home");
            else if(nearRune&&n==2)hud.EventHint(confirmTime>0?f+(chinese?" 再按一次只領一項，放棄第二項":" again · Forfeit second rune"):
                f+(chinese?" 領 ":" Take ")+RuneName(world.Primary,chinese)+(chinese?" · 全封多一項":" · 3 for both"));
            else if(nearRune&&n==3)hud.EventHint(f+"  "+RuneName(world.Primary,chinese)+" / "+RuneName(world.Bonus,chinese));
            else hud.EventHint(n+"/3  "+(n>=2?(chinese?"靠近金色祭壇 · 全封得雙詞綴":"Approach altar · 3 for both"):
                (chinese?"放方塊封口或挖掉底座 · 兩處可領":"Plug vents or dig bases · Stop two")));
        }
        else return false;
        return true;
    }

    void GaleSetup()
    {
        EchoSetup(true);
        string tmp=Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid().ToString("N")+".dat");
        try
        {
            ClaimChest(tmp);
            world.Craft(7,1,true);
            EchoMove(new Vector3(33.5f,5.03f,17.6f),0,30);
            Vector3 head=actor.transform.position+Vector3.up*EyeHeight;
            for(int i=0;i<30&&!world.GaleReady;i++)Act(new Ray(head,SealPoint-head),head,true,false,.06f);
            GaleFrame(0);GaleInteract(tmp);GaleFrame(0);
            if(!world.GaleOpen)throw new System.Exception("Seal "+world.Block(33,5,20)+" near "+nearSeal);
        }
        finally{File.Delete(tmp);}
    }
    void TestGale()
    {
        GaleSetup();
        for(int i=0;i<60;i++)actor.Move(new Vector3(0,-.05f,.08f));
        if(actor.transform.position.z<22)throw new System.Exception("Door "+actor.transform.position);
        windClock=1.3f;GaleFrame(.05f);
        if(actor.transform.position.x<33.7f)throw new System.Exception("Gust "+actor.transform.position);
        world.Edit(240,40,176,8,2);world.Edit(240,32,192,8,0);GaleMesh();
        EchoMove(new Vector3(33.5f,5.03f,25.5f),0,18);
        string tmp=Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid().ToString("N")+".dat");
        try
        {
            GaleFrame(0);GaleInteract(tmp);
            if(confirmTime==0||world.GaleSpent)throw new System.Exception("Altar");
            world.Edit(240,40,208,8,2);GaleMesh();GaleFrame(0);GaleInteract(tmp);
            if(ValeGrid.Load(tmp).RuneCount!=2)throw new System.Exception("Bonus");
        }
        finally{File.Delete(tmp);}
        Debug.Log("GALE_PASS seal, walk, gust, choice, double, reload");
    }
}
