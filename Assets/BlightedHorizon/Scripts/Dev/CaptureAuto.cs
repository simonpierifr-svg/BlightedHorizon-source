using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace BlightedHorizon
{
    /// <summary>
    /// Captures d'écran automatiques pour vérifier le rendu (inactif sans l'option).
    /// Lancement : -solo -marche-auto -captures &lt;dossier&gt; [-captures-n 8] [-captures-dt 6] [-captures-attente 30] [-heure 300]
    /// </summary>
    public class CaptureAuto : MonoBehaviour
    {
        string dir; int count = 8; float dt = 6f, wait = 30f, time = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string[] a = Environment.GetCommandLineArgs();
            string d = null; int n = 8; float step = 6f, w = 30f, t = -1f;
            for (int i = 0; i + 1 < a.Length; i++)
            {
                if (a[i] == "-captures") d = a[i + 1];
                else if (a[i] == "-captures-n") int.TryParse(a[i + 1], out n);
                else if (a[i] == "-captures-dt") float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out step);
                else if (a[i] == "-captures-attente") float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out w);
                else if (a[i] == "-heure") float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t);
            }
            if (string.IsNullOrEmpty(d)) return;
            var go = new GameObject("CaptureAuto");
            DontDestroyOnLoad(go);
            var c = go.AddComponent<CaptureAuto>();
            c.dir = d; c.count = n; c.dt = step; c.wait = w; c.time = t;
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            Application.logMessageReceived += (msg, st, type) =>
            {
                if (type == LogType.Exception || type == LogType.Error)
                    File.AppendAllText(Path.Combine(dir, "erreurs.txt"), type + ": " + msg + "\n" + st + "\n");
            };
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < wait) yield return null;
            for (int i = 0; i < count; i++)
            {
                if (time >= 0f && DayNightCycle.Instance != null) DayNightCycle.Instance.time = time;
                yield return new WaitForEndOfFrame();
                string p = Path.Combine(dir, "capture_" + i.ToString("00") + ".png");
                ScreenCapture.CaptureScreenshot(p);
                File.AppendAllText(Path.Combine(dir, "journal.txt"), p + " t=" + Time.realtimeSinceStartup.ToString("0.0") + " fps=" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("0.0") + "\n");
                float t1 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t1 < dt) yield return null;
            }
            yield return null;
            Application.Quit();
        }
    }
}
