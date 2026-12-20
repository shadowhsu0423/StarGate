using UnityEngine;
using StarGate.World;

public sealed partial class ValleyView
{
    readonly StrikeInput hands=new StrikeInput();
    Transform striker,worldTool;
    float swing,blockFlash,resetFlash;
    bool pointed,farTarget,wasMining,returning;
    HandAction currentHand;

    Transform MakeStriker(Transform parent)
    {
        var tool=Anchor("Hammer pick",parent,Vector3.zero);
        Metal(tool,new Vector3(0,-.125f,0),new Vector3(.030f,.145f,.030f),Paint("593521"));
        Metal(tool,new Vector3(0,.04f,0),new Vector3(.026f,.235f,.026f),Paint("703E2B"));
        for(int i=0;i<3;i++)
            Metal(tool,new Vector3(0,-.038f+i*.024f,0),new Vector3(.031f,.01f,.031f),brass);
        Metal(tool,new Vector3(0,.142f,0),new Vector3(.055f,.05f,.128f),Paint("38485A"));
        Metal(tool,new Vector3(0,.142f,-.06f),new Vector3(.063f,.062f,.022f),brass);
        Metal(tool,new Vector3(0,.142f,.01f),new Vector3(.058f,.053f,.018f),quartz);
        Metal(tool,new Vector3(0,.125f,.09f),new Vector3(.036f,.03f,.08f),brass).localRotation=Quaternion.Euler(25,0,0);
        return tool;
    }
    void CreateStriker()
    {
        striker=MakeStriker(eye.transform);worldTool=MakeStriker(actor.transform);
        worldTool.localScale=Vector3.one*5;
        ResetStriker();
    }
    void ResetStriker()
    {
        striker.gameObject.SetActive(false);worldTool.gameObject.SetActive(false);
        pointed=farTarget=wasMining=returning=false;
        swing=blockFlash=resetFlash=0;hands.Interrupt();currentHand=HandAction.Idle;
    }
    void OnApplicationFocus(bool focused)
    {
        if(!focused&&striker!=null){CancelAction();ResetStriker();releaseButtons=true;}
    }
    void Deflect(Ray ray)
    {
        blockFlash=.42f;returning=true;
        effects.Hit(Sentinel-ray.direction*.7f,-ray.direction,2,false);
        PlayPulse(1.93f);
    }
    bool OnFoe(Ray ray,Vector3 head)
    {
        if(!(machine.gameObject.activeSelf&&world.Guard.Active)&&
            world.Arena.Phase!=HuntPhase.Aim&&world.Arena.Phase!=HuntPhase.Open)return false;
        float t=Vector3.Dot(Sentinel-ray.origin,ray.direction);
        return t>0&&(ray.GetPoint(t)-Sentinel).sqrMagnitude<=1.1f&&ClearShot(head)&&ClearShot(ray.origin);
    }
    void StrikeFrame(float dt,bool left,bool rt,bool place)
    {
        var ray=new Ray(eye.transform.position,eye.transform.forward);
        var head=actor.transform.position+Vector3.up*EyeHeight;
        pointed=OnFoe(ray,head);
        farTarget=pointed&&Vector3.Distance(head,Sentinel)>CounterReach;
        RaycastHit hit=default(RaycastHit);Vector3Int a=Vector3Int.zero,n=Vector3Int.zero;
        bool solid=!pointed&&(left||rt)&&Pick(ray,head,out hit,out a,out n);
        var kind=pointed?AimKind.Enemy:solid?AimKind.Solid:AimKind.Air;
        currentHand=hands.Step(left,rt,place,kind,dt);
        if(!left&&!rt)
        {
            spentSwing=false;wasMining=false;StopMining();
            if(place)Act(ray,head,false,true,dt);
            else laying=false;
            return;
        }
        laying=false;
        if(currentHand==HandAction.Dig)
        {
            Act(ray,head,true,false,dt);
            if(work.Strike||work.Progress==0&&swing<=0)swing=.22f;
            wasMining=true;return;
        }
        StopMining();
        if(currentHand==HandAction.Locked)
        {
            if(wasMining&&pointed){resetFlash=.75f;returning=true;swing=.21f;PlayPulse(.65f);}
            wasMining=false;return;
        }
        if(currentHand==HandAction.Windup)return;
        swing=.26f;blockFlash=resetFlash=0;returning=false;
        if(currentHand==HandAction.Attack&&!farTarget)
        {
            TryCounter(ray,head,true);return;
        }
        if(currentHand==HandAction.Tap)
        {
            byte b=world.Block(a.x,a.y,a.z);
            if(b>=1&&b<=4)effects.Hit(hit.point,hit.normal,b,false);
        }
    }
    void AnimateStriker(float dt)
    {
        swing=Mathf.Max(0,swing-dt);blockFlash=Mathf.Max(0,blockFlash-dt);resetFlash=Mathf.Max(0,resetFlash-dt);
        bool visible=view!=2&&(swing>0||pointed||wasMining||currentHand==HandAction.Windup);
        striker.gameObject.SetActive(visible&&view==0);
        worldTool.gameObject.SetActive(visible&&view==1);
        if(!visible)return;
        heldBlock.gameObject.SetActive(false);
        float time=1-swing/.26f;
        float arc=Mathf.Sin(Mathf.PI*Mathf.Pow(time,.68f));
        float bounce=returning?Mathf.Sin(time*Mathf.PI):0;
        striker.localPosition=new Vector3(.218f-.060f*arc+.094f*bounce,-.173f+.078f*arc,.39f+.077f*arc);
        striker.localRotation=Quaternion.Euler(-24+83*arc-91*bounce,-26,12+25*arc-46*bounce);
        var facing=Quaternion.Euler(0,yaw,0);
        worldTool.localPosition=facing*new Vector3(.56f,1.45f+.28f*arc,.36f+.42f*arc);
        worldTool.localRotation=facing*Quaternion.Euler(-16+87*arc-90*bounce,0,-30);
    }
    string HandHint()
    {
        string key=pad.Connected?"RT":chinese?"左鍵":"LMB";
        if(resetFlash>0)return chinese?"放開再按，揮擊敵人":"Release and press again to strike";
        if(blockFlash>0)return chinese?"被擋下了 · 閃過攻擊再打青核":"Blocked · Dodge and hit the cyan core";
        if(farTarget)return chinese?"再靠近一點":"Move closer";
        if(pointed)
        {
            if(world.Arena.Braced)return world.Arena.Sweeper?(chinese?"敵人已防守 · 跳過橫掃再打":"Guard up · Jump the sweep then strike"):(chinese?"敵人已防守 · 跑出紅圈再打":"Guard up · Leave the circle then strike");
            if(world.Guard.Vulnerable||world.Arena.Phase==HuntPhase.Open)return key+(chinese?"　擊破青核":"  Strike the cyan core");
            if(world.Arena.Phase==HuntPhase.Aim)return key+(chinese?"　搶攻一次":"  Quick strike");
            return chinese?"先避開攻擊，等核心轉青":"Dodge first · Watch for cyan";
        }
        if(work.Progress>0)return chinese?"放開就停止挖掘":"Release to stop digging";
        return pad.Connected?(chinese?"RT 揮擊 · 對地按住挖掘　 LT 放置":"RT Strike · Hold on ground to dig    LT Place"):
            (chinese?"左鍵揮擊 · 對地按住挖掘　右鍵放置":"LMB Strike · Hold on ground to dig    RMB Place");
    }
    void TestStriker()
    {
        HuntSetup();
        StrikeFrame(.02f,false,false,false);
        int hp=world.Arena.Hp;
        StrikeFrame(.02f,true,false,false);
        if(world.Arena.Hp!=hp-1)throw new System.Exception("Quick strike "+eye.transform.forward);
        StrikeFrame(.02f,false,false,false);StrikeFrame(.02f,true,false,false);
        if(blockFlash<=0||world.Arena.Hp!=hp-1)throw new System.Exception("Deflect");
        int count=world.Count;
        pitch=76;PositionCamera();
        for(int i=0;i<40;i++)StrikeFrame(.05f,true,false,false);
        if(world.Count!=count||work.Progress>0)throw new System.Exception("Stray dig");
        StrikeFrame(.02f,false,false,false);
        StrikeFrame(.02f,false,true,false);StrikeFrame(.02f,false,false,false);
        if(world.Count!=count||work.Progress>0)throw new System.Exception("Tap");
        for(int i=0;i<6;i++)StrikeFrame(.05f,false,true,false);
        if(work.Progress<=0)throw new System.Exception("Hold");
        pitch=0;PositionCamera();StrikeFrame(.02f,false,true,false);
        if(work.Progress!=0||resetFlash<=0||world.Arena.Hp!=hp-1)throw new System.Exception("Cross target");
        StrikeFrame(.02f,false,false,false);pitch=76;PositionCamera();
        for(int i=0;i<36&&world.Count==count;i++)StrikeFrame(.05f,false,true,false);
        if(world.Count!=count+1)throw new System.Exception("Mining");
        StrikeFrame(.02f,false,false,false);
        Debug.Log("STRIKE_PASS quick hit, block, no stray dig, tap, hold, interrupt, mine");
    }
}
