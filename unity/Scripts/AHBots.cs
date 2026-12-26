// Ashen Hollow: the land's other travellers. Heroes like you (a class, a look, gear for their level, sometimes a title
// and a mount) who walk the towns, work the forges and looms, fight the beasts out in the lands, gather ore and herbs,
// chat a little and answer when you say hello, so a land never feels empty when nobody else is online.
//
// They are drawn with the same avatar as someone online (AHNetAvatar) but live only on this phone: they never come into
// a party or a trade, never take a beast from you (they only pick ones nobody is fighting, and their blows never turn a
// beast on you, count for your quests or leave loot), never touch a node you are using, and step aside for real players
// (fewer of them when friends are online). Switch them off with /bots off (and back with /bots on).
using System.Collections.Generic;
using UnityEngine;

public class AHBots : MonoBehaviour
{
    public static AHBots I;
    public static bool KeepClear;   // the trailer camera is filming: stay a few steps away from the hero
    public static bool On { get { try { return AHPrefs.GetInt("ah_bots", 1) == 1; } catch { return true; } } set { try { AHPrefs.SetInt("ah_bots", value ? 1 : 0); } catch { } if (AHGame.I != null) LandReady(AHGame.I); } }

    class Bot
    {
        public AHNet.Peer p; public ClassDef cls; public bool artisan, ranged, arabic;
        public Vector3 pos, to; public float yaw, speed, t, life, atkT, stuckT, think;
        public string mode = "idle", mount; public AHMob foe; public AHSpot spot; public Bot partner;
        public readonly List<Vector3> path = new List<Vector3>();
        public bool leaving, town;
        public int dmg;
    }
    readonly List<Bot> bots = new List<Bot>();
    AHGame g; System.Random rnd; float spawnT, drawT, chatT, buildT; static int nextActor = 500000;
    static readonly HashSet<string> usedNames = new HashSet<string>();

    // ---------------- a land opens: a fresh crowd ----------------
    public static void LandReady(AHGame g)
    {
        if (I != null) { Destroy(I.gameObject); I = null; }
        if (g == null || !On || !Allowed()) return;
        var go = new GameObject("AH_Bots");
        I = go.AddComponent<AHBots>(); I.g = g; I.rnd = new System.Random(System.Environment.TickCount);
        usedNames.Clear();
        int n = I.Target(); for (int i = 0; i < n; i++) I.Spawn(false);
        I.spawnT = 8f; I.chatT = I.Range(12f, 25f);
    }
    static bool Allowed()
    {
        string a = AHGame.AreaId ?? "";
        if (a == "isle" || a == "raid" || AHDungeon.IsDungeon(a)) return false;   // the tutorial island, raids and dungeons are yours
        return true;
    }
    float Range(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }
    T Pick<T>(IList<T> l) { return l[rnd.Next(l.Count)]; }
    bool Chance(double p) { return rnd.NextDouble() < p; }

    bool PlayerInTown { get { return g.player != null && g.InTown(g.player.transform.position); } }
    int Target()
    {
        bool mobile = Application.isMobilePlatform;
        int n = PlayerInTown ? (mobile ? 14 : 20) : (mobile ? 7 : 10);   // a busy server: towns crowded, lands lively
        if (g.IsNight) n = Mathf.RoundToInt(n * 0.85f);
        if (!PlayerInTown && g.player != null && BigOne() != null) n += mobile ? 4 : 7;   // word spreads: a world boss draws a crowd
        n -= AHNet.Peers.Count * 2;   // real heroes online take their places
        return Mathf.Max(0, n);
    }

    // ---------------- who they are ----------------
    static readonly string[] SylA = { "Ka", "Ze", "Ly", "Mor", "Thal", "Vi", "Ra", "Sa", "Eld", "Fen", "Gal", "Iv", "Jo", "Kor", "Lu", "Na", "Or", "Qui", "Rhe", "Syl", "Tor", "Ul", "Va", "Wyn", "Xa", "Yr", "Za", "Bel", "Cae", "Dra" };
    static readonly string[] SylB = { "ra", "dor", "lia", "wen", "ric", "nis", "eth", "mir", "ka", "ros", "vyn", "ia", "on", "ys", "ael", "en", "ith", "ara", "us", "el", "ian", "ora", "ek", "is" };
    static readonly string[] Tags = { "Nightfall", "Emberheart", "Stormcaller", "Ashwalker", "Frostbite", "Ironclad", "Moonshade", "Thornveil", "Duskblade", "Wildroot", "Starfall", "Grimward", "Silverleaf", "Blazefury", "Shadowmoth", "Runecarver", "Oakhelm", "Mistral" };
    static readonly string[] ArNames = { "Faisal", "Noura", "Hamad", "Dana", "Jassim", "Maryam", "Yousef", "Sara", "Khaled", "Fatma", "Abdullah", "Lulwa", "Bader", "Hessa", "Mishari", "Reem", "Salem", "Shahad", "Talal", "Ghala" };
    string NewName()
    {
        for (int tries = 0; tries < 30; tries++)
        {
            string n;
            double k = rnd.NextDouble();
            if (k < 0.45) n = Pick(SylA) + Pick(SylB) + (Chance(0.25) ? Pick(SylB) : "");
            else if (k < 0.7) n = Pick(Tags) + (Chance(0.4) ? rnd.Next(2, 99).ToString() : "");
            else n = Pick(ArNames) + (Chance(0.5) ? (Chance(0.5) ? "_" : "") + (Chance(0.5) ? "q8" : rnd.Next(7, 99).ToString()) : "");
            if (Chance(0.12)) n = n.ToLowerInvariant();
            if (usedNames.Contains(n) || (g.player != null && n == g.player.heroName)) continue;
            usedNames.Add(n); return n;
        }
        return "Traveller" + rnd.Next(100, 999);
    }

