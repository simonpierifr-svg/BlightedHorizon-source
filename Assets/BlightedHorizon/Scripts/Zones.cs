using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace BlightedHorizon
{
	public static class Zones
	{
		private struct Z
		{
			public Vector3 c;

			public float r;

			public bool safe;

			public string id;

			public string name;
		}

		private static readonly List<Z> zones = new List<Z>();

		public static readonly string[] MilitaryIds = new string[8] { "avant_poste_n", "avant_poste_s", "bunker", "cargo", "plateforme", "petite_plateforme", "lancement", "labo" };

		private static Vector3 calmC;

		private static float calmR;

		private static WorldGenerator world;

		private static readonly Dictionary<ulong, float> hostileUntil = new Dictionary<ulong, float>();

		private static Soldier[] byPost = new Soldier[0];

		private static float[] respawnAt = new float[0];

		private static float tickT;

		public static bool Underground(Vector3 p)
		{
			return p.y < -24f;
		}

		public static bool Dry(Vector3 p)
		{
			if (Underground(p))
			{
				return true;
			}
			if (world != null)
			{
				foreach (Bounds dryBox in world.DryBoxes)
				{
					if (dryBox.Contains(p))
					{
						return true;
					}
				}
			}
			return false;
		}

		public static bool Calm(Vector3 p)
		{
			if (calmR > 0f)
			{
				return Flat(p, calmC) < calmR;
			}
			return false;
		}

		public static void Build(WorldGenerator w)
		{
			zones.Clear();
			calmC = w.CalmCenter;
			calmR = w.CalmRadius;
			world = w;
			foreach (Poi poi in w.Pois)
			{
				if (Array.IndexOf(WorldGenerator.SafeIds, poi.id) >= 0)
				{
					zones.Add(new Z
					{
						c = poi.position,
						r = WorldGenerator.RayonZone(poi, poi.radius + 10f),
						safe = true,
						id = poi.id,
						name = poi.displayName
					});
				}
				else if (Array.IndexOf(MilitaryIds, poi.id) >= 0)
				{
					zones.Add(new Z
					{
						c = poi.position,
						r = poi.radius + ((poi.id == "plateforme") ? 25f : 12f),
						safe = false,
						id = poi.id,
						name = poi.displayName
					});
				}
			}
		}

		private static float Flat(Vector3 a, Vector3 b)
		{
			a.y = (b.y = 0f);
			return (a - b).magnitude;
		}

		public static bool Safe(Vector3 p)
		{
			foreach (Z zone in zones)
			{
				if (zone.safe && Flat(p, zone.c) < zone.r)
				{
					return true;
				}
			}
			return false;
		}

		public static bool NoInfected(Vector3 p)
		{
			foreach (Z zone in zones)
			{
				if (Flat(p, zone.c) < zone.r + 15f)
				{
					return true;
				}
			}
			return false;
		}

		public static string MilitaryAt(Vector3 p)
		{
			foreach (Z zone in zones)
			{
				if (!zone.safe && Flat(p, zone.c) < zone.r)
				{
					return zone.name;
				}
			}
			return null;
		}

		public static Vector3 PushOut(Vector3 p)
		{
			foreach (Z zone in zones)
			{
				if (!(Flat(p, zone.c) >= zone.r + 15f))
				{
					Vector3 vector = p - zone.c;
					vector.y = 0f;
					if (vector.sqrMagnitude < 0.01f)
					{
						vector = Vector3.forward;
					}
					p = zone.c + vector.normalized * (zone.r + 25f);
					GameManager i = GameManager.I;
					if (i != null)
					{
						p.y = i.world.HeightAt(p.x, p.z) + 0.15f;
					}
				}
			}
			return p;
		}

		public static bool IsHostile(ulong client)
		{
			if (hostileUntil.TryGetValue(client, out var value))
			{
				return Time.time < value;
			}
			return false;
		}

		public static void MarkHostile(ulong client, float seconds)
		{
			bool flag = IsHostile(client);
			hostileUntil[client] = Time.time + seconds;
			if (!flag && NetGame.I != null)
			{
				NetGame.I.ToastToRpc("La Garde te considère comme HOSTILE pendant " + Mathf.RoundToInt(seconds / 60f) + " min : ses soldats ouvrent le feu.", NetGame.I.RpcTarget.Single(client, RpcTargetUse.Temp));
			}
		}

		public static void StartHost(WorldGenerator w)
		{
			hostileUntil.Clear();
			foreach (WorldGenerator.Fixture fixture in w.Fixtures)
			{
				Deployable deployable = NetBoot.I.SpawnDeployable(fixture.kind, fixture.pos, fixture.yaw, "", ulong.MaxValue);
				if (deployable != null)
				{
					deployable.owner.Value = "La Garde";
				}
			}
			byPost = new Soldier[w.SoldierPosts.Count];
			respawnAt = new float[w.SoldierPosts.Count];
			for (int i = 0; i < byPost.Length; i++)
			{
				byPost[i] = Spawn(w, i);
			}
		}

		private static Soldier Spawn(WorldGenerator w, int i)
		{
			WorldGenerator.Post post = w.SoldierPosts[i];
			return NetBoot.I.SpawnSoldier(post.hostile, i, post.pos, post.yaw, post.heavy);
		}

		public static void SoldierDied(int post)
		{
			if (post >= 0 && post < respawnAt.Length)
			{
				respawnAt[post] = Time.time + UnityEngine.Random.Range(420f, 720f);
			}
		}

		public static void Tick()
		{
			tickT -= Time.deltaTime;
			if (tickT > 0f)
			{
				return;
			}
			tickT = 15f;
			GameManager i = GameManager.I;
			if (i == null)
			{
				return;
			}
			for (int j = 0; j < byPost.Length; j++)
			{
				if ((byPost[j] != null && byPost[j].IsSpawned && !byPost[j].Dead) || respawnAt[j] <= 0f || Time.time < respawnAt[j])
				{
					continue;
				}
				WorldGenerator.Post post = i.world.SoldierPosts[j];
				bool flag = false;
				foreach (PlayerController player in i.Players)
				{
					if (player != null && Vector3.Distance(player.transform.position, post.pos) < 70f)
					{
						flag = true;
					}
				}
				if (!flag)
				{
					respawnAt[j] = 0f;
					byPost[j] = Spawn(i.world, j);
				}
			}
		}

		public static void Reinforce(Vector3 at, int count)
		{
			for (int i = 0; i < count; i++)
			{
				Vector3 vector = Quaternion.Euler(0f, UnityEngine.Random.value * 360f, 0f) * Vector3.forward * UnityEngine.Random.Range(6f, 14f);
				Vector3 vector2 = at + vector;
				if (Physics.Raycast(vector2 + Vector3.up * 20f, Vector3.down, out var hitInfo, 40f, -1, QueryTriggerInteraction.Ignore))
				{
					vector2 = hitInfo.point;
				}
				NetBoot.I.SpawnSoldier(hostile: true, -1, vector2, UnityEngine.Random.value * 360f);
			}
		}
	}
}
