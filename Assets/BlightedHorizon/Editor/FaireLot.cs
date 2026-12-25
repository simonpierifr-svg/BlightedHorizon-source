using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BlightedHorizon.EditorTools
{
    /// Lot d'essai pour l'option « -lot » : BH_LOT = chemins sous Assets/Resources (avec extension) séparés par des virgules, BH_OUT = dossier.
    public static class FaireLot
    {
        public static void Windows()
        {
            string d = System.Environment.GetEnvironmentVariable("BH_OUT"); Directory.CreateDirectory(d);
            var f = new List<string>(); var n = new List<string>();
            foreach (string c in System.Environment.GetEnvironmentVariable("BH_LOT").Split(','))
            {
                string p = "Assets/Resources/" + c; Object o = AssetDatabase.LoadMainAssetAtPath(p);
                if (o == null) { Debug.LogError("BH_LOT absent " + p); continue; }
                f.Add(p); n.Add((c.Substring(0, c.LastIndexOf('.')) + "|" + o.GetType().Name).ToLowerInvariant());
            }
            var m = BuildPipeline.BuildAssetBundles(d, new[] { new AssetBundleBuild { assetBundleName = "essai.lot", assetNames = f.ToArray(), addressableNames = n.ToArray() } }, BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64);
            Debug.Log("BH_LOT " + (m != null ? "OK " + new FileInfo(Path.Combine(d, "essai.lot")).Length : "ECHEC") + " " + string.Join(" ", n));
        }
    }
}
