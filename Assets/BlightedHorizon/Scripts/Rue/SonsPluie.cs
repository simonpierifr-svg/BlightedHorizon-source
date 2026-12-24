using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>Le son de Harlow : lit de pluie et vent autour du joueur, et sources placées dans la rue (stores, descentes, avaloirs, enseignes, feux).
    /// Une réserve de 8 sources sert les points les plus proches ; tout suit le volume « ambiance » du joueur.</summary>
    public sealed class SonsPluie : IElementRue
    {
        // ------------------------------------------------------------ réglages
        const int MaxSources = 8, MaxParSon = 3;
        /// Volumes des deux nappes. La pluie du jeu est à 0,9 : le lit reste dessous pour laisser passer les pas et les râles.
        const float VolumeLit = 0.72f, VolumeVent = 0.24f;
        /// Distance (m) au bord de la rue où les nappes s'effacent au profit de la pluie du jeu.
        const float PresencePleine = 4f, PresenceNulle = 40f;
        /// Sous un store : à peine voilé. Dans un bâtiment : étouffé.
        const float CoupureLibre = 22000f, CoupureStore = 7000f, CoupureDedans = 950f, GainStore = 0.8f, GainDedans = 0.5f;
        /// Période du choix des sources, durée de fondu, avance d'une source déjà en route.
        const float PeriodeChoix = 0.4f, Fondu = 0.9f, Avance = 0.15f;
        /// Priorités de voix (128 = sons du jeu, plus haut = cède sa place en premier).
        const int PrioriteNappe = 150, PrioriteSource = 200;
        /// Lampes suspendues abîmées, mêmes places que Reverberes.Portees : celle qui agonise, celle qui grésille.
        static readonly Vector3 LampeMourante = new Vector3(-20f, 6f, 0f), LampeGresille = new Vector3(61f, 6f, 0f);

        static readonly float[] Avaloirs = { -60f, -37f, -12f, 12f, 37f, 60f };
        static readonly string[] AvecStore = { "cafe", "hotel", "epicerie", "boulangerie", "pharmacie" };

        // ------------------------------------------------------------ état
        enum Son { Tole, Store, Gouttiere, Avaloir, Gouttes, Neon, Lampe, Feu }
        static readonly string[] Fichiers = { "pluie_tole", "pluie_store", "gouttiere", "avaloir", "gouttes", "neon", "lampe_mourante", "feu_pluie" };

        sealed class Point { public Son son; public Vector3 place; public float volume, portee, ton, depart; public bool voulu, pris; public SolideRue objet; }
        sealed class Voie { public AudioSource source; public Point point; public float fondu; }

        readonly List<Point> points = new List<Point>();
        readonly Voie[] voies = new Voie[MaxSources];
        readonly AudioClip[] clips = new AudioClip[Fichiers.Length];
        readonly int[] parSon = new int[Fichiers.Length];
        AudioSource lit, vent; AudioLowPassFilter filtreLit, filtreVent;
        float prochainChoix, coupure = CoupureLibre, abri = 1f; bool dedans, eveille;

        static AudioSource litCourant; static float couverture; static int derniereImage;

        /// <summary>Part de la pluie du jeu (Weather) à retirer parce que le lit de la rue la remplace, 0 à 1. Vaut 0 dès que la rue dort.</summary>
        public static float Couverture => litCourant != null && Time.frameCount - derniereImage < 4 ? couverture : 0f;

        // ------------------------------------------------------------ construction
        public void Construire(RueContexte c)
        {
            litCourant = null; couverture = 0f;
            if (c == null || c.racine == null || c.monde == null) return;
            for (int i = 0; i < clips.Length; i++) clips[i] = Resources.Load<AudioClip>("Rue/SonsPluie/" + Fichiers[i]);
            Transform g = c.Vide("Sons de la rue", Vector3.zero).transform;
            lit = Nappe(c, g, "pluie_goudron", out filtreLit); vent = Nappe(c, g, "vent_rue", out filtreVent);
            litCourant = lit;

            foreach (FacadeRue f in FacadeRue.Toutes)
            {
                float v = f.Vers;
                if (Dans(AvecStore, f.nom)) { Ajoute(c, Son.Store, f.x, 2.9f, f.z + v * 1.1f, 0.55f, 11f); Ajoute(c, Son.Gouttes, f.x + f.largeur * 0.36f, 0.3f, f.z + v * 1.9f, 0.7f, 12f); }
            }
            // là où les autres éléments ont vraiment posé leurs objets
            foreach (Vector3 p in Neons.Points) Ajoute(c, Son.Neon, p.x, p.y - c.Sol(p.x, p.z), p.z, 0.4f, 9f);
            foreach (Vector3 p in Gouttieres.Pieds) Ajoute(c, Son.Gouttiere, p.x, p.y + 0.3f - c.Sol(p.x, p.z), p.z, 0.5f, 8.5f);
            Ajoute(c, Son.Tole, 46f, 3.3f, 5.6f, 0.6f, 14f);            // auvent du cinéma
            Ajoute(c, Son.Tole, -46f, 5.2f, -7.4f, 0.6f, 15f);          // garage en tôle
            for (int i = 0; i < Avaloirs.Length; i++) Ajoute(c, Son.Avaloir, Avaloirs[i], 0f, (i & 1) == 0 ? 3.45f : -3.45f, 0.55f, 10f);
            foreach (MobilierRue.Feu f in MobilierRue.Feux)
            {
                int n = points.Count; Ajoute(c, Son.Feu, f.place.x, f.place.y - 0.4f - c.Sol(f.place.x, f.place.z), f.place.z, f.epave ? 0.95f : 0.6f, f.epave ? 26f : 15f);
                if (points.Count > n) points[n].objet = f.objet;
            }
            Ajoute(c, Son.Lampe, LampeMourante.x, LampeMourante.y, LampeMourante.z, 0.6f, 13f);
            Ajoute(c, Son.Neon, LampeGresille.x, LampeGresille.y, LampeGresille.z, 0.5f, 12f);
            if (points.Count == 0) return;

            // une seule courbe d'atténuation : franche près de la source, nulle au bout de la portée
            var courbe = new AnimationCurve();
            for (int i = 0; i <= 8; i++) { float x = i / 8f, k = 1f - x; courbe.AddKey(new Keyframe(x, k * k, -2f * k, -2f * k)); }
            for (int i = 0; i < MaxSources; i++)
            {
                AudioSource s = c.Vide("Source " + i, Vector3.zero, 0f, g).AddComponent<AudioSource>();
                s.playOnAwake = false; s.loop = true; s.volume = 0f; s.spatialBlend = 1f; s.dopplerLevel = 0f; s.priority = PrioriteSource; s.spread = 25f;
                s.rolloffMode = AudioRolloffMode.Custom; s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, courbe);
                voies[i] = new Voie { source = s };
            }
        }

        static bool Dans(string[] t, string nom) => System.Array.IndexOf(t, nom) >= 0;

        void Ajoute(RueContexte c, Son son, float x, float y, float z, float volume, float portee)
        {
            if (clips[(int)son] == null) return;
            // hauteur et départ propres à chaque point : deux gouttières voisines ne battent pas ensemble
            float h = Mathf.Repeat(points.Count * 0.618034f + 0.21f, 1f), ecart = son == Son.Neon || son == Son.Lampe ? 0.02f : 0.09f;
            points.Add(new Point { son = son, place = new Vector3(x, c.Sol(x, z) + y, z), volume = volume, portee = portee, ton = 1f + (h * 2f - 1f) * ecart, depart = Mathf.Repeat(h * 7.31f, 1f) });
        }

        static AudioSource Nappe(RueContexte c, Transform g, string nom, out AudioLowPassFilter filtre)
        {
            filtre = null;
            var clip = Resources.Load<AudioClip>("Rue/SonsPluie/" + nom);
            if (clip == null) return null;
            GameObject o = c.Vide("Nappe " + nom, Vector3.zero, 0f, g);
            AudioSource s = o.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = true; s.clip = clip; s.volume = 0f; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.priority = PrioriteNappe;
            filtre = o.AddComponent<AudioLowPassFilter>(); filtre.cutoffFrequency = CoupureLibre; filtre.enabled = false;
            return s;
        }

        // ------------------------------------------------------------ chaque image
        public void Animer(RueContexte c)
        {
            if (c == null || GameAudio.I == null) return;
            float ambiance = GameAudio.I.AmbienceGain, dt = c.Dt;
            if (!eveille) { eveille = true; prochainChoix = 0f; Lance(lit, 0.13f); Lance(vent, 0.57f); }

            prochainChoix -= dt;
            if (prochainChoix <= 0f) { prochainChoix = PeriodeChoix; dedans = Dedans(c.Camera); Choisir(c); }

            // abri : store ou auvent = léger voile, bâtiment = pluie étouffée dehors
            float t = 1f - Mathf.Exp(-3.5f * dt);
            abri = Mathf.Lerp(abri, !c.Abri ? 1f : dedans ? GainDedans : GainStore, t);
            coupure = Mathf.Lerp(coupure, !c.Abri ? CoupureLibre : dedans ? CoupureDedans : CoupureStore, t);
            Filtre(filtreLit); Filtre(filtreVent);

            float presence = Mathf.Clamp01(c.Force) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PresencePleine, PresenceNulle, c.Distance)));
            if (c.Camera.y < -8f) presence = 0f; // tunnels sous la ville
            // croisement à puissance égale avec la pluie du jeu, dont Couverture dit combien retirer
            float angle = presence * Mathf.PI * 0.5f;
            if (lit != null) lit.volume = VolumeLit * Mathf.Sin(angle) * Mathf.Pow(Mathf.Clamp01(c.Pluie), 0.8f) * abri * ambiance;
            couverture = 1f - Mathf.Cos(angle); derniereImage = Time.frameCount;
            if (vent != null) vent.volume = VolumeVent * presence * (0.4f + 0.6f * Mathf.Max(c.Pluie, 0.4f * c.Nuit)) * abri * ambiance;

            for (int i = 0; i < voies.Length; i++) if (voies[i] != null && voies[i].source != null) Suivre(c, voies[i], ambiance * presence, dt);
        }

        static void Lance(AudioSource s, float part)
        {
            if (s == null || s.clip == null) return;
            s.Play(); s.timeSamples = (int)(part * (s.clip.samples - 1));
        }

        void Filtre(AudioLowPassFilter f)
        {
            if (f == null) return;
            bool utile = coupure < CoupureLibre * 0.95f;
            if (f.enabled != utile) f.enabled = utile;
            if (utile) f.cutoffFrequency = coupure;
        }

        void Suivre(RueContexte c, Voie v, float gain, float dt)
        {
            if (v.point != null && !v.point.voulu)
            {
                v.fondu -= dt / Fondu;
                if (v.fondu <= 0f) { v.source.Stop(); v.point.pris = false; v.point = null; }
            }
            if (v.point == null)
            {
                Point p = null;
                for (int i = 0; i < points.Count && p == null; i++) if (points[i].voulu && !points[i].pris) p = points[i];
                if (p == null) return;
                p.pris = true; v.point = p; v.fondu = 0f;
                AudioSource s = v.source;
                s.transform.localPosition = p.place; s.clip = clips[(int)p.son]; s.pitch = p.ton; s.minDistance = 1f; s.maxDistance = p.portee; s.volume = 0f;
                Lance(s, p.depart);
            }
            if (v.point.voulu) v.fondu = Mathf.Min(1f, v.fondu + dt / Fondu);
            // dedans, seul ce qui est tout près traverse encore la porte ou la vitre
            float loin = Mathf.InverseLerp(4f, 9f, (c.Camera - v.point.place).magnitude);
            float volume = v.point.volume * Mathf.Max(0f, v.fondu) * Gain(c, v.point.son) * Mathf.Lerp(1f, abri, dedans ? 1f : loin) * gain;
            if (v.point.objet != null) volume *= v.point.objet.Presence;
            if (v.point.son == Son.Lampe) volume *= Agonie(c.Temps);
            v.source.volume = Mathf.Clamp01(volume);
        }

        /// Ce qui fait vivre chaque famille : la pluie, l'eau qui reste, ou la nuit.
        static float Gain(RueContexte c, Son s)
        {
            float pluie = Mathf.Clamp01(c.Pluie), eau = Mathf.Clamp01(c.Mouille), nuit = Mathf.Clamp01(c.Nuit);
            switch (s)
            {
                case Son.Tole: case Son.Store: return Mathf.Pow(pluie, 0.8f);
                case Son.Gouttiere: return Mathf.Max(Mathf.Sqrt(pluie) * eau, 0.35f * eau * eau);
                case Son.Avaloir: return Mathf.Max(Mathf.Sqrt(pluie) * eau, 0.5f * eau * eau);
                case Son.Gouttes: return Mathf.Sqrt(eau) * (1f - 0.65f * pluie);
                case Son.Neon: case Son.Lampe: return nuit;
                default: return 1f;
            }
        }

        // ------------------------------------------------------------ choix des sources
        /// Les 8 points les plus proches (rapportés à leur portée), 3 au plus d'une même famille.
        void Choisir(RueContexte c)
        {
            for (int i = 0; i < parSon.Length; i++) parSon[i] = 0;
            for (int i = 0; i < points.Count; i++) points[i].voulu = false;
            for (int n = 0; n < MaxSources; n++)
            {
                Point mieux = null; float note = 1f;
                for (int i = 0; i < points.Count; i++)
                {
                    Point p = points[i];
                    if (p.voulu || parSon[(int)p.son] >= MaxParSon || Gain(c, p.son) < 0.02f || (p.objet != null && !p.objet.Visible)) continue;
                    float d = (c.Camera - p.place).magnitude / p.portee - (p.pris ? Avance : 0f);
                    if (d < note) { note = d; mieux = p; }
                }
                if (mieux == null) break;
                mieux.voulu = true; parSon[(int)mieux.son]++;
            }
        }

        /// La caméra est derrière la ligne d'une façade, dans l'emprise du bâtiment.
        static bool Dedans(Vector3 p)
        {
            FacadeRue[] t = FacadeRue.Toutes;
            for (int i = 0; i < t.Length; i++) if (Mathf.Abs(p.x - t[i].x) < t[i].largeur * 0.5f && (p.z - t[i].z) * t[i].Vers < 0f) return true;
            return false;
        }

        /// Copie du rythme de Reverberes.Agonie : le ballast grésille quand la lampe éclaire et se tait avec elle.
        static float Agonie(float temps)
        {
            float cycle = Mathf.Floor(temps / 9f), t = temps - cycle * 9f, grain = Hasard(Mathf.Floor(temps * 11f)), tient = 3.6f + 1.8f * Hasard(cycle + 0.37f);
            if (t < tient) return grain > 0.94f ? 0.45f : 0.8f;
            if (t < tient + 1.1f) return grain > 0.5f ? 1f : 0.05f;
            if (t < 7.6f) return grain > 0.93f ? 0.5f : 0f;
            return Mathf.Lerp(0.2f, 0.8f, (t - 7.6f) / 1.4f) * (grain > 0.8f ? 0.5f : 1f);
        }

        static float Hasard(float n) { float s = Mathf.Sin(n * 12.9898f) * 43758.547f; return s - Mathf.Floor(s); }

        // ------------------------------------------------------------ repos
        public void Eteindre(RueContexte c)
        {
            eveille = false; couverture = 0f; coupure = CoupureLibre; abri = 1f;
            if (lit != null) { lit.Stop(); lit.volume = 0f; }
            if (vent != null) { vent.Stop(); vent.volume = 0f; }
            for (int i = 0; i < voies.Length; i++)
            {
                Voie v = voies[i]; if (v == null) continue;
                if (v.source != null) { v.source.Stop(); v.source.volume = 0f; }
                if (v.point != null) { v.point.pris = false; v.point = null; }
                v.fondu = 0f;
            }
        }
    }
}
