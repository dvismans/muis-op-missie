// Muis op Missie in Unity, stap 3: de hele kaart uit de browserversie, Pino, ingrediënten, zelf koken, sleutels en deuren, chef Bert,
// hartjes, eetvijanden en gevechten (die staan in MuisOpMissieGevecht.cs).
// De kaart zit in Resources/kaart.bytes (alle kamers, modellen, texturen en botsdozen). Alles wordt geladen zodra je op Play drukt.
// Besturing: WASD lopen, muis kijken, spatie springen, shift bukken, klik om de muis te vangen, Esc om hem los te laten.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public partial class MuisOpMissieSpel : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (GameObject.Find("MuisOpMissieSpel") != null) return;
        new GameObject("MuisOpMissieSpel").AddComponent<MuisOpMissieSpel>();
    }

    // ---------- gegevens uit kaart.bytes ----------
    [Serializable] class MatRec { public string t; public float[] c; public float o; public bool tr; public int side; public int map; public float[] e; public float sh; public bool vc; public bool add; public bool dw; public float at; }
    [Serializable] class TexRec { public int o; public int n; public int w; public int h; public string fmt; public bool srgb; public bool flipY; public bool nearest; public bool clamp; }
    [Serializable] class MeshRec { public int m; public int nv; public int ni; public bool big; public bool uv; public bool vc; public bool cs; public float[] b; public int p; public int n; public int c; public int u; public int i; }
    [Serializable] class NodeRec { public string n; public int p; public float[] t; public float[] q; public float[] s; public bool v; public int m; }
    [Serializable] class PrefabRec { public string name; public NodeRec[] nodes; }
    [Serializable] class GateRec { public string a; public string b; public int key; public float x; public float z; public string ax; public int[] ms; public float[] col; }
    [Serializable] class LampRec { public float x; public float y; public float z; public string col; public float I; public float d; }
    [Serializable] class ZoneRec { public string k; public string name; public float[] r; public float h; public string fog; public string hemi; public bool open; }
    [Serializable] class StepRec { public string at; public string[] need; public float T; public string label; public string doing; public string act; public string how; }
    [Serializable] class RecipeRec { public string n; public string dish; public StepRec[] steps; }
    [Serializable] class ItemRec { public string n; public int r; public float x; public float y; public float z; public float sc; public float rad; public float ht; public string arena; }
    [Serializable] class StationRec { public string k; public float x; public float y; public float z; public bool floor; public string name; }
    [Serializable] class NameRec { public string k; public string name; }
    [Serializable] class SpotRec { public float x; public float z; public float yaw; }
    [Serializable] class ChefRec { public float x; public float z; public SpotRec[] spots; public SpotRec[] lap; public SpotRec door; }
    [Serializable] class GameRec { public RecipeRec[] recipes; public ItemRec[] items; public StationRec[] stations; public NameRec[] ings; public ChefRec chef; public float[] cp; public int hp; public float DH; public ArenaRec[] arenas; public FoeRec[] foes; public HeartRec[] hearts; public IconRec[] icons; }
    [Serializable] class Meta { public GameRec game; public int v; public MatRec[] mats; public TexRec[] texs; public MeshRec[] meshes; public int[] world; public GateRec[] gates; public PrefabRec[] prefabs; public float[] cols; public TagRec[] tags; public LampRec[] lamps; public ZoneRec[] zones; public float[] start; public float MS; }

    Meta meta; byte[] data; int blob;
    Material[] mats; Texture2D[] texs; Mesh[] meshCache;
    Shader shLit, shUnlit, shVcol; bool urp;
    string error = "";

    // botsdozen
    struct Box { public float x0, x1, y0, y1, z0, z1; public bool nocam; public bool off; }
    Box[] cols;

    // speler
    Vector3 P, V; bool onG = true, duck = false, jumped = false; float coyote, jbuf, dk;
    float yaw = 0f, pitch = 0.32f, camT = 1f, animT = 0f;
    Transform mouse; Dictionary<string, Transform> mj; Dictionary<Transform, Quaternion> rest = new Dictionary<Transform, Quaternion>(); Vector3 bRest;
    Camera cam; Light sun; Light[] pool; LampRec[] poolK;
    ZoneRec zone; Color fogCol, hemiCol; string msg = ""; float msgT = 0f;

    // spel: ingrediënten, koken, sleutels, deuren
    class ItemRt { public ItemRec d; public Transform t; public bool got; public bool avail = true; }
    class GateRt { public GateRec d; public Transform g; public bool open; public float y; public float told = -99f; public int ci = -1; }
    class Small { public Transform t; public float h; public float y0; public string n; }
    class Fly { public Small m; public float t; public Vector3 from, to; }
    class Cook { public float t, T; public RecipeRec R; public StepRec st; public Vector3 pp; public bool og; }
    readonly List<ItemRt> items = new List<ItemRt>(); readonly List<GateRt> gates = new List<GateRt>();
    readonly List<string> inv = new List<string>(), pan = new List<string>(), used = new List<string>();
    readonly List<Fly> fly = new List<Fly>(); readonly List<Small> inpan = new List<Small>(), carry = new List<Small>(); readonly List<Transform> dishes = new List<Transform>();
    string carryKey = ""; float carryH = 0f; int recipe = 0, stp = 0, keys = 0, hp = 5, footIx = 0; float hurtT = 0f, kb = 0f, dropT = 0f, gameT = 0f; bool held = false;
    Cook cook; Small stepShow; string stepShowK = ""; Vector3 CP; Texture2D white;

    // chef Bert
    Transform chef; Dictionary<string, Transform> cj = new Dictionary<string, Transform>(); readonly Dictionary<string, Vector3> cPose = new Dictionary<string, Vector3>(), cWant = new Dictionary<string, Vector3>();
    static readonly string[] CHJ = { "legL", "legR", "knL", "knR", "armL", "armR", "elL", "elR", "body", "head" };
    Vector3 C, cBodyRest; float cYaw = 0f, cBodyY = 6.4f, cBodyWant = 6.4f; string cSt = ""; float cCyc = 30f, cT = 3f, cLost = 0f, cCool = 0f, cRt = 9f, cVx = 0f, cVz = 0f, cPh = 0f, cSteer = 0f, cLx, cLz, cTx, cTz, cTy, cReachD = 5f;
    int cI = 4, cRi = 0; bool cWalk = false, cHit = false, cGot = false; GameObject ring; string cMode = "calm"; float cWind = 0f;

    // ---------- invoer ----------
    Vector2 MoveIn()
    {
        float x = 0, y = 0;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current; if (k == null) return Vector2.zero;
        if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1; if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1; if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1;
#else
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1; if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1; if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1;
#endif
        return new Vector2(x, y);
    }
    bool JumpDown()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }
    bool JumpHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
#else
        return Input.GetKey(KeyCode.Space);
#endif
    }
    bool DuckHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
#else
        return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
    }
    Vector2 LookIn()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
        return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 12f;
