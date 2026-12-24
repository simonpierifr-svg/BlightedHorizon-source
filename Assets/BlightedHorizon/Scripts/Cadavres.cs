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
        static Material sang;
        static readonly List<Pose> poses = new List<Pose>();

        public static void Poser(WorldGenerator w)
        {
            if (moi != null) Destroy(moi.gameObject);
            moi = new GameObject("Cadavres").AddComponent<Cadavres>();
            moi.StartCoroutine(moi.Figer(w));
        }

        IEnumerator Figer(WorldGenerator w)
        {
            if (poses.Count == 0)
            {
                foreach ((string modele, string tenue, string civil, float t) in new[] { ("Soldat_Garde", "bleu", "clair,gris", 1f), ("Soldat_Mercenaire", "brun", null, 1f), ("Soldat_Garde", "terre", "barbu,noir", 1f), ("Infecte_Rodeur", null, null, 1f), ("Infecte_Soldat", null, null, 1f), ("Soldat_Mercenaire", "noir", null, 1f) })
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
                    if (bb.size.y < 1.1f) poses.Add(new Pose { mesh = brut, mats = r.skin.sharedMaterials });
                    Destroy(g);
                    yield return null;
                }
            }
            if (poses.Count == 0 || w == null) yield break;
            if (sang == null) sang = Mats.Lit(new Color(0.075f, 0.007f, 0.005f), 0.5f);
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

        /// Mare au contour irrégulier qui épouse le terrain.
        void Mare(WorldGenerator w, System.Random h, Transform parent, Vector3 c, float r)
        {
            const int N = 40, K = 4;
            float g1 = (float)h.NextDouble() * 50f;
            var v = new List<Vector3>(); var no = new List<Vector3>(); var t = new List<int>();
            void P(float x, float z, float e) { v.Add(new Vector3(x - c.x, w.HeightAt(x, z) + e - c.y, z - c.z)); no.Add(Vector3.up); }
            P(c.x, c.z, 0.016f);
            for (int k = 1; k <= K; k++)
                for (int i = 0; i < N; i++)
                {
                    float a = i * Mathf.PI * 2f / N;
                    float b = r * (0.55f + 0.75f * Mathf.PerlinNoise(g1 + Mathf.Cos(a) * 1.3f, g1 + Mathf.Sin(a) * 1.3f) + 0.16f * Mathf.PerlinNoise(g1 + Mathf.Cos(a) * 5f, g1 + Mathf.Sin(a) * 5f)) * k / K;
                    P(c.x + Mathf.Cos(a) * b, c.z + Mathf.Sin(a) * b, k == K ? -0.004f : 0.014f);
                }
            for (int i = 0; i < N; i++)
            {
                int j = (i + 1) % N;
                t.Add(0); t.Add(1 + j); t.Add(1 + i);
                for (int k = 0; k < K - 1; k++)
                {
                    int a = 1 + k * N + i, b = 1 + k * N + j;
                    t.Add(a); t.Add(b); t.Add(a + N); t.Add(b); t.Add(b + N); t.Add(a + N);
                }
            }
            var m = new Mesh { name = "Mare" };
            m.SetVertices(v); m.SetNormals(no); m.SetTriangles(t, 0); m.RecalculateBounds();
            var go = new GameObject("Mare de sang");
            go.transform.SetParent(transform, false);
            go.transform.position = c;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = sang;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var l = go.AddComponent<LODGroup>();
            l.SetLODs(new[] { new LOD(0.02f, new Renderer[] { mr }) });
            l.RecalculateBounds();
        }
    }
}
