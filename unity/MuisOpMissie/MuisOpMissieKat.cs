// Muis op Missie: de kat in het restaurant. Hij sluipt rond, ziet Pino soms en rent dan achter hem aan.
// Ontsnappen: op een stoel of tafel klimmen, achter iets gaan staan of de kamer uit rennen.
using System.Collections.Generic;
using UnityEngine;

public partial class MuisOpMissieSpel
{
    Transform catM; Dictionary<string, Transform> catJ = new Dictionary<string, Transform>();
    Vector3 catP, catV, catGoal; bool catOg = true; string catS = "loop"; float catT, catYaw, catAnim, catCool = 6f, catStuck, catSee; ZoneRec catZone; const float CATS = 0.85f;

    void LoadCat()
    {
        foreach (var q in meta.zones) if (q.k == "rest") catZone = q; if (catZone == null) return;
        catM = BuildPrefab("cat", catJ); if (catM == null) return; catM.SetParent(transform, false); catM.localScale = Vector3.one * CATS;
        catP = CatSpot(); catGoal = CatSpot(); catM.position = catP;
    }
    bool CatArena(float x, float z) { foreach (var A in arenas) if (InArena(A, x, z, -3f)) return true; return false; }
    Vector3 CatSpot()
    {
        var r = catZone.r;
        for (int i = 0; i < 40; i++)
        {
            var p = new Vector3(Random.Range(r[0] + 5f, r[1] - 5f), 0, Random.Range(r[2] + 5f, r[3] - 5f));
            if (!CatArena(p.x, p.z) && FreeAt(p, 1.1f, 2.4f)) return p;
        }
        return new Vector3((r[0] + r[1]) / 2, 0, (r[2] + r[3]) / 2);
    }
    bool CatSees()
    {
        if (zone != catZone || arena != null || god || P.y > 3.2f || CatArena(P.x, P.z)) return false;
        float dx = P.x - catP.x, dz = P.z - catP.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d > (duck ? 12f : 24f)) return false;
        return SegBlocked(catP + Vector3.up * 2.4f, new Vector3(P.x, P.y + 0.6f, P.z), false) < 0;
    }
    void CatGo(Vector3 to, float v, float dt)
    {
        float dx = to.x - catP.x, dz = to.z - catP.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d < 0.01f) { catV.x = catV.z = 0; return; }
        float want = YawTo(dx, dz); catYaw = Mathf.MoveTowardsAngle(catYaw, want, 260f * dt);
        float k = Mathf.Clamp01(1.3f - Mathf.Abs(Mathf.DeltaAngle(catYaw, want)) / 70f), a = catYaw * Mathf.Deg2Rad;
        Vector3 t = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * v * k; float acc = 1f - Mathf.Exp(-6f * dt);
        catV.x += (t.x - catV.x) * acc; catV.z += (t.z - catV.z) * acc;
    }
    void UpdateCat(float dt)
    {
        if (catM == null) return;
        bool near = Mathf.Abs(P.x - catP.x) < 110f && Mathf.Abs(P.z - catP.z) < 110f; if (catM.gameObject.activeSelf != near) catM.gameObject.SetActive(near); if (!near) return;
        catT += dt; if (catCool > 0) catCool -= dt; Vector3 before = catP; float sp = 0f;
        float dx = P.x - catP.x, dz = P.z - catP.z, d = Mathf.Sqrt(dx * dx + dz * dz);
        if (catS == "loop")
        {
            CatGo(catGoal, 2.6f, dt); if (new Vector2(catGoal.x - catP.x, catGoal.z - catP.z).magnitude < 1.5f || catT > 14f) { catS = "zit"; catT = 0; }
            if (catCool <= 0 && CatSees()) { catS = "kijk"; catT = 0; Say("Miauw! De kat heeft je gezien. Klim op een stoel of tafel!", 2.6f); }
        }
        else if (catS == "zit")
        {
            catV.x *= 0.8f; catV.z *= 0.8f; if (catT > 4f) { catS = "loop"; catT = 0; catGoal = CatSpot(); }
            if (catCool <= 0 && CatSees()) { catS = "kijk"; catT = 0; Say("Miauw! De kat heeft je gezien. Klim op een stoel of tafel!", 2.6f); }
        }
        else if (catS == "kijk")
        {   // waarschuwing: hij duikt in elkaar en kijkt je aan
            catV.x *= 0.8f; catV.z *= 0.8f; catYaw = Mathf.MoveTowardsAngle(catYaw, YawTo(dx, dz), 300f * dt);
            if (catT > 1.1f) { catS = "jaag"; catT = 0; catSee = 0; catStuck = 0; }
        }
        else if (catS == "jaag")
        {
            CatGo(P, 7.3f, dt); bool sees = CatSees(); catSee = sees ? 0 : catSee + dt;
            if (catSee > 1.6f || catT > 9f || catStuck > 1.2f) { catS = "zit"; catT = 0; catCool = 9f; if (zone == catZone) Say(P.y > 3.2f ? "De kat kan er niet bij. Hij geeft het op." : "De kat is je kwijt.", 2.2f); }
            else if (d < 5.2f && sees && catOg) { catS = "sprong"; catT = 0; float n = d > 0.01f ? d : 1f; catV = new Vector3(dx / n * 12.5f, 7.5f, dz / n * 12.5f); catOg = false; catYaw = YawTo(dx, dz); }
        }
        else if (catS == "sprong")
        {
            if (d < 1.5f * CATS + 0.3f && P.y < catP.y + 2.6f && P.y > catP.y - 1.2f) { Hurt(catP); catS = "zit"; catT = -1.5f; catCool = 8f; catV.x = catV.z = 0; }
            else if (catOg && catT > 0.15f) { catS = "zit"; catT = 1.5f; catCool = 3.5f; PuffAt(catP, 6, new Color(0.8f, 0.75f, 0.65f), 2.5f); }
        }
        MoveEnt(ref catP, ref catV, ref catOg, 1.0f * CATS, 2.6f * CATS, dt, true);
        if (CatArena(catP.x, catP.z) && catS != "sprong") { catP.x = before.x; catP.z = before.z; if (catS == "loop") catGoal = CatSpot(); }
        var r = catZone.r; catP.x = Mathf.Clamp(catP.x, r[0] + 1.5f, r[1] - 1.5f); catP.z = Mathf.Clamp(catP.z, r[2] + 1.5f, r[3] - 1.5f);
        sp = new Vector2(catP.x - before.x, catP.z - before.z).magnitude / Mathf.Max(dt, 1e-4f);
        if (catS == "jaag") catStuck = sp < 1.2f ? catStuck + dt : 0f;
        if (catS == "loop" && sp < 0.4f && catT > 1.5f) { catGoal = CatSpot(); catT = 0; }
        catM.position = catP; catM.rotation = Quaternion.Euler(0, catYaw + 180f, 0);
        // beweging
        bool run = catS == "jaag"; catAnim += dt * (run ? 15f : 2f + sp * 2.2f); float w = Mathf.Clamp01(sp / 2f), s = Mathf.Sin(catAnim), c = Mathf.Cos(catAnim), amp = (run ? 0.85f : 0.5f) * w;
        float crouch = catS == "kijk" ? Mathf.Clamp01(catT * 3f) : 0f, sit = catS == "zit" ? Mathf.Clamp01(Mathf.Abs(catT) * 2f) : 0f, air = catS == "sprong" ? 1f : 0f;
        if (run) { CatRot("legFL", s * amp - 0.2f); CatRot("legFR", Mathf.Sin(catAnim - 0.5f) * amp - 0.2f); CatRot("legBL", -s * amp + 0.2f); CatRot("legBR", -Mathf.Sin(catAnim - 0.5f) * amp + 0.2f); }
        else { CatRot("legFL", s * amp - air * 1.1f - crouch * 0.5f); CatRot("legFR", -s * amp - air * 1.1f - crouch * 0.5f); CatRot("legBL", -s * amp + air * 1.0f + sit * 1.15f + crouch * 0.5f); CatRot("legBR", s * amp + air * 1.0f + sit * 1.15f + crouch * 0.5f); }
        CatRot("body", -sit * 0.42f + crouch * 0.12f + (run ? c * 0.07f : 0f) - air * 0.25f, 0, 0);
        Transform b; if (catJ.TryGetValue("body", out b)) { var lp = b.localPosition; lp.y = Mathf.Lerp(lp.y, 2.5f - crouch * 0.7f + sit * 0.35f + (run ? Mathf.Abs(s) * 0.25f : 0f), 1f - Mathf.Exp(-12f * dt)); b.localPosition = lp; }
        float look = (catS == "kijk" || catS == "jaag") ? 0f : Mathf.Sin(gameT * 0.7f) * 0.5f; CatRot("head", sit * 0.4f - crouch * 0.1f + (run ? -c * 0.05f : 0f), look, 0);
        float tw = Mathf.Sin(gameT * (catS == "kijk" ? 9f : 1.6f)) * (catS == "kijk" ? 0.3f : 0.18f);
        CatRot("tail0", -0.5f - sit * 0.6f + (run ? 0.7f : 0f), 0, tw); for (int i = 1; i < 5; i++) CatRot("tail" + i, run ? 0.05f : 0.22f, 0, Mathf.Sin(gameT * 1.6f - i * 0.6f) * 0.2f + tw * 0.5f);
    }
    void CatRot(string j, float x, float y = 0f, float z = 0f) { RotJ(catJ, j, x, y, z); }
    string CatLog() { return catM == null ? "kat: geen" : "kat " + catS + " " + catP.x.ToString("F1") + " " + catP.y.ToString("F1") + " " + catP.z.ToString("F1") + " cool " + catCool.ToString("F1"); }
    bool TestCat(string[] a)
    {
        if (a[0] != "cat" || catM == null) return false;
        if (a.Length > 1 && a[1] == "here") { catP = P + new Vector3(8f, 0, 0); catV = Vector3.zero; catCool = 0; catS = "zit"; catT = 0; }
        if (a.Length > 1 && a[1] == "tp") { P = catP + new Vector3(-9f, 0, 0); V = Vector3.zero; catCool = 0; }
        return true;
    }
}
