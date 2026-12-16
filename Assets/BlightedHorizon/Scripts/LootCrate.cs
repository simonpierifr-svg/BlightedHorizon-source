using System;
using UnityEngine;

namespace BlightedHorizon
{
	public class LootCrate : MonoBehaviour
	{
		public LootTable table;

		public int index;

		public bool searched;

		private static readonly (string id, int w, int min, int max)[] Maison = new (string, int, int, int)[37]
		{
			("bons", 10, 2, 8),
			("ressort", 5, 1, 2),
			("engrenages", 3, 1, 1),
			("ruban", 6, 1, 2),
			("batterie", 3, 1, 1),
			("circuit", 2, 1, 1),
			("fusible", 2, 1, 1),
			("conserve", 18, 1, 2),
			("conserve_thon", 8, 1, 2),
			("barre_cereales", 8, 1, 3),
			("chocolat", 5, 1, 2),
			("eau", 18, 1, 2),
			("tissu", 14, 3, 8),
			("bandage", 9, 1, 2),
			("bois", 6, 20, 50),
			("pieces", 5, 1, 2),
			("corde", 6, 1, 2),
			("kit_couture", 4, 1, 1),
			("bache", 3, 1, 1),
			("carburant", 3, 2, 6),
			("balles", 3, 2, 6),
			("poudre", 2, 5, 10),
			("cartouches", 3, 2, 6),
			("fleche", 2, 3, 8),
			("pied_de_biche", 2, 1, 1),
			("batte", 2, 1, 1),
			("couteau", 2, 1, 1),
			("inhibiteur", 2, 1, 1),
			("antibiotiques", 1, 1, 1),
			("revolver", 1, 1, 1),
			("bonnet", 3, 1, 1),
			("bandana", 3, 1, 1),
			("chemise_toile", 3, 1, 1),
			("pantalon_toile", 3, 1, 1),
			("gants_toile", 3, 1, 1),
			("doudoune", 2, 1, 1),
			("bottes", 2, 1, 1)
		};

		private static readonly (string, int, int, int)[] Nature = new (string, int, int, int)[15]
		{
			("bons", 6, 1, 4),
			("ruban", 4, 1, 1),
			("conserve", 18, 1, 1),
			("eau", 18, 1, 1),
			("tissu", 16, 2, 6),
			("bandage", 10, 1, 1),
			("bois", 14, 20, 40),
			("corde", 8, 1, 2),
			("baies", 8, 3, 8),
			("barre_cereales", 6, 1, 2),
			("fleche", 5, 3, 8),
			("bache", 4, 1, 1),
			("couteau", 2, 1, 1),
			("bonnet", 3, 1, 1),
			("gants_cuir", 2, 1, 1)
		};

		private static readonly (string, int, int, int)[] Medical = new (string, int, int, int)[15]
		{
			("bons", 9, 2, 8),
			("batterie", 3, 1, 1),
			("circuit", 3, 1, 1),
			("carte_verte", 2, 1, 1),
			("bandage", 26, 1, 3),
			("trousse", 12, 1, 1),
			("inhibiteur", 15, 1, 1),
			("seringue", 12, 1, 2),
			("antibiotiques", 8, 1, 1),
			("eau", 12, 1, 2),
			("tissu", 10, 4, 10),
			("pieces", 3, 1, 1),
			("kit_couture", 3, 1, 1),
			("masque_gaz", 3, 1, 1),
			("combinaison", 2, 1, 1)
		};

