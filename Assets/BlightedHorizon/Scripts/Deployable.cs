using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BlightedHorizon
{
	public class Deployable : NetworkBehaviour, IDamageable, IContainer
	{
		public static readonly List<Deployable> All = new List<Deployable>();

		public readonly NetworkVariable<FixedString32Bytes> kind = new NetworkVariable<FixedString32Bytes>();

		public readonly NetworkVariable<FixedString4096Bytes> contents = new NetworkVariable<FixedString4096Bytes>();

		public readonly NetworkVariable<bool> active = new NetworkVariable<bool>(value: false);

		public readonly NetworkVariable<float> health = new NetworkVariable<float>(200f);

		public readonly NetworkVariable<FixedString64Bytes> owner = new NetworkVariable<FixedString64Bytes>();

		public readonly NetworkVariable<ulong> ownerId = new NetworkVariable<ulong>(ulong.MaxValue);

		public readonly NetworkVariable<FixedString64Bytes> lockOwner = new NetworkVariable<FixedString64Bytes>();

		public readonly NetworkVariable<FixedString512Bytes> auth = new NetworkVariable<FixedString512Bytes>();

		public readonly NetworkVariable<FixedString32Bytes> code = new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Owner);

		public readonly NetworkVariable<bool> hasCode = new NetworkVariable<bool>(value: false);

		public readonly NetworkVariable<double> timer = new NetworkVariable<double>(0.0);

		public const string WorldOwner = "La Garde";

		private string pendingKind;

		private float tickT;

		private float lifeT;

		private Transform visual;

		private Transform doorPivot;

		private Light glow;

		private ParticleSystem flames;

		private string pendingContents;

		private string pendingOwner;

		private ulong pendingOwnerId = ulong.MaxValue;

		private readonly List<Transform> jaws = new List<Transform>();

		private Transform trapModel;

		private Vector3 trapScale;

		private float tick2;

		private float bagT;

		public const int Bet = 10;

		private static readonly int[] Wheel = new int[20]
		{
			0, 2, 0, 0, 3, 0, 0, 2, 0, 0,
			10, 0, 0, 0, 0, 0, 2, 0, 0, 0
		};

		private Transform wheelT;

		private float wheelAngle;

		private float wheelTarget;

		private bool spinning;

		private Transform chute;

		private float smokeT;

		private float tick2Smoke;

		private bool filled;

		private float relockT;

		private static readonly (string raw, string done)[] Cooks = new (string, string)[4]
		{
			("viande_crue", "viande_cuite"),
			("poisson_cru", "poisson_cuit"),
			("champignon", "champignon_cuit"),
			("eau_sale", "eau")
		};

		private int fuelTick;

		private int richTick;

		private static double Now => Events.NetworkTime;

		public bool Hacking
		{
			get
			{
				if (Kind == "caisse_verrouillee" && timer.Value > 0.0)
				{
					return Now < timer.Value;
				}
				return false;
			}
		}

		public bool Unlocked
		{
			get
			{
				if ((Kind == "caisse_verrouillee" || Kind == "largage") && timer.Value > 0.0)
				{
					return Now >= timer.Value;
				}
				return false;
			}
		}

		public bool Locked => lockOwner.Value.Length > 0;

		private FixedString32Bytes kindRead;

		private string kindText = "";

		// lu des dizaines de fois par image : le texte n'est refait que si la valeur change
		public string Kind
		{
			get
			{
				FixedString32Bytes value = kind.Value;
				if (!kindRead.Equals(value))
				{
					kindRead = value;
					kindText = value.ToString();
				}
				return kindText;
			}
		}

		public bool World => owner.Value.ToString() == "La Garde";

		public bool IsContainer
		{
			get
			{
				if (((!(Kind == "caisse_verrouillee") && !(Kind == "largage")) || !Unlocked) && !(Kind == "recycleur") && !(Kind == "excavatrice") && !(Kind == "coffre") && !(Kind == "fourneau") && !(Kind == "sac") && !(Kind == "feu") && !(Kind == "grand_coffre") && !(Kind == "cache") && !(Kind == "collecteur_eau") && !(Kind == "lanterne"))
				{
					return Kind == "armoire_outils";
				}
				return true;
			}
		}

		public bool IsDoor => Kind.StartsWith("porte");

		public int Slots
		{
			get
			{
				if (!(Kind == "recycleur") && !(Kind == "excavatrice") && !(Kind == "caisse_verrouillee") && !(Kind == "largage"))
				{
					if (!(Kind == "coffre"))
					{
						if (!(Kind == "grand_coffre") && !(Kind == "sac"))
						{
							if (!(Kind == "cache") && !(Kind == "fourneau") && !(Kind == "feu"))
							{
								if (!(Kind == "collecteur_eau"))
								{
									if (!(Kind == "lanterne"))
									{
										if (!(Kind == "armoire_outils"))
										{
											return 30;
										}
										return 24;
									}
									return 1;
								}
								return 4;
							}
							return 6;
						}
						return 36;
					}
					return 18;
				}
				return 12;
			}
		}

		public Vector3 Position => transform.position;

		public string Label
		{
			get
			{
				if (Items.Get(Kind) == null)
				{
					if (!(Kind == "sac"))
					{
						return Kind;
					}
					return "Sac";
				}
				return Items.Get(Kind).name;
			}
		}

		public Inventory View { get; private set; }

		public string Title => Label;

		public bool CanPut
		{
			get
			{
				if (Kind != "sac" && Kind != "largage")
				{
					return Kind != "caisse_verrouillee";
				}
				return false;
			}
		}

		public bool Valid
		{
			get
			{
				if (this != null)
				{
					return IsSpawned;
				}
				return false;
			}
		}

		public bool IsAuthorized(string who)
		{
			return auth.Value.ToString().Contains(";" + who + ";");
		}

		public bool CanAccess(string who)
		{
			if (!Locked || lockOwner.Value.ToString() == who)
			{
				return true;
			}
			if (hasCode.Value && IsAuthorized(who))
			{
				return true;
			}
			Deployable deployable = Raid.CupboardAt(transform.position);
			if (deployable != null)
			{
				return deployable.IsAuthorized(who);
			}
			return false;
		}

		private bool SenderCan(RpcParams p)
		{
			string who = NetBoot.PlayerName(p.Receive.SenderClientId);
			if (!(Kind == "armoire_outils"))
			{
				return CanAccess(who);
			}
			return IsAuthorized(who);
		}

		private void Deny(RpcParams p)
		{
			if (NetGame.I != null)
			{
				NetGame.I.ToastToRpc(hasCode.Value ? "Verrouillé par une serrure à code" : "Verrouillé par un cadenas", RpcTarget.Single(p.Receive.SenderClientId, RpcTargetUse.Temp));
			}
		}

		public static int BenchLevel(string kind)
		{
			return kind switch
			{
				"etabli_3" => 3, 
				"etabli_2" => 2, 
				"etabli" => 1, 
				_ => 0, 
			};
		}

		public void Setup(string k, string initialContents = "", string ownerName = "", ulong ownerClient = ulong.MaxValue)
		{
			pendingKind = k;
			pendingContents = initialContents;
			pendingOwner = ownerName;
			pendingOwnerId = ownerClient;
		}

		public void Take(int slot)
		{
			TakeRpc(slot);
		}

		public void TakeAll()
		{
			TakeAllRpc();
		}

		public void Put(int fromSlot, int toSlot)
		{
			PlayerController localPlayer = GameManager.I.LocalPlayer;
			if (localPlayer == null)
			{
				return;
			}
			Inventory inv = localPlayer.Inventory.inv;
			if (fromSlot >= 0 && fromSlot < inv.slots.Length && !inv.slots[fromSlot].IsEmpty)
			{
				if (!localPlayer.IsServer)
				{
					inv.slots[fromSlot] = default;
					inv.Notify();
				}
				PutRpc(fromSlot, toSlot);
			}
		}

		public override void OnNetworkSpawn()
		{
			if (IsServer)
			{
				kind.Value = pendingKind ?? "coffre";
				contents.Value = pendingContents ?? "";
				owner.Value = pendingOwner ?? "";
				ownerId.Value = pendingOwnerId;
				NetworkVariable<float> networkVariable = health;
				float value;
				if (Kind == "armoire_outils")
				{
					value = 1000f;
				}
				else if (Kind == "porte_metal")
				{
					value = 1200f;
				}
				else if (Kind == "porte_bois")
				{
					value = 300f;
				}
				else if (Kind == "sacs_sable")
				{
					value = 1500f;
				}
				else if (Kind == "barricade_piques")
				{
					value = 600f;
				}
				else
				{
					value = ((Kind == "piege") ? 150f : 200f);
				}
				networkVariable.Value = value;
				if (Kind == "piege")
				{
					active.Value = true;
				}
			}
			All.Add(this);
			View = new Inventory(Slots);
			View.Deserialize(contents.Value.ToString());
			NetworkVariable<FixedString4096Bytes> networkVariable2 = contents;
			networkVariable2.OnValueChanged = (NetworkVariable<FixedString4096Bytes>.OnValueChangedDelegate)Delegate.Combine(networkVariable2.OnValueChanged, (NetworkVariable<FixedString4096Bytes>.OnValueChangedDelegate)((FixedString4096Bytes a, FixedString4096Bytes b) =>
			{
				View.Deserialize(b.ToString());
				if (InventoryUI.I != null)
				{
					InventoryUI.I.RefreshContainer(this);
				}
			}));
			NetworkVariable<bool> networkVariable3 = active;
			networkVariable3.OnValueChanged = (NetworkVariable<bool>.OnValueChangedDelegate)Delegate.Combine(networkVariable3.OnValueChanged, (NetworkVariable<bool>.OnValueChangedDelegate)((bool a, bool b) =>
			{
				ApplyState();
			}));
			BuildVisual();
			ApplyState();
		}

		public override void OnNetworkDespawn()
		{
			All.Remove(this);
			if (InventoryUI.I != null)
			{
				InventoryUI.I.CloseContainerIf(this);
			}
		}

		public static Vector3 Footprint(string kind)
		{
			return kind switch
			{
				"coffre" => new Vector3(0.95f, 0.6f, 0.65f), 
				"fourneau" => new Vector3(0.85f, 1.4f, 0.85f), 
				"table_recherche" => new Vector3(1.4f, 1f, 0.7f), 
				"feu" => new Vector3(1.3f, 0.4f, 1.3f), 
				"etabli" => new Vector3(1.8f, 0.9f, 0.8f), 
				"lit" => new Vector3(0.9f, 0.5f, 2f), 
				"grand_coffre" => new Vector3(1.2f, 0.8f, 0.8f), 
				"cache" => new Vector3(0.6f, 0.35f, 0.45f), 
				"sac_couchage" => new Vector3(0.8f, 0.2f, 1.9f), 
				"lanterne" => new Vector3(0.3f, 0.5f, 0.3f), 
				"barricade_piques" => new Vector3(2.2f, 1.4f, 0.9f), 
				"sacs_sable" => new Vector3(2f, 0.9f, 0.7f), 
				"piege" => new Vector3(0.7f, 0.15f, 0.7f), 
				"collecteur_eau" => new Vector3(1.1f, 1.6f, 1.1f), 
				"etabli_2" => new Vector3(1.8f, 1f, 0.8f), 
				"etabli_3" => new Vector3(1.4f, 1f, 1f), 
				"etabli_reparation" => new Vector3(1f, 1.6f, 0.9f), 
				"armoire_outils" => new Vector3(0.9f, 1.9f, 0.6f), 
				"recycleur" => new Vector3(1.8f, 1.9f, 1.3f), 
				"comptoir" => new Vector3(2.4f, 1.2f, 0.9f), 
				"roue" => new Vector3(1.6f, 3.4f, 0.8f), 
				"table_cartes" => new Vector3(1.9f, 0.9f, 1.3f), 
				"excavatrice" => new Vector3(1.2f, 1.2f, 0.8f), 
				"largage" => new Vector3(1.05f, 1.2f, 1.05f), 
				"caisse_verrouillee" => new Vector3(1.3f, 0.9f, 0.9f), 
				_ => new Vector3(1.08f, 2.18f, 0.07f), 
			};
		}

		public static GameObject Model(string kind, Vector3 pos, float yaw, Transform parent, bool colliders)
		{
			switch (kind)
			{
			case "roue":
				return WheelModel(pos, yaw, parent, colliders);
			case "table_cartes":
				return CardTableModel(pos, yaw, parent, colliders);
			case "excavatrice":
				if (!PropLibrary.Has("bh_pupitre"))
				{
					return PropLibrary.Spawn("bh_recycleur", pos, yaw, 1.2f, parent, colliders);
				}
				return PropLibrary.SpawnNative("bh_pupitre", pos, yaw, parent, colliders);
			default:
				if (kind != "feu" && kind != "lanterne" && kind != "sac" && kind != "etabli_reparation" && kind != "sac_couchage" && !kind.StartsWith("porte") && PropLibrary.Has("bh_" + kind))
				{
					float num;
					switch (kind)
					{
					case "sacs_sable":
						return SandbagWall(pos, yaw, parent, colliders);
					default:
						num = 0f;
						break;
					case "coffre":
						num = 0.95f;
						break;
					case "piege":
						num = 0.62f;
						break;
					case "barricade_piques":
						num = 2.2f;
						break;
					case "fourneau":
						num = 0.85f;
						break;
					}
					float num2 = num;
					GameObject gameObject = ((num2 > 0f) ? PropLibrary.Spawn("bh_" + kind, pos, yaw, num2, parent, colliders) : PropLibrary.SpawnNative("bh_" + kind, pos, yaw, parent, colliders));
					if (gameObject != null && kind == "piege")
					{
						gameObject.name = "Mâchoires";
						Collider[] componentsInChildren = gameObject.GetComponentsInChildren<Collider>();
						for (int i = 0; i < componentsInChildren.Length; i++)
						{
							UnityEngine.Object.Destroy(componentsInChildren[i]);
						}
					}
					return gameObject;
				}
				switch (kind)
				{
				case "coffre":
					return PropLibrary.Spawn("wooden_crate_02", pos, yaw, 0.95f, parent, colliders);
				case "fourneau":
					return PropLibrary.Spawn("barrel_stove", pos, yaw, 0.9f, parent, colliders, byHeight: true);
				case "feu":
					return PropLibrary.Spawn("stone_fire_pit", pos, yaw, 1.3f, parent, colliders);
				case "etabli":
					return PropLibrary.Spawn("WoodenTable_01", pos, yaw, 1.8f, parent, colliders);
				case "lit":
					return PropLibrary.Spawn("old_bed_frame", pos, yaw, 2f, parent, colliders);
				case "sac":
					return PropLibrary.Spawn("trashbag", pos, yaw, 0.6f, parent, colliders);
				case "grand_coffre":
					return PropLibrary.Spawn("wooden_military_crate", pos, yaw, 1.2f, parent, colliders);
				case "cache":
					return PropLibrary.Spawn("wooden_crate_02", pos, yaw, 0.6f, parent, colliders);
				case "lanterne":
					return PropLibrary.Has("bh_lanterne") ? PropLibrary.SpawnNative("bh_lanterne", pos, yaw, parent, colliders) : PropLibrary.Spawn("vintage_oil_lamp", pos, yaw, 0.45f, parent, colliders, byHeight: true);
				case "etabli_3":
					return PropLibrary.Spawn("tool_cart", pos, yaw, 1.4f, parent, colliders);
				case "etabli_reparation":
					return PropLibrary.Spawn("portable_welding_cart", pos, yaw, 1.5f, parent, colliders, byHeight: true);
				case "armoire_outils":
					return PropLibrary.Spawn(PropLibrary.Has("bh_armoire_outils") ? "bh_armoire_outils" : "painted_wooden_cabinet", pos, yaw, 1.85f, parent, colliders, byHeight: true);
				case "collecteur_eau":
					return WaterCollector(pos, yaw, parent, colliders);
				case "etabli_2":
				{
					GameObject gameObject2 = PropLibrary.Spawn("WoodenTable_01", pos, yaw, 1.8f, parent, colliders);
					if (gameObject2 == null)
					{
						return null;
					}
					Bounds bounds = new Bounds(gameObject2.transform.position, Vector3.zero);
					Renderer[] componentsInChildren2 = gameObject2.GetComponentsInChildren<Renderer>();
					foreach (Renderer renderer in componentsInChildren2)
					{
						bounds.Encapsulate(renderer.bounds);
					}
					PropLibrary.Spawn("bench_vice_01", new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.6f, 0f, 0f), yaw, 0.35f, gameObject2.transform, collider: false);
					return gameObject2;
				}
				case "sac_couchage":
					return Procedural(kind, pos, yaw, parent, colliders);
				case "barricade_piques":
					return Procedural(kind, pos, yaw, parent, colliders);
				case "sacs_sable":
					return Procedural(kind, pos, yaw, parent, colliders);
				case "piege":
					return Procedural(kind, pos, yaw, parent, colliders);
				default:
					return null;
				}
			}
		}

		private static GameObject Procedural(string kind, Vector3 pos, float yaw, Transform parent, bool colliders)
		{
			GameObject gameObject = new GameObject(kind);
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.position = pos;
			gameObject.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
			Material material = Prim.Mat(Color.white, 0.08f);
			Mats.Albedo(material, Resources.Load<Texture2D>("Textures/M_bark"));
			switch (kind)
			{
			case "sac_couchage":
				Prim.Part(PrimitiveType.Capsule, "Sac", new Vector3(0f, 0.09f, 0f), new Vector3(0.7f, 0.95f, 0.18f), Prim.Mat(Palette.Hex("4E5A44"), 0.1f), gameObject.transform, new Vector3(90f, 0f, 0f));
				Prim.Part(PrimitiveType.Cube, "Oreiller", new Vector3(0f, 0.12f, -0.78f), new Vector3(0.5f, 0.1f, 0.28f), Prim.Mat(Palette.Hex("8A8270"), 0.05f), gameObject.transform, Vector3.zero);
				break;
			case "barricade_piques":
			{
				for (int k = 0; k < 7; k++)
				{
					float x = -0.95f + (float)k * 0.32f;
					Prim.Part(PrimitiveType.Cylinder, "Pieu", new Vector3(x, 0.62f, 0.1f), new Vector3(0.12f, 0.75f, 0.12f), material, gameObject.transform, new Vector3(-35f + (float)(k % 2) * 8f, 0f, (float)(k - 3) * 2.5f));
					Prim.Part(PrimitiveType.Capsule, "Pointe", new Vector3(x, 1.22f, -0.32f), new Vector3(0.08f, 0.12f, 0.08f), Prim.Mat(Palette.Hex("6E5638"), 0.05f), gameObject.transform, new Vector3(-35f, 0f, 0f));
				}
				Prim.Part(PrimitiveType.Cylinder, "Traverse", new Vector3(0f, 0.35f, 0.32f), new Vector3(0.14f, 1.15f, 0.14f), material, gameObject.transform, new Vector3(0f, 0f, 90f));
				Prim.Part(PrimitiveType.Cylinder, "Traverse", new Vector3(0f, 0.75f, 0.12f), new Vector3(0.12f, 1.1f, 0.12f), material, gameObject.transform, new Vector3(0f, 0f, 90f));
				break;
			}
			case "sacs_sable":
			{
				Material mat = Prim.Mat(Palette.Hex("A89A70"), 0.05f);
				for (int l = 0; l < 3; l++)
				{
					for (int m = 0; m < 4 - ((l == 2) ? 1 : 0); m++)
					{
						Prim.Part(PrimitiveType.Capsule, "Sac", new Vector3(-0.75f + (float)m * 0.5f + (float)(l % 2) * 0.25f, 0.13f + (float)l * 0.26f, 0f), new Vector3(0.28f, 0.27f, 0.42f), mat, gameObject.transform, new Vector3(0f, 0f, 90f));
					}
				}
				break;
			}
			case "piege":
			{
				Material material2 = Prim.Mat(Palette.Hex("4A4642"), 0.35f);
				material2.SetFloat("_Metallic", 0.6f);
				Prim.Part(PrimitiveType.Cylinder, "Plateau", new Vector3(0f, 0.02f, 0f), new Vector3(0.55f, 0.015f, 0.55f), material2, gameObject.transform, Vector3.zero);
				GameObject gameObject2 = new GameObject("Mâchoire");
				gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
				gameObject2.transform.localPosition = new Vector3(-0.27f, 0.03f, 0f);
				GameObject gameObject3 = new GameObject("Mâchoire");
				gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
				gameObject3.transform.localPosition = new Vector3(0.27f, 0.03f, 0f);
				Transform[] array = new Transform[2] { gameObject2.transform, gameObject3.transform };
				foreach (Transform parent2 in array)
				{
					for (int j = 0; j < 6; j++)
					{
						Prim.Part(PrimitiveType.Cube, "Dent", new Vector3(0f, 0.08f, -0.25f + (float)j * 0.1f), new Vector3(0.02f, 0.16f, 0.04f), material2, parent2, Vector3.zero);
					}
				}
				break;
			}
			}
			Collider[] componentsInChildren = gameObject.GetComponentsInChildren<Collider>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				UnityEngine.Object.Destroy(componentsInChildren[i]);
			}
			if (colliders && kind != "piege")
			{
				BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
				boxCollider.center = new Vector3(0f, (boxCollider.size = Footprint(kind)).y / 2f, 0f);
			}
			return gameObject;
		}

		private static GameObject SandbagWall(Vector3 pos, float yaw, Transform parent, bool colliders)
		{
			GameObject gameObject = new GameObject("sacs_sable");
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.position = pos;
			gameObject.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
			for (int i = 0; i < 2; i++)
			{
				for (int j = 0; j < 2; j++)
				{
					GameObject gameObject2 = PropLibrary.Spawn("bh_sacs_sable", pos, yaw + ((j == 1) ? 180f : 0f), 2f - (float)i * 0.15f, gameObject.transform, collider: false);
					if (!(gameObject2 == null))
					{
						Bounds bounds = new Bounds(gameObject2.transform.position, Vector3.zero);
						Renderer[] componentsInChildren = gameObject2.GetComponentsInChildren<Renderer>();
						foreach (Renderer renderer in componentsInChildren)
						{
							bounds.Encapsulate(renderer.bounds);
						}
						gameObject2.transform.localPosition = new Vector3((float)i * 0.08f, (float)i * bounds.size.y * 0.82f, ((float)j - 0.5f) * 0.3f);
					}
				}
			}
			if (colliders)
			{
				BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
				boxCollider.center = new Vector3(0f, (boxCollider.size = Footprint("sacs_sable")).y / 2f, 0f);
			}
			return gameObject;
		}

		private static GameObject WaterCollector(Vector3 pos, float yaw, Transform parent, bool colliders)
		{
			GameObject gameObject = PropLibrary.Spawn("barrel_03", pos, yaw, 0.9f, parent, colliders, byHeight: true);
			if (gameObject == null)
			{
				return null;
			}
			Material material = Prim.Mat(Palette.Hex("4E5E4A"), 0.25f);
			Mats.DoubleSided(material);
			Bounds bounds = new Bounds(gameObject.transform.position, Vector3.zero);
			Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in componentsInChildren)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			Transform transform = Prim.Part(PrimitiveType.Cylinder, "Bâche", Vector3.zero, new Vector3(1.1f, 0.03f, 1.1f), material, gameObject.transform, Vector3.zero);
			transform.transform.position = new Vector3(bounds.center.x, bounds.max.y + 0.25f, bounds.center.z);
			transform.transform.localScale = new Vector3(1.1f, 0.03f, 1.1f) / Mathf.Max(0.01f, gameObject.transform.lossyScale.x);
			Collider[] componentsInChildren2 = transform.GetComponentsInChildren<Collider>();
			for (int i = 0; i < componentsInChildren2.Length; i++)
			{
				UnityEngine.Object.Destroy(componentsInChildren2[i]);
			}
			return gameObject;
		}

		private void BuildVisual()
		{
			string text = Kind;
			GameObject gameObject = null;
			if (IsDoor)
			{
				BuildDoor(text == "porte_metal");
			}
			else
			{
				gameObject = Model(text, base.transform.position, base.transform.eulerAngles.y, base.transform, colliders: true);
			}
			if (text == "lit" && !PropLibrary.Has("bh_lit"))
			{
				AddMattress();
			}
			if (gameObject != null)
			{
				gameObject.transform.localRotation = Quaternion.identity;
				visual = gameObject.transform;
			}
			if (text == "lanterne")
			{
				GameObject gameObject2 = new GameObject("Lueur");
				gameObject2.transform.SetParent(base.transform, worldPositionStays: false);
				gameObject2.transform.localPosition = Vector3.up * 0.42f;
				glow = Lights.Point(gameObject2, new Color(1f, 0.7f, 0.38f), 0f, 13f, shadows: true);
				gameObject2.AddComponent<Flicker>();
			}
			if (text == "piege")
			{
				Transform[] componentsInChildren = base.transform.GetComponentsInChildren<Transform>();
				foreach (Transform transform in componentsInChildren)
				{
					if (transform.name == "Mâchoire")
					{
						jaws.Add(transform);
					}
					else if (transform.name == "Mâchoires")
					{
						trapModel = transform;
						trapScale = transform.localScale;
					}
				}
			}
			if (text == "feu" || text == "fourneau")
			{
				GameObject gameObject3 = new GameObject("Lueur");
				gameObject3.transform.SetParent(base.transform, worldPositionStays: false);
				gameObject3.transform.localPosition = (text == "feu") ? Vector3.up * 0.6f : new Vector3(0f, 0.35f, 0.62f);
				glow = Lights.Point(gameObject3, Palette.SunDusk, 0f, (text == "feu") ? 14f : 6f, shadows: true);
				if (text == "feu")
				{
					flames = Gore.Fire(base.transform, Vector3.up * 0.25f);
				}
			}
		}

		private void AddMattress()
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
			UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
			gameObject.name = "Matelas";
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			gameObject.transform.localPosition = new Vector3(0f, 0.45f, 0f);
			gameObject.transform.localScale = new Vector3(0.85f, 0.14f, 1.85f);
			gameObject.GetComponent<MeshRenderer>().sharedMaterial = Prim.Mat(Palette.Hex("4E5A44"), 0.05f);
		}

		private void BuildDoor(bool metal)
		{
			doorPivot = new GameObject("Charnière").transform;
			doorPivot.SetParent(transform, worldPositionStays: false);
			doorPivot.localPosition = new Vector3(-0.55f, 0f, 0f);
			string id = (metal ? "bh_porte_metal" : "bh_porte_bois");
			if (PropLibrary.Has(id))
			{
				GameObject gameObject = PropLibrary.Spawn(id, doorPivot.position, transform.eulerAngles.y, 2.18f, doorPivot, collider: true, byHeight: true);
				if (gameObject != null)
				{
					gameObject.transform.SetParent(doorPivot, worldPositionStays: true);
					gameObject.transform.localPosition = new Vector3(0.55f, 0f, 0f);
					// modèle refait dans Blender : poignée du côté opposé aux charnières
					gameObject.transform.localRotation = PropLibrary.Scanne(id) ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
					return;
				}
			}
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
			gameObject2.name = "Porte";
			gameObject2.transform.SetParent(doorPivot, worldPositionStays: false);
			gameObject2.transform.localPosition = new Vector3(0.55f, 1.1f, 0f);
			gameObject2.transform.localScale = new Vector3(1.08f, 2.18f, 0.07f);
			Texture2D tex = Resources.Load<Texture2D>("Textures/" + (metal ? "M_corrugated" : "M_planks"));
			Material material = Prim.Mat(Color.white, metal ? 0.3f : 0.08f);
			Mats.Albedo(material, tex);
			if (metal)
			{
				material.SetFloat("_Metallic", 0.4f);
			}
			gameObject2.GetComponent<MeshRenderer>().sharedMaterial = material;
			GameObject gameObject3 = GameObject.CreatePrimitive(PrimitiveType.Cube);
			UnityEngine.Object.Destroy(gameObject3.GetComponent<Collider>());
			gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
			gameObject3.transform.localPosition = new Vector3(0.38f, 0f, 0.9f);
			gameObject3.transform.localScale = new Vector3(0.06f, 0.03f, 1.6f);
			gameObject3.GetComponent<MeshRenderer>().sharedMaterial = Prim.Mat(Palette.Hex("2A2C2E"), 0.5f);
		}

		private void ApplyState()
		{
			if (doorPivot != null)
			{
				doorPivot.localRotation = Quaternion.Euler(0f, active.Value ? (-95f) : 0f, 0f);
			}
			if (flames != null)
			{
				if (active.Value)
				{
					flames.Play();
				}
				else
				{
					flames.Stop();
				}
			}
			foreach (Transform jaw in jaws)
			{
				Transform transform = jaw;
				float z;
				if (active.Value)
				{
					z = ((jaw.localPosition.x < 0f) ? 80f : (-80f));
				}
				else
				{
					z = 0f;
				}
				transform.localRotation = Quaternion.Euler(0f, 0f, z);
			}
			if (trapModel != null)
			{
				trapModel.localScale = (active.Value ? trapScale : Vector3.Scale(trapScale, new Vector3(0.32f, 2.4f, 1f)));
			}
		}

		private void Update()
		{
			if (Kind == "largage")
			{
				FallVisual();
			}
			if (Kind == "roue")
			{
				WheelVisual();
			}
			if (glow != null)
			{
				glow.intensity = (active.Value ? (((Kind == "feu") ? 1500f : ((Kind == "lanterne") ? 900f : 400f)) * (0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 6f, transform.position.x))) : 0f);
			}
			if (!IsServer || !IsSpawned)
			{
				return;
			}
			if (Kind == "fourneau" && active.Value)
			{
				tickT -= Time.deltaTime;
				if (tickT <= 0f)
				{
					tickT = 2f;
					Smelt();
				}
			}
			if (Kind == "feu" && active.Value)
			{
				tickT -= Time.deltaTime;
				if (tickT <= 0f)
				{
					tickT = 6f;
					Cook();
				}
			}
			if (Kind == "recycleur" && active.Value)
			{
				tickT -= Time.deltaTime;
				if (tickT <= 0f)
				{
					tickT = 2.5f;
					RecycleOne();
				}
			}
			if (Kind == "excavatrice" && active.Value)
			{
				tickT -= Time.deltaTime;
				if (tickT <= 0f)
				{
					tickT = 5f;
					Dig();
				}
			}
			if (Kind == "sac")
			{
				lifeT += Time.deltaTime;
				bagT -= Time.deltaTime;
				if (lifeT > 1800f)
				{
					NetworkObject.Despawn();
				}
				else if (lifeT > 2f && bagT <= 0f)
				{
					bagT = 1f;
					if (View.Serialize().Length == 0)
					{
						NetworkObject.Despawn();
					}
				}
			}
			if (Kind == "largage")
			{
				lifeT += Time.deltaTime;
				if (lifeT > 2400f || (Unlocked && lifeT > 60f && contents.Value.Length == 0))
				{
					NetworkObject.Despawn();
				}
			}
			if (Kind == "caisse_verrouillee")
			{
				LockedCrateTick();
			}
			tick2 -= Time.deltaTime;
			if (tick2 > 0f)
			{
				return;
			}
			switch (Kind)
			{
			case "barricade_piques":
				tick2 = 0.6f;
				{
					foreach (Infected item in Infected.All)
					{
						if (item != null && !item.Dead && Vector3.Distance(item.transform.position, transform.position) < 1.5f)
						{
							item.Hit(9f, -1, sever: false, item.transform.position + Vector3.up, (item.transform.position - transform.position).normalized);
							DamageOnServer(2f);
							if (!IsSpawned)
							{
								break;
							}
						}
					}
					break;
				}
			case "piege":
				tick2 = 0.2f;
				if (!active.Value)
				{
					break;
				}
				foreach (Infected item2 in Infected.All)
				{
					if (item2 != null && !item2.Dead && Vector3.Distance(item2.transform.position, transform.position) < 0.75f)
					{
						item2.Hit(70f, -1, sever: false, transform.position + Vector3.up * 0.3f, Vector3.up);
						item2.Trap(4f);
						Snap();
						return;
					}
				}
				{
					foreach (Animal item3 in Animal.All)
					{
						if (item3 != null && !item3.Dead && Vector3.Distance(item3.transform.position, transform.position) < 0.9f)
						{
							item3.HitServeur(80f, transform.position + Vector3.up * 0.3f, Vector3.up);
							Snap();
							break;
						}
					}
					break;
				}
			case "lanterne":
				tick2 = 90f;
				if (active.Value)
				{
					Inventory inventory2 = new Inventory(Slots);
					inventory2.Deserialize(contents.Value.ToString());
					if (!inventory2.Remove("carburant", 1))
					{
						active.Value = false;
					}
					else
					{
						contents.Value = inventory2.Serialize();
					}
				}
				break;
			case "collecteur_eau":
			{
				tick2 = ((Weather.I != null && Weather.I.Rain > 0.3f) ? 15f : 50f);
				Inventory inventory = new Inventory(Slots);
				inventory.Deserialize(contents.Value.ToString());
				if (inventory.Count("eau") < 8)
				{
					inventory.Add("eau", 1);
					contents.Value = inventory.Serialize();
				}
				break;
			}
			default:
				tick2 = 2f;
				break;
			}
		}

		private void Snap()
		{
			active.Value = false;
			SnapRpc();
		}

		[Rpc(SendTo.Everyone)]
		private void SnapRpc()
		{
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Bang", transform.position, 1f, 25f, 0.1f, 1.4f);
				GameAudio.I.Play("Splat", transform.position, 0.8f, 18f);
			}
			Gore.Burst(transform.position + Vector3.up * 0.3f, Vector3.up, 25, 2.5f);
		
		}

		private void Dig()
		{
			Inventory inventory = new Inventory(Slots);
			inventory.Deserialize(contents.Value.ToString());
			int num = -1;
			for (int i = 0; i < 6; i++)
			{
				if (!inventory.slots[i].IsEmpty && inventory.slots[i].id == "carburant")
				{
					num = i;
					break;
				}
			}
			if (num < 0)
			{
				active.Value = false;
				return;
			}
			Inventory inventory2 = new Inventory(Slots);
			inventory2.Deserialize(inventory.Serialize());
			if (AddOut(inventory2, "pierre", 45) > 0 || AddOut(inventory2, "minerai", 20) > 0 || AddOut(inventory2, "soufre_brut", 12) > 0)
			{
				active.Value = false;
				return;
			}
			AddOut(inventory, "pierre", 45);
			AddOut(inventory, "minerai", 20);
			AddOut(inventory, "soufre_brut", 12);
			if (UnityEngine.Random.value < 0.15f)
			{
				AddOut(inventory, "minerai_riche", 3);
			}
			ItemStack itemStack = inventory.slots[num];
			itemStack.amount--;
			inventory.slots[num] = ((itemStack.amount > 0) ? itemStack : default(ItemStack));
			contents.Value = inventory.Serialize();
			RecycleFxRpc(ok: true);
		}

		[Rpc(SendTo.Server)]
		public void BetRpc(RpcParams p = default(RpcParams))
		{
			if (Kind != "roue" || spinning)
			{
				GiveTo(p.Receive.SenderClientId, ItemStack.Of("bons", 10).ToString());
				return;
			}
			int k = UnityEngine.Random.Range(0, Wheel.Length);
			SpinRpc(k);
			StartCoroutine(Pay(k, p.Receive.SenderClientId));
		
		}

		private IEnumerator Pay(int k, ulong who)
		{
			spinning = true;
			yield return new WaitForSeconds(4.5f);
			spinning = false;
			int num = Wheel[k] * 10;
			if (num > 0)
			{
				GiveTo(who, ItemStack.Of("bons", num).ToString());
			}
			if (NetGame.I != null)
			{
				NetGame.I.ToastToRpc((num > 0) ? ("La roue s'arrête sur ×" + Wheel[k] + " : tu gagnes " + num + " bons !") : "Perdu… la roue s'arrête sur une case vide.", RpcTarget.Single(who, RpcTargetUse.Temp));
			}
		}

		[Rpc(SendTo.Everyone)]
		private void SpinRpc(int k)
		{
			wheelTarget = wheelAngle - Mathf.Repeat(wheelAngle, 360f) - 1800f + (float)k * (360f / (float)Wheel.Length); // la case k est posée à -k crans : +k la ramène sous le repère
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Hammer", transform.position + Vector3.up * 2f, 0.6f, 20f, 0.1f, 2f);
			}
		
		}

		private void WheelVisual()
		{
			if (wheelT == null)
			{
				Transform[] componentsInChildren = GetComponentsInChildren<Transform>();
				foreach (Transform transform in componentsInChildren)
				{
					if (transform.name == "Disque")
					{
						wheelT = transform;
					}
				}
				if (wheelT == null)
				{
					return;
				}
			}
			wheelAngle = Mathf.Lerp(wheelAngle, wheelTarget, Time.deltaTime * 0.9f);
			wheelT.localRotation = Quaternion.Euler(0f, 0f, wheelAngle);
		}

		private static GameObject CardTableModel(Vector3 pos, float yaw, Transform parent, bool colliders)
		{
			GameObject gameObject = new GameObject("table_cartes");
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.position = pos;
			gameObject.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
			if (PropLibrary.Has("bh_table_cartes") && PropLibrary.SpawnNative("bh_table_cartes", pos, yaw, gameObject.transform, false) != null)
			{
				if (colliders)
				{
					BoxCollider bloc = gameObject.AddComponent<BoxCollider>();
					bloc.size = new Vector3(1.9f, 0.9f, 1.3f);
					bloc.center = new Vector3(0f, 0.45f, 0f);
				}
				return gameObject;
			}
			Material mat = Prim.Mat(Palette.Hex("5A4030"), 0.2f);
			Material mat2 = Prim.Mat(Palette.Hex("1F5A34"), 0.05f);
			Prim.Part(PrimitiveType.Cylinder, "Plateau", new Vector3(0f, 0.82f, 0f), new Vector3(1.8f, 0.04f, 1.2f), mat, gameObject.transform);
			Prim.Part(PrimitiveType.Cylinder, "Feutre", new Vector3(0f, 0.865f, 0f), new Vector3(1.6f, 0.01f, 1.05f), mat2, gameObject.transform);
			Prim.Part(PrimitiveType.Cylinder, "Pied", new Vector3(0f, 0.4f, 0f), new Vector3(0.2f, 0.4f, 0.2f), mat, gameObject.transform);
			float[] array = new float[3] { 0f, 120f, 240f };
			foreach (float y in array)
			{
				Vector3 vector = Quaternion.Euler(0f, y, 0f) * new Vector3(0f, 0f, 1.15f);
				Prim.Part(PrimitiveType.Cylinder, "Tabouret", vector + new Vector3(0f, 0.3f, 0f), new Vector3(0.35f, 0.3f, 0.35f), mat, gameObject.transform);
			}
			for (int j = 0; j < 5; j++)
			{
				Prim.Part(PrimitiveType.Cube, "Carte", new Vector3(-0.3f + (float)j * 0.15f, 0.875f, 0.1f), new Vector3(0.09f, 0.003f, 0.13f), Prim.Mat(Palette.Hex("ECEFEC"), 0.3f), gameObject.transform, new Vector3(0f, (float)j * 9f - 18f, 0f));
			}
			Collider[] componentsInChildren = gameObject.GetComponentsInChildren<Collider>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				UnityEngine.Object.Destroy(componentsInChildren[i]);
			}
			if (colliders)
			{
				BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
				boxCollider.size = new Vector3(1.9f, 0.9f, 1.3f);
				boxCollider.center = new Vector3(0f, 0.45f, 0f);
			}
			return gameObject;
		}

		private static GameObject WheelModel(Vector3 pos, float yaw, Transform parent, bool colliders)
		{
			GameObject gameObject = new GameObject("roue");
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.position = pos;
			gameObject.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
			if (PropLibrary.Has("bh_roue_pied") && PropLibrary.Has("bh_roue_disque"))
			{
				// l'avant de la roue regarde -z ; le disque tourne autour de son moyeu, à 2,05 m
				PropLibrary.SpawnNative("bh_roue_pied", pos, yaw + 180f, gameObject.transform, false);
				if (colliders)
				{
					BoxCollider bloc = gameObject.AddComponent<BoxCollider>();
					bloc.size = new Vector3(1.6f, 3.2f, 0.8f);
					bloc.center = new Vector3(0f, 1.6f, 0f);
				}
				Transform axe = new GameObject("Disque").transform;
				axe.SetParent(gameObject.transform, worldPositionStays: false);
				axe.localPosition = new Vector3(0f, 2.05f, -0.13f);
				GameObject disque = PropLibrary.SpawnNative("bh_roue_disque", axe.position, yaw + 180f, axe, false);
				if (disque != null)
				{
					Renderer rd = disque.GetComponentInChildren<Renderer>();
					disque.transform.position += axe.position - rd.bounds.center;
				}
				return gameObject;
			}
			Material material = Prim.Mat(Palette.Hex("6E5638"), 0.1f);
			Mats.Albedo(material, Resources.Load<Texture2D>("Textures/M_bark"));
			Prim.Part(PrimitiveType.Cube, "Pied", new Vector3(0f, 1.2f, 0.1f), new Vector3(0.25f, 2.4f, 0.25f), material, gameObject.transform);
			Prim.Part(PrimitiveType.Cube, "Socle", new Vector3(0f, 0.1f, 0.1f), new Vector3(1.4f, 0.2f, 0.8f), material, gameObject.transform);
			Transform transform = new GameObject("Disque").transform;
			transform.SetParent(gameObject.transform, worldPositionStays: false);
			transform.localPosition = new Vector3(0f, 2.4f, -0.05f);
			Dictionary<int, Material> dictionary = new Dictionary<int, Material>
			{
				{
					0,
					Prim.Mat(Palette.Hex("4A4A48"), 0.3f)
				},
				{
					2,
					Prim.Mat(Palette.Hex("3E8E4E"), 0.3f)
				},
				{
					3,
					Prim.Mat(Palette.Hex("3A6AB8"), 0.3f)
				},
				{
					5,
					Prim.Mat(Palette.Hex("8A4AB8"), 0.3f)
				},
				{
					10,
					Prim.Mat(Palette.Hex("E8B923"), 0.5f)
				}
			};
			for (int i = 0; i < Wheel.Length; i++)
			{
				Prim.Part(PrimitiveType.Cube, "Case", Vector3.zero, new Vector3(0.36f, 0.62f, 0.05f), dictionary[Wheel[i]], transform, new Vector3(0f, 0f, (float)(-i) * 360f / (float)Wheel.Length)).localPosition = Quaternion.Euler(0f, 0f, (float)(-i) * 360f / (float)Wheel.Length) * new Vector3(0f, 0.62f, 0f);
			}
			Prim.Part(PrimitiveType.Cylinder, "Moyeu", Vector3.zero, new Vector3(0.3f, 0.06f, 0.3f), Prim.Mat(Palette.Hex("C9B26A"), 0.6f), transform, new Vector3(90f, 0f, 0f));
			Prim.Part(PrimitiveType.Cube, "Repère", new Vector3(0f, 3.42f, -0.12f), new Vector3(0.12f, 0.25f, 0.08f), Prim.Mat(Palette.Hex("D9442E"), 0.4f), gameObject.transform, new Vector3(0f, 0f, 45f));
			Collider[] componentsInChildren = gameObject.GetComponentsInChildren<Collider>();
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				UnityEngine.Object.Destroy(componentsInChildren[j]);
			}
			if (colliders)
			{
				BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
				boxCollider.size = new Vector3(1.6f, 3.4f, 0.8f);
				boxCollider.center = new Vector3(0f, 1.7f, 0f);
			}
			return gameObject;
		}

		private void FallVisual()
		{
			if (visual == null)
			{
				return;
			}
			float num = Mathf.Max(0f, (float)(timer.Value - Now) * 6f);
			visual.localPosition = Vector3.up * num;
			visual.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.9f) * 4f * Mathf.Min(1f, num), 0f, Mathf.Cos(Time.time * 0.7f) * 4f * Mathf.Min(1f, num));
			if (num > 0.05f && chute == null && PropLibrary.Has("bh_parachute"))
			{
				GameObject gameObject = PropLibrary.SpawnNative("bh_parachute", visual.position + Vector3.up * 1.1f, 0f, visual, collider: false);
				if (gameObject != null)
				{
					chute = gameObject.transform;
				}
			}
			if (num <= 0.05f && chute != null)
			{
				UnityEngine.Object.Destroy(chute.gameObject);
				chute = null;
				smokeT = 90f;
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("Bang", transform.position, 0.8f, 60f, 0.05f, 0.7f);
				}
				Fx.Dust(transform.position + Vector3.up * 0.3f, 1.2f, new Color(0.45f, 0.4f, 0.33f), 25, 1.5f);
			}
			if (smokeT > 0f && num <= 0.05f)
			{
				smokeT -= Time.deltaTime;
				tick2Smoke -= Time.deltaTime;
				if (tick2Smoke <= 0f)
				{
					tick2Smoke = 0.25f;
					Fx.Smoke(transform.position + new Vector3(0.4f, 1.1f, -0.4f), 0.5f, 2, 2.2f, 7f, 0.7f);
					RedSmoke();
				}
			}
		}

		private void RedSmoke()
		{
			Fx.Dust(transform.position + new Vector3(0.4f, 1.2f, -0.4f), 0.25f, new Color(0.85f, 0.15f, 0.1f), 2, 0.9f);
		}

		private void LockedCrateTick()
		{
			if (Unlocked && !filled)
			{
				filled = true;
				contents.Value = LootCrate.Roll(LootTable.Elite, UnityEngine.Random.Range(6, 9));
				OpenedRpc();
			}
			if (!filled || contents.Value.Length != 0)
			{
				return;
			}
			relockT += Time.deltaTime;
			bool flag = false;
			if (GameManager.I != null)
			{
				foreach (PlayerController player in GameManager.I.Players)
				{
					if (player != null && Vector3.Distance(player.transform.position, transform.position) < 40f)
					{
						flag = true;
					}
				}
			}
			if (relockT > 1500f && !flag)
			{
				timer.Value = 0.0;
				filled = false;
				relockT = 0f;
			}
		}

		[Rpc(SendTo.Everyone)]
		private void OpenedRpc()
		{
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Open", transform.position);
				GameAudio.I.Play("Bang", transform.position, 0.6f, 40f, 0.05f, 1.5f);
			}
		
		}

		private IEnumerator Reinforcements()
		{
			yield return new WaitForSeconds(40f);
			if (Hacking && !Zones.Safe(transform.position))
			{
				Zones.Reinforce(transform.position, 3);
			}
			yield return new WaitForSeconds(120f);
			if (Hacking && !Zones.Safe(transform.position))
			{
				Zones.Reinforce(transform.position, 3);
			}
		}

		private void RecycleOne()
		{
			Inventory inventory = new Inventory(Slots);
			inventory.Deserialize(contents.Value.ToString());
			int num = -1;
			for (int i = 0; i < 6; i++)
			{
				if (!inventory.slots[i].IsEmpty)
				{
					num = i;
					break;
				}
			}
			if (num < 0)
			{
				active.Value = false;
				return;
			}
			List<(string, int)> list = Economy.Recycle(inventory.slots[num].id);
			Inventory inventory2 = new Inventory(Slots);
			inventory2.Deserialize(inventory.Serialize());
			foreach (var (id, n) in list)
			{
				if (AddOut(inventory2, id, n) > 0)
				{
					active.Value = false;
					RecycleFxRpc(ok: false);
					return;
				}
			}
			foreach (var (id2, n2) in list)
			{
				AddOut(inventory, id2, n2);
			}
			ItemStack itemStack = inventory.slots[num];
			itemStack.amount--;
			inventory.slots[num] = ((itemStack.amount > 0) ? itemStack : default(ItemStack));
			contents.Value = inventory.Serialize();
			RecycleFxRpc(ok: true);
		}

		private static int AddOut(Inventory inv, string id, int n)
		{
			int num = Items.Get(id)?.stack ?? 100;
			for (int i = 6; i < 12; i++)
			{
				if (n <= 0)
				{
					break;
				}
				ItemStack itemStack = inv.slots[i];
				if (!itemStack.IsEmpty && itemStack.id == id && itemStack.amount < num)
				{
					int num2 = Mathf.Min(n, num - itemStack.amount);
					itemStack.amount += num2;
					inv.slots[i] = itemStack;
					n -= num2;
				}
			}
			for (int j = 6; j < 12; j++)
			{
				if (n <= 0)
				{
					break;
				}
				if (inv.slots[j].IsEmpty)
				{
					int num3 = Mathf.Min(n, num);
					inv.slots[j] = ItemStack.Of(id, num3);
					n -= num3;
				}
			}
			return n;
		}

		[Rpc(SendTo.Everyone)]
		private void RecycleFxRpc(bool ok)
		{
			if (!(GameAudio.I == null))
			{
				if (ok)
				{
					GameAudio.I.Play("Break", transform.position + Vector3.up, 0.35f, 18f, 0.1f, 0.6f);
					GameAudio.I.Play("HitWood", transform.position + Vector3.up, 0.3f, 15f, 0.1f, 0.5f);
				}
				else
				{
					GameAudio.I.Play("Empty", transform.position + Vector3.up, 0.8f, 10f);
				}
			}
		}

		private void Cook()
		{
			Inventory inventory = new Inventory(Slots);
			inventory.Deserialize(contents.Value.ToString());
			bool flag = false;
			(string, string)[] cooks = Cooks;
			for (int i = 0; i < cooks.Length; i++)
			{
				var (id, id2) = cooks[i];
				if (InventoryOps.Convert(inventory, id, id2, 1) > 0)
				{
					flag = true;
				}
			}
			if (flag)
			{
				contents.Value = inventory.Serialize();
			}
		}

		private void Smelt()
		{
			Inventory inventory = new Inventory(Slots);
			inventory.Deserialize(contents.Value.ToString());
			if (inventory.Count("bois") >= 1)
			{
				inventory.Remove("bois", 1);
				inventory.Add("charbon", 1);
			}
			else
			{
				if (inventory.Count("carburant") < 1)
				{
					active.Value = false;
					return;
				}
				if (++fuelTick % 3 == 0)
				{
					inventory.Remove("carburant", 1);
				}
			}
			InventoryOps.Convert(inventory, "minerai", "metal", 2);
			InventoryOps.Convert(inventory, "soufre_brut", "soufre", 2);
			if (++richTick % 2 == 0)
			{
				InventoryOps.Convert(inventory, "minerai_riche", "metal_raffine", 1);
			}
			contents.Value = inventory.Serialize();
		}

		[Rpc(SendTo.Server)]
		public void ToggleRpc(RpcParams p = default(RpcParams))
		{
			if (IsDoor && !SenderCan(p))
			{
				Deny(p);
				LockedFxRpc();
				return;
			}
			if (Kind == "fourneau")
			{
				Inventory inventory = new Inventory(Slots);
				inventory.Deserialize(contents.Value.ToString());
				if (!active.Value && inventory.Count("bois") < 1 && inventory.Count("carburant") < 1)
				{
					return;
				}
			}
			if (Kind == "lanterne")
			{
				Inventory inventory2 = new Inventory(Slots);
				inventory2.Deserialize(contents.Value.ToString());
				if (!active.Value && inventory2.Count("carburant") < 1)
				{
					return;
				}
				tick2 = 0f;
			}
			if (Kind == "piege")
			{
				if (!active.Value)
				{
					active.Value = true;
					ArmRpc();
				}
				return;
			}
			if (Kind == "caisse_verrouillee")
			{
				if (!(timer.Value > 0.0))
				{
					timer.Value = Now + 300.0;
					StartCoroutine(Reinforcements());
					Poi poi = ((GameManager.I != null) ? GameManager.I.world.PoiAt(transform.position, 30f) : null);
					if (NetGame.I != null)
					{
						NetGame.I.ToastRpc("Une caisse verrouillée est en cours d'ouverture" + ((poi != null) ? (" : " + poi.displayName) : "") + " (5 min). Des renforts arrivent.", 6f);
					}
				}
				return;
			}
			if (Kind == "excavatrice" && !active.Value)
			{
				Inventory inventory3 = new Inventory(Slots);
				inventory3.Deserialize(contents.Value.ToString());
				if (inventory3.Count("carburant") < 1)
				{
					return;
				}
				tickT = 5f;
			}
			if (Kind == "recycleur" && !active.Value)
			{
				Inventory inventory4 = new Inventory(Slots);
				inventory4.Deserialize(contents.Value.ToString());
				bool flag = false;
				for (int i = 0; i < 6; i++)
				{
					if (!inventory4.slots[i].IsEmpty)
					{
						flag = true;
					}
				}
				if (!flag)
				{
					return;
				}
				tickT = 2.5f;
			}
			active.Value = !active.Value;
			if (IsDoor)
			{
				DoorSoundRpc();
			}
		}

		[Rpc(SendTo.Everyone)]
		private void LockedFxRpc()
		{
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Empty", transform.position + Vector3.up, 0.8f, 10f);
			}
		
		}

		[Rpc(SendTo.Server)]
		public void LockRpc(RpcParams p = default(RpcParams))
		{
			if (!Locked && (IsDoor || (IsContainer && Kind != "sac")))
			{
				lockOwner.Value = NetBoot.PlayerName(p.Receive.SenderClientId);
				ArmRpc();
			}
		
		}

		[Rpc(SendTo.Server)]
		public void CodeLockRpc(FixedString32Bytes newCode, RpcParams p = default(RpcParams))
		{
			if (!Locked && (IsDoor || (IsContainer && Kind != "sac")) && ValidCode(newCode.ToString()))
			{
				PlayerInventory playerInventory = PlayerInventory.ForClient(p.Receive.SenderClientId);
				if (!(playerInventory == null) && playerInventory.ServerRemove("serrure_code", 1))
				{
					string text = NetBoot.PlayerName(p.Receive.SenderClientId);
					lockOwner.Value = text;
					code.Value = newCode;
					hasCode.Value = true;
					auth.Value = ";" + text + ";";
					ArmRpc();
				}
			}
		}

		[Rpc(SendTo.Server)]
		public void TryCodeRpc(FixedString32Bytes attempt, RpcParams p = default(RpcParams))
		{
			if (!hasCode.Value)
			{
				return;
			}
			string text = NetBoot.PlayerName(p.Receive.SenderClientId);
			bool flag = attempt.ToString() == code.Value.ToString();
			if (flag && !IsAuthorized(text))
			{
				string text2 = auth.Value.ToString();
				if (text2.Length == 0)
				{
					text2 = ";";
				}
				if (text2.Length + text.Length < 500)
				{
					auth.Value = text2 + text + ";";
				}
			}
			if (NetGame.I != null)
			{
				NetGame.I.ToastToRpc(flag ? "Code accepté" : "Code faux", RpcTarget.Single(p.Receive.SenderClientId, RpcTargetUse.Temp));
			}
			if (flag)
			{
				ArmRpc();
			}
			else
			{
				LockedFxRpc();
			}
		}

		public static bool ValidCode(string c)
		{
			if (c == null || c.Length != 4)
			{
				return false;
			}
			foreach (char c2 in c)
			{
				if (c2 < '0' || c2 > '9')
				{
					return false;
				}
			}
			return true;
		}

		[Rpc(SendTo.Server)]
		public void AuthRpc(RpcParams p = default(RpcParams))
		{
			if (!(Kind != "armoire_outils"))
			{
				string text = NetBoot.PlayerName(p.Receive.SenderClientId);
				string text2 = auth.Value.ToString();
				if (text2.Length == 0)
				{
					text2 = ";";
				}
				text2 = (IsAuthorized(text) ? text2.Replace(";" + text + ";", ";") : (text2 + text + ";"));
				if (text2.Length <= 500)
				{
					auth.Value = text2;
					ArmRpc();
				}
			}
		}

		public void RaidDamage(float amount, DmgKind k)
		{
			if (IsSpawned && !(Kind == "sac"))
			{
				float num = Raid.Mul(k, Raid.DeployableTier(Kind));
				if (num <= 0f)
				{
					HitSoundRpc(broke: false);
				}
				else
				{
					DamageOnServer(amount * num);
				}
			}
		}

		[Rpc(SendTo.Everyone)]
		private void ArmRpc()
		{
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Hammer", transform.position, 0.7f, 12f);
			}
		
		}

		[Rpc(SendTo.Everyone)]
		private void DoorSoundRpc()
		{
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Open", transform.position + Vector3.up, 0.8f, 18f);
			}
		
		}

		[Rpc(SendTo.Server)]
		public void TakeRpc(int slot, RpcParams p = default(RpcParams))
		{
			if (!SenderCan(p))
			{
				Deny(p);
				return;
			}
			Inventory inventory = new Inventory(Slots);
			inventory.Deserialize(contents.Value.ToString());
			PlayerInventory playerInventory = PlayerInventory.ForClient(p.Receive.SenderClientId);
			if (slot >= 0 && playerInventory != null && playerInventory.ServerTake(inventory, slot))
			{
				contents.Value = inventory.Serialize();
			}
		}

		[Rpc(SendTo.Server)]
		public void TakeAllRpc(RpcParams p = default(RpcParams))
		{
			if (!SenderCan(p))
			{
				Deny(p);
				return;
			}
			Inventory inventory = new Inventory(Slots);
			inventory.Deserialize(contents.Value.ToString());
			PlayerInventory playerInventory = PlayerInventory.ForClient(p.Receive.SenderClientId);
			if (playerInventory != null && playerInventory.ServerTake(inventory, -1))
			{
				contents.Value = inventory.Serialize();
			}
		}

		[Rpc(SendTo.Server)]
		public void PutRpc(int fromSlot, int slot, RpcParams p = default(RpcParams))
		{
			PlayerInventory playerInventory = PlayerInventory.ForClient(p.Receive.SenderClientId);
			if (playerInventory == null)
			{
				return;
			}
			if (!SenderCan(p))
			{
				Deny(p);
				playerInventory.ServerGive("");
				return;
			}
			ItemStack itemStack = InventoryOps.Take(playerInventory.inv, fromSlot);
			if (itemStack.IsEmpty)
			{
				playerInventory.ServerGive("");
				return;
			}
			Inventory inventory = new Inventory(Slots);
			inventory.Deserialize(contents.Value.ToString());
			int num;
			if (slot >= 0 && slot < inventory.slots.Length && inventory.slots[slot].IsEmpty)
			{
				inventory.slots[slot] = itemStack;
				num = 0;
			}
			else
			{
				num = inventory.Add(itemStack);
			}
			contents.Value = inventory.Serialize();
			if (num > 0)
			{
				itemStack.amount = num;
			}
			playerInventory.ServerGive((num > 0) ? itemStack.ToString() : "");
		}

		private static void GiveTo(ulong client, string stacks)
		{
			PlayerInventory playerInventory = PlayerInventory.ForClient(client);
			if (playerInventory != null)
			{
				playerInventory.ServerGive(stacks);
			}
		}

		[Rpc(SendTo.Server)]
		public void PickUpRpc(RpcParams p = default(RpcParams))
		{
			string who = NetBoot.PlayerName(p.Receive.SenderClientId);
			if (!World)
			{
				if (Kind != "sac" && (!SenderCan(p) || !Raid.CanBuild(transform.position, who)))
				{
					Deny(p);
				}
				else if (!IsContainer || contents.Value.Length <= 0 || !(Kind != "sac"))
				{
					GiveTo(p.Receive.SenderClientId, ItemStack.Of(Kind, 1).ToString());
					NetworkObject.Despawn();
				}
			}
		}

		public void DamageOnServer(float amount)
		{
			if (!IsServer || !IsSpawned || World || Kind == "largage")
			{
				return;
			}
			health.Value -= amount;
			HitSoundRpc(health.Value <= 0f);
			if (!(health.Value <= 0f))
			{
				return;
			}
			if (IsContainer && Kind != "sac" && contents.Value.Length > 0 && NetGame.I != null)
			{
				Inventory inventory = new Inventory(Slots);
				inventory.Deserialize(contents.Value.ToString());
				Inventory inventory2 = new Inventory(Slots);
				ItemStack[] slots = inventory.slots;
				for (int i = 0; i < slots.Length; i++)
				{
					ItemStack itemStack = slots[i];
					if (!itemStack.IsEmpty && !(UnityEngine.Random.value < 0.25f))
					{
						ItemStack st = itemStack;
						st.amount = Mathf.Max(1, Mathf.RoundToInt((float)itemStack.amount * 0.6f));
						inventory2.Add(st);
					}
				}
				string text = inventory2.Serialize();
				if (text.Length > 0)
				{
					NetBoot.I.SpawnDeployable("sac", transform.position + Vector3.up * 0.3f, 0f, text, ulong.MaxValue);
				}
			}
			NetworkObject.Despawn();
		}

		[Rpc(SendTo.Everyone)]
		private void HitSoundRpc(bool broke)
		{
			if (GameAudio.I != null)
			{
				GameAudio.I.Play(broke ? "Break" : "Bang", transform.position + Vector3.up, 0.9f, 40f);
			}
		
		}

		public string Prompt()
		{
			string text = PromptCore();
			if (Locked && (IsDoor || IsContainer))
			{
				text += (CanAccess(Raid.LocalName) ? "  <color=#9AA6A2>(cadenas : accès autorisé)</color>" : "  <color=#C8472F>(verrouillé par un cadenas)</color>");
			}
			return text;
		}

		private string PromptCore()
		{
			switch (Kind)
			{
			case "coffre":
				return "<b>E</b>  Ouvrir le coffre";
			case "recycleur":
				return "<b>E</b>  Utiliser le recycleur" + (active.Value ? " (en marche)" : "");
			case "caisse_verrouillee":
				if (Unlocked)
				{
					return "<b>E</b>  Ouvrir la caisse verrouillée";
				}
				if (Hacking)
				{
					int num = Mathf.CeilToInt((float)(timer.Value - Now));
					return "Ouverture en cours : " + num / 60 + ":" + (num % 60).ToString("00") + "  <color=#C8472F>(défends-la)</color>";
				}
				return "<b>E</b>  Pirater la caisse verrouillée (5 min)";
			case "largage":
				if (!Unlocked)
				{
					return "Le largage descend…";
				}
				return "<b>E</b>  Ouvrir le largage";
			case "comptoir":
				return "<b>E</b>  Commercer (bons de la Garde)";
			case "roue":
				return "<b>E</b>  Miser " + 10 + " bons sur la roue de la fortune";
			case "table_cartes":
				return "<b>E</b>  Jouer au vingt-et-un contre le croupier";
			case "excavatrice":
				return "<b>E</b>  Pupitre de l'excavatrice" + (active.Value ? " (en marche)" : " : verse du carburant");
			case "sac":
				return "<b>E</b>  Fouiller le sac";
			case "fourneau":
				return "<b>E</b>  Ouvrir le fourneau" + (active.Value ? " (allumé)" : "");
			case "feu":
				return "<b>E</b>  Feu de camp" + (active.Value ? " (allumé) : cuire la viande" : " : allumer, cuire");
			case "lit":
				return "Lit de camp de " + ((owner.Value.Length > 0) ? owner.Value.ToString() : "quelqu'un") + " : on y réapparaît après la mort";
			case "etabli":
				return "Établi : fabrication de niveau 1 à proximité";
			case "etabli_2":
				return "Atelier : fabrication de niveau 2 à proximité";
			case "etabli_3":
				return "Atelier avancé : fabrication de niveau 3 à proximité";
			case "grand_coffre":
				return "<b>E</b>  Ouvrir le grand coffre";
			case "cache":
				return "<b>E</b>  Ouvrir la cache";
			case "collecteur_eau":
				return "<b>E</b>  Collecteur d'eau : prendre les bouteilles";
			case "lanterne":
				return "<b>E</b>  Lanterne" + (active.Value ? " (allumée)" : " : mettre du carburant et allumer");
			case "sac_couchage":
				return "Sac de couchage de " + ((owner.Value.Length > 0) ? owner.Value.ToString() : "quelqu'un") + " : on y réapparaît après la mort";
			case "piege":
				if (!active.Value)
				{
					return "<b>E</b>  Réarmer le piège";
				}
				return "Piège armé : attention où tu marches";
			case "barricade_piques":
				return "Barricade à piques";
			case "sacs_sable":
				return "Sacs de sable";
			case "etabli_reparation":
				return "<b>E</b>  Réparer l'objet tenu";
			case "armoire_outils":
			{
				string localName = Raid.LocalName;
				int num2 = 0;
				string text = auth.Value.ToString();
				for (int i = 0; i < text.Length; i++)
				{
					if (text[i] == ';')
					{
						num2++;
					}
				}
				bool value;
				return "<b>E</b>  " + (IsAuthorized(localName) ? "Retirer mon autorisation" : "M'autoriser ici") + "  <color=#9AA6A2>(armoire à outils : " + Mathf.Max(0, num2 - 1) + " autorisé(s), rayon " + 30 + " m)</color>" + (IsAuthorized(localName) ? ("\n<b>X</b>  Stock d'entretien " + ((UpkeepSystem.Paid.TryGetValue(NetworkObjectId, out value) && !value) ? "<color=#C8472F>(vide : la base se dégrade)</color>" : "<color=#9AA6A2>(bois, pierre, métal : payés chaque minute)</color>")) : "");
			}
			default:
				if (!IsDoor)
				{
					return Label;
				}
				return "<b>E</b>  " + (active.Value ? "Fermer" : "Ouvrir") + " la porte";
			}
		}





















	}
}
