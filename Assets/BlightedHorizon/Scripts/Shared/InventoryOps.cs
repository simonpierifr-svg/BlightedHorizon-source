using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	public static class InventoryOps
	{
		public static bool Split(Inventory inv, int slot, int amount, int to = -1)
		{
			if (slot < 0 || slot >= inv.slots.Length)
			{
				return false;
			}
			ItemStack itemStack = inv.slots[slot];
			if (itemStack.IsEmpty || amount <= 0 || amount >= itemStack.amount)
			{
				return false;
			}
			if (to < 0)
			{
				for (int i = 0; i < inv.addLimit; i++)
				{
					if (inv.slots[i].IsEmpty)
					{
						to = i;
						break;
					}
				}
			}
			if (to < 0 || to >= inv.slots.Length || to == slot || !inv.slots[to].IsEmpty)
			{
				return false;
			}
			ItemStack itemStack2 = itemStack;
			itemStack2.amount = amount;
			if (!inv.Accepts(to, itemStack2))
			{
				return false;
			}
			itemStack.amount -= amount;
			inv.slots[slot] = itemStack;
			inv.slots[to] = itemStack2;
			inv.Notify();
			return true;
		}

		public static ItemStack Take(Inventory inv, int slot, int amount = -1)
		{
			if (slot < 0 || slot >= inv.slots.Length)
			{
				return default;
			}
			ItemStack itemStack = inv.slots[slot];
			if (itemStack.IsEmpty)
			{
				return default;
			}
			int num = ((amount <= 0 || amount >= itemStack.amount) ? itemStack.amount : amount);
			ItemStack result = itemStack;
			result.amount = num;
			itemStack.amount -= num;
			inv.slots[slot] = ((itemStack.amount > 0) ? itemStack : default(ItemStack));
			inv.Notify();
			return result;
		}

		/// Prend un seul objet « id », d'abord dans la case demandée (celle de la main), sinon dans la dernière qui en a. Garde son état.
		public static ItemStack TakeOne(Inventory inv, string id, int slot = -1)
		{
			if (slot < 0 || slot >= inv.addLimit || inv.slots[slot].IsEmpty || inv.slots[slot].id != id)
			{
				slot = inv.addLimit - 1;
				while (slot >= 0 && (inv.slots[slot].IsEmpty || inv.slots[slot].id != id))
				{
					slot--;
				}
			}
			return Take(inv, slot, 1);
		}

		public static int Transfer(Inventory src, int slot, Inventory dst, int amount = -1)
		{
			if (slot < 0 || slot >= src.slots.Length || src.slots[slot].IsEmpty)
			{
				return 0;
			}
			ItemStack itemStack = src.slots[slot];
			int num = ((amount <= 0 || amount > itemStack.amount) ? itemStack.amount : amount);
			ItemStack st = itemStack;
			st.amount = num;
			int num2 = dst.Add(st);
			int num3 = num - num2;
			if (num3 <= 0)
			{
				return 0;
			}
			itemStack.amount -= num3;
			src.slots[slot] = ((itemStack.amount > 0) ? itemStack : default(ItemStack));
			src.Notify();
			return num3;
		}

		/// Change jusqu'à n objets « from » en « to » ; ce qui ne tient pas reste tel quel. Renvoie le nombre changé.
		public static int Convert(Inventory inv, string from, string to, int n)
		{
			n = Mathf.Min(n, inv.Count(from));
			if (n <= 0 || !inv.Remove(from, n))
			{
				return 0;
			}
			int left = inv.Add(to, n);
			if (left > 0 && !Items.Creative)
			{
				inv.Add(from, left);
			}
			return n - left;
		}

		/// Contenu à enregistrer : l'inventaire plus ce qui appartient au joueur sans y être (file de fabrication, chargeurs). Le trop-plein va dans rest.
		public static string SerializeWith(Inventory inv, IEnumerable<ItemStack> extras, List<ItemStack> rest)
		{
			Inventory copy = new Inventory(inv.slots.Length)
			{
				addLimit = inv.addLimit
			};
			for (int i = 0; i < inv.slots.Length; i++)
			{
				copy.slots[i] = inv.slots[i];
			}
			foreach (ItemStack extra in extras)
			{
				ItemStack st = extra;
				st.amount = copy.Add(st);
				if (st.amount > 0)
				{
					rest.Add(st);
				}
			}
			return copy.Serialize();
		}

		public static bool Wear(Inventory inv, int slot, float amount)
		{
			if (slot < 0 || slot >= inv.slots.Length)
			{
				return false;
			}
			ItemStack itemStack = inv.slots[slot];
			ItemDef def = itemStack.Def;
			if (def == null || def.maxCondition <= 0f)
			{
				return false;
			}
			itemStack.condition -= amount;
			bool flag = itemStack.condition <= 0f;
			inv.slots[slot] = (flag ? default(ItemStack) : itemStack);
			inv.Notify();
			return flag;
		}

		public static bool ConsumeOne(Inventory inv, int slot)
		{
			if (slot < 0 || slot >= inv.slots.Length || inv.slots[slot].IsEmpty)
			{
				return false;
			}
			ItemStack itemStack = inv.slots[slot];
			itemStack.amount--;
			inv.slots[slot] = ((itemStack.amount > 0) ? itemStack : default(ItemStack));
			inv.Notify();
			return true;
		}
	}
}
