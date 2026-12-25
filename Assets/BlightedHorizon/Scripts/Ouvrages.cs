using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Ouvrages des lieux refaits : hangars voûtés, tours de contrôle, murs d'enceinte, pontons, bateaux, avions, citernes…
    /// Tout est dessiné au mètre, sans aucun tirage du générateur principal.
    /// </summary>
    public partial class WorldGenerator
    {
        // palette commune des ouvrages : un seul numéro par matière dans tous les dessins
        const int BE = 0, TO = 1, AC = 2, BO = 3, BL = 4, RO = 5, JA = 6, VE = 7, VI = 8, RI = 9, BI = 10, BA = 11, NO = 12, TL = 13, PL = 14, SA = 15, PA = 16, TE = 17, TG = 18, TV = 19, AS = 20, NB = 21;
        Material[] palette;
        Material mEnseignes, mEnseigneMetro, mVerre;

        void Palette_()
        {
            if (palette != null && palette[0] != null) return;
            Peintures();
            Material P(string n, float s, float m = 0f) { Material x = Photo(n, null, s, m); x.name = n; return x; }
            var toile = Mats.Lit(new Color(0.36f, 0.33f, 0.25f), 0.08f); toile.name = "Toile"; Mats.DoubleSided(toile);
            var noir = Mats.Lit(new Color(0.035f, 0.034f, 0.033f), 0.2f); noir.name = "Caoutchouc";
            palette = new[] { mBunker, mMetal, mTole, mPlanks, mPeintBlanc, mPeintRouge, mPeintJaune, mPeintVert, mVitreSombre, P("M_rouille", 0.15f, 0.2f),
                mBitume, mBardeaux != null ? mBardeaux : mRoof, noir, toile, mEnduitUse != null ? mEnduitUse : mPlaster, P("T_sand", 0.06f), P("M_paille", 0.05f), P("T_mud", 0.1f), mToleGrise != null ? mToleGrise : mMetal, mToleVerte != null ? mToleVerte : mMetal, P("T_asphalt", 0.1f) };
            mEnseignes = P("M_enseignes", 0.22f); mEnseigneMetro = P("M_enseigne_metro", 0.3f);
            mVerre = Mats.Lit(new Color(0.42f, 0.5f, 0.47f), 0.9f); mVerre.name = "Verre sale"; Mats.DoubleSided(mVerre);
        }

        static MeshBuilder Dessin() => new MeshBuilder(NB);

        /// Termine un dessin : seules les matières réellement utilisées sont gardées.
        GameObject Fin(string nom, MeshBuilder mb, Transform g, Vector3 p, Quaternion r, bool solide = true)
        {
            var m = new List<Material>();
            for (int i = 0, k = 0; k < NB; k++)
            {
                if (mb.Sub[i].Count == 0) { mb.Sub.RemoveAt(i); continue; }
                m.Add(palette[k]); i++;
            }
            return m.Count == 0 ? null : Forme(nom, mb, g, p, r, m.ToArray(), solide);
        }

        static void B(MeshBuilder mb, int sub, float x, float y, float z, float l, float h, float p, float carreau = 2f) =>
            Bloc(mb, sub, new Vector3(x, y, z), new Vector3(l, h, p), Quaternion.identity, carreau);

        // cordage ou fil : deux rubans croisés, bien plus léger qu'une barre
        static void Fil(MeshBuilder mb, int sub, Vector3 a, Vector3 b, float w)
        {
            Vector3 d = (b - a).normalized, u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized * w / 2f, v = Vector3.Cross(d, u);
            foreach (Vector3 e in new[] { u, v })
            {
                Vector3 n = Vector3.Cross(d, e).normalized;
                mb.Quad(sub, a - e, a + e, b + e, b - e, n);
                mb.Quad(sub, a - e, a + e, b + e, b - e, -n);
            }
        }

        // câble qui pend entre deux points
        static void Cable(MeshBuilder mb, int sub, Vector3 a, Vector3 b, float fleche, float w, int n = 8)
        {
            Vector3 q = a;
            for (int i = 1; i <= n; i++)
            {
                float t = (float)i / n; Vector3 p = Vector3.Lerp(a, b, t) + Vector3.down * fleche * 4f * t * (1f - t);
                Fil(mb, sub, q, p, w); q = p;
            }
        }

        // corps lissé : suite de sections elliptiques (centre, demi-largeur, demi-hauteur)
        static void Corps(MeshBuilder mb, int sub, (Vector3 c, float rx, float ry)[] s, int seg, float carreau = 2f)
        {
            Vector3 Pt(int i, int k, float gonfle = 0f) { float a = (k % seg) * 2f * Mathf.PI / seg; return s[i].c + new Vector3(Mathf.Cos(a) * (s[i].rx + gonfle), Mathf.Sin(a) * (s[i].ry + gonfle), 0f); }
            Vector3 No(int i, int k)
            {
                Vector3 t = Pt(Mathf.Min(i + 1, s.Length - 1), k) - Pt(Mathf.Max(i - 1, 0), k), w = Pt(i, k + 1, 0.01f) - Pt(i, k + seg - 1, 0.01f);
                Vector3 n = Vector3.Cross(w, t).normalized; float a = (k % seg) * 2f * Mathf.PI / seg;
                return Vector3.Dot(n, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f)) < 0f ? -n : n;
            }
            float z = 0f;
            for (int i = 0; i + 1 < s.Length; i++)
            {
                float dz = (s[i + 1].c - s[i].c).magnitude;
                for (int k = 0; k < seg; k++)
                {
                    float u0 = k * 0.5f, u1 = (k + 1) * 0.5f;
                    Lisse(mb, sub, Pt(i, k), Pt(i, k + 1), Pt(i + 1, k + 1), Pt(i + 1, k), No(i, k), No(i, k + 1), No(i + 1, k + 1), No(i + 1, k),
                        new Vector2(u0, z) / carreau, new Vector2(u1, z) / carreau, new Vector2(u1, z + dz) / carreau, new Vector2(u0, z + dz) / carreau);
                }
                z += dz;
            }
        }

        static readonly int[] segments = { 0x77, 0x24, 0x5D, 0x6D, 0x2E, 0x6B, 0x7B, 0x25, 0x7F, 0x6F };
        // chiffre au pochoir, face vers -z
        static void Chiffre(MeshBuilder mb, int sub, int n, Vector3 c, float h, Quaternion r)
        {
            float w = h * 0.5f, e = h * 0.14f; int s = segments[n % 10];
            void S(int bit, float x, float y, float l, float t) { if ((s >> bit & 1) != 0) Bloc(mb, sub, c + r * new Vector3(x, y, 0f), new Vector3(l, t, 0.02f), r); }
            S(0, 0f, h / 2f, w, e); S(1, -w / 2f, h / 4f, e, h / 2f); S(2, w / 2f, h / 4f, e, h / 2f); S(3, 0f, 0f, w, e);
            S(4, -w / 2f, -h / 4f, e, h / 2f); S(5, w / 2f, -h / 4f, e, h / 2f); S(6, 0f, -h / 2f, w, e);
        }

        // ------------------------------------------------------------ enseignes
        static readonly string[] nomsEnseignes = { "mairie", "cafe", "banque", "boulangerie", "cinema", "pharmacie", "hotel", "epicerie", "garage", "poste", "pompiers", "gendarmerie",
            "ecole", "harlow", "criee", "pecherie", "garde", "zone", "aerodrome", "ranch", "ferme", "morvan", "capitainerie", "triage" };

        /// Panneau peint, lisible depuis le côté « regard » (lacet vers lequel la face est tournée). Hauteur = largeur / 6.
        void Enseigne(string cle, Vector3 p, float regard, float l, Transform g, bool poteaux = false)
        {
            int i = System.Array.IndexOf(nomsEnseignes, cle);
            bool metro = cle == "metro"; if (metro) i = 0;
            if (i < 0 || Res("M_enseignes") == null) return;
            float h = l / 6f, u0 = (i % 2) * 0.5f + 0.001f, u1 = (i % 2 + 1) * 0.5f - 0.001f, v1 = 1f - (i / 2) * 170f / 2048f - 0.0008f, v0 = 1f - (i / 2 + 1) * 170f / 2048f + 0.0008f;
            if (metro) { u0 = 0f; u1 = 1f; v0 = 0f; v1 = 1f; }
            var mb = new MeshBuilder(1);
            Vector3 a = new Vector3(l / 2f, -h / 2f, 0.045f), b = new Vector3(-l / 2f, -h / 2f, 0.045f), c = new Vector3(-l / 2f, h / 2f, 0.045f), d = new Vector3(l / 2f, h / 2f, 0.045f);
            mb.Quad(0, a, b, c, d, Vector3.forward, new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1));
            Forme("Enseigne", mb, g, p, Quaternion.Euler(0f, regard, 0f), new[] { metro ? mEnseigneMetro : mEnseignes });
            var dos = Dessin();
            B(dos, AC, 0f, 0f, 0f, l + 0.06f, h + 0.06f, 0.08f);
            if (poteaux)
                foreach (float s in new[] { -0.42f, 0.42f }) { float bas = p.y - HeightAt(p.x, p.z) + 0.5f; Tube(dos, AC, new Vector3(l * s, -bas, -0.08f), new Vector3(l * s, h / 2f, -0.08f), 0.05f, 0.05f, 8); }
            Fin("Support d'enseigne", dos, g, p, Quaternion.Euler(0f, regard, 0f));
        }

        // ------------------------------------------------------------ hangar voûté
        /// Porte vers -z (local). L = largeur, P = profondeur, H = hauteur au faîte.
        void Hangar(Vector3 sol, float lacet, float L, float P, float H, float ouvert, int numero, Transform g, int couleur = VE, int tole = TG)
        {
            var mb = Dessin();
            const int N = 24; const float ep = 0.14f;
            Vector2 Pr(int i, float e)
            {
                // pied droit sur le premier dixième, puis voûte en anse de panier
                float t = (float)i / N * Mathf.PI, x = -Mathf.Cos(t), y = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t)), 0.72f);
                return new Vector2(x * (L / 2f - e), y * (H - e));
            }
            Vector3 Nr(int i) { Vector2 d = Pr(Mathf.Min(i + 1, N), 0f) - Pr(Mathf.Max(i - 1, 0), 0f); return new Vector3(-d.y, d.x, 0f).normalized; }
            float z0 = -P / 2f, z1 = P / 2f, s = 0f;
            for (int i = 0; i < N; i++)
            {
                Vector2 a = Pr(i, 0f), b = Pr(i + 1, 0f), ai = Pr(i, ep), bi = Pr(i + 1, ep); float ds = (b - a).magnitude; Vector3 na = Nr(i), nb = Nr(i + 1);
                Vector3 V(Vector2 q, float z) => new Vector3(q.x, q.y, z);
                Lisse(mb, tole, V(a, z0), V(b, z0), V(b, z1), V(a, z1), na, nb, nb, na, new Vector2(z0, s) / 2f, new Vector2(z0, s + ds) / 2f, new Vector2(z1, s + ds) / 2f, new Vector2(z1, s) / 2f);
                Lisse(mb, tole, V(ai, z0), V(bi, z0), V(bi, z1), V(ai, z1), -na, -nb, -nb, -na, new Vector2(z0, s) / 2f, new Vector2(z0, s + ds) / 2f, new Vector2(z1, s + ds) / 2f, new Vector2(z1, s) / 2f);
                for (int k = 0; k <= Mathf.RoundToInt(P / 4f); k++)      // fermes
                {
                    float z = Mathf.Lerp(z0 + 0.15f, z1 - 0.15f, k / (float)Mathf.RoundToInt(P / 4f));
                    Barre(mb, AC, V(Pr(i, ep + 0.12f), z), V(Pr(i + 1, ep + 0.12f), z), 0.16f);
                }
                if (i % 4 == 2) Barre(mb, AC, V(Pr(i, ep + 0.06f), z0), V(Pr(i, ep + 0.06f), z1), 0.09f);
                s += ds;
            }
            float porteL = L * 0.7f, porteH = H * 0.62f;
            float Haut(float x) { float c = Mathf.Clamp(-x / (L / 2f), -1f, 1f), t = Mathf.Acos(c); return Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t)), 0.72f) * H; }
            void Pignon(float z, float bx, float bh, Vector3 n)
            {
                const int M = 36;
                for (int i = 0; i < M; i++)
                {
                    float xa = Mathf.Lerp(-L / 2f, L / 2f, (float)i / M), xb = Mathf.Lerp(-L / 2f, L / 2f, (i + 1f) / M), m = (xa + xb) / 2f, bas = Mathf.Abs(m) < bx / 2f ? bh : -0.3f;
                    float ha = Mathf.Max(bas, Haut(xa)), hb = Mathf.Max(bas, Haut(xb));
                    foreach (float c in new[] { 0f, ep })
                    {
                        Vector3 o = Vector3.forward * (z + (n.z < 0f ? c : -c)), nn = c == 0f ? n : -n;
                        mb.Quad(tole, o + new Vector3(xa, bas, 0f), o + new Vector3(xb, bas, 0f), o + new Vector3(xb, hb, 0f), o + new Vector3(xa, ha, 0f), nn, new Vector2(xa, bas) / 2f, new Vector2(xb, bas) / 2f, new Vector2(xb, hb) / 2f, new Vector2(xa, ha) / 2f);
                    }
                }
            }
            Pignon(z0, porteL, porteH, Vector3.back);
            Pignon(z1, 1.2f, 2.2f, Vector3.forward);
            // encadrement, rail et deux grands vantaux coulissants
            B(mb, AC, 0f, porteH + 0.12f, z0 - 0.08f, Mathf.Min(L * 0.98f, porteL * 1.5f), 0.26f, 0.3f);
            foreach (float c in new[] { -1f, 1f })
            {
                B(mb, AC, c * porteL / 2f, porteH / 2f, z0 + 0.05f, 0.24f, porteH, 0.34f);
                float vl = porteL / 2f, x = c * (vl / 2f + ouvert * vl * 0.86f), z = z0 - 0.22f;
                B(mb, couleur, x, porteH / 2f + 0.03f, z, vl, porteH - 0.1f, 0.07f, 2.4f);
                for (int k = 0; k <= 4; k++) B(mb, AC, x + (k / 4f - 0.5f) * (vl - 0.12f), porteH / 2f, z - 0.05f, 0.1f, porteH - 0.12f, 0.08f);
                for (int k = 0; k < 3; k++) B(mb, AC, x, 0.2f + k * (porteH - 0.4f) / 2f, z - 0.05f, vl, 0.1f, 0.06f);
                Barre(mb, AC, new Vector3(x - vl / 2f, 0.2f, z - 0.05f), new Vector3(x + vl / 2f, porteH * 0.5f, z - 0.05f), 0.06f);
                Bloc(mb, VI, new Vector3(x, porteH * 0.78f, z - 0.045f), new Vector3(vl * 0.86f, porteH * 0.14f, 0.03f), Quaternion.identity);
                // lanterneaux de toiture et gouttière de pied
                B(mb, BE, c * (L / 2f - 0.02f), 0.1f, 0f, 0.36f, 0.8f, P);
            }
            B(mb, BE, 0f, -0.32f, 0f, L - 0.3f, 0.8f, P - 0.05f, 4f);
            for (int k = 0; k < 3; k++) Tube(mb, AC, new Vector3(0f, H - 0.05f, z0 + P * (0.2f + 0.3f * k)), new Vector3(0f, H + 0.7f, z0 + P * (0.2f + 0.3f * k)), 0.35f, 0.35f, 12, 2f, true);
            // porte de service au dos
            B(mb, AC, 0f, 2.24f, z1, 1.3f, 0.1f, 0.24f); foreach (float c in new[] { -1f, 1f }) B(mb, AC, c * 0.62f, 1.1f, z1, 0.1f, 2.2f, 0.24f);
            Bloc(mb, couleur, new Vector3(-0.98f, 1.12f, z1 + 0.42f), new Vector3(1.1f, 2.1f, 0.05f), Quaternion.Euler(0f, 62f, 0f));
            if (numero > 0) { B(mb, BL, 0f, porteH + (H - porteH) * 0.5f, z0 - 0.03f, 1.7f, 1.7f, 0.05f); Chiffre(mb, NO, numero, new Vector3(0f, porteH + (H - porteH) * 0.5f, z0 - 0.07f), 1.15f, Quaternion.identity); }
            Quaternion r = Quaternion.Euler(0f, lacet, 0f);
            Fin("Hangar voûté", mb, g, sol, r);
            Emprise(sol, r, L, P);
            dalles.Add((sol + Vector3.up * 0.08f, r, L - 0.4f, P - 0.2f));
            Eclairer(sol + r * new Vector3(0f, porteH + 0.4f, z0 - 0.8f), 2600f, 20f, g, r * new Vector3(0f, 0.35f, 0.82f));
        }

        void Emprise(Vector3 c, Quaternion r, float l, float p)
        {
            Vector3 x = r * Vector3.right * l / 2f, z = r * Vector3.forward * p / 2f;
            float ex = Mathf.Abs(x.x) + Mathf.Abs(z.x), ez = Mathf.Abs(x.z) + Mathf.Abs(z.z);
            footprints.Add(new Rect(c.x - ex, c.z - ez, ex * 2f, ez * 2f));
        }

        void Eclairer(Vector3 p, float force, float portee, Transform g, Vector3 attache = default)
        {
            var go = new GameObject("Lampe") { hideFlags = Hide };
            go.transform.SetParent(g, false); go.transform.position = p;
            // l'ancienne valeur partait en candelas dans toutes les directions : dix fois trop, le lieu était brûlé autour d'un point blanc
            if (Kenney.On) { Lights.Point(go, new Color(1f, 0.78f, 0.5f), 0f, portee, shadows: false); go.AddComponent<NightLight>().nightIntensity = force; return; }
            LampeDeLieu l = go.AddComponent<LampeDeLieu>(); l.lumens = 1500f + force * 0.8f; l.portee = portee; l.attache = attache;
        }

        // ------------------------------------------------------------ escalier métallique à volées croisées
        /// Monte de `y0` à `y1` dans une cage de 2,6 m de large (z) sur 4,6 m de long (x). La dernière marche arrive côté +x ou -x.
        static float Escalier(MeshBuilder mb, Vector3 o, float y0, float y1)
        {
            int volees = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / 2.4f)); float dy = (y1 - y0) / volees;
            for (int v = 0; v < volees; v++)
            {
                float sens = v % 2 == 0 ? 1f : -1f, z = o.z + (v % 2 == 0 ? -0.62f : 0.62f), b = y0 + v * dy; int n = Mathf.CeilToInt(dy / 0.19f);
                for (int i = 0; i < n; i++) B(mb, AC, o.x + sens * (-1.4f + 2.8f * (i + 0.5f) / n), o.y + b + dy * (i + 1f) / n - 0.03f, z, 2.8f / n + 0.04f, 0.05f, 1.1f);
                foreach (float c in new[] { -0.57f, 0.57f })
                {
                    Vector3 a = o + new Vector3(sens * -1.45f, b - 0.05f, z - o.z + c), e = o + new Vector3(sens * 1.45f, b + dy - 0.05f, z - o.z + c);
                    Bloc(mb, AC, (a + e) / 2f, new Vector3(0.05f, 0.24f, (e - a).magnitude), Quaternion.LookRotation(e - a));
                    Barre(mb, JA, a + Vector3.up * 1f, e + Vector3.up * 1f, 0.045f);
                    for (int i = 0; i <= 3; i++) Barre(mb, JA, Vector3.Lerp(a, e, i / 3f), Vector3.Lerp(a, e, i / 3f) + Vector3.up * 1f, 0.04f);
                }
                B(mb, AC, o.x + sens * 1.9f, o.y + b + dy - 0.04f, o.z, 1f, 0.07f, 2.4f);      // palier
                Barre(mb, JA, o + new Vector3(sens * 2.38f, b + dy + 1f, -1.2f), o + new Vector3(sens * 2.38f, b + dy + 1f, 1.2f), 0.045f);
            }
            foreach (float x in new[] { -2.4f, 2.4f }) foreach (float z in new[] { -1.22f, 1.22f }) B(mb, AC, o.x + x, o.y + (y1 + 0.6f) / 2f - 0.3f, o.z + z, 0.12f, y1 + 1.2f, 0.12f);
            return volees % 2 == 1 ? 1f : -1f;
        }

        // ------------------------------------------------------------ tour de contrôle
        void TourDeControle(Vector3 sol, float lacet, float H, Transform g)
        {
            var mb = Dessin();
            B(mb, PL, 0f, H / 2f - 0.5f, 0f, 5f, H + 1f, 5f, 2.6f);
            B(mb, BE, 0f, 1.5f, -3.4f, 9f, 3.6f, 5f, 2.6f); B(mb, BI, 0f, 3.4f, -3.4f, 9.4f, 0.2f, 5.4f);
            foreach (float x in new[] { -3f, 3f }) B(mb, VI, x, 1.8f, -5.92f, 1.8f, 1.1f, 0.06f);
            B(mb, RO, 0f, 1.1f, -5.93f, 1.1f, 2.15f, 0.08f);
            for (float y = 4.6f; y < H - 1.5f; y += 2.9f) foreach (float c in new[] { 0f, 90f, 270f })
                { Quaternion q = Quaternion.Euler(0f, c, 0f); Bloc(mb, VI, Vector3.up * y + q * Vector3.back * 2.51f, new Vector3(1.1f, 1.3f, 0.06f), q); Bloc(mb, BE, Vector3.up * (y - 0.72f) + q * Vector3.back * 2.55f, new Vector3(1.4f, 0.12f, 0.2f), q); }
            // galerie, vigie octogonale vitrée inclinée, toiture, antennes
            Vector3 O(float r, float y, int k) => new Vector3(Mathf.Sin((k + 0.5f) * Mathf.PI / 4f) * r, y, Mathf.Cos((k + 0.5f) * Mathf.PI / 4f) * r);
            Tube(mb, BE, Vector3.up * (H - 0.5f), Vector3.up * H, 3.2f, 5.2f, 8, 2f, true);
            Tube(mb, BE, Vector3.up * H, Vector3.up * (H + 0.14f), 5.2f, 5.2f, 8, 2f, true);
            for (int k = 0; k < 8; k++)
            {
                Vector3 a = O(3.5f, H + 0.14f, k), b = O(3.5f, H + 0.14f, k + 1), n = ((a + b) / 2f - Vector3.up * (H + 0.14f)).normalized;
                Quaternion q = Quaternion.LookRotation(n); float l = (b - a).magnitude;
                if (k != 3)
                {
                    Bloc(mb, PL, (a + b) / 2f + Vector3.up * 0.45f, new Vector3(l + 0.06f, 0.9f, 0.14f), q);
                    Vector3 c = O(3.5f, H + 1.04f, k), d = O(3.5f, H + 1.04f, k + 1), e = O(3.95f, H + 2.9f, k + 1), f = O(3.95f, H + 2.9f, k);
                    mb.Quad(VI, c, d, e, f, n); mb.Quad(VI, c, d, e, f, -n);
                }
                Barre(mb, AC, O(3.5f, H + 0.1f, k), O(3.95f, H + 2.95f, k), 0.13f);
                foreach (float h in new[] { 0.55f, 1.05f }) if (k != 3) Barre(mb, JA, O(5.05f, H + 0.14f + h, k), O(5.05f, H + 0.14f + h, k + 1), 0.045f);
                Barre(mb, JA, O(5.05f, H + 0.1f, k), O(5.05f, H + 1.22f, k), 0.05f);
            }
            Tube(mb, PL, Vector3.up * (H + 2.95f), Vector3.up * (H + 3.35f), 4.4f, 4.5f, 8, 2f, true);
            for (int k = 0; k < 4; k++) { Vector3 p = new Vector3(-1.8f + k * 1.2f, H + 3.3f, k % 2); Barre(mb, AC, p, p + Vector3.up * (2.2f + k % 3), 0.05f); }
            Tube(mb, BL, new Vector3(0f, H + 3.6f, -1.6f), new Vector3(0f, H + 3.9f, -1.6f), 0.9f, 0.35f, 16, 2f, true);
            BP(mb, BO, 0f, H + 0.98f, 2.4f, 3.4f, 0.08f, 0.8f); B(mb, AC, 0f, H + 0.55f, 2.5f, 3.2f, 0.8f, 0.6f);
            // escalier au dos, passerelle vers la galerie
            Escalier(mb, new Vector3(0f, 0f, 6.7f), 0f, H + 0.14f);
            Quaternion r = Quaternion.Euler(0f, lacet, 0f);
            float bout = Mathf.RoundToInt((H + 0.14f) / 2.4f) % 2 == 1 ? 1f : -1f;
            B(mb, AC, bout * 1.9f, H + 0.1f, 5.1f, 1f, 0.07f, 1.4f);
            Fin("Tour de contrôle", mb, g, sol, r);
            Emprise(sol, r, 9f, 17f);
            Eclairer(sol + Vector3.up * (H + 2.4f), 1800f, 18f, g);
            for (int i = 0; i < 2; i++) TierCrate(sol + r * new Vector3(-1.4f + i * 2.8f, H + 0.16f, -1.6f), i == 0 ? LootTable.Militaire : LootTable.Outils, lacet + 20f, g);
        }

        // ------------------------------------------------------------ murs d'enceinte
        enum Mur_ { Beton, Gabions, Rondins, Pierre, Tole }

        /// Mur le long d'une ligne brisée ; il s'ouvre tout seul là où passe une route.
        void Rempart(List<Vector3> pts, Mur_ genre, float h, Transform g, float passage = 4.4f)
        {
            float pas = genre == Mur_.Gabions ? 2.2f : 3f;
            for (int e = 0; e + 1 < pts.Count; e++)
            {
                Vector3 a = pts[e], b = pts[e + 1]; a.y = b.y = 0f;
                float l = (b - a).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(l / pas)); Vector3 d = (b - a) / l; float w = l / n;
                Quaternion r = Quaternion.LookRotation(Vector3.Cross(d, Vector3.up));   // face extérieure vers +z local quand on tourne dans le sens horaire
                Vector3 o = a; o.y = HeightAt(a.x, a.z);
                Quaternion inv = Quaternion.Inverse(r);
                var mb = Dessin(); bool avant = false;
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = a + d * w * (i + 0.5f), q0 = a + d * w * i, q1 = a + d * w * (i + 1);
                    float ya = HeightAt(q0.x, q0.z), yb = HeightAt(q1.x, q1.z), bas = Mathf.Min(ya, yb) - o.y, haut = Mathf.Max(ya, yb) - o.y;
                    bool libre = RoadDistAt(p.x, p.z) > passage && Mathf.Min(ya, yb) > 0.3f;
                    if (libre != avant || (libre && i == 0)) Pilier(mb, inv * (q0 - a) + Vector3.up * bas, genre, h + haut - bas);
                    if (libre && i == n - 1) Pilier(mb, inv * (q1 - a) + Vector3.up * bas, genre, h + haut - bas);
                    avant = libre;
                    if (!libre) continue;
                    Vector3 c = inv * (p - a);
                    footprints.Add(new Rect(p.x - w / 2f, p.z - w / 2f, w, w));
                    Panneau(mb, new Vector3(c.x, bas, c.z), w, h + haut - bas, genre, i);
                }
                Fin("Rempart", mb, g, o, r);
            }
        }

        static void Pilier(MeshBuilder mb, Vector3 p, Mur_ genre, float h)
        {
            if (genre == Mur_.Beton) { B(mb, BE, p.x, p.y + h / 2f - 0.2f, p.z, 0.5f, h + 0.9f, 0.5f); B(mb, BE, p.x, p.y + h + 0.32f, p.z, 0.62f, 0.14f, 0.62f); }
            else if (genre == Mur_.Rondins) Tube(mb, BO, new Vector3(p.x, p.y - 0.4f, p.z), new Vector3(p.x, p.y + h + 0.7f, p.z), 0.2f, 0.17f, 9, 2f, true);
            else if (genre == Mur_.Pierre) { B(mb, BE, p.x, p.y + h / 2f, p.z, 0.6f, h + 0.7f, 0.6f, 1.6f); B(mb, BE, p.x, p.y + h + 0.42f, p.z, 0.72f, 0.12f, 0.72f, 1.6f); }
            else if (genre == Mur_.Tole) B(mb, AC, p.x, p.y + h / 2f, p.z, 0.16f, h + 0.8f, 0.16f);
        }

        static void Panneau(MeshBuilder mb, Vector3 p, float w, float h, Mur_ genre, int i)
        {
            float y = p.y;
            switch (genre)
            {
                case Mur_.Beton:
                    B(mb, BE, p.x, y + h / 2f - 0.3f, p.z, w - 0.03f, h + 0.6f, 0.22f, 3f);
                    B(mb, BE, p.x, y + 0.12f, p.z, w - 0.03f, 0.9f, 0.62f, 3f);
                    B(mb, BE, p.x, y + h + 0.05f, p.z, w, 0.12f, 0.34f, 3f);
                    B(mb, BE, p.x - w / 2f, y + h / 2f, p.z, 0.24f, h, 0.36f, 3f);
                    // bavolet : potence, trois fils et rouleau de barbelé
                    Barre(mb, AC, new Vector3(p.x - w / 2f, y + h, p.z), new Vector3(p.x - w / 2f, y + h + 0.7f, p.z + 0.32f), 0.05f);
                    for (int k = 1; k <= 3; k++) Fil(mb, AC, new Vector3(p.x - w / 2f, y + h + 0.22f * k, p.z + 0.1f * k), new Vector3(p.x + w / 2f, y + h + 0.22f * k, p.z + 0.1f * k), 0.014f);
                    Vector3 q = default;
                    for (int k = 0; k <= 45; k++)
                    {
                        float a = k * 2f * Mathf.PI / 9f; Vector3 v = new Vector3(p.x - w / 2f + w * k / 45f, y + h + 0.42f + Mathf.Sin(a) * 0.3f, p.z - 0.05f + Mathf.Cos(a) * 0.3f);
                        if (k > 0) Fil(mb, AC, q, v, 0.016f); q = v;
                    }
                    break;
                case Mur_.Gabions:
                    // casiers de grillage doublés de toile et remplis de terre, deux rangs
                    for (int e = 0; e < 2; e++)
                    {
                        float hh = h / 2f, b = y + e * hh, z = p.z, prof = e == 0 ? 1.5f : 1.1f, j = ((i * 37 + e * 17) % 7 - 3) * 0.02f;
                        Bloc(mb, TL, new Vector3(p.x, b + hh / 2f - (e == 0 ? 0.2f : 0f), z + j), new Vector3(w - 0.05f, hh + (e == 0 ? 0.4f : 0f), prof), Quaternion.Euler(0f, j * 40f, 0f));
                        B(mb, SA, p.x, b + hh, z + j, w - 0.16f, 0.14f, prof - 0.12f);
                        foreach (float c in new[] { -1f, 1f })
                        {
                            for (int k = 0; k <= 5; k++) Fil(mb, AC, new Vector3(p.x - w / 2f + w * k / 5f, b, z + j + c * (prof / 2f + 0.02f)), new Vector3(p.x - w / 2f + w * k / 5f, b + hh, z + j + c * (prof / 2f + 0.02f)), 0.016f);
                            for (int k = 0; k <= 3; k++) Fil(mb, AC, new Vector3(p.x - w / 2f, b + hh * k / 3f, z + j + c * (prof / 2f + 0.02f)), new Vector3(p.x + w / 2f, b + hh * k / 3f, z + j + c * (prof / 2f + 0.02f)), 0.016f);
                        }
                    }
                    break;
                case Mur_.Rondins:
                    int nb = Mathf.RoundToInt(w / 0.27f);
                    for (int k = 0; k < nb; k++)
                    {
                        float x = p.x - w / 2f + w * (k + 0.5f) / nb, t = h * (0.93f + 0.13f * Mathf.Abs(Mathf.Sin(i * 7.3f + k * 2.1f)));
                        Tube(mb, BO, new Vector3(x, y - 0.4f, p.z), new Vector3(x, y + t - 0.25f, p.z), 0.14f, 0.13f, 7);
                        Tube(mb, BO, new Vector3(x, y + t - 0.25f, p.z), new Vector3(x, y + t, p.z), 0.13f, 0.02f, 7);
                    }
                    foreach (float k in new[] { 0.28f, 0.74f }) BP(mb, BO, p.x, y + h * k, p.z - 0.2f, w, 0.16f, 0.1f);
                    break;
                case Mur_.Pierre:
                    B(mb, BE, p.x, y + h / 2f - 0.2f, p.z, w, h + 0.4f, 0.42f, 1.3f);
                    for (int k = 0; k < 6; k++) Bloc(mb, BE, new Vector3(p.x - w / 2f + w * (k + 0.5f) / 6f, y + h + 0.05f, p.z), new Vector3(w / 6f - 0.02f, 0.13f + 0.04f * ((k * 5 + i) % 3), 0.5f), Quaternion.Euler(0f, ((k + i) % 3 - 1) * 4f, 0f), 1.3f);
                    break;
                case Mur_.Tole:
                    Bloc(mb, (i * 5 % 3) == 0 ? RI : i % 4 == 1 ? TO : TG, new Vector3(p.x, y + h / 2f, p.z), new Vector3(w + 0.05f, h, 0.05f), Quaternion.Euler(((i * 3) % 5 - 2) * 1.2f, 0f, ((i * 7) % 5 - 2) * 0.6f));
                    foreach (float k in new[] { 0.25f, 0.8f }) BP(mb, BO, p.x, y + h * k, p.z - 0.07f, w, 0.12f, 0.08f);
                    break;
            }
        }

        /// Entrée gardée : `p` sur le mur, `dehors` = lacet vers l'extérieur.
        void Portail(Vector3 p, float dehors, float l, float h, Transform g, string enseigne = null)
        {
            Quaternion r = Quaternion.Euler(0f, dehors, 0f); var mb = Dessin(); float x = l / 2f + 0.5f;
            foreach (float s in new[] { -1f, 1f })
            {
                B(mb, BE, s * x, h / 2f, 0f, 1f, h + 1.6f, 1f); B(mb, BE, s * x, h + 0.86f, 0f, 1.2f, 0.16f, 1.2f);
                for (int k = 0; k < 4; k++) B(mb, k % 2 == 0 ? JA : NO, s * x, 0.35f + k * 0.3f, 0.51f, 1.02f, 0.3f, 0.04f);
            }
            // portail coulissant resté ouvert le long du mur
            float v = l * 0.96f, cx = x + v / 2f + 0.3f;
            B(mb, VE, cx, 0.28f, -0.75f, v, 0.18f, 0.1f); B(mb, VE, cx, h * 0.85f, -0.75f, v, 0.14f, 0.1f);
            for (int k = 0; k <= 12; k++) B(mb, VE, cx - v / 2f + v * k / 12f, h * 0.45f, -0.75f, 0.07f, h * 0.85f, 0.06f);
            // guérite vitrée et barrière levante
            Vector3 c = new Vector3(-x - 2.4f, 0f, 2.6f);
            B(mb, BE, c.x, 0f, c.z, 2.6f, 0.4f, 2.6f);
            B(mb, PL, c.x, 0.75f, c.z + 1.05f, 2.2f, 1.1f, 0.12f); B(mb, PL, c.x - 1.05f, 0.75f, c.z, 0.12f, 1.1f, 2.2f); B(mb, PL, c.x, 1.4f, c.z - 1.05f, 2.2f, 2.4f, 0.12f);
            B(mb, VI, c.x, 1.85f, c.z + 1.05f, 2.1f, 1.1f, 0.04f); B(mb, VI, c.x - 1.05f, 1.85f, c.z, 0.04f, 1.1f, 2.1f);
            foreach (float a in new[] { -1.05f, 1.05f }) foreach (float b in new[] { -1.05f, 1.05f }) B(mb, AC, c.x + a, 1.4f, c.z + b, 0.12f, 2.5f, 0.12f);
            B(mb, TO, c.x, 2.72f, c.z, 2.9f, 0.14f, 2.9f);
            B(mb, JA, -l / 2f - 0.35f, 0.55f, 2.4f, 0.4f, 1.1f, 0.4f);
            Quaternion lev = Quaternion.Euler(0f, 0f, 58f);
            for (int k = 0; k < 8; k++) Bloc(mb, k % 2 == 0 ? RO : BL, new Vector3(-l / 2f - 0.35f, 1f, 2.62f) + lev * Vector3.right * (0.5f + k * l * 0.12f), new Vector3(l * 0.12f, 0.14f, 0.06f), lev);
            Fin("Portail", mb, g, p, r);
            if (enseigne != null) Enseigne(enseigne, p + r * new Vector3(x + 3.4f, h * 0.66f, 0.98f), dehors, 5.4f, g);
            for (int k = 0; k < 2; k++)
            {
                Vector3 q = p + r * new Vector3(k == 0 ? l * 0.36f : -l * 0.3f, 0f, 9f + 6f * k); q.y = HeightAt(q.x, q.z);
                PropLibrary.Spawn("concrete_road_barrier", q, dehors, 2.4f, g, true, false, Hide);
            }
            Vector3 sb = p + r * new Vector3(x + 1.6f, 0f, 2.4f);
            Sandbags(sb.x, sb.z, dehors + 90f, g);
            Eclairer(p + r * new Vector3(0f, h + 1.4f, 1f), 3000f, 24f, g, r * new Vector3(0f, -1.4f, -0.9f));
        }

        // ------------------------------------------------------------ mirador en acier et tôle
        void Mirador(Vector3 sol, float lacet, bool hostile, string zone, Transform g)
        {
            const float H = 6.2f; var mb = Dessin();
            foreach (float a in new[] { -1f, 1f })
                foreach (float b in new[] { -1f, 1f })
                {
                    Barre(mb, AC, new Vector3(a * 1.7f, -0.3f, b * 1.7f), new Vector3(a * 1.3f, H, b * 1.3f), 0.17f);
                    B(mb, BE, a * 1.7f, 0.05f, b * 1.7f, 0.6f, 0.5f, 0.6f);
                    B(mb, AC, a * 1.38f, H + 1.3f, b * 1.38f, 0.1f, 2.4f, 0.1f);
                }
            for (int c = 0; c < 4; c++)
            {
                Quaternion q = Quaternion.Euler(0f, c * 90f, 0f);
                for (int k = 0; k < 2; k++)
                {
                    float y0 = 0.3f + k * 2.9f, y1 = y0 + 2.7f, w0 = Mathf.Lerp(1.7f, 1.3f, y0 / H), w1 = Mathf.Lerp(1.7f, 1.3f, y1 / H);
                    Barre(mb, AC, q * new Vector3(-w0, y0, w0), q * new Vector3(w1, y1, w1), 0.07f); Barre(mb, AC, q * new Vector3(w0, y0, w0), q * new Vector3(-w1, y1, w1), 0.07f);
                }
                if (c != 2) Bloc(mb, VE, q * new Vector3(0f, H + 0.62f, 1.45f), new Vector3(2.95f, 1.1f, 0.06f), q);
                else foreach (float s in new[] { -1f, 1f }) Bloc(mb, VE, q * new Vector3(s * 1.05f, H + 0.62f, 1.45f), new Vector3(0.85f, 1.1f, 0.06f), q);
            }
            B(mb, AC, 0f, H + 0.02f, 0f, 3f, 0.1f, 3f); B(mb, TO, 0f, H + 2.56f, 0f, 3.7f, 0.1f, 3.7f);
            // échelle inclinée praticable au dos
            for (int k = 0; k < 24; k++) B(mb, AC, 0f, 0.26f * (k + 1), -4.6f + 3.1f * (k + 0.5f) / 24f, 0.8f, 0.05f, 0.2f);
            foreach (float s in new[] { -0.42f, 0.42f }) { Barre(mb, AC, new Vector3(s, 0f, -4.65f), new Vector3(s, H + 0.05f, -1.5f), 0.07f); Barre(mb, JA, new Vector3(s, 0.95f, -4.65f), new Vector3(s, H + 1f, -1.5f), 0.045f); }
            Quaternion r = Quaternion.Euler(0f, lacet, 0f);
            Fin("Mirador", mb, g, sol, r);
            footprints.Add(new Rect(sol.x - 2.4f, sol.z - 2.4f, 4.8f, 4.8f));
            Vector3 es = sol + r * new Vector3(0f, 0f, -3.4f); footprints.Add(new Rect(es.x - 1.4f, es.z - 1.4f, 2.8f, 2.8f));
            SoldierPosts.Add(new Post { pos = sol + Vector3.up * (H + 0.1f), yaw = lacet, hostile = hostile, zone = zone });
            Floodlight(sol + r * new Vector3(2.1f, 0f, 0f), lacet, g);
        }

        // ------------------------------------------------------------ piste, aires, marquages
        void Dalle(Vector3 c, float lacet, float l, float p, int mat, Transform g, float haut = 0.07f)
        {
            // soubassement assez profond pour ne jamais laisser un jour sous le bord
            var mb = Dessin(); B(mb, mat, 0f, haut - 0.4f, 0f, l, 0.8f, p, 5f);
            Fin("Dalle", mb, g, c, Quaternion.Euler(0f, lacet, 0f));
            dalles.Add((c + Vector3.up * haut, Quaternion.Euler(0f, lacet, 0f), l, p));
        }

        void Piste(Vector3 c, float lacet, float L, float W, int cap, Transform g)
        {
            Dalle(c, lacet, W, L, AS, g);
            var mb = Dessin(); const float y = 0.085f;
            void M(float x, float z, float l, float p) => B(mb, BL, x, y, z, l, 0.02f, p);
            for (float z = -L / 2f + 26f; z < L / 2f - 24f; z += 9f) M(0f, z, 0.45f, 5f);
            foreach (float s in new[] { -1f, 1f })
            {
                M(s * (W / 2f - 0.7f), 0f, 0.3f, L - 4f);
                for (int k = 0; k < 8; k++) M(-W / 2f + W * (k + 0.7f) / 8.4f, s * (L / 2f - 7f), W * 0.055f, 9f);
                foreach (float x in new[] { -W * 0.24f, W * 0.24f }) M(x, s * (L / 2f - 27f), W * 0.12f, 9f);
                int n = s < 0f ? cap : (cap + 18) % 36;
                Quaternion q = Quaternion.Euler(90f, s < 0f ? 0f : 180f, 0f);
                Chiffre(mb, BL, n / 10, new Vector3(s * 1.3f, y, s * (L / 2f - 16f)), 3.2f, q); Chiffre(mb, BL, n % 10, new Vector3(-s * 1.3f, y, s * (L / 2f - 16f)), 3.2f, q);
                for (float z = -L / 2f; z <= L / 2f; z += 12f) { Tube(mb, JA, new Vector3(s * (W / 2f + 0.6f), 0f, z), new Vector3(s * (W / 2f + 0.6f), 0.3f, z), 0.07f, 0.07f, 8); Tube(mb, VI, new Vector3(s * (W / 2f + 0.6f), 0.3f, z), new Vector3(s * (W / 2f + 0.6f), 0.42f, z), 0.09f, 0.05f, 8, 2f, true); }
            }
            // traces de gomme aux points d'impact, joints de réparation
            foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 6; k++) B(mb, NO, (k % 3 - 1) * 1.7f, 0.0735f, s * (L / 2f - 33f + k * 1.6f), 0.4f, 0.008f, 9f);
            Fin("Marquages de piste", mb, g, c, Quaternion.Euler(0f, lacet, 0f), false);
            Emprise(c, Quaternion.Euler(0f, lacet, 0f), W + 2f, L);
        }

        void Helisurface(Vector3 c, float lacet, Transform g)
        {
            Dalle(c, lacet, 15f, 15f, BE, g, 0.1f);
            var mb = Dessin();
            for (int k = 0; k < 32; k++) { float a = k * 11.25f; Quaternion q = Quaternion.Euler(0f, a, 0f); Bloc(mb, JA, q * new Vector3(0f, 0.115f, 6f), new Vector3(1.2f, 0.02f, 0.35f), q); }
            B(mb, BL, -1.3f, 0.115f, 0f, 0.6f, 0.02f, 4.6f); B(mb, BL, 1.3f, 0.115f, 0f, 0.6f, 0.02f, 4.6f); B(mb, BL, 0f, 0.115f, 0f, 2f, 0.02f, 0.6f);
            Fin("Marquage d'hélisurface", mb, g, c, Quaternion.Euler(0f, lacet, 0f), false);
            Emprise(c, Quaternion.Euler(0f, lacet, 0f), 15f, 15f);
        }

        /// Manche à air rouge et blanche.
        void Manche(Vector3 p, float lacet, Transform g)
        {
            var mb = Dessin(); Tube(mb, BL, Vector3.down * 0.3f, Vector3.up * 6f, 0.07f, 0.05f, 10);
            for (int k = 0; k < 5; k++) Tube(mb, k % 2 == 0 ? RO : BL, new Vector3(0f, 5.8f - k * k * 0.05f, 0.15f + k * 0.55f), new Vector3(0f, 5.8f - (k + 1) * (k + 1) * 0.05f, 0.7f + k * 0.55f), 0.42f - k * 0.05f, 0.37f - k * 0.05f, 12);
            Fin("Manche à air", mb, g, p, Quaternion.Euler(0f, lacet, 0f));
        }

        // ------------------------------------------------------------ appareils
        void Helicoptere(Vector3 p, float lacet, Transform g)
        {
            var mb = Dessin(); Vector3 V(float y, float z) => new Vector3(0f, y, z);
            Corps(mb, VE, new[] { (V(1.35f, 4.3f), 0.05f, 0.05f), (V(1.4f, 4f), 0.55f, 0.42f), (V(1.55f, 3.2f), 0.95f, 0.78f), (V(1.75f, 2.1f), 1.16f, 1.05f), (V(1.85f, 0.2f), 1.2f, 1.14f), (V(1.95f, -1.6f), 1.1f, 1.02f), (V(2.2f, -2.8f), 0.62f, 0.62f), (V(2.35f, -4f), 0.36f, 0.38f), (V(2.6f, -8f), 0.2f, 0.24f), (V(2.65f, -8.6f), 0.05f, 0.08f) }, 18);
            // verrière, portes ouvertes, carénage moteur
            Corps(mb, VI, new[] { (V(1.82f, 3.75f), 0.3f, 0.2f), (V(1.95f, 3.1f), 0.86f, 0.62f), (V(2.12f, 2.2f), 1.06f, 0.82f), (V(2.2f, 1.7f), 1.02f, 0.8f) }, 18);
            foreach (float s in new[] { -1f, 1f }) { B(mb, NO, s * 1.18f, 1.85f, 0.2f, 0.06f, 1.3f, 1.9f); B(mb, VE, s * 1.27f, 1.85f, -1.3f, 0.06f, 1.35f, 1.6f); B(mb, VI, s * 1.31f, 2.15f, -1.3f, 0.02f, 0.5f, 0.9f); }
            Corps(mb, VE, new[] { (V(2.95f, 1.7f), 0.1f, 0.08f), (V(3.1f, 1.1f), 0.6f, 0.35f), (V(3.15f, -0.6f), 0.66f, 0.42f), (V(3f, -2f), 0.36f, 0.26f), (V(2.8f, -2.7f), 0.05f, 0.05f) }, 14);
            foreach (float s in new[] { -0.4f, 0.4f }) Tube(mb, RI, new Vector3(s, 3.1f, -1.7f), new Vector3(s * 1.3f, 3.2f, -2.5f), 0.17f, 0.2f, 12);
            // rotor principal fléchi, anticouple, dérive, patins
            Tube(mb, AC, V(3.3f, 0f), V(4.05f, 0f), 0.13f, 0.1f, 12, 2f, true); B(mb, AC, 0f, 4.02f, 0f, 0.7f, 0.16f, 0.7f);
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 24f + k * 90f, 0f); Vector3 a = V(4.04f, 0f);
                for (int i = 0; i < 5; i++) { Vector3 b = V(4.04f, 0f) + q * new Vector3(0f, -0.018f * (i + 1) * (i + 1), 1.32f * (i + 1)); Bloc(mb, NO, (a + b) / 2f, new Vector3(0.36f, 0.05f, (b - a).magnitude + 0.02f), Quaternion.LookRotation(b - a)); a = b; }
            }
            Bloc(mb, VE, V(3.35f, -8.35f), new Vector3(0.12f, 1.7f, 0.75f), Quaternion.Euler(-28f, 0f, 0f)); B(mb, VE, 0f, 2.6f, -7.1f, 2.4f, 0.06f, 0.55f);
            for (int k = 0; k < 2; k++) Bloc(mb, NO, new Vector3(0.24f, 3.5f, -8.6f), new Vector3(0.04f, 1.9f, 0.16f), Quaternion.Euler(35f + k * 90f, 0f, 0f));
            foreach (float s in new[] { -1f, 1f })
            {
                Tube(mb, AC, new Vector3(s * 1.25f, 0.08f, -1.7f), new Vector3(s * 1.25f, 0.08f, 2.4f), 0.06f, 0.06f, 8, 2f, true); Tube(mb, AC, new Vector3(s * 1.25f, 0.08f, 2.4f), new Vector3(s * 1.25f, 0.42f, 2.85f), 0.06f, 0.05f, 8, 2f, true);
                foreach (float z in new[] { -0.9f, 1.4f }) Barre(mb, AC, new Vector3(s * 1.25f, 0.1f, z), new Vector3(s * 0.6f, 1f, z), 0.08f);
            }
            Bloc(mb, BL, new Vector3(1.19f, 1.4f, 2f), new Vector3(0.03f, 0.3f, 0.3f), Quaternion.identity);
            Fin("Hélicoptère", mb, g, p, Quaternion.Euler(0f, lacet, 0f));
            Emprise(p, Quaternion.Euler(0f, lacet, 0f), 4f, 13f);
        }

        void AvionLeger(Vector3 p, float lacet, int couleur, Transform g)
        {
            var mb = Dessin(); Vector3 V(float y, float z) => new Vector3(0f, y, z);
            Corps(mb, BL, new[] { (V(1.25f, 2.75f), 0.12f, 0.12f), (V(1.25f, 2.5f), 0.42f, 0.4f), (V(1.3f, 1.6f), 0.55f, 0.52f), (V(1.42f, 0.7f), 0.6f, 0.62f), (V(1.45f, -0.8f), 0.58f, 0.62f), (V(1.45f, -2.2f), 0.36f, 0.4f), (V(1.55f, -4.6f), 0.12f, 0.18f), (V(1.6f, -5f), 0.03f, 0.05f) }, 16);
            Corps(mb, VI, new[] { (V(1.72f, 1.45f), 0.35f, 0.14f), (V(1.86f, 0.85f), 0.55f, 0.3f), (V(1.88f, -0.7f), 0.55f, 0.3f), (V(1.7f, -1.5f), 0.36f, 0.18f) }, 14);
            foreach (float s in new[] { -1f, 1f })
            {
                Bloc(mb, BL, new Vector3(s * 2.8f, 2.24f + 0.05f, 0.1f), new Vector3(5.4f, 0.14f, 1.45f), Quaternion.Euler(0f, 0f, s * 1.5f)); Bloc(mb, couleur, new Vector3(s * 5.2f, 2.36f, 0.1f), new Vector3(0.7f, 0.15f, 1.46f), Quaternion.Euler(0f, 0f, s * 1.5f));
                Barre(mb, BL, new Vector3(s * 0.5f, 0.95f, 0.2f), new Vector3(s * 2.6f, 2.18f, 0.2f), 0.09f);
                Barre(mb, AC, new Vector3(s * 0.35f, 0.95f, -0.2f), new Vector3(s * 1.05f, 0.32f, -0.2f), 0.09f); Tube(mb, NO, new Vector3(s * 0.98f, 0.3f, -0.2f), new Vector3(s * 1.16f, 0.3f, -0.2f), 0.3f, 0.3f, 16, 2f, true);
                B(mb, couleur, s * 0.585f, 1.42f, -0.3f, 0.02f, 0.16f, 4f);
            }
            B(mb, BL, 0f, 1.68f, -4.55f, 3.3f, 0.09f, 0.85f); Bloc(mb, couleur, V(2.35f, -4.75f), new Vector3(0.1f, 1.5f, 0.95f), Quaternion.Euler(-24f, 0f, 0f));
            Barre(mb, AC, V(0.95f, 1.95f), V(0.3f, 2.05f), 0.08f); Tube(mb, NO, new Vector3(-0.08f, 0.26f, 2.05f), new Vector3(0.08f, 0.26f, 2.05f), 0.26f, 0.26f, 16, 2f, true);
            Tube(mb, couleur, V(1.25f, 2.7f), V(1.25f, 3.05f), 0.16f, 0.03f, 12); Bloc(mb, NO, V(1.25f, 2.86f), new Vector3(0.16f, 1.9f, 0.04f), Quaternion.Euler(0f, 0f, 38f));
            Fin("Avion léger", mb, g, p, Quaternion.Euler(0f, lacet, 0f));
            Emprise(p, Quaternion.Euler(0f, lacet, 0f), 11f, 8f);
        }

        // ------------------------------------------------------------ cuves, châteaux d'eau, éoliennes, radar
        void Citerne(Vector3 p, float lacet, int couleur, Transform g, float L = 6f, float R = 1.2f)
        {
            var mb = Dessin(); Vector3 V(float z) => new Vector3(0f, R + 0.5f, z);
            Corps(mb, couleur, new[] { (V(-L / 2f - R * 0.32f), 0.05f, 0.05f), (V(-L / 2f - R * 0.24f), R * 0.6f, R * 0.6f), (V(-L / 2f), R, R), (V(L / 2f), R, R), (V(L / 2f + R * 0.24f), R * 0.6f, R * 0.6f), (V(L / 2f + R * 0.32f), 0.05f, 0.05f) }, 22);
            foreach (float s in new[] { -0.3f, 0.3f }) { B(mb, BE, 0f, 0.3f, L * s, R * 1.7f, 1.2f, 0.4f); Tube(mb, AC, V(L * s - 0.05f), V(L * s + 0.05f), R + 0.03f, R + 0.03f, 22); }
            Tube(mb, AC, V(0f) + Vector3.up * R * 0.95f, V(0f) + Vector3.up * (R + 0.28f), 0.3f, 0.3f, 12, 2f, true);
            Tube(mb, AC, new Vector3(R * 0.7f, 0.2f, L / 2f), new Vector3(R * 0.7f, R + 0.4f, L / 2f), 0.05f, 0.05f, 8);
            Fin("Citerne", mb, g, p, Quaternion.Euler(0f, lacet, 0f)); Emprise(p, Quaternion.Euler(0f, lacet, 0f), R * 2f, L + R);
        }

        void Cuve(Vector3 p, float R, float H, int couleur, Transform g)
        {
            var mb = Dessin();
            Tube(mb, BE, Vector3.down * 0.5f, Vector3.up * 0.25f, R + 0.4f, R + 0.4f, 28, 2f, true); Tube(mb, couleur, Vector3.up * 0.2f, Vector3.up * H, R, R, 32); Tube(mb, couleur, Vector3.up * H, Vector3.up * (H + R * 0.18f), R, 0.2f, 32);
            for (float y = 1.6f; y < H; y += 1.8f) Tube(mb, couleur, Vector3.up * y, Vector3.up * (y + 0.07f), R + 0.03f, R + 0.03f, 32);
            // escalier hélicoïdal et garde-corps
            int n = Mathf.RoundToInt(H / 0.21f);
            for (int k = 0; k < n; k++)
            {
                float a = k * 13f / Mathf.Max(1f, R * 0.62f); Quaternion q = Quaternion.Euler(0f, a, 0f); Vector3 c = q * Vector3.forward * (R + 0.45f) + Vector3.up * (0.21f * (k + 1));
                Bloc(mb, AC, c, new Vector3(0.36f, 0.04f, 0.85f), q);
                if (k % 4 == 0) Barre(mb, JA, c + q * Vector3.forward * 0.4f, c + q * Vector3.forward * 0.4f + Vector3.up, 0.035f);
                if (k > 0) { float a0 = (k - 1) * 13f / Mathf.Max(1f, R * 0.62f); Quaternion q0 = Quaternion.Euler(0f, a0, 0f); Fil(mb, JA, q0 * Vector3.forward * (R + 0.85f) + Vector3.up * (0.21f * k + 1f), q * Vector3.forward * (R + 0.85f) + Vector3.up * (0.21f * (k + 1) + 1f), 0.04f); }
            }
            Fin("Cuve", mb, g, p, Quaternion.identity); footprints.Add(new Rect(p.x - R - 1f, p.z - R - 1f, R * 2f + 2f, R * 2f + 2f));
        }

        void ChateauDEau(Vector3 p, float H, int couleur, Transform g, bool bois = false)
        {
            var mb = Dessin(); float R = bois ? 1.9f : 2.8f; int m = bois ? BO : AC;
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.Euler(0f, 45f + k * 90f, 0f), s = Quaternion.Euler(0f, 135f + k * 90f, 0f); float w0 = R * 1.25f, w1 = R * 0.85f;
                Poutre(mb, m, q * Vector3.forward * w0 + Vector3.down * 0.4f, q * Vector3.forward * w1 + Vector3.up * H, bois ? 0.26f : 0.22f); Bloc(mb, BE, q * Vector3.forward * w0, new Vector3(0.7f, 0.5f, 0.7f), q);
                for (int i = 0; i < 3; i++) { float a = i / 3f, b = (i + 1) / 3f; Poutre(mb, m, q * Vector3.forward * Mathf.Lerp(w0, w1, a) + Vector3.up * H * a, s * Vector3.forward * Mathf.Lerp(w0, w1, b) + Vector3.up * H * b, 0.09f); Poutre(mb, m, q * Vector3.forward * Mathf.Lerp(w0, w1, b) + Vector3.up * H * b, s * Vector3.forward * Mathf.Lerp(w0, w1, b) + Vector3.up * H * b, 0.1f); }
            }
            Tube(mb, m, Vector3.up * H, Vector3.up * (H + 0.16f), R + 0.5f, R + 0.5f, 20, 2f, true); Tube(mb, couleur, Vector3.up * (H + 0.16f), Vector3.up * (H + R * 1.35f), R, R, 26);
            Tube(mb, bois ? BA : couleur, Vector3.up * (H + R * 1.35f), Vector3.up * (H + R * 1.95f), R + 0.12f, 0.1f, 26); Tube(mb, AC, Vector3.zero, Vector3.up * H, 0.12f, 0.12f, 10);
            for (int i = 1; i < 4; i++) Tube(mb, AC, Vector3.up * (H + 0.16f + i * R * 0.32f), Vector3.up * (H + 0.24f + i * R * 0.32f), R + 0.025f, R + 0.025f, 26);
            Fin("Château d'eau", mb, g, p, Quaternion.Euler(0f, 20f, 0f)); footprints.Add(new Rect(p.x - R * 1.4f, p.z - R * 1.4f, R * 2.8f, R * 2.8f));
        }

        /// Éolienne de pompage : la roue tourne vraiment.
        void Eolienne(Vector3 p, float lacet, float H, Transform g)
        {
            var mb = Dessin(); Treillis(mb, AC, Vector3.down * 0.3f, Vector3.up * H, 1.1f, 0.09f);
            B(mb, AC, 0f, H + 0.25f, -0.1f, 0.4f, 0.45f, 1f); Barre(mb, AC, new Vector3(0f, H + 0.25f, -0.4f), new Vector3(0f, H + 0.3f, -2.2f), 0.06f); B(mb, RO, 0f, H + 0.4f, -2.5f, 0.04f, 0.9f, 1.1f);
            Tube(mb, BE, Vector3.down * 0.4f, Vector3.up * 0.5f, 1.5f, 1.5f, 20); Tube(mb, VI, Vector3.up * 0.34f, Vector3.up * 0.36f, 1.4f, 1.4f, 20, 2f, true);
            Quaternion r = Quaternion.Euler(0f, lacet, 0f); Fin("Éolienne de pompage", mb, g, p, r);
            var roue = Dessin(); Tube(roue, AC, Vector3.back * 0.1f, Vector3.forward * 0.15f, 0.16f, 0.16f, 12, 2f, true);
            for (int k = 0; k < 14; k++) { Quaternion q = Quaternion.Euler(0f, 0f, k * 360f / 14f); Bloc(roue, k % 7 == 0 ? RI : TO, q * new Vector3(0f, 1.05f, 0f), new Vector3(0.34f, 1.15f, 0.03f), q * Quaternion.Euler(0f, 32f, 0f)); Barre(roue, AC, q * Vector3.up * 0.1f, q * Vector3.up * 1.6f, 0.03f); }
            GameObject t = Fin("Roue d'éolienne", roue, g, p + r * new Vector3(0f, H + 0.25f, 0.55f), r, false);
            var sp = t.AddComponent<Spin>(); sp.axis = Vector3.forward; sp.speed = 42f;
            footprints.Add(new Rect(p.x - 1.8f, p.z - 1.8f, 3.6f, 3.6f));
        }

        void Radar(Vector3 p, float lacet, Transform g)
        {
            var mb = Dessin(); B(mb, BE, 0f, 0.2f, 0f, 4f, 1f, 4f); B(mb, VE, 0f, 1.7f, 0f, 2.6f, 2f, 3.4f); Tube(mb, AC, Vector3.up * 2.7f, Vector3.up * 5.4f, 0.4f, 0.3f, 16, 2f, true);
            Fin("Socle de radar", mb, g, p, Quaternion.Euler(0f, lacet, 0f));
            var t = Dessin(); B(t, AC, 0f, 0f, 0f, 1f, 0.6f, 0.9f);
            for (int i = 0; i < 11; i++) { float x = -2.8f + i * 0.56f; for (int j = 0; j < 6; j++) { float y0 = j * 0.36f, y1 = y0 + 0.36f; float z(float y) => 0.75f + 0.14f * (y - 1.08f) * (y - 1.08f) + 0.035f * x * x; Fil(t, AC, new Vector3(x, y0, z(y0)), new Vector3(x, y1, z(y1)), 0.05f); if (i < 10) Fil(t, AC, new Vector3(x, y1, z(y1)), new Vector3(x + 0.56f, y1, z(y1) + 0.035f * ((x + 0.56f) * (x + 0.56f) - x * x)), 0.04f); } }
            Barre(t, AC, new Vector3(0f, 0.2f, 0.2f), new Vector3(0f, 0.7f, 2.4f), 0.08f); B(t, BL, 0f, 0.8f, 2.4f, 0.7f, 0.3f, 0.3f);
            GameObject a = Fin("Antenne radar", t, g, p + Vector3.up * 5.6f, Quaternion.identity, false); a.AddComponent<Spin>().speed = 34f;
            Emprise(p, Quaternion.identity, 5f, 5f);
        }

        // ------------------------------------------------------------ bateaux
        static Vector3 Bordage(int i, int j, float dedans, float L, float B_, float H, int N, int M)
        {
            float t = (float)i / N, s = (float)j / M;
            float large = B_ / 2f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Lerp(0.32f, 1f, t))), 0.6f) - dedans, quille = H * (0.42f * Mathf.Pow(t, 5f) + 0.05f * (1f - t)), liston = H * (0.92f + 0.42f * t * t + 0.06f * (1f - t) * (1f - t));
            return new Vector3(Mathf.Max(0f, large) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(s * Mathf.PI / 2f)), 0.55f), Mathf.Lerp(quille + dedans, liston, Mathf.Pow(s, 1.3f)), (t - 0.5f) * L);
        }

        /// Chalutier amarré : `p` au niveau de la mer.
        void Chalutier(Vector3 p, float lacet, int couleur, Transform g, float L = 13.5f)
        {
            var mb = Dessin(); const int N = 18, M = 7; float B_ = L * 0.32f, H = L * 0.19f, pont = H * 0.72f;
            foreach (float c in new[] { -1f, 1f })
                for (int i = 0; i < N; i++)
                    for (int j = 0; j < M; j++)
                        for (int peau = 0; peau < 2; peau++)
                        {
                            Vector3 S(int ii, int jj) { Vector3 v = Bordage(ii, jj, peau * 0.09f, L, B_, H, N, M); v.x *= c; return v; }
                            Vector3 a = S(i, j), b = S(i + 1, j), d = S(i, j + 1), e = S(i + 1, j + 1), n = Vector3.Cross(b - a, d - a) + Vector3.Cross(d - e, b - e);
                            if (n.sqrMagnitude < 1e-9f) continue;
                            n.Normalize(); if ((Vector3.Dot(n, new Vector3(c, -0.35f, 0f)) > 0f) == (peau == 1)) n = -n;
                            Vector2 U(Vector3 v) => new Vector2(v.z, v.y) / 2f;
                            mb.Quad(j < 3 ? RO : couleur, a, b, e, d, n, U(a), U(b), U(e), U(d));
                        }
            for (int i = 0; i < N; i++)     // pont, liston, lisse de pavois
            {
                float Lx(int k) { for (int j = 0; j < M; j++) if (Bordage(k, j + 1, 0.05f, L, B_, H, N, M).y > pont) return Bordage(k, j + 1, 0.05f, L, B_, H, N, M).x; return Bordage(k, M, 0.05f, L, B_, H, N, M).x; }
                float xa = Lx(i), xb = Lx(i + 1), za = (i / (float)N - 0.5f) * L, zb = ((i + 1f) / N - 0.5f) * L;
                mb.Quad(BO, new Vector3(-xa, pont, za), new Vector3(xa, pont, za), new Vector3(xb, pont, zb), new Vector3(-xb, pont, zb), Vector3.up, new Vector2(-xa, za) / 2f, new Vector2(xa, za) / 2f, new Vector2(xb, zb) / 2f, new Vector2(-xb, zb) / 2f);
                foreach (float c in new[] { -1f, 1f }) { Vector3 a = Bordage(i, M, 0.04f, L, B_, H, N, M), b = Bordage(i + 1, M, 0.04f, L, B_, H, N, M); a.x *= c; b.x *= c; Barre(mb, BL, a, b, 0.14f); }
            }
            { Vector3 a = Bordage(0, M, 0f, L, B_, H, N, M); B(mb, couleur, 0f, a.y * 0.55f, -L / 2f + 0.03f, a.x * 1.9f, a.y * 0.9f, 0.1f); }
            // timonerie vitrée, cheminée, mât, portique de chalut, treuil, panneaux
            float zc = L * 0.16f, hc = 2.15f;
            B(mb, BL, 0f, pont + 0.6f, zc, B_ * 0.56f, 1.2f, L * 0.2f); B(mb, VI, 0f, pont + 1.5f, zc, B_ * 0.545f, 0.65f, L * 0.195f); B(mb, BL, 0f, pont + hc - 0.2f, zc, B_ * 0.56f, 0.25f, L * 0.2f); B(mb, couleur, 0f, pont + hc, zc + 0.1f, B_ * 0.66f, 0.1f, L * 0.24f);
            for (int k = 0; k < 4; k++) foreach (float c in new[] { -1f, 1f }) B(mb, BL, c * B_ * 0.275f, pont + 1.5f, zc - L * 0.1f + k * L * 0.0667f, 0.08f, 0.7f, 0.1f);
            Tube(mb, NO, new Vector3(0f, pont + 1f, zc - L * 0.14f), new Vector3(0f, pont + 3.1f, zc - L * 0.14f), 0.16f, 0.16f, 12, 2f, true);
            Vector3 pm = new Vector3(0f, pont, zc - L * 0.2f), tm = pm + Vector3.up * 5.4f; Tube(mb, BL, pm, tm, 0.1f, 0.06f, 10);
            foreach (float c in new[] { -1f, 1f }) { Vector3 b = new Vector3(c * B_ * 0.36f, pont, -L * 0.4f), h = new Vector3(c * B_ * 0.24f, pont + 3.3f, -L * 0.42f); Barre(mb, JA, b, h, 0.14f); Fil(mb, NO, tm, h, 0.03f); Fil(mb, NO, tm, new Vector3(c * B_ * 0.45f, H * 1.05f, zc - L * 0.2f), 0.025f); Bloc(mb, RI, new Vector3(c * B_ * 0.42f, pont + 0.75f, -L * 0.33f), new Vector3(0.08f, 1.1f, 1.7f), Quaternion.Euler(0f, 0f, c * 8f)); }
            Barre(mb, JA, new Vector3(-B_ * 0.26f, pont + 3.3f, -L * 0.42f), new Vector3(B_ * 0.26f, pont + 3.3f, -L * 0.42f), 0.16f); Fil(mb, NO, tm, new Vector3(0f, H * 1.32f, L * 0.48f), 0.03f);
            Tube(mb, RI, new Vector3(-0.8f, pont + 0.55f, -L * 0.12f), new Vector3(0.8f, pont + 0.55f, -L * 0.12f), 0.42f, 0.42f, 18, 2f, true); foreach (float c in new[] { -0.85f, 0.85f }) B(mb, AC, c, pont + 0.4f, -L * 0.12f, 0.1f, 0.9f, 0.9f);
            for (int k = 0; k < 7; k++) Corps(mb, k % 2 == 0 ? RO : JA, Boule(new Vector3(-1.2f + 0.4f * k, pont + 0.2f, -L * 0.24f + 0.12f * (k % 3)), 0.2f), 10);
            Fin("Chalutier", mb, g, p + Vector3.down * H * 0.42f, Quaternion.Euler(0f, lacet, 2f * ((couleur % 3) - 1)));
        }

        static (Vector3, float, float)[] Boule(Vector3 c, float r)
        {
            var s = new (Vector3, float, float)[7];
            for (int i = 0; i < 7; i++) { float a = (i / 6f - 0.5f) * Mathf.PI, k = Mathf.Max(0.004f, Mathf.Cos(a) * r); s[i] = (c + Vector3.forward * Mathf.Sin(a) * r, k, k); }
            return s;
        }

        /// Barque à flot, posée d'aplomb sur la mer.
        void BarqueAFlot(Vector3 p, float lacet, int couleur, Transform g) => Barque(new Vector3(p.x, -0.2f, p.z), Quaternion.Euler(0f, lacet, 1.5f), couleur, g);

        // ------------------------------------------------------------ pontons
        /// Ponton sur pieux de a à b (monde), dessus à la hauteur y.
        void Ponton(Vector3 a, Vector3 b, float large, float y, Transform g, bool gardeCorps = false)
        {
            a.y = b.y = 0f; Vector3 d = (b - a).normalized; float L = (b - a).magnitude; Quaternion r = Quaternion.LookRotation(d); var mb = Dessin(); int n = Mathf.Max(1, Mathf.RoundToInt(L / 0.24f));
            for (int k = 0; k < n; k++) { float j = Mathf.Sin(k * 12.9f) * 0.5f; Planche(mb, BO, new Vector3(j * 0.07f, y - 0.03f, L * (k + 0.5f) / n), new Vector3(large + 0.08f * j, 0.055f, L / n - 0.018f), Quaternion.Euler(0f, j * 1.2f, j * 0.5f), 1.7f); }
            foreach (float s in new[] { -1f, 0f, 1f }) BP(mb, BO, s * (large / 2f - 0.2f), y - 0.15f, L / 2f, 0.14f, 0.2f, L);
            int t = Mathf.Max(1, Mathf.RoundToInt(L / 3f));
            for (int k = 0; k <= t; k++)
            {
                float z = Mathf.Clamp(L * k / t, 0.15f, L - 0.15f); BP(mb, BO, 0f, y - 0.32f, z, large + 0.3f, 0.18f, 0.18f);
                foreach (float s in new[] { -1f, 1f })
                {
                    float x = s * (large / 2f + 0.02f); Vector3 w = a + r * new Vector3(x, 0f, z); float fond = HeightAt(w.x, w.z) - 0.5f; bool haut = (k + (s > 0f ? 0 : 1)) % 2 == 0;
                    if (fond < y - 0.3f) Tube(mb, BO, new Vector3(x + s * 0.08f, fond, z), new Vector3(x, y + (haut ? 0.75f : -0.05f), z), 0.14f, 0.12f, 9, 1.6f, true);
                    if (fond < y - 2f && k < t) Poutre(mb, BO, new Vector3(x, y - 0.4f, z), new Vector3(x, Mathf.Max(fond + 0.6f, y - 2.4f), z + L / t), 0.08f);
                    if (gardeCorps && k < t) { Poutre(mb, BO, new Vector3(x, y + 0.7f, z), new Vector3(x, y + 0.7f, z + L / t), 0.06f); Poutre(mb, BO, new Vector3(x, y - 0.05f, z), new Vector3(x, y + 0.75f, z), 0.08f); }
                }
            }
            Fin("Ponton", mb, g, a, r); Emprise((a + b) / 2f, r, large, L);
        }

        /// Plate-forme carrée sur pieux ; `ouvert` = côté laissé sans garde-corps (0 = +z, 1 = +x, 2 = -z, 3 = -x).
        void Plateforme(Vector3 c, float l, float p, float y, int ouvert, Transform g)
        {
            var mb = Dessin(); c.y = 0f; int n = Mathf.RoundToInt(p / 0.24f);
            for (int k = 0; k < n; k++) { float j = Mathf.Sin(k * 7.7f) * 0.5f; Planche(mb, BO, new Vector3(j * 0.06f, y - 0.03f, p * ((k + 0.5f) / n - 0.5f)), new Vector3(l + 0.08f * j, 0.055f, p / n - 0.016f), Quaternion.Euler(0f, 0f, j * 0.4f), 1.7f); }
            int nx = Mathf.Max(1, Mathf.RoundToInt(l / 2.8f)), nz = Mathf.Max(1, Mathf.RoundToInt(p / 2.8f));
            for (int i = 0; i <= nx; i++) BP(mb, BO, (i / (float)nx - 0.5f) * (l - 0.3f), y - 0.17f, 0f, 0.16f, 0.22f, p);
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= nz; j++)
                {
                    float x = (i / (float)nx - 0.5f) * (l - 0.3f), z = (j / (float)nz - 0.5f) * (p - 0.3f), fond = HeightAt(c.x + x, c.z + z) - 0.5f;
                    if (fond < y - 0.4f) Tube(mb, BO, new Vector3(x, fond, z), new Vector3(x, y - 0.1f, z), 0.17f, 0.14f, 9, 1.6f);
                    if (i < nx && (j == 0 || j == nz) && fond < y - 1.6f) { float x2 = ((i + 1) / (float)nx - 0.5f) * (l - 0.3f); Poutre(mb, BO, new Vector3(x, y - 0.4f, z), new Vector3(x2, y - 1.9f, z), 0.09f); Poutre(mb, BO, new Vector3(x2, y - 0.4f, z), new Vector3(x, y - 1.9f, z), 0.09f); }
                }
            for (int c4 = 0; c4 < 4; c4++)
            {
                if (c4 == ouvert) continue;
                Quaternion q = Quaternion.Euler(0f, c4 * 90f, 0f); float lg = c4 % 2 == 0 ? l : p, pr = c4 % 2 == 0 ? p : l; int m = Mathf.RoundToInt(lg / 1.4f);
                for (int k = 0; k <= m; k++) Planche(mb, BO, q * new Vector3((k / (float)m - 0.5f) * (lg - 0.1f), y + 0.45f, pr / 2f - 0.06f), new Vector3(0.09f, 1f, 0.09f), q);
                foreach (float h in new[] { 0.5f, 0.94f }) Planche(mb, BO, q * new Vector3(0f, y + h, pr / 2f - 0.06f), new Vector3(lg, 0.09f, 0.05f), q);
            }
            Fin("Plate-forme sur pilotis", mb, g, c, Quaternion.identity); Emprise(c, Quaternion.identity, l, p);
        }

        // ------------------------------------------------------------ pêche
        /// Filet qui sèche sur trois perches, flotteurs en haut.
        void SechoirFilets(Vector3 p, float lacet, Transform g)
        {
            var mb = Dessin(); const float L = 5.2f, H = 2.1f; const int X = 26, Y = 9;
            foreach (float x in new[] { -L / 2f, 0f, L / 2f }) Tube(mb, BO, new Vector3(x, -0.4f, 0f), new Vector3(x + 0.05f, H + 0.25f, 0f), 0.07f, 0.05f, 8, 2f, true);
            Poutre(mb, BO, new Vector3(-L / 2f, H, 0f), new Vector3(L / 2f, H, 0f), 0.07f);
            Vector3 P(int i, int j) { float u = i / (float)X, v = j / (float)Y; return new Vector3((u - 0.5f) * L * (1f - 0.06f * v), H - v * (1.55f + 0.25f * Mathf.Sin(u * 9f)), 0.12f + 0.16f * v * Mathf.Sin(u * 14f + 1f) + 0.35f * v * v); }
            for (int i = 0; i <= X; i++) for (int j = 0; j <= Y; j++) { if (i < X && j < Y) { Fil(mb, i % 9 < 5 ? VE : NO, P(i, j), P(i + 1, j + 1), 0.011f); Fil(mb, i % 9 < 5 ? VE : NO, P(i + 1, j), P(i, j + 1), 0.011f); } if (j == 0 && i % 3 == 0) Corps(mb, i % 2 == 0 ? RO : BL, Boule(P(i, 0) + Vector3.up * 0.03f, 0.085f), 8); }
            Fin("Filets qui sèchent", mb, g, p, Quaternion.Euler(0f, lacet, 0f), false); Emprise(p, Quaternion.Euler(0f, lacet, 0f), L, 1f);
        }

        void SechoirPoissons(Vector3 p, float lacet, Transform g)
        {
            var mb = Dessin(); Quaternion r = Quaternion.Euler(0f, lacet, 0f);
            foreach (float x in new[] { -1.6f, 1.6f }) { Poutre(mb, BO, new Vector3(x, -0.2f, -0.7f), new Vector3(x, 2.1f, 0.1f), 0.08f); Poutre(mb, BO, new Vector3(x, -0.2f, 0.7f), new Vector3(x, 2.1f, -0.1f), 0.08f); }
            foreach (float y in new[] { 1.05f, 1.55f, 1.98f }) Poutre(mb, BO, new Vector3(-1.75f, y, 0f), new Vector3(1.75f, y, 0f), 0.05f);
            for (int e = 0; e < 3; e++) for (int k = 0; k < 9; k++) { Vector3 c = new Vector3(-1.4f + k * 0.35f, new[] { 0.98f, 1.48f, 1.91f }[e], 0f); Corps(mb, AC, new[] { (new Vector3(c.x, c.y - 0.16f, -0.02f), 0.004f, 0.004f), (new Vector3(c.x, c.y - 0.16f, 0f), 0.02f, 0.15f), (new Vector3(c.x, c.y - 0.16f, 0.02f), 0.004f, 0.004f) }, 8); }
            Fin("Séchoir à poissons", mb, g, p, r); Emprise(p, r, 3.6f, 1.6f);
        }

        void Casiers(Vector3 p, float lacet, int n, Transform g)
        {
            var mb = Dessin();
            for (int k = 0; k < n; k++)
            {
                Vector3 c = new Vector3((k % 3) * 0.78f - 0.78f, (k / 3) * 0.44f, (k / 3) * 0.05f);
                BP(mb, BO, c.x, c.y + 0.04f, c.z, 0.7f, 0.05f, 0.95f);
                for (int i = 0; i < 4; i++) { float z = c.z - 0.45f + i * 0.3f; for (int j = 0; j < 6; j++) { float a = j * Mathf.PI / 6f, b = (j + 1) * Mathf.PI / 6f; Poutre(mb, BO, new Vector3(c.x - Mathf.Cos(a) * 0.33f, c.y + 0.05f + Mathf.Sin(a) * 0.36f, z), new Vector3(c.x - Mathf.Cos(b) * 0.33f, c.y + 0.05f + Mathf.Sin(b) * 0.36f, z), 0.028f); } }
                for (int j = 1; j < 12; j++) { float a = j * Mathf.PI / 12f; Vector3 q = new Vector3(c.x - Mathf.Cos(a) * 0.335f, c.y + 0.05f + Mathf.Sin(a) * 0.365f, c.z); Fil(mb, j % 3 == 0 ? BO : VE, q + Vector3.back * 0.46f, q + Vector3.forward * 0.46f, j % 3 == 0 ? 0.03f : 0.012f); }
            }
            Fin("Casiers à homards", mb, g, p, Quaternion.Euler(0f, lacet, 0f)); Emprise(p, Quaternion.Euler(0f, lacet, 0f), 2.4f, 1f);
        }

        // ------------------------------------------------------------ charpentes ouvertes
        /// Halle : poteaux, fermes et toit à deux pans, ouverte sur les côtés.
        void Halle(Vector3 sol, float lacet, float L, float P, float h, int toit, Transform g, bool dalle = true)
        {
            var mb = Dessin(); int n = Mathf.Max(1, Mathf.RoundToInt(P / 3.4f)); float f = h + L * 0.3f, deb = 0.6f; Vector3 A(float s, float z) => new Vector3(s * (L / 2f + deb), h - deb * 0.6f, z); Vector3 F(float z) => new Vector3(0f, f, z);
            for (int k = 0; k <= n; k++)
            {
                float z = P * (k / (float)n - 0.5f); Poutre(mb, BO, new Vector3(-L / 2f, h, z), new Vector3(L / 2f, h, z), 0.2f); Poutre(mb, BO, new Vector3(0f, h, z), F(z) + Vector3.down * 0.12f, 0.16f);
                foreach (float s in new[] { -1f, 1f }) { BP(mb, BO, s * L / 2f, h / 2f - 0.15f, z, 0.24f, h + 0.3f, 0.24f); B(mb, BE, s * L / 2f, 0.12f, z, 0.46f, 0.5f, 0.46f); Poutre(mb, BO, new Vector3(s * L / 2f, h, z), F(z) + Vector3.down * 0.12f, 0.17f); Poutre(mb, BO, new Vector3(s * L / 2f, h - 1f, z), new Vector3(s * (L / 2f - 0.9f), h - 0.05f, z), 0.12f); if (k < n) { float z2 = P * ((k + 1f) / n - 0.5f); Poutre(mb, BO, new Vector3(s * L / 2f, h - 0.05f, z), new Vector3(s * L / 2f, h - 0.05f, z2), 0.18f); } }
            }
            foreach (float s in new[] { -1f, 1f })
            {
                float z0 = -P / 2f - 0.6f, z1 = P / 2f + 0.6f; Vector3 a = A(s, z0), b = A(s, z1), c = F(z1), d = F(z0), nn = Vector3.Cross(b - a, d - a).normalized; if (nn.y < 0f) nn = -nn; float w = (d - a).magnitude;
                mb.Quad(toit, a + nn * 0.09f, b + nn * 0.09f, c + nn * 0.09f, d + nn * 0.09f, nn, new Vector2(z0, 0f) / 2f, new Vector2(z1, 0f) / 2f, new Vector2(z1, w) / 2f, new Vector2(z0, w) / 2f); mb.Quad(BO, a, b, c, d, -nn, new Vector2(z0, 0f) / 2f, new Vector2(z1, 0f) / 2f, new Vector2(z1, w) / 2f, new Vector2(z0, w) / 2f);
                Poutre(mb, BO, a, b, 0.16f); Poutre(mb, BO, a, d, 0.16f); Poutre(mb, BO, b, c, 0.16f);
            }
            if (dalle) B(mb, BE, 0f, -0.32f, 0f, L + 0.8f, 0.8f, P + 0.8f, 4f);
            Quaternion r = Quaternion.Euler(0f, lacet, 0f); Fin("Halle", mb, g, sol, r); if (dalle) dalles.Add((sol + Vector3.up * 0.08f, r, L, P));
            Emprise(sol, r, L, P); Eclairer(sol + Vector3.up * (h - 0.4f), 1100f, 14f, g);
        }

        /// Étal de marché : tréteaux, bâche rayée, caisses.
        void Etal(Vector3 p, float lacet, int couleur, Transform g)
        {
            var mb = Dessin(); BP(mb, BO, 0f, 0.86f, 0f, 2.4f, 0.06f, 1f); foreach (float x in new[] { -1f, 1f }) { Poutre(mb, BO, new Vector3(x, 0f, -0.42f), new Vector3(x, 0.84f, 0.1f), 0.06f); Poutre(mb, BO, new Vector3(x, 0f, 0.42f), new Vector3(x, 0.84f, -0.1f), 0.06f); foreach (float z in new[] { -0.62f, 0.62f }) Tube(mb, AC, new Vector3(x * 1.2f, 0f, z), new Vector3(x * 1.2f, z < 0f ? 2.05f : 2.45f, z), 0.025f, 0.025f, 8); }
            for (int k = 0; k < 8; k++) { float x = -1.3f + k * 0.325f + 0.1625f; Bloc(mb, k % 2 == 0 ? couleur : BL, new Vector3(x, 2.24f, 0f), new Vector3(0.325f, 0.025f, 1.75f), Quaternion.Euler(-16f, 0f, 0f)); Bloc(mb, k % 2 == 0 ? couleur : BL, new Vector3(x, 1.9f, -0.84f), new Vector3(0.325f, 0.22f, 0.02f), Quaternion.identity); }
            Quaternion r = Quaternion.Euler(0f, lacet, 0f); Fin("Étal", mb, g, p, r); Emprise(p, r, 2.8f, 1.8f);
            string[] ids = { "wicker_basket_01", "plastic_crate_01", "wooden_bucket_01" };
            for (int k = 0; k < 3; k++) PropLibrary.Spawn(ids[(k + couleur) % 3], p + r * new Vector3(-0.8f + 0.8f * k, 0.89f, 0f), lacet + k * 20f, 0.45f, g, false, false, Hide);
        }

        /// Serre : arceaux et vitrage, rangs de culture.
        void Serre(Vector3 sol, float lacet, float L, float P, Transform g)
        {
            var mb = Dessin(); var verre = new MeshBuilder(1); const int N = 8; Vector3 A(int i, float z) { float t = i * Mathf.PI / N; return new Vector3(-Mathf.Cos(t) * L / 2f, Mathf.Sin(t) * L * 0.44f + 0.25f, z); } int n = Mathf.RoundToInt(P / 2f);
            for (int k = 0; k <= n; k++) { float z = P * (k / (float)n - 0.5f); for (int i = 0; i < N; i++) { Barre(mb, BL, A(i, z), A(i + 1, z), 0.05f); if (k == n || (k * 7 + i * 3) % 11 == 0) continue; Vector3 a = A(i, z), b = A(i + 1, z), c = A(i + 1, z + P / n), d = A(i, z + P / n); verre.Quad(0, a, b, c, d, new Vector3(a.x + b.x, a.y + b.y, 0f).normalized); } }
            for (int i = 0; i <= N; i += 2) Barre(mb, BL, A(i, -P / 2f), A(i, P / 2f), 0.045f);
            foreach (float s in new[] { -1f, 1f }) B(mb, BE, s * L / 2f, 0.05f, 0f, 0.2f, 0.7f, P);
            for (int k = 0; k < 3; k++) { float x = (k - 1) * L * 0.3f; BP(mb, BO, x, 0.2f, 0f, L * 0.18f, 0.4f, P - 1.2f); B(mb, TE, x, 0.4f, 0f, L * 0.18f - 0.1f, 0.06f, P - 1.3f); }
            Quaternion r = Quaternion.Euler(0f, lacet, 0f); Fin("Serre", mb, g, sol, r); Forme("Vitrage de serre", verre, g, sol, r, new[] { mVerre }); Emprise(sol, r, L, P);
            for (int k = 0; k < 3; k++) for (float z = -P / 2f + 1.2f; z < P / 2f - 1f; z += 1.1f) if ((int)(z * 3 + k) % 4 != 0) PropLibrary.Spawn("weed_plant_02", sol + r * new Vector3((k - 1) * L * 0.3f, 0.42f, z), z * 90f, 0.5f, g, false, false, Hide);
        }

        /// Champ labouré : sillons au relief du terrain.
        void Champ(Vector3 c, float lacet, float L, float P, bool chaume, Transform g)
        {
            var mb = Dessin(); Quaternion r = Quaternion.Euler(0f, lacet, 0f); int n = Mathf.RoundToInt(L / 0.75f), m = Mathf.Max(2, Mathf.RoundToInt(P / 2f)); float Y(float x, float z) { Vector3 w = c + r * new Vector3(x, 0f, z); return HeightAt(w.x, w.z) - c.y; }
            for (int i = 0; i < n; i++)
            {
                float x = (i + 0.5f) / n * L - L / 2f;
                for (int k = 0; k < m; k++)
                {
                    float za = P * (k / (float)m - 0.5f), zb = P * ((k + 1f) / m - 0.5f), ha = 0.17f + 0.05f * Mathf.Sin(i * 3f + k), hb = 0.17f + 0.05f * Mathf.Sin(i * 3f + k + 1);
                    Vector3 a0 = new Vector3(x - 0.36f, Y(x, za) - 0.05f, za), a1 = new Vector3(x, Y(x, za) + ha, za), a2 = new Vector3(x + 0.36f, Y(x, za) - 0.05f, za), b0 = new Vector3(x - 0.36f, Y(x, zb) - 0.05f, zb), b1 = new Vector3(x, Y(x, zb) + hb, zb), b2 = new Vector3(x + 0.36f, Y(x, zb) - 0.05f, zb);
                    Vector3 ng = new Vector3(-0.6f, 0.8f, 0f), nd = new Vector3(0.6f, 0.8f, 0f); Lisse(mb, TE, a0, a1, b1, b0, ng, Vector3.up, Vector3.up, ng, new Vector2(0f, za) / 2f, new Vector2(0.4f, za) / 2f, new Vector2(0.4f, zb) / 2f, new Vector2(0f, zb) / 2f); Lisse(mb, TE, a1, a2, b2, b1, Vector3.up, nd, nd, Vector3.up, new Vector2(0.4f, za) / 2f, new Vector2(0.8f, za) / 2f, new Vector2(0.8f, zb) / 2f, new Vector2(0.4f, zb) / 2f);
                    if (chaume) for (int q = 0; q < 5; q++) { float z = Mathf.Lerp(za, zb, (q + 0.5f) / 5f), h = 0.55f + 0.3f * Mathf.Abs(Mathf.Sin(i * 5.1f + k * 3.3f + q)); Vector3 b = new Vector3(x + 0.08f * Mathf.Sin(q * 9f + i), Y(x, z) + 0.12f, z); Fil(mb, PA, b, b + new Vector3(0.12f * Mathf.Sin(i + q * 2f), h, 0.1f * Mathf.Cos(k + q)), 0.05f); }
                }
            }
            Fin(chaume ? "Champ de chaume" : "Champ labouré", mb, g, c, r, false); Emprise(c, r, L, P);
        }

        void BotteRonde(Vector3 p, float lacet, Transform g)
        {
            var mb = Dessin(); Tube(mb, PA, new Vector3(-0.65f, 0.72f, 0f), new Vector3(0.65f, 0.72f, 0f), 0.75f, 0.75f, 22, 1.2f, true); foreach (float x in new[] { -0.3f, 0f, 0.3f }) Tube(mb, NO, new Vector3(x - 0.012f, 0.72f, 0f), new Vector3(x + 0.012f, 0.72f, 0f), 0.756f, 0.756f, 22);
            Fin("Botte ronde", mb, g, p, Quaternion.Euler(0f, lacet, 0f)); footprints.Add(new Rect(p.x - 0.9f, p.z - 0.9f, 1.8f, 1.8f));
        }

        /// Portique d'entrée : deux troncs, traverse et enseigne pendue.
        void Arche(Vector3 p, float lacet, string cle, float l, Transform g)
        {
            var mb = Dessin(); foreach (float s in new[] { -1f, 1f }) { Tube(mb, BO, new Vector3(s * l / 2f, -0.5f, 0f), new Vector3(s * l / 2f, 5f, 0f), 0.24f, 0.19f, 12, 2f, true); Poutre(mb, BO, new Vector3(s * l / 2f, 3.5f, 0f), new Vector3(s * (l / 2f - 1.1f), 4.55f, 0f), 0.16f); }
            Tube(mb, BO, new Vector3(-l / 2f - 0.8f, 4.7f, 0f), new Vector3(l / 2f + 0.8f, 4.7f, 0f), 0.2f, 0.18f, 12, 2f, true); foreach (float s in new[] { -0.3f, 0.3f }) Fil(mb, NO, new Vector3(s * l * 0.8f, 4.5f, 0f), new Vector3(s * l * 0.8f, 4.05f, 0f), 0.03f);
            Fin("Arche d'entrée", mb, g, p, Quaternion.Euler(0f, lacet, 0f)); Enseigne(cle, p + Vector3.up * 3.7f, lacet, Mathf.Min(l * 0.72f, 5.4f), g);
        }

        // ------------------------------------------------------------ mobilier de ville
        void Fontaine(Vector3 p, Transform g)
        {
            var mb = Dessin(); Tube(mb, BE, Vector3.down * 0.3f, Vector3.up * 0.55f, 2.9f, 2.9f, 28); Tube(mb, BE, Vector3.up * 0.55f, Vector3.up * 0.56f, 2.95f, 2.95f, 28); Tube(mb, BE, Vector3.up * 0.55f, Vector3.up * 0.05f, 2.55f, 2.5f, 28);
            for (int k = 0; k < 28; k++) { Quaternion q = Quaternion.Euler(0f, k * 360f / 28f, 0f); Bloc(mb, BE, q * new Vector3(0f, 0.6f, 2.72f), new Vector3(0.63f, 0.12f, 0.46f), q); }
            Tube(mb, VI, Vector3.up * 0.3f, Vector3.up * 0.32f, 2.55f, 2.55f, 28, 2f, true); Tube(mb, BE, Vector3.zero, Vector3.up * 1.7f, 0.42f, 0.26f, 16); Tube(mb, BE, Vector3.up * 1.6f, Vector3.up * 1.95f, 0.3f, 1.15f, 24); Tube(mb, BE, Vector3.up * 1.95f, Vector3.up * 2.05f, 1.2f, 1.2f, 24, 2f, true); Tube(mb, BE, Vector3.up * 2f, Vector3.up * 2.9f, 0.22f, 0.14f, 14); Corps(mb, BE, Boule(Vector3.up * 3.05f, 0.26f), 14);
            Fin("Fontaine", mb, g, p, Quaternion.identity); footprints.Add(new Rect(p.x - 3f, p.z - 3f, 6f, 6f));
        }

        void Puits(Vector3 p, Transform g)
        {
            var mb = Dessin(); Tube(mb, BE, Vector3.down * 0.3f, Vector3.up * 0.85f, 0.95f, 0.92f, 20, 1.3f); Tube(mb, BE, Vector3.up * 0.85f, Vector3.up * 0.3f, 0.7f, 0.7f, 20, 1.3f); for (int k = 0; k < 14; k++) { Quaternion q = Quaternion.Euler(0f, k * 360f / 14f, 0f); Bloc(mb, BE, q * new Vector3(0f, 0.89f, 0.81f), new Vector3(0.38f, 0.12f, 0.34f), q); } Tube(mb, NO, Vector3.up * 0.31f, Vector3.up * 0.33f, 0.7f, 0.7f, 20, 2f, true);
            foreach (float s in new[] { -1f, 1f }) { BP(mb, BO, s * 0.98f, 1.3f, 0f, 0.14f, 2.2f, 0.14f); Bloc(mb, BA, new Vector3(0f, 2.5f, s * 0.46f), new Vector3(2.5f, 0.06f, 1.15f), Quaternion.Euler(s * 36f, 0f, 0f), 1.5f); }
            Tube(mb, BO, new Vector3(-1f, 1.75f, 0f), new Vector3(1.15f, 1.75f, 0f), 0.1f, 0.1f, 10, 2f, true); Fil(mb, TL, new Vector3(0f, 1.7f, 0f), new Vector3(0f, 1.05f, 0f), 0.03f); Tube(mb, BO, new Vector3(0f, 0.75f, 0f), new Vector3(0f, 1.05f, 0f), 0.13f, 0.16f, 12, 2f, true);
            Fin("Puits", mb, g, p, Quaternion.Euler(0f, 25f, 0f)); footprints.Add(new Rect(p.x - 1.4f, p.z - 1.4f, 2.8f, 2.8f));
        }

        /// Marquise de boutique : toile rayée tendue devant la vitrine. `p` = pied du mur, au milieu de la façade.
        void Marquise(Vector3 p, float dehors, float l, int couleur, Transform g)
        {
            var mb = Dessin(); int n = Mathf.RoundToInt(l / 0.42f); for (int k = 0; k < n; k++) { float x = -l / 2f + l * (k + 0.5f) / n; int c = k % 2 == 0 ? couleur : BL; Bloc(mb, c, new Vector3(x, 2.78f, 0.62f), new Vector3(l / n, 0.03f, 1.36f), Quaternion.Euler(20f, 0f, 0f)); Bloc(mb, c, new Vector3(x, 2.44f, 1.25f), new Vector3(l / n, 0.24f, 0.02f), Quaternion.identity); }
            foreach (float s in new[] { -1f, 1f }) Barre(mb, AC, new Vector3(s * l * 0.48f, 2.25f, 0f), new Vector3(s * l * 0.48f, 2.56f, 1.24f), 0.03f);
            Fin("Marquise", mb, g, p, Quaternion.Euler(0f, dehors, 0f), false);
        }

        /// Balcons de fer forgé sur une façade d'immeuble.
        void Balcons(Vector3 p, float dehors, float l, float h, Transform g)
        {
            var mb = Dessin(); int cols = Mathf.Max(1, Mathf.RoundToInt(l / 4.6f)); for (float y = 3.55f; y < h - 2.4f; y += 3.3f) for (int k = 0; k < cols; k++) { float x = l * ((k + 0.5f) / cols - 0.5f); if (!MurDebout(p + Quaternion.Euler(0f, dehors, 0f) * new Vector3(x, y + 1f, 0f), 1.25f)) continue; B(mb, BE, x, y, 0.5f, 2.5f, 0.14f, 1.05f); B(mb, AC, x, y + 1f, 0.98f, 2.5f, 0.05f, 0.05f); foreach (float s in new[] { -1f, 1f }) B(mb, AC, x + s * 1.23f, y + 1f, 0.5f, 0.05f, 0.05f, 1f); for (int i = 0; i <= 14; i++) B(mb, AC, x - 1.23f + i * 2.46f / 14f, y + 0.52f, 0.98f, 0.022f, 0.95f, 0.022f); }
            if (mb.V.Count > 0) Fin("Balcons", mb, g, p, Quaternion.Euler(0f, dehors, 0f));
        }
    }
}
