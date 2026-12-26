// Ashen Hollow (editor): commands from a file, so tests can be started without clicking through the long menu.
// Put HeroShots/cmd.txt next to the Assets folder with one command per line; the editor runs them once and deletes
// the file, and writes HeroShots/cmd_done.txt (what ran, and any error):
//   play                     - enter play mode
//   stop                     - leave play mode
//   hero <n>                 - on the hero select screen, play the n-th saved hero (0 = the first)
//   menu Ashen Hollow/...    - run any menu item by its path
//   check                    - Ashen Hollow > Test: Round Check
//   travel <area id>         - go to a land
//   time <0..1>              - time of day (0.3 day, 0.8 night)
//   refresh                  - reimport changed files (scripts compile after)
//   wait <seconds>           - hold the rest of the list (play mode loading, a land loading...)
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class AHRemote
{
    static double next;
    static AHRemote()
    {
        EditorApplication.update -= Poll; EditorApplication.update += Poll;
        // the queue outlives the script reload that entering play mode brings (SessionState lasts the editor session)
        string q = SessionState.GetString("ah_remote_q", ""); foreach (var l in q.Split('\n')) if (l.Trim().Length > 0) queue.Enqueue(l.Trim());
        log.Append(SessionState.GetString("ah_remote_log", ""));
        waitUntil = EditorApplication.timeSinceStartup + Mathf.Max(0f, SessionState.GetFloat("ah_remote_wait", 0f));
    }
    static void Keep()
    {
        SessionState.SetString("ah_remote_q", string.Join("\n", queue.ToArray()));
        SessionState.SetString("ah_remote_log", log.ToString());
        SessionState.SetFloat("ah_remote_wait", (float)(waitUntil - EditorApplication.timeSinceStartup));
    }
    static string Dir { get { return Path.Combine(Application.dataPath, "../HeroShots"); } }

    static readonly System.Collections.Generic.Queue<string> queue = new System.Collections.Generic.Queue<string>();
    static readonly StringBuilder log = new StringBuilder();
    static double waitUntil;
    static void Poll()
    {
        double now = EditorApplication.timeSinceStartup;
        // the queue: one command per tick, "wait s" holds it (the queue lives in the editor, through entering play mode)
        if (queue.Count > 0 && now >= waitUntil && queue.Peek() == "waittrailer" && AHTrailer.Busy) waitUntil = now + 2.0;   // held while the trailer films
        else if (queue.Count > 0 && now >= waitUntil && !EditorApplication.isCompiling)
        {
            string l = queue.Dequeue();
            if (l.StartsWith("wait ")) { double s; double.TryParse(l.Substring(5), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out s); waitUntil = now + s; log.AppendLine(l); }
            else { try { log.AppendLine(l + " -> " + Run(l)); } catch (System.Exception e) { log.AppendLine(l + " -> ERROR " + e.Message); } }
            Write(); Keep();
        }
        if (now < next) return;
        next = now + 1.0;
        string f = Path.Combine(Dir, "cmd.txt");
        if (!File.Exists(f)) return;
        string[] lines; try { lines = File.ReadAllLines(f); File.Delete(f); } catch { return; }
        log.Length = 0; log.AppendLine(System.DateTime.Now.ToString("HH:mm:ss"));
        foreach (var raw in lines) { string l = raw.Trim(); if (l.Length > 0 && !l.StartsWith("#")) queue.Enqueue(l); }
        Write(); Keep();
    }
    static void Write() { try { Directory.CreateDirectory(Dir); File.WriteAllText(Path.Combine(Dir, "cmd_done.txt"), log.ToString() + (queue.Count > 0 ? "(" + queue.Count + " to go)\n" : "(done)\n")); } catch { } }

    static string Run(string l)
    {
        int sp = l.IndexOf(' '); string c = sp < 0 ? l : l.Substring(0, sp), a = sp < 0 ? "" : l.Substring(sp + 1).Trim();
        switch (c)
        {
            case "play": EditorApplication.isPlaying = true; return "ok";
            case "stop": EditorApplication.isPlaying = false; return "ok";
            case "refresh": AssetDatabase.Refresh(); return "ok";
            case "menu": return EditorApplication.ExecuteMenuItem(a) ? "ok" : "no such menu item";
            case "check": return EditorApplication.ExecuteMenuItem("Ashen Hollow/Test: Round Check") ? "ok" : "no menu";
            case "hero":
                {
                    if (!Application.isPlaying) return "not playing";
                    int n; int.TryParse(a, out n);
                    return AHUI.TestPlayHero(n) ? "ok" : "no hero select screen";
                }
            case "travel":
                {
                    var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing";
                    var ta = Resources.Load<TextAsset>("AH/Areas/" + a); if (ta == null) return "no such land";
                    var d = JsonUtility.FromJson<AHWorldData>(ta.text); g.Travel(a, d.spawn.x, d.spawn.z, 0f); return "ok";
                }
            case "time":
                {
                    var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing";
                    float t; float.TryParse(a, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t); g.SetTimeOfDay(t); return "ok";
                }
            case "snap":
                {
                    if (!Application.isPlaying) return "not playing";
                    Directory.CreateDirectory(Dir); ScreenCapture.CaptureScreenshot(Path.Combine(Dir, (a.Length > 0 ? a : "snap") + ".png")); return "ok";
                }
            case "aerial":
                {
                    // aerial <height> <back> <yaw>: the camera held over Hollow Meadow's town, looking at its middle
                    if (!Application.isPlaying || AHGame.I == null) return "not playing";
                    var f = a.Split(' '); float h = 70f, bk = 60f, yaw = 0f;
                    if (f.Length > 0) float.TryParse(f[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out h);
                    if (f.Length > 1) float.TryParse(f[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out bk);
                    if (f.Length > 2) float.TryParse(f[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out yaw);
                    Vector3 mid = AHHollow.Active && !(f.Length > 3 && f[3] == "hero") ? AHHollow.C : AHGame.I.player.transform.position;
                    AHGame.FreePos = mid + Quaternion.Euler(0f, yaw, 0f) * Vector3.back * bk + Vector3.up * h;
                    AHGame.FreeRot = Quaternion.LookRotation(mid - AHGame.FreePos); AHGame.FreeCam = true; return "ok";
                }
            case "freecam": AHGame.FreeCam = false; return "ok";
            case "beast":
                {
                    // beast <id>: that monster stood still 4 m in front of the hero, and the camera on it
                    var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing";
                    var f = a.Split(' '); string id = f[0];
                    foreach (var o in GameObject.FindObjectsByType<AHMob>(FindObjectsSortMode.None)) if (o.name.StartsWith("ShowBeast")) Object.Destroy(o.gameObject);
                    AHMobType t = null;
                    foreach (var ta in Resources.LoadAll<TextAsset>("AH/Areas"))
                    {
                        object d; try { d = AHJson.Parse(ta.text); } catch { continue; }
                        var mts = AHJson.A(d, "mobTypes"); if (mts == null) continue;
                        foreach (var o in mts) if (AHJson.S(o, "id") == id) { t = new AHMobType { id = id, name = AHJson.S(o, "name", id), model = AHJson.S(o, "model"), hp = 10, lvl = 1, radius = 0.5f }; break; }
                        if (t != null) break;
                    }
                    if (t == null) return "no such monster";
                    var p = g.player.transform; Vector3 fw = p.forward; fw.y = 0; fw.Normalize();
                    var m = AHMob.Create(g, t, p.position + fw * 4.5f); m.enabled = false; m.name = "ShowBeast " + id;
                    m.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0, 60f, 0) * -fw);
                    if (m.anim != null && m.anim.HasClips) { m.anim.Play("Idle", true); m.anim.Tick(0.5f); }
                    float h = Mathf.Max(1f, m.height); Vector3 cen = m.transform.position + Vector3.up * h * 0.5f;
                    AHGame.FreePos = cen - fw * (h * 2.2f + 1.2f) + Vector3.up * h * 0.5f + Vector3.Cross(Vector3.up, fw) * h * 0.6f; AHGame.FreeRot = Quaternion.LookRotation(cen - AHGame.FreePos); AHGame.FreeCam = true;
                    return "ok";
                }
            case "show":
                {
                    // show <building id> [in]: the camera on a building's front (or, with the hero inside, over its room)
                    var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing";
                    var f = a.Split(' '); var hall = AHHollow.Halls.Find(x => x.id == f[0]); if (hall == null) return "no such building";
                    if (f.Length > 1 && f[1] == "in")
                    {
                        Vector3 to = hall.At(0f, hall.d * 0.35f); to.y = g.player.transform.position.y; g.player.transform.position = to;
                        AHGame.FreePos = hall.At(0f, -2.2f) + Vector3.up * 7.5f; AHGame.FreeRot = Quaternion.LookRotation(hall.At(0f, hall.d * 0.62f) - AHGame.FreePos);
                    }
                    else
                    {
                        Vector3 to = hall.Door; to.y = g.player.transform.position.y; g.player.transform.position = to;
                        AHGame.FreePos = hall.At(hall.w * 0.18f, -5.2f) + Vector3.up * 3.6f; AHGame.FreeRot = Quaternion.LookRotation(hall.At(0f, 1f) + Vector3.up * 2.2f - AHGame.FreePos);
                    }
                    AHGame.FreeCam = true; return "ok";
                }
            case "gateview":
                {
                    int n; int.TryParse(a, out n); Vector3 eye, at; if (!AHHollow.GateView(n, out eye, out at)) return "no such gate";
                    AHGame.FreePos = eye; AHGame.FreeRot = Quaternion.LookRotation(at - eye); AHGame.FreeCam = true; return "ok";
                }
            case "roadlamp":
                {
                    int n; int.TryParse(a, out n); if (n >= AHHollow.RoadLampsAt.Count) return "only " + AHHollow.RoadLampsAt.Count + " road lamps";
                    Vector3 lp = AHHollow.RoadLampsAt[n], d = lp - AHHollow.C; d.y = 0; d.Normalize();
                    AHGame.FreePos = lp + d * 9f + Vector3.up * 5f + Vector3.Cross(Vector3.up, d) * 4f; AHGame.FreeRot = Quaternion.LookRotation(lp + Vector3.up - AHGame.FreePos); AHGame.FreeCam = true; return "ok";
                }
            case "go":
                {
                    // go <building id> [in]: the hero to a building's door (or inside it)
                    var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing";
                    var f = a.Split(' '); var hall = AHHollow.Halls.Find(x => x.id == f[0]); if (hall == null) return "no such building";
                    bool inside = f.Length > 1 && f[1] == "in";
                    Vector3 to = inside ? hall.At(0f, hall.d * 0.3f) : hall.Door - hall.b * 3f; to.y = g.player.transform.position.y;
                    g.player.transform.position = to; g.camYaw = Quaternion.LookRotation(hall.b).eulerAngles.y; AHGame.FreeCam = false;
                    return "ok";
                }
            case "doors":
                {
                    // doors: walk the line from in front of each building's door to its middle; say what stops you
                    var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing";
                    var sb = new StringBuilder();
                    foreach (var h in AHHollow.Halls)
                    {
                        string hit = null;
                        for (float z = -1.5f; z <= h.d * 0.5f && hit == null; z += 0.25f)
                        {
                            Vector3 q = h.At(0f, z); string w = g.WhyBlocked(q, 0.35f);
                            if (w != null)
                            {
                                hit = "z=" + z.ToString("0.00") + " " + w;
                                for (float x = -0.5f; x <= 0.51f; x += 0.5f) for (float zz = z - 0.5f; zz <= z + 1.01f; zz += 0.5f) hit += "\n      (" + x + "," + zz.ToString("0.00") + ") " + AHSolidGrid.Who(h.At(x, zz));
                                if (false) foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                                {
                                    var b = mr.bounds; if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                                    if (q.x > b.min.x - 0.4f && q.x < b.max.x + 0.4f && q.z > b.min.z - 0.4f && q.z < b.max.z + 0.4f && b.min.y < q.y + 1.7f && b.max.y > q.y + 0.5f && b.size.magnitude < 30f)
                                    { var t = mr.transform; string path = t.name; for (var pa = t.parent; pa != null; pa = pa.parent) path = pa.name + "/" + path; hit += " | " + path; }
                                }
                            }
                        }
                        sb.Append("\n  " + h.id + ": " + (hit ?? "open"));
                    }
                    return sb.ToString();
                }
            case "trailer":
                {
                    // trailer <adventure|artisan> [shot,shot]: film that reel (or just those shots of it)
                    if (!Application.isPlaying || AHGame.I == null) return "not playing";
                    if (AHTrailer.Busy) return "busy";
                    var f = a.Split(' '); AHTrailer.Reel = f[0]; AHTrailer.Only = f.Length > 1 ? f[1] : null;
                    string dir = System.IO.Path.Combine(Application.dataPath, "../HeroShots/trailer_" + f[0]); System.IO.Directory.CreateDirectory(dir);
                    AHTrailer.Begin(dir); return "filming " + f[0];
                }
            case "waittrailer":
                {
                    // waittrailer: hold the queue until the filming is done
                    return AHTrailer.Busy ? "WAIT" : "done";
                }
            case "floors":
                {
                    // floors: flat slabs near the hero that stand above the ground (feet would sink into them)
                    var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing";
                    var pp = g.player.transform.position; var sb = new StringBuilder(); int n = 0;
                    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                    {
                        if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue; var b = mr.bounds;
                        if ((new Vector2(b.center.x - pp.x, b.center.z - pp.z)).magnitude > 40f) continue;
                        if (b.max.y < 0.03f || b.max.y > 0.6f || b.size.y > 0.7f || b.size.x < 1.2f || b.size.z < 1.2f) continue;
                        var t = mr.transform; string path = t.name; for (var pa = t.parent; pa != null; pa = pa.parent) path = pa.name + "/" + path;
                        sb.Append("\n  top " + b.max.y.ToString("0.00") + " size " + b.size.x.ToString("0.0") + "x" + b.size.z.ToString("0.0") + " " + path); if (++n > 40) break;
                    }
                    return n + " slabs" + sb;
                }
            case "roadcheck":
                {
                    // roadcheck: things standing on the roads of this land
                    var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing";
                    var sb = new StringBuilder(); int n = 0;
                    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                    {
                        if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue; var b = mr.bounds;
                        if (b.size.y < 0.5f || Mathf.Max(b.size.x, b.size.z) > 20f || b.min.y > 1f) continue;
                        Vector3 cc = b.center; cc.y = 0f;
                        if (!AHNav.IsDirt(g, cc)) continue;
                        int k = 0; foreach (var o in new[] { Vector3.zero, new Vector3(b.extents.x * 0.5f, 0, 0), new Vector3(-b.extents.x * 0.5f, 0, 0), new Vector3(0, 0, b.extents.z * 0.5f), new Vector3(0, 0, -b.extents.z * 0.5f) }) if (AHNav.IsDirt(g, cc + o)) k++;
                        if (k < 4) continue;
                        var t = mr.transform; string path = t.name; for (var pa = t.parent; pa != null && pa.parent != null; pa = pa.parent) path = pa.name + "/" + path;
                        sb.Append("\n  " + b.size.x.ToString("0.0") + "x" + b.size.y.ToString("0.0") + "x" + b.size.z.ToString("0.0") + " at " + cc.x.ToString("0") + "," + cc.z.ToString("0") + " " + path); if (++n > 60) break;
                    }
                    return n + " on roads" + sb;
                }
            case "say": { var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing"; AHChat.Say(g, a); var sb = new System.Text.StringBuilder(); for (int i = Mathf.Max(0, AHChat.Log.Count - 3); i < AHChat.Log.Count; i++) sb.Append(" | ").Append(AHChat.Log[i].text); return "ok" + sb; }
            case "pick": { var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing"; if (!g.ui.ChooseOpen) return "no choice open"; g.ui.PressChoose(int.Parse(a)); return "ok"; }
            case "yes": { var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing"; if (!g.ui.AskOpen) return "nothing asked"; g.ui.PressAsk(true); return "ok"; }
            case "hitfoe": { var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing"; foreach (var m in g.mobs) if (m != null && m.type.id == "duelfoe") { m.Hurt(int.Parse(a), g.player); return "ok hp " + m.hp; } return "no duel foe"; }
            case "duelinfo": return (AHDuel.Active ? "active" : "idle") + " fighting " + AHDuel.Fighting + " · " + AHDuel.Wins + "-" + AHDuel.Losses;
            case "gate":
                {
                    var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing";
                    AHSpot best = null; float bd = 1e9f;
                    foreach (var s in AHGather.Spots) if (s != null && s.kind == "gate" && s.gate != null && !string.IsNullOrEmpty(s.gate.dung) && (a.Length == 0 || s.gate.dung == a)) { float d = (s.pos - g.player.transform.position).sqrMagnitude; if (d < bd) { bd = d; best = s; } }
                    if (best == null) return "no dungeon gate here";
                    return AHDungeonMode.Ask(g, best) ? "ok asked " + best.gate.dung : "no ask";
                }
            case "boss":
                {
                    var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing";
                    AHMob b = null; foreach (var m in g.mobs) if (m != null && !m.dead && !m.add && (b == null || m.type.hp > b.type.hp)) b = m;
                    if (b == null) return "no beast";
                    var dir = (g.player.transform.position - b.transform.position); dir.y = 0f; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
                    var to = b.transform.position + dir * (b.type.radius + 5f); to.y = 0f; g.player.transform.position = to;
                    g.camYaw = Quaternion.LookRotation(-dir).eulerAngles.y; AHGame.FreeCam = false; b.Engage();
                    if (a == "half") b.hp = b.type.hp * 0.45f;
                    return "ok " + b.type.name + " hp " + Mathf.RoundToInt(b.hp) + "/" + b.type.hp;
                }
            case "prologue": { var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing"; AHPrologue.Reset(); AHTraining.Visit(g); return "ok"; }
            case "stage": return AHPrologue.Info + " · training step " + AHTraining.Step;
            case "champ":
                {
                    // champ: the hero beside the nearest champion, facing it
                    var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing";
                    var m = AHChampions.Nearest(g.player.transform.position); if (m == null) return "no champion here";
                    var d = g.player.transform.position - m.transform.position; d.y = 0f; if (d.sqrMagnitude < 0.01f) d = Vector3.forward; d = d.normalized;
                    var to = m.transform.position + d * 7f; to.y = g.player.transform.position.y; g.player.transform.position = to;
                    g.camYaw = Quaternion.LookRotation(-d).eulerAngles.y; AHGame.FreeCam = false;
                    return "ok " + AHChampions.PowerOf(m) + " " + m.type.name + " (" + AHChampions.Count + " here)";
                }
            case "swing": { var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing"; AHPolish.Swing(g.player, a == "big"); return "ok"; }
            case "bots": return "travellers " + AHBots.Count + " · drawn " + Object.FindObjectsByType<AHNetAvatar>(FindObjectsSortMode.None).Length;
            case "town": AHTownLife.Test(a); return "ok";
            case "info": return a == "race" ? AHRace.Info : a == "area" ? AHGame.AreaId + (AHTownLife.I != null ? " (town life on)" : "") : "?";
            case "trash": return AssetDatabase.MoveAssetToTrash(a) ? "ok" : "could not trash " + a;
            case "view":
                {
                    // view <bell|plot|gate N|square>: the free camera framing it
                    var f = a.Split(' '); Vector3 eye = Vector3.zero, at = Vector3.zero;
                    if (f[0] == "bell" && AHHollow.BellAt != Vector3.zero) { at = AHHollow.BellAt + Vector3.up * 7f; Vector3 d = AHHollow.C - AHHollow.BellAt; d.y = 0; d.Normalize(); eye = AHHollow.BellAt + d * 16f + Vector3.Cross(Vector3.up, d) * 5f + Vector3.up * 5f; }
                    else if (f[0] == "plot" && AHHollow.Plot != null) { var h = AHHollow.Plot; at = h.At(0f, h.d * 0.5f) + Vector3.up * 1.5f; eye = h.At(0f, -9f) + h.r * 4f + Vector3.up * 6f; }
                    else if (f[0] == "gate") { int k = 0; if (f.Length > 1) int.TryParse(f[1], out k); if (k < AHHollow.Gates.Count) { var gt = AHHollow.Gates[k]; at = gt.at + Vector3.up * 3.5f; eye = gt.at - gt.dir * 15f + gt.tan * 4f + Vector3.up * 4f; } }
                    else if (f[0] == "road" && AHRoadEvents.At != Vector3.zero) { at = AHRoadEvents.At + Vector3.up * 1f; Vector3 pp = AHGame.I.player.transform.position; Vector3 d = pp - AHRoadEvents.At; d.y = 0f; d = d.sqrMagnitude > 0.1f ? d.normalized : Vector3.forward; eye = AHRoadEvents.At + d * 9f + Vector3.up * 4.5f; }
                    else if (f[0] == "arena") { at = AHKQ.Spot(AHGame.I, 0f, -60f); eye = AHKQ.Spot(AHGame.I, 0f, 420f) + Vector3.up * 9f; }
                    else if (f[0] == "hero") { var pt = AHGame.I.player.transform; at = pt.position + Vector3.up * (1.2f + AHGame.I.player.glideY); eye = at - pt.forward * 8f + Vector3.up * 3f + pt.right * 3f; }
                    else if (f[0] == "square") { at = AHHollow.C; eye = AHHollow.C + Vector3.up * 26f - (AHGame.I.W(0f, 1f) - AHGame.I.W(0f, 0f)).normalized * 20f; }
                    if (eye == Vector3.zero) return "nothing there";
                    AHGame.FreePos = eye; AHGame.FreeRot = Quaternion.LookRotation(at - eye); AHGame.FreeCam = true; return "ok";
                }
            case "spot":
                {
                    // spot <bell|plot|fountain|jobs|crier|gate N>: the hero a few steps from it, looking at it
                    var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing";
                    var f = a.Split(' '); Vector3 at = Vector3.zero; float back = 6f;
                    if (f[0] == "bell") { at = AHHollow.BellAt; back = 13f; }
                    else if (f[0] == "plot" && AHHollow.Plot != null) { at = AHHollow.Plot.At(0f, AHHollow.Plot.d * 0.5f); back = 11f; }
                    else if (f[0] == "fountain") at = AHHollow.FountainAt;
                    else if (f[0] == "jobs") { var jb = GameObject.Find("AH_JobsBoard"); if (jb != null) at = jb.transform.position; back = 4.5f; }
                    else if (f[0] == "crier") { var n = AHNpc.Find("Town crier Odo"); if (n != null) at = n.transform.position; back = 4f; }
                    else if (f[0] == "npc") { var n = AHNpc.Find(a.Substring(4)); if (n != null) at = n.transform.position; back = 3.5f; }
                    else if (f[0] == "gate") { int k = 0; if (f.Length > 1) int.TryParse(f[1], out k); if (k < AHHollow.Gates.Count) { var gt = AHHollow.Gates[k]; at = gt.at; back = 11f; } }
                    if (at == Vector3.zero) return "nothing there";
                    Vector3 d = AHHollow.C - at; d.y = 0f; if (d.sqrMagnitude < 0.01f) d = Vector3.forward; d.Normalize();
                    Vector3 to = at + d * back; to.y = g.player.transform.position.y;
                    g.player.transform.position = to; g.camYaw = Quaternion.LookRotation(-d).eulerAngles.y; AHGame.FreeCam = false;
                    return "ok";
                }
            case "look":
                {
                    var g = AHGame.I; if (!Application.isPlaying || g == null) return "not playing";
                    var f = a.Split(' '); float y, p, d;
                    if (f.Length > 0 && float.TryParse(f[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out y)) g.camYaw = y;
                    if (f.Length > 1 && float.TryParse(f[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out p)) g.camPitch = p;
                    if (f.Length > 2 && float.TryParse(f[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) g.camDistance = d;
                    return "ok";
                }
        }
        return "unknown command";
    }
}