#endif
    }
    bool ClickDown()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }
    bool EscDown()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    // ---------- laden ----------
    static Color Hex(string h) { Color c; if (string.IsNullOrEmpty(h) || !ColorUtility.TryParseHtmlString(h, out c)) c = Color.gray; return c; }
    // de browserversie rekent met de kleurwaarden als 'lineair'; Unity verwacht ze als sRGB
    static Color Lin(float r, float g, float b, float a = 1f) { var c = new Color(r, g, b, 1f).gamma; c.a = a; return c; }
    static Color LinHex(string h) { var c = Hex(h); return Lin(c.r, c.g, c.b); }

    void Awake()
    {
        try { Load(); }
        catch (Exception ex) { error = "Laden mislukt: " + ex.Message; Debug.LogException(ex); }
    }

    void Load()
    {
        var ta = Resources.Load<TextAsset>("kaart");
        if (ta == null) { error = "Ik vind Resources/kaart.bytes niet. Staat de hele map MuisOpMissie in Assets?"; return; }
        using (var src = new MemoryStream(ta.bytes)) using (var gz = new GZipStream(src, CompressionMode.Decompress)) using (var dst = new MemoryStream()) { gz.CopyTo(dst); data = dst.ToArray(); }
        if (data.Length < 8 || data[0] != (byte)'M' || data[1] != (byte)'O' || data[2] != (byte)'M') { error = "kaart.bytes is beschadigd."; return; }
        int jl = BitConverter.ToInt32(data, 4); string json = System.Text.Encoding.UTF8.GetString(data, 8, jl);
        blob = 8 + jl + ((4 - (jl % 4)) % 4);
        meta = JsonUtility.FromJson<Meta>(json);

        urp = GraphicsSettings.currentRenderPipeline != null;
        shLit = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard"); if (shLit == null) shLit = Shader.Find("Standard");
        shUnlit = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Texture"); if (shUnlit == null) shUnlit = shLit;
        shVcol = Shader.Find(urp ? "Universal Render Pipeline/Particles/Lit" : "Particles/Standard Surface"); if (shVcol == null) shVcol = shLit;

        texs = new Texture2D[meta.texs.Length]; mats = new Material[meta.mats.Length]; meshCache = new Mesh[meta.meshes.Length];
        for (int i = 0; i < mats.Length; i++) mats[i] = MakeMat(meta.mats[i]);

        // de vaste wereld
        var world = new GameObject("Wereld"); world.transform.SetParent(transform, false);
        foreach (int mi in meta.world) AddMeshObject(world.transform, mi, "deel");
        // botsdozen (deuren staan in deze stap open: je kunt overal rondlopen)
        int nc = meta.cols.Length / 7; cols = new Box[nc];
        for (int i = 0; i < nc; i++) cols[i] = new Box { x0 = meta.cols[i * 7], x1 = meta.cols[i * 7 + 1], y0 = meta.cols[i * 7 + 2], y1 = meta.cols[i * 7 + 3], z0 = meta.cols[i * 7 + 4], z1 = meta.cols[i * 7 + 5], nocam = meta.cols[i * 7 + 6] > 0.5f };

        // camera en licht
        cam = Camera.main; if (cam == null) { var cg = new GameObject("Camera"); cam = cg.AddComponent<Camera>(); cg.tag = "MainCamera"; cg.AddComponent<AudioListener>(); }
        cam.fieldOfView = 60f; cam.nearClipPlane = 0.08f; cam.farClipPlane = 400f; cam.clearFlags = CameraClearFlags.SolidColor;
        foreach (var l in FindObjectsOfType<Light>()) l.enabled = false; // het licht van de voorbeeldscene uit, wij zetten ons eigen licht neer
        var sg = new GameObject("Zon"); sg.transform.SetParent(transform, false); sun = sg.AddComponent<Light>(); sun.type = LightType.Directional; sun.color = LinHex("#fff0d8"); sun.intensity = 0.85f; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.7f;
        sg.transform.rotation = Quaternion.LookRotation(new Vector3(-10f, -30f, 6f));
        QualitySettings.shadowDistance = 70f;
        pool = new Light[6]; poolK = new LampRec[6];
        for (int i = 0; i < pool.Length; i++) { var lg = new GameObject("Lamp" + i); lg.transform.SetParent(transform, false); pool[i] = lg.AddComponent<Light>(); pool[i].type = LightType.Point; pool[i].intensity = 0; pool[i].shadows = LightShadows.None; }
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 70f; RenderSettings.fogEndDistance = 190f;
        fogCol = Hex("#22160e"); hemiCol = Hex("#ffe2b8");

        // deuren: elk een eigen groep die omhoog schuift, met een botsdoos die uit gaat als de deur open is; daarna 2 dozen voor de schoenen van de chef
        var colList = new List<Box>(cols);
        foreach (var gd in meta.gates)
        {
            var gt = new GateRt { d = gd }; var go = new GameObject("Deur " + gd.a + "-" + gd.b); go.transform.SetParent(transform, false); gt.g = go.transform;
            if (gd.ms != null) foreach (int mi in gd.ms) AddMeshObject(go.transform, mi, "deur");
            if (gd.col != null && gd.col.Length >= 6) { gt.ci = colList.Count; colList.Add(new Box { x0 = gd.col[0], x1 = gd.col[1], y0 = gd.col[2], y1 = gd.col[3], z0 = gd.col[4], z1 = gd.col[5] }); }
            gates.Add(gt);
        }
        footIx = colList.Count; colList.Add(new Box { off = true, nocam = true }); colList.Add(new Box { off = true, nocam = true }); cols = colList.ToArray();
        // ingrediënten
        foreach (var d in meta.game.items)
        {
            var t = BuildPrefab("ing_" + d.n, null); if (t == null) continue; t.SetParent(transform, false); t.localScale = Vector3.one * d.sc; t.position = new Vector3(d.x, d.y, d.z);
            items.Add(new ItemRt { d = d, t = t });
        }
        hp = meta.game.hp > 0 ? meta.game.hp : 5; CP = new Vector3(meta.game.cp[0], 0, meta.game.cp[2]);
        white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply();
        // chef Bert
        chef = BuildPrefab("chef", cj);
        if (chef != null)
        {
            chef.SetParent(transform, false); foreach (var t in chef.GetComponentsInChildren<Transform>(true)) rest[t] = t.localRotation;
            if (cj.ContainsKey("body")) cBodyRest = cj["body"].localPosition; foreach (var k in CHJ) { cPose[k] = Vector3.zero; cWant[k] = Vector3.zero; }
            C = new Vector3(meta.game.chef.x, 0, meta.game.chef.z); cSt = "idle"; cCyc = 30f;
            ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); var rc = ring.GetComponent<Collider>(); if (rc != null) Destroy(rc); ring.transform.SetParent(transform, false); ring.transform.localScale = new Vector3(4.8f, 0.01f, 4.8f);
            var rm = MakeMat(new MatRec { t = "B", c = new float[] { 1f, 0.05f, 0.03f }, o = 0.4f, tr = true, side = 2, map = -1, e = new float[] { 0, 0, 0 }, dw = false }); ring.GetComponent<Renderer>().sharedMaterial = rm; ring.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; ring.SetActive(false);
        }
        // Pino
        P = new Vector3(meta.start[0], meta.start[1], meta.start[2]); V = Vector3.zero;
        mj = new Dictionary<string, Transform>(); mouse = BuildPrefab("mouse", mj); if (mouse != null) { mouse.SetParent(transform, false); foreach (var t in mouse.GetComponentsInChildren<Transform>(true)) rest[t] = t.localRotation; if (mj.ContainsKey("b")) bRest = mj["b"].localPosition; }
        LoadFight();
        SetupLook(); LoadLife(); LoadCat();
        Say("Level 1: kook " + meta.game.recipes[0].n + "!", 3.5f);
    }

    Texture2D TexOf(int i)
    {
        if (texs[i] != null) return texs[i];
        var r = meta.texs[i]; var bytes = new byte[r.n]; Buffer.BlockCopy(data, blob + r.o, bytes, 0, r.n);
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, !r.srgb); t.LoadImage(bytes, false);
        t.wrapMode = r.clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.filterMode = r.nearest ? FilterMode.Point : FilterMode.Trilinear; t.anisoLevel = 4;
        texs[i] = t; return t;
    }

    Material MakeMat(MatRec r)
    {
        bool unlit = r.t == "B"; var sh = unlit ? shUnlit : (r.vc ? shVcol : shLit);
        var m = new Material(sh); var col = Lin(r.c[0], r.c[1], r.c[2], r.o);
        Texture2D tex = r.map >= 0 ? TexOf(r.map) : null;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col); if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        if (tex != null) { if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex); }
        float smooth = r.t == "P" ? Mathf.Clamp(Mathf.Sqrt(r.sh / 260f), 0.15f, 0.85f) : 0.08f;
        float metal = 0f;
        if (r.t == "P")
        {   // glanzende dingen: grijs en glanzend = metaal (pannen, kraan, messen), de rest = gelakt of glas
            float mx = Mathf.Max(r.c[0], Mathf.Max(r.c[1], r.c[2])), mn = Mathf.Min(r.c[0], Mathf.Min(r.c[1], r.c[2])), sat = mx > 0 ? (mx - mn) / mx : 0f;
            smooth = Mathf.Clamp(Mathf.Sqrt(r.sh / 150f), 0.3f, 0.92f);
            if (r.sh >= 70f && sat < 0.18f && mx <= 0.86f && mx >= 0.15f && r.map < 0 && !r.tr) { metal = mx > 0.45f ? 0.9f : 0.65f; smooth = mx > 0.45f ? 0.8f : 0.62f; }
        }
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth); if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (!unlit && (r.e[0] + r.e[1] + r.e[2]) > 0.001f && m.HasProperty("_EmissionColor")) { m.SetColor("_EmissionColor", Lin(Mathf.Min(1, r.e[0]), Mathf.Min(1, r.e[1]), Mathf.Min(1, r.e[2]))); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
        // kant: 0 = voorkant, 1 = achterkant, 2 = dubbelzijdig
        float cull = r.side == 2 ? 0f : r.side == 1 ? 1f : 2f; if (m.HasProperty("_Cull")) m.SetFloat("_Cull", cull);
        if (r.tr)
        {
            if (urp)
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", r.add ? 2f : 0f); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", r.add ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", r.add ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON"); m.SetOverrideTag("RenderType", "Transparent");
                m.SetShaderPassEnabled("ShadowCaster", false); m.SetShaderPassEnabled("DepthOnly", false);
            }
            else if (sh.name == "Standard")
            {
                m.SetFloat("_Mode", 2f); m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", r.add ? (int)BlendMode.One : (int)BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON"); m.EnableKeyword("_ALPHABLEND_ON"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            m.renderQueue = 3000;
        }
        else if (r.at > 0f && urp) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", r.at); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450; }
        return m;
    }

    Mesh MeshOf(int i)
    {
        if (meshCache[i] != null) return meshCache[i];
        var r = meta.meshes[i]; int nv = r.nv;
        var q = new ushort[nv * 3]; Buffer.BlockCopy(data, blob + r.p, q, 0, nv * 6);
        var qn = new sbyte[nv * 3]; Buffer.BlockCopy(data, blob + r.n, qn, 0, nv * 3);
        var vs = new Vector3[nv]; var ns = new Vector3[nv]; float k = 1f / 65535f;
        for (int j = 0; j < nv; j++)
        {
            vs[j] = new Vector3(r.b[0] + q[j * 3] * k * r.b[3], r.b[1] + q[j * 3 + 1] * k * r.b[4], r.b[2] + q[j * 3 + 2] * k * r.b[5]);
            ns[j] = new Vector3(qn[j * 3], qn[j * 3 + 1], qn[j * 3 + 2]).normalized;
        }
        var me = new Mesh(); if (r.big) me.indexFormat = IndexFormat.UInt32; me.vertices = vs; me.normals = ns;
        if (r.vc) { var c8 = new byte[nv * 3]; Buffer.BlockCopy(data, blob + r.c, c8, 0, nv * 3); var cs = new Color32[nv]; for (int j = 0; j < nv; j++) cs[j] = new Color32(c8[j * 3], c8[j * 3 + 1], c8[j * 3 + 2], 255); me.colors32 = cs; }
        if (r.uv) { var f = new float[nv * 2]; Buffer.BlockCopy(data, blob + r.u, f, 0, nv * 8); var uv = new Vector2[nv]; for (int j = 0; j < nv; j++) uv[j] = new Vector2(f[j * 2], f[j * 2 + 1]); me.uv = uv; }
        var idx = new int[r.ni];
        if (r.big) Buffer.BlockCopy(data, blob + r.i, idx, 0, r.ni * 4);
        else { var s = new ushort[r.ni]; Buffer.BlockCopy(data, blob + r.i, s, 0, r.ni * 2); for (int j = 0; j < r.ni; j++) idx[j] = s[j]; }
        me.triangles = idx; me.RecalculateBounds();
        meshCache[i] = me; return me;
    }

    GameObject AddMeshObject(Transform parent, int mi, string name)
    {
        var r = meta.meshes[mi]; var g = new GameObject(name); g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = MeshOf(mi); var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats[r.m];
        // plafonds en alles wat hoog hangt geeft geen schaduw (anders is het binnen donker)
        bool cast = r.cs && r.b[1] < 15f && !meta.mats[r.m].tr;
        mr.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return g;
    }

    // een model met beweegbare onderdelen (Pino, later chef Bert en de ingrediënten)
    Transform BuildPrefab(string name, Dictionary<string, Transform> joints)
    {
        PrefabRec pf = null; foreach (var p in meta.prefabs) if (p.name == name) pf = p; if (pf == null) return null;
        var ts = new Transform[pf.nodes.Length];
        for (int i = 0; i < pf.nodes.Length; i++)
        {
            var n = pf.nodes[i]; GameObject g = n.m >= 0 ? AddMeshObject(null, n.m, string.IsNullOrEmpty(n.n) ? "deel" : n.n) : new GameObject(string.IsNullOrEmpty(n.n) ? "groep" : n.n);
            ts[i] = g.transform; if (n.p >= 0) ts[i].SetParent(ts[n.p], false);
            ts[i].localPosition = new Vector3(n.t[0], n.t[1], n.t[2]); ts[i].localRotation = new Quaternion(n.q[0], n.q[1], n.q[2], n.q[3]); ts[i].localScale = new Vector3(n.s[0], n.s[1], n.s[2]);
            if (!n.v) g.SetActive(false);
            if (joints != null && !string.IsNullOrEmpty(n.n) && !joints.ContainsKey(n.n)) joints[n.n] = ts[i];
        }
        return ts[0];
    }

    // ---------- testhulp (alleen in de editor): voert MomTest/test.txt uit en maakt schermfoto's ----------
    bool testOn = false, testJump = false; Vector3 testDir = Vector3.zero;
