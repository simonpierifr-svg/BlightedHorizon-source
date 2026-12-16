using UnityEngine;

namespace BlightedHorizon
{
	[RequireComponent(typeof(Light))]
	public class NightLight : MonoBehaviour
	{
		public float nightIntensity = 600f;

		private Light l;

		private void Update()
		{
			if (l == null)
			{
				l = GetComponent<Light>();
			}
			DayNightCycle instance = DayNightCycle.Instance;
			l.intensity = ((instance != null) ? (instance.Night01 * nightIntensity) : 0f);
		}
	}
}
