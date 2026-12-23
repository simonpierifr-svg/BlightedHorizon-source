using UnityEngine;

namespace BlightedHorizon
{
	// Dessin d'une plume d'empennage : barbes fines, touffes, barres irrégulières, fentes et bord effiloché (alpha).
	// u le long de la plume (0 côté encoche), v de la hampe vers le bord.
	public static class FeatherPaint
	{
		/// <summary>Hauteur de la plume le long de sa longueur, 1 = hauteur maximale.</summary>
		public static float Outline(float x)
		{
			return Mathf.Sqrt(Mathf.Min(1f, x / 0.1f)) * (1f - 0.78f * Mathf.Pow(x, 1.6f));
		}

		/// <summary>Part basse de la texture occupée par la nervure.</summary>
		public const float Quill = 0.07f;

		private static float Hash(int i, int seed)
		{
			uint h = (uint)i * 374761393u + (uint)seed * 668265263u;
			h = (h ^ (h >> 13)) * 1274126177u;
			h ^= h >> 16;
			return (h & 0xFFFFFF) / 16777215f;
		}

		private static float Noise(float x, int seed)
		{
			int i = Mathf.FloorToInt(x);
			float f = x - i;
			f = f * f * (3f - 2f * f);
			return Mathf.Lerp(Hash(i, seed), Hash(i + 1, seed), f);
		}

		public static Color32[] Pixels(int w, int h, Color plain, Color bar, float bars, int seed)
		{
			const int barbs = 190;
			const int splits = 5;
			float[] at = new float[splits];
			float[] deep = new float[splits];
			float[] open = new float[splits];
			for (int i = 0; i < splits; i++)
			{
				at[i] = (i + 0.15f + 0.8f * Hash(i, seed + 1)) / splits;
				deep[i] = 0.35f + 0.5f * Hash(i, seed + 2);
				open[i] = 0.003f + 0.010f * Hash(i, seed + 3);
			}
			Color quill = new Color(0.66f, 0.55f, 0.4f);
			Color32[] px = new Color32[w * h];
			for (int y = 0; y < h; y++)
			{
				float v = (y + 0.5f) / h;
				for (int x = 0; x < w; x++)
				{
					float u = (x + 0.5f) / w;
					// les barbes se couchent vers l'encoche en s'éloignant de la nervure
					float root = u + 0.05f * v * v;
					float b = root * barbs;
					int id = Mathf.FloorToInt(b);
					float across = Mathf.Abs(b - id - 0.5f) * 2f;
					float tuft = Noise(root * 34f, seed + 4);
					float wave = Mathf.Sin((root * 3.1f + 0.22f * Noise(root * 9f + v * 2f, seed + 5) + 0.05f * v) * Mathf.PI * 2f);
					float k = Mathf.Clamp01(wave * 1.6f - 0.35f) * bars * (0.65f + 0.35f * Hash(id, seed + 6));
					Color c = Color.Lerp(plain, bar, k);
					c *= (0.9f + 0.14f * Hash(id, seed + 7)) * (0.9f + 0.16f * tuft) * (1f - 0.13f * across * across) * (0.84f + 0.16f * Mathf.Clamp01(v * 3.5f));
					float edge = Outline(u);
					// bord : chaque barbe s'arrête un peu plus ou moins haut
					float top = edge * (1f - 0.05f * Hash(id, seed + 8) - 0.05f * tuft * tuft);
					float a = Mathf.Clamp01((top - v) * h * 0.5f + 0.5f);
					for (int i = 0; i < splits; i++)
					{
						float s = (v / Mathf.Max(edge, 0.05f) - (1f - deep[i])) / deep[i];
						if (s > 0f)
						{
							float gap = open[i] * s;
							a = Mathf.Min(a, Mathf.Clamp01((Mathf.Abs(root - at[i] - 0.004f * s) - gap) * w * 0.5f + 0.5f));
						}
					}
					if (v < Quill)
					{
						float r = v / Quill;
						c = Color.Lerp(quill * (0.72f + 0.4f * Mathf.Sin(r * Mathf.PI)), c, Mathf.Clamp01((r - 0.8f) * 5f));
						a = 1f;
					}
					c.a = a;
					px[y * w + x] = c;
				}
			}
			return px;
		}
	}
}
