using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>Compteurs de rendu (appels de dessin, lots, triangles) lisibles aussi dans un build normal : F3 et captures.</summary>
    public static class RenderStats
    {
        static ProfilerRecorder draws, setPass, tris;
        static bool started;
        static readonly FrameTiming[] timing = new FrameTiming[1];

        public static void Start()
        {
            if (started) return;
            started = true;
            draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        }

        public static long Triangles { get { Start(); return V(tris); } }

        static long V(ProfilerRecorder r) => r.Valid ? r.LastValue : -1;

        public static bool GpuDriven
        {
            get { var a = GraphicsSettings.currentRenderPipeline as HDRenderPipelineAsset; return a != null && a.gpuResidentDrawerMode != GPUResidentDrawerMode.Disabled; }
        }

        /// <summary>Ligne courte pour l'affichage F3.</summary>
        public static string Hud()
        {
            Start();
            return "<color=#9AA6A2>DESSINS</color> " + V(draws) + "   <color=#9AA6A2>CHANGEMENTS D'ÉTAT</color> " + V(setPass) + "   <color=#9AA6A2>TRIANGLES</color> " + (V(tris) / 1000) + " k" + (GpuDriven ? "   <color=#8FC07A>GPU</color>" : "");
        }

        /// <summary>Ligne complète pour le journal des captures.</summary>
        public static string Log()
        {
            Start();
            FrameTimingManager.CaptureFrameTimings();
            string t = "";
            if (FrameTimingManager.GetLatestTimings(1u, timing) != 0)
                t = " cpu=" + timing[0].cpuFrameTime.ToString("F1") + " main=" + timing[0].cpuMainThreadFrameTime.ToString("F1") + " rendu=" + timing[0].cpuRenderThreadFrameTime.ToString("F1") + " gpu=" + timing[0].gpuFrameTime.ToString("F1");
            return "dessins=" + V(draws) + " setpass=" + V(setPass) + " tris=" + V(tris) + " grd=" + GpuDriven + t;
        }
    }
}
