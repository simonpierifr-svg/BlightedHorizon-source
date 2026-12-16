using UnityEngine;

namespace BlightedHorizon
{
	public class Lift : MonoBehaviour
	{
		public Vector3 target;

		public string label;

		public Lift Set(Vector3 t, string l)
		{
			target = t;
			label = l;
			return this;
		}
	}
}
