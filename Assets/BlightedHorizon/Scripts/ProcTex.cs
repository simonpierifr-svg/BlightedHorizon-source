using System;
using UnityEngine;

namespace BlightedHorizon
{
	public static class ProcTex
	{
		private class Canvas
		{
			public readonly int W;

			public readonly int H;

			public readonly Color[] P;

			public Canvas(int w, int h, Color fill)
			{
				W = w;
				H = h;
				P = new Color[w * h];
				for (int i = 0; i < P.Length; i++)
				{
					P[i] = fill;
				}
			}

			public void Rect(int x, int y, int w, int h, Color c)
			{
				for (int i = Mathf.Max(0, y); i < Mathf.Min(H, y + h); i++)
				{
					for (int j = Mathf.Max(0, x); j < Mathf.Min(W, x + w); j++)
					{
						Color color = P[i * W + j];
						float a = c.a;
						P[i * W + j] = new Color(Mathf.Lerp(color.r, c.r, a), Mathf.Lerp(color.g, c.g, a), Mathf.Lerp(color.b, c.b, a), Mathf.Max(color.a, a));
					}
				}
			}

			public void Disc(float cx, float cy, float r, Color c)
			{
				for (int i = Mathf.Max(0, (int)(cy - r)); i <= Mathf.Min(H - 1, (int)(cy + r)); i++)
				{
					for (int j = Mathf.Max(0, (int)(cx - r)); j <= Mathf.Min(W - 1, (int)(cx + r)); j++)
					{
						if (((float)j - cx) * ((float)j - cx) + ((float)i - cy) * ((float)i - cy) <= r * r)
						{
							Color color = P[i * W + j];
							float a = c.a;
							P[i * W + j] = new Color(Mathf.Lerp(color.r, c.r, a), Mathf.Lerp(color.g, c.g, a), Mathf.Lerp(color.b, c.b, a), Mathf.Max(color.a, a));
						}
					}
				}
			}

