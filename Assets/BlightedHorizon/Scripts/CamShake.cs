using UnityEngine;

namespace BlightedHorizon
{
	[DefaultExecutionOrder(2000)]
	public class CamShake : MonoBehaviour
	{
		private void LateUpdate()
		{
			if (!(Fx.shake <= 0.001f))
			{
				float num = Time.time * 32f;
				float shake = Fx.shake;
				transform.localRotation *= Quaternion.Euler((Mathf.PerlinNoise(num, 0f) - 0.5f) * 6f * shake, (Mathf.PerlinNoise(0f, num) - 0.5f) * 6f * shake, (Mathf.PerlinNoise(num, num) - 0.5f) * 3f * shake);
				Fx.shake = Mathf.MoveTowards(Fx.shake, 0f, Time.deltaTime * (1.2f + Fx.shake * 2f));
			}
		}
	}
}
