// Ashen Hollow: the cold open. A brand-new hero doesn't start with "walk to the light": they wake on Dawnrest Isle the
// night the sky burns. Ash spawn crawl out of the dark and the hero cuts through them (one blow each: it should feel
// mighty), then Cindermaw, the Ashen Wyrm, lands, roars and breathes fire, and everything goes white. They wake on the
// beach the next morning with Guide Elara over them, and the training begins with a reason: get strong enough to face
// it again. About a minute and a half, once per save; Artisans see the wyrm without the fight.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class AHPrologue
{
    const string Key = "ah_prologue";
    public static bool Seen { get { return AHPrefs.GetInt(Key, 0) == 1; } }
    public static bool Running { get { return stage > 0; } }
    public static string Rival { get { return AHLoc.T("Cindermaw, the Ashen Wyrm", "سِندرماو، التنين الرمادي"); } }

    static int stage; static float t, fade, fadeTo, breathT; static Vector3 home;
    static readonly List<AHMob> spawn = new List<AHMob>(); static AHMob wyrm;
    static Image veil; static GameObject veilGo; static float killsStart;

    public static string Hist = ""; static void H(string w) { Hist += w + "@" + Time.unscaledTime.ToString("0.0") + " "; }
    public static string Info { get { int a = 0; foreach (var m in spawn) if (m != null && !m.dead) a++; return "stage " + stage + " t " + t.ToString("0.0") + " spawn " + a + "/" + spawn.Count + " wyrm " + (wyrm != null) + " cine " + AHCine.Active + " intro " + AHBossIntro.Active + " ts " + Time.timeScale.ToString("0.00") + " seen " + Seen + " path " + (AHGame.I != null && AHGame.I.player != null ? AHGame.I.player.path : "?") + " | " + Hist; } }
    public static void Reset() { AHPrefs.DeleteKey(Key); }
    // every land load: start over cleanly (a load in the middle drops what was spawned with the old scene)
    static float readyAt = 1e9f;
    public static void LandReady() { H("land" + stage); if (stage > 0 && (wyrm != null || spawn.Exists(x => x != null))) return; stage = 0; spawn.Clear(); wyrm = null; readyAt = Time.unscaledTime + 3f; if (veilGo != null) veilGo.SetActive(false); }

    // from the training island's Tick: true while the prologue owns the island
    public static bool Tick(AHGame g, float dt)
    {
        if (stage == 0)
        {
            if (Seen || AHTraining.Step != 0 || g.player == null || AHCine.Active || Time.unscaledTime < readyAt) return false;
            Begin(g);
        }
        var p = g.player; if (p == null) return true;
        t += Time.unscaledDeltaTime;
        Veil(g);
        switch (stage)
        {
            case 1: break;   // the words on black (the cutscene's done moves on)
            case 2:   // the fight
                {
                    int alive = 0; foreach (var m in spawn) if (m != null && !m.dead) alive++;
                    if (p.hp < p.maxHp * 0.5f) p.hp = p.maxHp * 0.5f;   // nobody dies in a dream
                    if (alive == 0 || t > 40f) { Wyrm(g); stage = 3; t = 0f; }
                    else if (alive <= 2 && t > 8f && spawn.Count < 12) { for (int i = 0; i < 3; i++) Spawn(g, i * 2.1f + t); }   // one more wave
                    break;
                }
            case 3:   // the wyrm: fire falls around the hero, then one breath they can't escape
                {
                    if (p.hp < p.maxHp * 0.35f) p.hp = p.maxHp * 0.35f;
                    breathT -= dt;
                    if (breathT <= 0f && t < 7f)
                    {
                        breathT = 1.1f; var pp = p.transform.position;
                        for (int i = 0; i < 2; i++) { var a = Random.insideUnitCircle * 6f; AHDungeon.Telegraph(pp + new Vector3(a.x, 0f, a.y), 2.2f, 1.1f, 1f, null); }
                        AHJuice.Shake(0.12f, 0.4f);
                    }
                    if (wyrm != null) { var d = p.transform.position - wyrm.transform.position; d.y = 0f; if (d.sqrMagnitude > 0.1f) wyrm.transform.rotation = Quaternion.Slerp(wyrm.transform.rotation, Quaternion.LookRotation(d), dt * 3f); }
                    if (t > 7f && t - dt <= 7f)
                    {
                        AHDungeon.Telegraph(p.transform.position, 9f, 1.8f, 1f, null);
                        if (g.ui != null) g.ui.Banner(AHLoc.T("RUN!", "اهرب!"), AHLoc.T("There is nowhere to run", "لا مكان للهرب"));
                        AHSound.Play("roar");
                    }
                    if (t > 8.8f) { fadeTo = 1f; AHJuice.Shake(0.35f, 1.2f); AHSound.Play("boom"); stage = 4; t = 0f; if (veil != null) veil.color = new Color(1f, 0.92f, 0.8f, veil.color.a); }
                    break;
                }
            case 4:   // white, then black, then morning on the beach
                if (t > 1.2f && veil != null) veil.color = Color.Lerp(new Color(1f, 0.92f, 0.8f, veil.color.a), new Color(0f, 0f, 0f, veil.color.a), (t - 1.2f) / 1.2f);
                if (t > 2.6f) { Wake(g); stage = 5; t = 0f; }
                break;
            case 5: break;   // Elara's words (the cutscene's done ends it)
        }
        return true;
    }

    static void Begin(AHGame g)
    {
        H("begin");
        stage = 1; t = 0f; spawn.Clear(); wyrm = null; home = g.player.transform.position;
        fade = 1f; fadeTo = 1f;
        g.SetTimeOfDay(0.455f);   // the last red light of dusk
        if (g.ui != null) g.ui.ShowWork(false);
        AHCine.Play(g, AHLoc.T("Dawnrest Isle", "جزيرة داون رست"), new[]
        {
            new AHStory.Line("", AHLoc.T("They say the Hollow was green, once.", "يقولون إن هولو كانت خضراء يوماً ما.")),
            new AHStory.Line("", AHLoc.T("Then the sky caught fire... and the ash began to walk.", "ثم اشتعلت السماء... وبدأ الرماد يمشي.")),
            new AHStory.Line(AHLoc.T("You", "أنت"), AHLoc.T("Something is moving in the smoke. Get up. Fight!", "شيء يتحرك في الدخان. انهض. قاتل!")),
        }, () => Fight(g));
    }

    static void Fight(AHGame g)
    {
        H("fight");
        stage = 2; t = 0f; fadeTo = 0f;
        var p = g.player;
        if (p.path == "artisan") { Wyrm(g); stage = 3; return; }   // the crafter's road: no blades, just the wyrm
        for (int i = 0; i < 6; i++) Spawn(g, i * (Mathf.PI * 2f / 6f));
        if (g.ui != null) g.ui.Banner(AHLoc.T("Ash spawn!", "مخلوقات الرماد!"), Application.isMobilePlatform ? AHLoc.T("Tap ATTACK — cut them down", "اضغط هجوم واقضِ عليهم") : AHLoc.T("Hold Space to attack — cut them down", "اضغط مسافة للهجوم"));
        AHSound.Play("roar");
    }

    static void Spawn(AHGame g, float ang)
    {
        var p = g.player; int L = Mathf.Max(1, p.level);
        var t2 = new AHMobType
        {
            id = "ashspawn", model = "Mobs/w_cultist", name = AHLoc.T("Ash spawn", "مخلوق رماد"), lvl = L,
            hp = 1, dmg = 1, xp = 0, gold = 0, speed = 3.2f, radius = 0.6f, aggro = 30f, atkCd = 1.6f, respawn = 1e9f, noSkin = true,
        };
        var at = home + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 9f; at.y = 0f;
        var m = AHMob.Create(g, t2, at); m.add = true; g.mobs.Add(m); m.Engage(); spawn.Add(m);
        AHFx.Pillar(at, 0.8f, 3f, new Color(1f, 0.4f, 0.1f, 0.7f), 0.8f);
    }

    static void Wyrm(AHGame g)
    {
        H("wyrm");
        var p = g.player;
        foreach (var m in spawn) if (m != null && !m.dead) m.Hurt(99999, null, true);
        var fw = p.transform.forward; fw.y = 0f; if (fw.sqrMagnitude < 0.01f) fw = Vector3.forward; fw.Normalize();
        var at = p.transform.position + fw * 13f; at.y = 0f;
        var d = AHJson.O(AHDB.Mobs, "emberdrake");
        var t2 = new AHMobType { id = "emberdrake", model = AHJson.S(d, "model"), name = Rival, lvl = 99, hp = 999999, dmg = 1, xp = 0, gold = 0, speed = 0f, radius = 2f, aggro = 0f, atkCd = 9f, respawn = 1e9f, noSkin = true, elite = true };
        wyrm = AHMob.Create(g, t2, at); g.mobs.Add(wyrm); wyrm.enabled = false; wyrm.add = true;
        wyrm.transform.localScale *= 2.6f; wyrm.transform.rotation = Quaternion.LookRotation(-fw);
        AHFx.Pillar(at, 3f, 12f, new Color(1f, 0.35f, 0.08f, 0.8f), 1.2f);
        AHJuice.Shake(0.3f, 1f); AHSound.Play("roar");
        AHBossIntro.Play(g, wyrm, Rival, AHLoc.T("It burned the Hollow. Tonight it came for you.", "أحرق هولو. والليلة جاء من أجلك."));
        breathT = 1.5f;
    }

    static void Wake(AHGame g)
    {
        H("wake");
        var p = g.player;
        foreach (var m in spawn) if (m != null) { g.mobs.Remove(m); Object.Destroy(m.gameObject); }
        spawn.Clear();
        if (wyrm != null) { g.mobs.Remove(wyrm); Object.Destroy(wyrm.gameObject); wyrm = null; }
        p.transform.position = home; p.hp = p.maxHp; p.mana = p.maxMana;
        g.SetTimeOfDay(0.3f);   // the next morning
        fadeTo = 0f;
        AHPrefs.SetInt(Key, 1); AHPrefs.Save();
        AHCine.Play(g, null, new[]
        {
            new AHStory.Line("Guide Elara", AHLoc.T("Easy, easy... you're awake. The tide brought you in at dawn.", "على مهلك... لقد استيقظت. جاء بك المد عند الفجر.")),
            new AHStory.Line("Guide Elara", AHLoc.T("You stood against " + Rival + " and lived. Nobody does that.", "وقفت في وجه " + Rival + " ونجوت. لا أحد يفعل ذلك.")),
            new AHStory.Line("Guide Elara", AHLoc.T("It will come back. When it does, you'll be ready. Follow the light; I'll teach you.", "سيعود. وعندما يعود ستكون مستعداً. اتبع النور وسأعلمك.")),
        }, () => { stage = 0; if (veilGo != null) veilGo.SetActive(false); if (g.ui != null) { g.ui.TrainRefresh(); g.ui.Banner(AHLoc.T("Your story begins", "تبدأ قصتك"), AHLoc.T("Grow strong. Take back the Hollow.", "ازدد قوة واستعد هولو.")); } });
    }

    // a full-screen veil for the fades (above the HUD, under the cutscene words)
    static void Veil(AHGame g)
    {
        if (veil == null)
        {
            var go = new GameObject("Prologue veil"); Object.DontDestroyOnLoad(go); veilGo = go;
            var cv = go.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 300;
            var im = new GameObject("V", typeof(RectTransform), typeof(Image)); im.transform.SetParent(go.transform, false);
            var r = (RectTransform)im.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            veil = im.GetComponent<Image>(); veil.raycastTarget = false; veil.color = new Color(0f, 0f, 0f, 1f);
        }
        float target = stage == 1 ? 0.55f : fadeTo;
        fade = Mathf.MoveTowards(fade, target, Time.unscaledDeltaTime * (stage == 4 ? 3f : 0.8f));
        var c = veil.color; c.a = fade; veil.color = c;
        veilGo.SetActive(fade > 0.01f || stage == 4);
        if (stage == 0 && fade <= 0.01f) veilGo.SetActive(false);
    }
}
