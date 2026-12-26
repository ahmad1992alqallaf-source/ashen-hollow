// Ashen Hollow (editor only): the gameplay trailer recorder. "Ashen Hollow/Test: Record Trailer" adds this to the scene;
// it travels from land to land and films a list of shots with its own camera (no buttons or bars in the picture), the
// hero acting each one out: standing by the fire, running the road, fighting whatever is nearest with the class's
// spells. Game time steps exactly 1/30 s a frame while filming, so the film plays smoothly however slow the saving is.
// Frames: HeroShots/trailer/<nn>_<shot>/f_00000.jpg (1280x720). The hero cannot die while filming.
#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

public class AHTrailer : MonoBehaviour
{
    public class Shot
    {
        public string name, area, cam, act, kind; public float secs, a0 = 0f, a1 = 60f, r = 8f, h = 3f, lookH = 1.3f, tod = 0.3f;
        public Shot(string name, string area, float secs, string cam, string act) { this.name = name; this.area = area; this.secs = secs; this.cam = cam; this.act = act; }
    }
    // ---- the two release trailers (HeroShots/trailer/reel.txt: adventure or artisan; one mp4 per shot) ----
    public static Shot[] Adventure =
    {
        new Shot("dawn", "meadow", 6f, "descend", "idle") { tod = 0.27f },
        new Shot("crowd", "meadow", 5.5f, "crowd", "idle") { a0 = 10f, a1 = 75f, r = 17f, h = 8f },
        new Shot("road", "meadow", 4f, "track", "run"),
        new Shot("wolves", "meadow", 5f, "orbit", "fight") { a0 = -25f, a1 = 25f, r = 8.5f, h = 2.8f },
        new Shot("ride", "sands", 4.5f, "ride", "ride"),
        new Shot("vale", "vale", 4.5f, "behind", "run"),
        new Shot("frost_fight", "frost", 4.5f, "orbit", "fight") { a0 = 160f, a1 = 230f, r = 6.5f, h = 2.2f },
        new Shot("lava", "ember", 4.5f, "vista", "run") { a0 = -25f, a1 = 15f },
        new Shot("ember_fight", "ember", 4.5f, "orbit", "fight") { a0 = 30f, a1 = 100f, r = 6.5f, h = 2f },
        new Shot("fossil_fight", "fossil", 4.5f, "orbit", "fight") { a0 = 200f, a1 = 260f, r = 7f, h = 2.5f },
        new Shot("dungeon", "d_warrens", 4.5f, "orbit", "fight") { a0 = -30f, a1 = 30f, r = 6f, h = 2.2f },
        new Shot("boss_molten", "d_molten", 6.5f, "boss", "boss") { a0 = -50f, a1 = 40f, r = 8f, h = 1.4f, lookH = 2.6f },
        new Shot("boss_frost", "d_frost", 5.5f, "boss", "boss") { a0 = 20f, a1 = -40f, r = 13f, h = 2f, lookH = 3.6f },
        new Shot("boss_tomb", "d_tomb", 5.5f, "boss", "boss") { a0 = -30f, a1 = 25f, r = 9f, h = 1.8f, lookH = 2.6f },
        new Shot("abyss", "abyss", 5f, "track", "run"),
        new Shot("throne", "raid", 7f, "boss", "boss") { a0 = 200f, a1 = 300f, r = 12f, h = 2.2f, lookH = 3f },
        new Shot("hero", "meadow", 4.5f, "portrait", "idle") { a0 = -30f, a1 = 30f, r = 3.2f, h = 1.55f, tod = 0.4f },
    };
    public static Shot[] Artisan =
    {
        new Shot("dawn", "meadow", 6f, "descend", "idle") { tod = 0.27f },
        new Shot("crowd", "meadow", 6f, "crowd", "idle") { a0 = 200f, a1 = 260f, r = 15f, h = 7f },
        new Shot("forge", "meadow", 5f, "work", "craft") { kind = "anvil", a0 = -35f, a1 = 25f },
        new Shot("furnace", "meadow", 4.5f, "work", "craft") { kind = "furnace", a0 = 30f, a1 = -20f },
        new Shot("kitchen", "meadow", 4.5f, "work", "craft") { kind = "fire|oven", a0 = -30f, a1 = 20f },
        new Shot("loom", "meadow", 4f, "work", "craft") { kind = "loom", a0 = 20f, a1 = -25f },
        new Shot("alchemy", "meadow", 4f, "work", "craft") { kind = "brew", a0 = -25f, a1 = 25f },
        new Shot("jewel", "meadow", 4f, "work", "craft") { kind = "jewel", a0 = 25f, a1 = -20f },
        new Shot("mine", "meadow", 5f, "work", "gather") { kind = "mine", a0 = -40f, a1 = 30f },
        new Shot("chop", "meadow", 4.5f, "work", "gather") { kind = "chop", a0 = 40f, a1 = -20f },
        new Shot("herbs", "silkwood", 4.5f, "work", "gather") { kind = "herb", a0 = -30f, a1 = 30f },
        new Shot("fish", "tide", 6f, "work", "gather") { kind = "fish", a0 = -30f, a1 = 20f, tod = 0.47f },
        new Shot("homestead", "homestead", 5f, "crowd", "idle") { a0 = 0f, a1 = 60f, r = 14f, h = 7f },
        new Shot("market", "hc_city", 5f, "crowd", "idle") { a0 = 40f, a1 = 100f, r = 14f, h = 6f },
        new Shot("ride", "kingsroad", 4.5f, "ride", "ride"),
        new Shot("hero", "meadow", 4.5f, "portrait", "idle") { a0 = 30f, a1 = -30f, r = 3.2f, h = 1.55f, tod = 0.4f },
    };
    public static string Reel = "classic";
    static Shot[] Pick() { return Reel == "adventure" ? Adventure : Reel == "artisan" ? Artisan : List; }

