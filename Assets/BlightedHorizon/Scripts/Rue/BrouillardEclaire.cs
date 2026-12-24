using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Air humide de la rue de Harlow, la nuit, quand il pleut ou que tout est encore trempé : brume qui prend la couleur des lumières,
    /// nappes basses poussées par le vent, air plus lourd aux deux bouts, plus clair au milieu.
    /// Par temps clair de jour tout est coupé ; de nuit par temps sec, seules restent de très légères nappes, la brume du jeu est intacte.
    /// </summary>
    public sealed class BrouillardEclaire : IElementRue
    {
        // ---------------------------------------------------------------- réglages
        // Libre parcours moyen L (m) : à la distance d il reste exp(-d/L) du contraste. Un ennemi à 30 m doit en garder à peu près la moitié,
        // partout : la brume générale et les nappes réunies ne doivent pas dépasser 0,026 par mètre à hauteur de poitrine.
        const float ParcoursPluie = 90f;
        /// Qualité basse : pas de volumétrique, donc pas de nappes ; une simple brume de distance, plus légère car elle n'est pas éclairée.
        const float ParcoursSansVolume = 110f;
        /// Au-dessus des réglages graphiques (50), sous les intérieurs (55), les menus (60) et le sous-l'eau (200).
        const float Priorite = 52f;
        /// Bord fondu, demi-largeur et hauteur de la boîte où la brume de la rue remplace celle du jeu (m).
        const float Fondu = 14f, DemiLargeur = 9f, Dessous = -2f, Dessus = 24f;
        /// Densité constante jusqu'à cette hauteur au-dessus de la chaussée, puis presque rien 55 m plus haut : le ciel reste noir.
        const float HauteurPleine = 6f, HauteurFin = 61f;
        const float Anisotropie = 0.35f, PartDuCiel = 0.4f, SeuilEclairage = 0.0008f;
        /// Portée du volume éclairé selon la qualité (m) : courte = tranches fines.
        static readonly float[] Profondeur = { 64f, 64f, 72f, 80f, 80f };
        /// Albédo neutre et froid ; teinte du lointain (multiplie le ciel de nuit, ~0,02 nit) : ramène le bleu vers un gris violacé.
        static readonly Color Albedo = new Color(0.8f, 0.86f, 0.92f), TeinteLointain = new Color(4.6f, 3.6f, 2.6f);

        /// Pluie du jeu à partir de laquelle l'air est saturé (0,6 = pluie, 1 = orage) ; part laissée par des sols encore mouillés.
        const float PluiePleine = 0.6f, PartMouille = 0.6f;
        /// Nappes : part de jour sous la pluie, part de nuit par temps sec.
        const float NappesJour = 0.35f, NappesSec = 0.2f;
        /// Part de la brume générale gardée au milieu de la rue (devant la mairie).
        const float AirClair = 0.7f;

        const int CoteX = 64, CoteY = 32, CoteZ = 64, Graine = 90417;

        struct Nappe { public LocalVolumetricFog brume; public float parcours; }

        static Texture3D bruit;
        static VolumeProfile profil;
        readonly List<Nappe> nappes = new List<Nappe>(8);
        LocalVolumetricFog clair;
        Volume volume;
        Fog brume;
        float altitude;
        int qualiteLue = -1;
        bool nappesActives;

        // ---------------------------------------------------------------- construction
        public void Construire(RueContexte c)
        {
            nappes.Clear(); clair = null; volume = null; brume = null; qualiteLue = -1; nappesActives = false;
            if (c == null || c.racine == null || c.monde == null) return;

            // Volume sans collider, le poids est calculé d'après la caméra : une boîte de 144 m en déclencheur gênerait les recherches
            // de place du générateur (OverlapBox avec déclencheurs) et le contrat interdit les colliders dans la rue.
            GameObject o = c.Vide("Brouillard éclairé", Vector3.zero);
            volume = o.AddComponent<Volume>();
            volume.enabled = false; volume.isGlobal = true; volume.priority = Priorite; volume.weight = 0f;
            if (profil == null) { profil = ScriptableObject.CreateInstance<VolumeProfile>(); profil.name = "Rue : brouillard"; }
            if (!profil.TryGet(out brume)) brume = profil.Add<Fog>();
            volume.sharedProfile = profil;
            altitude = c.racine.position.y + c.Sol(0f, 0f);
            // ni « enabled » ni « enableVolumetricFog » ni « quality » : ils appartiennent aux options graphiques du joueur
            brume.albedo.Override(Albedo);
            brume.tint.Override(TeinteLointain);
            brume.anisotropy.Override(Anisotropie);
            brume.globalLightProbeDimmer.Override(PartDuCiel);
            brume.baseHeight.Override(altitude + HauteurPleine);
            brume.maximumHeight.Override(altitude + HauteurFin);
            brume.volumetricLightingDensityCutoff.Override(SeuilEclairage);
            brume.meanFreePath.Override(ParcoursPluie);
            brume.depthExtent.Override(Profondeur[2]);

            if (!SystemInfo.supports3DTextures) return;
            Texture3D t = Bruit();
            Vector3 v = RueContexte.Vent;
            Transform g = o.transform;

            // Milieu plus clair : multiplie la brume générale. Priorité basse = dessiné en premier, les nappes s'ajoutent ensuite.
            clair = Boite(c, g, "Air clair", new Vector3(0f, 6f, 3f), new Vector3(64f, 16f, 34f), new Vector3(0.25f, 0.4f, 0.2f), 0.4f, null, 1f, Vector3.zero, Color.white);
            clair.parameters.blendingMode = LocalVolumetricFogBlendingMode.Multiply;
            clair.parameters.priority = -10;

            // Deux nappes sur toute la longueur, de périodes et de vitesses différentes : le motif ne se répète jamais à l'œil.
            Ajoute(c, g, "Nappe basse", new Vector3(0f, 0.75f, 0f), new Vector3(150f, 1.9f, 14f), new Vector3(0.07f, 0.8f, 0.14f), 0.02f, t, 26f, v * 0.35f, Albedo, 40f);
            Ajoute(c, g, "Nappe haute", new Vector3(0f, 1.6f, 0f), new Vector3(150f, 3.8f, 14f), new Vector3(0.07f, 0.8f, 0.14f), 0.02f, t, 41f, v * 0.6f, Albedo, 70f);

            // Air lourd aux deux bouts, un peu plus froid à l'ouest et plus chaud à l'est.
            Ajoute(c, g, "Fond ouest", new Vector3(-64f, 4f, 0f), new Vector3(44f, 9f, 14f), new Vector3(0.36f, 0.6f, 0.14f), 0.02f, t, 19f, v * 0.25f, new Color(0.78f, 0.87f, 0.93f), 60f);
            Ajoute(c, g, "Fond est", new Vector3(64f, 4f, 0f), new Vector3(44f, 9f, 14f), new Vector3(0.36f, 0.6f, 0.14f), 0.02f, t, 17f, v * 0.25f, new Color(0.92f, 0.87f, 0.84f), 60f);

            // Buée au-dessus de deux plaques d'égout, tirée vers le haut et sous le vent.
            foreach (Vector3 p in Plaques(c))
                Ajoute(c, g, "Buée de plaque", p + new Vector3(0.5f, 1.35f, -0.2f), new Vector3(4.2f, 3f, 3.6f), new Vector3(0.45f, 0.75f, 0.45f), 0.02f, t, 7f, new Vector3(v.x * 0.3f, 0.4f, v.z * 0.3f), Albedo, 9f);
        }

        void Ajoute(RueContexte c, Transform g, string nom, Vector3 centre, Vector3 taille, Vector3 fondu, float fonduBas, Texture3D t, float periode, Vector3 vent, Color albedo, float parcours)
        {
            nappes.Add(new Nappe { brume = Boite(c, g, nom, centre, taille, fondu, fonduBas, t, periode, vent, albedo), parcours = parcours });
        }

        /// Boîte de brume en coordonnées du plan ; centre.y compte depuis le sol. Fondus en part de la taille, période du motif en mètres.
        static LocalVolumetricFog Boite(RueContexte c, Transform g, string nom, Vector3 centre, Vector3 taille, Vector3 fondu, float fonduBas, Texture3D t, float periode, Vector3 vent, Color albedo)
        {
            centre.y += c.Sol(centre.x, 0f);
            GameObject o = c.Vide(nom, centre, 0f, g);
            var b = o.AddComponent<LocalVolumetricFog>();
            b.enabled = false;
            var p = new LocalVolumetricFogArtistParameters(albedo, 100000f, 0f);
            p.size = taille;
            p.positiveFade = fondu;
            p.negativeFade = new Vector3(fondu.x, fonduBas, fondu.z);
            if (t != null)
            {
                Vector3 pas = new Vector3(periode, periode * CoteY / CoteX, periode);
                p.volumeMask = t;
                p.textureTiling = new Vector3(taille.x / pas.x, taille.y / pas.y, taille.z / pas.z);
                // le shader lit uv * tuilage + temps * vitesse : le motif avance donc à l'opposé. Vitesse constante, sinon le motif saute.
                p.textureScrollingSpeed = new Vector3(-vent.x / pas.x, -vent.y / pas.y, -vent.z / pas.z);
            }
            b.parameters = p;
            return b;
        }

        /// Plaques posées par BuildStreetFurniture : tous les 27 points de route à partir du deuxième. On en garde deux, éloignées l'une de l'autre.
        static List<Vector3> Plaques(RueContexte c)
        {
            var r = new List<Vector3>(2);
            if (c.monde.Roads != null)
                foreach (List<Vector3> route in c.monde.Roads)
                    for (int i = 2; i < route.Count - 2 && r.Count < 2; i += 27)
                    {
                        Vector3 p = c.racine.InverseTransformPoint(route[i]);
                        p.y = 0f;
                        if (Mathf.Abs(p.x) > 62f || Mathf.Abs(p.z) > RueContexte.DemiChaussee) continue;
                        if (r.Count == 0 || Mathf.Abs(p.x - r[0].x) > 20f) r.Add(p);
                    }
            return r;
        }

        // ---------------------------------------------------------------- vie
        public void Animer(RueContexte c)
        {
            if (volume == null || c == null) return;
            if (c.Qualite != qualiteLue)
            {
                qualiteLue = c.Qualite;
                brume.depthExtent.value = Profondeur[Mathf.Clamp(qualiteLue, 0, Profondeur.Length - 1)];
                brume.meanFreePath.value = qualiteLue >= 1 ? ParcoursPluie : ParcoursSansVolume;
                Portee(brume.depthExtent.value);
            }
            float force = Mathf.Clamp01(c.Force), nuit = Doux(c.Nuit);
            float humide = Mathf.Max(Mathf.Clamp01(c.Pluie / PluiePleine), PartMouille * Mathf.Clamp01(c.Mouille));

            // brume générale : seulement la nuit et l'air humide, sinon celle du jeu (dont le temps « brouillard ») reste maîtresse
            Vector3 k = c.Camera;
            float dx = Mathf.Max(Mathf.Abs(k.x) - RueContexte.DemiLongueur, 0f), dz = Mathf.Max(Mathf.Abs(k.z) - DemiLargeur, 0f);
            float dy = Mathf.Max(Mathf.Max(Dessous - k.y, k.y - Dessus), 0f);
            float w = force * nuit * humide * Doux(1f - Mathf.Sqrt(dx * dx + dy * dy + dz * dz) / Fondu);
            volume.weight = w;
            bool actif = w > 0.002f;
            if (volume.enabled != actif) volume.enabled = actif;

            float f = c.Qualite >= 1 ? force * Mathf.Max(humide * Mathf.Lerp(NappesJour, 1f, nuit), NappesSec * nuit) : 0f;
            Regler(f);
        }

        public void Eteindre(RueContexte c)
        {
            if (volume != null) { volume.weight = 0f; volume.enabled = false; }
            Regler(0f);
        }

        void Regler(float f)
        {
            bool actif = f > 0.01f;
            if (actif)
            {
                for (int i = 0; i < nappes.Count; i++)
                    if (nappes[i].brume != null) nappes[i].brume.parameters.meanFreePath = nappes[i].parcours / f;
                // en mode multiplication, 1 / parcours est le facteur appliqué à la brume déjà en place ; nul effet hors de la brume de la rue
                if (clair != null) clair.parameters.meanFreePath = 1f / Mathf.Lerp(1f, AirClair, volume != null ? volume.weight : 0f);
            }
            if (actif == nappesActives) return;
            nappesActives = actif;
            for (int i = 0; i < nappes.Count; i++) if (nappes[i].brume != null) nappes[i].brume.enabled = actif;
            if (clair != null) clair.enabled = actif;
        }

        /// Les nappes s'effacent avant la fin du volume éclairé : pas de coupure nette qui suivrait la caméra.
        void Portee(float fin)
        {
            for (int i = 0; i < nappes.Count; i++)
                if (nappes[i].brume != null) { nappes[i].brume.parameters.distanceFadeStart = fin * 0.75f; nappes[i].brume.parameters.distanceFadeEnd = fin; }
        }

        static float Doux(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        // ---------------------------------------------------------------- bruit
        /// Texture de densité tuilable, une seule pour toutes les nappes (128 Ko, plus ses réductions).
        static Texture3D Bruit()
        {
            if (bruit != null) return bruit;
            bruit = new Texture3D(CoteX, CoteY, CoteZ, TextureFormat.Alpha8, true) { name = "Rue : bruit de brume", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            bruit.SetPixelData(Densites(), 0);
            bruit.Apply(true, true);
            return bruit;
        }

        //<bruit>
        /// Trois octaves de bruit de Perlin périodique, puis un seuil très doux : des creux entre les nappes, jamais de bord net.
        static byte[] Densites()
        {
            var h = new System.Random(Graine);
            var perm = new byte[512];
            for (int i = 0; i < 256; i++) perm[i] = (byte)i;
            for (int i = 255; i > 0; i--) { int j = h.Next(i + 1); byte a = perm[i]; perm[i] = perm[j]; perm[j] = a; }
            for (int i = 0; i < 256; i++) perm[256 + i] = perm[i];
            var r = new byte[CoteX * CoteY * CoteZ];
            int n = 0;
            for (int z = 0; z < CoteZ; z++)
                for (int y = 0; y < CoteY; y++)
                    for (int x = 0; x < CoteX; x++)
                    {
                        float s = 0f, a = 1f;
                        for (int o = 0, m = 4; o < 3; o++, m *= 2, a *= 0.5f)
                            s += a * Perlin(perm, x * m / (float)CoteX, y * (m / 2) / (float)CoteY, z * m / (float)CoteZ, m, m / 2, m, o * 37);
                        float d = (s + 0.42f) / 1.3f;
                        d = d < 0f ? 0f : d > 1f ? 1f : d;
                        r[n++] = (byte)(255f * d * d * (3f - 2f * d) + 0.5f);
                    }
            return r;
        }

        static float Perlin(byte[] p, float x, float y, float z, int px, int py, int pz, int decale)
        {
            int x0 = (int)x, y0 = (int)y, z0 = (int)z, x1 = (x0 + 1) % px, y1 = (y0 + 1) % py, z1 = (z0 + 1) % pz;
            float fx = x - x0, fy = y - y0, fz = z - z0;
            float u = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f), v = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f), w = fz * fz * fz * (fz * (fz * 6f - 15f) + 10f);
            int a0 = p[(z0 + decale) & 255], a1 = p[(z1 + decale) & 255];
            int b00 = p[a0 + y0], b01 = p[a0 + y1], b10 = p[a1 + y0], b11 = p[a1 + y1];
            float c00 = Mele(Pente(p[b00 + x0], fx, fy, fz), Pente(p[b00 + x1], fx - 1f, fy, fz), u), c01 = Mele(Pente(p[b01 + x0], fx, fy - 1f, fz), Pente(p[b01 + x1], fx - 1f, fy - 1f, fz), u);
            float c10 = Mele(Pente(p[b10 + x0], fx, fy, fz - 1f), Pente(p[b10 + x1], fx - 1f, fy, fz - 1f), u), c11 = Mele(Pente(p[b11 + x0], fx, fy - 1f, fz - 1f), Pente(p[b11 + x1], fx - 1f, fy - 1f, fz - 1f), u);
            return Mele(Mele(c00, c01, v), Mele(c10, c11, v), w);
        }

        static float Mele(float a, float b, float t) => a + (b - a) * t;

        static float Pente(int h, float x, float y, float z)
        {
            h &= 15;
            float u = h < 8 ? x : y, v = h < 4 ? y : h == 12 || h == 14 ? x : z;
            return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v);
        }
        //</bruit>
    }
}
