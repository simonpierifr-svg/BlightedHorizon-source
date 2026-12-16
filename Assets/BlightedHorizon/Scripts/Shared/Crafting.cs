using System.Collections.Generic;

namespace BlightedHorizon
{
	public static class Crafting
	{
		public static readonly string[] Tabs;

		public static readonly List<Recipe> All;

		private static void R(string tab, string result, int amount, float time, bool bench, params (string, int)[] cost)
		{
			All.Add(new Recipe
			{
				tab = tab,
				result = result,
				amount = amount,
				time = time,
				bench = bench,
				tier = (bench ? 1 : 0),
				cost = cost
			});
		}

		static Crafting()
		{
			Tabs = new string[6] { "Outils", "Armes", "Vêtements", "Construction", "Soins", "Divers" };
			All = new List<Recipe>();
			R("Outils", "caillou", 1, 1f, false, ("pierre", 10));
			R("Outils", "plan", 1, 2f, false, ("bois", 20));
			R("Outils", "marteau", 1, 3f, false, ("bois", 50));
			R("Outils", "hachette", 1, 10f, false, ("bois", 100), ("metal", 40));
			R("Outils", "pioche", 1, 10f, false, ("bois", 100), ("metal", 60));
			R("Armes", "lance", 1, 4f, false, ("bois", 60));
			R("Armes", "pied_de_biche", 1, 8f, true, ("metal", 80));
			R("Armes", "pistolet", 1, 20f, true, ("metal", 150), ("pieces", 6));
			R("Armes", "balles", 4, 4f, true, ("metal", 10), ("poudre", 4));
			R("Armes", "batte", 1, 4f, false, ("bois", 80));
			R("Armes", "arc", 1, 8f, false, ("bois", 150), ("tissu", 20));
			R("Armes", "fleche", 6, 4f, false, ("bois", 25), ("pierre", 10));
			R("Armes", "machette", 1, 10f, true, ("metal", 70), ("tissu", 5));
			R("Armes", "masse", 1, 12f, true, ("metal", 110), ("bois", 50));
			R("Armes", "arbalete", 1, 18f, true, ("bois", 200), ("metal", 60), ("pieces", 3));
			R("Armes", "carreau", 4, 5f, true, ("bois", 15), ("metal", 8));
			R("Armes", "fusil_pompe", 1, 25f, true, ("metal", 220), ("pieces", 8), ("bois", 60));
			R("Armes", "fusil_chasse", 1, 30f, true, ("metal", 200), ("pieces", 7), ("bois", 80));
			R("Armes", "cartouches", 4, 5f, true, ("metal", 10), ("poudre", 6));
			R("Armes", "munitions_fusil", 6, 6f, true, ("metal", 15), ("poudre", 10));
			R("Construction", "feu", 1, 3f, false, ("bois", 80));
			R("Construction", "coffre", 1, 5f, false, ("bois", 120));
			R("Construction", "porte_bois", 1, 5f, false, ("bois", 150));
			R("Construction", "lit", 1, 6f, false, ("tissu", 20), ("bois", 40));
			R("Construction", "fourneau", 1, 8f, false, ("pierre", 150), ("bois", 50));
			R("Construction", "etabli", 1, 10f, false, ("bois", 200), ("ferraille", 40), ("pieces", 2));
			R("Construction", "porte_metal", 1, 12f, true, ("metal", 120));
			R("Soins", "bandage", 1, 3f, false, ("tissu", 4));
			R("Divers", "tissu", 6, 3f, false, ("peau", 1));
			R("Soins", "trousse", 1, 8f, true, ("tissu", 12), ("pieces", 1));
			Extra();
			Rust();
		}

		private static void T(string tab, string result, int amount, float time, int tier, params (string, int)[] cost)
		{
			All.Add(new Recipe
			{
				tab = tab,
				result = result,
				amount = amount,
				time = time,
				bench = (tier > 0),
				tier = tier,
				cost = cost
			});
		}

