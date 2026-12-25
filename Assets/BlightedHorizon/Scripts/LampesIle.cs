using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Réverbères des autres lieux (la rue de Harlow a les siens) : une partie se rallume la nuit, quelques-uns grésillent, le reste est mort.
    /// Les verres luisent tous ; une petite réserve de vraies lumières suit les lampes les plus proches de la caméra.
    /// </summary>
    public sealed class LampesIle : MonoBehaviour
    {
        const int Reserve = 9, ReserveBasse = 5, Ombres = 2;
        const float Lumens = 4200f, Angle = 124f, Coeur = 40f, Portee = 14f, Loin = 85f, Nits = 130f;
        /// Parts de lampes vivantes, et de grésillantes parmi les vivantes.
        const float Vivantes = 0.62f, Gresillent = 0.18f;
        static readonly Color Froid = new Color32(0xCF, 0xE4, 0xFF, 255), Sodium = new Color32(0xFF, 0xB2, 0x57, 255);
        static readonly int IdLueur = Shader.PropertyToID("_EmissiveColor");

        sealed class Lampe
        {
            public Vector3 tete, avant; public bool sodium, gresille; public float phase, distance;
            public readonly List<(Renderer r, Material[] jour, Material[] nuit)> verres = new List<(Renderer, Material[], Material[])>();
        }
        sealed class Feu { public Light l; public HDAdditionalLightData hd; public Lampe lampe; public float force; }

        readonly List<Lampe> lampes = new List<Lampe>(); readonly List<Lampe> proches = new List<Lampe>(); Feu[] feux;
        readonly Material[] verre = new Material[4];      // froid, sodium, puis les mêmes grésillants
        bool allumees; float choix;
        public static LampesIle I { get; private set; }

        public static void Creer(WorldGenerator monde, Transform parent)
        {
            if (!Application.isPlaying || Kenney.On || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var o = new GameObject("Réverbères de l'île"); o.transform.SetParent(parent, false);
            I = o.AddComponent<LampesIle>(); I.Preparer(parent);
        }

        void Preparer(Transform racine)
        {
            Transform rue = RuePluie.I != null && RuePluie.I.Contexte != null ? RuePluie.I.Contexte.racine : null;
            for (int i = 0; i < 4; i++) verre[i] = Reverberes.Lueur(new Color(0.75f, 0.74f, 0.7f), 0.55f);
            foreach (Transform groupe in racine)
                foreach (Transform t in groupe)
                {
                    if (!t.name.StartsWith("street_lamp", System.StringComparison.Ordinal)) continue;
                    if (rue != null) { Vector3 p = rue.InverseTransformPoint(t.position); if (Mathf.Abs(p.z) < 6.8f && Mathf.Abs(p.x) <= RueContexte.DemiLongueur) continue; }
                    Ajouter(t);
                }
            feux = new Feu[Reserve];
            for (int i = 0; i < Reserve; i++)
            {
                var o = new GameObject("Lumière de réverbère"); o.transform.SetParent(transform, false);
                float cd = Reverberes.Candelas(Lumens, Angle);
                var f = new Feu { l = Lights.Spot(o, Froid, cd, Portee, Angle, Coeur, shadows: i < Ombres) };
                f.l.lightUnit = LightUnit.Candela; f.l.intensity = cd; f.l.useColorTemperature = false; f.hd = o.GetComponent<HDAdditionalLightData>();
                if (f.hd != null) { f.hd.affectsVolumetric = true; f.hd.volumetricDimmer = 1f; f.hd.volumetricFadeDistance = 110f; f.hd.shadowNearPlane = 0.3f; }
                f.l.enabled = false; feux[i] = f;
            }
            Debug.Log("ILE réverbères rallumés : " + lampes.Count);
        }

        void Ajouter(Transform t)
        {
            // tirage selon la place : la même île a toujours les mêmes lampes
            uint h = (uint)(Mathf.RoundToInt(t.position.x * 10f) * 73856093 ^ Mathf.RoundToInt(t.position.z * 10f) * 19349663); h ^= h >> 13; h *= 1274126177u; h ^= h >> 16;
            float a = (h & 1023) / 1024f, b = (h >> 10 & 1023) / 1024f;
            if (a > Vivantes) return;
            Vector3 av = t.forward; av.y = 0f;
            var l = new Lampe { avant = av.sqrMagnitude > 0.01f ? av.normalized : Vector3.forward, sodium = (h >> 21 & 3) != 0, gresille = b < Gresillent, phase = b * 50f };
            Material m = verre[(l.sodium ? 1 : 0) + (l.gresille ? 2 : 0)]; bool tete = false;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
            {
                Mesh me = Reverberes.Maillage(r); Material[] jour = r.sharedMaterials;
                if (me == null || jour.Length != 3 || !Reverberes.Morceaux(me, out int ampoule, out int v)) continue;
                var nuit = (Material[])jour.Clone(); nuit[ampoule] = m; nuit[v] = m; l.verres.Add((r, jour, nuit));
                if (!tete) { tete = true; l.tete = r.transform.TransformPoint(me.GetSubMesh(ampoule).bounds.center); }
            }
            if (tete) lampes.Add(l);
        }

        void LateUpdate()
        {
            if (feux == null || lampes.Count == 0) return;
            Camera cam = Camera.main; float nuit = DayNightCycle.Instance != null ? DayNightCycle.Instance.Night01 : 0f;
            bool on = nuit > 0.05f;
            if (on != allumees)
            {
                allumees = on;
                foreach (Lampe l in lampes) foreach (var v in l.verres) if (v.r != null) v.r.sharedMaterials = on ? v.nuit : v.jour;
                if (!on) foreach (Feu f in feux) { f.l.enabled = false; f.lampe = null; f.force = 0f; }
            }
            if (!on || cam == null) return;
            float t = Time.time, tremble = Reverberes.Gresillement(t);
            for (int i = 0; i < 4; i++)
            {
                Color e = ((i & 1) == 1 ? Sodium : Froid).linear * (Nits * nuit * (i >= 2 ? tremble : 1f)); e.a = 1f; verre[i].SetColor(IdLueur, e);
            }
            if (Time.unscaledTime >= choix) { choix = Time.unscaledTime + 0.3f; Choisir(cam.transform.position); }
            foreach (Feu f in feux)
            {
                // une lumière qui change de lampe s'éteint d'abord : pas de saut visible
                bool garde = f.lampe != null && proches.Contains(f.lampe);
                f.force = Mathf.MoveTowards(f.force, garde ? 1f : 0f, Time.deltaTime * 1.6f);
                if (!garde && f.force <= 0f)
                {
                    f.lampe = null;
                    foreach (Lampe l in proches)
                    {
                        bool prise = false; foreach (Feu g in feux) if (g.lampe == l) prise = true;
                        if (prise) continue;
                        f.lampe = l; f.l.color = l.sodium ? Sodium : Froid;
                        f.l.transform.SetPositionAndRotation(l.tete + l.avant * 0.32f + Vector3.down * 0.05f, Quaternion.LookRotation((Vector3.down + l.avant * 0.3f).normalized, l.avant));
                        break;
                    }
                }
                bool vu = f.lampe != null && f.force > 0.004f;
                if (f.l.enabled != vu) f.l.enabled = vu;
                if (vu) f.l.intensity = Reverberes.Candelas(Lumens, Angle) * nuit * f.force * (f.lampe.gresille ? tremble : 0.985f + 0.015f * Mathf.Sin(t * 11f + f.lampe.phase));
            }
        }

        void Choisir(Vector3 c)
        {
            proches.Clear();
            foreach (Lampe l in lampes) { l.distance = (l.tete - c).magnitude; if (l.distance < Loin) proches.Add(l); }
            proches.Sort((a, b) => a.distance.CompareTo(b.distance));
            int n = PlayerPrefs.GetInt("gfx.qualite", 3) >= 2 ? Reserve : ReserveBasse; if (proches.Count > n) proches.RemoveRange(n, proches.Count - n);
        }

        void OnDestroy() { if (I == this) I = null; foreach (Material m in verre) if (m != null) Destroy(m); }
    }
}
