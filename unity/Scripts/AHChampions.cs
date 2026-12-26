// Ashen Hollow: champions. Out in the open lands a few beasts at a time are champions: bigger, wrapped in a glowing aura,
// named for their power, and a real fight. Each has one power:
//   Burning   - fire rains round you while you fight it (dodge out of the red circles)
//   Swift     - half as fast again
//   Frenzied  - strikes much more often
//   Vampiric  - its wounds close while it fights
//   Colossal  - half again as big, four times the life
// A champion takes three times the life of its kind and hits half again as hard; its loot is richer, it carries a purse of
// coins, and the chat calls out who brought it down. When it falls it is an ordinary beast again next time.
using System.Collections.Generic;
using UnityEngine;

public static class AHChampions
{
    class Champ { public AHMobType baseType; public string power; public GameObject aura; public float tick; public Vector3 baseScale; }
    static readonly Dictionary<AHMob, Champ> champs = new Dictionary<AHMob, Champ>();
    static readonly string[] Powers = { "Burning", "Swift", "Frenzied", "Vampiric", "Colossal" };
    static float scanT;
    public static AHMob Nearest(Vector3 p) { AHMob b = null; float bd = 1e9f; foreach (var kv in champs) if (kv.Key != null && !kv.Key.dead) { float d = (kv.Key.transform.position - p).sqrMagnitude; if (d < bd) { bd = d; b = kv.Key; } } return b; }
    public static int Count { get { int n = 0; foreach (var kv in champs) if (kv.Key != null && !kv.Key.dead) n++; return n; } }
    public static bool Is(AHMob m) { return m != null && champs.ContainsKey(m); }
    public static string PowerOf(AHMob m) { Champ c; return m != null && champs.TryGetValue(m, out c) ? c.power : null; }

    public static void LandReady(AHGame g) { champs.Clear(); scanT = 6f; }

    static bool OpenLand(string a) { return !(AHDungeon.IsDungeon(a) || a == "raid" || a == AHDeep.Area || a == "isle" || a == "tutorial" || a == "homestead" || a.EndsWith("_city") || a == "city"); }

    public static void Tick(AHGame g, float dt)
    {
        if (g == null || g.player == null) return;
        // a fallen champion is an ordinary beast again when it comes back
        var gone = new List<AHMob>();
        foreach (var kv in champs)
        {
            var m = kv.Key; var c = kv.Value;
            if (m == null) { gone.Add(m); continue; }
            if (m.dead) { if (c.aura != null) c.aura.SetActive(false); continue; }
            if (c.aura != null && !c.aura.activeSelf && m.hp >= m.type.hp * 0.99f && m.type == c.baseType) { }
            Powers_(g, m, c, dt);
        }
        foreach (var m in gone) champs.Remove(m);
        if ((scanT -= dt) > 0f) return;
        scanT = 15f;
        if (!OpenLand(AHGame.AreaId ?? "")) return;
        // put back the ones that have respawned since they fell
        foreach (var kv in new List<KeyValuePair<AHMob, Champ>>(champs)) if (kv.Key != null && kv.Key.dead) Revert(kv.Key, kv.Value);
        int alive = 0; foreach (var kv in champs) if (kv.Key != null && !kv.Key.dead) alive++;
        int want = Mathf.Clamp(g.mobs.Count / 12, 1, 4);
        if (alive >= want) return;
        var pp = g.player.transform.position; var pool = new List<AHMob>();
        foreach (var m in g.mobs)
        {
            if (m == null || m.dead || champs.ContainsKey(m) || m.type == null || m.type.elite || m.type.rare || m.add || m.type.dmg <= 0 || m.type.hp > 5000) continue;
            if ((m.transform.position - pp).sqrMagnitude < 625f) continue;   // never one right beside you
            pool.Add(m);
        }
        if (pool.Count > 0) Make(pool[Random.Range(0, pool.Count)]);
    }

