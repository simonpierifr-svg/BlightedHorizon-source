using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
	public static class IconFactory
	{
		private static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

		// côté des icônes en pixels (agrandi seulement par le codex)
		internal static int Taille = 192;

		private const int Layer = 31;

		private static readonly Dictionary<string, string> Models = new Dictionary<string, string>
		{
			{ "hachette", "hatchet" },
			{ "pioche", "picke_dirty_01" },
			{ "marteau", "cross_pein_hammer" },
			{ "pied_de_biche", "crowbar_01" },
			{ "pistolet", "X:pistolet" },
			{ "machette", "machete" },
			{ "batte", "baseball_bat" },
			{ "masse", "sledgehammer_01" },
			{ "fusil_chasse", "X:fusil_chasse" },
			{ "fusil_pompe", "X:fusil_pompe" },
			{ "fusil_a_pompe", "X:fusil_a_pompe" },
			{ "fusil_assaut", "X:fusil_assaut" },
			{ "arc", "X:arc" },
			{ "arbalete", "X:arbalete" },
			{ "fleche", "X:fleche" },
			{ "carreau", "X:carreau" },
			{ "conserve", "russian_food_cans_01" },
			{ "eau", "plastic_bottle_gallon" },
			{ "coffre", "wooden_crate_02" },
			{ "fourneau", "barrel_stove" },
			{ "feu", "stone_fire_pit" },
			{ "etabli", "WoodenTable_01" },
			{ "lit", "old_bed_frame" },
			{ "trousse", "medical_box" },
			{ "balles", "ammo_box" },
			{ "pierre", "boulder_01" },
			{ "caillou", "boulder_01" },
			{ "minerai", "rock_moss_set_01" },
			{ "bois", "dead_tree_trunk" },
			{ "ferraille", "barrel_03" },
			{ "hache_pierre", "wooden_axe" },
			{ "pioche_pierre", "picke_dirty_01" },
			{ "couteau_os", "machete" },
			{ "couteau", "machete" },
			{ "epee", "machete" },
			{ "massue_os", "baseball_bat" },
			{ "revolver", "X:revolver" },
			{ "pm", "X:pm" },
			{ "fusil_artisanal", "X:fusil_artisanal" },
			{ "grand_coffre", "wooden_military_crate" },
			{ "cache", "cardboard_box_01" },
			{ "carburant", "metal_jerrycan" },
			{ "lanterne", "vintage_oil_lamp" },
			{ "sacs_sable", "cement_bag" },
			{ "conserve_thon", "russian_food_cans_01" },
			{ "soufre_brut", "boulder_01" },
			{ "minerai_riche", "rock_moss_set_01" },
			{ "etabli_2", "steel_frame_shelves_01" },
			{ "etabli_3", "steel_frame_shelves_02" },
			{ "etabli_reparation", "portable_welding_cart" },
			{ "collecteur_eau", "barrel_03" },
			{ "tole", "rollershutter_door" },
			{ "panneau", "rollershutter_door" },
			{ "armoire_outils", "painted_wooden_cabinet" },
			{ "explosifs", "metal_jerrycan" },
			{ "champignon", "sf_cepe" },
			{ "champignon_cuit", "sf_cepe" },
			{ "amanite", "sf_amanite" },
			{ "serrure_code", "bh_lecteur" },
			{ "table_recherche", "bh_pupitre" },
			{ "excavatrice", "bh_pupitre" },
			{ "table_cartes", "round_wooden_table_01" },
			{ "monture_barque", "bh_barque" },
			{ "monture_ane", "V:ane" },
			{ "roue", "D:roue" }
		};

		/// Modèle 3D photographié pour l'icône d'un objet, ou null si l'icône est un simple médaillon dessiné.
		internal static string ModelOf(string id)
		{
			if (Propre(id))
			{
				return "bh_" + id;
			}
			return Models.TryGetValue(id, out var m) ? m : null;
		}

		// le carreau a son vrai modèle de projectile ; « bh_carreau » n'est qu'une ébauche
		private static bool Propre(string id)
		{
			return id != "carreau" && PropLibrary.Has("bh_" + id);
		}

		private static bool prewarmed;

		private static readonly List<string> retry = new List<string>();

		// toutes les icônes sont rendues d'un coup à la première demande (pendant le chargement) :
		// pas de saccade ni de second rendu HDRP en pleine partie quand on ramasse ou fabrique un objet
		private static void Prewarm()
		{
			if (prewarmed)
			{
				return;
			}
			prewarmed = true;
			int n = 0;
			foreach (ItemDef item in new List<ItemDef>(Items.All))
			{
				if (item != null && !string.IsNullOrEmpty(item.id) && !cache.ContainsKey(item.id))
				{
					Build(item.id);
					n++;
				}
			}
			// seconde passe : les icônes ratées pendant le préchauffage de la caméra (médaillons alors qu'un modèle existe)
			foreach (string rid in new List<string>(retry))
			{
				cache.Remove(rid);
				Build(rid);
			}
			retry.Clear();
			Debug.Log("Icônes préparées : " + n);
		}

		public static Texture2D Get(string id)
		{
			if (string.IsNullOrEmpty(id))
			{
				return null;
			}
			if (cache.TryGetValue(id, out var value) && value != null)
			{
				return value;
			}
			Prewarm();
			if (cache.TryGetValue(id, out value) && value != null)
			{
				return value;
			}
			return Build(id);
		}

		private static Texture2D Build(string id)
		{
			Texture2D value = null;
			// les tout premiers rendus de la caméra d'icônes HDRP peuvent sortir vides (préchauffage) :
			// on réessaie avant de se rabattre sur le médaillon
			if (Propre(id))
			{
				for (int t = 0; t < 4 && value == null; t++)
				{
					value = Render("bh_" + id, id);
				}
			}
			if (value == null && Kenney.On && Kenney.Held.TryGetValue(id, out var held) && Kenney.Has(held.path))
			{
				// même modèle que celui tenu en main dans le style arcade
				value = Render("K:" + held.path, id);
			}
			if (value == null && Models.TryGetValue(id, out var value2))
			{
				for (int t = 0; t < 4 && value == null; t++)
				{
					value = Render(value2, id);
				}
			}
			if (value == null)
			{
				if (!retry.Contains(id) && (Propre(id) || Models.ContainsKey(id)))
				{
					retry.Add(id);
				}
				value = Medallion(Items.Get(id));
			}
			value.name = "Icône " + id;
			cache[id] = value;
			return value;
		}

		private static Camera iconCam;

		// une seule caméra d'icônes, gardée désactivée et réutilisée (pas de caméra HDRP créée puis détruite à chaque icône)
		private static Camera IconCamera()
		{
			if (iconCam != null)
			{
				return iconCam;
			}
			GameObject gameObject3 = new GameObject("Appareil photo icônes");
			UnityEngine.Object.DontDestroyOnLoad(gameObject3);
			gameObject3.hideFlags = HideFlags.HideAndDontSave;
			Camera cam = gameObject3.AddComponent<Camera>();
			cam.enabled = false;
			cam.cullingMask = int.MinValue;
			cam.clearFlags = CameraClearFlags.Color;
			cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
			cam.orthographic = true;
			cam.nearClipPlane = 0.01f;
			cam.farClipPlane = 100f;
			HDAdditionalCameraData hDAdditionalCameraData = gameObject3.AddComponent<HDAdditionalCameraData>();
			hDAdditionalCameraData.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
			hDAdditionalCameraData.stopNaNs = true;
			hDAdditionalCameraData.customRenderingSettings = true;
			string[] array3 = new string[19] { "MotionBlur", "DepthOfField", "Decals", "AtmosphericScattering", "Volumetrics", "FilmGrain", "ChromaticAberration", "LensDistortion", "Vignette", "Dithering", "SSGI", "SSR", "SSAO", "ContactShadows", "ScreenSpaceShadows", "VolumetricClouds", "ReprojectionForVolumetrics", "LensFlareDataDriven", "LensFlareScreenSpace" };
			for (int i = 0; i < array3.Length; i++)
			{
				if (Enum.TryParse<FrameSettingsField>(array3[i], out var result))
				{
					hDAdditionalCameraData.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)result] = true;
					hDAdditionalCameraData.renderingPathCustomFrameSettings.SetEnabled(result, value: false);
				}
			}
			iconCam = cam;
			return cam;
		}

		public static bool Trace;

		private static Texture2D Render(string model, string id)
		{
			GameObject gameObject = null;
			if (model.StartsWith("X:"))
			{
				gameObject = HeldModels.Weapon(model.Substring(2));
			}
			else if (model == "V:ane")
			{
				gameObject = Vehicle.AneSeul();
			}
			else if (model.StartsWith("D:"))
			{
				gameObject = Deployable.Model(model.Substring(2), new Vector3(0f, -1000f, 0f), 0f, null, false);
			}
			else if (model.StartsWith("K:"))
			{
				gameObject = Kenney.Spawn(model.Substring(2));
			}
			else if (model.StartsWith("W:"))
			{
				GameObject gameObject2 = Resources.Load<GameObject>("Weapons/" + model.Substring(2));
				if (gameObject2 != null)
				{
					gameObject = UnityEngine.Object.Instantiate(gameObject2);
				}
			}
			else
			{
				gameObject = PropLibrary.Spawn(model, new Vector3(0f, -1000f, 0f), 35f, 1f, null, collider: false);
			}
			if (gameObject == null)
			{
				return null;
			}
			gameObject.transform.position = new Vector3(5000f, -1000f, 5000f);
			gameObject.transform.rotation = Quaternion.identity;
			Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>(includeInactive: true);
			int i;
			for (i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].gameObject.layer = 31;
			}
			Renderer[] componentsInChildren2 = gameObject.GetComponentsInChildren<Renderer>();
			if (componentsInChildren2.Length == 0)
			{
				UnityEngine.Object.DestroyImmediate(gameObject);
				return null;
			}
			Renderer[] array;
			if (id == "soufre_brut" && !model.StartsWith("bh_"))
			{
				array = componentsInChildren2;
				foreach (Renderer obj in array)
				{
					Material material = new Material(obj.sharedMaterial);
					material.SetColor("_BaseColor", new Color(1.05f, 0.92f, 0.45f));
					obj.sharedMaterial = material;
				}
			}
			if (id == "minerai_riche" && !model.StartsWith("bh_"))
			{
				array = componentsInChildren2;
				foreach (Renderer obj2 in array)
				{
					Material material2 = new Material(obj2.sharedMaterial);
					material2.SetColor("_BaseColor", new Color(0.7f, 0.62f, 0.6f));
					obj2.sharedMaterial = material2;
				}
			}
			if (id == "minerai" && !model.StartsWith("bh_"))
			{
				array = componentsInChildren2;
				foreach (Renderer obj3 in array)
				{
					Material material3 = new Material(obj3.sharedMaterial);
					material3.SetColor("_BaseColor", new Color(0.85f, 0.6f, 0.45f));
					obj3.sharedMaterial = material3;
				}
			}
			Bounds bounds = componentsInChildren2[0].bounds;
			array = componentsInChildren2;
			foreach (Renderer renderer in array)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			Vector3 vector = bounds.size;
			gameObject.transform.rotation = Quaternion.identity;
			bool flag = false;
			bool plat = false;
			if (model.StartsWith("V:") || model == "D:roue")
			{
				// monture et roue : debout, de trois quarts
				gameObject.transform.rotation = Quaternion.Euler(0f, model == "V:ane" ? 82f : -32f, 0f);
			}
			else if (model == "stone_fire_pit")
			{
				// modèle enregistré couché : sans ce redressement, l'icône montrait le dessous du foyer
				gameObject.transform.rotation = Quaternion.Euler(0f, 30f, 0f) * Quaternion.Euler(-90f, 0f, 0f);
			}
			else if (model.StartsWith("bh_"))
			{
				if (vector.z > vector.x && vector.z >= vector.y)
				{
					gameObject.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
					vector = new Vector3(vector.z, vector.y, vector.x);
				}
				float[] array2 = new float[3] { vector.x, vector.y, vector.z };
				Array.Sort(array2);
				ItemDef itemDef = Items.Get(id);
				flag = vector.x >= vector.y && vector.x > 2.2f * array2[1] && (itemDef == null || itemDef.kind != ItemKind.Deployable);
				// objet posé à plat (plan, carte, circuit, gants…) : vue plongeante, sinon on ne lit que sa tranche
				plat = !flag && vector.y < 0.3f * Mathf.Min(vector.x, vector.z);
				// meuble ou objet à poser : de trois quarts, avant vers la droite, pour montrer sa profondeur ; le reste de face
				bool volume = !plat && (id == "casque_os" || id == "batterie" || (itemDef != null && itemDef.kind == ItemKind.Deployable && !id.StartsWith("porte") && id != "serrure_code" && id != "panneau"));
				gameObject.transform.rotation = (flag ? Quaternion.Euler(0f, 0f, 38f) : Quaternion.Euler(0f, volume ? 2f : 30f, 0f)) * Quaternion.Euler(0f, 180f, 0f) * gameObject.transform.rotation;
			}
			else
			{
				if (vector.z > vector.x && vector.z >= vector.y)
				{
					gameObject.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
				}
				else if (vector.y > vector.x && vector.y > vector.z)
				{
					gameObject.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
				}
				flag = Mathf.Max(vector.x, Mathf.Max(vector.y, vector.z)) > 2.2f * Mathf.Min(vector.x, Mathf.Min(vector.y, vector.z)) && id != "pierre" && id != "caillou" && id != "minerai" && id != "soufre_brut" && id != "minerai_riche";
				gameObject.transform.rotation = (flag ? Quaternion.Euler(0f, 0f, 38f) : Quaternion.Euler(0f, 30f, 0f)) * gameObject.transform.rotation;
			}
			bounds = componentsInChildren2[0].bounds;
			array = componentsInChildren2;
			foreach (Renderer renderer2 in array)
			{
				bounds.Encapsulate(renderer2.bounds);
			}
			Camera cam = IconCamera();
			cam.enabled = false;
			Vector3 normalized = (flag ? new Vector3(-0.12f, 0.45f, -1f) : (plat ? new Vector3(-0.36f, 1f, -0.62f) : new Vector3(-0.5f, 0.6f, -0.7f))).normalized;
			// au-dessus et du côté éclairé : l'inverse montrait le dessous et le dos, dans l'ombre
			cam.transform.position = bounds.center + normalized * (bounds.extents.magnitude * 4f + 1f);
			cam.transform.LookAt(bounds.center);
			float num = float.MaxValue;
			float num2 = float.MinValue;
			float num3 = float.MaxValue;
			float num4 = float.MinValue;
			MeshFilter[] componentsInChildren3 = gameObject.GetComponentsInChildren<MeshFilter>();
			foreach (MeshFilter meshFilter in componentsInChildren3)
			{
				if (!(meshFilter.sharedMesh == null))
				{
					Bounds bounds2 = meshFilter.sharedMesh.bounds;
					for (int j = 0; j < 8; j++)
					{
						Vector3 position = meshFilter.transform.TransformPoint(bounds2.center + Vector3.Scale(bounds2.extents, new Vector3(((j & 1) != 0) ? 1 : (-1), ((j & 2) != 0) ? 1 : (-1), ((j & 4) != 0) ? 1 : (-1))));
						Vector3 vector2 = cam.transform.InverseTransformPoint(position);
						num = Mathf.Min(num, vector2.x);
						num2 = Mathf.Max(num2, vector2.x);
						num3 = Mathf.Min(num3, vector2.y);
						num4 = Mathf.Max(num4, vector2.y);
					}
				}
			}
			if (num == float.MaxValue)
			{
				for (int k = 0; k < 8; k++)
				{
					Vector3 position2 = bounds.center + Vector3.Scale(bounds.extents, new Vector3(((k & 1) != 0) ? 1 : (-1), ((k & 2) != 0) ? 1 : (-1), ((k & 4) != 0) ? 1 : (-1)));
					Vector3 vector3 = cam.transform.InverseTransformPoint(position2);
					num = Mathf.Min(num, vector3.x);
					num2 = Mathf.Max(num2, vector3.x);
					num3 = Mathf.Min(num3, vector3.y);
					num4 = Mathf.Max(num4, vector3.y);
				}
			}
			cam.transform.position += cam.transform.right * (num + num2) / 2f + cam.transform.up * (num3 + num4) / 2f;
			cam.orthographicSize = Mathf.Max(num2 - num, num4 - num3) / 2f * (flag ? 0.98f : 1.08f);
			GameObject gameObject4 = new GameObject("Lumière icône");
			Lights.Sun(gameObject4, new Color(1f, 0.93f, 0.84f), 52000f).shadows = LightShadows.None;
			gameObject4.transform.rotation = Quaternion.Euler(40f, 30f, 0f);
			GameObject gameObject5 = new GameObject("Contre-jour icône");
			Lights.Sun(gameObject5, new Color(0.7f, 0.8f, 1f), 18000f).shadows = LightShadows.None;
			gameObject5.transform.rotation = Quaternion.Euler(25f, -150f, 0f);
			i = (gameObject5.layer = 31);
			gameObject4.layer = i;
			RenderTexture rt = RenderTexture.GetTemporary(Taille, Taille, 24, RenderTextureFormat.ARGB32);
			cam.targetTexture = rt;
			Texture2D texture2D = null;
			try
			{
				if (Trace) Debug.Log("Icône : rendu " + id);
				cam.Render();
				if (Trace) Debug.Log("Icône : rendu fini " + id);
				Color32[] array4 = Grab();
				array = componentsInChildren2;
				for (i = 0; i < array.Length; i++)
				{
					array[i].enabled = false;
				}
				Color32[] array5 = Grab();
				array = componentsInChildren2;
				for (i = 0; i < array.Length; i++)
				{
					array[i].enabled = true;
				}
				texture2D = new Texture2D(Taille, Taille, TextureFormat.RGBA32, mipChain: false);
				Color32[] array6 = new Color32[array4.Length];
				bool flag2 = false;
				for (int l = 0; l < Taille; l++)
				{
					for (int m = 0; m < Taille; m++)
					{
						int num6 = l * Taille + m;
						float num7 = Mathf.Clamp01(((float)Mathf.Max(Mathf.Abs(array4[num6].r - array5[num6].r), Mathf.Max(Mathf.Abs(array4[num6].g - array5[num6].g), Mathf.Abs(array4[num6].b - array5[num6].b))) / 255f - 0.025f) * 9f);
						if (num7 > 0.5f)
						{
							flag2 = true;
						}
						float num8 = (float)l / (Taille - 1f);
						float num9 = (float)m / (Taille - 1f) - 0.5f;
						float num10 = num8 - 0.5f;
						float num11 = Mathf.Sqrt(num9 * num9 + num10 * num10);
						Color color = Color.Lerp(Color.Lerp(new Color(0.24f, 0.25f, 0.25f), new Color(0.11f, 0.15f, 0.21f), num8) * (1.12f - 0.55f * num11 * num11) + new Color(0.05f, 0.05f, 0.05f) * Mathf.Clamp01(1f - num11 * 2.2f), array4[num6], num7);
						color.a = 1f;
						array6[num6] = color;
					}
				}
				texture2D.SetPixels32(array6);
				texture2D.Apply();
				if (!flag2)
				{
					UnityEngine.Object.DestroyImmediate(texture2D);
					texture2D = null;
				}
			}
			catch
			{
				texture2D = null;
			}
			cam.targetTexture = null;
			RenderTexture.ReleaseTemporary(rt);
			UnityEngine.Object.DestroyImmediate(gameObject4);
			UnityEngine.Object.DestroyImmediate(gameObject5);
			UnityEngine.Object.DestroyImmediate(gameObject);
			return texture2D;
			Color32[] Grab()
			{
				cam.Render();
				RenderTexture active = RenderTexture.active;
				RenderTexture.active = rt;
				Texture2D texture2D2 = new Texture2D(Taille, Taille, TextureFormat.RGBA32, mipChain: false);
				texture2D2.ReadPixels(new Rect(0f, 0f, Taille, Taille), 0, 0);
				texture2D2.Apply();
				RenderTexture.active = active;
				Color32[] pixels = texture2D2.GetPixels32();
				UnityEngine.Object.DestroyImmediate(texture2D2);
				return pixels;
			}
		}

		private static Texture2D Medallion(ItemDef d)
		{
			Texture2D texture2D = new Texture2D(192, 192, TextureFormat.RGBA32, mipChain: false);
			Color32[] px = new Color32[36864];
			Color color = d?.tint ?? Color.gray;
			System.Random random = new System.Random(d?.id.GetHashCode() ?? 1);
			for (int i = 0; i < 192; i++)
			{
				for (int j = 0; j < 192; j++)
				{
					float num = ((float)j - 96f) / 80.64f;
					float num2 = ((float)i - 96f) / 80.64f;
					float num3 = Mathf.Sqrt(num * num + num2 * num2);
					if (num3 > 1f)
					{
						px[i * 192 + j] = new Color32(0, 0, 0, 0);
						continue;
					}
					float num4 = Mathf.PerlinNoise((float)j * 0.09f + (float)(d?.id.Length ?? 0), (float)i * 0.09f) * 0.35f + 0.8f;
					float num5 = 1.05f - 0.35f * num3 + ((num2 > 0f) ? 0.08f : 0f);
					Color color2 = color * num4 * num5;
					color2.a = Mathf.Clamp01((1f - num3) * 12f);
					px[i * 192 + j] = color2;
				}
			}
			if (d != null)
			{
				if (d.id == "poudre" || d.id == "charbon")
				{
					for (int k = 0; k < 60; k++)
					{
						Dot(32 + random.Next(64), 32 + random.Next(64), 2 + random.Next(3), (d.id == "poudre") ? new Color(0.55f, 0.55f, 0.5f) : new Color(0.12f, 0.12f, 0.12f));
					}
				}
				if (d.id == "pieces")
				{
					for (int l = 0; l < 12; l++)
					{
						float f = (float)l / 12f * 6.283f;
						Dot(64 + (int)(Mathf.Cos(f) * 28f), 64 + (int)(Mathf.Sin(f) * 28f), 7, new Color(0.85f, 0.7f, 0.3f));
					}
				}
				if (d.id == "bandage")
				{
					for (int m = 40; m < 88; m++)
					{
						for (int n = 30; n < 98; n++)
						{
							if ((n + m) / 6 % 2 == 0)
							{
								px[m * 192 + n] = new Color(0.95f, 0.93f, 0.88f);
							}
						}
					}
				}
				if (d.id == "inhibiteur")
				{
					for (int num6 = 58; num6 < 70; num6++)
					{
						for (int num7 = 24; num7 < 104; num7++)
						{
							px[num6 * 192 + num7] = ((num7 > 90) ? new Color(0.8f, 0.8f, 0.85f) : new Color(0.75f, 0.55f, 0.95f));
						}
					}
				}
				if (d.id == "lance" || d.id == "plan")
				{
					for (int num8 = 0; num8 < 90; num8++)
					{
						Dot(20 + num8, 20 + num8, 3, (d.id == "lance") ? new Color(0.55f, 0.42f, 0.28f) : new Color(0.85f, 0.95f, 1f));
					}
				}
				if (d.id == "tissu")
				{
					for (int num9 = 0; num9 < 192; num9++)
					{
						for (int num10 = 0; num10 < 192; num10++)
						{
							if (px[num9 * 192 + num10].a > 0 && (num10 % 8 == 0 || num9 % 8 == 0))
							{
								px[num9 * 192 + num10] = new Color(0.55f, 0.5f, 0.4f);
							}
						}
					}
				}
				if (d.id.StartsWith("porte"))
				{
					for (int num11 = 26; num11 < 102; num11++)
					{
						for (int num12 = 40; num12 < 88; num12++)
						{
							px[num11 * 192 + num12] = (((num12 - 40) % 12 == 0) ? new Color(0.15f, 0.12f, 0.1f) : (color * 0.9f));
						}
					}
				}
			}
			texture2D.SetPixels32(px);
			texture2D.Apply();
			return texture2D;
			void Dot(int cx, int cy, int rr, Color col)
			{
				for (int num13 = cy - rr; num13 <= cy + rr; num13++)
				{
					for (int num14 = cx - rr; num14 <= cx + rr; num14++)
					{
						if (num14 >= 0 && num13 >= 0 && num14 < 192 && num13 < 192 && (num14 - cx) * (num14 - cx) + (num13 - cy) * (num13 - cy) <= rr * rr)
						{
							px[num13 * 192 + num14] = col;
						}
					}
				}
			}
		}
	}
}