    // the first trailer, in order
    public static Shot[] List =
    {
        new Shot("dawn", "meadow", 5f, "descend", "idle"),
        new Shot("road", "meadow", 4f, "track", "run"),
        new Shot("wings", "meadow", 4.5f, "behind", "run"),
                new Shot("fight", "meadow", 5f, "orbit", "fight") { a0 = -40f, a1 = 50f, r = 7f, h = 2.6f },
        new Shot("sea", "tide", 5f, "vista", "idle") { a0 = 150f, a1 = 205f },
        new Shot("ride", "sands", 3.5f, "ride", "ride"),
        new Shot("lava", "ember", 4.5f, "vista", "run") { a0 = -25f, a1 = 15f },
        new Shot("ember_fight", "ember", 4f, "orbit", "fight") { a0 = 160f, a1 = 220f, r = 6.5f, h = 2.2f },
                new Shot("city", "hc_city", 4f, "track", "run"),
        new Shot("depths", "d_molten", 4.5f, "follow", "run"),
        new Shot("depths_fight", "d_molten", 4f, "orbit", "fight") { a0 = 30f, a1 = 100f, r = 6f, h = 2.4f },
        new Shot("throne", "raid", 6f, "orbit", "fight") { a0 = 200f, a1 = 290f, r = 8f, h = 3.5f },
        new Shot("hero", "meadow", 4.5f, "portrait", "idle") { a0 = -30f, a1 = 30f, r = 3.2f, h = 1.55f },
    };
    public static int W = 1920, H = 1080; public const int Fps = 30;
    public static string Only;   // just this shot (by name), for a retake
    public static bool Busy { get { return busy; } }
    static bool busy;

    Camera cam; RenderTexture rt; Texture2D grab; string dir;

    public static void Begin(string root)
    {
        if (busy) return;
        var go = new GameObject("Trailer"); DontDestroyOnLoad(go);
        var t = go.AddComponent<AHTrailer>(); t.dir = root; busy = true;
        t.StartCoroutine(t.Run());
    }

