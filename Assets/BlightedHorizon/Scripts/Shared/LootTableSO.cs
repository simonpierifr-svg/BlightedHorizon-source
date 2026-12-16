using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	[CreateAssetMenu(menuName = "Rust Prototype/Loot Table", fileName = "Loot_")]
	public class LootTableSO : ScriptableObject
	{
		[Serializable]
		public struct Entry
		{
			public ItemDefinitionSO item;

			[Min(0f)]
			public float weight;

			[Min(1f)]
			public int min;

			[Min(1f)]
			public int max;
		}

		public string tableId;

		[Min(0f)]
		public int rollsMin = 1;

		[Min(0f)]
		public int rollsMax = 3;

		public List<Entry> entries = new List<Entry>();

		public List<ItemStack> Roll(System.Random rng)
		{
			List<ItemStack> list = new List<ItemStack>();
			float num = 0f;
			foreach (Entry entry in entries)
			{
				if (entry.item != null)
				{
					num += entry.weight;
				}
			}
			if (num <= 0f)
			{
				return list;
			}
			int num2 = rng.Next(rollsMin, rollsMax + 1);
			for (int i = 0; i < num2; i++)
			{
				float num3 = (float)rng.NextDouble() * num;
				foreach (Entry entry2 in entries)
				{
					if (entry2.item == null)
					{
						continue;
					}
					num3 -= entry2.weight;
					if (!(num3 > 0f))
					{
						int amount = rng.Next(entry2.min, Mathf.Max(entry2.min, entry2.max) + 1);
						ItemStack item = ItemStack.Of(entry2.item.id, amount);
						if (item.Def != null && item.Def.maxCondition > 0f)
						{
							item.condition = item.Def.maxCondition * (0.3f + 0.7f * (float)rng.NextDouble());
						}
						list.Add(item);
						break;
					}
				}
			}
			return list;
		}
	}
}
