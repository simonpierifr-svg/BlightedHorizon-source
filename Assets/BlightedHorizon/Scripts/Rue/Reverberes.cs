using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>Éclairage public de Harlow : les réverbères du jeu rallumés, et quelques lampes suspendues à des câbles tendus d'une façade à l'autre.
    /// Peu de sources, fortes et abîmées : des îlots de lumière séparés par de vraies zones d'ombre.</summary>
    public sealed class Reverberes : IElementRue
    {
        // ------------------------------------------------------------ réglages
        const int MaxLumieres = 8, MaxOmbres = 6;
        /// Flux réel (lumens). Light.intensity attend des candelas depuis Unity 6 : la conversion est faite par Candelas().
        const float LumensRue = 4200f, LumensSuspendue = 7000f;
        const float AngleRue = 122f, AngleSuspendue = 118f, CoeurRue = 36f, CoeurSuspendue = 38f;
        const float PorteeRue = 13f, PorteeSuspendue = 18f;
        /// Luminance des verres, du réflecteur des lampes suspendues et du voile de lumière dans la pluie (nits).
        const float NitsLanterne = 130f, NitsSuspendue = 320f, NitsReflecteur = 14f, NitsVoile = 1.5f, NitsVoileSansBrouillard = 4f;
        const float Volume = 1f;
        /// Un réverbère du jeu ne se rallume qu'à cette distance (m) de toute autre lampe en vie : l'ombre reprend entre deux îlots.
        const float EcartIlots = 14f;
        /// Bas des lampes suspendues au-dessus de la chaussée, flèche du câble porteur, longueur entre câble et verre.
        const float HauteurLampe = 6f, Fleche = 0.45f, Pendant = 0.86f;
        /// Durée du fondu d'une ombre qui entre ou sort, avance (m) d'une lampe qui a déjà son ombre, distance où les ombres s'effacent.
        const float FonduOmbre = 0.8f, AvanceOmbre = 5f, PorteeOmbre = 48f;
        /// Balancement des lampes suspendues, en degrés, par vent de pluie.
        const float Balancement = 2.6f;
        static readonly Color Froid = new Color32(0xCF, 0xE4, 0xFF, 255), Sodium = new Color32(0xFF, 0xB2, 0x57, 255);
        enum Etat { Vive, Gresille, Mourante, Morte }
        /// Abscisses des ancrages au sud et au nord. La troisième portée traverse la place en biais, faute de façade au nord.
        static readonly (float sud, float nord, Etat etat)[] Portees =
        {
            (-60.4f, -59.6f, Etat.Vive), (-19.6f, -20.4f, Etat.Mourante), (-8.5f, 14.5f, Etat.Vive), (45.4f, 44.6f, Etat.Morte), (60.7f, 61.3f, Etat.Gresille)
        };

        static readonly int idLueur = Shader.PropertyToID("_EmissiveColor"), idIntensite = Shader.PropertyToID("_Intensity");

        sealed class Lampe
        {
            public bool jeu; public Etat etat;
            public Vector3 tete;            // ampoule, en coordonnées du plan
            public Vector3 avant;           // vers la chaussée (réverbères du jeu)
            public Transform objet;         // réverbère du jeu
            public Color teinte, lineaire;
            public Light lumiere; public HDAdditionalLightData hd; public float candelas, nits;
            public Material verre, reflecteur, voileMat; public Transform pivot, voile;
            public SolideRue solide;        // lampe suspendue et son câble ; null pour un réverbère du jeu
            public float phase, retard, eclat = -1f, fondu, distance; public bool voulue, change;
            public readonly List<Echange> echanges = new List<Echange>();
        }

        struct Echange { public Renderer rendu; public Material[] origine, allume; }

        readonly List<Lampe> lampes = new List<Lampe>();
        readonly List<(float x, Transform t)> cables = new List<(float x, Transform t)>();
        GameObject suspendues; Mesh maillageVoile; Texture2D textureVoile; Material metal;
        bool eveillee; float prochainChoix; int qualiteOmbres = -1;

        // ------------------------------------------------------------ construction
        public void Construire(RueContexte c)
        {
            if (c == null || c.racine == null || c.monde == null) return;
            var rues = new List<Lampe>();
            Retrouver(c, rues);
            for (int i = 0; i < Portees.Length; i++)
            {
                float x = (Portees[i].sud + Portees[i].nord) * 0.5f;
                lampes.Add(new Lampe { etat = Portees[i].etat, tete = new Vector3(x, c.Sol(x, 0f) + HauteurLampe, 0f) });
            }
            // les réverbères trop proches d'une lampe en vie restent morts, tels que le jeu les a posés
            int vives = 0; foreach (Lampe l in lampes) if (l.etat != Etat.Morte) vives++;
            rues.Sort((a, b) => a.tete.x.CompareTo(b.tete.x));
            foreach (Lampe r in rues)
            {
                bool seul = vives < MaxLumieres;
                foreach (Lampe l in lampes) if (l.etat != Etat.Morte && Mathf.Abs(l.tete.x - r.tete.x) < EcartIlots) seul = false;
                if (seul) { lampes.Add(r); vives++; }
            }

            // blanc froid et sodium alternent d'un bout à l'autre de la rue
            lampes.Sort((a, b) => a.tete.x.CompareTo(b.tete.x));
            var alea = new System.Random(7117); bool chaud = false;
            foreach (Lampe l in lampes)
            {
                l.teinte = chaud ? Sodium : Froid; l.lineaire = l.teinte.linear; if (l.etat != Etat.Morte) chaud = !chaud;
                l.phase = (float)alea.NextDouble() * 50f; l.retard = (float)alea.NextDouble();
            }

            try { PreparerVoile(); } catch { textureVoile = null; }
            suspendues = c.Vide("Lampes suspendues", Vector3.zero);
            try { Cables(c); } catch { }
            foreach (Lampe l in lampes)
            {
                try { if (l.jeu) Rallumer(c, l); else Suspendre(c, l); }
                catch { l.etat = Etat.Morte; }
            }
            // chaque lampe avec son câble, repérés par leur abscisse au milieu de la rue
            foreach (var p in cables)
            {
                Lampe l = lampes.Find(q => !q.jeu && Mathf.Abs(q.tete.x - p.x) < 0.01f);
                Transform bloc = c.Vide("Portée " + p.x.ToString("0"), Vector3.zero, 0f, suspendues.transform).transform;
                p.t.SetParent(bloc, false); if (l != null && l.pivot != null) l.pivot.SetParent(bloc, true);
                SolideRue s = SolideRue.Creer(bloc); if (l != null) l.solide = s;
            }
            Dormir();
        }

        /// Réverbères posés par le générateur sur les trottoirs de la rue principale.
        void Retrouver(RueContexte c, List<Lampe> sortie)
        {
            foreach (Transform racine in c.monde.transform)
                foreach (Transform groupe in racine)
                    foreach (Transform t in groupe)
                    {
                        Vector3 p = c.racine.InverseTransformPoint(t.position); float z = Mathf.Abs(p.z);
                        if (z < 3.8f || z > 6.6f || Mathf.Abs(p.x) > RueContexte.DemiLongueur) continue;
                        if (!t.name.StartsWith("street_lamp", System.StringComparison.Ordinal)) continue;
                        Vector3 av = c.racine.InverseTransformDirection(t.forward); av.y = 0f;
                        if (av.sqrMagnitude < 0.01f) av = new Vector3(0f, 0f, -Mathf.Sign(p.z));
                        var l = new Lampe { jeu = true, objet = t, avant = av.normalized };
                        if (Tete(c, l)) sortie.Add(l);
                    }
        }

        /// Ampoule d'après les limites de rendu : le plus petit morceau du modèle, sinon le haut du réverbère.
        static bool Tete(RueContexte c, Lampe l)
        {
            Renderer[] rendus = l.objet.GetComponentsInChildren<Renderer>(true);
            if (rendus.Length == 0) return false;
            foreach (Renderer r in rendus)
            {
                Mesh m = Maillage(r);
                if (m == null || !Morceaux(m, out int ampoule, out _)) continue;
                l.tete = c.racine.InverseTransformPoint(r.transform.TransformPoint(m.GetSubMesh(ampoule).bounds.center));
                return true;
            }
            Bounds b = rendus[0].bounds; foreach (Renderer r in rendus) b.Encapsulate(r.bounds);
            Vector3 centre = c.racine.InverseTransformPoint(new Vector3(b.center.x, b.max.y - b.size.y * 0.1f, b.center.z));
            l.tete = centre + l.avant * (Mathf.Min(b.extents.x, b.extents.z) * 0.5f);
            return true;
        }

        internal static Mesh Maillage(Renderer r) { var f = r.GetComponent<MeshFilter>(); return f != null ? f.sharedMesh : null; }

        /// Les lanternes du jeu ont trois morceaux : le poteau, le verre et l'ampoule, dans un ordre qui change selon le niveau de détail.
        internal static bool Morceaux(Mesh m, out int ampoule, out int verre)
        {
            ampoule = verre = -1;
            if (m.subMeshCount != 3) return false;
            float petit = float.MaxValue, grand = 0f; int poteau = -1;
            for (int i = 0; i < 3; i++)
            {
                float t = m.GetSubMesh(i).bounds.size.magnitude;
                if (t <= 0.0001f) return false;
                if (t < petit) { petit = t; ampoule = i; }
                if (t > grand) { grand = t; poteau = i; }
            }
            verre = 3 - ampoule - poteau;
            return ampoule != poteau && verre >= 0 && verre < 3 && verre != ampoule;
        }

        void Rallumer(RueContexte c, Lampe l)
        {
            l.nits = NitsLanterne; l.verre = Lueur(new Color(0.75f, 0.74f, 0.7f), 0.55f);
            foreach (Renderer r in l.objet.GetComponentsInChildren<Renderer>(true))
            {
                Mesh m = Maillage(r); Material[] avant = r.sharedMaterials;
                if (m == null || avant.Length != 3 || !Morceaux(m, out int ampoule, out int verre)) continue;
                var apres = (Material[])avant.Clone(); apres[ampoule] = l.verre; apres[verre] = l.verre;
                l.echanges.Add(new Echange { rendu = r, origine = avant, allume = apres });
            }
            // devant la lanterne, côté chaussée : ni le poteau ni le culot ne coupent le cône
            GameObject o = c.Vide("Lumière de réverbère", l.tete + l.avant * 0.32f + Vector3.down * 0.05f);
            o.transform.localRotation = Quaternion.LookRotation((Vector3.down + l.avant * 0.3f).normalized, l.avant);
            Eclairer(l, o, LumensRue, PorteeRue, AngleRue, CoeurRue);
            Voile(c, l);
        }

        void Eclairer(Lampe l, GameObject o, float lumens, float portee, float angle, float coeur)
        {
            l.candelas = Candelas(lumens, angle);
            l.lumiere = Lights.Spot(o, l.teinte, l.candelas, portee, angle, coeur, shadows: false);
            l.lumiere.lightUnit = LightUnit.Candela; l.lumiere.intensity = l.candelas; l.lumiere.useColorTemperature = false;
            l.hd = o.GetComponent<HDAdditionalLightData>();
            if (l.hd != null)
            {
                l.hd.affectsVolumetric = true; l.hd.volumetricDimmer = Volume; l.hd.volumetricFadeDistance = 130f;
                l.hd.shadowNearPlane = 0.3f; l.hd.shadowFadeDistance = PorteeOmbre; l.hd.shadowDimmer = 0f; l.hd.volumetricShadowDimmer = 0f;
            }
            l.lumiere.enabled = false;
        }

        internal static float Candelas(float lumens, float angle) => lumens / LightUnitUtils.GetSolidAngleFromSpotLight(angle);

        internal static Material Lueur(Color fond, float lisse)
        {
            Material modele = Resources.Load<Material>("Materiaux/LitLueur");
            Material m = modele != null ? new Material(modele) : Mats.Lit();
            m.name = "Verre de réverbère"; m.SetColor("_BaseColor", fond); m.SetFloat("_Smoothness", lisse); m.SetFloat("_Metallic", 0f);
            Mats.Emissive(m, Color.white, 1f); m.SetColor(idLueur, Color.black);
            return m;
        }

        // ------------------------------------------------------------ lampes suspendues
        /// Câbles porteurs, fil d'alimentation, platines et mâts, d'un seul maillage.
        void Cables(RueContexte c)
        {
            metal = Mats.Lit(new Color(0.055f, 0.06f, 0.06f), 0.55f, 0.35f);
            Physics.SyncTransforms();
            const int pas = 14; cables.Clear();
            foreach (var p in Portees)
            {
                var m = new MeshBuilder(1);
                float milieu = (p.sud + p.nord) * 0.5f, haut = c.Sol(milieu, 0f) + HauteurLampe + Pendant + Fleche;
                Vector3 a = Ancrage(c, m, p.sud, haut, false), b = Ancrage(c, m, p.nord, haut, true), avant = a, filAvant = a;
                for (int i = 1; i <= pas; i++)
                {
                    float s = (float)i / pas; Vector3 q = Vector3.Lerp(a, b, s) + Vector3.down * (Fleche * 4f * s * (1f - s));
                    m.Cylinder(0, avant, q, 0.014f, 0.014f, 5); avant = q;
                    // le fil électrique suit le câble en festons, du sud jusqu'à la lampe
                    if (i > pas / 2) continue;
                    Vector3 f = q + Vector3.down * (i % 2 == 0 ? 0.02f : 0.13f);
                    m.Cylinder(0, filAvant, f, 0.008f, 0.008f, 4); filAvant = f;
                }
                cables.Add((milieu, Poser("Câbles", suspendues.transform, m.Build("Câbles de rue"), ShadowCastingMode.Off, metal).transform));
            }
        }

        /// Platine et anneau sur la façade ; sur un bâtiment trop bas, un petit mât dépasse du toit. Rend le point d'attache.
        Vector3 Ancrage(RueContexte c, MeshBuilder m, float x, float y, bool nord)
        {
            float cote = nord ? 1f : -1f, z = RueContexte.Facade, hauteur = 20f;
            foreach (FacadeRue f in FacadeRue.Toutes) if (f.nord == nord && Mathf.Abs(f.z) < 8f && Mathf.Abs(x - f.x) <= f.largeur * 0.5f) hauteur = f.hauteur;
            float sol = c.Sol(x, cote * 6.5f), toit = sol + hauteur;
            // mur réel, si sa boîte de collision répond
            Vector3 depart = c.racine.TransformPoint(new Vector3(x, Mathf.Min(y, toit - 0.6f), 0f));
            if (Physics.Raycast(depart, c.racine.TransformDirection(new Vector3(0f, 0f, cote)), out RaycastHit touche, 8f, ~0, QueryTriggerInteraction.Ignore) && touche.distance > 6.5f) z = touche.distance;
            if (y > toit - 0.4f)
            {
                float pied = toit - 1.3f, zm = cote * (z - 0.07f);
                m.Cylinder(0, new Vector3(x, pied, zm), new Vector3(x, y + 0.12f, zm), 0.042f, 0.042f, 8);
                m.Cylinder(0, new Vector3(x, y + 0.12f, zm), new Vector3(x, y + 0.16f, zm), 0.042f, 0.004f, 8);
                Boite(m, 0, new Vector3(x, pied + 0.15f, cote * (z - 0.03f)), new Vector3(0.2f, 0.07f, 0.12f));
                Boite(m, 0, new Vector3(x, pied + 0.85f, cote * (z - 0.03f)), new Vector3(0.2f, 0.07f, 0.12f));
                return new Vector3(x, y, cote * (z - 0.11f));
            }
            Boite(m, 0, new Vector3(x, y, cote * (z - 0.01f)), new Vector3(0.16f, 0.24f, 0.05f));
            m.Cylinder(0, new Vector3(x, y, cote * z), new Vector3(x, y, cote * (z - 0.16f)), 0.022f, 0.016f, 6);
            return new Vector3(x, y, cote * (z - 0.15f));
        }

        void Suspendre(RueContexte c, Lampe l)
        {
            if (metal == null) metal = Mats.Lit(new Color(0.055f, 0.06f, 0.06f), 0.55f, 0.35f);
            l.nits = NitsSuspendue; l.verre = Lueur(new Color(0.7f, 0.7f, 0.68f), 0.6f); l.reflecteur = Lueur(new Color(0.6f, 0.6f, 0.57f), 0.35f);
            l.pivot = c.Vide(l.teinte == Sodium ? "Lampe suspendue (sodium)" : "Lampe suspendue (tube)", l.tete + Vector3.up * Pendant, 0f, suspendues.transform).transform;
            Poser("Abat-jour", l.pivot, l.teinte == Sodium ? Cloche() : Rampe(), ShadowCastingMode.Off, metal, l.reflecteur, l.verre);
            if (l.etat == Etat.Morte) return;
            GameObject o = c.Vide("Lumière", Vector3.down * (Pendant + 0.04f), 0f, l.pivot);
            o.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Eclairer(l, o, LumensSuspendue, PorteeSuspendue, AngleSuspendue, CoeurSuspendue);
            Voile(c, l);
        }

        static GameObject Poser(string nom, Transform parent, Mesh maillage, ShadowCastingMode ombre, params Material[] matieres)
        {
            var o = new GameObject(nom); o.transform.SetParent(parent, false);
            o.AddComponent<MeshFilter>().sharedMesh = maillage;
            var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = matieres; r.shadowCastingMode = ombre;
            return o;
        }

        /// Gamelle émaillée ronde, verre bombé dessous. Origine : la pince sur le câble porteur.
        internal static Mesh Cloche()
        {
            var m = new MeshBuilder(3); const int t = 20;
            Boite(m, 0, Vector3.zero, new Vector3(0.05f, 0.07f, 0.09f));
            m.Cylinder(0, Vector3.zero, new Vector3(0f, -0.42f, 0f), 0.011f, 0.011f, 6);
            Tour(m, 0, new[] { -0.38f, -0.41f, -0.50f, -0.52f }, new[] { 0.012f, 0.045f, 0.055f, 0.08f }, t, false);
            Tour(m, 0, new[] { -0.52f, -0.55f, -0.62f, -0.70f, -0.75f, -0.77f }, new[] { 0.08f, 0.16f, 0.27f, 0.345f, 0.37f, 0.38f }, t, false);
            Tour(m, 1, new[] { -0.55f, -0.63f, -0.71f, -0.77f }, new[] { 0.10f, 0.25f, 0.335f, 0.378f }, t, true);
            Tour(m, 2, new[] { -0.66f, -0.74f, -0.80f, -0.84f, -Pendant }, new[] { 0.15f, 0.16f, 0.135f, 0.08f, 0f }, t, false);
            return m.Build("Lampe de rue ronde");
        }

        /// Rampe à tube allongée dans le sens de la rue, tenue par deux brins en V.
        static Mesh Rampe()
        {
            var m = new MeshBuilder(3); const float L = 0.55f, h0 = -0.60f, h1 = -0.68f, h2 = -0.79f, a = 0.07f, b = 0.17f;
            Boite(m, 0, Vector3.zero, new Vector3(0.09f, 0.07f, 0.09f));
            m.Cylinder(0, Vector3.zero, new Vector3(-0.38f, h0, 0f), 0.008f, 0.008f, 5);
            m.Cylinder(0, Vector3.zero, new Vector3(0.38f, h0, 0f), 0.008f, 0.008f, 5);
            m.Cylinder(0, new Vector3(0.03f, 0f, 0f), new Vector3(0.10f, h0, 0f), 0.011f, 0.011f, 5);
            // dos, flancs inclinés, retombées, bouts
            m.Quad(0, new Vector3(-L, h0, -a), new Vector3(L, h0, -a), new Vector3(L, h0, a), new Vector3(-L, h0, a), Vector3.up);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Quad(0, new Vector3(-L, h0, s * a), new Vector3(L, h0, s * a), new Vector3(L, h1, s * b), new Vector3(-L, h1, s * b), new Vector3(0f, b - a, s * (h0 - h1)).normalized);
                m.Quad(0, new Vector3(-L, h1, s * b), new Vector3(L, h1, s * b), new Vector3(L, h2, s * b), new Vector3(-L, h2, s * b), new Vector3(0f, 0f, s));
                m.Quad(1, new Vector3(-L, h1, s * (b - 0.008f)), new Vector3(L, h1, s * (b - 0.008f)), new Vector3(L, h2, s * (b - 0.008f)), new Vector3(-L, h2, s * (b - 0.008f)), new Vector3(0f, 0f, -s));
                m.Quad(0, new Vector3(s * L, h0, -a), new Vector3(s * L, h0, a), new Vector3(s * L, h1, b), new Vector3(s * L, h1, -b), new Vector3(s, 0f, 0f));
                m.Quad(0, new Vector3(s * L, h1, -b), new Vector3(s * L, h1, b), new Vector3(s * L, h2, b), new Vector3(s * L, h2, -b), new Vector3(s, 0f, 0f));
                m.Quad(1, new Vector3(s * (L - 0.008f), h1, -b), new Vector3(s * (L - 0.008f), h1, b), new Vector3(s * (L - 0.008f), h2, b), new Vector3(s * (L - 0.008f), h2, -b), new Vector3(-s, 0f, 0f));
            }
            m.Quad(1, new Vector3(-L, h1, -b), new Vector3(L, h1, -b), new Vector3(L, h1, b), new Vector3(-L, h1, b), Vector3.down);
            // verre : demi-cylindre laiteux qui dépasse sous la tôle
            const int n = 8; float r = 0.12f, y0 = -Pendant + r;
            for (int i = 0; i < n; i++)
            {
                float u = Mathf.PI * i / n, v = Mathf.PI * (i + 1) / n, w = (u + v) * 0.5f;
                Vector3 p = new Vector3(0f, y0 - Mathf.Sin(u) * r, Mathf.Cos(u) * r), q = new Vector3(0f, y0 - Mathf.Sin(v) * r, Mathf.Cos(v) * r), d = Vector3.right * (L - 0.05f);
                m.Quad(2, p - d, p + d, q + d, q - d, new Vector3(0f, -Mathf.Sin(w), Mathf.Cos(w)));
                for (int s = -1; s <= 1; s += 2) m.Quad(2, d * s + new Vector3(0f, y0, 0f), p + d * s, q + d * s, d * s + new Vector3(0f, y0, 0f), new Vector3(s, 0f, 0f));
            }
            return m.Build("Lampe de rue à tube");
        }

        /// Pièce tournée autour de y, normales lissées le long du profil (du haut vers le bas).
        static void Tour(MeshBuilder m, int sub, float[] y, float[] r, int seg, bool dedans)
        {
            int debut = m.V.Count, k = y.Length; float sens = dedans ? -1f : 1f;
            for (int j = 0; j < k; j++)
            {
                int j0 = Mathf.Max(0, j - 1), j1 = Mathf.Min(k - 1, j + 1);
                Vector2 n = new Vector2(y[j0] - y[j1], r[j1] - r[j0]).normalized * sens;
                for (int i = 0; i <= seg; i++)
                {
                    float f = Mathf.PI * 2f * i / seg, x = Mathf.Cos(f), z = Mathf.Sin(f);
                    m.V.Add(new Vector3(x * r[j], y[j], z * r[j])); m.N.Add(new Vector3(x * n.x, n.y, z * n.x)); m.UV.Add(new Vector2((float)i / seg, (float)j / (k - 1)));
                }
            }
            for (int j = 0; j + 1 < k; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = debut + j * (seg + 1) + i, b = a + seg + 1; Vector3 face = m.N[a] + m.N[b + 1];
                    if (r[j] > 0.0001f) Triangle(m, sub, a, a + 1, b + 1, face);
                    if (r[j + 1] > 0.0001f) Triangle(m, sub, a, b + 1, b, face);
                }
        }

        static void Triangle(MeshBuilder m, int sub, int a, int b, int c, Vector3 face)
        {
            bool bon = Vector3.Dot(Vector3.Cross(m.V[b] - m.V[a], m.V[c] - m.V[a]), face) >= 0f;
            m.Sub[sub].Add(a); m.Sub[sub].Add(bon ? b : c); m.Sub[sub].Add(bon ? c : b);
        }

        static void Boite(MeshBuilder m, int sub, Vector3 c, Vector3 t)
        {
            Vector3 x = Vector3.right * t.x * 0.5f, y = Vector3.up * t.y * 0.5f, z = Vector3.forward * t.z * 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                m.Quad(sub, c + x * s - y - z, c + x * s + y - z, c + x * s + y + z, c + x * s - y + z, Vector3.right * s);
                m.Quad(sub, c + y * s - x - z, c + y * s + x - z, c + y * s + x + z, c + y * s - x + z, Vector3.up * s);
                m.Quad(sub, c + z * s - x - y, c + z * s + x - y, c + z * s + x + y, c + z * s - x + y, Vector3.forward * s);
            }
        }

        // ------------------------------------------------------------ voile de lumière dans la pluie
        /// Cône doux dessiné sur un panneau tourné vers la caméra autour de la verticale : pas d'arête visible, contrairement à un vrai cône.
        void PreparerVoile()
        {
            const int l = 128, h = 128; var px = new Color32[l * h]; var alea = new System.Random(311);
            for (int j = 0; j < h; j++)
                for (int i = 0; i < l; i++)
                {
                    float t = 1f - (j + 0.5f) / h, x = 2f * (i + 0.5f) / l - 1f, w = Mathf.Lerp(0.05f, 0.85f, t);
                    float a = Mathf.Exp(-(x / w) * (x / w) * 2.4f) * Mathf.Pow(1f - t, 1.2f) / (1f + 3f * t) * Mathf.SmoothStep(0f, 1f, t / 0.05f) * Mathf.Clamp01((1f - Mathf.Abs(x)) * 8f);
                    // un soupçon de grain contre les paliers du dégradé
                    px[j * l + i] = new Color32(255, 255, 255, (byte)Mathf.Clamp(a * 255f + (float)alea.NextDouble() - 0.5f, 0f, 255f));
                }
            textureVoile = new Texture2D(l, h, TextureFormat.RGBA32, true) { name = "Voile de réverbère", wrapMode = TextureWrapMode.Clamp };
            textureVoile.SetPixels32(px); textureVoile.Apply(true, true);
            var m = new MeshBuilder(1);
            m.Quad(0, new Vector3(-1f, -1f, 0f), new Vector3(1f, -1f, 0f), new Vector3(1f, 0f, 0f), new Vector3(-1f, 0f, 0f), Vector3.back);
            maillageVoile = m.Build("Voile de réverbère");
            maillageVoile.SetColors(new[] { Color.white, Color.white, Color.white, Color.white });
        }

        void Voile(RueContexte c, Lampe l)
        {
            if (textureVoile == null || maillageVoile == null) return;
            try
            {
                l.voileMat = Mats.Particles(additive: true, intensity: 0f, light: true);
                Mats.ParticleTexture(l.voileMat, textureVoile);
                l.voileMat.SetColor("_BaseColor", l.teinte); l.voileMat.SetFloat("_Plancher", 0f);
            }
            catch { l.voileMat = null; return; }
            float haut = Mathf.Max(1f, l.tete.y - c.Sol(l.tete.x, l.tete.z) + 0.05f);
            GameObject o = Poser("Voile", c.racine, maillageVoile, ShadowCastingMode.Off, l.voileMat);
            o.GetComponent<MeshRenderer>().receiveShadows = false;
            l.voile = o.transform; l.voile.localPosition = l.tete; l.voile.localScale = new Vector3(haut * 0.8f, haut, 1f);
        }

        // ------------------------------------------------------------ vie
        public void Animer(RueContexte c)
        {
            if (suspendues == null) return;
            if (!eveillee) Eveiller();
            float mise = Mathf.Clamp01(c.Nuit * c.Force);
            if (c.Temps >= prochainChoix || c.Temps < prochainChoix - 1f) { prochainChoix = c.Temps + 0.25f; ChoisirOmbres(c); }
            Ombres(c.Dt);
            float voile = (c.Qualite <= 0 ? NitsVoileSansBrouillard : NitsVoile) * (0.2f + 0.8f * c.Pluie);
            for (int i = 0; i < lampes.Count; i++)
            {
                Lampe l = lampes[i];
                if (l.pivot != null) Balancer(l, c);
                if (l.etat == Etat.Morte) continue;
                // chaque lampe s'amorce à son moment quand la nuit tombe
                float k = Mathf.Clamp01((mise - l.retard * 0.35f) / 0.65f);
                k *= l.etat == Etat.Mourante ? Agonie(c.Temps) : l.etat == Etat.Gresille ? Gresillement(c.Temps) : 0.985f + 0.015f * Mathf.Sin(c.Temps * 11f + l.phase);
                if (l.solide != null) k *= l.solide.Presence;
                bool allumee = k > 0.002f;
                // de jour, même sous la pluie, la lanterne garde le verre du jeu
                Changer(l, mise > 0.002f);
                if (l.lumiere != null)
                {
                    if (l.lumiere.enabled != allumee) l.lumiere.enabled = allumee;
                    if (allumee) l.lumiere.intensity = l.candelas * k;
                }
                if (Mathf.Abs(k - l.eclat) > 0.004f || (!allumee && l.eclat > 0f))
                {
                    l.eclat = allumee ? k : 0f;
                    // le verre et le réflecteur suivent la lumière
                    Color e = l.lineaire * (l.nits * l.eclat); e.a = 1f;
                    if (l.verre != null) l.verre.SetColor(idLueur, e);
                    if (l.reflecteur != null) { Color f = l.lineaire * (NitsReflecteur * l.eclat); f.a = 1f; l.reflecteur.SetColor(idLueur, f); }
                }
                if (l.voile != null)
                {
                    float dx = c.Camera.x - l.tete.x, dz = c.Camera.z - l.tete.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                    // de dessous, un panneau vertical se trahirait : le brouillard prend le relais
                    float f = voile * k * Mathf.SmoothStep(0f, 1f, (d - 2.5f) / 5f);
                    bool vu = f > 0.004f;
                    if (l.voile.gameObject.activeSelf != vu) l.voile.gameObject.SetActive(vu);
                    if (vu) { l.voile.localRotation = Quaternion.Euler(0f, Mathf.Atan2(-dx, -dz) * Mathf.Rad2Deg, 0f); l.voileMat.SetFloat(idIntensite, f); }
                }
            }
        }

        static void Balancer(Lampe l, RueContexte c)
        {
            float t = c.Temps, p = l.phase, force = Balancement * (0.3f + 0.7f * c.Pluie);
            // longueur de pendule ~0,8 m : période proche de 1,8 s, gonflée par des rafales lentes
            float rafale = 0.45f + 0.55f * Mathf.PerlinNoise(t * 0.17f, p);
            float versX = (0.35f + Mathf.Sin(t * 3.4f + p)) * rafale * force, versZ = (0.35f + Mathf.Sin(t * 3.1f + p * 1.7f)) * rafale * force;
            l.pivot.localRotation = Quaternion.Euler(-versZ * RueContexte.Vent.z, 0f, versX * RueContexte.Vent.x);
        }

        /// Lampe en fin de vie : tient, grésille, s'éteint, se réamorce. Cycle de 9 s, tirage différent à chaque tour.
        static float Agonie(float temps)
        {
            float cycle = Mathf.Floor(temps / 9f), t = temps - cycle * 9f, grain = Hasard(Mathf.Floor(temps * 11f));
            float tient = 3.6f + 1.8f * Hasard(cycle + 0.37f);
            if (t < tient) return grain > 0.94f ? 0.35f : 0.72f + 0.08f * grain;
            if (t < tient + 1.1f) return grain > 0.5f ? 0.6f : 0.06f;
            if (t < 7.6f) return grain > 0.93f ? 0.25f : 0.015f;
            return Mathf.Lerp(0.12f, 0.72f, (t - 7.6f) / 1.4f) * (grain > 0.8f ? 0.5f : 1f);
        }

        /// Tube mal amorcé : franc la plupart du temps, avec de courtes chutes groupées toutes les quelques secondes.
        internal static float Gresillement(float temps)
        {
            bool crise = Hasard(Mathf.Floor(temps / 1.3f) + 0.71f) > 0.72f;
            float grain = Hasard(Mathf.Floor(temps * 14f) + 0.19f);
            return crise ? (grain > 0.55f ? 0.95f : 0.3f + 0.4f * grain) : 0.93f + 0.05f * grain;
        }

        static float Hasard(float n) { float s = Mathf.Sin(n * 12.9898f) * 43758.547f; return s - Mathf.Floor(s); }

        // ------------------------------------------------------------ ombres
        static int NombreOmbres(int qualite) => qualite >= 3 ? MaxOmbres : qualite == 2 ? 4 : qualite == 1 ? 3 : 2;

        /// Les plus proches de la caméra, avec une avance à celles qui ont déjà leur ombre pour ne pas osciller.
        void ChoisirOmbres(RueContexte c)
        {
            if (qualiteOmbres != c.Qualite)
            {
                qualiteOmbres = c.Qualite; int taille = c.Qualite >= 3 ? 1024 : 512;
                foreach (Lampe l in lampes) if (l.hd != null) { l.hd.SetShadowResolutionOverride(true); l.hd.SetShadowResolution(taille); }
            }
            foreach (Lampe l in lampes)
            {
                l.voulue = false;
                l.distance = l.hd == null || l.etat == Etat.Morte ? float.MaxValue : (c.Camera - l.tete).magnitude - (l.fondu > 0f ? AvanceOmbre : 0f);
            }
            for (int n = NombreOmbres(c.Qualite); n > 0; n--)
            {
                Lampe mieux = null;
                foreach (Lampe l in lampes) if (!l.voulue && l.distance < PorteeOmbre && (mieux == null || l.distance < mieux.distance)) mieux = l;
                if (mieux == null) break;
                mieux.voulue = true;
            }
        }

        /// L'ombre s'efface avant que sa place soit rendue, puis la suivante monte : jamais plus que le compte, jamais de saut.
        void Ombres(float dt)
        {
            int prises = 0; float pas = dt / FonduOmbre;
            foreach (Lampe l in lampes) if (l.hd != null && l.lumiere.shadows != LightShadows.None) prises++;
            int max = NombreOmbres(qualiteOmbres);
            foreach (Lampe l in lampes)
            {
                if (l.hd == null) continue;
                bool active = l.lumiere.shadows != LightShadows.None;
                if (l.voulue && !active) { if (prises >= max) continue; l.lumiere.shadows = LightShadows.Soft; prises++; }
                else if (!l.voulue && !active) continue;
                l.fondu = Mathf.MoveTowards(l.fondu, l.voulue ? 1f : 0f, pas);
                l.hd.shadowDimmer = l.fondu; l.hd.volumetricShadowDimmer = l.fondu;
                if (!l.voulue && l.fondu <= 0f) { l.lumiere.shadows = LightShadows.None; prises--; }
            }
        }

        // ------------------------------------------------------------ réveil et sommeil
        void Eveiller()
        {
            eveillee = true; prochainChoix = 0f;
        }

        static void Changer(Lampe l, bool allume)
        {
            if (l.change == allume) return;
            l.change = allume;
            foreach (Echange e in l.echanges) if (e.rendu != null) e.rendu.sharedMaterials = allume ? e.allume : e.origine;
        }

        void Dormir()
        {
            eveillee = false;
            foreach (Lampe l in lampes)
            {
                Changer(l, false);
                l.fondu = 0f; l.voulue = false; l.eclat = 0f;
                if (l.lumiere != null) { l.lumiere.enabled = false; l.lumiere.shadows = LightShadows.None; }
                if (l.hd != null) { l.hd.shadowDimmer = 0f; l.hd.volumetricShadowDimmer = 0f; }
                if (l.verre != null) l.verre.SetColor(idLueur, Color.black);
                if (l.reflecteur != null) l.reflecteur.SetColor(idLueur, Color.black);
                if (l.voile != null) l.voile.gameObject.SetActive(false);
            }
        }

        public void Eteindre(RueContexte c) => Dormir();
    }
}
