using System;
using UnityEngine;

namespace BlightedHorizon
{
	[Serializable]
	public struct ItemStack
	{
		public string id;

		public int amount;

		public float condition;

		public bool IsEmpty
		{
			get
			{
				if (!string.IsNullOrEmpty(id))
				{
					return amount <= 0;
				}
				return true;
			}
		}

		public ItemDef Def => Items.Get(id);

		public static ItemStack Of(string id, int amount)
		{
			ItemDef itemDef = Items.Get(id);
			return new ItemStack
			{
				id = id,
				amount = amount,
				condition = (itemDef?.maxCondition ?? 0f)
			};
		}

		public override string ToString()
		{
			if (!IsEmpty)
			{
				return id + ":" + amount + ":" + Mathf.RoundToInt(condition);
			}
			return "";
		}

		public static ItemStack Parse(string s)
		{
			string[] array = s.Split(':');
			if (array.Length < 2)
			{
				return default;
			}
			return new ItemStack
			{
				id = array[0],
				amount = int.Parse(array[1]),
				condition = ((array.Length > 2) ? float.Parse(array[2]) : 0f)
			};
		}
	}
}
