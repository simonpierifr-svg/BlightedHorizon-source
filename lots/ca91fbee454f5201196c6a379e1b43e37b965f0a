using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Panneaux lumineux usés de Harlow : fronton à lettres et ampoules du cinéma, caisson publicitaire jauni sur pied,
    /// panneau d'information municipal à diodes ambre. Encore branchés sur le réseau de secours, à moitié morts.
    /// La lueur passe par « l'albédo teinte l'émission » de HDRP/Lit : aucun mot-clé ni shader de plus dans le jeu compilé.
    /// </summary>
    public sealed class EcransGeants : IElementRue
    {
        // ---- réglages
        const string Dossier = "Rue/EcransGeants/";
        /// Luminance du blanc de l'image (elle est ensuite multipliée par l'image, plus sombre).
        public static float NitsFronton = 26f, NitsAffiche = 38f, NitsDiodes = 95f, NitsAmpoule = 130f;
        /// Lumens réels ; Unity 6 attend des candelas.
        public static float LumensFronton = 1500f, LumensCaisson = 300f, LumensDiodes = 170f;
        const float ParCandela = 12.57f;
        const float XCinema = 46f, ZCinema = 7f;
        const float XCaisson = -5.5f, ZCaisson = -4.85f, XMairie = -12f, ZMairie = 5.2f;
        const float DureePage = 6.5f, NoirPage = 0.3f;
        static readonly Color TeinteTube = new Color(1f, 0.90f, 0.70f), TeinteDiode = new Color(1f, 0.52f, 0.10f), TeinteAmpoule = new Color(1f, 0.62f, 0.28f);

        static readonly int idLueur = Shader.PropertyToID("_EmissiveColor"), idImage = Shader.PropertyToID("_BaseColorMap");

        GameObject groupe;
        Material mFronton, mAmpoules, mVacille, mBac, mCafe, mDiodes;
        Light lFronton, lCaisson, lDiodes;
        int page = -1;
        readonly Collider[] touches = new Collider[8];

        // ------------------------------------------------------------ construction
        public void Construire(RueContexte c)
        {
            if (c == null || c.racine == null || c.monde == null) return;
            Texture2D fronton = Image("fronton"), bac = Image("affiche_bac"), cafe = Image("affiche_cafe"), diodes = Image("diodes"), entete = Image("entete"), tole = Image("tole");
            groupe = c.Vide("Panneaux lumineux usés", Vector3.zero);
            Material metal = Matiere(tole, 0.5f, 0.35f);
            // fronton seulement si la façade du cinéma tient encore derrière l'auvent
            if (fronton != null && c.monde.MurDebout(c.racine.TransformPoint(new Vector3(XCinema, c.Sol(XCinema, ZCinema) + 3.6f, ZCinema)), 5.5f))
            {
                mFronton = Lumineux(fronton, 0.7f);
                mAmpoules = Mats.Lit(new Color(0.9f, 0.75f, 0.55f), 0.85f); mVacille = Mats.Lit(new Color(0.9f, 0.75f, 0.55f), 0.85f);
                Fronton(c, metal, Mats.Lit(new Color(0.10f, 0.085f, 0.07f), 0.85f));
            }
            if (bac != null && cafe != null) { mBac = Lumineux(bac, 0.82f); mCafe = Lumineux(cafe, 0.82f); Caisson(c, metal); }
            if (diodes != null) { mDiodes = Lumineux(diodes, 0.6f); Municipal(c, metal, entete != null ? Matiere(entete, 0.55f, 0f) : metal); }
            Eteindre(c);    // visibles de jour, éteints
        }

        /// Caissons posés autour de l'auvent existant du cinéma. Repère local : z vers la rue, donc x local = -x du plan.
        void Fronton(RueContexte c, Material metal, Material verreMort)
        {
            Transform t = c.Vide("Fronton du cinéma", new Vector3(XCinema, c.Sol(XCinema, ZCinema), ZCinema), 180f, groupe.transform).transform;
            const float y = 3.02f, H = 1.04f, L = 12.1f, zf = 2.86f, xc = 6.1f, P = 2.7f;
            var mb = new MeshBuilder(5); var alea = new System.Random(1957);
            Boite(mb, 0, new Vector3(0f, y, zf - 0.1f), new Vector3(L, H, 0.18f));
            Face(mb, 1, new Vector3(0f, y, zf), Quaternion.identity, 10.1f, 0.82f, new Rect(0f, 0.5f, 1f, 0.5f));
            Cadre(mb, 0, new Vector3(0f, y, zf), Quaternion.identity, 10.1f, 0.82f, 0.035f);
            // l'état d'une ampoule suit celui de ses voisines : les pannes vont par bouts de guirlande
            float etat = 0.3f;
            void Ampoule(Vector3 p)
            {
                if (alea.NextDouble() < 0.22) etat = (float)alea.NextDouble();
                double tirage = alea.NextDouble();
                if (tirage < 0.05) return; // douille vide
                int sub = etat < 0.42f ? (tirage < 0.85 ? 2 : 4) : etat < 0.56f ? 3 : 4;
                mb.Blob(sub, p, new Vector3(0.036f, 0.036f, 0.036f), 7, 5, 0f, 0f);
            }
            foreach (float s in new[] { 1f, -1f })
                for (int k = 0; k <= 40; k++) Ampoule(new Vector3(-5.9f + k * 0.295f, y + s * 0.465f, zf + 0.025f));
            foreach (float s in new[] { 1f, -1f })
            {
                foreach (float dx in new[] { 5.9f, 5.3f }) foreach (float dy in new[] { -0.23f, 0f, 0.23f }) Ampoule(new Vector3(s * dx, y + dy, zf + 0.025f));
                Boite(mb, 0, new Vector3(s * (xc - 0.04f), y, 1.4f), new Vector3(0.18f, H, P));
                Quaternion r = Quaternion.Euler(0f, s * 90f, 0f); Vector3 f = new Vector3(s * (xc + 0.06f), y, 1.4f);
                Face(mb, 1, f, r, 2.35f, 0.82f, new Rect(s > 0f ? 0f : 0.5f, 0f, 0.5f, 0.5f));
                Cadre(mb, 0, f, r, 2.35f, 0.82f, 0.035f);
                foreach (float v in new[] { 1f, -1f }) for (int k = 0; k < 9; k++) Ampoule(new Vector3(s * (xc + 0.085f), y + v * 0.465f, 0.22f + k * 0.295f));
            }
            Poser(mb, "Fronton", t, metal, mFronton, mAmpoules, mVacille, verreMort);
            var o = c.Vide("Lueur du fronton", new Vector3(0f, 2.42f, 2.2f), 0f, t); o.transform.localRotation = Quaternion.Euler(72f, 0f, 0f);
            lFronton = Lights.Spot(o, new Color(1f, 0.78f, 0.50f), 0f, 11f, 150f, 60f, false); Regler(lFronton, 0.5f, 0.8f);
        }

        /// Caisson publicitaire à deux faces, un peu penché, entre l'hôtel et l'épicerie.
        void Caisson(RueContexte c, Material metal)
        {
            if (!Place(c, XCaisson, ZCaisson, out float x)) { mBac = mCafe = null; return; }
            var o = c.Vide("Caisson publicitaire", new Vector3(x, c.Sol(x, ZCaisson) + RueContexte.HautTrottoir, ZCaisson), 90f, groupe.transform);
            o.transform.localRotation = Quaternion.Euler(1.2f, 87f, -1.6f);
            const float y = 1.72f, L = 1.18f, H = 1.67f, E = 0.24f; var mb = new MeshBuilder(3);
            foreach (float s in new[] { 1f, -1f })
            {
                Boite(mb, 0, new Vector3(s * (L / 2f + 0.05f), y, 0f), new Vector3(0.1f, H + 0.2f, E));
                Boite(mb, 0, new Vector3(0f, y + s * (H / 2f + 0.05f), 0f), new Vector3(L, 0.1f, E));
            }
            Boite(mb, 0, new Vector3(0f, y + H / 2f + 0.13f, 0f), new Vector3(L + 0.28f, 0.06f, E + 0.1f));
            Boite(mb, 0, new Vector3(0f, 0.36f, 0f), new Vector3(0.44f, 0.95f, 0.17f));
            Boite(mb, 0, new Vector3(0f, 0.02f, 0f), new Vector3(0.66f, 0.1f, 0.4f));
            Boite(mb, 0, new Vector3(0.05f, 0.5f, 0.092f), new Vector3(0.2f, 0.3f, 0.02f));
            Face(mb, 1, new Vector3(0f, y, E / 2f - 0.03f), Quaternion.identity, L, H, new Rect(0f, 0f, 1f, 1f));
            Face(mb, 2, new Vector3(0f, y, 0.03f - E / 2f), Quaternion.Euler(0f, 180f, 0f), L, H, new Rect(0f, 0f, 1f, 1f));
            Poser(mb, "Caisson", o.transform, metal, mCafe, mBac);
            lCaisson = Lights.Point(c.Vide("Lueur du caisson", new Vector3(0f, y, 0f), 0f, o.transform), new Color(1f, 0.70f, 0.42f), 0f, 6.5f, false); Regler(lCaisson, 0.4f, 0.5f);
        }

        /// Panneau de la mairie : une grille de diodes de chaque côté d'un mât, au-dessus des têtes.
        void Municipal(RueContexte c, Material metal, Material entete)
        {
            if (!Place(c, XMairie, ZMairie, out float x)) { mDiodes = null; return; }
            var o = c.Vide("Panneau municipal", new Vector3(x, c.Sol(x, ZMairie) + RueContexte.HautTrottoir, ZMairie), 90f, groupe.transform);
            const float L = 2f, H = 1f, y = 2.95f, E = 0.2f; var mb = new MeshBuilder(3);
            mb.Cylinder(0, new Vector3(0f, -0.2f, 0f), new Vector3(0f, 2.4f, 0f), 0.075f, 0.065f, 12);
            Boite(mb, 0, new Vector3(0f, 0.03f, 0f), new Vector3(0.36f, 0.05f, 0.36f));
            Boite(mb, 0, new Vector3(0f, 1.05f, 0.13f), new Vector3(0.24f, 0.42f, 0.14f));
            Boite(mb, 0, new Vector3(0f, y + 0.13f, 0f), new Vector3(L + 0.14f, H + 0.42f, E));
            Boite(mb, 0, new Vector3(0f, y + 0.87f, 0f), new Vector3(L + 0.24f, 0.05f, E + 0.16f));
            foreach (float s in new[] { 0f, 180f })
            {
                Quaternion r = Quaternion.Euler(0f, s, 0f); Vector3 f = r * new Vector3(0f, 0f, E / 2f + 0.005f);
                Face(mb, 1, f + Vector3.up * y, r, L, H, new Rect(0f, 0f, 1f, 0.5f));
                Cadre(mb, 0, f + Vector3.up * y, r, L, H, 0.03f);
                Face(mb, 2, f + Vector3.up * (y + 0.68f), r, L, 0.25f, new Rect(0f, 0f, 1f, 1f));
            }
            Poser(mb, "Panneau", o.transform, metal, mDiodes, entete);
            lDiodes = Lights.Point(c.Vide("Lueur des diodes", new Vector3(0f, y, 0f), 0f, o.transform), TeinteDiode, 0f, 7f, false); Regler(lDiodes, 0.4f, 0.6f);
        }

        /// Cherche une place libre à moins de 1,2 m du point voulu (réverbère, banc, poteau…), toujours loin des portes.
        bool Place(RueContexte c, float x, float z, out float trouve)
        {
            Physics.SyncTransforms();
            for (int k = 0; k < 5; k++)
            {
                trouve = x + (k + 1) / 2 * (k % 2 == 0 ? 0.6f : -0.6f);
                Vector3 p = c.racine.TransformPoint(new Vector3(trouve, c.Sol(trouve, z) + 1.6f, z));
                if (Physics.OverlapBoxNonAlloc(p, new Vector3(0.25f, 1.05f, 0.75f), touches, c.racine.rotation, ~0, QueryTriggerInteraction.Ignore) == 0) return true;
            }
            trouve = x; return false;
        }

        // ------------------------------------------------------------ animation
        public void Animer(RueContexte c)
        {
            if (groupe == null) return;
            float f = Mathf.Clamp01(c.Force) * Mathf.Clamp01(c.Nuit), t = c.Temps;

            // fronton : tubes fatigués, brèves baisses de tension
            float tube = Gresille(t, 11.3f, 0.30f, 0.55f), vac = Mathf.PerlinNoise(t * 9f, 3.7f) > 0.46f ? 1f : 0.04f;
            Lueur(mFronton, TeinteTube, NitsFronton * tube * f);
            Lueur(mAmpoules, TeinteAmpoule, NitsAmpoule * (0.85f + 0.15f * tube) * f);
            Lueur(mVacille, TeinteAmpoule, NitsAmpoule * vac * f);
            Eclat(lFronton, LumensFronton * tube * f);

            // caisson : un tube qui se rallume mal
            float a = Gresille(t, 47.9f, 0.42f, 0.12f), b = Gresille(t + 31f, 83.1f, 0.25f, 0.4f);
            Lueur(mCafe, TeinteTube, NitsAffiche * a * f);
            Lueur(mBac, TeinteTube, NitsAffiche * b * f);
            Eclat(lCaisson, LumensCaisson * 0.5f * (a + b) * f);

            // diodes : deux pages, un noir entre les deux
            float cycle = Mathf.Repeat(t, DureePage * 2f), dans = Mathf.Repeat(cycle, DureePage); int p = cycle < DureePage ? 0 : 1;
            float d = (dans < NoirPage ? 0f : 1f) * Gresille(t, 131.7f, 0.18f, 0.35f);
            if (mDiodes != null && p != page) { page = p; mDiodes.SetTextureOffset(idImage, new Vector2(0f, p == 0 ? 0.5f : 0f)); }
            Lueur(mDiodes, Color.white, NitsDiodes * d * f);
            Eclat(lDiodes, LumensDiodes * d * f);
        }

        public void Eteindre(RueContexte c)
        {
            // les panneaux restent en place de jour : ils n'apparaissent jamais sous les yeux du joueur
            Lueur(mFronton, Color.black, 0f); Lueur(mAmpoules, Color.black, 0f); Lueur(mVacille, Color.black, 0f);
            Lueur(mBac, Color.black, 0f); Lueur(mCafe, Color.black, 0f); Lueur(mDiodes, Color.black, 0f);
            Eclat(lFronton, 0f); Eclat(lCaisson, 0f); Eclat(lDiodes, 0f);
        }

        /// 1 la plupart du temps ; pendant une part du temps, grésille entre « bas » et 1.
        static float Gresille(float t, float graine, float part, float bas)
        {
            if (Mathf.PerlinNoise(t * 0.21f, graine) > 0.22f + part * 0.6f) return 1f;
            return Mathf.Lerp(bas, 1f, Mathf.SmoothStep(0f, 1f, Mathf.PerlinNoise(t * 13f, graine + 5.3f) * 2.4f - 0.7f));
        }

        static void Lueur(Material m, Color teinte, float nits) { if (m != null) m.SetColor(idLueur, teinte * nits); }

        static void Eclat(Light l, float lumens)
        {
            if (l == null) return;
            bool on = lumens > 1f; if (l.enabled != on) l.enabled = on;
            if (on) l.intensity = lumens / ParCandela;
        }

        // ------------------------------------------------------------ outils
        static Texture2D Image(string nom)
        {
            var t = Resources.Load<Texture2D>(Dossier + nom); if (t != null) t.anisoLevel = 8; return t;
        }

        static Material Matiere(Texture2D image, float lisse, float metal)
        {
            Material m = Mats.Lit(image != null ? Color.white : new Color(0.12f, 0.14f, 0.13f), lisse, metal); Mats.Albedo(m, image); return m;
        }

        static Material Lumineux(Texture2D image, float lisse)
        {
            Material m = Matiere(image, lisse, 0f); m.SetFloat("_AlbedoAffectEmissive", 1f); m.SetFloat("_EmissiveExposureWeight", 1f); m.SetColor(idLueur, Color.black); return m;
        }

        static void Regler(Light l, float brume, float rayon)
        {
            l.enabled = false; l.shapeRadius = rayon; var h = l.GetComponent<HDAdditionalLightData>(); if (h == null) return;
            h.volumetricDimmer = brume;
        }

        static void Poser(MeshBuilder mb, string nom, Transform parent, params Material[] m)
        {
            var o = new GameObject(nom); o.transform.SetParent(parent, false);
            o.AddComponent<MeshFilter>().sharedMesh = mb.Build(nom); var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = m;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera; r.shadowCastingMode = ShadowCastingMode.On;
        }

        /// Rectangle tourné vers +z de « r », image à l'endroit pour qui le regarde.
        static void Face(MeshBuilder mb, int sub, Vector3 p, Quaternion r, float l, float h, Rect uv)
        {
            Vector3 x = r * Vector3.right * (l / 2f), y = r * Vector3.up * (h / 2f);
            mb.Quad(sub, p + x - y, p - x - y, p - x + y, p + x + y, r * Vector3.forward, new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMax, uv.yMin), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMin, uv.yMax));
        }

        static void Cadre(MeshBuilder mb, int sub, Vector3 p, Quaternion r, float l, float h, float e)
        {
            foreach (float s in new[] { 1f, -1f })
            {
                Boite(mb, sub, p + r * new Vector3(0f, s * (h + e) / 2f, 0f), r * new Vector3(l + e * 2f, e, 0.05f));
                Boite(mb, sub, p + r * new Vector3(s * (l + e) / 2f, 0f, 0f), r * new Vector3(e, h, 0.05f));
            }
        }

        static void Boite(MeshBuilder mb, int sub, Vector3 p, Vector3 t)
        {
            t = new Vector3(Mathf.Abs(t.x), Mathf.Abs(t.y), Mathf.Abs(t.z)) / 2f;
            Cote(mb, sub, p, Vector3.right * t.x, Vector3.up * t.y, Vector3.forward * t.z);
            Cote(mb, sub, p, Vector3.forward * t.z, Vector3.up * t.y, Vector3.right * t.x);
            Cote(mb, sub, p, Vector3.right * t.x, Vector3.forward * t.z, Vector3.up * t.y);
        }

        static void Cote(MeshBuilder mb, int sub, Vector3 p, Vector3 u, Vector3 v, Vector3 n)
        {
            // image de la tôle à l'échelle du mètre, décalée d'une pièce à l'autre
            float a = p.x * 0.37f + p.y * 0.61f + p.z * 0.23f, l = u.magnitude * 1.4f, h = v.magnitude * 1.4f;
            foreach (float s in new[] { 1f, -1f })
                mb.Quad(sub, p + n * s - u - v, p + n * s + u - v, p + n * s + u + v, p + n * s - u + v, n.normalized * s, new Vector2(a - l, a - h), new Vector2(a + l, a - h), new Vector2(a + l, a + h), new Vector2(a - l, a + h));
        }
    }
}
