using UnityEngine;

namespace BlightedHorizon
{
	public static class DamageRules
	{
		public const float HeadMul = 2.2f;

		public const float LimbMul = 0.8f;

		public const float ArmorCap = 0.75f;

		public static float ZoneMul(HitZone z)
		{
			return z switch
			{
				HitZone.Limb => 0.8f, 
				HitZone.Head => 2.2f, 
				_ => 1f, 
			};
		}

		public static HitZone ZoneAt(float heightAboveFeet, float height = 1.8f)
		{
			float num = heightAboveFeet / Mathf.Max(0.5f, height);
			if (!(num >= 0.83f))
			{
				if (!(num < 0.45f))
				{
					return HitZone.Body;
				}
				return HitZone.Limb;
			}
			return HitZone.Head;
		}

		public static float Final(float baseDamage, HitZone zone, float armor)
		{
			return Mathf.Max(0f, baseDamage) * ZoneMul(zone) * (1f - Mathf.Clamp(armor, 0f, 0.75f));
		}

		public static float MaxBase(ItemDef weapon)
		{
			if (weapon == null)
			{
				return 10f;
			}
			float num = Mathf.Max(1, weapon.pellets);
			return Mathf.Max(weapon.damage, 5f) * num * ((weapon.kind == ItemKind.Melee || weapon.kind == ItemKind.Tool) ? 1.6f : 1.1f);
		}

		public static float MaxRange(ItemDef weapon)
		{
			if (weapon == null)
			{
				return 3f;
			}
			if (weapon.kind != ItemKind.Gun)
			{
				if (weapon.kind != ItemKind.Throwable)
				{
					return weapon.range + 1.5f;
				}
				return 60f;
			}
			return 400f;
		}

		public static float MinInterval(ItemDef weapon)
		{
			if (weapon != null)
			{
				return Mathf.Max(0.05f, weapon.cooldown * 0.6f);
			}
			return 0.25f;
		}

		public static float Validate(ItemDef weapon, float claimed, float distance, float sinceLast)
		{
			if (distance > MaxRange(weapon) || sinceLast < MinInterval(weapon) || claimed <= 0f)
			{
				return -1f;
			}
			return Mathf.Min(claimed, MaxBase(weapon));
		}
	}
}
