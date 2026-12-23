using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BlightedHorizon.EditorTools
{
    /// <summary>
    /// Mesure de tous les modèles et textures du jeu pour le codex : triangles par niveau de détail, dimensions,
    /// taille des textures et finesse réelle (pixels de texture par mètre de surface).
    /// -executeMethod BlightedHorizon.EditorTools.CodexMesures.Run, résultat dans $BH_CODEX/mesures.json
    /// </summary>
    public static class CodexMesures
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        const string R = "Assets/Resources/";
        static string J(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        static string N(double f) => f.ToString("0.####", Inv);

        class Tex { public string nom; public int w, h, eff; }

        static readonly Dictionary<string, Tex> cache = new Dictionary<string, Tex>();

        static Tex Lire(string chemin)
        {
            if (cache.TryGetValue(chemin, out var t)) return t;
            t = new Tex { nom = Path.GetFileNameWithoutExtension(chemin) };
            if (AssetImporter.GetAtPath(chemin) is TextureImporter ti)
            {
                ti.GetSourceTextureWidthAndHeight(out t.w, out t.h);
                var p = ti.GetPlatformTextureSettings("Standalone");
                int max = p.overridden ? p.maxTextureSize : ti.maxTextureSize;
                t.eff = Mathf.Min(max, Mathf.Max(t.w, t.h));
            }
            cache[chemin] = t;
            return t;
        }

        public static void Run()
        {
            string dir = System.Environment.GetEnvironmentVariable("BH_CODEX");
            Directory.CreateDirectory(dir);
            var o = new StringBuilder("{\n\"modeles\":[\n");
            bool un = true;
            foreach (string cat in new[] { "Props", "Vegetation", "Characters", "Animals", "Kit", "Weapons", "FirstPerson" })
                foreach (string g in AssetDatabase.FindAssets("t:Prefab", new[] { R + cat }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    if (p.Contains("/Q/") || p.Contains("_doublons") || Path.GetFileName(p).StartsWith("Perso_")) continue;
                    string s = Modele(cat, p);
                    if (s == null) continue;
                    if (!un) o.Append(",\n"); un = false;
                    o.Append(s);
                }
            o.Append("\n],\n\"textures\":[\n"); un = true;
            foreach (string f in Directory.GetFiles(R + "Textures"))
            {
                string c = f.Replace('\\', '/'), e = Path.GetExtension(c).ToLowerInvariant();
                if (e != ".png" && e != ".jpg" && e != ".tga" && e != ".exr") continue;
                Tex t = Lire(c);
                if (!un) o.Append(",\n"); un = false;
                o.Append("{\"nom\":" + J(t.nom) + ",\"w\":" + t.w + ",\"h\":" + t.h + ",\"eff\":" + t.eff + ",\"ko\":" + new FileInfo(f).Length / 1024 + "}");
            }
            o.Append("\n]\n}\n");
            File.WriteAllText(Path.Combine(dir, "mesures.json"), o.ToString());
            Debug.Log("BH_CODEX mesures écrites");
            if (Application.isBatchMode && System.Environment.GetEnvironmentVariable("BH_OUT") != null) BuildScript.BuildLinux();
            else if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        static string Modele(string cat, string chemin)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (go == null) return null;
            string id = go.name, dos = Path.GetDirectoryName(chemin).Replace('\\', '/');
            var tex = new List<string>();
            foreach (string f in Directory.GetFiles(dos))
            {
                string e = Path.GetExtension(f).ToLowerInvariant();
                if (e != ".png" && e != ".jpg" && e != ".tga") continue;
                if (cat == "Characters" && !Path.GetFileName(f).StartsWith(id + "_")) continue;
                tex.Add(f.Replace('\\', '/'));
            }
            // niveaux de détail
            var niveaux = new List<Renderer[]>();
            var lg = go.GetComponentInChildren<LODGroup>(true);
            if (lg != null && lg.lodCount > 0) foreach (LOD l in lg.GetLODs()) niveaux.Add(l.renderers);
            else niveaux.Add(go.GetComponentsInChildren<Renderer>(true));
            var tris = new List<string>();
            foreach (var n in niveaux) { long k = 0; foreach (Renderer r in n) { Mesh m = Maille(r); if (m != null) for (int i = 0; i < m.subMeshCount; i++) k += m.GetIndexCount(i) / 3; } tris.Add(k.ToString()); }
            Bounds b = default; bool vu = false; double aire = 0, pond = 0; int mats = 0;
            var util = new SortedDictionary<string, Tex>();
            foreach (Renderer r in niveaux[0])
            {
                Mesh m = Maille(r); if (m == null) continue;
                Matrix4x4 mx = r is SkinnedMeshRenderer ? Matrix4x4.identity : r.transform.localToWorldMatrix;
                Vector3[] v = m.vertices; Vector2[] uv = m.uv;
                for (int i = 0; i < v.Length; i++) { v[i] = mx.MultiplyPoint3x4(v[i]); if (!vu) { b = new Bounds(v[i], Vector3.zero); vu = true; } else b.Encapsulate(v[i]); }
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    mats++;
                    Material mt = s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null;
                    Tex t = Choisir(cat, id, mt, tex);
                    if (t != null) util[t.nom] = t;
                    int[] ix = m.GetTriangles(s); double a3 = 0, a2 = 0;
                    for (int i = 0; i + 2 < ix.Length; i += 3)
                    {
                        a3 += Vector3.Cross(v[ix[i + 1]] - v[ix[i]], v[ix[i + 2]] - v[ix[i]]).magnitude * 0.5;
                        if (uv.Length == v.Length) { Vector2 e1 = uv[ix[i + 1]] - uv[ix[i]], e2 = uv[ix[i + 2]] - uv[ix[i]]; a2 += Mathf.Abs(e1.x * e2.y - e1.y * e2.x) * 0.5; }
                    }
                    if (a3 <= 0) continue;
                    double ech = t != null && Mathf.Max(t.w, t.h) > 0 ? (double)t.eff / Mathf.Max(t.w, t.h) : 0;
                    aire += a3; if (t != null) pond += a3 * System.Math.Sqrt(a2 * t.w * ech * t.h * ech / a3);
                }
            }
            var o = new StringBuilder("{\"cat\":" + J(cat) + ",\"id\":" + J(id) + ",\"tris\":[" + string.Join(",", tris) + "],\"dims\":[" + N(b.size.x) + "," + N(b.size.y) + "," + N(b.size.z) + "],\"mats\":" + mats
                + ",\"finesse\":" + N(aire > 0 ? pond / aire : 0) + ",\"tex\":[");
            bool un = true;
            foreach (var t in util.Values) { if (!un) o.Append(","); un = false; o.Append("[" + J(t.nom) + "," + t.w + "," + t.h + "," + t.eff + "]"); }
            bool rel = false, mas = false;
            foreach (string f in tex) { string n = Path.GetFileNameWithoutExtension(f).ToLowerInvariant(); if (n.Contains("nor")) rel = true; if (n.Contains("mask")) mas = true; }
            o.Append("],\"relief\":" + (rel ? "true" : "false") + ",\"masque\":" + (mas ? "true" : "false") + ",\"anime\":" + (go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null ? "true" : "false") + "}");
            return o.ToString();
        }

        static Mesh Maille(Renderer r)
        {
            if (r == null) return null;
            if (r is SkinnedMeshRenderer s) return s.sharedMesh;
            var f = r.GetComponent<MeshFilter>(); return f != null ? f.sharedMesh : null;
        }

        static Tex Choisir(string cat, string id, Material m, List<string> tex)
        {
            string n = m != null ? m.name.Split(' ')[0].ToLowerInvariant() : "";
            string dossier = id.Contains("__") ? id.Substring(0, id.IndexOf("__")) : id, mieux = null; int note = 0;
            foreach (string f in tex)
            {
                string t = Path.GetFileNameWithoutExtension(f).ToLowerInvariant();
                if (!t.Contains("diff")) continue;
                int k = 1;
                if (n.Length > 0 && t == (dossier + "_" + n + "_diff").ToLowerInvariant()) k = 9;
                else if (n.Length > 2 && t.Contains(n)) k = 6;
                else if (cat == "Vegetation") foreach (string p in new[] { "leaves", "twigs", "trunk", "branches" }) if (n.Contains(p) && t.Contains(p)) k = 7;
                if (k <= 6 && t.StartsWith(dossier.ToLowerInvariant() + "_diff")) k = Mathf.Max(k, 5);
                if (k > note) { note = k; mieux = f; }
            }
            if (mieux != null) return Lire(mieux);
            if (m != null) foreach (string p in new[] { "_BaseColorMap", "_MainTex" })
                if (m.HasProperty(p) && m.GetTexture(p) != null) { string c = AssetDatabase.GetAssetPath(m.GetTexture(p)); if (!string.IsNullOrEmpty(c)) return Lire(c); }
            return null;
        }
    }
}
