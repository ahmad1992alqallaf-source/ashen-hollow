// Ashen Hollow: a beast of the meadow. Wanders near home, chases when it sees you (if it is the
// chasing kind), runs away if it is a deer, goes home if led too far, respawns after a while.
// Spells can burn, poison, slow, root or stun it.
using UnityEngine;

public class AHMob : MonoBehaviour
{
    public AHMobType type;
    public float hp;
    public bool dead;
    public bool skinned;            // web: m.skinned
    public bool provoked;           // web: the hero hit it first (peaceful Artisans can still be fought back)
    public bool add;                // a boss's helper: it never comes back once killed
    public AHAlly tgt;              // a sellsword that taunted it (web m.tgt)
    public bool Chasing { get { return !dead && state == State.Chase; } }
    public bool enraged;            // a boss below 30%: moves faster
    public Vector3 Home { get { return home; } }
    public GameObject Model { get { return model; } }
    [System.NonSerialized] public bool golden;   // AHGolden: a rare golden one
    public float height;            // how tall the model stands (metres), for the camera
    // a special attack: stand still while the warning circle fills
    public void Windup(float t) { windup = t; lungeHit = false; atkCd = Mathf.Max(atkCd, t); }
    public void Engage() { state = State.Chase; calmT = 0f; }
    // the Warden's roar (and Pebble Throw): this enemy fights the hero for a while, whoever else hits it
    float tauntUntil;
    public bool Taunted { get { return Time.time < tauntUntil; } }
    public void Taunt(float t) { tgt = null; tauntUntil = Mathf.Max(tauntUntil, Time.time + t); Engage(); }
    public void Scare(float t) { if (!dead) { state = State.Flee; fleeT = t; } }   // runs from you (the treasure goblin)
    float corpseT, respawnT, respawnAt;        // web: the body stays 40 s (1.2 s once skinned), then back in 18 s (or d.respawn)
    bool away;                      // night beasts by day, and anything waiting to come back
    bool lungeHit;
    public bool CanSkin { get { return dead && !type.noSkin && !away && !skinned && corpseT > 0f && model.activeSelf; } }

    // ---------- the body's loot (World of Warcraft style): what it dropped waits on it until you open it ----------
    [System.NonSerialized] public readonly System.Collections.Generic.List<string> loot = new System.Collections.Generic.List<string>();
    [System.NonSerialized] public long lootMoney;
    public bool HasLoot { get { return dead && !away && corpseT > 0f && model != null && model.activeSelf && (loot.Count > 0 || lootMoney > 0); } }
    // a body with loot left lies a while longer (two minutes from the kill); once emptied (and skinned) it goes
    public void KeepForLoot() { if (HasLoot) corpseT = Mathf.Max(corpseT, 120f); }
    public void Looted() { if (!HasLoot && (skinned || type.noSkin)) corpseT = Mathf.Min(corpseT, 1.2f); AHLootGlow.Refresh(this); }

    AHGame g;
    [System.NonSerialized] public AHAnim anim;
    GameObject model;
    Vector3 home, wanderTo, baseLocal;
    enum State { Wander, Chase, Flee, Return }
    State state = State.Wander;
    float wanderWait, atkCd, windup, fleeT, deadT, phase, calmT;
    bool hasClips;

    // conditions
    float burnT, burnDps, poisonT, poisonDps, slowT, rootT, stunT, fearT, dotTick;
    AHPlayer dotBy;

