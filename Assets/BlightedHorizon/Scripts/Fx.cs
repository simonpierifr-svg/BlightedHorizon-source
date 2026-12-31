using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	public static class Fx
	{
		private static ParticleSystem dust;

		private static ParticleSystem sparks;

		private static ParticleSystem smoke;

		private static ParticleSystem fireball;

		/// Suie qui prend le relais de la flamme, poussière chassée au ras du sol, mottes et gravillons projetés.
		private static ParticleSystem suie;

		private static ParticleSystem rasDuSol;

		private static ParticleSystem mottes;

		private static Material soft;

		private static FastNoiseLite bruit;

		private static int liveDebris;

		private static Material scorchMat;

		private static readonly Queue<GameObject> scorches = new Queue<GameObject>();

		public static float shake;

		private static float Light
		{
			get
			{
				if (!(DayNightCycle.Instance != null))
				{
					return 1f;
				}
				return 1f - 0.7f * DayNightCycle.Instance.Night01;
			}
		}

		private static Texture2D SoftTex()
		{
			Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: true)
			{
				wrapMode = TextureWrapMode.Clamp
			};
			Color32[] array = new Color32[4096];
			for (int i = 0; i < 64; i++)
			{
				for (int j = 0; j < 64; j++)
				{
					float num = new Vector2((float)j - 32f + 0.5f, (float)i - 32f + 0.5f).magnitude / 32f;
					float num2 = 0.75f + 0.25f * Mathf.PerlinNoise((float)j * 0.15f, (float)i * 0.15f);
					byte a = (byte)(Mathf.Clamp01(1f - num) * Mathf.Clamp01(1f - num) * num2 * 255f);
					array[i * 64 + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, a);
				}
			}
			texture2D.SetPixels32(array);
			texture2D.Apply(updateMipmaps: true);
			return texture2D;
		}

		private static Texture2D texVolutes;

		private static Texture2D texBrule;

		/// Images calculées au lancement du jeu : à la première poussière, le calcul aurait fait sauter une image.
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void PreparerImages()
		{
			// quitter une partie arrête le décompte des débris en cours : il repart de zéro avec la scène
			UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (m == UnityEngine.SceneManagement.LoadSceneMode.Single) liveDebris = 0; };
			if (texVolutes == null)
			{
				texVolutes = TexVolutes();
			}
			if (texBrule == null)
			{
				texBrule = TexBrule();
			}
		}

		/// Bruit naturel partagé : fractal doux, centré sur zéro, à peu près entre -1 et 1.
		private static float Bruit(float x, float y, float z = 0f)
		{
			if (bruit == null)
			{
				bruit = new FastNoiseLite(7331);
				bruit.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
				bruit.SetFractalType(FastNoiseLite.FractalType.FBm);
				bruit.SetFractalOctaves(3);
				bruit.SetFrequency(1f);
			}
			return bruit.GetNoise(x, y, z);
		}

		/// Remous de l'air en un point : deux bouffées voisines partent ensemble, d'où des volutes et non un nuage uniforme.
		private static Vector3 Remous(Vector3 p, float echelle)
		{
			float t = Time.time * 0.35f;
			p *= echelle;
			return new Vector3(Bruit(p.x, p.y + t, p.z), Bruit(p.x + 31.7f, p.y + t, p.z - 12.3f), Bruit(p.x - 57.1f, p.y + t, p.z + 44.9f)) * 1.6f;
		}

		/// Quatre bouffées de fumée différentes (2 × 2), au contour déchiqueté et au relief marqué.
		private static Texture2D TexVolutes()
		{
			const int T = 256, C = T / 2;
			var n = new FastNoiseLite(907);
			n.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
			n.SetFractalType(FastNoiseLite.FractalType.FBm);
			n.SetFractalOctaves(4);
			n.SetFrequency(0.022f);
			var px = new Color32[T * T];
			for (int y = 0; y < T; y++)
			{
				for (int x = 0; x < T; x++)
				{
					int bouffee = x / C + y / C * 2;
					float u = x % C - C / 2f + 0.5f, v = y % C - C / 2f + 0.5f, o = bouffee * 400f;
					float r = Mathf.Sqrt(u * u + v * v) / (C / 2f);
					float b = n.GetNoise(u + o, v, bouffee * 90f);
					// le bord avance et recule avec le bruit, mais reste toujours dans sa case
					float corps = Mathf.Clamp01((0.78f + 0.5f * b - r) * 2.1f) * Mathf.Clamp01((1f - r) * 7f);
					float a = corps * corps * (3f - 2f * corps) * Mathf.Clamp01(0.72f + 0.55f * b);
					float relief = Mathf.Clamp01(0.86f + 0.34f * n.GetNoise(u + o + 3f, v + 5f, bouffee * 90f + 20f));
					byte g = (byte)(relief * 255f);
					px[y * T + x] = new Color32(g, g, g, (byte)(a * 255f));
				}
			}
			var tex = new Texture2D(T, T, TextureFormat.RGBA32, mipChain: true) { name = "Volutes", wrapMode = TextureWrapMode.Clamp };
			tex.SetPixels32(px);
			tex.Apply(updateMipmaps: true, makeNoLongerReadable: true);
			return tex;
		}

		/// Trace de brûlé : cœur noir, langues de suie de longueur inégale, bord mangé par la terre.
		private static Texture2D TexBrule()
		{
			const int T = 256;
			var n = new FastNoiseLite(4111);
			n.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
			n.SetFractalType(FastNoiseLite.FractalType.FBm);
			n.SetFractalOctaves(4);
			n.SetFrequency(1f);
			var px = new Color32[T * T];
			for (int y = 0; y < T; y++)
			{
				for (int x = 0; x < T; x++)
				{
					float u = (x + 0.5f) / T * 2f - 1f, v = (y + 0.5f) / T * 2f - 1f;
					float r = Mathf.Sqrt(u * u + v * v), l = Mathf.Max(r, 0.001f);
					float cx = u / l, cy = v / l;
					// projections rayonnantes : bruit lu sur le cercle, à peine modifié en s'éloignant
					float langues = n.GetNoise(cx * 1.5f, cy * 1.5f, r * 1.1f);
					float grain = n.GetNoise(u * 5f + 40f, v * 5f, 9f);
					float portee = 0.6f + 0.26f * langues + 0.14f * grain;
					float a = Mathf.Clamp01((portee - r) / 0.34f + 0.12f);
					a = a * a * (3f - 2f * a) * Mathf.Clamp01(0.9f + 0.45f * grain) * Mathf.Clamp01((0.97f - r) * 9f);
					float clair = Mathf.Clamp01(0.3f + 0.75f * Mathf.InverseLerp(0.15f, 0.7f, r) + 0.2f * grain);
					byte g = (byte)(clair * 255f);
					px[y * T + x] = new Color32(g, (byte)(g * 0.95f), (byte)(g * 0.88f), (byte)(Mathf.Clamp01(a) * 255f));
				}
			}
			var tex = new Texture2D(T, T, TextureFormat.RGBA32, mipChain: true) { name = "Brûlé", wrapMode = TextureWrapMode.Clamp };
			tex.SetPixels32(px);
			tex.Apply(updateMipmaps: true, makeNoLongerReadable: true);
			return tex;
		}

		/// L'air freine vite les gaz : l'explosion se détend d'un coup puis traîne.
		private static void Freiner(ParticleSystem ps, float frein)
		{
			ParticleSystem.LimitVelocityOverLifetimeModule l = ps.limitVelocityOverLifetime;
			l.enabled = true;
			l.limit = 1000f;
			l.dampen = 0f;
			l.drag = frein;
			l.multiplyDragByParticleSize = false;
			l.multiplyDragByParticleVelocity = false;
		}

		/// Une bouffée au hasard parmi les quatre de l'image, et un léger brassage continu.
		private static void Volutes(ParticleSystem ps, float brassage)
		{
			ParticleSystem.TextureSheetAnimationModule f = ps.textureSheetAnimation;
			f.enabled = true;
			f.mode = ParticleSystemAnimationMode.Grid;
			f.numTilesX = 2;
			f.numTilesY = 2;
			f.animation = ParticleSystemAnimationType.WholeSheet;
			f.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 0.9999f);
			if (brassage > 0f)
			{
				ParticleSystem.NoiseModule n = ps.noise;
				n.enabled = true;
				n.strength = brassage;
				n.frequency = 0.22f;
				n.scrollSpeed = 0.25f;
				n.octaveCount = 1;
				n.quality = ParticleSystemNoiseQuality.Medium;
			}
		}

		private static ParticleSystem Make(string name, Material m, float gravity, int max, ParticleSystemRenderMode mode, Gradient fade, AnimationCurve grow)
		{
			GameObject gameObject = new GameObject(name);
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
			ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
			particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = false;
			main.playOnAwake = false;
			main.startSpeed = 0f;
			main.gravityModifier = gravity;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.maxParticles = max;
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.enabled = false;
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = false;
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
			colorOverLifetime.enabled = true;
			colorOverLifetime.color = fade;
			if (grow != null)
			{
				ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particleSystem.sizeOverLifetime;
				sizeOverLifetime.enabled = true;
				sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, grow);
			}
			ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
			component.sharedMaterial = m;
			component.renderMode = mode;
			component.shadowCastingMode = ShadowCastingMode.Off;
			if (mode == ParticleSystemRenderMode.Stretch)
			{
				component.velocityScale = 0.06f;
				component.lengthScale = 1.5f;
			}
			ParticleSystem.RotationOverLifetimeModule rotationOverLifetime = particleSystem.rotationOverLifetime;
			rotationOverLifetime.enabled = mode == ParticleSystemRenderMode.Billboard;
			rotationOverLifetime.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
			particleSystem.Play();
			return particleSystem;
		}

		private static Gradient Fade(Color a, Color b, float peak = 0.12f, float alpha = 1f)
		{
			Gradient gradient = new Gradient();
			gradient.SetKeys(new GradientColorKey[2]
			{
				new GradientColorKey(a, 0f),
				new GradientColorKey(b, 1f)
			}, new GradientAlphaKey[4]
			{
				new GradientAlphaKey(0f, 0f),
				new GradientAlphaKey(alpha, peak),
				new GradientAlphaKey(alpha * 0.6f, 0.6f),
				new GradientAlphaKey(0f, 1f)
			});
			return gradient;
		}

		private static void Init()
		{
			if (!(dust != null))
			{
				Texture2D tex = SoftTex();
				soft = Mats.Particles();
				Mats.ParticleTexture(soft, tex);
				Material m = Mats.Particles(additive: true, 6000f, light: true);
				Mats.ParticleTexture(m, tex);
				PreparerImages();
				Texture2D volutes = texVolutes;
				Material nuage = Mats.Particles();
				Mats.ParticleTexture(nuage, volutes);
				Material m2 = Mats.Particles(additive: true, 9000f, light: true);
				Mats.ParticleTexture(m2, volutes);
				dust = Make("Poussière", nuage, 0.05f, 2500, ParticleSystemRenderMode.Billboard, Fade(Color.white, Color.white, 0.1f, 0.85f), AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.6f));
				smoke = Make("Fumée", nuage, -0.04f, 2000, ParticleSystemRenderMode.Billboard, Fade(Color.white, Color.white, 0.08f, 0.9f), AnimationCurve.EaseInOut(0f, 0.4f, 1f, 2.4f));
				sparks = Make("Étincelles", m, 1.2f, 1500, ParticleSystemRenderMode.Stretch, Fade(Color.white, new Color(1f, 0.4f, 0.1f), 0.02f), AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
				// la flamme passe du blanc chaud au rouge sombre et s'éteint vite ; la suie, née au même endroit, la remplace
				var feu = new Gradient();
				feu.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.93f, 0.75f), 0f), new GradientColorKey(new Color(1f, 0.6f, 0.24f), 0.18f), new GradientColorKey(new Color(0.55f, 0.16f, 0.04f), 0.55f), new GradientColorKey(new Color(0.12f, 0.025f, 0.01f), 1f) },
					new[] { new GradientAlphaKey(0.4f, 0f), new GradientAlphaKey(1f, 0.05f), new GradientAlphaKey(0.75f, 0.24f), new GradientAlphaKey(0f, 0.5f) /* le rouge sombre, ajouté au bleu du ciel, virait au rose */ });
				fireball = Make("Boule de feu", m2, -0.15f, 800, ParticleSystemRenderMode.Billboard, feu, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1.7f));
				var noir = new Gradient();
				noir.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.5f, 0.26f), 0f), new GradientColorKey(new Color(0.6f, 0.5f, 0.44f), 0.12f), new GradientColorKey(new Color(1f, 0.98f, 0.95f), 0.7f), new GradientColorKey(Color.white, 1f) },
					new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.15f, 0.03f), new GradientAlphaKey(0.9f, 0.12f), new GradientAlphaKey(0.5f, 0.5f), new GradientAlphaKey(0f, 1f) });
				suie = Make("Suie", nuage, -0.05f, 400, ParticleSystemRenderMode.Billboard, noir, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 2.3f));
				rasDuSol = Make("Poussière au ras du sol", nuage, 0f, 600, ParticleSystemRenderMode.Billboard, Fade(Color.white, Color.white, 0.06f, 0.75f), AnimationCurve.EaseInOut(0f, 0.35f, 1f, 2.2f));
				mottes = Make("Mottes", soft, 1f, 600, ParticleSystemRenderMode.Stretch, Fade(Color.white, Color.white, 0.02f, 1f), null);
				Freiner(fireball, 4.5f);
				Freiner(suie, 3.2f);
				Freiner(rasDuSol, 3.4f);
				Freiner(mottes, 0.35f);
				Volutes(dust, 0f);
				Volutes(smoke, 0.45f);
				Volutes(fireball, 0f);
				Volutes(suie, 0.6f);
				Volutes(rasDuSol, 0.25f);
				// dessinée par-dessus la flamme, qu'elle étouffe en s'épaississant
				suie.GetComponent<ParticleSystemRenderer>().sortingFudge = -5f;
			}
		}

		public static void Dust(Vector3 pos, float radius, Color color, int count = 30, float speed = 1.2f)
		{
			if (Application.isPlaying)
			{
				Init();
				Color color2 = color * (0.55f + 0.45f * Light);
				color2.a = 1f;
				ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
				{
					applyShapeToPosition = false
				};
				for (int i = 0; i < count; i++)
				{
					emitParams.position = pos + Vector3.Scale(UnityEngine.Random.insideUnitSphere, new Vector3(radius, radius * 0.5f, radius));
					emitParams.velocity = (UnityEngine.Random.insideUnitSphere + Vector3.up * 0.5f) * speed;
					emitParams.startSize = UnityEngine.Random.Range(0.5f, 1.2f) * Mathf.Max(0.4f, radius);
					emitParams.startLifetime = UnityEngine.Random.Range(1.5f, 3.5f);
					emitParams.startColor = color2 * UnityEngine.Random.Range(0.85f, 1.1f);
					emitParams.rotation = UnityEngine.Random.value * 360f;
					dust.Emit(emitParams, 1);
				}
			}
		}

		private static ParticleSystem drops;

		private static ParticleSystem bubbles;

		private static void InitWater()
		{
			Init();
			if (drops == null)
			{
				drops = Make("Gouttes", soft, 1f, 1500, ParticleSystemRenderMode.Stretch, Fade(Color.white, Color.white, 0.03f, 0.9f), null);
				bubbles = Make("Bulles", soft, -0.05f, 300, ParticleSystemRenderMode.Billboard, Fade(Color.white, Color.white, 0.1f, 0.6f), AnimationCurve.Linear(0f, 0.7f, 1f, 1.4f));
			}
		}

		/// <summary>Éclaboussure à la surface de l'eau ; force de 0 (main qui entre dans l'eau) à 1 (plongeon de haut).</summary>
		public static void Splash(Vector3 pos, float force)
		{
			if (!Application.isPlaying)
			{
				return;
			}
			InitWater();
			force = Mathf.Clamp01(force);
			Color c = new Color(0.86f, 0.93f, 0.96f) * (0.45f + 0.55f * Light);
			ParticleSystem.EmitParams e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
			int n = 6 + Mathf.RoundToInt(90f * force);
			for (int i = 0; i < n; i++)
			{
				float a = UnityEngine.Random.value * MathF.PI * 2f;
				Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
				float r = UnityEngine.Random.value;
				e.position = pos + dir * r * (0.08f + 0.5f * force);
				e.velocity = dir * (0.3f + 1.6f * force) * UnityEngine.Random.value + Vector3.up * (0.6f + 4.2f * force) * UnityEngine.Random.Range(0.4f, 1f) * (1f - 0.5f * r);
				e.startSize = UnityEngine.Random.Range(0.008f, 0.02f + 0.03f * force);
				e.startLifetime = UnityEngine.Random.Range(0.35f, 0.6f + 0.6f * force);
				Color k = c;
				k.a = UnityEngine.Random.Range(0.5f, 0.95f);
				e.startColor = k;
				drops.Emit(e, 1);
			}
			if (force > 0.35f)
			{
				Dust(pos + Vector3.up * 0.1f, 0.35f + 0.6f * force, new Color(0.86f, 0.93f, 0.96f), Mathf.RoundToInt(10f * force), 0.5f + force);
			}
		}

		/// <summary>Bulles d'air expirées sous l'eau.</summary>
		public static void Bubbles(Vector3 pos, int count)
		{
			if (!Application.isPlaying)
			{
				return;
			}
			InitWater();
			Color c = new Color(0.8f, 0.93f, 0.95f) * (0.45f + 0.55f * Light);
			c.a = 0.8f;
			ParticleSystem.EmitParams e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
			for (int i = 0; i < count; i++)
			{
				e.position = pos + UnityEngine.Random.insideUnitSphere * 0.06f;
				e.velocity = UnityEngine.Random.insideUnitSphere * 0.12f + Vector3.up * UnityEngine.Random.Range(0.5f, 0.9f);
				e.startSize = UnityEngine.Random.Range(0.008f, 0.03f);
				e.startLifetime = UnityEngine.Random.Range(1f, 2.2f);
				e.startColor = c;
				bubbles.Emit(e, 1);
			}
		}

		public static void Sparks(Vector3 pos, Vector3 normal, int count = 14, float speed = 5f)
		{
			if (Application.isPlaying)
			{
				Init();
				ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
				{
					applyShapeToPosition = false
				};
				for (int i = 0; i < count; i++)
				{
					emitParams.position = pos;
					emitParams.velocity = (normal + UnityEngine.Random.insideUnitSphere * 0.9f).normalized * speed * UnityEngine.Random.Range(0.4f, 1.2f);
					emitParams.startSize = UnityEngine.Random.Range(0.012f, 0.03f);
					emitParams.startLifetime = UnityEngine.Random.Range(0.25f, 0.7f);
					emitParams.startColor = new Color(1f, UnityEngine.Random.Range(0.6f, 0.85f), 0.35f, 1f);
					sparks.Emit(emitParams, 1);
				}
			}
		}

		public static void Smoke(Vector3 pos, float radius, int count, float rise = 1.5f, float life = 6f, float dark = 0.25f)
		{
			if (Application.isPlaying)
			{
				Init();
				ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
				{
					applyShapeToPosition = false
				};
				for (int i = 0; i < count; i++)
				{
					emitParams.position = pos + UnityEngine.Random.insideUnitSphere * radius * 0.6f;
					emitParams.velocity = Vector3.up * rise * UnityEngine.Random.Range(0.5f, 1.3f) + UnityEngine.Random.insideUnitSphere * radius * 0.15f + Remous(emitParams.position, 0.9f / Mathf.Max(0.3f, radius)) * radius * 0.45f;
					emitParams.startSize = radius * UnityEngine.Random.Range(0.8f, 1.6f);
					emitParams.startLifetime = life * UnityEngine.Random.Range(0.6f, 1.2f);
					emitParams.rotation = UnityEngine.Random.value * 360f;
					float num = dark * UnityEngine.Random.Range(0.8f, 1.2f) * (0.5f + 0.5f * Light);
					emitParams.startColor = new Color(num, num * 0.97f, num * 0.94f, 1f);
					smoke.Emit(emitParams, 1);
				}
			}
		}

		public static void Debris(Vector3 pos, float radius, Material mat, int count, Vector2 size, float force = 4f, PrimitiveType shape = PrimitiveType.Cube, string model = null)
		{
			if (!Application.isPlaying)
			{
				return;
			}
			for (int i = 0; i < count; i++)
			{
				if (liveDebris >= 140)
				{
					break;
				}
				float num = UnityEngine.Random.Range(size.x, size.y);
				GameObject gameObject;
				if (model != null && PropLibrary.Has(model))
				{
					gameObject = PropLibrary.Spawn(model, pos, UnityEngine.Random.value * 360f, num, null);
				}
				else
				{
					gameObject = GameObject.CreatePrimitive(shape);
					gameObject.transform.localScale = new Vector3(num, num * UnityEngine.Random.Range(0.4f, 1f), num * UnityEngine.Random.Range(0.6f, 1.4f));
				}
				if (gameObject == null)
				{
					continue;
				}
				gameObject.name = "Débris";
				gameObject.transform.position = pos + UnityEngine.Random.insideUnitSphere * radius * 0.6f + Vector3.up * 0.2f;
				gameObject.transform.rotation = UnityEngine.Random.rotation;
				MeshRenderer[] componentsInChildren;
				if (mat != null)
				{
					componentsInChildren = gameObject.GetComponentsInChildren<MeshRenderer>();
					foreach (MeshRenderer meshRenderer in componentsInChildren)
					{
						Material[] sharedMaterials = meshRenderer.sharedMaterials;
						for (int k = 0; k < sharedMaterials.Length; k++)
						{
							sharedMaterials[k] = mat;
						}
						meshRenderer.sharedMaterials = sharedMaterials;
					}
				}
				componentsInChildren = gameObject.GetComponentsInChildren<MeshRenderer>();
				for (int j = 0; j < componentsInChildren.Length; j++)
				{
					componentsInChildren[j].shadowCastingMode = ShadowCastingMode.On;
				}
				gameObject.layer = 2;
				Rigidbody rigidbody = gameObject.AddComponent<Rigidbody>();
				rigidbody.mass = Mathf.Max(0.2f, num * num * num * 600f);
				rigidbody.linearVelocity = ((gameObject.transform.position - pos).normalized + Vector3.up * 0.9f).normalized * force * UnityEngine.Random.Range(0.4f, 1.1f);
				rigidbody.angularVelocity = UnityEngine.Random.insideUnitSphere * 8f;
				liveDebris++;
				GameManager.I.StartCoroutine(Sink(gameObject, UnityEngine.Random.Range(5f, 8f)));
			}
		}

		private static IEnumerator Sink(GameObject c, float after)
		{
			yield return new WaitForSeconds(after);
			if (c != null)
			{
				Rigidbody component = c.GetComponent<Rigidbody>();
				if (component != null)
				{
					UnityEngine.Object.Destroy(component);
				}
				Collider[] componentsInChildren = c.GetComponentsInChildren<Collider>();
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					UnityEngine.Object.Destroy(componentsInChildren[i]);
				}
				Vector3 from = c.transform.position;
				for (float k = 0f; k < 1f; k += Time.deltaTime / 1.5f)
				{
					if (!(c != null))
					{
						break;
					}
					c.transform.position = from + Vector3.down * k * 0.6f;
					yield return null;
				}
				if (c != null)
				{
					UnityEngine.Object.Destroy(c);
				}
			}
			liveDebris--;
		}

		public static void Explosion(Vector3 pos, float radius, bool dirt = true)
		{
			if (!Application.isPlaying)
			{
				return;
			}
			Init();
			var e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
			float graine = UnityEngine.Random.value * 500f;
			float jour = 0.5f + 0.5f * Light;
			Color terre = dirt ? new Color(0.42f, 0.37f, 0.3f) : new Color(0.5f, 0.5f, 0.5f);
			// boule de feu bosselée : le bruit décide jusqu'où part chaque langue
			for (int i = 0; i < 30; i++)
			{
				Vector3 d = UnityEngine.Random.onUnitSphere;
				d.y = Mathf.Abs(d.y) * 0.9f + 0.1f;
				float elan = Mathf.Clamp(1f + 1.1f * Bruit(d.x * 1.6f + graine, d.y * 1.6f, d.z * 1.6f), 0.35f, 1.9f);
				e.position = pos + d * radius * 0.12f;
				e.velocity = d * radius * 2.9f * elan * UnityEngine.Random.Range(0.55f, 1f);
				e.startSize = radius * UnityEngine.Random.Range(0.28f, 0.55f);
				e.startLifetime = UnityEngine.Random.Range(0.28f, 0.5f) * (0.75f + 0.35f * elan) * Mathf.Lerp(0.8f, 1.25f, radius / 6f);
				e.rotation = UnityEngine.Random.value * 360f;
				e.startColor = new Color(1f, UnityEngine.Random.Range(0.62f, 0.85f), UnityEngine.Random.Range(0.3f, 0.45f), 1f);
				fireball.Emit(e, 1);
				if (i % 4 == 3)
				{
					continue;
				}
				// la suie suit la même langue : d'abord roussie par la flamme, puis noire, puis grise en se dispersant
				float s = UnityEngine.Random.Range(0.1f, 0.17f) * jour;
				e.velocity *= 0.8f;
				e.velocity += Vector3.up * radius * UnityEngine.Random.Range(0.25f, 0.7f);
				e.startSize = radius * UnityEngine.Random.Range(0.4f, 0.75f);
				e.startLifetime = UnityEngine.Random.Range(2.2f, 4.5f);
				e.startColor = new Color(s, s * 0.95f, s * 0.9f, 1f);
				suie.Emit(e, 1);
			}
			Sparks(pos, Vector3.up, 34, radius * 4f);
			Dust(pos, radius * 0.55f, terre, 24, radius * 0.9f);
			Smoke(pos + Vector3.up * radius * 0.3f, radius * 0.7f, 20, 2f, 9f, 0.18f);
			GameManager.I.StartCoroutine(Column(pos, radius, graine));
			// onde au ras du sol : plus loin d'un côté que de l'autre, avec des trouées
			for (int i = 0; i < 46; i++)
			{
				float a = (i + UnityEngine.Random.Range(-0.6f, 0.6f)) / 46f * MathF.PI * 2f;
				var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
				float b = Bruit(d.x * 1.8f - graine, d.z * 1.8f, 3f);
				if (b < -0.45f)
				{
					continue;
				}
				float elan = Mathf.Clamp(1f + 0.9f * b, 0.5f, 1.8f);
				e.position = pos + d * radius * UnityEngine.Random.Range(0.05f, 0.25f) + Vector3.up * 0.15f;
				e.velocity = d * radius * 4.6f * elan * UnityEngine.Random.Range(0.75f, 1.1f) + Vector3.up * UnityEngine.Random.Range(0f, 0.12f) * radius;
				e.startSize = radius * UnityEngine.Random.Range(0.2f, 0.42f) * (0.7f + 0.3f * elan);
				e.startLifetime = UnityEngine.Random.Range(1.1f, 2.6f);
				e.rotation = UnityEngine.Random.value * 360f;
				Color c = Color.Lerp(terre, new Color(0.5f, 0.48f, 0.44f), UnityEngine.Random.value * 0.5f) * jour * UnityEngine.Random.Range(0.85f, 1.1f);
				c.a = Mathf.Clamp01(0.65f + 0.4f * b);
				e.startColor = c;
				rasDuSol.Emit(e, 1);
			}
			// éclats : mottes et gravillons en gerbes, retombant en cloche
			int gerbes = dirt ? 6 : 3;
			for (int g = 0; g < gerbes; g++)
			{
				Vector3 axe = (UnityEngine.Random.onUnitSphere + Vector3.up * 1.5f).normalized;
				axe.y = Mathf.Abs(axe.y);
				float force = Mathf.Sqrt(radius) * UnityEngine.Random.Range(3.2f, 6f);
				for (int i = 0; i < 9; i++)
				{
					e.position = pos + axe * radius * 0.1f;
					e.velocity = (axe + UnityEngine.Random.insideUnitSphere * 0.28f) * force * UnityEngine.Random.Range(0.45f, 1.15f);
					e.startSize = UnityEngine.Random.Range(0.02f, 0.075f);
					e.startLifetime = UnityEngine.Random.Range(0.9f, 1.9f);
					e.rotation = 0f;
					Color c = terre * UnityEngine.Random.Range(0.3f, 0.6f) * jour;
					c.a = 1f;
					e.startColor = c;
					mottes.Emit(e, 1);
				}
			}
			if (dirt)
			{
				Debris(pos, radius * 0.4f, Prim.Mat(new Color(0.3f, 0.26f, 0.2f), 0.05f), 10, new Vector2(0.04f, 0.15f), radius * 2.2f);
			}
			GameObject eclair = new GameObject("Éclair d'explosion");
			eclair.transform.position = pos + Vector3.up * 0.8f;
			Light l = Lights.Point(eclair, new Color(1f, 0.82f, 0.6f), 90000f * Mathf.Sqrt(radius), radius * 7f, shadows: false);
			GameManager.I.StartCoroutine(Eteindre(l, 0.95f, graine));
			Scorch(pos, radius * 0.9f);
			Shake(pos, Mathf.Clamp(radius * 0.35f, 0.3f, 2.5f), radius * 9f);
			DecorPhysique.Souffle(pos, radius);
		}

		/// Panache qui monte quelques secondes en dérivant : sa base se déplace lentement, il ne sort pas d'un tuyau.
		private static IEnumerator Column(Vector3 pos, float radius, float graine)
		{
			for (int k = 0; k < 10; k++)
			{
				var derive = new Vector3(Bruit(k * 0.21f, graine), 0f, Bruit(k * 0.21f, graine + 60f)) * radius * 0.45f;
				Smoke(pos + derive + Vector3.up * (0.6f + (float)k * 0.3f), radius * 0.45f * (1f + 0.35f * Bruit(k * 0.4f, graine - 30f)), 4, 2.6f, 10f, 0.14f + 0.012f * k);
				yield return new WaitForSeconds(0.25f);
			}
		}

		/// Éclair bref, puis lueur de la boule de feu qui vacille et rougit en mourant.
		private static IEnumerator Eteindre(Light l, float time, float graine)
		{
			float i0 = l.intensity;
			Color c0 = l.color;
			var braise = new Color(1f, 0.42f, 0.16f);
			for (float t = 0f; t < time; t += Time.deltaTime)
			{
				if (!(l != null))
				{
					break;
				}
				float k = t / time;
				float eclair = Mathf.Exp(-t * 16f), lueur = 0.32f * (1f - k) * (1f - k);
				l.intensity = i0 * (eclair + lueur * Mathf.Clamp(1f + 0.75f * Bruit(t * 7f, graine), 0.4f, 1.6f));
				l.color = Color.Lerp(c0, braise, Mathf.Clamp01(k * 1.8f));
				yield return null;
			}
			if (l != null)
			{
				UnityEngine.Object.Destroy(l.gameObject);
			}
		}

		private static void Scorch(Vector3 pos, float size)
		{
			if (!Physics.Raycast(pos + Vector3.up * 1f, Vector3.down, out var hitInfo, 4f, -1, QueryTriggerInteraction.Ignore))
			{
				return;
			}
			if (scorchMat == null)
			{
				Material source = Resources.Load<Material>("Materiaux/D_tache");
				if (source == null)
				{
					return;
				}
				scorchMat = new Material(source) { name = "Trace d'explosion" };
				PreparerImages();
				scorchMat.SetTexture("_BaseColorMap", texBrule);
				scorchMat.SetColor("_BaseColor", new Color(0.075f, 0.067f, 0.058f, 0.94f));
			}
			GameObject gameObject = Gore.Tache(scorchMat, size * 2.9f * UnityEngine.Random.Range(0.92f, 1.08f), 90f).gameObject;
			gameObject.name = "Trace d'explosion";
			gameObject.transform.SetPositionAndRotation(hitInfo.point, Quaternion.LookRotation(-hitInfo.normal) * Quaternion.Euler(0f, 0f, UnityEngine.Random.value * 360f));
			scorches.Enqueue(gameObject);
			while (scorches.Count > 30)
			{
				GameObject gameObject2 = scorches.Dequeue();
				if (gameObject2 != null)
				{
					UnityEngine.Object.Destroy(gameObject2);
				}
			}
		}

		public static void Shake(Vector3 from, float strength, float radius)
		{
			Camera main = Camera.main;
			if (main == null)
			{
				return;
			}
			float num = Vector3.Distance(main.transform.position, from);
			if (!(num > radius))
			{
				shake = Mathf.Max(shake, strength * (1f - num / radius));
				if (main.GetComponent<CamShake>() == null)
				{
					main.gameObject.AddComponent<CamShake>();
				}
			}
		}
	}
}