#if UNITY_EDITOR
    IEnumerator Start()
    {
        string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "MomTest"), file = Path.Combine(dir, "test.txt");
        if (!File.Exists(file) || meta == null) yield break;
        testOn = true; var log = new List<string>(); var inv0 = System.Globalization.CultureInfo.InvariantCulture; Application.runInBackground = true;
        foreach (var raw in File.ReadAllLines(file))
        {
            var a = raw.Trim().Split(' '); if (a.Length == 0 || a[0] == "" || a[0].StartsWith("#")) continue; string err = "";
            try
            {
                if (a[0] == "tp") { P = new Vector3(float.Parse(a[1], inv0), float.Parse(a[2], inv0), float.Parse(a[3], inv0)); V = Vector3.zero; if (a.Length > 4) yaw = float.Parse(a[4], inv0) * Mathf.Deg2Rad; if (a.Length > 5) pitch = float.Parse(a[5], inv0); }
                else if (a[0] == "give") { inv.Add(a[1]); foreach (var it in items) if (it.d.r == recipe && it.d.n == a[1]) it.got = true; }
                else if (a[0] == "keys") { keys = int.Parse(a[1]); }
                else if (a[0] == "recipe") { recipe = int.Parse(a[1]); keys = recipe; stp = 0; }
                else if (a[0] == "walk") { testDir = new Vector3(float.Parse(a[1], inv0), 0, float.Parse(a[2], inv0)); }
                else if (a[0] == "jump") { testJump = true; }
                else if (a[0] == "chef") { C = new Vector3(float.Parse(a[1], inv0), 0, float.Parse(a[2], inv0)); if (a.Length > 3) cSt = a[3]; cLost = 0; cCool = 0; cLx = P.x; cLz = P.z; }
                else if (a[0] == "hp") { hp = int.Parse(a[1]); hurtT = 0; }
                else if (!TestCat(a)) TestFight(a);
            }
            catch (Exception ex) { err = " FOUT " + ex.Message; }
            if (a[0] == "wait") yield return new WaitForSeconds(float.Parse(a[1], inv0));
            else if (a[0] == "shot") { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(dir, a[1] + ".png"), Screen.height < 500 ? 2 : 1); yield return null; yield return null; }
            else yield return null;
            log.Add(raw + " => P=" + P.ToString("F1") + " onG=" + onG + " " + CatLog() + " zone=" + (zone != null ? zone.k : "-") + " hp=" + hp + " recipe=" + recipe + " stp=" + stp + " keys=" + keys + " inv=[" + string.Join(",", inv.ToArray()) + "] pan=[" + string.Join(",", pan.ToArray()) + "] cook=" + (cook != null ? (cook.st.act + " " + cook.t.ToString("F2") + "/" + cook.T) : "-") + " chef=" + cSt + "@" + C.x.ToString("F0") + "," + C.z.ToString("F0") + " fps=" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("F0") + FightLog() + " msg=" + (msgT > 0 ? msg.Replace("\n", " / ") : "") + err);
            File.WriteAllLines(Path.Combine(dir, "log.txt"), log.ToArray());
        }
        testOn = false; log.Add("KLAAR"); File.WriteAllLines(Path.Combine(dir, "log.txt"), log.ToArray());
    }
