using UnityEngine;

namespace BlightedHorizon
{
	// Photo 8K : répartition des passages décalés d'une fraction de pixel (voir PhotoMode)
	public static class PhotoGrid
	{
		// nombre de passages par axe pour atteindre au moins la largeur demandée
		public static int Passes(int screenWidth, int target)
		{
			return Mathf.Clamp(Mathf.CeilToInt((float)target / Mathf.Max(1, screenWidth)), 1, 8);
		}

		// décalage (en pixels d'écran) du passage a sur n : centre du a-ième sous-pixel, mesuré depuis le centre du pixel
		public static float Shift(int a, int n)
		{
			return (a + 0.5f) / n - 0.5f;
		}
	}
}
