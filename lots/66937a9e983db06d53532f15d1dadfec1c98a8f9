using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Mouvements des bras animés dans Blender (Outils/Blender/mouvements.py), relevés à 60 images par seconde.
    /// Chaque image donne l'écart de la main droite à sa pose de repos, l'avancée de l'épaule, et la main gauche.
    /// </summary>
    public static class Mouvements
    {
        public struct Pose
        {
            /// <summary>Main droite : écart à sa place de repos (m, repère de la vue) et rotation autour de l'objet tenu.</summary>
            public Vector3 main;
            public Quaternion rot;
            public Vector3 epaule;
            /// <summary>Main gauche animée : présence, place de la paume, orientation (z doigts, y dos), poing fermé.</summary>
            public float gauche;
            public Vector3 gPos;
            public Quaternion gRot;
            public float poing;
            /// <summary>Part de pose tenue : main = place dans l'œil, rot = orientation de l'objet (coups d'outils) au lieu d'écarts.</summary>
            public float tenu;

            public static readonly Pose Repos = new Pose { rot = Quaternion.identity, gRot = Quaternion.identity, gPos = new Vector3(-0.24f, -0.62f, 0.12f) };

            public static Pose Melange(Pose a, Pose b, float k)
            {
                if (k <= 0f) return a;
                if (k >= 1f) return b;
                return new Pose
                {
                    main = Vector3.Lerp(a.main, b.main, k), rot = Quaternion.Slerp(a.rot, b.rot, k), epaule = Vector3.Lerp(a.epaule, b.epaule, k),
                    gauche = Mathf.Max(a.gauche, b.gauche), gPos = Vector3.Lerp(a.gPos, b.gPos, k), gRot = Quaternion.Slerp(a.gRot, b.gRot, k), poing = Mathf.Lerp(a.poing, b.poing, k), tenu = Mathf.Lerp(a.tenu, b.tenu, k)
                };
            }

            /// <summary>Ramène une pose tenue à un écart depuis le repos de cet objet.</summary>
            public Pose Depuis(Vector3 place, Quaternion orient)
            {
                Pose p = this; p.main = (main - place) * tenu; p.rot = Quaternion.Slerp(Quaternion.identity, rot * Quaternion.Inverse(orient), tenu); p.tenu = 0f;
                return p;
            }

            /// <summary>Ajoute un mouvement (course, recul) à celui-ci, avec un poids ; la main gauche reste celle de l'action.</summary>
            public Pose Plus(Pose b, float k)
            {
                Pose p = this;
                p.main += b.main * k; p.epaule += b.epaule * k; p.rot = Quaternion.Slerp(Quaternion.identity, b.rot, k) * rot;
                return p;
            }
        }

        [System.Serializable]
        class Fichier { public int fps = 60; public List<Clip> clips = new List<Clip>(); }

        [System.Serializable]
        public class Clip
        {
            public string nom;
            public float duree;
            public bool boucle;
            public int n;
            public float[] v;

            public const int Voies = 20;

            Pose Image(int i)
            {
                int o = i * Voies;
                return new Pose
                {
                    main = new Vector3(v[o], v[o + 1], v[o + 2]), rot = new Quaternion(v[o + 3], v[o + 4], v[o + 5], v[o + 6]).normalized, epaule = new Vector3(v[o + 7], v[o + 8], v[o + 9]),
                    gauche = v[o + 10], gPos = new Vector3(v[o + 11], v[o + 12], v[o + 13]), gRot = new Quaternion(v[o + 14], v[o + 15], v[o + 16], v[o + 17]).normalized, poing = v[o + 18], tenu = v[o + 19]
                };
            }

            /// <param name="t">avancement 0 à 1 (une boucle se répète)</param>
            public Pose A(float t)
            {
                float x = (boucle ? Mathf.Repeat(t, 1f) : Mathf.Clamp01(t)) * (n - 1);
                int i = Mathf.Min((int)x, n - 2);
                return Pose.Melange(Image(i), Image(i + 1), x - i);
            }

            /// <summary>Coups : poses tenues dans l'espace de l'œil.</summary>
            public bool Tenu => !tenuLu.HasValue ? (tenuLu = MaxTenu()).Value : tenuLu.Value;
            bool? tenuLu;
            bool MaxTenu() { for (int i = 19; i < v.Length; i += Voies) if (v[i] > 0f) return true; return false; }

            public bool Valide => v != null && n > 1 && v.Length == n * Voies;
        }

        static Dictionary<string, Clip> clips;

        public static Dictionary<string, Clip> Tous
        {
            get
            {
                if (clips != null) return clips;
                clips = new Dictionary<string, Clip>();
                string essai = System.Environment.GetEnvironmentVariable("BH_MOUVEMENTS");   // réglage sans refabriquer le jeu
                TextAsset t = Resources.Load<TextAsset>("Mouvements/mouvements");
                string s = !string.IsNullOrEmpty(essai) && System.IO.File.Exists(essai) ? System.IO.File.ReadAllText(essai) : (t != null ? t.text : null);
                if (s != null) foreach (Clip c in JsonUtility.FromJson<Fichier>(s).clips) if (c.Valide) clips[c.nom] = c;
                return clips;
            }
        }

        public static bool Prets => Tous.Count > 0;

        public static Clip Trouve(string nom) => nom != null && Tous.TryGetValue(nom, out Clip c) ? c : null;

        /// <summary>Façon de frapper propre à chaque arme.</summary>
        public static string Famille(string id)
        {
            switch (id)
            {
                case "masse": case "batte": case "pioche": case "pioche_pierre": return "lourd";
                case "machette": case "epee": case "couteau": case "couteau_os": return "lame";
                case "lance": case "lance_pierre": return "pique";
                default: return "taille";
            }
        }
    }
}
