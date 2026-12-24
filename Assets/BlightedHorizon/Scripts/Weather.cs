using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
	public class Weather : MonoBehaviour
	{
		public static readonly string[] Names = new string[5] { "Ciel clair", "Nuageux", "Brouillard", "Pluie", "Orage" };

		private float fog;

		private float cloud;

		private float dark;

		private float flashT;

		private float nextFlash = 20f;

		private float thunderT = -1f;

		private float changeT = 240f;

		private WaterSurface sea;

		private ParticleSystem rain;

		private Light flash;

		private AudioSource rainLoop;

		public static Weather I { get; private set; }

		/// Part de la pluie et du bruit de pluie d'origine encore jouée : la rue de Harlow (RuePluie) a les siens.
		public static float FacteurPluie = 1f, FacteurSon = 1f;

		private bool imposee, sauter;

		/// Captures : météo fixée, sans transition.
		public void Imposer(WeatherKind k)
		{
			if (NetGame.I == null || !GameManager.IsServer)
			{
				return;
			}
			imposee = sauter = true;
			NetGame.I.weather.Value = (byte)k;
		}

		public float Rain { get; private set; }

		public WeatherKind Current
		{
			get
			{
				if (!(NetGame.I != null))
				{
					return WeatherKind.Clair;
				}
				return (WeatherKind)NetGame.I.weather.Value;
			}
		}

		public float NoiseFactor => 1f - 0.35f * Rain;

		private void Awake()
		{
			I = this;
			FacteurPluie = FacteurSon = 1f;
		}

		private void Start()
		{
			BuildRain();
			GameObject gameObject = new GameObject("Éclair");
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			gameObject.transform.rotation = Quaternion.Euler(70f, 30f, 0f);
			flash = Lights.Sun(gameObject, new Color(0.8f, 0.85f, 1f), 0f);
			flash.shadows = LightShadows.None;
			flash.enabled = false;
		}

		private void BuildRain()
		{
			GameObject gameObject = new GameObject("Pluie");
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			rain = gameObject.AddComponent<ParticleSystem>();
			rain.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = rain.main;
			main.loop = true;
			main.startLifetime = 1.2f;
			main.startSpeed = 0f;
			main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.02f);
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.maxParticles = 9000;
			main.startColor = new Color(0.62f, 0.66f, 0.7f, 0.16f);
			ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = rain.velocityOverLifetime;
			velocityOverLifetime.enabled = true;
			velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
			velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(-1.2f, -0.8f);
			velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(-15f, -13f);
			velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0.4f, 0.6f);
			ParticleSystem.ShapeModule shape = rain.shape;
			shape.shapeType = ParticleSystemShapeType.Box;
			shape.scale = new Vector3(36f, 1f, 36f);
			ParticleSystem.EmissionModule emission = rain.emission;
			emission.rateOverTime = 0f;
			ParticleSystem.CollisionModule collision = rain.collision;
			collision.enabled = true;
			collision.type = ParticleSystemCollisionType.World;
			collision.lifetimeLoss = 1f;
			collision.quality = ParticleSystemCollisionQuality.Low;
			ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
			component.renderMode = ParticleSystemRenderMode.Stretch;
			component.velocityScale = 0.035f;
			component.lengthScale = 1f;
			component.sharedMaterial = Mats.Particles();
			component.shadowCastingMode = ShadowCastingMode.Off;
			rain.Play();
		}

		private void ServerTick(float dt)
		{
			if (imposee)
			{
				return;
			}
			changeT -= dt;
			if (!(changeT > 0f))
			{
				changeT = Random.Range(180f, 420f);
				float value = Random.value;
				WeatherKind value2 = ((!(value < 0.38f)) ? ((value < 0.62f) ? WeatherKind.Nuageux : ((value < 0.76f) ? WeatherKind.Brouillard : ((value < 0.92f) ? WeatherKind.Pluie : WeatherKind.Orage))) : WeatherKind.Clair);
				NetGame.I.weather.Value = (byte)value2;
			}
		}

		private void Update()
		{
			float deltaTime = Time.deltaTime;
			DayNightCycle instance = DayNightCycle.Instance;
			if (!(NetGame.I == null) && !(instance == null))
			{
				if (GameManager.IsServer)
				{
					ServerTick(deltaTime);
				}
				WeatherKind current = Current;
				float target = current switch
				{
					WeatherKind.Nuageux => 0.12f, 
					WeatherKind.Pluie => 0.45f, 
					WeatherKind.Orage => 0.55f, 
					WeatherKind.Brouillard => 1f, 
					_ => 0f, 
				};
				float target2 = current switch
				{
					WeatherKind.Nuageux => 0.35f, 
					WeatherKind.Brouillard => 0.5f, 
					WeatherKind.Pluie => 0.65f, 
					WeatherKind.Orage => 1f, 
					_ => 0f, 
				};
				float target3 = current switch
				{
					WeatherKind.Nuageux => 0.15f, 
					WeatherKind.Brouillard => 0.25f, 
					WeatherKind.Pluie => 0.5f, 
					WeatherKind.Orage => 0.75f, 
					_ => 0f, 
				};
				float target4 = current switch
				{
					WeatherKind.Pluie => 0.6f, 
					WeatherKind.Orage => 1f, 
					_ => 0f, 
				};
				float maxDelta = (sauter ? 1f : (deltaTime / 25f));
				sauter = false;
				fog = Mathf.MoveTowards(fog, target, maxDelta);
				cloud = Mathf.MoveTowards(cloud, target2, maxDelta);
				dark = Mathf.MoveTowards(dark, target3, maxDelta);
				Rain = Mathf.MoveTowards(Rain, target4, maxDelta);
				instance.weatherFog = fog;
				instance.weatherCloud = cloud;
				instance.weatherDark = dark;
				if (sea == null)
				{
					sea = Object.FindAnyObjectByType<WaterSurface>();
				}
				if (sea != null)
				{
					float t = Mathf.Max(Rain, cloud * 0.6f);
					sea.largeWindSpeed = Mathf.Lerp(26f, 62f, t);
					sea.ripplesWindSpeed = Mathf.Lerp(12f, 30f, t);
					sea.simulationFoamAmount = Mathf.Lerp(0.5f, 0.85f, t);
				}
				Camera main = Camera.main;
				if (main != null && rain != null)
				{
					rain.transform.position = main.transform.position + Vector3.up * 14f + main.transform.forward * 6f;
					ParticleSystem.EmissionModule emission = rain.emission;
					emission.rateOverTime = (Zones.Underground(main.transform.position) ? 0f : (Rain * 7000f * FacteurPluie));
				}
				Sounds(deltaTime);
				Lightning(deltaTime, current);
			}
		}

		private void Sounds(float dt)
		{
			if (!(GameAudio.I == null))
			{
				if (rainLoop == null)
				{
					rainLoop = GameAudio.I.Loop2D("Rain");
				}
				if (rainLoop != null)
				{
					PlayerController playerController = ((GameManager.I != null) ? GameManager.I.LocalPlayer : null);
					bool flag = playerController != null && (GameManager.I.InShelter(playerController.transform.position) || playerController.Stats.NearFire());
					rainLoop.volume = Rain * (flag ? 0.45f : 0.9f) * FacteurSon * GameAudio.I.AmbienceGain;
				}
			}
		}

		private void Lightning(float dt, WeatherKind k)
		{
			if (flash == null)
			{
				return;
			}
			if (k == WeatherKind.Orage && Rain > 0.6f)
			{
				nextFlash -= dt;
				if (nextFlash <= 0f)
				{
					nextFlash = Random.Range(8f, 25f);
					flashT = 0.35f;
					thunderT = Random.Range(0.6f, 3f);
				}
			}
			if (flashT > 0f)
			{
				flashT -= dt;
				flash.enabled = true;
				float num = ((Mathf.PerlinNoise(Time.time * 40f, 0.3f) > 0.45f) ? 1f : 0.15f);
				flash.intensity = 25000f * num * Mathf.Clamp01(flashT / 0.35f + 0.2f);
			}
			else
			{
				flash.enabled = false;
			}
			if (thunderT > 0f)
			{
				thunderT -= dt;
				if (thunderT <= 0f && GameAudio.I != null)
				{
					GameAudio.I.Play2D("Thunder");
				}
			}
		}
	}
}
