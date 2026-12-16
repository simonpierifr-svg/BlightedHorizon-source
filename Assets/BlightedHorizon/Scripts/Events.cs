using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BlightedHorizon
{
	public static class Events
	{
		private static float nextDrop;

		public const float Altitude = 150f;

		public const float PlaneSpeed = 85f;

		public const float FallSpeed = 6f;

		public static double NetworkTime
		{
			get
			{
				if (!(NetworkManager.Singleton != null))
				{
					return Time.timeAsDouble;
				}
				return NetworkManager.Singleton.ServerTime.Time;
			}
		}

		public static void StartHost()
		{
			nextDrop = Time.time + Random.Range(900f, 1500f);
		}

		public static void Tick()
		{
			if (!(Time.time < nextDrop) && !(NetGame.I == null) && !(GameManager.I == null))
			{
				nextDrop = Time.time + Random.Range(2100f, 3300f);
				Airdrop(null);
			}
		}

		private static string Where(Vector3 p)
		{
			WorldGenerator world = GameManager.I.world;
			Poi poi = world.PoiAt(p, 160f);
			if (poi != null)
			{
				return "près de " + poi.displayName;
			}
			string text;
			if (p.z > world.size * 0.15f)
			{
				text = "nord";
			}
			else
			{
				text = ((p.z < (0f - world.size) * 0.15f) ? "sud" : "");
			}
			string text2;
			if (p.x > world.size * 0.15f)
			{
				text2 = "est";
			}
			else
			{
				text2 = ((p.x < (0f - world.size) * 0.15f) ? "ouest" : "");
			}
			if (text.Length + text2.Length != 0)
			{
				return "au " + text + ((text.Length > 0 && text2.Length > 0) ? "-" : "") + text2 + " de l'île";
			}
			return "au centre de l'île";
		}

		public static void Airdrop(Vector3? at)
		{
			WorldGenerator world = GameManager.I.world;
			Vector3 vector = Vector3.zero;
			bool flag = at.HasValue;
			if (flag)
			{
				vector = at.Value;
			}
			for (int i = 0; i < 60; i++)
			{
				if (flag)
				{
					break;
				}
				float x = Random.Range(-0.38f, 0.38f) * world.size;
				float z = Random.Range(-0.38f, 0.38f) * world.size;
				float num = world.HeightAt(x, z);
				if (!(num < 2f) && !Zones.NoInfected(new Vector3(x, num, z)))
				{
					vector = new Vector3(x, num, z);
					flag = true;
				}
			}
			if (flag)
			{
				Vector3 vector2 = Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward;
				float num2 = world.size * 0.75f;
				Vector3 start = new Vector3(vector.x, 150f, vector.z) - vector2 * num2;
				Vector3 end = new Vector3(vector.x, 150f, vector.z) + vector2 * num2;
				float num3 = num2 * 2f / 85f;
				NetGame.I.PlaneRpc(start, end, num3);
				NetGame.I.ToastRpc("Un avion de ravitaillement approche : largage " + Where(vector) + ".", 6f);
				GameManager.I.StartCoroutine(Drop(vector, num3 * 0.5f));
			}
		}

		private static IEnumerator Drop(Vector3 at, float delay)
		{
			yield return new WaitForSeconds(delay);
			if (Physics.Raycast(at + Vector3.up * 200f, Vector3.down, out var hitInfo, 400f, -5, QueryTriggerInteraction.Ignore))
			{
				at = hitInfo.point;
			}
			string contents = LootCrate.Roll(LootTable.Elite, Random.Range(5, 8));
			Deployable deployable = NetBoot.I.SpawnDeployable("largage", at, Random.value * 360f, contents, ulong.MaxValue);
			if (deployable != null)
			{
				deployable.timer.Value = NetworkTime + (double)((150f - at.y) / 6f);
			}
		}

		public static void ShowPlane(Vector3 start, Vector3 end, float duration)
		{
			if (GameManager.I != null)
			{
				GameManager.I.StartCoroutine(Fly(start, end, duration));
			}
		}

		private static IEnumerator Fly(Vector3 start, Vector3 end, float duration)
		{
			GameObject go = (PropLibrary.Has("bh_avion") ? PropLibrary.SpawnNative("bh_avion", start, 0f, null, collider: false) : GameObject.CreatePrimitive(PrimitiveType.Capsule));
			go.name = "Avion de ravitaillement";
			Vector3 dir = (end - start).normalized;
			AudioSource hum = ((GameAudio.I != null) ? GameAudio.I.Play("NightDrone", start, 1f, 900f, 0f, 1.6f) : null);
			if (hum != null)
			{
				hum.loop = true;
				hum.spatialBlend = 1f;
			}
			for (float t = 0f; t < duration; t += Time.deltaTime)
			{
				Vector3 position = Vector3.Lerp(start, end, t / duration);
				go.transform.position = position;
				go.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, -90f, 0f);
				if (hum != null)
				{
					hum.transform.position = position;
				}
				yield return null;
			}
			if (hum != null)
			{
				hum.loop = false;
				hum.Stop();
			}
			Object.Destroy(go);
		}
	}
}
