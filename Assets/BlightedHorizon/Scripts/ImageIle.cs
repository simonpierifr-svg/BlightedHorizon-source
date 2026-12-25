using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>L'image de la rue de Harlow, étendue au reste de l'île : la nuit, exposition tenue (plus de sol brûlé sous un lampadaire),
    /// noirs relevés, halo à seuil ; sous la pluie, une brume qui prend la couleur des lampes. Les volumes de la rue (52) passent devant.</summary>
    public sealed class ImageIle : MonoBehaviour
    {
        const float Priorite = 51f, DureeInterieur = 1.5f;
        /// Part du ciel et de la lune de Harlow rendue au reste de l'île : un peu plus sombre qu'en ville, les lampes gardent leur importance.
        const float PartCiel = 0.4f, PartLune = 0.18f;
        /// Par nuit sèche, aucun sol mouillé ne renvoie la lumière : ciel et lune comptent davantage, sinon tout disparaît loin des lampes.
        const float CielSec = 0.75f, LuneSec = 0.42f;
        /// Libre parcours de la brume de pluie (m) : plus clair qu'en ville, on doit voir venir de loin.
        const float Parcours = 150f;

        /// 0 le jour ou sous terre ; DayNightCycle en tire l'éclairement du ciel et de la lune.
        public static float Nuit { get; private set; }
        public static float Lune { get; private set; }

        WorldGenerator monde;
        Volume nuit, jour, brume;
        Exposure expo;
        Fog air;
        ReglagesRue r;
        float dedans, mouille, abriT, sol;
        bool abri, sousTerre;

        public static void Creer(WorldGenerator w, Transform parent)
        {
            Nuit = Lune = 0f;
            if (Kenney.On || w == null) return;
            var o = new GameObject("Image de l'île"); o.transform.SetParent(parent, false);
            var i = o.AddComponent<ImageIle>(); i.monde = w; i.Construire();
        }

        void Construire()
        {
            r = ReglagesRue.Valeurs;
            nuit = Faire("Image de l'île (nuit)"); VolumeProfile p = nuit.sharedProfile;
            expo = p.Add<Exposure>(); expo.limitMin.Override(r.expo - r.marge); expo.limitMax.Override(r.expo + r.marge);
            Bloom halo = p.Add<Bloom>(); halo.intensity.Override(r.halo); halo.threshold.Override(r.haloSeuil); halo.scatter.Override(r.haloLargeur);
            ColorAdjustments couleur = p.Add<ColorAdjustments>(); couleur.contrast.Override(r.contraste + 6f); couleur.saturation.Override(r.saturation * 0.5f);
            LiftGammaGain noirs = p.Add<LiftGammaGain>(); Vector4 bas = r.noirsTeinte; bas.w += r.noirs * 0.6f;
            noirs.lift.Override(bas); noirs.gamma.Override(new Vector4(1f, 1f, 1f, r.demiTeintes));
            ShadowsMidtonesHighlights tons = p.Add<ShadowsMidtonesHighlights>(); tons.shadows.Override(r.ombres); tons.highlights.Override(r.hautes);
            Vignette bord = p.Add<Vignette>(); bord.intensity.Override(r.vignettage); bord.smoothness.Override(0.45f);
            FilmGrain grain = p.Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(r.grain); grain.response.Override(r.grainReponse);

            jour = Faire("Image de l'île (pluie de jour)");
            jour.sharedProfile.Add<ColorAdjustments>().saturation.Override(r.jourSaturation);
            jour.sharedProfile.Add<WhiteBalance>().temperature.Override(r.jourTemperature);

            brume = Faire("Brume de l'île (pluie de nuit)"); air = brume.sharedProfile.Add<Fog>();
            // ni « enabled » ni « quality » : ils appartiennent aux options graphiques du joueur
            air.albedo.Override(new Color(0.8f, 0.86f, 0.92f)); air.tint.Override(new Color(4.6f, 3.6f, 2.6f)); air.anisotropy.Override(0.35f);
            air.globalLightProbeDimmer.Override(0.4f); air.meanFreePath.Override(Parcours); air.baseHeight.Override(6f); air.maximumHeight.Override(61f);
        }

        Volume Faire(string nom)
        {
            var o = new GameObject(nom); o.transform.SetParent(transform, false);
            Volume v = o.AddComponent<Volume>(); v.isGlobal = true; v.priority = Priorite; v.weight = 0f; v.enabled = false;
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); p.name = nom; v.sharedProfile = p; return v;
        }

        void LateUpdate()
        {
            Camera cam = Camera.main; DayNightCycle cy = DayNightCycle.Instance;
            if (cam == null || cy == null || nuit == null) return;
            Vector3 k = cam.transform.position;
            abriT -= Time.unscaledDeltaTime;
            if (abriT <= 0f)
            {
                abriT = 0.25f; sousTerre = Zones.Underground(k);
                abri = sousTerre || GameManager.I != null && GameManager.I.InShelter(k);
            }
            float n = sousTerre ? 0f : cy.Night01, pluie = Weather.I != null ? Mathf.Clamp01(Weather.I.Rain / 0.6f) : 0f;
            mouille = Mathf.MoveTowards(mouille, pluie, Time.deltaTime / (pluie > mouille ? 20f : 120f));
            Nuit = n * Mathf.Lerp(CielSec, PartCiel, mouille); Lune = n * Mathf.Lerp(LuneSec, PartLune, mouille);
            Poser(nuit, n); Poser(jour, sousTerre ? 0f : (1f - n) * mouille); Poser(brume, n * mouille);
            dedans = Mathf.MoveTowards(dedans, abri ? 1f : 0f, Time.deltaTime / DureeInterieur);
            expo.limitMin.value = r.expo - r.marge - 0.4f - r.interieur * dedans;
            // la nappe suit le relief sans à-coups : dense près du sol où l'on se trouve
            float s = Mathf.Max(0f, monde.HeightAt(k.x, k.z)); sol = Mathf.Abs(s - sol) > 40f ? s : Mathf.Lerp(sol, s, Time.deltaTime);
            air.baseHeight.value = sol + 6f; air.maximumHeight.value = sol + 61f;
        }

        static void Poser(Volume v, float poids)
        {
            v.weight = poids; bool actif = poids > 0.001f; if (v.enabled != actif) v.enabled = actif;
        }

        void OnDestroy() { Nuit = Lune = 0f; }
    }
}
