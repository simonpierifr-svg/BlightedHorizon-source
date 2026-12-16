using UnityEngine;

namespace BlightedHorizon
{
	public class FadeLight : MonoBehaviour
	{
		public Light light;

		private float t;

		private void Update()
		{
			t += Time.deltaTime;
			if (light != null)
			{
				light.intensity *= Mathf.Clamp01(1f - Time.deltaTime * 6f);
			}
			if (t > 1.5f && light != null)
			{
				light.enabled = false;
			}
		}
	}
}
