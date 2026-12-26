// Ashen Hollow: crafter names. Gear you make carries your name ("⚒ Crafted by Ahmad") in its description, and the name
// travels with it when you trade it: a friend wearing your sword sees who forged it. Kept per kind of item in the save.
using System.Collections.Generic;

public static class AHMaker
{
    const string Key = "ah_makers";
    static Dictionary<string, string> map;
    static void Load()
    {
        if (map != null) return; map = new Dictionary<string, string>();
        foreach (var e in AHPrefs.GetString(Key, "").Split(';')) { int i = e.IndexOf('='); if (i > 0) map[e.Substring(0, i)] = e.Substring(i + 1); }
    }
    static void Save() { var l = new List<string>(); foreach (var kv in map) l.Add(kv.Key + "=" + kv.Value); AHPrefs.SetString(Key, string.Join(";", l.ToArray())); }
    public static string Of(string id) { Load(); string n; return id != null && map.TryGetValue(id, out n) ? n : null; }
    public static void Set(string id, string name)
    {
        if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(name)) return; Load();
        name = name.Replace(";", "").Replace("=", ""); if (name.Length > 20) name = name.Substring(0, 20);
        map[id] = name; Save();
    }
    public static void OnCraft(AHPlayer p, string id) { var d = AHItems.Get(id); if (d != null && d.slot != null && p != null) Set(id, string.IsNullOrEmpty(p.heroName) ? "you" : p.heroName); }
    public static string Line(string id) { var n = Of(id); return n == null ? "" : "\n" + AHLoc.T("⚒ Crafted by " + n, "⚒ صنعه " + n); }
    public static string[] For(List<string> ids) { var a = new string[ids.Count]; for (int i = 0; i < ids.Count; i++) a[i] = Of(ids[i]) ?? ""; return a; }
}
