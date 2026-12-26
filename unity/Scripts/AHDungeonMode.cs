// Ashen Hollow: dungeon difficulty. At a dungeon's door you choose how hard it will be:
//   Normal  - as it always was
//   Hard    - the beasts have 70% more life and hit 35% harder; the boss's chest holds one more prize
//   Mythic  - nearly three times the life and 80% harder blows, a clock that runs from the door to the boss, your best
//             time kept for each dungeon, and two more prizes in the chest
// The choice holds until you leave.
using System;
using UnityEngine;

public static class AHDungeonMode
{
    public static int Mode;   // 0 normal, 1 hard, 2 mythic (for the dungeon you are in)
    public static readonly string[] Names = { "Normal", "Hard", "Mythic" };
    static float startT; static bool running; static string runId;

    // at the door: ask first (true: the question is up, don't travel yet)
    public static bool Ask(AHGame g, AHSpot s)
    {
        if (s == null || s.gate == null || string.IsNullOrEmpty(s.gate.dung) || g.ui == null) return false;
        var gate = s.gate;
        string best = Best(gate.dung) > 0f ? "   ·   Mythic best " + Clock(Best(gate.dung)) : "";
        g.ui.Choose(AHLoc.T(gate.name + "\nHow hard will it be?" + best, gate.name + "\nما مدى الصعوبة؟" + best),
            new[] { AHLoc.T("Normal", "عادي"), AHLoc.T("Hard", "صعب"), AHLoc.T("Mythic", "أسطوري"), AHLoc.T("Not now", "ليس الآن") },
            new Action[] { () => Go(g, gate, 0), () => Go(g, gate, 1), () => Go(g, gate, 2), null });
        return true;
    }
    static void Go(AHGame g, AHGate gate, int mode)
    {
        if (!AHDungeon.CanEnter(g, gate.dung)) return;
        Mode = mode; running = false; runId = gate.dung;
        g.Travel(gate.to, gate.tx, gate.tz, gate.f);
    }

    // the dungeon has been built: its beasts grow to the chosen difficulty and the clock starts
    public static void Apply(AHGame g)
    {
        string a = AHGame.AreaId ?? "";
        if (!AHDungeon.IsDungeon(a)) { Mode = 0; running = false; return; }
        if (Mode <= 0) return;
        float hpK = Mode == 2 ? 2.8f : 1.7f, dmgK = Mode == 2 ? 1.8f : 1.35f;
        foreach (var m in g.mobs)
        {
            if (m == null || m.type == null) continue;
            var t = (AHMobType)typeof(object).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(m.type, null);
            t.hp = Mathf.RoundToInt(t.hp * hpK); t.dmg = Mathf.RoundToInt(t.dmg * dmgK); t.xp = Mathf.RoundToInt(t.xp * (Mode == 2 ? 2f : 1.4f)); t.gold = Mathf.RoundToInt(t.gold * (Mode == 2 ? 2.5f : 1.5f));
            t.name = (Mode == 2 ? "Mythic " : "") + t.name;
            m.type = t; m.hp = t.hp;
        }
        if (g.ui != null) g.ui.Banner(Names[Mode] + AHLoc.T(" difficulty", " الصعوبة"), Mode == 2 ? AHLoc.T("The clock is running", "الوقت يجري") : AHLoc.T("The beasts are stronger", "الوحوش أقوى"));
        if (Mode == 2) { startT = Time.time; running = true; runId = a; }
    }
    public static int ExtraPrizes { get { return Mode; } }
    public static string ClockText { get { return running ? Clock(Time.time - startT) : null; } }

    // the boss fell
    public static void OnClear(AHGame g, string id)
    {
        if (!running || id != runId) return;
        running = false; float t = Time.time - startT; float b = Best(id);
        bool rec = b <= 0f || t < b;
        if (rec) AHPrefs.SetString("ah_mythic_" + id, t.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (g.ui != null) g.ui.Banner(rec ? AHLoc.T("New Mythic record!", "رقم أسطوري جديد!") : AHLoc.T("Mythic clear", "إتمام أسطوري"), Clock(t) + (rec || b <= 0f ? "" : "   ·   best " + Clock(b)));
        AHChat.Add("system", (string.IsNullOrEmpty(g.player.heroName) ? "You" : g.player.heroName) + " cleared a Mythic dungeon in " + Clock(t) + (rec ? " (a new best!)" : "") + ".");
    }
    public static float Best(string id) { float f; return float.TryParse(AHPrefs.GetString("ah_mythic_" + id, ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f) ? f : 0f; }
    static string Clock(float s) { int t = Mathf.FloorToInt(s); return (t / 60) + ":" + (t % 60).ToString("00"); }
}