		private static readonly (string, int, int, int)[] Militaire = new (string, int, int, int)[36]
		{
			("bons", 14, 5, 15),
			("ressort", 8, 1, 3),
			("engrenages", 5, 1, 2),
			("circuit", 6, 1, 2),
			("batterie", 5, 1, 1),
			("fusible", 5, 1, 1),
			("carte_verte", 4, 1, 1),
			("carte_bleue", 1, 1, 1),
			("balles", 24, 4, 12),
			("poudre", 12, 10, 25),
			("conserve", 10, 1, 3),
			("conserve_thon", 5, 1, 2),
			("chocolat", 4, 1, 2),
			("trousse", 9, 1, 1),
			("seringue", 4, 1, 1),
			("pieces", 11, 1, 3),
			("metal", 9, 20, 50),
			("inhibiteur", 5, 1, 1),
			("carburant", 4, 3, 8),
			("munitions_fusil", 9, 6, 20),
			("cartouches", 6, 4, 10),
			("grenade", 4, 1, 2),
			("lame", 4, 1, 1),
			("tuyau", 4, 1, 2),
			("pistolet", 4, 1, 1),
			("revolver", 3, 1, 1),
			("pm", 2, 1, 1),
			("fusil_assaut", 2, 1, 1),
			("fusil_chasse", 3, 1, 1),
			("fusil_pompe", 3, 1, 1),
			("fusil_a_pompe", 2, 1, 1),
			("pied_de_biche", 5, 1, 1),
			("machette", 4, 1, 1),
			("bottes", 5, 1, 1),
			("gants_cuir", 4, 1, 1),
			("masque_gaz", 3, 1, 1)
		};

		private static readonly (string, int, int, int)[] Industriel = new (string, int, int, int)[34]
		{
			("bons", 9, 2, 10),
			("ressort", 9, 1, 3),
			("engrenages", 9, 1, 3),
			("ruban", 6, 1, 2),
			("batterie", 5, 1, 2),
			("circuit", 4, 1, 1),
			("fusible", 5, 1, 2),
			("ferraille", 24, 15, 40),
			("pieces", 16, 1, 3),
			("metal", 14, 20, 60),
			("charbon", 9, 10, 30),
			("poudre", 5, 5, 15),
			("carburant", 8, 3, 10),
			("tuyau", 7, 1, 2),
			("tole", 6, 1, 2),
			("lame", 4, 1, 1),
			("corde", 5, 1, 2),
			("bache", 4, 1, 1),
			("panneau", 3, 1, 1),
			("soufre", 3, 5, 15),
			("metal_raffine", 2, 1, 4),
			("hachette", 5, 1, 1),
			("pioche", 5, 1, 1),
			("pied_de_biche", 5, 1, 1),
			("marteau", 4, 1, 1),
			("eau", 5, 1, 1),
			("masse", 3, 1, 1),
			("machette", 3, 1, 1),
			("carreau", 3, 2, 6),
			("casque_chantier", 3, 1, 1),
			("gants_cuir", 3, 1, 1),
			("masque_gaz", 2, 1, 1),
			("bottes", 2, 1, 1),
			("combinaison", 1, 1, 1)
		};

		private static readonly (string, int, int, int)[] Voiture = new (string, int, int, int)[22]
		{
			("bons", 6, 1, 5),
			("ressort", 7, 1, 2),
			("engrenages", 6, 1, 2),
			("batterie", 8, 1, 1),
			("circuit", 3, 1, 1),
			("ferraille", 26, 10, 30),
			("pieces", 18, 1, 2),
			("carburant", 14, 2, 8),
			("tissu", 12, 2, 6),
			("eau", 10, 1, 1),
			("conserve", 7, 1, 1),
			("barre_cereales", 4, 1, 2),
			("chocolat", 3, 1, 1),
			("balles", 5, 2, 5),
			("charbon", 6, 5, 15),
			("tuyau", 6, 1, 1),
			("tole", 5, 1, 1),
			("panneau", 3, 1, 1),
			("corde", 3, 1, 1),
			("bache", 3, 1, 1),
			("lame", 2, 1, 1),
			("antibiotiques", 1, 1, 1)
		};

		private static readonly (string, int, int, int)[] Elite = new (string, int, int, int)[24]
		{
			("bons", 20, 15, 45),
			("fusil_assaut", 6, 1, 1),
			("pm", 6, 1, 1),
			("fusil_pompe", 3, 1, 1),
			("fusil_a_pompe", 4, 1, 1),
			("munitions_fusil", 16, 20, 60),
			("balles", 10, 20, 50),
			("cartouches", 8, 10, 24),
			("grenade", 7, 1, 3),
			("explosifs", 6, 5, 15),
			("charge_demolition", 2, 1, 1),
			("plastron_metal", 4, 1, 1),
			("masque_metal", 3, 1, 1),
			("trousse", 8, 1, 2),
			("antibiotiques", 6, 1, 2),
			("metal_raffine", 8, 10, 40),
			("circuit", 8, 1, 3),
			("batterie", 5, 1, 2),
			("fusible", 6, 1, 2),
			("carte_bleue", 5, 1, 1),
			("carte_rouge", 2, 1, 1),
			("engrenages", 6, 2, 4),
			("ressort", 6, 2, 4),
			("bouteille_air", 3, 1, 1)
		};

