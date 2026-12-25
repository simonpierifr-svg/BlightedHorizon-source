using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>Gestes du loup que le modèle n'a pas : la morsure (recul, bond, mâchoires, secousse de tête) et le corps mou une fois mort.
    /// Ajoutés aux os après l'animation, autour des axes de l'animal, donc sans dépendre de l'orientation des os.</summary>
    public sealed class GestesLoup
    {
        /// Durée d'une morsure : la même que l'intervalle entre deux coups (Animal).
        const float Cycle = 0.9f;

        sealed class Os { public Transform t; public Quaternion lu, ecrit; }
        readonly Dictionary<string, Os> os = new Dictionary<string, Os>();
        float poids, phase;

        public static GestesLoup Creer(Transform modele)
        {
            var g = new GestesLoup();
            foreach (Transform t in modele.GetComponentsInChildren<Transform>())
            {
                int i = t.name.IndexOf("_Wolf_Skeleton", System.StringComparison.Ordinal);
                if (i > 0) g.os[t.name.Substring(0, i)] = new Os { t = t, ecrit = new Quaternion(9f, 9f, 9f, 9f) };
            }
            return g.os.ContainsKey("Kopf") && g.os.ContainsKey("Hals") ? g : null;
        }

        void Tourner(string nom, Vector3 axe, float angle)
        {
            if (os.TryGetValue(nom, out Os o)) o.t.rotation = Quaternion.AngleAxis(angle, axe) * o.t.rotation;
        }

        static float Bosse(float x, float a, float b, float c) => x <= a || x >= c ? 0f : x < b ? Mathf.SmoothStep(0f, 1f, (x - a) / (b - a)) : Mathf.SmoothStep(1f, 0f, (x - b) / (c - b));

        /// `mort` : -1 vivant, sinon 0 → 1 pendant la chute.
        public void Appliquer(Transform corps, float attaque, float mort, float dt)
        {
            poids = Mathf.MoveTowards(poids, attaque, dt / 0.15f);
            if (attaque > 0f || poids > 0f) phase = (phase + dt / Cycle) % 1f; else phase = 0f;
            if (poids <= 0f && mort < 0f) return;
            // hors de vue, l'animation n'écrit plus les os : on repart alors de la dernière pose lue, sinon les angles s'accumuleraient
            foreach (Os o in os.Values)
            {
                Quaternion q = o.t.localRotation;
                if (q.x == o.ecrit.x && q.y == o.ecrit.y && q.z == o.ecrit.z && q.w == o.ecrit.w) o.t.localRotation = o.lu; else o.lu = q;
            }
            if (poids > 0f) Mordre(corps);
            if (mort >= 0f) Tomber(corps, mort);
            foreach (Os o in os.Values) o.ecrit = o.t.localRotation;
        }

        void Mordre(Transform corps)
        {
            Vector3 d = corps.right, h = corps.up; float p = phase, w = poids;
            float recul = Bosse(p, 0f, 0.2f, 0.42f), elan = Bosse(p, 0.2f, 0.45f, 0.85f), gueule = Bosse(p, 0.08f, 0.32f, 0.46f), secoue = Bosse(p, 0.42f, 0.58f, 0.92f);
            // recul : l'avant se ramasse ; élan : le cou se tend vers la proie, les pattes avant poussent
            Tourner("Bauch", d, w * (6f * recul - 9f * elan));
            Tourner("Brust", d, w * (7f * recul - 8f * elan));
            Tourner("Hals", d, w * (-20f * recul + 16f * elan));
            Tourner("Kopf", d, w * (-8f * recul - 14f * gueule + 12f * elan));
            Tourner("Hals", h, w * secoue * 13f * Mathf.Sin(p * 62f)); Tourner("Kopf", h, w * secoue * 12f * Mathf.Sin(p * 62f - 0.9f));
            Tourner("Unterkiefer", d, w * 34f * gueule); Tourner("Ohr_L", d, w * -25f); Tourner("Ohr_R", d, w * -25f);
            foreach (string c in new[] { "_L", "_R" })
            {
                float s = c == "_L" ? 1f : 0.6f;
                Tourner("Oberarm" + c, d, w * s * (14f * recul - 26f * elan)); Tourner("Unterarm" + c, d, w * s * (10f * recul + 14f * elan));
                Tourner("Oberschenkel" + c, d, w * (-8f * recul + 12f * elan));
            }
            Tourner("Schwanz", d, w * -14f);
        }

        void Tomber(Transform corps, float mort)
        {
            // les axes suivent le corps qui bascule sur le flanc
            float f = Mathf.SmoothStep(0f, 1f, mort); Quaternion b = corps.rotation * Quaternion.Euler(0f, 0f, 88f * mort * mort);
            Vector3 d = b * Vector3.right, av = corps.forward;
            // vers le sol : tourne l'avant de l'animal vers le bas du monde
            Vector3 sol = Vector3.Cross(av, Vector3.down).normalized, solAr = -sol;
            Tourner("Hals", sol, 11f * f); Tourner("Kopf", sol, 9f * f); Tourner("Schwanz", solAr, 12f * f); Tourner("Schwanz.001", solAr, 8f * f);
            Tourner("Hals", d, 12f * f); Tourner("Kopf", d, -10f * f); Tourner("Unterkiefer", d, 13f * f);
            Tourner("Brust", d, 5f * f);
            Tourner("Oberarm_L", d, -24f * f); Tourner("Unterarm_L", d, 38f * f); Tourner("Vorderpfote_L", d, 30f * f);
            Tourner("Oberarm_R", d, 8f * f); Tourner("Unterarm_R", d, 22f * f); Tourner("Vorderpfote_R", d, 25f * f);
            Tourner("Oberschenkel_L", d, -16f * f); Tourner("Unterschenkel_L", d, 16f * f);
            Tourner("Oberschenkel_R", d, 12f * f); Tourner("Unterschenkel_R", d, 8f * f);
        }
    }
}