    public static AHMob Create(AHGame game, AHMobType t, Vector3 pos)
    {
        var go = new GameObject(t.name);
        go.transform.position = pos;
        var m = go.AddComponent<AHMob>();
        m.g = game; m.type = t; m.home = pos; m.wanderTo = pos; m.hp = t.hp;
        bool wolf = t.model == "Wolf_t";
        // web MOB_SKINS: a few beasts use a real model (size in metres, by body length), the rest are built from blocks
        if (t.id == AHRaid.Boss) AHRaid.EnsureDef();
        // the new animal models (Quaternius CC0, reshaped and recoloured for Ashen Hollow): monsters.json BEASTS
        var beast = AHJson.O(AHDB.Table("monsters", "BEASTS"), t.id);
        // a beast built on another (the arena's foes, the treasure goblin): the model of the one it comes from
        { string bid = t.id; int bn = 0; while (beast == null && bn++ < 6) { bid = AHJson.S(AHJson.O(AHDB.Mobs, bid), "model"); if (bid == null || bid.Contains("/")) break; beast = AHJson.O(AHDB.Table("monsters", "BEASTS"), bid); } }
        string beastPath = null;
        string proc = beast != null ? AHJson.S(beast, "proc") : null;   // built in code (the sea serpent)
        if (beast != null && proc == null)
        {
            var files = AHJson.A(beast, "files");
            if (files != null && files.Count > 0) beastPath = "Beasts/" + (string)files[Random.Range(0, files.Count)];
            else if (AHJson.Has(beast, "path")) beastPath = AHJson.S(beast, "path");   // one of the web game's own models
            if (beastPath == null || (Resources.Load<GameObject>("AH/Models/" + beastPath) == null && Resources.Load<GameObject>("AH/Models/" + beastPath + "_hd") == null)) { beast = null; beastPath = null; }
        }
        string skId = beast != null ? null : SkinBase(t.id);
        // the area file names the model the web game used (some links between beasts are only made as it runs)
        if (beast == null && skId == null && t.model != null && t.model.StartsWith("Web/"))
        {
            var all = AHDB.Table("monsters", "MOB_SKINS") as System.Collections.Generic.Dictionary<string, object>;
            if (all != null) foreach (var kv in all) if (AHJson.S(kv.Value, "file") == t.model.Substring(4)) { skId = kv.Key; break; }
        }
        var sk = beast != null ? beast : skId != null ? AHJson.O(AHDB.Table("monsters", "MOB_SKINS"), skId) : null;
        m.skin = sk;
        float size = sk != null ? (float)AHJson.N(sk, "size", 1.8) * (float)AHJson.N(AHJson.O(AHDB.Mobs, t.id), "scale", 1) : wolf ? 1.8f : 0f;
        bool byLen = sk != null ? AHJson.B(sk, "long") : true;
        // the people among the beasts (bandits, pirates, cultists, the tomb priest) get rigged, dressed bodies
        float personH = 1.8f * (float)AHJson.N(AHJson.O(AHDB.Mobs, t.id), "scale", 1);
        var person = sk == null ? AHMobPeople.Build(go.transform, t, game, out m.anim) : null;
        if (person != null) m.model = person;
        else if (proc == "serpent") { m.anim = null; m.model = AHSerpent.Build(go.transform, size, t.id); }
        else m.model = AHModel.Spawn(go.transform, beastPath ?? t.model, size, byLen, wolf ? game.wolfYawFix : (m.yawOff = sk != null ? (float)AHJson.N(sk, "yaw", 0) : 0f), out m.anim, sk != null ? AHJson.A(sk, "split") : null);
        if (sk != null)
        {
            if (AHJson.Has(sk, "tex")) SkinTex(m.model, sk);   // models that arrive without their textures (FBX): put them on
            Tint(m.model, t.id, sk);
            AHWingBeat.Attach(m.model, go.transform);   // wings given bones (tools/animals/wingbones.py) beat
            var wpn = AHJson.O(sk, "weapon");   // a monster's weapon in its fist (Meshy rigs): file, len (x its height), grip
            if (wpn != null) AHTripo.MobHold(m.model, go.transform.forward, AHJson.S(wpn, "file"), (float)AHJson.N(wpn, "len", 0.5) * size, (float)AHJson.N(wpn, "grip", 0.1), AHJson.S(wpn, "hand") ?? "RightHand");
            if (AHJson.B(sk, "golem")) GolemSkin(m.model, t.id);
            if (AHJson.Has(sk, "lift") || AHJson.Has(sk, "liftCol") || AHJson.B(sk, "twoSided"))
            {
                float lk = (float)AHJson.N(sk, "lift", 1); var lc = new Color(lk, lk, lk);
                var la = AHJson.A(sk, "liftCol"); if (la != null && la.Count >= 3) lc = new Color(System.Convert.ToSingle(la[0]), System.Convert.ToSingle(la[1]), System.Convert.ToSingle(la[2]));
                Lift(m.model, lc, AHJson.B(sk, "twoSided"));
            }   // a dark body brought up to read clearly, thin wings drawn from both sides
            if (AHJson.S(sk, "rig") == "serpent") m.model.AddComponent<AHSerpentRig>();   // bones moved in code
            // the game asks for Idle / Walk / Gallop / Attack / HitReact / Death; this model's own names (web MOB_SKINS)
            var al = new System.Collections.Generic.Dictionary<string, string>();
            string idle = AHJson.S(sk, "idle"), move = AHJson.S(sk, "move"), hit = AHJson.S(sk, "hit"), death = AHJson.S(sk, "death");
            var atk = AHJson.A(sk, "attack");
            if (idle != null) al["Idle"] = idle;
            if (move != null) { al["Walk"] = move; al["Gallop"] = move; }
            string walk = AHJson.S(sk, "walk"); if (walk != null) al["Walk"] = walk;
            if (hit != null) al["HitReact"] = hit;
            if (death != null) al["Death"] = death;
            if (atk != null && atk.Count > 0) al["Attack"] = (string)atk[0];
            if (m.anim != null) m.anim.alias = al;
            m.moveRate = (float)AHJson.N(sk, "moveRate", 1);
            m.idleRate = (float)AHJson.N(sk, "idleRate", 1);
            m.hop = AHJson.B(sk, "hop"); m.flip = AHJson.B(sk, "flip"); m.floatUp = (float)AHJson.N(sk, "float", 0);
            if (AHJson.B(AHJson.O(AHDB.Mobs, t.id), "buried") && AHJson.Has(sk, "spawn")) m.sleeping = true;
        }
        m.baseLocal = m.model.transform.localPosition; m.baseScale = m.model.transform.localScale;
        m.height = person != null ? personH : AHModel.LastHeight;
        // feet on the ground: some models stand above (or sink into) the ground in their own idle and walk, measured by
        // the editor's Monster Feet Check into AH/Data/mob_feet (the gap as a share of the monster's height)
        float ff = FeetFix(t.id); if (ff != 0f) { m.baseLocal -= Vector3.up * ff * m.height; m.model.transform.localPosition = m.baseLocal; }
        AHModel.SetShadows(m.model);
        m.hasClips = m.anim != null && m.anim.HasClips;
        m.wanderWait = Random.Range(0.5f, 4f);
        go.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        if (t.night && !game.IsNight) m.GoAway(float.PositiveInfinity);   // web: shadow wolves only come out at night
        else AHGolden.Roll(game, m);
        return m;
    }

    void OnDestroy() { if (anim != null) anim.Dispose(); }

    static System.Collections.Generic.Dictionary<string, object> feetFix;
    public static float FeetFix(string id)
    {
        if (feetFix == null)
        {
            var ta = Resources.Load<TextAsset>("AH/Data/mob_feet");
            feetFix = (ta != null ? AHJson.Parse(ta.text) : null) as System.Collections.Generic.Dictionary<string, object> ?? new System.Collections.Generic.Dictionary<string, object>();
        }
        return id != null && feetFix.ContainsKey(id) ? (float)AHJson.N(feetFix, id, 0) : 0f;
    }
    public static void FeetReload() { feetFix = null; }

    // ---------- web MOB_SKINS: real models for some beasts ----------
    object skin;
    float moveRate = 1f, wakeT, idleRate = 1f;
    bool hop, flip; Vector3 baseScale; float yawOff, floatUp;
    float hopT; const float HopCycle = 0.95f, HopAir = 0.55f;   // a toad's hop: 55% in the air, the rest sitting
    float fallT = 1f, fallDur = 0.55f, fallHop; Quaternion fallR0, fallR1; Vector3 fallP0, fallP1;   // a beast without a death clip falling over

    // real voices (monsters.json BEASTS "sounds": {"aggro": [...], "attack": [...], "hurt": [...], "death": [...]},
    // clips in Resources/AH/Audio): a roar when it spots you, growls as it attacks, yelps when hit, a death cry
    float voiceT;
    static readonly System.Collections.Generic.Dictionary<string, AudioClip> clipCache = new System.Collections.Generic.Dictionary<string, AudioClip>();
    void Voice(string kind, float chance)
    {
        if (skin == null || AHSound.Muted || Time.time < voiceT || Random.value > chance) return;
        var list = AHJson.A(AHJson.O(skin, "sounds"), kind); if (list == null || list.Count == 0) return;
        string n = (string)list[Random.Range(0, list.Count)];
        AudioClip c; if (!clipCache.TryGetValue(n, out c)) { c = Resources.Load<AudioClip>("AH/Audio/" + n); clipCache[n] = c; }
        if (c == null) return;
        var go = new GameObject("Voice"); go.transform.position = transform.position + Vector3.up;
        var a = go.AddComponent<AudioSource>(); a.clip = c; a.spatialBlend = 0.85f; a.minDistance = 4f; a.maxDistance = 45f; a.rolloffMode = AudioRolloffMode.Linear;
        a.volume = AHSound.SfxVol * 0.9f; a.pitch = Random.Range(0.92f, 1.08f) * (height < 1.2f ? 1.15f : 1f); a.Play();
        Destroy(go, c.length / a.pitch + 0.1f);
        voiceT = Time.time + Mathf.Min(c.length, 2.5f) * 0.8f;
    }   // yaw: a model turned on its body (shore crabs scuttle sideways)
    bool sleeping;

