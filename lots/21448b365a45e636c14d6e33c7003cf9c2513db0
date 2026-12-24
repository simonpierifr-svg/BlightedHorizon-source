using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Les six vieilles enseignes à tubes de Harlow : HÔTEL et CINÉMA en drapeau, CAFÉ et TABAC sur potence, croix de la pharmacie, GARAGE sur le toit.
    /// Tôle rouillée, lettres mortes ou cassées, tubes qui grésillent. La nuit elles s'allument l'une après l'autre ; le jour il reste du verre blanchâtre.
    /// Chaque face a son propre tracé, construit pour celui qui la regarde : jamais de texte en miroir.
    /// </summary>
    public sealed class Neons : IElementRue
    {
        // ------------------------------------------------------------ réglages
        /// Luminances (nits) : gaine colorée et coeur presque blanc du tube.
        public static float NitsGaine = 25f, NitsCoeur = 110f;
        /// Éclat à l'écran une fois exposé : gaine min, max, coeur min, max.
        public static Vector4 Bornes = new Vector4(0.6f, 1.8f, 1.2f, 6f);
        /// Lueur sur la tôle derrière les tubes, et voile coloré dans l'air autour (part de la gaine).
        public static float Lueur = 0.4f, Voile = 0.03f;
        /// Multiplie toutes les lumières ; portée en mètres ; part dans le brouillard.
        public static float Puissance = 1f, Portee = 9f, Volumetrique = 0.6f;
        /// Les enseignes éteintes restent accrochées de jour. À faux, elles n'apparaissent que rue allumée.
        public static bool VisiblesDeJour = true;
        /// Lumens réels vers candelas (Light.intensity des sources ponctuelles).
        const float Candela = 1f / 12.57f;
        const float RayonTube = 0.0125f, Ecart = 0.055f, LargeurLueur = 0.15f;
        const int Canaux = 64;

        static readonly Color Rouge = new Color32(0xFF, 0x3B, 0x30, 255), Rose = new Color32(0xFF, 0x2D, 0x9B, 255), Cyan = new Color32(0x22, 0xE0, 0xF0, 255),
            Ambre = new Color32(0xFF, 0xA3, 0x26, 255), Vert = new Color32(0x26, 0xF0, 0x7A, 255);

        internal enum Genre { Drapeau, Potence, Croix, Carotte, Toit }

        /// État de chaque lettre : « 1 » bonne, « g » grésille, « f » faible, « m » morte, « c » cassée (il manque du verre).
        internal sealed class Modele
        {
            public string facade, mot, etats, tole; public Genre genre; public float dx, y, l, h, seuil; public char etatCadre; public Color lettres, cadre; public float[] lumens;
        }

        // dx : à plus de 0,6 m des bords de façade, où passent les descentes de gouttière
        internal static readonly Modele[] Modeles =
        {
            new Modele { facade = "hotel", mot = "HÔTEL", etats = "1g1m1", tole = "bleu", genre = Genre.Drapeau, dx = 7.75f, y = 4.9f, l = 1.12f, h = 5.7f, seuil = 0.25f, etatCadre = 'f', lettres = Rouge, cadre = Ambre, lumens = new[] { 700f, 450f } },
            new Modele { facade = "cinema", mot = "CINÉMA", etats = "1m1g1c", tole = "creme", genre = Genre.Drapeau, dx = -7.25f, y = 4.7f, l = 0.98f, h = 4.9f, seuil = 0.4f, etatCadre = 'm', lettres = Rose, cadre = Ambre, lumens = new[] { 650f } },
            new Modele { facade = "cafe", mot = "CAFÉ", etats = "11g1", tole = "bordeaux", genre = Genre.Potence, dx = 4.75f, y = 4.45f, l = 1.42f, h = 1.22f, seuil = 0.32f, etatCadre = '1', lettres = Ambre, cadre = Ambre, lumens = new[] { 500f } },
            new Modele { facade = "pharmacie", mot = "", etats = "", tole = "vert", genre = Genre.Croix, dx = -4.75f, y = 4.35f, l = 1.25f, h = 1.25f, seuil = 0.2f, etatCadre = 'g', lettres = Vert, cadre = Vert, lumens = new[] { 550f } },
            new Modele { facade = "epicerie", mot = "TABAC", etats = "1m11c", tole = "bordeaux", genre = Genre.Carotte, dx = 4.75f, y = 4.3f, l = 1.16f, h = 1.95f, seuil = 0.5f, etatCadre = 'g', lettres = Rouge, cadre = Rouge, lumens = new[] { 350f } },
            new Modele { facade = "garage", mot = "GARAGE", etats = "1c1gmf", tole = "rouille", genre = Genre.Toit, dx = 0f, y = 0.35f, l = 6.4f, h = 0.98f, seuil = 0.45f, etatCadre = 'm', lettres = Cyan, cadre = Cyan, lumens = new[] { 600f } },
        };

        // ------------------------------------------------------------ géométrie pure (sans objet Unity : vérifiable hors du moteur)
        internal sealed class Forme
        {
            public readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Vector4> T = new List<Vector4>(); public readonly List<Color> C = new List<Color>();
            public readonly List<int> I = new List<int>(), I2 = new List<int>(); public List<int> Vers;
            public Forme() { Vers = I; }
            public int Som(Vector3 p, Vector3 n, Vector4 t, Color c) { P.Add(p); N.Add(n); T.Add(t); C.Add(c); return P.Count - 1; }
            /// Triangle retourné au besoin pour faire face à ses normales.
            public void Tri(int a, int b, int c)
            {
                Vector3 f = Vector3.Cross(P[b] - P[a], P[c] - P[a]); if (f.sqrMagnitude < 1e-14f) return;
                bool bon = Vector3.Dot(f, N[a] + N[b] + N[c]) >= 0f; Vers.Add(a); Vers.Add(bon ? b : c); Vers.Add(bon ? c : b);
            }
            public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }
        }

        internal struct Canal { public char etat; public int enseigne; public float graine; }

        internal sealed class Enseigne
        {
            public Modele m; public Forme tole = new Forme(), verre = new Forme(), lueur = new Forme(); public Vector3 centre; public Vector3[] lampes; public int canaux; public float sol;
        }

        internal struct Trace { public Vector2[] p; public float[] r; public bool ferme; }
        internal sealed class Signe { public float l; public Trace[] traces; }

        internal static Dictionary<string, Signe> Lire(string texte)
        {
            var police = new Dictionary<string, Signe>(); var inv = CultureInfo.InvariantCulture;
            foreach (string brut in texte.Split('\n'))
            {
                string ligne = brut.Trim(); if (ligne.Length == 0 || ligne[0] == '#') continue; int k = ligne.IndexOf(" : ", System.StringComparison.Ordinal); if (k < 0) continue;
                string[] tete = ligne.Substring(0, k).Split(' '), morceaux = ligne.Substring(k + 3).Split(';'); var s = new Signe { l = float.Parse(tete[1], inv), traces = new Trace[morceaux.Length] };
                for (int i = 0; i < morceaux.Length; i++)
                {
                    string[] pts = morceaux[i].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries); bool z = pts[pts.Length - 1] == "z"; int n = z ? pts.Length - 1 : pts.Length;
                    var t = new Trace { p = new Vector2[n], r = new float[n], ferme = z };
                    for (int j = 0; j < n; j++) { string[] v = pts[j].Split(','); t.p[j] = new Vector2(float.Parse(v[0], inv), float.Parse(v[1], inv)); t.r[j] = v.Length > 2 ? float.Parse(v[2], inv) : 0.06f; }
                    s.traces[i] = t;
                }
                police[tete[0]] = s;
            }
            return police;
        }

        /// Cintre les coudes d'un tracé : chaque angle devient un arc.
        internal static List<Vector2> Cintrer(Trace t)
        {
            int n = t.p.Length; var o = new List<Vector2>();
            void Point(Vector2 q) { if (o.Count == 0 || (o[o.Count - 1] - q).magnitude > 1e-3f) o.Add(q); }
            for (int i = 0; i < n; i++)
            {
                Vector2 x = t.p[i]; if (!t.ferme && (i == 0 || i == n - 1)) { Point(x); continue; }
                Vector2 a = t.p[(i + n - 1) % n] - x, b = t.p[(i + 1) % n] - x; float la = a.magnitude, lb = b.magnitude; a /= la; b /= lb;
                float angle = Mathf.Acos(Mathf.Clamp(-Vector2.Dot(a, b), -1f, 1f)), s = Mathf.Min(t.r[i], Mathf.Min(!t.ferme && i == 1 ? la : la / 2f, !t.ferme && i == n - 2 ? lb : lb / 2f)), w = Mathf.Cos(angle / 2f);
                Vector2 p0 = x + a * s, p2 = x + b * s; int k = Mathf.Max(1, Mathf.CeilToInt(angle / 0.35f));
                for (int j = 0; j <= k; j++) { float u = j / (float)k, A = (1f - u) * (1f - u), B = 2f * u * (1f - u) * w, C = u * u; Point((p0 * A + x * B + p2 * C) / (A + B + C)); }
            }
            if (t.ferme) o.Add(o[0]);
            return o;
        }

        static Trace Rectangle(float l, float h, float r) => new Trace { p = new[] { new Vector2(-l / 2f, -h / 2f), new Vector2(-l / 2f, h / 2f), new Vector2(l / 2f, h / 2f), new Vector2(l / 2f, -h / 2f) }, r = new[] { r, r, r, r }, ferme = true };
        static Vector2[] ContourCroix(float c, float bras) { float a = c / 2f, b = bras / 2f; return new[] { new Vector2(-b, -a), new Vector2(-b, -b), new Vector2(-a, -b), new Vector2(-a, b), new Vector2(-b, b), new Vector2(-b, a), new Vector2(b, a), new Vector2(b, b), new Vector2(a, b), new Vector2(a, -b), new Vector2(b, -b), new Vector2(b, -a) }; }
        static Vector2[] ContourCarotte(float l, float h) { float x = l / 2f, y = h / 2f, m = h * 0.2f; return new[] { new Vector2(-l * 0.13f, -y), new Vector2(-x, -m), new Vector2(-x, m), new Vector2(-l * 0.13f, y), new Vector2(l * 0.13f, y), new Vector2(x, m), new Vector2(x, -m), new Vector2(l * 0.13f, -y) }; }
        static Trace Ferme(Vector2[] p, float r) { var t = new Trace { p = p, r = new float[p.Length], ferme = true }; for (int i = 0; i < p.Length; i++) t.r[i] = r; return t; }

        /// Une face d'enseigne : repère vu par celui qui la regarde (droite à sa droite).
        struct Face
        {
            public Vector3 o, droite, dehors;
            public Face(Vector3 o, Vector3 dehors) { this.o = o; this.dehors = dehors; droite = Vector3.Cross(Vector3.up, -dehors); }
            public Vector3 V(Vector2 p, float d) => o + droite * p.x + Vector3.up * p.y + dehors * d;
        }

        sealed class Atelier
        {
            public Dictionary<string, Signe> police; public List<Canal> canaux; public System.Random rng; public Enseigne e; public int numero;

            int NouveauCanal(char etat) { canaux.Add(new Canal { etat = etat, enseigne = numero, graine = (float)rng.NextDouble() * 50f }); e.canaux++; return canaux.Count - 1; }

            // --- tôlerie
            static readonly Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
            public void Boite(Vector3 c, Vector3 taille)
            {
                Forme f = e.tole;
                for (int a = 0; a < 3; a++) for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 n = axes[a] * s, u = a == 0 ? Vector3.forward : Vector3.right, v = a == 1 ? Vector3.forward : Vector3.up;
                        float lu = Mathf.Abs(Vector3.Dot(u, taille)) / 2f, lv = Mathf.Abs(Vector3.Dot(v, taille)) / 2f; Vector3 m = c + n * (Mathf.Abs(Vector3.Dot(n, taille)) / 2f); int k = f.P.Count;
                        for (int i = 0; i < 4; i++) { Vector3 p = m + u * ((i == 1 || i == 2) ? lu : -lu) + v * (i >= 2 ? lv : -lv); f.Som(p, n, new Vector4(Vector3.Dot(p, u) * 0.8f + 0.13f, Vector3.Dot(p, v) * 0.8f, 0f, 0f), Color.white); }
                        f.Quad(k, k + 1, k + 2, k + 3);
                    }
            }
            public void Barre(Vector3 a, Vector3 b, float r, int cotes = 8) { Cylindre(e.tole, a, b, r, cotes, Color.white, -1); }
            static void Cylindre(Forme f, Vector3 a, Vector3 b, float r, int cotes, Color c, int canal)
            {
                Vector3 d = b - a; float l = d.magnitude; if (l < 1e-4f) return; d /= l; Vector3 u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(d, u); int k = f.P.Count;
                for (int i = 0; i <= cotes; i++)
                {
                    float t = i * 2f * Mathf.PI / cotes; Vector3 n = u * Mathf.Cos(t) + v * Mathf.Sin(t); float s = i * r * 5f / cotes;
                    f.Som(a + n * r, n, canal < 0 ? new Vector4(s, 0f, 0f, 0f) : new Vector4(canal, r, 0f, 0f), c); f.Som(b + n * r, n, canal < 0 ? new Vector4(s, l * 0.8f, 0f, 0f) : new Vector4(canal, r, 0f, 0f), c);
                }
                for (int i = 0; i < cotes; i++) f.Quad(k + i * 2, k + i * 2 + 1, k + i * 2 + 3, k + i * 2 + 2);
                if (canal >= 0) return;
                for (int s = 0; s < 2; s++)
                {
                    Vector3 n = s == 0 ? -d : d; int m = f.Som(s == 0 ? a : b, n, Vector4.zero, c);
                    for (int i = 0; i <= cotes; i++) { float t = i * 2f * Mathf.PI / cotes; Vector3 q = u * Mathf.Cos(t) + v * Mathf.Sin(t); f.Som((s == 0 ? a : b) + q * r, n, new Vector4(Mathf.Cos(t) * r, Mathf.Sin(t) * r, 0f, 0f), c); }
                    for (int i = 0; i < cotes; i++) f.Tri(m, m + 1 + i, m + 2 + i);
                }
            }
            /// Caisson à deux faces découpé dans un contour vu depuis son centre, avec un rebord en cornière rouillée.
            public void Caisson(Vector3 c, Vector3 dehors, Vector2[] contour, float ep)
            {
                Forme f = e.tole; int n = contour.Length;
                for (int s = -1; s <= 1; s += 2)
                {
                    var face = new Face(c, dehors * s); int m = f.Som(face.V(Vector2.zero, ep / 2f), face.dehors, Uv(Vector2.zero), Color.white);
                    foreach (Vector2 p in contour) f.Som(face.V(p, ep / 2f), face.dehors, Uv(p), Color.white);
                    for (int i = 0; i < n; i++) f.Tri(m, m + 1 + i, m + 1 + (i + 1) % n);
                }
                Fer(true); var av = new Face(c, dehors); float h = ep / 2f + 0.03f;
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = contour[i], b = contour[(i + 1) % n], d = (b - a).normalized, q = new Vector2(-d.y, d.x) * 0.015f; a -= d * 0.015f; b += d * 0.015f; float l = (b - a).magnitude;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 no = (av.droite * q.x + Vector3.up * q.y).normalized * s; int k = f.P.Count; Rang(a + q * s, -h, 0f, 0f); Rang(b + q * s, -h, l, 0f); Rang(b + q * s, h, l, 0.3f); Rang(a + q * s, h, 0f, 0.3f); f.Quad(k, k + 1, k + 2, k + 3);
                        no = dehors * s; k = f.P.Count; Rang(a - q, h * s, 0f, 0f); Rang(b - q, h * s, l, 0f); Rang(b + q, h * s, l, 0.03f); Rang(a + q, h * s, 0f, 0.03f); f.Quad(k, k + 1, k + 2, k + 3);
                        void Rang(Vector2 p, float prof, float tu, float tv) => f.Som(av.V(p, prof), no, new Vector4(tu, tv, 0f, 0f), Color.white);
                    }
                }
                Fer(false);
            }
            static Vector4 Uv(Vector2 p) => new Vector4(p.x * 0.8f + 0.37f, p.y * 0.8f + 0.2f, 0f, 0f);

            /// Tout ce qui suit est en fer rouillé (seconde matière de la tôle).
            public void Fer(bool oui) { e.tole.Vers = oui ? e.tole.I2 : e.tole.I; }

            /// Câble électrique qui pend entre deux points.
            public void Cable(Vector3 a, Vector3 b, float fleche, float r = 0.011f) { Vector3 p = a; for (int i = 1; i <= 8; i++) { float t = i / 8f; Vector3 q = a + (b - a) * t + Vector3.down * (fleche * 4f * t * (1f - t)); Barre(p, q, r, 5); p = q; } }

            // --- verre
            /// Un tube cintré ; ses bouts libres ont une électrode noircie qui plonge dans la tôle.
            void Tube(Face f, List<Vector2> l, bool ferme, float r, int canal, Color c)
            {
                const int cotes = 7; const float d = Ecart; Forme v = e.verre; int n = l.Count, k = v.P.Count; if (n < 2) return; float total = 0f; for (int i = 1; i < n; i++) total += (l[i] - l[i - 1]).magnitude; float s = 0f;
                for (int i = 0; i < n; i++)
                {
                    if (i > 0) s += (l[i] - l[i - 1]).magnitude;
                    Vector2 cote = Cote(l, i, ferme); Vector3 travers = f.droite * cote.x + Vector3.up * cote.y; float bout = ferme ? 1f : Mathf.Min(s, total - s);
                    for (int j = 0; j <= cotes; j++) { float t = j * 2f * Mathf.PI / cotes; v.Som(f.V(l[i], d) + (travers * Mathf.Cos(t) + f.dehors * Mathf.Sin(t)) * r, travers.normalized * Mathf.Cos(t) + f.dehors * Mathf.Sin(t), new Vector4(canal, r, bout, 0f), c); }
                }
                for (int i = 0; i + 1 < n; i++) for (int j = 0; j < cotes; j++) { int a = k + i * (cotes + 1) + j; v.Quad(a, a + 1, a + cotes + 2, a + cotes + 1); }
                if (!ferme) { Cylindre(v, f.V(l[0], d + r * 0.6f), f.V(l[0], 0f), r * 1.15f, 6, c, canal); Cylindre(v, f.V(l[n - 1], d + r * 0.6f), f.V(l[n - 1], 0f), r * 1.15f, 6, c, canal); }
                // entretoises tous les ~45 cm
                int combien = Mathf.Max(ferme ? 3 : 1, Mathf.RoundToInt(total / 0.45f)); float but = total / combien * 0.5f; s = 0f; Fer(true);
                for (int i = 1; i < n; i++) { float g = (l[i] - l[i - 1]).magnitude; while (but <= s + g && but < total) { Vector2 q = Vector2.Lerp(l[i - 1], l[i], (but - s) / g); Barre(f.V(q, 0f), f.V(q, d - r * 0.6f), 0.005f, 5); but += total / combien; } s += g; }
                Fer(false);
            }
            static Vector2 Cote(List<Vector2> l, int i, bool ferme)
            {
                int n = l.Count; Vector2 a = i > 0 ? l[i] - l[i - 1] : ferme ? l[0] - l[n - 2] : l[1] - l[0], b = i < n - 1 ? l[i + 1] - l[i] : ferme ? l[1] - l[0] : a; a = a.normalized; b = b.normalized;
                Vector2 t = (a + b).normalized; if (t.sqrMagnitude < 0.5f) t = b; return new Vector2(-t.y, t.x) / Mathf.Max(0.6f, Vector2.Dot(t, b));
            }
            /// Ruban de lueur posé juste devant la tôle, sous le tube.
            void Ruban(Face f, List<Vector2> l, bool ferme, float w, int canal, Color c)
            {
                Forme v = e.lueur; int n = l.Count, k = v.P.Count; if (n < 2) return; const float d = 0.012f;
                void Rang(Vector2 p, Vector2 q, float bout) { for (int s = -1; s <= 1; s += 2) v.Som(f.V(p + q * (w * s), d), f.dehors, new Vector4(canal, s, bout, 0f), c); }
                if (!ferme) Rang(l[0] + (l[0] - l[1]).normalized * w, Cote(l, 0, false), -1f);
                for (int i = 0; i < n; i++) Rang(l[i], Cote(l, i, ferme), 0f);
                if (!ferme) Rang(l[n - 1] + (l[n - 1] - l[n - 2]).normalized * w, Cote(l, n - 1, false), 1f);
                int m = (v.P.Count - k) / 2; for (int i = 0; i + 1 < m; i++) v.Quad(k + i * 2, k + i * 2 + 1, k + i * 2 + 3, k + i * 2 + 2);
            }
            /// Voile de couleur dans l'air autour de l'enseigne.
            void Brume(Face f, float l, float h, float d, int canal, Color c) { Forme v = e.lueur; int k = v.P.Count; for (int i = 0; i < 4; i++) { float x = i == 1 || i == 2 ? 1f : -1f, y = i >= 2 ? 1f : -1f; v.Som(f.V(new Vector2(x * l, y * h), d), f.dehors, new Vector4(canal, x, y, 1f), Lineaire(c)); } v.Quad(k, k + 1, k + 2, k + 3); }

            static Color Lineaire(Color c) => new Color(Mathf.Pow(c.r, 2.2f), Mathf.Pow(c.g, 2.2f), Mathf.Pow(c.b, 2.2f), 1f);

            void Poser(Face f, Trace t, Vector2 o, float sx, float sy, int canal, Color c, float r, bool casse = false)
            {
                var g = new Trace { p = new Vector2[t.p.Length], r = new float[t.p.Length], ferme = t.ferme }; for (int i = 0; i < t.p.Length; i++) { g.p[i] = o + new Vector2(t.p[i].x * sx, t.p[i].y * sy); g.r[i] = t.r[i] * Mathf.Min(sx, sy); }
                List<Vector2> l = Cintrer(g); Color lin = Lineaire(c); char etat = canaux[canal].etat;
                if (!casse) { Tube(f, l, t.ferme, r, canal, lin); if (etat != 'm' && etat != 'c') Ruban(f, l, t.ferme, LargeurLueur * Mathf.Clamp(sy / 0.6f, 0.45f, 1f), canal, lin); return; }
                // verre cassé : il manque le milieu du tube
                float total = 0f; for (int i = 1; i < l.Count; i++) total += (l[i] - l[i - 1]).magnitude; Tube(f, Tronc(l, 0f, total * 0.3f), false, r, canal, lin); Tube(f, Tronc(l, total * 0.72f, total), false, r, canal, lin);
            }
            static List<Vector2> Tronc(List<Vector2> l, float a, float b)
            {
                var o = new List<Vector2>(); float s = 0f;
                for (int i = 1; i < l.Count; i++) { float g = (l[i] - l[i - 1]).magnitude, t0 = Mathf.Clamp01((a - s) / g), t1 = Mathf.Clamp01((b - s) / g); if (t1 > t0) { if (o.Count == 0) o.Add(Vector2.Lerp(l[i - 1], l[i], t0)); o.Add(Vector2.Lerp(l[i - 1], l[i], t1)); } s += g; }
                return o;
            }
            void Dessiner(Face f, string nom, Vector2 o, float sx, float sy, int canal, Color c, float r)
            {
                if (!police.TryGetValue(nom, out Signe s)) return; int longue = 0; float max = 0f;
                for (int i = 0; i < s.traces.Length; i++) { float l = 0f; Vector2[] p = s.traces[i].p; for (int j = 1; j < p.Length; j++) l += (p[j] - p[j - 1]).magnitude; if (l > max) { max = l; longue = i; } }
                for (int i = 0; i < s.traces.Length; i++) Poser(f, s.traces[i], o, sx, sy, canal, c, r, canaux[canal].etat == 'c' && i == longue);
            }

            public void Construire(Modele m, FacadeRue fa, float mur, float haut)
            {
                e.m = m; float v = fa.Vers, x = fa.x + m.dx; var lettres = new int[m.mot.Length]; for (int i = 0; i < lettres.Length; i++) lettres[i] = NouveauCanal(m.etats[i]);
                if (m.genre == Genre.Toit) { Toit(m, fa, x, mur, haut, lettres); return; }
                int cadre = NouveauCanal(m.etatCadre), extra = m.genre == Genre.Croix ? NouveauCanal('b') : m.genre == Genre.Potence ? NouveauCanal('f') : cadre;
                const float ep = 0.2f; const float recul = 0.32f; var c = new Vector3(x, m.y + m.h / 2f, mur + v * (recul + m.l / 2f)); e.centre = c;
                Vector2[] contour = m.genre == Genre.Croix ? ContourCroix(m.l, m.l * 0.38f) : m.genre == Genre.Carotte ? ContourCarotte(m.l, m.h) : Rectangle(m.l, m.h, 0f).p; Caisson(c, Vector3.right, contour, ep);
                for (int s = -1; s <= 1; s += 2)
                {
                    var f = new Face(c + Vector3.right * (s * ep / 2f), Vector3.right * s); int moyen = lettres.Length > 0 ? lettres[0] : cadre;
                    switch (m.genre)
                    {
                        case Genre.Drapeau:
                            {
                                Poser(f, Rectangle(m.l - 0.13f, m.h - 0.13f, 0.1f), Vector2.zero, 1f, 1f, cadre, m.cadre, RayonTube * 0.85f, m.etatCadre == 'm');
                                float unites = 0f; foreach (char k in m.mot) unites += Haut(k); float libre = m.h - 0.5f, hl = Mathf.Min(0.8f, libre / (unites + 0.26f * (m.mot.Length - 1))), jeu = (libre - hl * unites) / (m.mot.Length - 1), y = m.h / 2f - 0.25f, sx = Mathf.Min((m.l - 0.42f) / 0.64f, hl * 1.05f);
                                for (int i = 0; i < m.mot.Length; i++) { string g = m.mot[i].ToString(); y -= hl * Haut(m.mot[i]); Dessiner(f, g, new Vector2(-police[g].l * sx / 2f, y), sx, hl, lettres[i], m.lettres, RayonTube); y -= jeu; }
                                break;
                            }
                        case Genre.Potence:
                            Poser(f, Rectangle(m.l - 0.12f, m.h - 0.12f, 0.12f), Vector2.zero, 1f, 1f, cadre, m.cadre, RayonTube * 0.8f); Mot(f, m, lettres, -m.h * 0.37f, m.l - 0.4f, 0.36f);
                            Dessiner(f, "tasse", new Vector2(-0.17f, 0.12f), 0.38f, 0.38f, extra, Rouge, RayonTube * 0.8f); break;
                        case Genre.Croix:
                            Poser(f, Ferme(ContourCroix(m.l - 0.13f, m.l * 0.38f - 0.13f), 0.03f), Vector2.zero, 1f, 1f, cadre, m.cadre, RayonTube); Poser(f, Ferme(ContourCroix(m.l * 0.68f, m.l * 0.38f - 0.29f), 0.02f), Vector2.zero, 1f, 1f, extra, m.lettres, RayonTube * 0.85f); break;
                        case Genre.Carotte:
                            Poser(f, Ferme(ContourCarotte(m.l - 0.15f, m.h - 0.15f), 0.06f), Vector2.zero, 1f, 1f, cadre, m.cadre, RayonTube); Mot(f, m, lettres, -0.12f, m.l - 0.24f, 0.24f); moyen = cadre; break;
                    }
                    Brume(f, m.l * 0.5f + 0.75f, m.h * 0.5f + 0.8f, 0.02f, moyen, m.lettres);
                }
                // potences scellées au mur, hauban, transformateur et câble
                Fer(true); float zc = c.z - v * m.l * 0.5f, demi = m.genre == Genre.Croix ? 0.12f : m.genre == Genre.Carotte ? 0.2f : m.h / 2f - 0.18f;
                for (int s = -1; s <= 1; s += 2)
                {
                    float y = c.y + s * demi; Boite(new Vector3(x, y, mur + v * 0.012f), new Vector3(0.16f, 0.2f, 0.024f)); Barre(new Vector3(x, y, mur), new Vector3(x, y, zc + v * 0.02f), 0.022f);
                    for (int b = 0; b < 4; b++) { float bx = x + (b % 2 == 0 ? -0.05f : 0.05f), by = y + (b < 2 ? -0.07f : 0.07f); Barre(new Vector3(bx, by, mur + v * 0.02f), new Vector3(bx, by, mur + v * 0.038f), 0.011f, 6); }
                }
                var anneau = new Vector3(x, c.y + m.h / 2f, c.z + (m.genre == Genre.Carotte || m.genre == Genre.Croix ? 0f : v * m.l * 0.3f)); Barre(anneau, new Vector3(x, anneau.y + 0.45f, mur), 0.007f, 5); Barre(anneau + Vector3.down * 0.02f, anneau + Vector3.up * 0.04f, 0.018f, 6);
                float yt = m.y + 0.37f, vers = m.dx > 0f ? -1f : 1f; Boite(new Vector3(x + vers * 0.34f, yt, mur + v * 0.07f), new Vector3(0.26f, 0.32f, 0.14f)); Cable(new Vector3(x + vers * 0.24f, yt - 0.15f, mur + v * 0.08f), new Vector3(x, c.y - (m.genre == Genre.Croix ? 0.18f : m.genre == Genre.Carotte ? 0.35f : m.h / 2f - 0.05f), zc + v * 0.03f), 0.12f); Fer(false);
                e.lampes = new Vector3[m.lumens.Length]; for (int i = 0; i < e.lampes.Length; i++) e.lampes[i] = new Vector3(x + (i == 1 ? -0.45f : 0.45f) * vers, i == 0 ? m.y + Mathf.Min(0.5f, m.h * 0.3f) : m.y + m.h * 0.75f, c.z + v * (m.l * 0.5f + 0.35f));
            }

            static float Haut(char c) => c == 'É' || c == 'Ô' ? 1.29f : 1f;

            void Mot(Face f, Modele m, int[] lettres, float y, float largeur, float hmax)
            {
                float u = 0f; const float jeu = 0.3f; foreach (char k in m.mot) u += police[k.ToString()].l + jeu; u -= jeu; float h = Mathf.Min(hmax, largeur / u), x = -u * h / 2f;
                for (int i = 0; i < m.mot.Length; i++) { string g = m.mot[i].ToString(); Dessiner(f, g, new Vector2(x, y), h, h, lettres[i], m.lettres, m.genre == Genre.Toit ? RayonTube * 1.15f : RayonTube * Mathf.Clamp(h / 0.36f, 0.72f, 1f)); x += (police[g].l + jeu) * h; }
            }

            /// Lettres sur châssis de fer au bord du toit.
            void Toit(Modele m, FacadeRue fa, float x, float mur, float haut, int[] lettres)
            {
                float v = fa.Vers, y0 = haut + m.y, z = mur - v * 0.35f; e.centre = new Vector3(x, y0 + m.h / 2f, z); var f = new Face(e.centre, new Vector3(0f, 0f, v)); float u = 0f; foreach (char k in m.mot) u += police[k.ToString()].l + 0.3f; u -= 0.3f; float h = Mathf.Min(m.h, m.l / u), l = u * h;
                // une tôle derrière chaque lettre, deux traverses, montants et jambes de force
                float px = -l / 2f, bas = -m.h / 2f - m.y - 0.1f;
                foreach (char k in m.mot) { float lg = police[k.ToString()].l * h; Boite(f.V(new Vector2(px + lg / 2f, 0f), -0.03f), new Vector3(lg + 0.17f, m.h + 0.16f, 0.05f)); px += lg + 0.3f * h; }
                Fer(true); foreach (float y in new[] { -m.h * 0.32f, m.h * 0.32f }) Boite(f.V(new Vector2(0f, y), -0.085f), new Vector3(l + 0.5f, 0.05f, 0.05f));
                for (int i = 0; i < 4; i++) { float bx = (i / 3f - 0.5f) * (l + 0.2f); Barre(f.V(new Vector2(bx, bas), -0.12f), f.V(new Vector2(bx, m.h / 2f), -0.12f), 0.026f); Barre(f.V(new Vector2(bx, m.h * 0.32f), -0.12f), f.V(new Vector2(bx, bas), -1.05f), 0.018f, 6); }
                Boite(f.V(new Vector2(l * 0.5f - 0.3f, -m.h / 2f - 0.2f), -0.24f), new Vector3(0.36f, 0.24f, 0.2f)); Vector3 av = f.V(new Vector2(l * 0.5f - 0.3f, -m.h / 2f - 0.1f), -0.14f);
                for (int i = m.mot.Length - 1; i >= 0; i--) { Vector3 q = f.V(new Vector2((i + 0.5f) / m.mot.Length * l - l / 2f, -m.h * 0.45f), -0.1f); Cable(av, q, 0.09f, 0.009f); av = q; }
                Fer(false); Mot(f, m, lettres, -h / 2f, m.l, m.h); Brume(f, l / 2f + 0.8f, m.h / 2f + 0.8f, 0.02f, lettres[0], m.lettres); e.lampes = new[] { f.V(new Vector2(-l * 0.15f, -0.35f), 1.1f) };
            }
        }

        /// Toutes les enseignes, en coordonnées du plan. mur : cote z réelle du mur (NaN = bâtiment en ruine, pas d'enseigne).
        internal static List<Enseigne> Fabriquer(string texte, System.Func<Modele, FacadeRue, float> mur, List<Canal> canaux)
        {
            var police = Lire(texte); var liste = new List<Enseigne>(); var rng = new System.Random(1958);
            foreach (Modele m in Modeles)
                foreach (FacadeRue f in FacadeRue.Toutes)
                {
                    if (f.nom != m.facade) continue; float z = mur(m, f); if (float.IsNaN(z)) continue;
                    var e = new Enseigne(); new Atelier { police = police, canaux = canaux, rng = rng, e = e, numero = liste.Count }.Construire(m, f, z, f.hauteur); liste.Add(e);
                }
            return liste;
        }

        // ------------------------------------------------------------ mise en scène
        struct Lampe { public Light l; public int enseigne; public float candelas; }

        /// Centres des enseignes en coordonnées du plan (pour le bourdonnement) ; vide si rien n'est construit.
        public static readonly List<Vector3> Points = new List<Vector3>();

        static readonly int idEtat = Shader.PropertyToID("_RueNeonEtat"), idLisseMax = Shader.PropertyToID("_SmoothnessRemapMax");
        readonly List<Canal> canaux = new List<Canal>(); readonly Vector4[] etats = new Vector4[Canaux / 4]; readonly List<Material> toles = new List<Material>();
        List<Enseigne> enseignes; Lampe[] lampes = new Lampe[0]; Canal[] tubes = new Canal[0]; float[] moyennes = new float[0]; GameObject racine, lueurs; float mouilleVu = -1f;

        public void Construire(RueContexte c)
        {
            Points.Clear(); var police = Resources.Load<TextAsset>("Rue/Neons/police"); if (police == null || c == null || c.racine == null || c.monde == null) return;
            Physics.SyncTransforms(); enseignes = Fabriquer(police.text, (m, f) => Mur(c, m, f), canaux); if (enseignes.Count == 0 || canaux.Count > Canaux) return;
            foreach (Enseigne e in enseignes) foreach (FacadeRue f in FacadeRue.Toutes) if (f.nom == e.m.facade) e.sol = c.Sol(f.x, f.z);
            racine = c.Vide("Vieilles enseignes à tubes", Vector3.zero); lueurs = c.Vide("Lueurs", Vector3.zero, 0f, racine.transform);
            Shader s = Shader.Find("BlightedHorizon/RueNeons"); if (s == null) s = Resources.Load<Shader>("Shaders/RueNeons"); Material verre, lueur = null;
            if (s != null && s.isSupported)
            {
                verre = new Material(s) { name = "Tubes au néon" }; Regler(verre); lueur = new Material(s) { name = "Lueur des tubes", renderQueue = 3000 }; Regler(lueur);
                lueur.SetFloat("_Halo", 1f); lueur.SetFloat("_DstBlend", 1f); lueur.SetFloat("_ZWrite", 0f); lueur.SetFloat("_Cull", 0f); lueur.SetShaderPassEnabled("DepthForwardOnly", false);
            }
            else verre = Mats.Lit(new Color(0.4f, 0.4f, 0.38f), 0.6f); // repli : verre éteint, les lumières restent
            Texture nor = Resources.Load<Texture2D>("Rue/Neons/tole_nor"), masque = Resources.Load<Texture2D>("Rue/Neons/tole_mask"); var parTole = new Dictionary<string, Material>();
            Material Tole(string nom)
            {
                if (parTole.TryGetValue(nom, out Material m)) return m; m = Mats.Lit(nom == "rouille" ? new Color(0.8f, 0.8f, 0.8f) : Color.white, 0.3f, 0f); Mats.Albedo(m, Resources.Load<Texture2D>("Rue/Neons/tole_" + nom)); Mats.Normal(m, nor, 0.8f); Mats.Mask(m, masque, 0.7f, 0f); parTole[nom] = m; toles.Add(m); return m;
            }
            bool basse = c.Qualite <= 0; var liste = new List<Lampe>(); moyennes = new float[enseignes.Count];
            for (int i = 0; i < enseignes.Count; i++)
            {
                Enseigne e = enseignes[i]; Vector3 pied = Vector3.up * e.sol; Points.Add(e.centre + pied); var o = c.Vide("Enseigne " + (e.m.mot.Length > 0 ? e.m.mot : "croix"), pied, 0f, racine.transform);
                var r0 = Rendu(o.transform, "Tôle", e.tole, true, new[] { Tole(e.m.tole), Tole("rouille") }); var r1 = Rendu(o.transform, "Tubes", e.verre, false, new[] { verre });
                if (lueur != null) Rendu(lueurs.transform, "Lueur", e.lueur, false, new[] { lueur }).transform.localPosition = pied;
                // plus rien à dessiner de très loin
                var lod = o.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(0.008f, new Renderer[] { r0, r1 }) }); lod.RecalculateBounds();
                for (int k = 0; k < (basse ? 1 : e.lampes.Length); k++)
                {
                    var g = c.Vide("Lumière de tube", e.lampes[k] + pied, 0f, racine.transform); Light l = Lights.Point(g, Color.Lerp(e.m.lettres, Color.white, 0.12f), 0f, Portee, false); l.enabled = false;
                    var hd = g.GetComponent<HDAdditionalLightData>(); if (hd != null) { hd.volumetricDimmer = Volumetrique; }
                    l.shapeRadius = 0.25f;
                    liste.Add(new Lampe { l = l, enseigne = i, candelas = e.m.lumens[k] * Candela });
                }
                e.tole = e.verre = e.lueur = null;
            }
            lampes = liste.ToArray(); tubes = canaux.ToArray(); lueurs.SetActive(false); if (!VisiblesDeJour) racine.SetActive(false); Shader.SetGlobalVectorArray(idEtat, etats);
        }

        static void Regler(Material m) { m.SetFloat("_Gaine", NitsGaine); m.SetFloat("_Coeur", NitsCoeur); m.SetVector("_Bornes", Bornes); m.SetFloat("_Lueur", Lueur); m.SetFloat("_Voile", Voile); }

        /// Vrai mur sous l'enseigne, ou NaN si le bâtiment est en ruine à cet endroit : rien ne s'accroche au vide.
        static float Mur(RueContexte c, Modele m, FacadeRue f)
        {
            float v = f.Vers, x = f.x + m.dx, sol = c.Sol(f.x, f.z), touche = f.z; bool toit = m.genre == Genre.Toit;
            if (!c.monde.MurDebout(c.racine.TransformPoint(new Vector3(x, sol + (toit ? f.hauteur - 0.3f : m.y + m.h + 0.5f), f.z)), toit ? m.l * 0.5f : 0.35f)) return float.NaN;
            if (toit) return touche;
            for (int i = 0; i < 3; i++)
            {
                Vector3 a = c.racine.TransformPoint(new Vector3(x, sol + Mathf.Lerp(m.y + 0.2f, m.y + m.h - 0.2f, i / 2f), f.z + v * 1.6f)), d = c.racine.TransformDirection(new Vector3(0f, 0f, -v));
                if (!Physics.Raycast(a, d, out RaycastHit t, 2.2f, ~0, QueryTriggerInteraction.Ignore)) continue; float z = c.racine.InverseTransformPoint(t.point).z;
                if (Mathf.Abs(z - f.z) < 0.25f && (z - touche) * v < 0f) touche = z;
            }
            return touche;
        }

        static MeshRenderer Rendu(Transform parent, string nom, Forme f, bool tole, Material[] mats)
        {
            var o = new GameObject(nom); o.transform.SetParent(parent, false); var m = new Mesh { name = nom, indexFormat = IndexFormat.UInt32 }; m.SetVertices(f.P); m.SetNormals(f.N);
            if (tole) { var uv = new List<Vector2>(f.T.Count); foreach (Vector4 t in f.T) uv.Add(new Vector2(t.x, t.y)); m.SetUVs(0, uv); m.subMeshCount = 2; m.SetTriangles(f.I, 0); m.SetTriangles(f.I2, 1); m.RecalculateTangents(); }
            else { m.SetUVs(0, f.T); m.SetColors(f.C); m.SetTriangles(f.I, 0); }
            m.RecalculateBounds(); m.UploadMeshData(true); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = mats; r.shadowCastingMode = tole ? ShadowCastingMode.On : ShadowCastingMode.Off; return r;
        }

        // ------------------------------------------------------------ vie des tubes
        /// Éclat d'un tube selon son état, 0 à 1.
        static float Eclat(char etat, float graine, float t)
        {
            switch (etat)
            {
                case '1': return 0.94f + 0.06f * Mathf.PerlinNoise(t * 5f, graine);
                case 'f': return 0.22f + 0.16f * Mathf.PerlinNoise(t * 3f, graine);
                case 'g':
                    // longues périodes calmes, puis une rafale de ratés
                    if (Mathf.PerlinNoise(t * 0.55f, graine) < 0.56f) return 0.86f + 0.1f * Mathf.PerlinNoise(t * 9f, graine);
                    return Mathf.PerlinNoise(t * 17f, graine + 7f) > 0.5f ? 0.8f : 0.06f;
                case 'b': return Mathf.Repeat(t + graine, 3.2f) < 1.9f ? 0.9f : 0f;
                default: return 0f;
            }
        }

        public void Animer(RueContexte c)
        {
            if (racine == null) return; if (!racine.activeSelf) racine.SetActive(true);
            // la tôle luit quand elle est mouillée
            if (Mathf.Abs(c.Mouille - mouilleVu) > 0.02f) { mouilleVu = c.Mouille; for (int i = 0; i < toles.Count; i++) toles[i].SetFloat(idLisseMax, Mathf.Lerp(0.7f, 1.15f, mouilleVu)); }
            float allume = c.Nuit * Mathf.Clamp01(c.Force), t = c.Temps; bool nuit = allume > 0.02f; if (lueurs.activeSelf != nuit) lueurs.SetActive(nuit);
            for (int i = 0; i < moyennes.Length; i++) moyennes[i] = 0f;
            for (int i = 0; i < tubes.Length; i++)
            {
                Canal k = tubes[i]; Enseigne e = enseignes[k.enseigne]; float f = Mathf.Clamp01((allume - e.m.seuil) / 0.12f), v = 0f;
                if (f > 0f) { v = Eclat(k.etat, k.graine, t); if (f < 1f) v *= Mathf.PerlinNoise(t * 14f, k.graine) < f * 0.9f ? 1f : 0.05f; }
                etats[i >> 2][i & 3] = v; moyennes[k.enseigne] += v / e.canaux;
            }
            Shader.SetGlobalVectorArray(idEtat, etats);
            for (int i = 0; i < lampes.Length; i++) { Lampe l = lampes[i]; if (l.l == null) continue; float v = Mathf.Min(1f, moyennes[l.enseigne] * 1.5f); bool on = v > 0.01f; if (l.l.enabled != on) l.l.enabled = on; if (on) l.l.intensity = l.candelas * Puissance * v; }
        }

        public void Eteindre(RueContexte c)
        {
            if (racine == null) return; for (int i = 0; i < etats.Length; i++) etats[i] = Vector4.zero; Shader.SetGlobalVectorArray(idEtat, etats);
            for (int i = 0; i < lampes.Length; i++) if (lampes[i].l != null) lampes[i].l.enabled = false;
            for (int i = 0; i < toles.Count; i++) toles[i].SetFloat(idLisseMax, 0.7f); mouilleVu = 0f; lueurs.SetActive(false); if (!VisiblesDeJour) racine.SetActive(false);
        }
    }
}
