using NUnit.Framework;

namespace BlightedHorizon.Tests
{
	public class PhotoGridTests
	{
		[Test]
		public void Passes_ReachesEightK()
		{
			Assert.That(PhotoGrid.Passes(1920, 7680), Is.EqualTo(4));
			Assert.That(PhotoGrid.Passes(2560, 7680), Is.EqualTo(3));
			Assert.That(PhotoGrid.Passes(3840, 7680), Is.EqualTo(2));
			Assert.That(PhotoGrid.Passes(7680, 7680), Is.EqualTo(1));
		}

		// les échantillons de tous les passages forment une grille régulière, y compris d'un pixel au suivant
		[Test]
		public void Shift_GivesRegularGrid()
		{
			const int n = 3;
			float last = -1f + PhotoGrid.Shift(n - 1, n);
			for (int px = 0; px < 2; px++)
			{
				for (int a = 0; a < n; a++)
				{
					float at = px + PhotoGrid.Shift(a, n);
					Assert.That(at - last, Is.EqualTo(1f / n).Within(1e-5f));
					last = at;
				}
			}
		}
	}
}
