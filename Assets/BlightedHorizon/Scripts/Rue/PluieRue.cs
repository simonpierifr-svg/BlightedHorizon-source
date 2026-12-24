using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
    /// <summary>
    /// Pluie de la rue : trois maillages figés de traits (proche, moyen) et de voiles (lointain), dont la chute est calculée par le shader RuePluie.
    /// Les gouttes prennent la couleur des douze lumières qui comptent le plus, surtout à contre-jour, et s'arrêtent sur le premier obstacle vu du ciel (CarteToits).
    /// </summary>
    public sealed class PluieRue : IElementRue
    {
        // ------------------------------------------------------------ réglages
        const int TraitsProches = 5000, TraitsMoyens = 13000, Voiles = 220;
        const int VoileCol = 4, VoileRang = 7;
        /// Part des gouttes gardée selon la qualité graphique (basse à ultra).
        static readonly float[] PartQualite = { 0.35f, 0.5f, 0.7f, 0.85f, 1f };
        /// Part de pluie des couches selon c.Pluie : 0,6 (pluie) donne déjà une averse franche.
        const float Densite = 1.35f;
        /// Lueur sans lumière proche, en nits : presque rien la nuit, le ciel gris le jour.
        const float AmbianceNuit = 0.65f, AmbianceJour = 1100f;
        const float EclatEclair = 0.0006f;
        const int NbLumieres = 12;
        const float PorteeLumieres = 70f;
        /// Doivent rester ceux du shader ; les boîtes (9, 36, 120 m) divisent toutes 360.
        const double Periode = 512.0, TourVent = 360.0;

        // carte des toits, en coordonnées du plan : cases de 50 cm
        const int CarteX = 320, CarteZ = 256;
        const float DemiX = 80f, DemiZ = 64f, Plafond = 60f;

        /// Hauteur du premier obstacle vu du ciel (RFloat, mètres, repère du plan : 0 = centre du lieu). x de la texture = x du plan, y = z du plan. Null avant Construire.
        public static Texture2D CarteToits { get; private set; }
        /// Bornes de CarteToits dans le plan : x = x, y = z.
        public static readonly Rect BornesToits = new Rect(-DemiX, -DemiZ, 2f * DemiX, 2f * DemiZ);
        /// Part de la pluie prise en charge ici (0 à 1) : la pluie d'origine du jeu doit être multipliée par 1 - Part.
        public static float Part { get; private set; }

        static float[] toits;

        /// Hauteur du premier obstacle vu du ciel au point (x, z) du plan, ou défaut hors de la carte.
        public static float HauteurToit(float x, float z, float defaut = 0f)
        {
            int i = Mathf.FloorToInt((x + DemiX) / (2f * DemiX) * CarteX), k = Mathf.FloorToInt((z + DemiZ) / (2f * DemiZ) * CarteZ);
            return toits == null || i < 0 || k < 0 || i >= CarteX || k >= CarteZ ? defaut : toits[k * CarteX + i];
        }

        // ------------------------------------------------------------ état
        sealed class Couche { public Mesh maillage; public Material matiere; public MeshRenderer rendu; public int quads; }

        readonly Couche[] couches = new Couche[3];
        bool pret;
        int qualite = -1;
        double temps;
        float proche = 1f, prochainScan, prochainChoix;
        Vector3 camAvant, vitesse;
        bool camConnue;
        Camera cam;
        Light eclair;
        ParticleSystem repli;

        readonly List<Light> connues = new List<Light>(256), torches = new List<Light>(16);
        readonly Light[] place = new Light[NbLumieres], choix = new Light[NbLumieres];
        readonly float[] poids = new float[NbLumieres], notes = new float[NbLumieres];
        readonly bool[] garde = new bool[NbLumieres];
        readonly Vector4[] lumPos = new Vector4[NbLumieres], lumCoul = new Vector4[NbLumieres], lumDir = new Vector4[NbLumieres];

        static readonly int IdTemps = Shader.PropertyToID("_RuePluieTemps"), IdVent = Shader.PropertyToID("_RuePluieVent"), IdVue = Shader.PropertyToID("_RuePluieVue"),
            IdAmbiance = Shader.PropertyToID("_RuePluieAmbiance"), IdRepere = Shader.PropertyToID("_RuePluieRepere"), IdBornes = Shader.PropertyToID("_RuePluieToitsBornes"),
            IdTaille = Shader.PropertyToID("_RuePluieToitsTaille"), IdToits = Shader.PropertyToID("_RuePluieToits"),
            IdPos = Shader.PropertyToID("_RuePluieLumPos"), IdCoul = Shader.PropertyToID("_RuePluieLumCoul"), IdDir = Shader.PropertyToID("_RuePluieLumDir");

        // ------------------------------------------------------------ construction
        public void Construire(RueContexte c)
        {
            Part = 0f;
            if (c == null || c.racine == null) return;
            ReleverToits(c);
            var shader = Resources.Load<Shader>("Shaders/RuePluie");
            if (shader == null) shader = Shader.Find("BlightedHorizon/RuePluie");
            if (shader == null || !shader.isSupported) { Repli(c); return; }

            couches[0] = Creer(c, shader, "Pluie proche", Traits(TraitsProches, 101), TraitsProches,
                new Vector4(9f, 7f, 9f, 0.33f), new Vector4(0.0022f, 0.016f, 1.1f, 0.08f), new Vector4(0.35f, 0.9f, 5f, 7f), new Vector4(0.16f, 0.12f, 0.75f, 1.1f), Vector4.zero);
            couches[1] = Creer(c, shader, "Pluie moyenne", Traits(TraitsMoyens, 202), TraitsMoyens,
                new Vector4(36f, 20f, 36f, 0.3f), new Vector4(0.0055f, 0.028f, 1.1f, 0.3f), new Vector4(4f, 7f, 18f, 26f), new Vector4(0.16f, 0.12f, 0.8f, 0.9f), Vector4.zero);
            couches[2] = Creer(c, shader, "Pluie lointaine", MaillageVoiles(303), Voiles,
                new Vector4(120f, 26f, 120f, 0f), new Vector4(1f, 0f, 1f, 3f), new Vector4(14f, 22f, 44f, 58f), new Vector4(0.12f, 0.12f, 0.5f, 0.6f), new Vector4(1f, 6f, 13f, 5f));
            var voile = Resources.Load<Texture2D>("Rue/PluieRue/voile_lin");
            if (voile != null) couches[2].matiere.SetTexture("_VoileMap", voile);
            pret = true;
            Montrer(false);
        }

        Couche Creer(RueContexte c, Shader shader, string nom, Mesh maillage, int quads, Vector4 boite, Vector4 trait, Vector4 distance, Vector4 rendu, Vector4 voile)
        {
            var m = new Material(shader) { name = nom };
            m.SetVector("_Boite", boite); m.SetVector("_Trait", trait); m.SetVector("_Distance", distance); m.SetVector("_Rendu", rendu); m.SetVector("_Voile", voile);
            var o = c.Vide(nom, Vector3.zero);
            o.AddComponent<MeshFilter>().sharedMesh = maillage;
            var r = o.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            r.allowOcclusionWhenDynamic = false;
            r.enabled = false;
            return new Couche { maillage = maillage, matiere = m, rendu = r, quads = quads };
        }

        /// Un quad par goutte ; la position ne contient que le tirage de la goutte dans la boîte.
        static Mesh Traits(int n, int graine)
        {
            var h = new System.Random(graine);
            var pos = new Vector3[n * 4]; var uv = new Vector4[n * 4]; var tri = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                var p = new Vector3((float)h.NextDouble(), (float)h.NextDouble(), (float)h.NextDouble());
                float alea = (float)h.NextDouble(), ordre = (float)h.NextDouble();
                int a = i * 4, t = i * 6;
                for (int k = 0; k < 4; k++) { pos[a + k] = p; uv[a + k] = new Vector4((k & 1) * 2 - 1, k >> 1, alea, ordre); }
                tri[t] = a; tri[t + 1] = a + 2; tri[t + 2] = a + 1; tri[t + 3] = a + 1; tri[t + 4] = a + 2; tri[t + 5] = a + 3;
            }
            return Finir("Traits de pluie", pos, uv, tri);
        }

        /// Un voile = une grille, pour que lumière et toits varient sur sa surface.
        static Mesh MaillageVoiles(int graine)
        {
            var h = new System.Random(graine);
            int parVoile = (VoileCol + 1) * (VoileRang + 1);
            var pos = new Vector3[Voiles * parVoile]; var uv = new Vector4[pos.Length]; var tri = new int[Voiles * VoileCol * VoileRang * 6];
            for (int i = 0, t = 0; i < Voiles; i++)
            {
                var p = new Vector3((float)h.NextDouble(), (float)h.NextDouble(), (float)h.NextDouble());
                float alea = (float)h.NextDouble(), ordre = (float)h.NextDouble();
                for (int y = 0; y <= VoileRang; y++) for (int x = 0; x <= VoileCol; x++)
                {
                    int a = i * parVoile + y * (VoileCol + 1) + x;
                    pos[a] = p; uv[a] = new Vector4(2f * x / VoileCol - 1f, (float)y / VoileRang, alea, ordre);
                    if (x == VoileCol || y == VoileRang) continue;
                    int b = a + VoileCol + 1;
                    tri[t++] = a; tri[t++] = b; tri[t++] = a + 1; tri[t++] = a + 1; tri[t++] = b; tri[t++] = b + 1;
                }
            }
            return Finir("Voiles de pluie", pos, uv, tri);
        }

        static Mesh Finir(string nom, Vector3[] pos, Vector4[] uv, int[] tri)
        {
            var m = new Mesh { name = nom, indexFormat = pos.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(pos); m.SetUVs(0, uv); m.SetTriangles(tri, 0, false);
            // la pluie entoure toujours la caméra : jamais écartée par le tri du moteur
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 600f);
            return m;
        }

        // ------------------------------------------------------------ carte des toits
        static void ReleverToits(RueContexte c)
        {
            Physics.SyncTransforms();
            int n = CarteX * CarteZ;
            var brut = new float[n];
            var tirs = new NativeArray<RaycastCommand>(n, Allocator.TempJob);
            var chocs = new NativeArray<RaycastHit>(n, Allocator.TempJob);
            try
            {
                var filtre = new QueryParameters(Physics.DefaultRaycastLayers, false, QueryTriggerInteraction.Ignore, false);
                for (int k = 0; k < CarteZ; k++) for (int i = 0; i < CarteX; i++)
                    tirs[k * CarteX + i] = new RaycastCommand(c.racine.TransformPoint(new Vector3(X(i), Plafond, Z(k))), Vector3.down, filtre, Plafond + 40f);
                RaycastCommand.ScheduleBatch(tirs, chocs, 256).Complete();
                float bas = c.racine.position.y;
                for (int j = 0; j < n; j++)
                    brut[j] = chocs[j].collider != null ? chocs[j].point.y - bas : c.monde != null ? c.Sol(X(j % CarteX), Z(j / CarteX)) : 0f;
            }
            finally { tirs.Dispose(); chocs.Dispose(); }

            // un poteau ou un fil ne protège pas une case entière : une case seule bien au-dessus de presque toutes ses voisines est ramenée à leur niveau
            var h = new float[n];
            for (int k = 0; k < CarteZ; k++) for (int i = 0; i < CarteX; i++)
            {
                float ici = brut[k * CarteX + i], somme = 0f; int dessous = 0, voisines = 0;
                for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++)
                {
                    int x = i + a, z = k + b;
                    if ((a == 0 && b == 0) || x < 0 || z < 0 || x >= CarteX || z >= CarteZ) continue;
                    voisines++;
                    float v = brut[z * CarteX + x];
                    if (v < ici - 0.8f) { dessous++; somme += v; }
                }
                h[k * CarteX + i] = voisines == 8 && dessous >= 7 ? somme / dessous : ici;
            }
            Marquises(c, h);
            toits = h;

            if (CarteToits != null) Object.Destroy(CarteToits);
            CarteToits = new Texture2D(CarteX, CarteZ, TextureFormat.RFloat, false, true) { name = "Carte des toits", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            CarteToits.SetPixelData(h, 0);
            CarteToits.Apply(false, false);
        }

        static float X(int i) => -DemiX + (i + 0.5f) * 2f * DemiX / CarteX;
        static float Z(int k) => -DemiZ + (k + 0.5f) * 2f * DemiZ / CarteZ;

        /// Les stores de toile du jeu (« Marquise ») n'ont pas de collider : on les ajoute à la main, toile de 1,3 m inclinée de 20°.
        static void Marquises(RueContexte c, float[] h)
        {
            if (c.monde == null) return;
            foreach (MeshFilter f in c.monde.GetComponentsInChildren<MeshFilter>(false))
            {
                if (f.name != "Marquise" || f.sharedMesh == null) continue;
                Vector3 p = c.racine.InverseTransformPoint(f.transform.position);
                if (Mathf.Abs(p.x) > DemiX || Mathf.Abs(p.z) > DemiZ) continue;
                float demi = Mathf.Min(f.sharedMesh.bounds.extents.x, 10f) + 0.1f;
                Vector3 sens = c.racine.InverseTransformDirection(f.transform.forward), long_ = c.racine.InverseTransformDirection(f.transform.right);
                for (int k = 0; k < CarteZ; k++) for (int i = 0; i < CarteX; i++)
                {
                    float dx = X(i) - p.x, dz = Z(k) - p.z, u = dx * long_.x + dz * long_.z, v = dx * sens.x + dz * sens.z;
                    if (Mathf.Abs(u) > demi || v < -0.3f || v > 1.4f) continue;
                    int j = k * CarteX + i;
                    h[j] = Mathf.Max(h[j], p.y + 3.02f - 0.364f * Mathf.Clamp(v, 0f, 1.27f));
                }
            }
        }

        // ------------------------------------------------------------ vie
        public void Animer(RueContexte c)
        {
            if (c == null || c.racine == null) return;
            float force = Mathf.Clamp01(c.Force), pluie = Mathf.Clamp01(c.Pluie), dt = Mathf.Max(0f, c.Dt);
            bool visible = force > 0.01f && pluie > 0.01f;
            Part = visible ? force : 0f;
            if (!pret) { AnimerRepli(c, visible ? pluie * force : 0f); return; }

            temps += dt;
            proche = Mathf.MoveTowards(proche, c.Abri ? 0f : 1f, dt * 5f);
            if (!visible) { Montrer(false); camConnue = false; return; }
            Regler(c.Qualite);
            Montrer(true);

            // vitesse de la caméra : les traits s'inclinent quand on court ; un saut de caméra ne compte pas
            Vector3 ici = c.racine.TransformPoint(c.Camera);
            if (camConnue && dt > 1e-4f)
            {
                Vector3 v = (ici - camAvant) / dt;
                if (v.sqrMagnitude > 400f) v = Vector3.zero;
                vitesse = Vector3.Lerp(vitesse, v, 1f - Mathf.Exp(-10f * dt));
            }
            else if (!camConnue) vitesse = Vector3.zero;
            camAvant = ici; camConnue = true;

            Vector3 vent = c.racine.TransformDirection(RueContexte.Vent);
            // une légère respiration de l'averse
            float souffle = 1f + 0.08f * Mathf.Sin((float)(temps * 0.37 % 6.283185307));
            Shader.SetGlobalVector(IdTemps, new Vector4((float)(temps % Periode), Mathf.Clamp01(pluie * Densite * souffle), Tour(vent.x * temps), Tour(vent.z * temps)));
            Shader.SetGlobalVector(IdVent, new Vector4(vent.x, vent.y, vent.z, proche));
            Shader.SetGlobalVector(IdVue, new Vector4(vitesse.x * 0.6f, vitesse.y * 0.6f, vitesse.z * 0.6f, force));

            float rad = c.racine.eulerAngles.y * Mathf.Deg2Rad;
            Vector3 o = c.racine.position;
            Shader.SetGlobalVector(IdRepere, new Vector4(o.x, o.z, Mathf.Cos(rad), Mathf.Sin(rad)));
            bool carte = CarteToits != null;
            Shader.SetGlobalVector(IdBornes, carte ? new Vector4(-DemiX, -DemiZ, 0.5f / DemiX, 0.5f / DemiZ) : Vector4.zero);
            Shader.SetGlobalVector(IdTaille, new Vector4(CarteX, CarteZ, o.y, NbLumieres));
            Shader.SetGlobalTexture(IdToits, carte ? CarteToits : Texture2D.blackTexture);

            Lumieres(c, ici, dt);
            float nuit = Mathf.Clamp01(c.Nuit), amb = Mathf.Exp(Mathf.Lerp(Mathf.Log(AmbianceJour), Mathf.Log(AmbianceNuit), nuit));
            if (eclair != null && eclair.isActiveAndEnabled) amb += eclair.intensity * EclatEclair;
            Shader.SetGlobalVector(IdAmbiance, new Vector4(amb * 0.8f, amb * 0.9f, amb, 0f));
        }

        static float Tour(double v)
        {
            v %= TourVent;
            return (float)(v < 0.0 ? v + TourVent : v);
        }

        void Montrer(bool oui)
        {
            for (int i = 0; i < couches.Length; i++)
            {
                Couche k = couches[i];
                if (k == null || k.rendu == null) continue;
                bool v = oui && (i != 0 || proche > 0.01f);
                if (k.rendu.enabled != v) k.rendu.enabled = v;
            }
        }

        void Regler(int q)
        {
            q = Mathf.Clamp(q, 0, PartQualite.Length - 1);
            if (q == qualite) return;
            qualite = q;
            foreach (Couche k in couches)
            {
                int parQuad = k == couches[2] ? VoileCol * VoileRang * 6 : 6;
                k.maillage.SetSubMesh(0, new SubMeshDescriptor(0, Mathf.CeilToInt(k.quads * PartQualite[q]) * parQuad), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            }
        }

        // ------------------------------------------------------------ lumières
        void Lumieres(RueContexte c, Vector3 ici, float dt)
        {
            float t = (float)temps;
            if (cam == null || !cam.isActiveAndEnabled)
            {
                if (t >= prochainChoix) cam = Camera.main;
            }
            if (t >= prochainScan)
            {
                prochainScan = t + (t < 12f ? 2f : 15f);
                c.racine.GetComponentsInChildren(true, connues);
                // la lampe du joueur éclaire aussi les gouttes
                torches.Clear();
                if (cam != null) cam.transform.root.GetComponentsInChildren(true, torches);
                for (int i = 0; i < torches.Count; i++) if (!connues.Contains(torches[i])) connues.Add(torches[i]);
                if (eclair == null && Weather.I != null) { Transform e = Weather.I.transform.Find("Éclair"); if (e != null) eclair = e.GetComponent<Light>(); }
            }
            if (t >= prochainChoix) { prochainChoix = t + 0.2f; Choisir(ici); }

            for (int i = 0; i < NbLumieres; i++)
            {
                Light l = place[i];
                bool vit = l != null && l.isActiveAndEnabled;
                poids[i] = vit ? Mathf.MoveTowards(poids[i], garde[i] ? 1f : 0f, dt * 4f) : 0f;
                if (!vit || poids[i] <= 0f)
                {
                    if (!vit || !garde[i]) place[i] = null;
                    lumPos[i] = new Vector4(0f, -1000f, 0f, 1f); lumCoul[i] = Vector4.zero; lumDir[i] = Vector4.zero;
                    continue;
                }
                Transform tr = l.transform;
                Vector3 p = tr.position; float portee = Mathf.Max(0.5f, l.range);
                lumPos[i] = new Vector4(p.x, p.y, p.z, 1f / (portee * portee));
                // Light.intensity est en candelas, ce que HDRP envoie aussi à ses propres matières
                Color k = l.color.linear * (l.intensity * poids[i]);
                if (l.useColorTemperature) k *= Mathf.CorrelatedColorTemperatureToRGB(l.colorTemperature);
                if (l.type == LightType.Spot)
                {
                    Vector3 d = tr.forward;
                    float ext = Mathf.Cos(0.5f * l.spotAngle * Mathf.Deg2Rad), inte = Mathf.Cos(0.5f * Mathf.Min(l.innerSpotAngle, l.spotAngle) * Mathf.Deg2Rad), pente = 1f / Mathf.Max(inte - ext, 1e-3f);
                    lumDir[i] = new Vector4(d.x, d.y, d.z, pente);
                    lumCoul[i] = new Vector4(k.r, k.g, k.b, -ext * pente);
                }
                else { lumDir[i] = Vector4.zero; lumCoul[i] = new Vector4(k.r, k.g, k.b, 1f); }
            }
            Shader.SetGlobalVectorArray(IdPos, lumPos);
            Shader.SetGlobalVectorArray(IdCoul, lumCoul);
            Shader.SetGlobalVectorArray(IdDir, lumDir);
        }

        /// Garde les douze lumières qui éclairent le plus la pluie visible ; un changement se fait en fondu.
        void Choisir(Vector3 ici)
        {
            int n = 0;
            Vector3 face = cam != null ? cam.transform.forward : Vector3.zero;
            for (int i = 0; i < connues.Count; i++)
            {
                Light l = connues[i];
                if (l == null || !l.isActiveAndEnabled || l.intensity <= 0f || (l.type != LightType.Point && l.type != LightType.Spot)) continue;
                Vector3 d = l.transform.position - ici;
                float dist = d.magnitude;
                if (dist > PorteeLumieres + l.range) continue;
                float note = l.intensity * l.color.maxColorComponent * Mathf.Min(l.range, 15f) / (dist * dist + 12f);
                if (dist > l.range && Vector3.Dot(d, face) < -0.2f * dist) note *= 0.2f;
                for (int k = 0; k < NbLumieres; k++) if (place[k] == l) { note *= 1.4f; break; }
                if (n == NbLumieres && note <= notes[n - 1]) continue;
                int j = n < NbLumieres ? n++ : n - 1;
                while (j > 0 && notes[j - 1] < note) { notes[j] = notes[j - 1]; choix[j] = choix[j - 1]; j--; }
                notes[j] = note; choix[j] = l;
            }
            for (int k = 0; k < NbLumieres; k++)
            {
                garde[k] = false;
                if (place[k] == null) continue;
                for (int j = 0; j < n; j++) if (choix[j] == place[k]) { garde[k] = true; choix[j] = null; break; }
            }
            for (int j = 0; j < n; j++)
            {
                if (choix[j] == null) continue;
                for (int k = 0; k < NbLumieres; k++) if (place[k] == null) { place[k] = choix[j]; poids[k] = 0f; garde[k] = true; break; }
                choix[j] = null;
            }
        }

        // ------------------------------------------------------------ repli sans shader
        void Repli(RueContexte c)
        {
            Material m = Mats.Particles();
            if (m == null) return;
            Mats.ParticleTexture(m, Resources.Load<Texture2D>("Rue/PluieRue/trait"));
            var o = c.Vide("Pluie (repli)", Vector3.zero);
            repli = o.AddComponent<ParticleSystem>();
            repli.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            // graine fixe : rien n'est tiré dans le hasard du jeu
            repli.useAutoRandomSeed = false; repli.randomSeed = 404;
            var main = repli.main; main.loop = true; main.startLifetime = 1.4f; main.startSpeed = 0f; main.maxParticles = 6000;
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.014f); main.simulationSpace = ParticleSystemSimulationSpace.World; main.startColor = new Color(0.62f, 0.66f, 0.72f, 0.12f);
            Vector3 vent = c.racine.TransformDirection(RueContexte.Vent);
            var v = repli.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(vent.x - 0.1f, vent.x + 0.1f); v.y = new ParticleSystem.MinMaxCurve(-10f, -8f); v.z = new ParticleSystem.MinMaxCurve(vent.z - 0.1f, vent.z + 0.1f);
            var f = repli.shape; f.shapeType = ParticleSystemShapeType.Box; f.scale = new Vector3(26f, 1f, 26f);
            var e = repli.emission; e.rateOverTime = 0f;
            var col = repli.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.lifetimeLoss = 1f; col.quality = ParticleSystemCollisionQuality.Low;
            var r = o.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.03f; r.lengthScale = 1f; r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        }

        void AnimerRepli(RueContexte c, float pluie)
        {
            if (repli == null) { Part = 0f; return; }
            repli.transform.localPosition = c.Camera + Vector3.up * 9f;
            var e = repli.emission; e.rateOverTime = c.Abri ? 0f : 3500f * pluie;
            if (!repli.isPlaying) repli.Play();
        }

        public void Eteindre(RueContexte c)
        {
            Part = 0f; camConnue = false;
            Montrer(false);
            if (repli != null) repli.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            for (int i = 0; i < NbLumieres; i++) { place[i] = null; poids[i] = 0f; garde[i] = false; }
            prochainScan = prochainChoix = 0f;
        }
    }
}
