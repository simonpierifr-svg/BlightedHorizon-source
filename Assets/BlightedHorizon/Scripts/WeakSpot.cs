using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	public static class WeakSpot
	{
		private static Transform marker;

		private static int nodeId = -1;

		private static Vector3 spot;

		public const float Bonus = 1.8f;

		private static void Ensure()
		{
			if (!(marker != null))
			{
				GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
				Object.Destroy(gameObject.GetComponent<Collider>());
				gameObject.name = "Point faible";
				// une entaille de bois frais (ou un éclat de pierre), pas un repère lumineux : de nuit il embrasait tout le tronc
				Material material = Mats.Lit(new Color(0.72f, 0.55f, 0.34f), 0.15f);
				MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
				component.sharedMaterial = material;
				component.shadowCastingMode = ShadowCastingMode.Off;
				marker = gameObject.transform;
				marker.localScale = Vector3.one * 0.09f;
				gameObject.SetActive(value: false);
			}
		}

		public static void Tick(Ray aim, float range, float wood, float stone)
		{
			Harvest.Node node = null;
			if ((wood > 0f || stone > 0f) && Physics.Raycast(aim, out var hitInfo, range + 1.5f, -5, QueryTriggerInteraction.Ignore))
			{
				node = Harvest.FromHit(hitInfo);
			}
			if (node != null && !node.gone)
			{
				bool num;
				if (node.kind != Harvest.Kind.Arbre)
				{
					if (!Harvest.Shrinks(node.kind))
					{
						goto IL_0067;
					}
					num = stone > 0f;
				}
				else
				{
					num = wood > 0f;
				}
				if (num)
				{
					Ensure();
					if (node.id != nodeId || !marker.gameObject.activeSelf)
					{
						nodeId = node.id;
						Place(node, aim.origin);
					}
					marker.gameObject.SetActive(value: true);
					marker.position = spot;
					marker.localScale = Vector3.one * 0.075f;
					return;
				}
			}
			goto IL_0067;
			IL_0067:
			if (marker != null && marker.gameObject.activeSelf)
			{
				marker.gameObject.SetActive(value: false);
			}
		}

		private static void Place(Harvest.Node n, Vector3 eye)
		{
			if (n.kind == Harvest.Kind.Arbre)
			{
				Vector3 vector = eye - n.pos;
				vector.y = 0f;
				vector = Quaternion.Euler(0f, Random.Range(-55f, 55f), 0f) * vector.normalized;
				spot = n.pos + Vector3.up * Random.Range(0.7f, 1.5f) + vector * Mathf.Clamp(0.2f * n.scale, 0.15f, 0.4f);
				return;
			}
			MeshRenderer[] componentsInChildren = n.t.GetComponentsInChildren<MeshRenderer>();
			if (componentsInChildren.Length == 0)
			{
				spot = n.pos;
				return;
			}
			Bounds bounds = componentsInChildren[0].bounds;
			MeshRenderer[] array = componentsInChildren;
			foreach (MeshRenderer meshRenderer in array)
			{
				bounds.Encapsulate(meshRenderer.bounds);
			}
			Vector3 vector2 = eye - bounds.center;
			vector2.y = 0f;
			vector2.Normalize();
			for (int j = 0; j < 12; j++)
			{
				Vector3 normalized = (vector2 + Random.insideUnitSphere * 0.9f + Vector3.up * Random.Range(0.1f, 0.6f)).normalized;
				RaycastHit[] array2 = Physics.RaycastAll(bounds.center + normalized * bounds.extents.magnitude * 2f, -normalized, bounds.extents.magnitude * 2f, -5, QueryTriggerInteraction.Ignore);
				for (int i = 0; i < array2.Length; i++)
				{
					RaycastHit hit = array2[i];
					if (Harvest.FromHit(hit) == n)
					{
						spot = hit.point + hit.normal * 0.02f;
						return;
					}
				}
			}
			spot = bounds.center + vector2 * bounds.extents.x;
		}

		public static bool Consume(Harvest.Node n, Vector3 hitPoint, Vector3 eye)
		{
			if (n == null || n.id != nodeId || marker == null || !marker.gameObject.activeSelf)
			{
				return false;
			}
			if (Vector3.Distance(hitPoint, spot) > 0.42f)
			{
				return false;
			}
			Fx.Sparks(spot, (eye - spot).normalized, 22, 4f);
			Place(n, eye);
			return true;
		}
	}
}
