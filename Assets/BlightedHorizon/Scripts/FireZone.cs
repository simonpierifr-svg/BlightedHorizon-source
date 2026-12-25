using UnityEngine;

namespace BlightedHorizon
{
	public class FireZone : MonoBehaviour
	{
		private float radius;

		private float left;

		private float tickT;

		private bool server;

		private Light glow;

		public static void Spawn(Vector3 pos, float radius, float duration, bool server)
		{
			GameObject gameObject = new GameObject("Feu au sol");
			gameObject.transform.position = pos;
			FireZone fireZone = gameObject.AddComponent<FireZone>();
			fireZone.radius = radius;
			fireZone.left = duration;
			fireZone.server = server;
			int num = Mathf.RoundToInt(radius * 2.2f);
			for (int i = 0; i < num; i++)
			{
				Vector2 vector = Random.insideUnitCircle * radius * 0.8f;
				ParticleSystem particleSystem = Gore.Fire(gameObject.transform, new Vector3(vector.x, 0.05f, vector.y));
				if (particleSystem != null)
				{
					particleSystem.transform.localScale = Vector3.one * Random.Range(0.6f, 1.1f);
					particleSystem.Play();
				}
			}
			GameObject gameObject2 = new GameObject("Lueur");
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localPosition = Vector3.up * 0.8f;
			fireZone.glow = Lights.Point(gameObject2, new Color(1f, 0.55f, 0.2f), 4000f, radius * 4f, shadows: false);
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Break", pos, 1f, 30f, 0.1f, 1.3f);
				GameAudio.I.Play("Splat", pos, 0.7f, 20f, 0.1f, 0.7f);
			}
		}

		private void Update()
		{
			float deltaTime = Time.deltaTime;
			left -= deltaTime;
			if (glow != null)
			{
				glow.intensity = 4000f * Mathf.Clamp01(left / 3f) * (0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 7f, 0f));
			}
			if (left <= 0f)
			{
				ParticleSystem[] componentsInChildren = GetComponentsInChildren<ParticleSystem>();
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].Stop();
				}
				Object.Destroy(gameObject, 2.5f);
				enabled = false;
			}
			else
			{
				if (!server)
				{
					return;
				}
				tickT -= deltaTime;
				if (tickT > 0f)
				{
					return;
				}
				tickT = 0.5f;
				Vector3 position = transform.position;
				foreach (Infected item in Infected.All)
				{
					if (item != null && !item.Dead && Flat(item.transform.position, position) < radius)
					{
						item.Ignite(6f);
					}
				}
				foreach (Animal item2 in Animal.All)
				{
					if (item2 != null && !item2.Dead && Flat(item2.transform.position, position) < radius)
					{
						item2.HitServeur(10f, item2.transform.position + Vector3.up * 0.6f, Vector3.up);
					}
				}
				GameManager i2 = GameManager.I;
				if (i2 != null)
				{
					foreach (PlayerController player in i2.Players)
					{
						if (player != null && player.Stats != null && !player.Stats.IsDead && Flat(player.transform.position, position) < radius * 0.9f)
						{
							player.Stats.HurtRpc(5f);
						}
					}
				}
				if (i2 == null || i2.settings.pvp)
				{
					NetGame.BlastStructures(position + Vector3.up * 0.5f, radius * 0.8f, 6f, DmgKind.Fire);
				}
			}
		}

		private static float Flat(Vector3 a, Vector3 b)
		{
			// un étage au-dessus ou au-dessous du feu ne brûle pas
			if (a.y > b.y + 1.5f || a.y < b.y - 2.6f)
			{
				return float.MaxValue;
			}
			a.y = (b.y = 0f);
			return Vector3.Distance(a, b);
		}
	}
}
