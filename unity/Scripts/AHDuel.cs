// Ashen Hollow: duels. Challenge another player in the same land (Online list → Duel) or one of the travellers
// (/duel, or they challenge you now and then). A ring of fire marks the arena, 3-2-1, and you fight with everything you
// have: attacks, spells, dodges. Nobody dies: the first one brought to 0 loses (and stands back up at full health).
// Leave the ring for 3 seconds and you forfeit; after 90 seconds whoever has more health left wins.
// Damage is fair across levels: a blow counts the share of the foe's health it would take from a champion of their
// level, so gear and skill matter, not just numbers. Wins, streaks and your best streak are kept; the land hears about it.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class AHDuel
{
    public const byte EvReq = 40, EvReply = 41, EvHit = 42, EvEnd = 43, EvState = 44;
    const float Radius = 11f, Limit = 90f, Big = 1e7f;
    enum St { None, Asking, Count, Fight, Over }
    static St st; static int foe = -1; static bool bot; static string foeName = "", foeCls = "";
    static int foeLv = 1; static float foeHp, foeMax, t, outT, botHitK; static Vector3 centre;
    static AHMob proxy; static LineRenderer ring; static GameObject ringGo;

    public static bool Active { get { return st == St.Count || st == St.Fight; } }
    public static bool Fighting { get { return st == St.Fight; } }
    public static bool With(int actor) { return Active && foe == actor; }
    public static int Wins { get { return AHPrefs.GetInt("ah_duel_w", 0); } }
    public static int Losses { get { return AHPrefs.GetInt("ah_duel_l", 0); } }
    public static int Streak { get { return AHPrefs.GetInt("ah_duel_s", 0); } }
    public static int Best { get { return AHPrefs.GetInt("ah_duel_b", 0); } }

    // a champion of that level: the measure every blow is counted against
    static float Scale(int lv) { return 9f * Mathf.Pow(Mathf.Max(1, lv), 1.3f) * 3.5f; }

    // ---------------- asking ----------------
    public static void Challenge(AHGame g, int actor)
    {
        if (Active || st == St.Asking) { g.ui.Toast(AHLoc.T("You are already in a duel.", "أنت في مبارزة بالفعل."), 2f); return; }
        if (!CanHere()) { g.ui.Toast(AHLoc.T("No duels here.", "لا مبارزات هنا."), 2f); return; }
        AHNet.Peer pe; if (!AHNet.Peers.TryGetValue(actor, out pe)) return;
        if ((pe.pos - g.player.transform.position).magnitude > 30f) { g.ui.Toast(AHLoc.T("Get closer to " + pe.name + " first.", "اقترب من " + pe.name + " أولاً."), 2.5f); return; }
        st = St.Asking; foe = actor; t = 0f;
        var c = (pe.pos + g.player.transform.position) * 0.5f;
        AHNet.Raise(EvReq, new object[] { c.x, c.z }, new[] { actor });
        g.ui.Toast(AHLoc.T("You challenged " + pe.name + " to a duel.", "تحدّيت " + pe.name + " في مبارزة."), 2.5f);
    }
    // a traveller: the nearest one, from /duel
    public static void ChallengeTraveller(AHGame g)
    {
        if (Active || st == St.Asking) { g.ui.Toast(AHLoc.T("You are already in a duel.", "أنت في مبارزة بالفعل."), 2f); return; }
        if (!CanHere()) { g.ui.Toast(AHLoc.T("No duels here.", "لا مبارزات هنا."), 2f); return; }
        var b = AHBots.Nearest(g.player.transform.position, 25f);
        if (b == null) { g.ui.Toast(AHLoc.T("Nobody close enough to duel. Stand near another hero.", "لا أحد قريب للمبارزة. قف قرب بطل آخر."), 3f); return; }
        StartBot(g, b);
    }
    static bool CanHere()
    {
        string a = AHGame.AreaId;
        return !(AHDungeon.IsDungeon(a) || a == "raid" || a == AHTraining.Area || AHInterior.Inside || AHCine.Active || AHPrologue.Running);
    }

    static void StartBot(AHGame g, AHNet.Peer b)
    {
        b.level = Mathf.Max(1, g.player.level + Random.Range(-2, 3));   // a traveller of about your strength steps up
        bot = true; botPeer = b; foe = b.actor; foeName = b.name; foeLv = b.level;
        var cd = AHBots.ClassOf(b.actor); foeCls = cd != null ? cd.name : b.cls;
        foeMax = Scale(foeLv); foeHp = foeMax;
        // a traveller hits about as hard as you would want a fair fight to be: a good fight lasts 20-40 s
        botHitK = Mathf.Clamp(1f + (foeLv - g.player.level) * 0.04f, 0.7f, 1.4f);
        AHBots.DuelStart(b.actor);
        Begin(g, (b.pos + g.player.transform.position) * 0.5f);
        AHChat.Add("system", AHLoc.T("Duel: " + foeName + " (lv " + foeLv + ")", "مبارزة: " + foeName + " (مستوى " + foeLv + ")"));
    }

    // ---------------- the fight ----------------
    static void Begin(AHGame g, Vector3 c)
    {
        st = St.Count; t = 0f; outT = 0f; centre = c; centre.y = 0f;
        var p = g.player;
        if (p.mounted) AHComp.Dismount(g, true);
        var tp = new AHMobType { id = "duelfoe", name = foeName, model = "", lvl = foeLv, hp = Mathf.RoundToInt(Big), dmg = 0, xp = 0, gold = 0, speed = 0f, radius = 0.55f, aggro = 0f, atkCd = 99f, respawn = 1e9f, noSkin = true };
        proxy = AHMob.Create(g, tp, PeerPos(c)); proxy.add = true; proxy.enabled = false; g.mobs.Add(proxy);
        foreach (var r in proxy.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        foreach (var col in proxy.GetComponentsInChildren<Collider>(true)) col.enabled = false;
        Ring(true);
        AHSound.Play("level");
        Hud(true);
    }
    static AHNet.Peer botPeer;
    static Vector3 PeerPos(Vector3 fallback) { AHNet.Peer pe = bot ? botPeer : null; if (!bot) AHNet.Peers.TryGetValue(foe, out pe); return pe != null ? pe.pos : fallback; }

    public static void Tick(AHGame g, float dt)
    {
        if (g == null || g.player == null) return;
        Offer(g, dt);
        if (st == St.Asking) { if ((t += dt) > 30f) { st = St.None; foe = -1; } return; }
        if (!Active) { if (st == St.Over && (t += dt) > 0.5f) st = St.None; return; }
        var p = g.player;
        AHNet.Peer pe = bot ? botPeer : null; if (!bot) AHNet.Peers.TryGetValue(foe, out pe);
        if (bot && AHBots.ClassOf(foe) == null) pe = null;   // the traveller wandered off
        if (pe == null || (!bot && Time.time - pe.seen > 10f)) { End(g, 0, AHLoc.T(foeName + " left.", "غادر " + foeName + ".")); return; }
        t += dt;
        // the stand-in your blows land on, kept where they are
        if (proxy != null)
        {
            float frac = Mathf.Clamp(foeHp / Mathf.Max(1f, foeMax), 0.01f, 1f), want = Big * frac;
            float dealt = want - proxy.hp;
            proxy.transform.position = pe.pos;
            if (dealt > 0.5f && st == St.Fight) Hit(g, dealt);
            if (proxy.dead) { proxy.dead = false; }
            proxy.hp = Big * Mathf.Clamp(foeHp / Mathf.Max(1f, foeMax), 0.01f, 1f);
        }
        if (!bot) { foeHp = Mathf.Min(foeHp, Mathf.Max(0f, pe.hp)); foeMax = Mathf.Max(1, pe.maxHp); }
        if (st == St.Count)
        {
            int n = 3 - Mathf.FloorToInt(t);
            HudCount(n > 0 ? n.ToString() : AHLoc.T("FIGHT!", "قاتل!"));
            if (t >= 3f) { st = St.Fight; t = 0f; AHSound.Play("roar"); AHJuice.Shake(0.1f, 0.3f); }
            p.hp = Mathf.Max(p.hp, p.maxHp);   // everyone starts whole
            if (bot) foeHp = foeMax;
            return;
        }
        HudCount(t > 0.8f ? "" : AHLoc.T("FIGHT!", "قاتل!"));
        // the ring: stay inside it
        Vector3 d = p.transform.position - centre; d.y = 0f;
        if (d.magnitude > Radius + 0.5f) { outT += dt; if (g.ui != null && outT < dt * 2f) g.ui.Toast(AHLoc.T("Back into the ring!", "عد إلى الحلبة!"), 1.5f); if (outT > 3f) { Lose(g, AHLoc.T("You left the ring.", "خرجت من الحلبة.")); return; } }
        else outT = 0f;
        if (bot && foeHp <= 0f) { Win(g); return; }
        if (t > Limit)
        {
            float mine = p.hp / Mathf.Max(1f, p.maxHp), theirs = foeHp / Mathf.Max(1f, foeMax);
            if (bot) { if (mine >= theirs) Win(g); else Lose(g, AHLoc.T("Time! They had more left.", "انتهى الوقت! كان لديه أكثر.")); }
            else End(g, 0, AHLoc.T("Time! A draw.", "انتهى الوقت! تعادل."));
            return;
        }
        HudBar(pe);
    }

    // one of your blows on the stand-in: counted fairly and sent on
    static void Hit(AHGame g, float raw)
    {
        float share = raw / Scale(g.player.level);   // the part of a champion of your own level the blow would take
        float dmg = share * foeMax;
        if (bot) { foeHp -= dmg; }
        else { foeHp -= dmg; AHNet.Raise(EvHit, Mathf.Max(1, Mathf.RoundToInt(dmg)), new[] { foe }); }
    }

    // a traveller's swing at you
    public static void BotStrike(int actor)
    {
        var g = AHGame.I; if (g == null || !Fighting || !bot || actor != foe) return;
        var p = g.player; float hit = p.maxHp * Random.Range(0.045f, 0.075f) * botHitK;
        p.Hurt(PvP(p, hit), null);
    }
    // armour counts for half in a duel (full armour would make a tank unbeatable)
    static float PvP(AHPlayer p, float hit) { return hit / Mathf.Max(0.1f, Mathf.Sqrt(Mathf.Clamp01(1f - p.ArmorCut))); }

    // AHPlayer.Hurt: a duel never kills. True when the blow ended the duel instead.
    public static bool Guard(AHPlayer p)
    {
        if (!Active || p.hp > 0f) return false;
        p.hp = 1f;
        Lose(AHGame.I, AHLoc.T(foeName + " wins the duel.", "فاز " + foeName + " بالمبارزة."));
        return true;
    }

    static void Win(AHGame g)
    {
        int w = Wins + 1, s = Streak + 1;
        AHPrefs.SetInt("ah_duel_w", w); AHPrefs.SetInt("ah_duel_s", s); if (s > Best) AHPrefs.SetInt("ah_duel_b", s);
        long coins = 0;
        string day = System.DateTime.Now.ToString("yyyyMMdd"); int today = AHPrefs.GetString("ah_duel_day", "") == day ? AHPrefs.GetInt("ah_duel_today", 0) : 0;
        if (today < 5) { coins = (bot ? 4L : 8L) * System.Math.Max(1L, AHDB.CU); g.player.bag.money += coins; g.player.bag.Touch(); AHPrefs.SetString("ah_duel_day", day); AHPrefs.SetInt("ah_duel_today", today + 1); }
        if (bot) AHBots.DuelEnd(foe, false);
        else { AHNet.SendChat(AHLoc.T("won a duel against " + foeName + "!", "فاز في مبارزة ضد " + foeName + "!")); }
        g.player.Emote("cheer");
        End(g, 1, AHLoc.T("You defeated " + foeName + "!", "هزمت " + foeName + "!") + (s >= 3 ? AHLoc.T("  ·  " + s + " wins in a row", "  ·  " + s + " انتصارات متتالية") : "") + (coins > 0 ? "  ·  +" + AHItems.MoneyText(coins) : ""));
        AHPrefs.Save();
    }
    static void Lose(AHGame g, string why)
    {
        AHPrefs.SetInt("ah_duel_l", Losses + 1); AHPrefs.SetInt("ah_duel_s", 0);
        if (bot) AHBots.DuelEnd(foe, true);
        else AHNet.Raise(EvEnd, "lost", new[] { foe });
        End(g, -1, why);
    }
    static void End(AHGame g, int result, string line)
    {
        st = St.Over; t = 0f;
        var p = g.player; p.hp = p.maxHp; p.mana = p.maxMana;
        if (proxy != null) { g.mobs.Remove(proxy); Object.Destroy(proxy.gameObject); proxy = null; }
        Ring(false); Hud(false);
        if (g.ui != null) g.ui.Banner(result > 0 ? AHLoc.T("VICTORY", "انتصار") : result < 0 ? AHLoc.T("DEFEAT", "هزيمة") : AHLoc.T("DUEL OVER", "انتهت المبارزة"), line + "  ·  " + Wins + "–" + Losses);
        AHSound.Play(result > 0 ? "level" : "hurt");
        foe = -1; botPeer = null;
    }
    public static void LandReady(AHGame g) { if (Active || st == St.Asking) { st = St.None; foe = -1; Ring(false); Hud(false); proxy = null; } }

    // ---------------- online ----------------
    public static void OnEvent(AHGame g, byte code, int from, AHNet.Peer peer, object data)
    {
        switch (code)
        {
            case EvReq:
                {
                    if (peer == null) return;
                    var d = data as object[]; if (d == null || d.Length < 2) return;
                    if (Active || st == St.Asking || !CanHere()) { AHNet.Raise(EvReply, false, new[] { from }); return; }
                    Vector3 c = new Vector3((float)d[0], 0f, (float)d[1]);
                    g.ui.NetAsk(AHLoc.T(peer.name + " (lv " + peer.level + ") challenges you to a duel!", peer.name + " (مستوى " + peer.level + ") يتحداك في مبارزة!"),
                        () => { AHNet.Raise(EvReply, true, new[] { from }); Online(g, peer, c); },
                        () => AHNet.Raise(EvReply, false, new[] { from }));
                    return;
                }
            case EvReply:
                {
                    if (st != St.Asking || from != foe || peer == null) return;
                    if (!(data is bool) || !(bool)data) { st = St.None; foe = -1; g.ui.Toast(AHLoc.T(peer.name + " declined.", "رفض " + peer.name + "."), 2.5f); return; }
                    Online(g, peer, (peer.pos + g.player.transform.position) * 0.5f);
                    return;
                }
            case EvHit:
                {
                    if (!Fighting || bot || from != foe || !(data is int)) return;
                    g.player.Hurt(PvP(g.player, Mathf.Min((int)data, g.player.maxHp * 0.4f)), null);   // never more than 40% in one blow
                    return;
                }
            case EvEnd:
                {
                    if (!Active || bot || from != foe) return;
                    Win(g);
                    return;
                }
        }
    }
    static void Online(AHGame g, AHNet.Peer peer, Vector3 c)
    {
        bot = false; foe = peer.actor; foeName = peer.name; foeLv = peer.level;
        var cd = AHClasses.Get(peer.cls); foeCls = cd != null ? cd.name : peer.cls;
        foeMax = Mathf.Max(1, peer.maxHp); foeHp = foeMax;
        Begin(g, c);
    }

    // ---------------- travellers challenge you now and then ----------------
    static float offerT = 240f;
    static void Offer(AHGame g, float dt)
    {
        if (Active || st == St.Asking || g.ui == null || g.player.level < 5 || g.player.path == "artisan" || !AHBots.On) return;
        if ((offerT -= dt) > 0f) return;
        offerT = Random.Range(420f, 900f);
        if (!CanHere() || g.player.dead || g.ui.Modal > 0) return;
        var b = AHBots.Nearest(g.player.transform.position, 20f); if (b == null) return;
        var pe = b;
        g.ui.NetAsk(AHLoc.T(pe.name + " (lv " + pe.level + ") challenges you to a duel!", pe.name + " (مستوى " + pe.level + ") يتحداك في مبارزة!"),
            () => { if (!Active && (pe.pos - g.player.transform.position).magnitude < 30f) StartBot(g, pe); }, () => { });
    }

    // ---------------- the ring and the HUD ----------------
    static void Ring(bool on)
    {
        if (!on) { if (ringGo != null) Object.Destroy(ringGo); ringGo = null; ring = null; return; }
        if (ringGo != null) Object.Destroy(ringGo);
        ringGo = new GameObject("Duel ring"); ring = ringGo.AddComponent<LineRenderer>();
        const int N = 72; ring.positionCount = N; ring.loop = true; ring.useWorldSpace = true; ring.widthMultiplier = 0.35f;
        var sh = Shader.Find("AshenHollow/Glow") ?? Shader.Find("Sprites/Default");
        var m = new Material(sh); if (m.HasProperty("_Tint")) m.SetColor("_Tint", new Color(1f, 0.45f, 0.12f)); m.color = new Color(1f, 0.5f, 0.15f, 0.9f);
        ring.material = m; ring.startColor = ring.endColor = new Color(1f, 0.5f, 0.15f, 0.9f);
        for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2f / N; ring.SetPosition(i, centre + new Vector3(Mathf.Cos(a) * Radius, 0.08f, Mathf.Sin(a) * Radius)); }
        for (int i = 0; i < 12; i++) { float a = i * Mathf.PI * 2f / 12; AHFx.Pillar(centre + new Vector3(Mathf.Cos(a) * Radius, 0f, Mathf.Sin(a) * Radius), 0.4f, 3f, new Color(1f, 0.45f, 0.1f, 0.7f), 1.2f); }
    }

    static GameObject hud; static Text hudName, hudCount, hudTime; static Image hudFill;
    static void Hud(bool on)
    {
        if (!on) { if (hud != null) hud.SetActive(false); return; }
        if (hud == null)
        {
            hud = new GameObject("Duel HUD"); Object.DontDestroyOnLoad(hud);
            var cv = hud.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 120;
            var sc = hud.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1600, 900); sc.matchWidthOrHeight = 0.5f;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var bg = Rect(hud.transform, "Bg", new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(460, 46)); var bi = bg.gameObject.AddComponent<Image>(); bi.color = new Color(0f, 0f, 0f, 0.55f); bi.raycastTarget = false;
            var fb = Rect(bg, "FillBg", new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(440, 12)); var fbi = fb.gameObject.AddComponent<Image>(); fbi.color = new Color(0.25f, 0.05f, 0.05f, 0.9f); fbi.raycastTarget = false;
            var f = Rect(fb, "Fill", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(440, 12)); f.pivot = new Vector2(0f, 0.5f); f.anchoredPosition = Vector2.zero;
            hudFill = f.gameObject.AddComponent<Image>(); hudFill.color = new Color(0.95f, 0.3f, 0.2f); hudFill.raycastTarget = false;
            hudName = Txt(bg, font, 17, new Vector2(0f, 9f), new Vector2(440, 24), TextAnchor.MiddleLeft, Color.white);
            hudTime = Txt(bg, font, 17, new Vector2(0f, 9f), new Vector2(440, 24), TextAnchor.MiddleRight, new Color(1f, 0.85f, 0.5f));
            hudCount = Txt(hud.transform, font, 96, new Vector2(0f, 80f), new Vector2(800, 140), TextAnchor.MiddleCenter, new Color(1f, 0.8f, 0.4f)); hudCount.fontStyle = FontStyle.Bold;
            ((RectTransform)hudCount.transform).anchorMin = ((RectTransform)hudCount.transform).anchorMax = new Vector2(0.5f, 0.5f);
            hudCount.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.7f);
        }
        hud.SetActive(true); hudCount.text = ""; hudName.text = "⚔ " + foeName + "  ·  lv " + foeLv + " " + foeCls; hudTime.text = ""; hudFill.rectTransform.sizeDelta = new Vector2(440, 12);
    }
    static void HudCount(string s) { if (hudCount != null) hudCount.text = s; }
    static void HudBar(AHNet.Peer pe)
    {
        if (hudFill == null) return;
        float k = Mathf.Clamp01(foeHp / Mathf.Max(1f, foeMax));
        hudFill.rectTransform.sizeDelta = new Vector2(440f * k, 12f);
        hudTime.text = Mathf.CeilToInt(Mathf.Max(0f, Limit - t)) + "s";
    }
    static RectTransform Rect(Transform par, string n, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(n, typeof(RectTransform)); go.transform.SetParent(par, false); var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(0.5f, anchor.y); r.anchoredPosition = pos; r.sizeDelta = size; return r;
    }
    static Text Txt(Transform par, Font f, int size, Vector2 pos, Vector2 box, TextAnchor al, Color c)
    {
        var r = Rect(par, "T", new Vector2(0.5f, 0.5f), pos, box); r.pivot = new Vector2(0.5f, 0.5f);
        var t = r.gameObject.AddComponent<Text>(); t.font = f; t.fontSize = size; t.alignment = al; t.color = c; t.raycastTarget = false; return t;
    }
}
