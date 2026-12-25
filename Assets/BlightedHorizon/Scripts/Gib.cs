using UnityEngine;

namespace BlightedHorizon
{
	public class Gib : MonoBehaviour
	{
		public Mesh mesh;

		public System.Collections.Generic.List<Material> mats;

		private float life = 40f;

		private float dripT;

		private void Update()
		{
			life -= Time.deltaTime;
			dripT -= Time.deltaTime;
			if (dripT <= 0f)
			{
				dripT = 0.4f;
				Gore.Drip(transform.position);
			}
			if (life <= 0f)
			{
				Object.Destroy(gameObject);
			}
		}

		private void OnCollisionEnter(Collision c)
		{
			if (c.relativeVelocity.magnitude > 2f)
			{
				Gore.Decal(transform.position, 0.35f);
			}
		}

		private void OnDestroy()
		{
			if (mesh != null)
			{
				Object.Destroy(mesh);
			}
			if (mats != null)
			{
				foreach (Material m in mats)
				{
					Object.Destroy(m);
				}
			}
		}
	}
}
