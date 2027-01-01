// Keeps the version in Unity's Player settings, and so in every build, the same as Release.NOW.
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Arrowythm.Tools
{
    class MatchVersion : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report) => Match();

        [UnityEditor.Callbacks.DidReloadScripts]
        static void Match()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PlayerSettings.bundleVersion == Online.Release.NOW) return;
            PlayerSettings.bundleVersion = Online.Release.NOW;
        }
    }
}
