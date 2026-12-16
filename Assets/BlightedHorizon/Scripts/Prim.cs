using UnityEngine;

namespace BlightedHorizon
{
	public static class Prim
	{
		public static Material Mat(Color color, float smoothness = 0.15f)
		{
			return Mats.Lit(color, smoothness);
		}

		public static Transform Part(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Transform parent, Vector3? euler = null)
		{
			GameObject gameObject = GameObject.CreatePrimitive(type);
			gameObject.name = name;
			Collider component = gameObject.GetComponent<Collider>();
			if (component != null)
			{
				Object.Destroy(component);
			}
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = pos;
			gameObject.transform.localScale = scale;
			if (euler.HasValue)
			{
				gameObject.transform.localEulerAngles = euler.Value;
			}
			gameObject.GetComponent<MeshRenderer>().sharedMaterial = mat;
			return gameObject.transform;
		}
	}
}
