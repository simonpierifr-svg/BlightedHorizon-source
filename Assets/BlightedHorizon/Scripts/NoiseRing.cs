using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	public class NoiseRing : MonoBehaviour
	{
		private const int Segments = 56;

		private static readonly List<NoiseRing> pool = new List<NoiseRing>();

		private static int next;

		private LineRenderer line;

		private float t = 1f;

		private float radius;

		public static void Show(Vector3 pos, float radius)
		{
			if (!Application.isPlaying)
			{
				return;
			}
			pool.RemoveAll((NoiseRing r) => r == null);
			if (pool.Count < 10)
			{
				GameObject gameObject = new GameObject("Anneau de bruit");
				NoiseRing noiseRing = gameObject.AddComponent<NoiseRing>();
				noiseRing.line = gameObject.AddComponent<LineRenderer>();
				noiseRing.line.loop = true;
				noiseRing.line.positionCount = 56;
				noiseRing.line.useWorldSpace = false;
				noiseRing.line.widthMultiplier = 0.12f;
				noiseRing.line.sharedMaterial = Mats.Line();
				noiseRing.line.shadowCastingMode = ShadowCastingMode.Off;
				noiseRing.line.receiveShadows = false;
				for (int num = 0; num < 56; num++)
				{
					float f = (float)num / 56f * MathF.PI * 2f;
					noiseRing.line.SetPosition(num, new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)));
				}
				pool.Add(noiseRing);
			}
			NoiseRing noiseRing2 = pool[next++ % pool.Count];
			noiseRing2.transform.position = pos + Vector3.up * 0.25f;
			noiseRing2.radius = radius;
			noiseRing2.t = 0f;
			noiseRing2.gameObject.SetActive(value: true);
		}

		private void Update()
		{
			t += Time.deltaTime / 0.7f;
			float num = Mathf.Max(0.01f, radius * Mathf.Min(1f, t));
			transform.localScale = new Vector3(num, 1f, num);
			line.widthMultiplier = 0.12f / Mathf.Max(0.2f, num) * 1f;
			Color tape = Palette.Tape;
			tape.a = 0.75f * (1f - Mathf.Min(1f, t));
			LineRenderer lineRenderer = line;
			Color startColor = (line.endColor = tape);
			lineRenderer.startColor = startColor;
			if (t >= 1f)
			{
				gameObject.SetActive(value: false);
			}
		}
	}
}
