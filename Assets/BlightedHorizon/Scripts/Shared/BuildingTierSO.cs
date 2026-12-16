using UnityEngine;

namespace BlightedHorizon
{
	[CreateAssetMenu(menuName = "Rust Prototype/Building Tier", fileName = "Tier_")]
	public class BuildingTierSO : ScriptableObject
	{
		[Range(0f, 4f)]
		public int tier;

		public string displayName;

		public ItemDefinitionSO upgradeItem;

		[Min(0f)]
		public int upgradeAmount;

		[Min(1f)]
		public float maxHealth = 100f;

		[Header("Multiplicateurs de dégâts (0 = immunisé)")]
		public float melee = 1f;

		[Header("Multiplicateurs de dégâts (0 = immunisé)")]
		public float bullet = 1f;

		[Header("Multiplicateurs de dégâts (0 = immunisé)")]
		public float explosive = 1f;

		[Header("Multiplicateurs de dégâts (0 = immunisé)")]
		public float fire = 1f;

		[Min(0f)]
		public float genericResist = 1f;

		[Min(0.1f)]
		public float decayHours = 3f;

		public void ApplyTo()
		{
			int num = BuildingRules.Clamp(tier);
			if (!string.IsNullOrEmpty(displayName))
			{
				BuildingRules.Names[num] = displayName;
			}
			BuildingRules.Health[num] = maxHealth;
			BuildingRules.Resist[num] = genericResist;
			BuildingRules.DecayHours[num] = decayHours;
			if (upgradeItem != null)
			{
				BuildingRules.UpgradeCost[num] = (id: upgradeItem.id, n: upgradeAmount);
			}
			BuildingRules.Mul[0][num] = melee;
			BuildingRules.Mul[1][num] = bullet;
			BuildingRules.Mul[2][num] = explosive;
			BuildingRules.Mul[3][num] = fire;
		}
	}
}
