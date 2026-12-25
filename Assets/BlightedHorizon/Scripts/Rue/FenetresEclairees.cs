using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Une dizaine de fenêtres encore éclairées à Harlow (lampe à pétrole, bougie, bloc de secours, télé qui grésille) et deux vitrines.
    /// Les étages du jeu sont des blocs pleins : la pièce est une image peinte, décalée selon la position de l'œil comme si elle se trouvait
    /// un demi-mètre derrière la vitre. Les fenêtres réelles sont lues dans le maillage « Façade » du bâtiment (rôles « fond », « verre »,
    /// « planche »), les vitrines par lancers de rayon. Rien sur les ruines ni sur les fenêtres barricadées. Visible la nuit seulement.
    /// </summary>
    public sealed class FenetresEclairees : IElementRue
    {
        // ------------------------------------------------------------ réglages
        public static int NombreFenetres = 10, MaxParBatiment = 2;
        /// Luminance des points les plus clairs de l'image, en nits ; la moyenne d'une pièce vaut 5 à 10 fois moins.
        public static float NitsFenetre = 13f, NitsTele = 14f, NitsVitrine = 22f;
        /// Lumières en candelas (unité réelle de Light.intensity) : lumens / 12,57.
        public static float CdVitrineChaude = 34f, CdVitrineFroide = 26f, CdTele = 7f;
        /// Recul apparent de la pièce derrière la vitre, et recul réel des étagères des vitrines (m).
        public static float Recul = 0.5f, ReculVitrine = 0.45f;
        const int Graine = 80817;
        internal const float Piece = 2.1f, SousAppui = 0.1f, Clarte = 0.25f;   // taille réelle d'une case de l'atlas ; bas de fenêtre dans la case ; part de l'image donnée à la couleur de base

        internal enum Feu { Flamme, Tele, Secours, Tube, Fixe }

        // case de l'atlas (4 × 4, de gauche à droite puis de haut en bas) et façon de vaciller
        static readonly (int cas, Feu feu, bool rideau)[] Pieces =
        {
            (0, Feu.Flamme, true), (3, Feu.Tele, false), (4, Feu.Secours, false), (1, Feu.Flamme, true), (6, Feu.Flamme, true), (14, Feu.Flamme, true),
            (7, Feu.Flamme, false), (8, Feu.Tube, true), (2, Feu.Flamme, true), (11, Feu.Flamme, false), (5, Feu.Fixe, true), (10, Feu.Secours, false), (9, Feu.Fixe, false)
        };

        sealed class Fenetre
        {
            public Mesh maille; public MeshRenderer rendu; public Material mat; public Light lampe;
            public Vector2[] uv; public Feu feu; public float x, y, plan, vers, l, h, nits, cd, alea, seuil, dernier = -1f; public int cas;
            // bâtiment d'une vitrine : l'étagère disparaît quand la caméra y entre
            public bool vitrine; public float bx, bl;
            public SolideRue solide;
        }

        internal struct Trou { public float x, y, plan, l, h; public bool entiere; }

        readonly List<Fenetre> tout = new List<Fenetre>();
        readonly RaycastHit[] touches = new RaycastHit[24];
        Texture2D atlas; Transform groupe; bool visible; Vector3 oeil = new Vector3(1e6f, 0f, 0f);

        // ------------------------------------------------------------ construction
        public void Construire(RueContexte c)
        {
            tout.Clear(); visible = false;
            atlas = Resources.Load<Texture2D>("Rue/FenetresEclairees/interieurs");
            if (atlas == null || c.racine == null || c.monde == null) return;
            groupe = c.Vide("Fenêtres éclairées", Vector3.zero).transform;
            Physics.SyncTransforms();
            var h = new System.Random(Graine);
            var trous = new List<(Trou t, FacadeRue f)>(); var debout = new Dictionary<string, Transform>();
            foreach (FacadeRue f in FacadeRue.Toutes)
            {
                Transform b = Batiment(c, f);
                // un immeuble effondré n'a plus de bloc « Étages » : ni fenêtres ni vitrine
                if (b == null || b.Find("Étages") == null) continue;
                debout[f.nom] = b;
                foreach (Trou t in Lire(c, b, f))
                    if (c.monde.MurDebout(c.racine.TransformPoint(new Vector3(t.x, t.y + t.h, f.z)), t.l * 0.6f)) trous.Add((t, f));
            }
            for (int i = trous.Count - 1; i > 0; i--) { int k = h.Next(i + 1); (trous[i], trous[k]) = (trous[k], trous[i]); }
            Choisir(c, trous, h);
            Vitrine(c, debout, new[] { "cafe", "hotel", "boulangerie" }, 12, Feu.Fixe, CdVitrineChaude, new Color(1f, 0.66f, 0.36f));
            Vitrine(c, debout, new[] { "pharmacie", "epicerie", "banque" }, 13, Feu.Tube, CdVitrineFroide, new Color(0.8f, 0.95f, 1f));
            Montrer(false);
        }

        /// Racine du bâtiment derrière une façade : on touche un de ses murs au-dessus des portes.
        Transform Batiment(RueContexte c, FacadeRue f)
        {
            float s = f.Vers, y = c.Sol(f.x, f.z) + 2.75f; Vector3 dir = c.racine.TransformDirection(new Vector3(0f, 0f, -s));
            for (int k = 0; k < 5; k++)
            {
                float dx = (k % 2 == 0 ? 1f : -1f) * ((k + 1) / 2) * f.largeur * 0.18f;
                int n = Physics.RaycastNonAlloc(c.racine.TransformPoint(new Vector3(f.x + dx, y, f.z + s * 0.6f)), dir, touches, 1f, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++) { Transform t = touches[i].transform; if (t.name == "Mur" && t.parent != null) return t.parent; }
            }
            return null;
        }

        /// Fenêtres d'étage d'une façade, lues dans le maillage détaillé posé par le générateur. Les fenêtres condamnées sont écartées.
        static List<Trou> Lire(RueContexte c, Transform b, FacadeRue f)
        {
            var l = new List<Trou>(); Transform fa = b.Find("Façade"); if (fa == null) return l;
            var fond = new List<Vector4>();   // xmin, xmax, ymin, ymax
            float s = f.Vers, plan = f.z * s;
            Vector3[] v = Sommets(c, fa, "fond", out _, out Matrix4x4 m); if (v == null) return l;
            foreach (Vector3 o in v)
            {
                Vector3 p = m.MultiplyPoint3x4(o); if (Mathf.Abs(p.z * s - plan) > 0.06f) continue;
                int k = 0;
                for (; k < fond.Count; k++)
                {
                    Vector4 q = fond[k];
                    if (p.x > q.y - 1.25f && p.x < q.x + 1.25f && p.y > q.w - 1.5f && p.y < q.z + 1.5f) { fond[k] = new Vector4(Mathf.Min(q.x, p.x), Mathf.Max(q.y, p.x), Mathf.Min(q.z, p.y), Mathf.Max(q.w, p.y)); break; }
                }
                if (k == fond.Count) fond.Add(new Vector4(p.x, p.x, p.y, p.y));
            }
            var verre = new float[fond.Count]; var barre = new bool[fond.Count];
            v = Sommets(c, fa, "verre", out int[] tri, out m);
            if (v != null)
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    Vector3 p = m.MultiplyPoint3x4(v[tri[i]]), q = m.MultiplyPoint3x4(v[tri[i + 1]]), r = m.MultiplyPoint3x4(v[tri[i + 2]]), g = (p + q + r) / 3f;
                    int k = Dans(fond, g); if (k >= 0 && Mathf.Abs(g.z * s - plan) < 0.3f) verre[k] += Mathf.Abs((q.x - p.x) * (r.y - p.y) - (r.x - p.x) * (q.y - p.y)) / 4f;   // deux faces par vitre
                }
            v = Sommets(c, fa, "planche", out _, out m);
            if (v != null) foreach (Vector3 o in v) { Vector3 p = m.MultiplyPoint3x4(o); int k = Dans(fond, p); if (k >= 0 && Mathf.Abs(p.z * s - plan) < 0.4f) barre[k] = true; }
            for (int k = 0; k < fond.Count; k++)
            {
                Vector4 q = fond[k]; if (barre[k] || q.y - q.x < 1f || q.w - q.z < 1.2f) continue;
                // devant la vitre entière (opaque dans le jeu) ou devant le fond noir, toujours derrière les montants
                l.Add(verre[k] > 0.8f ? new Trou { x = (q.x + q.y) / 2f, y = q.z + 0.05f, plan = plan + 0.0985f, l = 1.1f, h = 1.35f, entiere = true }
                                      : new Trou { x = (q.x + q.y) / 2f, y = q.z, plan = plan + 0.014f, l = 1.2f, h = 1.45f });
            }
            return l;
        }

        static int Dans(List<Vector4> l, Vector3 p) { for (int k = 0; k < l.Count; k++) { Vector4 q = l[k]; if (p.x > q.x - 0.02f && p.x < q.y + 0.02f && p.y > q.z - 0.02f && p.y < q.w + 0.02f) return k; } return -1; }

        static Vector3[] Sommets(RueContexte c, Transform fa, string role, out int[] tri, out Matrix4x4 m)
        {
            tri = null; m = Matrix4x4.identity; Transform t = fa.Find(role + " (détaillé)"); if (t == null) return null;
            var mf = t.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return null;
            m = c.racine.worldToLocalMatrix * t.localToWorldMatrix; tri = mf.sharedMesh.triangles; return mf.sharedMesh.vertices;
        }

        /// Une fenêtre par bâtiment debout, puis une deuxième là où il en reste ; de préférence des vitres entières.
        void Choisir(RueContexte c, List<(Trou t, FacadeRue f)> trous, System.Random h)
        {
            var parBat = new Dictionary<string, int>(); var pris = new bool[trous.Count]; int n = 0;
            for (int tour = 0; tour < MaxParBatiment * 2 && n < NombreFenetres; tour++)
                for (int i = 0; i < trous.Count && n < NombreFenetres; i++)
                {
                    var (t, f) = trous[i]; parBat.TryGetValue(f.nom, out int deja);
                    if (pris[i] || deja > tour / 2 || (tour % 2 == 0 && !t.entiere)) continue;
                    pris[i] = true; parBat[f.nom] = deja + 1; Poser(c, t, f, Pieces[n % Pieces.Length], h); n++;
                }
        }

        void Poser(RueContexte c, Trou t, FacadeRue f, (int cas, Feu feu, bool rideau) p, System.Random h)
        {
            var d = new Dessin { droite = -f.Vers, vers = f.Vers };
            d.Quad(t.x, t.y, t.plan, t.l, t.h, Vector2.zero, Vector2.zero);   // la pièce : coordonnées de texture refaites selon l'œil
            if (p.rideau) Rideaux(d, t, h);
            Fenetre e = Finir(d, "Fenêtre " + f.nom, p.cas, p.feu, t.entiere ? 0.86f : 0.3f);
            e.x = t.x; e.y = t.y; e.plan = t.plan; e.vers = f.Vers; e.l = t.l; e.h = t.h; e.seuil = 0.15f + 0.45f * (float)h.NextDouble();
            e.nits = (p.feu == Feu.Tele ? NitsTele : NitsFenetre) * (0.75f + 0.25f * (float)h.NextDouble());
            if (p.feu != Feu.Tele) return;
            // la lueur bleue de la télé sort un peu et accroche la pluie
            GameObject o = c.Vide("Lueur de télé", new Vector3(t.x, t.y + t.h * 0.5f, (t.plan + 0.25f) * f.Vers), 0f, groupe);
            o.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -0.55f, f.Vers * 0.85f));
            Eclairer(e, o, new Color(0.45f, 0.68f, 1f), CdTele, 7f);
        }

        static void Eclairer(Fenetre e, GameObject o, Color couleur, float cd, float portee)
        {
            Light l = Lights.Spot(o, couleur, cd, portee, 125f, 40f, shadows: false); var hd = o.GetComponent<HDAdditionalLightData>();
            if (hd != null) hd.volumetricDimmer = 0f;
            l.intensity = 0f; e.lampe = l; e.cd = cd;
        }

        internal static void Rideaux(Dessin d, Trou t, System.Random h)
        {
            float Al(float a, float b) => a + (b - a) * (float)h.NextDouble();
            float z = t.plan + 0.006f; int g = h.Next(3);
            if (g == 2)
            {
                // store à lames resté coincé de travers
                float bas = Al(0.42f, 0.62f), biais = Al(-0.09f, 0.09f), yh = t.y + t.h, yb = t.y + t.h * bas, a = t.x - d.droite * t.l / 2f, b = t.x + d.droite * t.l / 2f;
                d.Quatre(new Vector3(a, yb - biais, z), new Vector3(a, yh, z), new Vector3(b, yh, z), new Vector3(b, yb + biais, z),
                    Case(15, 0.01f, 0.01f + 0.48f * bas), Case(15, 0.01f, 0.49f), Case(15, 0.49f, 0.49f), Case(15, 0.49f, 0.01f + 0.48f * bas));
                return;
            }
            // deux pans inégaux, bord ondulé, l'un parfois déchiré à mi-hauteur
            float u0 = g == 0 ? 0.01f : 0.51f; const int n = 10;
            for (int cote = -1; cote <= 1; cote += 2)
            {
                float large = Al(0.14f, 0.4f) * t.l, phase = Al(0f, 6f), finY = h.NextDouble() < 0.3 ? Al(0.25f, 0.5f) : 0f, bord = t.x + cote * d.droite * t.l / 2f;
                float L(float v) => large * (1f - 0.22f * Mathf.Sin(v * 3.1f)) + 0.018f * Mathf.Sin(v * 11f + phase);
                Vector2 A(float l, float v) => Case(15, u0 + (cote < 0 ? 0f : 0.48f) - cote * 0.44f / t.l * l, 0.51f + 0.48f * v);
                for (int i = 0; i < n; i++)
                {
                    float v0 = Mathf.Lerp(finY, 1f, i / (float)n), v1 = Mathf.Lerp(finY, 1f, (i + 1f) / n), y0 = t.y + t.h * v0, y1 = t.y + t.h * v1;
                    Vector3 e0 = new Vector3(bord, y0, z), e1 = new Vector3(bord, y1, z), i0 = new Vector3(bord - cote * d.droite * L(v0), y0, z), i1 = new Vector3(bord - cote * d.droite * L(v1), y1, z);
                    if (cote < 0) d.Quatre(e0, e1, i1, i0, A(0f, v0), A(0f, v1), A(L(v1), v1), A(L(v0), v0));
                    else d.Quatre(i0, i1, e1, e0, A(L(v0), v0), A(L(v1), v1), A(0f, v1), A(0f, v0));
                }
            }
        }

        // ------------------------------------------------------------ vitrines
        void Vitrine(RueContexte c, Dictionary<string, Transform> debout, string[] noms, int cas, Feu feu, float cd, Color couleur)
        {
            foreach (string nom in noms)
                foreach (FacadeRue f in FacadeRue.Toutes)
                {
                    if (f.nom != nom || !debout.TryGetValue(nom, out Transform b)) continue;
                    float y0 = c.racine.InverseTransformPoint(b.position).y, x = Ouverture(c, f, y0); if (float.IsNaN(x)) continue;
                    Etagere(c, f, x, y0, cas, feu, cd, couleur); return;
                }
        }

        /// Centre de la fenêtre du rez-de-chaussée, sans planches, la plus proche du milieu de la façade ; NaN si aucune.
        float Ouverture(RueContexte c, FacadeRue f, float y0)
        {
            float mieux = float.NaN, debut = float.NaN; const float pas = 0.05f; bool planche = false;
            for (float x = f.x - f.largeur / 2f + 0.4f; x < f.x + f.largeur / 2f - 0.3f; x += pas)
            {
                Sonder(c, f, x, y0 + 1.42f, out bool mur, out bool p1); Sonder(c, f, x, y0 + 1.6f, out _, out bool p2);
                if (!mur) { if (float.IsNaN(debut)) { debut = x; planche = false; } planche |= p1 || p2; continue; }
                if (!float.IsNaN(debut))
                {
                    float m = (debut + x - pas) / 2f, l = x - debut; Sonder(c, f, m, y0 + 0.5f, out bool appui, out _);
                    if (appui && !planche && l > 0.9f && l < 1.5f && (float.IsNaN(mieux) || Mathf.Abs(m - f.x) < Mathf.Abs(mieux - f.x))) mieux = m;
                }
                debut = float.NaN;
            }
            return mieux;
        }

        void Sonder(RueContexte c, FacadeRue f, float x, float y, out bool mur, out bool planche)
        {
            mur = planche = false;
            int n = Physics.RaycastNonAlloc(c.racine.TransformPoint(new Vector3(x, y, f.z + f.Vers * 0.5f)), c.racine.TransformDirection(new Vector3(0f, 0f, -f.Vers)), touches, 0.75f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { string s = touches[i].transform.name; mur |= s == "Mur"; planche |= s == "Planche"; }
        }

        void Etagere(RueContexte c, FacadeRue f, float x, float y0, int cas, Feu feu, float cd, Color couleur)
        {
            // étagère basse : la baie va de 1 m à 2,15 m du sol, sa moitié haute reste libre et personne ne se cache derrière un meuble vu d'un seul côté
            const float L = 1.56f, H = 1.56f, P = 0.2f, Part = 0.5f; float bas = y0 + 0.76f, plan = f.z * f.Vers, fond = plan - ReculVitrine, av = fond + P;
            var d = new Dessin { droite = -f.Vers, vers = f.Vers }; Vector2 bois = Case(15, 0.875f, 0.125f);
            d.Quad(x, bas, fond, L, H * Part, Case(cas, 0.01f, 0.01f), Case(cas, 0.99f, Part));
            float g = x - d.droite * L / 2f, r = x + d.droite * L / 2f;
            void Bois(Vector3 p, Vector3 q, Vector3 s, Vector3 t) => d.Quatre(p, q, s, t, bois, bois, bois, bois);
            // tablettes en relief à la hauteur de celles de l'image : chant, dessus et dessous
            foreach (float v in new[] { 0.52f, 0.77f, 0.985f })
            {
                float h1 = bas + H * (1f - v + 0.022f), h0 = bas + H * (1f - v);
                Bois(new Vector3(g, h0, av), new Vector3(g, h1, av), new Vector3(r, h1, av), new Vector3(r, h0, av));
                Bois(new Vector3(g, h1, av), new Vector3(g, h1, fond), new Vector3(r, h1, fond), new Vector3(r, h1, av));
                Bois(new Vector3(g, h0, fond), new Vector3(g, h0, av), new Vector3(r, h0, av), new Vector3(r, h0, fond));
            }
            // joues : faces intérieures
            Bois(new Vector3(g, bas, av), new Vector3(g, bas + H * Part, av), new Vector3(g, bas + H * Part, fond), new Vector3(g, bas, fond));
            Bois(new Vector3(r, bas, fond), new Vector3(r, bas + H * Part, fond), new Vector3(r, bas + H * Part, av), new Vector3(r, bas, av));
            Fenetre e = Finir(d, "Vitrine " + f.nom, cas, feu, 0.25f);
            e.vitrine = true; e.plan = plan; e.vers = f.Vers; e.bx = f.x; e.bl = f.largeur; e.nits = NitsVitrine; e.seuil = 0.1f;
            // devant la baie et tournée vers le trottoir : sans ombre, elle ne traverse ainsi aucun mur
            GameObject o = c.Vide("Lueur de vitrine", new Vector3(x, y0 + 1.95f, (plan + 0.2f) * f.Vers), 0f, groupe);
            o.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -0.8f, f.Vers * 0.6f));
            Eclairer(e, o, couleur, cd, 6.5f);
        }

        // ------------------------------------------------------------ maillage et matière
        /// Point de la case `cas` de l'atlas, u et v de 0 à 1 depuis le coin bas gauche.
        internal static Vector2 Case(int cas, float u, float v) => new Vector2((cas % 4 + u) / 4f, (3 - cas / 4 + v) / 4f);

        /// Sommets en (x du plan, y, distance vers la rue), faces vues de la rue seulement.
        internal sealed class Dessin
        {
            public float droite, vers;
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Vector2> U = new List<Vector2>(); public readonly List<int> T = new List<int>();

            /// Coins donnés vus de face : bas gauche, haut gauche, haut droit, bas droit.
            public void Quatre(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int n = V.Count; a.z *= vers; b.z *= vers; c.z *= vers; d.z *= vers; V.Add(a); V.Add(b); V.Add(c); V.Add(d); U.Add(ua); U.Add(ub); U.Add(uc); U.Add(ud);
                Vector3 nn = Vector3.Cross(b - a, c - a).normalized; for (int i = 0; i < 4; i++) N.Add(nn);
                T.Add(n); T.Add(n + 1); T.Add(n + 2); T.Add(n); T.Add(n + 2); T.Add(n + 3);
            }

            public void Quad(float x, float y, float z, float l, float h, Vector2 u0, Vector2 u1)
            {
                float a = x - droite * l / 2f, b = x + droite * l / 2f;
                Quatre(new Vector3(a, y, z), new Vector3(a, y + h, z), new Vector3(b, y + h, z), new Vector3(b, y, z), u0, new Vector2(u0.x, u1.y), u1, new Vector2(u1.x, u0.y));
            }
        }

        Fenetre Finir(Dessin d, string nom, int cas, Feu feu, float lisse)
        {
            var m = new Mesh { name = nom }; m.MarkDynamic(); m.SetVertices(d.V); m.SetNormals(d.N); m.SetUVs(0, d.U); m.SetTriangles(d.T, 0);
            var tan = new Vector4[d.V.Count]; for (int i = 0; i < tan.Length; i++) tan[i] = new Vector4(d.droite, 0f, 0f, -1f); m.tangents = tan; m.RecalculateBounds();
            var o = new GameObject(nom); o.transform.SetParent(groupe, false); o.AddComponent<MeshFilter>().sharedMesh = m;
            // « LitLueur » suffit : l'image passe par la couleur de base, que HDRP multiplie à l'émission (_AlbedoAffectEmissive), sans mot-clé de plus
            Material modele = Resources.Load<Material>("Materiaux/LitLueur"), mat = modele != null ? new Material(modele) : Mats.Lit();
            mat.name = nom; Mats.Albedo(mat, atlas); mat.SetColor("_BaseColor", new Color(Clarte, Clarte, Clarte).gamma); mat.SetFloat("_Smoothness", lisse); mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_AlbedoAffectEmissive", 1f); mat.SetFloat("_UseEmissiveIntensity", 0f); mat.SetFloat("_EmissiveExposureWeight", 1f); mat.SetColor("_EmissiveColor", Color.black);
            var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
            var e = new Fenetre { solide = SolideRue.Creer(o.transform, nuit: true), maille = m, rendu = r, mat = mat, uv = d.U.ToArray(), cas = cas, feu = feu, alea = tout.Count * 7.31f + 0.4f };
            tout.Add(e); return e;
        }

        // ------------------------------------------------------------ vie
        public void Animer(RueContexte c)
        {
            if (tout.Count == 0) return;
            bool voir = c.Nuit * c.Force > 0.02f;
            if (voir != visible) Montrer(voir);
            if (!voir) return;
            bool bouge = (c.Camera - oeil).sqrMagnitude > 0.0004f; if (bouge) oeil = c.Camera;
            for (int i = 0; i < tout.Count; i++)
            {
                Fenetre e = tout[i];
                // chacune s'allume à son heure au crépuscule
                float k = Mathf.Clamp01((c.Nuit - e.seuil) / 0.2f) * c.Force * e.solide.Presence * Vaciller(e, c.Temps);
                if (Mathf.Abs(k - e.dernier) > 0.004f)
                {
                    e.dernier = k; float n = k * e.nits / Clarte; e.mat.SetColor("_EmissiveColor", new Color(n, n, n, 1f));
                    if (e.lampe != null) { e.lampe.intensity = e.cd * k; e.lampe.enabled = k > 0.01f; }
                }
                if (e.vitrine)
                {
                    float dedans = e.plan - c.Camera.z * e.vers; bool cache = dedans > -0.15f && dedans < 18f && Mathf.Abs(c.Camera.x - e.bx) < e.bl / 2f + 0.2f;
                    if (e.rendu.enabled == cache) e.rendu.enabled = !cache;
                }
                else if (bouge) Reculer(e, c.Camera);
            }
        }

        /// Place l'image de la pièce à `Recul` mètres derrière la vitre pour l'œil donné. Le plan étant parallèle à la vitre, c'est une simple mise à l'échelle.
        static void Reculer(Fenetre e, Vector3 cam)
        {
            Decaler(e.uv, e.cas, e.l, e.h, e.x - cam.x, e.y + e.h / 2f - cam.y, cam.z * e.vers - e.plan, -e.vers); e.maille.SetUVs(0, e.uv);
        }

        /// `ex`, `ey` : du regard au centre de la vitre ; `loin` : distance de l'œil au plan de la vitre ; `d` : sens de la droite.
        internal static void Decaler(Vector2[] uv, int cas, float ll, float hh, float ex, float ey, float loin, float d)
        {
            loin = Mathf.Max(0.4f, loin); float a = Recul / loin;
            float l = Mathf.Min(ll * (1f + a), Piece * 0.97f) / Piece, h = Mathf.Min(hh * (1f + a), Piece * 0.97f) / Piece;
            float u = 0.5f + d * ex * a / Piece, v = (SousAppui + hh / 2f + ey * a) / Piece;
            u = Mathf.Clamp(u, l / 2f + 0.012f, 1f - l / 2f - 0.012f); v = Mathf.Clamp(v, h / 2f + 0.012f, 1f - h / 2f - 0.012f);
            uv[0] = Case(cas, u - l / 2f, v - h / 2f); uv[1] = Case(cas, u - l / 2f, v + h / 2f); uv[2] = Case(cas, u + l / 2f, v + h / 2f); uv[3] = Case(cas, u + l / 2f, v - h / 2f);
        }

        static float Vaciller(Fenetre e, float t) => Vaciller(e.feu, e.alea, t);

        internal static float Vaciller(Feu feu, float a, float t)
        {
            switch (feu)
            {
                case Feu.Flamme: return 0.8f + 0.2f * Mathf.PerlinNoise(t * 2.3f, a) - 0.12f * Mathf.PerlinNoise(t * 9f, a + 3f);
                case Feu.Tele: return 0.45f + 0.3f * Mathf.PerlinNoise(Mathf.Floor(t * 1.4f) * 3.7f, a) + 0.25f * Mathf.PerlinNoise(t * 17f, a);
                // bloc de secours en fin de batterie : fixe, avec un creux de temps en temps
                case Feu.Secours: return Mathf.PerlinNoise(t * 0.23f, a) > 0.68f ? 0.35f + 0.4f * Mathf.PerlinNoise(t * 13f, a) : 0.85f;
                // tube fatigué : allumé, ratés en rafale, puis noir un instant
                case Feu.Tube:
                    float p = Mathf.PerlinNoise(t * 0.35f, a);
                    return p > 0.72f ? 0.03f : p > 0.56f ? (Mathf.PerlinNoise(t * 16f, a) > 0.5f ? 0.95f : 0.12f) : 0.93f + 0.07f * Mathf.PerlinNoise(t * 20f, a);
                default: return 0.94f + 0.06f * Mathf.PerlinNoise(t * 1.1f, a);
            }
        }

        void Montrer(bool oui)
        {
            visible = oui; oeil = new Vector3(1e6f, 0f, 0f);
            for (int i = 0; i < tout.Count; i++)
            {
                Fenetre e = tout[i]; e.dernier = -1f; if (e.mat != null) e.mat.SetColor("_EmissiveColor", Color.black);
                if (e.lampe != null) { e.lampe.enabled = false; e.lampe.intensity = 0f; }
            }
        }

        public void Eteindre(RueContexte c) => Montrer(false);
    }
}
