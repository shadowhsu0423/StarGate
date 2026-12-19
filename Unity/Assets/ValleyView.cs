using UnityEngine;
using System.IO;
using System.Collections.Generic;
using StarGate.World;
using System.Globalization;

public sealed class ValleyView : MonoBehaviour
{
    public Shader terrainShader;
    public Shader landscape;
    const int Ground=1<<8, Terrain=Ground|(1<<9);
    readonly Dictionary<Vector2Int, MeshFilter> chunks=new Dictionary<Vector2Int, MeshFilter>();
    SkyFerry ferry;
    Material surface;
    Material[] trees;
    ValeGrid world;

    Camera eye;
    CharacterController actor;
    GameObject avatar;
    readonly PadInput pad = new PadInput();
    int view;
    float yaw, pitch = 21, fall;
    readonly TrialHud hud = new TrialHud();
    bool chinese = true;
    string notice = "";
    float until;
    void Tell(string zh, string en)
    {
        notice = chinese ? zh : en;
        until = Time.unscaledTime + 3;
    }
    string SavePath { get { return Path.Combine(Application.persistentDataPath, "vale-grid-e1.dat"); } }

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
        Application.targetFrameRate = 90;
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-trialCheck") >= 0)
            Application.runInBackground = true;
        world = new ValeGrid();
        surface = new Material(landscape);
        ferry=new SkyFerry(Paint("EAA74D"),Paint("25E7D2"),Paint("FF6950"));
        trees=new[]{Paint("67432E"),Paint("175252"),Paint("49836A"),Paint("CC6132"),Paint("FFA644")};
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
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = RenderSettings.fogColor = new Color(.73f,.85f,.91f);
        eye.nearClipPlane = .05f;
        actor = new GameObject("Player").AddComponent<CharacterController>();
        actor.height = 1.8f;
        actor.center = Vector3.up * .9f;
        actor.radius = .32f;
        actor.stepOffset = .36f;
        avatar = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        avatar.GetComponent<Collider>().enabled = false;
        avatar.transform.SetParent(actor.transform, false);
        avatar.transform.localPosition = actor.center;
        avatar.transform.localScale = new Vector3(.68f,.9f,.68f);
        avatar.GetComponent<Renderer>().sharedMaterial = Paint("B82F30");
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
        for (view=0;view<3;view++) {PositionCamera();yield return null;}
        view=0;
        actor.Move(Vector3.down);
        if(!actor.isGrounded) throw new System.Exception("Spawn");
        Vector3 probe=new Vector3(16.05f,40,12.06f);
        RaycastHit hitTest;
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