    // gear for their level: per class and slot, the pieces they can wear from weakest to strongest
    static Dictionary<string, List<string>> gearCache;
    static List<string> GearFor(string cls, string slot)
    {
        if (gearCache == null)
        {
            gearCache = new Dictionary<string, List<string>>();
            var ids = new List<string>(); if (AHDB.Items != null) ids.AddRange(AHDB.Items.Keys);
            foreach (var c in AHClasses.All) foreach (var s in AHItems.GearSlots)
            {
                var l = new List<string>();
                foreach (var id in ids) { var d = AHItems.Get(id); if (d == null || !d.IsGear || d.cosmetic || d.enh > 0 || d.slot != s || !AHItems.CanUse(id, c.id)) continue; l.Add(id); }
                l.Sort((a, b) => Score(AHItems.Get(a)).CompareTo(Score(AHItems.Get(b))));
                gearCache[c.id + "|" + s] = l;
            }
        }
        List<string> r; return gearCache.TryGetValue(cls + "|" + slot, out r) ? r : new List<string>();
    }
    static float Score(ItemDef d) { return d.atk + d.def + d.hp * 0.2f + d.dmg * 10f; }

    int LandLevel()
    {
        var p = g.player; int lv = p != null ? p.level : 10; float sum = 0f; int n = 0;
        if (p != null) foreach (var m in g.mobs) if (m != null && m.type != null && !m.type.elite && !m.type.rare && (m.transform.position - p.transform.position).sqrMagnitude < 3600f) { sum += m.type.lvl; n++; }
        return n > 0 ? Mathf.RoundToInt(sum / n) : lv;
    }

    void Spawn(bool arriving)
    {
        var pl = g.player; if (pl == null) return;
        Vector3 c = pl.transform.position; bool town = g.InTown(c);
        Vector3? at = arriving ? RandPoint(c, 28f, 48f, town) : RandPoint(c, 6f, town ? 36f : 45f, town);
        if (!at.HasValue) return;
        var b = new Bot { pos = at.Value, yaw = Range(0f, 360f), town = g.InTown(at.Value) };
        b.cls = AHClasses.All[rnd.Next(AHClasses.All.Length)];
        b.ranged = b.cls.ranged; b.artisan = Chance(0.35); b.arabic = AHLoc.Arabic ? Chance(0.8) : Chance(0.25);
        int lv = b.town ? Mathf.Clamp((pl.level) + rnd.Next(-12, 30), 4, 70) : Mathf.Clamp(LandLevel() + rnd.Next(-3, 5), 1, 70);
        var look = AHUI.RandomLook(rnd);
        var gear = new List<string>();
        float frac = Mathf.Clamp01(lv / 60f);
        foreach (var s in AHItems.GearSlots)
        {
            var l = GearFor(b.cls.id, s);
            if (l.Count == 0 || (s != "weapon" && s != "chest" && Chance(s == "head" ? 0.45 : s == "cape" ? 0.6 : 0.15))) { gear.Add(""); continue; }
            // around their level, with a little luck either way (so two heroes of a level rarely match)
            int top = Mathf.RoundToInt(frac * (l.Count - 1)), lo = Mathf.Max(0, top - Mathf.Max(2, l.Count / 5));
            int i = Mathf.Clamp(rnd.Next(lo, top + 2), 0, l.Count - 1);
            gear.Add(l[i]);
        }
        string costume = Chance(0.16) ? AHCostumes.All[rnd.Next(AHCostumes.All.Length)].id : "";
        if (costume == "night" && lv < 40) costume = "";
        string title = "";
        if (Chance(0.25)) { var ts = new List<string>(); foreach (var d in AHAch.All) if (!string.IsNullOrEmpty(d.title)) ts.Add(d.title); if (ts.Count > 0) title = Pick(ts); }
        if (!b.town && Chance(0.45) && AHComp.Mounts != null)
        {
            var ms = new List<string>(); foreach (var k in AHComp.Mounts.Keys) if (k != AHPhoenix.Id && !k.Contains("rex") && !k.Contains("tyrant")) ms.Add(k);
            if (ms.Count > 0) b.mount = Pick(ms);
        }
        b.p = new AHNet.Peer { actor = nextActor++, bot = true, name = NewName(), cls = b.cls.id, level = lv, look = JsonUtility.ToJson(look), gear = string.Join(",", gear.ToArray()), costume = costume, title = title, mount = b.mount ?? "", pos = b.pos, yaw = b.yaw, seen = Time.time };
        if (Chance(0.32)) { int gi = rnd.Next(AHClan.BotTags.Length); b.p.guild = AHClan.BotTags[gi]; b.p.guildCol = gi; }   // some belong to guilds
        b.dmg = 0;
        b.life = arriving ? Range(150f, 420f) : Range(60f, 420f);
        bots.Add(b);
        if (arriving) { b.mode = "walk"; b.to = Toward(b.pos, c, 12f, b.town); b.speed = b.town ? 2.3f : 4.6f; if (Chance(0.3)) AHChat.Add("system", b.p.name + AHLoc.T(" is here.", " هنا.")); }
        else Choose(b);
    }

