using UnityEngine;

namespace BlightedHorizon
{
	/// <summary>Bruit raccordable (quatre octaves) qui déchire les flammes.</summary>
	public static class FlameNoise
	{
		public const int Size = 128;

		private static Texture2D texture;

		public static Texture2D Texture()
		{
			if (texture == null)
			{
				texture = new Texture2D(Size, Size, TextureFormat.RHalf, mipChain: true, linear: true)
				{
					name = "Bruit des flammes", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear
				};
				float[] values = Values();
				Color[] colors = new Color[values.Length];
				for (int i = 0; i < values.Length; i++)
				{
					colors[i] = new Color(values[i], 0f, 0f, 1f);
				}
				texture.SetPixels(colors);
				texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
			}
			return texture;
		}

		/// <summary>Valeurs de 0 à 1, ligne par ligne ; les bords opposés se raccordent.</summary>
		public static float[] Values()
		{
			System.Random random = new System.Random(3);
			float[] sum = new float[Size * Size];
			float amplitude = 1f;
			for (int cells = 4; cells <= 32; cells *= 2)
			{
				float[] grid = new float[cells * cells];
				for (int i = 0; i < grid.Length; i++)
				{
					grid[i] = (float)random.NextDouble();
				}
				for (int y = 0; y < Size; y++)
				{
					for (int x = 0; x < Size; x++)
					{
						float px = (float)x * cells / Size;
						float py = (float)y * cells / Size;
						int i = (int)px;
						int j = (int)py;
						float u = px - i;
						float v = py - j;
						u = u * u * (3f - 2f * u);
						v = v * v * (3f - 2f * v);
						int i1 = (i + 1) % cells;
						int j1 = (j + 1) % cells;
						sum[y * Size + x] += amplitude * Mathf.Lerp(Mathf.Lerp(grid[j * cells + i], grid[j * cells + i1], u), Mathf.Lerp(grid[j1 * cells + i], grid[j1 * cells + i1], u), v);
					}
				}
				amplitude *= 0.55f;
			}
			float min = float.MaxValue;
			float max = float.MinValue;
			foreach (float value in sum)
			{
				min = Mathf.Min(min, value);
				max = Mathf.Max(max, value);
			}
			for (int k = 0; k < sum.Length; k++)
			{
				sum[k] = (sum[k] - min) / (max - min);
			}
			return sum;
		}
	}
}
