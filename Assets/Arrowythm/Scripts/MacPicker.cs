// The Mac's own window for choosing a file, shown by osascript (part of every Mac), so the game needs no plugin.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace Arrowythm
{
    public static class MacPicker
    {
        const string TOOL = "/usr/bin/osascript";
        // Fixed text: nothing from a player or a server ever goes into it.
        const string SCRIPT = "activate\nset f to choose file with prompt \"Pick a song for Arrowythm (MP3, OGG or WAV)\" of type {\"public.audio\", \"mp3\", \"ogg\", \"wav\"}\nreturn POSIX path of f\n";

        public static bool Can => RuntimeInformation.IsOSPlatform(OSPlatform.OSX) && File.Exists(TOOL);

        /// <summary>Opens the window and waits, so never call it on the game's own thread. The path, "" if it was closed, or null if it would not open.
        /// started gets a way to close the window early.</summary>
        public static string Ask(Action<Action> started)
        {
            try
            {
                using (var p = new Process())
                {
                    p.StartInfo = new ProcessStartInfo(TOOL, "-") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = new System.Text.UTF8Encoding(false) };
                    string wrong = "";
                    p.ErrorDataReceived += (o, e) => wrong += e.Data;
                    p.Start();
                    p.BeginErrorReadLine();
                    bool closed = false;
                    started?.Invoke(() => { closed = true; try { if (!p.HasExited) p.Kill(); } catch (Exception) { } });
                    p.StandardInput.Write(SCRIPT); p.StandardInput.Close();
                    string path = p.StandardOutput.ReadToEnd().TrimEnd('\n', '\r');
                    p.WaitForExit();
                    if (p.ExitCode == 0 && path != "") return path;
                    return closed || wrong.Contains("-128") ? "" : null;      // -128 is Cancel
                }
            }
            catch (Exception) { return null; }
        }
    }
}
