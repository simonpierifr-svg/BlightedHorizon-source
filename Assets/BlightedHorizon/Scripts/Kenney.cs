using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	public static class Kenney
	{
		private static int on = -1;

		private static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

		private static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();

		public static readonly Dictionary<string, (string path, float len)> Held = new Dictionary<string, (string, float)>
		{
			{
				"pistolet",
				("Q_Armes/Pistol_2", 0.24f)
			},
			{
				"revolver",
				("Q_Armes/Revolver_2", 0.3f)
			},
			{
				"pm",
				("Q_Armes/SubmachineGun_1", 0.55f)
			},
			{
				"fusil_assaut",
				("Q_Armes/AssaultRifle_1", 0.86f)
			},
			{
				"fusil_chasse",
				("Q_Armes/SniperRifle_6", 1.12f)
			},
			{
				"fusil_pompe",
				("Q_Armes/Shotgun_4", 1f)
			},
			{
				"fusil_a_pompe",
				("Q_Armes/Shotgun_1", 0.95f)
			},
			{
				"fusil_artisanal",
				("Q_Armes/Shotgun_SawedOff", 0.7f)
			},
			{
				"grenade",
				("Q_Fait/grenade", 0.13f)
			},
			{
				"hachette",
				("Q_Survie/Axe_Small", 0.5f)
			},
			{
				"hache_pierre",
				("Q_Fait/hache_pierre", 0.55f)
			},
			{
				"couteau",
				("Q_Survie/Knife", 0.3f)
			},
			{
				"couteau_os",
				("Q_Fait/couteau_os", 0.3f)
			},
			{
				"machette",
				("Q_Fait/machette", 0.56f)
			},
			{
				"epee",
				("Q_Fait/epee", 0.88f)
			},
			{
				"trousse",
				("Q_Survie/FirstAidKit", 0.26f)
			},
			{
				"bandage",
				("Q_Survie/Bandages", 0.1f)
			},
			{
				"viande_crue",
				("Q_Nourriture/Steak", 0.2f)
			},
			{
				"viande_cuite",
				("Q_Nourriture/ChickenLeg", 0.2f)
			},
			{
				"poisson_cru",
				("Q_Nourriture/Fish", 0.28f)
			},
			{
				"poisson_cuit",
				("Q_Nourriture/Fish", 0.28f)
			},
			{
				"conserve",
				("Q_Survie/Can_Closed", 0.12f)
			},
			{
				"conserve_thon",
				("Q_Survie/Can_Red", 0.1f)
			},
			{
				"eau",
				("Q_Survie/WaterBottle_1", 0.26f)
			},
			{
				"eau_sale",
				("Q_Survie/WaterBottle_3", 0.24f)
			},
			{
				"champignon",
				("Q_Nourriture/Mushroom", 0.12f)
			},
			{
				"champignon_cuit",
				("Q_Nourriture/Mushroom_Sliced", 0.12f)
			},
			{
				"amanite",
				("Nourriture/mushroom", 0.14f)
			},
			{
				"baies",
				("Nourriture/cherries", 0.1f)
			},
			{
				"barre_cereales",
				("Nourriture/candy-bar", 0.14f)
			},
			{
				"chocolat",
				("Q_Nourriture/ChocolateBar", 0.14f)
			},
			{
				"caillou",
				("Q_Stylise/Rock_2", 0.13f)
			},
			{
				"pioche",
				("Q_Fait/pioche", 0.78f)
			},
			{
				"pioche_pierre",
				("Q_Fait/pioche_pierre", 0.72f)
			},
			{
				"marteau",
				("Q_Fait/marteau", 0.38f)
			},
			{
				"masse",
				("Q_Fait/masse", 0.94f)
			},
			{
				"batte",
				("Q_Fait/batte", 0.85f)
			},
			{
				"pied_de_biche",
				("Q_Fait/pied_de_biche", 0.62f)
			},
			{
				"lance",
				("Q_Fait/lance", 1.78f)
			},
			{
				"lance_pierre",
				("Q_Fait/lance_pierre", 1.75f)
			},
			{
				"massue_os",
				("Q_Fait/massue_os", 0.7f)
			},
			{
				"canne_peche",
				("Q_Fait/canne_peche", 1.7f)
			},
			{
				"arbalete",
				("Q_Fait/arbalete", 0.7f)
			},
			{
				"arc",
				("Q_Fait/arc", 1.2f)
			},
			{
				"molotov",
				("Q_Fait/molotov", 0.3f)
			},
			{
				"charge_artisanale",
				("Q_Fait/charge_artisanale", 0.22f)
			},
			{
				"charge_demolition",
				("Q_Fait/charge_demolition", 0.22f)
			},
			{
				"antibiotiques",
				("Q_Fait/antibiotiques", 0.1f)
			},
			{
				"seringue",
				("Q_Fait/seringue", 0.2f)
			},
			{
				"inhibiteur",
				("Q_Fait/inhibiteur", 0.18f)
			},
			{
				"plan",
				("Q_Fait/plan", 0.3f)
			}
		};

		public static readonly string[] Survivors = new string[8] { "Perso_a", "Perso_c", "Perso_f", "Perso_k", "Perso_m", "Perso_n", "Perso_p", "Perso_e" };

		public static readonly string[] Infected = new string[2] { "Perso_l", "Perso_o" };

		/// <summary>Style graphique choisi au lancement : « reel » (photos, modèles scannés, type Rust) ou « arcade » (modèles stylisés).
		/// Réglage « gfx.style », remplaçable par l'option de lancement -style reel|arcade. Prend effet au prochain lancement.</summary>
		public static string Style
		{
			get
			{
				string[] commandLineArgs = System.Environment.GetCommandLineArgs();
				for (int i = 0; i + 1 < commandLineArgs.Length; i++)
				{
					if (commandLineArgs[i] == "-style")
					{
						return (commandLineArgs[i + 1] == "arcade") ? "arcade" : "reel";
					}
				}
				return (PlayerPrefs.GetString("gfx.style", DefaultStyle) == "arcade") ? "arcade" : "reel";
			}
		}

		public const string DefaultStyle = "reel";

		public static bool On
		{
			get
			{
				if (on < 0)
				{
					bool flag = Resources.Load<GameObject>("Characters/Perso_l") != null;
					on = ((flag && Style == "arcade") ? 1 : 0);
				}
				return on == 1;
			}
		}

		public static bool Has(string path)
		{
			return Model(path) != null;
		}

		private static GameObject Model(string path)
		{
			if (!models.TryGetValue(path, out var value))
			{
				value = Resources.Load<GameObject>("Kenney/" + path);
				models[path] = value;
			}
			return value;
		}

		public static Material Mat(string pack, string texture = "colormap")
		{
			string text = pack + "/" + texture;
			if (mats.TryGetValue(text, out var value) && value != null)
			{
				return value;
			}
			value = Mats.Lit(Color.white, 0.18f);
			value.name = "Kenney " + text;
			Texture2D texture2D = Resources.Load<Texture2D>("Kenney/" + pack + "/Textures/" + texture);
			if (texture2D != null)
			{
				Mats.Albedo(value, texture2D);
			}
			value.enableInstancing = true;
			mats[text] = value;
			return value;
		}

		public static GameObject Spawn(string path, Transform parent = null, HideFlags flags = HideFlags.None)
		{
			GameObject gameObject = Model(path);
			if (gameObject == null)
			{
				return null;
			}
			GameObject gameObject2 = Object.Instantiate(gameObject, parent, worldPositionStays: false);
			gameObject2.name = path.Substring(path.IndexOf('/') + 1);
			gameObject2.hideFlags = flags;
			string text = path.Substring(0, path.IndexOf('/'));
			bool flag = Resources.Load<Texture2D>("Kenney/" + text + "/Textures/colormap") != null;
			MeshRenderer[] componentsInChildren = gameObject2.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
			foreach (MeshRenderer meshRenderer in componentsInChildren)
			{
				Material[] sharedMaterials = meshRenderer.sharedMaterials;
				for (int j = 0; j < sharedMaterials.Length; j++)
				{
					if (!flag)
					{
						sharedMaterials[j] = ColorMat(text, sharedMaterials[j]);
						continue;
					}
					string text2 = ((sharedMaterials[j] != null) ? sharedMaterials[j].name.Split(' ')[0] : "colormap");
					sharedMaterials[j] = Mat(text, (Resources.Load<Texture2D>("Kenney/" + text + "/Textures/" + text2) != null) ? text2 : "colormap");
				}
				meshRenderer.sharedMaterials = sharedMaterials;
			}
			return gameObject2;
		}

		public static Material ColorMat(string pack, Material src)
		{
			string text = ((src != null) ? src.name.Split(' ')[0] : "defaut");
			string text2 = pack + "#" + text;
			if (mats.TryGetValue(text2, out var value) && value != null)
			{
				return value;
			}
			string text3 = text.ToLowerInvariant();
			Texture2D texture2D = Tex(text) ?? Tex(text + "s");
			Texture2D texture2D2 = Tex(text + "_Normal");
			Texture2D texture2D3 = ((src != null && src.HasProperty("_BaseColorMap")) ? (src.GetTexture("_BaseColorMap") as Texture2D) : null);
			Texture2D texture2D4 = ((src != null && src.HasProperty("_NormalMap")) ? (src.GetTexture("_NormalMap") as Texture2D) : null);
			if (text3.Contains("glass") || text3.Contains("vitre"))
			{
				value = Mats.Lit(new Color(0.07f, 0.09f, 0.1f), 0.9f);
			}
			else if (text3.Contains("fakeinterior"))
			{
				value = Mats.Lit(Color.white, 0.2f);
				Texture2D texture2D5 = Tex("T_dark_interior");
				if (texture2D5 != null)
				{
					Mats.Albedo(value, texture2D5);
				}
			}
			else if (texture2D != null || texture2D3 != null)
			{
				bool flag = text3.Contains("leaves") || text3.Contains("grass") || text3.Contains("flower") || text3.Contains("petal");
				Color value2;
				if (text3.Contains("pale"))
				{
					value2 = new Color(1f, 0.93f, 0.86f);
				}
				else if (text3.Contains("interiorwall"))
				{
					value2 = new Color(0.85f, 0.8f, 0.75f);
				}
				else
				{
					value2 = ((text3 == "normaltree_bark") ? new Color(0.72f, 0.8f, 0.86f) : Color.white);
				}
				Color? color = value2;
				float smoothness;
				if (text3.Contains("asphalt"))
				{
					smoothness = 0.08f;
				}
				else
				{
					smoothness = (flag ? 0.25f : 0.12f);
				}
				value = Mats.Lit(color, smoothness);
				Mats.Albedo(value, texture2D ?? texture2D3);
				Texture2D texture2D6 = ((texture2D != null) ? texture2D2 : texture2D4);
				if (texture2D6 != null)
				{
					Mats.Normal(value, texture2D6, 0.8f);
				}
				if (flag)
				{
					Mats.Cutout(value, 0.45f);
				}
			}
			else
			{
				Color color2 = Color.white;
				if (src != null)
				{
					if (src.HasProperty("_BaseColor"))
					{
						color2 = src.GetColor("_BaseColor");
					}
					else
					{
						color2 = (src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white);
					}
				}
				color2.a = 1f;
				bool flag2 = text3.Contains("metal");
				bool flag3 = text3 == "fire";
				if (pack.StartsWith("Q_"))
				{
					Color.RGBToHSV(color2, out var H, out var S, out var V);
					color2 = Color.HSVToRGB(H, S * 0.95f, Mathf.Clamp01(V * 1.25f + 0.1f));
				}
				Color? color3 = color2;
				float smoothness2;
				if (text3.Contains("water") || text3.Contains("plastic"))
				{
					smoothness2 = 0.8f;
				}
				else
				{
					smoothness2 = (flag2 ? 0.45f : 0.15f);
				}
				value = Mats.Lit(color3, smoothness2, flag2 ? 0.5f : 0f);
				if (flag3)
				{
					value.SetColor("_EmissiveColor", new Color(1f, 0.45f, 0.1f) * 6f);
					value.EnableKeyword("_EMISSIVE_COLOR_MAP");
				}
			}
			value.name = "Kenney " + text2;
			value.enableInstancing = true;
			mats[text2] = value;
			return value;
			Texture2D Tex(string t)
			{
				return Resources.Load<Texture2D>("Kenney/" + pack + "/Textures/" + t);
			}
		}
	}
}
