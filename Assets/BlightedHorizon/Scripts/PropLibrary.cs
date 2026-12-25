using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	public static class PropLibrary
	{
		private static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

		private static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();

		public const int SmallLayer = 8;

		public const int Solid = -261;

		private static readonly Dictionary<string, Vector3> native = new Dictionary<string, Vector3>();

		private static readonly Dictionary<string, string> KenneyAlias = new Dictionary<string, string>
		{
			{ "boulder_01", "Q_Stylise/Rock_5" },
			{ "rock_moss_set_01", "Q_Nature/Rock_Moss_6" },
			{ "namaqualand_boulder_02", "Q_Stylise/Rock_2" },
			{ "namaqualand_boulder_04", "Q_Stylise/Rock_3" },
			{ "namaqualand_boulder_05", "Q_Nature/Rock_Moss_4" },
			{ "tree_stump_01", "Q_Nature/TreeStump_Moss" },
			{ "dead_tree_trunk", "Q_Nature/WoodLog_Moss" },
			{ "sf_tronc_tombe", "Q_Nature/WoodLog_Moss" },
			{ "stone_fire_pit", "Q_Survie/Bonfire" },
			{ "sf_tente_bache", "Q_Survie/Tent" },
			{ "sf_tente_militaire", "Nature/tent_detailedOpen" },
			{ "sf_cepe", "Nature/mushroom_tanGroup" },
			{ "sf_amanite", "Nature/mushroom_redGroup" },
			{ "barrel_03", "Nourriture/barrel" },
			{ "metal_jerrycan", "Q_Survie/GasCan" },
			{ "metal_trash_can", "Q_Fait/poubelle" },
			{ "medical_box", "Q_Survie/FirstAidKit_Hard" },
			{ "plastic_bottle_gallon", "Q_Survie/WaterBottle_1" },
			{ "russian_food_cans_01", "Q_Survie/Can_Closed" },
			{ "oil_tin", "Q_Survie/Can_Open" },
			{ "wooden_military_crate", "Armes/crate-wide" },
			{ "ammo_box", "Armes/crate-small" },
			{ "wooden_crate_02", "Armes/crate-medium" },
			{ "cardboard_box_01", "Cimetiere/debris-wood" },
			{ "hatchet", "Q_Survie/Axe_Small" },
			{ "wooden_axe", "Q_Survie/Axe" },
			{ "machete", "Q_Armes/Bayonet_2" },
			{ "street_lamp_01", "Routes/light-square" },
			{ "street_lamp_02", "Routes/light-curved" },
			{ "concrete_road_barrier", "Routes/construction-barrier" },
			{ "trashbag", "Routes/dumpster" },
			{ "water_manhole_cover", "Q_Ville/Prop_ManholeCover" },
			{ "ClassicNightstand_01", "Q_Fait/table_chevet" },
			{ "GothicCommode_01", "Q_Fait/commode" },
			{ "GreenChair_01", "Q_Fait/fauteuil" },
			{ "Ottoman_01", "Q_Fait/pouf" },
			{ "SchoolDesk_01", "Q_Fait/bureau_ecole" },
			{ "Shelf_01", "Q_Fait/etagere" },
			{ "Sofa_01", "Q_Fait/sofa" },
			{ "Television_01", "Q_Fait/television" },
			{ "WetFloorSign_01", "Q_Fait/panneau_sol" },
			{ "WoodenTable_01", "Q_Fait/table" },
			{ "coffee_table_round_01", "Q_Fait/table_basse" },
			{ "dining_table", "Q_Fait/table_salle" },
			{ "old_bed_frame", "Q_Fait/lit_cadre" },
			{ "painted_wooden_cabinet", "Q_Fait/armoire" },
			{ "painted_wooden_chair_01", "Q_Fait/chaise" },
			{ "painted_wooden_chair_02", "Q_Fait/chaise" },
			{ "painted_wooden_nightstand", "Q_Fait/table_chevet" },
			{ "painted_wooden_table", "Q_Fait/table" },
			{ "plastic_monobloc_chair_01", "Q_Fait/chaise_plastique" },
			{ "side_table_01", "Q_Fait/tabouret" },
			{ "sofa_02", "Q_Fait/banquette" },
			{ "steel_frame_shelves_01", "Q_Fait/etagere_metal" },
			{ "steel_frame_shelves_02", "Q_Fait/etagere_metal" },
			{ "vintage_day_bed", "Q_Fait/banquette" },
			{ "vintage_oil_lamp", "Q_Fait/lampe_huile" },
			{ "wall_clock", "Q_Fait/horloge" },
			{ "wooden_display_shelves_01", "Q_Fait/vitrine" },
			{ "bench_vice_01", "Q_Fait/etau" },
			{ "tool_cart", "Q_Fait/chariot_outils" },
			{ "portable_welding_cart", "Q_Fait/chariot_soudure" },
			{ "cement_bag", "Q_Fait/sac_ciment" },
			{ "plastic_container", "Q_Fait/bac_plastique" },
			{ "old_tyre", "Q_Fait/pneu" },
			{ "fire_hydrant", "Q_Fait/borne_incendie" },
			{ "rollershutter_door", "Q_Fait/rideau_metal" },
			{ "barrel_stove", "Q_Fait/poele_fut" },
			{ "baseball_bat", "Q_Fait/batte" },
			{ "crowbar_01", "Q_Fait/pied_de_biche" },
			{ "cross_pein_hammer", "Q_Fait/marteau" },
			{ "picke_dirty_01", "Q_Fait/pioche" },
			{ "sledgehammer_01", "Q_Fait/masse" },
			{ "covered_car", "Q_Fait/voiture_bachee" },
			{ "sf_camion_ural", "Q_Fait/camion_militaire" },
			{ "sf_epave_berline", "Q_Fait/epave_berline" },
			{ "sf_epave_berline2", "Q_Fait/epave_berline2" },
			{ "sf_epave_pickup", "Q_Fait/epave_pickup" },
			{ "sf_epave_pickup2", "Q_Fait/epave_pickup2" },
			{ "sf_epave_suv", "Q_Fait/epave_suv" },
			{ "coastal_cliff_01", "Q_Stylise/Rock_4" },
			{ "namaqualand_cliff_01", "Q_Stylise/Rock_1" },
			{ "namaqualand_cliff_02", "Q_Stylise/Rock_3" },
			{ "bh_eau", "Q_Survie/WaterBottle_1@0.26" },
			{ "bh_eau_sale", "Q_Survie/WaterBottle_3@0.24" },
			{ "bh_viande_crue", "Q_Nourriture/Steak@0.2" },
			{ "bh_viande_cuite", "Q_Nourriture/ChickenLeg@0.2" },
			{ "bh_poisson_cru", "Q_Nourriture/Fish@0.28" },
			{ "bh_poisson_cuit", "Q_Nourriture/Fish@0.28" },
			{ "bh_chocolat", "Q_Nourriture/ChocolateBar@0.15" },
			{ "bh_conserve_thon", "Q_Survie/Can_Red@0.1" },
			{ "bh_couteau", "Q_Survie/Knife@0.3" },
			{ "bh_baies", "Nourriture/cherries@0.1" },
			{ "bh_table_recherche", "Q_Fait/pupitre@1.2" },
			{ "bh_serrure_code", "Q_Fait/lecteur@0.24" },
			{ "bh_barre_cereales", "Nourriture/candy-bar@0.14" }
		};

		/// Modèle scanné importé avec son avant vers +Z.
		public static bool Scanne(string id)
		{
			if (!scannes.TryGetValue(id, out bool oui))
			{
				oui = PropTex(id, "_vrai_mask_hd") != null;
				scannes[id] = oui;
			}
			return oui;
		}

		private static readonly Dictionary<string, bool> scannes = new Dictionary<string, bool>();

		public static bool Has(string id)
		{
			return Model(id) != null;
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void SetupLayers()
		{
			Physics.IgnoreLayerCollision(0, 8, ignore: true);
		}

		public static Vector3 NativeDims(string id)
		{
			if (native.TryGetValue(id, out var value))
			{
				return value;
			}
			GameObject gameObject = Model(id);
			if (gameObject == null)
			{
				return Vector3.one;
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject);
			gameObject2.transform.position = new Vector3(0f, -3000f, 0f);
			if (Alias(id) == null)
			{
				gameObject2.transform.rotation = gameObject.transform.localRotation;
			}
			// échelle d'origine gardée (certains modèles sont importés en centimètres avec une échelle 100)
			gameObject2.transform.localScale = (Alias(id) == null) ? gameObject.transform.localScale : Vector3.one;
			Renderer[] componentsInChildren = gameObject2.GetComponentsInChildren<Renderer>();
			value = Vector3.one;
			if (componentsInChildren.Length != 0)
			{
				Bounds bounds = componentsInChildren[0].bounds;
				Renderer[] array = componentsInChildren;
				foreach (Renderer renderer in array)
				{
					bounds.Encapsulate(renderer.bounds);
				}
				value = bounds.size;
			}
			float num = ((Alias(id) != null) ? AliasSize(id) : 0f);
			if (num > 0f)
			{
				value *= num / Mathf.Max(0.0001f, Mathf.Max(value.x, Mathf.Max(value.y, value.z)));
			}
			UnityEngine.Object.DestroyImmediate(gameObject2);
			native[id] = value;
			return value;
		}

		public static GameObject SpawnNative(string id, Vector3 pos, float yaw, Transform parent, bool collider = true, HideFlags flags = HideFlags.None)
		{
			Vector3 vector = NativeDims(id);
			GameObject gameObject = Spawn(id, pos, 0f, Mathf.Max(vector.x, vector.z), parent, collider, byHeight: false, flags);
			if (gameObject != null)
			{
				gameObject.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * BaseRot(id);
			}
			return gameObject;
		}

		// rotation d'origine du modèle (axe Z vers le haut converti à l'import) : sans elle, canapés, chaises, tables et étagères se retrouvaient couchés
		public static Quaternion BaseRot(string id)
		{
			if (Alias(id) != null)
			{
				return Quaternion.identity;
			}
			GameObject gameObject = Model(id);
			return (gameObject != null) ? gameObject.transform.localRotation : Quaternion.identity;
		}

		private static string AliasRaw(string id)
		{
			if (!Kenney.On)
			{
				return null;
			}
			if (KenneyAlias.TryGetValue(id, out var value))
			{
				return value;
			}
			if (!id.StartsWith("bh_") || !Kenney.Has("Q_Fait/" + id.Substring(3)))
			{
				return null;
			}
			return "Q_Fait/" + id.Substring(3);
		}

		private static string Alias(string id)
		{
			string text = AliasRaw(id);
			if (text == null)
			{
				return null;
			}
			int num = text.IndexOf('@');
			if (num >= 0)
			{
				text = text.Substring(0, num);
			}
			if (!Kenney.Has(text))
			{
				return null;
			}
			return text;
		}

		private static float AliasSize(string id)
		{
			string text = AliasRaw(id);
			int num = text?.IndexOf('@') ?? (-1);
			if (num < 0)
			{
				return 0f;
			}
			return float.Parse(text.Substring(num + 1), CultureInfo.InvariantCulture);
		}

		private static GameObject Model(string id)
		{
			string text = Alias(id);
			if (text != null)
			{
				if (!models.TryGetValue(id, out var value) || value == null)
				{
					value = Resources.Load<GameObject>("Kenney/" + text);
					models[id] = value;
				}
				return value;
			}
			if (!models.TryGetValue(id, out var value2))
			{
				value2 = Resources.Load<GameObject>("Props/" + Folder(id) + "/" + id);
				models[id] = value2;
			}
			return value2;
		}

		/// Variantes « base__v » : rangées dans le dossier Props/base, textures propres (base__v_*) ou partagées (base_*).
		private static string Folder(string id)
		{
			int num = id.IndexOf("__", StringComparison.Ordinal);
			if (num <= 0)
			{
				return id;
			}
			return id.Substring(0, num);
		}

		private static Texture2D PropTex(string id, string suffix)
		{
			string text = Folder(id);
			Texture2D texture2D = Lot.Charger<Texture2D>("Props/" + text + "/" + id + suffix);
			if (texture2D == null && text != id)
			{
				texture2D = Resources.Load<Texture2D>("Props/" + text + "/" + text + suffix);
			}
			return texture2D;
		}

		public static Material Mat(string id)
		{
			if (mats.TryGetValue(id, out var value) && value != null)
			{
				return value;
			}
			value = Mats.Lit();
			value.name = id;
			value.SetColor("_BaseColor", Color.white);
			// modèles scannés importés par Outils/Blender/importer_ph.py : masque complet (métal, ombre, lissé) et découpe éventuelle
			Texture2D decoupe = PropTex(id, "_diff_decoupe_hd");
			Texture2D vrai = PropTex(id, "_vrai_mask_hd");
			Texture2D tex = decoupe ?? PropTex(id, "_diff_hd") ?? PropTex(id, "_diff_1k");
			Texture2D tex2 = PropTex(id, "_nor_gl_hd") ?? PropTex(id, "_nor_gl_1k");
			Mats.Albedo(value, tex);
			Mats.Normal(value, tex2);
			bool flag = id.Contains("barrel") || id.Contains("jerrycan") || id.Contains("crowbar") || id.Contains("ammo");
			Material material = value;
			float value2;
			if (flag)
			{
				value2 = 0.38f;
			}
			else
			{
				value2 = (id.Contains("car") ? 0.25f : 0.12f);
			}
			material.SetFloat("_Smoothness", value2);
			value.SetFloat("_Metallic", flag ? 0.35f : 0f);
			Material m = value;
			Texture2D tex3 = PropTex(id, "_mask_hd");
			float smoothMax;
			if (flag)
			{
				smoothMax = 0.65f;
			}
			else
			{
				smoothMax = ((id.Contains("boulder") || id.Contains("rock") || id.Contains("cliff")) ? 0.3f : 0.42f);
			}
			if (vrai != null)
			{
				value.SetFloat("_Metallic", 1f);
				Mats.Mask(m, vrai, 1f, 1f);
			}
			else
			{
				Mats.Mask(m, tex3, smoothMax, flag ? 0.6f : 0f);
			}
			if (decoupe != null)
			{
				Mats.Cutout(value, 0.4f);
			}
			if (id.StartsWith("shrub_") || id.StartsWith("weed_") || id.StartsWith("grass_medium_01"))
			{
				Mats.Cutout(value, 0.5f);
			}
			if (id == "bh_barque" || id == "bh_monture_barque")
			{
				// coque d'une seule épaisseur : vue du dedans, on voyait la mer à travers
				Mats.DoubleSided(value);
			}
			value.enableInstancing = true;
			mats[id] = value;
			return value;
		}

		private static Material PartMat(string id, string part, Material src = null)
		{
			// modèle cuit d'une seule pièce (Outils/Blender) : ses trois images, jamais la couleur unie du fichier
			if (part.Length == 0 || Scanne(id))
			{
				return Mat(id);
			}
			string text = id + "|" + part;
			if (mats.TryGetValue(text, out var value) && value != null)
			{
				return value;
			}
			Texture2D texture2D = Resources.Load<Texture2D>("Props/" + id + "/" + id + "_" + part + "_diff");
			Texture2D texture2D2 = Resources.Load<Texture2D>("Props/" + id + "/" + id + "_" + part + "_normal");
			bool flag = part.Contains("glass") || part.Contains("vitre") || part.Contains("window");
			if (texture2D == null && texture2D2 == null && !flag && id.StartsWith("bh_") && src != null)
			{
				Color b = (src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.color);
				var (smoothness, metallic) = Pbr(part);
				if (b.a < 0.6f)
				{
					b = Color.Lerp(new Color(0.5f, 0.6f, 0.64f), b, 0.3f);
					smoothness = 0.9f;
				}
				value = Mats.Lit(new Color(b.r, b.g, b.b), smoothness, metallic);
				value.name = text;
				mats[text] = value;
				return value;
			}
			if (texture2D == null && texture2D2 == null && !flag)
			{
				mats[text] = Mat(id);
				return mats[text];
			}
			Color? color = (flag ? new Color(0.08f, 0.09f, 0.09f) : Color.white);
			float smoothness2;
			if (flag)
			{
				smoothness2 = 0.82f;
			}
			else
			{
				smoothness2 = ((id.Contains("epave") || id.Contains("camion")) ? 0.22f : 0.12f);
			}
			value = Mats.Lit(color, smoothness2);
			value.name = text;
			if (id.StartsWith("bh_"))
			{
				var (value2, value3) = Pbr(part);
				value.SetFloat("_Smoothness", value2);
				value.SetFloat("_Metallic", value3);
				if (flag)
				{
					value.SetColor("_BaseColor", Color.white);
				}
			}
			Mats.Albedo(value, texture2D);
			Mats.Normal(value, texture2D2);
			if (part.Contains("rope") || part.Contains("roof") || id.Contains("tente"))
			{
				Mats.DoubleSided(value);
			}
			mats[text] = value;
			return value;
		}

		private static (float smooth, float metal) Pbr(string p)
		{
			if (Any(new string[6] { "verre", "glass", "liquide", "liquid", "visiere", "ecran" }))
			{
				return (smooth: 0.88f, metal: 0f);
			}
			if (Any(new string[6] { "rouille", "rust", "tole", "cadre", "plaque", "poteau" }))
			{
				return (smooth: 0.3f, metal: 0.45f);
			}
			if (Any(new string[26]
			{
				"acier", "steel", "metal", "laiton", "clous", "rivet", "oeillet", "culot", "ogive", "pointe",
				"lame", "garde", "pommeau", "levier", "bague", "etau", "outils", "fermeture", "poignee", "handle",
				"couvercle", "talon", "aiguille", "padlock", "boite", "minuteur"
			}))
			{
				return (smooth: 0.55f, metal: 0.85f);
			}
			if (Any(new string[10] { "plastique", "plastic", "caoutchouc", "nylon", "puffer", "bobine", "poignees", "etiquette", "material_023", "tuna" }))
			{
				return (smooth: 0.5f, metal: 0f);
			}
			if (Any(new string[6] { "viande", "gras", "graisse", "baie", "os", "dents" }))
			{
				return (smooth: 0.42f, metal: 0f);
			}
			if (Any(new string[8] { "cuir", "leather", "peau", "boots", "kirza", "sangle", "ceinture", "semelle" }))
			{
				return (smooth: 0.32f, metal: 0f);
			}
			return (smooth: 0.14f, metal: 0f);
			bool Any(string[] k)
			{
				foreach (string value in k)
				{
					if (p.Contains(value))
					{
						return true;
					}
				}
				return false;
			}
		}

		public static GameObject Spawn(string id, Vector3 pos, float yaw, float size, Transform parent, bool collider = true, bool byHeight = false, HideFlags flags = HideFlags.None)
		{
			GameObject gameObject = Model(id);
			if (gameObject == null)
			{
				return null;
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, parent, worldPositionStays: false);
			gameObject2.name = id;
			gameObject2.hideFlags = flags;
			if (ControleMonde.On)
			{
				ControleMonde.Objets.Add((gameObject2, id));
			}
			if (Alias(id) != null && gameObject.transform.localRotation != Quaternion.identity)
			{
				GameObject gameObject3 = new GameObject(id)
				{
					hideFlags = flags
				};
				gameObject3.transform.SetParent(parent, worldPositionStays: false);
				gameObject2.transform.SetParent(gameObject3.transform, worldPositionStays: false);
				gameObject2 = gameObject3;
			}
			gameObject2.transform.position = pos;
			gameObject2.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * ((Alias(id) == null) ? gameObject.transform.localRotation : Quaternion.identity);
			gameObject2.transform.localScale = Vector3.one;
			MeshRenderer[] componentsInChildren = gameObject2.GetComponentsInChildren<MeshRenderer>();
			MeshRenderer[] array = componentsInChildren;
			foreach (MeshRenderer meshRenderer in array)
			{
				Material[] sharedMaterials = meshRenderer.sharedMaterials;
				Material[] array2 = new Material[sharedMaterials.Length];
				string text = Alias(id);
				bool flag = text != null && Resources.Load<Texture2D>("Kenney/" + text.Substring(0, text.IndexOf('/')) + "/Textures/colormap") != null;
				for (int j = 0; j < array2.Length; j++)
				{
					ref Material reference = ref array2[j];
					Material material;
					if (text != null)
					{
						material = (flag ? Kenney.Mat(text.Substring(0, text.IndexOf('/'))) : Kenney.ColorMat(text.Substring(0, text.IndexOf('/')), sharedMaterials[j]));
					}
					else
					{
						material = PartMat(id, (sharedMaterials[j] != null) ? sharedMaterials[j].name.Split(' ')[0].ToLowerInvariant() : "", sharedMaterials[j]);
					}
					reference = material;
				}
				meshRenderer.sharedMaterials = array2;
				meshRenderer.shadowCastingMode = ShadowCastingMode.On;
			}
			if (componentsInChildren.Length == 0)
			{
				return gameObject2;
			}
			Bounds bounds = componentsInChildren[0].bounds;
			array = componentsInChildren;
			foreach (MeshRenderer meshRenderer2 in array)
			{
				bounds.Encapsulate(meshRenderer2.bounds);
			}
			float num = (byHeight ? bounds.size.y : Mathf.Max(bounds.size.x, bounds.size.z));
			if (num > 0.0001f)
			{
				gameObject2.transform.localScale = Vector3.one * (size / num);
			}
			bounds = componentsInChildren[0].bounds;
			array = componentsInChildren;
			foreach (MeshRenderer meshRenderer3 in array)
			{
				bounds.Encapsulate(meshRenderer3.bounds);
			}
			gameObject2.transform.position += Vector3.up * (pos.y - bounds.min.y);
			LODGroup component = gameObject2.GetComponent<LODGroup>();
			if (collider)
			{
				Renderer[] array3 = ((component != null && component.lodCount > 0) ? component.GetLODs()[0].renderers : null);
				float num2;
				if (id.Contains("stump"))
				{
					num2 = 0.55f;
				}
				else if (id.Contains("boulder") || id.Contains("rock") || id.Contains("tronc") || id.Contains("trunk"))
				{
					num2 = 0.8f;
				}
				else
				{
					num2 = ((id.Contains("barrel") || id.Contains("tyre")) ? 0.85f : 1f);
				}
				bool flag2 = bounds.size.y < 0.45f;
				array = componentsInChildren;
				foreach (MeshRenderer meshRenderer4 in array)
				{
					if (array3 == null || Array.IndexOf(array3, meshRenderer4) >= 0)
					{
						BoxCollider boxCollider = meshRenderer4.gameObject.AddComponent<BoxCollider>();
						if (num2 < 1f)
						{
							Vector3 size2 = boxCollider.size;
							_ = meshRenderer4.transform.lossyScale;
							Vector3 vector = meshRenderer4.transform.InverseTransformDirection(Vector3.up);
							boxCollider.size = new Vector3(size2.x * ((Mathf.Abs(vector.x) > 0.7f) ? 1f : num2), size2.y * ((Mathf.Abs(vector.y) > 0.7f) ? 1f : num2), size2.z * ((Mathf.Abs(vector.z) > 0.7f) ? 1f : num2));
						}
						if (flag2)
						{
							meshRenderer4.gameObject.layer = 8;
						}
					}
				}
			}
			GameObject go = gameObject2;
			Renderer[] rends = componentsInChildren;
			TuneLods(go, component, rends, bounds.size.magnitude);
			return gameObject2;
		}

		public static void TuneLods(GameObject go, LODGroup lg, Renderer[] rends, float size)
		{
			float num;
			if (size < 0.8f)
			{
				num = 0.022f;
			}
			else if (size < 2.5f)
			{
				num = 0.012f;
			}
			else
			{
				num = ((size < 8f) ? 0.006f : 0.0025f);
			}
			if (lg == null)
			{
				if (rends == null || rends.Length == 0)
				{
					return;
				}
				lg = go.AddComponent<LODGroup>();
				lg.SetLODs(new LOD[1]
				{
					new LOD(num, rends)
				});
			}
			else
			{
				LOD[] lODs = lg.GetLODs();
				int num2 = lODs.Length;
				if (num2 == 0)
				{
					return;
				}
				float num3 = ((size < 2.5f) ? 0.22f : 0.34f);
				for (int i = 0; i < num2; i++)
				{
					lODs[i].screenRelativeTransitionHeight = ((i == num2 - 1) ? num : Mathf.Max(num * 1.5f * (float)(num2 - i), num3 * Mathf.Pow(0.36f, i)));
					lODs[i].fadeTransitionWidth = 0.25f;
				}
				if (num2 > 1)
				{
					Renderer[] renderers = lODs[num2 - 1].renderers;
					foreach (Renderer renderer in renderers)
					{
						if (renderer != null)
						{
							renderer.shadowCastingMode = ShadowCastingMode.Off;
						}
					}
				}
				lg.SetLODs(lODs);
			}
			// un seul niveau : l'objet disparaît quand il ne fait plus que quelques points. Le fondu animé, partagé entre toutes les caméras,
			// ne se terminait jamais quand l'une le voyait et l'autre non : canapés, climatiseurs et chaises restaient troués de points.
			bool plusieurs = lg.lodCount > 1;
			lg.fadeMode = plusieurs ? LODFadeMode.CrossFade : LODFadeMode.None;
			lg.animateCrossFading = plusieurs;
			lg.RecalculateBounds();
		}
	}
}
