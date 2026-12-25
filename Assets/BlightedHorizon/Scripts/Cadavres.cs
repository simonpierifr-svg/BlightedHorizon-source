using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Morts au sol et mares de sang, là où la catastrophe a frappé. Les poses viennent des animations de mort :
    /// un maillage figé par pose, partagé par tous les corps, donc aucune animation à calculer.
    /// </summary>
    public sealed class Cadavres : MonoBehaviour
    {
        sealed class Pose { public Mesh mesh; public Material[] mats; }

        static Cadavres moi;
        static readonly List<Pose> poses = new List<Pose>();

        public static void Poser(WorldGenerator w)
        {
            if (moi != null) Destroy(moi.gameObject);
            moi = new GameObject("Cadavres").AddComponent<Cadavres>();
            moi.StartCoroutine(moi.Figer(w));
        }

        /// Un mort de plusieurs semaines : peau et tissus ternis, plus aucun reflet de plastique.
        static Material[] Morts(Material[] vifs)
        {
            var r = new Material[vifs.Length];
            for (int i = 0; i < r.Length; i++)
            {
                if (vifs[i] == null) continue;
                r[i] = new Material(vifs[i]);
                Color c = r[i].GetColor("_BaseColor"); r[i].SetColor("_BaseColor", new Color(c.r * 0.84f, c.g * 0.79f, c.b * 0.72f, c.a));
                r[i].SetFloat("_Smoothness", 0.06f); r[i].SetFloat("_SmoothnessRemapMax", 0.12f); r[i].SetFloat("_NormalScale", 1.3f);
            }
            return r;
        }

        /// Le n-ième corps posé, pour les captures.
        public static Transform Numero(int n) => moi != null && moi.transform.childCount > 0 ? moi.transform.GetChild(n % moi.transform.childCount) : null;

        IEnumerator Figer(WorldGenerator w)
        {
            if (poses.Count == 0)
            {
                foreach ((string modele, string tenue, string civil, float t) in new (string, string, string, float)[] { ("Soldat_Mercenaire", "brun", null, 1f), ("Infecte_Rodeur", null, null, 1f), ("Infecte_Soldat", null, null, 1f), ("Infecte_Femme", null, null, 1f), ("Infecte_Ouvrier", null, null, 1f), ("Infecte_Hazmat", null, null, 1f), ("Soldat_Mercenaire", "noir", null, 1f) })
                {
                    var g = new GameObject("Pose");
                    g.transform.position = new Vector3(0f, -500f, 0f);
                    CharacterRig r = CharacterRig.Spawn(modele, g.transform, 1.76f, null, tenue, civil);
                    if (r == null) { Destroy(g); continue; }
                    // mise à l'échelle au premier LateUpdate, puis dernière image de la mort
                    for (int i = 0; i < 4 && !r.Fitted; i++) yield return null;
                    r.Die();
                    AnimationState mort = null;
                    foreach (AnimationState a in r.anim) if (a.name.ToLowerInvariant().Contains("death") || a.name.ToLowerInvariant().EndsWith("|defeat")) mort = a;
                    if (mort == null) { Destroy(g); continue; }
                    mort.speed = 0f; mort.enabled = true; mort.weight = 1f; mort.normalizedTime = 0.985f * t;
                    r.anim.Sample();
                    var brut = new Mesh();
                    r.skin.BakeMesh(brut);
                    // repère : à plat, centré, posé sur y = 0
                    Vector3[] v = brut.vertices, n = brut.normals;
                    Transform s = r.skin.transform;
                    var bb = new Bounds();
                    for (int i = 0; i < v.Length; i++)
                    {
                        v[i] = s.rotation * v[i]; if (n.Length > i) n[i] = s.rotation * n[i];
                        if (i == 0) bb = new Bounds(v[0], Vector3.zero); else bb.Encapsulate(v[i]);
                    }
                    Vector3 o = new Vector3(bb.center.x, bb.min.y + 0.03f, bb.center.z);
                    for (int i = 0; i < v.Length; i++) v[i] -= o;
                    brut.vertices = v; brut.normals = n;
                    brut.RecalculateBounds(); brut.RecalculateTangents();
                    brut.name = "Corps " + modele;
                    // un corps encore debout (pas d'animation de chute) n'a rien à faire au sol
                    if (bb.size.y < 1.1f) poses.Add(new Pose { mesh = brut, mats = Morts(r.skin.sharedMaterials) });
                    Destroy(g);
                    yield return null;
                }
            }
            if (poses.Count == 0 || w == null) yield break;
            for (int i = 0; i < Gore.NbSangs; i++) { Gore.Sang(i); yield return null; }
            var h = new System.Random(w.GeneratedSeed * 31337 + 5);
            Physics.SyncTransforms();
            int total = 0;
            foreach (Poi p in w.Pois)
            {
                int n = p.id == "harlow" || p.id == "hopital" ? 9 : p.id == "camp" ? 2 : p.id == "nomades" || p.id == "pecheurs" || p.id == "ranch" ? 0 : p.radius > 25f ? 4 : 2;
                for (int i = 0, essais = 0; i < n && essais < n * 6; essais++)
                {
                    float a = (float)h.NextDouble() * Mathf.PI * 2f, r = (0.25f + 0.7f * (float)h.NextDouble()) * p.radius;
                    if (Corps(w, h, p.position.x + Mathf.Cos(a) * r, p.position.z + Mathf.Sin(a) * r)) { i++; total++; }
                }
                yield return null;
            }
            foreach (List<Vector3> route in w.Roads)
                for (int i = 14; i < route.Count - 8; i += 18 + h.Next(30))
                {
                    float c = ((float)h.NextDouble() - 0.5f) * 5f;
                    if (Corps(w, h, route[i].x + c, route[i].z + c * 0.6f)) total++;
                }
            Debug.Log("[Blighted Horizon] corps posés : " + total + ", poses : " + poses.Count);
        }

        bool Corps(WorldGenerator w, System.Random h, float x, float z)
        {
            float y = w.HeightAt(x, z);
            Vector3 n = new Vector3(w.HeightAt(x - 0.7f, z) - w.HeightAt(x + 0.7f, z), 1.4f, w.HeightAt(x, z - 0.7f) - w.HeightAt(x, z + 0.7f)).normalized;
            if (y < 0.9f || n.y < 0.95f) return false;
            Vector3 p = new Vector3(x, y, z);
            foreach (Collider c in Physics.OverlapBox(p + Vector3.up * 0.75f, new Vector3(1f, 0.5f, 1f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) if (!(c is TerrainCollider)) return false;
            Pose q = poses[h.Next(poses.Count)];
            var go = new GameObject("Corps");
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(p, Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0f, h.Next(360), 0f));
            go.AddComponent<MeshFilter>().sharedMesh = q.mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = q.mats;
            var l = go.AddComponent<LODGroup>();
            l.SetLODs(new[] { new LOD(0.02f, new Renderer[] { r }) });
            l.RecalculateBounds();
            Mare(w, h, go.transform, p + go.transform.right * (((float)h.NextDouble() - 0.5f) * 0.5f), 0.45f + (float)h.NextDouble() * 0.5f);
            return true;
        }

        /// Sang séché, projeté sur le sol et le bas du corps : il épouse la matière au lieu de la couvrir d'une plaque lisse.
        void Mare(WorldGenerator w, System.Random h, Transform parent, Vector3 c, float r)
        {
            Transform t = Gore.Tache(Gore.Sang(h.Next(Gore.NbSangs)), r * 3f, 70f);
            if (t == null) return;
            t.SetParent(parent, true);
            t.SetPositionAndRotation(new Vector3(c.x, w.HeightAt(c.x, c.z), c.z), Quaternion.LookRotation(-parent.up, Quaternion.Euler(0f, h.Next(360), 0f) * Vector3.forward));
        }
    }
}