			public void Line(float x0, float y0, float x1, float y1, float r, Color c)
			{
				int num = Mathf.Max(2, (int)(Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1)) / Mathf.Max(0.5f, r * 0.6f)));
				for (int i = 0; i <= num; i++)
				{
					float t = (float)i / (float)num;
					Disc(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), r, c);
				}
			}

			public void Speckle(System.Random rng, int count, float lo, float hi, float alpha)
			{
				for (int i = 0; i < count; i++)
				{
					float num = lo + (float)rng.NextDouble() * (hi - lo);
					Rect(rng.Next(W), rng.Next(H), 1 + rng.Next(3), 1 + rng.Next(3), new Color(num, num, num, alpha));
				}
			}

			public Texture2D ToTexture(bool alpha = false)
			{
				Color32[] array = new Color32[P.Length];
				for (int i = 0; i < P.Length; i++)
				{
					array[i] = P[i];
				}
				return Make(W, H, array, linear: false, alpha);
			}
		}

		public static float Tile(float u, float v, float freq, float seed)
		{
			float num = u * freq;
			float num2 = v * freq;
			float a = Mathf.PerlinNoise(num + seed, num2 + seed);
			float b = Mathf.PerlinNoise(num - freq + seed, num2 + seed);
			float a2 = Mathf.PerlinNoise(num + seed, num2 - freq + seed);
			float b2 = Mathf.PerlinNoise(num - freq + seed, num2 - freq + seed);
			return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(a2, b2, u), v);
		}

		private static Texture2D Make(int w, int h, Color32[] px, bool linear, bool alpha = false)
		{
			Texture2D texture2D = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: true, linear);
			texture2D.wrapMode = (alpha ? TextureWrapMode.Clamp : TextureWrapMode.Repeat);
			texture2D.anisoLevel = 6;
			texture2D.filterMode = FilterMode.Trilinear;
			texture2D.SetPixels32(px);
			texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: false);
			return texture2D;
		}

		private static float Hash(int x, int y, int s)
		{
			int num = x * 374761393 + y * 668265263 + s * int.MaxValue;
			uint num2 = ((uint)num ^ ((uint)num >> 13)) * 1274126177;
			return (float)((num2 ^ (num2 >> 16)) & 0xFFFFFF) / 16777215f;
		}

		public static Texture2D Ground(Color baseCol, Color secondCol, float contrast, float grain, float seed, out Texture2D normal, float bump = 2.2f, int n = 512, float smoothness = 0.03f)
		{
			Color32[] array = new Color32[n * n];
			float[] array2 = new float[n * n];
			for (int i = 0; i < n; i++)
			{
				for (int j = 0; j < n; j++)
				{
					float u = (float)j / (float)n;
					float v = (float)i / (float)n;
					float num = Tile(u, v, 5f, seed);
					float num2 = Tile(u, v, 19f, seed + 31f);
					float num3 = Tile(u, v, 71f, seed + 77f);
					float num4 = Hash(j, i, (int)seed);
					float num5 = num * 0.5f + num2 * 0.32f + num3 * 0.18f;
					Color color = Color.Lerp(baseCol, secondCol, Mathf.SmoothStep(0.3f, 0.7f, num * 0.6f + num2 * 0.4f));
					float num6 = 1f + (num5 - 0.5f) * 2f * contrast + (num4 - 0.5f) * grain;
					color *= num6;
					color.a = smoothness;
					array[i * n + j] = color;
					array2[i * n + j] = num2 * 0.45f + num3 * 0.4f + num4 * 0.15f * grain * 4f;
				}
			}
			normal = NormalFromHeight(array2, n, bump);
			return Make(n, n, array, linear: false);
		}

		public static Texture2D NormalFromHeight(float[] h, int n, float strength)
		{
			Color32[] array = new Color32[n * n];
			for (int i = 0; i < n; i++)
			{
				for (int j = 0; j < n; j++)
				{
					float num = h[i * n + (j + n - 1) % n];
					float num2 = h[i * n + (j + 1) % n];
					float num3 = h[(i + n - 1) % n * n + j];
					float num4 = h[(i + 1) % n * n + j];
					Vector3 normalized = new Vector3((num - num2) * strength, (num3 - num4) * strength, 1f).normalized;
					array[i * n + j] = new Color(normalized.x * 0.5f + 0.5f, normalized.y * 0.5f + 0.5f, normalized.z * 0.5f + 0.5f, 1f);
				}
			}
			return Make(n, n, array, linear: true);
		}

		private static Color A(Color c, float a)
		{
			c.a = a;
			return c;
		}

		public static Texture2D Facade(Color wall, bool brick, int seed)
		{
			System.Random random = new System.Random(seed);
			Canvas canvas = new Canvas(512, 512, A(wall, 1f));
			canvas.Speckle(random, 6000, 0.15f, 0.8f, 0.07f);
			if (brick)
			{
				for (int i = 0; i < 512; i += 8)
				{
					canvas.Rect(0, i, 512, 1, new Color(0.12f, 0.09f, 0.07f, 0.35f));
					for (int j = i / 8 % 2 * 10; j < 512; j += 20)
					{
						canvas.Rect(j, i, 1, 8, new Color(0.12f, 0.09f, 0.07f, 0.3f));
					}
				}
			}
			for (int k = 0; k < 4; k++)
			{
				for (int l = 0; l < 4; l++)
				{
					int num = l * 128 + 32;
					int num2 = k * 128 + 36;
					int num3 = 64;
					int num4 = 66;
					for (int m = 0; m < 40; m++)
					{
						canvas.Rect(num + 6 + random.Next(8), num2 - m, num3 - 22, 1, new Color(0.08f, 0.09f, 0.08f, 0.4f * (1f - (float)m / 40f)));
					}
					canvas.Rect(num, num2, num3, num4, new Color(0.07f, 0.09f, 0.1f, 1f));
					double num5 = random.NextDouble();
					if (num5 < 0.28)
					{
						for (int n = 0; n < 4; n++)
						{
							canvas.Rect(num - 3, num2 + 4 + n * 16, num3 + 6, 11, A(Palette.Wood * (0.75f + (float)random.NextDouble() * 0.3f), 1f));
						}
					}
					else if (num5 < 0.7)
					{
						for (int num6 = 0; num6 < 4; num6++)
						{
							canvas.Line(num + random.Next(num3), num2 + random.Next(num4), num + random.Next(num3), num2 + random.Next(num4), 2.5f, new Color(0.5f, 0.58f, 0.62f, 0.3f));
						}
					}
					else
					{
						canvas.Rect(num + 3, num2 + 3, num3 - 6, num4 - 6, new Color(0.55f, 0.65f, 0.7f, 0.2f));
					}
					Color c = new Color(0.8f, 0.8f, 0.76f, 0.55f);
					canvas.Rect(num - 2, num2 - 2, num3 + 4, 3, c);
					canvas.Rect(num - 2, num2 + num4 - 1, num3 + 4, 3, c);
					canvas.Rect(num - 2, num2, 3, num4, c);
					canvas.Rect(num + num3 - 1, num2, 3, num4, c);
					canvas.Rect(num + num3 / 2 - 1, num2, 2, num4, c);
					canvas.Rect(l * 128, k * 128, 128, 4, new Color(0f, 0f, 0f, 0.25f));
				}
			}
			return canvas.ToTexture();
		}

		public static Texture2D Corrugated(Color tint, int seed)
		{
			System.Random random = new System.Random(seed);
			Canvas canvas = new Canvas(256, 256, A(tint, 1f));
			for (int i = 0; i < 256; i++)
			{
				float num = Mathf.Sin((float)i / 256f * MathF.PI * 2f * 16f) * 0.5f + 0.5f;
				canvas.Rect(i, 0, 1, 256, new Color(num, num, num, 0.22f));
			}
			for (int j = 0; j < 60; j++)
			{
				canvas.Disc(random.Next(256), random.Next(256), 4 + random.Next(16), A(Palette.Rust * (0.7f + (float)random.NextDouble() * 0.5f), 0.12f + (float)random.NextDouble() * 0.25f));
			}
			canvas.Speckle(random, 1500, 0.1f, 0.6f, 0.08f);
			return canvas.ToTexture();
		}

		public static Texture2D Planks(Color tint, int seed)
		{
			System.Random random = new System.Random(seed);
			Canvas canvas = new Canvas(256, 256, A(tint, 1f));
			for (int i = 0; i < 256; i += 32)
			{
				float num = 0.8f + (float)random.NextDouble() * 0.35f;
				canvas.Rect(0, i, 256, 32, A(tint * num, 1f));
				canvas.Rect(0, i + 30, 256, 2, new Color(0.08f, 0.05f, 0.03f, 0.6f));
				for (int j = 0; j < 30; j++)
				{
					canvas.Rect(random.Next(256), i + random.Next(30), 20 + random.Next(60), 1, new Color(0.15f, 0.1f, 0.06f, 0.2f));
				}
			}
			return canvas.ToTexture();
		}

		public static Texture2D Concrete(Color tint, int seed)
		{
			System.Random random = new System.Random(seed);
			Canvas canvas = new Canvas(256, 256, A(tint, 1f));
			canvas.Speckle(random, 5000, 0.15f, 0.7f, 0.1f);
			for (int i = 0; i < 16; i++)
			{
				int x = random.Next(256);
				int num = 60 + random.Next(180);
				int w = 3 + random.Next(8);
				for (int j = 0; j < num; j++)
				{
					canvas.Rect(x, 255 - j, w, 1, new Color(0.06f, 0.07f, 0.06f, 0.3f * (1f - (float)j / (float)num)));
				}
			}
			return canvas.ToTexture();
		}

		public static Texture2D Crate(int seed)
		{
			System.Random rng = new System.Random(seed);
			Canvas canvas = new Canvas(128, 128, new Color(0.43f, 0.44f, 0.33f, 1f));
			canvas.Speckle(rng, 900, 0.15f, 0.6f, 0.15f);
			Color c = new Color(0.25f, 0.26f, 0.2f, 1f);
			canvas.Rect(0, 0, 128, 9, c);
			canvas.Rect(0, 119, 128, 9, c);
			canvas.Rect(0, 0, 9, 128, c);
			canvas.Rect(119, 0, 9, 128, c);
			for (int i = -40; i < 128; i += 24)
			{
				for (int j = 0; j < 24; j++)
				{
					canvas.Rect(Mathf.Max(14, i + j), 52 + j, Mathf.Min(12, 114 - (i + j)), 1, A(Palette.Tape, (i + j >= 14 && i + j < 114) ? 1f : 0f));
				}
			}
			return canvas.ToTexture();
		}

		public static Texture2D Bark(Color tint, int seed)
		{
			Color32[] array = new Color32[16384];
			for (int i = 0; i < 128; i++)
			{
				for (int j = 0; j < 128; j++)
				{
					float u = (float)j / 128f;
					float num = (float)i / 128f;
					float num2 = Tile(u, num * 0.25f, 22f, seed) * 0.7f + Tile(u, num, 9f, seed + 5) * 0.3f;
					Color color = tint * (0.6f + num2 * 0.8f);
					color.a = 1f;
					array[i * 128 + j] = color;
				}
			}
			return Make(128, 128, array, linear: false);
		}

		public static Texture2D GrassBlades(int seed)
		{
			System.Random random = new System.Random(seed);
			Canvas canvas = new Canvas(128, 128, new Color(0.9f, 0.95f, 0.85f, 0f));
			for (int i = 0; i < 38; i++)
			{
				float num = 10f + (float)random.NextDouble() * 108f;
				float num2 = 45f + (float)random.NextDouble() * 78f;
				float num3 = ((float)random.NextDouble() - 0.5f) * 34f;
				float num4 = 0.62f + (float)random.NextDouble() * 0.38f;
				for (int j = 0; j <= 24; j++)
				{
					float num5 = (float)j / 24f;
					canvas.Disc(num + num3 * num5 * num5, num5 * num2, 2.6f * (1f - num5) + 0.7f, new Color(num4 * (0.55f + 0.45f * num5), num4 * (0.6f + 0.4f * num5), num4 * (0.5f + 0.4f * num5), 1f));
				}
			}
			return canvas.ToTexture(alpha: true);
		}

		public static Texture2D LeafCluster(Color tint, int seed)
		{
			System.Random random = new System.Random(seed);
			Canvas canvas = new Canvas(128, 128, A(tint, 0f));
			for (int i = 0; i < 150; i++)
			{
				float f = (float)random.NextDouble() * 6.283f;
				float num = Mathf.Sqrt((float)random.NextDouble()) * 54f;
				float num2 = 0.6f + (float)random.NextDouble() * 0.6f;
				float num3 = 64f + Mathf.Cos(f) * num;
				float num4 = 64f + Mathf.Sin(f) * num;
				float f2 = (float)random.NextDouble() * 6.283f;
				canvas.Line(num3, num4, num3 + Mathf.Cos(f2) * 7f, num4 + Mathf.Sin(f2) * 7f, 3.2f, A(tint * num2, 1f));
			}
			return canvas.ToTexture(alpha: true);
		}

		public static Texture2D PineBranch(Color tint, int seed)
		{
			System.Random random = new System.Random(seed);
			Canvas canvas = new Canvas(128, 128, A(tint, 0f));
			canvas.Line(64f, 0f, 64f, 122f, 2f, A(Palette.Bark, 1f));
			for (int i = 0; i < 70; i++)
			{
				float num = 4f + (float)random.NextDouble() * 116f;
				float num2 = ((random.Next(2) != 0) ? 1 : (-1));
				float num3 = (18f + (float)random.NextDouble() * 40f) * (1f - num / 150f);
				float num4 = 0.6f + (float)random.NextDouble() * 0.55f;
				canvas.Line(64f, num, 64f + num2 * num3, num + num3 * 0.35f, 2.4f, A(tint * num4, 1f));
			}
			return canvas.ToTexture(alpha: true);
		}

		public static Texture2D PalmFrond(Color tint, int seed)
		{
			System.Random random = new System.Random(seed);
			Canvas canvas = new Canvas(128, 128, A(tint, 0f));
			canvas.Line(64f, 0f, 64f, 126f, 1.6f, A(tint * 0.7f, 1f));
			for (int i = 0; i < 44; i++)
			{
				float num = 4f + (float)i * 2.7f;
				float num2 = ((i % 2 != 0) ? 1 : (-1));
				float num3 = 52f * Mathf.Sin(Mathf.Clamp01(num / 128f) * MathF.PI * 0.9f + 0.25f);
				float num4 = 0.7f + (float)random.NextDouble() * 0.45f;
				canvas.Line(64f, num, 64f + num2 * num3, num + 9f, 1.9f, A(tint * num4, 1f));
			}
			return canvas.ToTexture(alpha: true);
		}

		public static Texture2D WaterNormal(int seed)
		{
			float[] array = new float[65536];
			for (int i = 0; i < 256; i++)
			{
				for (int j = 0; j < 256; j++)
				{
					float u = (float)j / 256f;
					float v = (float)i / 256f;
					array[i * 256 + j] = Tile(u, v, 7f, seed) * 0.6f + Tile(u, v, 19f, seed + 9) * 0.4f;
				}
			}
			return NormalFromHeight(array, 256, 5f);
		}
	}
}
