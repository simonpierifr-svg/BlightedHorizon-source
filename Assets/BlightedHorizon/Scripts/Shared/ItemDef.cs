using UnityEngine;

namespace BlightedHorizon
{
	public class ItemDef
	{
		public string id;

		public string name;

		public string desc;

		public ItemKind kind;

		public int stack = 1;

		public float maxCondition;

		public float damage;

		public float range = 2.3f;

		public float cooldown = 0.8f;

		public float woodPower;

		public float stonePower;

		public float noise = 8f;

		public string model;

		public float hunger;

		public float thirst;

		public float heal;

		public float infection;

		public string ammo;

		public int mag = 12;

		public int pellets = 1;

		public bool auto;

		public float projectile;

		public float spread = 0.004f;

		public float reload = 1.8f;

		public float recoil = 2.2f;

		public Color tint = Color.white;

		public int wearSlot = -1;

		public float armor;

		public float biteProtect;

		public float warmth;

		public float toxic;

		public float light;

		public bool incendiary;

		public float blastRadius;

		public float fireRadius;

		public string[] altAmmo;
	}
}
