using UnityEngine;
using StarGate.Proposals.G022;
using StarGate.Proposals.FrameStats;
using StarGate.Proposals.G025;
using StarGate.Proposals.G048;
using System.IO;
using System.Collections.Generic;
using StarGate.World;
using System.Globalization;

public sealed partial class ValleyView : MonoBehaviour
{
    public Shader terrainShader;
    public Shader landscape;
    const int Ground=1<<8, Terrain=Ground|(1<<9);
    readonly Dictionary<Vector2Int, MeshFilter> chunks=new Dictionary<Vector2Int, MeshFilter>();
    Material surface;
    Material[] trees;
    ValeGrid world;

    Camera eye;
    CharacterController actor;
    GameObject avatar;
    readonly PadInput pad = new PadInput();
    int view;
    float yaw, pitch = 35, fall;
    readonly TrialHud hud = new TrialHud();
    bool chinese = true;
    string notice = "";
    float until;
    void Tell(string zh, string en)
    {
        notice = chinese ? zh : en;
        until = Time.unscaledTime + 3;
    }
    string LegacyPath { get { return Path.Combine(Application.persistentDataPath, world.Pack==null?"vale-contact-f1.dat":"vale-gather-p1.dat"); } }

    bool crafting,releaseButtons;
    bool sparring;
    string SavePath {get{return world.Pack==null?CampPath:Path.Combine(Application.persistentDataPath,sparring?"vale-practice-p1.dat":world.BridgeMap?"vale-strike-p1.dat":"vale-hunt-p1.dat");}}
    string LightingPath {get{return world.Pack==null?CampPath:Path.Combine(Application.persistentDataPath,"vale-lighting-p1.dat");}}
    string BasinPath {get{return world.Pack==null?CampPath:Path.Combine(Application.persistentDataPath,"vale-basin-p1.dat");}}
    string KeeperPath {get{return world.Pack==null?CampPath:Path.Combine(Application.persistentDataPath,"vale-keeper-p1.dat");}}
    string DiscoveryPath {get{return world.Pack==null?CampPath:Path.Combine(Application.persistentDataPath,"vale-discovery-p1.dat");}}
    string WorkshopPath {get{return world.Pack==null?CampPath:Path.Combine(Application.persistentDataPath,"vale-workshop-p1.dat");}}
    string CampPath {get{return Path.Combine(Application.persistentDataPath,world.Pack==null?"vale-free-camp.dat":"vale-pack-camp.dat");}}
    Material Paint(string hex)
    {
        var mat = new Material(terrainShader);
        mat.color = new Color32(byte.Parse(hex.Substring(0,2), NumberStyles.HexNumber),
            byte.Parse(hex.Substring(2,2), NumberStyles.HexNumber),
            byte.Parse(hex.Substring(4,2), NumberStyles.HexNumber),255);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", .08f);
        return mat;
    }

