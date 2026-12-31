using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	public static class HeldModels
	{
		public static bool NoOrient;

		public static bool SansMasque;

		public static readonly Dictionary<string, Vector3> KenneyRot = new Dictionary<string, Vector3>
		{
			{
				"hachette",
				new Vector3(0f, 0f, 90f)
			},
			{
				"hache_pierre",
				new Vector3(0f, 0f, 90f)
			},
			{
				"pioche",
				new Vector3(0f, 0f, 90f)
			},
			{
				"pioche_pierre",
				new Vector3(0f, 0f, 90f)
			},
			{
				"marteau",
				new Vector3(0f, 0f, 90f)
			},
			{
				"masse",
				new Vector3(0f, 0f, 90f)
			},
			{
				"pied_de_biche",
				new Vector3(0f, 0f, 90f)
			},
			{
				"machette",
				new Vector3(0f, 0f, 90f)
			},
			{
				"couteau_os",
				new Vector3(0f, 0f, 90f)
			},
			{
				"epee",
				new Vector3(0f, 0f, 90f)
			},
			{
				"arc",
				new Vector3(-90f, 0f, 0f)
			},
			{
				"arbalete",
				new Vector3(0f, 180f, 0f)
			}
		};

		public static GameObject Create(string id, Transform parent)
		{
			ItemDef itemDef = Items.Get(id);
			if (itemDef == null)
			{
				return null;
			}
			GameObject gameObject = null;
			float num = 0.3f;
			bool flag = false;
			bool flag2 = itemDef.kind != ItemKind.Wear && itemDef.kind != ItemKind.Deployable && itemDef.kind != ItemKind.Gun;
			bool flag3 = Kenney.On && Kenney.Held.TryGetValue(id, out (string, float) value) && Kenney.Has(value.Item1);
			if (flag3)
			{
				GameObject gameObject2 = Kenney.Spawn(Kenney.Held[id].path);
				num = Kenney.Held[id].len;
				if (gameObject2 != null)
				{
					gameObject = new GameObject(gameObject2.name);
					gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
				}
			}
			else if (((id != "torche") & flag2) && !ArrowModel.Is(id) && PropLibrary.Has("bh_" + id))
			{
				gameObject = Prop("bh_" + id);
				Vector3 vector = PropLibrary.NativeDims("bh_" + id);
				num = Mathf.Max(vector.x, Mathf.Max(vector.y, vector.z));
				float seule = PieceEnMain.Isoler(id, gameObject, Mathf.Max(vector.x, vector.z));
				num = (seule > 0f) ? seule : num;
				flag = true;
				if (itemDef.kind != ItemKind.Melee && itemDef.kind != ItemKind.Tool)
				{
					num = Mathf.Min(num, 0.3f);
				}
				if (id == "bandage")
				{
					// la bande déroulée du modèle posé au sol traverserait la paume : en main, le rouleau seul
					num = 0.066f;
					foreach (MeshFilter mf in gameObject.GetComponentsInChildren<MeshFilter>())
					{
						if (mf.sharedMesh != null && mf.sharedMesh.subMeshCount > 1)
						{
							Mesh roll = Object.Instantiate(mf.sharedMesh);
							roll.SetTriangles(System.Array.Empty<int>(), 0);
							int[] used = roll.triangles;
							Vector3[] v = roll.vertices;
							Bounds tight = new Bounds(v[used[0]], Vector3.zero);
							foreach (int k in used)
							{
								tight.Encapsulate(v[k]);
							}
							roll.bounds = tight;
							mf.sharedMesh = roll;
							// gaze écrue, à peine salie : le blanc pur du modèle éblouissait dans la main
							Material gaze = Mats.Lit(new Color(0.5f, 0.45f, 0.36f), 0.08f);
							if (mf.TryGetComponent(out MeshRenderer mr))
							{
								Material[] ms = mr.sharedMaterials;
								if (ms.Length > 1 && ms[1] != null && ms[1].HasProperty("_NormalMap") && ms[1].GetTexture("_NormalMap") != null)
								{
									gaze.SetTexture("_NormalMap", ms[1].GetTexture("_NormalMap"));
									gaze.EnableKeyword("_NORMALMAP");
									gaze.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
								}
								for (int m = 0; m < ms.Length; m++)
								{
									ms[m] = gaze;
								}
								mr.sharedMaterials = ms;
							}
						}
					}
				}
				if (id == "molotov")
				{
					ParticleSystem particleSystem = Gore.Fire(gameObject.transform, new Vector3(0f, vector.y * 0.97f, 0f));
					if (particleSystem != null)
					{
						particleSystem.transform.localScale = Vector3.one * 0.15f;
						particleSystem.Play();
					}
				}
			}
			else
			{
				switch (id)
				{
				case "hachette":
					gameObject = Prop("hatchet");
					num = 0.5f;
					break;
				case "pioche":
					gameObject = Prop("picke_dirty_01");
					num = 0.75f;
					break;
				case "marteau":
					gameObject = Prop("cross_pein_hammer");
					num = 0.36f;
					break;
				case "pied_de_biche":
					gameObject = Prop("crowbar_01");
					num = 0.62f;
					break;
				case "machette":
					gameObject = Prop("machete");
					num = 0.55f;
					break;
				case "batte":
					gameObject = Prop("baseball_bat");
					num = 0.84f;
					break;
				case "masse":
					gameObject = Prop("sledgehammer_01");
					num = 0.9f;
					break;
				case "arc":
					// origine au centre de la poignée, +Z vers la cible : pas d'alignement automatique
					gameObject = BowModel.Create().gameObject;
					num = 0f;
					break;
				case "fleche":
				case "fleche_os":
				case "fleche_feu":
					gameObject = Weapon(id);
					num = ArrowModel.Total;
					break;
				case "arbalete":
					// origine au centre de la poignée, comme pour l'arc
					gameObject = new GameObject("Arbalète tenue");
					CrossbowModel.Create(gameObject.transform).transform.localPosition = -CrossbowShape.Grip;
					num = 0f;
					break;
				case "carreau":
					gameObject = Weapon(id);
					num = ArrowModel.BoltTotal;
					break;
				case "fusil_a_pompe":
				case "fusil_chasse":
				case "fusil_assaut":
				case "fusil_pompe":
					gameObject = Weapon(id);
					num = id switch
					{
						"fusil_assaut" => 0.88f, 
						"fusil_a_pompe" => 1f, 
						"fusil_pompe" => 1.05f, 
						"fusil_chasse" => 1.18f, 
						_ => 0.8f, 
					};
					break;
				case "pistolet":
				{
					gameObject = Weapon("pistolet");
					GameObject gameObject3 = ((gameObject == null) ? Resources.Load<GameObject>("Weapons/Pistol") : null);
					if (gameObject3 != null)
					{
						gameObject = Object.Instantiate(gameObject3);
						gameObject.name = "Pistolet";
					}
					num = 0.22f;
					break;
				}
				case "conserve":
					gameObject = Prop("russian_food_cans_01");
					num = 0.12f;
					break;
				case "eau":
					gameObject = Prop("plastic_bottle_gallon");
					num = 0.26f;
					break;
				case "champignon":
				case "champignon_cuit":
					gameObject = Prop("sf_cepe");
					num = 0.13f;
					break;
				case "amanite":
					gameObject = Prop("sf_amanite");
					num = 0.17f;
					break;
				case "trousse":
					gameObject = Prop("medical_box");
					num = 0.26f;
					break;
				case "carburant":
				{
					// jerrican porté par la barre du milieu : l'origine est au creux de la poignée, bec vers l'avant
					GameObject can = Prop("metal_jerrycan");
					if (can != null)
					{
						gameObject = new GameObject("Jerrican");
						can.transform.SetParent(gameObject.transform, worldPositionStays: false);
						can.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
						// PropLibrary ramène la largeur à 1 m : on revient à la taille réelle (35 cm)
						can.transform.localScale *= 0.35f;
						can.transform.localPosition = new Vector3(-0.0027f, -0.443f, 0.01f);
					}
					num = 0f;
					break;
				}
				case "serrure_code":
					gameObject = Prop("bh_lecteur");
					num = 0.14f;
					break;
				case "bouteille_air":
					gameObject = AirTank(itemDef.tint);
					num = 0f;
					break;
				case "pierre":
					gameObject = Prop("stone_01");
					num = 0.13f;
					break;
				case "caillou":
					gameObject = Prop("boulder_01");
					num = 0.13f;
					break;
				case "lance":
					gameObject = Stick(1.7f, 0.022f, Palette.Hex("6E5638"), tip: true);
					num = 0f;
					break;
				case "lance_pierre":
				{
					gameObject = Stick(1.75f, 0.023f, Palette.Hex("6E5638"), tip: true);
					num = 0f;
					MeshRenderer[] componentsInChildren3 = gameObject.GetComponentsInChildren<MeshRenderer>();
					foreach (MeshRenderer meshRenderer in componentsInChildren3)
					{
						if (meshRenderer.name.Contains("Capsule"))
						{
							meshRenderer.sharedMaterial = Prim.Mat(Palette.Hex("8C8A84"), 0.1f);
						}
					}
					break;
				}
				case "hache_pierre":
					gameObject = Prop("wooden_axe");
					num = 0.55f;
					break;
				case "pioche_pierre":
					gameObject = Prop("picke_dirty_01");
					num = 0.7f;
					break;
				case "couteau":
				case "couteau_os":
					gameObject = Prop("machete");
					num = 0.32f;
					break;
				case "epee":
					gameObject = Prop("machete");
					num = 0.85f;
					break;
				case "massue_os":
					gameObject = Prop("baseball_bat");
					num = 0.7f;
					break;
				case "torche":
					gameObject = PropLibrary.Has("bh_torche") ? RealTorch() : null;
					if (gameObject != null)
					{
						Vector3 vt = PropLibrary.NativeDims("bh_torche");
						num = Mathf.Max(vt.x, Mathf.Max(vt.y, vt.z));
						flag = true;
					}
					else
					{
						gameObject = Torch();
						num = 0f;
					}
					break;
				case "molotov":
					gameObject = new GameObject("Molotov");
					Thrown.Bottle(gameObject.transform);
					num = 0f;
					break;
				case "charge_artisanale":
				case "charge_demolition":
				{
					gameObject = new GameObject("Charge");
					Thrown.Charge(gameObject.transform, id == "charge_demolition");
					Light[] componentsInChildren = gameObject.GetComponentsInChildren<Light>();
					for (int i = 0; i < componentsInChildren.Length; i++)
					{
						Object.Destroy(componentsInChildren[i].gameObject);
					}
					ParticleSystem[] componentsInChildren2 = gameObject.GetComponentsInChildren<ParticleSystem>();
					for (int i = 0; i < componentsInChildren2.Length; i++)
					{
						Object.Destroy(componentsInChildren2[i].gameObject);
					}
					num = 0f;
					break;
				}
				case "grenade":
					gameObject = new GameObject("Grenade");
					Thrown.Grenade(gameObject.transform);
					num = 0f;
					break;
				case "revolver":
					gameObject = Weapon("revolver");
					num = 0.29f;
					break;
				case "pm":
					gameObject = Weapon("pm");
					num = 0.76f;
					break;
				case "fusil_artisanal":
					gameObject = Weapon("fusil_artisanal");
					num = 0.92f;
					break;
				case "bandage":
					gameObject = Roll();
					num = 0f;
					break;
				case "plan":
					gameObject = Sheet();
					num = 0f;
					break;
				case "inhibiteur":
					gameObject = Syringe();
					num = 0f;
					break;
				default:
					if (itemDef.kind == ItemKind.Resource || itemDef.kind == ItemKind.Ammo)
					{
						gameObject = Bundle(itemDef.tint);
						num = 0f;
					}
					break;
				}
			}
			if (gameObject == null)
			{
				return null;
			}
			GameObject gameObject4 = new GameObject("En main : " + itemDef.name);
			gameObject4.transform.SetPositionAndRotation(new Vector3(0f, -2000f, 0f), Quaternion.identity);
			gameObject.transform.SetParent(gameObject4.transform, worldPositionStays: false);
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = Vector3.one;
			Collider[] componentsInChildren4 = gameObject.GetComponentsInChildren<Collider>();
			for (int i = 0; i < componentsInChildren4.Length; i++)
			{
				Object.Destroy(componentsInChildren4[i]);
			}
			int num2;
			switch (id)
			{
			default:
				num2 = ((id == "pm") ? 1 : 0);
				break;
			case "fusil_chasse":
			case "fusil_pompe":
			case "fusil_a_pompe":
			case "fusil_assaut":
			case "arbalete":
			case "fusil_artisanal":
				num2 = 1;
				break;
			}
			bool flag4 = (byte)num2 != 0;
			bool flag5 = id == "pistolet" || id == "revolver";
			Quaternion quaternion = ((!NoOrient && HeldOrient.Table.TryGetValue(id, out (bool, float) value2)) ? (Quaternion.AngleAxis(value2.Item2, Vector3.forward) * (value2.Item1 ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity)) : Quaternion.identity);
			if (flag && id == "plan")
			{
				// la face dessinée vers l'œil
				quaternion = Quaternion.Euler(0f, 0f, 180f);
			}
			else if (flag && (id == "conserve" || id == "poudre"))
			{
				// boîte ouverte : tenue droite, elle ne se vide pas
				quaternion = Quaternion.Euler(-90f, 0f, 0f);
			}
			if (flag3)
			{
				bool flag6 = itemDef.kind == ItemKind.Gun;
				GameObject m = gameObject;
				float length = num;
				Quaternion fix = KenneyFix(id);
				float forward;
				if (id == "arc")
				{
					forward = 0.1f;
				}
				else
				{
					forward = (flag6 ? (num * ((id == "pistolet" || id == "revolver") ? 0.3f : 0.2f)) : (-1f));
				}
				Align(m, length, gun: false, fix, forward);
			}
			else if (flag)
			{
				Align(gameObject, num, gun: false, quaternion, (num > 0.35f) ? (num * 0.36f) : (-1f));
			}
			else if (num > 0f)
			{
				GameObject m2 = gameObject;
				float length2 = num;
				bool gun = flag5;
				Quaternion fix2 = (((flag4 | flag5) || id == "arc" || id == "arbalete") ? Fix(id) : quaternion);
				float forward2;
				if (id == "arc")
				{
					forward2 = 0.1f;
				}
				else
				{
					forward2 = (flag4 ? (num * 0.17f) : (-1f));
				}
				Align(m2, length2, gun, fix2, forward2);
			}
			gameObject4.transform.SetParent(parent, worldPositionStays: false);
			gameObject4.transform.localPosition = Vector3.zero;
			gameObject4.transform.localRotation = Quaternion.identity;
			gameObject4.transform.localScale = Vector3.one;
			Renderer[] componentsInChildren5 = gameObject4.GetComponentsInChildren<Renderer>();
			for (int i = 0; i < componentsInChildren5.Length; i++)
			{
				componentsInChildren5[i].shadowCastingMode = ShadowCastingMode.On;
			}
			return gameObject4;
		}

		public static bool HasEdge(string id)
		{
			return HeldOrient.Table.ContainsKey(id);
		}

		private static Quaternion KenneyFix(string id)
		{
			if (KenneyRot.TryGetValue(id, out var value))
			{
				return Quaternion.Euler(value);
			}
			if (!Kenney.Held.TryGetValue(id, out (string, float) value2) || !value2.Item1.StartsWith("Armes/blaster"))
			{
				return Quaternion.identity;
			}
			return Quaternion.Euler(0f, 180f, 0f);
		}

		private static GameObject Prop(string id)
		{
			return PropLibrary.Spawn(id, Vector3.zero, 0f, 1f, null, collider: false);
		}

		public static GameObject Weapon(string id)
		{
			if (id == "arc" || id == "arbalete" || ArrowModel.Is(id))
			{
				// modèles construits par le code, couchés le long de X (cadrage des icônes)
				GameObject holder = new GameObject(id);
				Transform model;
				if (id == "arc")
				{
					model = BowModel.Create(holder.transform).transform;
					model.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
				}
				else if (id == "arbalete")
				{
					CrossbowModel cross = CrossbowModel.Create(holder.transform);
					cross.Pose(1f, 0f);
					ArrowModel.Create("carreau", cross.transform).transform.localPosition = cross.Nock;
					model = cross.transform;
					model.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
				}
				else
				{
					model = ArrowModel.Create(id, holder.transform).transform;
					model.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
					model.localPosition = Vector3.left * (((id == "carreau") ? ArrowModel.BoltTotal : ArrowModel.Total) * 0.5f);
				}
				return holder;
			}
			GameObject gameObject = Resources.Load<GameObject>("Weapons/" + id + "/" + id);
			if (gameObject == null)
			{
				return null;
			}
			GameObject gameObject2 = Object.Instantiate(gameObject);
			gameObject2.name = id;
			Texture2D[] array = Resources.LoadAll<Texture2D>("Weapons/" + id);
			Renderer[] componentsInChildren = gameObject2.GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in componentsInChildren)
			{
				Material[] sharedMaterials = renderer.sharedMaterials;
				for (int j = 0; j < sharedMaterials.Length; j++)
				{
					string text = ((sharedMaterials[j] != null) ? sharedMaterials[j].name.ToLowerInvariant().Trim(' ', '_').Split(' ')[0] : "");
					Texture2D texture2D = null;
					Texture2D tex = null;
					Texture2D mask = null;
					Texture2D[] array2 = array;
					foreach (Texture2D texture2D2 in array2)
					{
						string text2 = texture2D2.name.ToLowerInvariant();
						if (text2.Contains("_" + text + "_") || text2.Contains("_base_") || text2.Contains("_material_"))
						{
							if (text2.EndsWith("_nor"))
							{
								tex = texture2D2;
							}
							else if (text2.EndsWith("_mask") && text2.Contains("_" + text + "_"))
							{
								mask = texture2D2;
							}
							else if (text2.EndsWith("_diff") && (texture2D == null || text2.Contains("_" + text + "_")))
							{
								texture2D = texture2D2;
							}
						}
					}
					Color value = ((sharedMaterials[j] != null && sharedMaterials[j].HasProperty("_BaseColor")) ? sharedMaterials[j].GetColor("_BaseColor") : Color.white);
					if (texture2D != null)
					{
						value = Color.white;
					}
					Material material = Mats.Lit(value, text.Contains("metal") ? 0.45f : 0.25f, text.Contains("metal") ? 0.6f : 0f);
					Mats.Albedo(material, texture2D);
					Mats.Normal(material, tex);
					if (mask != null && !SansMasque)
					{
						// métal et rugosité peints (armes photoréalistes)
						material.SetFloat("_Metallic", 1f);
						material.SetFloat("_Smoothness", 1f);
						Mats.Mask(material, mask, 0.7f, 1f);
					}
					sharedMaterials[j] = material;
				}
				renderer.sharedMaterials = sharedMaterials;
			}
			return gameObject2;
		}

		private static Quaternion Fix(string id)
		{
			return id switch
			{
				"fusil_chasse" => Quaternion.identity, 
				"fusil_assaut" => Quaternion.Euler(0f, 180f, 0f), // modèle canon vers l'arrière
				"arbalete" => Quaternion.Euler(0f, 0f, 180f) * Quaternion.Euler(0f, 180f, 0f), 
				"arc" => Quaternion.Euler(-90f, 0f, 0f), 
				// modèles exportés Z en haut : leur rotation de prefab est écrasée, ils se retrouvaient couchés sur le côté
				"revolver" or "pm" or "fusil_a_pompe" or "fusil_artisanal" => Quaternion.Euler(0f, 0f, 90f),
				_ => Quaternion.identity, 
			};
		}

		private static void Align(GameObject m, float length, bool gun, Quaternion fix = default(Quaternion), float forward = -1f)
		{
			Vector3 size = Bounds(m).size;
			if (!gun)
			{
				if (size.x >= size.y && size.x >= size.z)
				{
					m.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
				}
				else if (size.y >= size.x && size.y >= size.z)
				{
					m.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
				}
			}
			else
			{
				m.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
			}
			if (fix.w != 0f || fix.x != 0f || fix.y != 0f || fix.z != 0f)
			{
				m.transform.localRotation = fix * m.transform.localRotation;
			}
			Bounds bounds = Bounds(m);
			float a = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
			m.transform.localScale = Vector3.one * (length / Mathf.Max(a, 0.0001f));
			bounds = Bounds(m);
			Vector3 vector = m.transform.parent.InverseTransformPoint(bounds.center);
			m.transform.localPosition -= new Vector3(vector.x, vector.y, vector.z - ((forward >= 0f) ? forward : (gun ? 0.02f : (length * 0.42f))));
		}

		private static Bounds Bounds(GameObject g)
		{
			// sans les flammes : leurs particules vivent dans le repère du monde, la boîte faisait 2 km et la torche ou le
			// molotov étaient réduits à un point invisible
			Renderer[] componentsInChildren = System.Array.FindAll(g.GetComponentsInChildren<Renderer>(), (Renderer r) => !(r is ParticleSystemRenderer));
			if (componentsInChildren.Length == 0)
			{
				return new Bounds(g.transform.position, Vector3.one * 0.1f);
			}
			Bounds bounds = componentsInChildren[0].bounds;
			Renderer[] array = componentsInChildren;
			foreach (Renderer renderer in array)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			return bounds;
		}

		// torche modélisée (bois + chiffon) : la flamme part du chiffon, quel que soit le sens du modèle
		private static GameObject RealTorch()
		{
			GameObject model = Prop("bh_torche");
			if (model == null)
			{
				return null;
			}
			// conteneur : le modèle y est tourné pour que le chiffon pointe vers +Z, comme l'ancienne torche
			GameObject gameObject = new GameObject("Torche");
			model.transform.SetParent(gameObject.transform, worldPositionStays: false);
			model.transform.localPosition = Vector3.zero;
			Vector3 tip = Vector3.zero;
			Vector3 dir = Vector3.right;
			bool found = false;
			foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>())
			{
				MeshRenderer mr = mf.GetComponent<MeshRenderer>();
				Mesh mesh = mf.sharedMesh;
				if (mr == null || mesh == null)
				{
					continue;
				}
				Material[] ms = mr.sharedMaterials;
				for (int k = 0; k < ms.Length && k < mesh.subMeshCount && !found; k++)
				{
					if (ms[k] == null || !ms[k].name.ToLowerInvariant().Contains("chiffon"))
					{
						continue;
					}
					Bounds b = mesh.GetSubMesh(k).bounds;
					Vector3 ext = mesh.bounds.extents;
					Vector3 axis = (ext.x >= ext.y && ext.x >= ext.z) ? Vector3.right : ((ext.y >= ext.z) ? Vector3.up : Vector3.forward);
					float sgn = Mathf.Sign(Vector3.Dot(b.center - mesh.bounds.center, axis));
					if (sgn == 0f)
					{
						sgn = 1f;
					}
					float half = Mathf.Abs(Vector3.Dot(b.extents, axis));
					Vector3 top = b.center + axis * sgn * half * 0.6f;
					tip = model.transform.InverseTransformPoint(mf.transform.TransformPoint(top));
					dir = model.transform.InverseTransformDirection(mf.transform.TransformDirection(axis * sgn)).normalized;
					found = true;
				}
				if (found)
				{
					break;
				}
			}
			model.transform.localRotation = Quaternion.FromToRotation(dir, Vector3.forward) * model.transform.localRotation;
			tip = model.transform.localRotation * tip;
			if (!found)
			{
				// matière unique : au milieu de la tête, mesuré sur le modèle tel qu'il est posé (il est agrandi à 1 m avant réglage)
				Bounds b = Bounds(gameObject);
				tip = gameObject.transform.InverseTransformPoint(b.center + Vector3.forward * b.extents.z * 0.74f);
			}
			ParticleSystem particleSystem = Gore.Fire(gameObject.transform, tip);
			if (particleSystem != null)
			{
				particleSystem.transform.localScale = Vector3.one * 0.3f;
				particleSystem.Play();
			}
			GameObject light = new GameObject("Lumière de la torche");
			light.transform.SetParent(gameObject.transform, worldPositionStays: false);
			light.transform.localPosition = tip + new Vector3(0f, 0.08f, 0.04f);
			Lights.Point(light, new Color(1f, 0.62f, 0.3f), 1100f, 14f, shadows: false);
			light.AddComponent<Flicker>();
			return gameObject;
		}

		private static GameObject Torch()
		{
			GameObject gameObject = Stick(0.55f, 0.02f, Palette.Hex("6E5638"), tip: false);
			gameObject.name = "Torche";
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Capsule);
			Object.Destroy(gameObject2.GetComponent<Collider>());
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			gameObject2.transform.localScale = new Vector3(0.06f, 0.07f, 0.06f);
			gameObject2.transform.localPosition = new Vector3(0f, 0f, 0.47f);
			gameObject2.GetComponent<MeshRenderer>().sharedMaterial = Prim.Mat(Palette.Hex("2A2420"), 0.05f);
			ParticleSystem particleSystem = Gore.Fire(gameObject.transform, new Vector3(0f, 0.02f, 0.5f));
			if (particleSystem != null)
			{
				particleSystem.transform.localScale = Vector3.one * 0.32f;
				particleSystem.Play();
			}
			GameObject gameObject3 = new GameObject("Lumière de la torche");
			gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject3.transform.localPosition = new Vector3(0f, 0.1f, 0.55f);
			Lights.Point(gameObject3, new Color(1f, 0.62f, 0.3f), 1100f, 14f, shadows: false);
			gameObject3.AddComponent<Flicker>();
			return gameObject;
		}

		private static GameObject Stick(float length, float radius, Color c, bool tip)
		{
			GameObject gameObject = new GameObject("Lance");
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			gameObject2.transform.localScale = new Vector3(radius * 2f, length / 2f, radius * 2f);
			gameObject2.transform.localPosition = new Vector3(0f, 0f, length * 0.3f);
			Texture2D tex = Resources.Load<Texture2D>("Textures/M_bark");
			Material material = Prim.Mat(c, 0.1f);
			Mats.Albedo(material, tex);
			gameObject2.GetComponent<MeshRenderer>().sharedMaterial = material;
			if (tip)
			{
				GameObject gameObject3 = GameObject.CreatePrimitive(PrimitiveType.Capsule);
				gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
				gameObject3.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
				gameObject3.transform.localScale = new Vector3(radius * 1.6f, 0.09f, radius * 1.6f);
				gameObject3.transform.localPosition = new Vector3(0f, 0f, length * 0.8f + 0.06f);
				gameObject3.GetComponent<MeshRenderer>().sharedMaterial = Prim.Mat(Palette.Hex("3E3426"), 0.2f);
			}
			return gameObject;
		}

		private static GameObject Roll()
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			gameObject.name = "Bandage";
			gameObject.transform.localScale = new Vector3(0.07f, 0.035f, 0.07f);
			GameObject gameObject2 = new GameObject("Bandage");
			gameObject.transform.SetParent(gameObject2.transform, worldPositionStays: false);
			gameObject.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
			gameObject.transform.localPosition = new Vector3(0f, 0f, 0.05f);
			gameObject.GetComponent<MeshRenderer>().sharedMaterial = Prim.Mat(Palette.Hex("E0DCD0"), 0.05f);
			return gameObject2;
		}

		private static GameObject Sheet()
		{
			GameObject gameObject = new GameObject("Plan");
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localScale = new Vector3(0.13f, 0.002f, 0.18f);
			gameObject2.transform.localPosition = new Vector3(-0.04f, 0.03f, 0.07f);
			gameObject2.transform.localRotation = Quaternion.Euler(-55f, 15f, 0f);
			gameObject2.GetComponent<MeshRenderer>().sharedMaterial = Prim.Mat(Palette.Hex("4F86A0"), 0.05f);
			return gameObject;
		}

		private static GameObject Syringe()
		{
			GameObject gameObject = new GameObject("Inhibiteur");
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			gameObject2.transform.localScale = new Vector3(0.022f, 0.06f, 0.022f);
			gameObject2.transform.localPosition = new Vector3(0f, 0f, 0.07f);
			Material sharedMaterial = Prim.Mat(Palette.Virus, 0.8f);
			gameObject2.GetComponent<MeshRenderer>().sharedMaterial = sharedMaterial;
			return gameObject;
		}

		// petite bouteille de plongée couchée le long de Z : corps peint, fond et ogive arrondis, robinet et manomètre
		private static GameObject AirTank(Color c)
		{
			GameObject g = new GameObject("Bouteille d'air");
			Material paint = Mats.Lit(c, 0.55f, 0.1f);
			Material chrome = Mats.Lit(new Color(0.72f, 0.73f, 0.74f), 0.75f, 1f);
			Material rubber = Mats.Lit(new Color(0.05f, 0.05f, 0.055f), 0.25f);
			Vector3 lie = new Vector3(90f, 0f, 0f);
			Prim.Part(PrimitiveType.Capsule, "Corps", new Vector3(0f, 0f, 0f), new Vector3(0.09f, 0.14f, 0.09f), paint, g.transform, lie);
			Prim.Part(PrimitiveType.Cylinder, "Socle", new Vector3(0f, 0f, -0.115f), new Vector3(0.096f, 0.028f, 0.096f), rubber, g.transform, lie);
			Prim.Part(PrimitiveType.Cylinder, "Bande", new Vector3(0f, 0f, 0.055f), new Vector3(0.0912f, 0.008f, 0.0912f), Mats.Lit(new Color(0.85f, 0.83f, 0.78f), 0.4f), g.transform, lie);
			Prim.Part(PrimitiveType.Cylinder, "Col", new Vector3(0f, 0f, 0.148f), new Vector3(0.028f, 0.014f, 0.028f), chrome, g.transform, lie);
			Prim.Part(PrimitiveType.Cube, "Robinet", new Vector3(0f, 0f, 0.17f), new Vector3(0.03f, 0.026f, 0.026f), chrome, g.transform);
			Prim.Part(PrimitiveType.Cylinder, "Molette", new Vector3(0.028f, 0f, 0.17f), new Vector3(0.026f, 0.01f, 0.026f), rubber, g.transform, new Vector3(0f, 0f, 90f));
			Prim.Part(PrimitiveType.Cylinder, "Manomètre", new Vector3(-0.024f, 0.004f, 0.172f), new Vector3(0.026f, 0.006f, 0.026f), chrome, g.transform);
			return g;
		}

		private static GameObject Bundle(Color c)
		{
			GameObject gameObject = new GameObject("Ressource");
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localScale = new Vector3(0.12f, 0.1f, 0.14f);
			gameObject2.transform.localPosition = new Vector3(0f, 0f, 0.06f);
			gameObject2.GetComponent<MeshRenderer>().sharedMaterial = Prim.Mat(c);
			return gameObject;
		}
	}
}