    // web msBase: follow MOBS[type].model until a type with a skin
    public static string SkinBase(string type)
    {
        var skins = AHDB.Table("monsters", "MOB_SKINS");
        string t = type; int n = 0;
        while (!AHJson.Has(skins, t) && n++ < 6) { string nx = AHJson.S(AHJson.O(AHDB.Mobs, t), "model") ?? DungeonBase(t); if (nx == null) break; t = nx; }
        return AHJson.Has(skins, t) ? t : null;
    }

    // dungeon beasts are built on another beast (events.json DUNGEONS mobs / mini / boss: [id, base, ...])
    static System.Collections.Generic.Dictionary<string, string> dBase;
    static string DungeonBase(string id)
    {
        if (dBase == null)
        {
            dBase = new System.Collections.Generic.Dictionary<string, string>();
            var l = AHDB.List("events", "DUNGEONS");
            if (l != null)
                foreach (var d in l)
                {
                    var rows = new System.Collections.Generic.List<object>();
                    var ms = AHJson.A(d, "mobs"); if (ms != null) rows.AddRange(ms);
                    rows.Add(AHJson.A(d, "mini")); rows.Add(AHJson.A(d, "boss"));
                    foreach (var o in rows) { var r = o as System.Collections.Generic.List<object>; if (r != null && r.Count > 1 && r[0] is string && r[1] is string) dBase[(string)r[0]] = (string)r[1]; }
                }
        }
        string b; return dBase.TryGetValue(id, out b) ? b : null;
    }

    // web msElement: golems wear one of five elements
    static string Element(string type)
    {
        switch (type) { case "golem": case "emberwarden": case "magmatitan": return "Fire"; case "obsidiangolem": return "Shadow"; }
        var d = AHJson.O(AHDB.Mobs, type);
        // the body's own colour decides first (a fire golem with a violet glow is still a fire golem), then its glow
        object c = AHJson.Has(d, "tint") ? ((System.Collections.Generic.Dictionary<string, object>)d)["tint"] : AHJson.Has(d, "glow") ? ((System.Collections.Generic.Dictionary<string, object>)d)["glow"] : null;
        if (c == null) return "Earth";
        float h, sat, l; Color.RGBToHSV(AHDB.Col(c, Color.white), out h, out sat, out l);
        if ((l > 0.85f && sat < 0.3f) || (h > 0.5f && h < 0.62f)) return "Ice";
        if (h > 0.68f && h < 0.9f) return "Shadow";
        if (h >= 0.1f && h < 0.18f && sat > 0.5f) return "Light";
        if (h < 0.1f || h > 0.95f) return "Fire";
        return "Earth";
    }

