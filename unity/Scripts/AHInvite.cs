// Ashen Hollow: bring a friend. Every hero has a friend code (/code in the chat shows it). A new player types /join CODE
// (before level 15). When the new hero reaches level 10 they get the Golden Steed and a purse; and the friend who invited
// them gets the same the next time they are online in the same land together. One reward per friend.
using UnityEngine;

public static class AHInvite
{
    public static string MyCode
    {
        get
        {
            string c = AHPrefs.GetString("ah_mycode", "");
            if (c.Length != 6)
            {
                const string A = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; var r = new System.Random(System.Environment.TickCount ^ SystemInfo.deviceUniqueIdentifier.GetHashCode());
                var b = new char[6]; for (int i = 0; i < 6; i++) b[i] = A[r.Next(A.Length)];
                c = new string(b); AHPrefs.SetString("ah_mycode", c); AHPrefs.Save();
            }
            return c;
        }
    }
    public static string InvitedBy { get { return AHPrefs.GetString("ah_invitedby", ""); } }
    const string Mount = "goldsteed";

    // chat: /code and /join CODE
    public static bool Command(AHGame g, string c)
    {
        if (c == "code" || c == "invite")
        {
            AHChat.Add("system", AHLoc.T("Your friend code is " + MyCode + ". A new friend types /join " + MyCode + " in the chat; when they reach level 10 you both get the Golden Steed.",
                "رمز صداقتك هو " + MyCode + ". يكتب صديقك الجديد ‎/join " + MyCode + " في الدردشة؛ وعندما يصل المستوى 10 تحصلان كلاكما على الحصان الذهبي."));
            return true;
        }
        if (c.StartsWith("join "))
        {
            string code = c.Substring(5).Trim().ToUpperInvariant();
            var p = g.player;
            if (InvitedBy.Length > 0) { AHChat.Add("system", AHLoc.T("You have already joined a friend.", "انضممت لصديق من قبل.")); return true; }
            if (code.Length != 6 || code == MyCode) { AHChat.Add("system", AHLoc.T("That code doesn't look right.", "هذا الرمز غير صحيح.")); return true; }
            if (p != null && p.level > 15) { AHChat.Add("system", AHLoc.T("Friend codes are for new heroes (up to level 15).", "رموز الصداقة للأبطال الجدد (حتى المستوى 15).")); return true; }
            AHPrefs.SetString("ah_invitedby", code); AHPrefs.Save();
            AHChat.Add("system", AHLoc.T("Joined your friend (" + code + "). Reach level 10 for the Golden Steed, for both of you!", "انضممت لصديقك (" + code + "). صِل المستوى 10 لتحصلا على الحصان الذهبي!"));
            if (p != null && p.level >= 10) Reward(g, AHLoc.T("You joined a friend", "انضممت لصديق"));
            return true;
        }
        return false;
    }

    // the new hero levels up
    public static void OnLevel(AHGame g)
    {
        var p = g.player; if (p == null || InvitedBy.Length == 0 || p.level < 10 || AHPrefs.GetInt("ah_invite_got", 0) == 1) return;
        Reward(g, AHLoc.T("Level 10 with a friend!", "المستوى 10 مع صديق!"));
        AHPrefs.SetInt("ah_invite_got", 1);
    }
    // online together: the friend who brought this one in is thanked
    public static void Check(AHGame g, AHNet.Peer peer)
    {
        if (g == null || g.player == null || peer == null || string.IsNullOrEmpty(peer.invitedBy) || peer.invitedBy != MyCode || peer.level < 10) return;
        string key = "ah_invite_paid_" + (peer.code ?? peer.name);
        if (AHPrefs.GetInt(key, 0) == 1) return;
        AHPrefs.SetInt(key, 1);
        Reward(g, AHLoc.T(peer.name + ", your friend, reached level 10!", "صديقك " + peer.name + " وصل المستوى 10!"));
    }
    static void Reward(AHGame g, string why)
    {
        var p = g.player; if (p == null) return;
        long coins = 25L * System.Math.Max(1L, AHDB.CU);
        bool newMount = !p.mounts.Contains(Mount);
        if (newMount) p.mounts.Add(Mount);
        p.bag.money += coins; p.bag.Touch(); g.MarkDirty(); g.SaveProgress();
        if (g.ui != null) g.ui.Banner(why, (newMount ? AHLoc.T("The Golden Steed is yours  ·  ", "الحصان الذهبي لك  ·  ") : "") + "+" + AHItems.MoneyText(coins));
        AHSound.Play("level");
    }
}
