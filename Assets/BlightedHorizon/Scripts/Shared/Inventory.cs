using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BlightedHorizon
{
	public class Inventory
	{
		public readonly ItemStack[] slots;

		public int addLimit;

		public Func<int, ItemStack, bool> canHold;

		public event Action Changed;

		public Inventory(int size)
		{
			slots = new ItemStack[size];
			addLimit = size;
		}

		private bool Fits(int i, ItemStack st)
		{
			if (!st.IsEmpty && canHold != null)
			{
				return canHold(i, st);
			}
			return true;
		}

		public void Notify()
		{
			Changed?.Invoke();
		}

		public int Count(string id)
		{
			if (Items.Creative)
			{
				return 9999;
			}
			int num = 0;
			for (int i = 0; i < addLimit; i++)
			{
				ItemStack itemStack = slots[i];
				if (!itemStack.IsEmpty && itemStack.id == id)
				{
					num += itemStack.amount;
				}
			}
			return num;
		}

		public int Add(ItemStack st, int preferFrom = 0)
		{
			ItemDef def = st.Def;
			if (def == null || st.amount <= 0)
			{
				return 0;
			}
			int num = st.amount;
			for (int i = 0; i < addLimit; i++)
			{
				if (num <= 0)
				{
					break;
				}
				if (!slots[i].IsEmpty && slots[i].id == st.id && def.stack > 1)
				{
					int num2 = Mathf.Clamp(def.stack - slots[i].amount, 0, num);
					slots[i].amount += num2;
					num -= num2;
				}
			}
			for (int j = 0; j < 2; j++)
			{
				if (num <= 0)
				{
					break;
				}
				for (int k = ((j == 0) ? preferFrom : 0); k < ((j == 0) ? addLimit : preferFrom); k++)
				{
					if (num <= 0)
					{
						break;
					}
					if (slots[k].IsEmpty)
					{
						int num3 = Mathf.Min(def.stack, num);
						slots[k] = new ItemStack
						{
							id = st.id,
							amount = num3,
							condition = st.condition
						};
						num -= num3;
					}
				}
			}
			Notify();
			return num;
		}

		public int Add(string id, int amount, int preferFrom = 0)
		{
			return Add(ItemStack.Of(id, amount), preferFrom);
		}

		public bool Remove(string id, int amount)
		{
			if (Items.Creative)
			{
				return true;
			}
			if (Count(id) < amount)
			{
				return false;
			}
			int num = addLimit - 1;
			while (num >= 0 && amount > 0)
			{
				if (!slots[num].IsEmpty && slots[num].id == id)
				{
					int num2 = Mathf.Min(slots[num].amount, amount);
					slots[num].amount -= num2;
					amount -= num2;
					if (slots[num].amount <= 0)
					{
						slots[num] = default;
					}
				}
				num--;
			}
			Notify();
			return true;
		}

		public bool Move(int from, int to)
		{
			if (from == to || from < 0 || to < 0 || from >= slots.Length || to >= slots.Length)
			{
				return false;
			}
			ItemStack itemStack = slots[from];
			ItemStack itemStack2 = slots[to];
			if (itemStack.IsEmpty)
			{
				return false;
			}
			if (!Fits(to, itemStack) || !Fits(from, itemStack2))
			{
				return false;
			}
			if (!itemStack.IsEmpty && !itemStack2.IsEmpty && itemStack.id == itemStack2.id && itemStack.Def != null && itemStack.Def.stack > 1)
			{
				int num = Mathf.Clamp(itemStack.Def.stack - itemStack2.amount, 0, itemStack.amount);
				itemStack2.amount += num;
				itemStack.amount -= num;
				slots[to] = itemStack2;
				slots[from] = ((itemStack.amount > 0) ? itemStack : default(ItemStack));
			}
			else
			{
				slots[from] = itemStack2;
				slots[to] = itemStack;
			}
			Notify();
			return true;
		}

		public bool Accepts(int i, ItemStack st)
		{
			if (i >= 0 && i < slots.Length)
			{
				return Fits(i, st);
			}
			return false;
		}

		public string Serialize()
		{
			StringBuilder stringBuilder = new StringBuilder();
			for (int i = 0; i < slots.Length; i++)
			{
				if (!slots[i].IsEmpty)
				{
					stringBuilder.Append(i).Append('=').Append(slots[i])
						.Append(';');
				}
			}
			return stringBuilder.ToString();
		}

		public void Deserialize(string s)
		{
			for (int i = 0; i < slots.Length; i++)
			{
				slots[i] = default;
			}
			if (!string.IsNullOrEmpty(s))
			{
				string[] array = s.Split(';');
				foreach (string text in array)
				{
					if (text.Length == 0)
					{
						continue;
					}
					int num = text.IndexOf('=');
					if (num >= 0)
					{
						int num2 = int.Parse(text.Substring(0, num));
						if (num2 >= 0 && num2 < slots.Length)
						{
							slots[num2] = ItemStack.Parse(text.Substring(num + 1));
						}
					}
				}
			}
			Notify();
		}

		public static List<ItemStack> ParseList(string s)
		{
			List<ItemStack> list = new List<ItemStack>();
			if (string.IsNullOrEmpty(s))
			{
				return list;
			}
			string[] array = s.Split(';');
			foreach (string text in array)
			{
				if (text.Length != 0)
				{
					int num = text.IndexOf('=');
					ItemStack item = ItemStack.Parse((num >= 0) ? text.Substring(num + 1) : text);
					if (!item.IsEmpty)
					{
						list.Add(item);
					}
				}
			}
			return list;
		}
	}
}
