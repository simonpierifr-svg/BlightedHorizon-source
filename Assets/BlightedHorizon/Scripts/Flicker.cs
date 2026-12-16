using UnityEngine;

namespace BlightedHorizon
{
	public class Flicker : MonoBehaviour
	{
		private Light l;

		private float baseI;

		private float seed;

		private void Start()
		{
			l = GetComponent<Light>();
			if (l != null)
			{
				baseI = l.intensity;
			}
			seed = Random.value * 10f;
		}

		private void Update()
		{
			if (l != null && l.enabled)
			{
				l.intensity = baseI * (0.78f + 0.22f * Mathf.PerlinNoise(Time.time * 9f, seed));
			}
		}
	}
}
