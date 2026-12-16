using System.Collections.Generic;

namespace BlightedHorizon
{
	public static class Research
	{
		public const string Table = "table_recherche";

		public const string Scrap = "ferraille";

		public static int Cost(Recipe r)
		{
			if (r != null)
			{
				if (r.tier < 3)
				{
					if (r.tier != 2)
					{
						return 75;
					}
					return 125;
				}
				return 250;
			}
			return 0;
		}

		public static Recipe RecipeFor(string id)
		{
			return Crafting.All.Find((Recipe x) => x.result == id);
		}

		public static string Check(Inventory inv, int slot, ICollection<string> known)
		{
			if (slot < 0 || slot >= inv.slots.Length || inv.slots[slot].IsEmpty)
			{
				return "Prends en main l'objet à étudier";
			}
			Recipe recipe = RecipeFor(inv.slots[slot].id);
			if (recipe == null)
			{
				return "Cet objet ne se fabrique pas";
			}
			if (!CraftRules.NeedsBlueprint(recipe))
			{
				return "Plan déjà connu de tous (pas besoin de recherche)";
			}
			if (known != null && known.Contains(recipe.result))
			{
				return "Plan déjà appris";
			}
			if (inv.Count("ferraille") < Cost(recipe))
			{
				return "Il faut " + Cost(recipe) + " ferraille";
			}
			return null;
		}

		public static string Apply(Inventory inv, int slot, ICollection<string> known)
		{
			string text = Check(inv, slot, known);
			if (text != null)
			{
				return text;
			}
			Recipe recipe = RecipeFor(inv.slots[slot].id);
			inv.Remove("ferraille", Cost(recipe));
			InventoryOps.ConsumeOne(inv, slot);
			known.Add(recipe.result);
			return null;
		}
	}
}
