using UnityEngine;

namespace BlightedHorizon
{
	public class Projectile : MonoBehaviour
	{
		private PlayerTools owner;

		private ItemDef def;

		private Vector3 vel;

		private float life;

		private float mul = 1f;

		private bool stuck;

		private bool ignite;

		private bool recoverable;

		private string ammoId;

		public static void Launch(PlayerTools owner, ItemDef def, Vector3 from, Vector3 velocity, float damageMul = 1f, bool ignite = false, string ammoId = null)
		{
			bool bolt = def.ammo == "carreau";
			GameObject gameObject = new GameObject("Projectile " + (bolt ? "carreau" : "fleche"));
			gameObject.transform.position = from;
			// le projectile encoché part tel quel ; planté, la pointe s'enfonce de quelques centimètres
			ArrowModel.Create(bolt ? "carreau" : ammoId, gameObject.transform).transform.localPosition = Vector3.back * (bolt ? (ArrowModel.BoltTotal - 0.11f) : (ArrowModel.Total - 0.22f));
			Projectile projectile = gameObject.AddComponent<Projectile>();
			projectile.owner = owner;
			projectile.def = def;
			projectile.vel = velocity;
			projectile.mul = damageMul;
			projectile.ignite = ignite;
			projectile.ammoId = ammoId;
			gameObject.transform.rotation = Quaternion.LookRotation(velocity);
			if (ignite)
			{
				ParticleSystem particleSystem = Gore.Fire(gameObject.transform, Vector3.zero);
				if (particleSystem != null)
				{
					particleSystem.transform.localScale = Vector3.one * 0.2f;
					particleSystem.Play();
				}
			}
		}

		private void Update()
		{
			float deltaTime = Time.deltaTime;
			if (deltaTime <= 0f)
			{
				return;
			}
			life += deltaTime;
			if (stuck)
			{
				if (recoverable && life > 0.4f && owner != null && owner.IsOwner && !string.IsNullOrEmpty(ammoId) && Vector3.Distance(owner.transform.position + Vector3.up * 0.9f, transform.position) < 1.6f)
				{
					PlayerInventory component = owner.GetComponent<PlayerInventory>();
					if (component != null)
					{
						component.Give(ammoId, 1);
					}
					if (GameAudio.I != null)
					{
						GameAudio.I.Play2D("Pickup", 0.4f);
					}
					Object.Destroy(gameObject);
				}
				else if (life > 25f)
				{
					Object.Destroy(gameObject);
				}
				return;
			}
			if (life > 6f || owner == null)
			{
				Object.Destroy(gameObject);
				return;
			}
			vel += Physics.gravity * deltaTime;
			Vector3 vector = vel * deltaTime;
			float magnitude = vector.magnitude;
			if (owner.Shot(def, transform.position, vector / magnitude, mul * def.damage * Mathf.Clamp01(vel.magnitude / Mathf.Max(def.projectile, 1f) + 0.3f), magnitude, ignite))
			{
				if (Physics.Raycast(transform.position, vector / magnitude, out var hitInfo, magnitude + 0.1f, -1, QueryTriggerInteraction.Ignore))
				{
					transform.position = hitInfo.point - vector / magnitude * 0.15f;
					transform.SetParent(hitInfo.collider.transform, worldPositionStays: true);
				}
				stuck = true;
				life = 0f;
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("HitWood", transform.position, 0.6f, 15f, 0.1f, 1.3f);
				}
				Transform parent = transform.parent;
				recoverable = !ignite && Random.value < 0.5f && (parent == null || (parent.GetComponentInParent<Animal>() == null && parent.GetComponentInParent<Infected>() == null && parent.GetComponentInParent<Soldier>() == null && parent.GetComponentInParent<PlayerController>() == null));
			}
			else
			{
				transform.position += vector;
				transform.rotation = Quaternion.LookRotation(vel);
			}
		}
	}
}
