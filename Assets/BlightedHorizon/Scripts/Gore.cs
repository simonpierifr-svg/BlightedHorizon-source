using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
	public static class Gore
	{
		private static ParticleSystem burst;

		private static Material particleMat;

		private static readonly Queue<GameObject> decals = new Queue<GameObject>();

		private const int MaxDecals = 70;

		private static readonly Color Blood = new Color(0.32f, 0.015f, 0.01f, 1f);

		private static Material fireMat;

		private static Material sparkMat;

		private static float Light
		{
			get
			{
				if (!(DayNightCycle.Instance != null))
				{
					return 1f;
				}
				return 1f - 0.75f * DayNightCycle.Instance.Night01;
			}
		}

		private static Texture2D Droplet()
		{
			Texture2D texture2D = new Texture2D(32, 32, TextureFormat.RGBA32, mipChain: false)
			{
				wrapMode = TextureWrapMode.Clamp
			};
			Color32[] array = new Color32[1024];
			for (int i = 0; i < 32; i++)
			{
				for (int j = 0; j < 32; j++)
				{
					float num = new Vector2((float)j - 16f + 0.5f, (float)i - 16f + 0.5f).magnitude / 16f;
					byte a = (byte)(Mathf.Clamp01(1f - num) * Mathf.Clamp01(1f - num) * 255f);
					array[i * 32 + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, a);
				}
			}
			texture2D.SetPixels32(array);
			texture2D.Apply();
			return texture2D;
		}

		private static void Init()
		{
			if (!(burst != null))
			{
				_ = GraphicsSettings.currentRenderPipeline;
				particleMat = Mats.Particles();
				Mats.ParticleTexture(particleMat, Droplet());
				GameObject gameObject = new GameObject("Sang (gerbes)");
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
				burst = gameObject.AddComponent<ParticleSystem>();
				burst.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
				ParticleSystem.MainModule main = burst.main;
				main.loop = false;
				main.playOnAwake = false;
				main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
				main.startSpeed = 0f;
				main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.11f);
				main.gravityModifier = 1.6f;
				main.simulationSpace = ParticleSystemSimulationSpace.World;
				main.maxParticles = 1500;
				ParticleSystem.EmissionModule emission = burst.emission;
				emission.enabled = false;
				ParticleSystem.ShapeModule shape = burst.shape;
				shape.enabled = false;
				ParticleSystem.ColorOverLifetimeModule colorOverLifetime = burst.colorOverLifetime;
				colorOverLifetime.enabled = true;
				Gradient gradient = new Gradient();
				gradient.SetKeys(new GradientColorKey[2]
				{
					new GradientColorKey(Color.white, 0f),
					new GradientColorKey(new Color(0.6f, 0.6f, 0.6f), 1f)
				}, new GradientAlphaKey[3]
				{
					new GradientAlphaKey(1f, 0f),
					new GradientAlphaKey(1f, 0.7f),
					new GradientAlphaKey(0f, 1f)
				});
				colorOverLifetime.color = gradient;
				ParticleSystemRenderer component = burst.GetComponent<ParticleSystemRenderer>();
				component.sharedMaterial = particleMat;
				component.renderMode = ParticleSystemRenderMode.Stretch;
				component.velocityScale = 0.04f;
				component.lengthScale = 1.2f;
				burst.Play();
			}
		}

		public static void Burst(Vector3 pos, Vector3 dir, int count = 40, float speed = 3.5f)
		{
			if (Application.isPlaying)
			{
				Init();
				dir = ((dir.sqrMagnitude > 0.001f) ? dir.normalized : Vector3.up);
				Color color = Blood * (0.8f + 0.6f * Light);
				color.a = 1f;
				ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
				{
					startColor = color,
					applyShapeToPosition = false
				};
				for (int i = 0; i < count; i++)
				{
					emitParams.position = pos + UnityEngine.Random.insideUnitSphere * 0.06f;
					emitParams.velocity = (dir + UnityEngine.Random.insideUnitSphere * 0.7f + Vector3.up * 0.25f).normalized * speed * UnityEngine.Random.Range(0.3f, 1.2f);
					burst.Emit(emitParams, 1);
				}
				for (int j = 0; j < 2; j++)
				{
					Decal(pos + dir * UnityEngine.Random.Range(0.3f, 1.4f) + UnityEngine.Random.insideUnitSphere * 0.4f, UnityEngine.Random.Range(0.45f, 0.9f));
				}
			}
		}

		public static void Drip(Vector3 pos)
		{
			if (Application.isPlaying)
			{
				Init();
				Color color = Blood * (0.8f + 0.6f * Light);
				color.a = 1f;
				burst.Emit(new ParticleSystem.EmitParams
				{
					position = pos,
					velocity = UnityEngine.Random.insideUnitSphere * 0.3f,
					startColor = color,
					startSize = 0.04f
				}, 1);
			}
		}

		public static void Stump(Transform attach, Vector3 pos)
		{
			if (Application.isPlaying)
			{
				Init();
				GameObject gameObject = new GameObject("Jet de sang");
				gameObject.transform.SetParent(attach, worldPositionStays: true);
				gameObject.transform.position = pos;
				ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
				particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
				ParticleSystem.MainModule main = particleSystem.main;
				main.duration = 2.6f;
				main.loop = false;
				main.startLifetime = 0.8f;
				main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
				main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
				main.gravityModifier = 1.5f;
				main.simulationSpace = ParticleSystemSimulationSpace.World;
				Color color = Blood * (0.8f + 0.6f * Light);
				color.a = 1f;
				main.startColor = color;
				ParticleSystem.EmissionModule emission = particleSystem.emission;
				emission.rateOverTime = new ParticleSystem.MinMaxCurve(60f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.05f));
				ParticleSystem.ShapeModule shape = particleSystem.shape;
				shape.shapeType = ParticleSystemShapeType.Cone;
				shape.angle = 18f;
				shape.radius = 0.03f;
				gameObject.transform.rotation = Quaternion.LookRotation(Vector3.up + UnityEngine.Random.insideUnitSphere * 0.4f);
				ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
				component.sharedMaterial = particleMat;
				component.renderMode = ParticleSystemRenderMode.Stretch;
				component.velocityScale = 0.04f;
				component.lengthScale = 1.2f;
				particleSystem.Play();
				UnityEngine.Object.Destroy(gameObject, 4f);
				Decal(pos, 0.9f);
			}
		}

		/// <summary>Flammes : langues de feu (shader Flamme) et quelques étincelles. La taille se règle par localScale.</summary>
		public static ParticleSystem Fire(Transform parent, Vector3 local)
		{
			if (!Application.isPlaying)
			{
				return null;
			}
			Init();
			if (fireMat == null)
			{
				fireMat = new Material(Resources.Load<Shader>("Shaders/Flamme"));
				fireMat.SetTexture("_NoiseMap", FlameNoise.Texture());
				sparkMat = Mats.Particles(additive: true, 9000f, light: true);
				sparkMat.SetFloat("_Plancher", 4f);
				Mats.ParticleTexture(sparkMat, particleMat.GetTexture("_BaseMap"));
			}
			GameObject gameObject = new GameObject("Flammes");
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = local;
			gameObject.AddComponent<FlameSway>();
			ParticleSystem flames = gameObject.AddComponent<ParticleSystem>();
			flames.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = flames.main;
			main.loop = true;
			main.prewarm = true;
			main.duration = 1f;
			main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
			main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
			main.startSize3D = true;
			main.startSizeX = new ParticleSystem.MinMaxCurve(0.3f, 0.46f);
			main.startSizeY = new ParticleSystem.MinMaxCurve(0.5f, 0.92f);
			main.startSizeZ = 0.3f;
			// la flamme reste accrochée à sa source ; FlameSway la couche quand la source avance
			main.simulationSpace = ParticleSystemSimulationSpace.Local;
			main.maxParticles = 40;
			main.startColor = Color.white;
			ParticleSystem.EmissionModule emission = flames.emission;
			emission.rateOverTime = 26f;
			ParticleSystem.ShapeModule shape = flames.shape;
			shape.shapeType = ParticleSystemShapeType.Cone;
			shape.angle = 6f;
			shape.radius = 0.14f;
			shape.rotation = new Vector3(-90f, 0f, 0f);
			ParticleSystem.SizeOverLifetimeModule size = flames.sizeOverLifetime;
			size.enabled = true;
			size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.55f)));
			ParticleSystemRenderer renderer = gameObject.GetComponent<ParticleSystemRenderer>();
			renderer.sharedMaterial = fireMat;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			// base de la langue juste sous le point d'émission (le bas de l'image est fondu)
			renderer.pivot = new Vector3(0f, 0.27f, 0f);
			renderer.maxParticleSize = 3f;
			renderer.SetActiveVertexStreams(FlameStreams);
			Sparks(gameObject.transform);
			return flames;
		}

		private static readonly List<ParticleSystemVertexStream> FlameStreams = new List<ParticleSystemVertexStream>
		{
			ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.StableRandomX, ParticleSystemVertexStream.AgePercent
		};

		private static void Sparks(Transform parent)
		{
			GameObject gameObject = new GameObject("Étincelles");
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			ParticleSystem sparks = gameObject.AddComponent<ParticleSystem>();
			sparks.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = sparks.main;
			main.loop = true;
			main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
			main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
			main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.018f);
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.7f, 0.3f));
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.maxParticles = 16;
			ParticleSystem.EmissionModule emission = sparks.emission;
			emission.rateOverTime = 4f;
			ParticleSystem.ShapeModule shape = sparks.shape;
			shape.shapeType = ParticleSystemShapeType.Cone;
			shape.angle = 14f;
			shape.radius = 0.03f;
			shape.rotation = new Vector3(-90f, 0f, 0f);
			ParticleSystem.NoiseModule noise = sparks.noise;
			noise.enabled = true;
			noise.strength = 0.5f;
			noise.frequency = 1.6f;
			noise.scrollSpeed = 0.6f;
			ParticleSystem.ColorOverLifetimeModule color = sparks.colorOverLifetime;
			color.enabled = true;
			Gradient gradient = new Gradient();
			gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.35f, 0.15f), 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
			color.color = gradient;
			ParticleSystemRenderer renderer = gameObject.GetComponent<ParticleSystemRenderer>();
			renderer.sharedMaterial = sparkMat;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
		}

		public static void Decal(Vector3 pos, float size)
		{
			if (!Application.isPlaying)
			{
				return;
			}
			Init();
			if (!Physics.Raycast(pos + Vector3.up * 0.6f, Vector3.down, out var hitInfo, 4f, -1, QueryTriggerInteraction.Ignore) || hitInfo.collider.GetComponentInParent<Infected>() != null || hitInfo.collider.GetComponentInParent<Animal>() != null || hitInfo.collider.GetComponent<CharacterController>() != null)
			{
				return;
			}
			GameObject gameObject;
			if (decals.Count >= 70)
			{
				gameObject = decals.Dequeue();
				if (gameObject == null)
				{
					gameObject = NewDecal();
				}
			}
			else
			{
				gameObject = NewDecal();
			}
			if (gameObject == null)
			{
				return;
			}
			gameObject.transform.SetPositionAndRotation(hitInfo.point, Quaternion.LookRotation(-hitInfo.normal) * Quaternion.Euler(0f, 0f, UnityEngine.Random.value * 360f));
			DecalProjector d = gameObject.GetComponent<DecalProjector>();
			d.size = new Vector3(size * 1.5f, size * 1.5f, 0.3f);
			decals.Enqueue(gameObject);
		}

		private static GameObject NewDecal()
		{
			Transform t = Tache(Sang(UnityEngine.Random.Range(0, NbSangs)), 1f, 50f);
			return t != null ? t.gameObject : null;
		}

        /// Tache projetée : elle épouse le sol et ne reflète pas le ciel comme le faisait une plaque.
        public static Transform Tache(Material m, float taille, float portee)
        {
            if (m == null) return null;
            var go = new GameObject("Tache de sang");
            go.SetActive(false);
            var d = go.AddComponent<DecalProjector>();
            d.material = m; d.size = new Vector3(taille, taille, 0.34f); d.pivot = Vector3.zero;
            d.drawDistance = portee; d.fadeScale = 0.8f;
            // seulement ce qui est à plat : pas de coulures étirées sur les flancs
            d.startAngleFade = 55f; d.endAngleFade = 85f;
            go.SetActive(true);
            return go.transform;
        }

        public const int NbSangs = 3;

        static readonly Material[] sangs = new Material[NbSangs];

        /// Sang séché, dessiné une fois puis partagé par les corps, les coups et les membres.
        public static Material Sang(int n)
        {
            if (sangs[n] != null) return sangs[n];
            Material source = Resources.Load<Material>("Materiaux/D_tache");
            if (source == null) return null;
            const int T = 512;
            var h = new System.Random(811 + n * 97);
            var px = new Color32[T * T];
            float g = 13f + n * 21f;
            // gouttes projetées autour de la mare
            var jet = new float[T * T];
            for (int i = 0; i < 70; i++)
            {
                float a = (float)h.NextDouble() * Mathf.PI * 2f, d = 0.45f + 0.5f * Mathf.Pow((float)h.NextDouble(), 1.4f);
                float cx = (Mathf.Cos(a) * d + 1f) * T * 0.5f, cy = (Mathf.Sin(a) * d + 1f) * T * 0.5f, rg = (0.006f + 0.028f * Mathf.Pow((float)h.NextDouble(), 3f)) * T * 0.5f;
                for (int y = Mathf.Max(0, (int)(cy - rg)); y <= Mathf.Min(T - 1, (int)(cy + rg) + 1); y++)
                    for (int x = Mathf.Max(0, (int)(cx - rg)); x <= Mathf.Min(T - 1, (int)(cx + rg) + 1); x++)
                        jet[y * T + x] = Mathf.Max(jet[y * T + x], 0.85f * Mathf.Clamp01((rg - Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy))) / 1.5f));
            }
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = x * 2f / T - 1f, v = y * 2f / T - 1f, d = Mathf.Sqrt(u * u + v * v);
                    float bord = 0.22f + 0.5f * Mathf.PerlinNoise(g + u * 1.7f + 5f, g + v * 1.7f + 5f) + 0.12f * (Mathf.PerlinNoise(g + u * 7f + 20f, g + v * 7f + 20f) - 0.5f) + 0.05f * (Mathf.PerlinNoise(g + u * 26f + 60f, g + v * 26f + 60f) - 0.5f);
                    float dedans = bord - d, alpha = Mathf.SmoothStep(0f, 1f, dedans / 0.035f);
                    // le liseré sèche en premier : plus sombre au bord, bu par la terre au centre
                    float lisere = Mathf.Exp(-Mathf.Pow((dedans - 0.03f) / 0.03f, 2f));
                    float bu = 0.62f + 0.38f * Mathf.PerlinNoise(g + u * 11f + 90f, g + v * 11f + 90f);
                    alpha *= Mathf.Lerp(0.88f * bu, 0.95f, lisere);
                    alpha = Mathf.Max(alpha, jet[y * T + x]);
                    alpha *= Mathf.Clamp01((1f - d) / 0.04f);
                    float s = Mathf.Lerp(1f, 0.6f, lisere) * (0.8f + 0.4f * Mathf.PerlinNoise(g + u * 5f + 40f, g + v * 5f + 40f));
                    px[y * T + x] = new Color(0.2f * s, 0.048f * s, 0.032f * s, alpha);
                }
            var t = new Texture2D(T, T, TextureFormat.RGBA32, true, false) { name = "Sang " + n, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px); t.Apply(true, true);
            var m = new Material(source) { name = "Sang " + n };
            m.SetTexture("_BaseColorMap", t);
            return sangs[n] = m;
        }
	}
}