		private static readonly (string, int, int, int)[] Basique = new (string, int, int, int)[17]
		{
			("tissu", 14, 4, 10),
			("bois", 10, 30, 80),
			("corde", 8, 1, 2),
			("ruban", 8, 1, 2),
			("ressort", 7, 1, 2),
			("pieces", 7, 1, 2),
			("conserve", 8, 1, 2),
			("eau", 8, 1, 2),
			("bons", 10, 2, 8),
			("balles", 5, 4, 10),
			("fleche", 5, 4, 10),
			("bandage", 6, 1, 2),
			("bache", 4, 1, 1),
			("lame", 3, 1, 1),
			("tuyau", 3, 1, 1),
			("carburant", 4, 3, 8),
			("fusible", 2, 1, 1)
		};

		private static readonly (string, int, int, int)[] Outils = new (string, int, int, int)[19]
		{
			("pioche", 6, 1, 1),
			("hachette", 6, 1, 1),
			("marteau", 5, 1, 1),
			("pied_de_biche", 5, 1, 1),
			("masse", 2, 1, 1),
			("engrenages", 12, 1, 3),
			("ressort", 12, 1, 3),
			("tuyau", 9, 1, 2),
			("lame", 7, 1, 2),
			("pieces", 12, 2, 4),
			("metal", 8, 30, 80),
			("ruban", 6, 1, 2),
			("fusible", 6, 1, 2),
			("batterie", 5, 1, 1),
			("circuit", 4, 1, 1),
			("bons", 8, 4, 12),
			("tole", 5, 1, 2),
			("kit_couture", 4, 1, 1),
			("carte_verte", 2, 1, 1)
		};

		private static readonly (string, int, int, int)[] Vivres = new (string, int, int, int)[9]
		{
			("conserve", 20, 1, 3),
			("conserve_thon", 12, 1, 3),
			("eau", 20, 1, 3),
			("barre_cereales", 12, 1, 3),
			("chocolat", 8, 1, 2),
			("viande_cuite", 5, 1, 2),
			("bandage", 6, 1, 2),
			("antibiotiques", 2, 1, 1),
			("bons", 4, 1, 5)
		};

		public string Title
		{
			get
			{
				if (table != LootTable.Voiture)
				{
					if (table != LootTable.Medical)
					{
						if (table != LootTable.Militaire)
						{
							if (table != LootTable.Elite)
							{
								if (table != LootTable.Basique)
								{
									if (table != LootTable.Outils)
									{
										if (table != LootTable.Vivres)
										{
											return "Caisse";
										}
										return "Caisse de vivres";
									}
									return "Caisse à outils";
								}
								return "Caisse en bois";
							}
							return "Caisse d'élite";
						}
						return "Caisse militaire";
					}
					return "Caisse médicale";
				}
				return "Épave";
			}
		}

		public string Label
		{
			get
			{
				if (table != LootTable.Voiture)
				{
					if (table != LootTable.Medical)
					{
						if (table != LootTable.Militaire)
						{
							if (table != LootTable.Elite)
							{
								if (table != LootTable.Outils)
								{
									if (table != LootTable.Vivres)
									{
										if (table != LootTable.Basique)
										{
											return "la caisse";
										}
										return "la caisse en bois";
									}
									return "la caisse de vivres";
								}
								return "la caisse à outils";
							}
							return "la caisse d'élite";
						}
						return "la caisse militaire";
					}
					return "la caisse médicale";
				}
				return "l'épave";
			}
		}

