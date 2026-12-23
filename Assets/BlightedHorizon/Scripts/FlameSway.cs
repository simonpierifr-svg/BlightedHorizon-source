using UnityEngine;

namespace BlightedHorizon
{
	/// <summary>Garde une flamme verticale quelle que soit l'inclinaison de sa source, et la couche quand la source se déplace.</summary>
	[DefaultExecutionOrder(1000)]
	public class FlameSway : MonoBehaviour
	{
		private Vector3 last;
		private Vector3 speed;
		private float seed;

		private void OnEnable()
		{
			last = transform.position;
			speed = Vector3.zero;
			seed = Random.value * 50f;
		}

		private void LateUpdate()
		{
			float dt = Time.deltaTime;
			if (dt <= 1e-5f)
			{
				return;
			}
			Vector3 now = transform.position;
			// une téléportation ne doit pas aplatir la flamme
			Vector3 v = Vector3.ClampMagnitude((now - last) / dt, 9f);
			last = now;
			speed = Vector3.Lerp(speed, v, 1f - Mathf.Exp(-dt * 9f));
			transform.rotation = Quaternion.FromToRotation(Vector3.up, Direction(speed, Time.time + seed));
		}

		/// <summary>Direction de la flamme : vers le haut, repoussée par le déplacement, avec un léger souffle.</summary>
		public static Vector3 Direction(Vector3 speed, float time)
		{
			Vector3 side = new Vector3(speed.x, Mathf.Clamp(speed.y, -2f, 1f), speed.z) * -0.28f;
			Vector3 breeze = new Vector3(Mathf.Sin(time * 1.7f) + 0.5f * Mathf.Sin(time * 4.3f), 0f, Mathf.Cos(time * 1.3f)) * 0.05f;
			return (Vector3.up * 1.4f + side + breeze).normalized;
		}
	}
}
