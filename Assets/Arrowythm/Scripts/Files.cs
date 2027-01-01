// Saving a file so that a crash or a full disk never leaves half of one.
using System.IO;

namespace Arrowythm
{
    public static class Files
    {
        /// <summary>Writes next to it first, then swaps the two. The one before stays as .bak.</summary>
        public static void Write(string file, string text)
        {
            string temp = file + ".new";
            File.WriteAllText(temp, text);
            if (File.Exists(file)) File.Replace(temp, file, file + ".bak"); else File.Move(temp, file);
        }
    }
}
