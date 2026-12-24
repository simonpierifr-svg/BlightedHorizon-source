using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>Ondes laissées dans l'eau de la rue par les pas du joueur local et des infectés proches.
    /// Remplit le tableau global _RueOndes, lu par RuePas dans RueRides.hlsl. Aucun objet, aucune lumière.</summary>
    public sealed class RidesFlaques : IElementRue
    {
        /// Taille de _RueOndes et durée d'une onde : mêmes valeurs dans RueRides.hlsl.
        const int NbOndes = 8;
        const float DureeOnde = 1.7f, Periode = 512f;
        /// Humidité à partir de laquelle un pas fait une onde.
        const float MouilleMin = 0.25f;
        /// Longueur des pas (accroupi, marche, course), écart des pieds, vitesses qui séparent les allures.
        const float PasAccroupi = 0.75f, PasMarche = 1.15f, PasCourse = 1.55f, PasInfecte = 0.75f, EcartPied = 0.11f;
        const float VitesseMin = 0.4f, VitesseCourse = 4.8f;
        const float ForceAccroupi = 0.4f, ForceMarche = 0.7f, ForceCourse = 1f, ForceInfecte = 0.6f, ForceSaut = 1.3f;
        /// Écart de hauteur toléré entre les pieds et le sol : au-delà, on est sur un toit ou une caisse.
        const float HauteurPied = 0.3f;
        /// Infectés suivis à la fois, distance à la caméra, délai entre deux choix.
        const int NbInfectes = 5;
        const float PorteeInfectes = 16f, DelaiChoix = 0.5f;

        struct Marcheur
        {
            public Vector3 avant;
            public float reste;
            public bool gauche, connu;
        }

        static readonly int IdOndes = Shader.PropertyToID("_RueOndes"), IdTemps = Shader.PropertyToID("_RueTemps");

        readonly Vector4[] ondes = new Vector4[NbOndes];
        readonly Infected[] infectes = new Infected[NbInfectes];
        readonly Marcheur[] pasInfectes = new Marcheur[NbInfectes];
        Marcheur pasJoueur;
        PlayerController joueur;
        bool auSol = true, change;
        float choixDans, temps;

        public void Construire(RueContexte c) => Vider();

        public void Eteindre(RueContexte c) => Vider();

        public void Animer(RueContexte c)
        {
            if (c == null || c.racine == null || c.monde == null) return;
            // L'horloge du shader fait foi : l'âge d'une onde doit être juste même si RuePluie l'enroule.
            temps = Shader.GetGlobalFloat(IdTemps);
            for (int i = 0; i < NbOndes; i++)
                if (ondes[i].w > 0f && Age(ondes[i].z) >= DureeOnde) { ondes[i].w = 0f; change = true; }

            if (c.Mouille > MouilleMin && c.Dt > 0f)
            {
                SuivreJoueur(c);
                SuivreInfectes(c);
            }
            else Oublier();

            if (!change) return;
            Shader.SetGlobalVectorArray(IdOndes, ondes);
            change = false;
        }

        void SuivreJoueur(RueContexte c)
        {
            GameManager g = GameManager.I;
            PlayerController p = g != null ? g.LocalPlayer : null;
            if (p != joueur) { joueur = p; pasJoueur = default; auSol = true; }
            if (p == null || p.Swimming || (p.Stats != null && p.Stats.IsDead)) { pasJoueur.connu = false; auSol = true; return; }

            Vector3 plan = c.racine.InverseTransformPoint(p.transform.position);
            bool sol = p.Grounded;
            if (sol && !auSol && pasJoueur.connu) Poser(c, plan, ForceSaut);
            auSol = sol;
            if (p.IsCrouching) Avancer(c, ref pasJoueur, plan, sol, PasAccroupi, PasAccroupi, ForceAccroupi, ForceAccroupi);
            else Avancer(c, ref pasJoueur, plan, sol, PasMarche, PasCourse, ForceMarche, ForceCourse);
        }

        void SuivreInfectes(RueContexte c)
        {
            choixDans -= c.Dt;
            if (choixDans <= 0f) { choixDans = DelaiChoix; ChoisirInfectes(c); }
            for (int i = 0; i < NbInfectes; i++)
            {
                Infected z = infectes[i];
                if (z == null || z.Dead) { infectes[i] = null; pasInfectes[i].connu = false; continue; }
                Avancer(c, ref pasInfectes[i], c.racine.InverseTransformPoint(z.transform.position), true, PasInfecte, PasMarche, ForceInfecte, ForceCourse);
            }
        }

        /// Garde les infectés déjà suivis encore proches, puis remplit les places libres.
        void ChoisirInfectes(RueContexte c)
        {
            for (int i = 0; i < NbInfectes; i++)
                if (infectes[i] != null && !Proche(c, infectes[i])) infectes[i] = null;
            var tous = Infected.All;
            for (int k = 0; k < tous.Count; k++)
            {
                Infected z = tous[k];
                if (z == null || z.Dead || !Proche(c, z)) continue;
                int libre = -1;
                bool suivi = false;
                for (int i = 0; i < NbInfectes; i++)
                {
                    if (infectes[i] == z) { suivi = true; break; }
                    if (libre < 0 && infectes[i] == null) libre = i;
                }
                if (suivi) continue;
                if (libre < 0) return;
                infectes[libre] = z;
                pasInfectes[libre] = default;
            }
        }

        static bool Proche(RueContexte c, Infected z)
        {
            Vector3 p = c.racine.InverseTransformPoint(z.transform.position);
            return DansLaRue(p) && (p - c.Camera).sqrMagnitude < PorteeInfectes * PorteeInfectes;
        }

        static bool DansLaRue(Vector3 plan) => Mathf.Abs(plan.x) < RueContexte.DemiLongueur && Mathf.Abs(plan.z) < RueContexte.BordTrottoir;

        void Avancer(RueContexte c, ref Marcheur m, Vector3 plan, bool sol, float pasLent, float pasVite, float forceLente, float forceVite)
        {
            Vector3 d = plan - m.avant;
            d.y = 0f;
            float l = d.magnitude;
            bool connu = m.connu;
            m.avant = plan;
            m.connu = true;
            // Première image, téléportation ou réapparition : on repart de là.
            if (!connu || l > 2f) { m.reste = pasLent * 0.5f; return; }
            if (!sol) return;
            m.reste -= l;
            float vitesse = l / c.Dt;
            if (m.reste > 0f || vitesse < VitesseMin) return;
            bool vite = vitesse > VitesseCourse;
            m.reste = vite ? pasVite : pasLent;
            m.gauche = !m.gauche;
            float cote = (m.gauche ? EcartPied : -EcartPied) / l;
            Poser(c, new Vector3(plan.x - d.z * cote, plan.y, plan.z + d.x * cote), vite ? forceVite : forceLente);
        }

        void Poser(RueContexte c, Vector3 plan, float force)
        {
            if (!DansLaRue(plan)) return;
            float sol = c.Sol(plan.x, plan.z);
            if (Mathf.Abs(plan.z) > RueContexte.DemiChaussee) sol = Mathf.Max(sol, RueContexte.HautTrottoir);
            if (Mathf.Abs(plan.y - sol) > HauteurPied) return;

            // Place libre, sinon la plus ancienne.
            int place = 0;
            float vieux = -1f;
            for (int i = 0; i < NbOndes; i++)
            {
                if (ondes[i].w <= 0f) { place = i; break; }
                float a = Age(ondes[i].z);
                if (a > vieux) { vieux = a; place = i; }
            }
            ondes[place] = new Vector4(plan.x, plan.z, temps, force * Mathf.InverseLerp(MouilleMin, 0.7f, c.Mouille));
            change = true;
        }

        float Age(float depart) => Mathf.Repeat(temps - depart, Periode);

        void Oublier()
        {
            pasJoueur.connu = false;
            auSol = true;
            for (int i = 0; i < NbInfectes; i++) { infectes[i] = null; pasInfectes[i].connu = false; }
            choixDans = 0f;
        }

        void Vider()
        {
            Oublier();
            joueur = null;
            for (int i = 0; i < NbOndes; i++) ondes[i] = Vector4.zero;
            Shader.SetGlobalVectorArray(IdOndes, ondes);
            change = false;
        }
    }
}