    void Start()
    {
        StaminaRun.TryCreateInitial(running,out stamina);
        Application.targetFrameRate = 90;
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-trialCheck") >= 0)
            Application.runInBackground = true;
        world = new ValeGrid(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-freeBuild")<0,System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-trialCheck")<0);
        if(world.BridgeMap){yaw=180;pitch=38.5f;material=3;}
        sparring=world.BridgeMap&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-sparring")>=0;
        if(sparring)
        {
            world.Edit(96,104,112,8,0);world.Edit(96,96,112,8,0);
            world.Guard.Won=true;yaw=0;pitch=0;
        }
        surface = new Material(landscape);
        trees=new[]{Paint("67432E"),Paint("175252"),Paint("49836A"),Paint("CC6132"),Paint("FFA644")};
        CreateGuard();CreateEvents();CreateEcho();CreateHunt();CreateGale();
        Landmarks.Arch(Paint("D88B35"),Paint("12DFC1"));
        var sun = new GameObject("Dawn").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(38, -38, 0);
        sun.color = new Color(1,.89f,.71f);
        sun.intensity = 1.28f;
        sun.shadows = LightShadows.Soft;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.55f,.62f,.72f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 22;
        RenderSettings.fogEndDistance = 88;
        eye = new GameObject("View").AddComponent<Camera>();
        effects=new StrikeEffects(eye,surface,new[]{null,Paint("865731"),Paint("D4A358"),Paint("934325"),Paint("26D6CC")});
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = RenderSettings.fogColor = new Color(.73f,.85f,.91f);
        eye.nearClipPlane = .05f;
        actor = new GameObject("Player").AddComponent<CharacterController>();
        actor.height = 3f;
        actor.center = Vector3.up * 1.5f;
        actor.radius = .42f;
        actor.stepOffset = .48f;
        avatar = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        avatar.GetComponent<Collider>().enabled = false;
        avatar.transform.SetParent(actor.transform, false);
        avatar.transform.localPosition = actor.center;
        avatar.transform.localScale = new Vector3(.84f,1.5f,.84f);
        avatar.GetComponent<Renderer>().sharedMaterial = Paint("B82F30");
        CreateLighting();CreateBridge();CreateStriker();
        Reload();
        PositionCamera();
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-trialCheck") >= 0)
            StartCoroutine(CheckScene());
        else if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-previewGrid")>=0)
            StartCoroutine(Preview());
    }

    System.Collections.IEnumerator CheckScene()
    {
        // Dedicated run in a new process. No input injection or access to player saves.
        yield return null;
        Debug.Log("Starting grid checks");
        Physics.SyncTransforms();
        int casts = 0;
        foreach (int x in new int[]{ -32, -1, 0, 31, 32, 63 })
        foreach (int z in new int[]{ -32, -1, 0, 31, 32, 63 })
        {
            RaycastHit hit;
            if (!Physics.Raycast(new Vector3(x+.5f,40,z+.5f),Vector3.down,out hit,45,Terrain))
                throw new System.Exception("Collision hole");
            if (hit.normal.y<.1f) throw new System.Exception("Invalid slope");
            casts++;
        }
        if(Mathf.Abs(ArmLength(1,5,true,2.05f,.05f)-2)>.001f||
            ArmLength(1,5,false,0,.1f)>2.001f||
            Mathf.Abs(ArmLength(1,5,false,0,.2f)-2.4f)>.001f||
            ArmLength(1,5,true,.2f,.01f)>.151f||ArmLength(0,0,false,0,.01f)!=0)
            throw new System.Exception("Camera recovery");
        Debug.Log("CAMERA_PASS obstruction, delay, smooth release, re-entry, first person");
        for (view=0;view<3;view++) {PositionCamera();yield return null;}
        view=0;
        actor.Move(Vector3.down);
        if(!actor.isGrounded) throw new System.Exception("Spawn");
        // Exercise the same ray and hold path as the player's mouse and pad.
        Vector3 testHead=new Vector3(16.5f,14.55f,8.5f);
        Vector3 surfacePoint=new Vector3(16.5f,12,12.5f);
        Ray down=new Ray(testHead,surfacePoint-testHead);
        Act(down,testHead,false,true,.02f);
        if(world.Block(16,12,12)!=2)throw new System.Exception("Placement");
        Act(down,testHead,false,true,.02f);
        if(world.Block(16,13,12)!=0)throw new System.Exception("Unwanted tower");
        int count=world.Count;
        Act(new Ray(testHead,Vector3.up),testHead,false,true,.02f);
        Act(new Ray(testHead,new Vector3(25,12,12)-testHead),testHead,false,true,.02f);
        if(world.Count!=count)throw new System.Exception("Air or range");
        RaycastHit obstacle;
        Vector3Int root,side;
        if(Pick(new Ray(new Vector3(16.5f,16,13.5f),Vector3.down),new Vector3(16.5f,13,11.5f),out obstacle,out root,out side))
            throw new System.Exception("Through wall");
        CancelAction();
        if(Place(new Vector3Int(16,11,8),Vector3Int.up))throw new System.Exception("Inside player");
        Ray wall=new Ray(testHead,new Vector3(16.5f,12.5f,12)-testHead);
        Act(wall,testHead,true,false,.05f);
        if(work.Progress<=0||world.Block(16,12,12)==0)throw new System.Exception("Instant break");
        Act(wall,testHead,false,false,.05f);
        if(work.Progress!=0)throw new System.Exception("Release");
        for(int i=0;i<21;i++)Act(wall,testHead,true,false,.05f);
        if(world.Block(16,12,12)!=0||world.Block(16,11,12)!=1)throw new System.Exception("Hold");
        CancelAction();
        Debug.Log("CONTACT_PASS reach air wall actor release hold");
        Vector3 probe=new Vector3(16.05f,40,12.06f);
        RaycastHit hitTest;
        if(world.Pack==null||world.Pack.Count(2)!=5)throw new System.Exception("Recovered block");
        for(int i=0;i<9;i++)Act(down,testHead,true,false,.05f);
        if(world.Pack.Count(1)!=1||world.Block(16,11,12)!=0)throw new System.Exception("Harvest");
        material=1;
        Act(down,testHead,false,true,.02f);
        // The bottom of a fresh pit can be outside arm's reach. Step closer.
        if(world.Pack.Count(1)!=0)
        {
            var close=new Vector3(16.5f,14.55f,11.5f);
            Act(new Ray(close,new Vector3(16.5f,11,12.5f)-close),close,false,true,.02f);
        }
        if(world.Pack.Count(1)!=0||world.Block(16,11,12)!=1)throw new System.Exception("Replant");
        Debug.Log("PACK_PASS mined soil, recovered sandstone, rebuilt ground");
        CancelAction();
        Bed(down,testHead);
        if(!world.Camp.Bound||!roll.activeSelf)throw new System.Exception("Bed placement");
        Spawn();actor.Move(Vector3.down);
        if(!actor.isGrounded||actor.transform.position.z<11)throw new System.Exception("Bed landing");
        Bed(down,testHead);
        if(world.Camp.Bound||roll.activeSelf)throw new System.Exception("Fold");
        Debug.Log("CAMP_PASS pitch return fold");
        hud.Make(world);
        if(world.Pack.Life(6)!=12||world.Pack.Count(5)!=1)throw new System.Exception("Workshop");
        string checkFile=Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid().ToString("N")+".dat");
        try
        {
            CancelAction();material=2;
            Act(down,testHead,false,true,.02f);CancelAction();
            for(int stepIndex=0;stepIndex<7;stepIndex++)Act(down,testHead,true,false,.08f);
            if(world.Pack.Life(6)!=11||world.Block(16,12,12)!=0)throw new System.Exception("Pick wear");
            world.Save(checkFile);
            var restored=ValeGrid.Load(checkFile);
            if(restored.Pack.Life(6)!=11||restored.Craft(8,1,false)!=CraftResult.Done||restored.Pack.Life(6)!=12)
                throw new System.Exception("Pick restore");
        }
        finally{if(File.Exists(checkFile))File.Delete(checkFile);}
        Debug.Log("CRAFT_PASS automatic handles, pick, strike, save, repair");
        if(!world.Edit(96,104,112,8,0)||world.Discovery!=1||
           !world.Edit(96,96,112,8,0)||world.Discovery!=2||!world.VeinPresent)
            throw new System.Exception("Clue progression");
        world.Undo();
        if(world.Discovery!=2)throw new System.Exception("Lost discovery");
        Debug.Log("DISCOVERY_PASS uncover, reveal, retain");
        TestKeeper();
        TestLighting();
        TestEcho();TestGale();TestHunt();TestBridge();TestStriker();
        world=new ValeGrid();
        Reload();
        for(int s=1;s<=32;s*=2)
        {
            if(!world.Edit(128,96-s,96,s,0))throw new System.Exception("Dig "+s);
            Rebuild(0,0);
            if(!Physics.Raycast(probe,Vector3.down,out hitTest,45,Ground)||Mathf.Abs(hitTest.point.y-(12-s/8f))>.01f)
                throw new System.Exception("Dig collision "+s);
            world.Undo();
        }
        for(int i=14;i<19;i++)world.Edit(i*8,96,96,8,2);
        Rebuild(0,0);
        if(!Physics.Raycast(probe,Vector3.down,out hitTest,45,Ground)||Mathf.Abs(hitTest.point.y-13)>.01f)
            throw new System.Exception("Bridge collision");
        if(GameObject.Find("Sunskate")!=null||GameObject.Find("Seed")!=null)throw new System.Exception("Unexpected delivery");
        Debug.Log("SANDBOX_PASS bridge built without automatic delivery");
        // Keep the experimental route fixture isolated to this diagnostic process.
        var ferry=new SkyFerry(Paint("EAA74D"),Paint("25E7D2"),Paint("FF6950"));
        ferry.Connect(world.Route());
        ferry.Tick(2.6f);
        if(ferry.Loads!=1)throw new System.Exception("Delivery");
        world.Edit(128,96,96,8,0);
        ferry.Connect(world.Route());
        if(ferry.Linked)throw new System.Exception("Broken path");
        world.Undo();
        if(world.Route().Count!=7)throw new System.Exception("Undo");
        Debug.Log("GRID_PASS casts="+casts+" chunks="+chunks.Count+" sizes=6 ferry undo");
        Application.Quit(0);
    }

    bool previewStrike;
    System.Collections.IEnumerator Preview()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(3);
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-previewOnly")>=0 &&
           System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-previewStrike")>=0)
        {
            previewStrike=true;
            world.Camp.Pitch(14,12,10,false);UpdateRoll();
            var ray=new Ray(eye.transform.position,eye.transform.forward);
            for(int i=0;i<5;i++)Act(ray,ray.origin,true,false,.06f);
            effects.Tick(.07f);
            yield return null;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-previewCraft")>=0)
        {previewStrike=true;crafting=true;yield return null;}
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-previewGuard")>=0&&
           System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-previewOnly")>=0)
        {
            previewStrike=true;
            world.Edit(96,104,112,8,0);world.Edit(96,96,112,8,0);Reload();
            MoveToKeeper();view=1;yaw=0;pitch=20;PositionCamera();
            for(int i=0;i<8;i++)GuardFrame(.1f);
            yield return null;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-previewPool")>=0&&
           System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-previewOnly")>=0)
        {
            previewStrike=true;
            world.Edit(168,96,120,8,0);Reload();
            actor.enabled=false;actor.transform.position=new Vector3(19.3f,12.02f,15.3f);actor.enabled=true;
            view=0;yaw=46;pitch=33;PositionCamera();PoolFrame(.03f);RingBell();
            for(int i=0;i<12;i++)PoolFrame(.05f);
            yield return null;
        }
        var args=System.Environment.GetCommandLineArgs();
        if(System.Array.IndexOf(args,"-previewOnly")>=0&&System.Array.IndexOf(args,"-previewLamps")>=0)
        {
            previewStrike=true;LampPreview(54);
            orderOpen=System.Array.IndexOf(args,"-previewOrder")>=0;
            yield return null;
        }
        if(System.Array.IndexOf(args,"-previewOnly")>=0&&System.Array.IndexOf(args,"-previewEcho")>=0)
        {
            previewStrike=true;EchoSetup(System.Array.IndexOf(args,"-previewGate")<0);
            if(System.Array.IndexOf(args,"-previewStair")>=0)
            {
                EchoMove(new Vector3(23.35f,12.04f,16.48f),85,50);
                PoolFrame(0);
            }
            yield return null;
        }
        if(System.Array.IndexOf(args,"-previewOnly")>=0&&System.Array.IndexOf(args,"-previewGale")>=0)
        {
            previewStrike=true;GaleSetup();
            EchoMove(new Vector3(33.5f,5.03f,21.08f),-9,20);windClock=1.45f;GaleFrame(0);yield return null;
        }
        if(System.Array.IndexOf(args,"-previewOnly")>=0&&System.Array.IndexOf(args,"-previewHunt")>=0)
        {
            previewStrike=true;HuntSetup();
            for(int n=0;n<10;n++)HuntFrame(.1f,false);
            yield return null;
        }
        if(world.BridgeMap&&System.Array.IndexOf(args,"-previewBridge")>=0&&System.Array.IndexOf(args,"-previewOnly")>=0)
        {
            previewStrike=true;BridgeFrame(0);yield return null;
        }
        if(System.Array.IndexOf(args,"-previewOnly")>=0&&System.Array.IndexOf(args,"-previewSwing")>=0)
        {
            previewStrike=true;HuntSetup();StrikeFrame(.016f,false,false,false);StrikeFrame(.016f,true,false,false);
            AnimateStriker(.085f);yield return null;
        }
        if(System.Array.IndexOf(args,"-previewOnly")>=0&&System.Array.IndexOf(args,"-previewDig")>=0)
        {
            previewStrike=true;StrikeFrame(.02f,false,false,false);
            for(int i=0;i<10;i++){StrikeFrame(.05f,true,false,false);BridgeFrame(0);AnimateStriker(.05f);}
            yield return null;
        }
        yield return new WaitForEndOfFrame();
        var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
        File.WriteAllBytes(Path.Combine(Application.dataPath,"..","preview.png"),image.EncodeToPNG());
        Destroy(image);
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-previewOnly")>=0)Application.Quit(0);
    }

    void Reload()
    {
        ClearEcho();ResetPool();windClock=confirmTime=0;GaleFrame(0);
        ResetLighting();
        CancelAction();
        for(int x=-1;x<=1;x++)
            for(int z=-1;z<=1;z++)Rebuild(x,z);
        UpdateRoll();
        Physics.SyncTransforms();
        Spawn();
    }

    GameObject roll;
    void UpdateRoll()
    {
        if(!world.Camp.Bound){if(roll)roll.SetActive(false);return;}
        if(!roll)
        {
            roll=new GameObject("Trail bed");
            var wood=Paint("673C29");
            var fabric=Paint("27757C");
            var linen=Paint("FFDE9D");
            var coral=Paint("D66B3F");
            RollPart(0,.045f,.94f,.09f,2.89f,wood);
            RollPart(.02f,.135f,.9f,.10f,2.81f,linen);
            RollPart(-.36f,.21f,.94f,.09f,2.03f,fabric);
            RollPart(1.01f,.24f,.78f,.17f,.48f,linen);
            RollPart(.54f,.27f,.95f,.04f,.14f,coral);
            RollPart(-1.15f,.27f,.95f,.04f,.08f,coral);
        }
        var p=world.Camp.Center;
        roll.transform.SetPositionAndRotation(new Vector3(p.X+.5f,p.Y,p.Z+.5f),Quaternion.Euler(0,world.Camp.Across?90:0,0));
        roll.SetActive(true);
    }
    void RollPart(float z,float y,float width,float height,float length,Material paint)
    {
        var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.GetComponent<Collider>().enabled=false;
        part.transform.SetParent(roll.transform,false);
        part.transform.localPosition=new Vector3(0,y,z);
        part.transform.localScale=new Vector3(width,height,length);
        part.GetComponent<Renderer>().sharedMaterial=paint;
    }
    void Bed(Ray ray,Vector3 head)
    {
        CancelAction();
        RaycastHit hit;
        Vector3Int a,n;
        if(!Pick(ray,head,out hit,out a,out n)||n!=Vector3Int.up)
        {Tell("請瞄準附近的平地","Aim at nearby flat ground");return;}
        a+=n;
        if(world.Camp.Contains(a.x,a.y,a.z))
        {
            world.Camp.Fold();Tell("已收起睡墊","Bedroll packed");
        }
        else if(world.Camp.Pitch(a.x,a.y,a.z,Mathf.Abs(ray.direction.x)>Mathf.Abs(ray.direction.z)))
            Tell("已鋪好睡墊，R 返回床邊","Bed set. Return home to respawn.");
        else Tell("需要連續三格平地和足夠淨空","Need three clear, level tiles");
        UpdateRoll();
    }
    JumpState jump;
    StaminaState stamina;
    readonly StaminaConfig running=new StaminaConfig(100,15,22,30,.55f);
    readonly JumpConfig jumping=new JumpConfig(.105f,.125f,.18f);
    readonly FrameStats frames=new FrameStats(300,22);
    float nextStats;
    string performance="";
    void Spawn()
    {
        ResetGuard();
        cameraView=-1;
        ResetBridge();ResetStriker();
        var safe=world.Camp.Resolve();
        CancelAction();
        actor.enabled=false;
        if(safe.Found)
        {
            var p=safe.Position;
            actor.transform.position=new Vector3(p.X+.5f,p.Y+.025f,p.Z+.5f);
            if(world.Camp.Bound&&!safe.UsedBed)Tell("床旁受阻，已回安全起點","Bed blocked. Returned to origin.");
        }
        else
        {
            RaycastHit top;
            if(Physics.Raycast(new Vector3(16.5f,40,8.5f),Vector3.down,out top,45,Terrain))
                actor.transform.position=top.point+Vector3.up*.025f;
            Tell("附近無安全落點，已返回地表","No clear space. Returned to surface.");
        }
        if(sparring&&!world.Camp.Bound&&world.Block(10,11,12)!=0&&world.Block(10,12,12)==0&&
           world.Block(10,13,12)==0&&world.Block(10,14,12)==0)
        {
            actor.transform.position=new Vector3(10.5f,12.03f,12.5f);yaw=0;pitch=0;
        }
        actor.enabled=true;
        jump=JumpWindow.CreateInitialState();
        fall=0;
    }

    void Rebuild(int cx,int cz)
    {
        if(cx < -1 || cx>1 || cz < -1 || cz>1)return;
        var key=new Vector2Int(cx,cz);
        MeshFilter filter;
        if(!chunks.TryGetValue(key,out filter))
        {
            var tile=new GameObject("Hills "+key);
            tile.layer=8;
            tile.transform.SetParent(transform,false);
            filter=tile.AddComponent<MeshFilter>();
            tile.AddComponent<MeshRenderer>().sharedMaterial=surface;
            tile.AddComponent<MeshCollider>();
            chunks.Add(key,filter);
        }
        Mesh old=filter.sharedMesh;
        filter.sharedMesh=new ValeMesh().Build(world,cx,cz,true);
        filter.GetComponent<MeshCollider>().sharedMesh=filter.sharedMesh;
        if(old)Destroy(old);
        MeshFilter forest;
        if(filter.transform.childCount==0)
        {
            var grove=new GameObject("Pines");
            grove.transform.SetParent(filter.transform,false);
            forest=grove.AddComponent<MeshFilter>();
            grove.AddComponent<MeshRenderer>().sharedMaterials=trees;
        }
        else forest=filter.transform.GetChild(0).GetComponent<MeshFilter>();
        var previous=forest.sharedMesh;
        forest.sharedMesh=new Landmarks().Grove(filter.GetComponent<MeshCollider>(),cx,cz);
        if(previous)Destroy(previous);
    }

    int cameraView=-1;
    CameraRigState cameraArm;
    static readonly CameraRigConfig Lens=new CameraRigConfig{
        MinDistance=0,MaxDistance=28,CollisionPadding=.05f,PullInSpeed=0,RecoverDelay=.2f,RecoverSpeed=4
    };
    float ArmLength(int mode,float desired,bool blocked,float hitDistance,float dt)
    {
        string error;
        if(cameraView!=mode)
        {
            CameraRig.TryCreateState(desired,Lens,out cameraArm,out error);
            cameraView=mode;
        }
        CameraRigState next;
        if(!CameraRig.TryStep(cameraArm,new CameraRigInput{Mode=(CameraViewMode)mode,DesiredDistance=desired,
            HasOcclusion=blocked,HitDistance=hitDistance,DeltaTime=dt},Lens,out next,out error))return 0;
        cameraArm=next;
        return next.CurrentDistance;
    }
    void PositionCamera()
    {
        var head = actor.transform.position + Vector3.up * EyeHeight;
        Quaternion rotation = Quaternion.Euler(view == 2 ? 70 : pitch,yaw,0);
        float distance = view == 2 ? 28 : view == 1 ? 6 : 0;
        // Use the same swept path as the offset camera, including beside a wall.
        Vector3 back=rotation*(view==1?new Vector3(.26f,0,-1).normalized:Vector3.back);
        RaycastHit hit=default(RaycastHit);
        bool blocked=view!=0&&(Physics.CheckSphere(head,.18f,Terrain)||
            Physics.SphereCast(head,.18f,back,out hit,distance,Terrain));
        distance=ArmLength(view,distance,blocked,hit.distance,Time.deltaTime);
        avatar.SetActive(distance > .65f);
        Vector3 cameraPos=head+back*distance;
        if(view==1)rotation=Quaternion.LookRotation(head+rotation*Vector3.forward*4-cameraPos,Vector3.up);
        eye.transform.SetPositionAndRotation(cameraPos,rotation);
    }

    const float EyeHeight=2.55f, Reach=5f;
    readonly BlockWork work=new BlockWork();
    StrikeEffects effects;
    byte material=2;
    bool laying;
    Vector3Int firstNormal;
    int firstLayer;
    Vector3 impact;

    void StopMining()
    {
        work.Cancel();
        effects.Clear();
    }
    void CancelAction()
    {
        hands.Interrupt();laying=false;
        StopMining();
    }
    void Mark(HashSet<Vector2Int> dirty,int x,int z)
    {
        for(int i=(x-2)>>5;i<=(x+2)>>5;i++)
        for(int j=(z-2)>>5;j<=(z+2)>>5;j++)dirty.Add(new Vector2Int(i,j));
    }
    void Refresh(HashSet<Vector2Int> dirty)
    {
        foreach(var c in dirty)Rebuild(c.x,c.y);
        shown=-1;UpdateLighting();
        UpdateRoll();
        Physics.SyncTransforms();
    }
    void Changed(Vector3Int cell)
    {
        var dirty=new HashSet<Vector2Int>();
        Mark(dirty,cell.x,cell.z);
        Refresh(dirty);
    }
    // Camera and player must both have a clear line to this exact physical face.
    bool Pick(Ray ray,Vector3 head,out RaycastHit hit,out Vector3Int anchor,out Vector3Int normal)
    {
        anchor=normal=Vector3Int.zero;
        if(!Physics.Raycast(ray,out hit,Reach+7,Terrain))return false;
        if((hit.point-head).sqrMagnitude>Reach*Reach||Vector3.Dot(head-hit.point,hit.normal)<=0)return false;
        if(Physics.Linecast(head,hit.point+hit.normal*.006f,Terrain))return false;
        normal=Vector3Int.RoundToInt(hit.normal);
        anchor=Vector3Int.FloorToInt(hit.point-hit.normal*.003f);
        return world.Block(anchor.x,anchor.y,anchor.z)!=0;
    }
    bool Place(Vector3Int anchor,Vector3Int normal)
    {
        var dest=anchor+normal;
        int layer=dest.x*normal.x+dest.y*normal.y+dest.z*normal.z;
        if(laying&&(normal!=firstNormal||layer!=firstLayer))return false;
        if(new Bounds((Vector3)dest+Vector3.one*.5f,Vector3.one*.998f).Intersects(actor.bounds))return false;
        if(world.Pack!=null&&world.Pack.Count(material)==0)
        {
            Tell("材料用完了，先採集或換材料","Empty stack. Gather or switch material.");
            return false;
        }
        if(!BlockWork.Attach(world,anchor.x,anchor.y,anchor.z,normal.x,normal.y,normal.z,material,laying))return false;
        firstLayer=layer;
        firstNormal=normal;
        laying=true;
        Changed(dest);
        return true;
    }
    void Act(Ray ray,Vector3 head,bool dig,bool place,float dt)
    {
        if(!place)laying=false;
        if(dig==place){CancelAction();return;}
        RaycastHit hit;
        Vector3Int a,n;
        if(!Pick(ray,head,out hit,out a,out n)){StopMining();return;}
        if(place)
        {
            StopMining();
            Place(a,n);
            return;
        }
        byte mat=world.Block(a.x,a.y,a.z);
        float prior=work.Progress;
        int pick=world.Pack==null?0:world.Pack.ActivePick;
        bool breaks=pick!=0&&world.Pack.Speed(mat)>1&&world.Pack.Life(pick)==1;
        int stage=world.Discovery;
        bool boosted=world.Guard.Won&&world.Guard.Charge==2&&pick!=0&&(mat==2||mat==4);
        bool broken=work.Mine(world,a.x,a.y,a.z,dt);
        if(!broken&&prior>0&&work.Progress==0&&world.Pack!=null&&world.LastError!=InventoryError.None)
        {
            if(world.LastError==InventoryError.Overweight)Tell("負重已滿，先用掉一些材料","Too heavy. Build to free weight.");
            else Tell("背包格數已滿，先用掉一些材料","No free slots. Use some materials.");
        }
        if(broken&&stage!=world.Discovery)
        {
            if(world.Discovery==2)Tell("守衛已醒。閃開後打青色核心","Dodge, then hit the cyan core.");
            else Tell(DiscoveryText(true),DiscoveryText(false));
            until=Time.unscaledTime+5;
        }
        else if(broken&&breaks)Tell("鎬已損壞","Pick broke");
        if(broken||work.Strike)effects.Hit(hit.point,hit.normal,mat,broken);
        if(broken)
        {
            if(boosted){chargeFlash=.75f;PlayPulse(1.22f);effects.Hit(hit.point,hit.normal,4,true);}
            if((mat==2||mat==4)&&world.EchoPick)EchoPulse(a);
            effects.Clear();Changed(a);return;
        }
        if(work.Progress==0){effects.Clear();return;}
        if(prior==0||work.Progress<=prior||Mathf.Abs(Vector3.Dot(hit.point-impact,hit.normal))>.01f)
            impact=hit.point;
        effects.Crack(a,impact,work.Progress);
    }
    void Controls()
    {
        int scroll=System.Math.Sign(Input.mouseScrollDelta.y);
        if(pad.Build||scroll!=0)
        {
            material=(byte)(1+(material+3+(pad.Build?1:scroll))%4);
            CancelAction();
        }
        if(pad.Undo||(Input.GetKeyDown(KeyCode.Z)&&(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl))))
        {
            CancelAction();
            var dirty=new HashSet<Vector2Int>();
            foreach(int k in world.Undo())Mark(dirty,ValeGrid.X(k),ValeGrid.Z(k));
            Refresh(dirty);return;
        }
        var ray=new Ray(eye.transform.position,eye.transform.forward);
        Vector3 head=actor.transform.position+Vector3.up*EyeHeight;
        if(Input.GetKeyDown(KeyCode.B)||pad.Level){Bed(ray,head);return;}
        if(Input.GetKeyDown(KeyCode.C))
        {
            RaycastHit hit;
            Vector3Int a,n;
            if(Pick(ray,head,out hit,out a,out n))material=world.Block(a.x,a.y,a.z);
            CancelAction();return;
        }
        StrikeFrame(Time.deltaTime,Input.GetMouseButton(0),pad.Dig,Input.GetMouseButton(1)||pad.Place);
    }

    string DiscoveryText(bool zh)
    {
        if(world.Discovery==0)return world.BellDiscovered?(zh?"古鐘 · 已發現晶獸足跡":"Bell / Fawn tracks found"):"";
        if(world.Discovery==1)return zh?"再挖一格會喚醒守衛，留意紅圈":"Dig deeper to wake the guard.";
        if(!world.VeinPresent)return zh?"遺跡石刻 · 礦脈已挖開":"Glyph / Vein uncovered";
        Vector3 offset=new Vector3(10.5f,0,16.5f)-actor.transform.position;
        offset.y=0;
        if(offset.magnitude<.7f)return zh?"石刻指向腳下的青晶":"Jade directly below";
        Vector3 local=Quaternion.Euler(0,-yaw,0)*offset;
        string direction=Mathf.Abs(local.x)>Mathf.Abs(local.z)?
            (local.x>0?(zh?"右":"right"):(zh?"左":"left")):(local.z>0?(zh?"前":"ahead"):(zh?"後":"behind"));
        return (zh?"遺跡石刻 · 青晶 ":"Glyph / Jade ")+direction+" "+Mathf.RoundToInt(offset.magnitude)+" m";
    }
    string Label()
    {
        switch(material)
        {
            case 1:return chinese?"土":"Earth";
            case 2:return chinese?"砂岩":"Sandstone";
            case 3:return chinese?"赤木":"Wood";
            default:return chinese?"青晶":"Jade";
        }
    }

    void Update()
    {
        if(previewStrike)return;
        pad.Poll();
        if (Input.GetKeyDown(KeyCode.F2)) { chinese = !chinese; notice = ""; }
        if(orderOpen){OrderInput();return;}
        bool toggle=Input.GetKeyDown(KeyCode.E)||pad.Larger;
        if(crafting)
        {
            if(toggle||Input.GetKeyDown(KeyCode.Escape)||pad.Pause)
            {
                crafting=false;releaseButtons=true;Cursor.lockState=CursorLockMode.Locked;
            }
            else if(Input.GetKeyDown(KeyCode.UpArrow))hud.SelectRecipe(-1,0);
            else if(Input.GetKeyDown(KeyCode.DownArrow)||pad.Build)hud.SelectRecipe(1,0);
            else if(Input.GetKeyDown(KeyCode.LeftArrow))hud.SelectRecipe(0,-1);
            else if(Input.GetKeyDown(KeyCode.RightArrow)||pad.Smaller)hud.SelectRecipe(0,1);
            else if(Input.GetKeyDown(KeyCode.Return)||pad.Confirm)hud.Make(world);
            return;
        }
        if(toggle&&world.Pack!=null&&Cursor.lockState==CursorLockMode.Locked)
        {
            CancelAction();hud.SelectRecipe(0,0);crafting=true;Cursor.lockState=CursorLockMode.None;return;
        }
        if(releaseButtons)
        {
            if(Input.GetMouseButton(0)||Input.GetMouseButton(1)||pad.Dig||pad.Place||pad.Jump)return;
            releaseButtons=false;
        }
        if (Input.GetKeyDown(KeyCode.Escape) || (pad.Pause && Cursor.lockState == CursorLockMode.Locked))
        {
            CancelAction();
            Cursor.lockState = CursorLockMode.None;
            Tell("暫停","Paused");
            return;
        }
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            CancelAction();
            if (Input.GetMouseButtonDown(0) || pad.Pause) { Cursor.lockState = CursorLockMode.Locked; notice = "";releaseButtons=true; }
            return;
        }
        if (Input.GetKeyDown(KeyCode.V) || pad.ChangeView) { CancelAction();view = (view+1)%3; }
        effects.Tick(Time.deltaTime);
        yaw += Input.GetAxisRaw("Mouse X") * 2 + pad.Look.x * 135 * Time.deltaTime;
        pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2 - pad.Look.y * 110 * Time.deltaTime,-80,85);
        Vector3 move = new Vector3(Input.GetAxisRaw("Horizontal")+pad.Move.x,0,Input.GetAxisRaw("Vertical")+pad.Move.y);
        frames.TryRecord(Time.unscaledDeltaTime*1000);
        if(Time.unscaledTime>=nextStats)
        {
            var sample=frames.GetSummary();
            performance="P50 "+sample.P50Ms.ToString("0.0")+" ms   P95 "+sample.P95Ms.ToString("0.0")+" ms";
            nextStats=Time.unscaledTime+1;
        }
        stamina=StaminaRun.Step(stamina,running,Input.GetKey(KeyCode.LeftShift)||pad.Sprint,move.sqrMagnitude>.01f,Time.deltaTime).State;
        move=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(move,1)*(stamina.IsSprinting?(world.Equipped(StarGate.World.Rune.Wind)?9.44f:8f):5f);
        JumpStepResult step;
        if(JumpWindow.TryStep(jump,jumping,new JumpInput(actor.isGrounded,Input.GetKey(KeyCode.Space)||pad.Jump,Time.deltaTime),out step))
        {
            jump=step.NextState;
            if(step.JumpTriggered)fall=8;
            else if(actor.isGrounded)fall=-2;
        }
        fall = Mathf.Max(-35,fall - 20 * Time.deltaTime);
        actor.Move((move + Vector3.up * fall) * Time.deltaTime);
        if (actor.transform.position.y < -4 || Input.GetKeyDown(KeyCode.R) || pad.ReturnHome) Spawn();
        try
        {
            if (Input.GetKeyDown(KeyCode.F5)) { world.Save(SavePath); Tell("已儲存","Terrain saved"); }
            if (Input.GetKeyDown(KeyCode.F9)) { var loaded=ValeGrid.Load(ReadPath());
                if(loaded.BridgeMap!=world.BridgeMap||(loaded.Pack==null)!=(world.Pack==null))throw new InvalidDataException();
                CancelAction();world=loaded;Reload(); Tell("已讀取存檔","Terrain restored"); }
        }
        catch (FileNotFoundException) { Tell("還沒有存檔","No save yet"); }
        catch (System.Exception e) { Debug.LogWarning(e.Message); Tell("存讀失敗，請查看紀錄","Save or load failed"); }
        PositionCamera();
        GuardFrame(Time.deltaTime);
        bool pushed=GaleFrame(Time.deltaTime);
        PoolFrame(Time.deltaTime);
        LampFrame(Time.deltaTime);
        if(orderOpen)return;
        if(view!=2&&!pushed)Controls();else CancelAction();
        BridgeFrame(Time.deltaTime);AnimateStriker(Time.deltaTime);
    }

    void OnGUI()
    {
        if(orderOpen)
        {
            int click=hud.DrawOrder(world,LampStatus(),chinese,pad.Connected,selection);
            if(click>=0)OrderAction(click);
            return;
        }
        if(crafting){hud.DrawWorkshop(world,chinese,pad.Connected);return;}
        bool active=previewStrike||Cursor.lockState==CursorLockMode.Locked;
        hud.Sparring=sparring;hud.Fighting=world.Guard.Active||world.Arena.Phase!=HuntPhase.Idle;
        hud.BridgeFocus=NearBridge();
        hud.HandHint=HandHint();hud.Mining=work.Progress;
        hud.Draw(chinese,pad.Connected,active,view,world.Count,DiscoveryText(chinese)+(world.Discovery!=0&&world.BellDiscovered?(chinese?"  ·  古鐘":"  / Bell"):""),Time.unscaledTime<until?notice:active&&!NearBridge()&&!hud.Fighting?Label():"",world.Pack,material,stamina.Current,performance);
        if(active){DrawGuard();if(!BridgeHint()&&!DrawLampHint())DrawEventHint();}
    }
}
