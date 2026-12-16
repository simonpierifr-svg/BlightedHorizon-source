using UnityEngine;

namespace BlightedHorizon
{
	public class Barricade : MonoBehaviour
	{
		public string label = "ouverture";

		public float health;

		public int index;

		private BoxCollider box;

		private GameObject[] planks;

		public Vector3 Inside => transform.position + transform.forward * 0.9f;

		public Vector3 Outside => transform.position - transform.forward * 0.9f;

		public bool IsUp => health > 0f;

		public void Setup(string name, Material wood)
		{
			label = name;
			box = base.gameObject.AddComponent<BoxCollider>();
			box.center = new Vector3(0f, 1.15f, 0f);
			box.size = new Vector3(1.75f, 2.3f, 0.3f);
			planks = new GameObject[3];
			for (int i = 0; i < 3; i++)
			{
				GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
				gameObject.name = "Planche";
				gameObject.hideFlags = WorldGenerator.Hide;
				Collider component = gameObject.GetComponent<Collider>();
				if (Application.isPlaying)
				{
					Object.Destroy(component);
				}
				else
				{
					Object.DestroyImmediate(component);
				}
				gameObject.transform.SetParent(transform, worldPositionStays: false);
				gameObject.transform.localPosition = new Vector3(0f, 0.55f + (float)i * 0.7f, 0f);
				gameObject.transform.localScale = new Vector3(1.95f, 0.3f, 0.09f);
				gameObject.transform.localEulerAngles = new Vector3(0f, 0f, (float)(i - 1) * 4f + 2f);
				gameObject.GetComponent<MeshRenderer>().sharedMaterial = wood;
				planks[i] = gameObject;
			}
			Refresh();
		}

		public void Refresh()
		{
			if (!(box == null))
			{
				box.enabled = health > 0f;
				planks[0].SetActive(health > 0f);
				planks[1].SetActive(health > 60f);
				planks[2].SetActive(health > 120f);
			}
		}

		public void SetHealth(float h)
		{
			health = h;
			Refresh();
		}

		public void PlayHammer()
		{
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Hammer", transform.position + Vector3.up, 0.9f, 35f);
			}
		}

		public void PlayBang(bool broke)
		{
			if (!(GameAudio.I == null))
			{
				GameAudio.I.Play("Bang", transform.position + Vector3.up, 0.9f, 40f);
				if (broke)
				{
					GameAudio.I.Play("Break", transform.position + Vector3.up, 1f, 45f);
				}
			}
		}
	}
}
