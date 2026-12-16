using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	public static class Respawner
	{
		private struct Due
		{
			public Harvest.Kind kind;

			public float at;
		}

		private static readonly List<Due> queue = new List<Due>();

		private static readonly Dictionary<int, float> crates = new Dictionary<int, float>();

		private static float tickT;

		private static float Active(Harvest.Kind k)
		{
			if (k != Harvest.Kind.Arbre)
			{
				if (!Harvest.Pickable(k))
				{
					if (k != Harvest.Kind.Rocher)
					{
						return 0.5f;
					}
					return 0.7f;
				}
				return 0.8f;
			}
			return 1f;
		}

		private static float Delay(Harvest.Kind k)
		{
			switch (k)
			{
			case Harvest.Kind.Arbre:
				return Random.Range(900f, 1500f);
			case Harvest.Kind.Rocher:
				return Random.Range(420f, 780f);
			case Harvest.Kind.Filon:
			case Harvest.Kind.Soufre:
				return Random.Range(600f, 1080f);
			case Harvest.Kind.Fut:
				return Random.Range(480f, 900f);
			default:
				return Random.Range(300f, 600f);
			}
		}

		public static void Start(NetGame ng, bool fresh)
		{
			queue.Clear();
			crates.Clear();
			Dictionary<Harvest.Kind, List<int>> dictionary = new Dictionary<Harvest.Kind, List<int>>();
			foreach (Harvest.Node item2 in Harvest.All)
			{
				if (!dictionary.TryGetValue(item2.kind, out var value))
				{
					value = (dictionary[item2.kind] = new List<int>());
				}
				value.Add(item2.id);
			}
			HashSet<int> hashSet = new HashSet<int>();
			foreach (int item3 in ng.depleted)
			{
				hashSet.Add(item3);
			}
			foreach (KeyValuePair<Harvest.Kind, List<int>> item4 in dictionary)
			{
				int num = Mathf.RoundToInt((float)item4.Value.Count * Active(item4.Key));
				int num2 = 0;
				foreach (int item5 in item4.Value)
				{
					if (!hashSet.Contains(item5))
					{
						num2++;
					}
				}
				if (fresh)
				{
					List<int> list2 = new List<int>(item4.Value);
					while (num2 > num && list2.Count > 0)
					{
						int index = Random.Range(0, list2.Count);
						int item = list2[index];
						list2.RemoveAt(index);
						if (!hashSet.Contains(item))
						{
							ng.depleted.Add(item);
							hashSet.Add(item);
							num2--;
						}
					}
				}
				else
				{
					for (int i = num2; i < num; i++)
					{
						queue.Add(new Due
						{
							kind = item4.Key,
							at = Time.time + Random.Range(30f, Delay(item4.Key))
						});
					}
				}
			}
			foreach (int searchedCrate in ng.searchedCrates)
			{
				crates[searchedCrate] = Time.time + Random.Range(120f, 900f);
			}
		}

		public static void Depleted(Harvest.Node n)
		{
			queue.Add(new Due
			{
				kind = n.kind,
				at = Time.time + Delay(n.kind)
			});
		}

		public static void CrateEmptied(int index)
		{
			crates[index] = Time.time + Random.Range(720f, 1500f);
		}

		private static bool NearPlayer(Vector3 p, float r)
		{
			GameManager i = GameManager.I;
			if (i == null)
			{
				return false;
			}
			foreach (PlayerController player in i.Players)
			{
				if (player != null && (player.transform.position - p).sqrMagnitude < r * r)
				{
					return true;
				}
			}
			return false;
		}

		public static void Tick(NetGame ng)
		{
			tickT -= Time.deltaTime;
			if (tickT > 0f)
			{
				return;
			}
			tickT = 5f;
			for (int num = queue.Count - 1; num >= 0; num--)
			{
				Due value = queue[num];
				if (!(Time.time < value.at))
				{
					List<int> list = new List<int>();
					foreach (int item in ng.depleted)
					{
						Harvest.Node node = Harvest.Get(item);
						if (node != null && node.kind == value.kind && !NearPlayer(node.pos, Harvest.Pickable(value.kind) ? 25f : 45f))
						{
							list.Add(item);
						}
					}
					if (list.Count == 0)
					{
						value.at = Time.time + 60f;
						queue[num] = value;
					}
					else
					{
						ng.depleted.Remove(list[Random.Range(0, list.Count)]);
						queue.RemoveAt(num);
					}
				}
			}
			if (crates.Count == 0)
			{
				return;
			}
			GameManager i = GameManager.I;
			List<int> list2 = new List<int>();
			foreach (KeyValuePair<int, float> crate in crates)
			{
				if (!(Time.time < crate.Value) && !(i == null) && crate.Key < i.crates.Count && (!(i.crates[crate.Key] != null) || !NearPlayer(i.crates[crate.Key].transform.position, 35f)))
				{
					ng.RefillCrate(crate.Key);
					list2.Add(crate.Key);
				}
			}
			foreach (int item2 in list2)
			{
				crates.Remove(item2);
			}
		}
	}
}
