using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	[CreateAssetMenu(menuName = "Rust Prototype/Game Data", fileName = "GameData")]
	public class GameDataSO : ScriptableObject
	{
		public List<ItemDefinitionSO> items = new List<ItemDefinitionSO>();

		public List<RecipeDefinitionSO> recipes = new List<RecipeDefinitionSO>();

		public List<LootTableSO> lootTables = new List<LootTableSO>();

		public List<BuildingTierSO> buildingTiers = new List<BuildingTierSO>();

		public LootTableSO Loot(string id)
		{
			return lootTables.Find((LootTableSO t) => t != null && t.tableId == id);
		}
	}
}
