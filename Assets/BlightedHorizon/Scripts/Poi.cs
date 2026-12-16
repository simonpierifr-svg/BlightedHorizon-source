using System;
using UnityEngine;

namespace BlightedHorizon
{
	[Serializable]
	public class Poi
	{
		public string id;

		public string displayName;

		public float radius;

		public Vector3 position;

		public bool discovered;
	}
}
