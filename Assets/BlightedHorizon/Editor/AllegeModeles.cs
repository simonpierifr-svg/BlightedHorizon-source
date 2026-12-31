using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon.EditorTools
{
    /// <summary>
    /// Modèles allégés vus de loin, calculés à l'import par meshoptimizer (github.com/zeux/meshoptimizer, licence MIT, Outils/meshoptimizer).
    /// Seuls les triangles simplifiés sont rangés dans le modèle : la bibliothèque n'est pas livrée avec le jeu.
    /// Sans la bibliothèque (autre système que Linux), le modèle est importé tel quel, sans niveaux.
    /// </summary>
    public static class AllegeModeles
    {
        const string Chemin = "Outils/meshoptimizer/libmeshoptimizer.so";
        const int Mini = 400;            // triangles : en dessous, rien à gagner
        const float ErreurMax = 0.06f;   // écart accepté au dernier niveau, en part de la taille du modèle
        const uint Prune = 1 << 3;

        [DllImport("libdl.so.2")] static extern IntPtr dlopen(string f, int mode);
        [DllImport("libdl.so.2")] static extern IntPtr dlsym(IntPtr h, string n);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        unsafe delegate UIntPtr Simplifier(uint* sortie, uint* indices, UIntPtr n, float* pos, UIntPtr nv, UIntPtr pasPos, float* attr, UIntPtr pasAttr, float* poids, UIntPtr nAttr, byte* verrou, UIntPtr cible, float erreur, uint options, float* resultat);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        unsafe delegate void Ranger(uint* sortie, uint* indices, UIntPtr n, UIntPtr nv);
        static Simplifier simplifier; static Ranger ranger; static bool cherche;

        static bool Pret()
        {
            if (cherche) return simplifier != null;
            cherche = true;
            string f = Path.GetFullPath(Chemin);
            if (Application.platform != RuntimePlatform.LinuxEditor || !File.Exists(f)) return false;
            IntPtr h = dlopen(f, 2); if (h == IntPtr.Zero) { Debug.LogWarning("meshoptimizer illisible"); return false; }
            simplifier = Marshal.GetDelegateForFunctionPointer<Simplifier>(dlsym(h, "meshopt_simplifyWithAttributes"));
            ranger = Marshal.GetDelegateForFunctionPointer<Ranger>(dlsym(h, "meshopt_optimizeVertexCache"));
            return true;
        }

        /// Plantes à feuilles découpées et petits débris recopiés dans le terrain : jamais allégés.
        public static bool Exclu(string chemin)
        {
            string n = Path.GetFileNameWithoutExtension(chemin).ToLowerInvariant();
            foreach (string p in new[] { "grass", "weed", "shrub", "fern", "plant", "dandelion", "ivy", "haie", "roseau", "buisson", "periwinkle", "flower", "tree", "sapling", "nettle", "moss" }) if (n.Contains(p)) return true;
            return false;
        }

        /// Ajoute jusqu'à 4 niveaux, chacun deux fois plus léger que le précédent. Renvoie leur nombre de triangles.
        public static unsafe List<int> Alleger(Mesh m)
        {
            var bilan = new List<int>();
            if (!Pret() || m == null || m.lodCount > 1 || m.vertexCount == 0) return bilan;
            long total = 0; for (int s = 0; s < m.subMeshCount; s++) { if (m.GetTopology(s) != MeshTopology.Triangles) return bilan; total += m.GetIndexCount(s) / 3; }
            bilan.Add((int)total); if (total < Mini) return bilan;
            Vector3[] v = m.vertices, n = m.normals; Vector2[] uv = m.uv;
            var attr = new float[v.Length * 5];
            for (int i = 0; i < v.Length; i++)
            {
                if (n.Length == v.Length) { attr[i * 5] = n[i].x; attr[i * 5 + 1] = n[i].y; attr[i * 5 + 2] = n[i].z; }
                if (uv.Length == v.Length) { attr[i * 5 + 3] = uv[i].x; attr[i * 5 + 4] = uv[i].y; }
            }
            var poids = new[] { 0.5f, 0.5f, 0.5f, 0.6f, 0.6f };
            var niveaux = new List<uint[]>[m.subMeshCount];
            for (int s = 0; s < m.subMeshCount; s++) { niveaux[s] = new List<uint[]>(); niveaux[s].Add(Array.ConvertAll(m.GetIndices(s), x => (uint)x)); }
            int dernier = 0;
            for (int l = 1; l <= 4; l++)
            {
                long somme = 0, avant = 0; var essai = new uint[m.subMeshCount][];
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    uint[] src = niveaux[s][0]; avant += niveaux[s][l - 1].Length; if (src.Length == 0) { essai[s] = src; continue; }
                    int cible = Mathf.Max(12, src.Length >> l) / 3 * 3; var sortie = new uint[src.Length]; float err; int c;
                    fixed (uint* o = sortie, i = src) fixed (Vector3* p = v) fixed (float* a = attr, w = poids)
                        c = (int)simplifier(o, i, (UIntPtr)src.Length, (float*)p, (UIntPtr)v.Length, (UIntPtr)12, a, (UIntPtr)20, w, (UIntPtr)5, null, (UIntPtr)cible, ErreurMax * l / 4f, Prune, &err);
                    if (c == 0) { essai[s] = niveaux[s][l - 1]; somme += essai[s].Length; continue; }
                    Array.Resize(ref sortie, c); var range = new uint[c];
                    fixed (uint* o = range, i = sortie) ranger(o, i, (UIntPtr)c, (UIntPtr)v.Length);
                    essai[s] = range; somme += c;
                }
                if (somme > avant * 0.8f) break; // presque rien gagné : la forme ne se laisse plus simplifier sans se voir
                for (int s = 0; s < m.subMeshCount; s++) niveaux[s].Add(essai[s]);
                bilan.Add((int)(somme / 3)); dernier = l;
            }
            if (dernier == 0) return bilan;
            int nb = 0; foreach (var g in niveaux) foreach (var t in g) nb += t.Length;
            var tout = new uint[nb]; var desc = new SubMeshDescriptor[m.subMeshCount]; var plages = new MeshLodRange[m.subMeshCount][]; int k = 0;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                int debut = k; plages[s] = new MeshLodRange[dernier + 1];
                for (int l = 0; l <= dernier; l++) { plages[s][l] = new MeshLodRange((uint)(k - debut), (uint)niveaux[s][l].Length); Array.Copy(niveaux[s][l], 0, tout, k, niveaux[s][l].Length); k += niveaux[s][l].Length; }
                desc[s] = new SubMeshDescriptor(debut, k - debut) { bounds = m.GetSubMesh(s).bounds, firstVertex = 0, vertexCount = v.Length };
            }
            // distance de changement : celle que Unity mesure pour ce modèle, avec la même division par deux à chaque niveau
            Mesh etalon = UnityEngine.Object.Instantiate(m); MeshLodUtility.GenerateMeshLods(etalon, dernier); var courbe = etalon.lodSelectionCurve; bool sure = etalon.lodCount > 1 && courbe.IsValid() && courbe.lodSlope > 0.3f && courbe.lodSlope < 8f;
            UnityEngine.Object.DestroyImmediate(etalon); if (!sure) { bilan.RemoveRange(1, bilan.Count - 1); return bilan; }
            Bounds bornes = m.bounds; const MeshUpdateFlags f = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            m.SetIndexBufferParams(nb, IndexFormat.UInt32); m.SetIndexBufferData(tout, 0, 0, nb, f); m.subMeshCount = desc.Length;
            for (int s = 0; s < desc.Length; s++) m.SetSubMesh(s, desc[s], f);
            m.lodCount = dernier + 1; for (int s = 0; s < desc.Length; s++) m.SetLods(plages[s], s, f);
            m.lodSelectionCurve = courbe; m.bounds = bornes;
            return bilan;
        }

        /// Range dans chaque corps d'infecté ses niveaux allégés (26 000 triangles de près, moins au loin). À relancer après GrefferInfecte.
        public static void Infectes()
        {
            foreach (string g in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/Resources/Characters" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g); if (!p.EndsWith("_corps.asset") || !p.Contains("/Infecte_")) continue;
                var m = AssetDatabase.LoadAssetAtPath<Mesh>(p); var n = Alleger(m); EditorUtility.SetDirty(m);
                Debug.Log("ALLEGE_INFECTE " + m.name + " " + string.Join("/", n) + " niveaux=" + m.lodCount + " pente=" + m.lodSelectionCurve.lodSlope + " biais=" + m.lodSelectionCurve.lodBias);
            }
            AssetDatabase.SaveAssets();
        }

        /// Réimporte tous les modèles du décor (essayés allégés le 31/12 : aucun gain mesuré, ils avaient déjà leurs versions simplifiées).
        public static void Reimporter()
        {
            AssetDatabase.StartAssetEditing();
            try { foreach (string g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/Props" })) { string p = AssetDatabase.GUIDToAssetPath(g); if (!Exclu(p)) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate); } }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        /// Compare avec les niveaux calculés par Unity (réglage de la distance de changement) et vérifie la fusion de modèles à niveaux.
        public static void Essai()
        {
            foreach (string g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/Props" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g); if (Exclu(p) || g[0] > '1') continue;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p))
                {
                    if (!(o is Mesh src)) continue;
                    Mesh a = UnityEngine.Object.Instantiate(src), b = UnityEngine.Object.Instantiate(src); var r = Alleger(a);
                    MeshLodUtility.GenerateMeshLods(b, 4); var u = new List<long>(); for (int l = 0; l < b.lodCount; l++) { long t = 0; for (int s = 0; s < b.subMeshCount; s++) t += b.GetLod(s, l).indexCount / 3; u.Add(t); }
                    Debug.Log("ALLEGE " + src.name + " meshopt=" + string.Join("/", r) + " unity=" + string.Join("/", u) + " courbe=" + b.lodSelectionCurve.lodSlope + ";" + b.lodSelectionCurve.lodBias + " defaut=" + a.lodSelectionCurve.lodSlope + ";" + a.lodSelectionCurve.lodBias);
                    if (a.lodCount > 1)
                    {
                        var c = new Mesh { indexFormat = IndexFormat.UInt32 }; c.CombineMeshes(new[] { new CombineInstance { mesh = a, transform = Matrix4x4.identity }, new CombineInstance { mesh = a, transform = Matrix4x4.identity } }, true, true);
                        Debug.Log("ALLEGE_FUSION " + src.name + " fusion=" + c.GetIndexCount(0) / 3 + " niveaux=" + c.lodCount + " tri=" + a.triangles.Length / 3 + " GetTriangles=" + a.GetTriangles(0).Length / 3 + " niveau0=" + a.GetTriangles(0, 0, true).Length / 3);
                    }
                }
            }
        }
    }
}
