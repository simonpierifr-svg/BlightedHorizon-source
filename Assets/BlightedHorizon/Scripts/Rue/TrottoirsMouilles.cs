using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
    /// <summary>
    /// Trottoirs de Harlow sous la pluie : une peau de dalles mouillées, joints creux, bordure de granit, flaques et caniveau qui court vers des avaloirs.
    /// À sec, tout est rangé sous le trottoir du jeu et éteint : la rue reste celle de l'île. Quand ça mouille, la peau affleure en quelques secondes.
    /// </summary>
    public sealed class TrottoirsMouilles : IElementRue
    {
        // ------------------------------------------------ réglages
        const string Dossier = "Rue/TrottoirsMouilles/";
        const float MouilleMin = 0.004f, MouilleSorti = 0.12f;          // en dessous : trottoir du jeu ; au-dessus : peau en place
        const float Enfoui = 0.05f, Recul = 0.03f;                      // rangement à sec, sous les blocs et derrière la bordure
        const float Lit = 0.137f, HautDalle = 0.151f, HautFlaque = 0.1535f, Joint = 0.005f, Chanfrein = 0.007f;
        const float FaceBordure = 3.483f, DosBordure = 3.677f, HautBordure = 0.168f;     // blocs du jeu : bordure 3,49 à 3,67, dessus à 0,16
        const float CaniveauA = 3.25f, FondCaniveau = 0.024f, NiveauEau = 0.0315f, BaisseEau = 0.0115f;
        const float DemiGrille = 0.26f;
        const float PorteeTraverse = 15f;                               // amorce des deux rues qui croisent
        const float VitesseMin = 0.12f, VitesseMax = 0.75f;             // courant, m/s
        const int Feuilles = 210, Derive = 8;
        static readonly Color DalleSeche = new Color(0.96f, 0.92f, 0.90f), DalleMouillee = new Color(0.50f, 0.49f, 0.49f), DalleMouilleeShader = new Color(0.88f, 0.85f, 0.83f);
        static readonly Color PierreSeche = new Color(1f, 0.95f, 0.86f), PierreMouillee = new Color(0.52f, 0.49f, 0.45f), PierreMouilleeShader = new Color(0.90f, 0.85f, 0.77f);
        static readonly float[] AvaloirsNord = { -62f, -38f, -22.5f, 1f, 24.5f, 39f, 62f }, AvaloirsSud = { -60f, -37f, -23.5f, 3f, 23.5f, 38f, 60f };
        // portions de trottoir de la rue principale, telles que Trottoirs() les pose (interrompues aux croisements)
        static readonly Vector2[] Portions = { new Vector2(-71.5f, -35.5f), new Vector2(-25.5f, 26.5f), new Vector2(36.5f, 72.5f) };
        // stores et auvent du cinéma : milieu, demi-longueur, côté nord, distance à l'axe à partir de laquelle il ne pleut plus
        static readonly (float x, float demi, bool nord, float w)[] Abris =
        {
            (-43f, 4.4f, true, 5.6f), (-19f, 4.4f, true, 5.6f), (61.5f, 4.4f, true, 5.6f), (46f, 6f, true, 4.4f), (-15f, 6.8f, false, 5.6f), (1f, 4.4f, false, 5.6f)
        };

        // ------------------------------------------------ état
        struct Piece { public Transform t; public Vector3 recul; }
        struct Troncon { public float de, vers, cote; }
        struct Flottante { public Transform t; public int troncon; public float a, w, tourne, vitesse; }

        GameObject tout; Transform eau, ecume;
        readonly List<Piece> pieces = new List<Piece>();
        readonly List<Troncon> troncons = new List<Troncon>();
        readonly List<Rect> creux = new List<Rect>();                   // dalles affaissées sous les flaques
        Flottante[] flottantes = System.Array.Empty<Flottante>();
        Material mDalles, mPierre, mFlaques, mCourant, mEcume, mFeuilles;
        MeshRenderer rFlaques, rEcume, rEau;
        bool shaderRue, visible; float vu = -1f, phase; Vector2 dEau, dEcume;
        System.Random alea;

        static readonly int idBase = Shader.PropertyToID("_BaseColor"), idBaseMap = Shader.PropertyToID("_BaseColorMap"), idLisse = Shader.PropertyToID("_Smoothness"),
            idLisseMin = Shader.PropertyToID("_SmoothnessRemapMin"), idLisseMax = Shader.PropertyToID("_SmoothnessRemapMax"), idCoupe = Shader.PropertyToID("_AlphaCutoff"), idCoupe2 = Shader.PropertyToID("_Cutoff"),
            idRueEau = Shader.PropertyToID("_RueEau"), idRueMur = Shader.PropertyToID("_RueMur"), idRueRepere = Shader.PropertyToID("_RueRepere"), idRelief = Shader.PropertyToID("_NormalScale"), idRueFlaques = Shader.PropertyToID("_RueFlaques");

        float H(float a, float b) => a + (float)alea.NextDouble() * (b - a);
        static float Lis(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        /// Repère d'un côté de rue : a le long de la rue, w l'écart à l'axe.
        struct Cote
        {
            public bool travers; public float axe, s;
            public Vector3 P(float a, float w, float y) => travers ? new Vector3(axe + s * w, y, a) : new Vector3(a, y, s * w);
            public Vector3 N(float a, float w, float y) => (travers ? new Vector3(s * w, y, a) : new Vector3(a, y, s * w)).normalized;
        }

        static bool Abrite(float x, float z)
        {
            foreach (var b in Abris) if (z > 0f == b.nord && Mathf.Abs(z) > b.w && Mathf.Abs(z) < 7f && Mathf.Abs(x - b.x) < b.demi) return true;
            return false;
        }

        // ================================================ construction
        public void Construire(RueContexte c)
        {
            if (c == null || c.racine == null || c.monde == null || !Matieres(c)) return;
            alea = new System.Random(24202);
            tout = c.Vide("Trottoirs mouillés", Vector3.zero);
            Transform racine = tout.transform;
            var flaques = new MeshBuilder(1); var feuilles = new MeshBuilder(1); var lame = new MeshBuilder(1); var mousse = new MeshBuilder(1);

            foreach (float s in new[] { 1f, -1f })
            {
                var k = new Cote { s = s }; float[] avaloirs = s > 0f ? AvaloirsNord : AvaloirsSud;
                foreach (Vector2 p in Portions)
                {
                    PoserFlaques(flaques, k, p.x, p.y);
                    var dalles = new MeshBuilder(1); var pierre = new MeshBuilder(1);
                    for (float a = p.x; a < p.y - 0.1f; a += 0.5f) for (int r = 0; r < 4; r++) PoserDalle(dalles, pierre, k, a, a + 0.5f, r, 9f);
                    float fin = Mathf.Min(p.y, 72f);
                    Bordure(c, pierre, k, p.x, p.y); Caniveau(c, pierre, lame, mousse, k, p.x, fin, avaloirs);
                    Objet("Dalles", dalles, mDalles, racine, Vector3.zero); Objet("Bordure et caniveau", pierre, mPierre, racine, new Vector3(0f, 0f, s * Recul));
                }
            }
            foreach (float axe in new[] { -31f, 31f })
                foreach (float s in new[] { 1f, -1f })
                {
                    // rues qui croisent : mêmes blocs que le jeu, sans repasser sur les coins déjà couverts par la rue principale
                    var k = new Cote { travers = true, axe = axe, s = s }; var dalles = new MeshBuilder(1); var pierre = new MeshBuilder(1); float coin = s < 0f ? 4.5f : 5.5f;
                    foreach (Vector2 p in new[] { new Vector2(4.5f, PorteeTraverse - 0.5f), new Vector2(-PorteeTraverse - 0.5f, -5.5f) })
                    {
                        for (float a = p.x; a < p.y - 0.1f; a += 0.5f) for (int r = 0; r < 4; r++) PoserDalle(dalles, pierre, k, a, a + 0.5f, r, a > 0f && a < 5.9f ? coin : 9f);
                        Bordure(c, pierre, k, p.x, p.y);
                    }
                    Objet("Dalles du croisement", dalles, mDalles, racine, Vector3.zero); Objet("Bordure du croisement", pierre, mPierre, racine, new Vector3(s * Recul, 0f, 0f));
                }
            Parvis(c, flaques, racine);
            SemerFeuilles(c, feuilles);

            rFlaques = Objet("Flaques", flaques, mFlaques, racine, Vector3.zero);
            Objet("Feuilles collées", feuilles, mFeuilles, racine, Vector3.zero);
            rEau = Objet("Eau du caniveau", lame, mCourant, racine, Vector3.zero, false); eau = rEau != null ? rEau.transform : null;
            rEcume = Objet("Écume", mousse, mEcume, racine, Vector3.zero, false); ecume = rEcume != null ? rEcume.transform : null;
            FeuillesQuiFilent(racine);
            tout.SetActive(false); visible = false;
        }

        bool Matieres(RueContexte c)
        {
            Texture2D T(string n) { var t = Resources.Load<Texture2D>(Dossier + n); if (t != null) t.anisoLevel = 8; return t; }
            Texture2D dalles = T("dalles"), pierre = T("pierre"), flaques = T("flaques"), courant = T("courant"), mousse = T("ecume"), feuilles = T("feuilles");
            if (dalles == null || pierre == null) return false;
            Shader rue = Shader.Find("BlightedHorizon/RueMouillee"); shaderRue = rue != null && rue.isSupported;
            Vector3 o = c.racine.position; float lacet = c.racine.eulerAngles.y * Mathf.Deg2Rad; var repere = new Vector4(o.x, o.z, Mathf.Cos(lacet), Mathf.Sin(lacet));
            Material Rue(Material m)
            {
                if (!shaderRue) return m;
                m.shader = rue; if (m.HasProperty(idRueMur)) m.SetFloat(idRueMur, 0f); if (m.HasProperty(idRueRepere)) m.SetVector(idRueRepere, repere); return m;
            }
            Material Pierre(string nom, Texture2D t, float metal)
            {
                Material m = Mats.Lit(Color.white, 0.3f); m.name = nom; Mats.Albedo(m, t); Mats.Normal(m, T(nom + "_nor")); Mats.Mask(m, T(nom + "_mask"), 0.5f, metal); return Rue(m);
            }
            mDalles = Pierre("dalles", dalles, 1f); mPierre = Pierre("pierre", pierre, 1f);
            if (flaques != null) { mFlaques = Mats.Lit(Color.white, 0.96f); mFlaques.name = "flaques"; Mats.Albedo(mFlaques, flaques); Mats.Cutout(mFlaques, 0.9f); Rue(mFlaques); if (shaderRue && mFlaques.HasProperty(idRueFlaques)) mFlaques.SetTexture(idRueFlaques, Texture2D.redTexture); }   // rouge = creux partout, rien de sec
            // le courant a son propre relief défilant : il garde HDRP/Lit
            if (courant != null) { mCourant = Mats.Lit(Color.white, 0.92f); mCourant.name = "courant"; Mats.Albedo(mCourant, courant); Mats.Normal(mCourant, T("courant_nor"), 0.8f); Mats.Mask(mCourant, T("courant_mask"), 1f); }
            if (mousse != null) { mEcume = Mats.Lit(new Color(0.8f, 0.8f, 0.77f), 0.55f); mEcume.name = "ecume"; Mats.Albedo(mEcume, mousse); Mats.Cutout(mEcume, 0.5f); }
            if (feuilles != null) { mFeuilles = Mats.Lit(new Color(0.8f, 0.76f, 0.72f), 0.68f); mFeuilles.name = "feuilles"; Mats.Albedo(mFeuilles, feuilles); Mats.Cutout(mFeuilles, 0.45f); }
            return true;
        }

        MeshRenderer Objet(string nom, MeshBuilder mb, Material m, Transform parent, Vector3 recul, bool range = true)
        {
            if (m == null || mb.V.Count == 0) return null;
            var o = new GameObject(nom); o.transform.SetParent(parent, false);
            o.AddComponent<MeshFilter>().sharedMesh = mb.Build(nom);
            var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
            if (range) pieces.Add(new Piece { t = o.transform, recul = recul });
            return r;
        }

        // ------------------------------------------------ dalles
        /// Une dalle du trottoir : rang 0 contre la bordure, rang 3 au pied des façades.
        void PoserDalle(MeshBuilder dalles, MeshBuilder pierre, Cote k, float a0, float a1, int rang, float wMax)
        {
            const float pas = (RueContexte.BordTrottoir - DosBordure) / 4f;
            float w0 = DosBordure + rang * pas, w1 = Mathf.Min(w0 + pas, wMax); if (w1 - w0 < 0.08f) return;
            Vector3 m = k.P((a0 + a1) / 2f, (w0 + w1) / 2f, 0f); if (Abrite(m.x, m.z)) return;
            float x0 = Mathf.Min(k.P(a0, w0, 0f).x, k.P(a1, w1, 0f).x), x1 = Mathf.Max(k.P(a0, w0, 0f).x, k.P(a1, w1, 0f).x), z0 = Mathf.Min(k.P(a0, w0, 0f).z, k.P(a1, w1, 0f).z), z1 = Mathf.Max(k.P(a0, w0, 0f).z, k.P(a1, w1, 0f).z);
            Dalle(dalles, pierre, x0, x1, z0, z1, 0f);
        }

        /// y0 : dessus de la dalle du jeu, compté à partir de celui des trottoirs.
        void Dalle(MeshBuilder dalles, MeshBuilder pierre, float x0, float x1, float z0, float z1, float y0)
        {
            var r = new Rect(x0, z0, x1 - x0, z1 - z0); bool affaissee = false; foreach (Rect f in creux) if (f.Overlaps(r)) { affaissee = true; break; }
            float y = y0 + HautDalle + (affaissee ? -0.0065f : H(-0.002f, 0.002f)), px = H(-0.002f, 0.002f), pz = H(-0.002f, 0.002f), bas = y0 + Lit - 0.0065f;
            // surtout des dalles saines ; fendues ou écornées une fois sur sept, plus souvent là où ça s'affaisse
            double d = alea.NextDouble(); int n = d < (affaissee ? 0.4 : 0.14) ? 4 + alea.Next(6) : d < 0.5 ? new[] { 10, 11, 14 }[alea.Next(3)] : alea.Next(4);
            int quart = alea.Next(4); float cu = (n % 4) / 4f, cv = 1f - (n / 4 + 1) / 4f;
            Vector2 U(float u, float v) { for (int i = 0; i < quart; i++) { float t = u; u = v; v = 1f - t; } return new Vector2(cu + Mathf.Lerp(0.006f, 0.994f, u) / 4f, cv + Mathf.Lerp(0.006f, 0.994f, v) / 4f); }
            float i0 = x0 + Joint, i1 = x1 - Joint, j0 = z0 + Joint, j1 = z1 - Joint, h = Chanfrein, e = 0.018f;
            Vector3 A = new Vector3(i0 + h, y - px - pz, j0 + h), B = new Vector3(i1 - h, y + px - pz, j0 + h), C = new Vector3(i1 - h, y + px + pz, j1 - h), D = new Vector3(i0 + h, y - px + pz, j1 - h);
            Vector3 a = new Vector3(i0, bas, j0), b = new Vector3(i1, bas, j0), c = new Vector3(i1, bas, j1), g = new Vector3(i0, bas, j1);
            Vector3 dessus = Vector3.Cross(D - A, B - A).normalized;
            dalles.Quad(0, A, B, C, D, dessus, U(e, e), U(1f - e, e), U(1f - e, 1f - e), U(e, 1f - e));
            dalles.Quad(0, a, b, B, A, new Vector3(0f, 0.7f, -0.7f), U(0f, 0f), U(1f, 0f), U(1f - e, e), U(e, e)); dalles.Quad(0, b, c, C, B, new Vector3(0.7f, 0.7f, 0f), U(1f, 0f), U(1f, 1f), U(1f - e, 1f - e), U(1f - e, e));
            dalles.Quad(0, c, g, D, C, new Vector3(0f, 0.7f, 0.7f), U(1f, 1f), U(0f, 1f), U(e, 1f - e), U(1f - e, 1f - e)); dalles.Quad(0, g, a, A, D, new Vector3(-0.7f, 0.7f, 0f), U(0f, 1f), U(0f, 0f), U(e, e), U(e, 1f - e));
            float q = y0 + Lit; pierre.Quad(0, new Vector3(x0, q, z0), new Vector3(x1, q, z0), new Vector3(x1, q, z1), new Vector3(x0, q, z1), Vector3.up, new Vector2(x0 / 2f, 0.01f), new Vector2(x1 / 2f, 0.01f), new Vector2(x1 / 2f, 0.13f), new Vector2(x0 / 2f, 0.13f));
        }

        // ------------------------------------------------ flaques
        void PoserFlaques(MeshBuilder mb, Cote k, float a0, float a1)
        {
            for (float a = a0 + H(1.5f, 3f); a < a1 - 1.2f; a += H(3f, 6.5f))
            {
                float l = H(0.8f, 1.9f), p = H(0.6f, 1.15f), w = H(3.72f + p / 2f, 5.95f - p / 2f); Vector3 m = k.P(a, w, HautFlaque);
                if (Abrite(m.x - l / 2f, m.z) || Abrite(m.x + l / 2f, m.z) || Abrite(m.x, m.z + k.s * p / 2f)) continue;
                Flaque(mb, m, l, p);
            }
        }

        void Flaque(MeshBuilder mb, Vector3 m, float l, float p)
        {
            creux.Add(new Rect(m.x - l / 2f, m.z - p / 2f, l, p)); int n = alea.Next(4); float u = (n % 2) / 2f, v = (n / 2) / 2f, u1 = u + 0.5f, v1 = v + 0.5f; if (alea.Next(2) == 0) (u, u1) = (u1, u);
            Vector3 x = Vector3.right * l / 2f, z = Vector3.forward * p / 2f;
            mb.Quad(0, m - x - z, m + x - z, m + x + z, m - x + z, Vector3.up, new Vector2(u, v), new Vector2(u1, v), new Vector2(u1, v1), new Vector2(u, v1));
        }

        // ------------------------------------------------ bordure et caniveau
        /// Bande le long de la rue : profil (w, y) balayé de a0 à a1 ; y suit le sol si `sol`.
        static void Profil(RueContexte c, MeshBuilder mb, Cote k, float a0, float a1, Vector2[] profil, float vHaut, int solJusqua)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(a1 - a0 - 0.01f));
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n), b = Mathf.Lerp(a0, a1, (i + 1f) / n), sa = Sol(c, k, a), sb = Sol(c, k, b), v = vHaut;
                for (int j = 0; j + 1 < profil.Length; j++)
                {
                    Vector2 p = profil[j], q = profil[j + 1], d = q - p; float ha = j < solJusqua ? sa : 0f, hb = j < solJusqua ? sb : 0f, ga = j + 1 < solJusqua ? sa : 0f, gb = j + 1 < solJusqua ? sb : 0f, v2 = v - d.magnitude;
                    mb.Quad(0, k.P(a, p.x, p.y + ha), k.P(b, p.x, p.y + hb), k.P(b, q.x, q.y + gb), k.P(a, q.x, q.y + ga), k.N(0f, -d.y, d.x), new Vector2(a / 2f, v), new Vector2(b / 2f, v), new Vector2(b / 2f, v2), new Vector2(a / 2f, v2));
                    v = v2;
                }
            }
        }

        static float Sol(RueContexte c, Cote k, float a) { Vector3 p = k.P(a, 3.37f, 0f); return c.Sol(p.x, p.z); }

        static readonly Vector2[] profilBordure = { new Vector2(FaceBordure, -0.02f), new Vector2(FaceBordure, HautBordure - 0.012f), new Vector2(FaceBordure + 0.011f, HautBordure - 0.001f), new Vector2(DosBordure - 0.011f, HautBordure), new Vector2(DosBordure, 0.13f) };
        static readonly Vector2[] profilCaniveau = { new Vector2(CaniveauA - 0.014f, 0f), new Vector2(CaniveauA, 0.036f), new Vector2(3.30f, 0.030f), new Vector2(3.37f, FondCaniveau), new Vector2(3.44f, 0.026f), new Vector2(FaceBordure + 0.004f, 0.035f) };

        void Bordure(RueContexte c, MeshBuilder mb, Cote k, float a0, float a1)
        {
            Profil(c, mb, k, a0, a1, profilBordure, 0.995f, 1);
            // bouts de la bordure, aux croisements
            foreach (float a in new[] { a0 - 0.008f, a1 + 0.008f })
            {
                float y = Sol(c, k, a) - 0.02f; Vector3 n = k.N(a < (a0 + a1) / 2f ? -1f : 1f, 0f, 0f);
                mb.Quad(0, k.P(a, FaceBordure, y), k.P(a, DosBordure, y), k.P(a, DosBordure - 0.011f, HautBordure), k.P(a, FaceBordure + 0.011f, HautBordure), n, new Vector2(0.1f, 0.65f), new Vector2(0.2f, 0.65f), new Vector2(0.2f, 0.84f), new Vector2(0.1f, 0.84f));
            }
        }

        void Caniveau(RueContexte c, MeshBuilder pierre, MeshBuilder lame, MeshBuilder mousse, Cote k, float a0, float a1, float[] avaloirs)
        {
            var ici = new List<float>(); foreach (float d in avaloirs) if (d > a0 + 0.5f && d < a1 - 0.5f) ici.Add(d);
            float debut = a0;
            for (int i = 0; i < ici.Count; i++)
            {
                float d = ici[i], suite = i + 1 < ici.Count ? ici[i + 1] : a1, milieu = i + 1 < ici.Count ? (d + suite) / 2f : a1;
                Profil(c, pierre, k, debut, d - DemiGrille, profilCaniveau, 0.575f, 6); debut = d + DemiGrille;
                float amont = i == 0 ? a0 : (ici[i - 1] + d) / 2f;
                Lame(c, lame, mousse, k, amont, d - DemiGrille); Lame(c, lame, mousse, k, milieu, d + DemiGrille);
                Avaloir(c, pierre, k, d);
            }
            if (a1 - debut > 0.05f) Profil(c, pierre, k, debut, a1, profilCaniveau, 0.575f, 6);
        }

        /// Lame d'eau de `de` vers l'avaloir : u croît dans le sens du courant, un seul défilement suffit pour toute la rue.
        void Lame(RueContexte c, MeshBuilder lame, MeshBuilder mousse, Cote k, float de, float vers)
        {
            float L = Mathf.Abs(vers - de); if (L < 0.5f) return;
            float sens = Mathf.Sign(vers - de), u0 = H(0f, 1f), v0 = H(0f, 0.5f), w0 = CaniveauA + 0.012f, w1 = FaceBordure + 0.002f; int n = Mathf.CeilToInt(L);
            troncons.Add(new Troncon { de = de, vers = vers, cote = k.s });
            void Bande(MeshBuilder mb, float d0, float d1, float y0, float y1, float v)
            {
                float a = de + sens * d0, b = de + sens * d1, u = u0 + d0 / 2f, t = u0 + d1 / 2f; float ha = Sol(c, k, a) + y0, hb = Sol(c, k, b) + y1;
                mb.Quad(0, k.P(a, w0, ha), k.P(b, w0, hb), k.P(b, w1, hb), k.P(a, w1, ha), Vector3.up, new Vector2(u, v), new Vector2(t, v), new Vector2(t, v + 0.45f), new Vector2(u, v + 0.45f));
            }
            for (int i = 0; i < n; i++)
            {
                float a = L * i / n, b = L * (i + 1f) / n; Bande(lame, a, b, NiveauEau, NiveauEau, v0); if (a > 1f) Bande(mousse, a, b, NiveauEau + 0.002f, NiveauEau + 0.002f, v0 + 0.3f);
            }
            Bande(lame, L, L + 0.09f, NiveauEau, 0.018f, v0);   // l'eau plonge entre les barreaux
        }

        /// Avaloir en fonte : grille à barreaux dans le caniveau et bouche dans la bordure.
        void Avaloir(RueContexte c, MeshBuilder mb, Cote k, float d)
        {
            float s = Sol(c, k, d), w0 = CaniveauA - 0.01f, w1 = FaceBordure; Vector2 n0 = new Vector2(0.1f, 0.583f), n1 = new Vector2(0.2f, 0.583f), n2 = new Vector2(0.2f, 0.585f), n3 = new Vector2(0.1f, 0.585f);
            void Fer(float a0, float a1, float b0, float b1, float y0, float y1)
            {
                Vector3 m = k.P((a0 + a1) / 2f, (b0 + b1) / 2f, s + (y0 + y1) / 2f), A = k.P(a1, 0f, 0f) - k.P((a0 + a1) / 2f, 0f, 0f), W = k.P(0f, b1, 0f) - k.P(0f, (b0 + b1) / 2f, 0f), Y = Vector3.up * (y1 - y0) / 2f; float u = H(0f, 1f);
                void F(Vector3 n, Vector3 p, Vector3 q) => mb.Quad(0, m + n - p - q, m + n + p - q, m + n + p + q, m + n - p + q, n.normalized, new Vector2(u, 0.18f), new Vector2(u + p.magnitude, 0.18f), new Vector2(u + p.magnitude, 0.18f + Mathf.Min(0.1f, q.magnitude * 2f)), new Vector2(u, 0.18f + Mathf.Min(0.1f, q.magnitude * 2f)));
                F(Y, A, W); F(A, W, Y); F(-A, W, Y); F(-W, A, Y); F(W, A, Y);
            }
            const float g = DemiGrille;
            mb.Quad(0, k.P(d - g, w0, s + 0.0215f), k.P(d + g, w0, s + 0.0215f), k.P(d + g, w1, s + 0.0215f), k.P(d - g, w1, s + 0.0215f), Vector3.up, n0, n1, n2, n3);
            Fer(d - g, d - g + 0.028f, w0, w1, 0f, 0.037f); Fer(d + g - 0.028f, d + g, w0, w1, 0f, 0.037f); Fer(d - g + 0.028f, d + g - 0.028f, w0, w0 + 0.026f, 0f, 0.037f); Fer(d - g + 0.028f, d + g - 0.028f, w1 - 0.022f, w1, 0f, 0.037f);
            for (int i = 0; i < 9; i++) { float a = d - g + 0.028f + (2f * g - 0.056f) * (i + 1f) / 10f; Fer(a - 0.009f, a + 0.009f, w0 + 0.026f, w1 - 0.022f, 0.01f, 0.034f); }
            // bouche : ouverture noire et cadre
            mb.Quad(0, k.P(d - g, 3.475f, s + 0.037f), k.P(d + g, 3.475f, s + 0.037f), k.P(d + g, 3.475f, s + 0.135f), k.P(d - g, 3.475f, s + 0.135f), k.N(0f, -1f, 0f), n0, n1, n2, n3);
            Fer(d - g, d + g, 3.466f, 3.49f, 0.118f, 0.138f); Fer(d - g, d - g + 0.024f, 3.466f, 3.49f, 0.03f, 0.118f); Fer(d + g - 0.024f, d + g, 3.466f, 3.49f, 0.03f, 0.118f); Fer(d - 0.01f, d + 0.01f, 3.468f, 3.49f, 0.03f, 0.118f);
        }

        // ------------------------------------------------ parvis de la mairie
        void Parvis(RueContexte c, MeshBuilder flaques, Transform racine)
        {
            // Harlow() y pose une dalle de 26 x 12 m centrée en z = 12,5, dessus à 9 cm du sol ; fontaine au milieu, marches de la mairie au fond
            float y0 = c.Sol(0f, 12.5f) + 0.09f - RueContexte.HautTrottoir;
            foreach (var (x, z, l, p) in new[] { (-9.6f, 11.2f, 2.6f, 1.7f), (-4.6f, 9f, 1.8f, 1.1f), (3.4f, 8.2f, 2.3f, 1.3f), (8.2f, 12.4f, 2.9f, 1.8f), (10.6f, 7.9f, 1.4f, 0.9f), (-7.4f, 15.6f, 1.9f, 1.2f), (5.2f, 14.6f, 1.6f, 1f) }) Flaque(flaques, new Vector3(x, y0 + HautFlaque, z), l, p);
            var dalles = new MeshBuilder(1); var pierre = new MeshBuilder(1);
            for (int i = 0; i < 26; i++)
                for (int j = 0; j < 12; j++)
                {
                    float x = -13f + i, z = 6.5f + j; if (new Vector2(x + 0.5f, z + 0.5f - 12.8f).magnitude < 2.1f || Mathf.Abs(x + 0.5f) < 5.2f && z > 16.2f) continue;
                    Dalle(dalles, pierre, x, x + 1f, z, z + 1f, y0);
                }
            for (int i = 0; i < 13; i++)
            {
                float a = -13f + i * 2f, b = a + 2f, bas = c.Sol(a + 1f, 6.4f) - 0.02f, haut = y0 + RueContexte.HautTrottoir + 0.004f;
                pierre.Quad(0, new Vector3(a, bas, 6.492f), new Vector3(b, bas, 6.492f), new Vector3(b, haut, 6.492f), new Vector3(a, haut, 6.492f), Vector3.back, new Vector2(a / 2f, 0.8f), new Vector2(b / 2f, 0.8f), new Vector2(b / 2f, 0.92f), new Vector2(a / 2f, 0.92f));
            }
            Objet("Dalles du parvis", dalles, mDalles, racine, Vector3.zero); Objet("Joints du parvis", pierre, mPierre, racine, new Vector3(0f, 0f, Recul));
        }

        // ------------------------------------------------ feuilles
        void Feuille(MeshBuilder mb, Vector3 p, float taille, float releve)
        {
            int n = alea.Next(8); float u = (n % 4) / 4f, v = (n / 4) / 2f; Quaternion r = Quaternion.Euler(0f, H(0f, 360f), 0f);
            Vector3 x = r * Vector3.right * taille / 2f, z = r * Vector3.forward * taille / 2f; float E() => H(0f, releve);
            mb.Quad(0, p - x - z + Vector3.up * E(), p + x - z + Vector3.up * E(), p + x + z + Vector3.up * E(), p - x + z + Vector3.up * E(), Vector3.up, new Vector2(u, v), new Vector2(u + 0.25f, v), new Vector2(u + 0.25f, v + 0.5f), new Vector2(u, v + 0.5f));
        }

        void SemerFeuilles(RueContexte c, MeshBuilder mb)
        {
            for (int i = 0; i < Feuilles; i++)
            {
                float s = alea.Next(2) == 0 ? 1f : -1f; var k = new Cote { s = s }; Vector2 p = Portions[alea.Next(3)]; double d = alea.NextDouble(); float a, w, y;
                if (d < 0.3) { float[] av = s > 0f ? AvaloirsNord : AvaloirsSud; a = av[alea.Next(av.Length)] + H(-0.5f, 0.5f); w = H(3.28f, 3.46f); y = Sol(c, k, a) + 0.040f; }      // contre les avaloirs
                else if (d < 0.5) { a = H(p.x, Mathf.Min(p.y, 71f)); w = H(3.42f, 3.465f); y = Sol(c, k, a) + 0.037f; }
                else { a = H(p.x + 0.2f, p.y - 0.4f); w = H(3.8f, 5.9f); y = 0.1565f; }
                Vector3 q = k.P(a, w, y); if (!Abrite(q.x, q.z)) Feuille(mb, q, H(0.07f, 0.13f), 0.006f);
            }
        }

        void FeuillesQuiFilent(Transform racine)
        {
            if (mFeuilles == null || troncons.Count == 0) return;
            var mb = new MeshBuilder(1); Feuille(mb, Vector3.zero, 0.085f, 0.004f); Mesh maille = mb.Build("Feuille qui file");
            flottantes = new Flottante[Derive];
            for (int i = 0; i < Derive; i++)
            {
                var o = new GameObject("Feuille qui file"); o.transform.SetParent(racine, false); o.AddComponent<MeshFilter>().sharedMesh = maille;
                var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mFeuilles; r.shadowCastingMode = ShadowCastingMode.Off;
                int n = alea.Next(troncons.Count); flottantes[i] = new Flottante { t = o.transform, troncon = n, a = H(0f, 0.9f) * Mathf.Abs(troncons[n].vers - troncons[n].de), w = H(3.33f, 3.42f), tourne = H(0f, 360f), vitesse = H(0.75f, 1f) };
            }
        }

        // ================================================ vie
        public void Animer(RueContexte c)
        {
            if (tout == null || c == null) return;
            float m = Mathf.Clamp01(c.Mouille); bool voir = m > MouilleMin && c.Force > 0f;
            if (voir != visible) { visible = voir; tout.SetActive(voir); vu = -1f; }
            if (!voir) return;
            if (Mathf.Abs(m - vu) > 0.003f || vu < 0f || (m >= 1f && vu < 1f)) { vu = m; Humidite(m); }

            float niveau = Lis(0.10f, 0.75f, m), v = Mathf.Lerp(VitesseMin, VitesseMax, Mathf.Clamp01(c.Pluie));
            if (niveau <= 0f) return;
            phase += c.Dt * v * 0.5f; if (phase > 4096f) phase -= 4096f;
            if (mCourant != null) { dEau.x = -Mathf.Repeat(phase, 1f); dEau.y = 0.012f * Mathf.Sin(c.Temps * 0.9f); mCourant.SetTextureOffset(idBaseMap, dEau); }
            if (mEcume != null) { dEcume.x = -Mathf.Repeat(phase * 0.75f, 1f); dEcume.y = 0.02f * Mathf.Sin(c.Temps * 0.6f + 1f); mEcume.SetTextureOffset(idBaseMap, dEcume); }
            Filer(c, niveau, v);
        }

        /// Tout ce qui ne dépend que de l'humidité : place de la peau, teintes, lustre, étendue des flaques, niveau du caniveau.
        void Humidite(float m)
        {
            float sortie = Lis(MouilleMin, MouilleSorti, m), film = Lis(0.03f, 0.6f, m), flaque = Lis(0.15f, 0.9f, m), niveau = Lis(0.10f, 0.75f, m); Vector3 bas = Vector3.down * Enfoui * (1f - sortie);
            for (int i = 0; i < pieces.Count; i++) if (pieces[i].t != null) pieces[i].t.localPosition = bas + pieces[i].recul * (1f - sortie);
            Teinter(mDalles, Color.Lerp(DalleSeche, shaderRue ? DalleMouilleeShader : DalleMouillee, film), 0.20f * film, Mathf.Lerp(0.3f, 0.90f, film), film);
            Teinter(mPierre, Color.Lerp(PierreSeche, shaderRue ? PierreMouilleeShader : PierreMouillee, film), 0.28f * film, Mathf.Lerp(0.3f, 0.98f, film), film);
            if (mFlaques != null)
            {
                float coupe = Mathf.Lerp(0.95f, 0.26f, flaque); mFlaques.SetFloat(idCoupe, coupe); mFlaques.SetFloat(idCoupe2, coupe); if (shaderRue && mFlaques.HasProperty(idRueEau)) mFlaques.SetFloat(idRueEau, 1f);
                if (rFlaques != null) rFlaques.enabled = flaque > 0.02f;
            }
            Vector3 y = bas + Vector3.down * BaisseEau * (1f - niveau);
            if (eau != null) { eau.localPosition = y; rEau.enabled = niveau > 0.02f; }
            if (ecume != null) { ecume.localPosition = y; rEcume.enabled = niveau > 0.45f; float coupe = Mathf.Lerp(0.8f, 0.4f, niveau); mEcume.SetFloat(idCoupe, coupe); mEcume.SetFloat(idCoupe2, coupe); }
            if (mFeuilles != null) mFeuilles.SetFloat(idLisse, Mathf.Lerp(0.2f, 0.72f, film));
        }

        void Teinter(Material m, Color teinte, float lisseMin, float lisseMax, float film)
        {
            if (m == null) return;
            m.SetColor(idBase, teinte); m.SetFloat(idLisseMin, lisseMin); m.SetFloat(idLisseMax, lisseMax); m.SetFloat(idRelief, Mathf.Lerp(1f, 0.7f, film));
            if (shaderRue && m.HasProperty(idRueEau)) m.SetFloat(idRueEau, film * 0.7f);     // un film : l'eau libre est dans les flaques
        }

        void Filer(RueContexte c, float niveau, float v)
        {
            bool filer = niveau > 0.5f && c.Qualite >= 1;
            for (int i = 0; i < flottantes.Length; i++)
            {
                ref Flottante f = ref flottantes[i]; if (f.t == null) continue;
                if (!filer) { f.t.localScale = Vector3.zero; continue; }
                Troncon t = troncons[f.troncon]; float L = Mathf.Abs(t.vers - t.de); f.a += c.Dt * v * f.vitesse; f.tourne += c.Dt * 25f * Mathf.Sin(c.Temps * 0.7f + i * 2f);
                if (f.a >= L) { f.a = 0f; f.troncon = (f.troncon + 5) % troncons.Count; t = troncons[f.troncon]; L = Mathf.Abs(t.vers - t.de); }
                float a = Mathf.Lerp(t.de, t.vers, f.a / L), w = f.w + 0.025f * Mathf.Sin(c.Temps * 0.8f + i * 1.7f), z = t.cote * w;
                f.t.localPosition = new Vector3(a, c.Sol(a, z) + NiveauEau + 0.004f, z); f.t.localRotation = Quaternion.Euler(0f, f.tourne, 0f);
                f.t.localScale = Vector3.one * Mathf.Min(Lis(0f, 0.5f, f.a), Lis(0f, 0.12f, L - f.a));
            }
        }

        public void Eteindre(RueContexte c)
        {
            visible = false; vu = -1f; if (tout != null) tout.SetActive(false);
        }
    }
}