    // ---------------- where they can stand ----------------
    Vector3? RandPoint(Vector3 c, float rMin, float rMax, bool town)
    {
        for (int i = 0; i < 24; i++)
        {
            float a = Range(0f, Mathf.PI * 2f), d = Range(rMin, rMax);
            Vector3 q = c + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d); q.y = 0f;
            if (g.InTown(q) != town || g.Blocked(q, 0.45f) || g.WaterDepth(q) > 0.15f || InsideHall(q) != null) continue;
            return g.Resolve(q, 0.35f);
        }
        return null;
    }
    Vector3 Toward(Vector3 from, Vector3 c, float r, bool town) { var q = RandPoint(c, 3f, r, town); return q ?? from; }
    static AHHollow.Hall InsideHall(Vector3 q)
    {
        if (AHGame.AreaId != "meadow") return null;
        foreach (var h in AHHollow.Halls) if (h != null && h.go != null && h.Contains(q, -0.2f)) return h;
        return null;
    }
    void GoTo(Bot b, Vector3 dest)
    {
        // into a walk-in building: through its door
        b.path.Clear();
        var hin = InsideHall(dest); var hout = InsideHall(b.pos);
        if (hout != null && hout != hin) { b.path.Add(hout.At(0f, 1.2f)); b.path.Add(hout.Door); }
        if (hin != null && hin != hout) { b.path.Add(hin.Door); b.path.Add(hin.At(0f, 1.4f)); }
        b.path.Add(dest);
        b.to = b.path[0]; b.path.RemoveAt(0);
    }

    // ---------------- what they do next ----------------
    static readonly string[] TownIdle = { "Idle", "Idle_FoldArms_Loop|Idle", "Idle_Talking_Loop|Idle", "Sitting_Idle_Loop|Idle", "Dance_Loop|Idle" };
    void Choose(Bot b)
    {
        b.foe = null; b.spot = null; if (b.partner != null) { b.partner.partner = null; b.partner = null; }
        b.p.mounted = false;
        b.town = g.InTown(b.pos);
        double k = rnd.NextDouble();
        if (b.town)
        {
            if (b.artisan && k < 0.45 && Station(b)) return;
            if (!b.artisan && k < 0.12 && Station(b)) return;
            if (k < 0.72) { b.mode = "walk"; b.speed = Chance(0.3) ? 4.4f : 2.2f; GoTo(b, Toward(b.pos, b.pos, 18f, true)); return; }
            if (k < 0.86 && Talk(b)) return;
            b.mode = "idle"; b.t = Range(5f, 16f); string c = TownIdle[rnd.Next(TownIdle.Length)];
            if (c.StartsWith("Dance") && !Chance(0.2)) c = "Idle";
            Clip(b, c, true); return;
        }
        // out in the land: a world boss or a rare close by draws a crowd
        if (Raid(b)) return;
        if (!b.artisan && k < 0.68 && Fight(b)) return;
        if (b.artisan && k < 0.25 && Fight(b)) return;
        if (k < (b.artisan ? 0.9 : 0.82) && Gather(b)) return;
        if (k < 0.93) { b.mode = "walk"; GoTo(b, Toward(b.pos, b.pos, 30f, false)); b.speed = 4.6f; return; }
        b.mode = "idle"; b.t = Range(3f, 9f); Clip(b, Chance(0.3) ? "Consume|Idle" : "Idle", !Chance(0.3));
    }
    bool Station(Bot b)
    {
        var ks = new List<AHSpot>();
        foreach (var s in AHGather.Spots) if (s != null && !s.temp && (s.kind == "furnace" || s.kind == "anvil" || s.kind == "loom" || s.kind == "brew" || s.kind == "jewel" || s.kind == "fire") && (s.pos - b.pos).sqrMagnitude < 2500f && !Taken(s, b)) ks.Add(s);
        if (ks.Count == 0) return false;
        var sp = Pick(ks); b.spot = sp; b.mode = "craft"; b.speed = 2.2f; b.t = Range(10f, 24f);
        GoTo(b, StandAt(sp, b.pos)); return true;
    }
    bool Gather(Bot b)
    {
        var ks = new List<AHSpot>(); var pp = g.player.transform.position;
        foreach (var s in AHGather.Spots) if (s != null && !s.temp && (s.kind == "chop" || s.kind == "mine" || s.kind == "herb") && s.until <= Time.time && (s.pos - b.pos).sqrMagnitude < 1600f && (s.pos - pp).sqrMagnitude > 25f && !Taken(s, b)) ks.Add(s);
        if (ks.Count == 0) return false;
        var sp = Pick(ks); b.spot = sp; b.mode = "gather"; b.speed = 4.6f; b.t = Range(7f, 14f);
        GoTo(b, StandAt(sp, b.pos)); return true;
    }
    bool Fight(Bot b)
    {
        AHMob best = null; float bd = 900f; var pp = g.player.transform.position;
        foreach (var m in g.mobs)
        {
            if (m == null || !m.FreeForBot) continue;
            Vector3 mp = m.transform.position; float d = (mp - b.pos).sqrMagnitude;
            if (d > bd || (mp - pp).sqrMagnitude < 144f || m == g.player.target) continue;   // not one close to you or the one you picked
            bool taken = false; foreach (var o in bots) if (o != b && o.foe == m) { taken = true; break; }
            if (taken) continue;
            best = m; bd = d;
        }
        if (best == null) return false;
        b.foe = best; b.mode = "fight"; b.speed = 4.6f; b.atkT = 0.3f; b.t = 40f;
        b.dmg = Mathf.Max(1, Mathf.RoundToInt(best.type.hp / Range(6f, 10f)));
        return true;
    }
    // a world boss or rare monster nearby: up to eight travellers go and fight it alongside you
    AHMob BigOne()
    {
        var pp = g.player.transform.position; AHMob best = null; float bd = 90f * 90f;
        foreach (var m in g.mobs)
        {
            if (m == null || m.dead || m.type == null) continue;
            if (!(AHEvents.IsWorldBoss(m.type.id) || m.type.rare)) continue;
            float d = (m.transform.position - pp).sqrMagnitude; if (d < bd) { bd = d; best = m; }
        }
        return best;
    }
    bool Raid(Bot b)
    {
        var m = BigOne(); if (m == null) return false;
        int on = 0; foreach (var o in bots) if (o.mode == "raid") on++;
        if (on >= 8 || (b.artisan && Chance(0.6))) return false;
        b.foe = m; b.mode = "raid"; b.speed = 5f; b.atkT = Range(0.2f, 1.2f); b.t = 90f;
        b.dmg = Mathf.Max(1, Mathf.RoundToInt(m.type.hp / Range(140f, 220f)));
        if (Chance(0.25)) SayLater(b, b.arabic ? Pick(new[] { "الزعيم طلع!", "يلا نهجم", "تجمعوا!" }) : Pick(new[] { "world boss up!", "everyone here!", "go go go", "pull it to the open" }), Range(0.5f, 3f));
        return true;
    }
    bool Talk(Bot b)
    {
        foreach (var o in bots) if (o != b && o.partner == null && o.town && o.mode != "fight" && (o.pos - b.pos).sqrMagnitude < 400f && !o.leaving)
        {
            o.spot = null; o.foe = null; o.p.mounted = false; b.partner = o; o.partner = b; b.mode = "talk"; o.mode = "talk"; float t = Range(8f, 18f); b.t = o.t = t;
            Vector3 mid = (b.pos + o.pos) * 0.5f, side = (o.pos - b.pos); side.y = 0; side = side.sqrMagnitude > 0.01f ? side.normalized : Vector3.right;
            b.speed = o.speed = 2.2f;
            GoTo(b, g.Resolve(mid - side * 0.8f, 0.35f)); GoTo(o, g.Resolve(mid + side * 0.8f, 0.35f));
            return true;
        }
        return false;
    }
    bool Taken(AHSpot s, Bot me) { foreach (var o in bots) if (o != me && o.spot == s) return true; return AHGather.Busy && AHGather.actSpot == s; }
    Vector3 StandAt(AHSpot s, Vector3 from)
    {
        Vector3 d = from - s.pos; d.y = 0; if (d.sqrMagnitude < 0.01f) d = Vector3.forward;
        float r = Mathf.Max(0.9f, (s.reach > 0f ? s.reach : 1.4f) * 0.75f);
        return g.Resolve(s.pos + d.normalized * r, 0.35f);
    }
    static void Clip(Bot b, string c, bool loop, float speed = 1f) { if (b.p.clip != c) { b.p.clip = c; b.p.loop = loop; b.p.speed = speed; } }

    // ---------------- every frame ----------------
    void Update()
    {
        if (g == null || g.player == null) return;
        float dt = Time.deltaTime; if (dt <= 0f) return;
        bool hidden = AHInterior.Inside || !On;
        var pp = g.player.transform.position;
        // keep the land as busy as it should be
        if ((spawnT -= dt) <= 0f)
        {
            spawnT = Range(6f, 15f);
            int want = Target(), have = 0; foreach (var b in bots) if (!b.leaving) have++;
            if (have < want) Spawn(true);
            else if (have > want + 1) foreach (var b in bots) if (!b.leaving) { b.leaving = true; b.life = 0f; break; }
        }
        for (int i = bots.Count - 1; i >= 0; i--)
        {
            var b = bots[i];
            float dp = (b.pos - pp).magnitude;
            if (dp > 110f || (b.leaving && (dp > 50f || b.life < -30f))) { Remove(b); continue; }
            b.life -= dt;
            if (b.life <= 0f && !b.leaving && b.mode != "fight" && b.mode != "duel") { b.leaving = true; b.mode = "walk"; b.speed = b.town ? 2.3f : 4.6f; Vector3 away = b.pos - pp; away.y = 0; away = away.sqrMagnitude > 1f ? away.normalized : Vector3.forward; GoTo(b, g.Resolve(b.pos + away * 60f, 0.35f)); }
            if (!b.town && b.mode != "raid" && !b.leaving && (b.think -= dt) <= 0f) { b.think = Range(4f, 8f); if (BigOne() != null && Chance(0.5)) Raid(b); }
            Think(b, dt, dp);
            if (KeepClear && dp < 7f) { Vector3 aw = b.pos - pp; aw.y = 0f; if (aw.sqrMagnitude < 0.01f) aw = Vector3.right; b.pos = g.Resolve(b.pos + aw.normalized * (7f - dp), 0.35f); }
            b.p.pos = b.pos; b.p.yaw = b.yaw; b.p.seen = Time.time;
        }
        Chatter(dt, pp);
        // draw the closest ones (each is a whole hero: only so many at once, and one new one at a time)
        if ((drawT -= dt) <= 0f)
        {
            drawT = 0.5f;
            int max = Application.isMobilePlatform ? 9 : 18;
            var near = new List<Bot>(bots); near.Sort((a, c) => (a.pos - pp).sqrMagnitude.CompareTo((c.pos - pp).sqrMagnitude));
            for (int i = 0; i < near.Count; i++)
            {
                var b = near[i]; bool want = !hidden && i < max && (b.pos - pp).sqrMagnitude < 55f * 55f;
                if (!want && b.p.avatar != null) { Destroy(b.p.avatar.gameObject); b.p.avatar = null; }
                if (want && b.p.avatar == null && buildT <= 0f) { b.p.avatar = AHNetAvatar.Make(g, b.p); b.p.avatar.transform.SetParent(transform, true); buildT = 0.35f; }
            }
        }
        buildT -= dt;
    }
    void Remove(Bot b)
    {
        if (b.p.avatar != null) Destroy(b.p.avatar.gameObject);
        if (b.partner != null) { b.partner.partner = null; b.partner.t = Mathf.Min(b.partner.t, 1f); }
        usedNames.Remove(b.p.name); bots.Remove(b);
    }

    void Think(Bot b, float dt, float dp)
    {
        // walking somewhere first
        if (b.mode == "walk" || ((b.mode == "craft" || b.mode == "gather" || b.mode == "talk") && !Arrived(b)))
        {
            if (Step(b, dt)) { if (b.path.Count > 0) { b.to = b.path[0]; b.path.RemoveAt(0); } else if (b.mode == "walk") { if (!b.leaving) Choose(b); } }
            return;
        }
        if (b.mode == "duel") { DuelThink(b, dt); return; }
        switch (b.mode)
        {
            case "fight":
                {
                    var m = b.foe;
                    if (m == null || m.dead || !(m.FightingBot || m.FreeForBot) || (b.t -= dt) <= 0f)
                    {
                        if (m != null && m.dead) { b.mode = "loot"; b.t = Range(1.2f, 2.4f); Face(b, m.transform.position); Clip(b, "Interact|Idle", true); }
                        else Choose(b);
                        return;
                    }
                    Vector3 mp = m.transform.position; float reach = (b.ranged ? 7f : 1.6f) + m.type.radius;
                    if ((mp - b.pos).magnitude > reach) { b.to = mp - (mp - b.pos).normalized * (reach - 0.4f); b.path.Clear(); Step(b, dt); return; }
                    Face(b, mp);
                    if ((b.atkT -= dt) <= 0f)
                    {
                        b.atkT = Mathf.Max(0.8f, b.cls.atkCd * Range(1.3f, 1.8f));
                        string clip = b.ranged ? (b.cls.id == "ranger" ? "Pistol_Shoot|Shoot" : "Spell_Simple_Shoot|Shoot") : ((b.p.beat & 1) == 0 ? "Sword_Regular_A|1H_Melee_Attack" : "Sword_Regular_B|1H_Melee_Attack");
                        b.p.clip = clip; b.p.loop = false; b.p.speed = 1.3f; b.p.beat++;
                        m.BotHit(Mathf.Max(1, Mathf.RoundToInt(b.dmg * Range(0.8f, 1.2f))), b.pos, dp < 22f);
                    }
                    return;
                }
            case "raid":
                {
                    var m = b.foe;
                    if (m == null || m.dead || (b.t -= dt) <= 0f)
                    {
                        if (m != null && m.dead && Chance(0.4)) Say(b, b.arabic ? Pick(new[] { "كفو!", "ههه خلصناه", "مبروك يا شباب" }) : Pick(new[] { "gg!", "ez", "nice one all", "gg wp" }));
                        Choose(b); return;
                    }
                    Vector3 mp = m.transform.position; float reach = (b.ranged ? 9f : 2.2f) + m.type.radius;
                    // spread round it, not all in one spot
                    Vector3 around = mp + Quaternion.Euler(0f, (b.p.actor % 12) * 30f, 0f) * Vector3.forward * reach * 0.9f;
                    if ((mp - b.pos).magnitude > reach + 0.5f) { b.to = around; b.path.Clear(); Step(b, dt); return; }
                    Face(b, mp);
                    if ((b.atkT -= dt) <= 0f)
                    {
                        b.atkT = Mathf.Max(0.8f, b.cls.atkCd * Range(1.2f, 1.7f));
                        string clip = b.ranged ? (b.cls.id == "ranger" ? "Pistol_Shoot|Shoot" : "Spell_Simple_Shoot|Shoot") : ((b.p.beat & 1) == 0 ? "Sword_Regular_A|1H_Melee_Attack" : "Sword_Regular_B|1H_Melee_Attack");
                        b.p.clip = clip; b.p.loop = false; b.p.speed = 1.3f; b.p.beat++;
                        m.BotHitBig(Mathf.Max(1, Mathf.RoundToInt(b.dmg * Range(0.8f, 1.2f))), dp < 25f);
                        if (b.ranged) AHSpark.Burst(mp + Vector3.up * (1f + m.type.radius * 0.5f), b.cls.color, 5, 2.5f, 0.3f, 0.12f, 0.5f);
                    }
                    return;
                }
            case "craft":
                if (b.spot != null) Face(b, b.spot.pos);
                Clip(b, b.spot != null && b.spot.kind == "fire" ? "Interact|Idle" : "Work_Hammer|Interact", true);
                if ((b.t -= dt) <= 0f) Choose(b);
                return;
            case "gather":
                {
                    var s = b.spot;
                    if (s == null || s.until > Time.time || (AHGather.Busy && AHGather.actSpot == s)) { Choose(b); return; }
                    Face(b, s.pos);
                    Clip(b, s.kind == "chop" ? "Work_Chop|Chop|Interact" : s.kind == "mine" ? "Work_Mine|Chop|Interact" : "Work_Gather|Harvest|Interact", true);
                    if ((b.t -= dt) <= 0f) Choose(b);
                    return;
                }
            case "talk":
                if (b.partner == null) { Choose(b); return; }
                Face(b, b.partner.pos);
                Clip(b, "Idle_Talking_Loop|Idle", true);
                if ((b.t -= dt) <= 0f) Choose(b);
                return;
            case "loot":
            case "idle":
                // someone walks past close by: a nod now and then
                if (b.mode == "idle" && dp < 5f && b.think <= 0f) { b.think = 30f; if (Chance(0.35)) { Face(b, g.player.transform.position); Clip(b, "Yes|Idle", false); } }
                b.think -= dt;
                if ((b.t -= dt) <= 0f) Choose(b);
                return;
        }
    }
    bool Arrived(Bot b) { return b.path.Count == 0 && (b.to - b.pos).sqrMagnitude < 0.09f; }
    void Face(Bot b, Vector3 at) { Vector3 d = at - b.pos; d.y = 0; if (d.sqrMagnitude > 0.001f) b.yaw = Mathf.MoveTowardsAngle(b.yaw, Quaternion.LookRotation(d).eulerAngles.y, 540f * Time.deltaTime); }
    // a step toward b.to; true once there
    bool Step(Bot b, float dt)
    {
        Vector3 d = b.to - b.pos; d.y = 0; float dist = d.magnitude;
        bool ride = !string.IsNullOrEmpty(b.mount) && !b.town && (dist > 18f || b.p.mounted && dist > 3f) && b.mode != "fight";
        b.p.mounted = ride;
        float spd = ride ? 8.5f : b.speed;
        if (dist < 0.3f) { Clip(b, "Idle", true); return true; }
        Vector3 dir = d / dist; float step = Mathf.Min(spd * dt, dist);
        Vector3 np = g.Resolve(b.pos + dir * step, 0.35f), moved = np - b.pos; moved.y = 0;
        b.pos = np; Face(b, b.pos + dir);
        Clip(b, ride ? "Ride|Idle" : spd > 3.5f ? "Running_A" : "Walking_A|Running_A", true, ride || spd > 3.5f ? 1f : 0.9f);
        // walled in: try something else
        if (moved.magnitude < step * 0.3f) { if ((b.stuckT += dt) > 1.2f) { b.stuckT = 0f; b.path.Clear(); if (b.leaving) { b.life = -100f; } else Choose(b); return false; } }
        else b.stuckT = 0f;
        return false;
    }

    // ---------------- a few words now and then ----------------
    static readonly string[] TownEn = { "anyone up for the Ashen Deep?", "WTS copper ore, cheap", "WTB iron bars, paying well", "LF2M for the boss in Fossil Lands", "first day here, any tips?", "Rosa's stew is so good lol", "the forge is busy today", "how do you get the phoenix mount??", "selling bronze sword, pm me", "brb", "lag?", "this town is so chill", "who's crafting rings? need one", "the bell tower view is nice at night", "where's the barber?", "finally hit my next tier in mining!", "guild recruiting, all levels welcome", "anyone know when the siege starts?" };
    static readonly string[] TownAr = { "أحد يبي يروح الأعماق الرماد؟", "أبيع خام نحاس رخيص", "أشتري سبائك حديد", "نبي اثنين للزعيم في أراضي الأحافير", "أول يوم لي هني، عندكم نصايح؟", "ستيو روزا خطير 😂", "الحداد زحمة اليوم", "شلون أحصل الفينيق؟", "ثواني راجع", "في لاق؟", "اللعبة رايقة", "أحد يصنع خواتم؟", "قلد يجند، كل المستويات", "متى يبدأ الحصار؟" };
    static readonly string[] FieldEn = { "this one hits hard", "anyone seen the golden boar?", "rare spawn near the river!", "lol died again", "need help here", "great spot for ore", "inv pls", "almost level up", "careful, wolves pack up here", "night beasts are out" };
    static readonly string[] FieldAr = { "هذا يضرب قوي", "أحد شاف الخنزير الذهبي؟", "في نادر عند النهر!", "مت مرة ثانية 😂", "أحد يساعدني؟", "مكان حلو للخام", "قربت ألفل", "انتبهوا الذياب هني" };
    void Chatter(float dt, Vector3 pp)
    {
        if ((chatT -= dt) > 0f || bots.Count == 0) return;
        chatT = PlayerInTown ? Range(25f, 70f) : Range(45f, 110f);
        var near = new List<Bot>(); foreach (var b in bots) if ((b.pos - pp).sqrMagnitude < 40f * 40f && !b.leaving) near.Add(b);
        if (near.Count == 0) return;
        var s = Pick(near);
        Say(s, s.town ? (s.arabic ? Pick(TownAr) : Pick(TownEn)) : (s.arabic ? Pick(FieldAr) : Pick(FieldEn)));
    }
    void Say(Bot b, string t)
    {
        if (!bots.Contains(b)) return;
        AHChat.Add("say", b.p.name + ": " + t);
        if (b.p.avatar != null) b.p.avatar.Say(t);
    }
    void SayLater(Bot b, string t, float wait) { StartCoroutine(Later(wait, () => Say(b, t))); }
    static System.Collections.IEnumerator Later(float t, System.Action a) { yield return new WaitForSeconds(t); a(); }
    Bot NearestTo(Vector3 p, float r) { Bot best = null; float bd = r * r; foreach (var b in bots) { float d = (b.pos - p).sqrMagnitude; if (d < bd && !b.leaving) { bd = d; best = b; } } return best; }

    // you said something: someone close by may answer
    public static void OnPlayerSay(string text)
    {
        if (I == null || I.g == null || I.g.player == null || string.IsNullOrEmpty(text)) return;
        var me = I; var pp = me.g.player.transform.position;
        string t = text.ToLowerInvariant();
        bool hello = t.StartsWith("hi") || t.StartsWith("hey") || t.StartsWith("hello") || t.StartsWith("yo") || t.Contains("salam") || t.Contains("سلام") || t.StartsWith("هلا") || t.StartsWith("مرحبا");
        var b = me.NearestTo(pp, 25f); if (b == null) return;
        if (hello && me.Chance(0.75))
        {
            string[] en = { "hi!", "hey", "yo", "hello there", "hiii", "o/" }, ar = { "وعليكم السلام", "هلا والله", "هلا", "مرحبا!", "هلا فيك" };
            me.SayLater(b, b.arabic || t.Contains("سلام") ? me.Pick(ar) : me.Pick(en), me.Range(1.2f, 3f));
            var b2 = me.NearestTo(b.pos + Vector3.right * 0.01f, 25f);
            if (b2 != null && b2 != b && me.Chance(0.3)) me.SayLater(b2, b2.arabic ? "هلا" : "hey", me.Range(3f, 5f));
        }
        else if (t.Contains("?") && me.Chance(0.4))
        {
            string[] en = { "not sure, sorry", "check the map", "ask the guards in town", "no idea lol", "I think it's past the river" }, ar = { "ما أدري والله", "شوف الخريطة", "اسأل الحراس", "ما أعرف 😅" };
            me.SayLater(b, b.arabic ? me.Pick(ar) : me.Pick(en), me.Range(2f, 4.5f));
        }
        else if ((t.Contains("lol") || t.Contains("haha") || t.Contains("😂")) && me.Chance(0.35)) me.SayLater(b, b.arabic ? "😂😂" : "lol", me.Range(1.5f, 3f));
        // a wave back
        if (hello && b.p != null) { me.Face(b, pp); Clip(b, "Yes|Idle", false); b.p.beat++; }
    }
    // you levelled up: congratulations from whoever saw it
    public static void OnPlayerLevel()
    {
        if (I == null || I.g == null || I.g.player == null) return;
        var me = I; var pp = me.g.player.transform.position;
        var b = me.NearestTo(pp, 30f); if (b == null || !me.Chance(0.6)) return;
        string[] en = { "gz!", "grats!", "gz 🎉", "nice, gz" }, ar = { "مبروك!", "مبروك اللفل 🎉", "كفو" };
        me.SayLater(b, b.arabic ? me.Pick(ar) : me.Pick(en), me.Range(1.5f, 3.5f));
    }
    // ---------- duels (AHDuel): a traveller squares up to the hero ----------
    public static AHNet.Peer Nearest(Vector3 at, float max)
    {
        if (I == null) return null; Bot best = null; float bd = max * max;
        foreach (var b in I.bots) { if (b.leaving || b.artisan || b.p.avatar == null || b.mode == "raid") continue; float d = (b.pos - at).sqrMagnitude; if (d < bd) { bd = d; best = b; } }
        return best != null ? best.p : null;
    }
    static Bot Find(int actor) { if (I == null) return null; foreach (var b in I.bots) if (b.p.actor == actor) return b; return null; }
    public static ClassDef ClassOf(int actor) { var b = Find(actor); return b != null ? b.cls : null; }
    public static void DuelStart(int actor) { var b = Find(actor); if (b == null) return; b.mode = "duel"; b.life = Mathf.Max(b.life, 200f); b.leaving = false; b.path.Clear(); b.atkT = 1.2f; b.p.mounted = false; b.mount = null; b.p.mount = ""; }
    public static void DuelEnd(int actor, bool botWon)
    {
        var b = Find(actor); if (b == null || I == null) return;
        I.Say(b, botWon ? (b.arabic ? I.Pick(new[] { "قوي بس مو أقوى مني 😎", "مرة ثانية؟", "gg" }) : I.Pick(new[] { "gg, close one", "ez", "train more and come back :)", "gg wp" }))
                        : (b.arabic ? I.Pick(new[] { "كفو عليك!", "والله قوي", "gg بطل" }) : I.Pick(new[] { "gg, you're good!", "wow ok you win", "gg wp, rematch later", "nice moves" })));
        Clip(b, botWon ? "Cheer|Yes|Idle" : "Yes|Idle", false); b.p.beat++;
        b.mode = "idle"; b.t = 3f;
    }
    void DuelThink(Bot b, float dt)
    {
        var p = g.player; if (p == null || !AHDuel.With(b.p.actor)) { b.mode = "idle"; b.t = 1f; return; }
        Vector3 pp = p.transform.position; float reach = b.ranged ? 6.5f : 1.7f;
        if (!AHDuel.Fighting) { Face(b, pp); Clip(b, "Idle", true); return; }
        if ((pp - b.pos).magnitude > reach) { b.to = pp - (pp - b.pos).normalized * (reach - 0.3f); b.path.Clear(); b.speed = 4.2f; Step(b, dt); return; }
        Face(b, pp);
        if ((b.atkT -= dt) <= 0f)
        {
            b.atkT = Mathf.Max(0.9f, b.cls.atkCd * Range(1.1f, 1.5f));
            string clip = b.ranged ? (b.cls.id == "ranger" ? "Pistol_Shoot|Shoot" : "Spell_Simple_Shoot|Shoot") : ((b.p.beat & 1) == 0 ? "Sword_Regular_A|1H_Melee_Attack" : "Sword_Regular_B|1H_Melee_Attack");
            b.p.clip = clip; b.p.loop = false; b.p.speed = 1.3f; b.p.beat++;
            if (b.ranged) AHSpark.Burst(pp + Vector3.up * 1.2f, b.cls.color, 5, 2.5f, 0.3f, 0.12f, 0.5f);
            AHDuel.BotStrike(b.p.actor);
        }
    }
    public static int Count { get { return I != null ? I.bots.Count : 0; } }
    public static void ForEach(System.Action<Vector3> a) { if (I == null) return; foreach (var b in I.bots) a(b.pos); }
    void OnDestroy() { foreach (var b in bots) if (b.p.avatar != null) Destroy(b.p.avatar.gameObject); bots.Clear(); if (I == this) I = null; }
}
