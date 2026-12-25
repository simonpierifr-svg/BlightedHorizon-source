using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Éclairage de nuit des lieux (la rue de Harlow a le sien) : réverbères, lampes accrochées aux poteaux électriques, lampes des portails, hangars et halles.
    /// Une partie se rallume la nuit, quelques-unes grésillent, le reste est mort.
    /// Les verres luisent tous ; une petite réserve de vraies lumières suit les lampes les plus proches de la caméra.
    /// </summary>
    public sealed class LampesIle : MonoBehaviour
    {
        const int Reserve = 10, ReserveBasse = 5, Ombres = 3;
        const float Lumens = 4200f, Angle = 124f, Coeur = 40f, Portee = 14f, Loin = 95f, Nits = 130f;
        /// Lampe de poteau : hauteur du bras, avancée vers la route ; part de poteaux équipés près d'un lieu et en pleine route.
        const float HautBras = 4.75f, Bras = 1.5f, PresDunLieu = 0.8f, EnRoute = 0.16f;
        /// Parts de lampes vivantes, et de grésillantes parmi les vivantes.
        const float Vivantes = 0.62f, Gresillent = 0.18f;
        static readonly Color Froid = new Color32(0xCF, 0xE4, 0xFF, 255), Sodium = new Color32(0xFF, 0xB2, 0x57, 255);
        static readonly int IdLueur = Shader.PropertyToID("_EmissiveColor");

        sealed class Lampe
        {
            public Vector3 tete, avant; public bool sodium, gresille; public float phase, distance, lumens = Lumens, portee = Portee; public int rang;
            public readonly List<(Renderer r, Material[] jour, Material[] nuit)> verres = new List<(Renderer, Material[], Material[])>();
        }
        sealed class Feu { public Light l; public HDAdditionalLightData hd; public Lampe lampe; public float force, ombre; }

        readonly List<Lampe> lampes = new List<Lampe>(); readonly List<Lampe> proches = new List<Lampe>(); Feu[] feux;
        Material eteint; readonly Material[] verre = new Material[4];      // froid, sodium, puis les mêmes grésillants
        bool allumees; float choix; Vector3 dernier = Vector3.one * 1e6f;
        public static LampesIle I { get; private set; }

        public static void Creer(WorldGenerator monde, Transform parent)
        {
            if (!Application.isPlaying || Kenney.On || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var o = new GameObject("Réverbères de l'île"); o.transform.SetParent(parent, false);
            I = o.AddComponent<LampesIle>(); I.Preparer(monde, parent);
        }

        void Preparer(WorldGenerator monde, Transform racine)
        {
            Transform rue = RuePluie.I != null && RuePluie.I.Contexte != null ? RuePluie.I.Contexte.racine : null;
            for (int i = 0; i < 4; i++) verre[i] = Reverberes.Lueur(new Color(0.75f, 0.74f, 0.7f), 0.55f);
            eteint = Mats.Lit(new Color(0.42f, 0.41f, 0.38f), 0.6f); Bouts();
            var poteaux = new List<Transform>();
            foreach (Transform groupe in racine)
                foreach (Transform t in groupe)
                {
                    if (t.name.StartsWith("poteau_elec", System.StringComparison.Ordinal)) { poteaux.Add(t); continue; }
                    if (!t.name.StartsWith("street_lamp", System.StringComparison.Ordinal)) continue;
                    if (rue != null) { Vector3 p = rue.InverseTransformPoint(t.position); if (Mathf.Abs(p.z) < 6.8f && Mathf.Abs(p.x) <= RueContexte.DemiLongueur) continue; }
                    Ajouter(t);
                }
            foreach (Transform t in poteaux) Poteau(monde, t);
            foreach (LampeDeLieu l in racine.GetComponentsInChildren<LampeDeLieu>(true)) Lieu(l);
            Facades(monde);
            feux = new Feu[Reserve];
            for (int i = 0; i < Reserve; i++)
            {
                var o = new GameObject("Lumière de réverbère"); o.transform.SetParent(transform, false);
                float cd = Reverberes.Candelas(Lumens, Angle);
                var f = new Feu { l = Lights.Spot(o, Froid, cd, Portee, Angle, Coeur, shadows: false) };
                f.l.lightUnit = LightUnit.Candela; f.l.intensity = cd; f.l.useColorTemperature = false; f.hd = o.GetComponent<HDAdditionalLightData>();
                if (f.hd != null) { f.hd.affectsVolumetric = true; f.hd.volumetricDimmer = 1f; f.hd.volumetricFadeDistance = 110f; f.hd.shadowNearPlane = 0.35f; f.hd.shadowFadeDistance = 45f; }
                f.l.enabled = false; feux[i] = f;
            }
            Debug.Log("ILE réverbères rallumés : " + lampes.Count);
        }

        Mesh bras, cloche; Material metal, reflet;

        void Bouts()
        {
            metal = Mats.Lit(new Color(0.055f, 0.06f, 0.06f), 0.45f, 0.35f); reflet = Mats.Lit(new Color(0.6f, 0.6f, 0.57f), 0.35f); cloche = Reverberes.Cloche();
            var m = new MeshBuilder(1); Vector3 a = new Vector3(0f, -0.55f, 0.08f);
            m.Cylinder(0, new Vector3(0f, -0.62f, 0f), new Vector3(0f, -0.62f, 0.16f), 0.05f, 0.05f, 8);
            // col de cygne : part du poteau, monte, redescend vers la route
            for (int i = 1; i <= 9; i++)
            {
                float u = i / 9f; Vector3 b = new Vector3(0f, -0.55f + 0.62f * Mathf.Sin(u * Mathf.PI * 0.62f), 0.08f + (Bras - 0.08f) * u);
                m.Cylinder(0, a, b, 0.026f, 0.026f, 7); a = b;
            }
            hautBras = a.y; bras = m.Build("Bras de lampe");
        }
        float hautBras;

        GameObject Objet(string nom, Mesh m, Vector3 p, Quaternion r, float echelle, params Material[] mats)
        {
            var o = new GameObject(nom); o.transform.SetParent(transform, false); o.transform.SetPositionAndRotation(p, r); o.transform.localScale = Vector3.one * echelle;
            o.AddComponent<MeshFilter>().sharedMesh = m; var rd = o.AddComponent<MeshRenderer>(); rd.sharedMaterials = mats; rd.shadowCastingMode = ShadowCastingMode.Off;
            return o;
        }

        static float Tirage(Vector3 p, int k)
        {
            uint h = (uint)(Mathf.RoundToInt(p.x * 10f) * 73856093 ^ Mathf.RoundToInt(p.z * 10f) * 19349663 ^ k * 83492791); h ^= h >> 13; h *= 1274126177u; h ^= h >> 16; return (h & 4095) / 4096f;
        }

        /// Lampe à abat-jour ; le verre s'allume la nuit si elle vit. `pince` : point d'accroche.
        void Suspension(Vector3 pince, float echelle, Lampe l)
        {
            var rd = Objet("Lampe", cloche, pince, Quaternion.identity, echelle, metal, reflet, eteint).GetComponent<MeshRenderer>();
            if (l == null) return;
            l.tete = pince + Vector3.down * (0.9f * echelle); l.verres.Add((rd, rd.sharedMaterials, new[] { metal, reflet, verre[(l.sodium ? 1 : 0) + (l.gresille ? 2 : 0)] })); lampes.Add(l);
        }

        void Poteau(WorldGenerator w, Transform t)
        {
            Vector3 p = t.position; bool lieu = false;
            foreach (Poi q in w.Pois) if (new Vector2(q.position.x - p.x, q.position.z - p.z).magnitude < q.radius + 18f) { lieu = true; break; }
            float a = Tirage(p, 1); if (a > (lieu ? PresDunLieu : EnRoute)) return;
            Vector3 d = Vector3.ProjectOnPlane(t.right, Vector3.up).normalized; if (d.sqrMagnitude < 0.5f) return;
            if (w.RoadDistAt(p.x - d.x * 3f, p.z - d.z * 3f) < w.RoadDistAt(p.x + d.x * 3f, p.z + d.z * 3f)) d = -d;
            Quaternion r = Quaternion.LookRotation(d); Vector3 haut = p + t.up * HautBras; Objet("Bras de lampe", bras, haut, r, 1f, metal);
            bool vit = Tirage(p, 2) < (lieu ? 0.72f : 0.5f);
            Suspension(haut + d * Bras + Vector3.up * hautBras, 0.72f, vit ? new Lampe { avant = Vector3.zero, sodium = Tirage(p, 3) < 0.7f, gresille = Tirage(p, 4) < Gresillent, phase = a * 60f, lumens = 1300f, portee = 15f } : null);
        }

        void Lieu(LampeDeLieu q)
        {
            Vector3 p = q.transform.position, pince = p + Vector3.up * 0.6f, fixe = q.transform.TransformPoint(q.attache);
            if (q.attache.sqrMagnitude > 0.01f)
            {
                var m = new MeshBuilder(1); m.Cylinder(0, Vector3.zero, pince - fixe, 0.024f, 0.024f, 7); m.Cylinder(0, Vector3.zero, (pince - fixe).normalized * 0.05f, 0.06f, 0.06f, 8);
                Objet("Bras de lampe", m.Build("Bras de lampe"), fixe, Quaternion.identity, 1f, metal);
            }
            Suspension(pince, 0.7f, new Lampe { avant = Vector3.zero, sodium = true, phase = Tirage(p, 5) * 60f, lumens = q.lumens, portee = q.portee });
        }

        /// Appliques sous les fenêtres d'étage, là où aucune lampe n'éclaire à la ronde : bases, fermes, terminal, aérodrome.
        void Facades(WorldGenerator w)
        {
            int n = 0; var bas = new Dictionary<Transform, float>();
            foreach (var v in w.Vitres) if (v.batiment != null && (!bas.TryGetValue(v.batiment, out float y) || v.bas.y < y)) bas[v.batiment] = v.bas.y;
            foreach (var v in w.Vitres)
            {
                if (v.batiment == null || v.bas.y > bas[v.batiment] + 0.5f || Tirage(v.bas, 6) > 0.8f) continue;
                Vector3 fixe = v.bas + Vector3.down * 0.3f + v.dehors * 0.1f, pince = fixe + v.dehors * 0.65f + Vector3.up * 0.12f; Poi q = w.PoiAt(v.bas, 12f);
                if (q != null && q.id.StartsWith("harlow", System.StringComparison.Ordinal)) continue;
                bool pris = false; foreach (Lampe l in lampes) if ((l.tete - pince).sqrMagnitude < 19f * 19f) { pris = true; break; }
                if (pris) continue;
                var m = new MeshBuilder(1); m.Cylinder(0, Vector3.zero, pince - fixe, 0.022f, 0.022f, 7); m.Cylinder(0, Vector3.zero, v.dehors * 0.04f, 0.07f, 0.07f, 8);
                Objet("Bras de lampe", m.Build("Bras de lampe"), fixe, Quaternion.identity, 1f, metal);
                Suspension(pince, 0.62f, new Lampe { avant = v.dehors * 0.4f, sodium = Tirage(v.bas, 3) < 0.65f, gresille = Tirage(v.bas, 4) < Gresillent, phase = Tirage(v.bas, 5) * 60f, lumens = 1100f, portee = 14f }); n++;
            }
            Debug.Log("ILE appliques de façade : " + n);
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
            // réapparition ou saut d'un lieu à l'autre : les lumières suivent tout de suite, sans fondu
            Vector3 oeil = cam.transform.position; bool saut = (oeil - dernier).sqrMagnitude > 30f * 30f; dernier = oeil;
            if (saut) { choix = 0f; foreach (Feu f in feux) { f.lampe = null; f.force = f.ombre = 0f; } }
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
                        f.lampe = l; if (saut) f.force = f.ombre = 1f; f.l.color = l.sodium ? Sodium : Froid;
                        f.l.transform.SetPositionAndRotation(l.tete + l.avant * 0.32f + Vector3.down * 0.05f, Quaternion.LookRotation((Vector3.down + l.avant * 0.3f).normalized, l.avant.sqrMagnitude > 0.1f ? l.avant : Vector3.forward)); f.l.range = l.portee;
                        break;
                    }
                }
                bool vu = f.lampe != null && f.force > 0.004f;
                if (f.l.enabled != vu) f.l.enabled = vu;
                if (!vu) continue;
                // ombres pour les trois plus proches seulement, en fondu
                f.ombre = Mathf.MoveTowards(f.ombre, garde && f.lampe.rang < Ombres && PlayerPrefsQualite >= 1 ? 1f : 0f, Time.deltaTime * 1.5f);
                LightShadows s = f.ombre > 0.01f ? LightShadows.Soft : LightShadows.None; if (f.l.shadows != s) f.l.shadows = s;
                if (f.hd != null) { f.hd.shadowDimmer = f.ombre; f.hd.volumetricShadowDimmer = f.ombre; }
                f.l.intensity = Reverberes.Candelas(f.lampe.lumens, Angle) * nuit * f.force * (f.lampe.gresille ? tremble : 0.985f + 0.015f * Mathf.Sin(t * 11f + f.lampe.phase));
            }
        }

        static int PlayerPrefsQualite => GraphicsOptions.I != null ? GraphicsOptions.I.quality : 2;

        void Choisir(Vector3 c)
        {
            proches.Clear();
            foreach (Lampe l in lampes) { l.distance = (l.tete - c).magnitude; if (l.distance < Loin) proches.Add(l); }
            proches.Sort((a, b) => a.distance.CompareTo(b.distance));
            int n = PlayerPrefsQualite >= 2 ? Reserve : ReserveBasse; if (proches.Count > n) proches.RemoveRange(n, proches.Count - n);
            for (int i = 0; i < proches.Count; i++) proches[i].rang = i;
        }

        /// Pour le journal des essais : chaque lumière, sa lampe, sa force.
        public string Etat()
        {
            var b = new System.Text.StringBuilder(); Camera c = Camera.main; if (feux == null || c == null) return "";
            foreach (Feu f in feux) b.Append(f.lampe == null ? " -" : " " + f.lampe.distance.ToString("0") + "m/r" + f.lampe.rang + "/f" + f.force.ToString("0.0") + "/o" + f.ombre.ToString("0.0") + "/" + f.l.intensity.ToString("0") + "cd" + (f.l.enabled ? "" : "!") + "/y" + (f.lampe.tete.y - c.transform.position.y).ToString("0.0"));
            return b.ToString();
        }

        void OnDestroy() { if (I == this) I = null; foreach (Material m in verre) if (m != null) Destroy(m); }
    }

    /// Lampe posée par un ouvrage (portail, hangar, halle). LampesIle lui donne son abat-jour et sa lumière.
    public sealed class LampeDeLieu : MonoBehaviour
    {
        public float lumens = 3500f, portee = 18f;
        /// Point d'accroche du bras, dans le repère de la lampe ; zéro : pend au toit.
        public Vector3 attache;
    }
}
