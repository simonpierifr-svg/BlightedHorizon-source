using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace BlightedHorizon
{
	public class BuildingBlock : NetworkBehaviour, IDamageable
	{
		private struct Pending
		{
			public Piece p;

			public int b;

			public Vector3Int c;

			public byte e;

			public Vector3 o;

			public float y;

			public byte t;

			public float h;
		}

		public const float S = 3f;

		public const float Wall = 0.22f;

		public static readonly List<BuildingBlock> All = new List<BuildingBlock>();

		public static readonly string[] PieceNames = new string[7] { "Fondation", "Mur", "Encadrement de porte", "Fenêtre", "Sol", "Escalier", "Fondation triangulaire" };

		public readonly NetworkVariable<byte> piece = new NetworkVariable<byte>(0);

		public readonly NetworkVariable<byte> tier = new NetworkVariable<byte>(0);

		public readonly NetworkVariable<float> health = new NetworkVariable<float>(25f);

		public readonly NetworkVariable<int> building = new NetworkVariable<int>(0);

		public readonly NetworkVariable<Vector3Int> cell = new NetworkVariable<Vector3Int>();

		public readonly NetworkVariable<byte> edge = new NetworkVariable<byte>(0);

		public readonly NetworkVariable<Vector3> origin = new NetworkVariable<Vector3>();

		public readonly NetworkVariable<float> yaw = new NetworkVariable<float>(0f);

		private Pending pending;

		private GameObject visual;

		private static Material[] tierMats;

		public static string[] TierNames => BuildingRules.Names;

		public static float[] TierHealth => BuildingRules.Health;

		public static (string id, int n)[] TierCost => BuildingRules.UpgradeCost;

		public Piece P => (Piece)piece.Value;

		public bool IsWallType
		{
			get
			{
				if (P != Piece.Mur && P != Piece.Encadrement)
				{
					return P == Piece.Fenetre;
				}
				return true;
			}
		}

		public Vector3 Position => transform.position;

		public float MaxHealth => TierHealth[tier.Value];

		public Transform DoorSocket { get; private set; }

		public void Setup(Piece p, int b, Vector3Int c, byte e, Vector3 o, float y, byte t = 0, float h = -1f)
		{
			pending = new Pending
			{
				p = p,
				b = b,
				c = c,
				e = e,
				o = o,
				y = y,
				t = t,
				h = h
			};
		}

		public override void OnNetworkSpawn()
		{
			if (IsServer)
			{
				piece.Value = (byte)pending.p;
				building.Value = pending.b;
				cell.Value = pending.c;
				edge.Value = pending.e;
				origin.Value = pending.o;
				yaw.Value = pending.y;
				tier.Value = pending.t;
				health.Value = ((pending.h > 0f) ? pending.h : TierHealth[pending.t]);
			}
			All.Add(this);
			Build();
			NetworkVariable<byte> networkVariable = tier;
			networkVariable.OnValueChanged = (NetworkVariable<byte>.OnValueChangedDelegate)Delegate.Combine(networkVariable.OnValueChanged, (NetworkVariable<byte>.OnValueChangedDelegate)((byte a, byte b) =>
			{
				Build();
			}));
		}

		public override void OnNetworkDespawn()
		{
			All.Remove(this);
			NetworkManager networkManager = NetworkManager;
			if (networkManager == null || networkManager.ShutdownInProgress || !Application.isPlaying)
			{
				return;
			}
			MeshRenderer[] componentsInChildren = GetComponentsInChildren<MeshRenderer>();
			if (componentsInChildren.Length != 0)
			{
				Bounds bounds = componentsInChildren[0].bounds;
				MeshRenderer[] array = componentsInChildren;
				foreach (MeshRenderer meshRenderer in array)
				{
					bounds.Encapsulate(meshRenderer.bounds);
				}
				int value = tier.Value;
				Color color = value switch
				{
					2 => new Color(0.55f, 0.53f, 0.5f), 
					1 => new Color(0.45f, 0.36f, 0.26f), 
					0 => new Color(0.62f, 0.55f, 0.36f), 
					_ => new Color(0.4f, 0.4f, 0.42f), 
				};
				Fx.Debris(bounds.center, Mathf.Max(0.5f, bounds.extents.magnitude * 0.6f), componentsInChildren[0].sharedMaterial, Mathf.Clamp(Mathf.RoundToInt(bounds.size.magnitude * 3f), 5, 12), (value >= 2) ? new Vector2(0.18f, 0.42f) : new Vector2(0.1f, 0.6f), 2.5f);
				Fx.Dust(bounds.center, Mathf.Max(0.8f, bounds.extents.magnitude * 0.7f), color);
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("Break", bounds.center, 1f, 50f, 0.1f, 0.75f);
				}
			}
		}

		public static Quaternion Rot(float yaw)
		{
			return Quaternion.Euler(0f, yaw, 0f);
		}

		public static void Place(Piece p, Vector3 o, float yaw, Vector3Int c, byte e, out Vector3 pos, out Quaternion rot)
		{
			Quaternion quaternion = Rot(yaw);
			Vector3 vector = o + quaternion * new Vector3((float)c.x * 3f, (float)c.y * 3f, (float)c.z * 3f);
			rot = quaternion;
			pos = vector;
			switch (p)
			{
			case Piece.Triangle:
			{
				Vector3Int vector3Int = Dir(e);
				pos = vector + quaternion * new Vector3((float)vector3Int.x * 3f / 2f, 0f, (float)vector3Int.z * 3f / 2f);
				rot = quaternion * Quaternion.Euler(0f, (float)(int)e * 90f, 0f);
				break;
			}
			case Piece.Mur:
			case Piece.Encadrement:
			case Piece.Fenetre:
				if (e == 0)
				{
					pos = vector + quaternion * new Vector3(0f, 0f, 1.5f);
					rot = quaternion;
				}
				else
				{
					pos = vector + quaternion * new Vector3(1.5f, 0f, 0f);
					rot = quaternion * Quaternion.Euler(0f, 90f, 0f);
				}
				break;
			}
		}

		public static void Canon(ref Vector3Int c, ref byte e)
		{
			if (e == 2)
			{
				c.z--;
				e = 0;
			}
			else if (e == 3)
			{
				c.x--;
				e = 1;
			}
		}

		public static BuildingBlock Find(int b, Piece group, Vector3Int c, byte e)
		{
			foreach (BuildingBlock item in All)
			{
				if (item == null || item.building.Value != b || item.cell.Value != c)
				{
					continue;
				}
				bool flag = group == Piece.Mur || group == Piece.Encadrement || group == Piece.Fenetre;
				bool num;
				if (group != Piece.Triangle)
				{
					if (!flag)
					{
						num = item.P == group;
					}
					else
					{
						if (!item.IsWallType)
						{
							continue;
						}
						num = item.edge.Value == e;
					}
				}
				else
				{
					if (item.P != Piece.Triangle)
					{
						continue;
					}
					num = item.edge.Value == e;
				}
				if (num)
				{
					return item;
				}
			}
			return null;
		}

		public static bool CanPlace(Piece p, int b, Vector3Int c, byte e, bool firstOfBuilding, out string why)
		{
			why = null;
			if (firstOfBuilding)
			{
				if (p != Piece.Fondation)
				{
					why = "Commence par une fondation";
					return false;
				}
				return true;
			}
			switch (p)
			{
			case Piece.Fondation:
			{
				if (c.y != 0)
				{
					why = "Les fondations se posent au sol";
					return false;
				}
				if (Find(b, Piece.Fondation, c, 0) != null)
				{
					why = "Déjà occupé";
					return false;
				}
				for (int i = 0; i < 4; i++)
				{
					if (Find(b, Piece.Fondation, c + Dir(i), 0) != null)
					{
						return true;
					}
				}
				why = "Doit toucher une autre fondation";
				return false;
			}
			case Piece.Sol:
			{
				if (c.y < 1)
				{
					why = "Un sol se pose sur des murs";
					return false;
				}
				if (Find(b, Piece.Sol, c, 0) != null)
				{
					why = "Déjà occupé";
					return false;
				}
				for (byte b2 = 0; b2 < 4; b2++)
				{
					Vector3Int c5 = new Vector3Int(c.x, c.y - 1, c.z);
					byte e3 = b2;
					Canon(ref c5, ref e3);
					if (Find(b, Piece.Mur, c5, e3) != null)
					{
						return true;
					}
				}
				for (int j = 0; j < 4; j++)
				{
					if (Find(b, Piece.Sol, c + Dir(j), 0) != null)
					{
						return true;
					}
				}
				why = "Il faut un mur dessous";
				return false;
			}
			case Piece.Triangle:
			{
				if (c.y != 0)
				{
					why = "Les fondations se posent au sol";
					return false;
				}
				if (Find(b, Piece.Fondation, c, 0) == null)
				{
					why = "Se pose contre le bord d'une fondation carrée";
					return false;
				}
				Vector3Int c4 = c + Dir(e);
				if (Find(b, Piece.Fondation, c4, 0) != null)
				{
					why = "Ce bord touche déjà une fondation";
					return false;
				}
				if (Find(b, Piece.Triangle, c, e) != null || Find(b, Piece.Triangle, c4, (byte)((e + 2) % 4)) != null)
				{
					why = "Déjà occupé";
					return false;
				}
				return true;
			}
			case Piece.Escalier:
				if (Find(b, Piece.Escalier, c, 0) != null)
				{
					why = "Déjà occupé";
					return false;
				}
				if (Find(b, (c.y != 0) ? Piece.Sol : Piece.Fondation, c, 0) != null)
				{
					return true;
				}
				why = "Pose l'escalier sur une fondation ou un sol";
				return false;
			default:
			{
				Vector3Int c2 = c;
				byte e2 = e;
				Canon(ref c2, ref e2);
				if (Find(b, Piece.Mur, c2, e2) != null)
				{
					why = "Déjà occupé";
					return false;
				}
				Vector3Int c3 = ((e2 == 0) ? (c2 + new Vector3Int(0, 0, 1)) : (c2 + new Vector3Int(1, 0, 0)));
				Piece piece = ((c.y != 0) ? Piece.Sol : Piece.Fondation);
				if (Find(b, piece, c2, 0) != null || Find(b, piece, c3, 0) != null)
				{
					return true;
				}
				why = "Un mur se pose sur le bord d'une fondation ou d'un sol";
				return false;
			}
			}
		}

		public static Vector3Int Dir(int i)
		{
			return i switch
			{
				2 => new Vector3Int(0, 0, -1), 
				1 => new Vector3Int(1, 0, 0), 
				0 => new Vector3Int(0, 0, 1), 
				_ => new Vector3Int(-1, 0, 0), 
			};
		}

		public static Material TierMat(int t)
		{
			if (tierMats == null)
			{
				tierMats = new Material[5];
				string[] array = new string[5] { "M_paille", "M_planks", "M_bunker", "M_corrugated", "M_corrugated" };
				Color[] array2 = new Color[5]
				{
					new Color(1f, 0.84f, 0.56f),
					Color.white,
					new Color(0.95f, 0.93f, 0.9f),
					Color.white,
					new Color(0.55f, 0.6f, 0.68f)
				};
				for (int i = 0; i < 5; i++)
				{
					Material material = Prim.Mat(array2[i], (i >= 3) ? 0.3f : 0.08f);
					Mats.Albedo(material, Resources.Load<Texture2D>("Textures/" + array[i]));
					Mats.Normal(material, Resources.Load<Texture2D>("Textures/" + array[i] + "_nor"));
					Mats.Mask(material, Resources.Load<Texture2D>("Textures/" + array[i] + "_mask"), (i >= 3) ? 0.7f : 0.45f, (i >= 3) ? 0.5f : 0f);
					if (i >= 3)
					{
						material.SetFloat("_Metallic", (i == 4) ? 0.55f : 0.35f);
					}
					material.enableInstancing = true;
					tierMats[i] = material;
				}
				tierMats[0] = MaterialLibrary.Get(MaterialLibrary.Kind.Twig);
				tierMats[2] = MaterialLibrary.Get(MaterialLibrary.Kind.StoneBlocks);
				tierMats[3] = MaterialLibrary.Get(MaterialLibrary.Kind.SheetMetal);
				tierMats[4] = MaterialLibrary.Get(MaterialLibrary.Kind.Armored);
			}
			return tierMats[t];
		}

		private void Build()
		{
			if (visual != null)
			{
				UnityEngine.Object.Destroy(visual);
			}
			Place(P, origin.Value, yaw.Value, cell.Value, edge.Value, out var pos, out var rot);
			base.transform.SetPositionAndRotation(pos, rot);
			visual = BuildGeometry(P, TierMat(tier.Value), base.transform, colliders: true);
			if (P == Piece.Encadrement)
			{
				Transform transform = new GameObject("Emplacement de porte").transform;
				transform.SetParent(visual.transform, worldPositionStays: false);
				transform.localPosition = Vector3.zero;
				DoorSocket = transform;
			}
		}

		public static GameObject BuildGeometry(Piece p, Material mat, Transform parent, bool colliders)
		{
			GameObject root = new GameObject(PieceNames[(uint)p]);
			root.transform.SetParent(parent, worldPositionStays: false);
			float num = 3f;
			switch (p)
			{
			case Piece.Fondation:
				Box(new Vector3(0f, -0.7f, 0f), new Vector3(3f, 1.4f, 3f));
				break;
			case Piece.Sol:
				Box(new Vector3(0f, -0.1f, 0f), new Vector3(3f, 0.2f, 3f));
				break;
			case Piece.Mur:
				Box(new Vector3(0f, num / 2f, 0f), new Vector3(3f, num, 0.22f));
				break;
			case Piece.Encadrement:
				Box(new Vector3(-1.05f, num / 2f, 0f), new Vector3(0.9f, num, 0.22f));
				Box(new Vector3(1.05f, num / 2f, 0f), new Vector3(0.9f, num, 0.22f));
				Box(new Vector3(0f, (num + 2.25f) / 2f, 0f), new Vector3(1.2f, num - 2.25f, 0.22f));
				break;
			case Piece.Fenetre:
				Box(new Vector3(-1.025f, num / 2f, 0f), new Vector3(0.95f, num, 0.22f));
				Box(new Vector3(1.025f, num / 2f, 0f), new Vector3(0.95f, num, 0.22f));
				Box(new Vector3(0f, 0.55f, 0f), new Vector3(1.1f, 1.1f, 0.22f));
				Box(new Vector3(0f, (num + 2.1f) / 2f, 0f), new Vector3(1.1f, num - 2.1f, 0.22f));
				break;
			case Piece.Triangle:
			{
				float z = 2.598f;
				float y = 0f;
				float y2 = -1.4f;
				Vector3[] array = new Vector3[6]
				{
					new Vector3(-1.5f, y, 0f),
					new Vector3(1.5f, y, 0f),
					new Vector3(0f, y, z),
					new Vector3(-1.5f, y2, 0f),
					new Vector3(1.5f, y2, 0f),
					new Vector3(0f, y2, z)
				};
				List<Vector3> verts = new List<Vector3>();
				List<int> tris = new List<int>();
				List<Vector2> uv = new List<Vector2>();
				void Quad(Vector3 q0, Vector3 q1, Vector3 q2, Vector3 q3) { int i0 = verts.Count; verts.AddRange(new[] { q0, q1, q2, q3 }); uv.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 0.5f), new Vector2(0, 0.5f) }); tris.AddRange(new[] { i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 }); }
				void Tri(Vector3 t0, Vector3 t1, Vector3 t2) { const float S = 3f; int i0 = verts.Count; verts.AddRange(new[] { t0, t1, t2 }); uv.AddRange(new[] { new Vector2(t0.x / S, t0.z / S), new Vector2(t1.x / S, t1.z / S), new Vector2(t2.x / S, t2.z / S) }); tris.AddRange(new[] { i0, i0 + 1, i0 + 2 }); }
				Tri(array[0], array[2], array[1]);
				Tri(array[3], array[4], array[5]);
				Quad(array[3], array[4], array[1], array[0]);
				Quad(array[4], array[5], array[2], array[1]);
				Quad(array[5], array[3], array[0], array[2]);
				Mesh mesh = new Mesh
				{
					name = "Fondation triangulaire"
				};
				mesh.SetVertices(verts);
				mesh.SetTriangles(tris, 0);
				mesh.SetUVs(0, uv);
				mesh.RecalculateNormals();
				mesh.RecalculateBounds();
				mesh.RecalculateTangents();
				GameObject gameObject = new GameObject("Bloc");
				gameObject.transform.SetParent(root.transform, worldPositionStays: false);
				gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
				gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
				if (colliders)
				{
					MeshCollider meshCollider = gameObject.AddComponent<MeshCollider>();
					meshCollider.sharedMesh = mesh;
					meshCollider.convex = true;
				}
				break;
			}
			case Piece.Escalier:
			{
				for (int i = 0; i < 10; i++)
				{
					Box(new Vector3(0.6f, 0.15f + (float)i * 0.3f - 0f, -1.35f + (float)i * 0.3f) + new Vector3(0f, 0f, 0f), new Vector3(1.6f, 0.3f * (float)(i + 1), 0.3f));
				}
				break;
			}
			}
			if (p == Piece.Mur || p == Piece.Encadrement || p == Piece.Fenetre)
			{
				float num2 = 0.2f;
				float z2 = 0.28f;
				Box(new Vector3(-1.5f + num2 / 2f, (num - 0.01f) / 2f, 0f), new Vector3(num2, num - 0.01f, z2));
				Box(new Vector3(1.5f - num2 / 2f, (num - 0.01f) / 2f, 0f), new Vector3(num2, num - 0.01f, z2));
				Box(new Vector3(0f, num - 0.11f, 0f), new Vector3(3f - 2f * num2 - 0.01f, 0.18f, 0.26f));
				if (p != Piece.Mur)
				{
					Box(new Vector3(0f, 0.025f, 0f), new Vector3((p == Piece.Encadrement) ? 1.22f : (3f - 2f * num2 - 0.01f), 0.05f, 0.3f));
				}
			}
			if (p == Piece.Fondation)
			{
				Box(new Vector3(0f, -0.2f, 0f), new Vector3(3.06f, 0.16f, 3.06f));
			}
			if (p == Piece.Escalier)
			{
				foreach (Transform item in root.transform)
				{
					float y3 = item.GetComponent<MeshFilter>().sharedMesh.bounds.size.y;
					item.localPosition = new Vector3(item.localPosition.x, y3 / 2f, item.localPosition.z);
				}
			}
			return root;
			void Box(Vector3 center, Vector3 size)
			{
				GameObject gameObject2 = new GameObject("Bloc");
				gameObject2.transform.SetParent(root.transform, worldPositionStays: false);
				gameObject2.transform.localPosition = center;
				gameObject2.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Box(size, 3f, 3f);
				gameObject2.AddComponent<MeshRenderer>().sharedMaterials = new Material[2] { mat, mat };
				if (colliders)
				{
					gameObject2.AddComponent<BoxCollider>().size = size;
				}
			}
		}

		public void DamageOnServer(float amount)
		{
			if (IsServer && IsSpawned)
			{
				health.Value -= amount * BuildingRules.Resist[BuildingRules.Clamp(tier.Value)];
				HitFxRpc(health.Value <= 0f);
				if (health.Value <= 0f)
				{
					Demolish(byOwner: false);
				}
			}
		}

		public void RaidDamage(float amount, DmgKind k)
		{
			if (!IsServer || !IsSpawned)
			{
				return;
			}
			float num = Raid.Mul(k, tier.Value);
			if (num <= 0f)
			{
				HitFxRpc(broke: false);
				return;
			}
			health.Value -= amount * num;
			HitFxRpc(health.Value <= 0f);
			if (health.Value <= 0f)
			{
				Demolish(byOwner: false);
			}
		}

		private bool Allowed(RpcParams p)
		{
			return Raid.CanBuild(transform.position, NetBoot.PlayerName(p.Receive.SenderClientId));
		}

		[Rpc(SendTo.Everyone)]
		private void HitFxRpc(bool broke)
		{
			if (GameAudio.I != null)
			{
				GameAudio.I.Play(broke ? "Break" : "Bang", transform.position + Vector3.up * 1.2f, 0.9f, 40f);
			}
		
		}

		public void Demolish(bool byOwner)
		{
			if (!IsServer || !IsSpawned)
			{
				return;
			}
			int value = building.Value;
			_ = cell.Value;
			if (P == Piece.Encadrement)
			{
				Deployable[] array = Deployable.All.ToArray();
				foreach (Deployable deployable in array)
				{
					if (deployable != null && deployable.IsDoor && Vector3.Distance(deployable.transform.position, transform.position) < 0.4f)
					{
						deployable.NetworkObject.Despawn();
					}
				}
			}
			NetworkObject.Despawn();
			bool flag = true;
			int num = 0;
			while (flag && num++ < 20)
			{
				flag = false;
				BuildingBlock[] array2 = All.ToArray();
				foreach (BuildingBlock buildingBlock in array2)
				{
					if (!(buildingBlock == null) && buildingBlock.IsSpawned && buildingBlock.building.Value == value && buildingBlock.P != Piece.Fondation && !StillSupported(buildingBlock))
					{
						buildingBlock.NetworkObject.Despawn();
						flag = true;
					}
				}
			}
		}

		private static bool StillSupported(BuildingBlock k)
		{
			int value = k.building.Value;
			Vector3Int value2 = k.cell.Value;
			switch (k.P)
			{
			case Piece.Sol:
			{
				for (byte b = 0; b < 4; b++)
				{
					Vector3Int c2 = new Vector3Int(value2.x, value2.y - 1, value2.z);
					byte e = b;
					Canon(ref c2, ref e);
					BuildingBlock buildingBlock4 = Find(value, Piece.Mur, c2, e);
					if (buildingBlock4 != null && buildingBlock4.IsSpawned)
					{
						return true;
					}
				}
				return false;
			}
			case Piece.Escalier:
			{
				BuildingBlock buildingBlock3 = Find(value, (value2.y != 0) ? Piece.Sol : Piece.Fondation, value2, 0);
				if (buildingBlock3 != null)
				{
					return buildingBlock3.IsSpawned;
				}
				return false;
			}
			case Piece.Triangle:
			{
				BuildingBlock buildingBlock5 = Find(value, Piece.Fondation, value2, 0);
				if (buildingBlock5 != null)
				{
					return buildingBlock5.IsSpawned;
				}
				return false;
			}
			default:
			{
				Vector3Int c = ((k.edge.Value == 0) ? (value2 + new Vector3Int(0, 0, 1)) : (value2 + new Vector3Int(1, 0, 0)));
				Piece piece = ((value2.y != 0) ? Piece.Sol : Piece.Fondation);
				BuildingBlock buildingBlock = Find(value, piece, value2, 0);
				BuildingBlock buildingBlock2 = Find(value, piece, c, 0);
				if (!(buildingBlock != null) || !buildingBlock.IsSpawned)
				{
					if (buildingBlock2 != null)
					{
						return buildingBlock2.IsSpawned;
					}
					return false;
				}
				return true;
			}
			}
		}

		[Rpc(SendTo.Server)]
		public void UpgradeRpc(byte toTier, RpcParams p = default(RpcParams))
		{
			if (Allowed(p) && BuildingRules.CanUpgrade(tier.Value, toTier))
			{
				PlayerInventory playerInventory = PlayerInventory.ForClient(p.Receive.SenderClientId);
				(string, int) tuple = BuildingRules.UpgradeCost[toTier];
				if (!(playerInventory == null) && playerInventory.ServerRemove(tuple.Item1, tuple.Item2))
				{
					tier.Value = toTier;
					health.Value = TierHealth[toTier];
					UpgradeFxRpc();
				}
			}
		}

		[Rpc(SendTo.Everyone)]
		private void UpgradeFxRpc()
		{
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Hammer", transform.position + Vector3.up, 1f, 35f);
			}
		
		}

		[Rpc(SendTo.Server)]
		public void RepairRpc(RpcParams p = default(RpcParams))
		{
			if (Allowed(p))
			{
				PlayerInventory playerInventory = PlayerInventory.ForClient(p.Receive.SenderClientId);
				(string, int) tuple = TierCost[BuildingRules.Clamp(tier.Value)];
				if (!(playerInventory == null) && playerInventory.ServerRemove(tuple.Item1, Mathf.Max(1, Mathf.CeilToInt((float)tuple.Item2 * 0.2f))))
				{
					health.Value = Mathf.Min(MaxHealth, health.Value + MaxHealth * 0.2f);
					UpgradeFxRpc();
				}
			}
		}

		[Rpc(SendTo.Server)]
		public void DemolishRpc(RpcParams p = default(RpcParams))
		{
			if (Allowed(p))
			{
				Demolish(byOwner: true);
			}
		
		}








	}
}
