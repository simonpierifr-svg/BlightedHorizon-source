using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>Restes de l'étage effondré : un seul mur continu, dont le bord suit une cassure rang de pierres par rang de pierres.</summary>
    public partial class WorldGenerator
    {
        const float Rang = 0.21f;       // hauteur d'un rang de maçonnerie

        void MurCasse(Transform root, Vector3 a, Vector3 u, float long_, List<float> crete, float haut, Material mat)
        {
            const float Pas = 0.27f, E = 0.125f;
            int n = Mathf.Max(4, Mathf.RoundToInt(long_ / Pas));
            float pas = long_ / n, g = a.x * 0.37f + a.z * 0.61f;
            var h = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) * pas, k = Mathf.Clamp(t / 1.6f - 0.5f, 0f, crete.Count - 1f);
                int k0 = Mathf.Min((int)k, crete.Count - 1), k1 = Mathf.Min(k0 + 1, crete.Count - 1);
                float y = Mathf.Lerp(crete[k0], crete[k1], Mathf.SmoothStep(0f, 1f, k - k0));
                // les angles tiennent mieux que le milieu des murs
                float coin = Mathf.Min(t, long_ - t);
                y = Mathf.Max(y, haut * 0.75f * Mathf.Clamp01(1f - coin / 1.5f));
                y += (Mathf.PerlinNoise(g + t * 1.7f, g) - 0.5f) * 0.9f + (Mathf.PerlinNoise(g, g + t * 5f) - 0.5f) * 0.35f;
                // le mur s'est couché d'un côté : haut près d'un angle, presque rasé vers l'autre
                float pente = Mathf.PerlinNoise(g * 3.1f, 7f) < 0.5f ? t / long_ : 1f - t / long_;
                y *= Mathf.Lerp(0.3f, 1.05f, Mathf.SmoothStep(0f, 1f, pente * 1.2f - 0.1f));
                // une seule baie d'étage encore lisible, dans la partie haute
                float b = t - long_ * (pente > t / long_ - 0.001f && pente < t / long_ + 0.001f ? 0.72f : 0.28f);
                if (Mathf.Abs(b) < 0.55f && y > 1.1f) y = 0.9f;
                h[i] = Mathf.Round(Mathf.Clamp(y, Rang, haut) / Rang) * Rang;
            }
            var mb = new MeshBuilder(2);
            Vector3 v = Vector3.Cross(Vector3.up, u);
            for (int i = 0; i < n; i++)
            {
                if (h[i] <= 0f) continue;
                float t0 = i * pas, t1 = t0 + pas, y = h[i];
                Vector3 p0 = u * t0, p1 = u * t1, m = Vector3.up * y;
                Vector2 q0 = new Vector2(t0 / 8f, 0f), q1 = new Vector2(t1 / 8f, 0f), dy = new Vector2(0f, y / 8f);
                mb.Quad(0, p0 - v * E, p1 - v * E, p1 - v * E + m, p0 - v * E + m, -v, q0, q1, q1 + dy, q0 + dy);
                mb.Quad(0, p1 + v * E, p0 + v * E, p0 + v * E + m, p1 + v * E + m, v, q1, q0, q0 + dy, q1 + dy);
                // cassure : dessus et tranches montrent le cœur du mur
                mb.Quad(1, p0 - v * E + m, p1 - v * E + m, p1 + v * E + m, p0 + v * E + m, Vector3.up, Vector2.zero, new Vector2(pas, 0f), new Vector2(pas, E * 2f), new Vector2(0f, E * 2f));
                Tranche(i > 0 ? h[i - 1] : 0f, p0, -u, y);
                Tranche(i < n - 1 ? h[i + 1] : 0f, p1, u, y);
            }
            if (mb.V.Count == 0) return;
            var go = new GameObject("Mur cassé") { hideFlags = Hide };
            go.transform.SetParent(root, false);
            go.transform.position = a;
            Mesh mesh = mb.Build("Mur cassé");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { mat, mRubble };
            go.AddComponent<MeshCollider>().sharedMesh = mesh;

            void Tranche(float bas, Vector3 p, Vector3 normale, float y)
            {
                if (bas >= y) return;
                Vector3 b0 = p - v * E + Vector3.up * bas, b1 = p + v * E + Vector3.up * bas, m = Vector3.up * (y - bas);
                mb.Quad(1, b0, b1, b1 + m, b0 + m, normale, Vector2.zero, new Vector2(E * 2f, 0f), new Vector2(E * 2f, y - bas), new Vector2(0f, y - bas));
            }
        }
    }
}
