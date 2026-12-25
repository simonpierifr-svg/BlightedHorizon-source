using System;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Garde la partie fluide sans toucher aux réglages choisis par le joueur.
    /// Herbe : elle est dessinée même derrière les murs ; quand l'image dépasse son budget de triangles, sa portée se resserre, puis se rouvre lentement.
    /// Ombres : la nuit, la lune ne porte plus d'ombres au-delà de NuitOmbres, où on ne les distingue pas.
    /// Essai : -sans-budget coupe tout.
    /// </summary>
    public class BudgetImages : MonoBehaviour
    {
        const float NuitOmbres = 70f, HerbeMin = 0.3f, Cadence = 0.25f;
        static readonly float[] Millions = { 5f, 7f, 9f, 11f, 13f };

        public static float FacteurHerbe { get; private set; } = 1f;
        public static float HerbeVoulue = 60f, OmbresVoulues = 130f;
        public static HDShadowSettings Ombres;

        ProfilerRecorder tris;
        float suite, calme;
        bool coupe;

        void OnEnable()
        {
            coupe = Array.IndexOf(Environment.GetCommandLineArgs(), "-sans-budget") >= 0;
            FacteurHerbe = 1f;
            tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        }

        void OnDisable() { tris.Dispose(); FacteurHerbe = 1f; }

        void Update()
        {
            if (coupe || Time.unscaledTime < suite) return;
            suite = Time.unscaledTime + Cadence;
            DayNightCycle cy = DayNightCycle.Instance;
            if (Ombres != null)
            {
                float portee = Mathf.Lerp(OmbresVoulues, Mathf.Min(OmbresVoulues, NuitOmbres), cy != null ? cy.Night01 : 0f);
                if (Mathf.Abs(Ombres.maxShadowDistance.value - portee) > 0.5f) Ombres.maxShadowDistance.Override(portee);
            }
            Terrain t = GameManager.I != null && GameManager.I.world != null ? GameManager.I.world.Terrain : null;
            if (t == null || !tris.Valid) return;
            float budget = Millions[Mathf.Clamp(GraphicsOptions.I != null ? GraphicsOptions.I.quality : 2, 0, Millions.Length - 1)] * 1e6f, vu = tris.LastValue;
            float f = FacteurHerbe;
            if (vu > budget) { calme = 0f; f *= Mathf.Clamp(Mathf.Sqrt(budget / vu), 0.85f, 0.97f); }
            else if (vu < budget * 0.6f) { calme += Cadence; if (calme > 2f) f += 0.01f; }    // rouverture lente : pas d'aller-retour quand on tourne la tête
            else calme = 0f;
            f = Mathf.Clamp(f, HerbeMin, 1f);
            if (Mathf.Approximately(f, FacteurHerbe)) return;
            FacteurHerbe = f; t.detailObjectDistance = HerbeVoulue * f;
        }
    }
}
