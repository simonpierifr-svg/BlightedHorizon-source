using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>Écrit un objet (maillages, squelette, animations échantillonnées) en glTF pour Godot. Matières : fichier .mat.json lu ensuite par Outils/godot/matieres.py.</summary>
    public static class ExportGlb
    {
        static string F(float x) => (float.IsNaN(x) || float.IsInfinity(x) ? 0f : x).ToString("R", CultureInfo.InvariantCulture);
        static string S(string x) => "\"" + x.Replace("\\", "/").Replace("\"", "'") + "\"";
        static Vector3 P(Vector3 v) => new Vector3(-v.x, v.y, v.z);
        static Quaternion Q(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w);

        /// clips : animations à échantillonner sur l'objet ; garder : filtre des rendus (null = tous) ; chemin d'une texture : donné par l'appelant.
        public static string Ecrire(GameObject go, string dossier, string nom, IList<AnimationClip> clips, System.Func<Renderer, bool> garder, System.Func<Texture, string> chemin)
        {
            Directory.CreateDirectory(dossier);
            var bin = new MemoryStream(); var w = new BinaryWriter(bin); var vues = new List<string>(); var acc = new List<string>();
            int Vue(int debut, int cible) { while (bin.Length % 4 != 0) w.Write((byte)0); vues.Add("{\"buffer\":0,\"byteOffset\":" + debut + ",\"byteLength\":" + (bin.Length - debut) + (cible > 0 ? ",\"target\":" + cible : "") + "}"); return vues.Count - 1; }
            int Acc(int vue, int type, int n, string forme, string extra = "") { acc.Add("{\"bufferView\":" + vue + ",\"componentType\":" + type + ",\"count\":" + n + ",\"type\":\"" + forme + "\"" + extra + "}"); return acc.Count - 1; }

            // la pose écrite dans les nœuds est la pose de liaison actuelle de l'objet
            var tr = new List<Transform>(go.GetComponentsInChildren<Transform>(true)); var idx = new Dictionary<Transform, int>(); for (int i = 0; i < tr.Count; i++) idx[tr[i]] = i;
            var mats = new List<Material>(); var mail = new List<string>(); var peaux = new List<string>(); var maille = new Dictionary<int, int>(); var peau = new Dictionary<int, int>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (garder != null && !garder(r)) continue;
                var sk = r as SkinnedMeshRenderer; Mesh m = sk != null ? sk.sharedMesh : (r.TryGetComponent<MeshFilter>(out var mf) ? mf.sharedMesh : null); if (m == null || m.vertexCount == 0) continue;
                Vector3[] v = m.vertices, no = m.normals; Vector2[] uv = m.uv; Color32[] co = m.colors32; int n = v.Length;
                Vector3 mi = Vector3.one * float.MaxValue, ma = Vector3.one * float.MinValue; int d = (int)bin.Length;
                foreach (var a in v) { var b = P(a); mi = Vector3.Min(mi, b); ma = Vector3.Max(ma, b); w.Write(b.x); w.Write(b.y); w.Write(b.z); }
                string at = "\"POSITION\":" + Acc(Vue(d, 34962), 5126, n, "VEC3", ",\"min\":[" + F(mi.x) + "," + F(mi.y) + "," + F(mi.z) + "],\"max\":[" + F(ma.x) + "," + F(ma.y) + "," + F(ma.z) + "]");
                if (no.Length == n) { d = (int)bin.Length; foreach (var a in no) { var b = P(a).normalized; if (b == Vector3.zero) b = Vector3.up; w.Write(b.x); w.Write(b.y); w.Write(b.z); } at += ",\"NORMAL\":" + Acc(Vue(d, 34962), 5126, n, "VEC3"); }
                if (uv.Length == n) { d = (int)bin.Length; foreach (var a in uv) { w.Write(a.x); w.Write(1f - a.y); } at += ",\"TEXCOORD_0\":" + Acc(Vue(d, 34962), 5126, n, "VEC2"); }
                if (co.Length == n) { d = (int)bin.Length; foreach (var a in co) { w.Write(a.r); w.Write(a.g); w.Write(a.b); w.Write(a.a); } at += ",\"COLOR_0\":" + Acc(Vue(d, 34962), 5121, n, "VEC4", ",\"normalized\":true"); }
                if (sk != null)
                {
                    var bw = m.boneWeights; if (bw.Length == n)
                    {
                        d = (int)bin.Length; foreach (var a in bw) { w.Write((ushort)a.boneIndex0); w.Write((ushort)a.boneIndex1); w.Write((ushort)a.boneIndex2); w.Write((ushort)a.boneIndex3); } at += ",\"JOINTS_0\":" + Acc(Vue(d, 34962), 5123, n, "VEC4");
                        d = (int)bin.Length; foreach (var a in bw) { float t = Mathf.Max(1e-6f, a.weight0 + a.weight1 + a.weight2 + a.weight3); w.Write(a.weight0 / t); w.Write(a.weight1 / t); w.Write(a.weight2 / t); w.Write(a.weight3 / t); } at += ",\"WEIGHTS_0\":" + Acc(Vue(d, 34962), 5126, n, "VEC4");
                    }
                    d = (int)bin.Length; var bp = m.bindposes; var j = new StringBuilder(); int nb = 0;
                    for (int i = 0; i < bp.Length && i < sk.bones.Length; i++)
                    {
                        Matrix4x4 a = bp[i]; for (int c = 0; c < 4; c++) for (int l = 0; l < 4; l++) w.Write(a[l, c] * ((l == 0) != (c == 0) ? -1f : 1f));
                        j.Append(nb++ > 0 ? "," : "").Append(sk.bones[i] != null && idx.ContainsKey(sk.bones[i]) ? idx[sk.bones[i]] : 0);
                    }
                    peau[idx[r.transform]] = peaux.Count; peaux.Add("{\"inverseBindMatrices\":" + Acc(Vue(d, 0), 5126, nb, "MAT4") + ",\"joints\":[" + j + "]}");
                }
                var pr = new StringBuilder(); var sm = r.sharedMaterials;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    int[] t = m.GetTriangles(s); if (t.Length == 0) continue; d = (int)bin.Length; for (int i = 0; i < t.Length; i += 3) { w.Write(t[i]); w.Write(t[i + 2]); w.Write(t[i + 1]); }
                    int ia = Acc(Vue(d, 34963), 5125, t.Length, "SCALAR"); Material mt = sm.Length > 0 ? sm[Mathf.Min(s, sm.Length - 1)] : null; int im = -1;
                    if (mt != null) { im = mats.IndexOf(mt); if (im < 0) { im = mats.Count; mats.Add(mt); } }
                    pr.Append(pr.Length > 0 ? "," : "").Append("{\"attributes\":{" + at + "},\"indices\":" + ia + (im >= 0 ? ",\"material\":" + im : "") + "}");
                }
                if (pr.Length == 0) continue; maille[idx[r.transform]] = mail.Count; mail.Add("{\"name\":" + S(r.name) + ",\"primitives\":[" + pr + "]}");
            }
            string noeuds = Noeuds(tr, idx, maille, peau, go.transform);
            // animations : 30 images par seconde sur les os
            var anims = new List<string>();
            if (clips != null) foreach (var c in clips)
            {
                int n = Mathf.Max(2, Mathf.CeilToInt(c.length * 30f) + 1); int d = (int)bin.Length; for (int i = 0; i < n; i++) w.Write(c.length * i / (n - 1));
                int temps = Acc(Vue(d, 0), 5126, n, "SCALAR", ",\"min\":[0],\"max\":[" + F(c.length) + "]"); var pos = new Vector3[tr.Count, n]; var rot = new Quaternion[tr.Count, n];
                for (int i = 0; i < n; i++) { c.SampleAnimation(go, c.length * i / (n - 1)); for (int k = 1; k < tr.Count; k++) { pos[k, i] = P(tr[k].localPosition); rot[k, i] = Q(tr[k].localRotation); } }
                var ca = new StringBuilder(); var ech = new StringBuilder(); int ns = 0;
                for (int k = 1; k < tr.Count; k++)
                {
                    bool bp = false, br = false; for (int i = 1; i < n; i++) { bp |= (pos[k, i] - pos[k, 0]).sqrMagnitude > 1e-10f; br |= Quaternion.Angle(rot[k, i], rot[k, 0]) > 0.02f; }
                    bp |= (pos[k, 0] - P(tr[k].localPosition)).sqrMagnitude > 1e-10f;
                    if (bp) { d = (int)bin.Length; for (int i = 0; i < n; i++) { w.Write(pos[k, i].x); w.Write(pos[k, i].y); w.Write(pos[k, i].z); } Piste("translation", Acc(Vue(d, 0), 5126, n, "VEC3"), k); }
                    d = (int)bin.Length; for (int i = 0; i < n; i++) { var q = rot[k, i]; w.Write(q.x); w.Write(q.y); w.Write(q.z); w.Write(q.w); } Piste("rotation", Acc(Vue(d, 0), 5126, n, "VEC4"), k);
                }
                void Piste(string quoi, int sortie, int noeud) { ech.Append(ns > 0 ? "," : "").Append("{\"input\":" + temps + ",\"output\":" + sortie + "}"); ca.Append(ns > 0 ? "," : "").Append("{\"sampler\":" + ns + ",\"target\":{\"node\":" + noeud + ",\"path\":\"" + quoi + "\"}}"); ns++; }
                string na = c.name.Substring(c.name.LastIndexOf('|') + 1).ToLowerInvariant(); anims.Add("{\"name\":" + S(na) + ",\"channels\":[" + ca + "],\"samplers\":[" + ech + "]}");
            }
            var jm = new List<string>(); var gm = new List<string>();
            foreach (var m in mats)
            {
                string T(params string[] p) { foreach (string x in p) if (m.HasProperty(x) && m.GetTexture(x) != null) return S(chemin(m.GetTexture(x)) ?? ""); return "null"; }
                float V(string p, float def) => m.HasProperty(p) ? m.GetFloat(p) : def; Color cb = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
                gm.Add("{\"name\":" + S(m.name) + "}");
                jm.Add("{\"name\":" + S(m.name) + ",\"shader\":" + S(m.shader.name) + ",\"couleur\":[" + F(cb.r) + "," + F(cb.g) + "," + F(cb.b) + "," + F(cb.a) + "],\"base\":" + T("_BaseColorMap", "_MainTex") + ",\"normale\":" + T("_NormalMap", "_BumpMap") + ",\"masque\":" + T("_MaskMap") + ",\"metal\":" + F(V("_Metallic", 0f)) + ",\"lisse\":" + F(V("_Smoothness", 0.3f)) + ",\"lisse_min\":" + F(V("_SmoothnessRemapMin", 0f)) + ",\"lisse_max\":" + F(V("_SmoothnessRemapMax", 1f)) + ",\"decoupe\":" + F(V("_AlphaCutoffEnable", 0f)) + ",\"seuil\":" + F(V("_AlphaCutoff", 0.5f)) + ",\"deux_faces\":" + F(V("_DoubleSidedEnable", 0f)) + "}");
            }
            File.WriteAllBytes(Path.Combine(dossier, nom + ".bin"), bin.ToArray()); File.WriteAllText(Path.Combine(dossier, nom + ".mat.json"), "[" + string.Join(",\n", jm) + "]");
            string L(string cle, List<string> l) => l.Count == 0 ? "" : ",\"" + cle + "\":[" + string.Join(",\n", l) + "]";
            File.WriteAllText(Path.Combine(dossier, nom + ".gltf"), "{\"asset\":{\"version\":\"2.0\"},\"scene\":0,\"scenes\":[{\"nodes\":[0]}],\"nodes\":[" + noeuds + "]" + L("meshes", mail) + L("skins", peaux) + L("materials", gm) + L("animations", anims) + L("accessors", acc) + L("bufferViews", vues) + ",\"buffers\":[{\"uri\":" + S(nom + ".bin") + ",\"byteLength\":" + bin.Length + "}]}");
            return nom + " noeuds=" + tr.Count + " maillages=" + mail.Count + " peaux=" + peaux.Count + " animations=" + anims.Count + " octets=" + bin.Length;
        }

        static string Noeuds(List<Transform> tr, Dictionary<Transform, int> idx, Dictionary<int, int> maille, Dictionary<int, int> peau, Transform racine)
        {
            var l = new List<string>();
            for (int i = 0; i < tr.Count; i++)
            {
                var t = tr[i]; Vector3 p = t == racine ? Vector3.zero : P(t.localPosition), e = t == racine ? Vector3.one : t.localScale; Quaternion q = t == racine ? Quaternion.identity : Q(t.localRotation); var en = new List<string>(); foreach (Transform c in t) en.Add(idx[c].ToString());
                l.Add("{\"name\":" + S(t.name) + ",\"translation\":[" + F(p.x) + "," + F(p.y) + "," + F(p.z) + "],\"rotation\":[" + F(q.x) + "," + F(q.y) + "," + F(q.z) + "," + F(q.w) + "],\"scale\":[" + F(e.x) + "," + F(e.y) + "," + F(e.z) + "]" + (maille.ContainsKey(i) ? ",\"mesh\":" + maille[i] : "") + (peau.ContainsKey(i) ? ",\"skin\":" + peau[i] : "") + (en.Count > 0 ? ",\"children\":[" + string.Join(",", en) + "]" : "") + "}");
            }
            return string.Join(",\n", l);
        }
    }
}
