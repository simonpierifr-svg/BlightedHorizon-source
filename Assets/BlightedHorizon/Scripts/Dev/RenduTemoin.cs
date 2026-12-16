using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>Scène témoin (non livrée) : variantes de rendu choisies en ligne de commande.</summary>
    public class RenduTemoin : MonoBehaviour
    {
        public Volume sceneVolume;
        public Renderer cube;

        void Start()
        {
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < a.Length; i++)
            {
                if (a[i] == "-temoin-garder" && sceneVolume != null && sceneVolume.sharedProfile != null)
                {
                    var keep = new System.Collections.Generic.HashSet<string>(a[i + 1].Split(','));
                    foreach (var c in sceneVolume.sharedProfile.components)
                    {
                        c.active = keep.Contains(c.GetType().Name);
                        Debug.Log("TEMOIN " + c.GetType().Name + " actif=" + c.active);
                    }
                }
            }
            foreach (string s in a)
            {
                if (s == "-temoin-vide" && sceneVolume != null)
                {
                    sceneVolume.enabled = false;
                    var v = gameObject.AddComponent<Volume>(); v.isGlobal = true; v.priority = 100f;
                    var p = ScriptableObject.CreateInstance<VolumeProfile>();
                    var ex = p.Add<Exposure>(true); ex.mode.Override(ExposureMode.Fixed); ex.fixedExposure.Override(13f);
                    var ve = p.Add<VisualEnvironment>(true); ve.skyType.Override((int)SkyType.Gradient);
                    p.Add<GradientSky>(true);
                    v.sharedProfile = p;
                }
                if (s == "-temoin-unlit" && cube != null)
                {
                    var m = new Material(Shader.Find("HDRP/Unlit")); m.SetColor("_UnlitColor", Color.red);
                    cube.sharedMaterial = m;
                }
            }
        }
    }
}