    IEnumerator Run()
    {
        var cg = new GameObject("TrailerCam"); cg.transform.SetParent(transform, false);
        cam = cg.AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 42f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600f;
        var ad = cg.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ad.renderPostProcessing = true; ad.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        rt = new RenderTexture(W, H, 24); rt.antiAliasing = 4; grab = new Texture2D(W, H, TextureFormat.RGBA32, false); AHBossIntro.Suppress = true;
        // spring in every land for the film (blossom on the air, green fields; the frozen lands keep their snow), and the
        // other travellers keep a step back from the hero so nobody walks across the camera
        string wasSeason = AHSeason.Force; AHSeason.Force = "spring"; AHBots.KeepClear = true; AHNetAvatar.FaceCam = cam;
        if (AHGame.I != null) AHSeason.Rebuild(AHGame.I);
        int n = 0;
        foreach (var s in Pick())
        {
            n++;
            if (Only != null && System.Array.IndexOf(Only.Split(','), s.name) < 0) continue;   // only.txt: "fight,lava" films just those
            // get there and let the land finish building
            var g = AHGame.I;
            if (AHGame.AreaId != s.area && g != null)
            {
                var ta = Resources.Load<TextAsset>("AH/Areas/" + s.area);
                if (ta == null) { Debug.LogWarning("trailer: no area " + s.area); continue; }
                var d = JsonUtility.FromJson<AHWorldData>(ta.text);
                g.Travel(s.area, d.spawn.x, d.spawn.z, 0f);
                float t0 = Time.realtimeSinceStartup;
                while (AHGame.AreaId != s.area && Time.realtimeSinceStartup - t0 < 60f) yield return null;
            }
            yield return new WaitForSecondsRealtime(9f);
            g = AHGame.I; if (g == null || g.player == null) continue;
            g.SetTimeOfDay(s.tod);   // filmed by day unless the shot asks for dusk (a shot taken late in a session came out in the dark)
            string sd = Path.Combine(dir, n.ToString("00") + "_" + s.name); Directory.CreateDirectory(sd);
            foreach (var f in Directory.GetFiles(sd, "*.jpg")) File.Delete(f);
            foreach (var f in Directory.GetFiles(sd, "*.mp4")) File.Delete(f);
            yield return Film(g, s, sd);
            Debug.Log("Ashen Hollow: trailer shot " + s.name + " filmed");
        }
        AHInput.TestMove = Vector2.zero; Time.captureFramerate = 0;
        Debug.Log("Ashen Hollow: trailer frames saved to " + Path.GetFullPath(dir));
        AHSeason.Force = wasSeason; AHBots.KeepClear = false; AHNetAvatar.FaceCam = null; if (AHGame.I != null) AHSeason.Rebuild(AHGame.I);
        busy = false; AHBossIntro.Suppress = false; Destroy(rt); Destroy(gameObject);
    }

