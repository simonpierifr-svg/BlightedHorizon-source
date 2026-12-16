using System.Collections.Generic;

namespace BlightedHorizon
{
	public static class CraftRules
	{
		public static bool NeedsBlueprint(Recipe r)
		{
			if (r != null)
			{
				return r.tier >= 2;
			}
			return false;
		}

		public static string Check(Inventory inv, Recipe r, int benchLevel, ICollection<string> blueprints, int times = 1)
		{
			if (r == null || r.cost == null)
			{
				return "Recette inconnue";
			}
			if (times < 1 || times > 100)
			{
				return "Quantité invalide";
			}
			if (r.tier > benchLevel)
			{
				if (r.tier != 1)
				{
					if (r.tier != 2)
					{
						return "Il faut être près d'un atelier avancé (niveau 3)";
					}
					return "Il faut être près d'un atelier (établi niveau 2)";
				}
				return "Il faut être près d'un établi";
			}
			if (NeedsBlueprint(r) && !Items.Creative && (blueprints == null || !blueprints.Contains(r.result)))
			{
				return "Plan à rechercher d'abord (table de recherche)";
			}
			(string, int)[] cost = r.cost;
			for (int i = 0; i < cost.Length; i++)
			{
				(string, int) tuple = cost[i];
				if (inv.Count(tuple.Item1) < tuple.Item2 * times)
				{
					return "Ressources insuffisantes";
				}
			}
			return null;
		}

		public static void Pay(Inventory inv, Recipe r, int times = 1)
		{
			(string, int)[] cost = r.cost;
			for (int i = 0; i < cost.Length; i++)
			{
				(string, int) tuple = cost[i];
				inv.Remove(tuple.Item1, tuple.Item2 * times);
			}
		}

		public static int Refund(Inventory inv, Recipe r)
		{
			int num = 0;
			(string, int)[] cost = r.cost;
			for (int i = 0; i < cost.Length; i++)
			{
				(string, int) tuple = cost[i];
				num += inv.Add(tuple.Item1, tuple.Item2);
			}
			return num;
		}

		public static int IndexOf(Recipe r)
		{
			return Crafting.All.IndexOf(r);
		}

		public static Recipe At(int i)
		{
			if (i < 0 || i >= Crafting.All.Count)
			{
				return null;
			}
			return Crafting.All[i];
		}
	}
}
