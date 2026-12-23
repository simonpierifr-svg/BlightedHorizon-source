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

		private static Material soft;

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
				Material m2 = Mats.Particles(additive: true, 9000f, light: true);
				Mats.ParticleTexture(m2, tex);
				dust = Make("Poussière", soft, 0.05f, 2500, ParticleSystemRenderMode.Billboard, Fade(Color.white, Color.white, 0.1f, 0.85f), AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.6f));
				smoke = Make("Fumée", soft, -0.04f, 2000, ParticleSystemRenderMode.Billboard, Fade(Color.white, Color.white, 0.08f, 0.9f), AnimationCurve.EaseInOut(0f, 0.4f, 1f, 2.4f));
				sparks = Make("Étincelles", m, 1.2f, 1500, ParticleSystemRenderMode.Stretch, Fade(Color.white, new Color(1f, 0.4f, 0.1f), 0.02f), AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
				fireball = Make("Boule de feu", m2, -0.3f, 800, ParticleSystemRenderMode.Billboard, Fade(new Color(1f, 0.9f, 0.6f), new Color(0.5f, 0.12f, 0.03f), 0.05f), AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.5f));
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
					emitParams.velocity = Vector3.up * rise * UnityEngine.Random.Range(0.5f, 1.3f) + UnityEngine.Random.insideUnitSphere * radius * 0.4f;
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
			if (Application.isPlaying)
			{
				Init();
				ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
				{
					applyShapeToPosition = false
				};
				for (int i = 0; i < 40; i++)
				{
					emitParams.position = pos + UnityEngine.Random.insideUnitSphere * radius * 0.25f;
					emitParams.velocity = UnityEngine.Random.insideUnitSphere * radius * 1.6f + Vector3.up * radius * 0.8f;
					emitParams.startSize = radius * UnityEngine.Random.Range(0.35f, 0.75f);
					emitParams.startLifetime = UnityEngine.Random.Range(0.35f, 0.8f);
					emitParams.rotation = UnityEngine.Random.value * 360f;
					emitParams.startColor = new Color(1f, UnityEngine.Random.Range(0.55f, 0.8f), 0.3f, 1f);
					fireball.Emit(emitParams, 1);
				}
				Sparks(pos, Vector3.up, 60, radius * 4f);
				Dust(pos, radius * 0.6f, dirt ? new Color(0.42f, 0.37f, 0.3f) : new Color(0.5f, 0.5f, 0.5f), 45, radius * 1.4f);
				Smoke(pos + Vector3.up * radius * 0.3f, radius * 0.7f, 35, 2.2f, 9f, 0.18f);
				GameManager.I.StartCoroutine(Column(pos, radius));
				if (dirt)
				{
					Debris(pos, radius * 0.4f, Prim.Mat(new Color(0.3f, 0.26f, 0.2f), 0.05f), 10, new Vector2(0.05f, 0.16f), radius * 2.2f);
				}
				GameObject gameObject = new GameObject("Éclair d'explosion");
				gameObject.transform.position = pos + Vector3.up * 0.8f;
				Light l = Lights.Point(gameObject, new Color(1f, 0.7f, 0.4f), 90000f * Mathf.Sqrt(radius), radius * 7f, shadows: false);
				GameManager.I.StartCoroutine(FadeLight(l, 0.45f));
				for (int j = 0; j < 36; j++)
				{
					float f = (float)j / 36f * MathF.PI * 2f;
					Vector3 vector = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
					emitParams.position = pos + vector * 0.4f + Vector3.up * 0.2f;
					emitParams.velocity = vector * radius * 2.6f;
					emitParams.startSize = radius * 0.5f;
					emitParams.startLifetime = 1.2f;
					float num = 0.45f * (0.5f + 0.5f * Light);
					emitParams.startColor = new Color(num, num * 0.95f, num * 0.88f, 1f);
					dust.Emit(emitParams, 1);
				}
				Scorch(pos, radius * 0.9f);
				Shake(pos, Mathf.Clamp(radius * 0.35f, 0.3f, 2.5f), radius * 9f);
			}
		}

		private static IEnumerator Column(Vector3 pos, float radius)
		{
			for (int k = 0; k < 10; k++)
			{
				Smoke(pos + Vector3.up * (0.6f + (float)k * 0.3f), radius * 0.45f, 4, 2.6f, 10f, 0.14f);
				yield return new WaitForSeconds(0.25f);
			}
		}

		private static IEnumerator FadeLight(Light l, float time)
		{
			float i0 = l.intensity;
			for (float t = 0f; t < time; t += Time.deltaTime)
			{
				if (!(l != null))
				{
					break;
				}
				l.intensity = i0 * (1f - t / time) * (1f - t / time);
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
				scorchMat = Mats.Lit(new Color(0.05f, 0.045f, 0.04f), 0.05f);
				Mats.Albedo(scorchMat, SoftTex());
				Mats.Cutout(scorchMat, 0.25f, doubleSided: false);
			}
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
			UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
			gameObject.name = "Trace d'explosion";
			gameObject.transform.position = hitInfo.point + hitInfo.normal * 0.03f;
			gameObject.transform.rotation = Quaternion.LookRotation(-hitInfo.normal) * Quaternion.Euler(0f, 0f, UnityEngine.Random.value * 360f);
			gameObject.transform.localScale = Vector3.one * size * 2f;
			MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
			component.sharedMaterial = scorchMat;
			component.shadowCastingMode = ShadowCastingMode.Off;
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
