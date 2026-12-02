using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Raft.EditorTools
{
    // Build bản chơi thử cho Windows ra thư mục E:\RaftColony\Build.
    public static class BuildGame
    {
        [MenuItem("Raft/Build Windows")]
        public static void Windows()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Build"));
            Directory.CreateDirectory(dir);
            PlayerSettings.productName = "Raft Colony";
            PlayerSettings.companyName = "RaftColony";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1440;
            PlayerSettings.defaultScreenHeight = 810;
            PlayerSettings.resizableWindow = true;
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = Path.Combine(dir, "RaftColony.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Build] " + report.summary.result + " -> " + opts.locationPathName);
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
