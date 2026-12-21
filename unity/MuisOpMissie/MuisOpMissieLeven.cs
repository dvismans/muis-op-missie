// Muis op Missie in Unity: beweging en leven. Stofwolkjes, stoom, trillen van de camera, Pino die inveert,
// en keukenspullen die meebewegen als je kookt (de hendel van de broodrooster, de pan, de beslagkom).
// Hoort bij MuisOpMissieSpel.cs (zelfde klasse).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public partial class MuisOpMissieSpel
{
    [Serializable] class TagRec { public string k; public int[] ms; public float[] p; }
    class Puff { public Transform t; public Material m; public Vector3 v; public float life, max, size, a; }
    readonly List<Puff> puffs = new List<Puff>(); readonly Dictionary<string, Transform> tagT = new Dictionary<string, Transform>(); readonly Dictionary<string, Vector3> tagP = new Dictionary<string, Vector3>();
    float shake = 0f, squashT = 0f, steamT = 0f, leverY = 0f, bump = 0f, komA = 0f; Cook prevCook; Mesh puffMesh;
    static readonly Color cDust = new Color(0.78f, 0.72f, 0.63f), cGold = new Color(1f, 0.88f, 0.38f), cWhite = new Color(1f, 1f, 1f);

    void LoadLife()
    {
        var sp = GameObject.CreatePrimitive(PrimitiveType.Sphere); puffMesh = sp.GetComponent<MeshFilter>().sharedMesh; Destroy(sp);
        if (meta.tags == null) return;
        foreach (var tg in meta.tags)
        {
            if (tg.ms == null || tg.p == null || tg.p.Length < 3) continue; var p = new Vector3(tg.p[0], tg.p[1], tg.p[2]);
            var g = new GameObject("Los " + tg.k); g.transform.SetParent(transform, false); g.transform.position = p;
            foreach (int mi in tg.ms) { var o = AddMeshObject(g.transform, mi, tg.k); o.transform.localPosition = -p; }
            tagT[tg.k] = g.transform; tagP[tg.k] = p;
        }
    }

    // een paar wolkjes die uit elkaar vliegen en vervagen
    void PuffAt(Vector3 pos, int n, Color col, float speed, float size = 0.32f, float up = 0.5f, float alpha = 0.7f)
    {
        if (puffMesh == null) return;
        for (int i = 0; i < n && puffs.Count < 70; i++)
        {
            var go = new GameObject("wolkje"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = puffMesh; var mr = go.AddComponent<MeshRenderer>();
            var m = MakeMat(new MatRec { t = "B", c = new float[] { col.r, col.g, col.b }, o = alpha, tr = true, side = 0, map = -1, e = new float[] { 0, 0, 0 }, dw = false }); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            var d = UnityEngine.Random.insideUnitSphere; d.y = Mathf.Abs(d.y) * 0.6f + up * 0.4f;
            var pf = new Puff { t = go.transform, m = m, v = d * speed, max = 0.45f + UnityEngine.Random.value * 0.4f, size = size * (0.7f + UnityEngine.Random.value * 0.6f), a = alpha };
            go.transform.position = pos + d * 0.15f; go.transform.localScale = Vector3.one * pf.size * 0.5f; puffs.Add(pf);
        }
    }
    void Shake(float s) { if (s > shake) shake = s; }
    Vector3 ShakeOff() { return shake > 0 ? UnityEngine.Random.insideUnitSphere * (shake * 0.35f) : Vector3.zero; }
    void Land(float vy) { PuffAt(P + Vector3.up * 0.05f, vy < -18f ? 8 : 4, cDust, 1.6f, 0.26f, 0.2f, 0.55f); squashT = 0.2f; if (vy < -22f) Shake(0.08f); }
    void ApplySquash() { if (squashT <= 0 || mouse == null) return; float k = squashT / 0.2f; var s = mouse.localScale; mouse.localScale = new Vector3(s.x * (1 + 0.18f * k), s.y * (1 - 0.28f * k), s.z * (1 + 0.18f * k)); }
    // een sprong op een kookplek: alles daar veert even in
    void CookBump(StationRec S) { bump = 1f; PuffAt(new Vector3(S.x, S.y + 0.5f, S.z), 6, cGold, 2.2f, 0.22f, 0.8f); Shake(0.05f); }

    void UpdateLife(float dt)
    {
        shake = Mathf.Max(0, shake - dt * 1.2f); squashT = Mathf.Max(0, squashT - dt); bump = Mathf.Max(0, bump - dt * 5f);
        for (int i = puffs.Count - 1; i >= 0; i--)
        {
            var p = puffs[i]; p.life += dt; float k = p.life / p.max;
            if (k >= 1) { Destroy(p.m); Destroy(p.t.gameObject); puffs.RemoveAt(i); continue; }
            p.v *= Mathf.Max(0, 1 - 2.5f * dt); p.v.y += 0.5f * dt; p.t.position += p.v * dt; p.t.localScale = Vector3.one * p.size * (0.5f + 1.3f * k);
            float a = p.a * (1 - k) * (1 - k); if (p.m.HasProperty("_BaseColor")) { var c = p.m.GetColor("_BaseColor"); c.a = a; p.m.SetColor("_BaseColor", c); }
            if (p.m.HasProperty("_Color")) { var c = p.m.GetColor("_Color"); c.a = a; p.m.SetColor("_Color", c); }
        }
        // stoom boven de plek waar gekookt wordt; de kookpan van chef Bert pruttelt altijd als je in de keuken bent
        steamT -= dt;
        if (steamT <= 0)
        {
            steamT = 0.14f;
            if (cook != null && (cook.st.at == "pan" || cook.st.at == "pot" || cook.st.at == "oven")) { var S = Stn(cook.st.at); PuffAt(new Vector3(S.x + (S.floor ? -0.6f : 0), S.y + (S.floor ? 4.6f : 0.7f), S.z) + UnityEngine.Random.insideUnitSphere * 0.4f, 1, cWhite, 0.5f, 0.34f, 3.2f, 0.4f); }
            else if (InHub() && UnityEngine.Random.value < 0.45f) { var S = Stn("pot"); PuffAt(new Vector3(S.x, S.y + 0.6f, S.z) + UnityEngine.Random.insideUnitSphere * 0.3f, 1, cWhite, 0.4f, 0.3f, 3f, 0.3f); }
        }
        // klaar met een stap: een wolk, en de hendel springt terug
        if (prevCook != null && cook == null) { var S = Stn(prevCook.st.at); PuffAt(new Vector3(S.x, S.y + 0.8f, S.z), 12, prevCook.st.at == "toaster" ? cWhite : cGold, 2.6f, 0.3f, 1.2f); Shake(0.06f); bump = 1f; }
        prevCook = cook;
        // broodrooster: hendel zakt bij elke sprong, het hele ding veert in
        bool atT = cook != null && cook.st.at == "toaster"; float wantY = atT ? -0.82f * Mathf.Clamp01(cook.t / cook.T) : 0f; leverY = Mathf.Lerp(leverY, wantY, Mathf.Min(1, dt * (atT ? 14f : 20f)));
        float sq = atT || (prevCook == null && bump > 0 && leverY < -0.01f) ? bump : 0f; var sc = new Vector3(1 + 0.07f * sq, 1 - 0.14f * sq, 1 + 0.07f * sq);
        Transform tt; if (tagT.TryGetValue("toaster", out tt)) tt.localScale = sc;
        if (tagT.TryGetValue("lever", out tt)) { tt.localScale = sc; tt.position = tagP["lever"] + new Vector3(0, leverY * sc.y, 0); }
        // koekenpan: schudt terwijl je bakt en wipt op bij een sprong
        if (tagT.TryGetValue("pan", out tt))
        {
            bool on = cook != null && cook.st.at == "pan"; float w = on ? 1f : 0f;
            tt.rotation = Quaternion.Euler(Mathf.Sin(gameT * 11f) * 2.2f * w, 0, Mathf.Cos(gameT * 9f) * 2.2f * w); tt.position = tagP["pan"] + new Vector3(0, on ? bump * 0.25f : 0f, 0);
        }
        // beslagkom: draait mee terwijl je mengt
        if (tagT.TryGetValue("kom", out tt))
        {
            bool on = cook != null && cook.st.at == "kom"; if (on) komA += new Vector2(V.x, V.z).magnitude * dt * 40f;
            tt.rotation = Quaternion.Euler(on ? Mathf.Sin(gameT * 8f) * 3f : 0, komA, 0);
        }
    }
}