		public static LootTable TableFor(string place)
		{
			switch (place)
			{
			case "hopital":
				return LootTable.Medical;
			case "camp":
			case "radio":
			case "cargo":
			case "helix":
			case "salle_verte":
			case "avant_poste_n":
			case "avant_poste_s":
			case "bunker":
			case "plateforme":
				return LootTable.Militaire;
			case "largage":
			case "salle_bleue":
			case "salle_rouge":
			case "caisse_verrouillee":
				return LootTable.Elite;
			case "carriere":
				return LootTable.Industriel;
			case "port":
			case "usine":
				return LootTable.Industriel;
			case "nature":
				return LootTable.Nature;
			default:
				return LootTable.Maison;
			}
		}

		private (string id, int w, int min, int max)[] Table()
		{
			return TableOf(table);
		}

		private static (string id, int w, int min, int max)[] TableOf(LootTable table)
		{
			return table switch
			{
				LootTable.Nature => Nature, 
				LootTable.Medical => Medical, 
				LootTable.Militaire => Militaire, 
				LootTable.Industriel => Industriel, 
				LootTable.Voiture => Voiture, 
				LootTable.Elite => Elite, 
				LootTable.Basique => Basique, 
				LootTable.Outils => Outils, 
				LootTable.Vivres => Vivres, 
				_ => Maison, 
			};
		}

		public string RollLoot()
		{
			LootTable lootTable = table;
			int n;
			if (table == LootTable.Elite)
			{
				n = UnityEngine.Random.Range(4, 7);
			}
			else if (table == LootTable.Outils)
			{
				n = UnityEngine.Random.Range(2, 4);
			}
			else if (table == LootTable.Vivres)
			{
				n = UnityEngine.Random.Range(2, 5);
			}
			else if (table == LootTable.Militaire)
			{
				n = UnityEngine.Random.Range(2, 5);
			}
			else
			{
				n = ((table == LootTable.Nature) ? UnityEngine.Random.Range(1, 3) : UnityEngine.Random.Range(1, 4));
			}
			return Roll(lootTable, n);
		}

		public static string Roll(LootTable table, int n, int slots = 12)
		{
			LootTableSO lootTableSO = ((DataRegistry.Data != null) ? DataRegistry.Data.Loot(table switch
			{
				LootTable.Militaire => "caisse_militaire", 
				LootTable.Basique => "caisse", 
				_ => table.ToString().ToLowerInvariant(), 
			}) : null);
			if (lootTableSO != null)
			{
				Inventory inventory = new Inventory(slots);
				foreach (ItemStack item in lootTableSO.Roll(new System.Random(UnityEngine.Random.Range(int.MinValue, int.MaxValue))))
				{
					inventory.Add(item);
				}
				return inventory.Serialize();
			}
			(string, int, int, int)[] array = TableOf(table);
			Inventory inventory2 = new Inventory(slots);
			int num = 0;
			(string, int, int, int)[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				(string, int, int, int) tuple = array2[i];
				num += tuple.Item2;
			}
			for (int j = 0; j < n; j++)
			{
				int num2 = UnityEngine.Random.Range(0, num);
				array2 = array;
				for (int i = 0; i < array2.Length; i++)
				{
					(string, int, int, int) tuple2 = array2[i];
					num2 -= tuple2.Item2;
					if (num2 < 0)
					{
						ItemStack st = ItemStack.Of(tuple2.Item1, UnityEngine.Random.Range(tuple2.Item3, tuple2.Item4 + 1));
						if (st.Def != null && st.Def.maxCondition > 0f)
						{
							st.condition = st.Def.maxCondition * UnityEngine.Random.Range(0.35f, 0.9f);
						}
						inventory2.Add(st);
						break;
					}
				}
			}
			return inventory2.Serialize();
		}

		public void SetSearched(bool value)
		{
			if (searched == value)
			{
				return;
			}
			searched = value;
			if (table == LootTable.Voiture)
			{
				return;
			}
			MeshRenderer[] componentsInChildren = GetComponentsInChildren<MeshRenderer>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				Material[] materials = componentsInChildren[i].materials;
				for (int j = 0; j < materials.Length; j++)
				{
					materials[j].SetColor("_BaseColor", value ? Palette.Hex("6A6A62") : Color.white);
				}
			}
		}
	}
}
