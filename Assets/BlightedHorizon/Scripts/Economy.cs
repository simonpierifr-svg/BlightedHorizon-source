using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BlightedHorizon
{
	public static class Economy
	{
		public struct Offer
		{
			public string id;

			public int n;

			public int price;
		}

		private static readonly Dictionary<string, (string id, int n)[]> Parts = new Dictionary<string, (string, int)[]>
		{
			{
				"ressort",
				new (string, int)[2]
				{
					("ferraille", 4),
					("metal_raffine", 1)
				}
			},
			{
				"engrenages",
				new (string, int)[2]
				{
					("ferraille", 6),
					("metal", 13)
				}
			},
			{
				"circuit",
				new (string, int)[2]
				{
					("ferraille", 8),
					("bons", 3)
				}
			},
			{
				"ruban",
				new (string, int)[1] { ("tissu", 8) }
			},
			{
				"batterie",
				new (string, int)[3]
				{
					("ferraille", 5),
					("soufre", 10),
					("bons", 2)
				}
			},
			{
				"fusible",
				new (string, int)[1] { ("ferraille", 2) }
			},
			{
				"pieces",
				new (string, int)[2]
				{
					("ferraille", 4),
					("metal", 8)
				}
			},
			{
				"tuyau",
				new (string, int)[2]
				{
					("ferraille", 6),
					("metal", 10)
				}
			},
			{
				"lame",
				new (string, int)[2]
				{
					("ferraille", 2),
					("metal", 15)
				}
			},
			{
				"tole",
				new (string, int)[2]
				{
					("ferraille", 3),
					("metal", 30)
				}
			},
			{
				"panneau",
				new (string, int)[2]
				{
					("ferraille", 2),
					("metal", 20)
				}
			},
			{
				"corde",
				new (string, int)[1] { ("tissu", 12) }
			},
			{
				"bache",
				new (string, int)[1] { ("tissu", 18) }
			},
			{
				"kit_couture",
				new (string, int)[2]
				{
					("tissu", 10),
					("ferraille", 1)
				}
			},
			{
				"ferraille",
				new (string, int)[1] { ("metal", 1) }
			}
		};

		public static readonly Offer[] Sells = new Offer[26]
		{
			new Offer
			{
				id = "bandage",
				n = 3,
				price = 8
			},
			new Offer
			{
				id = "trousse",
				n = 1,
				price = 25
			},
			new Offer
			{
				id = "antibiotiques",
				n = 1,
				price = 40
			},
			new Offer
			{
				id = "inhibiteur",
				n = 1,
				price = 35
			},
			new Offer
			{
				id = "conserve",
				n = 2,
				price = 6
			},
			new Offer
			{
				id = "eau",
				n = 2,
				price = 4
			},
			new Offer
			{
				id = "balles",
				n = 20,
				price = 18
			},
			new Offer
			{
				id = "cartouches",
				n = 10,
				price = 20
			},
			new Offer
			{
				id = "munitions_fusil",
				n = 20,
				price = 35
			},
			new Offer
			{
				id = "fleche",
				n = 12,
				price = 8
			},
			new Offer
			{
				id = "pioche",
				n = 1,
				price = 30
			},
			new Offer
			{
				id = "hachette",
				n = 1,
				price = 25
			},
			new Offer
			{
				id = "pistolet",
				n = 1,
				price = 90
			},
			new Offer
			{
				id = "fusil_pompe",
				n = 1,
				price = 220
			},
			new Offer
			{
				id = "fusil_a_pompe",
				n = 1,
				price = 300
			},
			new Offer
			{
				id = "fusil_assaut",
				n = 1,
				price = 480
			},
			new Offer
			{
				id = "plastron_metal",
				n = 1,
				price = 160
			},
			new Offer
			{
				id = "casque_chantier",
				n = 1,
				price = 30
			},
			new Offer
			{
				id = "pieces",
				n = 2,
				price = 15
			},
			new Offer
			{
				id = "fusible",
				n = 1,
				price = 12
			},
			new Offer
			{
				id = "carte_verte",
				n = 1,
				price = 40
			},
			new Offer
			{
				id = "metal_raffine",
				n = 10,
				price = 45
			},
			new Offer
			{
				id = "canne_peche",
				n = 1,
				price = 15
			},
			new Offer
			{
				id = "bouteille_air",
				n = 1,
				price = 45
			},
			new Offer
			{
				id = "monture_ane",
				n = 1,
				price = 120
			},
			new Offer
			{
				id = "monture_barque",
				n = 1,
				price = 180
			}
		};

		public static readonly Offer[] Buys = new Offer[9]
		{
			new Offer
			{
				id = "circuit",
				n = 1,
				price = 6
			},
			new Offer
			{
				id = "batterie",
				n = 1,
				price = 4
			},
			new Offer
			{
				id = "metal_raffine",
				n = 10,
				price = 20
			},
			new Offer
			{
				id = "soufre",
				n = 50,
				price = 10
			},
			new Offer
			{
				id = "peau",
				n = 5,
				price = 6
			},
			new Offer
			{
				id = "viande_cuite",
				n = 3,
				price = 4
			},
			new Offer
			{
				id = "carte_bleue",
				n = 1,
				price = 60
			},
			new Offer
			{
				id = "carte_rouge",
				n = 1,
				price = 120
			},
			new Offer
			{
				id = "poisson_cuit",
				n = 3,
				price = 5
			}
		};

		public static List<(string id, int n)> Recycle(string id)
		{
			List<(string, int)> list = new List<(string, int)>();
			if (Parts.TryGetValue(id, out (string, int)[] value))
			{
				list.AddRange(value);
				return list;
			}
			ItemDef itemDef = Items.Get(id);
			if (itemDef == null || id == "bons" || id.StartsWith("carte_"))
			{
				return list;
			}
			Recipe recipe = null;
			foreach (Recipe item2 in Crafting.All)
			{
				if (item2.result == id)
				{
					recipe = item2;
					break;
				}
			}
			if (recipe == null)
			{
				if (itemDef.kind == ItemKind.Gun || itemDef.kind == ItemKind.Melee || itemDef.kind == ItemKind.Tool)
				{
					list.Add(("ferraille", 10));
				}
				return list;
			}
			(string, int)[] cost = recipe.cost;
			for (int i = 0; i < cost.Length; i++)
			{
				(string, int) tuple = cost[i];
				string item = tuple.Item1;
				float num = (float)tuple.Item2 * 0.5f / (float)Mathf.Max(1, recipe.amount);
				int num2 = Mathf.FloorToInt(num) + ((Random.value < num - Mathf.Floor(num)) ? 1 : 0);
				if (num2 > 0)
				{
					list.Add((item, num2));
				}
			}
			return list;
		}

		public static bool Recyclable(string id)
		{
			if (id != "bons" && !id.StartsWith("carte_"))
			{
				if (!Parts.ContainsKey(id))
				{
					return Recycle(id).Count > 0;
				}
				return true;
			}
			return false;
		}

		public static string Buy(PlayerInventory me, Offer o)
		{
			if (me.inv.Count("bons") < o.price)
			{
				return "Pas assez de bons (" + me.inv.Count("bons") + " / " + o.price + ")";
			}
			me.Remove("bons", o.price);
			if (o.id.StartsWith("monture_"))
			{
				NetGame.I.BuyVehicleRpc((!(o.id == "monture_barque")) ? ((byte)1) : ((byte)0), o.price);
				if (!(o.id == "monture_barque"))
				{
					return "Âne acheté : il t'attend à côté";
				}
				return "Barque achetée : elle t'attend sur l'eau la plus proche";
			}
			me.Give(o.id, o.n);
			return "Acheté : " + Items.Get(o.id).name + ((o.n > 1) ? (" ×" + o.n) : "");
		}

		public static string Sell(PlayerInventory me, Offer o)
		{
			if (me.inv.Count(o.id) < o.n)
			{
				return "Il te faut " + o.n + " " + Items.Get(o.id).name.ToLowerInvariant();
			}
			me.Remove(o.id, o.n);
			me.Give("bons", o.price);
			return "Vendu : +" + o.price + " bons";
		}

		public static string Describe(List<(string id, int n)> outs)
		{
			StringBuilder stringBuilder = new StringBuilder();
			foreach (var (text, value) in outs)
			{
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append(", ");
				}
				stringBuilder.Append(value).Append(' ').Append((Items.Get(text) != null) ? Items.Get(text).name.ToLowerInvariant() : text);
			}
			return stringBuilder.ToString();
		}
	}
}
