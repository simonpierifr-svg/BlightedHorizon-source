using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BlightedHorizon.EditorTools
{
    /// Export OBJ des personnages dans une pose de leur animation, pour contrôler leurs textures dans Blender. BH_OUT = dossier.
    public static class ExportPoses
    {
        static readonly CultureInfo C = CultureInfo.InvariantCulture;

        public static void Run()
        {
            string d = System.Environment.GetEnvironmentVariable("BH_OUT"); Directory.CreateDirectory(d);
            // BH_POSES : « Infecte_Rodeur@walk@0.4,... » (part de l'animation) ; sinon tous les personnages au repos
            string choix = System.Environment.GetEnvironmentVariable("BH_POSES");
            foreach (string m in choix != null ? choix.Split(',') : new[] { "Infecte_Rodeur", "Infecte_Hazmat", "Infecte_Ecorche", "Infecte_Soldat", "Infecte_Femme", "Soldat_Garde", "Soldat_Mercenaire", "Soldat_Garde:civil" })
            {
                string nom = m.Split(':', '@')[0]; string[] choisi = m.Split('@'); string clip = choisi.Length > 1 ? choisi[1] : "idle"; float part = choisi.Length > 2 ? float.Parse(choisi[2], C) : -1f;
                var go = Object.Instantiate(Resources.Load<GameObject>("Characters/" + nom));
                var sk = go.GetComponentInChildren<SkinnedMeshRenderer>();
                if (m.EndsWith(":civil")) sk.sharedMesh = Resources.Load<Mesh>("Characters/Soldat_Garde_civil");
                foreach (AnimationState a in go.GetComponent<Animation>()) if (a.name.ToLowerInvariant().EndsWith("|" + clip)) a.clip.SampleAnimation(go, part < 0f ? 0.3f : a.clip.length * part);
                var me = new Mesh(); sk.BakeMesh(me);
                var s = new StringBuilder("mtllib x.mtl\n");
                foreach (Vector3 v in me.vertices) { Vector3 w = sk.transform.rotation * v; s.Append("v " + (-w.x).ToString("F5", C) + " " + w.y.ToString("F5", C) + " " + w.z.ToString("F5", C) + "\n"); }
                foreach (Vector2 u in me.uv) s.Append("vt " + u.x.ToString("F5", C) + " " + u.y.ToString("F5", C) + "\n");
                foreach (Vector3 v in me.normals) { Vector3 w = sk.transform.rotation * v; s.Append("vn " + (-w.x).ToString("F4", C) + " " + w.y.ToString("F4", C) + " " + w.z.ToString("F4", C) + "\n"); }
                for (int i = 0; i < me.subMeshCount; i++)
                {
                    s.Append("usemtl s" + i + "_" + (i < sk.sharedMaterials.Length && sk.sharedMaterials[i] != null ? sk.sharedMaterials[i].name.Split(' ')[0] : "x") + "\n");
                    int[] t = me.GetTriangles(i);
                    for (int k = 0; k < t.Length; k += 3) { s.Append("f"); foreach (int q in new[] { t[k], t[k + 2], t[k + 1] }) s.Append(" " + (q + 1) + "/" + (q + 1) + "/" + (q + 1)); s.Append("\n"); }
                }
                File.WriteAllText(Path.Combine(d, m.Replace(':', '_') + ".obj"), s.ToString());
                Debug.Log("BH_POSE " + m + " " + me.vertexCount + " sous-maillages " + me.subMeshCount + " lisible " + sk.sharedMesh.isReadable);
                Object.DestroyImmediate(go);
            }
        }
    }
}
