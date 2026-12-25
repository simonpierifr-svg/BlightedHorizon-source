using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Port et carrière : grue, barques, caisses de pêche, bollards ; tapis convoyeur, trémie, tas de gravier, engins.
    /// Posés en dernier avec leur propre tirage, seulement là où rien n'est encore construit.
    /// </summary>
    public partial class WorldGenerator
    {
        Material mGravier;

        void Chantiers(System.Random h)
        {
            if (!Reel) return;
            Peintures();
            mGravier = Photo("T_rock", null, 0.08f); Mats.Tiling(mGravier, new Vector2(1f, 1f));
            foreach (Poi p in Pois)
            {
                if (p.id != "port" && p.id != "pecheurs" && p.id != "carriere") continue;
                Transform g = _root.Find(p.displayName);
                if (g == null) continue;
                if (p.id == "carriere") Carriere(p, h, g);
                else Quai(p, h, g, p.id == "port");
            }
            Physics.SyncTransforms();
            Enrichir();     // après tout le reste : rien de ce qui est numéroté ou tiré avant ne bouge
        }

        /// Place libre et presque plate la plus proche du centre ; un emplacement réservé ne resservira pas.
        bool Place(Poi p, float l, float d, float haut, System.Random h, out Vector3 pos, out float lacet, float pente = 1.1f, float rMin = 0f)
        {
            pos = default; lacet = 0f;
            float depart = Al(h) * 360f;
            for (float r = rMin; r < p.radius * 1.15f; r += 2.5f)
                for (int i = 0; i < 14; i++)
                {
                    float a = (depart + i * 25.7f + r * 11f) * Mathf.Deg2Rad;
                    float x = p.position.x + Mathf.Cos(a) * r, z = p.position.z + Mathf.Sin(a) * r;
                    float yaw = 15f * (int)(Al(h) * 24f);
                    if (RoadDistAt(x, z) < 4f + Mathf.Max(l, d) / 2f) continue;
                    float y = Pied(x, z, l, d, yaw, out float ecart);
                    if (y < 0.9f || ecart > pente || !Vide(new Vector3(x, y, z), new Vector3(l, haut, d), yaw)) continue;
                    pos = new Vector3(x, y, z); lacet = yaw;
                    return true;
                }
            return false;
        }

        // ---------------------------------------------------------------- port
        void Quai(Poi p, System.Random h, Transform g, bool industriel)
        {
            if (industriel && Place(p, 5f, 5f, 12f, h, out Vector3 c, out float yaw, 1.4f)) Grue(c, yaw, g);
            // barques : tirées sur le sable, couchées sur un flanc
            int faites = 0;
            float d0 = Al(h) * 360f;
            for (int i = 0; i < 90 && faites < (industriel ? 4 : 5); i++)
            {
                float a = (d0 + i * 47f) * Mathf.Deg2Rad, r = p.radius * (0.35f + 1.25f * Al(h));
                float x = p.position.x + Mathf.Cos(a) * r, z = p.position.z + Mathf.Sin(a) * r, y = HeightAt(x, z);
                if (y < 0.35f || y > 1.9f || RoadDistAt(x, z) < 5f) continue;
                Vector3 n = NormaleSol(x, z);
                if (n.y < 0.95f || !Vide(new Vector3(x, y + 0.2f, z), new Vector3(2.2f, 1f, 5f), 0f)) continue;
                Vector3 mer = Vector3.ProjectOnPlane(new Vector3(n.x, 0f, n.z), n);
                if (mer.sqrMagnitude < 1e-5f) mer = Vector3.forward;
                Quaternion q = Quaternion.LookRotation(mer.normalized, n) * Quaternion.Euler(0f, (Al(h) - 0.5f) * 70f, (Al(h) < 0.5f ? -1f : 1f) * (9f + 6f * Al(h)));
                Barque(new Vector3(x, y - 0.03f, z), q, faites % 3, g);
                Physics.SyncTransforms();
                faites++;
            }
            // caisses de pêche, bidons, cordages, par petits tas
            for (int k = 0; k < (industriel ? 7 : 5); k++)
            {
                if (!Place(p, 2.4f, 2.4f, 1.6f, h, out Vector3 t, out float ty, 0.35f, 4f + 4f * k)) continue;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 o = Quaternion.Euler(0f, ty + i * 90f, 0f) * new Vector3(0.62f, 0f, 0.35f * Al(h));
                    AuTerrain(Un(h, "plastic_crate_01", "plastic_crate_02", "wooden_crate_01", "wooden_bucket_01", "wooden_barrels_01__a", "plastic_crate_02", "industrial_pastic_container", "Barrel_02"), t.x + o.x, t.z + o.z, Al(h) * 360f, g);
                }
            }
            if (industriel)
                for (int k = 0; k < 2; k++)
                    if (Place(p, 2.6f, 2.6f, 2f, h, out Vector3 e, out float ey, 0.4f, 10f)) AuTerrain(k == 0 ? "portable_generator" : "hand_truck", e.x, e.z, ey, g);
        }

        void Barque(Vector3 pos, Quaternion q, int couleur, Transform g)
        {
            // 0 coque peinte, 1 bois, 2 liston
            var mb = new MeshBuilder(3);
            const float L = 4.7f; const int N = 14, M = 7;
            Vector3 P(int i, int j, float dedans)
            {
                float t = (float)i / N, s = (float)j / M;                     // t : poupe → proue, s : quille → liston
                float large = 0.86f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Lerp(0.30f, 1f, t))), 0.62f) - dedans;
                float quille = 0.34f * Mathf.Pow(t, 5f) + 0.04f * (1f - t), liston = 0.66f + 0.30f * t * t + 0.05f * (1f - t) * (1f - t);
                float w = Mathf.Max(0f, large) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(s * Mathf.PI / 2f)), 0.62f);
                return new Vector3(w, Mathf.Lerp(quille + dedans, liston, Mathf.Pow(s, 1.35f)), (t - 0.5f) * L);
            }
            foreach (float cote in new[] { -1f, 1f })
                for (int i = 0; i < N; i++)
                    for (int j = 0; j < M; j++)
                        for (int peau = 0; peau < 2; peau++)
                        {
                            float e = peau * 0.035f;
                            Vector3 a = P(i, j, e), b = P(i + 1, j, e), c = P(i + 1, j + 1, e), d = P(i, j + 1, e);
                            a.x *= cote; b.x *= cote; c.x *= cote; d.x *= cote;
                            Vector3 n = Vector3.Cross(b - a, d - a) + Vector3.Cross(d - c, b - c);
                            if (n.sqrMagnitude < 1e-10f) continue;
                            n.Normalize();
                            Vector3 vers = new Vector3(cote, -0.4f, 0f);
                            if ((Vector3.Dot(n, vers) > 0f) == (peau == 1)) n = -n;
                            Vector2 U(int ii, int jj) => new Vector2(ii * L / N / 2f, jj * 0.13f / 2f);
                            mb.Quad(peau, a, b, c, d, n, U(i, j), U(i + 1, j), U(i + 1, j + 1), U(i, j + 1));
                        }
            // tableau arrière, liston, bancs, varangues, quille
            for (int j = 0; j < M; j++)
            {
                Vector3 a = P(0, j, 0f), b = P(0, j + 1, 0f);
                Vector3 a2 = new Vector3(-a.x, a.y, a.z), b2 = new Vector3(-b.x, b.y, b.z);
                mb.Quad(0, a2, a, b, b2, Vector3.back, new Vector2(0f, a.y / 2f), new Vector2(a.x, a.y / 2f), new Vector2(b.x, b.y / 2f), new Vector2(0f, b.y / 2f));
                mb.Quad(1, a2 + Vector3.forward * 0.04f, a + Vector3.forward * 0.04f, b + Vector3.forward * 0.04f, b2 + Vector3.forward * 0.04f, Vector3.forward, new Vector2(0f, a.y / 2f), new Vector2(a.x, a.y / 2f), new Vector2(b.x, b.y / 2f), new Vector2(0f, b.y / 2f));
            }
            foreach (float cote in new[] { -1f, 1f })
                for (int i = 0; i < N; i++)
                {
                    Vector3 a = P(i, M, 0.01f), b = P(i + 1, M, 0.01f); a.x *= cote; b.x *= cote;
                    Barre(mb, 2, a, b, 0.075f);
                    if (i % 2 == 1 && i < N - 1)
                        for (int j = 0; j < M; j++) { Vector3 v0 = P(i, j, 0.05f), v1 = P(i, j + 1, 0.05f); v0.x *= cote; v1.x *= cote; if ((v1 - v0).sqrMagnitude > 1e-6f) Barre(mb, 1, v0, v1, 0.035f); }
                }
            foreach (int i in new[] { 2, 6, 10 })
            {
                Vector3 a = P(i, M - 2, 0.03f);
                Bloc(mb, 1, new Vector3(0f, a.y, a.z), new Vector3(a.x * 2f, 0.04f, 0.27f), Quaternion.identity);
            }
            Bloc(mb, 1, new Vector3(0f, 0.17f, -0.3f), new Vector3(0.62f, 0.03f, 2.9f), Quaternion.identity);
            foreach (float s in new[] { -0.16f, 0.2f })     // avirons posés sur les bancs
            {
                Barre(mb, 1, new Vector3(s, 0.62f, -1.5f), new Vector3(s * 0.4f, 0.68f, 1.1f), 0.045f);
                Bloc(mb, 1, new Vector3(s * 0.35f, 0.69f, 1.4f), new Vector3(0.14f, 0.03f, 0.62f), Quaternion.identity);
            }
            Material coque = couleur == 0 ? mPeintVert : couleur == 1 ? mPeintBlanc : mPeintRouge;
            Forme("Barque échouée", mb, g, pos, q, new[] { coque, mPlanks, mPeintBlanc }, true);
        }

        // poutre treillis à section carrée
        static void Treillis(MeshBuilder mb, int sub, Vector3 a, Vector3 b, float cote, float fer)
        {
            Vector3 d = (b - a).normalized, u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized * cote / 2f, v = Vector3.Cross(d, u).normalized * cote / 2f;
            Vector3[] k = { u + v, u - v, -u - v, -u + v };
            int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / cote));
            for (int f = 0; f < 4; f++)
            {
                Barre(mb, sub, a + k[f], b + k[f], fer);
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, (float)i / n), q = Vector3.Lerp(a, b, (float)(i + 1) / n);
                    Barre(mb, sub, p + k[(f + i) % 4], q + k[(f + i + 1) % 4], fer * 0.55f);
                    Barre(mb, sub, q + k[f], q + k[(f + 1) % 4], fer * 0.55f);
                }
            }
        }

        void Grue(Vector3 sol, float lacet, Transform g)
        {
            // 0 jaune, 1 métal, 2 béton, 3 vitre, 4 rouille
            var mb = new MeshBuilder(5);
            Bloc(mb, 2, new Vector3(0f, -0.7f, 0f), new Vector3(4.4f, 2.6f, 4.4f), Quaternion.identity, 4f);
            Treillis(mb, 0, new Vector3(0f, 0.6f, 0f), new Vector3(0f, 11.5f, 0f), 1.5f, 0.14f);
            for (int i = 0; i < 34; i++) Barre(mb, 1, new Vector3(-0.22f, 0.8f + i * 0.31f, -0.62f), new Vector3(0.22f, 0.8f + i * 0.31f, -0.62f), 0.03f);
            Tube(mb, 1, Vector3.up * 11.5f, Vector3.up * 12f, 1.1f, 1.1f, 20, 2f, true);
            Bloc(mb, 0, new Vector3(1.5f, 13f, 0.5f), new Vector3(1.5f, 2f, 1.8f), Quaternion.identity);
            Bloc(mb, 3, new Vector3(1.5f, 13.35f, 1.42f), new Vector3(1.25f, 1f, 0.05f), Quaternion.identity);
            Bloc(mb, 3, new Vector3(2.27f, 13.35f, 0.55f), new Vector3(0.05f, 1f, 1.3f), Quaternion.identity);
            Vector3 pied = new Vector3(0f, 12.3f, 0.4f), bout = new Vector3(0f, 17.5f, 15f), tete = new Vector3(0f, 17.2f, -0.6f);
            Treillis(mb, 0, pied, bout, 0.95f, 0.1f);
            Treillis(mb, 0, new Vector3(0f, 12f, -0.6f), tete, 0.8f, 0.1f);
            Treillis(mb, 0, new Vector3(0f, 12.5f, -0.5f), new Vector3(0f, 12.5f, -5f), 1.1f, 0.1f);
            Bloc(mb, 2, new Vector3(0f, 12.3f, -5.1f), new Vector3(2f, 1.7f, 1.3f), Quaternion.identity);
            foreach (float s in new[] { -0.35f, 0.35f })
            {
                Barre(mb, 1, tete + Vector3.right * s, bout + Vector3.right * s, 0.035f);
                Barre(mb, 1, tete + Vector3.right * s, new Vector3(s, 13.2f, -4.9f), 0.035f);
                Barre(mb, 1, bout + new Vector3(s * 0.4f, -0.4f, 0f), bout + new Vector3(s * 0.4f, -9.4f, 0f), 0.025f);
            }
            Bloc(mb, 4, bout + Vector3.down * 9.7f, new Vector3(0.5f, 0.7f, 0.3f), Quaternion.identity);
            for (int i = 0; i < 8; i++)     // crochet
            {
                float a0 = -40f + i * 32f, a1 = a0 + 32f;
                Vector3 H(float a) => bout + Vector3.down * 10.45f + new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad), 0f) * 0.3f;
                Barre(mb, 4, H(a0), H(a1), 0.1f);
            }
            Forme("Grue du quai", mb, g, sol, Quaternion.Euler(0f, lacet, 0f), new[] { mPeintJaune, mTole, mBunker, mVitreSombre, Photo("M_rouille", null, 0.15f, 0.2f) }, true);
            Physics.SyncTransforms();
        }

        // ---------------------------------------------------------------- carrière
        void Carriere(Poi p, System.Random h, Transform g)
        {
            if (Place(p, 6f, 20f, 3f, h, out Vector3 c, out float yaw, 2.4f)) Concasseur(c, yaw, h, g);
            for (int k = 0; k < 6; k++)
            {
                float r = 2.6f + 2.2f * Al(h);
                if (Place(p, r * 2f, r * 2f, 2f, h, out Vector3 t, out _, 1.6f, 6f + 3f * k)) Tas(t, r, r * (0.52f + 0.1f * Al(h)), h, g);
            }
            if (Place(p, 3.4f, 8f, 3f, h, out Vector3 v, out float vy, 0.8f, 8f)) AuTerrain("sf_camion_ural", v.x, v.z, vy, g, true);
            for (int k = 0; k < 9; k++)
                if (Place(p, 1.8f, 1.8f, 1.5f, h, out Vector3 t, out float ty, 0.35f, 5f + 3.2f * k))
                    AuTerrain(Un(h, "portable_generator", "old_military_compressor", "hand_truck", "cement_bag", "concrete_road_barrier", "concrete_road_barrier_02", "old_tyre", "Barrel_01", "utility_box_02", "wooden_ladder", "industrial_storage_cart"), t.x, t.z, ty, g);
        }

        void Tas(Vector3 sol, float r, float haut, System.Random h, Transform g)
        {
            var mb = new MeshBuilder(1);
            const int A = 28, B = 9; float o = Al(h) * 90f;
            Vector3 S(int i, int j)
            {
                float a = (i % A) * 2f * Mathf.PI / A, t = (float)j / B;
                float rr = r * t * (1f + 0.22f * (Mathf.PerlinNoise(o + Mathf.Cos(a) * 1.3f, o + Mathf.Sin(a) * 1.3f) - 0.5f));
                float x = Mathf.Cos(a) * rr, z = Mathf.Sin(a) * rr;
                float y = haut * (1f - Mathf.Pow(t, 1.12f)) * (t < 0.12f ? 0.94f : 1f) + (Mathf.PerlinNoise(o + x * 1.1f, z * 1.1f) - 0.5f) * 0.35f * Mathf.Sin(t * Mathf.PI);
                // le bord s'enfonce dans le terrain réel
                float bord = HeightAt(sol.x + x, sol.z + z) - sol.y;
                return new Vector3(x, Mathf.Lerp(y, y + bord, t) - (j == B ? 0.25f : 0f), z);
            }
            Vector3 Nm(int i, int j)
            {
                if (j == 0) return Vector3.up;
                Vector3 e = S(i + 1, j) - S(i + A - 1, j), f = S(i, Mathf.Min(j + 1, B)) - S(i, j - 1);
                Vector3 n = Vector3.Cross(e, f).normalized; return n.y < 0f ? -n : n;
            }
            for (int i = 0; i < A; i++)
                for (int j = 0; j < B; j++)
                {
                    Vector3 a = S(i, j), b = S(i + 1, j), c = S(i + 1, j + 1), d = S(i, j + 1);
                    Vector2 U(Vector3 q) => new Vector2(q.x, q.z) / 2.2f;
                    Lisse(mb, 0, a, b, c, d, Nm(i, j), Nm(i + 1, j), Nm(i + 1, j + 1), Nm(i, j + 1), U(a), U(b), U(c), U(d));
                }
            Forme("Tas de gravier", mb, g, sol, Quaternion.identity, new[] { mGravier }, true);
            for (int i = 0; i < 7; i++)
            {
                float a = Al(h) * 6.283f, d = r * (0.95f + 0.45f * Al(h)), x = sol.x + Mathf.Cos(a) * d, z = sol.z + Mathf.Sin(a) * d;
                PropLibrary.Spawn(Un(h, "stone_01", "rock_07", "boulder_01"), new Vector3(x, HeightAt(x, z) - 0.05f, z), Al(h) * 360f, 0.25f + 0.4f * Al(h), g, false, byHeight: false, Hide);
            }
            Physics.SyncTransforms();
        }

        void Concasseur(Vector3 sol, float lacet, System.Random h, Transform g)
        {
            // 0 jaune, 1 métal, 2 béton, 3 caoutchouc, 4 rouille
            var mb = new MeshBuilder(5);
            Quaternion q = Quaternion.Euler(0f, lacet, 0f);
            float Sol(float x, float z) { Vector3 w = sol + q * new Vector3(x, 0f, z); return HeightAt(w.x, w.z) - sol.y; }
            // trémie sur quatre pieds
            Vector3 T = new Vector3(0f, 0f, -7f);
            float hx = 1.5f;
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                {
                    Vector3 k = T + new Vector3(sx * hx, 0f, sz * hx);
                    Barre(mb, 0, new Vector3(k.x, Sol(k.x, k.z) - 0.4f, k.z), k + Vector3.up * 3.3f, 0.2f);
                    Barre(mb, 0, k + Vector3.up * 0.7f, T + new Vector3(-sx * hx, 3f, sz * hx), 0.09f);
                    Bloc(mb, 2, new Vector3(k.x, Sol(k.x, k.z) - 0.2f, k.z), new Vector3(0.7f, 0.7f, 0.7f), Quaternion.identity);
                }
            Vector3[] hautT = { new Vector3(-2.1f, 5f, -2.1f), new Vector3(2.1f, 5f, -2.1f), new Vector3(2.1f, 5f, 2.1f), new Vector3(-2.1f, 5f, 2.1f) };
            Vector3[] basT = { new Vector3(-0.5f, 2.7f, -0.5f), new Vector3(0.5f, 2.7f, -0.5f), new Vector3(0.5f, 2.7f, 0.5f), new Vector3(-0.5f, 2.7f, 0.5f) };
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Vector3 a = T + basT[i], b = T + basT[j], c = T + hautT[j], d = T + hautT[i];
                Vector3 n = Vector3.Cross(b - a, d - a).normalized; if (Vector3.Dot(n, (a + c) / 2f - T - Vector3.up * 3.8f) < 0f) n = -n;
                mb.Quad(4, a, b, c, d, n, Vector2.zero, new Vector2(0.5f, 0f), new Vector2(2f, 1.4f), new Vector2(0f, 1.4f));
                mb.Quad(4, a - n * 0.05f, b - n * 0.05f, c - n * 0.05f, d - n * 0.05f, -n, Vector2.zero, new Vector2(0.5f, 0f), new Vector2(2f, 1.4f), new Vector2(0f, 1.4f));
                Barre(mb, 0, c, d, 0.14f);
                Barre(mb, 0, T + new Vector3(Mathf.Sign(basT[i].x) * hx, 3.2f, Mathf.Sign(basT[i].z) * hx), T + new Vector3(Mathf.Sign(basT[j].x) * hx, 3.2f, Mathf.Sign(basT[j].z) * hx), 0.16f);
            }
            // tapis : poutre treillis inclinée, bande, rouleaux, passerelle
            Vector3 A = new Vector3(0f, 1.7f, -7.2f), B = new Vector3(0f, 6.6f, 8.6f), dir = (B - A).normalized, nr = Vector3.Cross(dir, Vector3.right).normalized;
            if (nr.y < 0f) nr = -nr;
            Treillis(mb, 0, A - nr * 0.45f, B - nr * 0.45f, 0.8f, 0.09f);
            Quaternion rq = Quaternion.LookRotation(dir, nr);
            float lg = (B - A).magnitude;
            Bloc(mb, 3, (A + B) / 2f + nr * 0.12f, new Vector3(0.86f, 0.03f, lg), rq);
            foreach (float s in new[] { -1f, 1f }) Bloc(mb, 3, (A + B) / 2f + nr * 0.2f + Vector3.right * s * 0.5f, new Vector3(0.24f, 0.03f, lg), rq * Quaternion.Euler(0f, 0f, s * 32f));
            for (float t = 0f; t <= lg; t += 1.1f) { Vector3 c = A + dir * t; Tube(mb, 1, c + nr * 0.05f - Vector3.right * 0.55f, c + nr * 0.05f + Vector3.right * 0.55f, 0.06f, 0.06f, 8); }
            foreach (Vector3 e in new[] { A, B }) Tube(mb, 1, e - Vector3.right * 0.5f, e + Vector3.right * 0.5f, 0.2f, 0.2f, 14, 2f, true);
            foreach (float t in new[] { 0.42f, 0.85f })     // béquilles
            {
                Vector3 c = Vector3.Lerp(A, B, t) - nr * 0.85f;
                foreach (float s in new[] { -1f, 1f }) { float x = s * 1.05f; Barre(mb, 0, new Vector3(x, Sol(x, c.z) - 0.4f, c.z), c + Vector3.right * s * 0.4f, 0.14f); }
                Barre(mb, 0, new Vector3(-0.8f, c.y * 0.5f, c.z), new Vector3(0.8f, c.y * 0.5f, c.z), 0.1f);
            }
            Forme("Tapis convoyeur", mb, g, sol, q, new[] { mPeintJaune, mTole, mBunker, Mats.Lit(new Color(0.045f, 0.043f, 0.04f), 0.22f), Photo("M_rouille", null, 0.15f, 0.2f) }, true);
            Physics.SyncTransforms();
            Vector3 w2 = sol + q * new Vector3(0f, 0f, 9.4f);
            w2.y = HeightAt(w2.x, w2.z);
            if (w2.y > 1f) Tas(w2, 3.6f, 2.5f, h, g);
        }
    }
}