    System.Collections.IEnumerator Preview()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(3);
        yield return new WaitForEndOfFrame();
        var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
        File.WriteAllBytes(Path.Combine(Application.dataPath,"..","preview.png"),image.EncodeToPNG());
        Destroy(image);
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-previewOnly")>=0)Application.Quit(0);
    }

    void Reload()
    {
        dragging=false;
        ferry.Reset();
        ferry.Connect(world.Route());
        for(int x=-1;x<=1;x++)
            for(int z=-1;z<=1;z++)Rebuild(x,z);
        Physics.SyncTransforms();
        Spawn();
    }

    void Spawn()
    {
        RaycastHit hit;
        if(!Physics.Raycast(new Vector3(16.5f,40,8.5f),Vector3.down,out hit,45,Terrain)) return;
        actor.enabled=false;
        actor.transform.position=hit.point+Vector3.up*.22f;
        actor.enabled=true;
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
        filter.sharedMesh=new ValeMesh().Build(world,cx,cz,Soft);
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

    void PositionCamera()
    {
        var head = actor.transform.position + Vector3.up * 1.55f;
        Quaternion rotation = Quaternion.Euler(view == 2 ? 70 : pitch,yaw,0);
        float distance = view == 2 ? 28 : view == 1 ? 4 : 0;
        Vector3 back = rotation * Vector3.back;
        RaycastHit hit;
        if (view == 1 && Physics.SphereCast(head,.18f,back,out hit,distance,Terrain))
            distance = Mathf.Max(0, hit.distance-.05f);
        avatar.SetActive(distance > .65f);
        eye.transform.SetPositionAndRotation(head + back*distance,rotation);
    }

    readonly GridGuide guide=new GridGuide();
    int power=3,shape,turn;
    byte material=2;
    byte[] stamp;
    bool natural=true,aim,dragging,placing,joined;
    Plane plane;
    Vector3 axis;
    Vector3Int dig,put,last;
    int Size {get{return 1<<power;}}
    bool Soft {get{return natural&&power>=3;}}
    Vector3 Center(Vector3Int p){return ((Vector3)p+Vector3.one*(Size*.5f))/8;}
    bool Allowed(Vector3Int p)
    {
        return ValeGrid.Valid(p.x,p.y,p.z,Size)&&
            !new Bounds(Center(p),Vector3.one*(Size/8f-.005f)).Intersects(actor.bounds);
    }
    void Mark(HashSet<Vector2Int> dirty,int x,int z)
    {
        for(int i=(x-2)>>5;i<=(x+2)>>5;i++)
        for(int j=(z-2)>>5;j<=(z+2)>>5;j++)dirty.Add(new Vector2Int(i,j));
    }
    void Refresh(HashSet<Vector2Int> dirty)
    {
        foreach(var c in dirty)Rebuild(c.x,c.y);
        Physics.SyncTransforms();
        ferry.Connect(world.Route());
    }
    void Controls()
    {
        bool soft=Soft;
        int scroll=System.Math.Sign(Input.mouseScrollDelta.y);
        bool shift=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
        int resize=pad.Larger?1:pad.Smaller?-1:shift?scroll:0;
        if(resize!=0){power=Mathf.Clamp(power+resize,0,5);stamp=null;dragging=false;}
        if(pad.Build||(!shift&&scroll!=0))
        {
            material=(byte)(1+(material+3+(pad.Build?1:scroll))%4);
            stamp=null;
        }
        if(Input.GetKeyDown(KeyCode.Q)||pad.Level){shape=(shape+1)%3;stamp=null;}
        if(Input.GetKeyDown(KeyCode.F))turn=(turn+1)%4;
        if(Input.GetKeyDown(KeyCode.T))natural=!natural;
        if(Soft!=soft)for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)Rebuild(i,j);
        if(pad.Undo||(Input.GetKeyDown(KeyCode.Z)&&(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl))))
        {
            dragging=false;
            var dirty=new HashSet<Vector2Int>();
            foreach(int k in world.Undo())Mark(dirty,ValeGrid.X(k),ValeGrid.Z(k));
            Refresh(dirty);return;
        }
        Ray ray=new Ray(eye.transform.position,eye.transform.forward);
        Vector3 head=actor.transform.position+Vector3.up*1.55f;
        if(dragging&&!Input.GetMouseButton(placing?1:0))dragging=false;
        aim=false;
        Vector3 point;
        if(dragging)
        {
            float distance;
            if(!plane.Raycast(ray,out distance))return;
            point=ray.GetPoint(distance);
        }
        else
        {
            RaycastHit hit;
            if(!Physics.Raycast(ray,out hit,12,Terrain))return;
            point=hit.point;
            Vector3 n=hit.normal;
            axis=Mathf.Abs(n.y)>.6f?Vector3.up*Mathf.Sign(n.y):
                Mathf.Abs(n.x)>Mathf.Abs(n.z)?Vector3.right*Mathf.Sign(n.x):Vector3.forward*Mathf.Sign(n.z);
            if(Physics.Linecast(head,point+n*.01f,Terrain))return;
        }
        if((point-head).sqrMagnitude>49)return;
        aim=true;
        dig=Vector3Int.FloorToInt((point-axis*.002f)*(8f/Size))*Size;
        put=dig+Vector3Int.RoundToInt(axis)*Size;
        if(Input.GetKeyDown(KeyCode.C))
        {
            stamp=world.Copy(dig.x,dig.y,dig.z,Size);turn=0;
            if(stamp!=null)Tell("已複製選區，右鍵貼上","Copied, right click to stamp");
            return;
        }
        if(!dragging)
        {
            if(!Input.GetMouseButtonDown(0)&&!Input.GetMouseButtonDown(1)&&!pad.Dig&&!pad.Place)return;
            placing=Input.GetMouseButtonDown(1)||pad.Place;
            dragging=Input.GetMouseButtonDown(placing?1:0);
            plane=new Plane(axis,point);
            joined=false;
        }
        var p=placing?put:dig;
        if(joined&&last==p)return;
        if(placing&&!Allowed(p))return;
        if(!world.Edit(p.x,p.y,p.z,Size,placing?material:(byte)0,shape,turn,placing?stamp:null,joined))return;
        last=p;
        joined=true;
        var updates=new HashSet<Vector2Int>();
        Mark(updates,p.x>>3,p.z>>3);
        Mark(updates,(p.x+Size-1)>>3,(p.z+Size-1)>>3);
        Refresh(updates);
    }

    string Label()
    {
        string[] mats=chinese?new[]{"","土","砂岩","赤木","青晶"}:new[]{"","Earth","Stone","Wood","Jade"};
        string[] forms=chinese?new[]{"整格","半格","階梯"}:new[]{"Full","Half","Steps"};
        string selection=stamp!=null?(chinese?"複製":"Stamp"):mats[material]+" "+forms[shape];
        return selection+"  "+(Size/8f)+" m  "+turn*90+"°  "+(Soft?(chinese?"自然":"Soft"):(chinese?"直角":"Sharp"));
    }

    void Update()
    {
        pad.Poll();
        if (Input.GetKeyDown(KeyCode.F2)) { chinese = !chinese; notice = ""; }
        if (Input.GetKeyDown(KeyCode.Escape) || (pad.Pause && Cursor.lockState == CursorLockMode.Locked))
        {
            dragging=false;
            Cursor.lockState = CursorLockMode.None;
            Tell("暫停","Paused");
            return;
        }
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (Input.GetMouseButtonDown(0) || pad.Pause) { Cursor.lockState = CursorLockMode.Locked; notice = ""; }
            return;
        }
        if (Input.GetKeyDown(KeyCode.V) || pad.ChangeView) view = (view+1)%3;
        ferry.Tick(Time.deltaTime);
        yaw += Input.GetAxisRaw("Mouse X") * 2 + pad.Look.x * 135 * Time.deltaTime;
        pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2 - pad.Look.y * 110 * Time.deltaTime,-80,85);
        Vector3 move = new Vector3(Input.GetAxisRaw("Horizontal")+pad.Move.x,0,Input.GetAxisRaw("Vertical")+pad.Move.y);
        move = Quaternion.Euler(0,yaw,0) * Vector3.ClampMagnitude(move,1) * 5;
        if (actor.isGrounded) fall = (Input.GetKeyDown(KeyCode.Space) || pad.Jump) ? 8 : -2;
        fall = Mathf.Max(-35,fall - 20 * Time.deltaTime);
        actor.Move((move + Vector3.up * fall) * Time.deltaTime);
        if (actor.transform.position.y < -4 || Input.GetKeyDown(KeyCode.R) || pad.ReturnHome) Spawn();
        try
        {
            if (Input.GetKeyDown(KeyCode.F5)) { world.Save(SavePath); Tell("地形已儲存","Terrain saved"); }
            if (Input.GetKeyDown(KeyCode.F9)) { world = ValeGrid.Load(SavePath); Reload(); Tell("已讀取地形","Terrain restored"); }
        }
        catch (FileNotFoundException) { Tell("還沒有存檔","No save yet"); }
        catch (System.Exception e) { Debug.LogWarning(e.Message); Tell("存讀失敗，請查看紀錄","Save or load failed"); }
        PositionCamera();
        if(view!=2)Controls();else dragging=aim=false;
    }

    void OnGUI()
    {
        bool active=Cursor.lockState==CursorLockMode.Locked;
        if(active&&aim&&view!=2)
        {
            if(!dragging||!placing)guide.Draw(eye,Center(dig),Size/8f,new Color(1,.78f,.32f,.65f));
            if(!dragging||placing)guide.Draw(eye,Center(put),Size/8f,Allowed(put)?new Color(.25f,1,.85f,.84f):Color.red);
        }
        hud.Draw(chinese,pad.Connected,active,view,world.Count,Time.unscaledTime<until?notice:Label(),ferry.Linked,ferry.Loads);
    }
}
