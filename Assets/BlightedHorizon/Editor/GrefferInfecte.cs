using System.IO;
using UnityEditor;
using UnityEngine;

namespace BlightedHorizon.EditorTools
{
    /// Pose un corps fabriqué (fichier .bin de zgreffe.py) sur le squelette animé d'un infecté. BH_GREFFE = « nom:squelette:prefab,... », BH_ENTREE = dossier.
    public static class GrefferInfecte
    {
        const string D = "Assets/Resources/Characters/";

        public static void Run()
        {
            string entree = System.Environment.GetEnvironmentVariable("BH_ENTREE");
            foreach (string q in System.Environment.GetEnvironmentVariable("BH_GREFFE").Split(','))
            {
                string[] p = q.Split(':'); string nom = p[0], cible = p[2];
                foreach (string s in new[] { "diff", "normal" })
                {
                    string t = D + cible + "_corps_" + s + ".png"; File.Copy(Path.Combine(entree, nom + "_" + s + ".png"), t, true); AssetDatabase.ImportAsset(t);
                    var ti = (TextureImporter)AssetImporter.GetAtPath(t);
                    ti.textureType = s == "normal" ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.sRGBTexture = s != "normal"; ti.maxTextureSize = 2048; ti.mipmapEnabled = true;
                    ti.streamingMipmaps = false; /* maillage en millimètres posé par script : le chargement progressif affichait des visages en 256 px */ ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.anisoLevel = 4; ti.SaveAndReimport();
                }
                // le squelette vient du prefab d'origine (sauvegardé à part au premier passage : son maillage d'origine n'est plus nécessaire)
                GameObject go = PrefabUtility.LoadPrefabContents(D + p[1] + ".prefab");
                var sk = go.GetComponentInChildren<SkinnedMeshRenderer>(); Mesh vieux = sk.sharedMesh;
                var m = new Mesh { name = cible + "_corps", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                using (var f = new BinaryReader(File.OpenRead(Path.Combine(entree, nom + ".bin"))))
                {
                    int n = f.ReadInt32(), nt = f.ReadInt32();
                    var v = new Vector3[n]; var no = new Vector3[n]; var uv = new Vector2[n]; var os = new int[n * 4]; var w = new float[n * 4]; var t = new int[nt * 3];
                    for (int i = 0; i < n; i++) v[i] = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    for (int i = 0; i < n; i++) no[i] = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    for (int i = 0; i < n; i++) uv[i] = new Vector2(f.ReadSingle(), f.ReadSingle());
                    for (int i = 0; i < os.Length; i++) os[i] = f.ReadInt32();
                    for (int i = 0; i < w.Length; i++) w[i] = f.ReadSingle();
                    for (int i = 0; i < t.Length; i++) t[i] = f.ReadInt32();
                    var bw = new BoneWeight[n];
                    for (int i = 0; i < n; i++) bw[i] = new BoneWeight { boneIndex0 = os[4 * i], boneIndex1 = os[4 * i + 1], boneIndex2 = os[4 * i + 2], boneIndex3 = os[4 * i + 3], weight0 = w[4 * i], weight1 = w[4 * i + 1], weight2 = w[4 * i + 2], weight3 = w[4 * i + 3] };
                    // sens des faces : d'après les normales (le repère des os peut être retourné)
                    float accord = 0f;
                    for (int i = 0; i < nt; i++) { Vector3 c = Vector3.Cross(v[t[3 * i + 1]] - v[t[3 * i]], v[t[3 * i + 2]] - v[t[3 * i]]); accord += Vector3.Dot(c.normalized, no[t[3 * i]] + no[t[3 * i + 1]] + no[t[3 * i + 2]]); }
                    if (accord < 0f) for (int i = 0; i < nt; i++) (t[3 * i + 1], t[3 * i + 2]) = (t[3 * i + 2], t[3 * i + 1]);
                    if (n < 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt16; // avant les triangles : le changer après les efface
                    m.vertices = v; m.normals = no; m.uv = uv; m.boneWeights = bw; m.triangles = t; m.bindposes = vieux.bindposes;
                    m.RecalculateBounds(); m.RecalculateTangents();
                    Debug.Log("BH_GREFFE " + cible + " sur " + p[1] + " sommets " + n + " triangles " + nt + " accord " + accord.ToString("0") + " bornes " + m.bounds + " avant " + vieux.bounds);
                }
                AssetDatabase.DeleteAsset(D + cible + "_corps.asset"); AssetDatabase.CreateAsset(m, D + cible + "_corps.asset");
                string cm = D + cible + "_corps.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(cm);
                if (mat == null) { mat = new Material(Shader.Find("HDRP/Lit")) { name = "corps" }; AssetDatabase.CreateAsset(mat, cm); }
                mat.name = "corps";
                sk.sharedMesh = m; sk.sharedMaterials = new[] { mat }; sk.localBounds = m.bounds;
                PrefabUtility.SaveAsPrefabAsset(go, D + cible + ".prefab"); PrefabUtility.UnloadPrefabContents(go);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
