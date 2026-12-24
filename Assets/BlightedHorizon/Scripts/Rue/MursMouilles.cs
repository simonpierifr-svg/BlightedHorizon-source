using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Façades de la rue sous la pluie : enduit et brique foncés par l'eau, quelques filets, pied des murs trempé, coulures et mousses.
    /// Tant que la rue est sèche, les matériaux du jeu sont en place : rien ne change.
    /// La ville est fondue en un seul maillage par matière (WorldGenerator.MergeStatic), intérieurs compris : les triangles extérieurs de la rue
    /// sont donc rangés dans un second sous-maillage (mêmes sommets), le seul à recevoir le matériau mouillé. Les pièces restent sèches.
    /// </summary>
    public sealed class MursMouilles : IElementRue
    {
        // ---- réglages
        const float BandeX = 74f, BandeZ = 21f;
        const float SeuilPose = 0.01f, SeuilRetrait = 0.004f, PasEau = 0.004f;
        const int MaxClones = 48, MaxCoulures = 26, MaxMousses = 12;
        const float Coulures = 0.8f, Mousses = 0.55f, VueDecalques = 70f;
        // repli sans le shader de la rue : teinte et lissé à pleine eau
        const float RepliTeinte = 0.6f, RepliLisse = 0.16f;
        const int NbAbris = 8;

        static readonly int IdEau = Shader.PropertyToID("_RueEau"), IdMur = Shader.PropertyToID("_RueMur"), IdRepere = Shader.PropertyToID("_RueRepere"),
            IdSol = Shader.PropertyToID("_RueMurSol"), IdAbris = Shader.PropertyToID("_RueMurAbris"), IdCouleur = Shader.PropertyToID("_BaseColor"),
            IdLisse = Shader.PropertyToID("_Smoothness"), IdLisseMax = Shader.PropertyToID("_SmoothnessRemapMax"), IdCarte = Shader.PropertyToID("_BaseColorMap");

        /// Seuls jeux de mots-clés employés avec le shader mouillé (à fournir en .mat modèles) ; tout autre matériau passe par le repli.
        static readonly HashSet<string> MotsPermis = new HashSet<string> { "_NORMALMAP", "_NORMALMAP_TANGENT_SPACE", "_MASKMAP", "_DISABLE_SSR_TRANSPARENT" };

        struct Batiment { public float x, z, demiL, demiP, bas, haut; public bool entier; public FacadeRue f; }
        sealed class Clone { public Material m; public bool rue, masque; public Color couleur; public float lisse; }
        sealed class Rendu { public MeshRenderer r; public Mesh fusion; public Material[] sec, mouille; }

        readonly List<Batiment> batis = new List<Batiment>();
        readonly List<Rendu> attente = new List<Rendu>(), rendus = new List<Rendu>();
        readonly Dictionary<Material, Clone> clones = new Dictionary<Material, Clone>();
        readonly List<Clone> liste = new List<Clone>();
        readonly List<DecalProjector> coulures = new List<DecalProjector>(), mousses = new List<DecalProjector>();
        readonly List<Material> actuels = new List<Material>();
        readonly Vector4[] abris = new Vector4[NbAbris];

        Shader shader; Vector4 repere; GameObject salissures;
        int image, etape; bool pose; float eau, eauDecalques = -1f;

        // ============================================================ contrat
        public void Construire(RueContexte c)
        {
            // les rendus d'origine fondus par le générateur ne disparaissent qu'à la fin de l'image : le recensement attend la première pluie
            image = Time.frameCount; etape = 0;
        }

        public void Animer(RueContexte c)
        {
            float v = Mathf.Clamp01(c.Mouille) * Mathf.Clamp01(c.Force * 4f);
            if (v < (pose ? SeuilRetrait : SeuilPose)) { if (pose) Retirer(); return; }
            if (etape < 0 || c.racine == null || c.monde == null) return;
            if (etape == 0)
            {
                if (Time.frameCount < image + 2) return;
                Recenser(c); if (batis.Count == 0) { etape = -1; return; }
                Decalques(c); etape = 1; return;
            }
            if (!pose) Poser(c);
            // un seul maillage trié par image ; l'eau monte en une trentaine de secondes, l'arrivée ne se voit pas
            if (attente.Count > 0) { int k = attente.Count - 1; Rendu r = attente[k]; attente.RemoveAt(k); if (Trier(c, r)) { rendus.Add(r); Appliquer(r, true); } if (attente.Count == 0) { sommets = null; indices = null; dedans = null; dehors = null; } }
            Mouiller(v);
        }

        public void Eteindre(RueContexte c) { if (pose) Retirer(); }

        // ============================================================ recensement
        void Recenser(RueContexte c)
        {
            shader = Shader.Find("BlightedHorizon/RueMouillee");
            if (shader != null && !shader.isSupported) shader = null;
            float a = c.racine.eulerAngles.y * Mathf.Deg2Rad; Vector3 o = c.racine.position;
            repere = new Vector4(o.x, o.z, Mathf.Cos(a), Mathf.Sin(a));

            string nom = null; foreach (Poi p in c.monde.Pois) if (p.id == "harlow") nom = p.displayName;
            if (nom == null) return;
            var groupes = new List<Transform>();
            foreach (Transform m in c.monde.transform) if (m.name == "Monde généré") foreach (Transform g in m) if (g.name == nom) groupes.Add(g);
            foreach (Transform g in groupes) foreach (Transform b in g) Reconnaitre(c, b);
            if (batis.Count == 0) return;
            foreach (Transform g in groupes) foreach (MeshRenderer r in g.GetComponentsInChildren<MeshRenderer>(true)) Retenir(c, g, r);

            float bas = 0f; foreach (Batiment b in batis) bas += b.bas; bas = bas / batis.Count - 0.12f;
            Shader.SetGlobalVector(IdSol, new Vector4(o.y + bas, 0f, 0f, 0f));
            int n = 0;
            foreach (Batiment b in batis)
            {
                // stores et auvent du cinéma (Lieux.cs : largeur × 0,8 ; auvent de 12 m)
                float demi = b.f.nom == "cinema" ? 6f : b.f.nom == "cafe" || b.f.nom == "hotel" || b.f.nom == "epicerie" || b.f.nom == "boulangerie" || b.f.nom == "pharmacie" ? b.f.largeur * 0.4f : 0f;
                if (demi > 0f && n < NbAbris) abris[n++] = new Vector4(b.x, demi, b.f.z, b.f.nom == "cinema" ? 2.95f : 2.65f);
            }
            Shader.SetGlobalVectorArray(IdAbris, abris);
        }

        /// Bâtiment du front de rue : objet vide laissé par le générateur, avec sa dalle pour enfant ; sans « Étages », il est en ruine.
        void Reconnaitre(RueContexte c, Transform t)
        {
            if (t.Find("Dalle") == null) return;
            Vector3 p = c.racine.InverseTransformPoint(t.position);
            foreach (FacadeRue f in FacadeRue.Toutes)
            {
                float profondeur = 2f * (f.z - p.z) * f.Vers;
                if (Mathf.Abs(p.x - f.x) > 1f || profondeur < 6f || profondeur > 20f) continue;
                batis.Add(new Batiment { x = p.x, z = p.z, demiL = f.largeur / 2f, demiP = profondeur / 2f, bas = p.y, haut = p.y + f.hauteur, entier = t.Find("Étages") != null, f = f });
                return;
            }
        }

        void Retenir(RueContexte c, Transform groupe, MeshRenderer r)
        {
            if (!r.enabled) return;
            Material[] m = r.sharedMaterials; bool utile = false;
            foreach (Material x in m) utile |= Mouillable(x);
            if (!utile) return;
            var mf = r.GetComponent<MeshFilter>(); Mesh mesh = mf != null ? mf.sharedMesh : null; if (mesh == null) return;
            if (r.transform.parent == groupe && r.name.StartsWith("Fusion ("))
            {
                if (m.Length == 1 && mesh.subMeshCount == 1 && mesh.isReadable) attente.Add(new Rendu { r = r, fusion = mesh, sec = m });
                return;
            }
            // objets séparés (façades moulurées et leurs niveaux de détail, bancs…) : ni ce qui bouge, ni ce qui se ramasse, ni ce qui est dans une pièce
            for (Transform t = r.transform; t != null && t != groupe; t = t.parent)
                if (t.GetComponent<LootCrate>() != null || t.GetComponent<CardDoor>() != null || t.GetComponent<Barricade>() != null || t.GetComponent<IDamageable>() != null
                    || t.GetComponent<NetworkObject>() != null || t.GetComponent<Rigidbody>() != null || t.GetComponent<Animator>() != null) return;
            Bounds b = DansLePlan(c, r.bounds);
            if (b.max.x < -BandeX || b.min.x > BandeX || b.max.z < -BandeZ + 0.5f || b.min.z > BandeZ - 0.5f) return;
            foreach (Batiment k in batis)
                if (b.min.x > k.x - k.demiL - 0.1f && b.max.x < k.x + k.demiL + 0.1f && b.min.z > k.z - k.demiP - 0.1f && b.max.z < k.z + k.demiP + 0.1f && b.min.y < k.haut) return;
            attente.Add(new Rendu { r = r, sec = m });
        }

        static Bounds DansLePlan(RueContexte c, Bounds b)
        {
            var s = new Bounds(c.racine.InverseTransformPoint(b.center), Vector3.zero); Vector3 e = b.extents;
            for (int i = 0; i < 8; i++) s.Encapsulate(c.racine.InverseTransformPoint(b.center + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z)));
            return s;
        }

        /// Matières de façade opaques seulement : ni verre, ni enseigne, ni lumière, ni papier peint, ni découpe, ni feuillage.
        static bool Mouillable(Material m)
        {
            if (m == null || m.shader == null || m.shader.name != "HDRP/Lit") return false;
            if (m.renderQueue > 2450 || m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") || m.IsKeywordEnabled("_ALPHATEST_ON") || m.IsKeywordEnabled("_DOUBLESIDED_ON") || m.IsKeywordEnabled("_EMISSIVE_COLOR_MAP")) return false;
            if (m.HasProperty("_EmissiveColor") && m.GetColor("_EmissiveColor").maxColorComponent > 0.001f) return false;
            string n = m.name;
            if (n.StartsWith("Verre") || n.StartsWith("Vitre") || n == "Intérieur sombre") return false;
            if (!m.IsKeywordEnabled("_MASKMAP") && m.GetFloat(IdLisse) > 0.8f) return false;
            Texture t = m.GetTexture(IdCarte); if (t == null) return true;
            return !(t.name.StartsWith("I_") || t.name.StartsWith("T_") || t.name.StartsWith("M_enseigne"));
        }

        // ============================================================ tri des triangles
        List<Vector3> sommets; List<int> indices, dedans, dehors;

        bool Trier(RueContexte c, Rendu r)
        {
            if (r.r == null) return false;
            if (r.fusion == null)
            {
                r.mouille = new Material[r.sec.Length];
                for (int i = 0; i < r.sec.Length; i++) r.mouille[i] = Version(r.sec[i]);
                return true;
            }
            if (sommets == null) { sommets = new List<Vector3>(); indices = new List<int>(); dedans = new List<int>(); dehors = new List<int>(); }
            r.fusion.GetVertices(sommets); r.fusion.GetTriangles(indices, 0); dedans.Clear(); dehors.Clear();
            Matrix4x4 m = c.racine.worldToLocalMatrix * r.r.transform.localToWorldMatrix;
            for (int i = 0; i + 2 < indices.Count; i += 3)
            {
                int i0 = indices[i], i1 = indices[i + 1], i2 = indices[i + 2];
                Vector3 p = m.MultiplyPoint3x4((sommets[i0] + sommets[i1] + sommets[i2]) / 3f);
                List<int> l = Dehors(p) ? dehors : dedans; l.Add(i0); l.Add(i1); l.Add(i2);
            }
            if (dehors.Count == 0) return false;
            Material mouille = Version(r.sec[0]); if (mouille == r.sec[0]) return false;
            r.fusion.subMeshCount = 2; r.fusion.SetTriangles(dedans, 0, false); r.fusion.SetTriangles(dehors, 1, true);
            r.sec = new[] { r.sec[0], r.sec[0] }; r.mouille = new[] { r.sec[0], mouille };
            r.r.sharedMaterials = r.sec;
            return true;
        }

        /// Dans la bande de la rue et hors des pièces (la face intérieure d'un mur de façade est à 12 cm derrière l'alignement).
        bool Dehors(Vector3 p)
        {
            if (Mathf.Abs(p.x) > BandeX || Mathf.Abs(p.z) > BandeZ || p.y < -3f) return false;
            foreach (Batiment b in batis)
                if (Mathf.Abs(p.x - b.x) < b.demiL - 0.05f && Mathf.Abs(p.z - b.z) < b.demiP - 0.05f && p.y < b.haut + 0.2f) return false;
            return true;
        }

        // ============================================================ matériaux
        Material Version(Material src)
        {
            if (!Mouillable(src)) return src;
            if (clones.TryGetValue(src, out Clone k)) return k.m;
            if (clones.Count >= MaxClones) return src;
            k = new Clone { m = new Material(src) { name = src.name + " (mouillé)" }, couleur = src.GetColor(IdCouleur), masque = src.IsKeywordEnabled("_MASKMAP") };
            k.lisse = src.GetFloat(k.masque ? IdLisseMax : IdLisse);
            bool permis = shader != null; foreach (string mot in src.shaderKeywords) permis &= MotsPermis.Contains(mot);
            if (permis)
            {
                int file = src.renderQueue; k.m.shader = shader; k.m.renderQueue = file; k.rue = k.m.HasProperty(IdEau) && k.m.HasProperty(IdMur);
                if (k.rue) { k.m.SetFloat(IdMur, 1f); k.m.SetVector(IdRepere, repere); }
                else { k.m.shader = src.shader; k.m.renderQueue = file; }
            }
            clones[src] = k; liste.Add(k); Regler(k, eau);
            return k.m;
        }

        static void Regler(Clone k, float v)
        {
            if (k.m == null) return;
            if (k.rue) { k.m.SetFloat(IdEau, v); return; }
            Color c = k.couleur * Mathf.Lerp(1f, RepliTeinte, v); c.a = k.couleur.a; k.m.SetColor(IdCouleur, c);
            k.m.SetFloat(k.masque ? IdLisseMax : IdLisse, Mathf.Min(1f, k.lisse + RepliLisse * v));
        }

        void Mouiller(float v)
        {
            if (Mathf.Abs(v - eau) >= PasEau || (v >= 1f && eau < 1f)) { eau = v; for (int i = 0; i < liste.Count; i++) Regler(liste[i], v); }
            if (Mathf.Abs(v - eauDecalques) < 0.02f) return;
            eauDecalques = v;
            for (int i = 0; i < coulures.Count; i++) if (coulures[i] != null) coulures[i].fadeFactor = v * Coulures;
            for (int i = 0; i < mousses.Count; i++) if (mousses[i] != null) mousses[i].fadeFactor = v * Mousses;
        }

        void Appliquer(Rendu r, bool mouille)
        {
            if (r.r == null) return;
            // un autre script a changé ce rendu entre-temps : on n'y touche plus
            Material[] avant = mouille ? r.sec : r.mouille; r.r.GetSharedMaterials(actuels);
            if (actuels.Count != avant.Length) return;
            for (int i = 0; i < avant.Length; i++) if (actuels[i] != avant[i]) return;
            r.r.sharedMaterials = mouille ? r.mouille : r.sec;
        }

        void Poser(RueContexte c)
        {
            pose = true; for (int i = 0; i < rendus.Count; i++) Appliquer(rendus[i], true);
            if (salissures != null) salissures.SetActive(true);
        }

        void Retirer()
        {
            pose = false; for (int i = 0; i < rendus.Count; i++) Appliquer(rendus[i], false);
            if (salissures != null) salissures.SetActive(false);
            eau = 0f; eauDecalques = -1f; for (int i = 0; i < liste.Count; i++) Regler(liste[i], 0f);
        }

        // ============================================================ coulures et mousses
        static Material Salissure(string modele, string texture)
        {
            var m = Resources.Load<Material>("Materiaux/" + modele); if (m == null) return null;
            var t = Resources.Load<Texture2D>("Rue/MursMouilles/" + texture); if (t == null) return null;
            m = new Material(m) { name = "Rue " + texture }; m.SetTexture(IdCarte, t); return m;
        }

        void Decalques(RueContexte c)
        {
            Material mc = Salissure("D_coulures", "coulure"), mm = Salissure("D_humidite", "mousse");
            if (mc == null && mm == null) return;
            salissures = c.Vide("Salissures de pluie", Vector3.zero); salissures.SetActive(false);
            var r = new System.Random(90417); float R() => (float)r.NextDouble();
            var appuis = new List<(Batiment b, float x, float y)>(); var pieds = new List<(Batiment b, float x)>();
            foreach (Batiment b in batis)
            {
                float w = b.f.largeur, h = b.f.hauteur, H = Mathf.Min(3.2f, h);
                foreach (float s in new[] { -1f, 1f }) pieds.Add((b, b.x + s * (b.demiL - 0.9f - R() * 0.5f)));
                if (!b.entier) continue;
                // mêmes calculs que WorldGenerator.KitFacade : rangées de fenêtres d'étage, appui à 85 cm du plancher
                int etages = Mathf.Max(1, Mathf.RoundToInt((h - H) / 3.2f)), n = Mathf.Max(1, Mathf.FloorToInt((w - 0.8f) / 3f)); float pas = (h - H) / etages;
                for (int j = 0; j < etages; j++) for (int k = 0; k < n; k++)
                {
                    float x = w * (k + 0.5f) / n - w / 2f, y = b.bas + H + 0.24f + j * pas + 0.79f;
                    if (j == 0 && Mathf.Abs(x) < Mathf.Min(w * 0.36f, 3.3f) + 0.7f) continue;       // l'enseigne est dessous
                    appuis.Add((b, b.x + x, y));
                }
            }
            for (int i = appuis.Count - 1; i > 0; i--) { int k = r.Next(i + 1); (appuis[i], appuis[k]) = (appuis[k], appuis[i]); }
            for (int i = pieds.Count - 1; i > 0; i--) { int k = r.Next(i + 1); (pieds[i], pieds[k]) = (pieds[k], pieds[i]); }
            for (int i = 0; i < appuis.Count && i < MaxCoulures && mc != null; i++)
            {
                var (b, x, y) = appuis[i]; float l = 1.25f + R() * 0.3f, ht = 1.3f + R() * 0.9f;
                coulures.Add(Projeter(mc, b.f, new Vector3(x, y - ht / 2f, b.f.z), l, ht, R() < 0.5f));
            }
            for (int i = 0; i < pieds.Count && i < MaxMousses && mm != null; i++)
            {
                var (b, x) = pieds[i]; float l = 1.5f + R() * 0.8f, ht = 0.9f + R() * 0.5f;
                mousses.Add(Projeter(mm, b.f, new Vector3(x, b.bas - 0.18f + ht / 2f, b.f.z), l, ht, R() < 0.5f));
            }
        }

        DecalProjector Projeter(Material m, FacadeRue f, Vector3 p, float l, float h, bool miroir)
        {
            // le projecteur regarde le mur, donc à l'opposé de la rue ; il reste inactif avec sa racine tant qu'il ne pleut pas
            var o = new GameObject("Salissure"); o.transform.SetParent(salissures.transform, false);
            o.transform.localPosition = p + Vector3.forward * (f.Vers * 0.08f); o.transform.localRotation = Quaternion.Euler(0f, f.nord ? 0f : 180f, 0f);
            var d = o.AddComponent<DecalProjector>(); d.material = m; d.size = new Vector3(l, h, 0.36f); d.pivot = Vector3.zero;
            d.uvScale = new Vector2(miroir ? -1f : 1f, 1f); d.uvBias = new Vector2(miroir ? 1f : 0f, 0f); d.drawDistance = VueDecalques; d.fadeScale = 0.8f; d.fadeFactor = 0f;
            return d;
        }
    }
}
