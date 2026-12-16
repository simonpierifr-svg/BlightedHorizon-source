using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	[CreateAssetMenu(menuName = "Rust Prototype/Recipe Definition", fileName = "Recipe_")]
	public class RecipeDefinitionSO : ScriptableObject
	{
		[Serializable]
		public struct Ingredient
		{
			public ItemDefinitionSO item;

			[Min(1f)]
			public int amount;
		}

		public ItemDefinitionSO result;

		[Min(1f)]
		public int amount = 1;

		[Min(0f)]
		public float craftTime = 5f;

		public List<Ingredient> ingredients = new List<Ingredient>();

		[Range(0f, 3f)]
		public int workbenchLevel;

		public string tab = "Divers";

		public Recipe ToRecipe()
		{
			(string, int)[] array = new (string, int)[ingredients.Count];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = ((ingredients[i].item != null) ? ingredients[i].item.id : "", ingredients[i].amount);
			}
			return new Recipe
			{
				result = ((result != null) ? result.id : ""),
				amount = amount,
				time = craftTime,
				tier = workbenchLevel,
				bench = (workbenchLevel > 0),
				tab = tab,
				cost = array
			};
		}
	}
}
