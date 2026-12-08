using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace MotionCommotion.Editor
{
    public static class FoundationAssets
    {
        [MenuItem("Motion Commotion/Build Web proof")]
        public static void BuildWeb()
        {
            PlayerSettings.companyName = "Motion Commotion Team";
            PlayerSettings.productName = "Motion Commotion";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.template = "PROJECT:MotionCommotion";
            PlayerSettings.WebGL.initialMemorySize = 64;
            PlayerSettings.WebGL.maximumMemorySize = 512;
            PlayerSettings.defaultWebScreenWidth = 1440;
            PlayerSettings.defaultWebScreenHeight = 900;
            var options =
                new BuildPlayerOptions { scenes = Array.ConvertAll(EditorBuildSettings.scenes, x => x.path),
                                         locationPathName = "Builds/Web", target = BuildTarget.WebGL,
                                         options = BuildOptions.Development };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Web build failed: " + report.summary.result);
        }
    }
}
