using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Mobilier de la rue de Harlow : feux de baril, barrage militaire abandonné (barrières, sacs, cônes, gyrophare),
    /// câbles entre façades, bâches, et une épave qui brûle à l'est. Barrières, sacs, caisse, barils et épave arrêtent le joueur (boîtes suivies par SolideRue, absentes d'un serveur dédié) ; aucun dégât, rien sur le réseau.
    /// La fumée des feux est faite par VapeurRue, leur son par SonsPluie, aux mêmes places.
    /// </summary>
    public sealed class MobilierRue : IElementRue
    {
        // ------------------------------------------------------------ réglages
        /// Flux réels en lumens ; Light.intensity attend des candelas (division par 4 pi).
        const float LumensBaril = 1100f, LumensCarcasse = 3600f, LumensGyro = 3000f;
        const float ParCandela = 12.57f;
        const float PorteeBaril = 9f, PorteeCarcasse = 15f, PorteeGyro = 13f;
        const float NitsBraise = 260f, NitsGyroRepos = 25f, NitsGyroEclat = 420f;
        /// Tours par seconde du gyrophare, ouverture et plongée du faisceau (degrés).
        const float ToursGyro = 0.75f, AngleGyro = 62f, PlongeeGyro = 9f;
        /// Lissé et assombrissement des matières, sèches puis trempées.
        const float LisseMouille = 0.82f, SombreMouille = 0.72f;
        
        static readonly Vector2[] Barils = { new Vector2(-24f, 4.7f), new Vector2(9f, -4.7f), new Vector2(37.5f, 4.7f) };
        static readonly Vector2 Carcasse = new Vector2(64f, 1.8f);
        const float XBarrage = 21.5f, XBarrageOuest = -26.4f;

        /// Portées des câbles : x et hauteur au sud, x et hauteur au nord, flèche, nombre de fils. Les abscisses évitent les lampes suspendues.
        static readonly float[,] Portees =
        {
            { -57.5f, 5.9f, -55.5f, 7.2f, 0.42f, 3 }, { -39.5f, 4.9f, -40.5f, 5.9f, 0.18f, 2 }, { -22.4f, 8.4f, -23.2f, 7.6f, 0.5f, 3 },
            { -10.5f, 7.4f, -14.4f, 7.9f, 0.55f, 2 }, { 11.2f, 8.2f, 14.6f, 7.6f, 0.5f, 3 }, { 23.4f, 6.6f, 23.9f, 7.4f, 0.4f, 2 },
            { 39.5f, 6.1f, 40.6f, 7.6f, 0.45f, 3 }, { 57.5f, 7.8f, 57.0f, 8.2f, 0.45f, 2 }
        };
        /// Bâches pendues à un câble : numéro de portée, place sur le câble (0 sud, 1 nord), largeur, hauteur.
        static readonly float[,] Pendues = { { 2, 0.30f, 2.3f, 2.1f }, { 4, 0.66f, 1.9f, 2.3f }, { 7, 0.36f, 2.5f, 2.4f } };

        /// Un feu posé : place réelle de sa lumière (coordonnées du plan, après décalage) et objet qui le porte.
        public struct Feu { public Vector3 place; public bool epave; public SolideRue objet; }
        /// Suivis par VapeurRue (fumée) et SonsPluie (crépitement).
        public static readonly List<Feu> Feux = new List<Feu>();

        static readonly int idLueur = Shader.PropertyToID("_EmissiveColor"), idCouleur = Shader.PropertyToID("_BaseColor"), idLisse = Shader.PropertyToID("_Smoothness"),
            idLisseMin = Shader.PropertyToID("_SmoothnessRemapMin"), idLisseMax = Shader.PropertyToID("_SmoothnessRemapMax");

        sealed class Matiere { public Material m; public Color sec; public float lisse, min, max; public bool masque; }
        sealed class Foyer { public Transform racine; public Light lumiere; public float candelas, phase; public Vector3[] langues; public float[] tailles; public ParticleSystem[] flammes; public float[] debits; public SolideRue objet; public float vif = -1f; }
        sealed class Pan { public Transform t; public Quaternion repos; public float phase; }

        readonly List<Matiere> matieres = new List<Matiere>();
        readonly Dictionary<Material, Material> clones = new Dictionary<Material, Material>();
        readonly List<Foyer> foyers = new List<Foyer>();
        readonly List<Pan> pans = new List<Pan>();
        GameObject racine; Transform faisceau; Light gyro; Material dome, braise, acier, noir, toile, cone, panneau;
        Vector3 posGyro; Color teinteGyro, teinteBraise; float mouille = -1f; bool allume; SolideRue barrage;

        // ------------------------------------------------------------ construction
        public void Construire(RueContexte c)
        {
            if (c == null || c.racine == null || c.monde == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            Random.State hasard = Random.state;     // le tirage du jeu ne doit pas bouger
            try
            {
                Physics.SyncTransforms(); Feux.Clear();
                racine = c.Vide("Mobilier de la rue", Vector3.zero);
                Matieres();
                foreach (Vector2 b in Barils) Baril(c, b);
                Epave(c);
                int n = racine.transform.childCount; Barrage(c); barrage = SolideRue.Creer(racine.transform, n);
                n = racine.transform.childCount; BarrageOuest(c); SolideRue.Creer(racine.transform, n);
                Cables(c);
            }
            finally { Random.state = hasard; }
        }

        static T Charge<T>(string nom) where T : Object => Resources.Load<T>("Rue/MobilierRue/" + nom);

        void Matieres()
        {
            acier = Suit(Mats.Lit(new Color(0.17f, 0.17f, 0.165f), 0.4f, 0.55f));
            noir = Suit(Mats.Lit(new Color(0.022f, 0.022f, 0.024f), 0.35f));
            cone = Suit(Mats.Lit(Color.white, 0.3f)); Mats.Albedo(cone, Charge<Texture2D>("cone"));
            panneau = Suit(Mats.Lit(Color.white, 0.3f)); Mats.Albedo(panneau, Charge<Texture2D>("panneau"));
            toile = Suit(Mats.Lit(Color.white, 0.22f)); Mats.Albedo(toile, Charge<Texture2D>("toile")); Mats.Normal(toile, Charge<Texture2D>("toile_nor"), 0.8f);
            Color ambre = new Color(1f, 0.42f, 0.04f), rouge = new Color(1f, 0.2f, 0.03f);
            teinteGyro = ambre.linear; teinteBraise = rouge.linear;
            dome = Lueur(new Color(0.5f, 0.17f, 0.01f), 0.88f, ambre); braise = Lueur(new Color(0.03f, 0.02f, 0.02f), 0.1f, rouge);
        }

        static Material Lueur(Color fond, float lisse, Color teinte)
        {
            Material modele = Resources.Load<Material>("Materiaux/LitLueur"), m = modele != null ? new Material(modele) : Mats.Lit();
            m.SetColor("_BaseColor", fond); m.SetFloat("_Smoothness", lisse); Mats.Emissive(m, teinte, 1f); m.SetColor(idLueur, Color.black); return m;
        }

        /// Inscrit un matériau à nous dans la liste de ceux qui se mouillent.
        Material Suit(Material m)
        {
            bool k = m.IsKeywordEnabled("_MASKMAP") && m.HasProperty(idLisseMax);
            matieres.Add(new Matiere { m = m, sec = m.GetColor(idCouleur), lisse = m.GetFloat(idLisse), masque = k, min = k ? m.GetFloat(idLisseMin) : 0f, max = k ? m.GetFloat(idLisseMax) : 0f });
            return m;
        }

        /// Copie mouillable d'un matériau du jeu ; la teinte sert à noircir l'épave.
        Material Copie(Material source, Color teinte)
        {
            if (source == null) return null;
            if (clones.TryGetValue(source, out Material m)) return m;
            m = new Material(source) { name = source.name + " (rue)" };
            if (!m.HasProperty(idCouleur) || !m.HasProperty(idLisse)) return clones[source] = m;
            m.SetColor(idCouleur, source.GetColor(idCouleur) * teinte);
            return clones[source] = Suit(m);
        }

        /// Hauteur où poser un objet : dessus du trottoir ou de la chaussée tel qu'il est vraiment.
        static float Pose(RueContexte c, float x, float z)
        {
            float y = c.Sol(x, z), az = Mathf.Abs(z);
            if (az > RueContexte.DemiChaussee && az < RueContexte.BordTrottoir) y = Mathf.Max(y, RueContexte.HautTrottoir);
            return y;
        }

        /// Décalage le long de x qui évite le mieux ce que le jeu a déjà posé. Une place : x, z, demi-largeur en x, demi-largeur en z.
        static float Decale(RueContexte c, params Vector4[] places)
        {
            float mieux = 0f; int moins = int.MaxValue;
            for (int i = 0; i <= 16; i++)
            {
                float dx = (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 0.6f; int pris = 0;
                foreach (Vector4 p in places)
                {
                    Vector3 m = c.racine.TransformPoint(new Vector3(p.x + dx, Pose(c, p.x + dx, p.y) + 0.8f, p.y));
                    if (Physics.CheckBox(m, new Vector3(p.z, 0.5f, p.w), c.racine.rotation, ~0, QueryTriggerInteraction.Ignore)) pris++;
                }
                if (pris < moins) { moins = pris; mieux = dx; }
                if (pris == 0) break;
            }
            return mieux;
        }

        /// Modèle du jeu recentré sur son emprise, sans collider, avec des matériaux copiés. Dimensions rendues dans taille.
        Transform Objet(RueContexte c, string id, Vector3 plan, float lacet, float taille, bool parHauteur, Color teinte, out Vector3 dims, float roulis = 0f)
        {
            dims = Vector3.one; if (!PropLibrary.Has(id)) return null;
            // mesuré à l'origine du monde, sans rotation : l'emprise est alors exacte
            var porte = new GameObject(id + " (rue)");
            GameObject o = PropLibrary.Spawn(id, Vector3.zero, 0f, taille, porte.transform, collider: false, byHeight: parHauteur);
            Renderer[] rs = o != null ? o.GetComponentsInChildren<Renderer>() : null;
            if (rs == null || rs.Length == 0) { Object.Destroy(porte); return null; }
            Bounds b = rs[0].bounds; foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            o.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z); dims = b.size;
            foreach (Collider k in porte.GetComponentsInChildren<Collider>()) k.enabled = false;
            foreach (Renderer r in rs)
            {
                Material[] l = r.sharedMaterials; for (int i = 0; i < l.Length; i++) l[i] = Copie(l[i], teinte);
                r.sharedMaterials = l;
            }
            porte.transform.SetParent(racine.transform, false);
            porte.transform.localPosition = plan; porte.transform.localRotation = Quaternion.Euler(0f, lacet, roulis);
            // une boîte simple ; la bâche au sol se franchit, la portière ouverte de l'épave ne compte pas
            if (id != "bh_bache") { var k = porte.AddComponent<BoxCollider>(); k.center = Vector3.up * dims.y * 0.5f; k.size = id == "sf_epave_berline" ? new Vector3(dims.x * 0.72f, dims.y, dims.z) : dims; if (id == "sf_epave_berline") k.center += Vector3.left * 0.3f; }
            return porte.transform;
        }

        Transform Forme(string nom, MeshBuilder mb, Transform parent, Vector3 plan, float lacet, bool ombre, params Material[] m)
        {
            var o = new GameObject(nom); o.transform.SetParent(parent, false); o.transform.localPosition = plan; o.transform.localRotation = Quaternion.Euler(0f, lacet, 0f);
            o.AddComponent<MeshFilter>().sharedMesh = mb.Build(nom); var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = m; r.shadowCastingMode = ombre ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return o.transform;
        }

        static void Boite(MeshBuilder mb, int s, Vector3 c, Vector3 t)
        {
            Vector3 h = t / 2f;
            for (int a = 0; a < 3; a++)
                for (int k = -1; k <= 1; k += 2)
                {
                    Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero; n[a] = k; u[(a + 1) % 3] = h[(a + 1) % 3]; v[(a + 2) % 3] = h[(a + 2) % 3];
                    Vector3 p = c + n * h[a]; mb.Quad(s, p - u - v, p + u - v, p + u + v, p - u + v, n);
                }
        }

        // ------------------------------------------------------------ feux
        void Baril(RueContexte c, Vector2 b)
        {
            float x = b.x + Decale(c, new Vector4(b.x, b.y, 0.45f, 0.45f)); Vector3 p = new Vector3(x, Pose(c, x, b.y), b.y);
            Transform t = Objet(c, "barrel_stove", p, x * 37f, 0.9f, true, new Color(0.62f, 0.58f, 0.56f), out Vector3 d);
            if (t == null) return;
            // lit de braises juste sous le bord, visible d'en haut ; quelques planches qui dépassent
            var mb = new MeshBuilder(2); float r = Mathf.Min(d.x, d.z) * 0.45f, h = d.y;
            mb.Cylinder(0, new Vector3(0f, h * 0.78f, 0f), new Vector3(0f, h * 0.84f, 0f), r, 0.02f, 12);
            var g = new System.Random(1500 + (int)b.x);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + (float)g.NextDouble()) * 1.6f, e = 0.10f + 0.16f * (float)g.NextDouble(); Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                mb.Cylinder(1, -o * r * 0.5f + Vector3.up * h * 0.7f, o * r * 0.95f + Vector3.up * (h + e), 0.028f, 0.022f, 5);
            }
            Forme("Braises", mb, t, Vector3.zero, 0f, false, braise, noir);
            Embrase(t, new Vector3(0f, h + 0.35f, 0f), LumensBaril, PorteeBaril, b.x,
                new[] { new Vector3(-0.07f, h * 0.84f, 0.05f), new Vector3(0.09f, h * 0.82f, -0.06f) }, new[] { 0.95f, 0.7f });
        }

        void Epave(RueContexte c)
        {
            float x = Carcasse.x + Decale(c, new Vector4(Carcasse.x, Carcasse.y, 2.2f, 0.95f)), z = Carcasse.y;
            // l'avant du modèle est vers +z : tourné vers l'ouest, moteur en feu face à la rue ; un pneu à plat
            Transform t = Objet(c, "sf_epave_berline", new Vector3(x, c.Sol(x, z) - 0.03f, z), -90f + 9f, 4.6f, false, new Color(0.36f, 0.31f, 0.29f), out Vector3 d, 1.2f);
            if (t == null) return;
            // la portière ouverte élargit l'emprise : la caisse est décalée de 0,3 m vers -x
            Embrase(t, new Vector3(-0.3f, d.y * 0.95f, d.z * 0.16f), LumensCarcasse, PorteeCarcasse, 64f,
                new[]
                {
                    new Vector3(-0.62f, d.y * 0.40f, d.z * 0.29f), new Vector3(0.00f, d.y * 0.38f, d.z * 0.34f), new Vector3(-0.27f, d.y * 0.42f, d.z * 0.22f),
                    new Vector3(-0.52f, d.y * 0.34f, d.z * 0.02f), new Vector3(0.38f, 0.05f, d.z * 0.30f)
                }, new[] { 1.45f, 1.2f, 1.6f, 1.1f, 0.6f });
        }

        void Embrase(Transform t, Vector3 lampe, float lumens, float portee, float phase, Vector3[] langues, float[] tailles)
        {
            var o = new GameObject("Lueur du feu"); o.transform.SetParent(t, false); o.transform.localPosition = lampe;
            float cd = lumens / ParCandela; Light l = Lights.Point(o, new Color(1f, 0.5f, 0.17f), cd, portee, shadows: false); Regle(o, l, 0.7f);
            SolideRue s = SolideRue.Creer(t); foyers.Add(new Foyer { objet = s, racine = t, lumiere = l, candelas = cd, phase = Mathf.Repeat(phase * 0.731f, 50f), langues = langues, tailles = tailles });
            Feux.Add(new Feu { place = racine.transform.InverseTransformPoint(o.transform.position), epave = lumens > 2f * LumensBaril, objet = s });
        }

        static void Regle(GameObject o, Light l, float brume)
        {
            l.lightUnit = LightUnit.Candela; l.useColorTemperature = false; l.intensity = 0f;
            var hd = o.GetComponent<HDAdditionalLightData>(); if (hd != null) { hd.affectsVolumetric = true; hd.volumetricDimmer = brume; }
        }

        /// Flammes du jeu, créées au premier réveil : FlameSway tire au hasard, jamais pendant la génération.
        void Allume()
        {
            allume = true; Random.State hasard = Random.state;
            foreach (Foyer f in foyers)
            {
                f.flammes = new ParticleSystem[f.langues.Length]; f.debits = new float[f.langues.Length];
                for (int i = 0; i < f.langues.Length; i++)
                {
                    ParticleSystem p = Gore.Fire(f.racine, f.langues[i]); if (p == null) continue;
                    p.transform.localScale = Vector3.one * f.tailles[i]; f.flammes[i] = p; f.debits[i] = p.emission.rateOverTimeMultiplier; p.Play();
                }
            }
            Random.state = hasard;
        }

        // ------------------------------------------------------------ barrage militaire
        void Barrage(RueContexte c)
        {
            float x = XBarrage + Decale(c, new Vector4(XBarrage, 3.1f, 1f, 0.4f), new Vector4(XBarrage + 0.4f, 4.8f, 0.4f, 0.9f), new Vector4(XBarrage + 2.1f, 5.1f, 0.6f, 0.5f),
                new Vector4(XBarrage + 1.6f, -3.1f, 1f, 0.4f), new Vector4(XBarrage + 1f, -4.8f, 0.4f, 0.9f), new Vector4(XBarrage - 1.3f, -4.2f, 0.3f, 0.6f));
            Color passe = new Color(0.9f, 0.9f, 0.9f); Vector3 d;
            // le passage |z| < 2,6 reste libre : les barrières longent la chaussée, les sacs ferment les trottoirs
            Barriere(c, x, 3.11f, 5f, passe, out d);
            Gyrophare(new Vector3(x - 0.45f, Pose(c, x, 3.11f) + d.y - 0.01f, 3.11f + 0.04f));
            Barriere(c, x + 2.2f, 3.13f, -4f, passe, out d);
            Barriere(c, x + 1.6f, -3.11f, -5f, passe, out d);
            Sacs(c, x + 0.4f, 4.75f, 90f); Sacs(c, x + 1f, -4.75f, 90f);
            Objet(c, "wooden_military_crate", new Vector3(x + 2.0f, Pose(c, x + 2f, 5.1f), 5.1f), 12f, 1.0f, false, passe, out d);
            float cy = Pose(c, x + 2f, 5.1f), ch = PropLibrary.Has("wooden_military_crate") ? d.y : 0.45f;
            Forme("Bâche sur caisse", Housse(d.x * 0.5f + 0.05f, ch + 0.03f, d.z * 0.5f + 0.05f), racine.transform, new Vector3(x + 2.0f, cy, 5.1f), 12f, true, toile);
            Objet(c, "bh_bache", new Vector3(x + 1.9f, Pose(c, x + 1.9f, -5.2f), -5.2f), 30f, 0.6f, false, passe, out d);
            Panneau(new Vector3(x - 1.3f, Pose(c, x - 1.3f, -4.2f), -4.2f), -90f + 14f);
            Cones(c, x, new[] { new Vector2(-1.7f, 2.95f), new Vector2(-2.9f, 3.25f), new Vector2(-0.2f, -2.95f), new Vector2(3.5f, -3.0f), new Vector2(4.2f, 3.2f) }, 4);
        }

        void BarrageOuest(RueContexte c)
        {
            float x = XBarrageOuest + Decale(c, new Vector4(XBarrageOuest, -3.1f, 1f, 0.4f), new Vector4(XBarrageOuest + 0.9f, 3.1f, 1f, 0.4f));
            Color passe = new Color(0.85f, 0.86f, 0.88f);
            Barriere(c, x, -3.11f, 6f, passe, out _); Barriere(c, x + 0.9f, 3.12f, -3f, passe, out _);
            Cones(c, x, new[] { new Vector2(1.6f, -2.95f), new Vector2(2.7f, -3.3f), new Vector2(-0.7f, 2.95f) }, 1);
        }

        void Barriere(RueContexte c, float x, float z, float lacet, Color teinte, out Vector3 d) => Objet(c, "concrete_road_barrier", new Vector3(x, Mathf.Min(c.Sol(x - 0.8f, z), c.Sol(x + 0.8f, z)) - 0.01f, z), lacet, 1.9f, false, teinte, out d);

        /// Muret de sacs : deux rangs dos à dos, un second lit en retrait.
        void Sacs(RueContexte c, float x, float z, float lacet)
        {
            float y = Pose(c, x, z) - 0.01f, lit = 0f; Quaternion q = Quaternion.Euler(0f, lacet, 0f);
            for (int i = 0; i < 2; i++)
                for (int j = 0; j < 2; j++)
                {
                    Vector3 p = new Vector3(x, y + lit * i * 0.84f, z) + q * new Vector3(i * 0.07f, 0f, (j - 0.5f) * 0.3f);
                    if (Objet(c, "bh_sacs_sable", p, lacet + (j == 1 ? 180f : 0f), 1.95f - i * 0.2f, false, new Color(0.85f, 0.82f, 0.78f), out Vector3 d) == null) return;
                    if (i == 0) lit = d.y;
                }
        }

        void Cones(RueContexte c, float x, Vector2[] places, int couche)
        {
            var mb = new MeshBuilder(2);
            Boite(mb, 1, new Vector3(0f, 0.018f, 0f), new Vector3(0.36f, 0.036f, 0.36f));
            // v de la texture = hauteur : le corps est tourné à la main
            const int n = 14; const float r0 = 0.135f, r1 = 0.026f, h0 = 0.03f, h1 = 0.68f;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n; Vector3 u = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), v = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                mb.Quad(0, u * r0 + Vector3.up * h0, v * r0 + Vector3.up * h0, v * r1 + Vector3.up * h1, u * r1 + Vector3.up * h1, ((u + v).normalized + Vector3.up * 0.16f).normalized,
                    new Vector2((float)i / n, 0f), new Vector2((i + 1f) / n, 0f), new Vector2((i + 1f) / n, 1f), new Vector2((float)i / n, 1f));
            }
            Mesh m = mb.Build("Cône", false); var mats = new[] { cone, noir };
            for (int i = 0; i < places.Length; i++)
            {
                float px = x + places[i].x, pz = places[i].y; var o = new GameObject("Cône"); o.transform.SetParent(racine.transform, false);
                bool tombe = i == couche;   // un cône renversé, posé sur sa génératrice et le bord du socle
                o.transform.localPosition = new Vector3(px, c.Sol(px, pz) + (tombe ? 0.17f : 0f), pz); o.transform.localRotation = tombe ? Quaternion.Euler(0f, 55f, 0f) * Quaternion.Euler(0f, 0f, 101f) : Quaternion.Euler(0f, i * 31f, 0f);
                o.AddComponent<MeshFilter>().sharedMesh = m; o.AddComponent<MeshRenderer>().sharedMaterials = mats;
            }
        }

        void Panneau(Vector3 p, float lacet)
        {
            var mb = new MeshBuilder(2); const float l = 1.05f, h = 0.7f, y = 1.45f;
            // vu de face, le texte court vers -x
            Vector3 a = new Vector3(l / 2f, y - h / 2f, 0.022f), b = new Vector3(-l / 2f, y - h / 2f, 0.022f), up = Vector3.up * h;
            mb.Quad(1, a, b, b + up, a + up, Vector3.forward); Boite(mb, 0, new Vector3(0f, y, 0.008f), new Vector3(l + 0.02f, h + 0.02f, 0.024f));
            foreach (float s in new[] { -0.36f, 0.36f })
            {
                mb.Cylinder(0, new Vector3(s, 0f, -0.03f), new Vector3(s, y + h / 2f - 0.04f, -0.03f), 0.022f, 0.022f, 8);
                mb.Cylinder(0, new Vector3(s, 0.02f, -0.34f), new Vector3(s, 0.02f, 0.34f), 0.02f, 0.02f, 6); mb.Cylinder(0, new Vector3(s, 0.03f, -0.3f), new Vector3(s, 0.5f, -0.03f), 0.012f, 0.012f, 6);
            }
            Forme("Panneau du barrage", mb, racine.transform, p, lacet, true, acier, panneau);
        }

        void Gyrophare(Vector3 p)
        {
            var mb = new MeshBuilder(2);
            mb.Cylinder(0, Vector3.zero, Vector3.up * 0.05f, 0.095f, 0.09f, 16); mb.Cylinder(0, Vector3.up * 0.049f, Vector3.up * 0.051f, 0.09f, 0.001f, 16);
            mb.Cylinder(1, Vector3.up * 0.05f, Vector3.up * 0.13f, 0.074f, 0.07f, 16); mb.Blob(1, Vector3.up * 0.13f, new Vector3(0.07f, 0.045f, 0.07f), 16, 8, 0f, 0f);
            Forme("Gyrophare", mb, racine.transform, p, 0f, false, noir, dome);
            posGyro = p + Vector3.up * 0.1f; var o = new GameObject("Faisceau du gyrophare"); o.transform.SetParent(racine.transform, false); o.transform.localPosition = p + Vector3.up * 0.2f;
            gyro = Lights.Spot(o, new Color(1f, 0.45f, 0.06f), LumensGyro / ParCandela, PorteeGyro, AngleGyro, AngleGyro * 0.35f, shadows: false); Regle(o, gyro, 0.5f); faisceau = o.transform;
        }

        // ------------------------------------------------------------ toiles
        /// Nappe à deux faces : point et uv donnés par une fonction de (u, v) dans [0, 1].
        static MeshBuilder Nappe(int nu, int nv, System.Func<float, float, Vector3> f)
        {
            var mb = new MeshBuilder(1); const float e = 0.01f;
            for (int face = 0; face < 2; face++)
            {
                int d = mb.V.Count;
                for (int j = 0; j <= nv; j++)
                    for (int i = 0; i <= nu; i++)
                    {
                        float u = (float)i / nu, v = (float)j / nv; Vector3 n = Vector3.Cross(f(u + e, v) - f(u - e, v), f(u, v + e) - f(u, v - e)).normalized * (face == 0 ? 1f : -1f);
                        mb.V.Add(f(u, v) + n * 0.002f); mb.N.Add(n); mb.UV.Add(new Vector2(u, v));
                    }
                for (int j = 0; j < nv; j++)
                    for (int i = 0; i < nu; i++)
                    {
                        int a = d + j * (nu + 1) + i, b = a + 1, k = a + nu + 1, l = k + 1; List<int> s = mb.Sub[0];
                        if (face == 0) { s.Add(a); s.Add(b); s.Add(l); s.Add(a); s.Add(l); s.Add(k); } else { s.Add(a); s.Add(l); s.Add(b); s.Add(a); s.Add(k); s.Add(l); }
                    }
            }
            return mb;
        }

        /// Bâche jetée sur une caisse : plate dessus, tombante et plissée sur les côtés.
        static MeshBuilder Housse(float a, float h, float b)
        {
            const float rab = 0.34f;
            return Nappe(26, 20, (u, v) =>
            {
                float x = (u - 0.5f) * 2f * (a + rab), z = (v - 0.5f) * 2f * (b + rab), dx = Mathf.Max(0f, Mathf.Abs(x) - a), dz = Mathf.Max(0f, Mathf.Abs(z) - b), chute = Mathf.Max(dx, dz);
                float pli = Mathf.Sin(x * 17f + z * 13f) * 0.022f * Mathf.Clamp01(chute * 6f), ev = 0.32f;
                float px = Mathf.Sign(x) * (Mathf.Min(Mathf.Abs(x), a) + dx * ev + (dx > 0f ? pli : 0f)), pz = Mathf.Sign(z) * (Mathf.Min(Mathf.Abs(z), b) + dz * ev + (dz > 0f ? pli : 0f));
                float y = h - chute * 0.95f * Mathf.SmoothStep(0.5f, 1f, chute * 8f) + 0.012f * Mathf.Sin(x * 6f + 1f) * Mathf.Sin(z * 7f);
                return new Vector3(px, Mathf.Max(0.015f, y), pz);
            });
        }

        // ------------------------------------------------------------ câbles
        /// Point d'accroche sur la façade ; faux si le mur n'existe pas à cette hauteur (bâtiment en ruine) ou si un balcon gêne.
        static bool Accroche(RueContexte c, float x, float y, float cote, out Vector3 p)
        {
            p = new Vector3(x, y, cote * RueContexte.Facade);
            if (!Physics.Raycast(c.racine.TransformPoint(new Vector3(x, y, 0f)), c.racine.TransformDirection(new Vector3(0f, 0f, cote)), out RaycastHit h, 8.5f, ~0, QueryTriggerInteraction.Ignore)) return false;
            p = c.racine.InverseTransformPoint(h.point); return Mathf.Abs(p.z) > 6.5f && Mathf.Abs(p.z) < 7.6f;
        }

        void Cables(RueContexte c)
        {
            for (int k = 0; k < Portees.GetLength(0); k++)
            {
                if (!Tendu(c, k, out Vector3 s, out Vector3 n)) continue;
                var mb = new MeshBuilder(2); int fils = (int)Portees[k, 5]; float fleche = Portees[k, 4];
                for (int bout = 0; bout < 2; bout++)
                {
                    // ferrure et isolateurs sur le mur
                    Vector3 m = bout == 0 ? s : n; float v = bout == 0 ? 1f : -1f;
                    Boite(mb, 0, m + new Vector3(0f, -0.13f * (fils - 1), 0.02f * v), new Vector3(0.06f, 0.26f * fils, 0.05f));
                    for (int f = 0; f < fils; f++)
                    {
                        Vector3 q = m + Vector3.down * 0.26f * f; mb.Cylinder(0, q, q + Vector3.forward * v * 0.16f, 0.012f, 0.012f, 5);
                        mb.Cylinder(1, q + Vector3.forward * v * 0.10f, q + Vector3.forward * v * 0.14f, 0.03f, 0.036f, 8); mb.Cylinder(1, q + Vector3.forward * v * 0.15f, q + Vector3.forward * v * 0.19f, 0.036f, 0.028f, 8);
                    }
                }
                for (int f = 0; f < fils; f++)
                {
                    Vector3 a = s + new Vector3(0f, -0.26f * f, 0.18f), b = n + new Vector3(0f, -0.26f * f, -0.18f), avant = a; float fl = fleche * (1f + 0.22f * f), r = f == 0 ? 0.017f : 0.012f;
                    for (int i = 1; i <= 12; i++) { Vector3 q = Fil(a, b, fl, i / 12f); mb.Cylinder(1, avant, q, r, r, 5); avant = q; }
                }
                // un fil mort pend le long du mur
                if (k % 3 == 1)
                {
                    Vector3 a = n + new Vector3(0.1f, -0.1f, -0.1f), avant = a;
                    for (int i = 1; i <= 6; i++) { float t = i / 6f; Vector3 q = a + new Vector3(0.12f * Mathf.Sin(t * 5f), -1.9f * t, -0.05f - 0.14f * Mathf.Sin(t * 3f)); mb.Cylinder(1, avant, q, 0.011f, 0.011f, 5); avant = q; }
                }
                // un bloc par portée, bâche comprise : un maillage unique serait toujours dans le champ
                int premier = racine.transform.childCount;
                Forme("Câbles", mb, racine.transform, Vector3.zero, 0f, false, acier, noir);
                for (int i = 0; i < Pendues.GetLength(0); i++) if ((int)Pendues[i, 0] == k) Pend(i, s, n);
                SolideRue.Creer(racine.transform, premier);
            }
        }

        static bool Tendu(RueContexte c, int k, out Vector3 s, out Vector3 n)
        {
            bool a = Accroche(c, Portees[k, 0], Portees[k, 1], -1f, out s), b = Accroche(c, Portees[k, 2], Portees[k, 3], 1f, out n); return a && b;
        }

        static Vector3 Fil(Vector3 a, Vector3 b, float fleche, float t) => Vector3.Lerp(a, b, t) + Vector3.down * fleche * 4f * t * (1f - t);

        /// Bâche accrochée au fil du bas, bord inférieur déchiré ; elle balance doucement autour du fil.
        void Pend(int i, Vector3 s, Vector3 n)
        {
            int k = (int)Pendues[i, 0], f = (int)Portees[k, 5] - 1; float t = Pendues[i, 1], l = Pendues[i, 2], fl = Portees[k, 4] * (1f + 0.22f * f);
            Vector3 a = s + new Vector3(0f, -0.26f * f, 0.18f), b = n + new Vector3(0f, -0.26f * f, -0.18f); float d = l * 0.5f / Vector3.Distance(a, b);
            Vector3 g = Fil(a, b, fl, t - d), r = Fil(a, b, fl, t + d), m = (g + r) / 2f; float h = Mathf.Min(Pendues[i, 3], m.y - 3.4f); if (h < 0.8f) return;
            float ph = i * 1.9f, creux = Fil(a, b, fl, t).y - m.y;
            MeshBuilder mb = Nappe(20, 14, (u, v) =>
            {
                float bas = 1f - v, x = (u - 0.5f) * l, dents = 0.10f * Mathf.Sin(u * 23f + ph) * Mathf.Sin(u * 9f) + 0.22f * Mathf.Clamp01(u - 0.72f);
                float y = creux * (1f - Mathf.Pow(2f * u - 1f, 2f)) - 0.02f - 0.035f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 4f)) * v - bas * (h * (1f - dents));
                return new Vector3(x * (1f - 0.07f * bas), y, (0.05f + 0.07f * bas) * Mathf.Sin(u * 12f + ph + bas * 1.4f) + 0.10f * bas * bas);
            });
            Transform o = Forme("Bâche pendue", mb, racine.transform, m, 0f, true, toile); o.localRotation = Quaternion.FromToRotation(Vector3.right, (r - g).normalized);
            pans.Add(new Pan { t = o, repos = o.localRotation, phase = ph });
        }

        // ------------------------------------------------------------ vie
        public void Animer(RueContexte c)
        {
            if (racine == null) return;
            if (!allume) Allume();
            if (Mathf.Abs(c.Mouille - mouille) > 0.015f) Trempe(c.Mouille);
            float temps = c.Temps, force = Mathf.Clamp01(c.Force), somme = 0f;
            for (int i = 0; i < foyers.Count; i++)
            {
                Foyer f = foyers[i];
                float v = 0.68f + 0.42f * Mathf.PerlinNoise(temps * 6.5f, f.phase) - 0.22f * Mathf.PerlinNoise(f.phase, temps * 1.3f);
                f.lumiere.intensity = f.candelas * v * force * f.objet.Presence * (1f - 0.18f * c.Pluie); somme += v;
                // la pluie étouffe un peu le feu ; les flammes naissent et meurent avec la rue
                float vif = Mathf.Clamp01(force * 3f) * f.objet.Presence * (1f - 0.35f * c.Pluie);
                if (Mathf.Abs(vif - f.vif) > 0.03f || (vif <= 0f) != (f.vif <= 0f)) Attise(f, vif);
            }
            if (foyers.Count > 0) braise.SetColor(idLueur, teinteBraise * (NitsBraise * force * somme / foyers.Count));
            if (gyro != null)
            {
                float angle = Mathf.Repeat(temps * ToursGyro, 1f) * 360f; faisceau.localRotation = Quaternion.Euler(PlongeeGyro, angle, 0f); gyro.intensity = LumensGyro / ParCandela * force * barrage.Presence;
                // le globe n'éclate que lorsque le réflecteur passe devant l'œil
                float vers = Mathf.Atan2(c.Camera.x - posGyro.x, c.Camera.z - posGyro.z) * Mathf.Rad2Deg, e = Mathf.Max(0f, Mathf.Cos(Mathf.DeltaAngle(angle, vers) * Mathf.Deg2Rad)); e *= e; e *= e;
                dome.SetColor(idLueur, teinteGyro * ((NitsGyroRepos + NitsGyroEclat * e * e) * force));
            }
            for (int i = 0; i < pans.Count; i++)
            {
                Pan p = pans[i]; float a = (1.5f + 3f * c.Pluie) * (Mathf.Sin(temps * 1.1f + p.phase) + 0.45f * Mathf.Sin(temps * 2.7f + p.phase * 2f));
                p.t.localRotation = p.repos * Quaternion.Euler(a, 0f, 0f);
            }
        }

        static void Attise(Foyer f, float vif)
        {
            f.vif = vif; if (f.flammes == null) return;
            for (int k = 0; k < f.flammes.Length; k++)
            {
                ParticleSystem p = f.flammes[k]; if (p == null) continue;
                ParticleSystem.EmissionModule e = p.emission; e.rateOverTimeMultiplier = f.debits[k] * vif;
                if (vif > 0f && !p.isEmitting) p.Play(); else if (vif <= 0f) p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        void Trempe(float eau)
        {
            mouille = eau; eau = Mathf.Clamp01(eau); float sombre = Mathf.Lerp(1f, SombreMouille, eau);
            for (int i = 0; i < matieres.Count; i++)
            {
                Matiere k = matieres[i]; Color t = k.sec * sombre; t.a = k.sec.a; k.m.SetColor(idCouleur, t);
                k.m.SetFloat(idLisse, Mathf.Lerp(k.lisse, Mathf.Max(k.lisse, LisseMouille), eau));
                if (k.masque) { k.m.SetFloat(idLisseMin, Mathf.Lerp(k.min, Mathf.Max(k.min, LisseMouille - 0.22f), eau)); k.m.SetFloat(idLisseMax, Mathf.Lerp(k.max, Mathf.Max(k.max, LisseMouille + 0.08f), eau)); }
            }
        }

        public void Eteindre(RueContexte c)
        {
            if (racine == null) return;
            for (int i = 0; i < foyers.Count; i++) { foyers[i].lumiere.intensity = 0f; Attise(foyers[i], 0f); }
            if (gyro != null) gyro.intensity = 0f;
            if (dome != null) dome.SetColor(idLueur, Color.black);
            if (braise != null) braise.SetColor(idLueur, Color.black);
        }
    }
}
