// The version of the game: one place, used by the start menu, by Unity's own settings and by every level that is uploaded.
namespace Arrowythm.Online
{
    /// <summary>stage.major.minor, compared number by number, so 0.0.10 is newer than 0.0.9.</summary>
    public static class Release
    {
        public const string NOW = "0.0.2";               // change this for every update: alpha or beta . major update . minor update
        public const string FIRST = "0.0.1";             // levels from before versions existed
        // Everything was numbered 0.0.1 again on 2027-01-01. Games from before that went up to 0.0.12 and used X-Game-Version, which counts as 0.0.1 now.
        public const string HEADER = "X-Arrowythm-Version";

        /// <summary>Three whole numbers from 0 to 9999 without extra zeros, as one number that can be compared. -1 if it is anything else.</summary>
        public static long Number(string s)
        {
            if (s == null || s.Length > 14) return -1;
            var part = s.Split('.');
            if (part.Length != 3) return -1;
            long all = 0;
            foreach (var p in part)
            {
                if (p.Length < 1 || p.Length > 4 || p.Length > 1 && p[0] == '0') return -1;
                int n = 0;
                foreach (char c in p) { if (c < '0' || c > '9') return -1; n = n * 10 + c - '0'; }
                all = all * 10000 + n;
            }
            return all;
        }

        public static string Tidy(string s) => Number(s) < 0 ? FIRST : s;
        /// <summary>Is something made in version a too new for a game of version b?</summary>
        public static bool Newer(string a, string b) => Number(Tidy(a)) > Number(Tidy(b));
    }
}
