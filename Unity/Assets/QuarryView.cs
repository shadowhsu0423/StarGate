using UnityEngine;
using StarGate.World;

public sealed partial class ValleyView
{
    static readonly Vector3 Sentinel=new Vector3(10.5f,14.65f,16.5f);
    Transform machine,heart,warning;
    readonly Transform[] blades=new Transform[6];
    Material hot,cold;
    Vector3 mark;
    const float CounterReach=6.5f;
    bool spentSwing,safeCover,safeStep,respawnSafe,hitRecovery;
    float recoil,impactTime,clockMs;
    static Transform Metal(Transform parent,Vector3 position,Vector3 size,Material mat)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.GetComponent<Collider>().enabled=false;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=position;
        obj.transform.localScale=size;
        obj.GetComponent<Renderer>().sharedMaterial=mat;
        return obj.transform;
    }
    void CreateGuard()
    {
        machine=new GameObject("Quarry keeper").transform;
        machine.position=Sentinel;
        hot=Paint("FF4B1F");cold=Paint("32E6EA");
        var iron=Paint("30313E");var gold=Paint("D6984F");
        heart=Metal(machine,Vector3.zero,Vector3.one*.87f,hot);
        heart.localRotation=Quaternion.Euler(35,45,0);
        for(int i=0;i<6;i++)
        {
            var blade=blades[i]=Metal(machine,Vector3.zero,new Vector3(.68f,.4f,.68f),iron);
            blade.localRotation=Quaternion.Euler(0,0,60*i);
            Metal(blade,new Vector3(0,.58f,0),new Vector3(.65f,.18f,1.06f),gold);
        }
        warning=new GameObject("Strike perimeter").transform;
        for(int i=0;i<28;i++)
        {
            var angle=Quaternion.Euler(0,360f*i/28,0);
            Metal(warning,angle*Vector3.forward*1.9f,new Vector3(.36f,.08f,.105f),hot).localRotation=angle;
        }
        machine.gameObject.SetActive(false);warning.gameObject.SetActive(false);
    }
    void ResetGuard()
    {
        ResetHunt();
        world.Guard.Reset();clockMs=impactTime=recoil=0;spentSwing=safeCover=safeStep=hitRecovery=false;
        respawnSafe=false;
        HideSignals();
        if(machine!=null){machine.gameObject.SetActive(false);warning.gameObject.SetActive(false);}
    }
    bool ClearShot(Vector3 point)
    {
        return !Physics.CheckSphere(Sentinel,.12f,Terrain)&&!Physics.Linecast(Sentinel,point,Terrain);
    }
    void GuardFrame(float dt)
    {
        var guard=world.Guard;
        var feet=actor.transform.position;
        var chest=feet+Vector3.up*1.45f;
        bool awake=world.Pack!=null&&world.Discovery==2&&!guard.Won;
        machine.gameObject.SetActive(awake);
        if(guard.Won){machine.gameObject.SetActive(false);HideSignals();HuntFrame(dt,Input.GetKeyDown(KeyCode.F)||pad.Interact);return;}
        if(!awake){HideSignals();warning.gameObject.SetActive(false);return;}
        if(respawnSafe)
        {
            if(Vector3.Distance(chest,Sentinel)<=8)return;
            respawnSafe=false;
        }
        clockMs+=Mathf.Min(dt,.1f)*1000;
        int ms=(int)clockMs;clockMs-=ms;
        Vector3 delta=feet-mark;
        bool inside=delta.x*delta.x+delta.z*delta.z<=1.9f*1.9f&&Mathf.Abs(delta.y)<2.8f;
        RaycastHit contact;
        bool obstruction=Physics.Linecast(Sentinel,chest,out contact,Terrain);
        bool clear=!obstruction&&!Physics.CheckSphere(Sentinel,.12f,Terrain);
        var route=world.TraceAt(mark.x,mark.z);
        var ev=guard.Tick(ms,Vector3.Distance(chest,Sentinel),clear,inside,mark.x,mark.y,mark.z,route);
        if(ev==Pulse.Aim)
        {
            route=world.TraceAt(feet.x,feet.z);
            hitRecovery=false;
            inside=true;
            mark=feet;warning.position=mark+Vector3.up*.09f;
            effects.Hit(Sentinel,Vector3.up,2,false);
        }
        if(ev==Pulse.Dodge||ev==Pulse.Cover||ev==Pulse.Hit||ev==Pulse.Repelled)
        {
            if(ev!=Pulse.Cover)effects.Hit(mark,Vector3.up,2,true);
            else effects.Hit(Sentinel,Vector3.up,4,false);
            impactTime=.18f;
            if(ev==Pulse.Hit){recoil=.36f;hitRecovery=true;}
            if(ev==Pulse.Repelled)
            {
                Spawn();
                respawnSafe=Vector3.Distance(actor.transform.position+Vector3.up*1.45f,Sentinel)<=8;
                Tell(respawnSafe?"已擊退，離開礦區再戰":"守衛擊退了你，背包保留",respawnSafe?"Leave the mine to retry.":"Repelled. Pack retained.");return;
            }
        }
        if(ev==Pulse.Reflected||ev==Pulse.Severed)
        {
            effects.Hit(ev==Pulse.Reflected?Sentinel:new Vector3(10.5f,12,14.5f),Vector3.up,4,true);
            impactTime=.16f;
        }
        safeCover=!clear;safeStep=!inside;
        ShowSignals(guard,route,clear?chest:obstruction?contact.point:Sentinel);
        warning.gameObject.SetActive(guard.Warning);
        float fraction=guard.Warning?guard.Elapsed/(float)Quarry.Windup:0;
        warning.Rotate(0,dt*(35+fraction*160),0);
        machine.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(chest-Sentinel,Vector3.up).sqrMagnitude>.001f?
            Vector3.ProjectOnPlane(chest-Sentinel,Vector3.up):Vector3.forward)*Quaternion.Euler(0,0,guard.Reflected?15:Time.time*26+fraction*95);
        heart.GetComponent<Renderer>().sharedMaterial=guard.Vulnerable?cold:hot;
        for(int i=0;i<6;i++)blades[i].localPosition=blades[i].localRotation*Vector3.up*(guard.Reflected?1.32f:guard.Vulnerable?1.05f:.54f+fraction*.15f);
        impactTime=Mathf.Max(0,impactTime-dt);recoil=Mathf.Max(0,recoil-dt);
    }
    bool TryCounter(Ray ray,Vector3 head,bool dig)
    {
        if(!dig){spentSwing=false;return false;}
        if(spentSwing)return true;
        if(world.Arena.Phase!=HuntPhase.Idle)return HuntCounter(ray,head,RewardPath);
        var guard=world.Guard;
        if(!machine.gameObject.activeSelf||!guard.Active)return false;
        var delta=Sentinel-ray.origin;
        float along=Vector3.Dot(delta,ray.direction);
        if(along<=0||(ray.GetPoint(along)-Sentinel).sqrMagnitude>1.1f||
            Vector3.Distance(head,Sentinel)>CounterReach||!ClearShot(head)||!ClearShot(ray.origin))return false;
        CancelAction();
        var ev=guard.Counter();
        if(ev==Pulse.None){Deflect(ray);return true;}
        spentSwing=true;
        effects.Hit(Sentinel,-ray.direction,4,true);
        if(ev==Pulse.Won)
        {
            machine.gameObject.SetActive(false);HideSignals();
            Tell("取得震盪核心！每第三次用鎬加速","Core won! Every third pick dig is faster.");
            until=Time.unscaledTime+5;
        }
        return true;
    }
    void MoveToKeeper()
    {
        actor.enabled=false;
        actor.transform.position=new Vector3(10.5f,12.02f,12.5f);
        actor.enabled=true;Physics.SyncTransforms();
    }
    void TestKeeper()
    {
        Reload();MoveToKeeper();GuardFrame(.05f);
        if(!world.Guard.Warning||!warning.gameObject.activeSelf)throw new System.Exception("Aim");
        actor.Move(Vector3.right*2.2f);
        for(int i=0;i<14;i++)GuardFrame(.1f);
        if(!safeStep||!world.Guard.Vulnerable||world.Guard.Resolve!=3)throw new System.Exception("Dodge");
        MoveToKeeper();
        var head=actor.transform.position+Vector3.up*EyeHeight;
        var ray=new Ray(head,(Sentinel-head).normalized);
        if(!TryCounter(ray,head,true)||world.Guard.Armour!=2)throw new System.Exception("Counter");
        TryCounter(ray,head,false);
        for(int i=0;i<7;i++)GuardFrame(.1f);
        if(!world.Edit(80,112,112,8,2))throw new System.Exception("Shield setup");
        Changed(new Vector3Int(10,14,14));
        for(int i=0;i<14;i++)GuardFrame(.1f);
        if(!safeCover||world.Guard.Resolve!=3||TryCounter(ray,head,true))throw new System.Exception("Shield LOS");
        Debug.Log("KEEPER_PASS aim dodge counter wall");
        TestSignals();
    }
    void DrawGuard()
    {
        var g=world.Guard;
        if(g.Won&&DrawHunt())return;
        if(!g.Active&&!g.Won)return;
        bool near=Vector3.Distance(actor.transform.position+Vector3.up*EyeHeight,Sentinel)<=CounterReach;
        string instruction=safeCover?(chinese?"牆後安全 ":"Covered "):safeStep?(chinese?"已離開落點 ":"Clear "):(chinese?"離開紅圈！ ":"Move out! ");
        if(g.Warning&&!safeCover)
        {
            if(currentTrace==TracePath.Cut)instruction=chinese?"已斷波 ":"Wave cut ";
            if(currentTrace==TracePath.Return)instruction=chinese?"砂岩回震 ":"Reflect ";
        }
        string line=g.Won?(chinese?"震盪核心  ":"Pulse core  ")+g.Charge+"/2":
            (chinese?"守衛 ":"Guard ")+g.Armour+(chinese?"    抵抗 ":"    Resolve ")+g.Resolve+"    "+
            (g.Warning?instruction+((Quarry.Windup-g.Elapsed)/1000f).ToString("0.0"):
            g.Vulnerable?(safeCover?(chinese?"繞出掩體反擊":"Step out to strike"):near?(chinese?(pad.Connected?"瞄準青核按 RT":"點一下青核"):"Aim at cyan core and attack"):(chinese?"靠近核心反擊":"Close in and attack")):
            hitRecovery?(chinese?"中擊，下一輪再閃":"Hit! Dodge the next strike"):
            (chinese?"護甲破裂":"Armour cracked"));
        if(g.Reflected)line=(chinese?"回震！ ":"Return! ")+line;
        bool deflected=currentTrace==TracePath.Cut||currentTrace==TracePath.Return;
        hud.DrawThreat(line,g.Warning&&!safeCover&&!safeStep&&!deflected,g.Vulnerable||safeCover||safeStep||deflected,recoil,impactTime,g.Won);
    }
}
