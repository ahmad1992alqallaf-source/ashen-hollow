// Ashen Hollow: player guilds. Found one with /guild create TAG Name (2-4 letters for the tag), then invite friends
// from the Online list. Your tag shows in front of your name for everyone, in your guild's colour; /g talks to every
// member in the same land; members fighting in the same land rally each other (+10% experience). /guild shows yours,
// /guild leave quits. Some of the land's travellers belong to guilds of their own, so the realm looks organised.
// (A guild lives with its members: there is no server keeping a roster, so it is whoever wears the tag.)
using System.Collections.Generic;
using UnityEngine;

public static class AHClan
{
    public const byte EvInvite = 45, EvReply = 46, EvChat = 47;
    static readonly string[] Cols = { "ff9a4a", "6ec8ff", "9be37a", "e07aff", "ffd25a", "ff6a6a", "7affd8", "c9a6ff" };
    public static string Tag { get { return AHPrefs.GetString("ah_clan_tag", ""); } }
    public static string Name { get { return AHPrefs.GetString("ah_clan_name", ""); } }
    public static int Col { get { return AHPrefs.GetInt("ah_clan_col", 0); } }
    public static bool In { get { return Tag.Length > 0; } }
    public static string ColHex(int c) { return Cols[((c % Cols.Length) + Cols.Length) % Cols.Length]; }
    public static string Badge(string tag, int col) { return string.IsNullOrEmpty(tag) ? "" : "<color=#" + ColHex(col) + ">[" + tag + "]</color> "; }
    public static string MyBadge { get { return Badge(Tag, Col); } }

    static void Set(string tag, string name, int col)
    {
        AHPrefs.SetString("ah_clan_tag", tag); AHPrefs.SetString("ah_clan_name", name); AHPrefs.SetInt("ah_clan_col", col); AHPrefs.Save();
        AHNet.RefreshProps();
    }

    // chat: /guild ... and /g ...
    public static bool Command(AHGame g, string raw)
    {
        string c = raw.ToLowerInvariant();
        if (c == "guild" || c == "clan")
        {
            if (!In) AHChat.Add("system", AHLoc.T("You have no guild. /guild create TAG Name founds one (e.g. /guild create EMBR Ember Knights).", "ليس لديك نقابة. ‎/guild create TAG Name لتأسيس واحدة."));
            else AHChat.Add("system", AHLoc.T("Your guild: [" + Tag + "] " + Name + " · " + MembersHere() + " member(s) in this land · /g to talk · /guild leave to quit", "نقابتك: [" + Tag + "] " + Name + " · " + MembersHere() + " عضو هنا · ‎/g للتحدث"));
            return true;
        }
        if (c.StartsWith("guild create ") || c.StartsWith("clan create "))
        {
            var rest = raw.Substring(c.IndexOf("create ") + 7).Trim(); int sp = rest.IndexOf(' ');
            string tag = (sp > 0 ? rest.Substring(0, sp) : rest).ToUpperInvariant(), name = sp > 0 ? rest.Substring(sp + 1).Trim() : "";
            var clean = new System.Text.StringBuilder(); foreach (var ch in tag) if (char.IsLetterOrDigit(ch)) clean.Append(ch); tag = clean.ToString();
            if (tag.Length < 2 || tag.Length > 4) { AHChat.Add("system", AHLoc.T("The tag must be 2 to 4 letters.", "الرمز من 2 إلى 4 أحرف.")); return true; }
            if (name.Length == 0) name = tag; if (name.Length > 24) name = name.Substring(0, 24);
            name = name.Replace("<", "").Replace(">", "");
            Set(tag, name, Random.Range(0, Cols.Length));
            AHChat.Add("system", AHLoc.T("You founded [" + tag + "] " + name + "! Invite friends from the Online list.", "أسست [" + tag + "] " + name + "! ادعُ أصدقاءك من قائمة الإنترنت."));
            if (g.ui != null) g.ui.Banner(AHLoc.T("Guild founded", "تأسست النقابة"), "[" + tag + "] " + name);
            AHSound.Play("level");
            return true;
        }
        if (c == "guild leave" || c == "clan leave")
        {
            if (!In) return true;
            AHChat.Add("system", AHLoc.T("You left [" + Tag + "] " + Name + ".", "غادرت [" + Tag + "] " + Name + "."));
            Set("", "", 0); return true;
        }
        if (c.StartsWith("g "))
        {
            if (!In) { AHChat.Add("system", AHLoc.T("You are not in a guild.", "لست في نقابة.")); return true; }
            string t = raw.Substring(2).Trim(); if (t.Length == 0) return true; if (t.Length > 120) t = t.Substring(0, 120);
            AHChat.Add("guild", (g.player.heroName ?? "You") + ": " + t);
            var to = Members(); if (to.Length > 0) AHNet.Raise(EvChat, new object[] { Tag, t }, to);
            return true;
        }
        return false;
    }