		private static void SetTier(string result, int tier)
		{
			foreach (Recipe item in All)
			{
				if (item.result == result)
				{
					item.tier = tier;
					item.bench = tier > 0;
				}
			}
		}

		private static void Extra()
		{
			T("Divers", "poudre", 5, 5f, 1, ("charbon", 10), ("soufre", 10));
			T("Divers", "carburant", 4, 4f, 0, ("graisse", 3), ("tissu", 1));
			T("Divers", "corde", 1, 3f, 0, ("tissu", 15));
			T("Outils", "canne_peche", 1, 6f, 0, ("bois", 40), ("corde", 1), ("metal", 5));
			T("Divers", "bache", 1, 5f, 0, ("tissu", 30));
			T("Divers", "kit_couture", 1, 4f, 1, ("corde", 2), ("tissu", 10));
			T("Divers", "tuyau", 1, 6f, 1, ("metal", 40));
			T("Divers", "lame", 1, 6f, 1, ("metal", 30));
			T("Divers", "tole", 1, 6f, 1, ("metal", 50));
			T("Divers", "tissu", 3, 3f, 0, ("bache", 1));
			T("Outils", "hache_pierre", 1, 6f, 0, ("bois", 200), ("pierre", 100));
			T("Outils", "pioche_pierre", 1, 6f, 0, ("bois", 200), ("pierre", 100));
			T("Outils", "torche", 1, 2f, 0, ("bois", 30), ("tissu", 5));
			T("Armes", "couteau_os", 1, 4f, 0, ("os", 20));
			T("Armes", "massue_os", 1, 5f, 0, ("os", 25), ("bois", 60));
			T("Armes", "lance_pierre", 1, 4f, 0, ("lance", 1), ("pierre", 20));
			T("Armes", "couteau", 1, 8f, 1, ("lame", 1), ("metal", 20), ("bois", 20));
			T("Armes", "epee", 1, 12f, 1, ("lame", 2), ("metal", 40));
			T("Armes", "revolver", 1, 18f, 1, ("tuyau", 1), ("pieces", 3), ("metal", 100));
			T("Armes", "fusil_artisanal", 1, 12f, 1, ("tuyau", 1), ("bois", 150), ("metal", 60));
			T("Armes", "pm", 1, 30f, 2, ("tuyau", 2), ("pieces", 6), ("metal", 200), ("metal_raffine", 10));
			T("Armes", "fusil_assaut", 1, 45f, 3, ("tuyau", 2), ("pieces", 10), ("metal_raffine", 50));
			T("Armes", "fusil_a_pompe", 1, 35f, 2, ("tuyau", 2), ("ressort", 1), ("pieces", 6), ("metal", 220), ("bois", 40));
			T("Armes", "fleche_os", 2, 3f, 0, ("bois", 20), ("os", 10));
			T("Armes", "fleche_feu", 2, 3f, 1, ("fleche", 2), ("carburant", 1));
			T("Armes", "cartouches_artisanales", 4, 4f, 1, ("poudre", 5), ("pierre", 10));
			T("Armes", "molotov", 1, 4f, 1, ("carburant", 6), ("tissu", 2));
			T("Armes", "grenade", 1, 6f, 1, ("poudre", 30), ("metal", 20), ("tissu", 1));
			T("Vêtements", "bandana", 1, 3f, 0, ("tissu", 8));
			T("Vêtements", "bonnet", 1, 3f, 0, ("tissu", 12));
			T("Vêtements", "chemise_toile", 1, 5f, 0, ("tissu", 15));
			T("Vêtements", "pantalon_toile", 1, 5f, 0, ("tissu", 15));
			T("Vêtements", "gants_toile", 1, 3f, 0, ("tissu", 10));
			T("Vêtements", "poncho_peau", 1, 6f, 0, ("peau", 6), ("corde", 1));
			T("Vêtements", "pantalon_peau", 1, 6f, 0, ("peau", 5));
			T("Vêtements", "bottes_peau", 1, 4f, 0, ("peau", 3));
			T("Vêtements", "casque_os", 1, 6f, 0, ("os", 30), ("tissu", 5));
			T("Vêtements", "plastron_bois", 1, 8f, 0, ("bois", 250), ("corde", 2));
			T("Vêtements", "jambieres_bois", 1, 7f, 0, ("bois", 180), ("corde", 1));
			T("Vêtements", "gants_cuir", 1, 5f, 1, ("peau", 3), ("kit_couture", 1));
			T("Vêtements", "veste_panneau", 1, 10f, 1, ("panneau", 3), ("kit_couture", 1));
			T("Vêtements", "kilt_panneau", 1, 8f, 1, ("panneau", 2), ("kit_couture", 1));
			T("Vêtements", "masque_gaz", 1, 12f, 2, ("tole", 1), ("tissu", 20), ("charbon", 20));
			T("Vêtements", "masque_metal", 1, 14f, 2, ("metal_raffine", 15), ("metal", 50), ("tole", 1));
			T("Vêtements", "plastron_metal", 1, 18f, 2, ("metal_raffine", 25), ("metal", 100), ("tole", 2));
			T("Soins", "seringue", 1, 5f, 1, ("tissu", 10), ("carburant", 5));
			T("Construction", "cache", 1, 4f, 0, ("bois", 100), ("tissu", 10));
			T("Construction", "sac_couchage", 1, 5f, 0, ("tissu", 30));
			T("Construction", "barricade_piques", 1, 6f, 0, ("bois", 300));
			T("Construction", "sacs_sable", 1, 6f, 0, ("tissu", 15), ("pierre", 80));
			T("Construction", "grand_coffre", 1, 8f, 1, ("bois", 250), ("metal", 50));
			T("Construction", "lanterne", 1, 6f, 1, ("metal", 50), ("carburant", 2));
			T("Construction", "piege", 1, 8f, 1, ("metal", 100), ("lame", 1), ("pieces", 1));
			T("Construction", "collecteur_eau", 1, 8f, 1, ("bache", 1), ("bois", 100), ("metal", 20));
			T("Construction", "etabli_reparation", 1, 10f, 1, ("metal", 120), ("pieces", 2));
			T("Construction", "etabli_2", 1, 20f, 1, ("metal", 300), ("pieces", 5), ("metal_raffine", 10));
			T("Construction", "etabli_3", 1, 30f, 2, ("metal", 500), ("pieces", 10), ("metal_raffine", 50));
			T("Construction", "armoire_outils", 1, 10f, 0, ("bois", 500));
			T("Construction", "cadenas", 1, 4f, 0, ("metal", 40));
			T("Divers", "explosifs", 1, 6f, 2, ("poudre", 50), ("soufre", 10), ("metal", 10), ("carburant", 3));
			T("Armes", "charge_artisanale", 1, 8f, 1, ("grenade", 2), ("tissu", 10), ("corde", 1));
			T("Armes", "charge_demolition", 1, 15f, 3, ("explosifs", 20), ("tissu", 5), ("pieces", 2));
			SetTier("fusil_chasse", 2);
			SetTier("munitions_fusil", 2);
		}

		private static void Rust()
		{
			All.Add(new Recipe
			{
				tab = "Construction",
				result = "serrure_code",
				amount = 1,
				time = 10f,
				bench = true,
				tier = 1,
				cost = new (string, int)[1] { ("metal", 100) }
			});
			All.Add(new Recipe
			{
				tab = "Construction",
				result = "table_recherche",
				amount = 1,
				time = 10f,
				bench = true,
				tier = 1,
				cost = new (string, int)[3]
				{
					("bois", 200),
					("metal", 75),
					("ferraille", 20)
				}
			});
		}
	}
}
