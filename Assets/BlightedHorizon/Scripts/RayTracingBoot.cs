using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
	// Ray tracing matériel (DirectX 12, carte RTX ou équivalente), choisi au lancement.
	// Option désactivée : le rendu est créé exactement comme dans une version sans ray tracing.
	// Garde-fou : si le jeu ne survit pas à ses premières secondes avec l'option, elle est coupée au lancement suivant.
	public class RayTracingBoot : MonoBehaviour
	{
		public const string Pref = "gfx.rt";
		private const string Trial = "gfx.rt_essai";
		private const float SafeAfter = 25f;

		/// <summary>La carte, le pilote et cette version du jeu permettent le ray tracing.</summary>
		public static bool Capable { get; private set; }

		/// <summary>Le rendu en cours a été créé avec le ray tracing.</summary>
		public static bool Active { get; private set; }

		/// <summary>L'option vient d'être coupée parce que le lancement précédent s'est mal terminé.</summary>
		public static bool Reverted { get; private set; }

		private float alive;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
		private static void Choose()
		{
			Capable = false;
			Active = false;
			Reverted = false;
			HDRenderPipelineAsset asset = GraphicsSettings.defaultRenderPipeline as HDRenderPipelineAsset;
			if (asset == null || Application.isEditor)
			{
				return;
			}
			RenderPipelineSettings s = asset.currentPlatformRenderPipelineSettings;
			Capable = s.supportRayTracing && SystemInfo.supportsRayTracing;
			bool wanted = PlayerPrefs.GetInt(Pref, 0) > 0;
			if (wanted && PlayerPrefs.GetInt(Trial, 0) == 1)
			{
				Reverted = true;
				wanted = false;
				PlayerPrefs.SetInt(Pref, 0);
			}
			Active = Capable && wanted;
			PlayerPrefs.SetInt(Trial, Active ? 1 : 0);
			PlayerPrefs.Save();
			if (!Active && s.supportRayTracing)
			{
				s.supportRayTracing = false;
				asset.currentPlatformRenderPipelineSettings = s;
			}
			Debug.Log("Ray tracing : " + (Active ? "actif" : (Capable ? "disponible, désactivé" : "non disponible")) + (Reverted ? " (coupé après un arrêt au lancement)" : ""));
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Watch()
		{
			if (Active)
			{
				GameObject go = new GameObject("Ray tracing : garde-fou");
				DontDestroyOnLoad(go);
				go.AddComponent<RayTracingBoot>();
			}
		}

		private void Update()
		{
			// compté en partie seulement : c'est là que la scène de rayons est construite
			if (GameManager.I == null || GameManager.I.LocalPlayer == null)
			{
				return;
			}
			alive += Mathf.Min(Time.unscaledDeltaTime, 0.25f);
			if (alive > SafeAfter)
			{
				Survived();
				Destroy(gameObject);
			}
		}

		private void OnApplicationQuit()
		{
			Survived();
		}

		private static void Survived()
		{
			PlayerPrefs.SetInt(Trial, 0);
			PlayerPrefs.Save();
		}
	}
}
