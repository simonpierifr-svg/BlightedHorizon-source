using System.IO;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

namespace BlightedHorizon.EditorTools
{
    /// Compile seulement le code du jeu pour Windows (dossier BH_OUT) : essai rapide sans refaire toute la version.
    public static class CompileJeu
    {
        public static void Windows()
        {
            string dossier = System.Environment.GetEnvironmentVariable("BH_OUT"); Directory.CreateDirectory(dossier);
            var r = PlayerBuildInterface.CompilePlayerScripts(new ScriptCompilationSettings { target = BuildTarget.StandaloneWindows64, group = BuildTargetGroup.Standalone, options = ScriptCompilationOptions.None }, dossier);
            Debug.Log("BH_CODE " + (r.assemblies != null ? r.assemblies.Count : 0) + " fichiers");
            EditorApplication.Exit(r.assemblies != null && r.assemblies.Count > 0 ? 0 : 1);
        }
    }
}
