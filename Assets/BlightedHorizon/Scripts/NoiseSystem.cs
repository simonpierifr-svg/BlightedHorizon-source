using UnityEngine;

namespace BlightedHorizon
{
	public static class NoiseSystem
	{
		public static float LastRadius;

		public static Vector3 LastPosition;

		public const float InfectedHearing = 0.55f;

		public const float SoldierHearing = 0.85f;

		public const float AnimalHearing = 0.85f;

		public static void Emit(Vector3 pos, float radius, bool footstep = false)
		{
			LastRadius = Mathf.Max(LastRadius, radius);
			if (radius >= 4f)
			{
				NoiseRing.Show(pos, radius);
			}
			if (GameManager.IsServer)
			{
				EmitOnServer(pos, radius, footstep);
			}
			else if (NetGame.I != null && radius >= 2f)
			{
				NetGame.I.NoiseRpc(pos, radius, footstep);
			}
		}

		public static void EmitOnServer(Vector3 pos, float radius, bool footstep, bool fromSoldier = false)
		{
			if (Weather.I != null)
			{
				radius *= Weather.I.NoiseFactor;
			}
			if (radius >= 6f)
			{
				LastPosition = pos;
			}
			foreach (Infected item in Infected.All)
			{
				item.Hear(pos, radius * 0.55f);
			}
			if (!fromSoldier)
			{
				foreach (Soldier item2 in Soldier.All)
				{
					if (item2 != null)
					{
						item2.Hear(pos, radius * 0.85f);
					}
				}
			}
			foreach (Animal item3 in Animal.All)
			{
				if (item3 != null)
				{
					item3.Hear(pos, radius * 0.85f);
				}
			}
		}
	}
}
