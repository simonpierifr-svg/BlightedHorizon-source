using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
    /// <summary>
    /// Chéneaux, descentes et eau qui en sort : jets au pied des murs, chéneaux crevés qui débordent, gouttes des stores, de l'auvent et des balcons.
    /// Rien n'est posé sans un mur derrière (lancers de rayon) : un immeuble en ruine ne garde qu'un bout de tuyau.
    /// </summary>
    public sealed class Gouttieres : IElementRue
    {
        // ------------------------------------------------------------ réglages
        const float RayonCheneau = 0.075f, RayonTuyau = 0.05f;
        const float RetraitDescente = 0.35f;        // axe du tuyau au bord de la façade
        const float SurTrottoir = 0.028f, SurBordure = 0.046f;  // nappe d'eau au-dessus des dalles (0,151) et de la bordure (0,168) de TrottoirsMouilles
        const float DemiAppui = 0.12f;              // demi-largeur de mur exigée derrière une pièce
        const int GouttesMax = 490;
        const float GouttesPortee = 24f;            // mètres autour de la caméra
        const float GouttesParMetre = 9f;           // par seconde, sous l'orage
        const float SeuilMouille = 0.3f;            // en dessous, plus rien ne goutte
        const float EclatJour = 0.75f, EclatNuit = 0.2f;    // gouttes (matière sans éclairage)
        const int RideauxMax = 3;
        static readonly Color Zinc = new Color(1f, 1f, 1f), Fonte = new Color(0.16f, 0.165f, 0.17f);

        /// Profondeur des bâtiments (Lieux.Harlow) : elle sert à retrouver le niveau de leur dalle.
        static float Profondeur(string nom)
        {
            switch (nom)
            {
                case "cafe": case "banque": case "gendarmerie": return 11f;
                case "immeuble_no": case "hotel": case "immeuble_se": return 12f;
                case "mairie": case "garage": case "pompiers": return 13f;
                case "cinema": return 17f;
                default: return 10f;
            }
        }

        // chéneaux qui débordent, par préférence : (façade, écart au milieu, largeur) ; hors de l'enseigne, de la porte et du store
        static readonly (string nom, float dx, float l)[] Rideaux = { ("banque", 4.15f, 1.3f), ("garage", 6f, 2f), ("pompiers", -6f, 2f), ("gendarmerie", -4.5f, 1.3f), ("poste", 4.15f, 1.3f) };
        // boutiques à store de toile (Lieux.Harlow : largeur 0,8 fois la façade)
        static readonly string[] Stores = { "boulangerie", "cafe", "hotel", "epicerie", "pharmacie" };
        // descentes rompues à hauteur d'homme
        static readonly string[] Rompues = { "boulangerie", "hotel", "cinema" };

        /// Points du sol frappés par les jets des descentes, en coordonnées du plan (rempli par Construire, pour les éclaboussures et les sons).
        public static readonly List<Vector3> Pieds = new List<Vector3>();

        // ------------------------------------------------------------ relevé et dessin (sans appel au moteur : essayable à part)
        public enum Toit { Terrasse, Egout, Pignon }

        /// Ce que les lancers de rayon ont trouvé sur une façade.
        public sealed class Releve
        {
            public float y0, haut, pente; public Toit toit;
            public bool cheneau, tole;
            public float murG, murD;            // hauteur de mur continue derrière chaque descente (0 = rien)
            public bool ancienG, ancienD;       // descente du jeu déjà là
            public float rideau, rideauL;       // écart et largeur du débordement (largeur 0 = aucun)
        }

        public struct Ligne { public Vector3 a, b; public float sol, debit, acc; public int points; public bool eclats; }

        /// Rubans d'eau : position, (mètres, secondes), temps de chute, enveloppe.
        public sealed class Eau
        {
            public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Vector2> U = new List<Vector2>(), W = new List<Vector2>();
            public readonly List<Color32> C = new List<Color32>(); public readonly List<int> T = new List<int>();
            public void Point(Vector3 p, float u, float t, float chute, float a) { V.Add(p); U.Add(new Vector2(u, t)); W.Add(new Vector2(chute, 0f)); C.Add(new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f))); }
            public void Grille(int debut, int rangs, int cols)
            {
                for (int i = 0; i + 1 < rangs; i++) for (int k = 0; k + 1 < cols; k++) { int a = debut + i * cols + k; T.Add(a); T.Add(a + cols); T.Add(a + 1); T.Add(a + 1); T.Add(a + cols); T.Add(a + cols + 1); }
            }
        }

        public sealed class Dessin
        {
            public readonly MeshBuilder[] zinc = { new MeshBuilder(2), new MeshBuilder(2), new MeshBuilder(2) };
            public readonly Eau chutes = new Eau(), rideaux = new Eau(), nappes = new Eau();
            public readonly List<Ligne> lignes = new List<Ligne>();
            public Func<float, float, float> sol;
            MeshBuilder mb; FacadeRue f; float o;      // o : sens de la rue
            readonly System.Random alea = new System.Random(4207);

            Vector3 P(float x, float y, float p) => new Vector3(f.x + x, y, f.z + o * p);

            /// Dessus de ce qu'on voit au sol : terrain, trottoir ou dalle de la place.
            public float Dessus(float x, float z)
            {
                float y = sol(x, z), a = Mathf.Abs(z);
                if (a > 3.48f && a < 6f) y = Mathf.Max(y, RueContexte.HautTrottoir) + (a < 3.74f ? SurBordure : SurTrottoir);
                else if (z > 6.5f && z < 18.5f && Mathf.Abs(x) < 13f) y = Mathf.Max(y, sol(0f, 12.5f) + 0.09f) + 0.02f;
                else y += 0.03f;
                return y;
            }

            public void Facade(FacadeRue facade, Releve r)
            {
                f = facade; o = f.Vers; mb = zinc[f.x < -28f ? 0 : f.x < 28f ? 1 : 2];
                float demi = f.largeur / 2f, retrait = Retrait(f.largeur);
                float xg = -demi + retrait, xd = demi - retrait;
                float axe = r.tole ? 0.22f : 0.3f;      // devant les chaînes d'angle et le soubassement
                bool deux = f.largeur >= 14f, rompue = Array.IndexOf(Rompues, f.nom) >= 0;
                bool gauche = !r.ancienG && r.murG > 0f, droite = !r.ancienD && r.murD > 0f;
                if (r.cheneau)
                {
                    if (!deux && gauche && droite) { if (r.rideauL > 0f ? r.rideau < 0f : alea.Next(2) == 0) gauche = false; else droite = false; }
                    float plein = r.haut - 0.8f; gauche &= r.murG >= plein; droite &= r.murD >= plein;
                    if (r.toit == Toit.Pignon)
                    {
                        // le pignon donne sur la rue : les chéneaux suivent les égouts latéraux, leur bout ramène l'eau en façade
                        float y = r.haut - 0.45f * r.pente + 0.06f, prof = Profondeur(f.nom);
                        foreach (int s in new[] { -1, 1 })
                        {
                            float x = s * (demi + 0.51f); Cheneau(P(x, y, -prof), P(x, y - 0.04f, 0.38f), new Vector3(s, 0f, 0f), 0f, 0f);
                            if (s < 0 ? gauche : droite) Descente(s < 0 ? xg : xd, axe, x, 0.3f, y - 0.04f, r, rompue && s < 0);
                        }
                    }
                    else
                    {
                        float p = r.toit == Toit.Egout ? 0.52f : r.tole ? 0.17f : 0.405f, y = r.toit == Toit.Egout ? r.haut - 0.45f * r.pente + 0.06f : r.haut - 0.01f;
                        float bout = demi + (r.tole ? 0.06f : 0.3f), a = -bout, b = bout; Vector3 dehors = new Vector3(0f, 0f, o);
                        if (r.rideauL > 0f)
                        {
                            float g = r.rideau - r.rideauL / 2f, d = r.rideau + r.rideauL / 2f;
                            Cheneau(P(a, y, p), P(g, y - 0.02f, p), dehors, 0f, 0f); Cheneau(P(g, y - 0.05f, p + 0.02f), P(d, y - 0.09f, p + 0.03f), dehors, 24f, 34f); Cheneau(P(d, y - 0.02f, p), P(b, y, p), dehors, 0f, 0f);
                            Rideau(r.rideau, r.rideauL * 0.94f, y - 0.1f, p + 0.03f + RayonCheneau, r);
                        }
                        else Cheneau(P(a, y, p), P(b, y - 0.02f, p), dehors, 0f, 0f);
                        if (gauche) Descente(xg, axe, xg, p, y, r, rompue); if (droite) Descente(xd, axe, xd, p, y, r, rompue && !gauche);
                        // joints qui suintent
                        if (!f.nom.StartsWith("immeuble")) for (float x = -demi + 1.5f; x < demi - 1f; x += 3.1f) Goutte(P(x, y - RayonCheneau - 0.02f, p), 0.5f);
                    }
                    if (r.ancienG && r.murG >= plein) Pied(-demi + 0.35f, 0.17f, r.y0 + 0.14f); if (r.ancienD && r.murD >= plein) Pied(demi - 0.35f, 0.17f, r.y0 + 0.14f);
                }
                else
                {
                    // ruine : un bout de tuyau arraché, tant que le mur est là pour le tenir
                    if (gauche) Moignon(xg, axe, r.y0, r.murG); if (droite) Moignon(xd, axe, r.y0, r.murD);
                }
            }

            /// Bord libre : les volets du dernier rang de fenêtres (kit de façade) peuvent aller plus loin que le retrait voulu.
            public static float Retrait(float largeur)
            {
                int n = Mathf.Max(1, Mathf.FloorToInt((largeur - 0.8f) / 3f)); float fen = largeur * (n - 0.5f) / n - largeur / 2f;
                return Mathf.Clamp(largeur / 2f - fen - 1.3f - 0.06f, 0.16f, RetraitDescente);
            }

            void Goutte(Vector3 p, float debit) { lignes.Add(new Ligne { a = p, b = p, sol = Mathf.Max(Dessus(p.x, p.z), Toile(p)), debit = debit, points = 1 }); }

            /// Dessus du store ou de l'auvent sous une goutte tombée du toit : elle s'y arrête, l'abri reste sec.
            float Toile(Vector3 p)
            {
                float x = Mathf.Abs(p.x - f.x), s = (p.z - f.z) * o; if (p.y < 3.4f) return float.MinValue;
                if (f.nom == "cinema") return x < 6f && s < 2.6f ? sol(f.x, f.z) + 3.32f : float.MinValue;
                return Array.IndexOf(Stores, f.nom) >= 0 && x < f.largeur * 0.4f && s < 1.4f ? sol(f.x, f.z) + 2.9f - (s - 0.76f) * 0.364f : float.MinValue;
            }
            public void Rangee(Vector3 a, Vector3 b, float parMetre, bool eclats = false)
            {
                Vector3 m = (a + b) / 2f; float l = (b - a).magnitude; lignes.Add(new Ligne { a = a, b = b, sol = Dessus(m.x, m.z), debit = parMetre * l, points = Mathf.Max(2, Mathf.RoundToInt(l * 9f)), eclats = eclats });
            }

            // -------------------------------------------------- zinc
            void Lisse(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = mb.V.Count; mb.V.Add(a); mb.V.Add(b); mb.V.Add(c); mb.V.Add(d); mb.N.Add(na); mb.N.Add(nb); mb.N.Add(nc); mb.N.Add(nd); mb.UV.Add(ua); mb.UV.Add(ub); mb.UV.Add(uc); mb.UV.Add(ud);
                bool sens = Vector3.Dot(Vector3.Cross(b - a, c - a), na + nb + nc + nd) >= 0f; var t = mb.Sub[sub];
                t.Add(i); t.Add(sens ? i + 1 : i + 2); t.Add(sens ? i + 2 : i + 1); t.Add(i); t.Add(sens ? i + 2 : i + 3); t.Add(sens ? i + 3 : i + 2);
            }

            /// Tube continu à rayon variable : une seule peau, normales lissées d'un anneau à l'autre.
            void Tuyau(int sub, List<Vector3> pts, float[] rayons, float rayon, int seg)
            {
                int n = pts.Count; var c = new Vector3[n, seg + 1]; var no = new Vector3[n, seg + 1]; Vector3 u = Vector3.zero; float v = 0f; var vs = new float[n];
                for (int i = 0; i < n; i++)
                {
                    Vector3 d = (pts[Mathf.Min(i + 1, n - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized; if (i > 0) v += (pts[i] - pts[i - 1]).magnitude; vs[i] = v;
                    u = i == 0 ? Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized : (u - d * Vector3.Dot(u, d)).normalized;
                    Vector3 w = Vector3.Cross(d, u); float r = rayons != null ? rayons[i] : rayon;
                    for (int k = 0; k <= seg; k++) { float a = k * 2f * Mathf.PI / seg; Vector3 e = u * Mathf.Cos(a) + w * Mathf.Sin(a); c[i, k] = pts[i] + e * r; no[i, k] = e; }
                }
                for (int i = 0; i + 1 < n; i++) for (int k = 0; k < seg; k++)
                { float a = k / (float)seg * 0.5f, b = (k + 1f) / seg * 0.5f; Lisse(sub, c[i, k], c[i, k + 1], c[i + 1, k + 1], c[i + 1, k], no[i, k], no[i, k + 1], no[i + 1, k + 1], no[i + 1, k], new Vector2(a, vs[i]), new Vector2(b, vs[i]), new Vector2(b, vs[i + 1]), new Vector2(a, vs[i + 1])); }
            }

            /// Ligne brisée dont les angles deviennent des coudes.
            static List<Vector3> Coudes(params Vector3[] s)
            {
                var l = new List<Vector3> { s[0] };
                for (int i = 1; i + 1 < s.Length; i++)
                {
                    float r = Mathf.Min(0.09f, 0.45f * Mathf.Min((s[i] - s[i - 1]).magnitude, (s[i + 1] - s[i]).magnitude)); Vector3 a = s[i] + (s[i - 1] - s[i]).normalized * r, b = s[i] + (s[i + 1] - s[i]).normalized * r;
                    l.Add(a); l.Add(a * 0.25f + s[i] * 0.5f + b * 0.25f); l.Add(b);
                }
                l.Add(s[s.Length - 1]); return l;
            }

            /// Bague autour d'un tuyau : collier, emboîture, bourrelet.
            void Bague(int sub, Vector3 c, Vector3 d, float r, float saillie, float h, int seg = 8)
            {
                d = d.normalized * h / 2f; Tuyau(sub, new List<Vector3> { c - d * 1.02f, c - d, c + d, c + d * 1.02f }, new[] { r * 0.98f, r + saillie, r + saillie, r * 0.98f }, 0f, seg);
            }

            /// Chéneau demi-rond de `a` à `b` (axe au niveau des bords), basculé de quelques degrés là où il a lâché.
            void Cheneau(Vector3 a, Vector3 b, Vector3 dehors, float bascule0, float bascule1)
            {
                const int S = 6; float L = (b - a).magnitude; if (L < 0.3f) return; int n = Mathf.Max(1, Mathf.RoundToInt(L / 2f)); Vector3 axe = (b - a) / L;
                Vector3 E(float bascule, int k) { float t = Mathf.PI * k / S - bascule * Mathf.Deg2Rad; return dehors * Mathf.Cos(t) - Vector3.up * Mathf.Sin(t); }
                for (int i = 0; i < n; i++)
                {
                    float t0 = i / (float)n, t1 = (i + 1f) / n, g0 = Mathf.Lerp(bascule0, bascule1, t0), g1 = Mathf.Lerp(bascule0, bascule1, t1); Vector3 p = Vector3.Lerp(a, b, t0), q = Vector3.Lerp(a, b, t1);
                    // chaque longueur a un peu travaillé : les joints ne tombent pas tout à fait en face
                    p.y += ((float)alea.NextDouble() - 0.5f) * 0.012f; q.y += ((float)alea.NextDouble() - 0.5f) * 0.012f;
                    for (int k = 0; k < S; k++)
                    {
                        Vector3 e0 = E(g0, k), e1 = E(g0, k + 1), h0 = E(g1, k), h1 = E(g1, k + 1); float u0 = k * 0.04f, u1 = u0 + 0.04f; Vector2 w0 = new Vector2(u0, t0 * L), w1 = new Vector2(u1, t0 * L), w2 = new Vector2(u1, t1 * L), w3 = new Vector2(u0, t1 * L);
                        float R = RayonCheneau, I = R - 0.007f;
                        Lisse(0, p + e0 * R, p + e1 * R, q + h1 * R, q + h0 * R, e0, e1, h1, h0, w0, w1, w2, w3); Lisse(0, p + e0 * I, p + e1 * I, q + h1 * I, q + h0 * I, -e0, -e1, -h1, -h0, w0, w1, w2, w3);
                        // couvre-joint, et crochets de fer plat tous les mètres
                        if (i > 0) Bande(0, p, e0, e1, axe, 0.06f, R + 0.004f);
                        float m = 0.5f; Bande(1, Vector3.Lerp(p, q, m), Vector3.Lerp(e0, h0, m).normalized, Vector3.Lerp(e1, h1, m).normalized, axe, 0.03f, R + 0.006f);
                    }
                    Tuyau(0, new List<Vector3> { p + E(g0, 0) * RayonCheneau, q + E(g1, 0) * RayonCheneau }, null, 0.012f, 5);
                }
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 c = s < 0 ? a : b, nn = axe * s; float g = s < 0 ? bascule0 : bascule1;
                    for (int k = 0; k < S; k += 2) Lisse(0, c, c + E(g, k) * RayonCheneau, c + E(g, k + 1) * RayonCheneau, c + E(g, k + 2) * RayonCheneau, nn, nn, nn, nn, Vector2.zero, new Vector2(0.1f, 0f), new Vector2(0.1f, 0.05f), new Vector2(0f, 0.1f));
                }
            }

            void Bande(int sub, Vector3 c, Vector3 e0, Vector3 e1, Vector3 axe, float l, float r)
            {
                Vector3 d = axe * l / 2f; Lisse(sub, c + e0 * r - d, c + e1 * r - d, c + e1 * r + d, c + e0 * r + d, e0, e1, e1, e0, Vector2.zero, new Vector2(0.04f, 0f), new Vector2(0.04f, l), new Vector2(0f, l));
            }

            void Collier(float x, float y, float axe)
            {
                Bague(1, P(x, y, axe), Vector3.up, RayonTuyau, 0.01f, 0.045f); Vector3 a = P(x, y, axe - RayonTuyau), b = P(x, y, 0f);
                foreach (int s in new[] { -1, 1 }) { Vector3 e = Vector3.right * 0.012f * s, h = Vector3.up * 0.016f; Lisse(1, a + e - h, b + e - h, b + e + h, a + e + h, e.normalized, e.normalized, e.normalized, e.normalized, Vector2.zero, new Vector2(0.2f, 0f), new Vector2(0.2f, 0.03f), new Vector2(0f, 0.03f)); }
                Vector3 g = Vector3.right * 0.012f, v = Vector3.up * 0.016f; foreach (int s in new[] { -1, 1 }) Lisse(1, a - g + v * s, b - g + v * s, b + g + v * s, a + g + v * s, Vector3.up * s, Vector3.up * s, Vector3.up * s, Vector3.up * s, Vector2.zero, new Vector2(0.2f, 0f), new Vector2(0.2f, 0.03f), new Vector2(0f, 0.03f));
            }

            /// Naissance sous le chéneau, col de cygne, tuyau à colliers, dauphin de fonte ; rompue : il manque un tronçon.
            void Descente(float x, float axe, float xn, float pn, float yBord, Releve r, bool rompue)
            {
                float g = Dessus(f.x + x, f.z + o * axe) - 0.03f, y = yBord - RayonCheneau, ecart = Mathf.Max(Mathf.Abs(xn - x), Mathf.Abs(pn - axe)), cou = y - 0.36f, bas = cou - Mathf.Max(0.12f, ecart * 0.9f);
                Tuyau(0, new List<Vector3> { P(xn, y + 0.02f, pn), P(xn, y - 0.07f, pn), P(xn, y - 0.12f, pn) }, new[] { RayonTuyau + 0.022f, RayonTuyau + 0.016f, RayonTuyau }, 0f, 9);
                float fonte = g + 1.05f, coupe = g + 2.95f; float fin = rompue ? coupe : fonte;
                Tuyau(0, Coudes(P(xn, y - 0.1f, pn), P(xn, cou, pn), P(x, bas, axe), P(x, fin, axe)), null, RayonTuyau, 9);
                Bague(0, P(x, bas - 0.1f, axe), Vector3.up, RayonTuyau, 0.006f, 0.08f);
                for (float yc = bas - 0.35f; yc > fin + 0.15f; yc -= 1.75f) Collier(x, yc, axe);
                if (rompue)
                {
                    // le tronçon du bas s'est déboîté et penche ; l'eau tombe à côté
                    Tuyau(0, new List<Vector3> { P(x + 0.05f, g + 1.75f, axe + 0.02f), P(x + 0.015f, g + 1.3f, axe), P(x, fonte, axe) }, null, RayonTuyau, 9); Filet(x, g + 2.95f, axe + 0.05f, g);
                    Goutte(P(x, coupe, axe + 0.04f), 5f);
                }
                Tuyau(1, Coudes(P(x, fonte + 0.06f, axe), P(x, g + 0.24f, axe), P(x, g + 0.12f, axe + 0.17f)), null, RayonTuyau + 0.009f, 9); Bague(1, P(x, fonte + 0.03f, axe), Vector3.up, RayonTuyau + 0.009f, 0.012f, 0.07f); Collier(x, g + 0.55f, axe);
                Pied(x, axe + 0.18f, g + 0.12f, rompue ? 0.5f : 1f);
            }

            void Moignon(float x, float axe, float y0, float haut)
            {
                float g = Dessus(f.x + x, f.z + o * axe) - 0.03f, h = Mathf.Min(haut - 0.3f, g + 2.3f); if (h < g + 1.4f) return;
                Tuyau(0, new List<Vector3> { P(x + 0.03f, h, axe + 0.03f), P(x, h - 0.35f, axe), P(x, g + 1.05f, axe) }, null, RayonTuyau, 9); Collier(x, h - 0.45f, axe);
                Tuyau(1, Coudes(P(x, g + 1.1f, axe), P(x, g + 0.24f, axe), P(x, g + 0.12f, axe + 0.17f)), null, RayonTuyau + 0.009f, 9); Collier(x, g + 0.55f, axe); Goutte(P(x, g + 0.1f, axe + 0.18f), 1.5f);
            }

            // -------------------------------------------------- eau
            /// Jet du dauphin, puis nappe qui s'étale jusqu'au caniveau.
            void Pied(float x, float p, float y, float force = 1f)
            {
                float g = Dessus(f.x + x, f.z + o * (p + 0.15f)), tc = Mathf.Sqrt(2f * Mathf.Max(0.03f, y - g) / 9.81f); int d = chutes.V.Count; const int R = 7, C = 5;
                for (int i = 0; i < R; i++)
                {
                    float t = tc * i / (R - 1f), l = Mathf.Lerp(0.04f, 0.085f, i / (R - 1f));
                    for (int k = 0; k < C; k++) { float s = k / (C - 1f) * 2f - 1f; chutes.Point(P(x + s * l, y - 4.905f * t * t + (1f - s * s) * 0.03f * (1f - i / (float)R), p + 1f * t), x + s * l, t + 0.1f, 0f, force); }
                }
                Pieds.Add(P(x, g, p + tc)); chutes.Grille(d, R, C); Nappe(x, p + tc * 1f - 0.05f, 0.07f, 0.55f, force);
                lignes.Add(new Ligne { a = P(x - 0.06f, g, p + tc), b = P(x + 0.06f, g, p + tc), sol = g, debit = 14f * force, points = 3, eclats = true });
            }

            void Nappe(float x, float p, float demi0, float demi1, float force)
            {
                // les façades sont à 7 m de l'axe, la bordure à 3,6 ; devant la mairie, l'eau se perd sur la place
                bool rue = Mathf.Abs(f.z) < 8f; float fin = rue ? 3.5f : p + 2.2f; const int R = 12, C = 7; int d = nappes.V.Count; float ph = x * 1.7f;
                for (int i = 0; i < R; i++)
                {
                    float s = i / (R - 1f), q = Mathf.Lerp(p, fin, s), l = Mathf.Lerp(demi0, demi1, Mathf.Pow(s, 0.7f)) * (1f + 0.12f * Mathf.Sin(q * 5f + ph)), dev = 0.1f * s * Mathf.Sin(q * 2.3f + ph);
                    for (int k = 0; k < C; k++)
                    {
                        float e = k / (C - 1f) * 2f - 1f; Vector3 v = P(x + dev + e * l, 0f, q); v.y = Dessus(v.x, v.z);
                        nappes.Point(v, x + e * l, (q - p) / 0.8f, 0f, (1f - e * e) * Mathf.Lerp(1f, rue ? 0.6f : 0f, s) * Mathf.Clamp01(i * 0.5f + 0.3f) * force);
                    }
                }
                if (!rue) { nappes.Grille(d, R, C); return; }
                // petite chute de la bordure dans le caniveau
                for (int i = 0; i < 2; i++) for (int k = 0; k < C; k++)
                { float e = k / (C - 1f) * 2f - 1f, dev = 0.1f * Mathf.Sin(fin * 2.3f + ph), l = demi1 * (1f + 0.12f * Mathf.Sin(fin * 5f + ph)); Vector3 v = P(x + dev + e * l, 0f, i == 0 ? 3.54f : 3.64f); float b = sol(v.x, v.z) + 0.045f; v.y = i == 0 ? Mathf.Lerp(b, Dessus(v.x, f.z + o * 3.5f), 0.6f) : b; nappes.Point(v, x + e * l, (fin - p) / 0.8f + 0.12f * (i + 1), 0f, (1f - e * e) * (i == 0 ? 0.6f : 0f) * force); }
                nappes.Grille(d, R + 2, C);
            }

            /// Eau qui tombe d'un chéneau basculé : la texture suit le temps de chute, donc accélère et s'étire d'elle-même.
            void Rideau(float x, float l, float y, float p, Releve r)
            {
                float g = Dessus(f.x + x, f.z + o * (p + 0.3f)), tf = Mathf.Sqrt(2f * (y - g) / 9.81f); const int R = 22, C = 11; int d = rideaux.V.Count;
                for (int i = 0; i < R; i++)
                {
                    float t = tf * i / (R - 1f);
                    for (int k = 0; k < C; k++) { float s = k / (C - 1f) * 2f - 1f; rideaux.Point(P(x + s * l / 2f * (1f - 0.08f * t), y - 4.905f * t * t + (i == 0 ? 0.015f : 0f), p + 0.3f * t), x + s * l / 2f, t, t, Mathf.Clamp01((1f - Mathf.Abs(s)) * 5f)); }
                }
                rideaux.Grille(d, R, C); float q = p + 0.3f * tf; Nappe(x, q - 0.12f, l * 0.5f, l * 0.75f, 0.9f);
                lignes.Add(new Ligne { a = P(x - l / 2f, g, q), b = P(x + l / 2f, g, q), sol = g, debit = 26f * l, points = 24, eclats = true }); Rangee(P(x - l / 2f, y, p), P(x + l / 2f, y, p), 5f);
            }

            /// Colonne d'eau d'un tuyau rompu : deux rubans croisés.
            void Filet(float x, float y, float p, float g)
            {
                float tf = Mathf.Sqrt(2f * (y - g) / 9.81f); const int R = 14, C = 3;
                for (int m = 0; m < 2; m++)
                {
                    int d = chutes.V.Count;
                    for (int i = 0; i < R; i++) for (int k = 0; k < C; k++) { float t = tf * i / (R - 1f), s = (k - 1f) * (0.045f + 0.03f * t); chutes.Point(P(x + (m == 0 ? s : 0f), y - 4.905f * t * t, p + 0.02f + 0.25f * t + (m == 0 ? 0f : s)), x + s + m * 0.3f, t, t, k == 1 ? 1f : 0.5f); }
                    chutes.Grille(d, R, C);
                }
                float q = p + 0.02f + 0.25f * tf; Nappe(x, q - 0.05f, 0.12f, 0.5f, 0.8f); lignes.Add(new Ligne { a = P(x - 0.05f, g, q), b = P(x + 0.05f, g, q), sol = g, debit = 22f, points = 4, eclats = true });
            }
        }

        // ------------------------------------------------------------ dans le jeu
        GameObject groupe; ParticleSystem gouttes; Material mZinc, mFonte, mChute, mRideau, mNappe, mGoutte; Renderer rChute, rRideau, rNappe; bool maison;
        Ligne[] lignes; float debit = -1f, mouilleVu = -1f; readonly System.Random hasard = new System.Random(977);
        struct Impact { public float t; public Vector3 p; }
        readonly Impact[] impacts = new Impact[128]; int impactSuivant; Transform racine; WorldGenerator monde;
        static readonly int idDefile = Shader.PropertyToID("_Defile"), idDebit = Shader.PropertyToID("_Debit"), idMap = Shader.PropertyToID("_BaseMap"), idCouleur = Shader.PropertyToID("_BaseColor"), idIntensite = Shader.PropertyToID("_Intensity"), idLisse = Shader.PropertyToID("_Smoothness");
        static readonly Vector4 regChute = new Vector4(0.45f, 1.6f, 2.3f, 0.25f), regRideau = new Vector4(0.9f, 2f, 2.9f, 0.5f), regNappe = new Vector4(0.8f, 0.55f, 0.8f, 0.05f);

        public void Construire(RueContexte c)
        {
            if (c == null || c.racine == null || c.monde == null) return;
            racine = c.racine; monde = c.monde; Physics.SyncTransforms(); Pieds.Clear();
            var d = new Dessin { sol = c.Sol }; int rideaux = 0; var releves = new Releve[FacadeRue.Toutes.Length];
            for (int i = 0; i < releves.Length; i++) releves[i] = Relever(c, FacadeRue.Toutes[i]);
            foreach (var (nom, dx, l) in Rideaux)
            {
                int i = Array.FindIndex(FacadeRue.Toutes, x => x.nom == nom); if (i < 0 || rideaux >= RideauxMax) continue; Releve r = releves[i]; if (!r.cheneau || r.toit != Toit.Terrasse) continue;
                foreach (int s in new[] { 1, -1 }) if (SansPorte(FacadeRue.Toutes[i], r, dx * s, l)) { r.rideau = dx * s; r.rideauL = l; rideaux++; break; }
            }
            for (int i = 0; i < releves.Length; i++) { d.Facade(FacadeRue.Toutes[i], releves[i]); Egouttoirs(c, d, FacadeRue.Toutes[i]); }
            lignes = d.lignes.ToArray();

            groupe = c.Vide("Eau des gouttières", Vector3.zero); Transform tuyaux = c.Vide("Gouttières", Vector3.zero).transform;    // le zinc reste visible de jour, sec
            mZinc = Mats.Lit(Zinc, 0.42f, 0.55f); mZinc.name = "Zinc"; Mats.Albedo(mZinc, Image("zinc")); Mats.Normal(mZinc, Image("zinc_nor"), 0.7f); Mats.Tiling(mZinc, new Vector2(2f, 0.7f));
            mFonte = Mats.Lit(Fonte, 0.4f, 0.3f); mFonte.name = "Fonte";
            for (int i = 0; i < d.zinc.Length; i++) if (d.zinc[i].V.Count > 0) Rendu("Zinc " + i, d.zinc[i].Build("Gouttières " + i), ShadowCastingMode.On, mZinc, mFonte).transform.SetParent(tuyaux, false);

            Shader sh = Shader.Find("BlightedHorizon/RueGouttieres"); if (sh == null) sh = Resources.Load<Shader>("Shaders/RueGouttieres");
            maison = sh != null && sh.isSupported && Image("filets_mask") != null && c.Qualite > 0;
            mChute = MatiereEau(sh, regChute, 0.035f, 0.7f, 0.95f, 0.08f); mRideau = MatiereEau(sh, regRideau, 0.05f, 0.6f, 0.85f, 0.12f); mNappe = MatiereEau(sh, regNappe, 0.02f, 0.35f, 0.6f, 0f);
            rChute = RenduEau("Jets", d.chutes, mChute); rRideau = RenduEau("Rideaux", d.rideaux, mRideau); rNappe = RenduEau("Nappes", d.nappes, mNappe);
            Particules(); groupe.SetActive(false);
        }

        static Texture2D Image(string nom) => Resources.Load<Texture2D>("Rue/Gouttieres/" + nom);

        // ---------------------------------------- lancers de rayon
        /// Profondeur trouvée devant (+) ou dans (-) le plan de façade ; vrai s'il y a un mur ou un étage à cet endroit.
        bool Mur(FacadeRue f, float x, float y, out Collider mur)
        {
            // deux avis : le relevé des ruines du générateur, puis un lancer de rayon
            mur = null; if (!monde.MurDebout(racine.TransformPoint(new Vector3(f.x + x, y, f.z)), DemiAppui)) return false;
            Vector3 a = racine.TransformPoint(new Vector3(f.x + x, y, f.z + f.Vers * 1.7f)), n = racine.TransformDirection(new Vector3(0f, 0f, -f.Vers));
            foreach (RaycastHit h in Physics.RaycastAll(a, n, 1.95f, ~0, QueryTriggerInteraction.Ignore)) if (h.distance > 1.5f) { mur = h.collider; return true; }
            return false;
        }

        bool Couvert(FacadeRue f, float x, float p, float haut, out float y)
        {
            y = float.MinValue; Vector3 a = racine.TransformPoint(new Vector3(f.x + x, haut + 9f, f.z + f.Vers * p));
            foreach (RaycastHit h in Physics.RaycastAll(a, Vector3.down, 9.3f, ~0, QueryTriggerInteraction.Ignore)) y = Mathf.Max(y, h.point.y - racine.position.y);
            return y > haut - 0.3f;
        }

        float Continu(FacadeRue f, Releve r, float x)
        {
            float y = r.y0 + 0.5f, vu = 0f; for (; y < r.haut - 0.4f; y += 0.45f) { if (!Mur(f, x - 0.08f, y, out _) || !Mur(f, x + 0.08f, y, out _)) return vu; vu = y; }
            return vu;
        }

        Releve Relever(RueContexte c, FacadeRue f)
        {
            var r = new Releve { y0 = float.MinValue, tole = f.nom == "garage" }; float demi = f.largeur / 2f, prof = Profondeur(f.nom), retrait = Dessin.Retrait(f.largeur);
            for (int i = -1; i <= 1; i++) for (int j = 0; j <= 2; j++) r.y0 = Mathf.Max(r.y0, c.Sol(f.x + i * demi, f.z - f.Vers * prof * j / 2f));
            r.y0 += 0.12f; r.haut = r.y0 + f.hauteur + 0.24f;
            r.murG = Continu(f, r, -demi + retrait); r.murD = Continu(f, r, demi - retrait);
            // le chéneau demande un mur sur toute la longueur, juste sous lui
            r.cheneau = true; int n = Mathf.CeilToInt(f.largeur); for (int i = 0; i <= n && r.cheneau; i++) r.cheneau = Mur(f, Mathf.Lerp(-demi + 0.15f, demi - 0.15f, i / (float)n), r.haut - 0.45f, out _);
            if (r.cheneau && Couvert(f, 0f, 0.15f, r.haut, out float centre) && Couvert(f, demi - 0.5f, 0.15f, r.haut, out float bord))
            {
                r.toit = centre - bord > 0.5f ? Toit.Pignon : Toit.Egout; float y1, y2;
                bool ok = r.toit == Toit.Pignon ? Couvert(f, demi + 0.1f, -1.2f, r.haut, out y1) & Couvert(f, demi + 0.4f, -1.2f, r.haut, out y2) : Couvert(f, demi - 2f, 0.1f, r.haut, out y1) & Couvert(f, demi - 2f, 0.4f, r.haut, out y2);
                r.pente = ok ? Mathf.Clamp((y1 - y2) / 0.3f, 0.5f, 1f) : 0.7f;
            }
            if (Mur(f, -demi + retrait, r.y0 + 0.5f, out Collider m) || Mur(f, demi - retrait, r.y0 + 0.5f, out m)) Anciennes(f, r, m);
            return r;
        }

        /// Le kit de façade du jeu pose parfois sa propre descente à 35 cm d'un angle : on ne la double pas.
        void Anciennes(FacadeRue f, Releve r, Collider mur)
        {
            Transform t = mur != null && mur.transform.parent != null ? mur.transform.parent.Find("Façade") : null; if (t == null) return; float demi = f.largeur / 2f;
            foreach (Transform e in t)
            {
                if (!e.name.StartsWith("metal") || !e.TryGetComponent(out MeshFilter mf) || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                foreach (Vector3 v in mf.sharedMesh.vertices)
                {
                    Vector3 p = racine.InverseTransformPoint(e.TransformPoint(v)); float x = p.x - f.x, s = (p.z - f.z) * f.Vers; if (p.y < r.y0 + 0.1f || p.y > r.y0 + 0.75f || s < -0.02f || s > 0.35f) continue;
                    if (Mathf.Abs(x + demi - 0.35f) < 0.12f) r.ancienG = true; if (Mathf.Abs(x - demi + 0.35f) < 0.12f) r.ancienD = true;
                }
            }
        }

        bool SansPorte(FacadeRue f, Releve r, float x, float l)
        {
            for (float d = -l / 2f - 0.2f; d <= l / 2f + 0.2f; d += 0.2f) if (!Mur(f, x + d, r.y0 + 0.5f, out _)) return false;
            return true;
        }

        /// Bords d'où l'eau goutte : stores (Marquise), auvent du cinéma, balcons d'immeuble encore tenus par un mur.
        void Egouttoirs(RueContexte c, Dessin d, FacadeRue f)
        {
            Vector3 P(float x, float y, float p) => new Vector3(f.x + x, y, f.z + f.Vers * p);
            switch (f.nom)
            {
                case "boulangerie": case "cafe": case "hotel": case "epicerie": case "pharmacie":
                    float l = f.largeur * 0.8f, y = c.Sol(f.x, f.z + f.Vers * 0.14f) + 0.1f + 2.31f; d.Rangee(P(-l / 2f, y, 1.4f), P(l / 2f, y, 1.4f), GouttesParMetre); break;
                case "cinema": float a = c.Sol(f.x, f.z) + 2.79f; d.Rangee(P(-6f, a, 2.61f), P(6f, a, 2.61f), GouttesParMetre); break;
                case "immeuble_no": case "immeuble_se":
                    int cols = Mathf.Max(1, Mathf.RoundToInt(f.largeur / 4.6f)); int etage = 0;
                    for (float b = 3.55f; b < f.hauteur - 2.4f && etage < 2; b += 3.3f, etage++) for (int k = 0; k < cols; k++)
                    { float x = f.largeur * ((k + 0.5f) / cols - 0.5f); if (monde.MurDebout(racine.TransformPoint(new Vector3(f.x + x, b + 1f, f.z + f.Vers * 0.12f)), 1.25f) && Mur(f, x - 0.9f, b - 0.35f, out _) && Mur(f, x + 0.9f, b - 0.35f, out _)) d.Rangee(P(x - 1.2f, b - 0.09f, 1.17f), P(x + 1.2f, b - 0.09f, 1.17f), GouttesParMetre * 0.5f); }
                    break;
            }
        }

        // ---------------------------------------- rendu
        Renderer Rendu(string nom, Mesh m, ShadowCastingMode ombre, params Material[] mats)
        {
            var o = new GameObject(nom); o.transform.SetParent(groupe.transform, false); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = mats; r.shadowCastingMode = ombre; return r;
        }

        Renderer RenduEau(string nom, Eau e, Material m)
        {
            if (e.V.Count == 0 || m == null) return null;
            var s = new Mesh { name = nom }; s.SetVertices(e.V); s.SetUVs(0, e.U); s.SetUVs(1, e.W); s.SetColors(e.C); s.SetTriangles(e.T, 0); s.RecalculateBounds();
            return Rendu(nom, s, ShadowCastingMode.Off, m);
        }

        Material MatiereEau(Shader sh, Vector4 reglage, float deviation, float eclat, float opacite, float vent)
        {
            if (!maison)
            {
                // repli : ruban blanc défilant, avec la matière des particules
                Material p = Mats.Particles(); Mats.ParticleTexture(p, Image("filets")); p.SetTextureScale(idMap, new Vector2(1f / reglage.x, reglage.y)); return p;
            }
            var m = new Material(sh) { name = "Eau des gouttières" }; m.SetTexture(idMap, Image("filets_mask")); m.SetVector("_Reglage", reglage); m.SetFloat("_Deviation", deviation); m.SetFloat("_Eclat", eclat); m.SetFloat("_Opacite", opacite);
            m.SetVector("_Vent", racine.TransformDirection(RueContexte.Vent) * vent); return m;
        }

        void Particules()
        {
            var o = new GameObject("Gouttes"); o.transform.SetParent(groupe.transform, false); gouttes = o.AddComponent<ParticleSystem>(); gouttes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = gouttes.main; m.playOnAwake = false; m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = GouttesMax; m.gravityModifier = 1f; m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var e = gouttes.emission; e.enabled = false; var s = gouttes.shape; s.enabled = false;
            var r = o.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.022f; r.lengthScale = 1.3f; r.shadowCastingMode = ShadowCastingMode.Off;
            mGoutte = Mats.Particles(); Mats.ParticleTexture(mGoutte, Image("goutte")); r.sharedMaterial = mGoutte;
        }

        public void Animer(RueContexte c)
        {
            if (groupe == null) return;
            if (!groupe.activeSelf) { groupe.SetActive(true); gouttes.Play(); }
            // l'eau du toit arrive avec un peu de retard et finit de s'écouler après l'averse
            float reste = c.Mouille > SeuilMouille ? (c.Mouille - SeuilMouille) / (1f - SeuilMouille) : 0f, but = Mathf.Max(c.Pluie, reste * 0.16f);
            debit = debit < 0f ? but : Mathf.MoveTowards(debit, but, c.Dt * (but > debit ? 0.12f : 0.03f));
            float lum = Mathf.Lerp(EclatJour, EclatNuit, c.Nuit);
            Couler(rChute, mChute, regChute, debit, c.Temps, lum); Couler(rRideau, mRideau, regRideau, Mathf.Clamp01((debit - 0.25f) / 0.45f), c.Temps, lum); Couler(rNappe, mNappe, regNappe, debit, c.Temps, lum * 0.5f);
            if (Mathf.Abs(c.Mouille - mouilleVu) > 0.02f) Tremper(c.Mouille);
            mGoutte.SetFloat(idIntensite, lum); Goutter(c, Mathf.Max(c.Pluie, reste * 0.35f));
        }

        void Tremper(float m)
        {
            if (mZinc == null) return; mouilleVu = m; float g = Mathf.Lerp(1f, 0.78f, m);
            mZinc.SetFloat(idLisse, Mathf.Lerp(0.42f, 0.72f, m)); mFonte.SetFloat(idLisse, Mathf.Lerp(0.4f, 0.75f, m)); mZinc.SetColor(idCouleur, new Color(g, g, g));
        }

        void Couler(Renderer r, Material m, Vector4 reg, float d, float temps, float lum)
        {
            if (r == null) return; bool voir = d > 0.03f; if (r.enabled != voir) r.enabled = voir; if (!voir) return;
            float t = Mathf.Repeat(temps, 600f);
            if (maison) { m.SetVector(idDefile, new Vector4(Mathf.Repeat(t * reg.y, 1f), Mathf.Repeat(t * reg.z, 1f), t, 0f)); m.SetFloat(idDebit, d); }
            else { m.SetTextureOffset(idMap, new Vector2(0f, -Mathf.Repeat(t * reg.y, 1f))); m.SetFloat(idIntensite, lum); m.SetColor(idCouleur, new Color(0.85f, 0.92f, 1f, 0.45f * Mathf.Clamp01(d * 1.4f))); }
        }

        float H() => (float)hasard.NextDouble();

        void Goutter(RueContexte c, float niveau)
        {
            float t = c.Temps;
            for (int i = 0; i < impacts.Length; i++) if (impacts[i].t > 0f && t >= impacts[i].t) { Vector3 p = impacts[i].p; impacts[i].t = 0f; Eclat(p); if (H() < 0.6f) Eclat(p); }
            if (niveau <= 0.01f || lignes == null) return;
            float qualite = c.Qualite <= 0 ? 0.4f : c.Qualite == 1 ? 0.6f : c.Qualite == 2 ? 0.8f : 1f, vivantes = 0f;
            // d'abord ce que demanderaient les bords proches, pour tenir dans le nombre permis
            for (int i = 0; i < lignes.Length; i++) { float pr = Proche(ref lignes[i], c.Camera); if (pr > 0f) vivantes += lignes[i].debit * pr * niveau * qualite * (lignes[i].eclats ? 0.25f : Duree(ref lignes[i]) + 0.4f); }
            float frein = vivantes > GouttesMax * 0.85f ? GouttesMax * 0.85f / vivantes : 1f, dt = Mathf.Min(c.Dt, 0.1f);
            for (int i = 0; i < lignes.Length; i++)
            {
                float pr = Proche(ref lignes[i], c.Camera); if (pr <= 0f) continue; bool eclats = lignes[i].eclats; if (eclats && debit < 0.12f) continue;
                lignes[i].acc += lignes[i].debit * pr * niveau * qualite * frein * dt;
                while (lignes[i].acc >= 1f)
                {
                    lignes[i].acc -= 1f; int k = hasard.Next(lignes[i].points);
                    // les gouttes naissent toujours aux mêmes endroits du bord, irrégulièrement espacés
                    float s = lignes[i].points < 2 ? 0f : (k + 0.5f + 0.42f * Mathf.Sin(k * 12.9898f + i)) / lignes[i].points; Vector3 p = Vector3.Lerp(lignes[i].a, lignes[i].b, s);
                    if (eclats) { p.x += (H() - 0.5f) * 0.08f; Eclat(p); continue; }
                    float vie = Duree(ref lignes[i]); Vector3 v = new Vector3(RueContexte.Vent.x * 0.12f, 0f, RueContexte.Vent.z * 0.12f);
                    Emettre(p, v, vie, 0.013f + 0.009f * H(), 0.6f);
                    impacts[impactSuivant].t = t + vie; impacts[impactSuivant].p = new Vector3(p.x + v.x * vie, lignes[i].sol, p.z + v.z * vie); impactSuivant = (impactSuivant + 1) % impacts.Length;
                }
            }
        }

        static float Duree(ref Ligne l) => Mathf.Sqrt(2f * Mathf.Max(0.05f, l.a.y - l.sol) / 9.81f);

        static float Proche(ref Ligne l, Vector3 cam)
        {
            float x = Mathf.Max(0f, Mathf.Abs(cam.x - (l.a.x + l.b.x) * 0.5f) - Mathf.Abs(l.b.x - l.a.x) * 0.5f), z = cam.z - l.a.z; return Mathf.Clamp01((GouttesPortee - Mathf.Sqrt(x * x + z * z)) / 8f);
        }

        void Eclat(Vector3 p)
        {
            float a = H() * 6.2832f, h = 0.25f + 0.55f * H(), v = 0.8f + 0.9f * H(); p.y += 0.01f; Emettre(p, new Vector3(Mathf.Cos(a) * h, v, Mathf.Sin(a) * h), 2f * v / 9.81f, 0.006f + 0.006f * H(), 0.5f);
        }

        void Emettre(Vector3 p, Vector3 v, float vie, float taille, float alpha)
        {
            var e = new ParticleSystem.EmitParams { position = racine.TransformPoint(p), velocity = racine.TransformDirection(v), startLifetime = vie, startSize = taille, startColor = new Color(0.82f, 0.9f, 1f, alpha), applyShapeToPosition = false }; gouttes.Emit(e, 1);
        }

        public void Eteindre(RueContexte c)
        {
            if (groupe == null) return;
            gouttes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); for (int i = 0; i < impacts.Length; i++) impacts[i].t = 0f; debit = -1f; Tremper(0f); groupe.SetActive(false);
        }
    }
}
