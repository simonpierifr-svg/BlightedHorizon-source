using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Reflets du sol mouillé. Trois étages, du plus précis au plus grossier : ce qui est à l'écran (SSR, réglé par un volume),
    /// le miroir plan (qualité maximale, de nuit), puis cinq sondes en boîte pour ce qui sort de l'écran.
    /// Tout suit l'humidité (c.Mouille), de jour comme de nuit : à sec, volume et sondes sont éteints et l'image est celle du jeu.
    ///
    /// Exposition des sondes. HDRP n'applique aucune exposition aux sondes cubiques : la capture est en nits absolus, puis
    /// exposée avec le reste de l'image. Une sonde n'est donc ni trop claire ni noire à cause de la caméra ; elle le devient si la
    /// lumière du lieu a changé depuis sa capture (jour vers nuit : douze crans) ou si elle a été prise pendant un éclair (25 000 lux).
    /// D'où : l'éclairement du lieu est estimé en continu, le petit écart est corrigé par le multiplicateur, un écart d'un cran
    /// redemande une capture, un grand écart efface la sonde, et une capture prise pendant un éclair est refaite.
    /// </summary>
    public sealed class Reflets : IElementRue
    {
        // --- quand ---
        const float MouilleDebut = 0.05f, MouillePlein = 0.4f;   // humidité : début et plein effet
        const float DistancePleine = 8f, DistanceNulle = 40f;    // mètres hors de la rue
        // --- réflexions à l'écran ---
        const float PrioriteVolume = 52f;                        // réglages du joueur 50, intérieurs 55
        static readonly float[] LisseMin = { 0.6f, 0.6f, 0.6f, 0.45f, 0.4f };
        static readonly float[] LissePlein = { 0.78f, 0.78f, 0.78f, 0.62f, 0.58f };
        static readonly int[] Pas = { 32, 32, 48, 64, 96 };      // portée du rayon : HDRP la compte en pas, pas en mètres
        const float FonduBord = 0.14f, Epaisseur = 0.015f, Accumulation = 0.75f;
        // --- sondes ---
        static readonly bool AvecSondes = false;
        const float HauteurCapture = 2.2f, HautBoite = 12f, BasBoite = 1f, Recouvrement = 2f;
        const float PoidsSondes = 1f, PoidsVeille = 0.002f;      // à 0, HDRP ne capture pas
        const float LointainCapture = 110f;
        const float EcartCapture = 1f, EcartFondu = 1.5f, EcartNul = 3f; // en crans (EV)
        const float DeltaNuit = 0.25f, DeltaPluie = 0.4f, DeltaMouille = 0.35f, Repos = 3f, Installation = 1.2f;
        const float LuxRueNuit = 2f;                             // plancher : la rue éclairée ne devient jamais plus sombre
        const int ImagesMin = 7, ImagesMax = 90;                 // six faces + envoi ; au-delà la sonde est hors de vue
        const float PresDeLaCamera = 3.5f, AttentePres = 15f;    // les bras du joueur ne doivent pas rester figés dans la capture
        // --- miroir plan ---
        const int QualiteMiroir = 5;                             // 5 = jamais : le second rendu de la rue coûte trop cher (4 pour l'essayer en ultra)
        const float PorteeMiroir = 16f, NuitMiroir = 0.5f, MouilleMiroir = 0.3f, LointainMiroir = 70f, HautNappe = 0.015f;

        const int Exclues = (1 << 5) | (1 << 31);                // interface, atelier des icônes

        sealed class Sonde
        {
            public GameObject objet;
            public HDAdditionalReflectionData hd;
            public ReflectionProbe legacy;
            public Bounds limites;
            public Vector3 capture;
            public bool prise, gatee;
            public float ev, nuit, pluie, mouille, date, attente;     // état du lieu à la capture affichée
            public float ev2, nuit2, pluie2, mouille2;                 // à la capture en cours : l'ancienne reste affichée jusqu'au bout
        }

        /// Rend la mémoire quand l'île est détruite : dans un jeu compilé, HDRP ne libère pas les textures de ses sondes.
        sealed class Menage : MonoBehaviour
        {
            public Reflets r;
            void OnDestroy() { r?.Liberer(); }
        }

        Volume volume;
        VolumeProfile profil;
        ScreenSpaceReflection ssr;
        VolumeParameter pLisseMin, pLissePlein, pPas;
        Sonde[] sondes;
        PlanarReflectionProbe miroir;
        float[] hauteurs;
        Light eclair;
        bool eclairCherche;
        Camera cam;
        readonly Plane[] plans = new Plane[6];

        bool actif;
        int qualiteReglee = -1, rayonsRegles = -1;
        float installe, logCiel0, logCiel1;
        int enCours = -1, debutImage;
        bool flashPendant;
        RenderTexture cible;
        uint compteur;

        public void Construire(RueContexte c)
        {
            if (c == null || c.racine == null || c.monde == null || !(GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset)) return;
            GameObject groupe = c.Vide("Reflets", Vector3.zero);
            groupe.AddComponent<Menage>().r = this;
            ReglagesLumiere l = ReglagesLumiere.Valeurs;
            logCiel0 = Mathf.Log(Mathf.Max(1f, l.cielJour), 2f);
            logCiel1 = Mathf.Log(Mathf.Max(0.001f, l.cielNuit), 2f);

            hauteurs = new float[37]; // tous les 4 m, moyenne sur la largeur de la chaussée
            for (int i = 0; i < hauteurs.Length; i++)
            {
                float x = -72f + 4f * i;
                hauteurs[i] = (c.Sol(x, -2.4f) + c.Sol(x, 0f) + c.Sol(x, 2.4f)) / 3f;
            }
            CreerVolume(groupe.transform);
            // sondes coupées : leur image en boîte posait dans les flaques des reflets d'enseignes venus d'ailleurs, à bord net
            if (AvecSondes) CreerSondes(c, groupe.transform); else sondes = new Sonde[0];
        }

        // ------------------------------------------------------------------ réflexions à l'écran

        /// Volume global dont le poids suit la distance à la boîte de la rue (comme InteriorAmbience) : même effet qu'un volume
        /// local, sans collider dans la rue, donc sans rien qui arrête un tir ou une interaction.
        void CreerVolume(Transform parent)
        {
            var o = new GameObject("Réflexions à l'écran (volume)");
            o.transform.SetParent(parent, false);
            volume = o.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = PrioriteVolume;
            volume.weight = 0f;
            volume.enabled = false;
            profil = ScriptableObject.CreateInstance<VolumeProfile>();
            profil.name = "Reflets de la rue";
            ssr = profil.Add<ScreenSpaceReflection>();
            // « enabled » et « tracing » ne sont jamais touchés : le choix du joueur (qualité basse, ray tracing) reste entier
            ssr.screenFadeDistance.Override(FonduBord);
            ssr.depthBufferThickness.Override(Epaisseur);
            ssr.accumulationFactor.Override(Accumulation);
            // trois réglages n'ont pas de paramètre public : on les reconnaît à une valeur témoin
            ssr.minSmoothness = 0.1234f;
            ssr.smoothnessFadeStart = 0.4321f;
            ssr.rayMaxIterations = 7;
            foreach (VolumeParameter p in ssr.parameters)
            {
                if (p is ClampedFloatParameter f)
                {
                    if (Mathf.Approximately(f.value, 0.1234f)) pLisseMin = p;
                    else if (Mathf.Approximately(f.value, 0.4321f)) pLissePlein = p;
                }
                else if (p is MinIntParameter n && n.value == 7) pPas = p;
            }
            volume.sharedProfile = profil;
        }

        void Regler(int q, int rayons)
        {
            qualiteReglee = q;
            rayonsRegles = rayons;
            ssr.minSmoothness = LisseMin[q];
            ssr.smoothnessFadeStart = LissePlein[q];
            ssr.rayMaxIterations = Pas[q];
            if (pLisseMin != null) pLisseMin.overrideState = true;
            if (pLissePlein != null) pLissePlein.overrideState = true;
            if (pPas != null) pPas.overrideState = true;
            ssr.usedAlgorithm.Override(q >= 3 ? ScreenSpaceReflectionAlgorithm.PBRAccumulation : ScreenSpaceReflectionAlgorithm.Approximation);
            // nombre de pas à nous : palier « personnalisé » ; avec le ray tracing on garde le palier du joueur
            ssr.quality.levelAndOverride = (0, true);
            ssr.quality.overrideState = rayons == 0;

            CubeReflectionResolution taille = q >= 3 ? CubeReflectionResolution.CubeReflectionResolution512 : CubeReflectionResolution.CubeReflectionResolution256;
            foreach (Sonde s in sondes)
            {
                TailleSonde(s.hd, taille);
                s.prise = false; // la texture change de taille : l'ancienne capture est perdue
            }
            enCours = -1;
        }

        static void TailleSonde(HDProbe p, CubeReflectionResolution taille)
        {
            p.settingsRaw.cubeResolution.useOverride = true;
            p.settingsRaw.cubeResolution.@override = taille;
        }

        // ------------------------------------------------------------------ sondes

        void CreerSondes(RueContexte c, Transform parent)
        {
            // projection commune : le couloir entre les façades, sur toute la rue ; une boîte à part pour la place de la mairie
            float solMoyen = 0f;
            foreach (float h in hauteurs) solMoyen += h / hauteurs.Length;
            float demi = RueContexte.DemiLongueur + 2f, f = RueContexte.Facade;
            ReflectionProxyVolumeComponent rue = Projection(parent, "Projection de la rue", -demi, demi, -f, f, solMoyen);
            ReflectionProxyVolumeComponent place = Projection(parent, "Projection de la place", -demi, demi, -f, 19.5f, solMoyen);
            sondes = new[]
            {
                CreerSonde(c, parent, "Sonde ouest", -73f, -38f, f, -54f, rue),
                CreerSonde(c, parent, "Sonde croisement ouest", -38f, -13f, f, -26f, rue),
                CreerSonde(c, parent, "Sonde place", -13f, 13f, 19.5f, 0f, place),
                CreerSonde(c, parent, "Sonde croisement est", 13f, 38f, f, 26f, rue),
                CreerSonde(c, parent, "Sonde est", 38f, 73f, f, 54f, rue),
            };
        }

        static ReflectionProxyVolumeComponent Projection(Transform parent, string nom, float x0, float x1, float z0, float z1, float sol)
        {
            var o = new GameObject(nom);
            o.transform.SetParent(parent, false);
            // le plancher de la boîte est la chaussée : un rayon rasant vers le bas ne traverse pas le sol
            o.transform.localPosition = new Vector3((x0 + x1) * 0.5f, sol + (HautBoite - 0.1f) * 0.5f, (z0 + z1) * 0.5f);
            var p = o.AddComponent<ReflectionProxyVolumeComponent>();
            p.proxyVolume.boxSize = new Vector3(x1 - x0, HautBoite + 0.1f, z1 - z0);
            return p;
        }

        Sonde CreerSonde(RueContexte c, Transform parent, string nom, float x0, float x1, float zNord, float xCapture, ReflectionProxyVolumeComponent projection)
        {
            float a = x0 - Recouvrement, b = x1 + Recouvrement, zs = -RueContexte.Facade - 0.3f, zn = zNord + 0.3f;
            float sol = c.Sol(xCapture, 0f);
            var o = new GameObject(nom);
            // HDRP remet les réglages à zéro dans Awake (migration) : on ajoute d'abord, hors de la racine qui peut être éteinte, puis on règle
            var hd = o.AddComponent<HDAdditionalReflectionData>();
            o.SetActive(false);
            o.transform.SetParent(parent, false);
            o.transform.localPosition = new Vector3((a + b) * 0.5f, sol + (HautBoite - BasBoite) * 0.5f, (zs + zn) * 0.5f);
            Vector3 taille = new Vector3(b - a, HautBoite + BasBoite, zn - zs);
            Vector3 fondu = new Vector3(2f * Recouvrement, 1f, 0.4f);
            InfluenceVolume v = hd.influenceVolume;
            v.shape = InfluenceShape.Box;
            v.boxSize = taille;
            v.boxBlendDistancePositive = fondu;
            v.boxBlendDistanceNegative = fondu;
            v.boxBlendNormalDistancePositive = Vector3.zero;
            v.boxBlendNormalDistanceNegative = Vector3.zero;
            v.boxSideFadePositive = Vector3.one;
            v.boxSideFadeNegative = Vector3.one;
            hd.mode = ProbeSettings.Mode.Realtime;
            hd.realtimeMode = ProbeSettings.RealtimeMode.OnDemand;
            hd.timeSlicing = true; // une face par image
            hd.importance = 2;
            hd.weight = PoidsVeille;
            hd.multiplier = 1f;
            hd.fadeDistance = 10000f;
            hd.rangeCompressionFactor = 1f; // nits absolus : R11G11B10 couvre de 0,0001 à 65 000
            hd.proxyVolume = projection;
            Vector3 capture = parent.TransformPoint(new Vector3(xCapture, sol + HauteurCapture, 0f));
            ref ProbeSettings r = ref hd.settingsRaw;
            r.proxySettings.capturePositionProxySpace = Quaternion.Inverse(projection.transform.rotation) * (capture - projection.transform.position);
            r.distanceBasedRoughness = true; // net au pied d'une lampe, flou au loin
            r.roughReflections = true;
            TailleSonde(hd, CubeReflectionResolution.CubeReflectionResolution256);
            ReglerCapture(ref r, LointainCapture);

            // HDRP trie les sondes avec une boîte non tournée : on lui donne celle qui enveloppe la nôtre
            Quaternion q = o.transform.rotation;
            Vector3 ex = q * new Vector3(taille.x, 0f, 0f), ey = q * new Vector3(0f, taille.y, 0f), ez = q * new Vector3(0f, 0f, taille.z);
            Vector3 enveloppe = new Vector3(Mathf.Abs(ex.x) + Mathf.Abs(ey.x) + Mathf.Abs(ez.x), Mathf.Abs(ex.y) + Mathf.Abs(ey.y) + Mathf.Abs(ez.y), Mathf.Abs(ex.z) + Mathf.Abs(ey.z) + Mathf.Abs(ez.z));
            return new Sonde { objet = o, hd = hd, legacy = o.GetComponent<ReflectionProbe>(), limites = new Bounds(o.transform.position, enveloppe), capture = capture };
        }

        /// Ce que voit une capture : matières, lumières, flammes et brume simple. Rien qui dépende des images précédentes.
        static void ReglerCapture(ref ProbeSettings r, float lointain)
        {
            r.cameraSettings.culling.cullingMask = ~Exclues;
            r.cameraSettings.culling.useOcclusionCulling = false;
            r.cameraSettings.frustum.nearClipPlaneRaw = 0.1f;
            r.cameraSettings.frustum.farClipPlaneRaw = lointain;
            r.cameraSettings.volumes.layerMask = -1;
            r.cameraSettings.bufferClearing.clearColorMode = HDAdditionalCameraData.ClearColorMode.Sky;
            r.cameraSettings.bufferClearing.clearDepth = true;
            r.cameraSettings.customRenderingSettings = true;
            Impose(ref r, FrameSettingsField.ExposureControl, false); // nits absolus, y compris pour le miroir plan
            Impose(ref r, FrameSettingsField.OpaqueObjects, true);
            Impose(ref r, FrameSettingsField.TransparentObjects, true); // flammes, vitres, halos
            Impose(ref r, FrameSettingsField.AtmosphericScattering, true);
            Impose(ref r, FrameSettingsField.ShadowMaps, false);
            Impose(ref r, FrameSettingsField.ContactShadows, false);
            Impose(ref r, FrameSettingsField.Volumetrics, false);
            Impose(ref r, FrameSettingsField.ReprojectionForVolumetrics, false);
            Impose(ref r, FrameSettingsField.VolumetricClouds, false);
            Impose(ref r, FrameSettingsField.SSR, false);
            Impose(ref r, FrameSettingsField.SSAO, false);
            Impose(ref r, FrameSettingsField.SSGI, false);
            Impose(ref r, FrameSettingsField.SubsurfaceScattering, false);
            Impose(ref r, FrameSettingsField.Decals, false);
            Impose(ref r, FrameSettingsField.Refraction, false); // entraîne aussi l'absence de mer
            Impose(ref r, FrameSettingsField.Water, false);
            Impose(ref r, FrameSettingsField.Distortion, false);
            Impose(ref r, FrameSettingsField.CustomPass, false);
            Impose(ref r, FrameSettingsField.TransparentPrepass, false);
            Impose(ref r, FrameSettingsField.TransparentPostpass, false);
            Impose(ref r, FrameSettingsField.RayTracing, false);
            Impose(ref r, FrameSettingsField.ReflectionProbe, false);
            Impose(ref r, FrameSettingsField.PlanarProbe, false);
        }

        static void Impose(ref ProbeSettings r, FrameSettingsField champ, bool valeur)
        {
            r.cameraSettings.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)champ] = true;
            r.cameraSettings.renderingPathCustomFrameSettings.SetEnabled(champ, valeur);
        }

        // ------------------------------------------------------------------ miroir plan

        void CreerMiroir()
        {
            var o = new GameObject("Miroir de la chaussée");
            miroir = o.AddComponent<PlanarReflectionProbe>(); // avant le rangement, comme pour les sondes
            o.SetActive(false);
            o.transform.SetParent(volume.transform.parent, false);
            InfluenceVolume v = miroir.influenceVolume;
            v.shape = InfluenceShape.Box;
            v.boxSize = new Vector3(PorteeMiroir * 2f, 0.4f, RueContexte.DemiChaussee * 2f);
            v.boxBlendDistancePositive = v.boxBlendDistanceNegative = new Vector3(6f, 0.12f, 0.15f);
            miroir.mode = ProbeSettings.Mode.Realtime;
            miroir.realtimeMode = ProbeSettings.RealtimeMode.EveryFrame;
            miroir.importance = 64;
            miroir.multiplier = 1f;
            miroir.fadeDistance = 10000f;
            miroir.rangeCompressionFactor = 1f;
            ref ProbeSettings r = ref miroir.settingsRaw;
            r.proxySettings.mirrorPositionProxySpace = Vector3.zero;
            r.proxySettings.mirrorRotationProxySpace = Quaternion.Euler(-90f, 0f, 0f); // normale vers le haut
            r.frustum.fieldOfViewMode = ProbeSettings.Frustum.FOVMode.Viewer;
            r.roughReflections = true;
            r.resolutionScalable.useOverride = true;
            r.resolutionScalable.@override = PlanarReflectionAtlasResolution.Resolution1024;
            ReglerCapture(ref r, LointainMiroir);
        }

        void AnimerMiroir(RueContexte c, float poids)
        {
            // de nuit seulement : rendu sans ombres, il serait faux en plein soleil
            bool utile = qualiteReglee >= QualiteMiroir && !c.Abri && c.Distance <= 0.01f && c.Nuit > NuitMiroir && c.Mouille > MouilleMiroir && c.Camera.y < 12f;
            if (!utile)
            {
                if (miroir != null && miroir.gameObject.activeSelf) miroir.gameObject.SetActive(false);
                return;
            }
            if (miroir == null) CreerMiroir();
            float x = Mathf.Clamp(c.Camera.x, -RueContexte.DemiLongueur, RueContexte.DemiLongueur);
            float i = Mathf.Clamp((x + 72f) / 4f, 0f, hauteurs.Length - 1.001f);
            int k = (int)i;
            miroir.transform.localPosition = new Vector3(x, Mathf.Lerp(hauteurs[k], hauteurs[k + 1], i - k) + HautNappe, 0f);
            miroir.weight = poids * Mathf.InverseLerp(NuitMiroir, NuitMiroir + 0.3f, c.Nuit) * Mathf.InverseLerp(MouilleMiroir, MouilleMiroir + 0.2f, c.Mouille);
            if (!miroir.gameObject.activeSelf) miroir.gameObject.SetActive(true);
        }

        // ------------------------------------------------------------------ chaque image

        public void Animer(RueContexte c)
        {
            if (volume == null || sondes == null) return;
            float poids = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(MouilleDebut, MouillePlein, c.Mouille))
                * Mathf.InverseLerp(DistanceNulle, DistancePleine, c.Distance) * Mathf.Clamp01(c.Force);
            if (poids <= 0.001f)
            {
                Dormir();
                return;
            }
            int q = Mathf.Clamp(c.Qualite, 0, 4);
            int rayons = RayTracingBoot.Active && GraphicsOptions.I != null && GraphicsOptions.I.rayTracing > 0 ? 1 : 0;
            if (q != qualiteReglee || rayons != rayonsRegles) Regler(q, rayons);
            if (!actif)
            {
                actif = true;
                installe = c.Temps;
                enCours = -1;
                foreach (Sonde s in sondes)
                {
                    s.objet.SetActive(true);
                    if (s.legacy != null) s.legacy.size = s.limites.size; // HDRP vient de la remettre à la taille non tournée
                }
            }
            volume.enabled = q >= 2 || rayons > 0; // en dessous, le joueur n'a pas de réflexions à l'écran
            volume.weight = poids;

            float ev = Eclairement(c);
            Captures(c, ev);
            foreach (Sonde s in sondes)
            {
                float ecart = ev - s.ev;
                bool bonne = s.prise && !s.gatee;
                float fraicheur = bonne ? Mathf.InverseLerp(EcartNul, EcartFondu, Mathf.Abs(ecart)) : 0f;
                s.hd.weight = Mathf.Max(PoidsVeille, PoidsSondes * poids * fraicheur);
                s.hd.multiplier = bonne ? Mathf.Pow(2f, Mathf.Clamp(ecart, -EcartFondu, EcartFondu)) : 1f;
            }
            AnimerMiroir(c, poids);
        }

        /// Éclairement approché du lieu, en crans : soleil et ciel, avec le plancher des lumières de la rue la nuit.
        float Eclairement(RueContexte c)
        {
            float n = Mathf.Clamp01(c.Nuit);
            n = n * n * (3f - 2f * n);
            float lux = Mathf.Pow(2f, Mathf.Lerp(logCiel0, logCiel1, n)) + LuxRueNuit * c.Nuit;
            Light soleil = RenderSettings.sun;
            if (soleil != null && soleil.enabled) lux += soleil.intensity * Mathf.Max(0f, -soleil.transform.forward.y);
            return Mathf.Log(Mathf.Max(0.01f, lux), 2f);
        }

        bool Eclair()
        {
            if (!eclairCherche && Weather.I != null)
            {
                Transform t = Weather.I.transform.Find("Éclair");
                if (t != null)
                {
                    eclair = t.GetComponent<Light>();
                    eclairCherche = true;
                }
            }
            return eclair != null && eclair.enabled;
        }

        void Captures(RueContexte c, float ev)
        {
            bool flash = Eclair();
            if (enCours >= 0)
            {
                Sonde s = sondes[enCours];
                if (flash) flashPendant = true;
                RenderTexture t = s.hd.realtimeTexture;
                int age = Time.frameCount - debutImage;
                if (t != cible)
                {
                    cible = t; // première capture ou changement de taille : le compteur repart
                    compteur = t != null ? t.updateCount : 0u;
                }
                else if (age >= ImagesMin && t != null && t.updateCount != compteur)
                {
                    s.prise = true;
                    s.gatee = flashPendant;
                    s.ev = s.ev2; s.nuit = s.nuit2; s.pluie = s.pluie2; s.mouille = s.mouille2;
                    s.date = c.Temps;
                    enCours = -1;
                }
                if (enCours >= 0 && age > ImagesMax)
                {
                    s.date = c.Temps; // sortie du champ avant la fin : on passe aux autres, elle reviendra
                    enCours = -1;
                }
                return;
            }
            if (flash || c.Abri || c.Temps - installe < Installation) return;
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            if (cam == null) return;

            // la plus proche parmi celles qui en ont besoin et que la caméra voit (HDRP ne capture que celles-là)
            GeometryUtility.CalculateFrustumPlanes(cam, plans);
            Vector3 oeil = cam.transform.position;
            int choix = -1;
            float mieux = float.MaxValue;
            for (int i = 0; i < sondes.Length; i++)
            {
                Sonde s = sondes[i];
                bool besoin = !s.prise || s.gatee || Mathf.Abs(ev - s.ev) > EcartCapture || Mathf.Abs(c.Nuit - s.nuit) > DeltaNuit
                    || Mathf.Abs(c.Pluie - s.pluie) > DeltaPluie || Mathf.Abs(c.Mouille - s.mouille) > DeltaMouille;
                if (!besoin) { s.attente = 0f; continue; }
                if (s.date > 0f && c.Temps - s.date < (s.gatee ? 0.5f : Repos)) continue;
                float d = (oeil - s.capture).sqrMagnitude;
                if (d < PresDeLaCamera * PresDeLaCamera)
                {
                    if (s.attente <= 0f) s.attente = c.Temps;
                    if (c.Temps - s.attente < AttentePres) continue;
                }
                if (d >= mieux || !GeometryUtility.TestPlanesAABB(plans, s.limites)) continue;
                mieux = d;
                choix = i;
            }
            if (choix < 0) return;
            Sonde e = sondes[choix];
            // ombres du soleil utiles de jour ; la nuit elles coûteraient six rendus pour un reflet flou
            e.hd.settingsRaw.cameraSettings.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.ShadowMaps, c.Nuit < 0.5f);
            e.attente = 0f;
            e.ev2 = ev; e.nuit2 = c.Nuit; e.pluie2 = c.Pluie; e.mouille2 = c.Mouille;
            flashPendant = false;
            enCours = choix;
            debutImage = Time.frameCount;
            cible = e.hd.realtimeTexture;
            compteur = cible != null ? cible.updateCount : 0u;
            e.hd.RequestRenderNextUpdate();
        }

        void Dormir()
        {
            if (!actif) return;
            actif = false;
            enCours = -1;
            if (volume != null) { volume.weight = 0f; volume.enabled = false; }
            if (miroir != null) miroir.gameObject.SetActive(false);
            foreach (Sonde s in sondes)
            {
                if (s.objet != null) s.objet.SetActive(false);
                s.prise = s.gatee = false; // au réveil, tout est repris : rien de périmé ne peut s'afficher
                s.date = 0f;
            }
        }

        public void Eteindre(RueContexte c)
        {
            if (sondes != null) Dormir();
        }

        void Liberer()
        {
            if (profil != null) Object.Destroy(profil);
#if !UNITY_EDITOR
            if (sondes != null)
                foreach (Sonde s in sondes) Rendre(s.hd);
            Rendre(miroir);
#endif
            sondes = null;
            volume = null;
            miroir = null;
        }

#if !UNITY_EDITOR
        static void Rendre(HDProbe p)
        {
            if (ReferenceEquals(p, null)) return;
            p.realtimeTextureRTH?.Release();
            p.realtimeDepthTextureRTH?.Release();
        }
#endif
    }
}
