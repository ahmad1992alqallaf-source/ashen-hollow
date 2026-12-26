// Ashen Hollow: the world's polish, the things that make it feel alive and every blow feel like a blow.
//  - The air of each land: golden pollen over the green lands (fireflies there at night), sand blowing low across the
//    deserts, embers rising and ash drifting in the fire lands, glints of ice in the frost, mist creeping over the mire,
//    dust hanging in the dungeons, violet motes rising in the Abyss.
//  - Sun shafts slanting down through the air of the green lands when the sun is low and you look towards it.
//  - Footprints in sand and snow (hoof prints when riding) that fade behind you, and dust kicked up by a galloping mount.
//  - Birds on the grass that burst up and fly off when you come near.
//  - Swings that leave a bright slash in the air (the class's colour), beasts knocked back by a critical hit, and the
//    world slowing for a breath when a boss falls by your hand.
// Off on the lowest quality setting.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AHPolish : MonoBehaviour
{
    static AHPolish I;
    AHGame g;
    Transform land;   // this land's pieces (rebuilt on every arrival)
    static bool Low { get { try { return AHSettings.Quality == 0; } catch { return false; } } }

    static readonly string[] Lush = { "meadow", "vale", "silkwood", "mill", "fenwick", "kingsroad", "whitepine", "causeway", "homestead" };
    static readonly string[] Desert = { "sands", "scorchwind", "ss_city", "ch_city" };
    static readonly string[] Fire = { "ember", "ashfall" };
    static readonly string[] Snowy = { "frost", "hc_city" };
    static bool In(string[] l, string a) { return System.Array.IndexOf(l, a) >= 0; }

    public static void LandReady(AHGame g)
    {
        if (I == null) { var go = new GameObject("AH_Polish"); DontDestroyOnLoad(go); I = go.AddComponent<AHPolish>(); }
        I.g = g; I.Build(); AHChampions.LandReady(g); AHDungeonMode.Apply(g); AHDuel.LandReady(g);
    }

    // ---------------- materials ----------------
    static Material spark, glow, print;
    static Material Spark()
    {
        if (spark == null) { var sh = Shader.Find("AshenHollow/Spark"); if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit"); spark = new Material(sh) { name = "AH polish spark" }; }
        return spark;
    }
    static Shader GlowShader()
    {
        var sh = Shader.Find("AshenHollow/Glow");
        if (sh == null) sh = Resources.Load<Shader>("AH/Shaders/AHGlow");
        if (sh == null) sh = Shader.Find("AshenHollow/Spark");
        return sh;
    }
    static Material NewGlow(Color tint, float boost = 1.4f) { var m = new Material(GlowShader()) { name = "AH glow" }; m.SetColor("_Tint", tint); m.SetFloat("_Boost", boost); m.SetFloat("_Fade", 1f); return m; }
    static Material Print()
    {
        if (print != null) return print;
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        print = new Material(sh) { name = "AH footprint" };
        print.SetFloat("_Surface", 1f); print.SetFloat("_Blend", 0f);
        print.SetOverrideTag("RenderType", "Transparent"); print.renderQueue = 2460;
        print.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); print.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); print.SetInt("_ZWrite", 0);
        print.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        const int N = 32; var t = new Texture2D(N, N, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
            float d = Mathf.Sqrt(u * u * 2.6f + v * v);   // an oval sole
            t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 2.2f) * 0.8f));
        }
        t.Apply(); print.SetTexture("_BaseMap", t); print.SetColor("_BaseColor", new Color(0.25f, 0.2f, 0.16f, 0.5f));
        return print;
    }

    // ---------------- a land arrives ----------------
    ParticleSystem air, air2, dust; Material airMat2; string kind = "";
    readonly List<Transform> shafts = new List<Transform>(); readonly List<Material> shaftMats = new List<Material>();
    void Build()
    {
        if (land != null) Destroy(land.gameObject);
        land = new GameObject("Polish " + AHGame.AreaId).transform;   // in the land's scene: it goes with it
        shafts.Clear(); shaftMats.Clear(); birds.Clear(); prints.Clear(); air = air2 = dust = null;
        if (Low) return;
        string a = AHGame.AreaId ?? "";
        kind = In(Lush, a) ? "lush" : In(Desert, a) ? "desert" : In(Fire, a) ? "fire" : In(Snowy, a) ? "snowy" : a == "mire" ? "mire" : a == "fossil" ? "fossil" : a == AHAbyss.Area ? "abyss" : (AHDungeon.IsDungeon(a) || a == "raid" || a == AHDeep.Area) ? "dungeon" : "";
        if (kind != "") air = Air(kind, false);
        if (kind == "fire") air2 = Air("ash", true);
        if (kind == "lush") { for (int i = 0; i < 5; i++) Shaft(i); nextFlock = Time.time + 3f; }
        if (kind == "desert" || kind == "snowy" || kind == "fossil") printsOn = true; else printsOn = false;
        dust = Dust();
    }

    ParticleSystem Air(string k, bool second)
    {
        var go = new GameObject("Air " + k); go.transform.SetParent(land, false);
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.loop = true; main.simulationSpace = ParticleSystemSimulationSpace.World; main.playOnAwake = true; main.prewarm = true; main.maxParticles = 400; main.startSpeed = 0f;
        var em = ps.emission; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(30f, 6f, 30f);
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.4f; noise.frequency = 0.3f;
        var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        col.color = gr;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Spark(); r.renderMode = ParticleSystemRenderMode.Billboard; r.maxParticleSize = 0.03f;
        Color c1 = Color.white, c2 = Color.white;
        switch (k)
        {
            case "lush":   // golden pollen by day (fireflies at night: the colour and pace change in Update)
                c1 = new Color(1f, 0.9f, 0.5f, 0.55f); c2 = new Color(1f, 0.96f, 0.75f, 0.4f);
                main.startLifetime = 8f; main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f); em.rateOverTime = 26f;
                vel.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.35f); vel.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.12f); vel.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
                break;
            case "desert":   // sand blowing low over the ground
                c1 = new Color(1f, 0.85f, 0.6f, 0.35f); c2 = new Color(0.95f, 0.78f, 0.5f, 0.25f);
                main.startLifetime = 2.5f; main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f); em.rateOverTime = 90f; sh.scale = new Vector3(34f, 0.8f, 34f);
                vel.x = new ParticleSystem.MinMaxCurve(5f, 9f); vel.y = new ParticleSystem.MinMaxCurve(-0.1f, 0.25f); vel.z = new ParticleSystem.MinMaxCurve(0.5f, 2f);
                r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.12f; r.lengthScale = 2f; noise.strength = 1f;
                break;
            case "fire":   // embers rising
                c1 = new Color(1f, 0.55f, 0.15f, 1f); c2 = new Color(1f, 0.8f, 0.3f, 0.9f);
                main.startLifetime = 5f; main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f); em.rateOverTime = 40f; sh.scale = new Vector3(30f, 2f, 30f);
                vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f); vel.y = new ParticleSystem.MinMaxCurve(0.6f, 1.6f); vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f); noise.strength = 0.9f; noise.frequency = 0.6f;
                break;
            case "ash":   // grey flakes drifting down
                c1 = new Color(0.55f, 0.52f, 0.5f, 0.5f); c2 = new Color(0.4f, 0.38f, 0.36f, 0.4f);
                main.startLifetime = 7f; main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f); em.rateOverTime = 30f;
                vel.x = new ParticleSystem.MinMaxCurve(0.2f, 0.6f); vel.y = new ParticleSystem.MinMaxCurve(-0.6f, -0.3f); vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
                break;
            case "snowy":   // glints of ice catching the light
                c1 = new Color(0.85f, 0.95f, 1f, 0.9f); c2 = new Color(1f, 1f, 1f, 0.7f);
                main.startLifetime = 3f; main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f); em.rateOverTime = 30f; sh.scale = new Vector3(26f, 3f, 26f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.1f, 0.05f);
                var tw = new Gradient(); tw.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.1f, 0.35f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) }); col.color = tw;
                break;
            case "mire":   // mist creeping low
                c1 = new Color(0.55f, 0.65f, 0.6f, 0.07f); c2 = new Color(0.6f, 0.7f, 0.62f, 0.05f);
                main.startLifetime = 12f; main.startSize = new ParticleSystem.MinMaxCurve(4f, 8f); em.rateOverTime = 7f; sh.scale = new Vector3(40f, 0.5f, 40f); main.maxParticles = 120;
                vel.x = new ParticleSystem.MinMaxCurve(0.1f, 0.4f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0.03f); r.maxParticleSize = 2f; noise.strength = 0.2f;
                break;
            case "fossil":   // ochre dust
                c1 = new Color(0.9f, 0.75f, 0.5f, 0.35f); c2 = new Color(0.8f, 0.65f, 0.45f, 0.25f);
                main.startLifetime = 6f; main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f); em.rateOverTime = 30f;
                vel.x = new ParticleSystem.MinMaxCurve(0.4f, 1.2f); vel.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.1f);
                break;
            case "abyss":   // violet motes rising from the void
                c1 = new Color(0.7f, 0.45f, 1f, 0.8f); c2 = new Color(0.5f, 0.7f, 1f, 0.6f);
                main.startLifetime = 6f; main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f); em.rateOverTime = 30f;
                vel.y = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
                break;
            case "dungeon":   // dust hanging in the torchlight
                c1 = new Color(1f, 0.85f, 0.6f, 0.35f); c2 = new Color(0.9f, 0.8f, 0.7f, 0.25f);
                main.startLifetime = 9f; main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f); em.rateOverTime = 20f; sh.scale = new Vector3(20f, 4f, 20f);
                vel.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f); vel.y = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f); noise.strength = 0.15f;
                break;
        }
        main.startColor = new ParticleSystem.MinMaxGradient(c1, c2);
        ps.Play();
        return ps;
    }

    // ---------------- sun shafts ----------------
    static Mesh quad;
    static Mesh Quad()
    {
        if (quad != null) return quad;
        quad = new Mesh { name = "AH strip" };
        quad.vertices = new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(-0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f) };
        quad.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0f), new Vector2(1f, 1f) };   // x along the length, y across
        quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        quad.triangles = new[] { 0, 2, 1, 1, 2, 3 }; quad.RecalculateBounds(); quad.bounds = new Bounds(Vector3.up * 0.5f, Vector3.one * 2f);
        return quad;
    }
    void Shaft(int i)
    {
        var go = new GameObject("Sun shaft"); go.transform.SetParent(land, false);
        go.AddComponent<MeshFilter>().sharedMesh = Quad();
        var m = NewGlow(new Color(1f, 0.86f, 0.6f, 0.0f), 1f); m.SetFloat("_Soft", 2.2f);
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
        shafts.Add(go.transform); shaftMats.Add(m);
    }
    static Light sunLight;
    static Light Sun()
    {
        if (sunLight != null) return sunLight;
        if (RenderSettings.sun != null) return sunLight = RenderSettings.sun;
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) return sunLight = l;
        return null;
    }
    void UpdateShafts()
    {
        if (shafts.Count == 0 || g.cam == null) return;
        var sun = Sun(); if (sun == null) return;
        Vector3 toLight = -sun.transform.forward; Vector3 flat = new Vector3(toLight.x, 0f, toLight.z); if (flat.sqrMagnitude < 1e-4f) return; flat.Normalize();
        Vector3 cf = g.cam.transform.forward; cf.y = 0f; cf.Normalize();
        float facing = Mathf.Clamp01((Vector3.Dot(cf, flat) - 0.2f) / 0.8f), low = Mathf.Clamp01((0.75f - toLight.y) / 0.4f), day = Mathf.Clamp01((g.DayLight - 0.35f) * 3f);
        float a = facing * low * day * 0.16f;
        Vector3 camP = g.cam.transform.position, side = Vector3.Cross(Vector3.up, flat);
        for (int i = 0; i < shafts.Count; i++)
        {
            float off = (i - 2f) * 7f + Mathf.Sin(Time.time * 0.05f + i) * 2f;
            Vector3 foot = camP + flat * (22f + i * 3f) + side * off; foot.y = 0f;
            var t = shafts[i]; t.position = foot;
            // the strip runs up toward the sun and turns its face to the camera
            Vector3 up = toLight.normalized, toCam = (camP - foot); Vector3 n = Vector3.ProjectOnPlane(toCam, up).normalized;
            if (n.sqrMagnitude < 1e-4f) n = -flat;
            t.rotation = Quaternion.LookRotation(-n, up);
            t.localScale = new Vector3(2.5f + (i % 3) * 1.2f, 34f, 1f);
            var c = new Color(1f, 0.86f, 0.6f, a * (0.6f + 0.4f * Mathf.Sin(Time.time * 0.3f + i * 1.7f)));
            shaftMats[i].SetColor("_Tint", c);
        }
    }

    // ---------------- footprints and mount dust ----------------
    bool printsOn; Vector3 lastPrint; bool leftFoot;
    class PrintMark { public Transform t; public MeshRenderer r; public float born; }
    readonly List<PrintMark> prints = new List<PrintMark>(); MaterialPropertyBlock mpb;
    void Footprints()
    {
        var p = g.player; if (p == null) return;
        bool snow = Shader.GetGlobalFloat("_AHSnow") > 0.5f;
        if (!printsOn && !snow) return;
        if (AHWingRig.Gliding || AHInterior.Inside || g.InTown(p.transform.position)) return;
        Vector3 pos = p.transform.position; float step = p.mounted ? 1.3f : 0.75f;
        Vector3 d = pos - lastPrint; d.y = 0f;
        if (d.magnitude < step) return;
        if (d.magnitude > 4f) { lastPrint = pos; return; }   // a jump or a teleport: no trail across the gap
        Vector3 fwd = d.normalized, side = Vector3.Cross(Vector3.up, fwd);
        leftFoot = !leftFoot; lastPrint = pos;
        PrintMark m;
        if (prints.Count < 48)
        {
            var go = new GameObject("Print"); go.transform.SetParent(land, false);
            var mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = FlatQuad();
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Print(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            m = new PrintMark { t = go.transform, r = mr }; prints.Add(m);
        }
        else { m = prints[0]; prints.RemoveAt(0); prints.Add(m); }
        m.born = Time.time;
        m.t.position = pos + side * (leftFoot ? 0.13f : -0.13f) * (p.mounted ? 2f : 1f) + Vector3.up * 0.02f;
        m.t.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        m.t.localScale = p.mounted ? new Vector3(0.26f, 1f, 0.3f) : new Vector3(0.14f, 1f, 0.3f);
    }
    static Mesh flatQuad;
    static Mesh FlatQuad()
    {
        if (flatQuad != null) return flatQuad;
        flatQuad = new Mesh { name = "AH flat" };
        flatQuad.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f) };
        flatQuad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        flatQuad.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        flatQuad.triangles = new[] { 0, 2, 1, 1, 2, 3 }; flatQuad.RecalculateBounds();
        return flatQuad;
    }
    void FadePrints()
    {
        if (prints.Count == 0) return;
        if (mpb == null) mpb = new MaterialPropertyBlock();
        bool snow = Shader.GetGlobalFloat("_AHSnow") > 0.5f || kind == "snowy";
        Color baseC = snow ? new Color(0.55f, 0.62f, 0.75f, 0.55f) : new Color(0.42f, 0.3f, 0.18f, 0.5f);
        foreach (var m in prints)
        {
            float age = Time.time - m.born, k = Mathf.Clamp01(1f - (age - 6f) / 6f);
            mpb.SetColor("_BaseColor", new Color(baseC.r, baseC.g, baseC.b, baseC.a * k)); m.r.SetPropertyBlock(mpb);
            if (m.r.enabled != k > 0.01f) m.r.enabled = k > 0.01f;
        }
    }
    ParticleSystem Dust()
    {
        var go = new GameObject("Mount dust"); go.transform.SetParent(land, false);
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.loop = true; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startLifetime = 1.4f; main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f); main.maxParticles = 150; main.gravityModifier = -0.05f;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.62f, 0.45f, 0.18f), new Color(0.65f, 0.55f, 0.42f, 0.12f));
        var em = ps.emission; em.rateOverTime = 0f; em.rateOverDistance = 0f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.4f;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.6f));
        var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) }); col.color = gr;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Spark(); r.maxParticleSize = 0.2f;
        ps.Play(); return ps;
    }

    // ---------------- birds ----------------
    class Bird { public Transform t, wl, wr; public Vector3 vel; public bool flying; public float phase, life; }
    readonly List<Bird> birds = new List<Bird>(); float nextFlock;
    void Flock()
    {
        var p = g.player; if (p == null) return;
        Vector3 c = Vector3.zero; bool ok = false;
        for (int i = 0; i < 12 && !ok; i++)
        {
            float a = Random.value * Mathf.PI * 2f, d = Random.Range(14f, 30f);
            c = p.transform.position + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d); c.y = 0f;
            ok = !g.Blocked(c, 1.5f) && !g.InTown(c) && g.WaterDepth(c) <= 0.05f;
        }
        if (!ok) return;
        Color body = Random.value < 0.5f ? new Color(0.25f, 0.2f, 0.16f) : new Color(0.85f, 0.85f, 0.8f);
        int n = Random.Range(4, 8);
        for (int i = 0; i < n; i++)
        {
            var b = MakeBird(body); b.t.position = c + new Vector3(Random.Range(-1.6f, 1.6f), 0f, Random.Range(-1.6f, 1.6f));
            b.t.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f); b.phase = Random.value * 6f; birds.Add(b);
        }
    }
    static Material birdMat;
    Bird MakeBird(Color c)
    {
        if (birdMat == null) { birdMat = new Material(Shader.Find("Universal Render Pipeline/Lit")); birdMat.enableInstancing = true; }
        var root = new GameObject("Bird").transform; root.SetParent(land, false);
        System.Func<Transform, Vector3, Vector3, Transform> part = (par, at, size) =>
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(par, false); go.transform.localPosition = at; go.transform.localScale = size;
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = birdMat; var pb = new MaterialPropertyBlock(); pb.SetColor("_BaseColor", c); r.SetPropertyBlock(pb); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        };
        part(root, new Vector3(0f, 0.09f, 0f), new Vector3(0.07f, 0.07f, 0.17f));
        part(root, new Vector3(0f, 0.13f, 0.08f), new Vector3(0.055f, 0.055f, 0.06f));
        var wl = new GameObject("WL").transform; wl.SetParent(root, false); wl.localPosition = new Vector3(-0.035f, 0.11f, 0f); part(wl, new Vector3(-0.07f, 0f, 0f), new Vector3(0.14f, 0.01f, 0.08f));
        var wr = new GameObject("WR").transform; wr.SetParent(root, false); wr.localPosition = new Vector3(0.035f, 0.11f, 0f); part(wr, new Vector3(0.07f, 0f, 0f), new Vector3(0.14f, 0.01f, 0.08f));
        root.localScale = Vector3.one * 1.6f;
        return new Bird { t = root, wl = wl, wr = wr };
    }
    void UpdateBirds(float dt)
    {
        var p = g.player; if (p == null) return;
        if (kind == "lush" && g.DayLight > 0.4f && Time.time > nextFlock && birds.Count < 16) { nextFlock = Time.time + Random.Range(25f, 50f); Flock(); }
        Vector3 pp = p.transform.position; float scare = p.mounted ? 14f : 9f;
        for (int i = birds.Count - 1; i >= 0; i--)
        {
            var b = birds[i]; if (b.t == null) { birds.RemoveAt(i); continue; }
            Vector3 d = b.t.position - pp; d.y = 0f;
            if (!b.flying)
            {
                // pecking at the grass, now and then a hop
                b.phase += dt; float peck = Mathf.Max(0f, Mathf.Sin(b.phase * 3f)); b.t.GetChild(1).localPosition = new Vector3(0f, 0.13f - peck * 0.05f, 0.08f + peck * 0.02f);
                b.wl.localRotation = Quaternion.Euler(0f, 0f, -10f); b.wr.localRotation = Quaternion.Euler(0f, 0f, 10f);
                if (d.magnitude < scare || d.magnitude > 70f)
                {
                    if (d.magnitude > 70f) { Destroy(b.t.gameObject); birds.RemoveAt(i); continue; }
                    b.flying = true; Vector3 away = d.sqrMagnitude > 0.01f ? d.normalized : Random.insideUnitSphere; away.y = 0f;
                    b.vel = (away.normalized + Random.insideUnitSphere * 0.4f) * Random.Range(5f, 7f) + Vector3.up * Random.Range(3f, 5f); b.life = 0f;
                    if (i == birds.Count - 1 || Random.value < 0.3f) AHSound.Play("whoosh");
                }
            }
            else
            {
                b.life += dt; b.phase += dt * 18f;
                float flap = Mathf.Sin(b.phase) * 55f; b.wl.localRotation = Quaternion.Euler(0f, 0f, flap); b.wr.localRotation = Quaternion.Euler(0f, 0f, -flap);
                b.vel.y = Mathf.Lerp(b.vel.y, 1.2f, dt * 0.6f);
                b.t.position += b.vel * dt; if (b.vel.sqrMagnitude > 0.01f) b.t.rotation = Quaternion.Slerp(b.t.rotation, Quaternion.LookRotation(b.vel.normalized), dt * 6f);
                if (b.life > 7f) { Destroy(b.t.gameObject); birds.RemoveAt(i); }
            }
        }
    }

    // ---------------- every frame ----------------
    void Update()
    {
        if (g == null || g.player == null) return;
        float dt = Time.deltaTime;
        AHDuel.Tick(g, dt);
        if (land == null) return;
        var pp = g.player.transform.position;
        if (air != null)
        {
            air.transform.position = pp + Vector3.up * (kind == "desert" || kind == "mire" ? 0.4f : 3f);
            if (kind == "lush")
            {
                // pollen by day, fireflies by night
                var main = air.main; bool night = g.IsNight;
                main.startColor = night ? new ParticleSystem.MinMaxGradient(new Color(0.8f, 1f, 0.4f, 1f), new Color(1f, 0.95f, 0.45f, 1f)) : new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.5f, 0.55f), new Color(1f, 0.96f, 0.75f, 0.4f));
            }
        }
        if (air2 != null) air2.transform.position = pp + Vector3.up * 6f;
        if (dust != null)
        {
            var p = g.player; dust.transform.position = pp + Vector3.up * 0.2f - p.transform.forward * 0.6f;
            var em = dust.emission; bool on = p.mounted && !g.InTown(pp) && !AHWingRig.Gliding && kind != "dungeon" && kind != "abyss";
            em.rateOverDistance = on ? (kind == "desert" || kind == "fossil" ? 2.4f : kind == "snowy" ? 1.6f : 1f) : 0f;
        }
        UpdateShafts();
        Footprints(); FadePrints();
        UpdateBirds(dt);
        AHChampions.Tick(g, dt);
        // the Mythic clock, called out each minute
        var ck = AHDungeonMode.ClockText;
        if (ck != null) { int min = int.Parse(ck.Split(':')[0]); if (min != lastMin) { lastMin = min; if (min > 0 && g.ui != null) g.ui.Toast("Mythic  ·  " + ck, 2f); } } else lastMin = -1;
    }
    int lastMin = -1;

    // ---------------- blows ----------------
    static Mesh arc;
    static Mesh Arc()
    {
        if (arc != null) return arc;
        arc = new Mesh { name = "AH slash" };
        const int N = 20; var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var tri = new List<int>();
        for (int i = 0; i <= N; i++)
        {
            float u = i / (float)N, a = Mathf.Lerp(-75f, 75f, u) * Mathf.Deg2Rad, w = Mathf.Sin(u * Mathf.PI);   // fat in the middle, sharp at both tips
            float r0 = 1f - 0.5f * w, r1 = 1f + 0.06f * w;
            v.Add(new Vector3(Mathf.Sin(a) * r0, 0f, Mathf.Cos(a) * r0)); v.Add(new Vector3(Mathf.Sin(a) * r1, 0f, Mathf.Cos(a) * r1));
            uv.Add(new Vector2(u, 0f)); uv.Add(new Vector2(u, 1f)); col.Add(Color.white); col.Add(Color.white);
            if (i < N) { int k = i * 2; tri.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 }); }
        }
        arc.SetVertices(v); arc.SetUVs(0, uv); arc.SetColors(col); arc.SetTriangles(tri, 0); arc.RecalculateBounds();
        return arc;
    }
    class Slash { public Transform t; public Material m; public float t0; public float scale; }
    readonly List<Slash> slashes = new List<Slash>();
    // a melee swing: a bright arc in the class's colour sweeps through the air in front of the hero
    public static void Swing(AHPlayer p, bool big)
    {
        if (I == null || p == null || Low) return;
        Slash s = null; foreach (var o in I.slashes) if (Time.time - o.t0 > 0.3f) { s = o; break; }
        if (s == null)
        {
            if (I.slashes.Count >= 8) return;
            var go = new GameObject("Slash"); go.transform.SetParent(I.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = Arc(); var mr = go.AddComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            var m = NewGlow(Color.white, 2.4f); m.SetFloat("_Soft", 0.8f); mr.sharedMaterial = m;
            s = new Slash { t = go.transform, m = m }; I.slashes.Add(s);
        }
        Color c = p.cls != null ? p.cls.color : Color.white; c = Color.Lerp(c, Color.white, 0.35f); c.a = 1f;
        s.m.SetColor("_Tint", c);
        s.t0 = Time.time; s.scale = big ? 2.2f : 1.6f;
        s.t.position = p.transform.position + Vector3.up * 1.05f + p.transform.forward * 0.2f;
        s.t.rotation = Quaternion.LookRotation(p.transform.forward) * Quaternion.Euler(0f, 0f, Random.Range(-28f, 28f) + ((I.swingN++ & 1) == 0 ? 0f : 180f));
        s.t.gameObject.SetActive(true);
    }
    int swingN;
    void LateUpdate()
    {
        foreach (var s in slashes)
        {
            if (s.t == null || !s.t.gameObject.activeSelf) continue;
            float k = (Time.time - s.t0) / 0.24f;
            if (k >= 1f) { s.t.gameObject.SetActive(false); continue; }
            s.t.localScale = Vector3.one * s.scale * Mathf.Lerp(0.75f, 1.12f, k);
            s.t.Rotate(0f, Time.deltaTime * 260f, 0f, Space.Self);   // it sweeps round as it fades
            s.m.SetFloat("_Fade", (1f - k) * (1f - k) * 1.8f);
        }
    }

    // a critical hit throws the beast back a step
    public static void Knock(AHMob m, AHPlayer by)
    {
        if (m == null || by == null || m.dead || m.type == null || m.type.hp > 6000 || AHGame.I == null) return;
        Vector3 d = m.transform.position - by.transform.position; d.y = 0f; if (d.sqrMagnitude < 0.01f) return;
        Vector3 to = AHGame.I.Resolve(m.transform.position + d.normalized * 0.45f, m.type.radius);
        m.transform.position = new Vector3(to.x, m.transform.position.y, to.z);
    }

    // a boss falls by your hand: the world slows for a breath and the camera shakes
    public static void BossDown(AHMob m, AHPlayer by)
    {
        if (I == null || m == null || m.type == null || by == null) return;
        bool boss = m.type.elite || m.type.rare || m.type.hp >= 3000;
        if (!boss || AHBossIntro.Active) return;
        I.StartCoroutine(I.Slow());
        AHJuice.Shake(0.35f, 0.7f);
        AHSpark.Burst(m.transform.position + Vector3.up * 1.2f, new Color(1f, 0.8f, 0.4f), 40, 6f, 1.2f, 0.3f, 1.6f);
    }
    bool slowing;
    IEnumerator Slow()
    {
        if (slowing) yield break; slowing = true;
        float was = Time.timeScale > 0.5f ? Time.timeScale : 1f;
        Time.timeScale = 0.25f; Time.fixedDeltaTime = 0.02f * 0.25f;
        yield return new WaitForSecondsRealtime(1.1f);
        for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) { Time.timeScale = Mathf.Lerp(0.25f, was, t / 0.4f); yield return null; }
        Time.timeScale = was; Time.fixedDeltaTime = 0.02f; slowing = false;
    }
}