    static int[] Members() { var l = new List<int>(); foreach (var kv in AHNet.Peers) if (In && kv.Value.guild == Tag) l.Add(kv.Key); return l.ToArray(); }
    public static int MembersHere() { int n = 1; foreach (var kv in AHNet.Peers) if (In && kv.Value.guild == Tag) n++; return n; }
    // fighting alongside guildmates (online, in this land)
    public static bool Rally { get { return In && MembersHere() > 1; } }

    public static void Invite(AHGame g, int actor)
    {
        if (!In) { g.ui.Toast(AHLoc.T("Found a guild first: /guild create TAG Name", "أسّس نقابة أولاً: ‎/guild create TAG Name"), 3f); return; }
        AHNet.Raise(EvInvite, new object[] { Tag, Name, Col }, new[] { actor });
        AHNet.Peer pe; if (AHNet.Peers.TryGetValue(actor, out pe)) g.ui.Toast(AHLoc.T("Invited " + pe.name + " to [" + Tag + "].", "دعوت " + pe.name + " إلى [" + Tag + "]."), 2.5f);
    }

    public static void OnEvent(AHGame g, byte code, int from, AHNet.Peer peer, object data)
    {
        if (peer == null) return;
        var d = data as object[];
        switch (code)
        {
            case EvInvite:
                {
                    if (d == null || d.Length < 3) return;
                    string tag = d[0] as string, name = d[1] as string; int col = d[2] is int ? (int)d[2] : 0;
                    if (string.IsNullOrEmpty(tag) || tag == Tag) return;
                    g.ui.NetAsk(AHLoc.T(peer.name + " invites you to the guild [" + tag + "] " + name + (In ? " (you would leave [" + Tag + "])" : "") + ".", peer.name + " يدعوك إلى النقابة [" + tag + "] " + name + "."),
                        () => { Set(tag, name, col); AHNet.Raise(EvReply, true, new[] { from }); AHChat.Add("system", AHLoc.T("You joined [" + tag + "] " + name + "!", "انضممت إلى [" + tag + "] " + name + "!")); g.ui.Banner("[" + tag + "] " + name, AHLoc.T("Welcome to the guild", "مرحباً بك في النقابة")); },
                        () => AHNet.Raise(EvReply, false, new[] { from }));
                    return;
                }
            case EvReply:
                g.ui.Toast(data is bool && (bool)data ? AHLoc.T(peer.name + " joined your guild!", peer.name + " انضم إلى نقابتك!") : AHLoc.T(peer.name + " said no thanks.", peer.name + " اعتذر."), 2.5f);
                if (data is bool && (bool)data) AHChat.Add("guild", AHLoc.T(peer.name + " joined the guild.", peer.name + " انضم إلى النقابة."));
                return;
            case EvChat:
                {
                    if (d == null || d.Length < 2 || !In || (d[0] as string) != Tag) return;
                    string t = d[1] as string; if (string.IsNullOrEmpty(t)) return; if (t.Length > 120) t = t.Substring(0, 120);
                    AHChat.Add("guild", peer.name + ": " + t);
                    return;
                }
        }
    }

    // travellers' guilds
    public static readonly string[] BotTags = { "EMBR", "WOLF", "ASH", "GILD", "TIDE", "RUNE", "DAWN", "KSA", "Q8", "NOVA" };
}
