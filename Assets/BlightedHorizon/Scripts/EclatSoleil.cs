using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	/// <summary>
	/// Éblouissement du soleil (halo et reflets d'objectif), masqué par le décor et les nuages,
	/// éteint la nuit, sous un ciel couvert et en qualité basse.
	/// </summary>
	[RequireComponent(typeof(Light))]
	public class EclatSoleil : MonoBehaviour
	{
		public static bool Enabled = true;

		private static LensFlareDataSRP data;

		private LensFlareComponentSRP flare;

		private Light sun;

		public static void Attach(Light light)
		{
			if (light != null && light.type == LightType.Directional && light.GetComponent<EclatSoleil>() == null)
			{
				light.gameObject.AddComponent<EclatSoleil>();
			}
		}

		private static LensFlareDataSRP Data()
		{
			if (data != null)
			{
				return data;
			}
			data = ScriptableObject.CreateInstance<LensFlareDataSRP>();
			data.name = "Éclat du soleil";
			LensFlareDataElementSRP glow = new LensFlareDataElementSRP
			{
				flareType = SRPLensFlareType.Circle,
				position = 0f,
				uniformScale = 3.2f,
				edgeOffset = 1f,
				fallOff = 0.55f,
				localIntensity = 0.45f,
				tint = new Color(1f, 0.9f, 0.75f, 1f),
				modulateByLightColor = true
			};
			LensFlareDataElementSRP ring = new LensFlareDataElementSRP
			{
				flareType = SRPLensFlareType.Ring,
				position = 0f,
				uniformScale = 2.6f,
				ringThickness = 0.08f,
				edgeOffset = 0.7f,
				fallOff = 0.6f,
				localIntensity = 0.08f,
				tint = new Color(1f, 0.82f, 0.62f, 1f),
				modulateByLightColor = true
			};
			LensFlareDataElementSRP ghosts = new LensFlareDataElementSRP
			{
				flareType = SRPLensFlareType.Polygon,
				sideCount = 6,
				position = 0.9f,
				uniformScale = 0.8f,
				edgeOffset = 0.35f,
				sdfRoundness = 0.3f,
				fallOff = 0.8f,
				localIntensity = 0.08f,
				tint = new Color(0.62f, 0.8f, 1f, 1f),
				allowMultipleElement = true,
				count = 4,
				distribution = SRPLensFlareDistribution.Random,
				seed = 3,
				lengthSpread = 1.4f,
				scaleVariation = 0.6f,
				intensityVariation = 0.5f
			};
			LensFlareDataElementSRP opposite = new LensFlareDataElementSRP
			{
				flareType = SRPLensFlareType.Circle,
				position = 1.6f,
				uniformScale = 1.6f,
				edgeOffset = 1f,
				fallOff = 0.7f,
				localIntensity = 0.07f,
				tint = new Color(1f, 0.75f, 0.5f, 1f)
			};
			data.elements = new LensFlareDataElementSRP[4] { glow, ring, ghosts, opposite };
			return data;
		}

		private void Start()
		{
			sun = GetComponent<Light>();
			flare = gameObject.AddComponent<LensFlareComponentSRP>();
			flare.lensFlareData = Data();
			flare.useOcclusion = true;
			flare.occlusionRadius = 0.1f;
			flare.sampleCount = 16;
			flare.volumetricCloudOcclusion = true;
			flare.attenuationByLightShape = true;
			flare.allowOffScreen = false;
			flare.intensity = 0f;
		}

		private void LateUpdate()
		{
			if (flare == null || sun == null)
			{
				return;
			}
			DayNightCycle cycle = DayNightCycle.Instance;
			float elevation = -transform.forward.y;
			float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.25f, elevation));
			if (cycle != null)
			{
				k *= (1f - cycle.Night01) * (1f - Mathf.Clamp01(cycle.weatherCloud * 1.1f)) * (1f - cycle.weatherFog * 0.8f);
			}
			if (!Kenney.On)
			{
				k *= 0.75f; // rendu réaliste : halo plus discret
			}
			flare.intensity = (Enabled && sun.enabled) ? k : 0f;
		}
	}
}
