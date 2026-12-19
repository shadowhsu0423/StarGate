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
    readonly Dictionary<int, GameObject> slabs=new Dictionary<int, GameObject>();
    Material surface,stone;
    Material[] trees;
    Highlands world;
    bool building;
    Camera eye;
    CharacterController actor;
    GameObject avatar;
    readonly PadInput pad = new PadInput();
    int view;
    float yaw, pitch = 9, fall;
    readonly TrialHud hud = new TrialHud();
    bool chinese = true;
    string notice = "";
    float until;
    void Tell(string zh, string en)
    {
        notice = chinese ? zh : en;
        until = Time.unscaledTime + 3;
    }
    string SavePath { get { return Path.Combine(Application.persistentDataPath, "highlands-c1.dat"); } }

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
        world = new Highlands();
        surface = new Material(landscape);
        stone = Paint("D6AE73");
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
    }

    System.Collections.IEnumerator CheckScene()
    {
        // Dedicated run in a new process. No input injection or access to player saves.
        yield return null;
        Debug.Log("Starting hybrid checks");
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
        Vector3 probe=new Vector3(32.05f,40,32.06f);
        RaycastHit before,after;
        if(!Physics.Raycast(probe,Vector3.down,out before,45,Ground))throw new System.Exception("Seam");
        Brush(before.point,false);
        if(!Physics.Raycast(probe,Vector3.down,out after,45,Ground)||after.point.y>=before.point.y-.6f)
            throw new System.Exception("Excavation");
        Brush(before.point,true);
        if(!Physics.Raycast(probe,Vector3.down,out after,45,Ground)||after.point.y<=before.point.y)
            throw new System.Exception("Fill");
        if(!Tile(new Vector3Int(31,29,32),true))throw new System.Exception("Grid");
        Physics.SyncTransforms();
        if(!Physics.Raycast(new Vector3(31.5f,35,32.5f),Vector3.down,out after,6,Terrain)
            || Mathf.Abs(after.point.y-30)>.01f)throw new System.Exception("Foundation");
        Tile(new Vector3Int(31,29,32),false);
        Physics.SyncTransforms();
        if(Physics.Raycast(new Vector3(31.5f,35,32.5f),Vector3.down,6,Terrain))
            throw new System.Exception("Stale collision");
        Debug.Log("HYBRID_PASS casts="+casts+" chunks="+chunks.Count+" dig fill grid");
        Application.Quit(0);
    }

    void Reload()
    {
        foreach(var tile in slabs.Values){tile.SetActive(false);Destroy(tile);}
        slabs.Clear();
        foreach(int k in world.Tiles)ShowTile(k);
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
        filter.sharedMesh=new HighlandMesh().Build(world,cx,cz);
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

    void Brush(Vector3 center,bool fill)
    {
        if(!world.Brush(center.x,center.y,center.z,fill))return;
        // Rebuild a halo so neighbouring normals also use the new samples.
        for(int x=Mathf.FloorToInt((center.x-4)/32);x<=Mathf.FloorToInt((center.x+4)/32);x++)
        for(int z=Mathf.FloorToInt((center.z-4)/32);z<=Mathf.FloorToInt((center.z+4)/32);z++)Rebuild(x,z);
        Physics.SyncTransforms();
    }

    void ShowTile(int key)
    {
        var tile=GameObject.CreatePrimitive(PrimitiveType.Cube);
        tile.name="Sandstone";
        tile.layer=9;
        tile.transform.position=new Vector3(Highlands.X(key)+.5f,Highlands.Y(key)+.5f,Highlands.Z(key)+.5f);
        tile.GetComponent<Renderer>().sharedMaterial=stone;
        slabs.Add(key,tile);
    }

    bool Tile(Vector3Int p,bool place)
    {
        if(!world.Tile(p.x,p.y,p.z,place))return false;
        int key=Highlands.Key(p.x,p.y,p.z);
        if(place)ShowTile(key);
        else{slabs[key].SetActive(false);Destroy(slabs[key]);slabs.Remove(key);}
        return true;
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

    void Edit(bool place)
    {
        RaycastHit hit;
        if (!Physics.Raycast(eye.transform.position,eye.transform.forward,out hit,10,Terrain)) return;
        Vector3 head = actor.transform.position + Vector3.up * 1.55f;
        if ((hit.point-head).sqrMagnitude > 36 || Physics.Linecast(head,hit.point+hit.normal*.02f,Terrain)) return;
        bool slab=hit.collider.gameObject.layer==9;
        if(!place && slab)
        {
            if(Tile(Vector3Int.FloorToInt(hit.collider.transform.position),false)) Tell("拆除地基","Removed foundation");
            return;
        }
        if(place && building)
        {
            var p=Vector3Int.FloorToInt(hit.point+hit.normal*.03f);
            if(!slab && hit.normal.y>.5f)p.y=Mathf.RoundToInt(hit.point.y);
            var bounds=new Bounds((Vector3)p+Vector3.one*.5f,Vector3.one*.998f);
            if(bounds.Intersects(actor.bounds)||!Tile(p,true)){Tell("無法放置","Cannot place");return;}
            Tell("地基已對齊格線","Foundation snapped");
            return;
        }
        if(slab)return;
        var center=hit.point-hit.normal*(place?.52f:.25f);
        if(place && actor.bounds.SqrDistance(center)<3.4f){Tell("請退後再填土","Step back to fill");return;}
        Brush(center,place);
    }

    void Update()
    {
        pad.Poll();
        if (Input.GetKeyDown(KeyCode.F2)) { chinese = !chinese; notice = ""; }
        if (Input.GetKeyDown(KeyCode.Escape) || (pad.Pause && Cursor.lockState == CursorLockMode.Locked))
        {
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
        if(Input.GetKeyDown(KeyCode.B)||pad.Build)building=!building;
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
            if (Input.GetKeyDown(KeyCode.F9)) { world = Highlands.Load(SavePath); Reload(); Tell("已讀取地形","Terrain restored"); }
        }
        catch (FileNotFoundException) { Tell("還沒有存檔","No save yet"); }
        catch (System.Exception e) { Debug.LogWarning(e.Message); Tell("存讀失敗，請查看紀錄","Save or load failed"); }
        PositionCamera();
        if (view != 2 && (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || pad.Dig || pad.Place))
            Edit(Input.GetMouseButtonDown(1) || pad.Place);
    }

    void OnGUI()
    {
        hud.Draw(chinese,pad.Connected,Cursor.lockState == CursorLockMode.Locked,view,world.Count,
            Time.unscaledTime < until ? notice : (building ? (chinese?"格線地基":"Grid foundation") : (chinese?"平滑填土":"Shape soil")));
    }
}