    static void GolemSkin(GameObject model, string type)
    {
        string el = Element(type);
        var ta = Resources.Load<Texture2D>("AH/Models/Web/gol_" + el + "_a");
        var te = Resources.Load<Texture2D>("AH/Models/Web/gol_" + el + "_e");
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.materials;
            foreach (var mt in mats)
            {
                if (ta != null) { if (mt.HasProperty("baseColorTexture")) mt.SetTexture("baseColorTexture", ta); if (mt.HasProperty("_BaseMap")) mt.SetTexture("_BaseMap", ta); }
                if (te != null)
                {
                    if (mt.HasProperty("emissiveTexture")) mt.SetTexture("emissiveTexture", te);
                    if (mt.HasProperty("emissiveFactor")) mt.SetColor("emissiveFactor", Color.white * (el == "Earth" ? 0.5f : 0.9f));
                    if (mt.HasProperty("_EmissionMap")) { mt.SetTexture("_EmissionMap", te); mt.EnableKeyword("_EMISSION"); }
                }
            }
            r.materials = mats;
        }
    }

    // "tex": { "<part of a material or mesh name>": "<Resources/AH/Models path without _base>" } -> a lit material
    // from <path>_base (colour), <path>_normal and <path>_emis when they exist
    static readonly System.Collections.Generic.Dictionary<string, Material> texMats = new System.Collections.Generic.Dictionary<string, Material>();
    static void SkinTex(GameObject model, object sk)
    {
        var tex = AHJson.O(sk, "tex") as System.Collections.Generic.Dictionary<string, object>; if (tex == null) return;
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string mn = (mats[i] != null ? mats[i].name : "") + " " + r.name;
                foreach (var kv in tex) if (mn.IndexOf(kv.Key, System.StringComparison.OrdinalIgnoreCase) >= 0) { mats[i] = TexMat((string)kv.Value); break; }
            }
            r.sharedMaterials = mats;
        }
    }
    static Material TexMat(string path)
    {
        Material m; if (texMats.TryGetValue(path, out m) && m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "tex_" + path }; m.enableInstancing = true;
        var b = Resources.Load<Texture2D>("AH/Models/" + path + "_base"); if (b != null) m.SetTexture("_BaseMap", b);
        m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.3f); m.SetFloat("_Metallic", 0f);
        var n = Resources.Load<Texture2D>("AH/Models/" + path + "_normal"); if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
        var e = Resources.Load<Texture2D>("AH/Models/" + path + "_emis"); if (e != null) { m.SetTexture("_EmissionMap", e); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(2f, 1.4f, 0.6f)); }
        texMats[path] = m; return m;
    }

    static void Lift(GameObject model, Color k, bool twoSided)
    {
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.materials;
            foreach (var mt in mats)
            {
                if (mt == null) continue;
                if (mt.HasProperty("baseColorFactor")) { var c = mt.GetColor("baseColorFactor"); mt.SetColor("baseColorFactor", new Color(c.r * k.r, c.g * k.g, c.b * k.b, c.a)); }
                else if (mt.HasProperty("_BaseColor")) { var c = mt.GetColor("_BaseColor"); mt.SetColor("_BaseColor", new Color(c.r * k.r, c.g * k.g, c.b * k.b, c.a)); }
                if (twoSided) { if (mt.HasProperty("_Cull")) mt.SetFloat("_Cull", 0f); if (mt.HasProperty("_CullMode")) mt.SetFloat("_CullMode", 0f); if (mt.HasProperty("doubleSided")) mt.SetFloat("doubleSided", 1f); }
            }
            r.materials = mats;
        }
    }

    // web: a skinned beast is tinted toward its colour (tintAs, or the beast's own tint), 55% of the way
    static void Tint(GameObject model, string id, object sk)
    {
        if (AHJson.B(sk, "noTint")) return;   // the new animals carry their own colours
        var d = AHJson.O(AHDB.Mobs, id);
        object tc = null;
        if (AHJson.Has(sk, "tintAs") && !AHJson.Has(d, "tint")) tc = ((System.Collections.Generic.Dictionary<string, object>)sk)["tintAs"];
        else if (!AHJson.B(sk, "golem") && AHJson.Has(d, "tint")) tc = ((System.Collections.Generic.Dictionary<string, object>)d)["tint"];
        if (tc == null) return;
        Color c = Color.Lerp(Color.white, AHDB.Col(tc, Color.white).linear, (float)AHJson.N(d, "tintK", 0.55));
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.materials;
            foreach (var mt in mats)
            {
                if (mt.HasProperty("baseColorFactor")) mt.SetColor("baseColorFactor", mt.GetColor("baseColorFactor") * c);
                else if (mt.HasProperty("_BaseColor")) mt.SetColor("_BaseColor", mt.GetColor("_BaseColor") * c);
            }
            r.materials = mats;
        }
    }

    public string Label { get { return (golden ? "Golden " + type.name.ToLowerInvariant() : type.name) + " · lv " + type.lvl; } }
    public bool Stunned { get { return stunT > 0f; } }

    // ---------- other travellers (AHBots): they fight the land's beasts too ----------
    // A traveller's blows never turn the beast on you, never count for your quests and leave nothing to loot: the beast
    // squares up to the traveller, trades blows (only for show) and falls; it comes back like any other.
    [System.NonSerialized] public Vector3 botFoe; [System.NonSerialized] public float botFoeUntil;
    public bool FreeForBot { get { return !dead && !away && state == State.Wander && !provoked && !add && !type.elite && !type.rare && type.dmg > 0 && (botFoeUntil < Time.time); } }
    public bool FightingBot { get { return !dead && botFoeUntil >= Time.time && state == State.Wander; } }
    public void BotHit(int dmg, Vector3 from, bool show)
    {
        if (dead || state != State.Wander) return;
        botFoe = from; botFoeUntil = Time.time + 4f;
        hp -= dmg;
        if (show && g.ui != null) g.ui.Float(transform.position + Vector3.up * 1.6f, dmg.ToString("#,0"), new Color(0.85f, 0.85f, 0.85f, 0.8f), 0.75f);
        if (hp <= 0f)
        {
            dead = true; hp = 0f; windup = 0f; skinned = true; corpseT = 6f; respawnT = 0f; voiceT = 0f; botFoeUntil = 0f;
            respawnAt = Time.time + (type.respawn > 35f ? type.respawn : Random.Range(30f, 35f));
            loot.Clear(); lootMoney = 0; burnT = poisonT = slowT = rootT = stunT = fearT = 0f;
            if (show) Voice("death", 0.6f);
            FallDown();
            return;
        }
        if (hasClips && windup <= 0f && Random.value < 0.5f) anim.Play("HitReact", false, 1.3f, true);
    }

    // a traveller's blows on a world boss or a rare: real damage, but never the last blow (that one is yours)
    public void BotHitBig(int dmg, bool show)
    {
        if (dead) return;
        hp = Mathf.Max(type.hp * 0.06f, hp - dmg);
        if (show && g.ui != null) g.ui.Float(transform.position + Vector3.up * 2.2f, dmg.ToString("#,0"), new Color(0.8f, 0.8f, 0.85f, 0.75f), 0.75f);
        if (hasClips && windup <= 0f && Random.value < 0.15f) anim.Play("HitReact", false, 1.3f, true);
    }

    public void Hurt(int dmg, AHPlayer by, bool quiet = false)
    {
        if (dead) return;
        // web hitMob: beasts above your level shrug off a little, ones below take a little more
        if (by != null) provoked = true;
        if (by != null && !quiet) dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * Mathf.Clamp(1f - (type.lvl - by.level) * 0.03f, 0.55f, 1.15f) * (1f + AHPower.VsBonus(by, type.id))));
        if (by != null && !quiet && (stunT > 0f || rootT > 0f) && AHEvo.Pass(by, "frozen") > 0f) dmg = Mathf.RoundToInt(dmg * (1f + AHEvo.Pass(by, "frozen")));
        if (by != null && !quiet) { dmg = Mathf.RoundToInt(dmg * AHJuice.ComboK); AHJuice.OnHit(g, this, dmg); }   // combo bonus, hit-stop and shake
        if (by != null) dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * AHChallenge.MobTakenK() * AHChallenge.YouDealK()));   // the weekly challenge
        if (by != null && !quiet && AHPlayer.elFrame == Time.frameCount) dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * AHWeather.ElementK(AHPlayer.hitEl)));   // a storm makes lightning hit harder
        hp -= dmg;
        if (by != null && !quiet && by == g.player) AHNet.LocalHit(this, dmg);   // your party's copy of this beast takes the blow too
        if (by != null) { AHEvo.Leech(by, dmg); if (!quiet) { AHSound.Play("hit"); Voice("hurt", 0.5f); AHSpark.Burst(transform.position + Vector3.up * Mathf.Max(0.6f, type.radius * 0.8f), new Color(1f, 0.75f, 0.4f), 7, 3.2f, 0.35f, 0.1f, 0.8f); AHLooks.OnHit(by, transform.position + Vector3.up * Mathf.Max(0.6f, type.radius * 0.8f)); } }
        if (g.ui != null)
        {
            // a critical: big and gold with a "!"; a spell: its element's colour; a plain hit: pale gold
            bool crit = by != null && !quiet && AHPlayer.critFrame == Time.frameCount; bool el = by != null && !quiet && AHPlayer.elFrame == Time.frameCount;
            AHPlayer.critFrame = -1; AHPlayer.elFrame = -1;
            if (crit && hp > 0f) AHPolish.Knock(this, by);   // a critical throws it back a step
            Color c = quiet ? new Color(1f, 0.6f, 0.3f) : el ? AHUI.ElementColor(AHPlayer.hitEl) : new Color(1f, 0.92f, 0.5f);
            if (crit) g.ui.Float(transform.position + Vector3.up * 1.8f, dmg.ToString("#,0") + "!", Color.Lerp(new Color(1f, 0.78f, 0.15f), c, 0.25f), 1.6f);
            else g.ui.Float(transform.position + Vector3.up * 1.6f, dmg.ToString("#,0"), c, quiet ? 0.85f : 1f);
        }
        if (hp <= 0f) { Die(by); return; }
        if (type.flee) { state = State.Flee; fleeT = 3f; }
        else if (state != State.Return) { state = State.Chase; calmT = 0f; }
        if (!quiet && hasClips && windup <= 0f) anim.Play("HitReact", false, 1.3f, true);
    }

    // ---------- element combos: what a spell's element does to a beast already marked by another ----------
    //  Wet (rain outdoors, or a frost or nature spell) + storm = Overcharge (a jolt that jumps to two more beasts)
    //  Wet + fire = Steam burst (scalded and blinded: it stumbles back in fear)
    //  Burning + wind = Firestorm (the flames leap to the beasts around it)
    //  Burning + frost = Quench (a crack of cold on hot hide)
    //  Chilled + earth = Shatterquake (stunned where it stands)
    float wetT, comboCd;
    public bool Wet { get { return wetT > 0f || (AHWeather.Raining && !AHDungeon.IsDungeon(AHGame.AreaId) && !AHGame.I.InTown(transform.position)); } }
    public void ElementHit(SpellEl el, AHPlayer by)
    {
        if (dead || by == null) return;
        var g = AHGame.I; float pw = by.Power;
        string react = null; Color c = Color.white; int bonus = 0;
        if (Time.time >= comboCd)
        {
            if (el == SpellEl.Storm && Wet)
            {
                react = "Overcharge!"; c = new Color(0.55f, 0.8f, 1f); bonus = Mathf.RoundToInt(pw * 1.3f); wetT = 0f;
                int n = 0;
                foreach (var o in g.mobs)
                {
                    if (o == null || o == this || o.dead || n >= 2) continue;
                    Vector3 d = o.transform.position - transform.position; d.y = 0f; if (d.magnitude > 6f) continue;
                    AHFx.Ring(o.transform.position + Vector3.up * 1f, 0.2f, 0.8f, c, 0.35f); o.Hurt(Mathf.RoundToInt(pw * 0.8f), by); n++;
                }
            }
            else if (el == SpellEl.Fire && Wet) { react = "Steam burst!"; c = new Color(0.9f, 0.95f, 1f); bonus = Mathf.RoundToInt(pw * 0.8f); wetT = 0f; AddStatus(AHStatus.Fear, 1.6f, 0f, by); }
            else if (el == SpellEl.Wind && burnT > 0f)
            {
                react = "Firestorm!"; c = new Color(1f, 0.55f, 0.2f); bonus = Mathf.RoundToInt(pw * 0.9f);
                foreach (var o in g.mobs)
                {
                    if (o == null || o == this || o.dead) continue;
                    Vector3 d = o.transform.position - transform.position; d.y = 0f; if (d.magnitude > 5f) continue;
                    o.AddStatus(AHStatus.Burn, 4f, Mathf.Max(burnDps, pw * 0.25f), by);
                }
            }
            else if (el == SpellEl.Frost && burnT > 0f) { react = "Quench!"; c = new Color(0.7f, 0.9f, 1f); bonus = Mathf.RoundToInt(pw * 1.1f); burnT = 0f; burnDps = 0f; }
            else if (el == SpellEl.Earth && slowT > 0f) { react = "Shatterquake!"; c = new Color(0.8f, 0.65f, 0.45f); bonus = Mathf.RoundToInt(pw * 0.7f); slowT = 0f; AddStatus(AHStatus.Stun, 1.2f, 0f, by); }
        }
        if (react != null)
        {
            comboCd = Time.time + 1.2f;
            if (g.ui != null) g.ui.Float(transform.position + Vector3.up * 2.8f, react, c);
            AHFx.Ring(transform.position, 0.3f, type.radius + 2.2f, c, 0.45f);
            AHSound.Play("boom");
            by.prog.Bump("combos");
            if (bonus > 0 && !dead) Hurt(bonus, by);
            return;
        }
        // marks for the next spell: frost and nature leave it wet
        if (el == SpellEl.Frost || el == SpellEl.Nature) { if (wetT <= 0f) AHFx.Pop(transform.position + Vector3.up * 1.2f, 0.8f, new Color(0.4f, 0.7f, 1f)); wetT = 7f; }
    }

    public void AddStatus(AHStatus s, float time, float dps, AHPlayer by)
    {
        if (dead) return;
        dotBy = by;
        if (by != null && (s == AHStatus.Burn || s == AHStatus.Poison)) dps *= 1f + AHEvo.Pass(by, "burn");
        // elemental reactions: two effects meeting make something stronger
        string react = null; int bonus = 0;
        if (s == AHStatus.Burn && slowT > 0f) { react = "Shatter!"; bonus = Mathf.RoundToInt(Mathf.Max(dps, 4f) * 4f); slowT = 0f; }               // fire on the chilled
        else if (s == AHStatus.Poison && burnT > 0f) { react = "Toxic blaze!"; bonus = Mathf.RoundToInt((burnDps + Mathf.Max(dps, 3f)) * 3f); }   // poison in the flames
        else if (s == AHStatus.Stun && poisonT > 0f) { react = "Rupture!"; bonus = Mathf.RoundToInt(poisonDps * Mathf.Max(1f, poisonT)); poisonT = 0f; }   // the stun bursts the poison
        if (react != null && bonus > 0)
        {
            if (AHGame.I != null && AHGame.I.ui != null) AHGame.I.ui.Float(transform.position + Vector3.up * 2.6f, react, new Color(1f, 0.8f, 0.3f));
            AHFx.Ring(transform.position, 0.3f, type.radius + 1.6f, new Color(1f, 0.7f, 0.3f), 0.4f);
            Hurt(bonus, by);
            if (dead) return;
        }
        switch (s)
        {
            case AHStatus.Burn: burnT = time; burnDps = Mathf.Max(burnDps, dps); AHFx.Pop(transform.position + Vector3.up * 0.8f, 1.2f, new Color(1f, 0.5f, 0.15f)); break;
            case AHStatus.Poison: poisonT = time; poisonDps = Mathf.Max(poisonDps, dps); AHFx.Pop(transform.position + Vector3.up * 0.8f, 1.2f, new Color(0.45f, 0.9f, 0.3f)); break;
            case AHStatus.Slow: slowT = time; break;
            case AHStatus.Root: rootT = time; AHFx.Ring(transform.position, type.radius + 0.4f, type.radius + 0.6f, new Color(0.4f, 0.8f, 0.3f), time); break;
            case AHStatus.Stun: stunT = time; windup = 0f; AHFx.Ring(transform.position + Vector3.up * 1.4f, 0.3f, 0.5f, new Color(1f, 0.9f, 0.4f), time); break;
            // fear: it turns and runs from you, unable to fight back (bosses and elites shake it off sooner)
            case AHStatus.Fear: fearT = time * (type.elite || AHEvents.IsWorldBoss(type.id) ? 0.35f : 1f); windup = 0f; AHFx.Ring(transform.position + Vector3.up * 1.6f, 0.25f, 0.45f, new Color(0.6f, 0.35f, 0.9f), fearT); break;
        }
    }

    // Vanish: beasts chasing you forget you for a while
    public void LoseTrack(Vector3 from, float within)
    {
        if (dead || state != State.Chase) return;
        if ((transform.position - from).magnitude > within) return;
        state = State.Wander; windup = 0f; wanderTo = transform.position;   // they lose you, but don't go home and heal
    }

    void Die(AHPlayer by)
    {
        if (by != null) AHExtras.OnKill(by);   // weapon mastery
        if (by != null && by == g.player) AHPolish.BossDown(this, by);
        if (by != null) AHChampions.OnKill(g, this, by);   // a champion: a second share of the spoils   // a boss falls: the world slows for a breath
        dead = true; hp = 0f; windup = 0f; skinned = false; corpseT = 40f; respawnT = 0f; voiceT = 0f; Voice("death", 1f);
        // every beast comes back 30-35 s after it fell (bosses and slow ones keep their own longer wait), so a cleared
        // spot stays clear long enough to loot and skin in peace
        respawnAt = Time.time + (type.respawn > 35f ? type.respawn : Random.Range(30f, 35f));
        loot.Clear(); lootMoney = 0;
        burnT = poisonT = slowT = rootT = stunT = fearT = 0f;
        FallDown();
        g.OnKill(type.id);
        AfterDeath(by);
    }
    void FallDown()
    {
        if (hasClips && anim.Has("Death")) anim.Play("Death", false, 1f, true);
        else
        {
            // no death clip: every beast still falls, over half a second with a little bounce, instead of snapping
            fallR0 = model.transform.localRotation; fallP0 = model.transform.localPosition; fallT = 0f; fallHop = 0f;
            if (flip)
            {
                // crabs, turtles and toads flip onto their backs, legs in the air, with a hop
                if (hasClips) anim.Hold("Idle", 0.3f);
                model.transform.localScale = baseScale;
                fallR1 = Quaternion.Euler(0, g.ModelYaw + yawOff, 180f); fallP1 = baseLocal + Vector3.up * height * 0.85f; fallHop = height * 0.6f; fallDur = 0.6f;
            }
            else if (floatUp > 0f) { fallR1 = Quaternion.Euler(0, g.ModelYaw + yawOff, 90f); fallP1 = baseLocal; fallDur = 0.7f; }   // the wraith drops out of the air
            else if (model.GetComponent<AHSerpentBody>() == null)
            {
                // tip onto its side, lifted by half its width so it rests on the ground instead of in it
                var rs = model.GetComponentsInChildren<Renderer>(); float half = 0.3f;
                if (rs.Length > 0) { var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); half = Mathf.Min(bb.size.x, bb.size.z) * 0.5f / Mathf.Max(0.01f, transform.lossyScale.y); }
                float side = (Mathf.Abs(home.x * 13f + home.z * 7f) % 2f) < 1f ? 90f : -90f;   // some fall left, some right
                fallR1 = Quaternion.Euler(0, g.ModelYaw + yawOff, 0) * Quaternion.Euler(0, 0, side); fallP1 = baseLocal + Vector3.up * half; fallDur = 0.55f;
            }
            else fallT = 1f;   // the serpent slumps by itself
        }
    }
    void AfterDeath(AHPlayer by)
    {
        AHSpark.Burst(transform.position + Vector3.up * 0.6f, new Color(0.9f, 0.85f, 0.75f, 0.7f), 18, 2f, 0.7f, 0.2f, 1.2f);
        if (by != null) AHLoot.OnKill(g, this, by);
        if (by != null) AHTreasure.OnKill(g, this, by);
        if (by != null) AHGoblin.OnKill(g, this, by);
        if (by != null) AHGolden.OnKill(g, this, by);
        if (by != null) AHTrophies.OnKill(g, this, by);
        if (by != null) AHWear.OnKill(g, by);
        AHDungeon.OnMobDown(g, this);
        AHDeep.OnMobDown(g, this);
        AHStory.OnMobDown(g, this);
        if (by != null) AHTales.OnKill(g, this);
    }

    // skinned: the body goes 1.2 s later
    public void Skinned() { skinned = true; if (!HasLoot) corpseT = Mathf.Min(corpseT, 1.2f); }

    // off the map until 'wait' runs out (infinite = until night for night beasts)
    // timed events (rares, the world boss): held away outside their window
    [System.NonSerialized] public bool evHold;
    public void EvHide() { if (!dead || !away) GoAway(float.PositiveInfinity); }
    public bool Away { get { return dead && away; } }

    void GoAway(float wait)
    {
        loot.Clear(); lootMoney = 0; AHLootGlow.Refresh(this);
        dead = true; away = true; skinned = true; corpseT = 0f; respawnT = wait; state = State.Wander;
        model.SetActive(false);
    }

    void Revive()
    {
        dead = false; away = false; skinned = false; provoked = false; hp = type.hp; state = State.Wander; fallT = 1f;
        transform.position = home;
        model.SetActive(true);
        model.transform.localRotation = Quaternion.Euler(0, g.ModelYaw + (type.model == "Wolf_t" ? g.wolfYawFix : AHMobPeople.Is(type.id) ? g.heroYawFix : yawOff), 0);
        model.transform.localPosition = baseLocal; if (baseScale != Vector3.zero) model.transform.localScale = baseScale;
        if (hasClips) anim.Play("Idle", true, 1f, true);
        AHGolden.Roll(g, this);
    }

    void Conditions(float dt)
    {
        burnT -= dt; poisonT -= dt; slowT -= dt; rootT -= dt; stunT -= dt; fearT -= dt; calmT -= dt; wetT -= dt;
        if (burnT <= 0f) burnDps = 0f;
        if (poisonT <= 0f) poisonDps = 0f;
        if (burnDps + poisonDps <= 0f) return;
        dotTick -= dt;
        if (dotTick > 0f) return;
        dotTick = 1f;
        int d = Mathf.Max(1, Mathf.RoundToInt(burnDps + poisonDps));
        Hurt(d, dotBy, true);
    }

    void Update()
    {
        if (model == null) { enabled = false; return; }   // a build that failed part way (nothing to move)
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        if (anim != null) anim.Tick(dt);
        if (dead)
        {
            if (fallT < 1f && !away)
            {
                fallT = Mathf.Min(1f, fallT + dt / fallDur);
                float e = fallT < 0.8f ? Mathf.Pow(fallT / 0.8f, 2f) : 1f - Mathf.Sin((fallT - 0.8f) / 0.2f * Mathf.PI) * 0.06f;   // gathers speed, lands with a little bounce
                model.transform.localRotation = Quaternion.SlerpUnclamped(fallR0, fallR1, Mathf.Min(e, 1.04f));
                model.transform.localPosition = Vector3.Lerp(fallP0, fallP1, Mathf.Clamp01(e)) + Vector3.up * Mathf.Sin(Mathf.Clamp01(fallT) * Mathf.PI) * fallHop;
            }
            bool nightOk = (!type.night || g.IsNight) && !evHold;
            if (!away)
            {
                corpseT -= dt;
                if (corpseT <= 0f && add) { g.mobs.Remove(this); Destroy(gameObject); return; }
                if (corpseT <= 0f) GoAway(nightOk ? Mathf.Max(1f, respawnAt - Time.time) : float.PositiveInfinity);
                return;
            }
            if (float.IsPositiveInfinity(respawnT)) { if (nightOk) respawnT = 0f; return; }
            respawnT -= dt;
            if (respawnT <= 0f && nightOk) Revive();
            return;
        }
        // web msBuried: lying still until you come near (or hit it), then it rises
        if (sleeping || wakeT > 0f)
        {
            var pl = g.player;
            if (sleeping)
            {
                bool near = pl != null && !pl.dead && (pl.transform.position - transform.position).magnitude < (float)AHJson.N(skin, "wake", 300) * AHDB.S || hp < type.hp;
                if (!near) { if (anim != null) anim.Hold(AHJson.S(skin, "rest"), (float)AHJson.N(skin, "restT", 0)); return; }
                sleeping = false;
                string sp = AHJson.S(skin, "spawn");
                if (anim != null && anim.Play(sp, false, 1f, true)) wakeT = Mathf.Max(0.5f, anim.Length(sp)); else wakeT = 0.5f;
            }
            wakeT -= dt;
            if (wakeT > 0f) return;
        }
        // web: at dawn the shadow wolves that are not hunting you melt away
        if (type.night && !g.IsNight && state != State.Chase) { AHFx.Pop(transform.position + Vector3.up * 0.6f, 1.2f, new Color(1f, 0.5f, 0.2f, 0.6f)); GoAway(float.PositiveInfinity); return; }
        atkCd -= dt;
        Conditions(dt);
        if (dead) return;
        AHPlayer p = g.player;
        if (tgt != null && (tgt.dead || (tgt.transform.position - transform.position).magnitude > 24f)) tgt = null;
        Vector3 pos = transform.position, toP = (tgt != null ? tgt.transform.position : p.transform.position) - pos;
        toP.y = 0;
        float dist = toP.magnitude;
        float reach = type.radius + 24f * AHDB.S;   // web: d.r + 14 + 10
        float spd = 0f;
        Vector3 dir = Vector3.zero;
        bool canSee = !p.dead && !p.Stealthed && calmT <= 0f;

        if (state == State.Wander && type.aggro > 0f && canSee && dist < type.aggro * AHWeather.AggroK && !g.Peaceful(this) && !g.InTown(p.transform.position))
        {
            state = State.Chase; Voice("aggro", 1f);
            // web: the rest of the pack nearby joins in
            foreach (var o in g.mobs) if (o != this && !o.dead && o.type == type && o.state == State.Wander && (o.transform.position - pos).magnitude < 300f * AHDB.S) o.state = State.Chase;
        }
        switch (state)
        {
            case State.Chase:
                if (p.dead || (pos - home).magnitude > 16f || g.InTown(p.transform.position)) { state = State.Return; break; }
                if (stunT > 0f) break;
                if (fearT > 0f)
                {
                    dir = -toP / Mathf.Max(dist, 1e-4f); spd = type.speed * 0.9f;
                    transform.rotation = Quaternion.Slerp(transform.rotation, g.Face(dir), 1f - Mathf.Exp(-dt * 10f));
                    break;
                }
                if (windup > 0f)
                {
                    // a lunge: dodge out of the red circle in time (web: 13 damage)
                    windup -= dt;
                    if (windup <= 0f && lungeHit && dist < reach + 0.75f) { if (tgt != null) tgt.Hurt(13f); else p.Hurt(13f, this); }
                }
                else if (!p.dead && AHDungeon.Think(this, dt, dist)) { if (hasClips) anim.Play("Attack", false, 0.8f, true); }
                else if (dist > reach) { dir = toP / Mathf.Max(dist, 1e-4f); spd = type.speed * (enraged ? 1.35f : 1f); }
                else if (atkCd <= 0f && type.dmg > 0)
                {
                    if (type.lunge && Random.value < 0.35f)
                    {
                        windup = 0.55f; atkCd = 1.8f; lungeHit = true;
                        AHFx.Ring(pos + transform.forward * 1.2f, 1.76f, 1.76f, new Color(1f, 0.16f, 0.1f, 0.5f), 0.55f, true);
                    }
                    else { if (tgt != null) tgt.Hurt(type.dmg * Random.Range(0.8f, 1.2f)); else p.Hurt(type.dmg * Random.Range(0.8f, 1.2f), this); atkCd = type.atkCd; lungeHit = false; }
                    if (hasClips)
                    {
                        var atk = skin != null ? AHJson.A(skin, "attack") : null;
                        if (atk != null && atk.Count > 0 && anim.alias != null) anim.alias["Attack"] = (string)atk[Random.Range(0, atk.Count)];
                        anim.Play("Attack", false, 1.2f, true);
                    }
                    Voice("attack", 0.45f);
                }
                if (dist > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, g.Face(toP), 1f - Mathf.Exp(-dt * 10f));
                break;
            case State.Flee:
                fleeT -= dt;
                dir = -toP / Mathf.Max(dist, 1e-4f); spd = type.speed * 1.15f;
                if (fleeT <= 0f || dist > 18f) { state = State.Wander; home = pos; }
                break;
            case State.Return:
                Vector3 back = home - pos; back.y = 0;
                hp = Mathf.Min(type.hp, hp + type.hp * 0.5f * dt);
                if (back.magnitude < 0.5f) state = State.Wander;
                else { dir = back.normalized; spd = type.speed * 1.2f; }
                break;
            default:
                if (botFoeUntil >= Time.time)
                {
                    Vector3 tb = botFoe - pos; tb.y = 0;
                    if (tb.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, g.Face(tb), 1f - Mathf.Exp(-dt * 8f));
                    if (atkCd <= 0f) { atkCd = type.atkCd * 1.2f; if (hasClips) anim.Play("Attack", false, 1.2f, true); }
                    break;
                }
                wanderWait -= dt;
                Vector3 w = wanderTo - pos; w.y = 0;
                if (w.magnitude > 0.3f) { dir = w.normalized; spd = type.speed * 0.35f; }
                else if (wanderWait <= 0f)
                {
                    Vector2 r = Random.insideUnitCircle * 4f;
                    wanderTo = home + new Vector3(r.x, 0, r.y);
                    wanderWait = Random.Range(2f, 6f);
                }
                break;
        }
        if (stunT > 0f || rootT > 0f) spd = 0f;
        if (slowT > 0f) spd *= 0.5f;
        spd *= AHChallenge.MobSpeedK();   // the weekly challenge's Swift foes
        // a pack that rushes you keeps a little room between its members instead of standing inside one another
        if (state == State.Chase && stunT <= 0f && rootT <= 0f)
        {
            Vector3 push = Vector3.zero;
            foreach (var o in g.mobs)
            {
                if (o == null || o == this || o.dead) continue;
                Vector3 d = pos - o.transform.position; d.y = 0f; float want = Mathf.Max((type.radius + o.type.radius) * 0.85f, 1.1f), dd = d.magnitude;
                if (dd >= want) continue;
                push += (dd < 1e-3f ? new Vector3(Mathf.Sin(GetHashCode() % 628 * 0.01f), 0f, Mathf.Cos(GetHashCode() % 628 * 0.01f)) : d / dd) * (want - dd);
            }
            if (push.sqrMagnitude > 1e-6f) { transform.position = g.Resolve(pos + Vector3.ClampMagnitude(push, 1f) * Mathf.Min(1f, dt * 4f), type.radius * 0.8f); pos = transform.position; }
        }

        bool moving = spd > 0f;
        // toads cover ground only while in the air: leap, land, a short pause, leap again
        float stepK = 1f;
        if (hop)
        {
            if (moving || hopT > 0f) hopT += dt / HopCycle; 
            if (hopT >= 1f) hopT = moving ? hopT - 1f : 0f;
            stepK = hopT < HopAir ? 1f / HopAir : 0f;
        }
        if (moving && stepK > 0f)
        {
            transform.position = g.Resolve(pos + dir * spd * stepK * dt, type.radius * 0.8f);
            if (state != State.Chase) transform.rotation = Quaternion.Slerp(transform.rotation, g.Face(dir), 1f - Mathf.Exp(-dt * 8f));
        }

        // looks
        if (hasClips && hop && stunT <= 0f && windup <= 0f && atkCd < 1.0f)
        {
            // rigged toads: the hop clip follows the hop itself (legs spring as it leaves the ground, trail in the air,
            // reach for the landing), and the leap's height comes from here
            if (hopT > 0f)
            {
                anim.Hold("Walk", hopT);
                float air = hopT < HopAir ? hopT / HopAir : -1f;
                model.transform.localPosition = baseLocal + Vector3.up * (air >= 0f ? Mathf.Sin(air * Mathf.PI) * height * 0.55f : 0f);
            }
            else { anim.Play("Idle", true, idleRate); model.transform.localPosition = baseLocal; }
        }
        else if (hasClips)
        {
            if (stunT > 0f) anim.Play("Idle", true, 0.3f);
            else if (windup <= 0f && atkCd < 1.0f) {
                if (!anim.Play(moving ? (spd > type.speed * 0.6f ? "Gallop" : "Walk") : "Idle", true, moving ? Mathf.Clamp(spd / 4f, 0.7f, 1.6f) * moveRate : idleRate) && skin != null)
                {
                    // no walk or idle clip (golems): hold the first attack's first frame and sway
                    var atk = AHJson.A(skin, "attack");
                    if (atk != null && atk.Count > 0) anim.Hold((string)atk[0], 0f);
                    model.transform.localRotation = Quaternion.Euler(0, g.ModelYaw, moving ? Mathf.Sin(Time.time * 4f) * 3.5f : 0f);
                }
            }
        }
        else if (floatUp > 0f)
        {
            // wraiths and the risen dead: drift above the ground, bobbing and swaying, leaning into the chase and
            // rearing back before they strike
            phase += dt;
            float bob = Mathf.Sin(phase * 1.8f + home.x) * 0.12f, lean = moving ? 12f : 0f, rear = windup > 0f ? -14f : 0f;
            model.transform.localPosition = baseLocal + Vector3.up * (floatUp + bob) + (windup > 0f ? model.transform.localRotation * Vector3.forward * 0.35f : Vector3.zero);
            model.transform.localRotation = Quaternion.Euler(lean + rear + Mathf.Sin(phase * 1.1f) * 3f, g.ModelYaw + yawOff, Mathf.Sin(phase * 0.8f + home.z) * 4f);
        }
        else if (hop)
        {
            // toads: crouch, spring up nose-first, stretch in the air, tip forward and squash as they land, then sit and
            // breathe until the next hop
            float air = hopT < HopAir ? hopT / HopAir : -1f;                 // 0..1 while airborne
            float rest = air < 0f ? (hopT - HopAir) / (1f - HopAir) : 0f;    // 0..1 while sitting between hops
            float arc = air >= 0f ? Mathf.Sin(air * Mathf.PI) : 0f;
            float pitch = air >= 0f ? Mathf.Lerp(-22f, 14f, air) : 0f;      // nose up at take-off, down for the landing
            float land = air < 0f && hopT > 0f ? Mathf.Clamp01(1f - rest * 3f) : 0f;      // squash just after landing
            float crouch = air < 0f && hopT > 0f ? Mathf.Clamp01((rest - 0.7f) / 0.3f) : 0f;   // gather for the next spring
            float lunge = windup > 0f ? height * 0.35f : 0f;
            model.transform.localPosition = baseLocal + Vector3.up * arc * height * 0.55f + model.transform.localRotation * Vector3.forward * lunge * 0.5f;
            model.transform.localRotation = Quaternion.Euler(windup > 0f ? -10f : pitch, g.ModelYaw, 0f);
            float br = hopT <= 0f ? Mathf.Sin(Time.time * 2.6f + home.x * 1.7f + home.z) * 0.03f : 0f;
            float sq = land * 0.2f + crouch * 0.12f, st = air >= 0f ? arc * 0.12f : 0f;   // squash on the ground, stretch in flight
            model.transform.localScale = Vector3.Scale(baseScale, new Vector3(1f + sq * 0.5f - st * 0.4f - br * 0.4f, 1f - sq + st + br, 1f + sq * 0.3f + st * 0.5f - br * 0.4f));
        }
        else
        {
            // the block-built beasts trot with a little bounce
            phase += dt * (moving ? spd * 3.2f : 0f);
            float bob = moving ? Mathf.Abs(Mathf.Sin(phase)) * 0.06f : 0f;
            float lunge = windup > 0f ? 0.15f : 0f;
            model.transform.localPosition = baseLocal + new Vector3(0, bob, 0) + Vector3.forward * lunge;
        }
    }
}
