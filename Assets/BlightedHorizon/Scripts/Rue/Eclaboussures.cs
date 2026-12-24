using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
    /// <summary>
    /// Impacts de pluie autour de la caméra : couronnes, gouttelettes qui rejaillissent, brume de rebond au ras du sol,
    /// jets au pied des descentes de gouttière et gerbes sous les pas du joueur. Les points d'impact viennent de rayons tirés
    /// du ciel (donc rien sous un toit), gardés dans un tampon ; chaque particule est teintée par les lumières proches.
    /// </summary>
    public sealed class Eclaboussures : IElementRue
    {
        // ---- réglages
        const float Rayon = 14f, RayonGouttes = 6.5f, PresMin = 0.45f;
        const int MaxCouronnes = 330, MaxGouttes = 270, MaxBrume = 60;          // 660 vivantes au plus
        const float CouronnesParSeconde = 750f, BrumeParSeconde = 24f, JetsParSeconde = 9f;
        const float VieImpact = 2.5f;                                            // durée de validité d'un point d'impact, s
        const float PiedCase = 0.13f;                                            // hauteur du sol dans une case de la planche
        const float Decolle = 0.025f;                                            // passe au-dessus des nappes mouillées posées sur le sol
        const float Albedo = 0.18f, PlafondNits = 60f, AmbianteNits = 0.12f;     // lumière renvoyée par l'eau
        const float EclatJour = 0.4f;                                            // éclat à l'écran en plein jour
        const float FouleeCourse = 1.05f, FouleeMarche = 0.8f;
        static readonly float[] Densite = { 0.3f, 0.5f, 0.75f, 1f, 1f };
        static readonly int[] RayonsParImage = { 4, 6, 8, 10, 12 };
        /// Commerces à store rayé (marquise sans collision, dessinée sur 80 % de la façade) : le trottoir dessous reste sec.
        static readonly string[] AvecStore = { "boulangerie", "cafe", "pharmacie", "hotel", "epicerie" };
        const float BordStore = 5.55f;

        struct Impact { public Vector3 plan, monde, normale; public Color lumiere; public float distance, fin; public bool plat; }
        struct Source { public Light l; public Vector3 pos, dir; public Color c; public float portee, cosExt, cosInt; public bool cone; }
        struct Jet { public Vector3 plan, monde; public bool pose, valide; }

        readonly Impact[] impacts = new Impact[192];
        readonly List<Light> trouvees = new List<Light>(64);
        readonly Source[] sources = new Source[80];
        readonly Vector2[] stores = new Vector2[AvecStore.Length * 2];           // (centre x, demi-largeur) ; côté nord d'abord
        int nbStoresNord, nbStoresSud, nbSources, tourImpact, tourSource, budget;
        Jet[] jets;
        System.Random alea;
        ParticleSystem couronnes, gouttes, brume;
        Material mCouronnes, mGouttes, mBrume;
        ParticleSystem.EmitParams ep;
        GameObject groupe;
        bool pret, eveille, avaitSol;
        float resteCouronnes, resteBrume, prochainInventaire, echelle = 20f, pic;
        float foulee, cote = 1f, vitesseChute;
        Vector3 pieds, oeil; bool piedsConnus;
        static readonly int IdIntensite = Shader.PropertyToID("_Intensity"), IdPlancher = Shader.PropertyToID("_Plancher");

        float R() => (float)alea.NextDouble();
        float R(float a, float b) => a + (b - a) * (float)alea.NextDouble();

        // ============================================================ CONSTRUCTION
        public void Construire(RueContexte c)
        {
            alea = new System.Random(1107);
            var tC = Resources.Load<Texture2D>("Rue/Eclaboussures/couronnes");
            var tG = Resources.Load<Texture2D>("Rue/Eclaboussures/goutte");
            var tB = Resources.Load<Texture2D>("Rue/Eclaboussures/brume");
            if (tC == null || tG == null || tB == null || c == null || c.racine == null) return;
            if (Resources.Load<Material>("Materiaux/Particules") == null && Shader.Find("BlightedHorizon/Particules") == null) return;

            groupe = c.Vide("Eclaboussures", Vector3.zero);
            groupe.SetActive(false);
            mCouronnes = Matiere(tC); mGouttes = Matiere(tG); mBrume = Matiere(tB);
            couronnes = Systeme("Couronnes", mCouronnes, MaxCouronnes, ParticleSystemRenderMode.VerticalBillboard, 0f);
            gouttes = Systeme("Gouttelettes", mGouttes, MaxGouttes, ParticleSystemRenderMode.Stretch, 1f);
            brume = Systeme("Brume de rebond", mBrume, MaxBrume, ParticleSystemRenderMode.VerticalBillboard, 0f);

            // quatre couronnes différentes, une par ligne de la planche, huit images chacune
            var t = couronnes.textureSheetAnimation;
            t.enabled = true; t.mode = ParticleSystemAnimationMode.Grid; t.numTilesX = 8; t.numTilesY = 4;
            t.animation = ParticleSystemAnimationType.SingleRow; t.rowMode = ParticleSystemAnimationRowMode.Random; t.cycleCount = 1;
            t.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.999f));

            var tb = brume.textureSheetAnimation;
            tb.enabled = true; tb.mode = ParticleSystemAnimationMode.Grid; tb.numTilesX = 2; tb.numTilesY = 2; tb.cycleCount = 1;
            tb.animation = ParticleSystemAnimationType.WholeSheet; tb.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 0.999f);
            var fondu = brume.colorOverLifetime; fondu.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fondu.color = g;

            var f = FacadeRue.Toutes;
            // là où tombe l'eau des descentes posées par Gouttieres, qui fait déjà ses gouttelettes : ici, couronnes et brume seulement
            jets = new Jet[Gouttieres.Pieds.Count];
            for (int i = 0; i < jets.Length; i++) jets[i].plan = Gouttieres.Pieds[i];

            // stores : ceux du nord au début du tableau, ceux du sud à la fin
            foreach (var b in f)
                if (System.Array.IndexOf(AvecStore, b.nom) >= 0)
                {
                    var r = new Vector2(b.x, b.largeur * 0.4f + 0.08f);
                    if (b.nord) stores[nbStoresNord++] = r; else stores[AvecStore.Length + nbStoresSud++] = r;
                }
            pret = true;
        }

        static Material Matiere(Texture2D t)
        {
            var m = Mats.Particles(additive: true, intensity: 20f, light: true);
            m.name = "Eclaboussures " + t.name; m.SetFloat("_Plancher", 0f); Mats.ParticleTexture(m, t);
            return m;
        }

        ParticleSystem Systeme(string nom, Material m, int max, ParticleSystemRenderMode mode, float pesanteur)
        {
            var o = new GameObject(nom); o.transform.SetParent(groupe.transform, false);
            var ps = o.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = false; main.startSpeed = 0f; main.startSize3D = true; main.maxParticles = max; main.gravityModifier = pesanteur;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.scalingMode = ParticleSystemScalingMode.Local;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var e = ps.emission; e.enabled = false;
            var s = ps.shape; s.enabled = false;
            var r = o.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m; r.renderMode = mode; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (mode == ParticleSystemRenderMode.Stretch) { r.velocityScale = 0.018f; r.lengthScale = 1.1f; }
            return ps;
        }

        // ============================================================ CHAQUE IMAGE
        public void Animer(RueContexte c)
        {
            if (!pret || groupe == null || c.racine == null) return;
            float force = Mathf.Clamp01(c.Force), pluie = Mathf.Clamp01(c.Pluie) * force;
            if (pluie < 0.01f && c.Mouille * force < 0.05f) { if (eveille) Eteindre(c); return; }
            if (!eveille)
            {
                eveille = true; groupe.SetActive(true); couronnes.Play(); gouttes.Play(); brume.Play();
                prochainInventaire = 0f; piedsConnus = false;
            }
            if (c.Dt <= 0f) return;
            float dt = Mathf.Min(c.Dt, 0.1f);
            int q = Mathf.Clamp(c.Qualite, 0, 4);
            oeil = c.racine.TransformPoint(c.Camera);

            if (c.Temps >= prochainInventaire) { Inventaire(c); prochainInventaire = c.Temps + 10f; }
            for (int i = 0; i < 8 && nbSources > 0; i++) { tourSource = (tourSource + 1) % nbSources; Relire(ref sources[tourSource]); }

            // la nuit : lumière réelle en nits, suivie par l'exposition ; le jour : éclat fixe et doux, comme la pluie du jeu
            pic = Mathf.Max(4f, pic * Mathf.Exp(-0.5f * dt));
            echelle = Mathf.Lerp(echelle, pic, 1f - Mathf.Exp(-3f * dt));
            float plancher = EclatJour * (1f - Mathf.Clamp01(c.Nuit));
            Regler(mCouronnes, plancher); Regler(mGouttes, plancher); Regler(mBrume, plancher);

            budget = RayonsParImage[q];
            bool dehors = c.Distance < Rayon && c.Camera.y > -1.5f;              // pas dans le tunnel
            if (dehors)
            {
                Jets(c, pluie, dt);
                if (pluie > 0.01f) { Chercher(c); Pleuvoir(c, pluie, Densite[q], dt); if (q > 0) Embruns(c, pluie, Densite[q], dt); }
            }
            Pas(c, force, dt);
        }

        void Regler(Material m, float plancher) { m.SetFloat(IdIntensite, echelle); m.SetFloat(IdPlancher, plancher); }

        public void Eteindre(RueContexte c)
        {
            if (!pret || groupe == null) return;
            couronnes.Clear(); gouttes.Clear(); brume.Clear();
            for (int i = 0; i < impacts.Length; i++) impacts[i].fin = 0f;
            resteCouronnes = resteBrume = 0f; piedsConnus = false; eveille = false;
            groupe.SetActive(false);
        }

        // ============================================================ POINTS D'IMPACT
        /// Renouvelle une partie du tampon : au plus `budget` rayons du ciel vers le sol par image.
        void Chercher(RueContexte c)
        {
            Vector3 devant = Vector3.zero;
            var pc = GameManager.I != null ? GameManager.I.LocalPlayer : null;
            if (pc != null && pc.cam != null)
            {
                devant = c.racine.InverseTransformDirection(pc.cam.transform.forward); devant.y = 0f;
                devant = devant.sqrMagnitude > 0.04f ? devant.normalized : Vector3.zero;
            }
            float cap = Mathf.Atan2(devant.x, devant.z), haut = Mathf.Max(26f, c.Camera.y + 3f);
            for (int essais = 0; budget > 0 && essais < 24; essais++)
            {
                // plus serré près de la caméra ; trois points sur quatre devant elle
                float r = Rayon * Mathf.Pow(R(), 0.72f), a = devant != Vector3.zero && R() < 0.75f ? cap + R(-1f, 1f) : R(0f, 6.2832f);
                float x = c.Camera.x + Mathf.Sin(a) * r, z = c.Camera.z + Mathf.Cos(a) * r;
                if (Mathf.Abs(x) > RueContexte.DemiLongueur + 2f || Mathf.Abs(z) > 20f || Abrite(x, z, c.Camera.y)) continue;
                budget--;
                tourImpact = (tourImpact + 1) % impacts.Length;
                ref Impact p = ref impacts[tourImpact];
                p.fin = 0f;
                if (!Physics.Raycast(c.racine.TransformPoint(new Vector3(x, haut, z)), Vector3.down, out RaycastHit h, haut + 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (h.normal.y < 0.35f || h.rigidbody != null || h.collider is CharacterController) continue;   // mur, ou chose qui bouge
                Vector3 plan = c.racine.InverseTransformPoint(h.point);
                if (plan.y > c.Camera.y + 0.2f) continue;                         // toit, auvent, dessus invisible d'ici : rien dessous non plus
                float sol = c.Sol(x, z);
                bool chaussee = Mathf.Abs(z) < RueContexte.DemiChaussee && plan.y - sol < 0.08f;
                if (chaussee) plan.y = Mathf.Max(plan.y, sol);
                p.plat = h.normal.y > 0.97f && plan.y - sol < 0.35f;
                plan.y += Decolle;
                p.plan = plan; p.monde = c.racine.TransformPoint(plan); p.normale = h.normal;
                p.distance = Vector3.Distance(p.monde, oeil);
                if (p.distance < PresMin) continue;
                p.lumiere = Lumiere(p.monde + Vector3.up * 0.05f);
                p.fin = c.Temps + VieImpact;
            }
        }

        /// Dans un bâtiment (rayon perdu d'avance) ou sous un store sans collision.
        bool Abrite(float x, float z, float yCam)
        {
            float az = Mathf.Abs(z);
            if (az > BordStore && az < RueContexte.Facade + 0.2f)
            {
                int d = z > 0f ? 0 : AvecStore.Length, n = z > 0f ? nbStoresNord : nbStoresSud;
                for (int i = d; i < d + n; i++) if (Mathf.Abs(x - stores[i].x) < stores[i].y) return true;
            }
            if (az <= RueContexte.Facade + 0.2f || yCam > 5f) return false;       // du haut d'un toit, on voit les toits
            var f = FacadeRue.Toutes;
            for (int i = 0; i < f.Length; i++)
                if (f[i].nord == z > 0f && az > Mathf.Abs(f[i].z) + 0.2f && Mathf.Abs(x - f[i].x) < f[i].largeur / 2f) return true;
            return false;
        }

        // ============================================================ ÉMISSION
        void Pleuvoir(RueContexte c, float pluie, float densite, float dt)
        {
            resteCouronnes = Mathf.Min(resteCouronnes + CouronnesParSeconde * densite * pluie * dt, 60f);
            while (resteCouronnes >= 1f)
            {
                resteCouronnes -= 1f;
                int i = Tirer(c.Temps); if (i < 0) continue;
                ref Impact p = ref impacts[i];
                float d = p.distance, bord = 1f - Mathf.SmoothStep(0f, 1f, (d - 10.5f) / 3.5f), u = R();
                Vector3 m = p.monde;
                if (p.plat) { m.x += R(-0.12f, 0.12f); m.z += R(-0.12f, 0.12f); }  // ne pas retomber toujours au même endroit
                float taille = Mathf.Lerp(0.065f, 0.15f, u * u) * (0.85f + 0.25f * pluie) * (1f + d * 0.04f) * (p.plat ? 1f : 0.7f);
                Couronne(m, taille, R(0.22f, 0.33f), p.lumiere, R(0.5f, 0.95f) * bord, c.Nuit);
                if (d < RayonGouttes && R() < 0.9f) Goutte(m, p.normale, Vector3.zero, R(0.35f, 0.8f), R(0.9f, 1.7f), R(0.006f, 0.012f), p.lumiere, 0.8f, c.Nuit);
            }
        }

        int Tirer(float temps)
        {
            for (int k = 0; k < 4; k++) { int i = alea.Next(impacts.Length); if (impacts[i].fin > temps) return i; }
            return -1;
        }

        void Embruns(RueContexte c, float pluie, float densite, float dt)
        {
            resteBrume = Mathf.Min(resteBrume + BrumeParSeconde * densite * pluie * dt, 4f);
            while (resteBrume >= 1f)
            {
                resteBrume -= 1f;
                int i = Tirer(c.Temps); if (i < 0 || !impacts[i].plat || impacts[i].distance < 2.5f) continue;
                Nuage(c, impacts[i].monde, R(0.9f, 1.8f), R(0.16f, 0.32f), R(1.2f, 1.9f), impacts[i].lumiere, R(0.10f, 0.2f) * pluie, 0.35f);
            }
        }

        void Couronne(Vector3 monde, float taille, float vie, Color lumiere, float alpha, float nuit)
        {
            ep.position = new Vector3(monde.x, monde.y + taille * (0.5f - PiedCase), monde.z);
            ep.velocity = Vector3.zero; ep.startSize3D = new Vector3(taille * (R() < 0.5f ? 1f : 1.15f), taille, taille);
            ep.startLifetime = vie; ep.startColor = Teinte(lumiere, alpha, nuit);
            couronnes.Emit(ep, 1);
        }

        /// Gouttelette balistique : elle s'éteint en touchant le sol, pas après.
        void Goutte(Vector3 monde, Vector3 normale, Vector3 elan, float ecart, float saut, float taille, Color lumiere, float alpha, float nuit)
        {
            float a = R(0f, 6.2832f);
            Vector3 v = normale * saut + new Vector3(Mathf.Cos(a) * ecart, 0f, Mathf.Sin(a) * ecart) + elan;
            ep.position = monde; ep.velocity = v; ep.startSize3D = new Vector3(taille, taille, taille);
            ep.startLifetime = Mathf.Clamp(2f * v.y / 9.81f, 0.08f, 0.9f); ep.startColor = Teinte(lumiere, alpha, nuit);
            gouttes.Emit(ep, 1);
        }

        void Nuage(RueContexte c, Vector3 monde, float large, float haut, float vie, Color lumiere, float alpha, float vent)
        {
            ep.position = new Vector3(monde.x, monde.y + haut * 0.5f, monde.z);
            ep.velocity = c.racine.TransformDirection(RueContexte.Vent) * vent; ep.startSize3D = new Vector3(large, haut, large);
            ep.startLifetime = vie; ep.startColor = Teinte(lumiere, alpha, c.Nuit);
            brume.Emit(ep, 1);
        }

        // ============================================================ DESCENTES DE GOUTTIÈRE
        void Jets(RueContexte c, float pluie, float dt)
        {
            // continue de goutter un moment après l'averse
            float debit = Mathf.Max(pluie, c.Mouille > 0.6f ? 0.15f * c.Force : 0f);
            if (debit < 0.02f) return;
            for (int i = 0; i < jets.Length; i++)
            {
                ref Jet j = ref jets[i];
                float dx = j.plan.x - c.Camera.x, dz = j.plan.z - c.Camera.z, d2 = dx * dx + dz * dz;
                if (d2 > Rayon * Rayon || d2 < 0.5f) continue;
                if (!j.pose)
                {
                    if (budget <= 0) continue;
                    budget--; j.pose = true;
                    float sol = c.Sol(j.plan.x, j.plan.z);
                    j.valide = Physics.Raycast(c.racine.TransformPoint(new Vector3(j.plan.x, sol + 1.2f, j.plan.z)), Vector3.down, out RaycastHit h, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && !(h.collider is CharacterController) && h.rigidbody == null;
                    if (!j.valide) { j.pose = h.collider == null; continue; }
                    j.monde = h.point + Vector3.up * Decolle;
                }
                if (!j.valide || R() > JetsParSeconde * debit * dt) continue;
                Color l = Lumiere(j.monde + Vector3.up * 0.1f);
                Vector3 m = j.monde + new Vector3(R(-0.1f, 0.1f), 0f, R(-0.1f, 0.1f));
                Couronne(m, R(0.17f, 0.28f), R(0.26f, 0.38f), l, 0.95f, c.Nuit);
                if (R() < 0.12f) Nuage(c, m, R(0.5f, 0.8f), R(0.2f, 0.3f), R(0.8f, 1.2f), l, 0.16f, 0.2f);
            }
        }

        // ============================================================ PAS DU JOUEUR
        void Pas(RueContexte c, float force, float dt)
        {
            var pc = GameManager.I != null ? GameManager.I.LocalPlayer : null;
            if (pc == null) { piedsConnus = false; return; }
            Vector3 p = pc.transform.position, plan = c.racine.InverseTransformPoint(p), dep = p - pieds;
            float vy = dep.y / dt; dep.y = 0f;
            bool sol = pc.Grounded, suite = piedsConnus && dep.magnitude < 15f * dt + 0.05f;
            pieds = p; piedsConnus = true;
            bool atterrit = suite && sol && !avaitSol && vitesseChute < -3f;
            vitesseChute = sol ? 0f : Mathf.Min(vitesseChute, vy); avaitSol = sol;
            float eau = c.Mouille * force;
            // seulement dans la rue mouillée, les pieds par terre et sans toit au-dessus
            if (!suite || !sol || eau < 0.25f || c.Abri || pc.Riding != null || Mathf.Abs(plan.x) > RueContexte.DemiLongueur || plan.z < -7f || plan.z > (Mathf.Abs(plan.x) < 13f ? 19.5f : 7f)
                || Mathf.Abs(plan.y - c.Sol(plan.x, plan.z)) > 0.4f || Abrite(plan.x, plan.z, 0f)) { foulee = 0f; return; }
            if (Mathf.Abs(plan.z) > RueContexte.DemiChaussee) eau *= 0.6f;           // moins d'eau sur les trottoirs
            bool court = pc.IsRunning;
            foulee += dep.magnitude;
            if (!atterrit && foulee < (court ? FouleeCourse : FouleeMarche)) return;
            foulee = 0f; cote = -cote;

            Vector3 sens = dep.sqrMagnitude > 1e-6f ? dep.normalized : pc.transform.forward, droite = new Vector3(sens.z, 0f, -sens.x);
            Vector3 m = p + sens * (court ? 0.3f : 0.12f) + droite * (cote * 0.13f) + Vector3.up * Decolle;
            Color l = Lumiere(m + Vector3.up * 0.1f);
            if (!court && !atterrit)
            {
                Couronne(m, 0.14f, 0.26f, l, 0.5f * eau, c.Nuit);
                for (int k = 0; k < 2; k++) Goutte(m, Vector3.up, sens * 0.4f, R(0.3f, 0.6f), R(0.6f, 1.1f), R(0.006f, 0.01f), l, 0.6f * eau, c.Nuit);
                return;
            }
            float f = (atterrit ? 1.45f : 1f) * (0.6f + 0.4f * eau);
            Couronne(m, 0.36f * f, 0.34f, l, 0.9f * eau, c.Nuit);
            for (int k = 0; k < 3; k++) Couronne(m + sens * R(-0.08f, 0.22f) + droite * R(-0.2f, 0.2f), R(0.14f, 0.24f) * f, R(0.24f, 0.36f), l, 0.75f * eau, c.Nuit);
            int n = Mathf.RoundToInt((atterrit ? 26f : 16f) * eau);
            for (int k = 0; k < n; k++)
                Goutte(m, Vector3.up, atterrit ? Vector3.zero : sens * R(0.5f, 2.2f) + droite * (cote * R(0f, 0.9f)), R(0.4f, 1.3f) * f, R(0.9f, 2.4f) * f, R(0.008f, 0.02f), l, 0.9f, c.Nuit);
            Nuage(c, m, 0.8f * f, 0.3f * f, 0.6f, l, 0.2f * eau, 0.2f);
        }

        // ============================================================ LUMIÈRE LOCALE
        /// Lumières de la rue et lampe du joueur. Refait au réveil puis toutes les 10 s, dans une liste réutilisée.
        void Inventaire(RueContexte c)
        {
            nbSources = 0;
            c.racine.GetComponentsInChildren(true, trouvees); Garder();
            var pc = GameManager.I != null ? GameManager.I.LocalPlayer : null;
            if (pc != null) { pc.GetComponentsInChildren(true, trouvees); Garder(); }
            trouvees.Clear();
        }

        void Garder()
        {
            for (int i = 0; i < trouvees.Count && nbSources < sources.Length; i++)
            {
                Light l = trouvees[i];
                if (l == null || l.type == LightType.Directional) continue;
                sources[nbSources].l = l; Relire(ref sources[nbSources]); nbSources++;
            }
        }

        /// Relu à tour de rôle : les tubes qui grésillent font grésiller l'eau, à quelques images près.
        static void Relire(ref Source s)
        {
            Light l = s.l;
            if (l == null || !l.isActiveAndEnabled || l.intensity <= 0f) { s.portee = 0f; return; }
            s.pos = l.transform.position; s.dir = l.transform.forward; s.portee = l.range;
            s.cone = l.type == LightType.Spot;
            s.cosExt = Mathf.Cos(l.spotAngle * 0.5f * Mathf.Deg2Rad); s.cosInt = Mathf.Max(s.cosExt + 0.01f, Mathf.Cos(l.innerSpotAngle * 0.5f * Mathf.Deg2Rad));
            // Light.intensity est en candelas (Unity 6)
            s.c = l.color.linear * l.intensity;
            if (l.useColorTemperature) s.c *= Mathf.CorrelatedColorTemperatureToRGB(l.colorTemperature);
        }

        /// Luminance (nits, linéaire) d'une goutte en ce point : somme en distance, renforcée à contre-jour comme la vraie eau.
        Color Lumiere(Vector3 p)
        {
            Vector3 vue = (oeil - p).normalized;
            float r = 0f, g = 0f, b = 0f;
            for (int i = 0; i < nbSources; i++)
            {
                ref Source s = ref sources[i];
                if (s.portee <= 0f) continue;
                Vector3 d = p - s.pos; float d2 = d.sqrMagnitude, p2 = s.portee * s.portee;
                if (d2 >= p2) continue;
                float inv = 1f / Mathf.Sqrt(Mathf.Max(d2, 1e-4f)), fin = d2 / p2; fin = 1f - fin * fin;
                float k = fin * fin / Mathf.Max(d2, 0.25f);
                if (s.cone) { float a = Mathf.Clamp01((Vector3.Dot(d, s.dir) * inv - s.cosExt) / (s.cosInt - s.cosExt)); k *= a * a; }
                float contre = Mathf.Max(0f, Vector3.Dot(d, vue) * inv); contre *= contre;
                k *= Albedo * (0.35f + 1.6f * contre * contre);
                r += s.c.r * k; g += s.c.g * k; b += s.c.b * k;
            }
            r += AmbianteNits * 0.75f; g += AmbianteNits * 0.9f; b += AmbianteNits * 1.15f;
            float max = Mathf.Max(r, Mathf.Max(g, b));
            if (float.IsNaN(max) || float.IsInfinity(max)) return Color.black;
            float t = 1f / (1f + max / PlafondNits); max *= t;
            if (max > pic) pic = max;
            return new Color(r * t, g * t, b * t, 1f);
        }

        /// Couleur de particule : la luminance rapportée à l'échelle du matériau, plus un gris de ciel le jour.
        Color32 Teinte(Color nits, float alpha, float nuit)
        {
            float jour = 1f - Mathf.Clamp01(nuit), k = 1f / Mathf.Max(echelle, 0.01f);
            float r = nits.r * k, g = nits.g * k, b = nits.b * k, max = Mathf.Max(1f, Mathf.Max(r, Mathf.Max(g, b)));
            var c = new Color(Mathf.Min(1f, r / max + 0.62f * jour), Mathf.Min(1f, g / max + 0.67f * jour), Mathf.Min(1f, b / max + 0.72f * jour)).gamma;
            c.a = Mathf.Clamp01(alpha);
            return c;
        }
    }
}
