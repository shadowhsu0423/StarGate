using UnityEngine;
using StarGate.World;
using System.IO;

public sealed partial class ValleyView
{
    Transform huntRoot,huntCore,cleaver,lancer,sweepRing,beacon;
    readonly Transform[] spoils=new Transform[3];
    float rewardSeconds,beatMs;
    int lastTier;
    bool offer;
    Vector3 huntTarget;
    Material violet;
    void CreateHunt()
    {
        var steel=Paint("242032");
        violet=Paint("B348FA");
        huntRoot=Anchor("Forge echoes",null,Sentinel);
        beacon=Anchor("Duel crest",null,Sentinel);
        cleaver=Anchor("Furnace jaws",huntRoot,Vector3.zero);
        lancer=Anchor("Glass stinger",huntRoot,Vector3.zero);
        huntCore=Metal(huntRoot,Vector3.zero,Vector3.one*.91f,hot);
        for(int i=0;i<3;i++)
        {
            spoils[i]=Metal(beacon,new Vector3((i-1)*.64f,.45f,0),Vector3.one*.4f,brass);
            spoils[i].localRotation=Quaternion.Euler(45,0,45);
        }
        for(int s=-1;s<=1;s+=2)
        {
            Metal(beacon,new Vector3(s*.27f,-.42f,0),new Vector3(.19f,.95f,.2f),brass).localRotation=Quaternion.Euler(0,0,-s*40);
            var arm=Anchor("Jaw",cleaver,new Vector3(s*.91f,0,0));
            arm.localRotation=Quaternion.Euler(0,0,-s*23);
            Metal(arm,Vector3.zero,new Vector3(.53f,1.52f,.94f),steel);
            Metal(arm,Vector3.back*.5f,new Vector3(.24f,1.19f,.11f),hot);
            for(int j=-1;j<=1;j++)
            {
                Metal(arm,new Vector3(.36f*s,j*.47f,0),new Vector3(.54f,.25f,.73f),brass);
                Metal(lancer,new Vector3(s*(1.1f+.22f*j),.4f*j,0),new Vector3(1.66f,.22f,.54f),j==0?violet:steel).localRotation=Quaternion.Euler(0,0,s*30);
            }
            Metal(lancer,new Vector3(0,s*.95f,0),new Vector3(.22f,1,.22f),brass);
        }
        sweepRing=Anchor("Sweep front",null,new Vector3(10.5f,12.42f,16.5f));
        for(int i=0;i<48;i++)
        {
            var r=Quaternion.Euler(0,i*7.5f,0);
            Metal(sweepRing,r*Vector3.forward,new Vector3(.123f,.125f,.03f),hot).localRotation=r;
        }
    }
    void ResetHunt()
    {
        world.Arena.Leave();offer=false;rewardSeconds=beatMs=0;
        huntRoot.gameObject.SetActive(false);beacon.gameObject.SetActive(false);sweepRing.gameObject.SetActive(false);
        warning.localScale=Vector3.one;
    }
    void LockHunt()
    {
        huntTarget=actor.transform.position;
        warning.position=huntTarget+Vector3.up*.09f;
        warning.localScale=Vector3.one*(2/1.9f);
    }
    void HuntFrame(float dt,bool interact)
    {
        Hunt h=world.Arena;
        Vector3 feet=actor.transform.position,head=feet+Vector3.up*EyeHeight;
        float range=Vector3.Distance(head,Sentinel);
        rewardSeconds=Mathf.Max(0,rewardSeconds-dt);
        recoil=Mathf.Max(0,recoil-dt);impactTime=Mathf.Max(0,impactTime-dt);
        if(range>10&&h.Phase!=HuntPhase.Down)h.Leave();
        offer=view!=2&&range<=5&&ClearShot(head)&&h.Phase==HuntPhase.Idle;
        if(interact&&offer&&world.Challenge(UnityEngine.Random.Range(0,100)))
        {
            rewardSeconds=beatMs=0;offer=false;LockHunt();CancelAction();PlayPulse(.67f);
        }
        else if(interact&&h.Phase==HuntPhase.Down&&range<=5&&ClearShot(head)&&view!=2)
        {
            CollectHunt(RewardPath);return;
        }
        var old=h.Phase;
        bool cover=!ClearShot(feet+Vector3.up*1.45f);
        var gap=feet-huntTarget;
        beatMs+=Mathf.Min(.1f,dt)*1000;
        int ms=(int)beatMs;beatMs-=ms;
        var ev=h.Tick(ms,cover,feet.y,gap.x*gap.x+gap.z*gap.z);
        if(ev==HuntEvent.Lost){Spawn();Tell("被擊退 · 保留所有裝備","Repelled · Gear retained");return;}
        if(ev==HuntEvent.Hurt||ev==HuntEvent.Miss)
        {
            effects.Hit(h.Sweeper?feet:huntTarget,Vector3.up,2,true);
            PlayPulse(ev==HuntEvent.Hurt?.46f:1.28f);
            if(ev==HuntEvent.Hurt)recoil=.32f;
            else impactTime=.16f;
        }
        if(h.Phase==HuntPhase.Aim&&(old==HuntPhase.Open||ev==HuntEvent.Hurt))LockHunt();
        bool aiming=h.Phase==HuntPhase.Aim;
        warning.gameObject.SetActive(aiming&&!h.Sweeper);
        sweepRing.gameObject.SetActive(aiming&&h.Sweeper);
        float r=.7f+Mathf.Max(0,Vector3.ProjectOnPlane(feet-Sentinel,Vector3.up).magnitude-.7f)*(1-h.Left/1450f);
        sweepRing.localScale=new Vector3(r,1,r);
        huntRoot.gameObject.SetActive(aiming||h.Phase==HuntPhase.Open);
        beacon.gameObject.SetActive(!huntRoot.gameObject.activeSelf);
        if(beacon.gameObject.activeSelf)
        {
            beacon.rotation=Quaternion.Euler(0,Time.time*45,0);
            for(int i=0;i<3;i++)
            {
                spoils[i].gameObject.SetActive(rewardSeconds>0?i<lastTier:i==1);
                spoils[i].GetComponent<Renderer>().sharedMaterial=rewardSeconds<=0?quartz:lastTier==3?violet:lastTier==2?cold:brass;
            }
            return;
        }
        cleaver.gameObject.SetActive(h.Sweeper);lancer.gameObject.SetActive(!h.Sweeper);
        Vector3 forward=Vector3.ProjectOnPlane(Sentinel-feet,Vector3.up);
        if(forward.sqrMagnitude>.001f)huntRoot.rotation=Quaternion.LookRotation(forward);
        huntCore.localRotation=Quaternion.Euler(45,Time.time*130,45);
        huntCore.GetComponent<Renderer>().sharedMaterial=aiming?(h.Braced?brass:hot):quartz;
        cleaver.localScale=new Vector3(aiming?.8f+h.Left*.00027f:1.42f,1,1);
        lancer.localRotation=Quaternion.Euler(0,0,aiming?Time.time*95:0);
    }
    void CollectHunt(string path)
    {
        try{lastTier=world.BankHunt(path);}
        catch(System.Exception e)
        {
            Debug.LogWarning(e.Message);
            Tell("儲存失敗，靠近重領","Save failed. Retry nearby.");return;
        }
        rewardSeconds=5;PlayPulse(1.7f);
        huntRoot.gameObject.SetActive(false);
        Tell("戰臂強化進度已儲存","Gauntlet saved");
    }
    bool HuntCounter(Ray ray,Vector3 head,string path)
    {
        Hunt h=world.Arena;
        float t=Vector3.Dot(Sentinel-ray.origin,ray.direction);
        if(t<=0||(ray.GetPoint(t)-Sentinel).sqrMagnitude>1.1f)return false;
        CancelAction();
        if(Vector3.Distance(head,Sentinel)>CounterReach||!ClearShot(head)||!ClearShot(ray.origin))return true;
        bool quick=h.Phase==HuntPhase.Aim;
        var result=quick?h.QuickStrike():h.Strike();
        if(result==HuntEvent.None){Deflect(ray);return true;}
        spentSwing=true;
        effects.Hit(Sentinel,-ray.direction,4,true);
        if(result==HuntEvent.Break)CollectHunt(path);
        else{if(!quick)LockHunt();PlayPulse(quick?1.22f:.85f);}
        return true;
    }
    bool DrawHunt()
    {
        Hunt h=world.Arena;
        string key=pad.Connected?(chinese?"十字右":"D-right"):"F";
        string foe=h.Sweeper?(chinese?"熔爪":"Jaw"):(chinese?"晶刺":"Stinger");
        string line;
        if(h.Phase==HuntPhase.Down)line=key+(chinese?" 靠近重領戰利品":" Return to claim loot");
        else if(h.Phase==HuntPhase.Idle)
        {
            string gear=(chinese?"戰臂":"Arm")+" Lv."+h.Level+(h.Level<5?" "+h.Xp+"/"+h.Next:" MAX");
            if(rewardSeconds>0)
                line=(lastTier==3?(chinese?"史詩 · 生命 +1":"Epic · Life +1"):lastTier==2?(chinese?"稀有 · 首擊 +1":"Rare · Opener +1"):(chinese?"普通零件":"Common part"))+"   "+gear;
            else if(offer)line=key+(chinese?" 挑戰":" Duel ")+foe+"   "+gear+(h.Streak==4?(chinese?" · 保底":" · Rare+"):"");
            else return false;
        }
        else
        {
            bool aimed=h.Phase==HuntPhase.Aim;
            string action=aimed?(h.Sweeper?(h.Left>620?(chinese?"準備跳過橫掃":"Sweep soon"):(chinese?"現在跳！":"Jump now!")):(chinese?"離開紅圈":"Move out"))+" "+(h.Left/1000f).ToString("0.0")+(chinese?" 秒":"s"):
                Vector3.Distance(actor.transform.position+Vector3.up*EyeHeight,Sentinel)>CounterReach?(chinese?"靠近反擊":"Move closer"):
                (chinese?(pad.Connected?"瞄準青核 RT":"瞄準青核 左鍵"):"Hit cyan core");
            line=foe+(chinese?" 生命 ":" HP ")+h.Hp+(chinese?"   你的生命 ":"   Your HP ")+h.Lives+"   "+action;
        }
        hud.DrawThreat(line,h.Phase==HuntPhase.Aim,h.Phase==HuntPhase.Open,recoil,impactTime,false);
        return true;
    }
    void HuntSetup()
    {
        world=new ValeGrid(true);
        world.Edit(96,104,112,8,0);world.Edit(96,96,112,8,0);world.Guard.Won=true;
        Reload();MoveToKeeper();view=0;yaw=0;pitch=10;PositionCamera();
        HuntFrame(0,true);
        if(world.Arena.Phase!=HuntPhase.Aim)throw new System.Exception("Duel unavailable");
    }
    void TestHunt()
    {
        HuntSetup();
        string tmp=Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid().ToString("N")+".dat");
        try
        {
            for(int i=0;i<3;i++)
            {
                for(int j=0;j<11;j++)HuntFrame(.1f,false);
                for(int j=0;j<5;j++){actor.Move(Vector3.up*.23f);HuntFrame(.1f,false);}
                MoveToKeeper();
                Vector3 head=actor.transform.position+Vector3.up*EyeHeight;
                if(world.Arena.Phase!=HuntPhase.Open||!HuntCounter(new Ray(head,Sentinel-head),head,tmp))
                    throw new System.Exception("Duel counter "+i);
                spentSwing=false;
            }
            world=ValeGrid.Load(tmp);Reload();MoveToKeeper();HuntFrame(0,true);
            if(world.Arena.Wins!=1||world.Arena.Sweeper||!warning.gameObject.activeSelf)throw new System.Exception("Stinger");
            for(int j=0;j<66;j++)
            {
                if(j<31)actor.Move(Vector3.back*(5f/60));
                HuntFrame(1f/60,false);
            }
            if(world.Arena.Phase!=HuntPhase.Open)throw new System.Exception("Stinger dodge "+actor.transform.position+" "+huntTarget+" "+world.Arena.Phase);
            Spawn();
            if(world.Arena.Phase!=HuntPhase.Idle)throw new System.Exception("Leave duel");
            Debug.Log("HUNT_PASS sweep, counter, loot, reload, stinger, retreat");
        }
        finally{File.Delete(tmp);}
    }
}
