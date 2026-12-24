using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>Grands repères de l'île modélisés pièce par pièce : antenne satellite, phare, station-service, entrée de métro, roue-pelle.</summary>
    public partial class WorldGenerator
    {
        Material mPeintBlanc, mPeintRouge, mPeintJaune, mPeintVert, mTole, mVitreSombre;

        bool Reel => !Kenney.On && Res("M_peint_blanc") != null;

        void Peintures()
        {
            if (mPeintBlanc != null) return;
            Material P(string n, float m = 0f) { Material x = Photo(n, null, 0.28f, m); x.name = n; return x; }
            mPeintBlanc = P("M_peint_blanc"); mPeintRouge = P("M_peint_rouge"); mPeintJaune = P("M_peint_jaune"); mPeintVert = P("M_peint_vert");
            mTole = P("M_metal", 0.75f);
            mVitreSombre = Mats.Lit(new Color(0.03f, 0.04f, 0.045f), 0.93f);
            mVitreSombre.name = "Vitre sombre";
        }

        // --- briques de dessin, dépliage au mètre (un carreau tous les 2 m)
        static void Tube(MeshBuilder mb, int sub, Vector3 a, Vector3 b, float ra, float rb, int seg, float carreau = 2f, bool bouts = false)
        {
            Vector3 d = (b - a).normalized, u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(d, u);
            float l = (b - a).magnitude, tour = Mathf.PI * (ra + rb);
            float n = Mathf.Max(1f, Mathf.Round(tour / carreau));
            for (int i = 0; i < seg; i++)
            {
                float t0 = (float)i / seg, t1 = (float)(i + 1) / seg;
                Vector3 n0 = u * Mathf.Cos(t0 * 2f * Mathf.PI) + v * Mathf.Sin(t0 * 2f * Mathf.PI), n1 = u * Mathf.Cos(t1 * 2f * Mathf.PI) + v * Mathf.Sin(t1 * 2f * Mathf.PI);
                Lisse(mb, sub, a + n0 * ra, a + n1 * ra, b + n1 * rb, b + n0 * rb, n0, n1, n1, n0,
                    new Vector2(t0 * n, 0f), new Vector2(t1 * n, 0f), new Vector2(t1 * n, l / carreau), new Vector2(t0 * n, l / carreau));
                if (!bouts) continue;
                mb.Quad(sub, b, b + n0 * rb, b + (n0 + n1).normalized * rb, b + n1 * rb, d, Vector2.zero, new Vector2(rb, 0f) / carreau, new Vector2(rb, rb * 0.2f) / carreau, new Vector2(rb, rb * 0.4f) / carreau);
                mb.Quad(sub, a, a + n0 * ra, a + (n0 + n1).normalized * ra, a + n1 * ra, -d, Vector2.zero, new Vector2(ra, 0f) / carreau, new Vector2(ra, ra * 0.2f) / carreau, new Vector2(ra, ra * 0.4f) / carreau);
            }
        }

        static void Lisse(MeshBuilder mb, int sub, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 n0, Vector3 n1, Vector3 n2, Vector3 n3, Vector2 u0, Vector2 u1, Vector2 u2, Vector2 u3)
        {
            int k = mb.V.Count;
            mb.Quad(sub, p0, p1, p2, p3, (n0 + n1 + n2 + n3).normalized, u0, u1, u2, u3);
            mb.N[k] = n0; mb.N[k + 1] = n1; mb.N[k + 2] = n2; mb.N[k + 3] = n3;
        }

        static void Bloc(MeshBuilder mb, int sub, Vector3 c, Vector3 s, Quaternion r, float carreau = 2f)
        {
            Vector3 x = r * Vector3.right * s.x / 2f, y = r * Vector3.up * s.y / 2f, z = r * Vector3.forward * s.z / 2f;
            void F(Vector3 n, Vector3 a, Vector3 b)
            {
                float la = a.magnitude * 2f / carreau, lb = b.magnitude * 2f / carreau;
                mb.Quad(sub, c + n - a - b, c + n + a - b, c + n + a + b, c + n - a + b, n.normalized, Vector2.zero, new Vector2(la, 0f), new Vector2(la, lb), new Vector2(0f, lb));
            }
            F(z, x, y); F(-z, x, y); F(x, z, y); F(-x, z, y); F(y, x, z); F(-y, x, z);
        }

        static void Barre(MeshBuilder mb, int sub, Vector3 a, Vector3 b, float w) =>
            Bloc(mb, sub, (a + b) / 2f, new Vector3(w, w, (b - a).magnitude), Quaternion.LookRotation(b - a, Mathf.Abs((b - a).normalized.y) > 0.95f ? Vector3.right : Vector3.up));

        GameObject Forme(string nom, MeshBuilder mb, Transform g, Vector3 p, Quaternion r, Material[] m, bool collider = false)
        {
            var go = new GameObject(nom) { hideFlags = Hide };
            go.transform.SetParent(g, false);
            go.transform.SetPositionAndRotation(p, r);
            Mesh mesh = mb.Build(nom);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = m;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        static void Cacher(Transform g, params string[] noms)
        {
            foreach (string n in noms)
                foreach (Transform t in g)
                    if (t.name == n && t.TryGetComponent(out MeshRenderer r)) r.enabled = false;
        }

        // --- antenne satellite : paraboloïde à panneaux, nervures au dos, cornet au foyer
        Mesh Parabole()
        {
            const float R = 9f, F = 4.6f; const int Rayons = 48, Anneaux = 9;
            float Y(float r) => r * r / (4f * F);
            var mb = new MeshBuilder(2);
            for (int i = 0; i < Rayons; i++)
            {
                float a0 = i * 2f * Mathf.PI / Rayons, a1 = (i + 1) * 2f * Mathf.PI / Rayons;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                for (int k = 0; k < Anneaux; k++)
                {
                    float r0 = R * k / Anneaux, r1 = R * (k + 1) / Anneaux;
                    Vector3 N(Vector3 d, float r) => (Vector3.up - d * (r / (2f * F))).normalized;
                    // chaque panneau est un morceau de tôle différent : le raccord se lit, comme sur une vraie parabole
                    Vector2 o = new Vector2(Mathf.Repeat((i / 4) * 0.37f + (k / 3) * 0.61f, 1f), Mathf.Repeat((i / 4) * 0.73f + (k / 3) * 0.29f, 1f));
                    Vector2 q(Vector3 d, float r) => o + new Vector2(d.x, d.z) * r / 3f;
                    Vector3 p0 = d0 * r0 + Vector3.up * Y(r0), p1 = d1 * r0 + Vector3.up * Y(r0), p2 = d1 * r1 + Vector3.up * Y(r1), p3 = d0 * r1 + Vector3.up * Y(r1), dos = Vector3.down * 0.07f;
                    Lisse(mb, 0, p0, p1, p2, p3, N(d0, r0), N(d1, r0), N(d1, r1), N(d0, r1), q(d0, r0), q(d1, r0), q(d1, r1), q(d0, r1));
                    Lisse(mb, 0, p0 + dos, p1 + dos, p2 + dos, p3 + dos, -N(d0, r0), -N(d1, r0), -N(d1, r1), -N(d0, r1), q(d0, r0), q(d1, r0), q(d1, r1), q(d0, r1));
                }
                Vector3 b0 = d0 * R + Vector3.up * Y(R), b1 = d1 * R + Vector3.up * Y(R);
                Barre(mb, 1, b0, b1, 0.16f);
                Vector3 m0 = d0 * 5.2f, m1 = d1 * 5.2f;
                Barre(mb, 1, m0 + Vector3.up * (Y(5.2f) - 0.5f), m1 + Vector3.up * (Y(5.2f) - 0.5f), 0.1f);
                if (i % 3 != 0) continue;
                // nervure : membrure basse droite, montants vers la coque
                Vector3 pied = d0 * 1.2f + Vector3.down * 1.1f;
                Barre(mb, 1, pied, d0 * 5.2f + Vector3.up * (Y(5.2f) - 0.5f), 0.12f);
                Barre(mb, 1, d0 * 5.2f + Vector3.up * (Y(5.2f) - 0.5f), b0, 0.12f);
                for (float r = 2.2f; r < 5.4f; r += 1.5f) Barre(mb, 1, d0 * r + Vector3.up * (Y(r) - 0.05f), Vector3.Lerp(pied, d0 * 5.2f + Vector3.up * (Y(5.2f) - 0.5f), (r - 1.2f) / 4f), 0.07f);
            }
            Tube(mb, 1, Vector3.down * 1.5f, Vector3.up * 0.05f, 1.35f, 1.35f, 20, 2f, true);
            // cornet et ses quatre bras
            Vector3 foyer = Vector3.up * F;
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Barre(mb, 1, d * 6.6f + Vector3.up * Y(6.6f), foyer + d * 0.45f, 0.13f);
            }
            Tube(mb, 0, foyer - Vector3.up * 0.55f, foyer + Vector3.up * 0.5f, 0.3f, 0.55f, 16, 2f, true);
            return mb.Build("Parabole");
        }

        void PiedParabole(Vector3 sol, Quaternion oriente, Transform g)
        {
            var mb = new MeshBuilder(2);
            Tube(mb, 0, Vector3.up * 4f, Vector3.up * 6.4f, 1.9f, 1.35f, 24);
            Tube(mb, 1, Vector3.up * 6.4f, Vector3.up * 6.75f, 1.6f, 1.6f, 24, 2f, true);
            Quaternion cap = Quaternion.Euler(0f, oriente.eulerAngles.y, 0f);
            Vector3 hub = Vector3.up * 9f + oriente * Vector3.down * 1f;
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 lat = cap * Vector3.right * s * 1.45f;
                Barre(mb, 0, Vector3.up * 6.6f + lat * 0.8f, hub + lat, 0.55f);
                Tube(mb, 1, hub + lat * 0.7f, hub + lat * 1.25f, 0.38f, 0.38f, 14, 2f, true);
            }
            Vector3 arr = cap * Vector3.forward;
            Barre(mb, 1, Vector3.up * 6.9f + arr * 1.1f, hub + arr * 0.9f, 0.22f);     // vérin d'élévation
            for (int k = 0; k < 13; k++)                                                    // échelle du socle
                Barre(mb, 1, cap * new Vector3(-0.25f, 0.35f + k * 0.3f, -2.62f), cap * new Vector3(0.25f, 0.35f + k * 0.3f, -2.62f), 0.035f);
            foreach (float s in new[] { -0.25f, 0.25f }) Barre(mb, 1, cap * new Vector3(s, 0f, -2.62f), cap * new Vector3(s, 5f, -2.62f), 0.05f);
            Forme("Pied de la parabole", mb, g, sol, Quaternion.identity, new[] { mPeintBlanc, mTole }, true);
        }

        // --- phare : fût conique à bandes, galerie à garde-corps, lanterne vitrée, coupole
        void Phare(Vector3 sol, Transform g)
        {
            Cacher(g, "Phare", "Bande rouge", "Lanterne", "Toit de la lanterne");
            var mb = new MeshBuilder(4);
            float Ray(float y) => Mathf.Lerp(2.95f, 2.15f, y / 24f);
            Tube(mb, 2, Vector3.down * 1.5f, Vector3.up * 0.9f, 3.05f, 2.98f, 32);
            for (int k = 0; k < 5; k++)
            {
                float y0 = k == 0 ? 0.9f : k * 4.8f, y1 = (k + 1) * 4.8f;
                Tube(mb, k % 2, Vector3.up * y0, Vector3.up * y1, Ray(y0), Ray(y1), 32, 2.66f);
            }
            for (int k = 0; k < 4; k++)     // fenestrons
            {
                float y = 5f + k * 5f; Quaternion r = Quaternion.Euler(0f, 200f + k * 95f, 0f);
                Bloc(mb, 2, Vector3.up * y + r * Vector3.forward * (Ray(y) - 0.02f), new Vector3(0.75f, 1.15f, 0.2f), r);
                Bloc(mb, 3, Vector3.up * y + r * Vector3.forward * (Ray(y) + 0.06f), new Vector3(0.5f, 0.9f, 0.08f), r);
            }
            Tube(mb, 2, Vector3.up * 23.3f, Vector3.up * 23.95f, 2.2f, 3f, 32);
            // lanterne : soubassement, montants, vitrage, coupole, paratonnerre
            Tube(mb, 0, Vector3.up * 24.2f, Vector3.up * 25f, 1.65f, 1.65f, 16);
            Tube(mb, 3, Vector3.up * 26.75f, Vector3.up * 26.8f, 1.6f, 1.6f, 16, 2f, true);
            for (int i = 0; i < 16; i++)
            {
                Vector3 d = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward, e = Quaternion.Euler(0f, (i + 1) * 22.5f, 0f) * Vector3.forward;
                Barre(mb, 2, d * 1.62f + Vector3.up * 25f, d * 1.62f + Vector3.up * 26.85f, 0.07f);
                Barre(mb, 2, d * 1.62f + Vector3.up * 25.9f, e * 1.62f + Vector3.up * 25.9f, 0.05f);
            }
            for (int k = 0; k < 5; k++)     // coupole en anneaux
            {
                float a = k * 0.29f, b = (k + 1) * 0.29f;
                Tube(mb, 1, Vector3.up * (26.8f + Mathf.Sin(a) * 1.15f), Vector3.up * (26.8f + Mathf.Sin(b) * 1.15f), Mathf.Cos(a) * 1.95f, Mathf.Cos(b) * 1.95f, 24);
            }
            Tube(mb, 2, Vector3.up * 27.85f, Vector3.up * 28.2f, 0.3f, 0.2f, 12);
            Tube(mb, 2, Vector3.up * 28.2f, Vector3.up * 30f, 0.03f, 0.02f, 6);
            Tube(mb, 2, Vector3.up * 25f, Vector3.up * 26.3f, 0.42f, 0.42f, 14, 2f, true);
            // garde-corps du balcon carré
            for (int c = 0; c < 4; c++)
            {
                Quaternion r = Quaternion.Euler(0f, c * 90f, 0f);
                for (int i = 0; i < 7; i++)
                {
                    Vector3 p = r * new Vector3(-3.15f + i * 1.05f, 24.25f, 3.15f);
                    Barre(mb, 2, p, p + Vector3.up * 1.05f, 0.05f);
                }
                foreach (float h in new[] { 24.7f, 25.3f }) Barre(mb, 2, r * new Vector3(-3.15f, h, 3.15f), r * new Vector3(3.15f, h, 3.15f), 0.045f);
            }
            Forme("Fût du phare", mb, g, sol, Quaternion.identity, new[] { mPeintBlanc, mPeintRouge, mTole, mVitreSombre });
        }

        // --- station-service : bandeau peint, deux pompes à deux pistolets
        void PompesReelles(Vector3 c, Quaternion r, Transform g)
        {
            Cacher(g, "Pompe", "Bandeau");
            var mb = new MeshBuilder(4);
            foreach (float s in new[] { -1f, 1f })
            {
                Bloc(mb, 1, new Vector3(0f, 5f, s * 4.56f), new Vector3(13.24f, 0.74f, 0.12f), Quaternion.identity);
                Bloc(mb, 0, new Vector3(0f, 5.05f, s * 4.6f), new Vector3(13.28f, 0.18f, 0.12f), Quaternion.identity);
                Bloc(mb, 1, new Vector3(s * 6.56f, 5f, 0f), new Vector3(0.12f, 0.74f, 9f), Quaternion.identity);
                Bloc(mb, 0, new Vector3(s * 6.6f, 5.05f, 0f), new Vector3(0.12f, 0.18f, 9.04f), Quaternion.identity);
            }
            foreach (float x in new[] { -2.5f, 2.5f })
            {
                Vector3 b = new Vector3(x, 0.22f, 0f);
                Bloc(mb, 2, b + Vector3.up * 0.06f, new Vector3(0.86f, 0.12f, 0.56f), Quaternion.identity);
                Bloc(mb, 0, b + Vector3.up * 0.62f, new Vector3(0.74f, 1f, 0.44f), Quaternion.identity);
                Bloc(mb, 1, b + Vector3.up * 1.36f, new Vector3(0.8f, 0.5f, 0.48f), Quaternion.identity);
                Bloc(mb, 2, b + Vector3.up * 1.64f, new Vector3(0.84f, 0.07f, 0.52f), Quaternion.identity);
                foreach (float s in new[] { -1f, 1f })
                {
                    Bloc(mb, 3, b + new Vector3(0f, 1.4f, s * 0.245f), new Vector3(0.52f, 0.3f, 0.02f), Quaternion.identity);
                    Bloc(mb, 2, b + new Vector3(0f, 0.55f, s * 0.225f), new Vector3(0.6f, 0.02f, 0.012f), Quaternion.identity);
                    // pistolet dans son logement et tuyau qui pend
                    Vector3 h = b + new Vector3(s * 0.43f, 0.98f, 0.02f);
                    Bloc(mb, 3, h, new Vector3(0.07f, 0.24f, 0.13f), Quaternion.identity);
                    Barre(mb, 2, h + new Vector3(s * 0.05f, 0.09f, -0.05f), h + new Vector3(s * 0.07f, -0.09f, 0.1f), 0.035f);
                    Vector3 q = h + new Vector3(s * 0.05f, 0.1f, -0.05f);
                    for (int i = 1; i <= 10; i++)
                    {
                        float t = i / 10f;
                        Vector3 n = h + new Vector3(s * (0.05f + 0.16f * Mathf.Sin(t * Mathf.PI)), 0.1f + t * 0.42f - Mathf.Sin(t * Mathf.PI) * 0.95f, -0.05f - t * 0.08f);
                        Tube(mb, 3, q, n, 0.017f, 0.017f, 7); q = n;
                    }
                }
            }
            Forme("Pompes à essence", mb, g, c, r, new[] { mPeintBlanc, mPeintRouge, mTole, mVitreSombre });
        }

        // --- entrée souterraine : dalle, bandeau métallique, cadre de porte, panneau
        void Edicule(Vector3 c, float yaw, Transform g)
        {
            var mb = new MeshBuilder(2);
            foreach (float a in new[] { 0f, 90f, 180f, 270f })
            {
                Quaternion q = Quaternion.Euler(0f, a, 0f);
                Bloc(mb, 0, q * new Vector3(0f, 0f, 4.8f), new Vector3(9.72f, 0.5f, 0.12f), q);
                Bloc(mb, 1, q * new Vector3(0f, -0.3f, 4.62f), new Vector3(9.3f, 0.06f, 0.3f), q);
            }
            for (int i = 0; i < 3; i++) Tube(mb, 1, new Vector3(-2.4f + i * 2.4f, 0.1f, 1.4f), new Vector3(-2.4f + i * 2.4f, 0.85f, 1.4f), 0.22f, 0.22f, 12, 2f, true);
            Forme("Bandeau de l'édicule", mb, g, c, Quaternion.Euler(0f, yaw, 0f), new[] { mPeintVert, mTole });
        }

        // --- roue-pelle : jante double, rayons, dix-huit godets à dents (axe vertical local, comme l'ancien cylindre)
        Mesh RouePelle()
        {
            var mb = new MeshBuilder(2);
            Tube(mb, 1, Vector3.zero, Vector3.up * 2.5f, 1.2f, 1.2f, 20, 2f, true);
            foreach (float y in new[] { 0.3f, 2.2f })
                for (int i = 0; i < 36; i++)
                {
                    Vector3 a = Quaternion.Euler(0f, i * 10f, 0f) * Vector3.forward, b = Quaternion.Euler(0f, (i + 1) * 10f, 0f) * Vector3.forward;
                    Barre(mb, 0, a * 7.6f + Vector3.up * y, b * 7.6f + Vector3.up * y, 0.42f);
                    if (i % 3 == 0) Barre(mb, 0, a * 1.1f + Vector3.up * (y * 0.6f + 0.5f), a * 7.5f + Vector3.up * y, 0.3f);
                }
            for (int i = 0; i < 18; i++)
            {
                Quaternion q = Quaternion.Euler(0f, i * 20f, 0f);
                Bloc(mb, 1, q * new Vector3(0f, 1.25f, 8.3f), new Vector3(0.12f, 2.3f, 1.5f), q);
                Bloc(mb, 1, q * new Vector3(0.75f, 1.25f, 8.15f), new Vector3(1.5f, 2.3f, 0.12f), q * Quaternion.Euler(0f, -20f, 0f));
                foreach (float y in new[] { 0.12f, 2.38f }) Bloc(mb, 1, q * new Vector3(0.6f, y, 8.5f), new Vector3(1.2f, 0.1f, 1.1f), q);
                for (int k = 0; k < 5; k++) Bloc(mb, 1, q * new Vector3(0f, 0.3f + k * 0.48f, 9.2f), new Vector3(0.14f, 0.14f, 0.42f), q);
            }
            return mb.Build("Roue-pelle");
        }

        void MachineExcavatrice(Vector3 c, Quaternion r, Transform g)
        {
            Cacher(g, "Chenille", "Corps", "Flèche", "Cabine");
            var mb = new MeshBuilder(4);
            foreach (float s in new[] { -1f, 1f })
            {
                // chenilles : patins un à un autour d'un ovale, galets au milieu
                for (int i = 0; i < 60; i++)
                {
                    float t = i / 60f * 34.5f; Vector3 p; float a;
                    if (t < 13f) { p = new Vector3(0f, 2.75f, -6.5f + t); a = 0f; }
                    else if (t < 17.25f) { a = (t - 13f) / 4.25f * 180f; p = new Vector3(0f, 1.4f + Mathf.Cos(a * Mathf.Deg2Rad) * 1.35f, 6.5f + Mathf.Sin(a * Mathf.Deg2Rad) * 1.35f); }
                    else if (t < 30.25f) { p = new Vector3(0f, 0.05f, 6.5f - (t - 17.25f)); a = 180f; }
                    else { a = 180f + (t - 30.25f) / 4.25f * 180f; p = new Vector3(0f, 1.4f + Mathf.Cos(a * Mathf.Deg2Rad) * 1.35f, -6.5f + Mathf.Sin(a * Mathf.Deg2Rad) * 1.35f); }
                    Bloc(mb, 1, p + Vector3.right * s * 6f, new Vector3(4f, 0.16f, 0.5f), Quaternion.Euler(a, 0f, 0f));
                }
                for (int i = 0; i < 6; i++) Tube(mb, 1, new Vector3(s * 6f - 1.7f, 1.25f, -5.6f + i * 2.24f), new Vector3(s * 6f + 1.7f, 1.25f, -5.6f + i * 2.24f), 0.95f, 0.95f, 14, 2f, true);
                Bloc(mb, 0, new Vector3(s * 6f, 1.5f, 0f), new Vector3(2.4f, 1.1f, 13f), Quaternion.identity);
                Bloc(mb, 0, new Vector3(s * 4f, 3f, 0f), new Vector3(3f, 0.8f, 3f), Quaternion.identity);
            }
            Tube(mb, 1, Vector3.up * 2.9f, Vector3.up * 3.9f, 4.2f, 4.2f, 28, 2f, true);
            // corps : châssis en treillis, salle des machines bardée, passerelles
            Bloc(mb, 0, new Vector3(0f, 4.3f, 0f), new Vector3(16f, 0.8f, 14f), Quaternion.identity);
            Bloc(mb, 0, new Vector3(-1f, 7.4f, -1.5f), new Vector3(10f, 5.4f, 9f), Quaternion.identity, 3f);
            Bloc(mb, 1, new Vector3(-1f, 10.25f, -1.5f), new Vector3(10.6f, 0.3f, 9.6f), Quaternion.identity);
            for (int i = 0; i < 6; i++) Bloc(mb, 3, new Vector3(-5f + i * 1.6f, 8.6f, 3.02f), new Vector3(0.9f, 0.9f, 0.06f), Quaternion.identity);
            Bloc(mb, 1, new Vector3(-1f, 12.6f, 0f), new Vector3(16f, 0.5f, 14f), Quaternion.identity);
            foreach (float x in new[] { -7.6f, 7.6f })
                for (int i = 0; i < 4; i++)
                {
                    float z = -6.6f + i * 4.4f;
                    Barre(mb, 0, new Vector3(x, 4.6f, z), new Vector3(x, 12.6f, z), 0.45f);
                    if (i < 3) { Barre(mb, 0, new Vector3(x, 4.8f, z), new Vector3(x, 12.4f, z + 4.4f), 0.28f); }
                }
            foreach (float z in new[] { -6.9f, 6.9f }) foreach (float h in new[] { 5.2f, 5.75f }) Barre(mb, 2, new Vector3(-8f, h, z), new Vector3(8f, h, z), 0.07f);
            // cabine vitrée
            Bloc(mb, 0, new Vector3(4f, 13.6f, -5f), new Vector3(5f, 1.4f, 4f), Quaternion.identity);
            Bloc(mb, 3, new Vector3(4f, 14.95f, -5f), new Vector3(4.86f, 1.3f, 3.86f), Quaternion.identity);
            Bloc(mb, 0, new Vector3(4f, 15.75f, -5f), new Vector3(5.3f, 0.3f, 4.3f), Quaternion.identity);
            for (int i = 0; i < 6; i++) foreach (float z in new[] { -6.98f, -3.02f }) Barre(mb, 0, new Vector3(1.55f + i * 0.98f, 14.3f, z), new Vector3(1.55f + i * 0.98f, 15.6f, z), 0.09f);
            // flèche en treillis, mât et haubans
            Vector3 A = new Vector3(0f, 8.8f, 6.6f), B = new Vector3(0f, 24f, 38f), h1 = Vector3.up * 1.5f, l1 = Vector3.right * 1.5f;
            foreach (Vector3 o in new[] { h1 + l1, h1 - l1, -h1 + l1, -h1 - l1 }) Barre(mb, 0, A + o, B + o * 0.7f, 0.38f);
            for (int i = 0; i < 12; i++)
            {
                Vector3 p = Vector3.Lerp(A, B, i / 12f), q = Vector3.Lerp(A, B, (i + 1) / 12f); float e = i % 2 == 0 ? 1f : -1f, k0 = Mathf.Lerp(1f, 0.7f, i / 12f), k1 = Mathf.Lerp(1f, 0.7f, (i + 1) / 12f);
                foreach (float s in new[] { -1f, 1f }) Barre(mb, 0, p + (l1 * s + h1 * e) * k0, q + (l1 * s - h1 * e) * k1, 0.2f);
                Barre(mb, 0, p + (h1 + l1 * e) * k0, q + (h1 - l1 * e) * k1, 0.2f);
                Barre(mb, 0, p + (-h1 + l1) * k0, p + (-h1 - l1) * k0, 0.2f);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 pied = new Vector3(s * 3f, 12.8f, -2f), tete = new Vector3(s * 1.2f, 30f, -4f);
                Barre(mb, 0, pied, tete, 0.6f);
                Barre(mb, 2, tete, Vector3.Lerp(A, B, 0.95f) + Vector3.right * s, 0.12f);
                Barre(mb, 2, tete, Vector3.Lerp(A, B, 0.55f) + Vector3.right * s, 0.12f);
                Barre(mb, 2, tete, new Vector3(s * 5f, 12.8f, -7f), 0.14f);
            }
            Barre(mb, 0, new Vector3(-1.2f, 30f, -4f), new Vector3(1.2f, 30f, -4f), 0.5f);
            Forme("Excavatrice", mb, g, c, r, new[] { mPeintJaune, mTole, mTole, mVitreSombre });
        }

        // --- clocher : tour carrée en pierre, abat-sons, cadran arrêté, flèche d'ardoise
        void Clocher(Vector3 sol, float h, Transform g)
        {
            const float C = 1.7f;
            var mb = new MeshBuilder(4);
            void Face(int sub, float y0, float y1, float c, float carreau) => Bloc(mb, sub, Vector3.up * (y0 + y1) / 2f, new Vector3(c * 2f, y1 - y0, c * 2f), Quaternion.identity, carreau);
            Face(1, -1f, 0.7f, C + 0.14f, 4f);
            Face(0, 0.7f, h - 4.2f, C, 4f);
            Face(1, h - 4.3f, h - 4f, C + 0.16f, 4f);
            Face(0, h - 4f, h - 0.4f, C - 0.05f, 4f);
            Face(1, h - 0.4f, h, C + 0.22f, 4f);
            for (int i = 0; i < 4; i++)
            {
                Quaternion q = Quaternion.Euler(0f, i * 90f, 0f);
                // baie du beffroi avec ses lames inclinées
                Bloc(mb, 3, q * new Vector3(0f, h - 2.1f, C - 0.04f), new Vector3(1.3f, 2.5f, 0.06f), q);
                for (int k = 0; k < 9; k++) Bloc(mb, 2, q * new Vector3(0f, h - 3.2f + k * 0.27f, C + 0.02f), new Vector3(1.28f, 0.03f, 0.24f), q * Quaternion.Euler(38f, 0f, 0f));
                foreach (float x in new[] { -0.75f, 0.75f }) Bloc(mb, 1, q * new Vector3(x, h - 2.1f, C + 0.02f), new Vector3(0.22f, 2.7f, 0.16f), q, 4f);
                Bloc(mb, 1, q * new Vector3(0f, h - 0.78f, C + 0.02f), new Vector3(1.75f, 0.24f, 0.18f), q, 4f);
                foreach (float x in new[] { -C, C })
                    for (int k = 0; k < 11; k++)    // chaînage d'angle, une pierre longue sur deux
                        Bloc(mb, 1, q * new Vector3(x - Mathf.Sign(x) * (k % 2 == 0 ? 0.22f : 0.13f), 1f + k * (h - 5.6f) / 11f, C + 0.005f), new Vector3(k % 2 == 0 ? 0.5f : 0.32f, 0.42f, 0.05f), q, 4f);
                // flèche
                Vector3 a = q * new Vector3(-C - 0.3f, h, C + 0.3f), b = q * new Vector3(C + 0.3f, h, C + 0.3f), t = Vector3.up * (h + 6.2f);
                Vector3 n = Vector3.Cross(b - a, t - a).normalized; if (Vector3.Dot(n, q * Vector3.forward) < 0f) n = -n;
                mb.Quad(2, a, b, t, t, n, Vector2.zero, new Vector2(1.6f, 0f), new Vector2(0.8f, 2.6f), new Vector2(0.8f, 2.6f));
            }
            for (int i = 0; i < 24; i++)
            {
                float a0 = i * 15f * Mathf.Deg2Rad, a1 = (i + 1) * 15f * Mathf.Deg2Rad;
                Vector3 c = new Vector3(0f, h - 5.6f, -C - 0.06f);
                mb.Quad(1, c, c + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * 0.75f, c + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * 0.75f, c, Vector3.back);
                Bloc(mb, 3, c + new Vector3(Mathf.Cos(a0) * 0.75f, Mathf.Sin(a0) * 0.75f, 0f), new Vector3(0.05f, 0.21f, 0.07f), Quaternion.Euler(0f, 0f, i * 15f));
            }
            Vector3 m = new Vector3(0f, h - 5.6f, -C - 0.08f);
            Barre(mb, 3, m, m + new Vector3(0.24f, 0.28f, 0f), 0.05f); Barre(mb, 3, m, m + new Vector3(-0.1f, 0.6f, 0f), 0.035f);
            Barre(mb, 3, Vector3.up * (h + 6f), Vector3.up * (h + 7.6f), 0.07f);
            Barre(mb, 3, new Vector3(-0.4f, h + 7.1f, 0f), new Vector3(0.4f, h + 7.1f, 0f), 0.07f);
            Bloc(mb, 2, new Vector3(0f, 1.3f, -C - 0.02f), new Vector3(1.1f, 2.4f, 0.06f), Quaternion.identity);
            Forme("Clocher en pierre", mb, g, sol, Quaternion.identity, new[] { mEnduitUse != null ? mEnduitUse : mPlaster, mConcrete, mArdoise != null ? mArdoise : mRoof, mVitreSombre }, true);
        }

        // --- cheminée industrielle : fût conique, cerclages, bandes rouges et blanches au sommet, échelle à crinoline
        void CheminUsine(Vector3 sol, float r, float h, Transform g)
        {
            var mb = new MeshBuilder(4);
            float Ray(float y) => Mathf.Lerp(r * 1.18f, r * 0.78f, y / h);
            Tube(mb, 0, Vector3.down, Vector3.up * h * 0.72f, Ray(0f), Ray(h * 0.72f), 28, 4f);
            for (int k = 0; k < 5; k++) Tube(mb, 1 + k % 2, Vector3.up * h * (0.72f + k * 0.056f), Vector3.up * h * (0.72f + (k + 1) * 0.056f), Ray(h * (0.72f + k * 0.056f)), Ray(h * (0.72f + (k + 1) * 0.056f)), 28, 2f);
            Tube(mb, 3, Vector3.up * h, Vector3.up * (h + 0.25f), Ray(h) + 0.08f, Ray(h) + 0.08f, 28);
            Tube(mb, 3, Vector3.up * (h - 1.5f), Vector3.up * (h + 0.25f), Ray(h) - 0.12f, Ray(h) - 0.12f, 28);
            for (float y = 4f; y < h; y += 4f) Tube(mb, 3, Vector3.up * y, Vector3.up * (y + 0.12f), Ray(y) + 0.03f, Ray(y) + 0.03f, 28);
            for (float y = 0.4f; y < h - 0.3f; y += 0.33f)
            {
                float d = -Ray(y) - 0.16f;
                Barre(mb, 3, new Vector3(-0.22f, y, d), new Vector3(0.22f, y, d), 0.03f);
            }
            foreach (float x in new[] { -0.22f, 0.22f }) Barre(mb, 3, new Vector3(x, 0f, -Ray(0f) - 0.16f), new Vector3(x, h, -Ray(h) - 0.16f), 0.05f);
            Forme("Cheminée industrielle", mb, g, sol, Quaternion.identity, new[] { mBunker, mPeintRouge, mPeintBlanc, mTole });
        }
    }
}
