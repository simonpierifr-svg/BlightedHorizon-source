using UnityEngine;

namespace BlightedHorizon
{
	public class Thrown : MonoBehaviour
	{
		private Vector3 vel;

		private float life;

		private float fuse;

		private string id;

		private Transform owner;

		private bool sent;

		private bool stuck;

		private Vector3 stuckNormal;

		private void Fizzle()
		{
			sent = true;
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Empty", transform.position, 0.8f, 10f);
			}
			if (GameHud.I != null && GameManager.I != null && GameManager.I.LocalPlayer != null && Vector3.Distance(GameManager.I.LocalPlayer.transform.position, transform.position) < 25f)
			{
				GameHud.I.Toast("La mèche s'est éteinte : charge ratée", 2f);
			}
			ParticleSystem[] componentsInChildren = GetComponentsInChildren<ParticleSystem>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].Stop();
			}
			Object.Destroy(gameObject, 20f);
			enabled = false;
		}

		public static void Launch(string id, Vector3 from, Vector3 velocity, Transform owner)
		{
			GameObject gameObject = new GameObject("Lancé : " + id);
			gameObject.transform.position = from;
			Thrown thrown = gameObject.AddComponent<Thrown>();
			thrown.id = id;
			thrown.vel = velocity;
			thrown.owner = owner;
			if (id == "molotov")
			{
				Bottle(gameObject.transform);
			}
			else if (IsCharge(id))
			{
				Charge(gameObject.transform, id == "charge_demolition");
			}
			else
			{
				Grenade(gameObject.transform);
			}
		}

		private static float BhModel(string id, Transform parent)
		{
			if (!PropLibrary.Has("bh_" + id))
			{
				return 0f;
			}
			GameObject gameObject = PropLibrary.SpawnNative("bh_" + id, parent.position, parent.eulerAngles.y, parent, collider: false);
			if (gameObject == null)
			{
				return 0f;
			}
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.transform.localRotation = Quaternion.identity;
			return PropLibrary.NativeDims("bh_" + id).y;
		}

		public static void Bottle(Transform parent)
		{
			float num = BhModel("molotov", parent);
			if (num > 0f)
			{
				ParticleSystem particleSystem = Gore.Fire(parent, new Vector3(0f, num * 0.97f, 0f));
				if (particleSystem != null)
				{
					particleSystem.transform.localScale = Vector3.one * 0.15f;
					particleSystem.Play();
				}
				return;
			}
			Material mat = Mats.Lit(new Color(0.35f, 0.22f, 0.1f), 0.85f);
			Material mat2 = Mats.Lit(new Color(0.75f, 0.68f, 0.55f), 0.05f);
			Prim.Part(PrimitiveType.Cylinder, "Bouteille", new Vector3(0f, 0.09f, 0f), new Vector3(0.075f, 0.09f, 0.075f), mat, parent, Vector3.zero);
			Prim.Part(PrimitiveType.Cylinder, "Goulot", new Vector3(0f, 0.21f, 0f), new Vector3(0.03f, 0.04f, 0.03f), mat, parent, Vector3.zero);
			Prim.Part(PrimitiveType.Sphere, "Chiffon", new Vector3(0f, 0.26f, 0f), new Vector3(0.045f, 0.05f, 0.045f), mat2, parent, Vector3.zero);
			ParticleSystem particleSystem2 = Gore.Fire(parent, new Vector3(0f, 0.28f, 0f));
			if (particleSystem2 != null)
			{
				particleSystem2.transform.localScale = Vector3.one * 0.15f;
				particleSystem2.Play();
			}
			Collider[] componentsInChildren = parent.GetComponentsInChildren<Collider>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				Object.Destroy(componentsInChildren[i]);
			}
		}

		public static bool IsCharge(string id)
		{
			if (!(id == "charge_artisanale"))
			{
				return id == "charge_demolition";
			}
			return true;
		}

		public static void Charge(Transform parent, bool demolition)
		{
			float num = BhModel(demolition ? "charge_demolition" : "charge_artisanale", parent);
			if (num > 0f)
			{
				if (demolition)
				{
					GameObject gameObject = new GameObject("Lueur");
					gameObject.transform.SetParent(parent, worldPositionStays: false);
					gameObject.transform.localPosition = new Vector3(0f, num + 0.02f, 0f);
					Lights.Point(gameObject, new Color(1f, 0.15f, 0.05f), 60f, 2f, shadows: false).gameObject.AddComponent<Blink>();
					return;
				}
				ParticleSystem particleSystem = Gore.Fire(parent, new Vector3(0f, num, 0f));
				if (particleSystem != null)
				{
					particleSystem.transform.localScale = Vector3.one * 0.08f;
					particleSystem.Play();
				}
				return;
			}
			Material mat = (demolition ? Mats.Lit(new Color(0.42f, 0.4f, 0.32f), 0.2f) : Mats.Lit(new Color(0.45f, 0.38f, 0.26f), 0.08f));
			Prim.Part(PrimitiveType.Cube, "Charge", new Vector3(0f, 0.07f, 0f), demolition ? new Vector3(0.24f, 0.12f, 0.08f) : new Vector3(0.2f, 0.14f, 0.12f), mat, parent, Vector3.zero);
			Prim.Part(PrimitiveType.Cube, "Lien", new Vector3(0f, 0.07f, 0f), demolition ? new Vector3(0.05f, 0.125f, 0.085f) : new Vector3(0.21f, 0.03f, 0.125f), Mats.Lit(demolition ? new Color(0.1f, 0.1f, 0.1f) : new Color(0.7f, 0.62f, 0.45f), 0.1f), parent, Vector3.zero);
			if (demolition)
			{
				Material material = Mats.Lit(new Color(0.6f, 0.05f, 0.03f), 0.6f);
				Mats.Emissive(material, new Color(1f, 0.1f, 0.05f), 400f);
				Prim.Part(PrimitiveType.Sphere, "Voyant", new Vector3(0.08f, 0.14f, 0f), Vector3.one * 0.018f, material, parent, Vector3.zero);
				GameObject gameObject2 = new GameObject("Lueur");
				gameObject2.transform.SetParent(parent, worldPositionStays: false);
				gameObject2.transform.localPosition = new Vector3(0.08f, 0.17f, 0f);
				Lights.Point(gameObject2, new Color(1f, 0.15f, 0.05f), 60f, 2f, shadows: false).gameObject.AddComponent<Blink>();
			}
			else
			{
				ParticleSystem particleSystem2 = Gore.Fire(parent, new Vector3(0f, 0.16f, 0f));
				if (particleSystem2 != null)
				{
					particleSystem2.transform.localScale = Vector3.one * 0.08f;
					particleSystem2.Play();
				}
			}
			Collider[] componentsInChildren = parent.GetComponentsInChildren<Collider>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				Object.Destroy(componentsInChildren[i]);
			}
		}

		public static void Grenade(Transform parent)
		{
			if (!(BhModel("grenade", parent) > 0f))
			{
				Material material = Mats.Lit(new Color(0.32f, 0.36f, 0.28f), 0.4f);
				material.SetFloat("_Metallic", 0.6f);
				Prim.Part(PrimitiveType.Cylinder, "Boîte", new Vector3(0f, 0.06f, 0f), new Vector3(0.07f, 0.06f, 0.07f), material, parent, Vector3.zero);
				Prim.Part(PrimitiveType.Cylinder, "Mèche", new Vector3(0f, 0.14f, 0f), new Vector3(0.008f, 0.03f, 0.008f), Mats.Lit(new Color(0.2f, 0.15f, 0.1f)), parent, Vector3.zero);
				Collider[] componentsInChildren = parent.GetComponentsInChildren<Collider>();
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					Object.Destroy(componentsInChildren[i]);
				}
			}
		}

		private void Update()
		{
			float deltaTime = Time.deltaTime;
			life += deltaTime;
			bool flag = id == "grenade";
			bool flag2 = IsCharge(id);
			if (flag && life > 3f)
			{
				Detonate(transform.position);
				return;
			}
			if (flag2)
			{
				if (stuck)
				{
					if (life > fuse)
					{
						if (id == "charge_artisanale" && Random.value < 0.12f)
						{
							Fizzle();
						}
						else
						{
							Detonate(transform.position + stuckNormal * 0.1f);
						}
					}
					return;
				}
				if (life > 12f)
				{
					Object.Destroy(gameObject);
					return;
				}
			}
			if (life > 10f)
			{
				Object.Destroy(gameObject);
				return;
			}
			vel += Physics.gravity * deltaTime;
			Vector3 vector = vel * deltaTime;
			float magnitude = vector.magnitude;
			if (magnitude > 1E-05f && Physics.Raycast(transform.position, vector / magnitude, out var hitInfo, magnitude + 0.05f, -1, QueryTriggerInteraction.Ignore) && (owner == null || !hitInfo.transform.IsChildOf(owner)))
			{
				if (flag2)
				{
					stuck = true;
					stuckNormal = hitInfo.normal;
					fuse = life + ((id == "charge_demolition") ? 8f : 5f);
					transform.position = hitInfo.point + hitInfo.normal * 0.07f;
					transform.rotation = Quaternion.LookRotation(-hitInfo.normal, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
					transform.SetParent(hitInfo.collider.transform, worldPositionStays: true);
					if (GameAudio.I != null)
					{
						GameAudio.I.Play("HitWood", transform.position, 0.6f, 15f, 0.1f, 0.8f);
					}
				}
				else if (!flag)
				{
					Detonate(hitInfo.point + hitInfo.normal * 0.05f);
				}
				else
				{
					transform.position = hitInfo.point + hitInfo.normal * 0.06f;
					vel = Vector3.Reflect(vel, hitInfo.normal) * 0.38f;
					if (GameAudio.I != null && vel.magnitude > 1.5f)
					{
						GameAudio.I.Play("HitWood", transform.position, 0.4f, 12f, 0.1f, 1.6f);
					}
				}
			}
			else
			{
				transform.position += vector;
				transform.Rotate(new Vector3(400f, 120f, 0f) * deltaTime, Space.Self);
			}
		}

		private void Detonate(Vector3 at)
		{
			if (!sent)
			{
				sent = true;
				if (NetGame.I != null)
				{
					NetGame.I.ImpactRpc((byte)((id == "grenade") ? 1u : ((id == "charge_artisanale") ? 2u : ((id == "charge_demolition") ? 3u : 0u))), at);
				}
				Object.Destroy(gameObject);
			}
		}
	}
}
