using UnityEngine;

namespace BlightedHorizon
{
	public class Blink : MonoBehaviour
	{
		private Light l;

		private float t;

		private void Start()
		{
			l = GetComponent<Light>();
		}

		private void Update()
		{
			t += Time.deltaTime;
			if (l != null)
			{
				l.enabled = Mathf.Repeat(t, 0.6f) < 0.15f;
			}
		}
	}
}
