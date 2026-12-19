using UnityEngine;
using System.IO;
using System.Collections.Generic;
using StarGate.World;
using System.Globalization;

public sealed class ValleyView : MonoBehaviour
{
    public Shader terrainShader;
    const int Side = ChunkAddress.Size;
    const int Terrain = 1 << 8;
    static readonly Vector3Int[] Normals = {
        Vector3Int.left, Vector3Int.right, Vector3Int.down,
        Vector3Int.up, Vector3Int.back, Vector3Int.forward
    };
    readonly Dictionary<Vector2Int, MeshFilter> chunks = new Dictionary<Vector2Int, MeshFilter>();
    readonly Material[] materials = new Material[4];
    Valley world;
    Camera eye;
    CharacterController actor;
    GameObject avatar;
    readonly PadInput pad = new PadInput();
    int view;
    float yaw, pitch = 18, fall;
    readonly TrialHud hud = new TrialHud();
    bool chinese = true;
    string notice = "";
    float until;
    void Tell(string zh, string en)
    {
        notice = chinese ? zh : en;
        until = Time.unscaledTime + 3;
    }
    string SavePath { get { return Path.Combine(Application.persistentDataPath, "valley-p0.dat"); } }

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
        world = new Valley();
        string[] colors = { "89B755", "B57248", "697986", "F59A45" };
        for (int i = 0; i < 4; i++) materials[i] = Paint(colors[i]);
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
        RenderSettings.fogStartDistance = 38;
        RenderSettings.fogEndDistance = 105;
        eye = new GameObject("View").AddComponent<Camera>();
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = RenderSettings.fogColor = new Color(.6f,.82f,.94f);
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
        Physics.SyncTransforms();
        int casts = 0;
        foreach (int x in new int[]{ -32, -1, 0, 31, 32, 63 })
        foreach (int z in new int[]{ -32, -1, 0, 31, 32, 63 })
        {
            RaycastHit hit;
            if (!Physics.Raycast(new Vector3(x+.5f,40,z+.5f),Vector3.down,out hit,45,Terrain))
                throw new System.Exception("Collision hole");
            int top = Mathf.RoundToInt(hit.point.y);
            if (world.Get(x,top-1,z) == 0 || world.Get(x,top,z) != 0)
                throw new System.Exception("Collider mismatch");
            casts++;
        }
        for (view = 0; view < 3; view++) { PositionCamera(); yield return null; }
        view = 0;
        actor.Move(Vector3.down);
        if (!actor.isGrounded) throw new System.Exception("No ground at spawn");
        world.Set(31,29,32,Valley.Rock);
        Rebuild(0,1);
        Physics.SyncTransforms();
        RaycastHit test;
        if (!Physics.Raycast(new Vector3(31.5f,35,32.5f), Vector3.down, out test,6,Terrain)
            || Mathf.Abs(test.point.y-30)>.01f) throw new System.Exception("Edit collision");
        world.Set(31,29,32,Valley.Air);
        Rebuild(0,1);
        Physics.SyncTransforms();
        if (Physics.Raycast(new Vector3(31.5f,35,32.5f),Vector3.down,6,Terrain))
            throw new System.Exception("Stale collision");
        Debug.Log("TRIAL_PASS casts=" + casts + " chunks=" + chunks.Count);
        Application.Quit(0);
    }

    void Reload()
    {
        for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++) Rebuild(x,z);
        Spawn();
    }

    void Spawn()
    {
        int y = Valley.Height;
        while (y > 0 && world.Get(16,y-1,8) == Valley.Air) y--;
        actor.enabled = false;
        actor.transform.position = new Vector3(16.5f,y+.15f,8.5f);
        actor.enabled = true;
        fall = 0;
    }

    void Rebuild(int cx, int cz)
    {
        if (cx < -1 || cx > 1 || cz < -1 || cz > 1) return;
        var key = new Vector2Int(cx,cz);
        MeshFilter filter;
        if (!chunks.TryGetValue(key, out filter))
        {
            var tile = new GameObject("Chunk " + key);
            tile.layer = 8;
            tile.transform.SetParent(transform,false);
            filter = tile.AddComponent<MeshFilter>();
            tile.AddComponent<MeshRenderer>().sharedMaterials = materials;
            tile.AddComponent<MeshCollider>();
            chunks.Add(key,filter);
        }
        var vertices = new List<Vector3>();
        var triangles = new List<int>[4];
        for (int i = 0; i < 4; i++) triangles[i] = new List<int>();
        for (int x = cx * Side; x < (cx+1)*Side; x++)
        for (int z = cz * Side; z < (cz+1)*Side; z++)
        for (int y = 0; y < Valley.Height; y++)
        {
            byte cell = world.Get(x,y,z);
            if (cell == Valley.Air) continue;
            foreach (var d in Normals)
            {
                if (world.Get(x+d.x,y+d.y,z+d.z) != Valley.Air) continue;
                Vector3 center = new Vector3(x+.5f,y+.5f,z+.5f) + (Vector3)d * .5f;
                Vector3 u = (d.y == 0 ? Vector3.up : Vector3.right) * .5f;
                Vector3 v = Vector3.Cross(d, u);
                int a = vertices.Count;
                vertices.Add(center-u-v);
                vertices.Add(center+u-v);
                vertices.Add(center+u+v);
                vertices.Add(center-u+v);
                var t = triangles[cell-1];
                t.Add(a); t.Add(a+1); t.Add(a+2);
                t.Add(a); t.Add(a+2); t.Add(a+3);
            }
        }
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.subMeshCount = 4;
        for (int i = 0; i < 4; i++) mesh.SetTriangles(triangles[i], i);
        mesh.RecalculateNormals();
        var old = filter.sharedMesh;
        filter.sharedMesh = mesh;
        filter.GetComponent<MeshCollider>().sharedMesh = mesh;
        if (old) Destroy(old);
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
        Vector3Int p = Vector3Int.FloorToInt(hit.point + hit.normal * (place ? .02f : -.02f));
        var box = new Bounds((Vector3)p + Vector3.one*.5f, Vector3.one*.99f);
        if (place && (box.Intersects(actor.bounds) || world.Get(p.x,p.y,p.z) != Valley.Air)) return;
        if (!world.Set(p.x,p.y,p.z,place ? Valley.Clay : Valley.Air)) return;
        int x = ChunkAddress.Chunk(p.x), z = ChunkAddress.Chunk(p.z);
        Rebuild(x,z);
        int mask = ChunkAddress.DirtyFaces(p.x,p.y,p.z);
        if ((mask & 1) != 0) Rebuild(x-1,z);
        if ((mask & 2) != 0) Rebuild(x+1,z);
        if ((mask & 16) != 0) Rebuild(x,z-1);
        if ((mask & 32) != 0) Rebuild(x,z+1);
        if (place) Tell("已放置泥土","Placed clay");
        else Tell("已挖掘","Excavated");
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
            if (Input.GetKeyDown(KeyCode.F9)) { world = Valley.Load(SavePath); Reload(); Tell("已讀取地形","Terrain restored"); }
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
            Time.unscaledTime < until ? notice : "");
    }
}
