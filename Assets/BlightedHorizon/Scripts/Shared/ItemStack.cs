using System;
using System.Globalization;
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
				// un objet presque cassé ne doit pas passer à 0 : pour un objet posé, 0 veut dire neuf
				return id + ":" + amount + ":" + ((condition > 0f) ? Mathf.Max(1, Mathf.RoundToInt(condition)) : 0);
			}
			return "";
		}

		public static ItemStack Parse(string s)
		{
			string[] array = s.Split(':');
			if (array.Length < 2 || !int.TryParse(array[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var n))
			{
				return default;
			}
			float etat = 0f;
			if (array.Length > 2)
			{
				float.TryParse(array[2], NumberStyles.Float, CultureInfo.InvariantCulture, out etat);
			}
			else
			{
				// très vieille écriture, sans l'usure : l'objet est rendu neuf plutôt que cassé
				etat = Items.Get(array[0])?.maxCondition ?? 0f;
			}
			return new ItemStack
			{
				id = array[0],
				amount = n,
				condition = etat
			};
		}
	}
}
