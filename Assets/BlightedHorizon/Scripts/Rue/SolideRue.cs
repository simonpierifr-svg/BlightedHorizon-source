using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Objet plein de la rue qui n'existe que rue allumée (baril, épave, barrage, câble, lampe suspendue, fenêtre). Il n'apparaît ou ne disparaît
    /// que si le joueur ne peut pas le voir changer : caméra à plus de 60 m de la rue, objet hors champ, ou saut de la caméra, de l'heure ou du temps.
    /// Sa lumière et ses flammes suivent Force, multipliée par Presence qui monte en fondu une fois l'objet là.
    /// </summary>
    public sealed class SolideRue
    {
        /// Distance à la rue au-delà de laquelle tout peut changer, marge autour de l'objet, durée du fondu, déplacement qui compte pour un saut.
        const float Loin = 60f, Marge = 2f, Fondu = 1.5f, Saut = 12f;

        static readonly List<SolideRue> tous = new List<SolideRue>();
        static readonly Plane[] plans = new Plane[6];
        static Vector3 oeil; static bool connu;

        readonly Renderer[] rendus; readonly List<Collider> durs = new List<Collider>(); readonly Bounds boite; readonly bool nuit;

        public bool Visible { get; private set; }
        /// 0 = absent, 1 = là depuis plus de 1,5 s.
        public float Presence { get; private set; }

        SolideRue(List<Renderer> l, bool nuit)
        {
            this.nuit = nuit; rendus = l.ToArray();
            if (rendus.Length > 0) { boite = rendus[0].bounds; foreach (Renderer r in rendus) boite.Encapsulate(r.bounds); }
            // les boîtes d'un objet absent sont coupées ; celles que son modèle avait déjà éteintes le restent
            foreach (Renderer r in rendus) foreach (Collider k in r.GetComponentsInParent<Collider>(true)) if (k.enabled && k is BoxCollider && k.name.EndsWith("(rue)") && !durs.Contains(k)) durs.Add(k);
            boite.Expand(2f * Marge);
            Montrer(false); tous.Add(this);
        }

        /// Un objet et tout ce qu'il contient à cet instant. nuit : seulement visible la nuit.
        public static SolideRue Creer(Transform t, bool nuit = false) => new SolideRue(new List<Renderer>(t.GetComponentsInChildren<Renderer>(true)), nuit);

        /// Tous les enfants de `parent` à partir du rang `premier`, en un seul bloc.
        public static SolideRue Creer(Transform parent, int premier)
        {
            var l = new List<Renderer>();
            for (int i = premier; i < parent.childCount; i++) l.AddRange(parent.GetChild(i).GetComponentsInChildren<Renderer>(true));
            return new SolideRue(l, false);
        }

        public static void Vider() { tous.Clear(); connu = false; }

        void Montrer(bool oui)
        {
            Visible = oui; Presence = 0f;
            // coupe image et ombre sans toucher à « enabled », que l'élément garde pour lui
            for (int i = 0; i < rendus.Length; i++) if (rendus[i] != null) rendus[i].forceRenderingOff = !oui;
            foreach (Collider k in durs) if (k != null) k.enabled = oui;
        }

        /// Chaque image, même rue endormie. voulu : la rue est allumée ; saut : l'heure ou la météo vient de changer d'un coup.
        public static void Suivre(Camera cam, bool voulu, float nuit, float distance, float dt, bool saut)
        {
            Vector3 p = cam.transform.position;
            bool libre = saut || !connu || distance > Loin || (p - oeil).sqrMagnitude > Saut * Saut, lus = false;
            oeil = p; connu = true;
            for (int i = 0; i < tous.Count; i++)
            {
                SolideRue s = tous[i]; bool but = voulu && (!s.nuit || nuit > 0.02f);
                // jamais un objet dur sur le joueur
                if (but && !s.Visible && s.durs.Count > 0 && s.boite.Contains(p)) continue;
                if (but != s.Visible)
                {
                    if (!libre && !lus) { lus = true; GeometryUtility.CalculateFrustumPlanes(cam, plans); }
                    if (libre || !GeometryUtility.TestPlanesAABB(plans, s.boite)) { s.Montrer(but); if (libre && but) s.Presence = 1f; }
                }
                else if (but && s.Presence < 1f) s.Presence = Mathf.Min(1f, s.Presence + dt / Fondu);
            }
        }

        public static string Bilan()
        {
            int n = 0, d = 0; foreach (SolideRue s in tous) { if (s.Visible) n++; foreach (Collider k in s.durs) if (k != null && k.enabled) d++; } return n + "/" + tous.Count + ", boîtes " + d;
        }
    }
}
