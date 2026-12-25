using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
	public static class UnderwaterFx
	{
		private static Volume vol;

		private static float w;

		private static AudioLowPassFilter lp;

		private static void Ensure()
		{
			if (!(vol != null))
			{
				GameObject gameObject = new GameObject("Sous l'eau (ambiance)");
				Object.DontDestroyOnLoad(gameObject);
				vol = gameObject.AddComponent<Volume>();
				vol.isGlobal = true;
				vol.priority = 200f;
				vol.weight = 0f;
				VolumeProfile volumeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
				volumeProfile.name = "Sous l'eau";
				Fog fog = volumeProfile.Add<Fog>(overrides: true);
				fog.enabled.Override(x: true);
				fog.meanFreePath.Override(9f);
				fog.albedo.Override(new Color(0.1f, 0.3f, 0.34f));
				fog.baseHeight.Override(200f);
				fog.maximumHeight.Override(400f);
				fog.enableVolumetricFog.Override(x: false);
				ColorAdjustments colorAdjustments = volumeProfile.Add<ColorAdjustments>(overrides: true);
				colorAdjustments.colorFilter.Override(new Color(0.55f, 0.82f, 0.88f));
				colorAdjustments.saturation.Override(-25f);
				colorAdjustments.contrast.Override(8f);
				Vignette vignette = volumeProfile.Add<Vignette>(overrides: true);
				vignette.intensity.Override(0.38f);
				vignette.color.Override(new Color(0.02f, 0.08f, 0.1f));
				vol.sharedProfile = volumeProfile;
			}
		}

		/// Coupe tout de suite l'ambiance : le volume survit au retour au menu.
		public static void Stop()
		{
			w = 0f;
			if (vol != null)
			{
				vol.weight = 0f;
			}
			if (lp != null)
			{
				lp.cutoffFrequency = 22000f;
			}
		}

		public static void Tick(bool under)
		{
			if (!under && vol == null)
			{
				return;
			}
			Ensure();
			w = Mathf.MoveTowards(w, under ? 1f : 0f, Time.deltaTime * 6f);
			vol.weight = w;
			Camera main = Camera.main;
			if (main == null)
			{
				return;
			}
			AudioListener audioListener = main.GetComponent<AudioListener>();
			if (audioListener == null)
			{
				audioListener = Object.FindAnyObjectByType<AudioListener>();
			}
			if (!(audioListener != null))
			{
				return;
			}
			if (lp == null)
			{
				lp = audioListener.GetComponent<AudioLowPassFilter>();
				if (lp == null)
				{
					lp = audioListener.gameObject.AddComponent<AudioLowPassFilter>();
				}
			}
			lp.cutoffFrequency = Mathf.Lerp(22000f, 700f, w);
		}
	}
}
