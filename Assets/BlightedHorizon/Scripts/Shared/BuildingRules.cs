using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	public static class BuildingRules
	{
		public const int Twig = 0;

		public const int Wood = 1;

		public const int Stone = 2;

		public const int Metal = 3;

		public const int Hqm = 4;

		public const int Count = 5;

		public static string[] Names = new string[5] { "Paille", "Bois", "Pierre", "Métal", "Métal renforcé" };

		public static float[] Health = new float[5] { 25f, 250f, 500f, 1000f, 2000f };

		public static (string id, int n)[] UpgradeCost = new (string, int)[5]
		{
			("bois", 25),
			("bois", 100),
			("pierre", 150),
			("metal", 100),
			("metal_raffine", 13)
		};

		public static float[][] Mul = new float[4][]
		{
			new float[5] { 1f, 0.1f, 0.008f, 0f, 0f },
			new float[5] { 0.4f, 0.02f, 0f, 0f, 0f },
			new float[5] { 1.5f, 1f, 0.75f, 0.4f, 0.25f },
			new float[5] { 1f, 0.6f, 0f, 0f, 0f }
		};

		public static float[] Resist = new float[5] { 1f, 0.8f, 0.3f, 0.12f, 0.06f };

		public static float[] DecayHours = new float[5] { 1f, 3f, 5f, 8f, 12f };

		public static float UpkeepRate = 0.1f;

		public static int Clamp(int tier)
		{
			return Mathf.Clamp(tier, 0, 4);
		}

		public static float DamageMul(DmgKind k, int tier)
		{
			return Mul[Mathf.Clamp((int)k, 0, Mul.Length - 1)][Clamp(tier)];
		}

		public static bool CanUpgrade(int from, int to)
		{
			if (to > from)
			{
				return to < 5;
			}
			return false;
		}

		public static float ApplyDamage(float health, float amount, DmgKind k, int tier)
		{
			return Mathf.Max(0f, health - amount * DamageMul(k, tier));
		}

		public static Dictionary<string, float> Upkeep(IEnumerable<int> tiers, float hours)
		{
			Dictionary<string, float> dictionary = new Dictionary<string, float>();
			foreach (int tier in tiers)
			{
				(string, int) tuple = UpgradeCost[Clamp(tier)];
				dictionary.TryGetValue(tuple.Item1, out var value);
				dictionary[tuple.Item1] = value + (float)tuple.Item2 * UpkeepRate * hours;
			}
			return dictionary;
		}

		public static bool PayUpkeep(Inventory cupboard, Dictionary<string, float> cost, Dictionary<string, float> debt)
		{
			Dictionary<string, int> dictionary = new Dictionary<string, int>();
			foreach (KeyValuePair<string, float> item in cost)
			{
				debt.TryGetValue(item.Key, out var value);
				value += item.Value;
				int num = Mathf.FloorToInt(value);
				if (num > 0)
				{
					dictionary[item.Key] = num;
				}
			}
			if (!Items.Creative)
			{
				foreach (KeyValuePair<string, int> item2 in dictionary)
				{
					if (cupboard.Count(item2.Key) < item2.Value)
					{
						return false;
					}
				}
			}
			foreach (KeyValuePair<string, float> item3 in cost)
			{
				debt.TryGetValue(item3.Key, out var value2);
				debt[item3.Key] = value2 + item3.Value;
			}
			foreach (KeyValuePair<string, int> item4 in dictionary)
			{
				cupboard.Remove(item4.Key, item4.Value);
				debt[item4.Key] -= item4.Value;
			}
			return true;
		}

		public static float Decay(int tier, float hours)
		{
			return Health[Clamp(tier)] / DecayHours[Clamp(tier)] * hours;
		}
	}
}
