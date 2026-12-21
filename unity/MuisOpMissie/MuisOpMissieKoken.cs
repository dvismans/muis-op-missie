// Muis op Missie in Unity: koken dat je zelf voelt, en verstoppen voor chef Bert.
// Smeren: loop naar de boter (die komt op het mes), ren over het brood en laat een spoor achter. Snijden: plakjes
// vallen eraf. Bakken: het eten vliegt omhoog en keert om. Roeren: alles draait rond in de pan.
// Hoort bij MuisOpMissieSpel.cs (zelfde klasse).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public partial class MuisOpMissieSpel
{
    const int RN = 4; const float RW = 1.15f, RDONE = 0.8f;
    class Rub { public List<string> order = new List<string>(); public int li; public bool loaded; public bool[] cell = new bool[RN * RN]; public int filled; public List<GameObject> blobs = new List<GameObject>(); public Small bas; public float top; public Transform knife, tip; public Material tipM; public bool ownBase; public Material lm; }
    class Bit { public Small s; public Vector3 v; public float life, floorY; public bool stay; }
    Rub rub; readonly List<Bit> bits = new List<Bit>(); float flipT = 0f, stirA = 0f, stirD = 0f, hideT = 0f; Transform toolT; string toolK = "";

    static Color IngCol(string n)
    {
        switch (n)
        {
            case "boter": return new Color(1f, 0.88f, 0.4f); case "jam": return new Color(0.72f, 0.06f, 0.14f); case "ham": return new Color(0.95f, 0.58f, 0.6f);
            case "kaas": case "kaas2": case "parmezaan": return new Color(1f, 0.76f, 0.18f); case "mozzarella": case "room": case "zout": return new Color(0.98f, 0.97f, 0.93f);
            case "stroop": return new Color(0.55f, 0.3f, 0.06f); case "basilicum": return new Color(0.18f, 0.55f, 0.16f); case "saus": case "ketchup": case "tomaat": return new Color(0.8f, 0.12f, 0.07f);
            case "olijven": return new Color(0.13f, 0.13f, 0.1f); case "hagelslag": case "chocola": return new Color(0.3f, 0.16f, 0.07f); case "citroen": return new Color(1f, 0.9f, 0.2f);
            case "olijfolie": return new Color(0.78f, 0.72f, 0.2f); case "champignons": return new Color(0.85f, 0.78f, 0.68f); case "pasta": return new Color(0.96f, 0.84f, 0.5f);
        }
        return new Color(0.95f, 0.88f, 0.7f);
    }
    static bool IsBase(string n) { return n == "brood" || n == "deeg"; }
    Material ColMat(Color c) { return MakeMat(new MatRec { t = "P", c = new float[] { c.r, c.g, c.b }, o = 1f, tr = false, side = 0, map = -1, e = new float[] { c.r * 0.12f, c.g * 0.12f, c.b * 0.12f }, sh = 60f, dw = true }); }
    Small PanItem(string n) { foreach (var m in inpan) if (m.n == "ing_" + n) return m; return null; }
    Small FlatBase(string n, StationRec S)
    {
        var b = MakeSmall("ing_" + n, 2.4f, true); if (b.h > 0.14f) { float k = 0.14f / b.h; var ls = b.t.localScale; b.t.localScale = new Vector3(ls.x, ls.y * k, ls.z); b.h *= k; b.y0 *= k; }
        b.t.position = new Vector3(S.x, S.y + 0.02f + b.y0, S.z); return b;
    }

    // ---------- smeren en beleggen op de snijplank ----------
    void RubStart(Cook c, StationRec S)
    {
        rub = new Rub(); bool mes = false; foreach (var n in c.st.need) { if (n == "mes") mes = true; else rub.order.Add(n); }
        if (stepShow != null) { rub.bas = stepShow; rub.top = S.y + 0.02f + stepShow.h; }
        else if (rub.order.Count > 0 && IsBase(rub.order[0]))
        {   // het brood of het deeg zelf gaat plat in het midden liggen; de rest smeer je erop
            var it = PanItem(rub.order[0]); if (it != null) { inpan.Remove(it); Kill(it); }
            rub.bas = FlatBase(rub.order[0], S); rub.ownBase = true; rub.top = S.y + 0.02f + rub.bas.h; rub.order.RemoveAt(0); PuffAt(new Vector3(S.x, S.y + 0.3f, S.z), 8, cWhite, 2f, 0.25f);
        }
        else rub.top = S.y + 0.02f;
        if (mes) { var k = MakeSmall("ing_mes", 1.0f); rub.knife = k.t; var it = PanItem("mes"); if (it != null) { inpan.Remove(it); Kill(it); } }
        var tp = new GameObject("op het mes"); tp.transform.SetParent(transform, false); tp.AddComponent<MeshFilter>().sharedMesh = puffMesh; var mr = tp.AddComponent<MeshRenderer>(); rub.tipM = ColMat(Color.white); mr.sharedMaterial = rub.tipM; mr.shadowCastingMode = ShadowCastingMode.Off;
        tp.transform.localScale = Vector3.one * 0.26f; tp.SetActive(false); rub.tip = tp.transform;
        if (rub.order.Count == 0) rub.order.Add("boter");
    }
    void RubEnd()
    {
        if (rub == null) return; foreach (var g in rub.blobs) if (g != null) Destroy(g); if (rub.ownBase) Kill(rub.bas); if (rub.knife != null) Destroy(rub.knife.gameObject); if (rub.tip != null) Destroy(rub.tip.gameObject); rub = null;
    }
    string RubHint()
    {
        if (rub == null || rub.li >= rub.order.Count) return ""; string n = IngName(rub.order[rub.li]);
        return rub.loaded ? "Ren over het hele eten om " + n.ToLower() + " erop te doen!" : "Loop eerst tegen " + n.ToLower() + " aan!";
    }
    void RubUpdate(Cook c, StationRec S, float dt)
    {
        if (rub == null) RubStart(c, S); if (rub.li >= rub.order.Count) { c.t = c.T; return; }
        string n = rub.order[rub.li]; var col = IngCol(n); var it = PanItem(n);
        if (!rub.loaded)
        {
            Vector3 ip = it != null ? it.t.position : new Vector3(S.x, S.y, S.z);
            if (it == null || (new Vector2(P.x - ip.x, P.z - ip.z).magnitude < 1.0f && Mathf.Abs(P.y - S.y) < 1.6f))
            {
                rub.loaded = true; rub.tip.gameObject.SetActive(true); SetCol(rub.tipM, col); PuffAt(ip + Vector3.up * 0.5f, 7, col, 2.2f, 0.2f, 0.8f, 0.9f); if (it != null) it.t.localScale *= 0.8f;
            }
        }
        else if (onG && Mathf.Abs(P.y - S.y) < 1f)
        {
            float cs = 2 * RW / RN;
            for (int i = 0; i < RN * RN; i++)
            {
                if (rub.cell[i]) continue; float cx = S.x - RW + (i % RN + 0.5f) * cs, cz = S.z - RW + (i / RN + 0.5f) * cs;
                if (new Vector2(P.x - cx, P.z - cz).magnitude > 0.52f) continue; rub.cell[i] = true; rub.filled++;
                var g = new GameObject("beleg"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = puffMesh; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = RubMat(col); mr.shadowCastingMode = ShadowCastingMode.Off;
                float jx = (Mathf.PerlinNoise(i * 3.7f, rub.li * 5.1f) - 0.5f) * 0.14f, jz = (Mathf.PerlinNoise(i * 1.3f, rub.li * 2.9f + 4f) - 0.5f) * 0.14f;
                g.transform.position = new Vector3(cx + jx, rub.top + 0.012f + rub.li * 0.022f, cz + jz); g.transform.localScale = new Vector3(cs * 1.25f, 0.05f, cs * 1.25f); g.transform.rotation = Quaternion.Euler(0, i * 47f, 0); rub.blobs.Add(g);
                PuffAt(new Vector3(cx, rub.top + 0.15f, cz), 2, col, 1.2f, 0.14f, 0.6f, 0.9f);
            }
            if (rub.filled >= Mathf.CeilToInt(RN * RN * RDONE))
            {
                for (int i = 0; i < RN * RN; i++) rub.cell[i] = false; rub.filled = 0; rub.li++; rub.loaded = false; rub.tip.gameObject.SetActive(false); rub.lm = null;
                PuffAt(new Vector3(S.x, rub.top + 0.3f, S.z), 14, col, 3f, 0.24f, 1f, 0.9f); Shake(0.05f);
                if (rub.li < rub.order.Count) Say("Mooi! Nu " + IngName(rub.order[rub.li]).ToLower() + ".", 2.2f);
            }
        }
        c.t = Mathf.Min(c.T, c.T * (rub.li + Mathf.Min(1f, rub.filled / (RN * RN * RDONE))) / rub.order.Count);
        // de potjes en pakjes zijn stevig: je loopt ertegenaan, niet erdoorheen
        foreach (var m in inpan) { float dx = P.x - m.t.position.x, dz = P.z - m.t.position.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d < 0.62f && d > 0.001f && Mathf.Abs(P.y - S.y) < 1.2f) { P.x += dx / d * (0.62f - d); P.z += dz / d * (0.62f - d); } }
    }
    Material RubMat(Color c) { if (rub.lm == null) rub.lm = ColMat(c); return rub.lm; }
    static void SetCol(Material m, Color c) { if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); if (m.HasProperty("_Color")) m.SetColor("_Color", c); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * 0.12f); }

    // ---------- springen: snijden, omkeren, hendel ----------
    void CookJump(Cook c, StationRec S)
    {
        if (c.st.at == "pan") { flipT = 0.5f; PuffAt(new Vector3(S.x, S.y + 0.9f, S.z), 6, cWhite, 1.6f, 0.3f, 2.5f, 0.5f); }
        else if (c.st.at == "plank")
        {
            string n = null; foreach (var k in c.st.need) if (k != "mes" && n == null) n = k; if (c.st.need.Length > 1) { int q = Mathf.FloorToInt(c.t / c.T * 4f - 0.01f); int j = 0; foreach (var k in c.st.need) if (k != "mes") { if (j == q % Mathf.Max(1, c.st.need.Length - 1)) n = k; j++; } }
            if (n == null) return; var it = PanItem(n); Vector3 from = it != null ? it.t.position : new Vector3(S.x, S.y + 0.3f, S.z);
            var s = MakeSmall("ing_" + n, 0.5f, true); s.t.position = from; float a = UnityEngine.Random.value * 6.28f; if (it != null) it.t.localScale *= 0.88f;
            bits.Add(new Bit { s = s, v = new Vector3(Mathf.Cos(a) * 1.6f, 4.5f, Mathf.Sin(a) * 1.6f), life = 0, floorY = S.y + 0.02f + s.y0, stay = true });
            PuffAt(from + Vector3.up * 0.2f, 5, IngCol(n), 2f, 0.16f, 0.8f, 0.9f);
        }
    }
    void ClearBits() { foreach (var b in bits) Kill(b.s); bits.Clear(); }

    void UpdateCookFx(float dt)
    {
        if (cook == null) { if (rub != null) RubEnd(); }
        // klaar met roosteren: het brood springt uit de broodrooster
        if (prevCook != null && cook == null)
        {
            var S = Stn(prevCook.st.at);
            if (prevCook.st.at == "toaster") { var s = MakeSmall("ing_brood", 1.2f); s.t.position = new Vector3(S.x, S.y + 0.2f, S.z); bits.Add(new Bit { s = s, v = new Vector3(-1.5f, 11f, 0), life = 0, floorY = -99f, stay = false }); }
            for (int i = bits.Count - 1; i >= 0; i--) if (bits[i].stay) { Kill(bits[i].s); bits.RemoveAt(i); }
        }
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            var b = bits[i]; b.life += dt; var p = b.s.t.position;
            if (p.y > b.floorY || b.v.y > 0) { b.v.y -= 22f * dt; p += b.v * dt; b.s.t.Rotate(dt * 300f, dt * 200f, 0, Space.World); if (p.y <= b.floorY && b.v.y < 0) { p.y = b.floorY; b.v = Vector3.zero; b.s.t.rotation = Quaternion.Euler(0, b.life * 500f, 0); } b.s.t.position = p; }
            if (!b.stay && b.life > 1.0f) { PuffAt(p, 5, cWhite, 1.5f, 0.2f); Kill(b.s); bits.RemoveAt(i); }
        }
        // omkeren in de pan: alles vliegt omhoog en draait om
        if (flipT > 0)
        {
            float t0 = 1 - flipT / 0.5f; flipT = Mathf.Max(0, flipT - dt); float t1 = 1 - flipT / 0.5f, dy = (Mathf.Sin(t1 * Mathf.PI) - Mathf.Sin(t0 * Mathf.PI)) * 1.5f, da = (t1 - t0) * 180f;
            foreach (var m in inpan) { m.t.position += Vector3.up * dy; m.t.Rotate(da, 0, 0, Space.World); }
            if (stepShow != null && cook != null && cook.st.at == "pan") { stepShow.t.position += Vector3.up * dy; stepShow.t.Rotate(da, 0, 0, Space.World); }
        }
        // roeren: wat in de pan of de kom zit draait rond terwijl je rent
        if (cook != null && cook.st.act == "rub" && cook.st.at != "plank" && stirD > 0)
        {
            var S = Stn(cook.st.at); float da = stirD * 1.1f; stirA += stirD; float cs = Mathf.Cos(da), sn = Mathf.Sin(da);
            foreach (var m in inpan) { var p = m.t.position; float x = p.x - S.x, z = p.z - S.z; m.t.position = new Vector3(S.x + x * cs - z * sn, p.y, S.z + x * sn + z * cs); m.t.Rotate(0, da * 40f, 0, Space.World); }
            if (stirA > 1.3f) { stirA = 0; PuffAt(new Vector3(S.x, S.y + 0.5f, S.z), 3, inpan.Count > 0 ? IngCol(inpan[UnityEngine.Random.Range(0, inpan.Count)].n.Substring(4)) : cWhite, 1.8f, 0.18f, 1.2f, 0.85f); }
        }
        stirD = 0;
        // het mes in Pino's hand, met de boter of jam op de punt
        if (rub != null && mouse != null)
        {
            Transform h; Vector3 hp = P + Vector3.up * 0.6f; if (mj.TryGetValue("elR", out h)) hp = h.position; var f = mouse.rotation * Vector3.back;
            if (rub.knife != null) { rub.knife.position = hp + f * 0.3f + Vector3.down * 0.05f; rub.knife.rotation = mouse.rotation * Quaternion.Euler(0, 90f, 0); }
            rub.tip.position = hp + f * (rub.knife != null ? 0.62f : 0.3f) + Vector3.up * 0.02f;
        }
    }

    // ---------- verstoppen ----------
    // Sta je vlak achter iets dat hoger is dan Pino, gezien vanaf de chef, dan ziet hij je niet. Staat hij bijna boven op je, dan kijkt hij eroverheen.
    bool Hidden()
    {
        float dx = C.x - P.x, dz = C.z - P.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d < 4f) return false; dx /= d; dz /= d; float len = Mathf.Min(3f, d), top = P.y + (duck ? 0.55f : 1.0f);
        for (int i = 0; i < footIx; i++)
        {
            if (cols[i].off || cols[i].y1 < top || cols[i].y0 > P.y + 0.5f) continue; float t0 = 0f, t1 = len; bool ok = true;
            for (int ax = 0; ax < 2 && ok; ax++)
            {
                float o = ax == 0 ? P.x : P.z, dd = ax == 0 ? dx : dz, mn = ax == 0 ? cols[i].x0 : cols[i].z0, mx = ax == 0 ? cols[i].x1 : cols[i].z1;
                if (Mathf.Abs(dd) < 1e-6f) { if (o < mn || o > mx) ok = false; continue; }
                float a = (mn - o) / dd, b = (mx - o) / dd; if (a > b) { float q = a; a = b; b = q; } t0 = Mathf.Max(t0, a); t1 = Mathf.Min(t1, b); if (t0 > t1) ok = false;
            }
            if (ok && t0 > 0.05f) return true;
        }
        return false;
    }
    void HideGUI(float s, GUIStyle small)
    {
        bool near = arena == null && InHub() && cSt != "away" && new Vector2(P.x - C.x, P.z - C.z).magnitude < 34f; hideT = near && Hidden() ? Mathf.Min(1, hideT + Time.deltaTime * 6f) : Mathf.Max(0, hideT - Time.deltaTime * 6f);
        if (hideT > 0.5f) Shadow(new Rect(Screen.width * 0.3f, Screen.height - 215 * s, Screen.width * 0.4f, 36 * s), "Verstopt! Chef Bert ziet je niet.", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }, new Color(0.6f, 1f, 0.6f));
    }
}
