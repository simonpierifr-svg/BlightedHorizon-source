using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BlightedHorizon.EditorTools
{
    /// Écrit le squelette au repos des infectés (noms, parents, matrices) et leur maillage au repos avec ses poids. BH_OUT = dossier.
    public static class ExportSquelettes
    {
        static readonly CultureInfo C = CultureInfo.InvariantCulture;
        static string F(float f) => f.ToString("R", C);
        static string M(Matrix4x4 m) { var s = new StringBuilder(); for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) { if (r + c > 0) s.Append(' '); s.Append(F(m[r, c])); } return s.ToString(); }

        public static void Run()
        {
            string d = System.Environment.GetEnvironmentVariable("BH_OUT"); Directory.CreateDirectory(d);
            foreach (string m in new[] { "Infecte_Rodeur", "Infecte_Hazmat", "Infecte_Ecorche", "Infecte_Soldat", "Infecte_Femme" })
            {
                var go = Object.Instantiate(Resources.Load<GameObject>("Characters/" + m));
                var sk = go.GetComponentInChildren<SkinnedMeshRenderer>(); Mesh me = sk.sharedMesh;
                var s = new StringBuilder();
                var idx = new Dictionary<Transform, int>(); for (int i = 0; i < sk.bones.Length; i++) idx[sk.bones[i]] = i;
                s.Append("rendu " + sk.name + " matrice " + M(sk.transform.localToWorldMatrix) + "\n");
                float[] tot = new float[sk.bones.Length]; foreach (BoneWeight w in me.boneWeights) { tot[w.boneIndex0] += w.weight0; tot[w.boneIndex1] += w.weight1; tot[w.boneIndex2] += w.weight2; tot[w.boneIndex3] += w.weight3; }
                for (int i = 0; i < sk.bones.Length; i++)
                {
                    Transform p = sk.bones[i].parent; int pi = -1; while (p != null && !idx.TryGetValue(p, out pi)) { pi = -1; p = p.parent; }
                    s.Append("os " + i + " " + pi + " " + sk.bones[i].name.Replace(' ', '_') + " " + F(tot[i]) + " " + M(me.bindposes[i].inverse) + "\n");
                }
                foreach (AnimationState a in go.GetComponent<Animation>())
                {
                    int pos = 0, rot = 0, sc = 0; foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(a.clip)) { if (b.propertyName.StartsWith("m_LocalPosition")) pos++; else if (b.propertyName.StartsWith("m_LocalRotation")) rot++; else sc++; }
                    s.Append("clip " + a.name.Replace(' ', '_') + " " + F(a.length) + " pos " + pos / 3 + " rot " + rot / 4 + " autre " + sc + "\n");
                }
                File.WriteAllText(Path.Combine(d, m + ".sk"), s.ToString());
                var o = new StringBuilder(); foreach (Vector3 v in me.vertices) o.Append("v " + F(v.x) + " " + F(v.y) + " " + F(v.z) + "\n");
                foreach (BoneWeight w in me.boneWeights) o.Append("w " + w.boneIndex0 + " " + F(w.weight0) + " " + w.boneIndex1 + " " + F(w.weight1) + " " + w.boneIndex2 + " " + F(w.weight2) + " " + w.boneIndex3 + " " + F(w.weight3) + "\n");
                int[] t = me.triangles; for (int k = 0; k < t.Length; k += 3) o.Append("f " + t[k] + " " + t[k + 1] + " " + t[k + 2] + "\n");
                File.WriteAllText(Path.Combine(d, m + ".rest"), o.ToString());
                Object.DestroyImmediate(go); Debug.Log("BH_SQ " + m);
            }
        }
    }
}
