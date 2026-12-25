using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
	[ExecuteAlways]
	public class DayNightCycle : MonoBehaviour
	{
		public Light sun;

		[Tooltip("Durée du jour en secondes réelles")]
		public float dayLength = 600f;

		[Tooltip("Durée de la nuit en secondes réelles")]
		public float nightLength = 240f;

		public float duskLength = 25f;

		[Tooltip("Secondes écoulées depuis l'aube")]
		public float time = 150f;

		public int day = 1;

		[Tooltip("Distance de visibilité du brouillard (m) le jour et la nuit")]
		public float dayFog = 340f;

		[Tooltip("Distance de visibilité du brouillard (m) le jour et la nuit")]
		public float nightFog = 110f;

		[Tooltip("Éclairement de la lune (lux) : plus bas = nuits plus noires")]
		public float moonLux = 9f;

		[Range(0f, 1f)]
		public float weatherFog;

		[Range(0f, 1f)]
		public float weatherCloud;

		[Range(0f, 1f)]
		public float weatherDark;

		private Light moon;

		private Volume volume;

		private Exposure expo;

		private Fog fog;

		private VolumetricClouds clouds;

		private PhysicallyBasedSky sky;

		private HDAdditionalLightData sunData;

		private GradientSky grad;

		public static DayNightCycle Instance { get; private set; }

		public float Night01 { get; private set; }

		/// <summary>Direction de la caméra vers la lune.</summary>
		public Vector3 MoonDirection => (moon != null) ? -moon.transform.forward : Vector3.up;

		/// <summary>Avancement de la nuit, 0 au coucher, 1 à l'aube.</summary>
		public float NightProgress => (time < dayLength) ? 0f : Mathf.Clamp01((time - dayLength) / nightLength);

		public bool IsNight => time >= dayLength;

		public float Hours
		{
			get
			{
				if (!IsNight)
				{
					return 6f + 16f * time / dayLength;
				}
				return (22f + 8f * (time - dayLength) / nightLength) % 24f;
			}
		}

		private void OnEnable()
		{
			Instance = this;
			Apply();
		}

		private void Update()
		{
			if (Application.isPlaying)
			{
				time += Time.deltaTime;
				if (time >= dayLength + nightLength)
				{
					time = 0f;
					day++;
				}
			}
			Apply();
			Vent.SetGlobal(Mathf.Max(weatherCloud * 0.8f, weatherDark), Time.time);
		}

		// L'illumination globale mélange chaque image avec les précédentes. La lumière du ciel perd cinq ordres de
		// grandeur au crépuscule : le reste du jour l'emporte alors sur la nuit et éclaire les façades sous un ciel noir.
		// On vide cette mémoire (deux images sans illumination globale) à chaque forte baisse, ou après un saut d'heure.
		private const float BaisseMax = 25f;
		private Volume oubli;
		private float cielRetenu;
		private int oubliImages, sautImages;

		/// Captures : l'œil s'adapte tout de suite, et la lumière gardée en mémoire est vidée.
		public void OeilNeuf(int images)
		{
			sautImages = images;
			oubliImages = 2;
		}

		private void OublierLeJour(float ciel)
		{
			if (!Application.isPlaying) return;
			if (cielRetenu <= 0f || ciel > cielRetenu) cielRetenu = ciel;
			else if (ciel < cielRetenu / BaisseMax || (ciel < cielRetenu * 0.98f && Night01 >= 1f)) 
			{
				// partie chargée de nuit, réveil : l'œil part déjà habitué au lieu de rester quinze secondes dans le noir
				if (ciel < cielRetenu / 1000f) sautImages = 12;
				cielRetenu = ciel; oubliImages = 2;
			}
			if (expo != null)
			{
				expo.adaptationMode.Override(sautImages > 0 ? AdaptationMode.Fixed : AdaptationMode.Progressive);
				if (sautImages > 0) sautImages--;
			}
			if (oubli == null)
			{
				if (oubliImages <= 0) return;
				oubli = new GameObject("Mémoire de la lumière").AddComponent<Volume>();
				oubli.transform.SetParent(transform, false);
				oubli.isGlobal = true;
				oubli.priority = 3000f;
				oubli.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
				oubli.sharedProfile.Add<GlobalIllumination>().enable.Override(false);
			}
			oubli.enabled = oubliImages > 0;
			if (oubliImages > 0) oubliImages--;
		}

		private static float Smooth(float a, float b, float x)
		{
			float num = Mathf.Clamp01((x - a) / (b - a));
			return num * num * (3f - 2f * num);
		}

		private void FindVolume()
		{
			if (this.volume != null || !Application.isPlaying)
			{
				return;
			}
			Volume[] array = UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsSortMode.None);
			foreach (Volume volume in array)
			{
				if (expo == null && !Kenney.On && volume.isGlobal && volume.sharedProfile != null && volume.sharedProfile.Has<Exposure>())
				{
					volume.profile.TryGet<Exposure>(out expo);
				}
				if (volume.isGlobal && volume.sharedProfile != null && volume.sharedProfile.Has<PhysicallyBasedSky>())
				{
					this.volume = volume;
					break;
				}
			}
			if (this.volume == null)
			{
				return;
			}
			VolumeProfile profile = this.volume.profile;
			profile.TryGet<Fog>(out fog);
			if (fog != null && !Kenney.On)
			{
				// réaliste : brume diffusant vers l'avant (rayons de soleil entre les arbres), plus présente près du sol
				fog.anisotropy.Override(0.62f);
				fog.depthExtent.Override(110f);
				fog.sliceDistributionUniformity.Override(0.6f);
				fog.maximumHeight.Override(70f);
				fog.globalLightProbeDimmer.Override(0.85f);
			}
			profile.TryGet<VolumetricClouds>(out clouds);
			profile.TryGet<PhysicallyBasedSky>(out sky);
			// ciel dégradé dans les deux styles : rendu identique sur toutes les cartes graphiques
			// (le ciel physique sortait très sombre et éclairait mal la scène)
			{
				if (!profile.TryGet<GradientSky>(out grad))
				{
					grad = profile.Add<GradientSky>(overrides: true);
				}
				if (!profile.TryGet<VisualEnvironment>(out var component))
				{
					component = profile.Add<VisualEnvironment>(overrides: true);
				}
				component.skyType.Override(3);
				grad.skyIntensityMode.Override(SkyIntensityMode.Lux);
				grad.gradientDiffusion.Override(Kenney.On ? 1.4f : 1.15f);
			}
		}

		// une brume presque noire absorbait tout : le ciel et les lointains devenaient un aplat noir
		private static Color NightHaze => Kenney.On ? (Palette.FogNight * 4f) : new Color(0.2f, 0.25f, 0.36f);

		public void Apply()
		{
			if (sun == null)
			{
				return;
			}
			if (sunData == null)
			{
				sunData = sun.GetComponent<HDAdditionalLightData>();
			}
			float num = dayLength + nightLength;
			float num2 = Mathf.Max(duskLength, 45f);
			float num3 = (Night01 = ((time < dayLength) ? Smooth(dayLength - num2, dayLength, time) : (1f - Smooth(num - num2, num, time))));
			float f;
			if (time < dayLength)
			{
				f = MathF.PI * Mathf.Clamp01(time / dayLength);
			}
			else
			{
				f = ((time - dayLength < nightLength * 0.5f) ? MathF.PI : 0f);
			}
			float num5 = Mathf.Sin(f);
			// réaliste : soleil d'arrière-saison, 50° au plus haut ; les façades restent éclairées et les ombres longues même à midi
			Vector3 normalized = (Kenney.On ? new Vector3(Mathf.Cos(f) * 0.85f, num5 * 0.95f + 0.03f, 0.38f) : new Vector3(Mathf.Cos(f) * 0.85f, num5 * 0.78f + 0.03f, 0.67f)).normalized;
			sun.transform.rotation = Quaternion.LookRotation(-normalized);
			float num6 = Mathf.Max((time < dayLength) ? ((Kenney.On ? 110000f : ReglagesLumiere.Valeurs.soleil) * Mathf.Pow(Mathf.Clamp01(num5), 1.2f)) : 0f, Mathf.Lerp(400f, Kenney.On ? 400f : 20f, num3));
			float num7 = ((num3 <= 0f) ? num6 : Mathf.Exp(Mathf.Lerp(Mathf.Log(num6), Mathf.Log(0.3f), num3))) * (1f - weatherDark * 0.8f);
			float num8 = (Kenney.On ? moonLux : ReglagesLumiere.Valeurs.lune * Mathf.Lerp(1f, ReglagesRue.Valeurs.lune, Mathf.Max(RuePluie.NuitRue, ImageIle.Lune))) * num3 * (1f - weatherDark * 0.7f);
			sun.color = Color.Lerp(Palette.SunDay, Palette.SunDusk, Smooth(0.45f, 0.05f, num5) * 0.6f);
			if (sunData != null)
			{
				sunData.angularDiameter = 0.53f;
			}
			if (moon == null && Application.isPlaying)
			{
				GameObject gameObject = new GameObject("Lune");
				gameObject.transform.SetParent(transform, worldPositionStays: false);
				moon = gameObject.AddComponent<Light>();
				moon.type = LightType.Directional;
				moon.lightUnit = sun.lightUnit;
				moon.color = Palette.Moon;
				moon.shadows = LightShadows.None;
				gameObject.AddComponent<HDAdditionalLightData>().angularDiameter = 0.6f;
				gameObject.AddComponent<NightSky>();
			}
			if (moon != null)
			{
				float t = ((time < dayLength) ? 0f : Mathf.Clamp01((time - dayLength) / nightLength));
				moon.transform.rotation = Quaternion.LookRotation(-new Vector3(Mathf.Lerp(-0.55f, 0.35f, t), Kenney.On ? 0.75f : (0.42f + 0.16f * Mathf.Sin(MathF.PI * t)), -0.5f).normalized);
				moon.intensity = num8;
				moon.enabled = num8 > 0.02f;
				bool flag = num7 >= num8;
				LightShadows lightShadows = (flag ? LightShadows.Soft : LightShadows.None);
				if (sun.shadows != lightShadows)
				{
					sun.shadows = lightShadows;
				}
				lightShadows = ((!flag) ? LightShadows.Soft : LightShadows.None);
				if (moon.shadows != lightShadows)
				{
					moon.shadows = lightShadows;
				}
				sun.intensity = num7;
				sun.enabled = num7 > 0.35f;
			}
			else
			{
				sun.intensity = Mathf.Max(0.05f, Mathf.Max(num7, num8));
			}
			FindVolume();
			if (fog != null)
			{
				float value = Mathf.Lerp(Kenney.On ? dayFog : (dayFog * 2.2f), nightFog, num3) * Mathf.Lerp(1f, 0.18f, weatherFog);
				fog.meanFreePath.value = value;
				fog.albedo.value = Color.Lerp(Palette.FogDay, NightHaze, num3);
			}
			float grey;
			if (grad != null)
			{
				float b = Mathf.Clamp01(1f - Mathf.Abs(num3 - 0.5f) * 2f) * ((time < dayLength || time > dayLength + nightLength * 0.5f) ? 1f : 0f);
				float num9 = 1f - Smooth(0.02f, 0.35f, num5);
				bool k = Kenney.On;
				// réaliste : bleu plus doux, horizon laiteux de brume (inspiré des jeux de survie récents)
				Color c = Color.Lerp(Color.Lerp(k ? new Color(0.16f, 0.45f, 0.95f) : new Color(0.2f, 0.44f, 0.86f), k ? new Color(0.22f, 0.27f, 0.62f) : new Color(0.24f, 0.28f, 0.52f), num9 * 0.6f), new Color(0.02f, 0.03f, 0.1f), num3);
				Color c2 = Color.Lerp(Color.Lerp(k ? new Color(0.5f, 0.78f, 1f) : new Color(0.6f, 0.76f, 0.94f), k ? new Color(1f, 0.55f, 0.35f) : new Color(0.98f, 0.6f, 0.4f), Mathf.Max(num9 * 0.7f, b)), new Color(0.07f, 0.09f, 0.22f), num3 * num3);
				Color c3 = Color.Lerp(Color.Lerp(k ? new Color(0.95f, 0.92f, 0.8f) : new Color(0.88f, 0.83f, 0.74f), k ? new Color(1f, 0.72f, 0.45f) : new Color(0.96f, 0.72f, 0.5f), Mathf.Max(num9 * 0.6f, b)), new Color(0.1f, 0.11f, 0.24f), num3 * num3);
				grey = Mathf.Clamp01(Mathf.Max(weatherCloud * 0.7f, weatherFog * 0.6f) * (Kenney.On ? 1f : 1f + 0.6f * num3));
				grad.top.Override(Gr(c));
				grad.middle.Override(Gr(c2));
				grad.bottom.Override(Gr(c3));
				if (k)
				{
					grad.desiredLuxValue.Override(Mathf.Lerp(26000f, 18f, Smooth(0f, 1f, num3)) * (1f - weatherDark * 0.6f));
				}
				else
				{
					// baisse en puissance, comme un vrai crépuscule ; temps couvert : le ciel éclaire plus, le soleil moins
					ReglagesLumiere l = ReglagesLumiere.Valeurs;
					float bas = Mathf.Lerp(0.18f, 1f, Smooth(0f, 0.45f, num5));
					grad.desiredLuxValue.Override(Mathf.Exp(Mathf.Lerp(Mathf.Log(l.cielJour * bas), Mathf.Log(Mathf.Lerp(l.cielNuit, ReglagesRue.Valeurs.ciel, Mathf.Max(RuePluie.NuitRue, ImageIle.Nuit))), Smooth(0f, 1f, num3))) * (1f + 0.8f * weatherDark * (1f - num3) + (Kenney.On ? 0f : 2.1f * num3 * Smooth(0.3f, 0.65f, weatherCloud))));
					OublierLeJour(grad.desiredLuxValue.value);
					if (expo != null)
					{
						expo.limitMin.Override(Mathf.Lerp(l.expositionMinJour, l.expositionMinNuit, num3));
						expo.limitMax.Override(l.expositionMax);
					}
				}
				if (fog != null)
				{
					fog.albedo.value = Color.Lerp(k ? Gr(c2) : Gr(Color.Lerp(c2, c3, 0.55f)), NightHaze, num3);
				}
			}
			if (sky != null)
			{
				sky.aerosolDensity.Override(Mathf.Lerp(0.04f, 0.3f, Mathf.Max(weatherFog, weatherCloud * 0.6f)));
			}
			if (clouds != null)
			{
				// les préréglages de HDRP écrivent des valeurs jamais activées : le ciel gardait les mêmes nuages par tous les temps.
				// ici on règle les valeurs elles-mêmes, en continu : le ciel se bouche peu à peu avant la pluie
				float t = Smooth(0.3f, 0.65f, weatherCloud);
				clouds.shapeFactor.Override(Mathf.Lerp(0.9f, 0.46f, t));
				clouds.erosionFactor.Override(Mathf.Lerp(0.8f, 0.55f, t));
				clouds.densityMultiplier.Override(Mathf.Lerp(0.4f, 0.3f + 0.15f * weatherDark, t));
			}
			Color Gr(Color a)
			{
				float grayscale = a.grayscale;
				return Color.Lerp(a, new Color(grayscale, grayscale, grayscale * 1.05f), grey);
			}
		}
	}
}
