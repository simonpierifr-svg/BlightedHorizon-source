using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
	public class Arcade : MonoBehaviour
	{
		private class Num
		{
			public TextMeshPro t;

			public Vector3 p;

			public Vector3 v;

			public float age;

			public float life;

			public bool crit;
		}

		public static bool Outlines = true;

		private CustomPassVolume pass;

		private FullScreenCustomPass full;

		private Material mat;

		private ParticleSystem pollen;

		private ParticleSystem butterflies;

		private ParticleSystem fireflies;

		private readonly List<Num> nums = new List<Num>();

		private readonly Stack<TextMeshPro> pool = new Stack<TextMeshPro>();

		public static Arcade I { get; private set; }

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Boot()
		{
			if (Kenney.On && !(Object.FindAnyObjectByType<Arcade>() != null))
			{
				GameObject gameObject = new GameObject("Ambiance arcade");
				Object.DontDestroyOnLoad(gameObject);
				gameObject.AddComponent<Arcade>();
			}
		}

		private void Awake()
		{
			I = this;
			Outlines = PlayerPrefs.GetInt("gfx.arcade", 1) == 1;
			Shader shader = Resources.Load<Shader>("Shaders/Arcade");
			if (shader != null)
			{
				mat = new Material(shader)
				{
					name = "Rendu arcade"
				};
				GameObject gameObject = new GameObject("Passe arcade");
				gameObject.transform.SetParent(transform, worldPositionStays: false);
				pass = gameObject.AddComponent<CustomPassVolume>();
				pass.isGlobal = true;
				pass.injectionPoint = CustomPassInjectionPoint.BeforePostProcess;
				pass.priority = 10f;
				full = new FullScreenCustomPass
				{
					name = "Contours et aplats",
					fullscreenPassMaterial = mat,
					fetchColorBuffer = true,
					targetColorBuffer = CustomPass.TargetBuffer.Camera,
					targetDepthBuffer = CustomPass.TargetBuffer.None
				};
				pass.customPasses.Add(full);
			}
			Texture2D tex = SoftDot();
			pollen = Life("Pollen", tex, glow: false, 140, new Color(1f, 0.96f, 0.75f, 0.75f), 0.035f, 0.07f, 0.25f, 10f);
			butterflies = Life("Papillons", tex, glow: false, 10, new Color(1f, 0.55f, 0.85f, 1f), 0.09f, 0.14f, 1.2f, 14f);
			ParticleSystem.MainModule main = butterflies.main;
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.85f), new Color(0.45f, 0.8f, 1f));
			ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = butterflies.sizeOverLifetime;
			sizeOverLifetime.enabled = true;
			sizeOverLifetime.separateAxes = true;
			sizeOverLifetime.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(Flap(14)));
			sizeOverLifetime.y = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
			fireflies = Life("Lucioles", tex, glow: true, 70, new Color(0.85f, 1f, 0.35f, 1f), 0.05f, 0.09f, 0.6f, 16f);
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = fireflies.colorOverLifetime;
			colorOverLifetime.enabled = true;
			Gradient gradient = new Gradient();
			gradient.SetKeys(new GradientColorKey[2]
			{
				new GradientColorKey(Color.white, 0f),
				new GradientColorKey(Color.white, 1f)
			}, new GradientAlphaKey[5]
			{
				new GradientAlphaKey(0f, 0f),
				new GradientAlphaKey(1f, 0.2f),
				new GradientAlphaKey(0.1f, 0.45f),
				new GradientAlphaKey(1f, 0.7f),
				new GradientAlphaKey(0f, 1f)
			});
			colorOverLifetime.color = gradient;
		}

		private static Keyframe[] Flap(int n)
		{
			Keyframe[] array = new Keyframe[n * 2 + 1];
			for (int i = 0; i <= n * 2; i++)
			{
				array[i] = new Keyframe((float)i / (2f * (float)n), (i % 2 == 0) ? 1f : 0.15f);
			}
			return array;
		}

		private static Texture2D SoftDot()
		{
			Texture2D texture2D = new Texture2D(32, 32, TextureFormat.RGBA32, mipChain: false)
			{
				wrapMode = TextureWrapMode.Clamp,
				name = "Point doux"
			};
			for (int i = 0; i < 32; i++)
			{
				for (int j = 0; j < 32; j++)
				{
					float num = Vector2.Distance(new Vector2((float)j + 0.5f, (float)i + 0.5f), new Vector2(16f, 16f)) / 16f;
					float num2 = Mathf.Clamp01(1f - num);
					num2 = num2 * num2 * (3f - 2f * num2);
					texture2D.SetPixel(j, i, new Color(1f, 1f, 1f, num2));
				}
			}
			texture2D.Apply();
			return texture2D;
		}

		private ParticleSystem Life(string name, Texture2D tex, bool glow, int max, Color c, float size0, float size1, float speed, float radius)
		{
			GameObject gameObject = new GameObject(name);
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
			particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = true;
			main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 8f);
			main.startSpeed = 0f;
			main.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
			main.startColor = c;
			main.maxParticles = max;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.gravityModifier = 0f;
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.shapeType = ParticleSystemShapeType.Sphere;
			shape.radius = radius;
			shape.radiusThickness = 1f;
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.rateOverTime = (float)max / 6f;
			ParticleSystem.NoiseModule noise = particleSystem.noise;
			noise.enabled = true;
			noise.strength = speed;
			noise.frequency = 0.35f;
			noise.scrollSpeed = 0.2f;
			noise.octaveCount = 2;
			ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
			component.renderMode = ParticleSystemRenderMode.Billboard;
			Material material = Mats.Particles(glow, glow ? 6f : 1.2f, glow);
			Mats.ParticleTexture(material, tex);
			component.sharedMaterial = material;
			component.shadowCastingMode = ShadowCastingMode.Off;
			particleSystem.Play();
			return particleSystem;
		}

		private void LateUpdate()
		{
			if (full != null)
			{
				full.enabled = Outlines;
			}
			GameManager i = GameManager.I;
			Camera main = Camera.main;
			bool play = i != null && i.Ready && i.LocalPlayer != null && main != null;
			DayNightCycle instance = DayNightCycle.Instance;
			float num = ((instance != null) ? instance.Night01 : 0f);
			bool under = play && (Zones.Underground(main.transform.position) || main.transform.position.y < -0.2f);
			Rate(pollen, 1f - num);
			Rate(butterflies, (1f - num) * ((instance != null && instance.weatherCloud > 0.6f) ? 0.2f : 1f));
			Rate(fireflies, num);
			if (play)
			{
				Vector3 position = main.transform.position;
				pollen.transform.position = position;
				butterflies.transform.position = position + Vector3.down * 0.8f;
				fireflies.transform.position = position + Vector3.down * 0.5f;
			}
			UpdateNumbers();
			void Rate(ParticleSystem ps, float k)
			{
				ParticleSystem.EmissionModule emission = ps.emission;
				emission.rateOverTime = ((play && !under) ? ((float)ps.main.maxParticles / 6f * k) : 0f);
			}
		}

		public static void Damage(Vector3 at, float amount, bool crit = false, bool kill = false)
		{
			if (!(I == null) && !(amount <= 0.5f))
			{
				TextMeshPro textMeshPro = ((I.pool.Count > 0) ? I.pool.Pop() : null);
				if (textMeshPro == null)
				{
					GameObject gameObject = new GameObject("Dégâts");
					gameObject.transform.SetParent(I.transform, worldPositionStays: false);
					textMeshPro = gameObject.AddComponent<TextMeshPro>();
					textMeshPro.alignment = TextAlignmentOptions.Center;
					textMeshPro.fontStyle = FontStyles.Bold;
					textMeshPro.textWrappingMode = TextWrappingModes.NoWrap;
					textMeshPro.outlineWidth = 0.25f;
					textMeshPro.outlineColor = new Color32(20, 12, 30, byte.MaxValue);
					textMeshPro.sortingOrder = 50;
				}
				textMeshPro.gameObject.SetActive(value: true);
				textMeshPro.text = Mathf.RoundToInt(amount) + (kill ? "!" : "");
				TextMeshPro textMeshPro2 = textMeshPro;
				Color color;
				if (kill)
				{
					color = new Color(1f, 0.32f, 0.25f);
				}
				else
				{
					color = (crit ? new Color(1f, 0.85f, 0.2f) : Color.white);
				}
				textMeshPro2.color = color;
				Num item = new Num
				{
					t = textMeshPro,
					p = at + Vector3.up * 0.2f,
					v = new Vector3(Random.Range(-0.6f, 0.6f), 2.6f, Random.Range(-0.6f, 0.6f)),
					life = ((kill | crit) ? 1.1f : 0.8f),
					crit = (crit | kill)
				};
				I.nums.Add(item);
			}
		}

		private void UpdateNumbers()
		{
			Camera main = Camera.main;
			float deltaTime = Time.deltaTime;
			for (int num = nums.Count - 1; num >= 0; num--)
			{
				Num num2 = nums[num];
				num2.age += deltaTime;
				if (num2.age >= num2.life || main == null)
				{
					num2.t.gameObject.SetActive(value: false);
					pool.Push(num2.t);
					nums.RemoveAt(num);
				}
				else
				{
					num2.v += Vector3.down * 6f * deltaTime;
					num2.p += num2.v * deltaTime;
					float num3 = num2.age / num2.life;
					float num4 = ((num2.age < 0.12f) ? Mathf.Lerp(1.8f, 1f, num2.age / 0.12f) : 1f);
					float num5 = Vector3.Distance(main.transform.position, num2.p);
					num2.t.fontSize = (num2.crit ? 3.2f : 2.4f) * num4 * Mathf.Clamp(num5 * 0.12f, 0.6f, 3f);
					num2.t.transform.position = num2.p;
					num2.t.transform.rotation = Quaternion.LookRotation(num2.p - main.transform.position);
					Color color = num2.t.color;
					color.a = 1f - Mathf.Clamp01((num3 - 0.6f) / 0.4f);
					num2.t.color = color;
				}
			}
		}
	}
}
