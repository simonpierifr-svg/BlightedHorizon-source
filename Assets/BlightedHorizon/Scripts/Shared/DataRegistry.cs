using UnityEngine;

namespace BlightedHorizon
{
	public static class DataRegistry
	{
		private static bool done;

		public static GameDataSO Data { get; private set; }

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		public static void Load()
		{
			done = false;
			Apply(Resources.Load<GameDataSO>("RustPrototype/GameData"));
		}

		public static void Apply(GameDataSO data)
		{
			if (done || data == null)
			{
				return;
			}
			done = true;
			Data = data;
			foreach (ItemDefinitionSO item in data.items)
			{
				if (item != null && !string.IsNullOrEmpty(item.id))
				{
					item.ApplyTo(Items.Get(item.id) ?? Items.Define(item.id));
				}
			}
			if (data.recipes.Count > 0)
			{
				Crafting.All.Clear();
				foreach (RecipeDefinitionSO recipe in data.recipes)
				{
					if (recipe != null && recipe.result != null)
					{
						Crafting.All.Add(recipe.ToRecipe());
					}
				}
			}
			foreach (BuildingTierSO buildingTier in data.buildingTiers)
			{
				if (buildingTier != null)
				{
					buildingTier.ApplyTo();
				}
			}
		}
	}
}
