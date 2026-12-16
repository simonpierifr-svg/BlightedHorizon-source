using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Captures d'écran automatiques pour vérifier le rendu (inactif sans l'option).
    /// Lancement : -solo -marche-auto -captures &lt;dossier&gt; [-captures-n 8] [-captures-dt 6] [-captures-attente 30]
    ///             [-heure &lt;temps du cycle&gt;] [-sans-arcade] [-sans-nuages] [-regard-soleil] [-inventaire] [-expo-fixe &lt;EV&gt;]
    /// </summary>
    public class CaptureAuto : MonoBehaviour
    {
        string dir; int count = 8; float dt = 6f, wait = 30f, time = -1f, fixedEv = float.NaN; bool noArcade, noClouds, lookSun, inventory;

        static float F(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string[] a = Environment.GetCommandLineArgs();
            string d = null; int n = 8; float step = 6f, w = 30f, t = -1f, ev = float.NaN; bool na = false, nc = false, ls = false, inv = false;
            for (int i = 0; i < a.Length; i++)
            {
                bool more = i + 1 < a.Length;
                if (a[i] == "-captures" && more) d = a[i + 1];
                else if (a[i] == "-captures-n" && more) int.TryParse(a[i + 1], out n);
                else if (a[i] == "-captures-dt" && more) step = F(a[i + 1]);
                else if (a[i] == "-captures-attente" && more) w = F(a[i + 1]);
                else if (a[i] == "-heure" && more) t = F(a[i + 1]);
                else if (a[i] == "-expo-fixe" && more) ev = F(a[i + 1]);
                else if (a[i] == "-sans-arcade") na = true;
                else if (a[i] == "-sans-nuages") nc = true;
                else if (a[i] == "-regard-soleil") ls = true;
                else if (a[i] == "-inventaire") inv = true;
            }
            if (string.IsNullOrEmpty(d)) return;
            var go = new GameObject("CaptureAuto");
            DontDestroyOnLoad(go);
            var c = go.AddComponent<CaptureAuto>();
            c.dir = d; c.count = n; c.dt = step; c.wait = w; c.time = t; c.fixedEv = ev; c.noArcade = na; c.noClouds = nc; c.lookSun = ls; c.inventory = inv;
        }

        void Log(string s) => File.AppendAllText(Path.Combine(dir, "journal.txt"), s + "\n");

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            Application.logMessageReceived += (msg, st, type) =>
            {
                if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                    File.AppendAllText(Path.Combine(dir, "erreurs.txt"), type + ": " + msg + "\n" + st + "\n");
            };
            if (!float.IsNaN(fixedEv) || noClouds)
            {
                var v = gameObject.AddComponent<Volume>();
                v.isGlobal = true; v.priority = 1000f;
                var prof = ScriptableObject.CreateInstance<VolumeProfile>();
                if (!float.IsNaN(fixedEv))
                {
                    var ex = prof.Add<Exposure>(true);
                    ex.mode.Override(ExposureMode.Fixed);
                    ex.fixedExposure.Override(fixedEv);
                }
                if (noClouds) prof.Add<VolumetricClouds>(true).enable.Override(false);
                v.sharedProfile = prof;
            }
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < wait) yield return null;
            for (int i = 0; i < count; i++)
            {
                if (noArcade) Arcade.Outlines = false;
                var me = GameManager.I != null ? GameManager.I.LocalPlayer : null;
                if (lookSun && me != null && RenderSettings.sun != null)
                {
                    Vector3 f = RenderSettings.sun.transform.forward;
                    me.SetLook(Mathf.Atan2(-f.x, -f.z) * Mathf.Rad2Deg + 12f, -Mathf.Asin(Mathf.Clamp(-f.y, -1f, 1f)) * Mathf.Rad2Deg + 14f);
                }
                if (inventory && i == count - 1 && InventoryUI.I != null && !InventoryUI.I.IsOpen)
                {
                    InventoryUI.I.Open();
                    float tInv = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - tInv < 6f) yield return null;
                }
                if (time >= 0f && DayNightCycle.Instance != null) DayNightCycle.Instance.time = time;
                yield return new WaitForEndOfFrame();
                string p = Path.Combine(dir, "capture_" + i.ToString("00") + ".png");
                Camera cam = Camera.main;
                if (Application.isEditor)
                {
                    // éditeur en mode batch : pas d'écran, on rend la caméra dans une texture
                    if (cam != null)
                    {
                        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
                        var old = cam.targetTexture;
                        cam.targetTexture = rt;
                        yield return null; yield return null;
                        yield return new WaitForEndOfFrame();
                        for (int k = 0; k < 3; k++) cam.Render();
                        var prev = RenderTexture.active; RenderTexture.active = rt;
                        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                        RenderTexture.active = prev; cam.targetTexture = old;
                        File.WriteAllBytes(p, tex.EncodeToPNG());
                        Destroy(tex); rt.Release(); Destroy(rt);
                    }
                }
                else ScreenCapture.CaptureScreenshot(p);
                string where = cam != null ? cam.transform.position.ToString("F1") + " rot " + cam.transform.eulerAngles.ToString("F0") : "pas de caméra";
                Log(p + " t=" + Time.realtimeSinceStartup.ToString("0.0") + " fps=" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("0.0")
                    + " cam=" + where + " heure=" + (DayNightCycle.Instance != null ? DayNightCycle.Instance.Hours.ToString("0.0") : "?")
                    + " arcade=" + Arcade.Outlines);
                float t1 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t1 < dt) yield return null;
            }
            yield return null;
#if UNITY_EDITOR
            if (Application.isBatchMode) { UnityEditor.EditorApplication.Exit(0); yield break; }
#endif
            Application.Quit();
            // si la fermeture est retenue (sauvegarde, confirmation), on force la sortie
            float t2 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t2 < 20f) yield return null;
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        }
    }
}
