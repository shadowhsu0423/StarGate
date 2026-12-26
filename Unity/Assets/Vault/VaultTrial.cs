using UnityEngine;
using System.Collections;
using System.IO;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        AudioSource sound;
        readonly AudioClip[] tones=new AudioClip[7];
        GUIStyle label;
        void SoundBank()
        {
            sound=gameObject.AddComponent<AudioSource>();
            var rng=new System.Random(7);
            float[] hz={275,160,570,114,76,660,128};
            for(int i=0;i<tones.Length;i++)
            {
                int len=i==5?59000:i==6?35900:i==3?17640:11900;
                var wave=new float[len];
                float low=0;
                for(int j=0;j<len;j++)
                {
                    float x=j/44100f,f=j/(float)len;
                    float phase=2*Mathf.PI*hz[i]*x;
                    float env=Mathf.Sin(Mathf.PI*Mathf.Min(1,f*4)*.5f)*(1-f)*(1-f);
                    low=.75f*low+.25f*((float)rng.NextDouble()*2-1);
                    float note=i<=1 ? low*2.6f : i==5 ? .45f*Mathf.Sin(phase)+.27f*Mathf.Sin(phase*1.5f)+.24f*Mathf.Sin(phase*2.005f):
                      i==6?.55f*Mathf.Sin(phase*(1+.38f*f))+.25f*Mathf.Sin(phase*1.49f):
                      .53f*Mathf.Sin(phase*(1-.41f*f))+low*.9f;
                    wave[j]=env*note;
                }
                tones[i]=AudioClip.Create("Echo "+i,len,1,44100,false);
                tones[i].SetData(wave,0);
            }
        }
        void Play(int i,float weight) { if(!autoTest) sound.PlayOneShot(tones[i],weight); }
        void Box(float x,float y,float w,float h,Color c)
        {
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void Text(string text,float y,float size,Color color)
        {
            label.fontSize=(int)size;
            label.normal.textColor=Color.black;
            GUI.Label(new Rect(1,y+2,1600,44),text,label);
            label.normal.textColor=color;
            GUI.Label(new Rect(0,y,1600,44),text,label);
        }
        void OnGUI()
        {
            if(label==null)
                label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft JhengHei","Microsoft YaHei"},22)};
            GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*.5f-Screen.height*8/9f,0,0),Quaternion.identity,Vector3.one*Screen.height/900f);
            Color sand=new Color(1,.82f,.5f);
            if(bagOpen){BagPanel(sand);return;}
            if(paused || life==0)
            {
                Box(-800,0,3200,900,new Color(.014f,.025f,.07f,.73f));
                Text(paused?"回 聲 暗 室    /    暫 停":"旅 人 倒 下 了",350,32,sand);
                Text(paused?"Esc  繼續      ·      R  重來      ·      Q  離開":"R  重新挑戰      ·      Esc  暫停",437,22,Color.white);
                return;
            }
            if(stats) Text(Mathf.RoundToInt(fps)+" FPS     "+Screen.width+" × "+Screen.height,755,16,Color.white);
            if(hidden) return;
            if(outside){ValleyHud(sand);return;}
            LootHud(sand);
            ForgeHud(sand);
            if(hunting){HuntHud(sand);return;}
            if(exploring){PathHud(sand);return;}
            if(huntDone && !chosenBoss)
            {
                Text("雙影已擊敗   ·   共獲得 4 顆晶礦",38,25,sand);
                Text("B  整理行囊    ·    3  挑戰守衛    ·    R  回到入口",815,22,Color.white);
                return;
            }
            if(!awake && !huntDone && !chosenBoss)
            {
                Box(350,798,900,78,new Color(.01f,.03f,.06f,.9f));
                Text("左路   1  雙影連戰           中路   3  守衛           右路   2  折光謎窟",794,23,sand);
                Text("WASD  走進路線，或按數字選擇    ·    V  溪谷",831,17,Color.white);
                return;
            }
            if(awake && !won)
            {
                Text(challenge>0?"裂 隙 守 衛   ·   狂怒":"裂 隙 守 衛",27,19,sand);
                Box(644,75,312,7,new Color(.04f,.04f,.08f,.87f));
                Box(645,76,310f*health/7f,5,new Color(1,.44f,.16f));
                for(int i=0;i<5;i++) Box(713+36*i,812,30,6,i<life?new Color(.26f,1,.91f):Color.gray);
            }
            if(t<7 || awake || !huntDone)
            {
                string line=!awake?"向前挑戰守衛    ·    B 製作    ·    F1 隱藏提示":
                    !won?(beamTime>0?"光束鎖定   ·   按 A 或 D 往側邊躲，或按右鍵閃避":charge>0?"落拳前按空白鍵跳起，或按右鍵閃避":"面向守衛，靠近後按住左鍵揮槍     ·     右鍵閃避"):
                    !claimed?"靠近藍色碎晶拾取":!activated?"沿石階登上祭壇":"F  裝上新碎晶，挑戰狂怒守衛     ·     R  保留原裝備重來";
                Text(line,835,20,charge>0?sand:Color.white);
            }
        }

        bool CheckChanges(RenderTexture output)
        {
            bool ok=HideTraveller(2.15f,false) && HideTraveller(2.23f,true)
                && !HideTraveller(2.23f,false) && !HideTraveller(2.36f,true);
            var side=Constrain(new Vector3(4,0,-1),start);
            ok &= side.x<=2.87f && Flat(Constrain(center,center)-center).magnitude>1.909f;
            int original=eye.cullingMask;
            var smaller=new RenderTexture(800,450,24);
            eye.targetTexture=smaller;
            eye.cullingMask &= ~(1<<10);
            eye.Render();
            ok &= lens.MirrorMask==(eye.cullingMask & ~(1<<4));
            eye.cullingMask=original;
            eye.targetTexture=output;
            eye.Render();
            smaller.Release();
            Destroy(smaller);
            ok &= lens.MirrorMask==(original & ~(1<<4));
            Debug.Log("C022 camera, bounds and reflection "+ok);
            pos=center+Vector3.back*2.3f;
            TickSeals(.01f);
            ok &= !activated;
            claimed=true; airborne=true;
            TickSeals(.01f);
            ok &= !activated;
            airborne=false;
            TickSeals(.01f);
            ok &= activated && pulse>.9f;
            pos=start;
            TickSeals(2);
            pos=center+Vector3.back*2.3f;
            TickSeals(.01f);
            ok &= activated && pulse==0;
            ResetRun();
            ok &= !activated && !claimed && opening==0;
            Debug.Log("C023 seal boundaries "+ok);
            awake=true;
            enemyPos=Flat(pos)+Vector3.back;
            yaw=0;
            Swing();
            ok &= health==7 && sparkTime==0;
            enemyPos=Flat(pos)+Vector3.forward*1.15f;
            var barrier=GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrier.layer=9;
            barrier.transform.position=pos+Vector3.forward*.58f+Vector3.up;
            barrier.transform.localScale=new Vector3(1.5f,3,.02f);
            Physics.SyncTransforms();
            Swing();
            ok &= health==7 && sparkTime==0 && Move(pos,Vector3.forward*1.2f).z<pos.z+.58f;
            barrier.SetActive(false);
            Destroy(barrier);
            Physics.SyncTransforms();
            for(int i=0;i<7;i++) Swing();
            Enemy(.05f);
            ok &= won && !claimed && prize.gameObject.activeSelf;
            for(int i=0;i<17;i++) Enemy(.05f);
            float firstReveal=revealTime;
            Enemy(.05f);
            ok &= claimed && !prize.gameObject.activeSelf && revealTime>0 && revealTime<firstReveal;
            ResetRun();
            ok &= !claimed && revealTime==0 && !prize.gameObject.activeSelf;
            Debug.Log("C022 barrier, combat, pickup and reset "+ok);
            return ok;
        }

        IEnumerator Probe()
        {
            var output=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32);
            output.antiAliasing=4;
            eye.targetTexture=output;
            eye.enabled=false;
            hidden=true;
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
            eye.targetTexture=null;eye.enabled=true;hidden=false;
            for(int f=0;f<5;f++)yield return null;
            yield return new WaitForEndOfFrame();
            SaveField("Valley");
            bool checks=CheckField();
            yield return null;
            yield return new WaitForEndOfFrame();
            SaveField("Bridge");
            checks &= CrossField();
            checks &= CheckWorks();
            yield return null;
            yield return new WaitForEndOfFrame();
            SaveField("Tower");
            checks &= QuarryTest();
            yield return null;
            yield return new WaitForEndOfFrame();
            SaveField("Quarry");
            EnterCave();
            hidden=true;eye.enabled=false;eye.targetTexture=output;
            ResetRun();
            checks &= CheckChanges(output);
            checks &= WallCycles(false);
            checks &= WallCycles(true);
            checks &= CheckForge();
            checks &= CheckHunt();
            checks &= PathCheck();
            eye.targetTexture=null;eye.enabled=true;hidden=false;
            BeginHunt();
            for(int i=0;i<48;i++)Step(.02f,Vector2.zero,false,false,false);
            foreach(string screen in new[]{"Hunters","Pack","Mirrors"})
            {
                if(screen=="Mirrors")
                {
                    ResetRun();BeginPaths();
                    for(int j=0;j<60;j++)Step(.02f,new Vector2(.52f,.8f),false,false,false);
                }
                if(screen=="Pack")
                {
                    pack.Add(rock.Ore,4);CreateItem(fang,bladePlan);bagOpen=true;
                }
                yield return null;
                yield return null;
                yield return new WaitForEndOfFrame();
                var snap=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(Application.dataPath,"..",screen+".png"),snap.EncodeToPNG());
                Destroy(snap);
            }
            eye.enabled=false;eye.targetTexture=output;hidden=true;
            ResetRun();
            for(int i=0;i<60;i++) Step(1f/60,Vector2.zero,false,false,false);
            for(int i=0;i<36;i++) Step(1f/60,Vector2.zero,true,false,false);
            eye.targetTexture=null;
            eye.enabled=true;
            hidden=false;
            yield return null;
            yield return new WaitForEndOfFrame();
            var miningHud=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Application.dataPath,"..","Mining.png"),miningHud.EncodeToPNG());
            Destroy(miningHud);
            hidden=true;
            eye.enabled=false;
            eye.targetTexture=output;
            ResetRun();
            bool visuals=Shot("Entrance");
            float begin=Time.realtimeSinceStartup;
            for(int j=0;j<135;j++){Step(1f/60,Vector2.zero,false,false,false);eye.Render(); yield return null;}
            Debug.Log("C020 speed "+135/(Time.realtimeSinceStartup-begin)+" fps");
            for(int j=0;j<122;j++) Step(1f/60,new Vector2(.29f,1),false,false,false);
            hidden=false;
            yield return new WaitForEndOfFrame();
            visuals &= Shot("Warden");
            Debug.Log("C020 battle "+pos+" foe "+enemyPos+" charge "+charge);
            for(int j=0;j<165;j++) Step(1f/60,Vector2.zero,false,false,false);
            bool damaged=life<5;
            bool seenDrop=false, seenBurst=false, cracked=false, open=false;
            for(int j=0;j<255;j++){
                yaw=Angle(Flat(enemyPos-pos));
                Step(1f/60,Flat(enemyPos-pos).magnitude>1.0f?Vector2.up:Vector2.zero,true,false,false);
                if(cuts==2 && opening>.25f && opening<.3f) cracked=true;
                if(!open && cuts>=4 && !won && opening>=1)
                {
                    open=rings.gameObject.activeInHierarchy && chips.gameObject.activeInHierarchy;
                    visuals &= Shot("Exposed");
                }
                if(!seenBurst && burst.enabled && impactMaterial.GetFloat("_Frame")>=2)
                {
                    seenBurst=true;
                    visuals &= Shot("Strike");
                }
                if(!seenDrop && won && !claimed && dropAge>.40f)
                {
                    seenDrop=true;
                    Debug.Log("C022 shard "+prize.position+" hero "+pos+" heading "+yaw+" viewport "+eye.WorldToViewportPoint(prize.position));
                    visuals &= Shot("Shard");
                }
            }
            Debug.Log("C020 combat "+life+" strikes "+cuts+" won "+won+" collected "+claimed);
            for(int j=0;j<120;j++){
                yaw=Angle(Flat(center-pos));pitch=-19;
                Step(1f/60,Flat(center-pos).magnitude>2.55f?Vector2.up:Vector2.zero,false,false,false);
            }
            hidden=true;
            yield return new WaitForEndOfFrame();
            visuals &= Shot("Altar");
            eye.targetTexture=null;
            eye.enabled=true;
            hidden=false;
            yield return null;
            yield return new WaitForEndOfFrame();
            var hud=ScreenCapture.CaptureScreenshotAsTexture();
            var frame=hud.EncodeToPNG();
            visuals &= frame.Length>350000;
            File.WriteAllBytes(Path.Combine(Application.dataPath,"..","Reward.png"),frame);
            Destroy(hud);
            hidden=true;
            eye.enabled=false;
            eye.targetTexture=output;
            pitch=38;
            CameraTick(.2f);
            visuals &= Shot("Seals");
            yaw=175;pitch=8;
            CameraTick(.2f);
            Debug.Log("C022 reverse "+radius+" hidden "+closeCamera);
            visuals &= Shot("Reverse");
            bool victory=won && claimed && activated && cracked && open && cuts==7 && Flat(center-pos).magnitude<2.85f;
            Debug.Log("C023 armour "+cracked+"/"+open+" altar "+activated+" position "+pos);
            bool pass=victory && damaged && visuals && checks
                && seenDrop && seenBurst && impactShader.isSupported && !burst.enabled;
            var firstDrop=pending;
            RollDrop();
            pass &= pending==firstDrop && pending.Ok && pending.Affixes.Count==2 && stand.gameObject.activeInHierarchy;
            EquipAndReturn();
            pass &= equipped==firstDrop && pending==null && !activated && !stand.gameObject.activeSelf && challenge==1;
            pass &= (shield>0?1:0)+(haste>0?1:0)+(recovery>0?1:0)==2;
            Step(.01f,Vector2.zero,false,true,false);
            pass &= Mathf.Abs(cooldown-.82f*(1-recovery))<.001f;
            ResetRun();
            pass &= equipped==firstDrop && cooldown==0 && !claimed && cuts==0;
            awake=true;
            guard.gameObject.SetActive(true);
            enemyPos=Flat(pos)+Vector3.forward*1.15f;
            for(int i=0;i<7;i++) Swing();
            pass &= won && pending!=firstDrop && pending.Affixes.Count==3;
            pass &= CollectOnce() && !CollectOnce();
            claimed=true;activated=true;
            pass &= Comparison().Length>0;
            EquipAndReturn();
            pass &= shield==1 && haste>0 && recovery>0;
            awake=true; enemyPos=Flat(pos)+Vector3.forward*1.15f;
            stateTime=2;charge=.99f;Enemy(.04f);
            pass &= shield==0 && life==5;
            stun=0;charge=.99f;Enemy(.04f);
            pass &= life==4;
            uint prior=seed;
            ResetRun();
            pass &= shield==1 && prior==seed;
            Step(.05f,Vector2.up,false,false,false);
            pass &= Flat(pos-start).magnitude>.22f;
            RollDrop();
            activated=true;claimed=true;
            var keep=equipped;
            ResetRun();
            pass &= equipped==keep && seed!=prior && pending==null;
            Debug.Log("C024 loot, gear, shield and rematch "+pass);
            equipped=null;challenge=0;
            bool beamOK=true;
            challenge=1;
            for(int scenario=0;scenario<4;scenario++)
            {
                ResetRun();
                awake=true;guard.gameObject.SetActive(true);
                pos=new Vector3(0,0,-2);enemyPos=new Vector3(0,0,2);
                stateTime=1;
                for(int j=0;j<60;j++)Enemy(1f/60);
                beamOK &= beamTime>=Freeze;
                if(scenario==1)pos.x=1.4f;
                if(scenario==2)dash=.1f;
                GameObject stop=null;
                if(scenario==3){
                    stop=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    stop.layer=9;stop.transform.position=Vector3.up;
                    Physics.SyncTransforms();
                }
                for(int j=0;j<24;j++){
                    Enemy(1f/60);
                    if(scenario==0 && j==10){
                        pitch=14; Pose(0); CameraTick(.2f);
                        visuals &= Shot("Beam");
                    }
                }
                if(stop){stop.SetActive(false);Destroy(stop);}
                beamOK &= life==(scenario==0?4:5) && beamTime==0 && !beam.gameObject.activeSelf;
            }
            Debug.Log("C025 beam hit, sidestep, dodge, cover "+beamOK);
            pass &= beamOK && visuals;challenge=0;eye.targetTexture=null;output.Release();
            foreach(int rate in new[]{30,60,120})
            {
                ResetRun();
                float dt=1f/rate;
                for(int j=0;j<rate*2;j++) Step(dt,new Vector2(.29f,1),false,false,false);
                for(int j=0;j<rate*2 && charge<.7f;j++) Step(dt,Vector2.zero,false,false,false);
                bool attackStarted=charge>=.7f;
                for(int j=0;j<rate;j++) Step(dt,Vector2.zero,false,false,j==0);
                bool jumpOK=life==5 && !airborne;
                for(int j=0;j<rate*2 && charge<.85f;j++) Step(dt,Vector2.zero,false,false,false);
                bool again=charge>=.85f;
                for(int j=0;j<rate;j++) Step(dt,Vector2.down,false,j==0,false);
                bool dodgeOK=life==5;
                for(int j=0;j<rate*16;j++) Step(dt,Vector2.zero,false,false,false);
                Debug.Log("C020 "+rate+"hz telegraphs="+attackStarted+"/"+again+" jump="+jumpOK+" dodge="+dodgeOK+" fallen="+(life==0));
                pass &= attackStarted && again && jumpOK && dodgeOK && life==0;
            }
            ResetRun();
            pass &= !awake && life==5;
            pass &= !activated && opening==0 && pulse==0 && !chips.gameObject.activeSelf && !rings.gameObject.activeSelf;
            Debug.Log("C030 test "+(pass?"PASS":"FAIL"));
            Application.Quit(pass?0:1);
        }
        bool Shot(string name)
        {
            eye.Render();
            var previous=RenderTexture.active;
            RenderTexture.active=eye.targetTexture;
            var tex=ScreenCaptureViaReadback();
            RenderTexture.active=previous;
            var png=tex.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(Application.dataPath,"..",name+".png"),png);
            Destroy(tex);
            return png.Length>350000;
        }
        Texture2D ScreenCaptureViaReadback()
        {
            var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,1600,900),0,0);
            tex.Apply();
            return tex;
        }
    }
}
