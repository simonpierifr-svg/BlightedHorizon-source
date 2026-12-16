using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	public static class Tracer
	{
		private static Material mat;

		public static void Show(Vector3 from, Vector3 to)
		{
			if (Application.isPlaying)
			{
				if (mat == null)
				{
					mat = Mats.Particles(additive: true, 4000f, light: true);
				}
				GameObject gameObject = new GameObject("Traçante");
				LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
				lineRenderer.sharedMaterial = mat;
				Vector3 normalized = (to - from).normalized;
				float num = Mathf.Min(6f, Vector3.Distance(from, to) * 0.5f);
				Vector3 vector = from + normalized * Random.Range(0.5f, Mathf.Max(0.6f, Vector3.Distance(from, to) - num));
				lineRenderer.positionCount = 2;
				lineRenderer.SetPosition(0, vector);
				lineRenderer.SetPosition(1, vector + normalized * num);
				lineRenderer.startWidth = 0.025f;
				lineRenderer.endWidth = 0.01f;
				lineRenderer.startColor = new Color(1f, 0.85f, 0.5f, 1f);
				lineRenderer.endColor = new Color(1f, 0.6f, 0.2f, 0.6f);
				lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
				Object.Destroy(gameObject, 0.06f);
			}
		}
	}
}
