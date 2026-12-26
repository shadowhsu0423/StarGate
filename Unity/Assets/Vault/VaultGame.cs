using System;
using UnityEngine;

namespace StarGate.Vault
{
    public sealed partial class VaultGame : MonoBehaviour
    {
        Vector3 pos, dashDir;
        float heading, yaw, pitch, zoom, radius, speed, stride, dy, dash, cooldown, attack, t, hit;
        bool paused, hidden, first, airborne, autoTest, stats, closeCamera;
        int life, cuts;
        float fps, follow, battle;
        int frames;
        float clock;
        static Vector3 Flat(Vector3 v) { v.y=0; return v; }
        static float Angle(Vector3 d) => Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
        void Start()
        {
            autoTest=Array.IndexOf(Environment.GetCommandLineArgs(),"-vaultCheck")>=0;
            if(autoTest) Application.runInBackground=true;
            World();
            CreateGuardian();
            CreateReliquary();
            SoundBank();
            ResetRun();
            NewValley();
            Lock(true);
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-mirrorCheck")>=0)
            {
                autoTest=true;Application.runInBackground=true;
                EnterCave();hidden=true;Lock(false);StartCoroutine(ReflectionProbe());
            }
            else if(autoTest) StartCoroutine(Probe());
        }
        void Lock(bool active)
        {
            if(autoTest) return;
            Cursor.visible=!active;
            Cursor.lockState=active?CursorLockMode.Locked:CursorLockMode.None;
        }
        void ResetRun()
        {
            // Only a finished trip earns a fresh roll, whether kept or exchanged.
            if(activated && pending!=null)seed=unchecked(seed*1664525u+1013904223u);
            outside=false;
            ResetDrop();
            pos=start; heading=22.9183f; yaw=0; pitch=-3.405f;
            radius=zoom=7.73f; follow=battle=0; eye.fieldOfView=38.48f;
            closeCamera=false;
            t=speed=stride=dy=dash=cooldown=attack=hit=0;
            life=5; cuts=0; first=true; airborne=false;
            ResetEnemy();
            ResetForge();
            ResetPaths();
            Pose(0);
            CameraTick(0);
        }
        void OnApplicationFocus(bool active)
        {
            if(autoTest || active || !eye) return;
            bagOpen=false;paused=true;Lock(false);
        }
        void Update()
        {
            if(autoTest) return;
            if(!paused && life>0 && (Input.GetKeyDown(KeyCode.B) || (bagOpen && Input.GetKeyDown(KeyCode.Escape))))
            {
                bagOpen=!bagOpen;dismantle=null;Lock(!bagOpen);return;
            }
            if(bagOpen)return;
            if(Input.GetKeyDown(KeyCode.Escape) || (paused && Input.GetMouseButtonDown(0)))
            {
                paused=!paused; Lock(!paused); return;
            }
            if(paused)
            {
                if(Input.GetKeyDown(KeyCode.Q)) Application.Quit();
                if(Input.GetKeyDown(KeyCode.R)) { paused=false; ResetRun(); NewValley(); Lock(true); }
                return;
            }
            if(Input.GetKeyDown(KeyCode.Q)) Drink();
            if(Input.GetKeyDown(KeyCode.F1)) hidden=!hidden;
            if(!outside && life>0 && !awake && !hunting)
            {
                if(Input.GetKeyDown(KeyCode.Alpha1) && !exploring) BeginHunt();
                if(Input.GetKeyDown(KeyCode.Alpha2) && !huntDone) BeginPaths();
                if(Input.GetKeyDown(KeyCode.Alpha3) && (!exploring || solved)) {exploring=false;chosenBoss=true;HidePaths();}
            }
            if(!outside && Input.GetKeyDown(KeyCode.E)){if(exploring && !solved)TurnMirror();else MakeWard();}
            if(Input.GetKeyDown(KeyCode.F3)) stats=!stats;
            if(Input.GetKeyDown(KeyCode.F) && activated) { EquipAndReturn(); return; }
            if(Input.GetKeyDown(KeyCode.R)) { ResetRun();NewValley();return; }
            if(Input.GetKeyDown(KeyCode.V) && !awake && !exploring && !hunting)
            {
                if(outside)EnterCave();else EnterValley();
                return;
            }
            float dt=Mathf.Min(.05f,Time.deltaTime);
            yaw+=Input.GetAxisRaw("Mouse X")*2.1f;
            float look=Input.GetAxisRaw("Mouse Y");
            if(Mathf.Abs(look)>.04f) follow=0;
            pitch=Mathf.Clamp(pitch-look*1.86f,-58,56);
            if(Input.mouseScrollDelta.y!=0)
            {
                zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.65f,2.5f,8);
                first=false;
            }
            var stick=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            if(outside)
            {
                FieldStep(dt,stick,Input.GetMouseButton(0),Input.GetMouseButtonDown(1),Input.GetKeyDown(KeyCode.Space),Input.GetKeyDown(KeyCode.E));
                return;
            }
            Step(dt,stick,Input.GetMouseButton(0),Input.GetKeyDown(KeyCode.LeftShift)||Input.GetMouseButtonDown(1),Input.GetKeyDown(KeyCode.Space));
        }
        void Step(float dt,Vector2 move,bool strike,bool evade,bool jump)
        {
            t+=dt;
            clock+=Time.unscaledDeltaTime;frames++;
            if(clock>.65f) { fps=frames/clock;clock=0;frames=0; }
            hit=Mathf.Max(0,hit-dt*2.25f);
            attack=Mathf.Max(0,attack-dt*(Worn==fang?1.35f:1));
            cooldown-=dt;
            dash=Mathf.Max(0,dash-dt);
            var dir=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(move.x,0,move.y),1);
            if(life<=0) dir=Vector3.zero;
            if(first && (dir.sqrMagnitude>.01f || strike || evade || jump))
            {
                first=false;zoom=5.35f;
                if(Mathf.Abs(pitch+3.405f)<2f) follow=16;
            }
            float rise=follow*(1-Mathf.Exp(-dt*3.9f));
            pitch+=rise;follow-=rise;
            if(evade && cooldown<=0 && life>0)
            {
                dash=.19f; cooldown=.82f*(1-recovery);
                dashDir=dir.sqrMagnitude>.1f?dir:Quaternion.Euler(0,yaw,0)*Vector3.forward;
                Play(1,.32f);
            }
            if(Mine(dt,strike && !jump)) strike=false;
            if(strike && life>0 && attack<=0 && dash<=0)
            {
                attack=.445f;
                Swing();
            }
            if(dir.sqrMagnitude>.1f && attack<.18f) heading=Mathf.MoveTowardsAngle(heading,Angle(dir),dt*680);
            if(jump && !airborne && life>0) {dy=6.15f;airborne=true;}
            var old=pos;
            pos=Move(pos,(dash>0 ? dashDir*11.8f : dir*(attack>.23f?1.74f:4.18f)*(1+haste))*dt);
            if(awake && !won && Flat(pos-enemyPos).magnitude<1.45f && dash<=0)
            {
                var normal=Flat(old-enemyPos).normalized;
                if(Vector3.Dot(normal,pos-old)<0) pos=old;
            }
            float ground=Ground(pos);
            if(airborne || pos.y>ground+.33f)
            {
                dy-=dt*17; pos.y+=dy*dt;
                airborne=pos.y>ground;
                if(!airborne) { pos.y=ground;dy=0;Play(3,.18f); }
            }
            else pos.y=Mathf.MoveTowards(pos.y,ground,dt*3.8f);
            speed=Mathf.MoveTowards(speed,Mathf.Clamp01(Flat(pos-old).magnitude/(dt*4+.001f)),dt*9);
            float phase=stride; stride+=speed*dt*11;
            if(!airborne && (int)(phase/Mathf.PI)!=(int)(stride/Mathf.PI)) Play(pos.y<.01f?3:4,.12f);
            if(!chosenBoss && !huntDone && !hunting && !exploring && !awake && pos.z>-4.16f)
            {
                if(pos.x<-.95f)BeginHunt();
                else if(pos.x>.92f)BeginPaths();
                else chosenBoss=true;
            }
            if(hunting) HuntTick(dt);
            else if(exploring)PathTick();
            else if(huntDone && !chosenBoss){TickChips(dt);arc.gameObject.SetActive(false);}
            else Enemy(dt);
            TickSeals(dt);
            TickReliquary();
            Pose(dt);
            CameraTick(dt);
            TickBurst(dt);
        }
        void Pose(float dt)
        {
            float cycle=airborne?.45f:Mathf.Sin(stride)*speed;
            float thrust=Mathf.Sin(Mathf.Clamp01((.445f-attack)*3.5f)*Mathf.PI);
            hero.position=pos+Vector3.up*(.039f*Mathf.Abs(cycle)+Mathf.Sin(t*2.7f)*.011f);
            hero.rotation=Quaternion.Euler(dash>0?17:life==0?38:speed*4,heading-22.9183f-thrust*19,0);
            leftLeg.localRotation=Quaternion.AngleAxis(cycle*29,Rest*Vector3.right);
            rightLeg.localRotation=Quaternion.AngleAxis(-cycle*29,Rest*Vector3.right);
            rightArm.localRotation=Quaternion.AngleAxis(-24*thrust+cycle*16,Rest*Vector3.right);
            leftArm.localRotation=Quaternion.AngleAxis(-cycle*22+thrust*27,Rest*Vector3.right);
            pike.localRotation=Rest*Quaternion.Euler(68*thrust,-55*thrust,0)*Quaternion.Inverse(Rest);
            heart.position=center+Vector3.up*(5.38f+.095f*Mathf.Sin(t*1.36f)+(won?.38f:0)+.52f*pulse);
            heart.rotation=Quaternion.Euler(0,t*(won?28:4),0);
            Shader.SetGlobalVector("_Steps",new Vector4(pos.x,pos.y,pos.z,pos.y<.08f?speed:0));
            lens.damage=hit;
        }
        static bool HideTraveller(float distance, bool previouslyHidden)
        {
            // The cape extends behind the shoulders. Do not wait for the camera to enter it.
            return distance < (previouslyHidden ? 2.35f : 2.18f);
        }
        void CameraTick(float dt)
        {
            var flat=Quaternion.Euler(0,yaw,0);
            battle=Mathf.Lerp(battle,awake && !won?1:0,1-Mathf.Exp(-dt*4f));
            Quaternion aim=Quaternion.Euler(Mathf.Min(76,pitch+battle*18),yaw,0);
            float fraction=Mathf.Clamp01((radius-5.35f)/2.38f);
            Vector3 neck=pos+Vector3.up*Mathf.Lerp(1.36f,2.43f,fraction);
            Vector3 shoulder=flat*Vector3.right*Mathf.Lerp(.9f,1.48f,fraction);
            const int solids=(1<<9)|(1<<8);
            if(Physics.SphereCast(neck,.22f,shoulder.normalized,out var wall,shoulder.magnitude,solids))
                shoulder=shoulder.normalized*Mathf.Max(0,wall.distance-.16f);
            Vector3 pivot=neck+shoulder;
            Vector3 back=aim*Vector3.back;
            float limit=zoom;
            if(Physics.SphereCast(pivot,.21f,back,out var h,zoom,solids)) limit=h.distance-.09f;
            if(back.y<-.0001f) limit=Mathf.Min(limit,(pivot.y-.24f)/-back.y);
            limit=Mathf.Clamp(limit,.05f,zoom);
            radius=Mathf.Min(limit+.001f<zoom?limit:8,Mathf.Lerp(radius,limit,1-Mathf.Exp(-dt*6)));
            closeCamera=HideTraveller(radius,closeCamera);
            const int traveller=1<<10;
            eye.cullingMask=closeCamera?eye.cullingMask & ~traveller:eye.cullingMask | traveller;
            eye.transform.SetPositionAndRotation(pivot+back*radius,aim);
            eye.fieldOfView=Mathf.Lerp(eye.fieldOfView,Mathf.Lerp(awake&&!won?56:51,38.48f,fraction)+(dash>0?6:0),1-Mathf.Exp(-dt*7));
        }
    }
}
