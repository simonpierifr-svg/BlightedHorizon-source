using UnityEngine;

namespace BlightedHorizon
{
	public class Spin : MonoBehaviour
	{
		public float speed = 30f;

		public Vector3 axis = Vector3.up;

		private void Update()
		{
			if (Application.isPlaying)
			{
				transform.Rotate(axis, speed * Time.deltaTime, Space.Self);
			}
		}
	}
}
