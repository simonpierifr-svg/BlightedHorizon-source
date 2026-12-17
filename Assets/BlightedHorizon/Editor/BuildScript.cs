using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon.EditorTools
{
    /// <summary>Construction en ligne de commande : -executeMethod BlightedHorizon.EditorTools.BuildScript.BuildWindows</summary>
    public static class BuildScript
    {
        [MenuItem("Tools/RustPrototype/Build Windows 64")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Win64/BlightedHorizon.exe");

        /// <summary>Version Linux, utilisée pour vérifier le rendu sur la machine de construction.</summary>
        public static void BuildLinux() => Build(BuildTarget.StandaloneLinux64, "Builds/Linux64/BlightedHorizon.x86_64");

        static void Build(BuildTarget target, string defaultPath)
        {
            DecalMaterials.Ensure();
            if (target == BuildTarget.StandaloneLinux64)
            {
                // HDRP n'accepte que Vulkan sous Linux.
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
                PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.Vulkan });
            }
            string outPath = System.Environment.GetEnvironmentVariable("BH_OUT");
            if (string.IsNullOrEmpty(outPath)) outPath = defaultPath;
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/BlightedHorizon/Scenes/Ile.unity" },
                locationPathName = outPath,
                target = target,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            BuildReport r = BuildPipeline.BuildPlayer(opts);
            Debug.Log("BH_BUILD " + r.summary.result + " taille=" + r.summary.totalSize + " erreurs=" + r.summary.totalErrors + " avertissements=" + r.summary.totalWarnings);
            if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
