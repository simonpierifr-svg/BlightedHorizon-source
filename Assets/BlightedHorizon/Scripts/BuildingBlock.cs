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

		private static Material[] tierMats2;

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

		/// matière principale d'un niveau ; TierMat2 est celle des membrures (la même quand le niveau n'en a qu'une)
		public static Material TierMat(int t)
		{
			if (tierMats == null)
			{
				tierMats = new Material[5];
				tierMats2 = new Material[5];
				for (int i = 0; i < 5; i++)
				{
					string[] m = FormesConstruction.Matieres[i];
					tierMats[i] = Matiere(m[0], Color.white);
					tierMats2[i] = m.Length > 1 ? Matiere(m[1], i == 0 ? new Color(0.86f, 0.77f, 0.68f) : new Color(0.76f, 0.73f, 0.67f)) : tierMats[i];
				}
			}
			return tierMats[t];
		}

		private static Material Matiere(string nom, Color teinte)
		{
			bool planche = nom.StartsWith("C_"); // planches de kit2.py : métal et lissé écrits tels quels dans le masque
			Material material = Mats.Lit(teinte, 0.1f);
			material.name = "Construction " + nom;
			Mats.Albedo(material, Resources.Load<Texture2D>("Textures/" + nom));
			Mats.Normal(material, Resources.Load<Texture2D>("Textures/" + nom + "_nor"));
			Mats.Mask(material, Resources.Load<Texture2D>("Textures/" + nom + "_mask"), planche ? 1f : 0.45f, planche ? 1f : 0f);
			return material;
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

		/// Volumes de collision d'une pièce, dans son repère. Ils fixent aussi l'enveloppe du dessin (FormesConstruction) : ne pas les changer, les sauvegardes et les points d'accroche en dépendent.
		public static List<Bounds> Blocs(Piece p)
		{
			List<Bounds> l = new List<Bounds>();
			void Box(float x, float y, float z, float sx, float sy, float sz)
			{
				l.Add(new Bounds(new Vector3(x, y, z), new Vector3(sx, sy, sz)));
			}
			switch (p)
			{
			case Piece.Fondation:
				Box(0f, -0.7f, 0f, 3f, 1.4f, 3f);
				Box(0f, -0.2f, 0f, 3.06f, 0.16f, 3.06f);
				break;
			case Piece.Sol:
				Box(0f, -0.1f, 0f, 3f, 0.2f, 3f);
				break;
			case Piece.Mur:
				Box(0f, 1.5f, 0f, 3f, 3f, 0.22f);
				break;
			case Piece.Encadrement:
				Box(-1.05f, 1.5f, 0f, 0.9f, 3f, 0.22f);
				Box(1.05f, 1.5f, 0f, 0.9f, 3f, 0.22f);
				Box(0f, 2.625f, 0f, 1.2f, 0.75f, 0.22f);
				break;
			case Piece.Fenetre:
				Box(-1.025f, 1.5f, 0f, 0.95f, 3f, 0.22f);
				Box(1.025f, 1.5f, 0f, 0.95f, 3f, 0.22f);
				Box(0f, 0.55f, 0f, 1.1f, 1.1f, 0.22f);
				Box(0f, 2.55f, 0f, 1.1f, 0.9f, 0.22f);
				break;
			case Piece.Escalier:
				for (int i = 0; i < 10; i++)
				{
					float h = 0.3f * (float)(i + 1);
					Box(0.6f, h / 2f, -1.35f + (float)i * 0.3f, 1.6f, h, 0.3f);
				}
				break;
			}
			if (p == Piece.Mur || p == Piece.Encadrement || p == Piece.Fenetre)
			{
				Box(-1.4f, 1.495f, 0f, 0.2f, 2.99f, 0.28f);
				Box(1.4f, 1.495f, 0f, 0.2f, 2.99f, 0.28f);
				Box(0f, 2.89f, 0f, 2.59f, 0.18f, 0.26f);
				if (p != Piece.Mur)
				{
					Box(0f, 0.025f, 0f, (p == Piece.Encadrement) ? 1.22f : 2.59f, 0.05f, 0.3f);
				}
			}
			return l;
		}

		private static Mesh prisme;

		/// volume de collision de la fondation triangulaire
		private static Mesh Prisme()
		{
			if (prisme == null)
			{
				prisme = new Mesh { name = "Fondation triangulaire" };
				prisme.SetVertices(new List<Vector3> { new Vector3(-1.5f, 0f, 0f), new Vector3(1.5f, 0f, 0f), new Vector3(0f, 0f, 2.598f), new Vector3(-1.5f, -1.4f, 0f), new Vector3(1.5f, -1.4f, 0f), new Vector3(0f, -1.4f, 2.598f) });
				prisme.SetTriangles(new[] { 0, 2, 1, 3, 4, 5, 3, 1, 4, 3, 0, 1, 4, 2, 5, 4, 1, 2, 5, 0, 3, 5, 2, 0 }, 0);
				prisme.RecalculateNormals();
				prisme.RecalculateBounds();
			}
			return prisme;
		}

		/// Dessin d'une pièce : un maillage partagé par toutes les pièces du même niveau (deux de loin et de près). Avec une matière étrangère aux niveaux (aperçu de pose), les blocs nus.
		public static GameObject BuildGeometry(Piece p, Material mat, Transform parent, bool colliders)
		{
			GameObject root = new GameObject(PieceNames[(uint)p]);
			root.transform.SetParent(parent, worldPositionStays: false);
			int niveau = (mat != null && tierMats != null) ? Array.IndexOf(tierMats, mat) : FormesConstruction.Simple;
			if (colliders)
			{
				foreach (Bounds b in Blocs(p))
				{
					GameObject bloc = new GameObject("Bloc");
					bloc.transform.SetParent(root.transform, worldPositionStays: false);
					bloc.transform.localPosition = b.center;
					bloc.AddComponent<BoxCollider>().size = b.size;
				}
				if (p == Piece.Triangle)
				{
					GameObject bloc = new GameObject("Bloc");
					bloc.transform.SetParent(root.transform, worldPositionStays: false);
					MeshCollider meshCollider = bloc.AddComponent<MeshCollider>();
					meshCollider.sharedMesh = Prisme();
					meshCollider.convex = true;
				}
			}
			if (niveau < 0)
			{
				Forme("Aperçu", simple: true);
				return root;
			}
			Renderer pres = Forme("Forme", simple: false), loin = Forme("Forme (simple)", simple: true);
			LODGroup lod = root.AddComponent<LODGroup>();
			lod.SetLODs(new LOD[2] { new LOD(0.11f, new Renderer[1] { pres }), new LOD(0f, new Renderer[1] { loin }) });
			lod.fadeMode = LODFadeMode.CrossFade;
			lod.animateCrossFading = true;
			lod.RecalculateBounds();
			return root;
			Renderer Forme(string nom, bool simple)
			{
				GameObject g = new GameObject(nom);
				g.transform.SetParent(root.transform, worldPositionStays: false);
				Mesh mesh = FormesConstruction.Maillage(p, niveau, simple);
				g.AddComponent<MeshFilter>().sharedMesh = mesh;
				MeshRenderer r = g.AddComponent<MeshRenderer>();
				r.sharedMaterials = mesh.subMeshCount > 1 ? new Material[2] { mat, tierMats2[niveau] } : new Material[1] { mat };
				return r;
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

	/// Formes de la construction : un seul maillage combiné par pièce et par niveau, gardé et partagé par toutes les pièces posées.
	/// Les volumes de collision ne viennent pas d'ici (voir BuildGeometry) : le dessin reste dans leur enveloppe.
	public sealed class FormesConstruction
	{
		public const int Simple = -1;

		public readonly List<Vector3> V = new List<Vector3>();

		public readonly List<Vector3> N = new List<Vector3>();

		public readonly List<Vector2> U = new List<Vector2>();

		public readonly List<int>[] T = new List<int>[2] { new List<int>(), new List<int>() };

		// matières de chaque niveau (couleur, _nor, _mask) : la principale, puis celle des membrures quand elle diffère
		public static readonly string[][] Matieres =
		{
			new[] { "C_branchages", "M_bark" }, new[] { "M_planks" }, new[] { "C_pierre", "W_beton" }, new[] { "C_tole" }, new[] { "C_blinde" }
		};

		// mètres couverts par une répétition de l'image, pour les deux matières
		private static readonly float[,] Carreau = { { 1.5f, 1f }, { 1.4f, 1f }, { 2f, 1.5f }, { 2f, 2f }, { 3f, 3f } };

		// joints entre les planches de M_planks (sept planches par image)
		private static readonly float[] Joints = { 0.0205f, 0.1631f, 0.3135f, 0.4561f, 0.5967f, 0.7393f, 0.8779f, 1.0205f };

		// pierres de C_pierre mises en saillie : contours en mètres dans l'image (kit2.py pierres)
		private static readonly float[][] Saillies =
		{
			new[] { 1.236f, 0.609f, 1.236f, 0.760f, 1.457f, 0.758f, 1.514f, 0.705f, 1.521f, 0.541f, 1.480f, 0.488f, 1.268f, 0.551f },
			new[] { 0.289f, 0.566f, 0.559f, 0.551f, 0.643f, 0.486f, 0.629f, 0.453f, 0.502f, 0.422f, 0.102f, 0.441f, 0.117f, 0.551f },
			new[] { 0.172f, 0.043f, 0.057f, 0.068f, 0.027f, 0.152f, 0.055f, 0.211f, 0.371f, 0.203f, 0.438f, 0.168f, 0.393f, 0.059f },
			new[] { 0.605f, 1.742f, 0.582f, 1.656f, 0.412f, 1.621f, 0.322f, 1.670f, 0.283f, 1.754f, 0.295f, 1.783f, 0.543f, 1.770f },
			new[] { 1.775f, 0.900f, 1.768f, 1.000f, 1.785f, 1.014f, 1.939f, 1.027f, 1.975f, 0.969f, 1.955f, 0.873f, 1.809f, 0.852f },
			new[] { 1.014f, 0.715f, 1.094f, 0.729f, 1.154f, 0.703f, 1.225f, 0.588f, 1.170f, 0.549f, 1.033f, 0.547f, 1.008f, 0.572f },
			new[] { 1.689f, 1.666f, 1.795f, 1.705f, 1.881f, 1.689f, 1.900f, 1.600f, 1.871f, 1.557f, 1.736f, 1.531f, 1.703f, 1.580f },
			new[] { 0.707f, 1.611f, 0.680f, 1.518f, 0.557f, 1.506f, 0.475f, 1.527f, 0.449f, 1.598f, 0.471f, 1.633f, 0.691f, 1.627f },
			new[] { 1.047f, 1.035f, 0.949f, 1.010f, 0.721f, 1.010f, 0.707f, 1.035f, 0.775f, 1.096f, 0.988f, 1.117f, 1.078f, 1.088f },
			new[] { 1.236f, 1.637f, 1.377f, 1.662f, 1.422f, 1.637f, 1.424f, 1.562f, 1.398f, 1.529f, 1.279f, 1.482f, 1.227f, 1.523f },
			new[] { 1.102f, 1.441f, 0.965f, 1.441f, 0.916f, 1.506f, 0.934f, 1.574f, 1.092f, 1.586f, 1.131f, 1.561f, 1.133f, 1.463f },
			new[] { 1.475f, 0.230f, 1.695f, 0.234f, 1.691f, 0.154f, 1.646f, 0.125f, 1.582f, 0.113f, 1.480f, 0.119f, 1.455f, 0.137f },
		};

		private struct Plan
		{
			public Vector3 o, x, y, z;

			public Plan(Vector3 o, Vector3 x, Vector3 y, Vector3 z)
			{
				this.o = o; this.x = x; this.y = y; this.z = z;
			}

			public Vector3 P(float u, float v, float d) => o + x * u + y * v + z * d;
		}

		private readonly int t;

		private readonly System.Random alea;

		private FormesConstruction(int niveau, int graine)
		{
			t = niveau;
			alea = new System.Random(graine);
		}

		private static Vector3 Quart(int i) => i == 0 ? Vector3.forward : i == 1 ? Vector3.right : i == 2 ? Vector3.back : Vector3.left;

		private float R(float a, float b) => a + (b - a) * (float)alea.NextDouble();

		// ------------------------------------------------------------ briques de base

		private Vector2 Image(int m, float u, float v) => new Vector2(u / Carreau[t, m], v / Carreau[t, m]);

		private void Quad(int m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
		{
			int i = V.Count;
			V.Add(a); V.Add(b); V.Add(c); V.Add(d);
			N.Add(na); N.Add(nb); N.Add(nc); N.Add(nd);
			U.Add(ua); U.Add(ub); U.Add(uc); U.Add(ud);
			bool sens = Vector3.Dot(Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a), na + nb + nc + nd) >= 0f;
			T[m].Add(i); T[m].Add(sens ? i + 1 : i + 2); T[m].Add(sens ? i + 2 : i + 1);
			T[m].Add(i); T[m].Add(sens ? i + 2 : i + 3); T[m].Add(sens ? i + 3 : i + 2);
		}

		private void Quad(int m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
		{
			Quad(m, a, b, c, d, n, n, n, n, ua, ub, uc, ud);
		}

		private void Polygone(int m, Vector3[] p, Vector3 n, Vector2[] uv)
		{
			int i = V.Count;
			for (int k = 0; k < p.Length; k++)
			{
				V.Add(p[k]); N.Add(n); U.Add(uv[k]);
			}
			bool sens = Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), n) >= 0f;
			for (int k = 1; k < p.Length - 1; k++)
			{
				T[m].Add(i); T[m].Add(sens ? i + k : i + k + 1); T[m].Add(sens ? i + k + 1 : i + k);
			}
		}

		// ------------------------------------------------------------ membrures : rondin, bois d'œuvre, pierre de taille, profilé

		/// pièce longue de a vers b ; large de l (sens de « cote »), haute de h ; arêtes abattues de c
		private void Barre(int m, Vector3 a, Vector3 b, Vector3 cote, float l, float h, float c, bool bouts = true)
		{
			Vector3 x = (b - a).normalized, y = (cote - x * Vector3.Dot(cote, x)).normalized, z = Vector3.Cross(x, y);
			float lg = (b - a).magnitude, p = l / 2f, q = h / 2f, du = R(0f, 2f), dv = R(0f, 2f);
			Vector2[] s = c > 0f
				? new[] { new Vector2(p, q - c), new Vector2(p - c, q), new Vector2(c - p, q), new Vector2(-p, q - c), new Vector2(-p, c - q), new Vector2(c - p, -q), new Vector2(p - c, -q), new Vector2(p, c - q) }
				: new[] { new Vector2(p, q), new Vector2(-p, q), new Vector2(-p, -q), new Vector2(p, -q) };
			int g = alea.Next(7);
			float w = 0f;
			for (int i = 0; i < s.Length; i++)
			{
				Vector2 e = s[i], f = s[(i + 1) % s.Length], ne = new Vector2(f.y - e.y, e.x - f.x).normalized;
				Vector3 n = y * ne.x + z * ne.y;
				float lar = (f - e).magnitude;
				Vector2 A, B, C, D;
				if (t == 1)
				{
					// une face large occupe une planche de l'image, un chanfrein son bord
					float j0 = Joints[(g + i) % 7] + 0.012f, j1 = Mathf.Min(j0 + Mathf.Max(lar, 0.02f) / 1.4f, Joints[(g + i) % 7 + 1] - 0.012f);
					A = new Vector2(j0, dv); B = new Vector2(j0, dv + lg / 1.4f); C = new Vector2(j1, dv + lg / 1.4f); D = new Vector2(j1, dv);
				}
				else
				{
					A = Image(m, du + w, dv); B = Image(m, du + w, dv + lg); C = Image(m, du + w + lar, dv + lg); D = Image(m, du + w + lar, dv);
				}
				Quad(m, a + y * e.x + z * e.y, b + y * e.x + z * e.y, b + y * f.x + z * f.y, a + y * f.x + z * f.y, n, A, B, C, D);
				w += lar;
			}
			if (!bouts)
			{
				return;
			}
			for (int k = 0; k < 2; k++)
			{
				Vector3[] pt = new Vector3[s.Length];
				Vector2[] uv = new Vector2[s.Length];
				for (int i = 0; i < s.Length; i++)
				{
					pt[i] = (k == 0 ? a : b) + y * s[i].x + z * s[i].y;
					uv[i] = t == 1 ? new Vector2(Mathf.Lerp(Joints[g] + 0.015f, Joints[g + 1] - 0.015f, s[i].x / l + 0.5f), dv + s[i].y / 1.4f) : Image(m, du + s[i].x, dv + s[i].y);
				}
				Polygone(m, pt, k == 0 ? -x : x, uv);
			}
		}

		/// rondin écorcé par endroits, un peu tordu, plus mince à un bout
		private void Rondin(Vector3 a, Vector3 b, float ra, float rb, int cotes = 7, bool bouts = true, float tordu = 0.008f)
		{
			Vector3 x = (b - a).normalized, y = Vector3.Cross(x, Mathf.Abs(x.y) > 0.9f ? Vector3.right : Vector3.up).normalized, z = Vector3.Cross(x, y);
			float lg = (b - a).magnitude, du = R(0f, 1f), dv = R(0f, 1f), tour = Mathf.Max(0.25f, Mathf.Round(2f * Mathf.PI * ra * 4f) / 4f), ph = R(0f, 6f);
			int n = lg > 1.2f ? 2 : 1, i0 = V.Count;
			for (int i = 0; i <= n; i++)
			{
				float f = (float)i / n, r = Mathf.Lerp(ra, rb, f);
				Vector3 c = Vector3.Lerp(a, b, f) + (i == 1 && n == 2 ? (y * R(-1f, 1f) + z * R(-1f, 1f)) * tordu : Vector3.zero);
				for (int j = 0; j <= cotes; j++)
				{
					float an = ph + j * 2f * Mathf.PI / cotes;
					Vector3 d = y * Mathf.Cos(an) + z * Mathf.Sin(an);
					V.Add(c + d * r); N.Add(d); U.Add(new Vector2(du + tour * j / cotes, dv + lg * f));
				}
			}
			for (int i = 0; i < n; i++)
			{
				for (int j = 0; j < cotes; j++)
				{
					int p = i0 + i * (cotes + 1) + j, q = p + cotes + 1;
					Tri(1, p, q, p + 1); Tri(1, p + 1, q, q + 1);
				}
			}
			for (int k = 0; k < 2 && bouts; k++)
			{
				Vector3[] pt = new Vector3[cotes];
				Vector2[] uv = new Vector2[cotes];
				for (int j = 0; j < cotes; j++)
				{
					pt[j] = V[i0 + (k == 0 ? 0 : n * (cotes + 1)) + j];
					uv[j] = Coupe + new Vector2(Mathf.Cos(j * 6.2832f / cotes), Mathf.Sin(j * 6.2832f / cotes)) * 0.012f; // bois clair de la coupe
				}
				Polygone(0, pt, k == 0 ? -x : x, uv);
			}
		}

		private static readonly Vector2 Coupe = new Vector2(0.62f, 0.41f);

		private void Tri(int m, int a, int b, int c)
		{
			bool sens = Vector3.Dot(Vector3.Cross(V[b] - V[a], V[c] - V[a]), N[a] + N[b] + N[c]) >= 0f;
			T[m].Add(a); T[m].Add(sens ? b : c); T[m].Add(sens ? c : b);
		}

		/// ligature d'osier autour d'un rondin
		private void Lien(Vector3 c, Vector3 axe, float r, float large)
		{
			Vector3 y = Vector3.Cross(axe, Mathf.Abs(axe.y) > 0.9f ? Vector3.right : Vector3.up).normalized, z = Vector3.Cross(axe, y);
			float du = R(0f, 1f), dv = R(0f, 1f), pen = R(-0.2f, 0.2f);
			const int k = 7;
			int i0 = V.Count;
			for (int j = 0; j <= k; j++)
			{
				float an = j * 2f * Mathf.PI / k;
				Vector3 d = y * Mathf.Cos(an) + z * Mathf.Sin(an);
				Vector3 g = c + d * r + axe * (Mathf.Sin(an) * r * pen);
				V.Add(g - axe * large / 2f); V.Add(g + axe * large / 2f);
				N.Add((d - axe * 0.45f).normalized); N.Add((d + axe * 0.45f).normalized);
				U.Add(new Vector2(du + j * 2f * Mathf.PI * r / k / 1.5f, dv)); U.Add(new Vector2(du + j * 2f * Mathf.PI * r / k / 1.5f, dv + large / 1.5f));
			}
			for (int j = 0; j < k; j++)
			{
				int p = i0 + j * 2;
				Tri(0, p, p + 1, p + 2); Tri(0, p + 1, p + 3, p + 2);
			}
		}

		/// clou, rivet ou boulon posé sur un plan
		private void Tete(Plan p, float u, float v, float d, float r, float h, int cotes)
		{
			Vector2 im = t == 1 ? new Vector2(Joints[5], 0.3f) : t == 3 ? new Vector2(0.62f + R(-0.1f, 0.1f), 0.3f) : new Vector2(R(0.1f, 0.9f), 0.62f);
			int i0 = V.Count;
			V.Add(p.P(u, v, d + h)); N.Add(p.z); U.Add(im);
			float ph = R(0f, 3f);
			for (int j = 0; j <= cotes; j++)
			{
				float an = ph + j * 2f * Mathf.PI / cotes, cx = Mathf.Cos(an), sy = Mathf.Sin(an);
				V.Add(p.P(u + cx * r, v + sy * r, d)); N.Add((p.x * cx + p.y * sy + p.z * 0.6f).normalized); U.Add(im + (t == 1 ? new Vector2(0f, j * 0.004f) : new Vector2(cx, sy) * 0.006f));
			}
			for (int j = 1; j <= cotes; j++)
			{
				Tri(0, i0, i0 + j, i0 + j + 1);
			}
		}

		/// membrure selon le niveau : a vers b, large l dans le sens « cote », haute h
		private void Membrure(Vector3 a, Vector3 b, Vector3 cote, float l, float h, bool bouts = true)
		{
			if (t == 0)
			{
				float r = Mathf.Min(l, h) / 2f;
				Rondin(a, b, r, r * 0.86f, 7, bouts);
			}
			else
			{
				Barre(t == 2 ? 1 : 0, a, b, cote, l, h, t == 1 ? 0.008f : t == 2 ? 0.014f : t == 3 ? 0.006f : 0.016f, bouts);
			}
		}

		// ------------------------------------------------------------ remplissages : une zone d'un plan, bords gauche et droit réglables en bas et en haut

		private void Fond(Plan p, float a0, float b0, float a1, float b1, float v0, float v1, float d, int m = 0)
		{
			Quad(m, p.P(a0, v0, d), p.P(b0, v0, d), p.P(b1, v1, d), p.P(a1, v1, d), p.z, Image(m, a0, v0), Image(m, b0, v0), Image(m, b1, v1), Image(m, a1, v1));
		}

		/// planches couchées le long de x, empilées le long de y
		private void Lames(Plan p, float a0, float b0, float a1, float b1, float v0, float v1, float large, float jeu, bool abouts = false)
		{
			int n = Mathf.Max(1, Mathf.RoundToInt((v1 - v0) / large));
			Vector2 noir = new Vector2(Joints[5], 0.3f), noir2 = new Vector2(Joints[5], 0.34f);
			Quad(0, p.P(a0, v0, -0.021f), p.P(b0, v0, -0.021f), p.P(b1, v1, -0.021f), p.P(a1, v1, -0.021f), p.z, noir, noir, noir2, noir2);
			int g = alea.Next(7);
			for (int i = 0; i < n; i++)
			{
				float va = Mathf.Lerp(v0, v1, (float)i / n) + jeu / 2f, vb = Mathf.Lerp(v0, v1, (i + 1f) / n) - jeu / 2f, fa = Mathf.InverseLerp(v0, v1, va), fb = Mathf.InverseLerp(v0, v1, vb);
				float ua = Mathf.Lerp(a0, a1, fa), ub = Mathf.Lerp(b0, b1, fa), uc = Mathf.Lerp(b0, b1, fb), ud = Mathf.Lerp(a0, a1, fb), d = -R(0f, 0.007f), dl = R(0f, 1f);
				g = (g + 1 + alea.Next(3)) % 7;
				float j0 = Joints[g] + 0.009f, j1 = Joints[g + 1] - 0.009f;
				if (alea.Next(2) == 0)
				{
					float s = j0; j0 = j1; j1 = s;
				}
				Vector2 F(float u, float j) => new Vector2(j, dl + u / 1.4f);
				Vector3 A = p.P(ua, va, d), B = p.P(ub, va, d), C = p.P(uc, vb, d), D = p.P(ud, vb, d), e = p.z * -0.021f;
				Quad(0, A, B, C, D, p.z, F(ua, j0), F(ub, j0), F(uc, j1), F(ud, j1));
				Quad(0, A, B, B + e, A + e, -p.y, F(ua, j0), F(ub, j0), F(ub, j0 + (j1 - j0) * 0.1f), F(ua, j0 + (j1 - j0) * 0.1f));
				Quad(0, C, D, D + e, C + e, p.y, F(uc, j1), F(ud, j1), F(ud, j1 - (j1 - j0) * 0.1f), F(uc, j1 - (j1 - j0) * 0.1f));
				if (abouts)
				{
					Quad(0, A, D, D + p.z * -0.04f, A + p.z * -0.04f, -p.x, F(ua, j0), F(ua, j1), F(ua + 0.04f, j1), F(ua + 0.04f, j0));
					Quad(0, B, C, C + p.z * -0.04f, B + p.z * -0.04f, p.x, F(ub, j0), F(ub, j1), F(ub + 0.04f, j1), F(ub + 0.04f, j0));
				}
			}
		}

		/// tôle ondulée, ondes debout ; le rang du haut recouvre celui du bas
		private void Onde(Plan p, float u0, float u1, float v0, float v1, float recouvre)
		{
			float pas = v1 - v0 < 1.5f ? 0.15f : 0.125f;
			const float creux = 0.015f;
			int n = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / pas)) * 4;
			bool deux = recouvre > v0 + 0.3f && recouvre < v1 - 0.3f;
			for (int rang = 0; rang < (deux ? 2 : 1); rang++)
			{
				float a = rang == 1 ? recouvre - 0.06f : v0, b = deux && rang == 0 ? recouvre : v1, d = deux && rang == 0 ? -0.006f : 0f, dx = rang * 0.77f;
				int i0 = V.Count;
				for (int i = 0; i <= n; i++)
				{
					float u = Mathf.Lerp(u0, u1, (float)i / n), h = i % 4 == 0 ? 0f : i % 4 == 2 ? -creux : -creux / 2f;
					// quatre facettes par onde, ombrées en rond
					Vector3 nn = i % 2 == 0 ? p.z : (p.z + p.x * (i % 4 == 1 ? 0.5f : -0.5f)).normalized;
					Vector3 pt = p.P(u, 0f, d + h);
					for (int k = 0; k < 2; k++)
					{
						float v = k == 0 ? a : b;
						V.Add(pt + p.y * v); N.Add(nn); U.Add(Image(0, u + dx, v + dx));
					}
				}
				for (int i = 0; i < n; i++)
				{
					int q = i0 + i * 2;
					Tri(0, q, q + 1, q + 2); Tri(0, q + 1, q + 3, q + 2);
				}
			}
		}

		/// plaques d'acier soudées bord à bord : bords abattus et cordon entre deux plaques
		private void Plaques(Plan p, float a0, float b0, float a1, float b1, float v0, float v1, int nu, int nv)
		{
			const float c = 0.012f, e = 0.008f;
			Fond(p, a0, b0, a1, b1, v0, v1, -e);
			for (int j = 0; j < nv; j++)
			{
				float fa = (float)j / nv, fb = (j + 1f) / nv, va = Mathf.Lerp(v0, v1, fa), vb = Mathf.Lerp(v0, v1, fb);
				for (int i = 0; i < nu; i++)
				{
					float g0 = Mathf.Lerp(a0, a1, fa), d0 = Mathf.Lerp(b0, b1, fa), g1 = Mathf.Lerp(a0, a1, fb), d1 = Mathf.Lerp(b0, b1, fb), h = -R(0f, 0.004f), du = R(0f, 3f), dv = R(0f, 3f);
					float[] u = { Mathf.Lerp(g0, d0, (float)i / nu), Mathf.Lerp(g0, d0, (i + 1f) / nu), Mathf.Lerp(g1, d1, (i + 1f) / nu), Mathf.Lerp(g1, d1, (float)i / nu) }, v = { va, va, vb, vb };
					Vector2[] im = new Vector2[4];
					Vector3[] ext = new Vector3[4], inte = new Vector3[4];
					Vector2[] ii = new Vector2[4];
					float mu = (u[0] + u[1] + u[2] + u[3]) / 4f, mv = (va + vb) / 2f, lu = Mathf.Max(0.05f, Mathf.Max(u[1] - u[0], u[2] - u[3])), lv = vb - va;
					for (int k = 0; k < 4; k++)
					{
						float ui = Mathf.Lerp(u[k], mu, 2f * c / lu), vi = Mathf.Lerp(v[k], mv, 2f * c / lv);
						ext[k] = p.P(Mathf.Lerp(u[k], mu, 0.6f * c / lu), Mathf.Lerp(v[k], mv, 0.6f * c / lv), -e); inte[k] = p.P(ui, vi, h);
						im[k] = Image(0, du + u[k], dv + v[k]); ii[k] = Image(0, du + ui, dv + vi);
					}
					Quad(0, inte[0], inte[1], inte[2], inte[3], p.z, ii[0], ii[1], ii[2], ii[3]);
					for (int k = 0; k < 4; k++)
					{
						int l = (k + 1) % 4;
						Vector3 bord = Vector3.Cross(ext[l] - ext[k], p.z).normalized;
						if (Vector3.Dot(bord, ext[k] - p.P(mu, mv, 0f)) < 0f)
						{
							bord = -bord;
						}
						Quad(0, ext[k], ext[l], inte[l], inte[k], (bord + p.z * 0.8f).normalized, im[k], im[l], ii[l], ii[k]);
					}
					if (i > 0)
					{
						Cordon(p, u[0], va, u[3], vb);
					}
				}
				if (j > 0)
				{
					Cordon(p, Mathf.Lerp(a0, a1, fa), va, Mathf.Lerp(b0, b1, fa), va);
				}
			}
		}

		private void Cordon(Plan p, float u0, float v0, float u1, float v1)
		{
			const float r = 0.009f;
			Vector2 s = new Vector2(u1 - u0, v1 - v0);
			float lg = s.magnitude;
			s /= Mathf.Max(lg, 0.001f);
			Vector2 c = new Vector2(-s.y, s.x) * r;
			Vector3 nc = p.x * c.x / r + p.y * c.y / r;
			Vector3 g0 = p.P(u0 - c.x, v0 - c.y, -0.007f), g1 = p.P(u1 - c.x, v1 - c.y, -0.007f), m0 = p.P(u0, v0, 0.003f), m1 = p.P(u1, v1, 0.003f), d0 = p.P(u0 + c.x, v0 + c.y, -0.007f), d1 = p.P(u1 + c.x, v1 + c.y, -0.007f);
			// le joint des plaques de l'image (v = 0,155 en partant du haut) sert de matière au cordon
			Vector2 A = new Vector2(u0 / 3f, 0.835f), B = new Vector2(u0 / 3f + lg / 3f, 0.835f), k = new Vector2(0f, 0.006f);
			Vector3 na = (p.z - nc * 0.9f).normalized, nb = (p.z + nc * 0.9f).normalized;
			Quad(0, g0, g1, m1, m0, na, na, p.z, p.z, A - k, B - k, B, A);
			Quad(0, m0, m1, d1, d0, p.z, p.z, nb, nb, A, B, B + k, A + k);
		}

		/// maçonnerie : l'image sur le plan, et quelques pierres vraiment en saillie, à leur place dans l'image
		private void Pierres(Plan p, float a0, float b0, float a1, float b1, float v0, float v1, float saillie, Func<float, float, bool> dedans = null)
		{
			if (dedans == null)
			{
				Fond(p, a0, b0, a1, b1, v0, v1, 0f);
				dedans = (u, v) => v > v0 + 0.01f && v < v1 - 0.01f && u > Mathf.Lerp(a0, a1, (v - v0) / (v1 - v0)) + 0.01f && u < Mathf.Lerp(b0, b1, (v - v0) / (v1 - v0)) - 0.01f;
			}
			if (saillie <= 0f)
			{
				return;
			}
			float gauche = Mathf.Min(a0, a1), droite = Mathf.Max(b0, b1);
			for (int i = Mathf.FloorToInt(gauche / 2f); i * 2f < droite; i++)
			{
				for (int j = Mathf.FloorToInt(v0 / 2f); j * 2f < v1; j++)
				{
					foreach (float[] c in Saillies)
					{
						int n = c.Length / 2;
						bool ok = true;
						float mu = 0f, mv = 0f;
						for (int k = 0; k < n && ok; k++)
						{
							ok = dedans(c[k * 2] + i * 2f, c[k * 2 + 1] + j * 2f);
							mu += (c[k * 2] + i * 2f) / n; mv += (c[k * 2 + 1] + j * 2f) / n;
						}
						if (!ok)
						{
							continue;
						}
						float h = saillie * R(0.55f, 1f);
						Vector3[] haut = new Vector3[n];
						Vector2[] im = new Vector2[n];
						for (int k = 0; k < n; k++)
						{
							float u = c[k * 2] + i * 2f, v = c[k * 2 + 1] + j * 2f;
							Vector2 r = new Vector2(mu - u, mv - v).normalized * 0.012f;
							haut[k] = p.P(u + r.x, v + r.y, h + R(-0.003f, 0.003f)); im[k] = Image(0, u + r.x, v + r.y);
						}
						Polygone(0, haut, p.z, im);
						for (int k = 0; k < n; k++)
						{
							int l = (k + 1) % n;
							float ua = c[k * 2] + i * 2f, va = c[k * 2 + 1] + j * 2f, ub = c[l * 2] + i * 2f, vb = c[l * 2 + 1] + j * 2f;
							Vector2 e = new Vector2(vb - va, ua - ub).normalized;
							if (e.x * (ua - mu) + e.y * (va - mv) < 0f)
							{
								e = -e;
							}
							Quad(0, p.P(ua, va, 0f), p.P(ub, vb, 0f), haut[l], haut[k], (p.x * e.x + p.y * e.y + p.z * 0.5f).normalized, Image(0, ua, va), Image(0, ub, vb), im[l], im[k]);
						}
					}
				}
			}
		}

		/// paroi debout selon le niveau
		private void Paroi(Plan p, float u0, float u1, float v0, float v1, float saillie = 0.02f)
		{
			switch (t)
			{
			case 0:
				Fond(p, u0, u1, u0, u1, v0, v1, 0f);
				break;
			case 1:
				// planches debout : même dessin, le plan tourné d'un quart de tour
				Lames(new Plan(p.o, p.y, p.x, p.z), v0, v1, v0, v1, u0, u1, 0.2f, 0.006f);
				break;
			case 2:
				Pierres(p, u0, u1, u0, u1, v0, v1, saillie);
				break;
			case 3:
				Onde(p, u0, u1, v0, v1, 1.6f);
				break;
			default:
				Plaques(p, u0, u1, u0, u1, v0, v1, Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / 1.45f)), Mathf.Max(1, Mathf.RoundToInt((v1 - v0) / 1.2f)));
				break;
			}
		}

		/// plancher ou dallage, à fleur du plan
		private void Dessus(Plan p, float a0, float b0, float a1, float b1, float v0, float v1)
		{
			switch (t)
			{
			case 0:
			{
				// rondins serrés, à peine bombés, sur un fond qui bouche les creux
				Fond(p, a0, b0, a1, b1, v0, v1, -0.037f, 1);
				int n = Mathf.RoundToInt((v1 - v0) / 0.2f);
				for (int i = 0; i < n; i++)
				{
					float du = R(0f, 1f), dl = R(0f, 1f), h = R(0f, 0.006f);
					for (int k = 0; k < 4; k++)
					{
						float s0 = k / 4f, s1 = (k + 1) / 4f, va = Mathf.Lerp(v0, v1, (i + s0) / n), vb = Mathf.Lerp(v0, v1, (i + s1) / n), fa = (va - v0) / (v1 - v0), fb = (vb - v0) / (v1 - v0);
						float da = -h - 0.03f * (2f * s0 - 1f) * (2f * s0 - 1f), db = -h - 0.03f * (2f * s1 - 1f) * (2f * s1 - 1f);
						float ua = Mathf.Lerp(a0, a1, fa), ub = Mathf.Lerp(b0, b1, fa), uc = Mathf.Lerp(b0, b1, fb), ud = Mathf.Lerp(a0, a1, fb);
						Vector3 na = (p.z + p.y * (2f * s0 - 1f) * 0.9f).normalized, nb = (p.z + p.y * (2f * s1 - 1f) * 0.9f).normalized;
						Quad(1, p.P(ua, va, da), p.P(ub, va, da), p.P(uc, vb, db), p.P(ud, vb, db), na, na, nb, nb, new Vector2(du + s0 * 0.25f, dl + ua), new Vector2(du + s0 * 0.25f, dl + ub), new Vector2(du + s1 * 0.25f, dl + uc), new Vector2(du + s1 * 0.25f, dl + ud));
					}
				}
				break;
			}
			case 1:
				Lames(p, a0, b0, a1, b1, v0, v1, 0.2f, 0.005f, abouts: true);
				break;
			case 2:
				Pierres(p, a0, b0, a1, b1, v0, v1, 0f);
				break;
			default:
				Plaques(p, a0, b0, a1, b1, v0, v1, a1 > a0 + 0.1f ? 1 : 2, 2);
				break;
			}
		}

		// ------------------------------------------------------------ pièces

		public static FormesConstruction Dessiner(Piece p, int niveau, bool simple)
		{
			FormesConstruction f = new FormesConstruction(Mathf.Max(0, niveau), 17 + (int)p * 31 + niveau * 7);
			if (simple || niveau < 0)
			{
				f.Boites(p, niveau < 0);
				return f;
			}
			switch (p)
			{
			case Piece.Mur:
			case Piece.Encadrement:
			case Piece.Fenetre:
				f.Mur(p);
				break;
			case Piece.Fondation:
				f.Socle();
				break;
			case Piece.Triangle:
				f.Triangle();
				break;
			case Piece.Sol:
				f.Sol();
				break;
			case Piece.Escalier:
				f.Escalier();
				break;
			}
			return f;
		}

		private const float H = 2.998f; // un rien sous le sol de l'étage, pour ne pas scintiller avec lui

		private void Mur(Piece p)
		{
			Plan av = new Plan(new Vector3(0f, 0f, 0.11f), Vector3.right, Vector3.up, Vector3.forward), ar = new Plan(new Vector3(0f, 0f, -0.11f), Vector3.left, Vector3.up, Vector3.back);
			float demi = p == Piece.Encadrement ? 0.6f : 0.55f, bas = p == Piece.Fenetre ? 1.1f : 0f, haut = p == Piece.Encadrement ? 2.25f : 2.1f, j = 0.09f;
			bool plein = p == Piece.Mur;
			float bord = 1.5f - (t == 0 ? 0.004f : 0.06f); // le clayonnage va jusqu'au bout, ailleurs les montants ferment le mur
			foreach (Plan f in new[] { av, ar })
			{
				if (plein)
				{
					Paroi(f, -bord, bord, 0f, H - 0.04f);
					continue;
				}
				float q = t == 0 ? 0.03f : 0f; // les rondins de l'encadrement dépassent du clayonnage
				Paroi(f, -bord, -demi - q, 0f, H - 0.04f);
				Paroi(f, demi + q, bord, 0f, H - 0.04f);
				Paroi(f, -demi - q, demi + q, haut + q, H - 0.04f);
				if (bas > 0f)
				{
					Paroi(f, -demi - q, demi + q, 0f, bas - q);
				}
			}
			// dessous : le mur déborde de la fondation de la moitié de son épaisseur
			Fond(new Plan(new Vector3(0f, 0.002f, 0f), Vector3.right, Vector3.forward, Vector3.down), -bord, bord, -bord, bord, -0.11f, 0.11f, 0f);
			// montants et sablières
			for (int s = -1; s <= 1; s += 2)
			{
				if (t == 2)
				{
					Chaine(s * 1.5f, -s, 0f, H - 0.14f, 0.265f, 0.24f, 0.4f, 0.41f);
				}
				else
				{
					float l = t == 0 ? 0.15f : t == 4 ? 0.18f : 0.13f, prof = t == 0 ? 0.15f : 0.276f;
					if (t == 0)
					{
						Rondin(new Vector3(s * 1.42f, 0f, 0.062f), new Vector3(s * 1.42f, H, 0.062f), 0.075f, 0.066f); Rondin(new Vector3(s * 1.42f, 0f, -0.062f), new Vector3(s * 1.42f, H, -0.062f), 0.075f, 0.066f);
						Bout(s * 1.496f, s);
					}
					else
					{
						Membrure(new Vector3(s * (1.5f - l / 2f), 0f, 0f), new Vector3(s * (1.5f - l / 2f), H, 0f), Vector3.right, l, prof);
					}
				}
			}
			float e = t == 0 ? 0.13f : t == 3 ? 0.09f : 0.14f, dedans = t == 0 ? 1.5f : t == 2 ? 1.5f : 1.5f - 0.12f;
			if (t == 0)
			{
				foreach (float z in new[] { 0.068f, -0.068f })
				{
					Rondin(new Vector3(-1.5f, H - 0.07f, z), new Vector3(1.5f, H - 0.07f, z), 0.068f, 0.06f);
				}
			}
			else
			{
				Membrure(new Vector3(-dedans, H - e / 2f, 0f), new Vector3(dedans, H - e / 2f, 0f), Vector3.up, e, 0.262f, t == 2);
			}
			foreach (Plan f in new[] { av, ar })
			{
				// traverses clouées, rivetées ou soudées sur la paroi ; elles s'arrêtent aux ouvertures
				float g = t == 0 ? 1.46f : 1.5f - (t == 4 ? 0.17f : 0.12f), d = demi + j;
				if (t != 2)
				{
					if (plein)
					{
						Traverse(f, -g, g, 0.08f); Traverse(f, -g, g, 1.5f);
						if (t != 1 && t != 4)
						{
							Montant(f, 0f, 0.1f, H - 0.12f);
						}
						if (t == 1 && f.z.z > 0f)
						{
							Echarpe(f, -g + 0.02f, 0.14f, g - 0.02f, 1.43f); Echarpe(f, -g + 0.02f, H - 0.15f, g - 0.02f, 1.57f);
						}
					}
					else
					{
						foreach (int s in new[] { -1, 1 })
						{
							float a = s < 0 ? -g : d, b = s < 0 ? -d : g;
							Traverse(f, a, b, 0.08f); Traverse(f, a, b, 1.5f);
						}
						if (p == Piece.Fenetre)
						{
							Traverse(f, -d, d, 0.08f);
						}
					}
				}
			}
			if (plein)
			{
				if (t == 2)
				{
					Barre(1, new Vector3(-1.5f, 0.09f, 0f), new Vector3(1.5f, 0.09f, 0f), Vector3.up, 0.18f, 0.27f, 0.02f);
				}
				return;
			}
			// encadrement de l'ouverture : jambages, linteau, appui ou seuil ; le vide garde ses dimensions
			for (int s = -1; s <= 1; s += 2)
			{
				if (t == 2)
				{
					Chaine(s * demi, s, bas, haut, 0.262f, 0.16f, 0.27f, 0.375f);
				}
				else
				{
					Membrure(new Vector3(s * (demi + j / 2f), bas, 0f), new Vector3(s * (demi + j / 2f), haut + (t == 0 ? 0.02f : 0f), 0f), Vector3.right, j, t == 0 ? j : 0.262f, false);
				}
			}
			if (t == 0)
			{
				// deux rondins de front, devant et derrière, pour l'épaisseur du mur
				foreach (float z in new[] { 0.085f, -0.085f })
				{
					for (int s = -1; s <= 1; s += 2)
					{
						Fond(new Plan(new Vector3(s * (demi + 0.03f), 0f, 0f), Vector3.forward, Vector3.up, Vector3.left * s), z > 0f ? 0f : -0.11f, z > 0f ? 0.11f : 0f, z > 0f ? 0f : -0.11f, z > 0f ? 0.11f : 0f, bas, haut, 0f);
						Rondin(new Vector3(s * (demi + j / 2f), bas, z), new Vector3(s * (demi + j / 2f), haut + 0.03f, z), j / 2f, j / 2f, 6, false, 0f); Lien(new Vector3(s * (demi + 0.045f), haut - 0.06f, z), Vector3.up, 0.053f, 0.05f);
					}
					Fond(new Plan(new Vector3(0f, haut + 0.03f, 0f), Vector3.right, Vector3.forward, Vector3.down), -demi - 0.03f, demi + 0.03f, -demi - 0.03f, demi + 0.03f, z > 0f ? 0f : -0.11f, z > 0f ? 0.11f : 0f, 0f);
					Rondin(new Vector3(-demi - 0.16f, haut + 0.048f, z), new Vector3(demi + 0.16f, haut + 0.048f, z), 0.048f, 0.044f, 6, true, 0f);
				}
				Rondin(new Vector3(-demi - 0.1f, haut + 0.048f, 0f), new Vector3(demi + 0.1f, haut + 0.048f, 0f), 0.047f, 0.044f, 6, false, 0f);
			}
			else
			{
				float dl = t == 2 ? 0.2f : 0.09f, lh = t == 2 ? 0.2f : 0.1f;
				Membrure(new Vector3(-demi - dl, haut + lh / 2f, 0f), new Vector3(demi + dl, haut + lh / 2f, 0f), Vector3.up, lh, 0.27f);
			}
			if (p == Piece.Fenetre)
			{
				if (t == 0)
				{
					foreach (float z in new[] { 0.09f, 0f, -0.09f })
					{
						Rondin(new Vector3(-demi - 0.13f, 1.053f, z), new Vector3(demi + 0.13f, 1.053f, z), 0.047f, 0.045f, 6, true, 0f);
					}
				}
				else
				{
					Membrure(new Vector3(-demi - 0.06f, 1.065f, 0f), new Vector3(demi + 0.06f, 1.065f, 0f), Vector3.up, 0.07f, 0.296f);
				}
			}
			else if (t == 0)
			{
				Fond(new Plan(new Vector3(0f, 0.045f, 0f), Vector3.right, Vector3.forward, Vector3.up), -0.6f, 0.6f, -0.6f, 0.6f, -0.14f, 0.14f, 0f);
				Fond(av, -0.6f, 0.6f, -0.6f, 0.6f, 0f, 0.045f, 0.03f); Fond(ar, -0.6f, 0.6f, -0.6f, 0.6f, 0f, 0.045f, 0.03f);
			}
			else
			{
				Barre(t == 2 ? 1 : 0, new Vector3(-0.6f, 0.0245f, 0f), new Vector3(0.6f, 0.0245f, 0f), Vector3.up, 0.049f, 0.296f, 0.006f, false);
			}
		}

		/// bout du mur de clayonnage : ferme l'épaisseur entre les deux faces
		private void Bout(float x, int s)
		{
			Fond(new Plan(new Vector3(x, 0f, 0f), Vector3.forward, Vector3.up, Vector3.right * s), -0.11f, 0.11f, -0.11f, 0.11f, 0f, H, 0f);
		}

		/// chaîne d'angle ou jambage : pierres de taille longues et courtes, une sur deux ; s = sens vers l'intérieur de la maçonnerie
		private void Chaine(float x, int s, float y0, float y1, float prof, float court, float lng, float pas)
		{
			int n = Mathf.Max(2, Mathf.RoundToInt((y1 - y0) / pas));
			for (int i = 0; i < n; i++)
			{
				float a = Mathf.Lerp(y0, y1, (float)i / n) + 0.004f, b = Mathf.Lerp(y0, y1, (i + 1f) / n) - 0.004f, l = (i % 2 == 0 ? lng : court) + R(-0.02f, 0.02f), pr = prof - R(0f, 0.012f);
				Barre(1, new Vector3(x + s * l / 2f, a, 0f), new Vector3(x + s * l / 2f, b, 0f), Vector3.right, l, pr, 0.012f);
			}
		}

		private void Traverse(Plan p, float u0, float u1, float v)
		{
			if (u1 - u0 < 0.1f)
			{
				return;
			}
			switch (t)
			{
			case 0:
				Demi(p, u0, v, u1, v, 0.045f);
				for (int i = 0; i < 3; i++)
				{
					float u = u1 - u0 > 2f ? (i - 1) * 1.42f : i == 0 ? Mathf.Sign(u0 + u1) * 1.42f : float.NaN;
					if (u > u0 && u < u1) // faux aussi pour NaN
					{
						Lien(p.P(u, v, -0.045f), Vector3.up, 0.084f, 0.055f);
					}
				}
				break;
			case 1:
			{
				Planche(p, u0, v, u1, v, 0.15f, 0.027f);
				for (float u = u0 + 0.06f; u < u1; u += 0.2f)
				{
					Tete(p, u, v + 0.035f, 0.027f, 0.009f, 0.004f, 4);
					Tete(p, u + 0.02f, v - 0.04f, 0.027f, 0.009f, 0.004f, 4);
				}
				break;
			}
			case 3:
				Planche(p, u0, v, u1, v, 0.07f, 0.026f);
				for (float u = u0 + 0.1f; u < u1; u += 0.2f)
				{
					Tete(p, u, v, 0.026f, 0.013f, 0.009f, 6);
				}
				break;
			case 4:
				Planche(p, u0, v, u1, v, 0.12f, 0.022f);
				for (float u = u0 + 0.07f; u < u1; u += 0.36f)
				{
					Tete(p, u, v, 0.022f, 0.021f, 0.012f, 6);
				}
				break;
			}
		}

		private void Montant(Plan p, float u, float v0, float v1)
		{
			if (t == 0)
			{
				for (int s = -1; s <= 1; s += 2)
				{
					Demi(p, s * 0.72f, v0, s * 0.72f, v1, 0.036f);
				}
				Demi(p, u, v0, u, v1, 0.042f);
				Lien(p.P(u, 1.5f, -0.045f), Vector3.up, 0.082f, 0.055f);
			}
			else
			{
				Planche(p, u, v0, u, v1, 0.07f, 0.021f);
			}
		}

		private void Echarpe(Plan p, float u0, float v0, float u1, float v1)
		{
			Planche(p, u0, v0, u1, v1, 0.14f, 0.024f);
		}

		/// plat posé sur un plan : dessus et chants (le dos ne se voit pas)
		private void Planche(Plan p, float u0, float v0, float u1, float v1, float large, float ep)
		{
			Vector2 s = new Vector2(u1 - u0, v1 - v0);
			float lg = s.magnitude, c = 0.005f, du = R(0f, 2f), dv = R(0f, 2f);
			s /= lg;
			Vector2 w = new Vector2(-s.y, s.x) * (large / 2f);
			int g = alea.Next(7);
			float j0 = Joints[g] + 0.01f, j1 = Mathf.Min(j0 + large / 1.4f, Joints[g + 1] - 0.01f);
			Vector2 I(float l, float k) => t == 1 ? new Vector2(Mathf.Lerp(j0, j1, k), dv + l / 1.4f) : Image(0, du + k * large, dv + l);
			Vector3 P(float l, float k, float d) => p.P(u0 + s.x * l + w.x * k, v0 + s.y * l + w.y * k, d);
			float r = 1f - 2f * c / large;
			Vector3 cote = p.x * w.normalized.x + p.y * w.normalized.y, lon = p.x * s.x + p.y * s.y;
			Quad(0, P(0f, -r, ep), P(lg, -r, ep), P(lg, r, ep), P(0f, r, ep), p.z, I(0f, 0.04f), I(lg, 0.04f), I(lg, 0.96f), I(0f, 0.96f));
			for (int k = -1; k <= 1; k += 2)
			{
				Vector3 n = (cote * k + p.z * 0.45f).normalized;
				Quad(0, P(0f, k * r, ep), P(lg, k * r, ep), P(lg, k, 0f), P(0f, k, 0f), n, I(0f, k < 0 ? 0.1f : 0.9f), I(lg, k < 0 ? 0.1f : 0.9f), I(lg, k < 0 ? 0f : 1f), I(0f, k < 0 ? 0f : 1f));
				float l = k < 0 ? 0f : lg;
				Quad(0, P(l, -1f, 0f), P(l, 1f, 0f), P(l, r, ep), P(l, -r, ep), lon * k, I(l, 0f), I(l, 1f), I(l + ep, 1f), I(l + ep, 0f));
			}
		}

		/// demi-rondin à moitié noyé dans une paroi
		private void Demi(Plan p, float u0, float v0, float u1, float v1, float r)
		{
			Vector2 s = new Vector2(u1 - u0, v1 - v0);
			float lg = s.magnitude, du = R(0f, 1f), dv = R(0f, 1f);
			s /= lg;
			Vector3 c = p.y * s.x - p.x * s.y;
			const int k = 4;
			int n = lg > 1.6f ? 2 : 1, i0 = V.Count;
			for (int i = 0; i <= n; i++)
			{
				float l = lg * i / n, ri = r * (1f - 0.12f * i / n), de = n == 2 && i == 1 ? R(-0.012f, 0.012f) : 0f;
				for (int j = 0; j <= k; j++)
				{
					float an = Mathf.PI * j / k;
					Vector3 d = c * Mathf.Cos(an) + p.z * Mathf.Sin(an);
					V.Add(p.P(u0 + s.x * l, v0 + s.y * l, -0.016f) + c * de + d * ri); N.Add(d); U.Add(new Vector2(du + 0.25f * j / k, dv + l));
				}
			}
			for (int i = 0; i < n; i++)
			{
				for (int j = 0; j < k; j++)
				{
					int a = i0 + i * (k + 1) + j, b = a + k + 1;
					Tri(1, a, b, a + 1); Tri(1, a + 1, b, b + 1);
				}
			}
		}

		// ------------------------------------------------------------ fondations, sols, escalier

		private void Socle()
		{
			Plan haut = new Plan(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);
			Dessus(haut, -1.5f, 1.5f, -1.5f, 1.5f, -1.5f, 1.5f);
			for (int i = 0; i < 4; i++)
			{
				Vector3 n = Quart(i), x = Vector3.Cross(Vector3.up, n);
				Cote(n * 1.5f, x, n, 1.5f, 0.028f);
				Vector3 c = (n + x) * (t == 0 ? 1.44f : 1.452f);
				Coin(c, x, n);
			}
			// dessous fermé : sur une pente, on voyait à travers
			Fond(new Plan(new Vector3(0f, -1.39f, 0f), Vector3.right, Vector3.forward, Vector3.down), -1.5f, 1.5f, -1.5f, 1.5f, -1.5f, 1.5f, 0f, t == 2 || t == 0 ? 1 : 0);
		}

		private void Triangle()
		{
			Plan haut = new Plan(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);
			Dessus(haut, -1.5f, 1.5f, 0f, 0f, 0f, 2.598f);
			Fond(new Plan(new Vector3(0f, -1.39f, 0f), Vector3.right, Vector3.forward, Vector3.down), -1.5f, 1.5f, 0f, 0f, 0f, 2.598f, 0f, t == 2 || t == 0 ? 1 : 0);
			Vector3[] s = { new Vector3(1.5f, 0f, 0f), new Vector3(-1.5f, 0f, 0f), new Vector3(0f, 0f, 2.598f) };
			Vector3 centre = new Vector3(0f, 0f, 0.866f);
			for (int i = 0; i < 3; i++)
			{
				Vector3 a = s[i], b = s[(i + 1) % 3], m = (a + b) / 2f, n = (m - centre).normalized, x = Vector3.Cross(Vector3.up, n);
				Cote(m - n * 0.03f, x, n, 1.449f, 0.027f, 0.1f);
				if (t != 2)
				{
					Vector3 c = a + (centre - a).normalized * 0.135f;
					Membrure(c + Vector3.up * -1.4f, c + Vector3.up * (t == 0 ? -0.04f : -0.024f), x, t == 0 ? 0.13f : 0.09f, t == 0 ? 0.13f : 0.09f);
				}
			}
		}

		/// flanc d'une fondation : remplissage, ceinture haute et traverse
		private void Cote(Vector3 o, Vector3 x, Vector3 n, float demi, float dehors, float court = 0.06f)
		{
			Plan p = new Plan(o, x, Vector3.up, n);
			if (t == 0)
			{
				// rondins empilés : demi-rondins couchés du sol à la ceinture
				Fond(p, -demi, demi, -demi, demi, -1.4f, -0.03f, -0.03f);
				Fond(p, -demi, demi, -demi, demi, -0.16f, -0.003f, -0.002f, 1);
				for (int i = 0; i < 6; i++)
				{
					Demi(new Plan(o - n * 0.075f, x, Vector3.up, n), court - demi, -0.14f - i * 0.225f, demi - court, -0.14f - i * 0.225f, 0.116f);
				}
				return;
			}
			Paroi(p, -demi, demi, -1.4f, -0.1f, 0.022f);
			float h = t == 3 ? 0.12f : 0.16f, y = -0.018f;
			Membrure(p.P(-demi, y - h / 2f, dehors - 0.06f), p.P(demi, y - h / 2f, dehors - 0.06f), Vector3.up, h, 0.12f);
			if (t == 2 || t == 4)
			{
				// chant du dallage ou de la tôle
				Fond(p, -demi, demi, -demi, demi, -0.05f, t == 4 ? -0.008f : 0f, 0f, t == 2 ? 1 : 0);
			}
			else if (t == 3)
			{
				Fond(p, -demi, demi, -demi, demi, -0.05f, -0.008f, 0f);
			}
			if (t != 2)
			{
				Traverse(p, -demi, demi, -0.95f);
				if (t == 1 || t == 3)
				{
					for (float u = -demi + 0.2f; u < demi; u += 0.4f)
					{
						Tete(p, u, y - h / 2f, dehors, t == 1 ? 0.012f : 0.014f, 0.006f, t == 1 ? 4 : 6);
					}
				}
			}
		}

		private void Coin(Vector3 c, Vector3 x, Vector3 n)
		{
			if (t == 2)
			{
				for (int i = 0; i < 3; i++)
				{
					bool lx = i % 2 == 0;
					float a = 0.36f, b = 0.2f;
					Vector3 m = c + (x + n) * 0.07f - x * ((lx ? a : b) / 2f) - n * ((lx ? b : a) / 2f);
					Barre(1, m + Vector3.up * (-1.4f + i * 0.4f), m + Vector3.up * (-1.4f + i * 0.4f + 0.392f), x, lx ? a : b, lx ? b : a, 0.014f);
				}
				return;
			}
			Membrure(c + Vector3.up * -1.4f, c + Vector3.up * (t == 0 ? -0.035f : -0.022f), x, t == 0 ? 0.17f : 0.146f, t == 0 ? 0.17f : 0.146f);
			if (t == 0)
			{
				Lien(c + Vector3.up * -0.25f, Vector3.up, 0.09f, 0.07f); Lien(c + Vector3.up * -0.7f, Vector3.up, 0.09f, 0.07f);
			}
		}

		private void Sol()
		{
			Plan haut = new Plan(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up), bas = new Plan(new Vector3(0f, -0.045f, 0f), Vector3.right, Vector3.forward, Vector3.down);
			Dessus(haut, -1.5f, 1.5f, -1.5f, 1.5f, -1.5f, 1.5f);
			if (t == 1)
			{
				// dessous des planches : l'image entière, joints compris
				Quad(0, bas.P(-1.5f, -1.5f, 0f), bas.P(1.5f, -1.5f, 0f), bas.P(1.5f, 1.5f, 0f), bas.P(-1.5f, 1.5f, 0f), Vector3.down, new Vector2(0f, 0f), new Vector2(0f, 2.143f), new Vector2(2.143f, 2.143f), new Vector2(2.143f, 0f));
			}
			else
			{
				Fond(bas, -1.5f, 1.5f, -1.5f, 1.5f, -1.5f, 1.5f, 0f, t == 2 ? 1 : 0);
			}
			float h = 0.155f, y = -0.2f + h / 2f;
			for (int i = 0; i < 4; i++)
			{
				Vector3 n = Quart(i), x = Vector3.Cross(Vector3.up, n);
				if (t == 0)
				{
					Rondin(n * 1.43f - x * 1.5f + Vector3.up * -0.13f, n * 1.43f + x * 1.5f + Vector3.up * -0.13f, 0.068f, 0.064f);
					continue;
				}
				bool plein = i % 2 == 0;
				Membrure(n * 1.45f - x * (plein ? 1.5f : 1.4f) + Vector3.up * y, n * 1.45f + x * (plein ? 1.5f : 1.4f) + Vector3.up * y, Vector3.up, h, 0.1f, plein);
				Fond(new Plan(n * 1.499f, x, Vector3.up, n), -1.5f, 1.5f, -1.5f, 1.5f, -0.06f, t == 1 ? -0.03f : t == 0 ? -0.004f : t == 2 ? 0f : -0.008f, 0f, t == 2 || t == 0 ? 1 : 0);
			}
			// solives sous le plancher, en travers des planches
			int nb = t == 1 ? 5 : t == 2 ? 3 : 4;
			for (int i = 1; i <= nb; i++)
			{
				float a = -1.45f + 2.9f * i / (nb + 1);
				if (t == 0)
				{
					Rondin(new Vector3(a, -0.125f, -1.42f), new Vector3(a, -0.125f, 1.42f), 0.062f, 0.056f, 7, false);
				}
				else
				{
					Membrure(new Vector3(a, y + 0.01f, -1.41f), new Vector3(a, y + 0.01f, 1.41f), Vector3.right, t == 2 ? 0.16f : 0.075f, h - 0.02f, false);
				}
			}
		}

		private void Escalier()
		{
			const float x0 = -0.2f, x1 = 1.4f, m = 0.3f;
			Plan g = new Plan(new Vector3(x0 + 0.03f, 0f, 0f), Vector3.back, Vector3.up, Vector3.left), d = new Plan(new Vector3(x1 - 0.03f, 0f, 0f), Vector3.forward, Vector3.up, Vector3.right);
			Plan face = new Plan(Vector3.zero, Vector3.right, Vector3.up, Vector3.back);
			float ep = t == 0 ? 0.13f : t == 2 ? 0.08f : t == 1 ? 0.05f : 0.035f;
			for (int i = 0; i < 10; i++)
			{
				float z = -1.5f + m * i, y = m * (i + 1), nez = i == 0 ? 0f : 0.022f;
				// marche séparée
				if (t == 0)
				{
					Rondin(new Vector3(x0, y - 0.075f, z + 0.075f), new Vector3(x1, y - 0.075f, z + 0.075f), 0.074f, 0.07f, 7, true, 0.004f); Rondin(new Vector3(x1, y - 0.075f, z + 0.225f), new Vector3(x0, y - 0.075f, z + 0.225f), 0.074f, 0.07f, 7, true, 0.004f);
				}
				else if (t == 1)
				{
					float k = z - nez, l = (m + nez + 0.012f) / 2f;
					Barre(0, new Vector3(x0, y - ep / 2f, k + l / 2f), new Vector3(x1, y - ep / 2f, k + l / 2f), Vector3.forward, l - 0.005f, ep, 0.006f); Barre(0, new Vector3(x0, y - ep / 2f, k + l * 1.5f), new Vector3(x1, y - ep / 2f, k + l * 1.5f), Vector3.forward, l - 0.005f, ep, 0f);
				}
				else
				{
					Barre(t == 2 ? 1 : 0, new Vector3(x0, y - ep / 2f, z - nez + (m + nez + 0.012f) / 2f), new Vector3(x1, y - ep / 2f, z - nez + (m + nez + 0.012f) / 2f), Vector3.forward, m + nez + 0.012f, ep, t == 2 ? 0.014f : 0.007f);
				}
				// contremarche
				Vector3 c = new Vector3(0f, 0f, z);
				float b0 = y - m - 0.06f, b1 = y - ep * (t == 0 ? 0.6f : 0.96f);
				if (t == 1)
				{
					Lames(new Plan(c, Vector3.right, Vector3.up, Vector3.back), x0 + 0.03f, x1 - 0.03f, x0 + 0.03f, x1 - 0.03f, b0, b1, 0.3f, 0f);
				}
				else
				{
					Fond(new Plan(c, Vector3.right, Vector3.up, Vector3.back), x0 + 0.03f, x1 - 0.03f, x0 + 0.03f, x1 - 0.03f, b0, b1, 0f);
				}
				// flancs fermés sous la marche : le volume reste plein, comme sa collision
				float v = y - ep * 0.7f;
				foreach (Plan f in new[] { g, d })
				{
					float ua = f.z.x < 0f ? -(z + m) : z, ub = ua + m;
					if (t == 1)
					{
						Lames(new Plan(f.o, f.y, f.x, f.z), 0f, v, 0f, v, ua, ub, 0.15f, 0.006f);
					}
					else if (t == 3)
					{
						Onde(f, ua, ub, 0f, v, -1f);
					}
					else
					{
						Fond(f, ua, ub, ua, ub, 0f, v, 0f);
					}
				}
			}
			if (t == 2)
			{
				foreach (Plan f in new[] { g, d })
				{
					float s = f.z.x < 0f ? -1f : 1f;
					Pierres(f, -1.5f, 1.5f, -1.5f, 1.5f, 0f, 3f, 0.02f, (u, v) => v > 0.02f && u > -1.49f && u < 1.49f && v < Mathf.Floor((s * u + 1.5f) / m) * m + 0.2f);
				}
			}
			// limons le long de la pente
			if (t != 2)
			{
				Vector3 pente = new Vector3(0f, 1f, 1f).normalized, dessous = new Vector3(0f, -1f, 1f).normalized;
				float l = t == 3 ? 0.12f : 0.18f;
				foreach (float x in new[] { x0 + 0.02f, x1 - 0.02f })
				{
					Vector3 a = new Vector3(x, 0f, -1.5f) + dessous * (l * 0.62f), b = a + pente * 4.05f;
					a += pente * (l * 0.8f);
					if (t == 0)
					{
						Rondin(a, b, 0.06f, 0.052f, 6); Lien(a + pente * 0.6f, pente, 0.068f, 0.06f); Lien(a + pente * 2.2f, pente, 0.066f, 0.06f);
					}
					else
					{
						Barre(0, a, b, dessous, l, 0.04f, 0.005f);
					}
				}
			}
			// dos : paroi et deux montants
			Plan dos = new Plan(new Vector3(0.6f, 0f, 1.47f), Vector3.left, Vector3.up, Vector3.forward);
			Paroi(dos, -0.77f, 0.77f, 0f, 2.96f);
			foreach (float x in new[] { x0 + 0.06f, x1 - 0.06f })
			{
				if (t == 2)
				{
					Chaine(x + (x < 0.6f ? -0.06f : 0.06f), x < 0.6f ? 1 : -1, 1.4f, 2.91f, 0.05f, 0.2f, 0.32f, 0.38f, 1.472f);
				}
				else
				{
					Membrure(new Vector3(x, 0f, 1.44f), new Vector3(x, 2.95f, 1.44f), Vector3.right, 0.12f, 0.12f, false);
				}
			}
			if (t != 2)
			{
				Traverse(dos, -0.66f, 0.66f, 1.5f);
			}
		}

		private void Chaine(float x, int s, float y0, float y1, float prof, float court, float lng, float pas, float z)
		{
			int i0 = V.Count;
			Chaine(x, s, y0, y1, prof, court, lng, pas);
			for (int i = i0; i < V.Count; i++)
			{
				V[i] += Vector3.forward * z;
			}
		}

		// ------------------------------------------------------------ version lointaine et aperçu : les blocs nus

		private void Boites(Piece p, bool apercu)
		{
			if (p == Piece.Triangle)
			{
				Plan haut = new Plan(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);
				Fond(haut, -1.5f, 1.5f, 0f, 0f, 0f, 2.598f, 0f);
				Vector3[] s = { new Vector3(1.5f, 0f, 0f), new Vector3(-1.5f, 0f, 0f), new Vector3(0f, 0f, 2.598f) };
				for (int i = 0; i < 3; i++)
				{
					Vector3 a = s[i], b = s[(i + 1) % 3], c = (a + b) / 2f, n = (c - new Vector3(0f, 0f, 0.866f)).normalized;
					Fond(new Plan(c, Vector3.Cross(Vector3.up, n), Vector3.up, n), -1.5f, 1.5f, -1.5f, 1.5f, -1.4f, 0f, 0f);
				}
				return;
			}
			foreach (Bounds b in BuildingBlock.Blocs(p))
			{
				bool cadre = b.size.x < 0.25f || b.size.y < 0.19f;
				if (cadre && (apercu || b.size.y < 0.17f))
				{
					continue; // seuils et ceintures : inutiles de loin
				}
				int m = cadre && (t == 0 || t == 2) ? 1 : 0;
				Vector3 c = b.center, e = b.extents;
				for (int i = 0; i < 4; i++)
				{
					Vector3 n = Quart(i), x = Vector3.Cross(Vector3.up, n);
					float r = i % 2 == 0 ? e.z : e.x, l = i % 2 == 0 ? e.x : e.z, o = Vector3.Dot(c, x);
					Plan f = new Plan(new Vector3(c.x * Mathf.Abs(n.x), 0f, c.z * Mathf.Abs(n.z)) + n * r, x, Vector3.up, n);
					Fond(f, o - l, o + l, o - l, o + l, c.y - e.y, Mathf.Min(H, c.y + e.y), 0f, m);
				}
				for (int s = -1; s <= 1; s += 2)
				{
					Fond(new Plan(Vector3.up * Mathf.Min(p == Piece.Sol || p == Piece.Escalier || p == Piece.Fondation ? 9f : H, c.y + e.y * s), Vector3.right, Vector3.forward, Vector3.up * s), c.x - e.x, c.x + e.x, c.x - e.x, c.x + e.x, c.z - e.z, c.z + e.z, 0f, m);
				}
			}
		}

		// ------------------------------------------------------------ maillages partagés

		private static readonly Dictionary<int, Mesh> cache = new Dictionary<int, Mesh>();

		public static Mesh Maillage(Piece p, int niveau, bool simple)
		{
			int cle = (int)p * 100 + (niveau + 1) * 10 + (simple ? 1 : 0);
			if (cache.TryGetValue(cle, out var m) && m != null)
			{
				return m;
			}
			FormesConstruction f = Dessiner(p, niveau, simple);
			m = new Mesh { name = BuildingBlock.PieceNames[(uint)p] + " " + niveau + (simple ? " (simple)" : "") };
			m.SetVertices(f.V);
			m.SetNormals(f.N);
			m.SetUVs(0, f.U);
			m.subMeshCount = f.T[1].Count > 0 ? 2 : 1;
			for (int i = 0; i < m.subMeshCount; i++)
			{
				m.SetTriangles(f.T[i], i);
			}
			m.RecalculateBounds();
			m.RecalculateTangents();
			m.RecalculateUVDistributionMetrics(); // sans elle, le chargement progressif garde des images trop petites (murs flous de près)
			cache[cle] = m;
			return m;
		}
	}
}
