using UnityEngine;

namespace BlightedHorizon
{
	[CreateAssetMenu(menuName = "Rust Prototype/Item Definition", fileName = "Item_")]
	public class ItemDefinitionSO : ScriptableObject
	{
		public string id;

		public string displayName;

		[TextArea]
		public string description;

		public Sprite icon;

		public ItemKind category;

		[Min(1f)]
		public int maxStack = 1;

		[Tooltip("0 = pas d'usure")]
		public float maxDurability;

		[Header("Nourriture / soins")]
		public float hunger;

		public float thirst;

		public float heal;

		[Header("Combat")]
		public float damage;

		public float range = 2.3f;

		public float cooldown = 0.8f;

		[Header("Protection (vêtements)")]
		[Range(-1f, 4f)]
		public int wearSlot = -1;

		[Range(0f, 1f)]
		public float protection;

		[Range(0f, 1f)]
		public float warmth;

		[Header("Prefabs")]
		public GameObject worldPrefab;

		public GameObject heldPrefab;

		public void ApplyTo(ItemDef d)
		{
			if (d != null)
			{
				if (!string.IsNullOrEmpty(displayName))
				{
					d.name = displayName;
				}
				if (!string.IsNullOrEmpty(description))
				{
					d.desc = description;
				}
				d.kind = category;
				d.stack = Mathf.Max(1, maxStack);
				d.maxCondition = maxDurability;
				d.hunger = hunger;
				d.thirst = thirst;
				d.heal = heal;
				d.damage = damage;
				d.range = range;
				d.cooldown = cooldown;
				d.wearSlot = wearSlot;
				d.armor = protection;
				d.warmth = warmth;
			}
		}

		public void CopyFrom(ItemDef d)
		{
			id = d.id;
			displayName = d.name;
			description = d.desc;
			category = d.kind;
			maxStack = d.stack;
			maxDurability = d.maxCondition;
			hunger = d.hunger;
			thirst = d.thirst;
			heal = d.heal;
			damage = d.damage;
			range = d.range;
			cooldown = d.cooldown;
			wearSlot = d.wearSlot;
			protection = d.armor;
			warmth = d.warmth;
		}
	}
}
