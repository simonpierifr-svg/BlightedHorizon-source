using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>État commun de la rue de Harlow sous la pluie. Rempli chaque image par RuePluie, lu par tous les éléments.</summary>
    public sealed class RueContexte
    {
        public WorldGenerator monde;
        /// Racine placée au centre de la ville et tournée comme le plan : positions locales = coordonnées du plan (x le long de la rue, z vers la mairie).
        public Transform racine;
        /// 0 = jour, 1 = pleine nuit.
        public float Nuit;
        /// Force de la pluie dans la rue, 0 à 1.
        public float Pluie;
        /// Humidité des surfaces, 0 à 1 (sèche lentement après la pluie).
        public float Mouille;
        /// Mise en route générale : 0 loin de la rue ou en plein jour sec, 1 quand tout doit être visible.
        public float Force;
        /// Position de la caméra en coordonnées du plan, et distance au bord de la rue (0 dedans).
        public Vector3 Camera;
        public float Distance;
        /// La caméra est sous un toit : pas de pluie devant les yeux.
        public bool Abri;
        /// Qualité graphique du joueur, 0 (basse) à 4 (ultra).
        public int Qualite;
        public float Temps, Dt;

        /// Vent de la pluie, en m/s dans le repère du plan : commun aux gouttes, aux filets et à la vapeur.
        public static readonly Vector3 Vent = new Vector3(1.1f, 0f, -0.5f);

        /// Demi-longueur de la rue, demi-largeur de la chaussée, bord extérieur des trottoirs, alignement des façades.
        public const float DemiLongueur = 72f, DemiChaussee = 3.6f, BordTrottoir = 6f, Facade = 7f;
        /// Dessus des trottoirs au-dessus du centre du lieu.
        public const float HautTrottoir = 0.13f;

        /// Hauteur du sol (terrain) en coordonnées du plan.
        public float Sol(float x, float z)
        {
            Vector3 m = racine.TransformPoint(new Vector3(x, 0f, z));
            return monde.HeightAt(m.x, m.z) - racine.position.y;
        }

        /// Objet vide rangé sous la racine, en coordonnées du plan ; lacet 0 = regarde vers +z.
        public GameObject Vide(string nom, Vector3 plan, float lacet = 0f, Transform parent = null)
        {
            var o = new GameObject(nom);
            o.transform.SetParent(parent != null ? parent : racine, false);
            o.transform.localPosition = plan;
            o.transform.localRotation = Quaternion.Euler(0f, lacet, 0f);
            return o;
        }
    }

    /// <summary>Un élément de la rue. Construire : une fois, à la fin de la génération. Animer : chaque image, seulement si Force > 0.</summary>
    public interface IElementRue
    {
        void Construire(RueContexte c);
        void Animer(RueContexte c);
        /// Appelé une fois quand la rue s'endort (Force revient à 0) : tout remettre comme avant.
        void Eteindre(RueContexte c);
    }

    /// <summary>Un bâtiment du front de rue, en coordonnées du plan.</summary>
    public readonly struct FacadeRue
    {
        public readonly string nom; public readonly float x, largeur, hauteur, z; public readonly bool nord;
        public FacadeRue(string nom, float x, float largeur, float hauteur, float z, bool nord) { this.nom = nom; this.x = x; this.largeur = largeur; this.hauteur = hauteur; this.z = z; this.nord = nord; }
        /// Direction de la rue vue de la façade : -1 côté nord, +1 côté sud (axe z du plan).
        public float Vers => nord ? -1f : 1f;
        /// Lacet d'un objet posé sur la façade et tourné vers la rue.
        public float Lacet => nord ? 180f : 0f;

        public static readonly FacadeRue[] Toutes =
        {
            new FacadeRue("immeuble_no", -58f, 14f, 16.4f, 7f, true), new FacadeRue("boulangerie", -43f, 11f, 6.6f, 7f, true), new FacadeRue("cafe", -19f, 11f, 9.8f, 7f, true),
            new FacadeRue("mairie", 0f, 22f, 10f, 19.5f, true), new FacadeRue("banque", 19f, 11f, 9.8f, 7f, true), new FacadeRue("cinema", 46f, 16f, 10f, 7f, true), new FacadeRue("pharmacie", 61.5f, 11f, 9.8f, 7f, true),
            new FacadeRue("poste", -62f, 11f, 6.6f, -7f, false), new FacadeRue("garage", -46f, 17f, 5.4f, -7f, false), new FacadeRue("hotel", -15f, 17f, 16.4f, -7f, false), new FacadeRue("epicerie", 1f, 11f, 6.6f, -7f, false),
            new FacadeRue("immeuble_se", 16.5f, 15f, 19.6f, -7f, false), new FacadeRue("pompiers", 45.5f, 17f, 7f, -7f, false), new FacadeRue("gendarmerie", 62f, 12f, 9.8f, -7f, false)
        };
    }
}
