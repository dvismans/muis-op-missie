// Muis op Missie in Unity, stap 3: hartjes, eetvijanden en de gevechten met chef Bert in golven.
// Hoort bij MuisOpMissieSpel.cs (zelfde klasse, tweede bestand).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public partial class MuisOpMissieSpel
{
    [Serializable] class ArenaRec { public string id; public float cx; public float cz; public float hw; public float hd; public float[] chef; public float[] f; public float[] l; public float ang; public int zbase; public int waves; public int req; public string reward; public int seed; public bool perLevel; public int[] bars; public float[] cols; }
    [Serializable] class FoeRec { public string type; public float x; public float z; public float y; public float r; public float h; }
    [Serializable] class IconRec { public string k; public int t; }
    [Serializable] class HeartRec { public float x; public float y; public float z; }

    class QE { public float t; public string k; public float r; }
    class Arena { public ArenaRec d; public string state = "idle"; public int wave, bas, waves, seed, lvDone = -1, ci; public float thr, wt, brk, barY = -3.3f; public List<QE> q; public Transform bars; }
    class Drop { public float x, z, y0, t, y, vy, bx, bz, f; public GameObject ring; public Transform m; public bool land, gone; }
    class Atk
    {
        public string k; public float t, T, y0, life, x, z, y, vy, u0, L, v, sp, ph, bh, size, R; public Vector3 from, to, bang; public bool dmg = true, landed, kind, spl, bangOn, hasBang;
        public Transform m, inner; public GameObject ring, warn; public List<GameObject> warns; public List<Transform> ms; public float[] lanes; public List<Drop> drops; public int col = -1;
    }
    class Foe
    {
        public FoeRec d; public Vector3 p, v; public float hx, hz, hy, r, h, dead, t, dir, dt2, ceil; public bool alive = true, onG, shake; public int drop;
        public Transform m, b, str; public Dictionary<string, Transform> j = new Dictionary<string, Transform>(); public Vector3 bRest; public string zone = "";
    }
    class Heart { public HeartRec d; public Transform g; public float t; }

    readonly List<Arena> arenas = new List<Arena>(); readonly List<Atk> atk = new List<Atk>(); readonly List<Foe> foes = new List<Foe>(); readonly List<Heart> hearts = new List<Heart>();
    Arena arena; int atkIx; const int ATKN = 24; Mesh ringM, quadM; Texture2D splat; float splatA = 0f; bool god = false, noFight = false, holdOn = false;
    Transform hold; string holdK = "";

    // ---------- laden ----------
    void LoadFight()
    {
        var g = meta.game; var cl = new List<Box>(cols);
        if (g.arenas != null) foreach (var d in g.arenas)
            {
                var A = new Arena { d = d, bas = d.zbase, waves = d.waves, seed = d.seed }; var go = new GameObject("Hek " + d.id); go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(0, -3.3f, 0); A.bars = go.transform;
                if (d.bars != null) foreach (int mi in d.bars) AddMeshObject(go.transform, mi, "hek");
                A.ci = cl.Count; if (d.cols != null) for (int i = 0; i + 5 < d.cols.Length; i += 6) cl.Add(new Box { x0 = d.cols[i], x1 = d.cols[i + 1], y0 = d.cols[i + 2], y1 = d.cols[i + 3], z0 = d.cols[i + 4], z1 = d.cols[i + 5], nocam = true, off = true });
                arenas.Add(A);
            }
        atkIx = cl.Count; for (int i = 0; i < ATKN; i++) cl.Add(new Box { off = true, nocam = true }); cols = cl.ToArray();
        foreach (var it in items) it.avail = string.IsNullOrEmpty(it.d.arena);
        // eetvijanden
        if (g.foes != null) foreach (var d in g.foes)
            {
                var e = new Foe { d = d, p = new Vector3(d.x, d.y, d.z), hx = d.x, hz = d.z, hy = d.y, r = d.r, h = d.h, t = UnityEngine.Random.value * 5f, dir = UnityEngine.Random.value * 6.283f };
                e.m = BuildPrefab("foe_" + d.type, e.j); if (e.m == null) continue; e.m.SetParent(transform, false); e.m.position = e.p;
                foreach (var t in e.m.GetComponentsInChildren<Transform>(true)) rest[t] = t.localRotation;
                Transform bt; if (e.j.TryGetValue("b", out bt)) { e.b = bt; e.bRest = bt.localPosition; }
                var z = ZoneOf(d.x, d.z); e.zone = z != null ? z.k : ""; e.ceil = z != null ? z.h : 30f;
                if (d.type == "gehakt")
                {   // de gehaktbal hangt aan een sliert spaghetti aan het plafond
                    var sg = GameObject.CreatePrimitive(PrimitiveType.Cylinder); var sc = sg.GetComponent<Collider>(); if (sc != null) Destroy(sc); sg.transform.SetParent(transform, false);
                    sg.GetComponent<Renderer>().sharedMaterial = MakeMat(new MatRec { t = "P", c = new float[] { 0.94f, 0.82f, 0.44f }, o = 1f, tr = false, side = 0, map = -1, e = new float[] { 0, 0, 0 }, sh = 60f, dw = true }); e.str = sg.transform;
                }
                foes.Add(e);
            }
        // hartjes
        if (g.hearts != null) foreach (var d in g.hearts)
            {
                var t = BuildPrefab("heart", null); if (t == null) break; t.SetParent(transform, false); t.position = new Vector3(d.x, d.y + 1f, d.z); hearts.Add(new Heart { d = d, g = t });
            }
        if (g.icons != null) foreach (var ic in g.icons) { var tx = TexOf(ic.t); tx.filterMode = FilterMode.Point; icons[ic.k] = tx; }
        // platte vormen voor de waarschuwingen: een ring en een strook
        const int n = 48; var rv = new Vector3[n * 2]; var rt = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n; rv[i * 2] = new Vector3(Mathf.Cos(a) * 0.8f, 0, Mathf.Sin(a) * 0.8f); rv[i * 2 + 1] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); int j = (i + 1) % n;
            rt[i * 6] = i * 2; rt[i * 6 + 1] = i * 2 + 1; rt[i * 6 + 2] = j * 2; rt[i * 6 + 3] = i * 2 + 1; rt[i * 6 + 4] = j * 2 + 1; rt[i * 6 + 5] = j * 2;
        }
        ringM = new Mesh(); ringM.vertices = rv; ringM.triangles = rt; ringM.RecalculateNormals(); ringM.RecalculateBounds();
        quadM = new Mesh(); quadM.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) }; quadM.triangles = new[] { 0, 1, 2, 0, 2, 3 }; quadM.RecalculateNormals(); quadM.RecalculateBounds();
        // de klodder ei op het scherm
        const int S = 256; splat = new Texture2D(S, S, TextureFormat.RGBA32, false); var px = new Color[S * S];
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1, a = Mathf.Atan2(v, u), rr = Mathf.Sqrt(u * u + v * v);
                float edge = 0.66f + 0.1f * Mathf.Sin(3 * a + 1) + 0.07f * Mathf.Sin(7 * a) + 0.04f * Mathf.Sin(13 * a + 2); if (v < 0 && Mathf.Abs(Mathf.Sin(a * 5f)) > 0.93f) edge += 0.18f; // druppels naar beneden
                float al = Mathf.Clamp01((edge - rr) / 0.06f) * 0.9f; var c = new Color(0.98f, 0.97f, 0.92f, al);
                float yd = Mathf.Sqrt((u - 0.08f) * (u - 0.08f) + (v - 0.05f) * (v - 0.05f)); if (yd < 0.3f) { float k = Mathf.Clamp01((0.3f - yd) / 0.04f); c = Color.Lerp(c, new Color(1f, 0.72f - yd * 0.5f, 0.1f, 0.97f), k); }
                float hd = Mathf.Sqrt((u - 0.0f) * (u - 0.0f) + (v - 0.14f) * (v - 0.14f)); if (hd < 0.07f) c = Color.Lerp(c, new Color(1f, 0.97f, 0.8f, 1f), 0.8f);
                px[y * S + x] = c;
            }
        splat.SetPixels(px); splat.Apply();
    }

    // ---------- hulpjes ----------
    ZoneRec ZoneOf(float x, float z) { foreach (var q in meta.zones) if (x >= q.r[0] && x <= q.r[1] && z >= q.r[2] && z <= q.r[3]) return q; return null; }
    float GroundAt(float x, float z, float y) { float g = 0; for (int i = 0; i < cols.Length; i++) if (!cols[i].off && x >= cols[i].x0 && x <= cols[i].x1 && z >= cols[i].z0 && z <= cols[i].z1 && cols[i].y1 <= y + 0.01f && cols[i].y1 > g) g = cols[i].y1; return g; }
    Vector3 AW(Arena A, float u, float v, float y = 0f) { var d = A.d; return new Vector3(d.cx + d.l[0] * u + d.f[0] * v, y, d.cz + d.l[1] * u + d.f[1] * v); }
    Vector2 AUV(Arena A, float x, float z) { var d = A.d; float dx = x - d.cx, dz = z - d.cz; return new Vector2(dx * d.l[0] + dz * d.l[1], dx * d.f[0] + dz * d.f[1]); }
    bool InArena(Arena A, float x, float z, float m) { var p = AUV(A, x, z); return Mathf.Abs(p.x) < A.d.hw - m && Mathf.Abs(p.y) < A.d.hd - m; }
    Quaternion ARot(Arena A) { return Quaternion.Euler(0, -A.d.ang * Mathf.Rad2Deg, 0); }
    int AllocCol(Box b) { for (int i = atkIx; i < atkIx + ATKN; i++) if (cols[i].off) { b.off = false; b.nocam = true; cols[i] = b; return i; } return -1; }
    void FreeCol(ref int i) { if (i >= 0) cols[i].off = true; i = -1; }
    void KillGo(GameObject g) { if (g == null) return; var r = g.GetComponent<Renderer>(); if (r != null && r.sharedMaterial != null) Destroy(r.sharedMaterial); Destroy(g); }
    void KillT(Transform t) { if (t != null) Destroy(t.gameObject); }
    GameObject Flat(Mesh me, float r, float g, float b, float a)
    {
        var go = new GameObject("waarschuwing"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = me; var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = MakeMat(new MatRec { t = "B", c = new float[] { r, g, b }, o = a, tr = true, side = 2, map = -1, e = new float[] { 0, 0, 0 }, dw = false }); mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; return go;
    }
    GameObject Ring(float r, float x, float y, float z) { var g = Flat(ringM, 1f, 0.19f, 0.125f, 0.8f); g.transform.localScale = new Vector3(r, 1, r); g.transform.position = new Vector3(x, y + 0.06f, z); return g; }
    GameObject Strip(Arena A, float u, float v, float len, bool alongU, float w)
    {
        var g = Flat(quadM, 1f, 0.165f, 0.1f, 0.6f); g.transform.localScale = alongU ? new Vector3(len, 1, w) : new Vector3(w, 1, len); g.transform.rotation = ARot(A); g.transform.position = AW(A, u, v, 0.05f); return g;
    }
    void SetA(GameObject g, float a)
    {
        if (g == null) return; var m = g.GetComponent<Renderer>().sharedMaterial; if (m == null) return;
        if (m.HasProperty("_BaseColor")) { var c = m.GetColor("_BaseColor"); c.a = a; m.SetColor("_BaseColor", c); }
        if (m.HasProperty("_Color")) { var c = m.GetColor("_Color"); c.a = a; m.SetColor("_Color", c); }
    }
    // een leeg houdertje met daarin een kant-en-klaar model
    Transform Holder(string prefab, float scale, float y = 0f)
    {
        var h = new GameObject(prefab).transform; h.SetParent(transform, false); var t = BuildPrefab(prefab, null);
        if (t != null) { t.SetParent(h, false); t.localScale = t.localScale * scale; t.localPosition = t.localPosition + new Vector3(0, y, 0); }
        return h;
    }
    Vector3 ChefHand() { Transform h; if (hold != null && hold.gameObject.activeInHierarchy) return hold.position; if (cj.TryGetValue("handR", out h)) return h.position; return C + Vector3.up * 8f; }

    // botsen en vallen voor Pino en de eetvijanden (zelfde regels als in de browserversie)
    void MoveEnt(ref Vector3 p, ref Vector3 v, ref bool og, float r, float h, float dt, bool step)
    {
        float py = p.y;
        p.x += v.x * dt;
        for (int i = 0; i < cols.Length; i++) if (Overl(p, ref cols[i], r, h))
            {
                float top = cols[i].y1;
                if (step && og && top - p.y <= 0.6f && top - p.y > 0 && FreeAt(new Vector3(p.x, top, p.z), r, h)) { p.y = top; continue; }
                if (v.x > 0) p.x = cols[i].x0 - r - 1e-4f; else if (v.x < 0) p.x = cols[i].x1 + r + 1e-4f;
            }
        p.z += v.z * dt;
        for (int i = 0; i < cols.Length; i++) if (Overl(p, ref cols[i], r, h))
            {
                float top = cols[i].y1;
                if (step && og && top - p.y <= 0.6f && top - p.y > 0 && FreeAt(new Vector3(p.x, top, p.z), r, h)) { p.y = top; continue; }
                if (v.z > 0) p.z = cols[i].z0 - r - 1e-4f; else if (v.z < 0) p.z = cols[i].z1 + r + 1e-4f;
            }
        v.y -= 32f * dt; if (v.y < -30f) v.y = -30f;
        p.y += v.y * dt; og = false;
        for (int i = 0; i < cols.Length; i++) if (Overl(p, ref cols[i], r, h))
            {
                if (v.y <= 0 && py >= cols[i].y1 - 0.05f - Mathf.Max(0, -v.y * dt)) { p.y = cols[i].y1; v.y = 0; og = true; }
                else if (v.y > 0 && py + h <= cols[i].y0 + 0.05f + v.y * dt) { p.y = cols[i].y0 - h; v.y = 0; }
            }
        if (p.y <= 0) { p.y = 0; if (v.y < 0) v.y = 0; og = true; }
        for (int i = 0; i < cols.Length; i++) if (Overl(p, ref cols[i], r, h))
            {
                float px = Mathf.Min(p.x + r - cols[i].x0, cols[i].x1 - (p.x - r)), pz = Mathf.Min(p.z + r - cols[i].z0, cols[i].z1 - (p.z - r)), pu = cols[i].y1 - p.y;
                if (pu < px && pu < pz && pu < 1.2f) { p.y = cols[i].y1; v.y = Mathf.Max(0, v.y); og = true; }
                else if (px < pz) p.x += (p.x < (cols[i].x0 + cols[i].x1) / 2 ? -px : px) * 1.001f; else p.z += (p.z < (cols[i].z0 + cols[i].z1) / 2 ? -pz : pz) * 1.001f;
            }
    }

    // ---------- golven ----------
    List<QE> GenWave(Arena A, int w)
    {
        int d = A.bas + w; var R = new System.Random(A.seed * 100 + w + 1); Func<float> rnd = () => (float)R.NextDouble();
        var pool = new List<string> { "gooi", "pan" }; if (d >= 1) pool.Add("rol"); if (d >= 2) pool.Add("olijf"); if (d >= 3) pool.Add("bal"); if (d >= 4) pool.Add("mes"); if (d >= 5) pool.Add("pizza");
        int n = 6 + (int)(d * 1.5f); var list = new List<QE>(); float t = 1.2f; bool rained = false;
        for (int i = 0; i < n; i++)
        {
            string k = pool[Mathf.Min(pool.Count - 1, (int)(rnd() * pool.Count))]; if (k == "olijf") { if (rained) k = "gooi"; rained = true; }
            if (i == 0 && w == 0) k = "gooi";
            list.Add(new QE { t = t, k = k, r = rnd() });
            if (i > 0 && rnd() < Mathf.Min(0.55f, 0.2f + d * 0.07f)) { string k2 = pool[Mathf.Min(pool.Count - 1, (int)(rnd() * pool.Count))]; if (k2 == "olijf") k2 = "gooi"; list.Add(new QE { t = t + 0.2f, k = k2, r = rnd() }); }
            t += Mathf.Max(0.45f, 1.5f - d * 0.12f) + rnd() * 0.5f;
        }
        if (d >= 3 && rnd() < 0.35f && list.Count > 1) list.Add(new QE { t = list[1].t + 0.3f, k = "ei", r = rnd() });
        list.Sort((a, b) => a.t.CompareTo(b.t)); return list;
    }
    void ArenaStart(Arena A)
    {
        int NLV = meta.game.recipes.Length;
        if (A.d.perLevel) { A.bas = 1 + Mathf.Min(8, (int)(recipe * 0.6f)); A.waves = Mathf.Min(5, 3 + (recipe >> 2)); A.seed = 5 + recipe * 7; }
        A.state = "run"; A.wave = 0; arena = A; yaw = Mathf.Atan2(A.d.chef[0] - P.x, A.d.chef[1] - P.z); pitch = 0.32f;
        for (int i = 0; i < A.d.cols.Length / 6; i++) cols[A.ci + i].off = false;
        if (!A.d.perLevel) C = new Vector3(A.d.chef[0], 0, A.d.chef[1]);
        held = false; cGot = false; if (ring != null) ring.SetActive(false);
        string[] l0 = { "Wat doe jij in MIJN keuken, muis?! Eruit!", "Daar is die muis weer! Pak aan!", "Blijf van mijn keuken af!", "Nu gooi ik nog harder!", "Laatste keer, muis! Nu krijg je alles!" };
        string line = A.d.id == "A0" ? l0[recipe >= NLV - 2 ? 4 : recipe % 4] : A.d.id == "A1" ? "HÉ! Een muis op MIJN aanrecht?! Die gehaktballen krijg je nooit!" : "Jij weer?! Van mijn olijven blijf je af, muis!";
        Say("Chef Bert: " + line, 3f);
        StartWave(A, true); A.wt = -2.5f;
    }
    void StartWave(Arena A, bool quiet) { A.q = GenWave(A, A.wave); A.wt = 0; A.brk = 0; if (!quiet) Say("Golf " + (A.wave + 1) + " van " + A.waves, 1.8f); }
    void ArenaDone(Arena A)
    {
        A.state = "done"; arena = null; ClearAtk(); for (int i = 0; i < A.d.cols.Length / 6; i++) cols[A.ci + i].off = true;
        if (A.d.perLevel) { A.state = "idle"; A.lvDone = recipe; cSt = "idle"; cWalk = false; cT = 2f; cCyc = 30f; Say("Chef Bert is moe en gaat even zitten.\nJe kan weer verder!", 3f); return; }
        string nm = ""; foreach (var it in items) if (it.d.arena == A.d.id) { it.avail = true; nm = IngName(it.d.n).ToLower(); }
        cSt = "away"; cT = 6f; Say("Je hebt chef Bert verslagen!\nPak de " + nm + "!", 3.5f);
    }
    void KillAtk(Atk a)
    {
        KillT(a.m); KillGo(a.ring); KillGo(a.warn); if (a.ms != null) foreach (var m in a.ms) KillT(m); if (a.warns != null) foreach (var w in a.warns) KillGo(w);
        if (a.drops != null) foreach (var d in a.drops) { KillT(d.m); KillGo(d.ring); }
        FreeCol(ref a.col);
    }
    void ClearAtk() { foreach (var a in atk) KillAtk(a); atk.Clear(); splatA = 0f; }
    int Live() { int n = 0; foreach (var a in atk) if (a.dmg) n++; return n; }
    // als je in een gevecht geen levens meer hebt: alleen deze golf begint opnieuw
    void ArenaDie() { var A = arena; var p = AW(A, 0, A.d.hd - 3f); P = new Vector3(p.x, 0, p.z); V = Vector3.zero; ClearAtk(); StartWave(A, true); A.wt = -1f; Say("Au! Deze golf begint opnieuw.", 2.5f); }

    void SpawnAtk(Arena A, string k, float r, int d)
    {
        var pl = AUV(A, P.x, P.z); A.thr = 1f; var R = new System.Random((int)(r * 1e6f)); Func<float> rnd = () => (float)R.NextDouble();
        float hw = A.d.hw, hd = A.d.hd; Func<float, float> cu = u => Mathf.Clamp(u, -hw + 0.8f, hw - 0.8f), cv = v => Mathf.Clamp(v, -hd + 0.8f, hd - 0.8f);
        var a = new Atk { k = k };
        if (k == "gooi")
        {
            a.T = Mathf.Max(1.25f, 1.75f - d * 0.035f); var lead = AUV(A, P.x + V.x * a.T * 0.3f, P.z + V.z * a.T * 0.3f); a.to = AW(A, cu(lead.x + (rnd() - 0.5f) * 3.4f), cv(lead.y + (rnd() - 0.5f) * 3.4f));
            a.from = ChefHand(); a.y0 = GroundAt(a.to.x, a.to.z, 20f); a.kind = rnd() < 0.5f;
            a.m = Holder(a.kind ? "atk_can" + Mathf.Min(2, (int)(rnd() * 3)) : "atk_bun", 1.8f); a.m.position = a.from; a.ring = Ring(1.6f, a.to.x, a.y0, a.to.z);
        }
        else if (k == "rol")
        {
            a.L = Mathf.Min(hw * 1.3f, 8f + d); a.u0 = Mathf.Clamp(pl.x + (rnd() - 0.5f) * 4f, -hw + a.L / 2, hw - a.L / 2);
            a.m = new GameObject("deegroller").transform; a.m.SetParent(transform, false); a.m.rotation = ARot(A); a.inner = new GameObject("rol").transform; a.inner.SetParent(a.m, false); a.inner.localRotation = Quaternion.Euler(0, 0, 90f); a.inner.localScale = new Vector3(1.8f, a.L / 10f, 1.8f);
            var pin = BuildPrefab("atk_pin", null); if (pin != null) pin.SetParent(a.inner, false); a.m.gameObject.SetActive(false);
            a.warn = Strip(A, a.u0, -hd + 0.7f, a.L, true, 0.8f); a.bang = AW(A, a.u0, -hd + 0.8f, 2.5f); a.hasBang = true; a.t = -0.95f; a.v = -hd; a.sp = 8f + d * 0.5f;
        }
        else if (k == "pan" || k == "pizza")
        {
            bool pz = k == "pizza"; a.R = pz ? 4.2f : 2.3f; a.ring = Ring(pz ? 4.3f : 2.5f, P.x, 0, P.z); a.m = pz ? Holder("atk_pizza", 1f, 0.23f) : Holder("atk_pan", 1.8f, 0.22f); a.m.gameObject.SetActive(false);
            a.t = pz ? -1.35f : -1f; a.x = P.x; a.z = P.z; a.y = pz ? 17f : 15f; a.vy = 0;
        }
        else if (k == "olijf")
        {
            int n = 10 + d * 3; a.drops = new List<Drop>();
            for (int i = 0; i < n; i++)
            {
                var p = AW(A, cu(pl.x + (rnd() - 0.5f) * 11f), cv(pl.y + (rnd() - 0.5f) * 9f)); var dr = new Drop { x = p.x, z = p.z, y0 = GroundAt(p.x, p.z, 20f), t = -0.65f - i * (2.6f / n), y = 11f };
                dr.ring = Ring(1f, p.x, dr.y0, p.z); dr.ring.SetActive(false); dr.m = Holder("atk_olive", 1.8f); dr.m.gameObject.SetActive(false); a.drops.Add(dr);
            }
        }
        else if (k == "bal")
        {
            float[] sz = { 0.8f, 1.1f, 1.45f }; a.size = sz[Mathf.Min(2, (int)(rnd() * (1 + d * 0.4f))) % 3]; a.u0 = cu(pl.x + (rnd() - 0.5f) * 3f);
            a.m = Holder("atk_ball", a.size); a.m.gameObject.SetActive(false); a.bang = AW(A, a.u0, -hd + 0.8f, 2.5f); a.hasBang = true;
            a.t = -0.75f; a.v = -hd; a.sp = 6f + d * 0.3f; a.ph = 0; a.bh = Mathf.Max(0.7f, 3.6f - a.size * 1.4f);
        }
        else if (k == "mes")
        {
            int nl = 1 + (d >= 5 ? 1 : 0) + (d >= 7 ? 1 : 0); float[] offs = { 0, -1.9f, 1.9f }; a.lanes = new float[nl]; a.ms = new List<Transform>(); a.warns = new List<GameObject>();
            for (int i = 0; i < nl; i++)
            {
                a.lanes[i] = cu(pl.x + offs[i] + (rnd() - 0.5f) * 1.2f); var m = Holder("atk_knife", 1f); m.rotation = ARot(A); m.gameObject.SetActive(false); a.ms.Add(m); a.warns.Add(Strip(A, a.lanes[i], 0, hd * 2, false, 0.7f));
            }
            a.bang = AW(A, a.lanes[0], -hd + 0.8f, 2.5f); a.hasBang = true; a.t = -0.9f; a.v = -hd - 1f; a.sp = 14f;
        }
        else if (k == "ei") { a.from = ChefHand(); a.m = Holder("atk_egg", 1.8f); a.m.position = a.from; }
        else return;
        atk.Add(a);
    }

    void UpdAtk(Arena A, float dt)
    {
        var pl = AUV(A, P.x, P.z); float fx = A.d.f[0], fz = A.d.f[1];
        for (int i = atk.Count - 1; i >= 0; i--)
        {
            var a = atk[i]; a.t += dt; bool done = false; a.bangOn = false;
            if (a.k == "gooi")
            {
                float top = a.y0 + (a.kind ? 0.81f : 0.38f);
                if (!a.landed)
                {
                    float s = Mathf.Min(1, a.t / a.T); a.m.position = new Vector3(Mathf.Lerp(a.from.x, a.to.x, s), Mathf.Lerp(a.from.y, top, s) + Mathf.Sin(s * Mathf.PI) * 7f, Mathf.Lerp(a.from.z, a.to.z, s)); a.m.Rotate(dt * 515f, 0, dt * 286f, Space.Self);
                    SetA(a.ring, 0.5f + 0.4f * Mathf.Sin(a.t * 20f)); float rs = 1.6f * (1.3f - 0.3f * s); a.ring.transform.localScale = new Vector3(rs, 1, rs);
                    if (s >= 1)
                    {
                        a.landed = true; a.dmg = false; KillGo(a.ring); a.ring = null; Shake(0.06f); PuffAt(new Vector3(a.to.x, a.y0 + 0.2f, a.to.z), 6, cDust, 2.4f);
                        if (new Vector2(P.x - a.to.x, P.z - a.to.z).magnitude < 1.5f && P.y < a.y0 + 2f) Hurt(a.to);
                        a.m.rotation = Quaternion.identity; a.m.position = new Vector3(a.to.x, top, a.to.z);
                        a.col = AllocCol(new Box { x0 = a.to.x - 0.8f, x1 = a.to.x + 0.8f, y0 = a.y0, y1 = a.y0 + (a.kind ? 1.65f : 1.1f), z0 = a.to.z - 0.8f, z1 = a.to.z + 0.8f }); a.life = 2.6f;
                    }
                }
                else { a.life -= dt; a.m.gameObject.SetActive(a.life > 0.6f || Mathf.FloorToInt(a.life * 10f) % 2 == 0); if (a.life <= 0) done = true; }
            }
            else if (a.k == "rol")
            {
                if (a.t < 0) { SetA(a.warn, 0.35f + 0.35f * Mathf.Sin(a.t * 25f)); a.bangOn = Mathf.Sin(a.t * 18f) > -0.3f; continue; }
                if (a.warn != null) { KillGo(a.warn); a.warn = null; a.m.gameObject.SetActive(true); }
                a.v += a.sp * dt; a.ph += dt * 3.4f; float y = 0.8f + Mathf.Abs(Mathf.Sin(a.ph)) * 2.6f; var p = AW(A, a.u0, a.v, y); a.m.position = p;
                a.life += a.sp * dt / 0.8f; a.inner.localRotation = Quaternion.AngleAxis(-a.life * Mathf.Rad2Deg, Vector3.right) * Quaternion.Euler(0, 0, 90f);
                if (Mathf.Abs(pl.x - a.u0) < a.L / 2 + 0.3f && Mathf.Abs(pl.y - a.v) < 1.1f && P.y < y + 0.8f && P.y + 1.4f > y - 0.8f) Hurt(new Vector3(p.x - fx, 0, p.z - fz));
                if (a.v > A.d.hd + 1.5f) done = true;
            }
            else if (a.k == "pan" || a.k == "pizza")
            {
                float rad = a.R; float r0 = a.k == "pan" ? 2.5f : 4.3f;
                if (a.t < 0)
                {
                    if (a.t < -0.45f) { a.x = Mathf.Lerp(a.x, P.x, Mathf.Min(1, dt * 5)); a.z = Mathf.Lerp(a.z, P.z, Mathf.Min(1, dt * 5)); }
                    a.y0 = GroundAt(a.x, a.z, 20f); a.ring.transform.position = new Vector3(a.x, a.y0 + 0.06f, a.z); SetA(a.ring, 0.45f + 0.4f * Mathf.Sin(a.t * 22f)); float rs = r0 * (1 + 0.15f * Mathf.Sin(a.t * 10f)); a.ring.transform.localScale = new Vector3(rs, 1, rs); continue;
                }
                if (!a.landed)
                {
                    a.m.gameObject.SetActive(true); a.vy -= 45f * dt; a.y += a.vy * dt; a.m.position = new Vector3(a.x, Mathf.Max(a.y0, a.y), a.z);
                    if (new Vector2(P.x - a.x, P.z - a.z).magnitude < rad * 0.9f && a.y < P.y + 1.3f + carryH && a.y > P.y) Hurt(new Vector3(a.x, 0, a.z));
                    if (a.y <= a.y0)
                    {
                        a.landed = true; a.dmg = false; KillGo(a.ring); a.ring = null; Shake(a.k == "pizza" ? 0.3f : 0.16f); PuffAt(new Vector3(a.x, a.y0 + 0.2f, a.z), 12, cDust, 4f, 0.4f);
                        if (new Vector2(P.x - a.x, P.z - a.z).magnitude < rad && P.y < a.y0 + 1.2f) Hurt(new Vector3(a.x, 0, a.z));
                        float h = rad * 0.75f; a.col = AllocCol(new Box { x0 = a.x - h, x1 = a.x + h, y0 = a.y0, y1 = a.y0 + 0.3f, z0 = a.z - h, z1 = a.z + h }); a.life = a.k == "pan" ? 1.7f : 1.3f;
                    }
                }
                else { a.life -= dt; a.m.gameObject.SetActive(a.life > 0.5f || Mathf.FloorToInt(a.life * 10f) % 2 == 0); if (a.life <= 0) done = true; }
            }
            else if (a.k == "olijf")
            {
                bool all = true, any = false;
                foreach (var d in a.drops)
                {
                    d.t += dt; if (d.gone) continue; all = false;
                    if (d.t < 0) { any = true; if (d.t > -0.65f) { d.ring.SetActive(true); SetA(d.ring, 0.4f + 0.4f * Mathf.Sin(d.t * 25f)); } continue; }
                    if (!d.land)
                    {
                        any = true; d.m.gameObject.SetActive(true); d.y -= 22f * dt; d.m.position = new Vector3(d.x, Mathf.Max(d.y0 + 0.72f, d.y), d.z);
                        if (d.y <= d.y0 + 0.72f)
                        {
                            d.land = true; KillGo(d.ring); d.ring = null; if (new Vector2(P.x - d.x, P.z - d.z).magnitude < 0.9f && P.y < d.y0 + 1.4f) Hurt(new Vector3(d.x, 0, d.z));
                            d.vy = 4f; d.bx = (UnityEngine.Random.value - 0.5f) * 3f; d.bz = (UnityEngine.Random.value - 0.5f) * 3f; d.f = 0.8f; d.y = d.y0 + 0.72f;
                        }
                    }
                    else
                    {
                        d.f -= dt; d.vy -= 20f * dt; d.y += d.vy * dt; if (d.y < d.y0 + 0.72f) { d.y = d.y0 + 0.72f; d.vy *= -0.4f; }
                        d.x += d.bx * dt; d.z += d.bz * dt; d.m.position = new Vector3(d.x, d.y, d.z); d.m.localScale = Vector3.one * Mathf.Max(0.01f, d.f * 1.25f); if (d.f <= 0) { KillT(d.m); d.m = null; d.gone = true; }
                    }
                }
                if (all) done = true; else a.dmg = any;
            }
            else if (a.k == "bal")
            {
                if (a.t < 0) { a.bangOn = Mathf.Sin(a.t * 18f) > -0.3f; continue; }
                a.m.gameObject.SetActive(true);
                a.v += a.sp * dt; a.ph += dt * 3.2f; float y = a.size + Mathf.Abs(Mathf.Sin(a.ph)) * a.bh; var p = AW(A, a.u0, a.v, y);
                a.m.position = p; a.m.Rotate(dt * 344f, 0, 0, Space.Self); float sq = Mathf.Abs(Mathf.Sin(a.ph)) < 0.15f ? 0.8f : 1f; a.m.localScale = new Vector3(1 / sq, sq, 1 / sq);
                if (new Vector3(P.x - p.x, P.y + 0.6f - y, P.z - p.z).magnitude < a.size + 0.4f || (carryH > 0 && new Vector3(P.x - p.x, P.y + 1.2f + carryH / 2 - y, P.z - p.z).magnitude < a.size + 0.2f + carryH / 2)) Hurt(new Vector3(p.x, 0, p.z));
                if (a.v > A.d.hd + 2f) done = true;
            }
            else if (a.k == "mes")
            {
                if (a.t < 0) { foreach (var w in a.warns) SetA(w, 0.25f + 0.3f * Mathf.Sin(a.t * 25f)); a.bangOn = Mathf.Sin(a.t * 18f) > -0.3f; continue; }
                if (a.warns.Count > 0) { foreach (var w in a.warns) KillGo(w); a.warns.Clear(); foreach (var m in a.ms) m.gameObject.SetActive(true); }
                a.v += a.sp * dt;
                for (int j = 0; j < a.lanes.Length; j++)
                {
                    var p = AW(A, a.lanes[j], a.v); a.ms[j].position = p;
                    if (Mathf.Abs(pl.x - a.lanes[j]) < 0.75f && Mathf.Abs(pl.y - a.v) < 1.3f && P.y < 0.9f) Hurt(new Vector3(p.x - fx, 0, p.z - fz));
                }
                if (a.v > A.d.hd + 2f) done = true;
            }
            else if (a.k == "ei")
            {
                float s = Mathf.Min(1, a.t / 0.7f); var c = cam.transform.position; a.m.position = new Vector3(Mathf.Lerp(a.from.x, c.x, s), Mathf.Lerp(a.from.y, c.y, s) + Mathf.Sin(s * Mathf.PI) * 2f, Mathf.Lerp(a.from.z, c.z, s));
                if (s >= 1 && !a.spl) { a.spl = true; a.dmg = false; a.m.gameObject.SetActive(false); a.life = 5f; }
                if (a.spl) { a.life -= dt; splatA = Mathf.Clamp01(a.life / 1.4f); if (a.life <= 0) { splatA = 0; done = true; } }
            }
            if (arena == null || i >= atk.Count || atk[i] != a) return; // Pino ging af: de golf is al opnieuw begonnen
            if (done) { KillAtk(a); atk.RemoveAt(i); }
        }
    }

    // ---------- elke frame: gevechten, wat de chef vasthoudt, eetvijanden, hartjes ----------
    void UpdateFight(float dt)
    {
        int NLV = meta.game.recipes.Length; cWind = arena != null ? 0f : cWind;
        foreach (var A in arenas)
        {
            A.thr = Mathf.Max(0, A.thr - dt * 1.6f);
            A.barY = Mathf.Lerp(A.barY, A.state == "run" ? 0f : -3.3f, Mathf.Min(1, dt * 4)); A.bars.localPosition = new Vector3(0, A.barY, 0);
            if (A.state == "idle" && !noFight && !held && arena == null && recipe >= A.d.req && (!A.d.perLevel || (A.lvDone != recipe && recipe < NLV && (recipe < 5 || recipe % 2 == 0))) && InArena(A, P.x, P.z, 1.5f)) ArenaStart(A);
        }
        // hij houdt vast wat hij zo gaat gooien
        float soon = 0f; QE nx = arena != null && arena.q != null && arena.q.Count > 0 ? arena.q[0] : null;
        if (nx != null && arena.thr <= 0) soon = Mathf.Clamp01(1 - (nx.t - arena.wt) / 1.1f);
        holdOn = false;
        if (nx != null && soon > 0)
        {
            if (holdK != nx.k)
            {
                KillT(hold); hold = BuildPrefab("hold_" + nx.k, null); holdK = nx.k; Transform h;
                if (hold != null && cj.TryGetValue("handR", out h)) { hold.SetParent(h, false); float r = nx.k == "gooi" ? 0.7f : nx.k == "bal" ? 0.9f : nx.k == "ei" ? 0.58f : nx.k == "olijf" ? 0.72f : 0f; hold.localPosition += new Vector3(-0.96f * r, 0, -0.27f * r); }
            }
            if (hold != null) { hold.gameObject.SetActive(true); holdOn = true; }
        }
        else if (hold != null) hold.gameObject.SetActive(false);
        fWind = soon;
        if (arena != null && arena.q != null)
        {
            var A = arena; A.wt += dt;
            while (A.q.Count > 0 && A.q[0].t <= A.wt)
            {
                if (Live() >= Mathf.Min(6, 3 + ((A.bas + A.wave) >> 1))) { A.wt = A.q[0].t; break; }
                var e = A.q[0]; A.q.RemoveAt(0); SpawnAtk(A, e.k, e.r, A.bas + A.wave);
            }
            UpdAtk(A, dt);
            if (arena == A && A.q.Count == 0 && atk.Count == 0) { A.brk += dt; if (A.brk > 1.6f) { A.wave++; if (A.wave >= A.waves) ArenaDone(A); else StartWave(A, false); } }
            if (arena == A && !InArena(A, P.x, P.z, -0.2f)) { var p = AW(A, 0, A.d.hd - 3f); P.x = p.x; P.z = p.z; }
        }
        UpdateFoes(dt);
        foreach (var h in hearts)
        {
            h.t -= dt; bool on = h.t <= 0; if (h.g.gameObject.activeSelf != on) h.g.gameObject.SetActive(on); if (!on) continue;
            h.g.Rotate(0, dt * 115f, 0, Space.World); h.g.position = new Vector3(h.d.x, h.d.y + 1f + Mathf.Sin(gameT * 3f + h.d.x) * 0.15f, h.d.z);
            if (Mathf.Abs(P.x - h.d.x) < 1.3f && Mathf.Abs(P.z - h.d.z) < 1.3f && Mathf.Abs(P.y - h.d.y) < 1.6f && hp < 5) { hp++; h.t = 45f; PuffAt(h.g.position, 10, new Color(1f, 0.25f, 0.3f), 2.6f, 0.22f); Say("Hartje! Een leven erbij.", 1.6f); }
        }
    }
    float fWind = 0f;

    // chef Bert tijdens een gevecht: hij staat op zijn plek, kijkt naar je en gooit
    void ChefFight(float dt)
    {
        var d = arena.d; float k = Mathf.Min(1, dt * 3);
        if (d.perLevel) { C.x = Mathf.Lerp(C.x, d.chef[0], k); C.z = Mathf.Lerp(C.z, d.chef[1], k); } else C = new Vector3(d.chef[0], 0, d.chef[1]);
        cYaw = YawTo(P.x - C.x, P.z - C.z); cSt = "idle"; cCyc = 30f; cWalk = false; cT = 2f; cI = Mathf.Min(4, meta.game.chef.spots.Length - 1); cMode = "angry"; cWind = fWind;
    }

    void UpdateFoes(float dt)
    {
        foreach (var e in foes)
        {
            if (!e.alive)
            {
                e.dead -= dt; if (e.m.gameObject.activeSelf) e.m.gameObject.SetActive(false); if (e.str != null && e.str.gameObject.activeSelf) e.str.gameObject.SetActive(false);
                if (e.dead <= 0 && new Vector2(P.x - e.hx, P.z - e.hz).magnitude > 16f) { e.alive = true; e.p = new Vector3(e.hx, e.hy, e.hz); e.v = Vector3.zero; e.drop = 0; e.m.localScale = Vector3.one; }
                continue;
            }
            float dx = P.x - e.p.x, dz = P.z - e.p.z, far = Mathf.Sqrt(dx * dx + dz * dz); bool vis = far < 90f; if (e.m.gameObject.activeSelf != vis) e.m.gameObject.SetActive(vis); if (e.str != null && e.str.gameObject.activeSelf != vis) e.str.gameObject.SetActive(vis); if (!vis) continue;
            e.t += dt; float sp = 0; bool same = zone != null && zone.k == e.zone && arena == null;
            if (e.d.type == "gehakt")
            {
                if (e.str != null) { float top = e.p.y + 0.82f, L = Mathf.Max(0.01f, e.ceil - 0.05f - top); e.str.position = new Vector3(e.p.x, top + L / 2, e.p.z); e.str.localScale = new Vector3(0.12f, L / 2, 0.12f); }
                if (e.drop == 0 && far < 2.4f && same) { e.drop = 1; e.dt2 = 0; }
                if (e.drop != 0) { e.dt2 += dt; if (e.dt2 < 1.8f) e.p.y = Mathf.Max(0, e.p.y - 14f * dt); else { e.p.y = Mathf.Min(e.hy, e.p.y + 3f * dt); if (e.p.y >= e.hy) e.drop = 0; } }
                e.m.position = e.p; e.m.Rotate(0, dt * 57f, 0, Space.World);
            }
            else
            {
                e.shake = false;
                if (e.d.type == "olijf") { if (same && far < 7f) { e.dir = Mathf.Atan2(dz, dx); sp = 3.2f; } else { sp = 1.6f; if (e.t > 3f) { e.t = 0; e.dir += Mathf.PI + (UnityEngine.Random.value - 0.5f); } } }
                else if (e.d.type == "peper") { float c = e.t % 2.6f; if (c < 1.3f) { sp = 0; if (same && far < 14f) e.dir = Mathf.Atan2(dz, dx); e.shake = c > 0.8f; } else if (c < 2f) sp = 9f; else sp = 0; }
                else if (e.d.type == "tomaat") { sp = e.onG ? 0 : 3.4f; if (e.onG && e.t > 0.8f) { e.v.y = 8f; e.t = 0; if (same && far < 12f) e.dir = Mathf.Atan2(dz, dx); } }
                else if (e.d.type == "knoflook") { if (same && far < 11f) { e.dir = Mathf.Atan2(dz, dx); sp = 3f; } else { sp = 1f; if (e.t > 2.5f) { e.t = 0; e.dir += 2f; } } }
                float tx = Mathf.Cos(e.dir), tz = Mathf.Sin(e.dir); e.v.x = tx * sp; e.v.z = tz * sp;
                if (new Vector2(e.p.x + e.v.x * 0.3f - e.hx, e.p.z + e.v.z * 0.3f - e.hz).magnitude > 9f) { e.dir = Mathf.Atan2(e.hz - e.p.z, e.hx - e.p.x); e.v.x = Mathf.Cos(e.dir) * sp; e.v.z = Mathf.Sin(e.dir) * sp; }
                float ox = e.p.x, oz = e.p.z; MoveEnt(ref e.p, ref e.v, ref e.onG, e.r * 0.8f, e.h, dt, false);
                if (sp > 0 && new Vector2(e.p.x - ox, e.p.z - oz).magnitude < sp * dt * 0.3f) e.dir += Mathf.PI * 0.6f;
                e.m.position = e.p; e.m.rotation = Quaternion.Euler(0, YawTo(tx, tz) + 180f, 0);
                bool mv = sp > 0; float gt = gameT;
                if (e.b != null) { e.b.localPosition = e.bRest + new Vector3(0, e.onG && mv ? Mathf.Abs(Mathf.Sin(gt * 10f)) * 0.08f : 0, 0); RotJ(e.j, "b", 0, 0, (mv ? Mathf.Sin(gt * 10f) * 0.08f : 0) + (e.shake ? Mathf.Sin(gt * 60f) * 0.12f : 0)); }
                float a = Mathf.Sin((gt + e.hx) * 12f) * 0.7f * (mv && e.onG ? 1f : 0.15f);
                RotJ(e.j, "legL", a, 0, 0); RotJ(e.j, "legR", -a, 0, 0); Swing(e.j, "armL", -a * 0.8f); Swing(e.j, "armR", a * 0.8f);
            }
            // Pino raakt de vijand: van boven erop springen = weg, anders au
            bool hx = Mathf.Abs(P.x - e.p.x) < e.r + 0.3f, hz = Mathf.Abs(P.z - e.p.z) < e.r + 0.3f, hy = P.y < e.p.y + e.h && P.y + 1.1f + carryH > e.p.y;
            if (hx && hz && hy && !held)
            {
                if (V.y < 0 && P.y > e.p.y + e.h * 0.25f) { e.alive = false; e.dead = 30f; V.y = 10f; Shake(0.1f); PuffAt(e.p + Vector3.up * 0.4f, 12, e.d.type == "olijf" ? new Color(0.23f, 0.35f, 0.1f) : e.d.type == "knoflook" ? new Color(0.96f, 0.93f, 0.88f) : e.d.type == "gehakt" ? new Color(0.54f, 0.29f, 0.16f) : new Color(0.85f, 0.15f, 0.1f), 3.5f, 0.3f); }
                else Hurt(e.p);
            }
        }
    }
    void Swing(Dictionary<string, Transform> js, string joint, float x) { Transform t; if (js.TryGetValue(joint, out t)) t.localRotation = Quaternion.AngleAxis(-x * Mathf.Rad2Deg, Vector3.right) * rest[t]; }

    // ---------- beeld: echte spiegeling op glanzende dingen (pannen, aanrecht, potten) ----------
    ReflectionProbe probe; float probeT = 0f; Vector3 probeP; bool lookOn = true;
    void SetupLook()
    {
        var pg = new GameObject("Spiegeling"); pg.transform.SetParent(transform, false); probe = pg.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting; probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
        probe.resolution = 128; probe.size = new Vector3(400f, 200f, 400f); probe.intensity = 0.9f; probe.hdr = true; probe.nearClipPlane = 0.3f; probe.farClipPlane = 90f;
        probe.clearFlags = ReflectionProbeClearFlags.SolidColor; probe.backgroundColor = new Color(0.1f, 0.07f, 0.05f); probe.shadowDistance = 0f; probe.importance = 10;
        probeP = new Vector3(9999f, 0, 0); QualitySettings.realtimeReflectionProbes = true;
        QualitySettings.shadowDistance = 90f; if (sun != null) { sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.6f; }
        for (int i = 0; i < 1 && i < pool.Length; i++) { pool[i].shadows = LightShadows.Soft; pool[i].shadowStrength = 0.6f; pool[i].shadowBias = 0.05f; }   // de twee dichtstbijzijnde lampen geven schaduw
        try { SetupLookURP(); } catch (System.Exception ex) { Debug.LogWarning("Beeld-instellingen overgeslagen: " + ex.Message); }
    }
    void UpdateLook(float dt)
    {
        if (probe == null) return; probeT -= dt;
        var want = new Vector3(P.x, Mathf.Max(3.5f, P.y + 2.5f), P.z);
        if (probeT <= 0 && (want - probeP).magnitude > 4f) { probeT = 1.2f; probeP = want; probe.transform.position = want; probe.backgroundColor = cam.backgroundColor; probe.RenderProbe(); }
    }

    // ---------- tekst bij de gevechten ----------
    void FightGUI(float s, GUIStyle st)
    {
        if (arena != null)
        {
            Shadow(new Rect(Screen.width * 0.3f, 14 * s, Screen.width * 0.4f, 36 * s), "Golf " + Mathf.Min(arena.wave + 1, arena.waves) + " / " + arena.waves, st, new Color(1f, 0.86f, 0.4f));
            var bs = new GUIStyle(st) { fontSize = Mathf.RoundToInt(54 * s), alignment = TextAnchor.MiddleCenter };
            foreach (var a in atk) if (a.hasBang && a.bangOn) { var sp = cam.WorldToScreenPoint(a.bang); if (sp.z > 0) Shadow(new Rect(sp.x - 40 * s, Screen.height - sp.y - 40 * s, 80 * s, 80 * s), "!", bs, new Color(1f, 0.87f, 0.2f)); }
        }
        if (splatA > 0 && splat != null)
        {
            float sz = Screen.height * 0.95f; var o = GUI.color; GUI.color = new Color(1, 1, 1, splatA); GUI.DrawTexture(new Rect((Screen.width - sz) / 2, (Screen.height - sz) / 2, sz, sz), splat); GUI.color = o;
        }
    }

    // ---------- testhulp ----------
    bool TestFight(string[] a)
    {
        var ic = System.Globalization.CultureInfo.InvariantCulture;
        if (a[0] == "fight") { noFight = a[1] == "0"; return true; }
        if (a[0] == "god") { god = a[1] == "1"; return true; }
        if (a[0] == "atk") { if (arena != null) { arena.q.Clear(); SpawnAtk(arena, a[1], a.Length > 2 ? float.Parse(a[2], ic) : 0.37f, a.Length > 3 ? int.Parse(a[3]) : arena.bas + arena.wave); } return true; }
        if (a[0] == "wave") { if (arena != null) { ClearAtk(); arena.wave = int.Parse(a[1]); StartWave(arena, false); } return true; }
        if (a[0] == "endwave") { if (arena != null) { ClearAtk(); arena.q.Clear(); arena.brk = 9f; } return true; }
        if (a[0] == "lastwave") { if (arena != null) { ClearAtk(); arena.q.Clear(); arena.wave = arena.waves - 1; arena.brk = 9f; } return true; }
        if (a[0] == "foe") { var e = foes[int.Parse(a[1])]; P = e.p + new Vector3(0, a.Length > 2 ? float.Parse(a[2], ic) : 0f, a.Length > 3 ? float.Parse(a[3], ic) : 0f); V = Vector3.zero; yaw = Mathf.PI; return true; }
        if (a[0] == "mooi") { lookOn = a[1] == "1"; if (lookVol != null) lookVol.enabled = lookOn; if (probe != null) probe.enabled = lookOn; for (int i = 0; i < 1 && i < pool.Length; i++) pool[i].shadows = lookOn ? LightShadows.Soft : LightShadows.None; return true; }
        if (a[0] == "cull") { foreach (var m in mats) if (m != null && m.HasProperty("_Cull")) m.SetFloat("_Cull", float.Parse(a[1], ic)); return true; }
        if (a[0] == "look") { yaw = Mathf.Atan2(float.Parse(a[1], ic) - P.x, float.Parse(a[2], ic) - P.z); if (a.Length > 3) pitch = float.Parse(a[3], ic); return true; }
        return false;
    }
    string FightLog()
    {
        int al = 0; foreach (var e in foes) if (e.alive) al++; string ks = ""; foreach (var a in atk) ks += a.k + (a.dmg ? "" : "-") + " ";
        return " arena=" + (arena != null ? arena.d.id + " golf " + (arena.wave + 1) + "/" + arena.waves + " q=" + arena.q.Count + " wt=" + arena.wt.ToString("F1") : "-") + " atk=[" + ks.Trim() + "] foes=" + al + "/" + foes.Count + " splat=" + splatA.ToString("F1");
    }
}
