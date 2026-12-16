using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	public static class MaterialLibrary
	{
		public enum Kind
		{
			Twig = 0,
			StoneBlocks = 1,
			SheetMetal = 2,
			Armored = 3,
			CrackedConcrete = 4,
			RustyMetal = 5,
			WetSand = 6,
			DrySand = 7,
			Mud = 8
		}

		public struct Maps
		{
			public Texture2D albedo;

			public Texture2D normal;

			public Texture2D mask;

			public float smoothMax;

			public float metal;
		}

		public const int Size = 512;

		private static readonly Dictionary<Kind, Maps> cache = new Dictionary<Kind, Maps>();

		private static readonly Dictionary<Kind, Material> mats = new Dictionary<Kind, Material>();

		public static Material Get(Kind k)
		{
			if (mats.TryGetValue(k, out var value) && value != null)
			{
				return value;
			}
			Maps maps = Build(k);
			value = Mats.Lit(Color.white, 0.5f);
			value.name = "Procédural " + k;
			Mats.Albedo(value, maps.albedo);
			Mats.Normal(value, maps.normal);
			Mats.Mask(value, maps.mask, maps.smoothMax, maps.metal);
			value.enableInstancing = true;
			mats[k] = value;
			return value;
		}

		public static Maps Build(Kind k)
		{
			if (cache.TryGetValue(k, out var value) && value.albedo != null)
			{
				return value;
			}
			int num = 512;
			float[] array = new float[num * num];
			Color[] array2 = new Color[num * num];
			float[] array3 = new float[num * num];
			float[] array4 = new float[num * num];
			float[] array5 = new float[num * num];
			new System.Random((int)k * 7919 + 13);
			for (int i = 0; i < num; i++)
			{
				for (int j = 0; j < num; j++)
				{
					int num2 = i * num + j;
					float num3 = (float)j / (float)num;
					float num4 = (float)i / (float)num;
					float num5 = N(num3, num4, 24f, (float)k) * 0.6f + N(num3, num4, 70f, 3f + (float)k) * 0.4f;
					float num6 = 0.5f;
					float num7 = 0.3f;
					float num8 = 0f;
					float num9 = 1f;
					Color color;
					switch (k)
					{
					case Kind.Twig:
					{
						float t = Mathf.Abs(Mathf.Sin((num3 + num4) * 40f + N(num3, num4, 6f, 1f) * 3f));
						float t2 = Mathf.Abs(Mathf.Sin((num3 - num4) * 34f + N(num3, num4, 5f, 2f) * 3f));
						float num12 = Mathf.Max(Mathf.SmoothStep(0.55f, 0.95f, t), Mathf.SmoothStep(0.6f, 0.95f, t2) * 0.9f);
						num6 = num12 * 0.8f + num5 * 0.2f;
						num9 = Mathf.Lerp(0.45f, 1f, num12);
						color = Color.Lerp(new Color(0.18f, 0.13f, 0.08f), Color.Lerp(new Color(0.52f, 0.38f, 0.22f), new Color(0.68f, 0.55f, 0.36f), num5), num12);
						num7 = 0.18f;
						break;
					}
					case Kind.StoneBlocks:
					{
						float num18 = 4f;
						float num19 = Mathf.Floor(num4 * num18);
						float num20 = num19 % 2f * 0.5f;
						float num21 = 3f;
						float num22 = Mathf.Repeat(num3 * num21 + num20, 1f);
						float num23 = Mathf.Repeat(num4 * num18, 1f);
						float num24 = Mathf.Clamp01(Mathf.Min(Mathf.Min(num22, 1f - num22) * num21 * 1.2f, Mathf.Min(num23, 1f - num23) * 1.2f) * 6f);
						int num25 = (int)(num19 * 13f + Mathf.Floor(num3 * num21 + num20) * 7f);
						float num26 = 0.85f + 0.15f * Mathf.Abs(Mathf.Sin((float)num25 * 12.9898f));
						num6 = num24 * (0.75f + 0.25f * num5);
						num9 = Mathf.Lerp(0.5f, 1f, num24);
						color = Color.Lerp(new Color(0.25f, 0.24f, 0.22f), new Color(0.62f, 0.6f, 0.56f) * num26, num24) * (0.9f + 0.2f * num5);
						num7 = 0.22f;
						break;
					}
					case Kind.SheetMetal:
					{
						float num13 = Mathf.Repeat(num3 * 2f, 1f);
						float num14 = Mathf.Repeat(num4 * 2f, 1f);
						float num15 = Mathf.Min(Mathf.Min(num13, 1f - num13), Mathf.Min(num14, 1f - num14));
						float num16 = 0f;
						for (int l = 0; l < 8; l++)
						{
							float x = ((float)l + 0.5f) / 8f;
							float a = Vector2.Distance(new Vector2(num13, num14), new Vector2(x, 0.06f));
							float b = Vector2.Distance(new Vector2(num13, num14), new Vector2(x, 0.94f));
							num16 = Mathf.Max(num16, Mathf.Clamp01(1f - Mathf.Min(a, b) / 0.018f));
						}
						float num17 = Mathf.SmoothStep(0.55f, 0.8f, N(num3, num4, 5f, 11f) * (0.6f + 0.6f * (1f - num14)));
						num6 = Mathf.Clamp01(num15 * 20f) * 0.6f + num16 * 0.4f;
						num9 = Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(num15 * 25f));
						color = Color.Lerp(new Color(0.55f, 0.57f, 0.58f) * (0.9f + 0.15f * num5), new Color(0.45f, 0.24f, 0.12f), num17 * 0.7f);
						num8 = 1f - num17;
						num7 = Mathf.Lerp(0.55f, 0.15f, num17);
						break;
					}
					case Kind.Armored:
					{
						float num27 = Mathf.Repeat(num3 * 2f, 1f);
						float num28 = Mathf.Repeat(num4 * 3f, 1f);
						float num29 = Mathf.Clamp01(Mathf.Min(Mathf.Min(num27, 1f - num27) * 2f, Mathf.Min(num28, 1f - num28) * 3f) * 12f);
						float num30 = 0f;
						Vector2[] array6 = new Vector2[4]
						{
							new Vector2(0.08f, 0.1f),
							new Vector2(0.92f, 0.1f),
							new Vector2(0.08f, 0.9f),
							new Vector2(0.92f, 0.9f)
						};
						foreach (Vector2 b2 in array6)
						{
							num30 = Mathf.Max(num30, Mathf.Clamp01(1f - Vector2.Distance(new Vector2(num27, num28), b2) / 0.035f));
						}
						bool num31 = num4 < 0.08f && Mathf.Repeat((num3 + num4) * 12f, 1f) < 0.5f;
						float t3 = Mathf.SmoothStep(0.6f, 0.85f, N(num3, num4, 9f, 21f)) * (1f - num29 * 0.5f);
						num6 = num29 * 0.7f + num30 * 0.5f;
						num9 = Mathf.Lerp(0.55f, 1f, num29);
						color = (num31 ? new Color(0.75f, 0.6f, 0.12f) : (new Color(0.2f, 0.22f, 0.24f) * (0.85f + 0.3f * num5)));
						color = Color.Lerp(color, new Color(0.55f, 0.57f, 0.6f), t3);
						num8 = (num31 ? 0.2f : 0.9f);
						num7 = Mathf.Lerp(0.35f, 0.65f, t3);
						break;
					}
					case Kind.CrackedConcrete:
					{
						float num11 = ((Mathf.Abs(N(num3, num4, 9f, 31f) - 0.5f) < 0.012f) ? 1f : 0f);
						num6 = 0.5f + num5 * 0.3f - num11 * 0.5f;
						num9 = 1f - num11 * 0.6f;
						color = new Color(0.58f, 0.57f, 0.54f) * (0.85f + 0.25f * num5) * (1f - num11 * 0.6f);
						num7 = 0.15f;
						break;
					}
					case Kind.RustyMetal:
					{
						float num10 = Mathf.SmoothStep(0.35f, 0.75f, N(num3, num4, 6f, 41f) * 0.7f + num5 * 0.3f);
						num6 = 0.5f + num10 * 0.3f * num5;
						color = Color.Lerp(new Color(0.42f, 0.44f, 0.45f), new Color(0.5f, 0.26f, 0.12f) * (0.8f + 0.3f * num5), num10);
						num8 = 1f - num10;
						num7 = Mathf.Lerp(0.5f, 0.1f, num10);
						break;
					}
					case Kind.WetSand:
						num6 = num5 * 0.4f;
						color = new Color(0.55f, 0.47f, 0.34f) * (0.9f + 0.15f * num5);
						num7 = 0.55f;
						break;
					case Kind.DrySand:
						num6 = (Mathf.Sin(num4 * 60f + N(num3, num4, 4f, 5f) * 8f) * 0.5f + 0.5f) * 0.4f + num5 * 0.2f;
						color = new Color(0.86f, 0.77f, 0.58f) * (0.92f + 0.12f * num5);
						num7 = 0.12f;
						break;
					default:
						num6 = num5;
						color = new Color(0.25f, 0.2f, 0.14f) * (0.85f + 0.3f * num5);
						num7 = 0.45f;
						num9 = 0.9f;
						break;
					}
					array[num2] = num6;
					array2[num2] = color;
					array3[num2] = num8;
					array4[num2] = num7;
					array5[num2] = num9;
				}
			}
			Texture2D texture2D = new Texture2D(num, num, TextureFormat.RGBA32, mipChain: true)
			{
				name = k.ToString() + " (couleur)",
				wrapMode = TextureWrapMode.Repeat,
				anisoLevel = 8
			};
			texture2D.SetPixels(array2);
			texture2D.Apply(updateMipmaps: true);
			Texture2D texture2D2 = ProcTex.NormalFromHeight(array, num, (k == Kind.StoneBlocks || k == Kind.Twig) ? 6f : 4f);
			texture2D2.name = k.ToString() + " (relief)";
			Color[] array7 = new Color[num * num];
			for (int n = 0; n < array7.Length; n++)
			{
				array7[n] = new Color(array3[n], array5[n], 0f, array4[n]);
			}
			Texture2D texture2D3 = new Texture2D(num, num, TextureFormat.RGBA32, mipChain: true, linear: true)
			{
				name = k.ToString() + " (masque)",
				wrapMode = TextureWrapMode.Repeat
			};
			texture2D3.SetPixels(array7);
			texture2D3.Apply(updateMipmaps: true);
			value = new Maps
			{
				albedo = texture2D,
				normal = texture2D2,
				mask = texture2D3,
				smoothMax = 1f,
				metal = 1f
			};
			cache[k] = value;
			return value;
			static float N(float num32, float y, float f, float seed)
			{
				return Mathf.PerlinNoise(num32 * f + seed, y * f + seed * 1.7f);
			}
		}
	}
}
