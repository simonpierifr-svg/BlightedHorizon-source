using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Écarte les infectés les uns des autres (serveur seulement) : séparation pondérée, puis choix de la vitesse
    /// la moins gênante parmi quelques-unes. Contourner et Chemin gardent la main sur le trajet, ceci ne fait que le corriger.
    ///
    /// Algorithme repris et simplifié (version modifiée, réécrite en C#) de DetourCrowd / DetourObstacleAvoidance,
    /// Recast Navigation, https://github.com/recastnavigation/recastnavigation
    /// Copyright (c) 2009-2010 Mikko Mononen memon@inside.org
    /// This software is provided 'as-is', without any express or implied warranty. In no event will the authors be held
    /// liable for any damages arising from the use of this software. Permission is granted to anyone to use this software
    /// for any purpose, including commercial applications, and to alter it and redistribute it freely, subject to the
    /// following restrictions:
    /// 1. The origin of this software must not be misrepresented; you must not claim that you wrote the original software.
    ///    If you use this software in a product, an acknowledgment in the product documentation would be appreciated but is
    ///    not required.
    /// 2. Altered source versions must be plainly marked as such, and must not be misrepresented as being the original software.
    /// 3. This notice may not be removed or altered from any source distribution.
    /// </summary>
    public static class Foule
    {
        // --- réglages ---
        public static bool Actif = true;
        public static float Portee = 4f;            // voisins pris en compte
        public static float Ecart = 1.5f;           // distance sous laquelle ils se repoussent
        public static float ForceEcart = 0.8f;      // part de la vitesse consacrée à s'écarter
        public static float Anticipation = 1.2f;    // secondes regardées devant soi
        public const int Voisins = 6;
        const float CadenceVoisins = 0.25f, CadencePlan = 0.12f, Acceleration = 14f;
        // poids d'origine de Detour
        const float PoidsVoulue = 2f, PoidsActuelle = 0.75f, PoidsCote = 0.75f, PoidsChoc = 2.5f;

        /// Ce que chaque infecté garde d'une image à l'autre. Créé une fois.
        public sealed class Agent
        {
            internal readonly Infected[] voisins = new Infected[Voisins];
            internal readonly float[] loin = new float[Voisins];
            internal int n;
            internal float tVoisins = Random.value * CadenceVoisins, tPlan = Random.value * CadencePlan;
            internal Vector3 correction, commande;
            /// Vitesse réellement parcourue, lue par les voisins. Nulle quand il mord, frappe ou est sonné.
            public Vector3 vitesse;
        }

        // directions essayées autour de la direction voulue, à deux allures, plus l'arrêt
        static readonly float[] angles = { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 120f, -120f };
        static readonly float[] cos = new float[9], sin = new float[9];
        // obstacles du calcul en cours
        static readonly Vector2[] pos = new Vector2[Voisins], vit = new Vector2[Voisins], face = new Vector2[Voisins], flanc = new Vector2[Voisins];
        static readonly float[] ray = new float[Voisins];

        static Foule()
        {
            for (int i = 0; i < 9; i++) { cos[i] = Mathf.Cos(angles[i] * Mathf.Deg2Rad); sin[i] = Mathf.Sin(angles[i] * Mathf.Deg2Rad); }
        }

        /// Vitesse à suivre. « dir » : direction voulue (à plat, normée) ; « loin » : distance du but ; « etroit » : porte ou contournement en cours.
        public static Vector3 Choisir(Infected moi, Agent a, Vector3 dir, float allure, float loin, bool etroit, float dt)
        {
            Vector3 voulue = dir * allure;
            if (!Actif || allure < 0.01f) return a.commande = voulue;
            a.tVoisins -= dt;
            if (a.tVoisins <= 0f) { a.tVoisins = CadenceVoisins; Chercher(moi, a); }
            if (a.n == 0) { a.correction = Vector3.zero; return a.commande = voulue; }   // seul : rien ne change
            a.tPlan -= dt;
            if (a.tPlan <= 0f)
            {
                a.tPlan = CadencePlan;
                a.correction = Planifier(moi, a, voulue, allure, loin, etroit) - voulue;
            }
            Vector3 v = Vector3.ClampMagnitude(voulue + a.correction, allure);
            // toujours un peu d'avance vers le but : la foule ralentit, elle ne renonce pas
            float avance = Vector3.Dot(v, dir);
            if (avance < 0.2f * allure) v = Vector3.ClampMagnitude(v + dir * (0.2f * allure - avance), allure);
            return a.commande = Vector3.MoveTowards(Vector3.ClampMagnitude(a.commande, allure), v, Acceleration * dt);
        }

        /// Les six infectés vivants les plus proches.
        static void Chercher(Infected moi, Agent a)
        {
            a.n = 0;
            Vector3 p = moi.transform.position;
            float max = Portee * Portee;
            var tous = Infected.All;
            for (int i = 0; i < tous.Count; i++)
            {
                Infected z = tous[i];
                if (z == null || z == moi || z.Dead) continue;
                Vector3 d = z.transform.position - p;
                if (Mathf.Abs(d.y) > 1.6f) continue;    // autre étage
                float c = d.x * d.x + d.z * d.z;
                if (c > max || (a.n == Voisins && c >= a.loin[Voisins - 1])) continue;
                int j = a.n < Voisins ? a.n++ : Voisins - 1;
                while (j > 0 && a.loin[j - 1] > c) { a.voisins[j] = a.voisins[j - 1]; a.loin[j] = a.loin[j - 1]; j--; }
                a.voisins[j] = z; a.loin[j] = c;
            }
            for (int i = a.n; i < Voisins; i++) a.voisins[i] = null;
        }

        static Vector3 Planifier(Infected moi, Agent a, Vector3 voulue3, float allure, float loin, bool etroit)
        {
            Vector3 p3 = moi.transform.position;
            Vector2 p = new Vector2(p3.x, p3.z), voulue = new Vector2(voulue3.x, voulue3.z), pousse = Vector2.zero;
            float r = moi.Rayon;
            int n = 0, pres = 0;
            for (int i = 0; i < a.n; i++)
            {
                Infected z = a.voisins[i];
                if (z == null || z.Dead) continue;
                Vector3 q3 = z.transform.position;
                Vector2 q = new Vector2(q3.x, q3.z), e = p - q;
                float d = e.magnitude;
                if (d < 0.01f)
                {
                    // l'un sur l'autre : chacun part de son côté
                    e = new Vector2(-voulue.y, voulue.x).normalized * (moi.NetworkObjectId > z.NetworkObjectId ? 1f : -1f);
                    d = 1f;
                    pousse += e; pres++;
                }
                else if (d < Ecart + r)
                {
                    float w = d / (Ecart + r);
                    pousse += e * ((1f - w * w) / d); pres++;
                }
                pos[n] = q; vit[n] = new Vector2(z.foule.vitesse.x, z.foule.vitesse.z); ray[n] = r + z.Rayon + (etroit ? 0f : 0.06f);
                face[n] = -e / d;
                n++;
            }
            if (n == 0) return voulue3;
            // --- séparation. Dans un passage ou tout près de la proie on se serre davantage.
            if (pres > 0)
            {
                voulue += pousse / pres * (ForceEcart * allure * (etroit ? 0.35f : loin < 2.5f ? 0.5f : 1f));
                voulue = Vector2.ClampMagnitude(voulue, allure);
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 dv = vit[i] - voulue;
                // même côté pour les deux : ils ne se renvoient pas la balle
                flanc[i] = face[i].x * dv.y - face[i].y * dv.x > -0.01f ? new Vector2(-face[i].y, face[i].x) : new Vector2(face[i].y, -face[i].x);
            }
            // --- choix de la vitesse
            Vector2 actuelle = new Vector2(a.commande.x, a.commande.z);
            float horizon = Mathf.Clamp(loin / allure, 0.35f, Anticipation);
            float mieux = float.MaxValue;
            Vector2 choix = voulue;
            Vector2 u = voulue.sqrMagnitude > 1e-4f ? voulue.normalized : new Vector2(voulue3.x, voulue3.z).normalized;
            Essayer(voulue);
            for (int i = 0; i < 9; i++)
            {
                Vector2 t = new Vector2(u.x * cos[i] - u.y * sin[i], u.x * sin[i] + u.y * cos[i]);
                Essayer(t * allure);
                Essayer(t * (allure * 0.55f));
            }
            Essayer(Vector2.zero);
            return new Vector3(choix.x, 0f, choix.y);

            void Essayer(Vector2 v)
            {
                float peine = PoidsVoulue * (v - voulue).magnitude / allure + PoidsActuelle * (v - actuelle).magnitude / allure;
                if (peine >= mieux) return;
                float tot = horizon, cote = 0f;
                for (int i = 0; i < n; i++)
                {
                    // vitesse relative « réciproque » : chacun fait la moitié du détour
                    Vector2 rel = 2f * v - actuelle - vit[i];
                    cote += Mathf.Clamp01(Mathf.Min(Vector2.Dot(face[i], rel) * 0.5f + 0.5f, Vector2.Dot(flanc[i], rel) * 2f));
                    if (Balayer(p, rel, pos[i], ray[i], out float entre, out float sort))
                    {
                        if (entre < 0f && sort > 0f) entre = -entre * 0.5f;     // déjà l'un dans l'autre
                        if (entre >= 0f && entre < tot) tot = entre;
                    }
                }
                peine += PoidsCote * cote / n + PoidsChoc / (0.1f + tot / horizon);
                if (peine < mieux) { mieux = peine; choix = v; }
            }
        }

        static bool Balayer(Vector2 p, Vector2 v, Vector2 q, float r, out float entre, out float sort)
        {
            entre = sort = 0f;
            Vector2 s = q - p;
            float c = Vector2.Dot(s, s) - r * r, a = Vector2.Dot(v, v);
            if (a < 0.0001f) return false;
            float b = Vector2.Dot(v, s), d = b * b - a * c;
            if (d < 0f) return false;
            d = Mathf.Sqrt(d);
            entre = (b - d) / a; sort = (b + d) / a;
            return true;
        }

        /// Pour les essais : plus petite distance entre deux infectés vivants autour d'un point (serré = superposés).
        public static float PlusSerre(Vector3 centre, float rayon)
        {
            float m = float.MaxValue;
            var tous = Infected.All;
            for (int i = 0; i < tous.Count; i++)
            {
                if (tous[i] == null || tous[i].Dead || (tous[i].transform.position - centre).sqrMagnitude > rayon * rayon) continue;
                for (int j = i + 1; j < tous.Count; j++)
                {
                    if (tous[j] == null || tous[j].Dead) continue;
                    Vector3 d = tous[i].transform.position - tous[j].transform.position;
                    if (Mathf.Abs(d.y) < 1.6f) m = Mathf.Min(m, new Vector2(d.x, d.z).magnitude);
                }
            }
            return m;
        }
    }
}