#endif

    // ---------- natuurkunde (zelfde regels als de browserversie) ----------
    bool Overl(Vector3 e, ref Box c, float r, float h) { return !c.off && e.x + r > c.x0 && e.x - r < c.x1 && e.z + r > c.z0 && e.z - r < c.z1 && e.y + h > c.y0 && e.y < c.y1; }
    bool FreeAt(Vector3 e, float r, float h) { for (int i = 0; i < cols.Length; i++) if (Overl(e, ref cols[i], r - 0.01f, h)) return false; return true; }
    void MovePlayer(float dt) { MoveEnt(ref P, ref V, ref onG, 0.26f, duck ? 0.6f : 1.05f, dt, true); }
    // deel van de lijn a->b dat vrij is (1 = helemaal vrij), alleen voor dozen die de camera mogen tegenhouden
    float SegBlocked(Vector3 a, Vector3 b, bool camOnly = true)
    {
        Vector3 d = b - a; float best = -1f;
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i].off || (camOnly && cols[i].nocam && (i >= footIx || cols[i].y1 - cols[i].y0 < 2.2f || Mathf.Max(cols[i].x1 - cols[i].x0, cols[i].z1 - cols[i].z0) < 2.6f)) || (!camOnly && i >= footIx)) continue; float t0 = 0f, t1 = 1f; bool ok = true;
            for (int ax = 0; ax < 3 && ok; ax++)
            {
                float o = ax == 0 ? a.x : ax == 1 ? a.y : a.z, dd = ax == 0 ? d.x : ax == 1 ? d.y : d.z;
                float mn = ax == 0 ? cols[i].x0 : ax == 1 ? cols[i].y0 : cols[i].z0, mx = ax == 0 ? cols[i].x1 : ax == 1 ? cols[i].y1 : cols[i].z1;
                if (Mathf.Abs(dd) < 1e-9f) { if (o < mn || o > mx) ok = false; continue; }
                float u = (mn - o) / dd, w = (mx - o) / dd; if (u > w) { float s = u; u = w; w = s; }
                t0 = Mathf.Max(t0, u); t1 = Mathf.Min(t1, w); if (t0 > t1) ok = false;
            }
            if (ok && (best < 0 || t0 < best)) best = t0;
        }
        return best;
    }

    void Say(string s, float t) { msg = s; msgT = t; }

    // ---------- elke frame ----------
    void Update()
    {
        if (meta == null || cols == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (TitleUpdate(dt)) return;
        if (ClickDown()) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        if (EscDown()) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (Cursor.lockState == CursorLockMode.Locked && !testOn) { var lk = LookIn(); yaw += lk.x * 0.0028f; pitch = Mathf.Clamp(pitch - lk.y * 0.0028f, -1.25f, 1.4f); }
        gameT += dt; UpdatePlayer(dt); UpdateGame(dt); UpdateFight(dt); UpdateChef(dt); UpdateCat(dt); UpdateCookFx(dt); UpdateLife(dt); UpdateCamera(dt); UpdateWorld(dt); UpdateLook(dt);
        if (msgT > 0) msgT -= dt;
    }

    // draaiing zoals in de browserversie (x, y, z in radialen), omgerekend naar Unity
    void Rot(string joint, float x, float y = 0f, float z = 0f) { RotJ(mj, joint, x, y, z); }
    void RotJ(Dictionary<string, Transform> js, string joint, float x, float y, float z)
    {
        Transform t; if (!js.TryGetValue(joint, out t)) return;
        t.localRotation = rest[t] * Quaternion.AngleAxis(-x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward);
    }

    void UpdatePlayer(float dt)
    {
        var mv = MoveIn(); float ml = mv.magnitude; if (ml > 1) mv /= ml; if (testOn) { mv = Vector2.zero; ml = testDir.sqrMagnitude > 0 ? 1 : 0; }
        var f = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)); var rt = new Vector3(f.z, 0, -f.x);
        bool low = false; // onder iets laags blijven bukken
        if (duck) for (int i = 0; i < cols.Length; i++) if (P.x + 0.3f > cols[i].x0 && P.x - 0.3f < cols[i].x1 && P.z + 0.3f > cols[i].z0 && P.z - 0.3f < cols[i].z1 && cols[i].y0 < P.y + 1.05f && cols[i].y1 > P.y + 0.6f && cols[i].y0 >= P.y + 0.5f) { low = true; break; }
        duck = (DuckHeld() && onG) || low; dk = Mathf.Lerp(dk, duck ? 1f : 0f, Mathf.Min(1f, dt * 14f));
        float SP = duck ? 3.2f : 6.5f; var want = (f * mv.y + rt * mv.x) * SP; if (testOn) want = testDir * SP;
        var e = new Vector3(want.x - V.x, 0, want.z - V.z); float a = (onG ? (ml > 0 ? 70f : 95f) : 34f) * dt;
        if (kb > 0) kb -= dt; else if (e.magnitude <= a) { V.x = want.x; V.z = want.z; } else { e.Normalize(); V.x += e.x * a; V.z += e.z * a; }
        coyote = onG ? 0.12f : coyote - dt; jbuf = (JumpDown() || testJump) ? 0.14f : jbuf - dt; testJump = false;
        bool wasG = onG; if (jbuf > 0 && coyote > 0) { V.y = 13f; jbuf = 0; coyote = 0; onG = false; jumped = true; }
        if (!JumpHeld() && !testOn && V.y > 4f) V.y -= 60f * dt;
        bool og0 = onG; float vy0 = V.y; if (held) { V = Vector3.zero; onG = false; } else MovePlayer(dt);
        if (!og0 && onG && vy0 < -9f) Land(vy0);
        hurtT = Mathf.Max(0, hurtT - dt);
        if (mouse == null) return;
        float MS = meta.MS > 0 ? meta.MS : 0.58f; float spd = new Vector2(V.x, V.z).magnitude; bool back = mv.y < 0 && mv.x == 0; animT += dt;
        mouse.position = P; mouse.rotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg + 180f, 0); // het model kijkt van zichzelf naar achteren
        mouse.localScale = new Vector3(MS * (1 + 0.12f * dk), MS * (1 - 0.45f * dk), MS * (1 + 0.12f * dk)); ApplySquash();
        // looppas, sprong en staart zoals in de browserversie
        float s = Mathf.Min(1f, (onG ? spd : 0f) / 6f), ph = (back ? -animT : animT) * 10f;
        if (!onG) { Rot("legL", -1f); Rot("kneeL", 1.3f); Rot("legR", 0.25f); Rot("kneeR", 0.3f); Rot("armL", -2.5f, 0, -0.08f); Rot("armR", -2.2f, 0, 0.08f); Rot("elL", -0.3f); Rot("elR", -0.3f); }
        else
        {
            float sw = Mathf.Sin(ph) * 0.75f * s;
            Rot("legL", sw); Rot("legR", -sw); Rot("kneeL", Mathf.Max(0, -Mathf.Cos(ph)) * 1.1f * s + 0.05f); Rot("kneeR", Mathf.Max(0, Mathf.Cos(ph)) * 1.1f * s + 0.05f);
            Rot("armL", -sw * 0.8f, 0, -0.08f); Rot("armR", sw * 0.8f, 0, 0.08f); Rot("elL", -0.25f - 0.4f * s); Rot("elR", -0.25f - 0.4f * s);
        }
        Transform bt; if (mj.TryGetValue("b", out bt)) bt.localPosition = bRest + new Vector3(0, onG ? Mathf.Abs(Mathf.Cos(ph)) * 0.04f * s : 0f, 0);
        if (inv.Count > 0) { Rot("armL", -2.95f, 0, -0.08f); Rot("armR", -2.95f, 0, 0.08f); Rot("elL", -0.15f); Rot("elR", -0.15f); }
        bool showM = hurtT <= 0 || Mathf.FloorToInt(hurtT * 12f) % 2 == 0; if (mouse.gameObject.activeSelf != showM) mouse.gameObject.SetActive(showM);
        Rot("body", s * 0.1f);
        for (int i = 0; i < 8; i++) Rot("tail" + i, i < 3 ? 0.25f : -0.06f - s * 0.04f, Mathf.Sin(animT * 3f - i * 0.6f) * 0.22f);
        Rot("earL", 0, Mathf.Sin(animT * 1.7f) * 0.06f); Rot("earR", 0, -Mathf.Sin(animT * 1.7f) * 0.06f);
        SmoothMouse(dt);
    }

    void UpdateCamera(float dt)
    {
        const float dist = 5f; var f = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
        var head = P + Vector3.up * 0.9f; float up = Mathf.Max(0, -pitch), pe = Mathf.Max(pitch, -0.15f);
        var want = head - f * (Mathf.Cos(pe) * dist) + Vector3.up * (Mathf.Sin(pe) * dist);
        float t = SegBlocked(head, want); float tu = t >= 0 ? Mathf.Max(0.1f, t - 0.06f) : 1f; camT = tu < camT ? tu : Mathf.Min(tu, camT + dt * 2.5f);
        var pos = Vector3.Lerp(head, want, camT) + ShakeOff(); if (pos.y < 0.3f) pos.y = 0.3f;
        var look = P + f * 1.5f + Vector3.up * (1.05f + Mathf.Tan(Mathf.Min(1.35f, up * 1.15f)) * (dist + 1.5f));
        cam.transform.position = pos; cam.transform.LookAt(look);
    }

    void UpdateWorld(float dt)
    {
        // in welke kamer ben je: naam tonen, mist en omgevingslicht van die kamer
        ZoneRec z = null; foreach (var q in meta.zones) if (P.x >= q.r[0] && P.x <= q.r[1] && P.z >= q.r[2] && P.z <= q.r[3]) { z = q; break; }
        if (z != null && z != zone) { zone = z; if (arena == null) Say(z.name, 1.8f); }
        if (zone != null) { fogCol = Color.Lerp(fogCol, Hex(zone.fog), Mathf.Min(1, dt * 2)); hemiCol = Color.Lerp(hemiCol, Hex(zone.hemi), Mathf.Min(1, dt * 2)); }
        var fg = Lin(fogCol.r, fogCol.g, fogCol.b); RenderSettings.fogColor = fg; cam.backgroundColor = Lin(fogCol.r * 0.8f, fogCol.g * 0.8f, fogCol.b * 0.8f);
        var ground = Hex("#3a2616"); float I = lookOn ? 0.46f : 0.62f;
        RenderSettings.ambientSkyColor = Lin(hemiCol.r * I, hemiCol.g * I, hemiCol.b * I); RenderSettings.ambientGroundColor = Lin(ground.r * I, ground.g * I, ground.b * I);
        RenderSettings.ambientEquatorColor = Lin((hemiCol.r + ground.r) * 0.5f * I, (hemiCol.g + ground.g) * 0.5f * I, (hemiCol.b + ground.b) * 0.5f * I);
        // alleen de lampen dichtbij branden echt (net als in de browserversie)
        var near = new List<LampRec>(); foreach (var l in meta.lamps) { float d2 = (l.x - P.x) * (l.x - P.x) + (l.z - P.z) * (l.z - P.z); if (d2 < 110f * 110f) near.Add(l); }
        near.Sort((p, q) => ((p.x - P.x) * (p.x - P.x) + (p.z - P.z) * (p.z - P.z)).CompareTo((q.x - P.x) * (q.x - P.x) + (q.z - P.z) * (q.z - P.z)));
        if (near.Count > pool.Length) near.RemoveRange(pool.Length, near.Count - pool.Length);
        for (int i = 0; i < pool.Length; i++)
        {
            var k = poolK[i];
            if (k != null && near.Contains(k)) pool[i].intensity = Mathf.Lerp(pool[i].intensity, k.I * (lookOn ? 2.2f : 1.5f), Mathf.Min(1, dt * 3));
            else
            {
                pool[i].intensity = Mathf.Lerp(pool[i].intensity, 0, Mathf.Min(1, dt * 5));
                if (pool[i].intensity < 0.03f)
                {
                    LampRec n = null; foreach (var c in near) if (Array.IndexOf(poolK, c) < 0) { n = c; break; }
                    poolK[i] = n; if (n != null) { pool[i].transform.position = new Vector3(n.x, n.y, n.z); pool[i].color = LinHex(n.col); pool[i].range = n.d; }
                }
            }
        }
    }

    // ---------- spel: ingrediënten, dragen, deuren, zelf koken ----------
    StationRec Stn(string k) { foreach (var s in meta.game.stations) if (s.k == k) return s; return meta.game.stations[0]; }
    string IngName(string k) { foreach (var n in meta.game.ings) if (n.k == k) return n.name; return k; }
    RecipeRec Rec() { return recipe < meta.game.recipes.Length ? meta.game.recipes[recipe] : null; }
    StepRec Cur(RecipeRec R) { return R.steps[Mathf.Min(stp, R.steps.Length - 1)]; }
    static bool Has(string[] a, string n) { return Array.IndexOf(a, n) >= 0; }
    bool InHub() { return zone != null && zone.k == "hub"; }

    // klein model van een ingrediënt of gerecht, op maat gemaakt
    Small MakeSmall(string prefab, float size, bool flat = false)
    {
        var t = BuildPrefab(prefab, null); if (t == null) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); var c = g.GetComponent<Collider>(); if (c != null) Destroy(c); t = g.transform; }
        t.SetParent(transform, false); t.position = Vector3.zero; t.rotation = Quaternion.identity;
        var rs = t.GetComponentsInChildren<Renderer>(); var sm = new Small { t = t, h = size, y0 = 0, n = prefab };
        if (rs.Length > 0)
        {
            var b = rs[0].bounds; foreach (var r in rs) { b.Encapsulate(r.bounds); r.shadowCastingMode = ShadowCastingMode.Off; }
            float s = size / Mathf.Max(0.01f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z))); t.localScale = t.localScale * s; sm.h = b.size.y * s; sm.y0 = -b.min.y * s;
            if (flat) { var ls = t.localScale; t.localScale = new Vector3(ls.x, ls.y * 0.3f, ls.z); sm.h *= 0.3f; sm.y0 *= 0.3f; }   // een plat sneetje
        }
        return sm;
    }
    void Kill(Small s) { if (s != null && s.t != null) Destroy(s.t.gameObject); }

    void Hurt(Vector3 from)
    {
        if (hurtT > 0 || god) return; hp--; hurtT = 1.4f; V.y = 6f; Shake(0.25f);
        var d = new Vector3(P.x - from.x, 0, P.z - from.z); if (d.sqrMagnitude < 1e-4f) d = Vector3.forward; d.Normalize(); V.x = d.x * 9f; V.z = d.z * 9f; kb = 0.25f;
        if (hp <= 0 && arena != null) { hp = meta.game.hp > 0 ? meta.game.hp : 5; held = false; ArenaDie(); return; }
        if (hp <= 0) { hp = meta.game.hp > 0 ? meta.game.hp : 5; LoseAll(); P = CP; V = Vector3.zero; held = false; Say("Oei! Je begint weer bij het begin van de keuken.", 3f); }
    }
    void LoseAll()
    {
        if (inv.Count == 0) return; inv.Clear();
        foreach (var it in items) if (it.d.r == recipe && it.got && !pan.Contains(it.d.n) && !used.Contains(it.d.n)) it.got = false;
        Say("Oh nee! Chef Bert heeft al je ingrediënten afgepakt! Ze liggen weer op hun plek.", 3f);
    }

    void UpdateGame(float dt)
    {
        var R = Rec();
        // deuren: gaan open als je genoeg sleutels hebt
        foreach (var g in gates)
        {
            float d = new Vector2(P.x - g.d.x, P.z - g.d.z).magnitude;
            if (!g.open && d < 4.2f)
            {
                if (keys >= g.d.key) { g.open = true; if (g.ci >= 0) cols[g.ci].off = true; if (g.d.key > 0) Say("Sleutel " + g.d.key + " past! De deur gaat open.", 2f); }
                else if (gameT - g.told > 4f) { g.told = gameT; Say("Op slot! Je hebt sleutel " + g.d.key + " nodig. Kook eerst " + g.d.key + " gerechten.", 2.6f); }
            }
            g.y = Mathf.Lerp(g.y, g.open ? meta.game.DH - 0.3f : 0f, Mathf.Min(1, dt * 3)); g.g.localPosition = new Vector3(0, g.y, 0);
        }
        // ingrediënten van dit level
        foreach (var it in items)
        {
            bool show = it.d.r == recipe && !it.got && it.avail; if (it.t.gameObject.activeSelf != show) it.t.gameObject.SetActive(show); if (!show) continue;
            it.t.Rotate(0, dt * 92f, 0, Space.World); it.t.position = new Vector3(it.d.x, it.d.y + 0.1f + Mathf.Sin(gameT * 3f + it.d.x) * 0.12f, it.d.z);
            if (Mathf.Abs(P.x - it.d.x) < it.d.rad && Mathf.Abs(P.z - it.d.z) < it.d.rad && P.y > it.d.y - 0.8f && P.y < it.d.y + it.d.ht)
            {
                it.got = true; inv.Add(it.d.n); PuffAt(new Vector3(it.d.x, it.d.y + 1f, it.d.z), 8, cGold, 2.6f, 0.24f); var Cs = Cur(R); bool use = Has(Cs.need, it.d.n); bool rdy = use;
                foreach (var n in Cs.need) if (!inv.Contains(n) && !pan.Contains(n)) rdy = false;
                Say(IngName(it.d.n) + "!" + (rdy ? " Breng het naar " + Stn(Cs.at).name + "." : use ? " Hiermee kun je al beginnen bij " + Stn(Cs.at).name + "." : ""), 2.6f);
            }
        }
        UpdateCarry(); UpdatePan(dt);
        jumped = false;
    }

    void UpdateCarry()
    {
        string k = string.Join(",", inv.ToArray()); float MS = meta.MS > 0 ? meta.MS : 0.58f;
        if (k != carryKey) { carryKey = k; foreach (var c in carry) Kill(c); carry.Clear(); foreach (var n in inv) carry.Add(MakeSmall("ing_" + n, 1.1f * MS)); }
        float y = P.y + 1.72f * MS * (1 - 0.45f * dk); int i = 0;
        foreach (var c in carry) { c.t.position = new Vector3(P.x, y + c.y0, P.z); c.t.rotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, Mathf.Sin(gameT * 5f + i) * 3f * (1 + i * 0.3f)); y += c.h + 0.02f * MS; i++; }
        carryH = y - P.y;
    }

    void UpdatePan(float dt)
    {
        var R = Rec(); dropT -= dt; if (R == null) return; var st = Cur(R); var S = Stn(st.at); var SP = new Vector3(S.x, S.y, S.z);
        float dS = new Vector2(P.x - S.x, P.z - S.z).magnitude; bool pn = st.at == "pan";
        // wat je draagt springt in de pan / op de plank als je ernaast staat
        if (cook == null && dropT <= 0 && dS < 3.6f && (S.floor ? P.y < 2f : P.y > S.y - 3.4f))
        {
            int ix = inv.FindIndex(n => Has(st.need, n) && !pan.Contains(n));
            if (ix >= 0)
            {
                string n = inv[ix]; inv.RemoveAt(ix); dropT = 0.35f; var m = MakeSmall("ing_" + n, 0.9f); int k = inpan.Count + fly.Count; float a = k * 2.4f, kr = 0.55f * Mathf.Min(1, k);
                var to = S.floor ? new Vector3(S.x + 1.8f, 1.2f, S.z - (k - 1.5f) * 0.7f) : new Vector3(S.x + Mathf.Cos(a) * kr, S.y + (pn ? 0.62f : 0.1f) + m.y0 + (k > 3 ? 0.2f : 0f), S.z - Mathf.Sin(a) * kr);
                if (st.at == "plank") to = new Vector3(S.x + (k % 4 >= 2 ? 0.95f : -0.85f), S.y + 0.05f + m.y0, S.z + (k % 2 == 0 ? 2.05f : -2.05f));   // op de snijplank netjes naast elkaar
                fly.Add(new Fly { m = m, t = 0, from = P + Vector3.up * (carryH + 0.2f), to = to }); m.t.position = P + Vector3.up * (carryH + 0.2f);
            }
        }
        for (int i = fly.Count - 1; i >= 0; i--)
        {
            var f = fly[i]; f.t += dt / 0.5f; float s = Mathf.Min(1, f.t); var p = Vector3.Lerp(f.from, f.to, s); p.y += Mathf.Sin(s * Mathf.PI) * 1.6f; f.m.t.position = p; f.m.t.Rotate(0, dt * 460f, 0, Space.World);
            if (s >= 1)
            {
                fly.RemoveAt(i); inpan.Add(f.m); pan.Add(f.m.n.Substring(4));
                var miss = new List<string>(); foreach (var n in st.need) if (!pan.Contains(n) && !inv.Contains(n)) miss.Add(IngName(n));
                bool more = false; foreach (var n in inv) if (Has(st.need, n)) more = true;
                if (miss.Count > 0 && fly.Count == 0 && !more) Say("Dat ligt klaar! Nog halen: " + string.Join(", ", miss.ToArray()), 3.2f);
            }
        }
        bool all = true; foreach (var n in st.need) if (!pan.Contains(n)) all = false;
        if (cook == null && fly.Count == 0 && all && (st.need.Length > 0 || stp > 0)) cook = new Cook { t = 0, T = st.T, R = R, st = st, pp = P, og = onG };
        // het hoofdingrediënt blijft zichtbaar liggen op de plek waar je werkt (het geroosterde brood op de plank terwijl je smeert)
        string wantK = stp > 0 ? R.steps[0].need[0] + "@" + st.at : "";
        if (stepShowK != wantK)
        {
            Kill(stepShow); stepShow = null; stepShowK = wantK;
            if (wantK != "" && st.at == "plank") stepShow = FlatBase(R.steps[0].need[0], S);
            else if (wantK != "") { stepShow = MakeSmall("ing_" + R.steps[0].need[0], 1.5f, R.steps[0].need[0] == "brood" && !pn && !S.floor); stepShow.t.position = S.floor ? new Vector3(S.x + 1.8f, 1.2f, S.z) : new Vector3(S.x, S.y + (pn ? 0.62f : 0.1f) + stepShow.y0, S.z); }
        }
        if (cook != null)
        {
            var c = cook; bool nearC = dS < 4.2f && (S.floor ? P.y < 3f : P.y > S.y - 3.4f);
            // JIJ doet het werk: heen en weer rennen om te smeren / roeren / mengen, springen om te snijden, om te keren of de hendel in te duwen. Alleen de oven bakt vanzelf.
            if (NeedsHeat(c.st.at) && !Heat(c, S, dt)) { }
            else if (c.st.act == "wait") c.t += dt;
            else if (c.st.act == "rub" && c.st.at == "plank") RubUpdate(c, S, dt);
            else if (nearC)
            {
                float mvd = new Vector2(P.x - c.pp.x, P.z - c.pp.z).magnitude;
                if (c.st.act == "rub") { if (mvd < 1.5f && onG) { c.t += mvd / 20f * c.T; stirD += mvd; } }
                else if (jumped) { c.t += c.T / 4f + 0.01f; CookBump(S); CookJump(c, S); if (stepShow != null && c.st.at != "plank") stepShow.t.Rotate(0, 70f, 0, Space.World); }
            }
            c.pp = P; c.og = onG;
            if (c.st.at != "plank") for (int i = 0; i < inpan.Count; i++) inpan[i].t.position += Vector3.up * (Mathf.Sin(gameT * 9f + i * 1.3f) * 0.004f);
            if (c.t >= c.T)
            {
                foreach (var m in inpan) Kill(m); inpan.Clear(); cook = null; CookFxEnd();
                if (stp < c.R.steps.Length - 1) { used.AddRange(c.st.need); pan.Clear(); stp++; Say("Gelukt: " + c.st.label + ". Nu: " + Cur(c.R).label, 3.5f); }
                else CookDone(c.R);
            }
        }
    }

    void CookDone(RecipeRec R)
    {
        PuffAt(P + Vector3.up, 18, cGold, 4f, 0.3f, 1f); Shake(0.08f);
        foreach (var st in R.steps) foreach (var n in st.need) inv.Remove(n);
        pan.Clear(); used.Clear(); stp = 0; recipe++; keys = recipe;
        var dm = MakeSmall("dish_" + R.dish, 2.6f); int k = dishes.Count; dm.t.position = new Vector3(31f + (k % 3) * 3f, 0.02f + dm.y0, 26f - (k / 3) * 3.2f); dishes.Add(dm.t);
        var nx = Rec(); Say(R.n + " klaar! Je hebt sleutel " + keys + ". " + (nx != null ? "Nu: " + nx.n.ToLower() + "." : "Alle gerechten zijn klaar!"), 4.5f);
    }

    // ---------- chef Bert in de keuken ----------
    void CSet(string j, float x, float y = 0f, float z = 0f) { cWant[j] = new Vector3(x, y, z); }
    Vector3 CFwd() { return new Vector3(Mathf.Sin(cYaw * Mathf.Deg2Rad), 0, Mathf.Cos(cYaw * Mathf.Deg2Rad)); }
    void ChefTurn(float want, float dt, float k = 6f) { cYaw += Mathf.DeltaAngle(cYaw, want) * Mathf.Min(1, dt * k); }
    static float YawTo(float dx, float dz) { return Mathf.Atan2(dx, dz) * Mathf.Rad2Deg; }
    bool ChefBlocked(float x, float z)
    {
        const float r = 1.6f; for (int i = 0; i < footIx; i++) { if (cols[i].off || cols[i].y1 < 2.2f || cols[i].y0 > 10f) continue; if (x + r > cols[i].x0 && x - r < cols[i].x1 && z + r > cols[i].z0 && z - r < cols[i].z1) return true; }
        return x < -42f || x > 37.5f || z < -42f || z > 42f;
    }
    void ChefMove(float dx, float dz, float v, float dt)
    {
        float d = Mathf.Sqrt(dx * dx + dz * dz); if (d < 1e-5f) d = 1; float ux = dx / d, uz = dz / d; const float la = 2.2f;
        if (ChefBlocked(C.x + ux * la, C.z + uz * la))
        {
            foreach (float a0 in new[] { 0.5f, -0.5f, 1f, -1f, 1.5f, -1.5f, 2.2f, -2.2f })
            {
                float aa = a0 * (cSteer >= 0 ? 1 : -1), cx = Mathf.Cos(aa), sx = Mathf.Sin(aa), nx2 = ux * cx - uz * sx, nz2 = ux * sx + uz * cx;
                if (!ChefBlocked(C.x + nx2 * la, C.z + nz2 * la)) { ux = nx2; uz = nz2; cSteer = aa; break; }
            }
        }
        float k = Mathf.Min(1, dt * 3.2f); cVx = Mathf.Lerp(cVx, ux * v, k); cVz = Mathf.Lerp(cVz, uz * v, k);
        float nx = C.x + cVx * dt, nz = C.z + cVz * dt;
        if (ChefBlocked(C.x, C.z) || !ChefBlocked(nx, nz)) { C.x = nx; C.z = nz; } else if (!ChefBlocked(nx, C.z)) { C.x = nx; cVz *= 0.5f; } else if (!ChefBlocked(C.x, nz)) { C.z = nz; cVx *= 0.5f; } else { cVx *= 0.3f; cVz *= 0.3f; }
        float sp = Mathf.Sqrt(cVx * cVx + cVz * cVz); cPh += dt * sp * 0.24f; if (sp > 0.3f) ChefTurn(YawTo(cVx, cVz), dt, 4.5f);
    }
    bool ChefStep(float tx, float tz, float v, float dt)
    {
        float dx = tx - C.x, dz = tz - C.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d < 0.8f) { cVx *= 0.85f; cVz *= 0.85f; return true; }
        ChefMove(dx, dz, Mathf.Min(v, d * 2 + 1), dt); return false;
    }
    bool ChefSees()
    {
        if (!InHub() || P.y > 11f || Hidden()) return false; float dx = P.x - C.x, dz = P.z - C.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d > (duck ? 13f : P.y > 5f ? 18f : 36f)) return false;
        var f = CFwd(); if ((dx * f.x + dz * f.z) / (d > 0 ? d : 1) < 0.35f && d > 5f) return false;
        return SegBlocked(new Vector3(C.x, 12.5f, C.z), new Vector3(P.x, P.y + 0.7f, P.z), false) < 0;
    }
    // zijn voet kan alleen bij je als er niets boven je hangt (tafel, plank, kast) en er niets hoogs tussen jullie in staat
    bool StompFree(float x, float z)
    {
        for (int i = 0; i < footIx; i++) { if (cols[i].off) continue; if (x + 0.2f > cols[i].x0 && x - 0.2f < cols[i].x1 && z + 0.2f > cols[i].z0 && z - 0.2f < cols[i].z1 && cols[i].y0 > P.y + 0.4f && cols[i].y0 < P.y + 9f) return false; }
        float t = SegBlocked(new Vector3(C.x, 2.2f, C.z), new Vector3(x, P.y + 0.6f, z), false); return t < 0 || t > 0.97f;
    }
    bool GrabFree() { float t = SegBlocked(new Vector3(C.x, 9f, C.z), new Vector3(P.x, P.y + 0.7f, P.z), false); return t < 0 || t > 0.95f; }
    void SeeMsg() { Say("Chef Bert ziet je! Rennen en verstoppen!", 2f); }

    void ChefAI(float dt)
    {
        var G = meta.game.chef; cMode = "walk"; cWind = 0f; cCyc -= dt;
        if (cSt == "away") { cT -= dt; if (cT <= 0) { cSt = "back"; C = new Vector3(G.door.x, 0, G.door.z); if (InHub()) Say("Chef Bert komt terug! Verstop je!", 2.2f); } return; }
        if (cSt == "back") { if (ChefStep(30f, -12f, 5f, dt)) { cSt = "idle"; cCyc = 25f + UnityEngine.Random.value * 15f; cI = UnityEngine.Random.Range(0, 3); cWalk = true; } if (ChefSees()) { cSt = "chase"; cLost = 0; SeeMsg(); } return; }
        if (cSt == "leave")
        {   // om het kookeiland en de krukken heen: eerst ten oosten ervan, dan naar de deur
            bool via = C.x > 3f && C.z > -24f; float vx = 31f, vz = C.x < 29.5f ? (C.z > 14f ? 18f : C.z) : -27f;
            if (via) ChefStep(vx, vz, 5f, dt); else if (ChefStep(G.door.x, G.door.z, 5f, dt)) { cSt = "away"; cT = 22f + UnityEngine.Random.value * 8f; if (InHub()) Say("Chef Bert gaat ingrediënten halen! Nu kun je rustig koken.", 2.6f); }
            if (ChefSees() && new Vector2(P.x - C.x, P.z - C.z).magnitude < 14f) { cSt = "chase"; cLost = 0; } return;
        }
        if (cSt == "round")
        {
            var q = G.lap[cRi]; if (ChefStep(q.x, q.z, 3.6f, dt)) { cRi++; if (cRi >= G.lap.Length) { cSt = "idle"; cRt = 16f + UnityEngine.Random.value * 8f; cI = UnityEngine.Random.Range(0, 3); cWalk = true; } }
            if (ChefSees() && new Vector2(P.x - C.x, P.z - C.z).magnitude < 11f) { cSt = "chase"; cLost = 0; cRt = 16f; SeeMsg(); } return;
        }
        if (cSt == "stomp")
        {
            cT += dt; float k = cT < 0.75f ? cT / 0.75f : Mathf.Max(0, 1 - (cT - 0.75f) / 0.08f);
            if (cT < 0.45f) { cTx = Mathf.Lerp(cTx, P.x, Mathf.Min(1, dt * 5)); cTz = Mathf.Lerp(cTz, P.z, Mathf.Min(1, dt * 5)); }
            ring.SetActive(!cHit); ring.transform.position = new Vector3(cTx, 0.06f, cTz); ChefTurn(YawTo(cTx - C.x, cTz - C.z), dt, 10f);
            if (cT >= 0.83f && !cHit) { cHit = true; ring.SetActive(false); Shake(0.28f); PuffAt(new Vector3(cTx, 0.1f, cTz), 12, cDust, 4f, 0.4f, 0.3f); if (new Vector2(P.x - cTx, P.z - cTz).magnitude < 2.6f && P.y < 2.5f && StompFree(P.x, P.z)) Hurt(new Vector3(cTx, 0, cTz)); }
            if (cT > 1.5f) { cSt = "chase"; cCool = 0.9f; } cMode = "stomp"; cWind = k; return;
        }
        if (cSt == "grab")
        {   // je zit hoog (aanrecht, kookeiland): hij buigt voorover en grijpt je met zijn hand
            cT += dt; float k = cT < 0.8f ? cT / 0.8f : Mathf.Clamp01(1 - (cT - 1.3f) / 0.35f);
            if (cT < 0.3f) { cTx = Mathf.Lerp(cTx, P.x, Mathf.Min(1, dt * 5)); cTz = Mathf.Lerp(cTz, P.z, Mathf.Min(1, dt * 5)); cTy = P.y; }
            ring.SetActive(!cHit); ring.transform.position = new Vector3(cTx, cTy + 0.08f, cTz);
            float gx = cTx - C.x, gz = cTz - C.z, gd = Mathf.Sqrt(gx * gx + gz * gz); cReachD = gd; ChefTurn(YawTo(gx, gz) + Mathf.Asin(Mathf.Min(0.9f, 3.3f / (gd > 0 ? gd : 1))) * Mathf.Rad2Deg, dt, 10f);
            if (cT >= 0.8f && !cHit) { cHit = true; ring.SetActive(false); if (new Vector2(P.x - cTx, P.z - cTz).magnitude < 2.3f && Mathf.Abs(P.y - cTy) < 2.6f && hurtT <= 0 && GrabFree()) { cGot = true; Say("Chef Bert heeft je te pakken!", 1.6f); } }
            held = cGot;
            if (cGot) { Transform h; if (cj.TryGetValue("handR", out h)) { var hp3 = h.position; P = new Vector3(hp3.x, Mathf.Max(0, hp3.y - 0.6f), hp3.z); } V = Vector3.zero; if (cT > 1.3f) { cGot = false; held = false; Hurt(C); LoseAll(); } }
            if (cT > 1.7f) { cSt = "chase"; cCool = 1.6f; cGot = false; held = false; } cMode = "grab"; cWind = k; return;
        }
        bool sees = ChefSees();
        if (cSt == "chase")
        {
            float d = new Vector2(P.x - C.x, P.z - C.z).magnitude; bool feel = d < 3.2f && P.y < 4f && InHub() && StompFree(P.x, P.z) && !Hidden();
            if (sees || feel) { cLost = 0; cLx = P.x; cLz = P.z; } else cLost += dt;
            if (cLost > 3.2f) { cSt = "idle"; cWalk = false; cT = 2f; Say("Chef Bert is je kwijt...", 1.6f); cMode = "calm"; return; }
            cCool -= dt;
            if ((sees || feel) && d < 5.5f && P.y < 4f && cCool <= 0 && StompFree(P.x, P.z)) { cSt = "stomp"; cT = 0; cHit = false; cTx = P.x; cTz = P.z; cMode = "stomp"; return; }
            if (sees && d < 8f && P.y >= 4f && cCool <= 0) { cSt = "grab"; cT = 0; cHit = false; cGot = false; cTx = P.x; cTz = P.z; cTy = P.y; Say("Pas op, hij grijpt! Spring weg!", 1.2f); cMode = "grab"; return; }
            ChefStep(cLx, cLz, 5.6f, dt); return;
        }
        // rustig: koken aan het aanrecht, iets halen, af en toe een rondje of de keuken uit
        if (sees && (cWalk || UnityEngine.Random.value < dt * 3)) { cSt = "chase"; cLost = 0; cLx = P.x; cLz = P.z; SeeMsg(); return; }
        if (cCyc <= 0 && cook == null) { cSt = "leave"; return; }
        if (!cWalk) { cRt -= dt; if (cRt <= 0 && cCyc > 20f) { cSt = "round"; cRi = 0; if (InHub()) Say("Chef Bert loopt een rondje door de keuken! Nu kun je rustig koken.", 2.6f); return; } }
        var sp = G.spots[Mathf.Clamp(cI, 0, G.spots.Length - 1)];
        if (cWalk) { float d = new Vector2(sp.x - C.x, sp.z - C.z).magnitude; if (d < 0.9f) { cWalk = false; cT = cI >= 3 ? 1.8f : 7f + UnityEngine.Random.value * 6f; } else ChefStep(sp.x, sp.z, 5f, dt); return; }
        ChefTurn(sp.yaw, dt, 4f); cT -= dt;
        if (cT <= 0) { int n; if (cI >= 3) n = UnityEngine.Random.Range(0, 3); else { do n = UnityEngine.Random.value < 0.4f ? 3 + UnityEngine.Random.Range(0, 2) : UnityEngine.Random.Range(0, 3); while (n == cI); } cI = Mathf.Min(n, G.spots.Length - 1); cWalk = true; }
        cMode = "calm";
    }

    void UpdateChef(float dt)
    {
        if (chef == null) return;
        if (arena != null) ChefFight(dt); else ChefAI(dt);
        bool vis = arena != null || (InHub() && cSt != "away"); if (chef.gameObject.activeSelf != vis) chef.gameObject.SetActive(vis); if (!vis && ring.activeSelf) ring.SetActive(false);
        chef.position = new Vector3(C.x, 0, C.z); chef.rotation = Quaternion.Euler(0, cYaw + 180f, 0);
        // houding (zoals in de browserversie), met een zachte overgang tussen houdingen
        foreach (var k in CHJ) cWant[k] = Vector3.zero; cBodyWant = 6.4f; float t = gameT, brow = 0f;
        if (cMode == "stomp")
        {
            float k = cWind; brow = 0.5f; CSet("legR", -1.35f * k); CSet("knR", 1.5f * k); CSet("legL", 0.12f * k); CSet("body", -0.18f * k); cBodyWant = 6.4f + 0.25f * k;
            CSet("armL", -0.9f * k - 0.3f, 0, -0.6f * k); CSet("armR", -0.9f * k - 0.3f, 0, 0.6f * k); CSet("elL", -0.5f); CSet("elR", -0.5f); CSet("head", 0.25f);
        }
        else if (cMode == "grab")
        {
            float k = cWind, e = k * k * (3 - 2 * k), far = Mathf.Clamp01((cReachD - 2.5f) / 5f), low = Mathf.Clamp01((9.5f - cTy) / 6f), L = (0.22f + 0.3f * far) * e; brow = 0.5f;
            CSet("body", L); cBodyWant = 6.4f - 0.3f * e; CSet("legL", -0.45f * e); CSet("knL", 0.4f * e); CSet("legR", 0.3f * e);
            CSet("armR", -(1.3f - 0.25f * low) * e - L - 0.2f * (1 - e), 0, 0.1f * e); CSet("elR", -0.6f * (1 - e) - 0.05f); CSet("armL", 0.5f * e - 0.3f, 0, -0.35f * e); CSet("elL", -0.5f); CSet("head", -0.25f * e);
        }
        else if (cMode == "angry")
        {   // boos: hij haalt ver uit en gooit met zijn hele lijf
            float thr = arena != null ? arena.thr : 0f, w = cWind, p = thr > 0 ? 1 - thr : -1f, whip = p >= 0 ? Mathf.Sin(Mathf.Min(1, p / 0.55f) * Mathf.PI / 2) : 0f, rec = p >= 0 ? Mathf.Max(0, (p - 0.55f) / 0.45f) : 0f; brow = 0.45f;
            float twist = Mathf.Sin(t * 2) * 0.05f, lean = 0f, arm = -0.5f + Mathf.Sin(t * 4 + 1) * 0.1f, el = -0.8f, aLx = -0.5f + Mathf.Sin(t * 4) * 0.1f, aLz = 0f, lL = 0f, kL = 0f, lR = 0f, aRz = 0f;
            if (p >= 0) { twist = Mathf.Lerp(-0.7f + whip * 1.3f, 0, rec); lean = Mathf.Lerp(-0.22f + whip * 0.55f, 0, rec); arm = Mathf.Lerp(-2.9f + whip * 1.9f, -0.5f, rec); el = Mathf.Lerp(-1.0f * (1 - whip), -0.8f, rec); lL = Mathf.Lerp(-0.55f * whip, 0, rec); kL = Mathf.Lerp(0.4f * whip, 0, rec); lR = Mathf.Lerp(0.35f * whip, 0, rec); cBodyWant = 6.4f - whip * 0.35f * (1 - rec); aLx = Mathf.Lerp(-1.2f + whip * 1.6f, -0.5f, rec); aRz = Mathf.Lerp(0.85f, 0.2f, whip) * (1 - rec); }
            else if (w > 0) { float e = w * w * (3 - 2 * w); twist = -0.7f * e; lean = -0.22f * e; arm = -0.5f - 2.4f * e; el = -0.5f - 0.5f * e; aLx = -0.5f - 0.7f * e; aLz = -0.3f * e; lR = 0.25f * e; cBodyWant = 6.4f + 0.15f * e; aRz = 0.85f * w; }
            else cBodyWant = 6.4f + Mathf.Abs(Mathf.Sin(t * 3)) * 0.08f;
            CSet("armL", aLx, 0, aLz); CSet("elL", -0.8f); CSet("armR", arm, 0, aRz); CSet("elR", el); CSet("body", lean, twist); CSet("head", 0.08f - lean * 0.5f); CSet("legL", lL); CSet("knL", kL); CSet("legR", lR);
        }
        else if (cMode == "walk")
        {
            float ph = cPh * 4.5f, sn = Mathf.Sin(ph), cs = Mathf.Cos(ph), a = sn * 0.5f;
            CSet("legL", a); CSet("legR", -a); CSet("knL", Mathf.Max(0, -cs) * 0.75f + 0.05f); CSet("knR", Mathf.Max(0, cs) * 0.75f + 0.05f);
            CSet("armL", -a * 0.85f, 0, -0.08f - Mathf.Abs(sn) * 0.04f); CSet("armR", a * 0.85f, 0, 0.08f + Mathf.Abs(sn) * 0.04f); CSet("elL", -0.3f - Mathf.Max(0, sn) * 0.45f); CSet("elR", -0.3f - Mathf.Max(0, -sn) * 0.45f);
            cBodyWant = 6.4f + Mathf.Cos(ph * 2) * 0.1f; CSet("body", 0.07f, sn * 0.13f, cs * 0.035f); CSet("head", 0.02f, -sn * 0.1f, -cs * 0.03f);
        }
        else
        {   // koken: roeren met rechts, hakken met links
            CSet("armR", -0.55f + Mathf.Sin(t * 5) * 0.12f, 0, Mathf.Cos(t * 5) * 0.18f); CSet("elR", -0.75f); CSet("armL", -0.45f); CSet("elL", -0.55f - Mathf.Abs(Mathf.Sin(t * 8)) * 0.45f);
            CSet("body", 0, Mathf.Sin(t * 0.7f) * 0.15f, Mathf.Sin(t * 0.9f) * 0.02f); CSet("head", 0.35f + Mathf.Sin(t * 1.3f) * 0.05f, Mathf.Sin(t * 0.5f) * 0.12f); cBodyWant = 6.4f + Mathf.Sin(t * 1.7f) * 0.05f;
            CSet("legL", Mathf.Sin(t * 0.7f) * 0.03f); CSet("legR", -Mathf.Sin(t * 0.7f) * 0.03f);
        }
        float bl = (cMode == "stomp" || cMode == "grab" || cMode == "angry") ? 0.55f : 0.2f; bl = 1 - Mathf.Pow(1 - bl, dt * 60f);
        foreach (var k in CHJ) { cPose[k] = Vector3.Lerp(cPose[k], cWant[k], bl); RotJ(cj, k, cPose[k].x, cPose[k].y, cPose[k].z); }
        cBodyY = Mathf.Lerp(cBodyY, cBodyWant, bl); Transform bt; if (cj.TryGetValue("body", out bt)) bt.localPosition = cBodyRest + new Vector3(0, cBodyY - 6.4f, 0);
        RotJ(cj, "brows0", 0, 0, -brow); RotJ(cj, "brows1", 0, 0, brow);
        bool grip = (cSt == "grab" && cHit) || holdOn; Transform fo, fg; if (cj.TryGetValue("fingO1", out fo) && cj.TryGetValue("fingG1", out fg)) { if (fg.gameObject.activeSelf != grip) fg.gameObject.SetActive(grip); if (fo.gameObject.activeSelf == grip) fo.gameObject.SetActive(!grip); }
        // alleen zijn neergezette schoenen houden je tegen: je kunt tussen zijn benen en onder een opgetilde voet door
        string[] kn = { "knL", "knR" };
        for (int i = 0; i < 2; i++)
        {
            Transform kt; int ci = footIx + i; if (!vis || !cj.TryGetValue(kn[i], out kt)) { cols[ci].off = true; continue; }
            var fp = kt.TransformPoint(new Vector3(0, -3.2f, -0.35f)); const float r = 0.85f; bool down = fp.y < 0.4f;
            bool over = P.x + 0.3f > fp.x - r && P.x - 0.3f < fp.x + r && P.z + 0.3f > fp.z - r && P.z - 0.3f < fp.z + r && P.y < 1.6f;
            if (!down || (over && cols[ci].off)) { cols[ci].off = true; continue; }
            cols[ci] = new Box { x0 = fp.x - r, x1 = fp.x + r, y0 = 0, y1 = 1.6f, z0 = fp.z - r, z1 = fp.z + r, nocam = true, off = false };
        }
    }

    // ---------- tekst: kookmenu linksboven, levens, sleutels, meldingen, kookbalk, wegwijzers ----------
    void Panel(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }
    void OnGUI()
    {
        float s = Screen.height / 720f; var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(26 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter, wordWrap = true };
        if (error != "") { Shadow(new Rect(Screen.width * 0.1f, Screen.height * 0.4f, Screen.width * 0.8f, 200 * s), error, st, new Color(1f, 0.5f, 0.4f)); return; }
        if (meta == null || meta.game == null || white == null) return;
        if (TitleGUI(s)) return;
        placed.Clear();
        var left = new GUIStyle(st) { alignment = TextAnchor.UpperLeft, fontSize = Mathf.RoundToInt(20 * s), wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0) }; var small = new GUIStyle(left) { fontSize = Mathf.RoundToInt(17 * s), fontStyle = FontStyle.Normal };
        // kookmenu
        var R = Rec(); float x = 16 * s, y = 14 * s, w = 380 * s;
        if (R != null)
        {
            var cur = Cur(R); int px = 46; for (int i = 0; i < R.steps.Length; i++) { px += 26; if (i >= stp) px += R.steps[i].need.Length * 24; }
            bool anyI = false, allI = cur.need.Length > 0; foreach (var n in cur.need) { if (inv.Contains(n)) anyI = true; if (!inv.Contains(n) && !pan.Contains(n)) allI = false; }
            bool go = cook == null && anyI; if (go) px += 30;
            menuR = new Rect(x, y, w, (px + 10) * s); Panel(menuR, new Color(0.12f, 0.07f, 0.04f, 0.78f));
            float ty = y + 8 * s; Icon(R.dish, x + 10 * s, ty, 28 * s); Shadow(new Rect(x + 46 * s, ty, w, 30 * s), "Level " + (recipe + 1) + ": kook " + R.n, left, new Color(1f, 0.86f, 0.4f)); ty += 36 * s;
            for (int i = 0; i < R.steps.Length; i++)
            {
                bool done = i < stp, now = i == stp; Shadow(new Rect(x + 12 * s, ty, w, 26 * s), (done ? "[x] " : (i + 1) + ". ") + R.steps[i].label, small, done ? new Color(0.6f, 0.9f, 0.5f) : now ? Color.white : new Color(0.75f, 0.7f, 0.65f)); ty += 26 * s;
                if (!done) foreach (var n in R.steps[i].need)
                    {
                        bool inP = now && pan.Contains(n), inI = inv.Contains(n); Icon(n, x + 34 * s, ty + 1 * s, 20 * s);
                        Shadow(new Rect(x + 60 * s, ty, w, 24 * s), IngName(n) + (inP ? "  (ligt klaar)" : inI ? "  (bij je)" : ""), small, inP ? new Color(0.6f, 0.9f, 0.5f) : inI ? new Color(1f, 0.9f, 0.5f) : now ? Color.white : new Color(0.75f, 0.7f, 0.65f)); ty += 24 * s;
                    }
            }
            if (go) Shadow(new Rect(x + 12 * s, ty + 2 * s, w, 28 * s), (allI ? "Breng het naar " : "Begin alvast bij ") + Stn(cur.at).name + "!", left, new Color(1f, 0.86f, 0.4f));
        }
        else { Panel(new Rect(x, y, w, 50 * s), new Color(0.12f, 0.07f, 0.04f, 0.78f)); Shadow(new Rect(x + 12 * s, y + 8 * s, w, 30 * s), "Alle 20 gerechten zijn klaar!", left, new Color(1f, 0.86f, 0.4f)); }
        // levens (hartjes) en sleutels
        var right = new GUIStyle(st) { alignment = TextAnchor.UpperRight };
        if (icons.ContainsKey("hart"))
        {
            for (int i = 0; i < 5; i++) Icon(i < hp ? "hart" : "hartleeg", Screen.width - (16 + (5 - i) * 38) * s, 14 * s, 34 * s);
            Icon("sleutel", Screen.width - 130 * s, 56 * s, 34 * s); Shadow(new Rect(Screen.width - 96 * s, 56 * s, 80 * s, 36 * s), keys + "/" + meta.game.recipes.Length, right, Color.white);
        }
        else Shadow(new Rect(Screen.width - 420 * s, 14 * s, 400 * s, 36 * s), "Levens: " + hp + "    Sleutels: " + keys + "/" + meta.game.recipes.Length, right, Color.white);
        if (msgT > 0) Shadow(new Rect(Screen.width * 0.2f, 90 * s, Screen.width * 0.6f, 140 * s), msg, new GUIStyle(st) { fontSize = Mathf.RoundToInt(32 * s) }, Color.white);
        HideGUI(s, small);
        // kookbalk onderaan
        if (cook != null && R != null && new Vector2(P.x - Stn(cook.st.at).x, P.z - Stn(cook.st.at).z).magnitude < 16f)
        {
            var S = Stn(cook.st.at); bool nearC = new Vector2(P.x - S.x, P.z - S.z).magnitude < 4.2f; float p = Mathf.Clamp01(cook.t / cook.T), bw = 420 * s, bx = (Screen.width - bw) / 2, by = Screen.height - 150 * s;
            Shadow(new Rect(Screen.width * 0.1f, by, Screen.width * 0.8f, 40 * s), NeedsHeat(cook.st.at) && !heatOn ? HeatHint(S) : cook.st.act == "wait" ? cook.st.doing : rub != null ? RubHint() : cook.st.how, st, new Color(1f, 0.92f, 0.6f));
            Panel(new Rect(bx - 3, by + 44 * s - 3, bw + 6, 18 * s + 6), Color.black); Panel(new Rect(bx, by + 44 * s, bw, 18 * s), new Color(0.16f, 0.1f, 0.05f)); Panel(new Rect(bx, by + 44 * s, bw * p, 18 * s), new Color(1f, 0.55f, 0.15f));
            Shadow(new Rect(Screen.width * 0.1f, by + 68 * s, Screen.width * 0.8f, 34 * s), cook.st.act == "wait" ? "Even wachten!" : nearC ? (cook.t > 0 ? "Goed zo, ga door!" : "") : "Kom terug naar " + S.name + "!", small2(small), Color.white);
        }
        // wegwijzers naar de ingrediënten van dit level en naar de kookplek
        var mk = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        if (R != null)
        {
            foreach (var it in items) if (it.d.r == recipe && !it.got && it.avail) Marker(new Vector3(it.d.x, it.d.y + 1 + it.d.sc * 0.9f, it.d.z), IngName(it.d.n), mk, new Color(1f, 0.9f, 0.4f), s);
            var cur = Cur(R); bool any = false; foreach (var n in inv) if (Has(cur.need, n)) any = true;
            if (cook == null && any) { var S = Stn(cur.at); Marker(new Vector3(S.x, S.y + 2.5f, S.z), "Hier koken", mk, new Color(0.6f, 1f, 0.6f), s); }
        }
        FightGUI(s, st);
        if (Cursor.lockState != CursorLockMode.Locked && !testOn) Shadow(new Rect(Screen.width * 0.1f, Screen.height * 0.45f, Screen.width * 0.8f, 80 * s), "Klik om te spelen. WASD = lopen, muis = kijken, spatie = springen, shift = bukken.", st, Color.white);
    }
    Rect menuR; readonly List<Rect> placed = new List<Rect>(); readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
    void Icon(string k, float x, float y, float sz) { Texture2D t; if (!icons.TryGetValue(k, out t) && !icons.TryGetValue("brood", out t)) return; GUI.DrawTexture(new Rect(x, y, sz, sz), t); }
    static GUIStyle small2(GUIStyle b) { return new GUIStyle(b) { alignment = TextAnchor.UpperCenter }; }
    void Marker(Vector3 world, string label, GUIStyle st, Color c, float s)
    {
        var sp = cam.WorldToScreenPoint(world); float W = Screen.width, H = Screen.height, m = 50 * s; bool behind = sp.z < 0; float sx = sp.x, sy = H - sp.y;
        if (behind) { sx = W - sx; sy = H - sy; }
        bool off = behind || sx < m || sx > W - m || sy < m + 40 * s || sy > H - m;
        if (off) { float cx = W / 2, cy = H / 2, dx = sx - cx, dy = sy - cy; if (behind && Mathf.Abs(dy) < 1) dy = 1; float k = Mathf.Min((W / 2 - m) / Mathf.Max(1e-3f, Mathf.Abs(dx)), (H / 2 - m - 20 * s) / Mathf.Max(1e-3f, Mathf.Abs(dy))); sx = cx + dx * Mathf.Min(1, k); sy = cy + dy * Mathf.Min(1, k); }
        float dist = new Vector2(P.x - world.x, P.z - world.z).magnitude; if (dist < 3f) return;
        var mr = new Rect(sx - 110 * s, sy - 22 * s, 220 * s, 44 * s);
        if (mr.Overlaps(menuR)) mr.x = menuR.xMax + 8 * s; if (mr.x > Screen.width - 360 * s && mr.y < 100 * s) mr.y = 100 * s;   // niet over het menu of de hartjes
        for (int n = 0; n < 8; n++) { bool hit = false; foreach (var q in placed) if (q.Overlaps(mr)) hit = true; if (!hit) break; mr.y += 46 * s; }   // wegwijzers nooit over elkaar
        placed.Add(mr);
        Shadow(mr, (off ? "> " : "") + label + "\n" + Mathf.RoundToInt(dist / 3f) + " m", st, c);
    }
    void Shadow(Rect r, string t, GUIStyle st, Color c)
    {
        st.normal.textColor = new Color(0, 0, 0, 0.8f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, st);
        st.normal.textColor = c; GUI.Label(r, t, st);
    }
}