    static void Make(AHMob m)
    {
        var c = new Champ { baseType = m.type, power = Powers[Random.Range(0, Powers.Length)], baseScale = m.transform.localScale };
        var t = (AHMobType)Clone(m.type);
        t.name = c.power + " " + m.type.name; t.lvl = m.type.lvl + 3;
        t.hp = Mathf.RoundToInt(m.type.hp * (c.power == "Colossal" ? 4f : 3f)); t.dmg = Mathf.RoundToInt(m.type.dmg * 1.5f);
        t.xp = m.type.xp * 4; t.gold = m.type.gold * 5;
        if (c.power == "Swift") t.speed = m.type.speed * 1.5f;
        if (c.power == "Frenzied") t.atkCd = m.type.atkCd * 0.55f;
        m.type = t; m.hp = t.hp;
        if (c.power == "Colossal") m.transform.localScale = c.baseScale * 1.45f;
        c.aura = Aura(m, c.power);
        champs[m] = c;
    }
    static object Clone(AHMobType t) { return typeof(object).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(t, null); }
    static void Revert(AHMob m, Champ c)
    {
        m.type = c.baseType; m.transform.localScale = c.baseScale;
        if (c.aura != null) Object.Destroy(c.aura);
        champs.Remove(m);
    }

    static Color PowerColor(string p) { switch (p) { case "Burning": return new Color(1f, 0.45f, 0.1f); case "Swift": return new Color(0.4f, 0.9f, 1f); case "Frenzied": return new Color(1f, 0.2f, 0.25f); case "Vampiric": return new Color(0.75f, 0.1f, 0.45f); default: return new Color(1f, 0.85f, 0.3f); } }
    static GameObject Aura(AHMob m, string power)
    {
        var go = new GameObject("Champion aura"); go.transform.SetParent(m.transform, false); go.transform.localPosition = Vector3.up * 0.3f;
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.loop = true; main.startLifetime = 1.2f; main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f); main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 120; main.gravityModifier = -0.15f;
        Color c = PowerColor(power); main.startColor = new ParticleSystem.MinMaxGradient(c, Color.Lerp(c, Color.white, 0.4f));
        var em = ps.emission; em.rateOverTime = 34f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = Mathf.Max(0.6f, m.type.radius * 0.9f); sh.rotation = new Vector3(90f, 0f, 0f);
        var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) }); col.color = gr;
        var r = go.GetComponent<ParticleSystemRenderer>(); var shd = Shader.Find("AshenHollow/Spark"); if (shd != null) r.sharedMaterial = new Material(shd);
        var li = new GameObject("Glow").AddComponent<Light>(); li.transform.SetParent(go.transform, false); li.transform.localPosition = Vector3.up * 1f; li.type = LightType.Point; li.color = c; li.range = 5f; li.intensity = 1.6f; li.shadows = LightShadows.None;
        ps.Play(); return go;
    }

    static void Powers_(AHGame g, AHMob m, Champ c, float dt)
    {
        var p = g.player; float d = (m.transform.position - p.transform.position).magnitude;
        bool fighting = d < 12f && !p.dead && (m.hp < m.type.hp || d < 6f);
        if (!fighting) return;
        c.tick -= dt;
        if (c.power == "Burning" && c.tick <= 0f)
        {
            c.tick = 4.5f;
            for (int k = 0; k < 3; k++) AHDungeon.Telegraph(p.transform.position + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f)), 60f * AHDB.S, 1.3f, Mathf.Round(m.type.dmg * 0.8f), m);
        }
        if (c.power == "Vampiric") m.hp = Mathf.Min(m.type.hp, m.hp + m.type.hp * 0.012f * dt);
    }

    // a champion fell by your hand: a purse of coins (its own loot is richer already) and the chat's applause
    public static void OnKill(AHGame g, AHMob m, AHPlayer by)
    {
        Champ c; if (m == null || by == null || !champs.TryGetValue(m, out c)) return;
        long coins = (long)(c.baseType.gold + c.baseType.lvl * 2 + 4) * System.Math.Max(1L, AHDB.CU) * 3L;   // on top of its own (already richer) loot
        by.bag.money += coins; by.bag.Touch(); g.MarkDirty();
        if (g.ui != null) { g.ui.Banner("Champion slain!", m.type.name + "  ·  +" + AHItems.MoneyText(coins)); }
        AHChat.Add("system", (string.IsNullOrEmpty(by.heroName) ? "You" : by.heroName) + " slew the " + m.type.name + "!");
        AHSpark.Burst(m.transform.position + Vector3.up, PowerColor(c.power), 50, 5f, 1f, 0.25f, 1.2f);
        if (c.aura != null) c.aura.SetActive(false);
    }
}
