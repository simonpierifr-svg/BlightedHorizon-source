using Unity.Netcode;
using UnityEngine;

namespace BlightedHorizon
{
	public static class Raid
	{
		public const float CupboardRadius = 30f;

		public const string Denied = "Armoire à outils d'un autre survivant : construction interdite ici";

		public static string LocalName => NetBoot.PlayerName((NetworkManager.Singleton != null) ? NetworkManager.Singleton.LocalClientId : 0);

		public static float Mul(DmgKind k, int tier)
		{
			return BuildingRules.DamageMul(k, tier);
		}

		public static int DeployableTier(string kind)
		{
			switch (kind)
			{
			case "porte_metal":
			case "grand_coffre":
			case "armoire_outils":
				return 3;
			case "sacs_sable":
			case "fourneau":
				return 2;
			case "porte_bois":
			case "etabli_2":
			case "etabli_3":
			case "coffre":
			case "etabli":
			case "barricade_piques":
				return 1;
			default:
				return 1;
			}
		}

		public static Deployable CupboardAt(Vector3 pos)
		{
			Deployable result = null;
			float num = 30f;
			foreach (Deployable item in Deployable.All)
			{
				if (!(item == null) && !(item.Kind != "armoire_outils"))
				{
					float num2 = Vector3.Distance(item.transform.position, pos);
					if (num2 < num)
					{
						num = num2;
						result = item;
					}
				}
			}
			return result;
		}

		public static bool CanBuild(Vector3 pos, string who)
		{
			Deployable deployable = CupboardAt(pos);
			if (!(deployable == null))
			{
				return deployable.IsAuthorized(who);
			}
			return true;
		}
	}
}
