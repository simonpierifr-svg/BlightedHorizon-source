using NUnit.Framework;
using UnityEngine;

namespace BlightedHorizon.Tests
{
	public class FlameTests
	{
		// le bruit défile sans fin : un raccord visible couperait les flammes
		[Test]
		public void Noise_FillsRangeAndTiles()
		{
			float[] n = FlameNoise.Values();
			int s = FlameNoise.Size;
			float step = 0f;
			float seam = 0f;
			float min = 1f;
			float max = 0f;
			for (int y = 0; y < s; y++)
			{
				for (int x = 0; x < s; x++)
				{
					float v = n[y * s + x];
					min = Mathf.Min(min, v);
					max = Mathf.Max(max, v);
					if (x > 0)
					{
						step = Mathf.Max(step, Mathf.Abs(v - n[y * s + x - 1]));
					}
				}
				seam = Mathf.Max(seam, Mathf.Abs(n[y * s] - n[y * s + s - 1]));
			}
			Assert.AreEqual(0f, min, 1e-5f);
			Assert.AreEqual(1f, max, 1e-5f);
			Assert.LessOrEqual(seam, step);
		}
	}
}
