using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>Toutes les valeurs d'image de la rue. Resources/Rue/ImageCinema/ReglagesRue s'il existe, sinon celles-ci.
    /// Essais sans recompiler : BH_RUE="expo=4.2,halo=0.3,ombres=0.95;1;1.03;0" (sans effet si la variable n'existe pas).</summary>
    public class ReglagesRue : ScriptableObject
    {
        [Header("Exposition (EV100, avant la compensation générale du jeu)")]
        [Tooltip("Milieu de la plage : plus haut = plus sombre")]
        public float expo = 2.9f;
        [Tooltip("L'œil s'adapte de expo - marge à expo + marge")]
        public float marge = 0.75f;
        [Tooltip("EV rendus à l'œil dans les bâtiments qui bordent la rue")]
        public float interieur = 2.5f;

        [Header("Ciel de nuit au-dessus de la rue")]
        [Tooltip("Éclairement du ciel (lux) : à 0,06 comme ailleurs, tout ce qui est loin des lampes disparaît à cette exposition")]
        public float ciel = 2.5f;
        [Tooltip("La lune du jeu est multipliée par cette valeur")]
        public float lune = 10f;

        [Header("Halo")]
        public float halo = 0.3f;
        [Tooltip("En dessous de cette valeur (affichage), aucune surface ne bave : pas de voile laiteux")]
        public float haloSeuil = 1f;
        public float haloLargeur = 0.72f;

        [Header("Étalonnage")]
        public float contraste = 8f;
        public float saturation = 8f;
        public float temperature = 0f;
        public float teinte = 0f;
        [Tooltip("Noirs relevés (lumière ajoutée, linéaire) : aucun noir bouché")]
        public float noirs = 0.015f;
        [Tooltip("Ouvre les demi-teintes sans toucher aux hautes lumières")]
        public float demiTeintes = 0.1f;
        public Vector4 noirsTeinte = new Vector4(0.99f, 1f, 1.005f, 0f);
        public Vector4 ombres = new Vector4(0.95f, 1f, 1.03f, 0f);
        public Vector4 hautes = new Vector4(1.03f, 1f, 0.95f, 0f);

        [Header("Objectif")]
        public float vignettage = 0.22f;
        public float grain = 0.16f;
        public float grainReponse = 0.8f;
        public float aberration = 0.03f;

        [Header("Pluie de jour (rien par temps clair)")]
        public float jourSaturation = -8f;
        public float jourTemperature = -4f;

        [Header("Étendue")]
        [Tooltip("Largeur du fondu autour de la rue (m)")]
        public float fondu = 12f;

        private static ReglagesRue valeurs;

        public static ReglagesRue Valeurs
        {
            get
            {
                if (valeurs == null)
                {
                    valeurs = Resources.Load<ReglagesRue>("Rue/ImageCinema/ReglagesRue");
                    valeurs = valeurs != null ? Instantiate(valeurs) : CreateInstance<ReglagesRue>();
                    Essai(valeurs);
                }
                return valeurs;
            }
        }

        private static void Essai(ReglagesRue r)
        {
            string texte = Environment.GetEnvironmentVariable("BH_RUE");
            if (string.IsNullOrEmpty(texte)) return;
            foreach (string bout in texte.Split(','))
            {
                string[] kv = bout.Split('=');
                System.Reflection.FieldInfo f = kv.Length == 2 ? typeof(ReglagesRue).GetField(kv[0].Trim()) : null;
                if (f == null) continue;
                string[] n = kv[1].Split(';');
                if (f.FieldType == typeof(float) && Lire(n[0], out float v)) f.SetValue(r, v);
                else if (f.FieldType == typeof(Vector4) && n.Length == 4 && Lire(n[0], out float x) && Lire(n[1], out float y) && Lire(n[2], out float z) && Lire(n[3], out float w))
                    f.SetValue(r, new Vector4(x, y, z, w));
            }
        }

        private static bool Lire(string s, out float v) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
    }

    /// <summary>L'image de la rue, la nuit : exposition tenue, halo à seuil, noirs relevés, ombres froides, hautes lumières chaudes.
    /// Exposition automatique BORNÉE, pas fixe : le mode automatique du jeu reste en place, seules ses limites se resserrent.
    /// Un changement de mode ne se fond pas (il saute dès le bord), des limites si ; et l'œil garde un peu de vie entre deux lampes.
    /// Le volume est global et son poids suit la distance à la rue, comme InteriorAmbience : un volume local demande un collider,
    /// que les tirs rencontreraient.</summary>
    public sealed class ImageCinema : IElementRue
    {
        // au-dessus des réglages graphiques (50), sous les intérieurs (55) et le flou des menus (60)
        const float Priorite = 52f;
        // boîte de plein effet, en coordonnées du plan : la rue et le bas de la place de la mairie
        static readonly Vector3 boiteMin = new Vector3(-RueContexte.DemiLongueur, -3f, -RueContexte.Facade);
        static readonly Vector3 boiteMax = new Vector3(RueContexte.DemiLongueur, 24f, 14f);
        // secondes pour que l'œil s'ouvre en entrant dans un bâtiment
        const float DureeInterieur = 1.5f;

        Volume nuit, jour;
        Exposure expo;
        ReglagesRue r;
        float dedans;

        public void Construire(RueContexte c)
        {
            // le style arcade a sa propre image
            if (Kenney.On || c == null || c.racine == null || nuit != null) return;
            r = ReglagesRue.Valeurs;

            nuit = Creer(c, "Image de la rue (nuit)");
            VolumeProfile p = nuit.sharedProfile;

            expo = p.Add<Exposure>();
            expo.limitMin.Override(r.expo - r.marge);
            expo.limitMax.Override(r.expo + r.marge);

            Bloom halo = p.Add<Bloom>();
            halo.intensity.Override(r.halo);
            halo.threshold.Override(r.haloSeuil);
            halo.scatter.Override(r.haloLargeur);

            // postExposure n'est volontairement pas repris : il porte la luminosité choisie par le joueur.
            // L'ACES du jeu est gardé : changer de courbe ne se fond pas et ferait un saut au bord de la rue.
            ColorAdjustments couleur = p.Add<ColorAdjustments>();
            couleur.contrast.Override(r.contraste);
            couleur.saturation.Override(r.saturation);
            WhiteBalance blanc = p.Add<WhiteBalance>();
            blanc.temperature.Override(r.temperature);
            blanc.tint.Override(r.teinte);

            LiftGammaGain noirs = p.Add<LiftGammaGain>();
            Vector4 bas = r.noirsTeinte;
            bas.w += r.noirs;
            noirs.lift.Override(bas);
            noirs.gamma.Override(new Vector4(1f, 1f, 1f, r.demiTeintes));
            ShadowsMidtonesHighlights tons = p.Add<ShadowsMidtonesHighlights>();
            tons.shadows.Override(r.ombres);
            tons.highlights.Override(r.hautes);

            Vignette bord = p.Add<Vignette>();
            bord.intensity.Override(r.vignettage);
            bord.smoothness.Override(0.45f);
            FilmGrain grain = p.Add<FilmGrain>();
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(r.grain);
            grain.response.Override(r.grainReponse);
            if (r.aberration > 0f) p.Add<ChromaticAberration>().intensity.Override(r.aberration);

            // pluie de jour : l'exposition et la courbe du jeu restent, les couleurs se refroidissent à peine
            jour = Creer(c, "Image de la rue (pluie de jour)");
            jour.sharedProfile.Add<ColorAdjustments>().saturation.Override(r.jourSaturation);
            jour.sharedProfile.Add<WhiteBalance>().temperature.Override(r.jourTemperature);
        }

        static Volume Creer(RueContexte c, string nom)
        {
            Volume v = c.Vide(nom, Vector3.zero).AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = Priorite;
            v.weight = 0f;
            v.enabled = false;
            VolumeProfile p = ScriptableObject.CreateInstance<VolumeProfile>();
            p.name = nom;
            v.sharedProfile = p;
            return v;
        }

        public void Animer(RueContexte c)
        {
            if (nuit == null || jour == null) return;
            // Force compte aussi : sans les lampes, une exposition serrée ne montrerait que du noir
            float place = Place(c.Camera) * Mathf.Clamp01(c.Force);
            float n = Mathf.Clamp01(c.Nuit);
            Poser(nuit, place * n);
            Poser(jour, place * (1f - n) * Mathf.Clamp01(Mathf.Max(c.Pluie, c.Mouille)));

            // sous un toit ET derrière les façades : un store ou un auvent ne compte pas
            bool piece = c.Abri && Mathf.Abs(c.Camera.z) > RueContexte.Facade;
            dedans = Mathf.MoveTowards(dedans, piece ? 1f : 0f, c.Dt / DureeInterieur);
            expo.limitMin.value = r.expo - r.marge - r.interieur * dedans;
        }

        // 1 dans la boîte, fondu doux jusqu'à 0 à « fondu » mètres
        float Place(Vector3 p)
        {
            float dx = Mathf.Max(0f, Mathf.Max(boiteMin.x - p.x, p.x - boiteMax.x));
            float dy = Mathf.Max(0f, Mathf.Max(boiteMin.y - p.y, p.y - boiteMax.y));
            float dz = Mathf.Max(0f, Mathf.Max(boiteMin.z - p.z, p.z - boiteMax.z));
            float t = 1f - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy + dz * dz) / Mathf.Max(0.1f, r.fondu));
            return t * t * (3f - 2f * t);
        }

        static void Poser(Volume v, float poids)
        {
            v.weight = poids;
            bool actif = poids > 0.001f;
            if (v.enabled != actif) v.enabled = actif;
        }

        public void Eteindre(RueContexte c)
        {
            if (nuit != null) Poser(nuit, 0f);
            if (jour != null) Poser(jour, 0f);
            dedans = 0f;
        }
    }
}