    public static string RideMount = "goldsteed";
    IEnumerator Film(AHGame g, Shot s, string sd)
    {
        var p = g.player; int frames = Mathf.RoundToInt(s.secs * Fps);
        AHMob foe = null;
        if (s.act == "fight")
        {
            // the nearest living enemy; the hero is put a few steps from it, facing it
            // out in the wild if there is anything there (not among the stalls and anvils of a town square)
            float best = 400f;
            System.Func<Vector3, int> walls = c => { int k = 0; for (int i = 0; i < 12; i++) { float a = i * 0.5236f; if (g.Blocked(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 7f, 0.4f)) k++; } return k; };
            foreach (var m in g.mobs) { if (m == null || m.dead || g.InTown(m.transform.position) || m.type == null || m.type.elite) continue; float dd = Vector3.Distance(m.transform.position, p.transform.position); if (dd < 25f) continue; if (walls(m.transform.position) > 1) continue; if (dd < best) { best = dd; foe = m; } }
            if (foe == null) foreach (var m in g.mobs) { if (m == null || m.dead) continue; float dd = Vector3.Distance(m.transform.position, p.transform.position); if (dd < best) { best = dd; foe = m; } }
            if (foe != null)
            {
                Vector3 to = foe.transform.position - p.transform.position; to.y = 0f; if (to.sqrMagnitude < 0.01f) to = Vector3.forward;
                Vector3 at = g.Resolve(foe.transform.position - to.normalized * 3.5f, 0.4f); at.y = p.transform.position.y;
                p.transform.position = at; p.transform.rotation = Quaternion.LookRotation(to.normalized); p.target = foe;
            }
        }
        if (s.act == "boss")
        {
            // the land's mightiest beast (a dungeon's or the raid's boss): the hero squares up to it a few strides away
            float most = 0f;
            foreach (var m in g.mobs) { if (m == null || m.dead || m.type == null) continue; if (m.type.hp > most) { most = m.type.hp; foe = m; } }
            if (foe != null)
            {
                Vector3 fp = foe.transform.position, back = p.transform.position - fp; back.y = 0f; if (back.sqrMagnitude < 0.01f) back = Vector3.back;
                Vector3 at = g.Resolve(fp + back.normalized * (4.5f + foe.type.radius), 0.4f); at.y = p.transform.position.y;
                p.transform.position = at; Vector3 to = fp - at; to.y = 0f; p.transform.rotation = Quaternion.LookRotation(to.normalized); p.target = foe;
                yield return new WaitForSecondsRealtime(1.5f);   // it turns on the hero
            }
        }
        // dark halls (dungeons, the raid): a film light on the boss and a soft one on the hero, so both read on screen
        var lights = new System.Collections.Generic.List<GameObject>();
        if (s.act == "boss" || s.area.StartsWith("d_") || s.area == "raid")
        {
            System.Func<Vector3, Color, float, float, GameObject> lamp = (at, c, inten, range) => { var lg = new GameObject("FilmLight"); lg.transform.position = at; var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.intensity = inten; l.range = range; l.shadows = LightShadows.None; lights.Add(lg); return lg; };
            Vector3 hp0 = p.transform.position, bp = foe != null ? foe.transform.position : hp0 + p.transform.forward * 5f, mid = (hp0 + bp) * 0.5f;
            lamp(mid + Vector3.up * 7f + (hp0 - bp).normalized * 3f, new Color(1f, 0.78f, 0.55f), 6f, 30f);
            lamp(hp0 + Vector3.up * 2.5f - (bp - hp0).normalized * 2f, new Color(0.6f, 0.75f, 1f), 2.5f, 10f);
            lamp(bp + Vector3.up * 4f - (hp0 - bp).normalized * 4f, new Color(1f, 0.45f, 0.25f), 4f, 16f);   // a rim behind the boss
        }
        AHSpot spot = null;
        if (s.act == "craft" || s.act == "gather")
        {
            // the nearest station (or node) of that kind; the hero steps up to it and gets to work
            float best = float.MaxValue; var kinds = (s.kind ?? "").Split('|');
            foreach (var sp in AHGather.Spots)
            {
                if (sp == null || sp.temp || System.Array.IndexOf(kinds, sp.kind) < 0 || sp.until > Time.time) continue;
                if (s.act == "gather" && sp.kind != "fish" && !AHGather.CanDo(p, sp, false)) continue;
                float dd = (sp.pos - p.transform.position).sqrMagnitude; if (dd < best) { best = dd; spot = sp; }
            }
            if (spot != null)
            {
                Vector3 d = p.transform.position - spot.pos; d.y = 0f; if (d.sqrMagnitude < 0.01f) d = Vector3.back;
                float r = Mathf.Max(0.9f, (spot.reach > 0f ? spot.reach : 1.4f) * 0.7f);
                Vector3 at = g.Resolve(spot.pos + d.normalized * r, 0.4f); at.y = p.transform.position.y;
                p.transform.position = at; Vector3 to = spot.pos - at; to.y = 0f; p.transform.rotation = Quaternion.LookRotation(to.normalized);
                yield return new WaitForSecondsRealtime(2.5f);   // the roof lifts and the room settles
                if (s.act == "gather") AHGather.Start(p, spot);
                else p.BeginWork(spot.pos, spot.kind == "anvil" || spot.kind == "furnace" || spot.kind == "jewel" ? "Work_Hammer|Interact" : spot.kind == "fire" || spot.kind == "oven" ? "Work_Cook|Interact" : "Interact");
                yield return new WaitForSecondsRealtime(0.6f);
            }
            else Debug.LogWarning("trailer: no " + s.kind + " here for " + s.name);
        }
        // on a mount for a ride shot (and off it again after)
        bool rode = false; string wasMount = p.mountSel;
        if (s.act == "ride")
        {
            // on the golden steed (a flying phoenix leaves its rider out of the frame), standing a moment first so the
            // rider settles into the saddle
            if (p.mounted) AHComp.Dismount(g, true);
            if (!p.mounts.Contains(RideMount)) p.mounts.Add(RideMount);
            p.mountSel = RideMount; AHComp.Mount(g); rode = p.mounted;
            yield return new WaitForSecondsRealtime(2.5f);
        }
        if (s.act != "ride" && p.mounted) AHComp.Dismount(g, true);
        Vector3 fwd = p.transform.forward; fwd.y = 0f; fwd.Normalize();
        Vector3 start = p.transform.position;
        // where the camera is at a moment of the shot (off: degrees added to a circling camera's sweep)
        void Frame(float u, float e, float off, out Vector3 pos, out Vector3 look)
        {
            Vector3 h = p.transform.position; look = h + Vector3.up * 1.2f;
                Vector3 side = Vector3.Cross(Vector3.up, fwd);
                switch (s.cam)
                {
                    case "descend": pos = Vector3.Lerp(h - fwd * 45f + Vector3.up * 32f + side * 10f, h - fwd * 6.5f + Vector3.up * 2.6f + side * 2f, e); look = Vector3.Lerp(h + fwd * 12f, h + Vector3.up * 1.3f, e); break;
                    case "track": pos = h + side * 4.5f + Vector3.up * 1.7f - fwd * (1.5f - u * 1.5f); look = h + fwd * 2.5f + Vector3.up * 1.2f; break;
                    case "ride": pos = h + side * 7.5f + Vector3.up * 2.6f + fwd * (2.5f - u * 2f); look = h + Vector3.up * 1.4f + fwd * 1.2f; break;   // a rider from the side, the whole mount in view
                    case "behind": pos = h - fwd * (4.2f - u * 0.8f) + Vector3.up * 2.1f + side * (1.2f - u * 2.4f); look = h + fwd * 3f + Vector3.up * 1.4f; break;   // the wings and the back of the gear
                    case "crowd":
                    {   // high and wide over the busy square, turning slowly
                        float a = (Mathf.Lerp(s.a0, s.a1, e) + off) * Mathf.Deg2Rad; Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        pos = h + dir * s.r + Vector3.up * s.h; look = h - dir * 4f + Vector3.up * 1f; break;
                    }
                    case "boss":
                    {   // low, looking up at the boss over the hero's shoulder as the camera circles
                        Vector3 fp = foe != null ? foe.transform.position : h + fwd * 5f;
                        Vector3 c = Vector3.Lerp(h, fp, 0.45f); float a = (Mathf.Lerp(s.a0, s.a1, e) + off) * Mathf.Deg2Rad;
                        Vector3 ax = (h - fp); ax.y = 0f; ax = ax.sqrMagnitude > 0.01f ? ax.normalized : -fwd; Vector3 sx = Vector3.Cross(Vector3.up, ax);
                        pos = c + (ax * Mathf.Cos(a) + sx * Mathf.Sin(a)) * s.r + Vector3.up * s.h; look = Vector3.Lerp(c, fp, 0.35f) + Vector3.up * s.lookH; break;
                    }
                    case "work":
                    {   // close beside the hero at the station, drifting round
                        Vector3 sp2 = spot != null ? spot.pos : h + fwd * 1.5f; Vector3 ax = h - sp2; ax.y = 0f; ax = ax.sqrMagnitude > 0.01f ? ax.normalized : -fwd;
                        Vector3 sx = Vector3.Cross(Vector3.up, ax); float a = (Mathf.Lerp(s.a0, s.a1, e) + off) * Mathf.Deg2Rad;
                        Vector3 c = Vector3.Lerp(h, sp2, 0.4f);
                        // from the front and side (the hero's face, hands and the work in view, not the back and its wings)
                        Vector3 d0 = (sx * 0.8f - ax * 0.6f).normalized, d1 = Vector3.Cross(Vector3.up, d0);
                        pos = c + (d0 * Mathf.Cos(a) + d1 * Mathf.Sin(a)) * 3.6f + Vector3.up * 1.6f; look = c + Vector3.up * 1.1f; break;
                    }
                    case "follow": pos = h - fwd * 5.5f + Vector3.up * 2.4f + side * 0.8f; look = h + fwd * 4f + Vector3.up * 1.3f; break;
                    case "wide": { float a = (Mathf.Lerp(s.a0, s.a1, e) + off) * Mathf.Deg2Rad; pos = h + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * s.r + Vector3.up * s.h; look = h + Vector3.up * 2f; break; }
                    case "vista":
                    {   // from just behind the hero, out over the land, turning slowly
                        float a = (Mathf.Lerp(s.a0, s.a1, e) + off) * Mathf.Deg2Rad; Vector3 dir = fwd * Mathf.Cos(a) + side * Mathf.Sin(a);
                        pos = h - dir * 6.5f + Vector3.up * 2.3f + Vector3.Cross(Vector3.up, dir) * 2.6f; look = h + dir * 22f + Vector3.up * 3.2f; break;
                    }
                    case "portrait": { float a = (Mathf.Lerp(s.a0, s.a1, e) + off) * Mathf.Deg2Rad; Vector3 face = p.transform.forward; face.y = 0f; face.Normalize(); Vector3 fs = Vector3.Cross(Vector3.up, face); pos = h + (face * Mathf.Cos(a) + fs * Mathf.Sin(a)) * s.r + Vector3.up * s.h; look = h + Vector3.up * 1.35f; break; }
                    default:
                    {   // orbit round the fight: the hero and the foe both in the picture, whatever way they turn
                        Vector3 fp = foe != null ? foe.transform.position : h + fwd * 3f;
                        Vector3 c = Vector3.Lerp(h, fp, 0.45f); float apart = (fp - h).magnitude;
                        Vector3 ax = fp - h; ax.y = 0f; ax = ax.sqrMagnitude > 0.01f ? ax.normalized : fwd; Vector3 sx = Vector3.Cross(Vector3.up, ax);
                        float a = (Mathf.Lerp(s.a0, s.a1, e) + off) * Mathf.Deg2Rad, rr = Mathf.Max(s.r, apart * 1.3f);
                        // seen from the side of the pair (90 degrees off their line), sweeping round
                        pos = c + (sx * Mathf.Cos(a) + ax * Mathf.Sin(a)) * rr + Vector3.up * s.h; look = c + Vector3.up * s.lookH; break;
                    }
                }
        }
        // what stands in the way: props near the hero (not the hero, the foe, other heroes, or the hall itself)
        var props = new System.Collections.Generic.List<Bounds>();
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
            var b = r.bounds; if ((b.center - p.transform.position).sqrMagnitude > 900f) continue;
            float sz = b.size.magnitude; if (sz < 0.6f || sz > 16f) continue;
            if (r.transform.IsChildOf(p.transform) || (foe != null && r.transform.IsChildOf(foe.transform)) || r.GetComponentInParent<AHNetAvatar>() != null || r.GetComponentInParent<Canvas>() != null) continue;
            if (b.Contains(p.transform.position + Vector3.up)) continue;
            props.Add(b);
        }
        float Blocked(Vector3 pos, Vector3 look)
        {
            Vector3 d = pos - look; float len = d.magnitude; if (len < 0.01f) return len; var ray = new Ray(look, d / len); float near = len;
            foreach (var b in props) { float t; if (b.IntersectRay(ray, out t) && t > 0.9f && t < near) { if (!b.Contains(look)) near = t; } }
            return near;
        }
        // a circling camera: the sweep turned so that the least is in the way
        float camOff = 0f;
        if (s.cam == "boss" || s.cam == "work" || s.cam == "orbit" || s.cam == "portrait" || s.cam == "crowd" || (s.cam != "descend" && s.cam != "track" && s.cam != "ride" && s.cam != "behind" && s.cam != "follow" && s.cam != "vista" && s.cam != "crowd" && s.cam != "wide"))
        {
            float bestScore = float.MaxValue;
            foreach (float off in new[] { 0f, 40f, -40f, 80f, -80f, 120f, -120f, 160f, -160f })
            {
                float score = Mathf.Abs(off) * 0.004f;
                for (int k = 0; k <= 4; k++) { float uu = k / 4f; Vector3 ps, lk; Frame(uu, uu * uu * (3f - 2f * uu), off, out ps, out lk); float full = (ps - lk).magnitude, free = Blocked(ps, lk); score += (full - free) / Mathf.Max(0.1f, full); }
                if (score < bestScore - 0.01f) { bestScore = score; camOff = off; }
            }
            if (camOff != 0f) Debug.Log("Ashen Hollow: trailer shot " + s.name + " turned " + camOff + " degrees for a clear view");
        }
        float pull = 1f;
        Time.captureFramerate = Fps;
        var vattr = new UnityEditor.Media.VideoTrackAttributes { frameRate = new UnityEditor.Media.MediaRational(Fps), width = (uint)W, height = (uint)H, includeAlpha = false, bitRateMode = UnityEditor.VideoBitrateMode.High };
        var enc = new UnityEditor.Media.MediaEncoder(Path.Combine(sd, s.name + ".mp4"), vattr);
        try {
        for (int f = 0; f < frames; f++)
        {
            float u = frames > 1 ? f / (float)(frames - 1) : 0f, e = u * u * (3f - 2f * u);
            p.hp = p.maxHp; p.mana = p.maxMana; p.dead = false;
            // what the hero does
            Vector3 want = Vector3.zero;
            if (s.act == "run" || s.act == "ride") want = fwd;
            else if ((s.act == "fight" || s.act == "boss") && foe != null)
            {
                if (foe.dead && s.act == "boss") { foe.hp = foe.type.hp; }
                if (foe.dead) { foe = null; foreach (var m in g.mobs) if (m != null && !m.dead && Vector3.Distance(m.transform.position, p.transform.position) < 25f) { foe = m; p.target = m; break; } }
                if (foe != null)
                {
                    Vector3 to = foe.transform.position - p.transform.position; to.y = 0f;
                    if (to.magnitude > 3f + (s.act == "boss" ? foe.type.radius : 0f)) want = to.normalized;
                    if (s.act == "boss" && foe.hp < foe.type.hp * 0.35f) foe.hp = foe.type.hp * 0.8f;   // a boss never falls on camera
                    if (f % 24 == 0) p.Cast((f / 24) % Mathf.Max(1, Mathf.Min(4, p.Spells.Length)));
                }
            }
            if (spot != null && s.act == "gather" && !AHGather.Busy && f % 15 == 0) AHGather.Start(p, spot);   // one more swing
            if (want != Vector3.zero) { Vector3 cf = g.CamForward(), cr = g.CamRight(); AHInput.TestMove = new Vector2(Vector3.Dot(want, cr), Vector3.Dot(want, cf)); }
            else AHInput.TestMove = Vector2.zero;
            yield return new WaitForEndOfFrame();
            // the camera (pulled in front of anything that would stand between it and the hero)
            Vector3 pos, look; Frame(u, e, camOff, out pos, out look);
            { float full = (pos - look).magnitude, free = Blocked(pos, look); float want2 = full > 0.01f ? Mathf.Clamp01((free - 0.35f) / full) : 1f; pull = want2 < pull ? want2 : Mathf.MoveTowards(pull, want2, 0.04f); pos = look + (pos - look) * Mathf.Max(0.25f, pull); }
            cam.transform.position = pos; cam.transform.LookAt(look);
            if (g.cam != null)
            {   // the game camera's own look (its post-processing, volumes and brightness), only placed elsewhere
                cam.CopyFrom(g.cam); cam.fieldOfView = 42f; cam.nearClipPlane = 0.1f; cam.farClipPlane = Mathf.Max(600f, g.cam.farClipPlane);
                var gd = g.cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); var td = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (gd != null && td != null) { td.renderPostProcessing = true; td.volumeLayerMask = gd.volumeLayerMask; td.volumeTrigger = gd.volumeTrigger != null ? gd.volumeTrigger : g.cam.transform; }
                cam.transform.position = pos; cam.transform.LookAt(look);
            }
            cam.enabled = false; cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt; grab.ReadPixels(new Rect(0, 0, W, H), 0, 0); grab.Apply(false); RenderTexture.active = null;
            enc.AddFrame(grab);
            if (f % 30 == 15) File.WriteAllBytes(Path.Combine(sd, "peek_" + (f / 30).ToString("00") + ".jpg"), grab.EncodeToJPG(80));   // a still a second, to check the shot
        }
        } finally { enc.Dispose(); }
        Time.captureFramerate = 0; AHInput.TestMove = Vector2.zero;
        if (spot != null) AHGather.Cancel();
        foreach (var lg in lights) Destroy(lg);
        if (rode && p.mounted) AHComp.Dismount(g, true);
        if (s.act == "ride") p.mountSel = wasMount;
        p.transform.position = start;
    }
}
#endif
