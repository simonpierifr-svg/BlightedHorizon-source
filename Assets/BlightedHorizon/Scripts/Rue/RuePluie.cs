using System;
using System.Diagnostics;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace BlightedHorizon
{
    /// <summary>
    /// Chef d'orchestre de la rue de Harlow sous la pluie : construit les éléments un par image, calcule leur contexte commun, les anime et les éteint.
    /// Purement visuel et sonore. Essais : -sans-rue (tout couper), BH_RUE_SANS="Reflets,PluieRue" (couper des éléments), BH_RUE_MESURE=1 (temps toutes les 60 images).
    /// </summary>
    [DefaultExecutionOrder(20000)]
    public sealed class RuePluie : MonoBehaviour
    {
        const float Loin = 90f, Pres = 60f;                         // fondu de proximité, en mètres du bord de la rue
        const float Allume = 0.02f, Eteint = 0.002f;                // hystérésis sur Force
        const float DureeMouille = 30f, DureeSeche = 180f;
        const float PeriodeTemps = 512f;                            // toutes les ondes des shaders bouclent sur cette durée (RueRides.hlsl)
        const int ImagesMesure = 60;

        public static RuePluie I { get; private set; }
        /// 0 ailleurs ou de jour, 1 la nuit dans la rue : DayNightCycle y éclaircit le ciel et la lune.
        public static float NuitRue { get; private set; }

        /// Tous les éléments sont construits.
        public bool Prete => rang >= elements.Length;
        /// La rue est visible en ce moment.
        public bool Active { get; private set; }
        public RueContexte Contexte => c;

        sealed class Element
        {
            public readonly string nom; public readonly Func<IElementRue> creer;
            public IElementRue objet; public bool vivant, allume; public long temps, pire;
            public Element(string nom, Func<IElementRue> creer) { this.nom = nom; this.creer = creer; }
        }

        readonly Element[] elements =
        {
            new Element("SolMouille", () => new SolMouille()), new Element("TrottoirsMouilles", () => new TrottoirsMouilles()), new Element("MobilierRue", () => new MobilierRue()),
            new Element("Gouttieres", () => new Gouttieres()), new Element("Reverberes", () => new Reverberes()), new Element("Neons", () => new Neons()),
            new Element("EcransGeants", () => new EcransGeants()), new Element("FenetresEclairees", () => new FenetresEclairees()), new Element("MursMouilles", () => new MursMouilles()),
            new Element("BrouillardEclaire", () => new BrouillardEclaire()), new Element("VapeurRue", () => new VapeurRue()), new Element("PluieRue", () => new PluieRue()),
            new Element("RidesFlaques", () => new RidesFlaques()), new Element("Eclaboussures", () => new Eclaboussures()), new Element("ImageCinema", () => new ImageCinema()),
            new Element("GouttesObjectif", () => new GouttesObjectif()), new Element("SonsPluie", () => new SonsPluie()), new Element("Reflets", () => new Reflets())
        };

        readonly RueContexte c = new RueContexte();
        static readonly int IdTemps = Shader.PropertyToID("_RueTemps"), IdForce = Shader.PropertyToID("_RuePluieForce");
        static bool quitte;
        string sans; int rang, attente, mesures; bool mesurer, demarre, sousTerre, voulu; float abriT, etat; Element pluie, sons; Camera cam;

        /// Appelé par WorldGenerator une fois l'île terminée. Ne crée rien si Harlow a gardé son ancien dessin, en style arcade ou sans affichage.
        public static void Creer(WorldGenerator monde, Transform parent)
        {
            if (!Application.isPlaying || Kenney.On || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sans-rue") >= 0) { Debug.Log("RUE coupée (-sans-rue)"); return; }
            if (!monde.PlanDe("harlow", out Vector3 p, out Quaternion r)) { Debug.Log("RUE absente : Harlow garde son ancien dessin"); return; }
            var o = new GameObject("Rue sous la pluie");
            o.transform.SetParent(parent, false);
            o.transform.SetPositionAndRotation(p, r);
            RuePluie rue = o.AddComponent<RuePluie>();
            rue.c.monde = monde; rue.c.racine = o.transform;
            I = rue; SolideRue.Vider();
            Debug.Log("RUE prête à construire en " + p.ToString("F1") + " lacet " + r.eulerAngles.y.ToString("0"));
            foreach (FacadeRue f in FacadeRue.Toutes)
                if (!monde.MurDebout(o.transform.TransformPoint(new Vector3(f.x, f.hauteur - 0.6f, f.z)), f.largeur * 0.4f)) Debug.Log("RUE façade en ruine : " + f.nom);
        }

        void Awake()
        {
            quitte = false;
            Application.quitting += Quitter;
            sans = "," + (Environment.GetEnvironmentVariable("BH_RUE_SANS") ?? "").Replace(" ", "") + ",";
            mesurer = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BH_RUE_MESURE"));
            foreach (Element e in elements) { if (e.nom == "PluieRue") pluie = e; else if (e.nom == "SonsPluie") sons = e; }
        }

        static void Quitter() => quitte = true;

        /// Le sol prend tout de suite l'humidité correspondant à la météo (captures).
        public void Mouiller() { c.Mouille = CibleMouille(Weather.I != null ? Weather.I.Rain : 0f); }

        static float CibleMouille(float pluie) => pluie > 0.02f ? Mathf.Clamp01(pluie * 1.7f) : 0f;

        void LateUpdate()
        {
            if (c.monde == null || DayNightCycle.Instance == null) return;
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            if (cam == null) return;
            Calculer(cam.transform.position);
            // deux images de répit après la génération, puis un élément par image
            if (!Prete) { if (++attente > 2) Construire(elements[rang++]); return; }

            // sous terre, les objets restent dans l'état où on les a laissés
            if (!sousTerre) voulu = voulu ? c.Force >= Eteint : c.Force > Allume;
            float conditions = Mathf.Max(c.Nuit, Mathf.Max(c.Pluie, c.Mouille));
            SolideRue.Suivre(cam, voulu, c.Nuit, c.Distance, c.Dt, Mathf.Abs(conditions - etat) > 0.25f);
            etat = conditions;

            if (Active ? c.Force < Eteint : c.Force > Allume)
            {
                Active = !Active;
                Debug.Log(Active ? "RUE allumée" : "RUE endormie");
                if (!Active) Dormir();
            }
            if (!Active) return;

            Shader.SetGlobalFloat(IdTemps, Mathf.Repeat(c.Temps, PeriodeTemps));
            Shader.SetGlobalFloat(IdForce, c.Pluie);
            if (GraphicsOptions.I != null) GouttesObjectif.Actif = GraphicsOptions.I.lensDrops;

            for (int i = 0; i < elements.Length; i++)
            {
                Element e = elements[i];
                if (!e.vivant) continue;
                e.allume = true;
                long t = Stopwatch.GetTimestamp();
                try { e.objet.Animer(c); }
                catch (Exception x) { Debug.LogError("RUE " + e.nom + " ABANDONNÉ (animer) " + x); Endormir(e); e.vivant = false; }
                t = Stopwatch.GetTimestamp() - t; e.temps += t; if (t > e.pire) e.pire = t;
            }
            // la pluie et le bruit de pluie du jeu s'effacent exactement de la part que la rue a prise
            Weather.FacteurPluie = pluie.vivant ? 1f - PluieRue.Part : 1f;
            Weather.FacteurSon = sons.vivant ? 1f - SonsPluie.Couverture : 1f;
            if (mesures >= 0 && ++mesures >= ImagesMesure) { Mesurer(); mesures = mesurer ? 0 : -1; }
        }

        void Calculer(Vector3 oeil)
        {
            c.Temps = Time.time; c.Dt = Time.deltaTime;
            c.Nuit = DayNightCycle.Instance.Night01;
            c.Pluie = Weather.I != null ? Mathf.Clamp01(Weather.I.Rain) : 0f;
            float but = CibleMouille(c.Pluie);
            if (!demarre) { demarre = true; c.Mouille = but; }
            c.Mouille = Mathf.MoveTowards(c.Mouille, but, c.Dt / (but > c.Mouille ? DureeMouille : DureeSeche));
            c.Qualite = GraphicsOptions.I != null ? GraphicsOptions.I.quality : 2;
            c.Camera = c.racine.InverseTransformPoint(oeil);
            float dx = Mathf.Max(0f, Mathf.Abs(c.Camera.x) - RueContexte.DemiLongueur), dz = Mathf.Max(0f, Mathf.Abs(c.Camera.z) - RueContexte.Facade), dy = Mathf.Max(0f, c.Camera.y - 30f);
            c.Distance = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
            sousTerre = Zones.Underground(oeil);
            float proche = sousTerre ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Loin, Pres, c.Distance));
            // 1 chaque nuit près de la rue, même par temps sec ; de jour, tant qu'il pleut ou que le sol n'a pas fini de sécher
            NuitRue = proche * c.Nuit;
            c.Force = proche * Mathf.Max(c.Nuit, Mathf.Max(c.Pluie, c.Mouille));
            abriT -= Time.unscaledDeltaTime;
            if (abriT <= 0f && proche > 0f) { abriT = 0.2f; c.Abri = GameManager.I != null && GameManager.I.world != null && GameManager.I.InShelter(oeil) || SousStore(c.Camera) || SousToit(oeil); }
            if (sousTerre) c.Abri = true;
        }

        // carte des toits de PluieRue, stores et auvent compris ; il faut aussi deux cases voisines : un poteau n'est pas un toit
        static bool SousStore(Vector3 p)
        {
            float h = p.y + 0.15f;
            if (PluieRue.HauteurToit(p.x, p.z, -999f) <= h) return false;
            int n = 0;
            for (int i = 0; i < 4; i++) if (PluieRue.HauteurToit(p.x + (i < 2 ? i - 0.5f : 0f), p.z + (i < 2 ? 0f : i - 2.5f), -999f) > h) n++;
            return n >= 2;
        }

        // deux rayons sur trois arrêtés : un câble ou une branche ne suffit pas à faire un toit
        static bool SousToit(Vector3 o)
        {
            int n = 0;
            for (int i = 0; i < 3; i++)
                if (Physics.Raycast(o + new Vector3((i - 1) * 0.45f, 0.1f, i == 1 ? 0.4f : -0.2f), Vector3.up, 24f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) n++;
            return n >= 2;
        }

        void Construire(Element e)
        {
            if (sans.IndexOf("," + e.nom + ",", StringComparison.OrdinalIgnoreCase) >= 0) { Debug.Log("RUE " + e.nom + " coupé (BH_RUE_SANS)"); return; }
            int avant = transform.childCount;
            long t = Stopwatch.GetTimestamp();
            try
            {
                e.objet = e.creer();
                e.objet.Construire(c);
                e.vivant = true;
                Debug.Log("RUE " + e.nom + " construit en " + Ms(Stopwatch.GetTimestamp() - t) + " ms");
                Endormir(e);    // état de départ connu : éteint jusqu'au premier Animer
            }
            catch (Exception x)
            {
                Debug.LogError("RUE " + e.nom + " ABANDONNÉ (construire) " + x);
                for (int i = transform.childCount - 1; i >= avant; i--) Destroy(transform.GetChild(i).gameObject);
            }
        }

        void Endormir(Element e)
        {
            e.allume = false;
            try { e.objet.Eteindre(c); }
            catch (Exception x) { Debug.LogError("RUE " + e.nom + " erreur en s'éteignant " + x); }
        }

        void Dormir()
        {
            Active = false;
            Weather.FacteurPluie = Weather.FacteurSon = 1f;
            Shader.SetGlobalFloat(IdForce, 0f);
            foreach (Element e in elements) if (e.vivant && e.allume) Endormir(e);
        }

        static string Ms(long ticks) => (ticks * 1000.0 / Stopwatch.Frequency).ToString("0.00");

        void Mesurer()
        {
            long total = 0; var s = new StringBuilder("RUE solides ").Append(SolideRue.Bilan()).Append(", abri ").Append(c.Abri).Append(", temps par image (moyenne / pire, ms) :");
            foreach (Element e in elements)
            {
                if (!e.vivant) continue;
                s.Append(' ').Append(e.nom).Append(' ').Append(Ms(e.temps / ImagesMesure)).Append('/').Append(Ms(e.pire)).Append(" ;");
                total += e.temps; e.temps = e.pire = 0;
            }
            Debug.Log(s.Append(" total ").Append(Ms(total / ImagesMesure)).ToString());
        }

        void OnDestroy()
        {
            Application.quitting -= Quitter;
            if (I == this) { I = null; NuitRue = 0f; SolideRue.Vider(); }
            if (!quitte) Dormir();
        }
    }
}
