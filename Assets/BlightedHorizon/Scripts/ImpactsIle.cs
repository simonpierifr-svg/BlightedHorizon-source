using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
    /// <summary>Couronnes d'eau autour de la caméra quand il pleut, partout sauf dans la rue de Harlow (Eclaboussures s'en charge).
    /// Les points d'impact viennent de rayons tirés du ciel : rien sous un toit ni sous l'eau.</summary>
    public sealed class ImpactsIle : MonoBehaviour
    {
        const float Rayon = 13f, ParSeconde = 480f, Vie = 2.2f, EclatJour = 0.32f, AmbianteNits = 0.10f, Albedo = 0.18f;
        const int Max = 170, RayonsParImage = 7;
        struct Impact { public Vector3 p; public float distance, fin, force; public Color lumiere; }
        readonly Impact[] impacts = new Impact[160];
        readonly List<Light> lampes = new List<Light>(24), tampon = new List<Light>(24);
        ParticleSystem couronnes; Material matiere; ParticleSystem.EmitParams ep; System.Random alea = new System.Random(77);
        float reste, inventaire, echelle = 8f, pic; int tour; Transform racine;
        static readonly int IdIntensite = Shader.PropertyToID("_Intensity"), IdPlancher = Shader.PropertyToID("_Plancher");

        float R(float a, float b) => a + (b - a) * (float)alea.NextDouble();

        public static void Creer(Transform parent)
        {
            var t = Resources.Load<Texture2D>("Rue/Eclaboussures/couronnes");
            if (!Application.isPlaying || Kenney.On || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || t == null) return;
            var o = new GameObject("Impacts de pluie"); o.transform.SetParent(parent, false);
            var c = o.AddComponent<ImpactsIle>(); c.racine = parent; c.Preparer(o, t);
        }

        void Preparer(GameObject o, Texture2D t)
        {
            matiere = Mats.Particles(additive: true, intensity: 8f, light: true); matiere.name = "Impacts de pluie"; Mats.ParticleTexture(matiere, t);
            couronnes = o.AddComponent<ParticleSystem>(); couronnes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = couronnes.main; m.loop = true; m.playOnAwake = false; m.startSpeed = 0f; m.startSize3D = true; m.maxParticles = Max;
            m.simulationSpace = ParticleSystemSimulationSpace.World; m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var e = couronnes.emission; e.enabled = false; var s = couronnes.shape; s.enabled = false;
            var a = couronnes.textureSheetAnimation; a.enabled = true; a.mode = ParticleSystemAnimationMode.Grid; a.numTilesX = 8; a.numTilesY = 4;
            a.animation = ParticleSystemAnimationType.SingleRow; a.rowMode = ParticleSystemAnimationRowMode.Random; a.cycleCount = 1;
            a.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.999f));
            var r = o.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = matiere; r.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            couronnes.Play();
        }

        void LateUpdate()
        {
            float pluie = Weather.I != null ? Weather.I.Rain : 0f; Camera cam = Camera.main;
            if (pluie < 0.03f || cam == null || Zones.Underground(cam.transform.position)) return;
            RuePluie rue = RuePluie.I;
            if (rue != null && rue.Active && rue.Contexte != null && rue.Contexte.Force > 0.5f && rue.Contexte.Distance < 8f) return;
            Vector3 c = cam.transform.position, av = cam.transform.forward; av.y = 0f;
            float nuit = DayNightCycle.Instance != null ? DayNightCycle.Instance.Night01 : 0f, dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (Time.unscaledTime > inventaire) { inventaire = Time.unscaledTime + 1.5f; Inventaire(c); }
            pic = Mathf.Max(1f, pic * Mathf.Exp(-0.5f * dt)); echelle = Mathf.Lerp(echelle, pic, 1f - Mathf.Exp(-3f * dt));
            matiere.SetFloat(IdIntensite, echelle); matiere.SetFloat(IdPlancher, EclatJour * (1f - nuit));

            float cap = Mathf.Atan2(av.x, av.z);
            for (int k = 0; k < RayonsParImage; k++)
            {
                float r = Rayon * Mathf.Pow(R(0f, 1f), 0.72f), a = R(0f, 1f) < 0.75f ? cap + R(-1f, 1f) : R(0f, 6.2832f);
                tour = (tour + 1) % impacts.Length; ref Impact p = ref impacts[tour]; p.fin = 0f;
                if (!Physics.Raycast(new Vector3(c.x + Mathf.Sin(a) * r, c.y + 30f, c.z + Mathf.Cos(a) * r), Vector3.down, out RaycastHit h, 45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (h.normal.y < 0.4f || h.rigidbody != null || h.collider is CharacterController || h.point.y > c.y + 0.2f || h.point.y < 0.05f) continue;
                p.p = h.point + Vector3.up * 0.02f; p.distance = Vector3.Distance(p.p, c); if (p.distance < 0.5f) continue;
                // l'herbe et la terre avalent la goutte : couronne plus discrète que sur le dur
                p.force = h.collider is TerrainCollider ? 0.55f : 1f; p.lumiere = Lumiere(p.p + Vector3.up * 0.05f, c); p.fin = Time.time + Vie;
            }
            reste = Mathf.Min(reste + ParSeconde * pluie * dt, 40f);
            while (reste >= 1f)
            {
                reste -= 1f; int i = alea.Next(impacts.Length); if (impacts[i].fin < Time.time) continue;
                Impact p = impacts[i]; float u = R(0f, 1f), bord = 1f - Mathf.SmoothStep(0f, 1f, (p.distance - 9.5f) / 3.5f), t = Mathf.Lerp(0.055f, 0.13f, u * u) * (1f + p.distance * 0.04f) * (0.7f + 0.3f * p.force);
                Vector3 q = p.p; if (p.force >= 1f) { q.x += R(-0.1f, 0.1f); q.z += R(-0.1f, 0.1f); }
                ep.position = new Vector3(q.x, q.y + t * 0.37f, q.z); ep.velocity = Vector3.zero; ep.startSize3D = new Vector3(t, t, t); ep.startLifetime = R(0.22f, 0.32f);
                float kj = 1f / Mathf.Max(echelle, 0.01f), jour = 1f - nuit;
                var col = new Color(Mathf.Min(1f, p.lumiere.r * kj + 0.62f * jour), Mathf.Min(1f, p.lumiere.g * kj + 0.67f * jour), Mathf.Min(1f, p.lumiere.b * kj + 0.72f * jour)).gamma;
                col.a = Mathf.Clamp01(R(0.45f, 0.9f) * bord * p.force); ep.startColor = col; couronnes.Emit(ep, 1);
            }
        }

        void Inventaire(Vector3 c)
        {
            lampes.Clear();
            void Garder() { foreach (Light l in tampon) if (l != null && l.isActiveAndEnabled && l.type != LightType.Directional && l.intensity > 0f) lampes.Add(l); }
            var pc = GameManager.I != null ? GameManager.I.LocalPlayer : null;
            if (pc != null) { pc.GetComponentsInChildren(false, tampon); Garder(); }
            if (LampesIle.I != null) { LampesIle.I.GetComponentsInChildren(false, tampon); Garder(); }
        }

        /// Lumière renvoyée par une goutte (nits), renforcée à contre-jour.
        Color Lumiere(Vector3 p, Vector3 oeil)
        {
            Vector3 vue = (oeil - p).normalized; Color t = new Color(0.75f, 0.9f, 1.15f) * AmbianteNits;
            foreach (Light l in lampes)
            {
                if (l == null) continue;
                Vector3 d = p - l.transform.position; float d2 = d.sqrMagnitude, p2 = l.range * l.range; if (d2 >= p2) continue;
                float f = 1f - d2 / p2 * (d2 / p2), k = f * f / Mathf.Max(d2, 0.25f); d /= Mathf.Sqrt(Mathf.Max(d2, 1e-4f));
                if (l.type == LightType.Spot) k *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Mathf.Cos(l.spotAngle * 0.5f * Mathf.Deg2Rad), Mathf.Cos(l.innerSpotAngle * 0.5f * Mathf.Deg2Rad), Vector3.Dot(d, l.transform.forward)));
                float contre = Mathf.Max(0f, Vector3.Dot(d, vue)); contre *= contre; k *= Albedo * (0.35f + 1.6f * contre * contre) * l.intensity;
                t += l.color.linear * k;
            }
            float max = Mathf.Max(t.r, Mathf.Max(t.g, t.b)); t *= 1f / (1f + max / 50f); pic = Mathf.Max(pic, max / (1f + max / 50f)); return t;
        }

        void OnDestroy() { if (matiere != null) Destroy(matiere); }
    }
}
