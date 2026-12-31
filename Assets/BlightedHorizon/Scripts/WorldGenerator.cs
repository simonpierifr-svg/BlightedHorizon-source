using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
	[ExecuteAlways]
	public partial class WorldGenerator : MonoBehaviour
	{
		public enum Usage
		{
			Maison = 0,
			Bureau = 1,
			Hopital = 2,
			Atelier = 3,
			Entrepot = 4
		}

		private class KitPiece
		{
			public Mesh lod0;

			public Mesh lod1;

			public string[] roles0;

			public string[] roles1;
		}

		private class KitBatch
		{
			public readonly Dictionary<string, List<CombineInstance>> l0 = new Dictionary<string, List<CombineInstance>>();

			public readonly Dictionary<string, List<CombineInstance>> l1 = new Dictionary<string, List<CombineInstance>>();

			public Matrix4x4 w2l;
		}

		public struct Post
		{
			public Vector3 pos;

			public float yaw;

			public bool hostile;

			public bool heavy;

			public string zone;
		}

		public struct Fixture
		{
			public string kind;

			public Vector3 pos;

			public float yaw;
		}

		private struct Cand
		{
			public float x;

			public float z;

			public float h;

			public float flat;

			public float dc;

			public bool coast;
		}

		private const float Storey = 3.2f;

		private const float WallT = 0.25f;

		private Material mInner;

		private Material mFloor;

		private Material mBoards;

		private Material mWallpaper;

		private Material mCeiling;

		// style réaliste : intérieurs photo (sols et murs selon l'usage), plinthes et encadrements
		private Material[] iSolMaison, iSolBureau, iSolSoin, iSolAtelier, iMurMaison, iMurBureau, iMurSoin, iMurAtelier;

		private Material mPlinthe;

		// plinthes posées par Wall() tant que ce champ est renseigné (bâtiments réalistes uniquement)
		private Material plinthe;

		private Material iPlafondPlatre, iPlafondDalles, plafond;

		private InteriorAmbience ambiance;

		private Material mRubble;

		private Material mTrim;

		private Material mPipe;

		private static readonly string[] Living = new string[9] { "Sofa_01", "sofa_02", "coffee_table_round_01", "side_table_01", "Television_01", "GreenChair_01", "Ottoman_01", "wooden_display_shelves_01", "wall_clock" };

		private static readonly string[] Dining = new string[6] { "dining_table", "painted_wooden_chair_01", "painted_wooden_chair_02", "wooden_display_shelves_01", "painted_wooden_table", "plastic_monobloc_chair_01" };

		private static readonly string[] Bedroom = new string[4] { "old_bed_frame", "vintage_day_bed", "ClassicNightstand_01", "painted_wooden_nightstand" };

		private static readonly string[] Office = new string[4] { "SchoolDesk_01", "plastic_monobloc_chair_01", "steel_frame_shelves_02", "WetFloorSign_01" };

		private static readonly string[] Workshop = new string[7] { "steel_frame_shelves_01", "steel_frame_shelves_02", "old_tyre", "cement_bag", "oil_tin", "WoodenTable_01", "barrel_03" };

		private static readonly string[] Medical = new string[5] { "old_bed_frame", "steel_frame_shelves_02", "medical_box", "WetFloorSign_01", "plastic_monobloc_chair_01" };

		private static readonly string[] Searchable = new string[2] { "painted_wooden_cabinet", "GothicCommode_01" };

		private const float KCell = 2.8f;

		private const float KThick = 2.6f;

		private List<CombineInstance> kbat;

		private List<Material> kmat;

		private Matrix4x4 kw2l;

		private static readonly Dictionary<string, (Mesh mesh, Matrix4x4 local, Material[] mats)[]> kmods = new Dictionary<string, (Mesh, Matrix4x4, Material[])[]>();

		private static readonly string[] KWin = new string[5] { "window-shutters", "window-glass", "window-stone", "window-small", "window-round" };

		private static readonly Dictionary<string, KitPiece> kitCache = new Dictionary<string, KitPiece>();

		private static Quaternion kitFix = Quaternion.identity;

		private static bool kitFixDone;

		private static bool kitAlongZ;

		private static Vector3 kitArm = Vector3.left;

		private KitBatch kb;

		private Material kPierre;

		private Material kVerre;

		private Material kFond;

		private Material[] kCadres;

		public static readonly string[] SafeIds = new string[4] { "garde", "nomades", "pecheurs", "ranch" };

		private static readonly Dictionary<string, string> Mixes = new Dictionary<string, string>
		{
			{ "harlow", "Maison:6,Basique:3,Vivres:2,Outils:1,Medical:1" },
			{ "hopital", "Medical:5,Vivres:1,Basique:2" },
			{ "camp", "Basique:2,Vivres:1" },
			{ "usine", "Industriel:3,Outils:3,Basique:2" },
			{ "port", "Industriel:3,Outils:2,Basique:2,Vivres:1" },
			{ "terminal", "Industriel:3,Outils:3,Basique:2,Militaire:1" },
			{ "helix", "Militaire:3,Outils:2,Basique:2,Medical:1" },
			{ "radio", "Outils:2,Basique:2,Militaire:1" },
			{ "avant_poste_n", "Militaire:4,Outils:2,Elite:1" },
			{ "avant_poste_s", "Militaire:4,Outils:2,Elite:1" },
			{ "bunker", "Militaire:4,Outils:2" },
			{ "ferme", "Vivres:3,Basique:3,Outils:1" },
			{ "village", "Maison:6,Vivres:2,Basique:2" },
			{ "carriere", "Outils:2,Industriel:2" },
			{ "supermarche", "Vivres:4,Basique:2,Maison:2,Medical:1" },
			{ "station_n", "Basique:2,Outils:1,Vivres:1" },
			{ "station_s", "Basique:2,Outils:1,Vivres:1" },
			{ "phare", "Basique:2,Outils:1" },
			{ "antenne", "Outils:2,Basique:1,Militaire:1" },
			{ "decharge", "Outils:3,Basique:3,Industriel:2" },
			{ "dome", "Basique:2,Outils:2" },
			{ "aerodrome", "Outils:3,Militaire:2,Basique:3" },
			{ "centrale", "Outils:3,Basique:3,Industriel:1" },
			{ "gare", "Basique:3,Outils:3,Militaire:1" },
			{ "epuration", "Outils:2,Basique:3,Medical:1" },
			{ "lancement", "Militaire:4,Outils:3,Elite:2" },
			{ "excavatrice", "Outils:2,Basique:2" },
			{ "nomades", "Vivres:1" },
			{ "pecheurs", "Vivres:1" },
			{ "ranch", "Vivres:1" }
		};

		public const float TunnelY = -32f;

		public readonly List<Bounds> DryBoxes = new List<Bounds>();

		public readonly List<Vector3> TunnelLoop = new List<Vector3>();

		private static readonly string[] StationIds = new string[4] { "gare", "metro_n", "metro_e", "metro_o" };

		public readonly List<Vector4> Wilds = new List<Vector4>();

		public readonly List<Post> SoldierPosts = new List<Post>();

		public readonly List<Fixture> Fixtures = new List<Fixture>();

		public readonly List<CardDoor> CardDoors = new List<CardDoor>();

		private readonly Dictionary<string, Vector3> Shores = new Dictionary<string, Vector3>();

		private Material mHull;

		private Material mDeck;

		private Material mRail;

		public static int DebugSkip;

		[Header("Carte")]
		public int seed = 1717;

		public bool randomSeedOnPlay;

		public float size = 1000f;

		public float maxHeight = 190f;

		public float seaDepth = 24f;

		public int heightRes = 513;

		public int alphaRes = 1024;

		public int detailRes = 512;

		[Header("Densité")]
		public int treeAttempts = 46000;

		public int rockCount = 520;

		public readonly List<Poi> Pois = new List<Poi>();

		public readonly List<List<Vector3>> Roads = new List<List<Vector3>>();

		public readonly List<Transform> Openings = new List<Transform>();

		public readonly List<Transform> Crates = new List<Transform>();

		public readonly List<Transform> Rocks = new List<Transform>();

		public readonly List<Transform> Ores = new List<Transform>();

		public readonly List<Transform> Barrels = new List<Transform>();

		public readonly List<Transform> Sulfur = new List<Transform>();

		public readonly List<Transform> Berries = new List<Transform>();

		public readonly List<Transform> Mushrooms = new List<Transform>();

		public readonly List<Transform> Amanitas = new List<Transform>();

		public readonly List<Transform> Nettles = new List<Transform>();

		private const string RootName = "Monde généré";

		private Transform _root;

		private float[,] hm;

		private byte[,] biome;

		private float[,] roadDist;

		private float ox;

		private float oz;

		private float K;

		private float half;

		private System.Random rng;

		private readonly List<Rect> footprints = new List<Rect>();

		private Material mSilo;

		private Material mConcrete;

		private Material mBrick;

		private Material mPlaster;

		private Material mBunker;

		private Material mMetal;

		private Material mPlanks;

		private Material mBardage, mBardageUse, mBardeaux, mTuilesMousse;

		private bool Bois(Material m)
		{
			return m == mPlanks || (m != null && (m == mBardage || m == mBardageUse));
		}

		private Material mRoof;

		// style réaliste : toitures et façades photo supplémentaires (null si absentes)
		private Material mTuiles;

		private Material mArdoise;

		private Material mBitume;

		private Material mEnduitUse;

		private Material mEnduitOcre;

		private Material mBriquePeinte;

		private Material mBetonTache;

		private Material mCrate;

		private Material mBarrier;

		private Material mTent;

		private Material mRed;

		private Material[] mContainers;

		public readonly List<Vector3> OasisList = new List<Vector3>();

		private static Mesh grassClump;

		private static readonly Dictionary<string, float> cliffFace = new Dictionary<string, float>();

		private static Mesh cubeMesh;

		public const int ForageLayer = 1;

		private const float SeaCell = 4f;

		private bool[,] seaGrid;

		private static bool KenneyBuildings
		{
			get
			{
				if (Kenney.On)
				{
					if (!Kenney.Has("Ville/wall"))
					{
						return Mega;
					}
					return true;
				}
				return false;
			}
		}

		private static bool Mega
		{
			get
			{
				if (Kenney.On)
				{
					return Kenney.Has("Q_Ville/Brick_Plain_3");
				}
				return false;
			}
		}

		private static bool KitOn => Kit("kit_porte") != null;

		public Vector3 CalmCenter { get; private set; }

		public float CalmRadius { get; private set; }

		private Vector3 Shore
		{
			get
			{
				if (!Shores.TryGetValue("plateforme", out var value))
				{
					return Vector3.zero;
				}
				return value;
			}
		}

		public Terrain Terrain { get; private set; }

		public Vector3 SpawnPoint { get; private set; }

		public Vector3 ShelterCenter { get; private set; }

		public Texture2D MapTexture { get; private set; }

		public bool IsGenerated
		{
			get
			{
				if (_root != null)
				{
					return hm != null;
				}
				return false;
			}
		}

		public static HideFlags Hide
		{
			get
			{
				if (!Application.isPlaying)
				{
					return HideFlags.DontSave;
				}
				return HideFlags.None;
			}
		}

		private float Cell => size / (float)(heightRes - 1);

		private float Area => size * size / 1000000f;

		public int GeneratedSeed { get; private set; } = -1;

		private void InteriorMaterials()
		{
			if (!(mInner != null))
			{
				mInner = ((Res("I_plaster") != null) ? Photo("I_plaster", ProcTex.Facade(Palette.Plaster, brick: false, seed + 21), 0.1f) : Photo("F_plaster", ProcTex.Facade(Palette.Plaster, brick: false, seed + 21)));
				mWallpaper = ((Res("I_wallpaper") != null) ? Photo("I_wallpaper", ProcTex.Facade(Palette.Plaster, brick: false, seed + 24), 0.08f) : mInner);
				mCeiling = ((Res("I_ceiling") != null) ? Photo("I_ceiling", ProcTex.Facade(Palette.Plaster, brick: false, seed + 25), 0.1f) : mInner);
				if (mCeiling != mInner)
				{
					Mats.Tiling(mCeiling, new Vector2(3f, 3f));
				}
				mFloor = Photo("M_planks", ProcTex.Planks(Palette.Wood, seed + 22), 0.15f);
				mBoards = mPlanks;
				if (Res("I_parquet") != null && !Kenney.On)
				{
					Material parquet = Sol("I_parquet", 0.2f, 2.4f), chevrons = Sol("I_chevrons", 0.25f, 3f), carrelage = Sol("I_carrelage", 0.3f, 3.2f);
					Material lino = Sol("I_lino", 0.3f, 2f), garage = Sol("I_garage", 0.15f, 1.5f), moquette = Sol("I_moquette", 0.05f, 3f);
					Material peinture = Photo("I_peinture", null, 0.12f), parpaing = Photo("I_parpaing", null, 0.08f), blanc = Photo("I_platre_blanc", null, 0.1f), bleu = Photo("I_enduit_bleu", null, 0.12f);
					Mats.Tiling(parpaing, new Vector2(1.3f, 1.3f));
					iSolMaison = new Material[4] { parquet, chevrons, parquet, carrelage };
					iSolBureau = new Material[3] { lino, moquette, carrelage };
					iSolSoin = new Material[2] { lino, carrelage };
					iSolAtelier = new Material[2] { garage, garage };
					iMurMaison = new Material[5] { mWallpaper, peinture, blanc, bleu, mWallpaper };
					Material vert = Photo("I_peint_vert", null, 0.12f);
					iMurBureau = new Material[3] { peinture, vert, blanc };
					iMurSoin = new Material[2] { blanc, vert };
					// plafonds : plâtre peint (maisons, ateliers), faux plafond en dalles (bureaux, soins)
					iPlafondPlatre = Photo("I_plafond_platre", null, 0.08f);
					Mats.Tiling(iPlafondPlatre, new Vector2(2.5f, 2.5f));
					iPlafondDalles = Photo("I_dalles_plafond", null, 0.1f);
					Mats.Tiling(iPlafondDalles, new Vector2(1.6667f, 1.6667f));
					iMurAtelier = new Material[3] { parpaing, peinture, parpaing };
					mPlinthe = Mats.Lit();
					mPlinthe.name = "Plinthe";
					mPlinthe.SetColor("_BaseColor", new Color(0.23f, 0.16f, 0.11f));
					mPlinthe.SetFloat("_Smoothness", 0.32f);
					mPlinthe.enableInstancing = true;
				}
			}
		}

		private static Material Sol(string name, float smooth, float tiling)
		{
			Material material = Photo(name, null, smooth);
			Mats.Tiling(material, new Vector2(tiling, tiling));
			return material;
		}

		// intérieur réaliste : (mur, sol) tirés selon l'usage, sans toucher au tirage du monde
		private (Material wall, Material floor) InteriorSet(Usage use, System.Random lr, Material wall, Material floor)
		{
			if (iSolMaison == null)
			{
				return (wall, floor);
			}
			Material[] array;
			Material[] array2;
			switch (use)
			{
			case Usage.Bureau:
				array = iMurBureau; array2 = iSolBureau; break;
			case Usage.Hopital:
				array = iMurSoin; array2 = iSolSoin; break;
			case Usage.Atelier:
			case Usage.Entrepot:
				array = iMurAtelier; array2 = iSolAtelier; break;
			default:
				array = iMurMaison; array2 = iSolMaison; break;
			}
			return (array[lr.Next(array.Length)], array2[lr.Next(array2.Length)]);
		}

		private GameObject Hollow(string name, float x, float z, float w, float d, float h, Material side, Material roof, Usage use, Transform parent)
		{
			InteriorMaterials();
			bool reel = kbat == null && !Kenney.On && mTuiles != null;
			if (reel)
			{
				side = Variante(side, x, z, use == Usage.Maison);
				if (roof == mRoof)
				{
					roof = mBitume;
				}
			}
			footprints.Add(new Rect(x - w / 2f, z - d / 2f, w, d));
			float num = float.MinValue;
			for (int i = -1; i <= 1; i++)
			{
				for (int j = -1; j <= 1; j++)
				{
					num = Mathf.Max(num, HeightAt(x + (float)i * w / 2f, z + (float)j * d / 2f));
				}
			}
			float bas = float.MaxValue;
			for (int i = 0; i <= 8; i++)
			{
				for (int j = 0; j <= 8; j++)
				{
					bas = Mathf.Min(bas, HeightAt(x + ((float)i / 8f - 0.5f) * w, z + ((float)j / 8f - 0.5f) * d));
				}
			}
			bool pilotis = !float.IsNaN(niveau);
			float num2 = (pilotis ? niveau : (num + 0.12f));
			Transform transform = new GameObject(name)
			{
				hideFlags = Hide
			}.transform;
			transform.SetParent((parent != null) ? parent : _root, worldPositionStays: false);
			transform.position = new Vector3(x, num2, z);
			float num3 = Mathf.Min(3.2f, h);
			KBegin(transform);
			if (kbat == null)
			{
				KitBegin(transform);
			}
			else
			{
				kb = null;
			}
			float tu = ((kb != null) ? 8f : 16f);
			float tv = ((kb != null) ? 8f : 14f);
			// tirage local (position du bâtiment) : les détails réalistes ne décalent pas le reste du monde
			System.Random lr = (reel ? new System.Random(seed * 7349 + Mathf.RoundToInt(x * 10f) * 7919 + Mathf.RoundToInt(z * 10f) * 104729 + 17) : null);
			Material material = ((use == Usage.Maison) ? mWallpaper : mInner);
			Material sol = mFloor;
			if (reel)
			{
				(material, sol) = InteriorSet(use, lr, material, sol);
			}
			plafond = ((reel && iPlafondPlatre != null) ? ((use == Usage.Bureau || use == Usage.Hopital) ? iPlafondDalles : iPlafondPlatre) : mCeiling);
			// la dalle s'arrête 2 cm sous le plancher : posés à la même hauteur, les deux sols se mélangeaient à l'écran
			// et la fondation descend jusqu'au point le plus bas du terrain : aucun vide sous la maison dans une pente
			float fond = (pilotis ? 0.3f : Mathf.Max(2f, num2 - bas + 0.5f));
			Solid("Dalle", new Vector3(x, num2 - 0.02f - fond / 2f, z), new Vector3(w + 0.1f, fond, d + 0.1f), side, sol, tu, tv, collider: true, transform);
			Solid("Plancher", new Vector3(x, num2 - 0.02f, z), new Vector3(w - 0.1f, 0.04f, d - 0.1f), sol, sol, 4f, 4f, collider: true, transform);
			float num4 = (Rnd() - 0.5f) * (w - 3f);
			plinthe = (reel ? mPlinthe : null);
			Func<float, float?, List<Vector4>> func = ((kbat != null) ? new Func<float, float?, List<Vector4>>(KHoles) : new Func<float, float?, List<Vector4>>(WallHoles));
			if (kbat != null)
			{
				num4 = KHoles(w, num4).Find((Vector4 hh) => hh.z < 0.5f).x - w / 2f;
			}
			if (reel && !pilotis)
			{
				Perron(transform, new Vector3(x + num4, num2, z - d / 2f - 0.17f), Quaternion.identity);
			}
			// les murs avant et arrière vont jusqu'au bout des angles, les murs de côté s'arrêtent contre eux : ni coin manquant, ni faces confondues
			float bout = (reel ? 0.125f : 0f);
			List<Vector4> t0 = func(w, num4);
			Wall(transform, new Vector3(x - w / 2f, num2, z - d / 2f), new Vector3(x + w / 2f, num2, z - d / 2f), num3, side, t0, exterior: true, Vector3.back, material, bout);
			List<Vector4> t1 = func(w, null);
			Wall(transform, new Vector3(x - w / 2f, num2, z + d / 2f), new Vector3(x + w / 2f, num2, z + d / 2f), num3, side, t1, exterior: true, Vector3.forward, material, bout);
			List<Vector4> t2 = func(d, null);
			Wall(transform, new Vector3(x - w / 2f, num2, z - d / 2f), new Vector3(x - w / 2f, num2, z + d / 2f), num3, side, t2, exterior: true, Vector3.left, material, -bout);
			List<Vector4> t3 = func(d, null);
			Wall(transform, new Vector3(x + w / 2f, num2, z - d / 2f), new Vector3(x + w / 2f, num2, z + d / 2f), num3, side, t3, exterior: true, Vector3.right, material, -bout);
			bool flag = Rnd() < partRuines;
			Material plintheMurs = plinthe;
			plinthe = null;
			List<Rect> gravats = new List<Rect>();
			if (flag)
			{
				gravats.Add(Ruin(transform, x, z, w, d, num2, num3, h, side));
			}
			else
			{
				Solid("Plafond", new Vector3(x, num2 + num3 + 0.12f, z), new Vector3(w, 0.24f, d), mTrimOr(side), plafond ?? mCeiling, 8f, 8f, collider: true, transform);
				if (h > num3 + 0.6f)
				{
					GameObject gameObject = Solid("Étages", new Vector3(x, num2 + num3 + 0.24f + (h - num3) / 2f, z), new Vector3(w, h - num3, d), side, roof, tu, tv, collider: true, transform);
					if (kbat != null)
					{
						gameObject.GetComponent<MeshRenderer>().enabled = false;
					}
				}
			}
			if (kbat != null)
			{
				KUpper(x, z, w, d, num2, num3, h, flag, Bois(side) || EstTole(side), use);
			}
			else if (kb != null)
			{
				KitFacade(transform, x, z, w, d, num2, num3, h, flag, side, use, num4);
			}
			else if (kbat == null)
			{
				FacadeDetails(transform, x, z, w, d, num2, num3, flag ? num3 : Mathf.Max(num3, h), flag);
			}
			KitEnd(transform, KitMats(side), Mathf.Max(w, Mathf.Max(d, h)));
			KEnd(transform);
			if (reel)
			{
				bool pente = !flag && RealRoof(transform, x, z, w, d, num2, num3, h, side, use);
				Grime(transform, x, z, w, d, num2, num2 + Mathf.Max(num3, h) + 0.24f + (pente ? 0f : 0.55f), !flag);
			}
			List<Rect> list = new List<Rect>();
			float porteCloison = 0f;
			if (w >= 9f && Rnd() < 0.85f)
			{
				float num5 = x + (Rnd() - 0.5f) * w * 0.25f;
				float num6 = (Rnd() - 0.5f) * (d - 3f);
				if (reel)
				{
					num5 = Cloison(num5, x, w, t0, t1);
				}
				porteCloison = num6;
				plinthe = plintheMurs;
				Wall(transform, new Vector3(num5, num2, z - d / 2f), new Vector3(num5, num2, z + d / 2f), num3, material, new List<Vector4>
				{
					new Vector4(num6 + d / 2f, 1.1f, 0f, 2.15f)
				}, exterior: false);
				plinthe = null;
				list.Add(new Rect(x - w / 2f, z - d / 2f, num5 - (x - w / 2f), d));
				list.Add(new Rect(num5, z - d / 2f, x + w / 2f - num5, d));
			}
			else
			{
				list.Add(new Rect(x - w / 2f, z - d / 2f, w, d));
			}
			for (int num7 = 0; num7 < list.Count; num7++)
			{
				bool butin = Furnish(transform, list[num7], num2, use, num7, new Vector3(x + num4, num2, z - d / 2f), lr);
				if (lr != null)
				{
					Rect piece = list[num7];
					List<Baie> baies = new List<Baie>();
					Baies(baies, 0, t0, x - w / 2f, piece.xMin, piece.xMax);
					Baies(baies, 1, t1, x - w / 2f, piece.xMin, piece.xMax);
					if (piece.xMin < x - w / 2f + 0.01f)
					{
						Baies(baies, 2, t2, z - d / 2f, piece.yMin, piece.yMax);
					}
					else
					{
						baies.Add(new Baie { cote = 2, a = z + porteCloison - 0.55f, b = z + porteCloison + 0.55f, porte = true });
					}
					if (piece.xMax > x + w / 2f - 0.01f)
					{
						Baies(baies, 3, t3, z - d / 2f, piece.yMin, piece.yMax);
					}
					else
					{
						baies.Add(new Baie { cote = 3, a = z + porteCloison - 0.55f, b = z + porteCloison + 0.55f, porte = true });
					}
					Amenager(transform, piece, num2, num3, use, num7, baies, gravats, butin, lr);
				}
			}
			if (reel)
			{
				InteriorDetails(transform, x, z, w, d, num2, num3, !flag, lr);
				if (!pilotis)
				{
					batis.Add(new Bati { r = new Rect(x - w / 2f, z - d / 2f, w, d), y = num2, haut = num3, use = use, murs = new List<Vector4>[4] { t0, t1, t2, t3 } });
				}
			}
			return transform.gameObject;
		}

		// Marches devant la porte quand le terrain est plus bas que le seuil. Aucun tirage au hasard : le reste de l'île ne bouge pas.
		private void Perron(Transform root, Vector3 seuil, Quaternion rot)
		{
			Vector3 av = rot * Vector3.back, lat = rot * Vector3.right * 0.8f;
			Vector3 bout = seuil + av * 0.5f;
			if (seuil.y - HeightAt(bout.x, bout.z) < 0.24f)
			{
				return;
			}
			float haut = seuil.y - 0.03f, d = 0f;
			for (int i = 0; i < 30; i++)
			{
				float prof = ((i == 0) ? 0.95f : 0.3f);
				Vector3 a = seuil + av * d, b = seuil + av * (d + prof);
				if (i > 0 && haut <= HeightAt(b.x, b.z) + 0.03f)
				{
					break;
				}
				float sol = Mathf.Min(Mathf.Min(HeightAt((a - lat).x, (a - lat).z), HeightAt((a + lat).x, (a + lat).z)), Mathf.Min(HeightAt((b - lat).x, (b - lat).z), HeightAt((b + lat).x, (b + lat).z)));
				float h = Mathf.Max(0.3f, haut - sol + 0.35f);
				Vector3 c = (a + b) / 2f;
				Piece("Perron", new Vector3(c.x, haut - h / 2f, c.z), rot, new Vector3(1.7f, h, prof), mConcrete, root, true);
				d += prof;
				haut -= 0.18f;
			}
		}

		private Rect Ruin(Transform root, float x, float z, float w, float d, float y0, float H, float h, Material side)
		{
			if (mRubble == null)
			{
				mRubble = Photo("F_concrete", ProcTex.Concrete(Palette.Concrete, seed + 31), 0.08f);
				Mats.Tiling(mRubble, new Vector2(0.5f, 0.5f));
			}
			int num = rng.Next(4);
			float num2 = w / 2f;
			float num3 = d / 2f;
			Bounds eboulis = default;
			for (int i = 0; i < 4; i++)
			{
				float x2 = x + ((i % 2 == 0) ? ((0f - num2) / 2f) : (num2 / 2f));
				float z2 = z + ((i < 2) ? ((0f - num3) / 2f) : (num3 / 2f));
				if (i == num)
				{
					GameObject dalle = Solid("Dalle effondrée", new Vector3(x2, y0 + 1.1f, z2), new Vector3(num2 * 0.9f, 0.22f, num3 * 0.9f), mTrimOr(side), mCeiling, 8f, 8f, collider: true, root);
					dalle.transform.rotation = Quaternion.Euler((Rnd() - 0.5f) * 50f, Rnd() * 30f, 18f + Rnd() * 20f);
					eboulis = dalle.GetComponent<MeshRenderer>().bounds;
					Rubble(root, new Vector3(x2, y0, z2), Mathf.Min(num2, num3) * 0.8f, 5 + rng.Next(4));
				}
				else
				{
					Solid("Plafond", new Vector3(x2, y0 + H + 0.12f, z2), new Vector3(num2, 0.24f, num3), mTrimOr(side), plafond ?? mCeiling, 8f, 8f, collider: true, root);
					if (mPlinthe != null)
					{
						// à ciel ouvert, l'étage effondré montre sa chape de béton sale, pas le plâtre blanc du plafond
						Solid("Chape", new Vector3(x2, y0 + H + 0.255f, z2), new Vector3(num2, 0.03f, num3), mRubble, mRubble, 3f, 3f, collider: false, root);
					}
				}
			}
			float top = Mathf.Max(0.8f, h - H);
			profil = null;
			Ragged(new Vector3(x - num2, y0, z - num3), new Vector3(x + num2, y0, z - num3));
			if (profil != null)
			{
				ruines.Add(new Ruine { racine = root, w = w, d = d, pied = H + 0.24f, crete = profil });
			}
			Ragged(new Vector3(x - num2, y0, z + num3), new Vector3(x + num2, y0, z + num3));
			Ragged(new Vector3(x - num2, y0, z - num3), new Vector3(x - num2, y0, z + num3));
			Ragged(new Vector3(x + num2, y0, z - num3), new Vector3(x + num2, y0, z + num3));
			for (int j = 0; j < 3 + rng.Next(4); j++)
			{
				float f = Rnd() * MathF.PI * 2f;
				Vector3 c = new Vector3(x + Mathf.Cos(f) * (num2 + 0.8f), 0f, z + Mathf.Sin(f) * (num3 + 0.8f));
				c.y = HeightAt(c.x, c.z);
				Rubble(root, c, 1.2f, 2 + rng.Next(3));
			}
			float qx = ((num % 2 == 0) ? (x - num2) : x), qz = ((num < 2) ? (z - num3) : z);
			return Rect.MinMaxRect(Mathf.Min(qx, eboulis.min.x), Mathf.Min(qz, eboulis.min.z), Mathf.Max(qx + num2, eboulis.max.x), Mathf.Max(qz + num3, eboulis.max.z));
			void Ragged(Vector3 a, Vector3 b)
			{
				Vector3 vector = b - a;
				float magnitude = vector.magnitude;
				vector /= magnitude;
				bool flag = Mathf.Abs(vector.x) > 0.5f;
				List<float> crete = ((!Kenney.On) ? new List<float>() : null);
				for (float num4 = 0f; num4 < magnitude - 0.2f; num4 += 1.6f)
				{
					float num5 = Mathf.Min(1.6f, magnitude - num4);
					float num6 = top * Mathf.Clamp01(0.15f + Rnd() * 1.1f);
					bool debout = !(Rnd() < 0.2f);
					if (crete != null)
					{
						if (debout)
						{
							rng.Next(4);
						}
						crete.Add(debout ? num6 : 0f);
						continue;
					}
					if (debout)
					{
						Vector3 center = a + vector * (num4 + num5 / 2f) + Vector3.up * (H + 0.24f + num6 / 2f);
						Solid("Pan de mur", center, flag ? new Vector3(num5, num6, 0.25f) : new Vector3(0.25f, num6, num5), side, side, 8f, 8f, collider: true, root);
					}
				}
				if (crete != null)
				{
					MurCasse(root, a + Vector3.up * (H + 0.24f), vector, magnitude, crete, top, side);
				}
			}
		}

		private void Rubble(Transform root, Vector3 c, float radius, int n)
		{
			if (!PropLibrary.Has("boulder_01"))
			{
				return;
			}
			for (int i = 0; i < n; i++)
			{
				Vector3 pos = c + new Vector3((Rnd() - 0.5f) * 2f * radius, 0f, (Rnd() - 0.5f) * 2f * radius);
				GameObject gameObject = PropLibrary.Spawn("boulder_01", pos, Rnd() * 360f, 0.35f + Rnd() * 0.7f, root, collider: true, byHeight: false, Hide);
				if (gameObject == null)
				{
					continue;
				}
				gameObject.name = "Gravats";
				gameObject.transform.rotation = Quaternion.Euler(Rnd() * 360f, Rnd() * 360f, Rnd() * 360f);
				gameObject.transform.position += Vector3.down * 0.1f;
				MeshRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<MeshRenderer>();
				foreach (MeshRenderer meshRenderer in componentsInChildren)
				{
					Material[] sharedMaterials = meshRenderer.sharedMaterials;
					for (int k = 0; k < sharedMaterials.Length; k++)
					{
						sharedMaterials[k] = mRubble;
					}
					meshRenderer.sharedMaterials = sharedMaterials;
				}
			}
		}

		private List<Vector4> WallHoles(float L, float? doorX)
		{
			List<Vector4> list = new List<Vector4>();
			if (doorX.HasValue)
			{
				list.Add(new Vector4(doorX.Value + L / 2f, 1.2f, 0f, 2.2f));
			}
			for (float num = 1.8f; num < L - 1.4f; num += 3.2f + Rnd() * 1.2f)
			{
				if (!doorX.HasValue || !(Mathf.Abs(num - (doorX.Value + L / 2f)) < 2f))
				{
					list.Add(new Vector4(num, 1.15f, 1f, 2.15f));
				}
			}
			return list;
		}

		// position de cloison la plus proche qui ne coupe ni une fenêtre ni la porte d'entrée
		private static float Cloison(float voulu, float x, float w, List<Vector4> avant, List<Vector4> arriere)
		{
			for (int i = 0; i < 80; i++)
			{
				float px = voulu + (float)((i % 2 == 0) ? 1 : (-1)) * (float)((i + 1) / 2) * 0.1f;
				if (Mathf.Abs(px - x) > w / 2f - 2.4f)
				{
					continue;
				}
				bool libre = true;
				foreach (List<Vector4> mur in new List<Vector4>[2] { avant, arriere })
				{
					foreach (Vector4 t in mur)
					{
						libre &= Mathf.Abs(px - (x - w / 2f + t.x)) > t.y / 2f + 0.25f;
					}
				}
				if (libre)
				{
					return px;
				}
			}
			return voulu;
		}

		private static void Baies(List<Baie> l, int cote, List<Vector4> trous, float origine, float min, float max)
		{
			foreach (Vector4 t in trous)
			{
				float a = origine + t.x - t.y / 2f, b = origine + t.x + t.y / 2f;
				if (b > min && a < max)
				{
					l.Add(new Baie { cote = cote, a = a, b = b, porte = t.z < 0.5f });
				}
			}
		}

		private Material mTrimOr(Material fallback)
		{
			TrimMaterials();
			if (!(mTrim != null))
			{
				return fallback;
			}
			return mTrim;
		}

		private void Wall(Transform root, Vector3 a, Vector3 b, float H, Material m, List<Vector4> holes, bool exterior, Vector3 outward = default(Vector3), Material inner = null, float bout = 0f)
		{
			Vector3 dir = b - a;
			float magnitude = dir.magnitude;
			dir /= magnitude;
			bool alongX = Mathf.Abs(dir.x) > 0.5f;
			holes.Sort((Vector4 p, Vector4 q) => p.x.CompareTo(q.x));
			float num = 0f - bout;
			foreach (Vector4 hole in holes)
			{
				float num2 = hole.x - hole.y / 2f;
				float num3 = hole.x + hole.y / 2f;
				Seg(num, num2, 0f, H);
				Seg(num2, num3, 0f, hole.z);
				Seg(num2, num3, hole.w, H);
				bool flag = exterior && hole.z > 0.5f && Rnd() < 0.3f;
				if (flag)
				{
					Boards(root, a + dir * hole.x + Vector3.up * (hole.z + hole.w) / 2f, alongX, hole.y);
				}
				if (plinthe != null && hole.z < 0.5f)
				{
					DoorFrame(root, a + dir * hole.x, dir, hole.y, hole.w, exterior ? (-outward) : Vector3.zero);
				}
				if (exterior && outward != Vector3.zero && kb != null)
				{
					Vector3 at = a + dir * hole.x + outward * 0.125f + Vector3.up * hole.z;
					if (hole.z < 0.5f)
					{
						KitAdd("kit_porte", at, outward);
					}
					else
					{
						KitAdd((!flag && Rnd() < 0.55f) ? "kit_fenetre_rdc_brisee" : "kit_fenetre_rdc_vide", at, outward);
					}
				}
				else if (((kbat == null) & exterior) && hole.z > 0.5f && outward != Vector3.zero)
				{
					TrimMaterials();
					Vector3 center = a + dir * hole.x + Vector3.up * (hole.z - 0.035f) + outward * 0.195f;
					Solid("Appui", center, alongX ? new Vector3(hole.y + 0.24f, 0.07f, 0.2f) : new Vector3(0.2f, 0.07f, hole.y + 0.24f), mTrim, mTrim, 1f, 1f, collider: false, root);
					Vector3 center2 = a + dir * hole.x + Vector3.up * (hole.w + 0.07f) + outward * 0.155f;
					Solid("Linteau", center2, alongX ? new Vector3(hole.y + 0.3f, 0.14f, 0.1f) : new Vector3(0.1f, 0.14f, hole.y + 0.3f), mTrim, mTrim, 1f, 1f, collider: false, root);
				}
				num = num3;
			}
			Seg(num, magnitude + bout, 0f, H);
			if (((kbat != null) & exterior) && outward != Vector3.zero)
			{
				KGroundWall(a, b, H, outward, holes, Bois(m) || EstTole(m));
			}
			void Seg(float from, float to, float bottom, float topY)
			{
				if (!(to - from < 0.05f) && !(topY - bottom < 0.05f))
				{
					float num4 = (from + to) / 2f;
					Vector3 vector = a + dir * num4 + Vector3.up * (bottom + topY) / 2f;
					Vector3 s = (alongX ? new Vector3(to - from, topY - bottom, 0.25f) : new Vector3(0.25f, topY - bottom, to - from));
					GameObject gameObject = Solid("Mur", vector, s, m, m, (exterior || plinthe == null) ? 8f : 2.6f, (exterior || plinthe == null) ? 8f : 2.6f, collider: true, root);
					if ((kbat != null) & exterior)
					{
						gameObject.GetComponent<MeshRenderer>().enabled = false;
					}
					if (exterior && inner != null && outward != Vector3.zero)
					{
						Vector3 center3 = vector - outward * 0.137f;
						Solid("Doublage", center3, alongX ? new Vector3(to - from, topY - bottom, 0.02f) : new Vector3(0.02f, topY - bottom, to - from), inner, inner, 2.6f, 2.6f, collider: false, root);
					}
					if (plinthe != null && bottom < 0.01f && to - from > 0.12f)
					{
						Vector3 vector2 = a + dir * num4 + Vector3.up * 0.06f;
						Vector3 psz = (alongX ? new Vector3(to - from, 0.12f, 0.016f) : new Vector3(0.016f, 0.12f, to - from));
						if (exterior && inner != null && outward != Vector3.zero)
						{
							RoofBox("Plinthe", vector2 - outward * 0.155f, psz, plinthe, plinthe, root, collider: false);
						}
						else if (!exterior)
						{
							Vector3 vector3 = Vector3.Cross(Vector3.up, dir).normalized;
							RoofBox("Plinthe", vector2 + vector3 * 0.133f, psz, plinthe, plinthe, root, collider: false);
							RoofBox("Plinthe", vector2 - vector3 * 0.133f, psz, plinthe, plinthe, root, collider: false);
						}
					}
				}
			}
		}

		private void TrimMaterials()
		{
			if (mTrim == null)
			{
				bool flag = Res("W_beton") != null;
				mTrim = Photo(flag ? "W_beton" : "F_concrete", ProcTex.Concrete(Palette.Concrete, seed + 33), 0.1f);
				Mats.Tiling(mTrim, flag ? new Vector2(2.6f, 2.6f) : new Vector2(0.4f, 0.4f));
				if (flag)
				{
					mTrim.SetColor("_BaseColor", new Color(1.12f, 1.1f, 1.04f));
				}
			}
			if (mPipe == null)
			{
				mPipe = Mats.Lit(new Color(0.33f, 0.31f, 0.28f), 0.42f, 0.65f);
				mPipe.name = "Tuyau";
			}
		}

		// façades : plusieurs enduits, briques et bétons photo, choisis d'après la position (sans toucher au tirage du monde)
		private Material Variante(Material side, float x, float z, bool maison)
		{
			int k = Mathf.Abs((Mathf.RoundToInt(x * 3f) * 73856093) ^ (Mathf.RoundToInt(z * 3f) * 19349663) ^ seed);
			// près d'une maison sur deux est en bois : bardage sombre ou planches usées
			if (maison && mBardage != null && side != mPlanks && (k >> 4) % 5 < 2)
			{
				return ((k >> 7) % 3 == 0) ? mBardageUse : mBardage;
			}
			if (side == mPlaster)
			{
				Material[] array = new Material[3] { mPlaster, mEnduitUse, mEnduitOcre };
				return array[k % 3];
			}
			if (side == mBrick)
			{
				return (k % 2 == 0) ? mBrick : mBriquePeinte;
			}
			if (side == mMetal && monde >= 2 && mToleGrise != null)
			{
				return (k % 5 < 2) ? mToleGrise : ((k % 5 < 4) ? mToleVerte : mMetal);
			}
			if (side == mConcrete)
			{
				return (k % 2 == 0) ? mConcrete : mBetonTache;
			}
			return side;
		}

		// toiture réaliste : maisons à deux pans (tuiles ou ardoise, débords, pignons), sinon toit-terrasse
		// en bitume avec acrotère, blocs de climatisation et édicule
		private bool RealRoof(Transform root, float x, float z, float w, float d, float y0, float H, float h, Material side, Usage use)
		{
			System.Random r = new System.Random(seed * 486187739 + Mathf.RoundToInt(x * 10f) * 7919 + Mathf.RoundToInt(z * 10f) * 104729);
			float top = y0 + Mathf.Max(H, h) + 0.24f;
			// une grange ou une remise en planches n'a jamais de toit-terrasse
			bool grange = monde >= 2 && side == mPlanks;
			bool pitched = (use == Usage.Maison || grange) && Mathf.Max(w, d) <= (nef || grange ? 24f : 18f) && h <= 10.5f && (nef || grange || r.NextDouble() < 0.9 || partRuines < 0.45f);
			if (pitched)
			{
				bool alongZ = d >= w;
				float span = (alongZ ? w : d);
				float len = (alongZ ? d : w);
				float pitch = Mathf.Lerp(30f, 42f, (float)r.NextDouble());
				float rise = span / 2f * Mathf.Tan(pitch * Mathf.Deg2Rad);
				bool slate = r.NextDouble() < 0.38;
				Material tiles = (slate ? mArdoise : mTuiles);
				if (mBardeaux != null)
				{
					// maisons de bois : bardeaux ; une toiture de tuiles sur deux est moussue
					int kt = Mathf.Abs(Mathf.RoundToInt(x * 7f) * 31 + Mathf.RoundToInt(z * 7f) * 17 + seed);
					if (Bois(side))
					{
						tiles = mBardeaux;
						slate = false;
					}
					else if (!slate && kt % 2 == 0)
					{
						tiles = mTuilesMousse;
					}
				}
				GameObject gameObject = new GameObject("Toit");
				gameObject.hideFlags = Hide;
				gameObject.transform.SetParent(root, worldPositionStays: false);
				gameObject.transform.SetPositionAndRotation(new Vector3(x, top, z), alongZ ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f));
				Mesh mesh = GableMesh(span, len, rise, 0.45f, 0.3f, slate ? 2.4f : 3.2f);
				gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
				gameObject.AddComponent<MeshRenderer>().sharedMaterials = new Material[3] { tiles, mPlanks, side };
				gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
				if (r.NextDouble() < 0.75)
				{
					// cheminée en briques qui traverse un pan
					float lx = span * (r.NextDouble() < 0.5 ? -0.22f : 0.22f);
					float lz = len * (float)(r.NextDouble() - 0.5) * 0.6f;
					float hc = rise + 0.9f;
					Vector3 p = gameObject.transform.TransformPoint(new Vector3(lx, hc / 2f, lz));
					RoofBox("Cheminée", p, new Vector3(0.7f, hc, 0.7f), mBrick, mBunker, root, collider: true);
				}
				return true;
			}
			if (h <= H + 0.6f)
			{
				// toit-terrasse d'un plain-pied : couche de bitume sur la dalle
				RoofBox("Étanchéité", new Vector3(x, top + 0.02f, z), new Vector3(w - 0.3f, 0.04f, d - 0.3f), mBitume, mBitume, root, collider: false);
			}
			float ph = 0.55f;
			float pt = 0.25f;
			RoofBox("Acrotère", new Vector3(x, top + ph / 2f, z - d / 2f + pt / 2f), new Vector3(w, ph, pt), side, mConcrete, root, collider: true);
			RoofBox("Acrotère", new Vector3(x, top + ph / 2f, z + d / 2f - pt / 2f), new Vector3(w, ph, pt), side, mConcrete, root, collider: true);
			RoofBox("Acrotère", new Vector3(x - w / 2f + pt / 2f, top + ph / 2f, z), new Vector3(pt, ph, d - 2f * pt), side, mConcrete, root, collider: true);
			RoofBox("Acrotère", new Vector3(x + w / 2f - pt / 2f, top + ph / 2f, z), new Vector3(pt, ph, d - 2f * pt), side, mConcrete, root, collider: true);
			float area = w * d;
			if (area > 150f && w > 7f && d > 7f && r.NextDouble() < 0.65)
			{
				// édicule d'accès au toit
				float ex = x + (float)(r.NextDouble() - 0.5) * (w - 5f);
				float ez = z + (float)(r.NextDouble() - 0.5) * (d - 5f);
				RoofBox("Édicule", new Vector3(ex, top + 1.3f, ez), new Vector3(2.6f, 2.6f, 2.4f), side, mBitume, root, collider: true);
			}
			int n = Mathf.Clamp(1 + Mathf.RoundToInt(area / 110f), 1, 5);
			for (int i = 0; i < n; i++)
			{
				if (w < 4f || d < 4f)
				{
					break;
				}
				float cx = x + (float)(r.NextDouble() - 0.5) * (w - 3f);
				float cz = z + (float)(r.NextDouble() - 0.5) * (d - 3f);
				bool rot = r.NextDouble() < 0.5;
				RoofBox("Climatiseur", new Vector3(cx, top + 0.45f, cz), rot ? new Vector3(0.8f, 0.9f, 1.2f) : new Vector3(1.2f, 0.9f, 0.8f), mMetal, mMetal, root, collider: true);
			}
			return false;
		}

		private static Material dPied;

		private static Material dCoulures;

		private static bool dCharge;

		// salissures de façade (décalques HDRP) : terre au pied des murs, coulures de pluie sous l'égout ou l'acrotère
		private void Grime(Transform root, float x, float z, float w, float d, float y0, float streakTop, bool streaks)
		{
			LoadDecals();
			if (dPied == null)
			{
				return;
			}
			(Vector3, Vector3, float)[] array = new (Vector3, Vector3, float)[4]
			{
				(Vector3.back, new Vector3(x, 0f, z - d / 2f), w),
				(Vector3.forward, new Vector3(x, 0f, z + d / 2f), w),
				(Vector3.left, new Vector3(x - w / 2f, 0f, z), d),
				(Vector3.right, new Vector3(x + w / 2f, 0f, z), d)
			};
			foreach ((Vector3, Vector3, float) face in array)
			{
				Vector3 c = face.Item2 + face.Item1 * 0.08f;
				Decal(dPied, root, c + Vector3.up * (y0 + 0.45f), face.Item1, new Vector3(face.Item3 + 0.3f, 1.6f, 0.36f), face.Item3 / 4f);
				if (streaks && dCoulures != null && streakTop - y0 > 2.2f)
				{
					float hs = Mathf.Min(3f, streakTop - y0 - 0.6f);
					Decal(dCoulures, root, c + Vector3.up * (streakTop - hs / 2f), face.Item1, new Vector3(face.Item3 + 0.2f, hs, 0.36f), face.Item3 / 4f);
				}
			}
		}

		private static Material dHumidite;

		private static Material dPoussiere;

		private static Material dTache;

		private static void LoadDecals()
		{
			if (!dCharge)
			{
				dCharge = true;
				dPied = Resources.Load<Material>("Materiaux/D_pied");
				dCoulures = Resources.Load<Material>("Materiaux/D_coulures");
				dHumidite = Resources.Load<Material>("Materiaux/D_humidite");
				dPoussiere = Resources.Load<Material>("Materiaux/D_poussiere");
				dTache = Resources.Load<Material>("Materiaux/D_tache");
			}
		}

		// outward : face visible du décalque (le projecteur regarde à l'opposé) ; up : haut de l'image (projections verticales)
		private static void Decal(Material m, Transform parent, Vector3 pos, Vector3 outward, Vector3 size, float tileU, float draw = 140f, Vector3 up = default(Vector3))
		{
			if (m == null)
			{
				return;
			}
			// inactif le temps de régler le matériau (sinon HDRP signale un matériau vide à l'activation)
			GameObject gameObject = new GameObject("Salissure");
			gameObject.SetActive(value: false);
			gameObject.hideFlags = Hide;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-outward, (up == Vector3.zero) ? Vector3.up : up));
			DecalProjector decalProjector = gameObject.AddComponent<DecalProjector>();
			decalProjector.material = m;
			decalProjector.size = size;
			decalProjector.pivot = Vector3.zero;
			decalProjector.uvScale = new Vector2(Mathf.Max(1f, Mathf.Round(tileU)), 1f);
			decalProjector.drawDistance = draw;
			decalProjector.fadeScale = 0.85f;
			decalProjector.fadeFactor = 1f;
			gameObject.SetActive(value: true);
		}

		// encadrement de porte intérieur (montants et traverse) ; inward nul = cloison, des deux côtés
		private void DoorFrame(Transform root, Vector3 c, Vector3 dir, float width, float top, Vector3 inward)
		{
			Vector3 n = Vector3.Cross(Vector3.up, dir).normalized;
			bool alongX = Mathf.Abs(dir.x) > 0.5f;
			Vector3[] sides = (inward == Vector3.zero) ? new Vector3[2] { n * 0.14f, -n * 0.14f } : new Vector3[1] { inward.normalized * 0.163f };
			foreach (Vector3 o in sides)
			{
				for (int i = -1; i <= 1; i += 2)
				{
					Vector3 center = c + o + dir * (i * (width / 2f + 0.035f)) + Vector3.up * (top + 0.07f) / 2f;
					RoofBox("Chambranle", center, alongX ? new Vector3(0.07f, top + 0.07f, 0.03f) : new Vector3(0.03f, top + 0.07f, 0.07f), plinthe, plinthe, root, collider: false);
				}
				Vector3 center2 = c + o + Vector3.up * (top + 0.035f);
				RoofBox("Chambranle", center2, alongX ? new Vector3(width + 0.14f, 0.07f, 0.03f) : new Vector3(0.03f, 0.07f, width + 0.14f), plinthe, plinthe, root, collider: false);
			}
		}

		// intérieur réaliste : lumière atténuée sous le plafond, poussière au sol, auréoles au plafond, humidité sur les murs
		private void InteriorDetails(Transform root, float x, float z, float w, float d, float y0, float H, bool intact, System.Random lr)
		{
			if (intact)
			{
				if (ambiance == null)
				{
					GameObject gameObject = new GameObject("Ambiance des intérieurs");
					gameObject.hideFlags = Hide;
					gameObject.transform.SetParent(_root, worldPositionStays: false);
					ambiance = gameObject.AddComponent<InteriorAmbience>();
				}
				ambiance.Add(new Bounds(new Vector3(x, y0 + H / 2f, z), new Vector3(w - 0.3f, H, d - 0.3f)));
			}
			LoadDecals();
			float R() => (float)lr.NextDouble();
			Vector3 Yaw() { float a = R() * Mathf.PI * 2f; return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }
			float hx = w / 2f - 0.6f, hz = d / 2f - 0.6f;
			if (hx <= 0.2f || hz <= 0.2f)
			{
				return;
			}
			int n = 2 + lr.Next(3);
			for (int i = 0; i < n; i++)
			{
				float s = 1.4f + R() * 1.4f;
				Vector3 p = new Vector3(x + (R() * 2f - 1f) * hx, y0 + 0.08f, z + (R() * 2f - 1f) * hz);
				if (R() < 0.6f)
				{
					// la poussière s'accumule le long des murs
					if (R() < 0.5f) p.x = x + Mathf.Sign(R() - 0.5f) * (w / 2f - 0.75f); else p.z = z + Mathf.Sign(R() - 0.5f) * (d / 2f - 0.75f);
				}
				Decal(dPoussiere, root, p, Vector3.up, new Vector3(s, s, 0.4f), 1f, 45f, Yaw());
			}
			if (intact && w > 3f && d > 3f)
			{
				int n2 = (R() < 0.6f) ? (1 + lr.Next(2)) : 0;
				for (int j = 0; j < n2; j++)
				{
					float s2 = 0.9f + R() * 1f;
					Vector3 p2 = new Vector3(x + (R() * 2f - 1f) * (w / 2f - 1.1f), y0 + H - 0.06f, z + (R() * 2f - 1f) * (d / 2f - 1.1f));
					Decal(dTache, root, p2, Vector3.down, new Vector3(s2, s2, 0.36f), 1f, 45f, Yaw());
				}
			}
			if (R() < 0.6f)
			{
				int n3 = 1 + lr.Next(2);
				for (int k = 0; k < n3; k++)
				{
					int side = lr.Next(4);
					Vector3 o2 = (side == 0) ? Vector3.back : ((side == 1) ? Vector3.forward : ((side == 2) ? Vector3.left : Vector3.right));
					float len = (side < 2) ? w : d;
					float wd = Mathf.Min(len - 0.8f, 1.6f + R() * 1.6f);
					if (wd < 0.8f)
					{
						continue;
					}
					float along = (R() * 2f - 1f) * (len - wd) / 2f;
					Vector3 face = new Vector3(x, 0f, z) + o2 * (((side < 2) ? d : w) / 2f - 0.147f);
					Vector3 alongDir = (side < 2) ? Vector3.right : Vector3.forward;
					Vector3 p3 = face + alongDir * along - o2 * 0.08f + Vector3.up * (y0 + H - 0.66f);
					Decal(dHumidite, root, p3, -o2, new Vector3(wd, 1.3f, 0.36f), wd / 2.4f, 45f);
				}
			}
		}

		private void RoofBox(string name, Vector3 center, Vector3 size, Material sideMat, Material topMat, Transform parent, bool collider)
		{
			GameObject gameObject = new GameObject(name);
			gameObject.hideFlags = Hide;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.position = center;
			gameObject.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Box(size, 16f, 14f);
			gameObject.transform.localScale = Ecart(size);
			gameObject.AddComponent<MeshRenderer>().sharedMaterials = new Material[2] { sideMat, topMat };
			if (collider)
			{
				gameObject.AddComponent<BoxCollider>().size = size;
			}
		}

		// toit à deux pans, faîtage selon Z local : 0 = tuiles, 1 = bois (sous-face, rives), 2 = pignons (façade)
		private static Mesh GableMesh(float span, float len, float rise, float eave, float gableOver, float tile)
		{
			MeshBuilder mb = new MeshBuilder(3);
			float hs = span / 2f;
			float slope = rise / hs;
			float se = hs + eave;
			float ye = -eave * slope;
			float t = 0.14f;
			float tv = t * Mathf.Sqrt(1f + slope * slope);
			float L = len / 2f + gableOver;
			float sl = Mathf.Sqrt(se * se + (rise - ye) * (rise - ye));
			for (int k = -1; k <= 1; k += 2)
			{
				Vector3 n = new Vector3(k * slope, 1f, 0f).normalized;
				Vector3 eu = new Vector3(k * se, ye, 0f);
				Vector3 ru = new Vector3(0f, rise, 0f);
				Vector3 et = eu + Vector3.up * tv;
				Vector3 rt = ru + Vector3.up * tv;
				Vector3 zb = new Vector3(0f, 0f, -L);
				Vector3 zf = new Vector3(0f, 0f, L);
				// dessus
				mb.Quad(0, et + zb, et + zf, rt + zf, rt + zb, n, new Vector2(-L / tile, 0f), new Vector2(L / tile, 0f), new Vector2(L / tile, sl / tile), new Vector2(-L / tile, sl / tile));
				// sous-face
				mb.Quad(1, eu + zb, eu + zf, ru + zf, ru + zb, -n, new Vector2(-L / 2f, 0f), new Vector2(L / 2f, 0f), new Vector2(L / 2f, sl / 2f), new Vector2(-L / 2f, sl / 2f));
				// planche d'égout
				Vector3 no = new Vector3(k, 0f, 0f);
				mb.Quad(1, eu + zb, eu + zf, et + zf, et + zb, no, new Vector2(0f, 0f), new Vector2(L, 0f), new Vector2(L, 0.1f), new Vector2(0f, 0.1f));
				// rives côté pignons
				for (int j = -1; j <= 1; j += 2)
				{
					Vector3 z0 = new Vector3(0f, 0f, j * L);
					mb.Quad(1, eu + z0, ru + z0, rt + z0, et + z0, new Vector3(0f, 0f, j), new Vector2(0f, 0f), new Vector2(sl / 2f, 0f), new Vector2(sl / 2f, 0.1f), new Vector2(0f, 0.1f));
				}
			}
			// pignons (triangles) dans le plan des murs
			for (int j = -1; j <= 1; j += 2)
			{
				float zz = j * len / 2f;
				Vector3 a = new Vector3(-hs, 0f, zz);
				Vector3 b = new Vector3(hs, 0f, zz);
				Vector3 c = new Vector3(0f, rise, zz);
				mb.Quad(2, a, b, c, c, new Vector3(0f, 0f, j), new Vector2(0f, 0f), new Vector2(span / 16f, 0f), new Vector2(hs / 16f, rise / 14f), new Vector2(hs / 16f, rise / 14f));
			}
			return mb.Build("Toit à deux pans");
		}

		private void FacadeDetails(Transform root, float x, float z, float w, float d, float y0, float H, float top, bool ruined)
		{
			TrimMaterials();
			float num = y0 + top + 0.24f;
			if (!ruined)
			{
				Solid("Corniche", new Vector3(x, num + 0.1f, z), new Vector3(w + 0.36f, 0.22f, d + 0.36f), mTrim, mTrim, 10f, 8f, collider: false, root);
				Solid("Bandeau", new Vector3(x, y0 + H + 0.12f, z), new Vector3(w + 0.14f, 0.16f, d + 0.14f), mTrim, mTrim, 10f, 8f, collider: false, root);
			}
			int num2 = rng.Next(4);
			float x2 = x + ((num2 % 2 == 0) ? (-1f) : 1f) * (w / 2f + 0.12f);
			float z2 = z + ((num2 < 2) ? (-1f) : 1f) * (d / 2f - 0.35f);
			GameObject gameObject = new GameObject("Descente d'eau");
			gameObject.hideFlags = Hide;
			gameObject.transform.SetParent(root, worldPositionStays: false);
			gameObject.transform.position = new Vector3(x2, y0 - 0.05f, z2);
			gameObject.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Cylinder(0.055f, num - y0);
			gameObject.AddComponent<MeshRenderer>().sharedMaterial = mPipe;
			if (!ruined && top > H + 2f)
			{
				for (int i = 0; i < 1 + rng.Next(3); i++)
				{
					bool flag = Rnd() < 0.5f;
					float num3 = ((Rnd() < 0.5f) ? (-1f) : 1f);
					float num4 = (Rnd() - 0.5f) * ((flag ? w : d) - 2f);
					float y1 = y0 + H + 1.2f + Rnd() * Mathf.Max(0.1f, top - H - 2.4f);
					Vector3 center = (flag ? new Vector3(x + num4, y1, z + num3 * (d / 2f + 0.22f)) : new Vector3(x + num3 * (w / 2f + 0.22f), y1, z + num4));
					Solid("Climatiseur", center, flag ? new Vector3(0.85f, 0.55f, 0.42f) : new Vector3(0.42f, 0.55f, 0.85f), mPipe, mPipe, 1f, 1f, collider: false, root);
				}
			}
		}

		private void Boards(Transform root, Vector3 c, bool alongX, float width)
		{
			for (int i = 0; i < 3; i++)
			{
				GameObject gameObject = new GameObject("Planche")
				{
					hideFlags = Hide
				};
				gameObject.transform.SetParent(root, worldPositionStays: false);
				gameObject.transform.position = c + Vector3.up * (i - 1) * 0.36f + (alongX ? Vector3.forward : Vector3.right) * 0.16f;
				gameObject.transform.rotation = Quaternion.Euler(0f, alongX ? 0f : 90f, (Rnd() - 0.5f) * 18f);
				gameObject.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Box(new Vector3(width + 0.3f, 0.18f, 0.04f), 1f, 1f);
				gameObject.AddComponent<MeshRenderer>().sharedMaterials = new Material[2] { mBoards, mBoards };
				gameObject.AddComponent<BoxCollider>().size = new Vector3(width + 0.3f, 0.18f, 0.04f);
			}
		}

		private static float FurnitureSize(string id)
		{
			switch (id)
			{
			case "Sofa_01":
			case "sofa_02":
				return 2.1f;
			case "dining_table":
				return 1.8f;
			case "old_bed_frame":
				return 2f;
			case "vintage_day_bed":
				return 1.9f;
			case "steel_frame_shelves_01":
			case "steel_frame_shelves_02":
				return 1.2f;
			case "Shelf_01":
			case "wooden_display_shelves_01":
				return 1f;
			case "SchoolDesk_01":
			case "painted_wooden_table":
			case "WoodenTable_01":
				return 1.3f;
			case "coffee_table_round_01":
				return 0.9f;
			case "Television_01":
				return 0.7f;
			case "painted_wooden_cabinet":
			case "GothicCommode_01":
				return 1.1f;
			case "old_tyre":
				return 0.7f;
			case "barrel_03":
				return 0.9f;
			case "wall_clock":
				return 0.35f;
			case "medical_box":
				return 0.6f;
			default:
				return 0.6f;
			}
		}

		private static bool ByHeight(string id)
		{
			if (!id.Contains("shelves") && !id.Contains("Shelf") && !(id == "barrel_03"))
			{
				return id == "WetFloorSign_01";
			}
			return true;
		}

		// en style réaliste (lr fourni), cette fonction ne pose plus rien : elle refait seulement les mêmes tirages, pour que le
		// reste de l'île reste identique d'une version à l'autre, et dit si la pièce contient un meuble à fouiller
		private bool Furnish(Transform root, Rect room, float y0, Usage use, int index, Vector3 door, System.Random lr = null)
		{
			bool butin = false;
			string[] array;
			switch (use)
			{
			default:
				if (index != 0)
				{
					array = ((Rnd() < 0.6f) ? Bedroom : Living);
				}
				else
				{
					array = ((Rnd() < 0.5f) ? Living : Dining);
				}
				break;
			case Usage.Bureau:
				array = Office;
				break;
			case Usage.Atelier:
			case Usage.Entrepot:
				array = Workshop;
				break;
			case Usage.Hopital:
				array = Medical;
				break;
			}
			string[] array2 = array;
			int num = Mathf.Clamp(Mathf.RoundToInt(room.width * room.height / 7f), 2, (use == Usage.Entrepot) ? 10 : 6);
			List<Rect> list = new List<Rect>();
			int num2 = 0;
			int num3 = 0;
			while (num2 < num && num3 < num * 12)
			{
				string text = array2[rng.Next(array2.Length)];
				if (PropLibrary.Has(text))
				{
					float num4 = FurnitureSize(text);
					bool flag3 = ByHeight(text);
					if (lr != null && text != "wall_clock")
					{
						// style réaliste : meubles à leur taille réelle (emprise au sol mesurée sur le modèle)
						Vector3 vector9 = PropLibrary.NativeDims(text);
						num4 = Mathf.Clamp(Mathf.Max(vector9.x, vector9.z), 0.3f, 2.6f);
						flag3 = false;
					}
					float num5 = num4 * 0.5f + 0.15f;
					int num6 = rng.Next(4);
					float t = Rnd();
					Vector3 vector;
					float num7;
					switch (num6)
					{
					case 0:
						vector = new Vector3(Mathf.Lerp(room.xMin + num5, room.xMax - num5, t), y0, room.yMin + num5);
						num7 = 0f;
						break;
					case 1:
						vector = new Vector3(Mathf.Lerp(room.xMin + num5, room.xMax - num5, t), y0, room.yMax - num5);
						num7 = 180f;
						break;
					case 2:
						vector = new Vector3(room.xMin + num5, y0, Mathf.Lerp(room.yMin + num5, room.yMax - num5, t));
						num7 = 90f;
						break;
					default:
						vector = new Vector3(room.xMax - num5, y0, Mathf.Lerp(room.yMin + num5, room.yMax - num5, t));
						num7 = 270f;
						break;
					}
					switch (text)
					{
					case "coffee_table_round_01":
					case "dining_table":
					case "painted_wooden_table":
						vector = new Vector3(Mathf.Lerp(room.xMin + 1.5f, room.xMax - 1.5f, Rnd()), y0, Mathf.Lerp(room.yMin + 1.5f, room.yMax - 1.5f, Rnd()));
						break;
					}
					Rect rect = new Rect(vector.x - num5, vector.z - num5, num5 * 2f, num5 * 2f);
					if (!(Vector2.Distance(new Vector2(vector.x, vector.z), new Vector2(door.x, door.z)) < 1.8f))
					{
						bool flag = false;
						foreach (Rect item in list)
						{
							if (item.Overlaps(rect))
							{
								flag = true;
							}
						}
						if (!flag)
						{
							list.Add(rect);
							if (text == "wall_clock")
							{
								// style réaliste : pas d'horloge (elle flottait au milieu de la pièce) ; le tirage du monde reste le même
								GameObject gameObject = ((lr == null) ? PropLibrary.Spawn(text, vector + Vector3.up * 2.1f, num7, num4, root, collider: false, byHeight: false, Hide) : null);
								if (gameObject != null)
								{
									gameObject.transform.rotation = Quaternion.Euler(-90f, num7, 0f);
								}
								num2++;
							}
							else
							{
								float num10 = num7 + (Rnd() - 0.5f) * 12f;
								bool flag4 = text.Contains("chair") && Rnd() < 0.3f;
								float num11 = flag4 ? (Rnd() * 360f) : 0f;
								GameObject gameObject2 = ((lr == null) ? PropLibrary.Spawn(text, vector, num10, num4, root, collider: true, flag3, Hide) : null);
								if (gameObject2 != null && flag4)
								{
									gameObject2.transform.rotation = Quaternion.Euler(90f, num11, 0f);
								}
								num2++;
							}
						}
					}
				}
				num3++;
			}
			string text2 = ((use == Usage.Entrepot || use == Usage.Atelier) ? "wooden_crate_02" : Searchable[rng.Next(Searchable.Length)]);
			for (int i = 0; i < 10; i++)
			{
				float num8 = ((text2 == "wooden_crate_02") ? 0.9f : FurnitureSize(text2));
				float num9 = num8 * 0.5f + 0.1f;
				Vector3 pos = new Vector3(Mathf.Lerp(room.xMin + num9, room.xMax - num9, Rnd()), y0, room.yMax - num9 - 0.05f);
				Rect rect2 = new Rect(pos.x - num9, pos.z - num9, num9 * 2f, num9 * 2f);
				bool flag2 = false;
				foreach (Rect item2 in list)
				{
					if (item2.Overlaps(rect2))
					{
						flag2 = true;
					}
				}
				if (flag2 || !PropLibrary.Has(text2))
				{
					continue;
				}
				butin = true;
				list.Add(rect2);
				GameObject gameObject3 = ((lr == null) ? PropLibrary.Spawn(text2, pos, 180f, num8, root, collider: true, byHeight: false, Hide) : null);
				if (!(gameObject3 == null))
				{
					gameObject3.name = ((text2 == "wooden_crate_02") ? "Caisse" : "Commode");
					LootCrate lootCrate = gameObject3.AddComponent<LootCrate>();
					int table;
					switch (use)
					{
					default:
						table = 0;
						break;
					case Usage.Atelier:
					case Usage.Entrepot:
						table = 4;
						break;
					case Usage.Hopital:
						table = 2;
						break;
					}
					lootCrate.table = (LootTable)table;
					Crates.Add(gameObject3.transform);
				}
				break;
			}
			int num9b = 1 + rng.Next(3);
			for (int j = 0; j < num9b; j++)
			{
				string text3 = (new string[5] { "cardboard_box_01", "plastic_container", "cement_bag", "trashbag", "russian_food_cans_01" })[rng.Next(5)];
				if (PropLibrary.Has(text3))
				{
					Vector3 pos2 = new Vector3(Mathf.Lerp(room.xMin + 0.6f, room.xMax - 0.6f, Rnd()), y0, Mathf.Lerp(room.yMin + 0.6f, room.yMax - 0.6f, Rnd()));
					if (!(Vector2.Distance(new Vector2(pos2.x, pos2.z), new Vector2(door.x, door.z)) < 1.5f))
					{
						float num12 = Rnd() * 360f;
						if (lr == null)
						{
							PropLibrary.Spawn(text3, pos2, num12, (text3 == "russian_food_cans_01") ? 0.25f : 0.5f, root, text3 != "russian_food_cans_01", byHeight: false, Hide);
						}
					}
				}
			}
			return butin;
		}

		private static (Mesh mesh, Matrix4x4 local, Material[] mats)[] KMod(string id)
		{
			if (kmods.TryGetValue(id, out (Mesh, Matrix4x4, Material[])[] value))
			{
				bool flag = true;
				(Mesh, Matrix4x4, Material[])[] array = value;
				for (int i = 0; i < array.Length; i++)
				{
					Material[] item = array[i].Item3;
					for (int j = 0; j < item.Length; j++)
					{
						if (item[j] == null)
						{
							flag = false;
						}
					}
				}
				if (flag)
				{
					return value;
				}
			}
			string text = (id.Contains("/") ? id : ("Ville/" + id));
			string text2 = text.Substring(0, text.IndexOf('/'));
			GameObject gameObject = Resources.Load<GameObject>("Kenney/" + text);
			List<(Mesh, Matrix4x4, Material[])> list = new List<(Mesh, Matrix4x4, Material[])>();
			if (gameObject != null)
			{
				Matrix4x4 worldToLocalMatrix = gameObject.transform.worldToLocalMatrix;
				MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>(includeInactive: true);
				foreach (MeshFilter meshFilter in componentsInChildren)
				{
					if (!(meshFilter.sharedMesh == null) && meshFilter.sharedMesh.isReadable)
					{
						Material[] sharedMaterials = meshFilter.GetComponent<MeshRenderer>().sharedMaterials;
						Material[] array2 = new Material[meshFilter.sharedMesh.subMeshCount];
						for (int k = 0; k < array2.Length; k++)
						{
							Material src = sharedMaterials[Mathf.Min(k, sharedMaterials.Length - 1)];
							array2[k] = ((text2 == "Ville") ? Kenney.Mat("Ville") : Kenney.ColorMat(text2, src));
						}
						list.Add((meshFilter.sharedMesh, worldToLocalMatrix * meshFilter.transform.localToWorldMatrix, array2));
					}
				}
			}
			value = list.ToArray();
			kmods[id] = value;
			return value;
		}

		private void KBegin(Transform root)
		{
			kbat = (KenneyBuildings ? new List<CombineInstance>() : null);
			kmat = ((kbat != null) ? new List<Material>() : null);
			if (kbat != null)
			{
				kw2l = root.worldToLocalMatrix;
			}
		}

		private void KAdd(string id, Vector3 pos, Quaternion rot, Vector3 scale, bool noGlass = false)
		{
			if (kbat == null)
			{
				return;
			}
			Matrix4x4 matrix4x = kw2l * Matrix4x4.TRS(pos, rot, scale);
			(Mesh, Matrix4x4, Material[])[] array = KMod(id);
			for (int i = 0; i < array.Length; i++)
			{
				(Mesh, Matrix4x4, Material[]) tuple = array[i];
				Mesh item = tuple.Item1;
				Matrix4x4 item2 = tuple.Item2;
				Material[] item3 = tuple.Item3;
				for (int j = 0; j < item.subMeshCount; j++)
				{
					if (!noGlass || !item3[j].name.Contains("Glass"))
					{
						kbat.Add(new CombineInstance
						{
							mesh = item,
							subMeshIndex = j,
							transform = matrix4x * item2
						});
						kmat.Add(item3[j]);
					}
				}
			}
		}

		private void KEnd(Transform root)
		{
			if (kbat == null || kbat.Count == 0)
			{
				kbat = null;
				return;
			}
			Dictionary<Material, List<CombineInstance>> dictionary = new Dictionary<Material, List<CombineInstance>>();
			for (int i = 0; i < kbat.Count; i++)
			{
				if (!dictionary.TryGetValue(kmat[i], out var value))
				{
					value = (dictionary[kmat[i]] = new List<CombineInstance>());
				}
				value.Add(kbat[i]);
			}
			List<CombineInstance> list2 = new List<CombineInstance>();
			List<Material> list3 = new List<Material>();
			List<Mesh> list4 = new List<Mesh>();
			foreach (KeyValuePair<Material, List<CombineInstance>> item in dictionary)
			{
				Mesh mesh = new Mesh
				{
					indexFormat = IndexFormat.UInt32
				};
				mesh.CombineMeshes(item.Value.ToArray(), mergeSubMeshes: true, useMatrices: true);
				mesh.RecalculateUVDistributionMetrics(); // sans elle, le chargement progressif garde des images trop petites (murs flous de près)
				list4.Add(mesh);
				list2.Add(new CombineInstance
				{
					mesh = mesh,
					transform = Matrix4x4.identity
				});
				list3.Add(item.Key);
			}
			Mesh mesh2 = new Mesh
			{
				name = "Bâtiment",
				indexFormat = IndexFormat.UInt32
			};
			mesh2.CombineMeshes(list2.ToArray(), mergeSubMeshes: false, useMatrices: false);
			mesh2.RecalculateUVDistributionMetrics(); // sans elle, le chargement progressif garde des images trop petites (murs flous de près)
			mesh2.RecalculateBounds();
			foreach (Mesh item2 in list4)
			{
				UnityEngine.Object.Destroy(item2);
			}
			GameObject gameObject = new GameObject("Façade (kit ville)");
			gameObject.hideFlags = Hide;
			gameObject.transform.SetParent(root, worldPositionStays: false);
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.AddComponent<MeshFilter>().sharedMesh = mesh2;
			MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
			meshRenderer.sharedMaterials = list3.ToArray();
			meshRenderer.shadowCastingMode = ShadowCastingMode.On;
			kbat = null;
			kmat = null;
		}

		private void QWall(string id, Vector3 linePoint, Vector3 outward, float width, float height, bool door = false)
		{
			Quaternion rot = Quaternion.LookRotation(outward, Vector3.up);
			KAdd("Q_Ville/" + id, linePoint + outward * 0.155f, rot, new Vector3(width / 2f, height / 3f, 1.2f), door);
		}

		private static string QPlain(bool wood, int style)
		{
			if (!wood)
			{
				if (style != 0)
				{
					return "Brick_TopTrim";
				}
				return "Brick_Plain_3";
			}
			return "Metal_Plain_3";
		}

		private string QWindow(bool wood, int style)
		{
			if (!wood)
			{
				if (style != 0)
				{
					return "Brick_Window_Square_Single";
				}
				if (!(Rnd() < 0.6f))
				{
					return "Brick_Window_Square_Single";
				}
				return "Brick_Window_Trim";
			}
			if (!(Rnd() < 0.5f))
			{
				return "Metal_Window_Half";
			}
			return "Metal_Window";
		}

		private void KWall(string id, Vector3 linePoint, Vector3 outward, float width, float height)
		{
			Quaternion rot = Quaternion.LookRotation(Vector3.Cross(outward, Vector3.up), Vector3.up);
			KAdd(id, linePoint + outward * 0.45f * 2.6f, rot, new Vector3(2.6f, height, width));
		}

		private string KId(bool wood, string what)
		{
			return (wood ? "wall-wood-" : "wall-") + what;
		}

		private List<Vector4> KHoles(float L, float? doorX)
		{
			int num = Mathf.Max(1, Mathf.RoundToInt(L / 2.8f));
			float num2 = L / (float)num;
			List<Vector4> list = new List<Vector4>();
			int num3 = (doorX.HasValue ? Mathf.Clamp(Mathf.FloorToInt((doorX.Value + L / 2f) / num2), 0, num - 1) : (-1));
			for (int i = 0; i < num; i++)
			{
				float x = num2 * ((float)i + 0.5f);
				if (i == num3)
				{
					list.Add(new Vector4(x, 1.2f, 0f, 2.2f));
				}
				else if (num >= 2 && i % 2 == ((num3 >= 0) ? ((num3 + 1) % 2) : 0) && Rnd() < 0.85f)
				{
					list.Add(new Vector4(x, 1.15f, 1f, 2.15f));
				}
			}
			return list;
		}

		private void KGroundWall(Vector3 a, Vector3 b, float H, Vector3 outward, List<Vector4> holes, bool wood)
		{
			Vector3 vector = b - a;
			float magnitude = vector.magnitude;
			vector /= magnitude;
			int num = Mathf.Max(1, Mathf.RoundToInt(magnitude / 2.8f));
			float num2 = magnitude / (float)num;
			if (Mega)
			{
				for (int i = 0; i < num; i++)
				{
					float num3 = num2 * (float)i;
					float num4 = num2 * (float)(i + 1);
					string text = "";
					bool flag = false;
					foreach (Vector4 hole in holes)
					{
						if (hole.x >= num3 && hole.x < num4)
						{
							flag = hole.z < 0.5f;
							if (flag)
							{
								text = "DoorFrame_Wooden";
							}
							else
							{
								text = (wood ? "Metal_FirstFloor_Window" : QWindow(wood: false, 0));
							}
						}
					}
					if (text == "")
					{
						text = (wood ? "Metal_FirstFloor_Wall" : "Brick_BottomTrim");
					}
					QWall(text, a + vector * (num3 + num2 / 2f), outward, flag ? (num2 * 2f / 2.3f) : num2, H, flag);
				}
				return;
			}
			for (int j = 0; j < num; j++)
			{
				float num5 = num2 * (float)j;
				float num6 = num2 * (float)(j + 1);
				string text2 = "";
				foreach (Vector4 hole2 in holes)
				{
					if (hole2.x >= num5 && hole2.x < num6)
					{
						text2 = ((hole2.z < 0.5f) ? "doorway-square" : KWin[rng.Next(KWin.Length)]);
					}
				}
				if (text2 == "")
				{
					text2 = ((Rnd() < 0.12f) ? "detail-horizontal" : "");
				}
				WorldGenerator worldGenerator = this;
				string id;
				if (text2 == "")
				{
					id = (wood ? "wall-wood" : "wall");
				}
				else
				{
					id = KId(wood, text2);
				}
				worldGenerator.KWall(id, a + vector * (num5 + num2 / 2f), outward, num2, H);
			}
		}

		private void KUpper(float x, float z, float w, float d, float y0, float H, float h, bool ruined, bool wood, Usage use)
		{
			if (kbat == null)
			{
				return;
			}
			(Vector3, Vector3, float)[] array = new (Vector3, Vector3, float)[4]
			{
				(Vector3.back, new Vector3(x, 0f, z - d / 2f), w),
				(Vector3.forward, new Vector3(x, 0f, z + d / 2f), w),
				(Vector3.left, new Vector3(x - w / 2f, 0f, z), d),
				(Vector3.right, new Vector3(x + w / 2f, 0f, z), d)
			};
			int num = ((!ruined && h > H + 0.6f) ? Mathf.Max(1, Mathf.RoundToInt((h - H) / 3.2f)) : 0);
			float num2 = ((num > 0) ? ((h - H) / (float)num) : 0f);
			(Vector3, Vector3, float)[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				(Vector3, Vector3, float) tuple = array2[i];
				Vector3 vector = Vector3.Cross(tuple.Item1, Vector3.up);
				int num3 = Mathf.Max(1, Mathf.RoundToInt(tuple.Item3 / 2.8f));
				float num4 = tuple.Item3 / (float)num3;
				int num5 = ((use != Usage.Maison) ? 1 : 0);
				for (int j = 0; j < num; j++)
				{
					float y1 = y0 + H + 0.24f + (float)j * num2;
					for (int k = 0; k < num3; k++)
					{
						Vector3 vector2 = tuple.Item2 + vector * ((0f - tuple.Item3) / 2f + num4 * ((float)k + 0.5f));
						vector2.y = y1;
						bool flag = (k + j) % 2 == 0 || Rnd() < 0.3f;
						if (Mega)
						{
							QWall(flag ? QWindow(wood, num5) : QPlain(wood, (j == num - 1) ? 1 : num5), vector2 - tuple.Item1 * 0.125f, tuple.Item1, num4, num2);
							continue;
						}
						string text = (flag ? KWin[rng.Next(KWin.Length)] : "");
						WorldGenerator worldGenerator = this;
						string id;
						if (text == "")
						{
							id = (wood ? "wall-wood" : "wall");
						}
						else
						{
							id = KId(wood, text);
						}
						worldGenerator.KWall(id, vector2, tuple.Item1, num4, num2);
					}
				}
			}
			if (ruined)
			{
				return;
			}
			float num6 = y0 + Mathf.Max(H, h) + 0.24f;
			if (use == Usage.Maison || Mathf.Max(w, d) < 12f)
			{
				bool flag2 = d >= w;
				float num7 = Mathf.Min(w, d) * 0.42f;
				KAdd("roof-gable", new Vector3(x, num6, z), Quaternion.Euler(0f, flag2 ? 0f : 90f, 0f), new Vector3((flag2 ? w : d) / 1.1f + 0.3f, num7 / 0.57f, (flag2 ? d : w) / 1.08f + 0.3f));
			}
			else if (Mega)
			{
				KAdd("Q_Ville/Roof_4x4", new Vector3(x, num6 + 0.2f, z), Quaternion.identity, new Vector3(w / 4f, 1f, d / 4f));
				array2 = array;
				for (int i = 0; i < array2.Length; i++)
				{
					(Vector3, Vector3, float) tuple2 = array2[i];
					Vector3 vector3 = Vector3.Cross(tuple2.Item1, Vector3.up);
					int num8 = Mathf.Max(1, Mathf.RoundToInt(tuple2.Item3 / 2f));
					float num9 = tuple2.Item3 / (float)num8;
					for (int l = 0; l < num8; l++)
					{
						Vector3 vector4 = tuple2.Item2 + vector3 * ((0f - tuple2.Item3) / 2f + num9 * ((float)l + 0.5f));
						vector4.y = num6 - 0.05f;
						KAdd("Q_Ville/Brick_Plain_1", vector4 + tuple2.Item1 * 0.03f, Quaternion.LookRotation(tuple2.Item1, Vector3.up), new Vector3(num9 / 2f, 0.9f, 1f));
					}
				}
			}
			else
			{
				KAdd("roof-flat", new Vector3(x, num6 - 0.02f, z), Quaternion.identity, new Vector3(w + 0.3f, 1.5f, d + 0.3f));
			}
		}

		private static KitPiece Kit(string id)
		{
			if (kitCache.TryGetValue(id, out var value))
			{
				return value;
			}
			GameObject gameObject = Resources.Load<GameObject>("Kit/" + id);
			value = null;
			if (gameObject != null)
			{
				value = new KitPiece();
				MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>(includeInactive: true);
				foreach (MeshFilter meshFilter in componentsInChildren)
				{
					MeshRenderer component = meshFilter.GetComponent<MeshRenderer>();
					if (!(component == null) && !(meshFilter.sharedMesh == null))
					{
						string[] array = new string[component.sharedMaterials.Length];
						for (int j = 0; j < array.Length; j++)
						{
							array[j] = ((component.sharedMaterials[j] != null) ? component.sharedMaterials[j].name.Split(' ', '.')[0].ToLowerInvariant() : "pierre");
						}
						if (meshFilter.name.EndsWith("LOD1"))
						{
							value.lod1 = meshFilter.sharedMesh;
							value.roles1 = array;
						}
						else
						{
							value.lod0 = meshFilter.sharedMesh;
							value.roles0 = array;
						}
					}
				}
				if (value.lod0 == null || !value.lod0.isReadable)
				{
					value = null;
				}
				else if (value.lod1 == null)
				{
					value.lod1 = value.lod0;
					value.roles1 = value.roles0;
				}
			}
			kitCache[id] = value;
			if (!kitFixDone && value != null)
			{
				KitMeasure();
			}
			return value;
		}

		/// Fenêtres d'étage à la vitre entière : bas de la vitre, côté dehors, bâtiment. LueursIle en éclaire quelques-unes la nuit.
		public readonly List<(Vector3 bas, Vector3 dehors, Transform batiment)> Vitres = new List<(Vector3, Vector3, Transform)>();

		static float basVitre = float.NaN;

		static float BasVitre
		{
			get
			{
				if (float.IsNaN(basVitre))
				{
					basVitre = 0f;
					KitPiece k = Kit("kit_fenetre_etage_vitre");
					for (int i = 0; k != null && i < k.lod0.subMeshCount && i < k.roles0.Length; i++)
					{
						if (k.roles0[i] == "fond")
						{
							basVitre = k.lod0.GetSubMesh(i).bounds.min.y + 0.05f;
						}
					}
				}
				return basVitre;
			}
		}

		private static void KitMeasure()
		{
			kitFixDone = true;
			KitPiece kitPiece = Kit("kit_socle");
			if (kitPiece != null)
			{
				Bounds bounds = kitPiece.lod0.bounds;
				Vector3 vector;
				if (Mathf.Abs(bounds.min.z) > Mathf.Abs(bounds.max.z) + 0.02f)
				{
					vector = Vector3.back;
				}
				else if (Mathf.Abs(bounds.max.z) > Mathf.Abs(bounds.min.z) + 0.02f)
				{
					vector = Vector3.forward;
				}
				else
				{
					vector = ((Mathf.Abs(bounds.min.x) > Mathf.Abs(bounds.max.x)) ? Vector3.left : Vector3.right);
				}
				kitFix = Quaternion.Inverse(Quaternion.LookRotation(-vector, Vector3.up));
				kitAlongZ = Mathf.Abs((Quaternion.Inverse(kitFix) * Vector3.right).z) > 0.5f;
				KitPiece kitPiece2 = Kit("kit_angle");
				if (kitPiece2 != null)
				{
					Bounds bounds2 = kitPiece2.lod0.bounds;
					float f = (kitAlongZ ? bounds2.min.z : bounds2.min.x);
					float f2 = (kitAlongZ ? bounds2.max.z : bounds2.max.x);
					kitArm = (kitAlongZ ? Vector3.forward : Vector3.right) * ((Mathf.Abs(f) > Mathf.Abs(f2)) ? (-1f) : 1f);
				}
			}
		}

		private void KitBegin(Transform root)
		{
			kb = (KitOn ? new KitBatch
			{
				w2l = root.worldToLocalMatrix
			} : null);
		}

		private static Quaternion KitRot(Vector3 outward)
		{
			return Quaternion.LookRotation(-outward, Vector3.up) * kitFix;
		}

		private void KitAdd(string id, Vector3 at, Vector3 outward, Vector3 scale)
		{
			Matrix4x4 m;
			if (kb != null)
			{
				KitPiece kitPiece = Kit(id);
				if (kitPiece != null)
				{
					Vector3 vector = (kitAlongZ ? new Vector3(scale.z, scale.y, scale.x) : scale);
					m = kb.w2l * Matrix4x4.TRS(at, KitRot(outward), Vector3.one) * Matrix4x4.Scale(vector);
					Add(kb.l0, kitPiece.lod0, kitPiece.roles0);
					Add(kb.l1, kitPiece.lod1, kitPiece.roles1);
				}
			}
			void Add(Dictionary<string, List<CombineInstance>> d, Mesh mesh, string[] roles)
			{
				for (int i = 0; i < mesh.subMeshCount && i < roles.Length; i++)
				{
					if (!d.TryGetValue(roles[i], out var value))
					{
						value = (d[roles[i]] = new List<CombineInstance>());
					}
					value.Add(new CombineInstance
					{
						mesh = mesh,
						subMeshIndex = i,
						transform = m
					});
				}
			}
		}

		private void KitAdd(string id, Vector3 at, Vector3 outward)
		{
			KitAdd(id, at, outward, Vector3.one);
		}

		private void KitEnd(Transform root, Dictionary<string, Material> mats, float size)
		{
			if (kb == null || kb.l0.Count == 0)
			{
				kb = null;
				return;
			}
			GameObject go = new GameObject("Façade")
			{
				hideFlags = Hide
			};
			go.transform.SetParent(root, worldPositionStays: false);
			go.transform.localPosition = Vector3.zero;
			go.transform.localRotation = Quaternion.identity;
			Renderer[] renderers = Build(kb.l0, " (détaillé)", shadows: true);
			Renderer[] renderers2 = Build(kb.l1, " (simple)", shadows: false);
			LODGroup lODGroup = go.AddComponent<LODGroup>();
			lODGroup.SetLODs(new LOD[2]
			{
				new LOD(Mathf.Clamp(0.9f / Mathf.Max(4f, size), 0.06f, 0.2f), renderers),
				new LOD(0.012f, renderers2)
			});
			lODGroup.fadeMode = LODFadeMode.CrossFade;
			lODGroup.animateCrossFading = true;
			lODGroup.RecalculateBounds();
			kb = null;
			Renderer[] Build(Dictionary<string, List<CombineInstance>> d, string suffix, bool shadows)
			{
				List<Renderer> list = new List<Renderer>();
				foreach (KeyValuePair<string, List<CombineInstance>> item in d)
				{
					if (mats.TryGetValue(item.Key, out var value) && !(value == null))
					{
						Mesh mesh = new Mesh
						{
							name = "Façade " + item.Key + suffix,
							indexFormat = IndexFormat.UInt32
						};
						mesh.CombineMeshes(item.Value.ToArray(), mergeSubMeshes: true, useMatrices: true);
						mesh.RecalculateUVDistributionMetrics(); // sans elle, le chargement progressif garde des images trop petites (murs flous de près)
						mesh.RecalculateBounds();
						GameObject gameObject = new GameObject(item.Key + suffix);
						gameObject.hideFlags = Hide;
						gameObject.transform.SetParent(go.transform, worldPositionStays: false);
						gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
						MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
						meshRenderer.sharedMaterial = value;
						meshRenderer.shadowCastingMode = (shadows ? ShadowCastingMode.On : ShadowCastingMode.Off);
						list.Add(meshRenderer);
					}
				}
				return list.ToArray();
			}
		}

		private Dictionary<string, Material> KitMats(Material side)
		{
			if (kPierre == null)
			{
				string text = ((Res("W_beton") != null) ? "W_beton" : "M_bunker");
				kPierre = Photo(text, ProcTex.Concrete(Palette.Concrete, seed + 41));
				kPierre.SetColor("_BaseColor", new Color(1.18f, 1.15f, 1.08f));
				Mats.Tiling(kPierre, new Vector2(0.45f, 0.45f));
				kVerre = Mats.Lit(new Color(0.06f, 0.075f, 0.085f), 0.93f, 0.1f);
				kVerre.name = "Verre";
				kFond = Mats.Lit(new Color(0.018f, 0.017f, 0.016f), 0.02f);
				kFond.name = "Intérieur sombre";
				Texture2D tex = Res("M_planks");
				kCadres = new Material[4];
				Color[] array = new Color[4]
				{
					new Color(0.78f, 0.76f, 0.7f),
					new Color(0.38f, 0.47f, 0.4f),
					new Color(0.36f, 0.27f, 0.2f),
					new Color(0.42f, 0.48f, 0.53f)
				};
				for (int i = 0; i < 4; i++)
				{
					Material material = Mats.Lit(array[i], 0.22f);
					Mats.Albedo(material, tex);
					if (Res("C_bois_peint") != null)
					{
						Mats.Albedo(material, Res("C_bois_peint"));
						Mats.Normal(material, Res("C_bois_peint_nor"));
						Mats.Mask(material, Res("C_bois_peint_mask"), 0.35f);
					}
					Mats.Tiling(material, new Vector2(1.5f, 1.5f));
					material.name = "Menuiserie " + i;
					kCadres[i] = material;
				}
			}
			TrimMaterials();
			bool flag = Bois(side);
			bool flag2 = EstTole(side);
			return new Dictionary<string, Material>
			{
				{
					"pierre",
					flag ? mPlanks : (flag2 ? mBunker : kPierre)
				},
				{
					"cadre",
					kCadres[rng.Next(kCadres.Length)]
				},
				{ "verre", kVerre },
				{ "fond", kFond },
				{
					"planche",
					(mBoards != null) ? mBoards : mPlanks
				},
				{ "metal", mPipe }
			};
		}

		// façade d'une boutique : pas de balcon devant, il cacherait l'enseigne
		private bool boutique;

		private void KitFacade(Transform root, float x, float z, float w, float d, float y0, float H, float h, bool ruined, Material side, Usage use, float doorX)
		{
			if (kb == null)
			{
				return;
			}
			bool flag = !Bois(side) && !EstTole(side);
			float num = (ruined ? H : Mathf.Max(H, h));
			float num2 = y0 + num + 0.24f;
			(Vector3, Vector3, float)[] array = new (Vector3, Vector3, float)[4]
			{
				(Vector3.back, new Vector3(x, 0f, z - d / 2f), w),
				(Vector3.forward, new Vector3(x, 0f, z + d / 2f), w),
				(Vector3.left, new Vector3(x - w / 2f, 0f, z), d),
				(Vector3.right, new Vector3(x + w / 2f, 0f, z), d)
			};
			int num3 = ((!ruined && h > H + 0.6f) ? Mathf.Max(1, Mathf.RoundToInt((h - H) / 3.2f)) : 0);
			float num4 = ((num3 > 0) ? ((h - H) / (float)num3) : 0f);
			float num5 = 0.125f;
			(Vector3, Vector3, float)[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				(Vector3, Vector3, float) tuple = array2[i];
				Vector3 normalized = Vector3.Cross(Vector3.up, tuple.Item1).normalized;
				if (flag)
				{
					if (tuple.Item1 == Vector3.back)
					{
						float u = doorX - 0.75f;
						float u2 = doorX + 0.75f;
						SegX("kit_socle", tuple.Item2, tuple.Item1, normalized, (0f - tuple.Item3) / 2f - 0.1f, u, y0 - 0.25f, num5);
						SegX("kit_socle", tuple.Item2, tuple.Item1, normalized, u2, tuple.Item3 / 2f + 0.1f, y0 - 0.25f, num5);
					}
					else
					{
						SegX("kit_socle", tuple.Item2, tuple.Item1, normalized, (0f - tuple.Item3) / 2f - 0.1f, tuple.Item3 / 2f + 0.1f, y0 - 0.25f, num5);
					}
				}
				if (num3 == 0)
				{
					continue;
				}
				int num6 = ((tuple.Item3 >= 3.4f) ? Mathf.Max(1, Mathf.FloorToInt((tuple.Item3 - 0.8f) / 3f)) : ((tuple.Item3 >= 2.2f) ? 1 : 0));
				for (int j = 0; j < num3; j++)
				{
					float num7 = y0 + H + 0.24f + (float)j * num4;
					if (flag)
					{
						SegX("kit_bandeau", tuple.Item2, tuple.Item1, normalized, (0f - tuple.Item3) / 2f - 0.08f, tuple.Item3 / 2f + 0.08f, num7 - 0.09f, 0f);
					}
					for (int k = 0; k < num6; k++)
					{
						float num8 = tuple.Item3 * ((float)k + 0.5f) / (float)num6 - tuple.Item3 / 2f;
						Vector3 vector = tuple.Item2 + normalized * num8;
						vector.y = num7 + 0.85f;
						if (flag && use == Usage.Maison && (tuple.Item1 == Vector3.back || tuple.Item1 == Vector3.forward) && Rnd() < 0.2f && !(boutique && tuple.Item1 == Vector3.back))
						{
							Vector3 at = vector;
							at.y = num7 - 0.02f;
							KitAdd("kit_balcon", at, tuple.Item1);
						}
						float num9 = Rnd();
						string text;
						if (num9 < 0.32f)
						{
							text = "vitre";
						}
						else if (num9 < 0.6f)
						{
							text = "brisee";
						}
						else
						{
							text = ((num9 < 0.78f) ? "volets" : "condamnee");
						}
						KitAdd("kit_fenetre_etage_" + text, vector, tuple.Item1);
						if (text == "vitre")
						{
							Vitres.Add((vector + Vector3.up * BasVitre, tuple.Item1, root));
						}
						if (flag && Rnd() < 0.08f)
						{
							Vector3 at2 = vector + normalized * 0.95f;
							at2.y = num7 + 0.35f;
							KitAdd("kit_clim", at2, tuple.Item1);
						}
					}
				}
			}
			if (!ruined & flag)
			{
				array2 = array;
				for (int i = 0; i < array2.Length; i++)
				{
					(Vector3, Vector3, float) tuple2 = array2[i];
					Vector3 normalized2 = Vector3.Cross(Vector3.up, tuple2.Item1).normalized;
					SegX("kit_corniche", tuple2.Item2, tuple2.Item1, normalized2, (0f - tuple2.Item3) / 2f - 0.34f, tuple2.Item3 / 2f + 0.34f, num2 - 0.34f, (num3 > 0) ? 0f : num5);
				}
			}
			if (flag && Rnd() < 0.7f)
			{
				Vector3[] array3 = new Vector3[4]
				{
					new Vector3(x - w / 2f, 0f, z - d / 2f),
					new Vector3(x + w / 2f, 0f, z - d / 2f),
					new Vector3(x - w / 2f, 0f, z + d / 2f),
					new Vector3(x + w / 2f, 0f, z + d / 2f)
				};
				for (int i = 0; i < array3.Length; i++)
				{
					Vector3 vector2 = array3[i];
					Vector3 vector3 = new Vector3(x, 0f, z) - vector2;
					Vector3 vector4 = Vector3.back;
					float num10 = -2f;
					Vector3[] array4 = new Vector3[2]
					{
						(vector2.z < z) ? Vector3.back : Vector3.forward,
						(vector2.x < x) ? Vector3.left : Vector3.right
					};
					foreach (Vector3 vector5 in array4)
					{
						float num11 = Vector3.Dot(KitRot(vector5) * kitArm, new Vector3(vector3.x, 0f, vector3.z).normalized);
						if (num11 > num10)
						{
							num10 = num11;
							vector4 = vector5;
						}
					}
					float num12 = ((num3 > 0) ? 0f : num5);
					int num13 = Mathf.Max(1, Mathf.RoundToInt((num + 0.2f) / 3.2f));
					for (int m = 0; m < num13; m++)
					{
						KitAdd("kit_angle", vector2 + vector4 * ((mTuiles != null && (float)m * (num / (float)num13) < H - 0.5f) ? num5 : num12) + Vector3.up * (y0 + (float)m * (num / (float)num13)), vector4, new Vector3(1f, num / (float)num13 / 3.2f, 1f));
					}
				}
			}
			(Vector3, Vector3, float) tuple3 = array[rng.Next(4)];
			Vector3 normalized3 = Vector3.Cross(Vector3.up, tuple3.Item1).normalized;
			float num14 = ((num3 > 0) ? 0f : num5);
			Vector3 vector6 = tuple3.Item2 + normalized3 * (tuple3.Item3 / 2f - 0.35f) + tuple3.Item1 * num14;
			float num15 = num2 - 0.1f;
			KitAdd("kit_descente", new Vector3(vector6.x, y0 + 0.45f, vector6.z), tuple3.Item1, new Vector3(1f, Mathf.Max(0.5f, num15 - y0 - 0.45f), 1f));
			KitAdd("kit_descente_bas", new Vector3(vector6.x, y0, vector6.z), tuple3.Item1);
		}

		private void SegX(string id, Vector3 faceCenter, Vector3 outward, Vector3 along, float u0, float u1, float y, float face)
		{
			float num = u1 - u0;
			if (!(num < 0.2f))
			{
				int num2 = Mathf.Max(1, Mathf.CeilToInt(num / 4f));
				float num3 = num / (float)num2;
				for (int i = 0; i < num2; i++)
				{
					Vector3 at = faceCenter + along * (u0 + num3 * ((float)i + 0.5f)) + outward * face;
					at.y = y;
					KitAdd(id, at, outward, new Vector3(num3 + 0.01f, 1f, 1f));
				}
			}
		}

		public static bool Dense(string id)
		{
			switch (id)
			{
			default:
				return id == "terminal";
			case "harlow":
			case "port":
			case "hopital":
			case "usine":
			case "helix":
			case "supermarche":
			case "aerodrome":
			case "centrale":
			case "gare":
			case "epuration":
			case "decharge":
				return true;
			}
		}

		private void PickCalm()
		{
			float num = -1E+09f;
			Vector3 calmCenter = Vector3.zero;
			for (int i = 0; i < 600; i++)
			{
				float num2 = (Rnd() - 0.5f) * size * 0.7f;
				float num3 = (Rnd() - 0.5f) * size * 0.7f;
				float num4 = HeightAt(num2, num3);
				if (num4 < 3f || num4 > 30f)
				{
					continue;
				}
				float num5 = Temp(num2, num3, num4);
				if (num5 < 0.38f || num5 > 0.66f)
				{
					continue;
				}
				float num6 = 1E+09f;
				foreach (Poi poi in Pois)
				{
					if (Dense(poi.id) || Array.IndexOf(Zones.MilitaryIds, poi.id) >= 0 || poi.id == "lancement")
					{
						num6 = Mathf.Min(num6, new Vector2(poi.position.x - num2, poi.position.z - num3).magnitude - poi.radius);
					}
				}
				if (num6 > num)
				{
					num = num6;
					calmCenter = new Vector3(num2, num4, num3);
				}
			}
			CalmCenter = calmCenter;
			CalmRadius = Mathf.Clamp(num * 0.85f, size * 0.08f, size * 0.15f);
		}

		private IEnumerable<(LootTable, int)> CrateMix(string id)
		{
			if (!Mixes.TryGetValue(id, out var value))
			{
				yield break;
			}
			string[] array = value.Split(',');
			for (int i = 0; i < array.Length; i++)
			{
				string[] array2 = array[i].Split(':');
				if (Enum.TryParse<LootTable>(array2[0], out var result))
				{
					yield return (result, Mathf.RoundToInt((float)int.Parse(array2[1]) * Mathf.Clamp(Area, 1f, 1.5f)));
				}
			}
		}

		// sols construits au-dessus du terrain : ce qu'on pose après se met dessus, pas dedans
		private readonly List<(Vector3 centre, Quaternion rot, float l, float p)> dalles = new List<(Vector3, Quaternion, float, float)>();

		private float SolAt(float x, float z)
		{
			float h = HeightAt(x, z);
			foreach (var d in dalles)
			{
				Vector3 v = Quaternion.Inverse(d.rot) * new Vector3(x - d.centre.x, 0f, z - d.centre.z);
				if (Mathf.Abs(v.x) < d.l / 2f && Mathf.Abs(v.z) < d.p / 2f)
				{
					h = Mathf.Max(h, d.centre.y);
				}
			}
			return h;
		}

		// emprise ajoutée avec les nouvelles règles seulement : elle déplace ce qui est tiré après
		private void Reserver(float x, float z, float l)
		{
			if (monde >= 1)
			{
				footprints.Add(new Rect(x - l / 2f, z - l / 2f, l, l));
			}
		}

		private void TierCrate(Vector3 pos, LootTable t, float yaw, Transform g)
		{
			string id;
			float num;
			switch (t)
			{
			case LootTable.Basique:
				id = "wooden_crate_02";
				num = 0.9f;
				break;
			case LootTable.Outils:
				id = "bh_caisse_outils";
				num = 0.7f;
				break;
			case LootTable.Vivres:
				id = "bh_caisse_vivres";
				num = 0.62f;
				break;
			case LootTable.Medical:
				id = "medical_box";
				num = 0.62f;
				break;
			case LootTable.Militaire:
				id = "wooden_military_crate";
				num = 1.15f;
				break;
			case LootTable.Elite:
				id = "bh_caisse_elite";
				num = 1.1f;
				break;
			case LootTable.Industriel:
				id = "wooden_crate_02";
				num = 0.95f;
				break;
			default:
				id = "cardboard_box_01";
				num = 0.66f;
				break;
			}
			if (!PropLibrary.Has(id))
			{
				id = "wooden_crate_02";
			}
			GameObject gameObject = PropLibrary.Spawn(id, pos, yaw, num, g, collider: true, byHeight: false, Hide);
			if (!(gameObject == null))
			{
				gameObject.name = "Caisse (" + t.ToString() + ")";
				gameObject.AddComponent<LootCrate>().table = t;
				Crates.Add(gameObject.transform);
			}
		}

		private void BuildMonuments()
		{
			PickCalm();
			Safe(Get("nomades"), nomads: true);
			if (!Redessiner("pecheurs"))
				{
					Safe(Get("pecheurs"), nomads: false);
				}
			if (!Redessiner("ranch"))
				{
					Safe(Get("ranch"), nomads: false);
				}
			GasStation(Get("station_n"));
			GasStation(Get("station_s"));
			Supermarket(Get("supermarche"));
			Lighthouse(Get("phare"));
			Dish(Get("antenne"));
			Junkyard(Get("decharge"));
			Dome(Get("dome"));
			if (!Redessiner("aerodrome"))
				{
					Airfield(Get("aerodrome"));
				}
			PowerPlant(Get("centrale"));
			Railyard(Get("gare"));
			Water(Get("epuration"));
			Launch(Get("lancement"));
			Excavator(Get("excavatrice"));
			if (!Redessiner("terminal"))
				{
					Terminal(Get("terminal"));
				}
			Platform(Get("petite_plateforme"));
			Lab(Get("labo"));
		}

		private void MergeStatic(Transform group)
		{
			Dictionary<Material, List<CombineInstance>> dictionary = new Dictionary<Material, List<CombineInstance>>();
			Matrix4x4 worldToLocalMatrix = group.worldToLocalMatrix;
			List<Component> list = new List<Component>();
			MeshFilter[] componentsInChildren = group.GetComponentsInChildren<MeshFilter>(includeInactive: true);
			foreach (MeshFilter meshFilter in componentsInChildren)
			{
				MeshRenderer component = meshFilter.GetComponent<MeshRenderer>();
				Mesh sharedMesh = meshFilter.sharedMesh;
				if (component == null || !component.enabled || sharedMesh == null || !sharedMesh.isReadable)
				{
					continue;
				}
				bool flag = false;
				Transform parent = meshFilter.transform;
				while (parent != null && parent != group)
				{
					if (parent.GetComponent<LootCrate>() != null || parent.GetComponent<CardDoor>() != null || parent.GetComponent<Spin>() != null || parent.GetComponent<LODGroup>() != null || parent.GetComponent<Barricade>() != null || parent.GetComponent<MetroTrain>() != null || parent.GetComponent<TrainCar>() != null || parent.GetComponent<WaterScroll>() != null || parent.GetComponent<ParticleSystem>() != null)
					{
						flag = true;
						break;
					}
					parent = parent.parent;
				}
				if (flag)
				{
					continue;
				}
				Material[] sharedMaterials = component.sharedMaterials;
				for (int j = 0; j < sharedMesh.subMeshCount && j < sharedMaterials.Length; j++)
				{
					if (!(sharedMaterials[j] == null))
					{
						if (!dictionary.TryGetValue(sharedMaterials[j], out var value))
						{
							value = (dictionary[sharedMaterials[j]] = new List<CombineInstance>());
						}
						value.Add(new CombineInstance
						{
							mesh = sharedMesh,
							subMeshIndex = j,
							transform = worldToLocalMatrix * meshFilter.transform.localToWorldMatrix
						});
					}
				}
				list.Add(component);
				list.Add(meshFilter);
			}
			if (list.Count < 8)
			{
				return;
			}
			foreach (KeyValuePair<Material, List<CombineInstance>> item in dictionary)
			{
				Mesh mesh = new Mesh
				{
					name = "Fusion " + item.Key.name,
					indexFormat = IndexFormat.UInt32
				};
				mesh.CombineMeshes(item.Value.ToArray(), mergeSubMeshes: true, useMatrices: true);
				mesh.RecalculateUVDistributionMetrics(); // sans elle, le chargement progressif garde des images trop petites (murs flous de près)
				GameObject gameObject = new GameObject("Fusion (" + item.Key.name + ")");
				gameObject.hideFlags = Hide;
				gameObject.transform.SetParent(group, worldPositionStays: false);
				gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
				gameObject.AddComponent<MeshRenderer>().sharedMaterial = item.Key;
			}
			foreach (Component item2 in list)
			{
				if (Application.isPlaying)
				{
					UnityEngine.Object.Destroy(item2);
				}
				else
				{
					UnityEngine.Object.DestroyImmediate(item2);
				}
			}
		}

		private void MergeAll()
		{
			HashSet<string> hashSet = new HashSet<string>();
			foreach (Poi poi in Pois)
			{
				hashSet.Add(poi.displayName);
			}
			hashSet.Add("Tunnels");
			foreach (Transform item in _root)
			{
				if (hashSet.Contains(item.name))
				{
					MergeStatic(item);
				}
			}
		}

		private Vector3 At(Poi p, float lx, float lz)
		{
			float x = p.position.x + lx;
			float z = p.position.z + lz;
			return new Vector3(x, HeightAt(x, z), z);
		}

		private void Safe(Poi p, bool nomads)
		{
			if (p == null)
			{
				return;
			}
			Transform g = Group(p.displayName);
			bool flag = p.id == "pecheurs";
			if (nomads)
			{
				for (int i = 0; i < 16; i++)
				{
					float num = (float)i * 22.5f;
					if (i % 8 != 0)
					{
						Vector3 vector = At(p, Mathf.Sin(num * (MathF.PI / 180f)) * p.radius * 0.9f, Mathf.Cos(num * (MathF.PI / 180f)) * p.radius * 0.9f);
						Box("Conteneur", vector + Vector3.up * 1.2f, new Vector3(6.2f, 2.6f, 2.5f), mContainers[rng.Next(3)], g, num + 90f);
						footprints.Add(new Rect(vector.x - 3f, vector.z - 3f, 6f, 6f));
					}
				}
				for (int j = 0; j < 5; j++)
				{
					TryPlace(p, 4.6f, 3.6f, (float num14, float num15) =>
					{
						footprints.Add(new Rect(num14 - 2.3f, num15 - 1.8f, 4.6f, 3.6f));
						Tent(num14, num15, g);
					}, 40, p.radius * 0.7f);
				}
				Fixtures.Add(new Fixture
				{
					kind = "roue",
					pos = At(p, 0f, -3f),
					yaw = 0f
				});
				Fixtures.Add(new Fixture
				{
					kind = "table_cartes",
					pos = At(p, -4f, 5f),
					yaw = 30f
				});
				Fixtures.Add(new Fixture
				{
					kind = "comptoir",
					pos = At(p, 6f, 4f),
					yaw = 200f
				});
			}
			else if (flag)
			{
				for (int num2 = 0; num2 < 4; num2++)
				{
					TryPlace(p, 7f, 6f, (float x2, float z2) =>
					{
						Hollow("Cabane de pêcheur", x2, z2, 6f, 5f, 3.2f, mPlanks, mRoof, Usage.Maison, g);
					}, 40, p.radius * 0.7f);
				}
				float x = 1f;
				float z = 0f;
				float num3 = 1E+09f;
				for (int num4 = 0; num4 < 16; num4++)
				{
					float num5 = Mathf.Cos((float)num4 * 0.3927f);
					float num6 = Mathf.Sin((float)num4 * 0.3927f);
					float num7 = HeightAt(p.position.x + num5 * 45f, p.position.z + num6 * 45f);
					if (num7 < num3)
					{
						num3 = num7;
						x = num5;
						z = num6;
					}
				}
				Vector3 vector2 = new Vector3(x, 0f, z);
				Box("Ponton", new Vector3(p.position.x, 1.1f, p.position.z) + vector2 * 36f, new Vector3(3f, 0.4f, 32f), mPlanks, g, Quaternion.LookRotation(vector2).eulerAngles.y);
				for (int num8 = 0; num8 < 2; num8++)
				{
					Vector3 c = new Vector3(p.position.x, 0.2f, p.position.z) + vector2 * (30f + (float)num8 * 10f) + Quaternion.Euler(0f, 90f, 0f) * vector2 * 4f;
					Box("Barque", c, new Vector3(1.6f, 0.7f, 4.8f), (mHull != null) ? mHull : mPlanks, g, Quaternion.LookRotation(vector2).eulerAngles.y + 8f, col: false);
				}
				Fixtures.Add(new Fixture
				{
					kind = "comptoir",
					pos = At(p, 0f, 0f),
					yaw = 0f
				});
			}
			else
			{
				TryPlace(p, 18f, 12f, (float x2, float z2) =>
				{
					Hollow("Grande grange", x2, z2, 17f, 11f, 7.5f, mPlanks, mRoof, Usage.Entrepot, g);
				}, 60, p.radius * 0.6f);
				TryPlace(p, 11f, 9f, (float x2, float z2) =>
				{
					Hollow("Maison du ranch", x2, z2, 10f, 8f, 6f, mPlaster, mRoof, Usage.Maison, g);
				}, 60, p.radius * 0.7f);
				for (int num9 = 0; num9 < 14; num9++)
				{
					float num10 = (float)num9 * 360f / 14f;
					if (num9 % 7 != 0)
					{
						Vector3 vector3 = At(p, Mathf.Sin(num10 * (MathF.PI / 180f)) * p.radius, Mathf.Cos(num10 * (MathF.PI / 180f)) * p.radius);
						Cloture(vector3.x, vector3.z, num10, p.radius * 0.46f, 0.55f, 1f, g);
					}
				}
				for (int num11 = 0; num11 < 6; num11++)
				{
					TryPlace(p, 1.6f, 1.6f, (float x2, float z2) =>
					{
						Solid("Botte de foin", new Vector3(x2, HeightAt(x2, z2) + 0.6f, z2), new Vector3(1.4f, 1.2f, 1.4f), (mTent != null) ? mTent : mPlanks, null, 2f, 2f, collider: true, g);
					}, 30, p.radius * 0.8f);
				}
				Fixtures.Add(new Fixture
				{
					kind = "comptoir",
					pos = At(p, 0f, 3f),
					yaw = 180f
				});
			}
			Fixtures.Add(new Fixture
			{
				kind = "recycleur",
				pos = At(p, -6f, -2f),
				yaw = 90f
			});
			footprints.Add(new Rect(p.position.x - 9f, p.position.z - 7f, 18f, 14f));
			float[] array = new float[3] { 0f, 120f, 240f };
			foreach (float num13 in array)
			{
				Vector3 pos = At(p, Mathf.Sin(num13 * (MathF.PI / 180f)) * p.radius * 0.6f, Mathf.Cos(num13 * (MathF.PI / 180f)) * p.radius * 0.6f);
				SoldierPosts.Add(new Post
				{
					pos = pos,
					yaw = num13,
					hostile = false,
					zone = p.id
				});
			}
			Floodlight(At(p, 3f, -8f), 0f, g);
		}

		private void GasStation(Poi p)
		{
			if (p != null)
			{
				Transform transform = Group(p.displayName);
				Vector3 vector = At(p, 0f, 0f);
				float num = Rnd() * 360f;
				Quaternion quaternion = Quaternion.Euler(0f, num, 0f);
				Vector3[] array = new Vector3[4]
				{
					new Vector3(-5f, 0f, -3f),
					new Vector3(5f, 0f, -3f),
					new Vector3(-5f, 0f, 3f),
					new Vector3(5f, 0f, 3f)
				};
				foreach (Vector3 vector2 in array)
				{
					Box("Pilier", vector + quaternion * vector2 + Vector3.up * 2.4f, new Vector3(0.4f, 4.8f, 0.4f), mConcrete, transform, num);
				}
				Box("Auvent", vector + Vector3.up * 5f, new Vector3(13f, 0.5f, 9f), mMetal, transform, num);
				Box("Bandeau", vector + Vector3.up * 5f + quaternion * new Vector3(0f, 0f, -4.6f), new Vector3(13f, 0.7f, 0.1f), mRed, transform, num, col: false);
				float[] array2 = new float[2] { -2.5f, 2.5f };
				foreach (float x in array2)
				{
					Box("Pompe", vector + quaternion * new Vector3(x, 0.8f, 0f), new Vector3(0.8f, 1.6f, 0.5f), mRed, transform, num);
				}
				Box("Îlot", vector + quaternion * new Vector3(0f, 0.1f, 0f), new Vector3(7f, 0.25f, 1.4f), mConcrete, transform, num);
				if (Reel)
				{
					PompesReelles(vector, quaternion, transform);
				}
				footprints.Add(new Rect(vector.x - 8f, vector.z - 8f, 16f, 16f));
				Vector3 vector3 = vector + quaternion * new Vector3(0f, 0f, 11f);
				Hollow("Boutique", vector3.x, vector3.z, 12f, 8f, 3.5f, mPlaster, mRoof, Usage.Maison, transform);
				Fixtures.Add(new Fixture
				{
					kind = "recycleur",
					pos = At(p, 0f, 0f) + quaternion * new Vector3(8.5f, 0f, -1f),
					yaw = num + 90f
				});
			}
		}

		private void Supermarket(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform g = Group(p.displayName);
			TryPlace(p, 27f, 19f, (float x, float z) =>
			{
				Hollow("Supermarché", x, z, 26f, 18f, 5.5f, mPlaster, mRoof, Usage.Maison, g);
			}, 60, p.radius * 0.35f);
			TryPlace(p, 2.4f, 2f, (float x, float z) =>
			{
				footprints.Add(new Rect(x - 1.2f, z - 1f, 2.4f, 2f));
				Fixtures.Add(new Fixture
				{
					kind = "recycleur",
					pos = new Vector3(x, HeightAt(x, z), z),
					yaw = Rnd() * 360f
				});
			}, 40, p.radius * 0.8f);
			for (int num = 0; num < 8; num++)
			{
				TryPlace(p, 2.5f, 1.2f, (float x, float z) =>
				{
					Box("Chariot", new Vector3(x, HeightAt(x, z) + 0.5f, z), new Vector3(0.6f, 1f, 1f), mMetal, g, Rnd() * 360f);
				}, 20, p.radius);
			}
		}

		private void Lighthouse(Poi p)
		{
			if (p != null)
			{
				Transform g = Group(p.displayName);
				Vector3 vector = At(p, 0f, 0f);
				Material material = new Material(mPlaster)
				{
					name = "Phare (blanc)"
				};
				material.SetColor("_BaseColor", new Color(0.92f, 0.92f, 0.9f));
				Tower("Phare", vector.x, vector.z, 2.6f, 24f, material, g);
				Tower("Bande rouge", vector.x, vector.z, 2.65f, 4f, mRed, g);
				Transform transform = g.Find("Bande rouge");
				if (transform != null)
				{
					transform.position = new Vector3(vector.x, vector.y + 14f, vector.z);
				}
				Box("Lanterne", vector + Vector3.up * 25.5f, new Vector3(3.6f, 3f, 3.6f), mBunker, g);
				Box("Toit de la lanterne", vector + Vector3.up * 27.3f, new Vector3(4.4f, 0.4f, 4.4f), mRed, g);
				GameObject gameObject = new GameObject("Feu du phare");
				gameObject.hideFlags = Hide;
				gameObject.transform.SetParent(g, worldPositionStays: false);
				gameObject.transform.position = vector + Vector3.up * 25.5f;
				Lights.Spot(gameObject, new Color(1f, 0.95f, 0.8f), 0f, 300f, 25f, 10f, shadows: false);
				gameObject.AddComponent<NightLight>().nightIntensity = 400000f;
				gameObject.AddComponent<Spin>().speed = 30f;
				for (int i = 0; i < 10; i++)
				{
					float num = (float)i * 42f;
					Vector3 vector2 = Quaternion.Euler(0f, num, 0f) * Vector3.forward * 3.6f;
					Box("Marche", vector + vector2 + Vector3.up * (1.2f + (float)i * 2.35f), new Vector3(2.2f, 0.25f, 1.3f), mMetal, g, num + 90f, col: true, 0f, -12f);
				}
				Box("Balcon", vector + Vector3.up * 24.1f, new Vector3(6.5f, 0.3f, 6.5f), mMetal, g);
				TryPlace(p, 7f, 6f, (float x, float z) =>
				{
					Hollow("Maison du gardien", x, z, 7f, 6f, 3.4f, mPlaster, mRoof, Usage.Maison, g);
				}, 40, p.radius * 0.8f);
				footprints.Add(new Rect(vector.x - 5f, vector.z - 5f, 10f, 10f));
				if (Reel)
				{
					Phare(vector, g);
				}
				TierCrate(vector + Vector3.up * 24.27f + Vector3.right * 2.6f, LootTable.Outils, 90f, g);
			}
		}

		private void Dish(Poi p)
		{
			if (p != null)
			{
				Transform g = Group(p.displayName);
				Vector3 vector = At(p, 0f, 0f);
				Box("Socle", vector + Vector3.up * 2f, new Vector3(5f, 4f, 5f), mConcrete, g);
				GameObject gameObject = new GameObject("Parabole");
				gameObject.hideFlags = Hide;
				gameObject.transform.SetParent(g, worldPositionStays: false);
				gameObject.transform.position = vector + Vector3.up * 9f;
				gameObject.transform.rotation = Quaternion.Euler(-50f, Rnd() * 360f, 0f);
				gameObject.AddComponent<MeshFilter>().sharedMesh = (Reel ? Parabole() : MeshFactory.Cylinder(9f, 0.6f));
				gameObject.AddComponent<MeshRenderer>().sharedMaterials = (Reel ? new Material[2] { mPeintBlanc, mTole } : new Material[1] { mPlaster });
				gameObject.AddComponent<MeshCollider>();
				Box("Mât", vector + Vector3.up * 6f, new Vector3(1f, 6f, 1f), mMetal, g);
				if (Reel)
				{
					Cacher(g, "Mât");
					PiedParabole(vector, gameObject.transform.rotation, g);
				}
				TryPlace(p, 8f, 6f, (float x, float z) =>
				{
					Hollow("Poste de contrôle", x, z, 8f, 6f, 3.4f, mConcrete, mRoof, Usage.Bureau, g);
				}, 40, p.radius * 0.8f);
				footprints.Add(new Rect(vector.x - 9f, vector.z - 9f, 18f, 18f));
			}
		}

		private void Junkyard(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform g = Group(p.displayName);
			Material rust = new Material(mMetal)
			{
				name = "Ferraille"
			};
			rust.SetColor("_BaseColor", new Color(0.45f, 0.3f, 0.22f));
			for (int i = 0; i < 18; i++)
			{
				TryPlace(p, 4f, 4f, (float x, float z) =>
				{
					float num = HeightAt(x, z);
					int tas = i;
					if (Reel && monde >= 2)
					{
						if (tas % 5 < 3)
						{
							PileDAutos(new Vector3(x, num, z), Rnd() * 360f, tas, g);
						}
						else
						{
							TasFerraille(new Vector3(x, num, z), tas + 20, g);
						}
					}
					for (int j = 0; j < 3 && !(Reel && monde >= 2); j++)
					{
						Box("Tas de ferraille", new Vector3(x + Rnd() - 0.5f, num + 0.4f + (float)j * 0.6f, z + Rnd() - 0.5f), new Vector3(2.4f - (float)j * 0.6f, 0.9f, 1.8f - (float)j * 0.4f), (j % 2 == 0) ? rust : mContainers[rng.Next(3)], g, Rnd() * 360f, col: true, (Rnd() - 0.5f) * 20f, (Rnd() - 0.5f) * 20f);
					}
					footprints.Add(new Rect(x - 2f, z - 2f, 4f, 4f));
				}, 20, p.radius);
			}
			TryPlace(p, 3f, 3f, (float x, float z) =>
			{
				Box("Grue (mât)", new Vector3(x, HeightAt(x, z) + 7f, z), new Vector3(1f, 14f, 1f), mRail, g);
				Reserver(x, z, 2.4f);
				Box("Grue (flèche)", new Vector3(x + 6f, HeightAt(x, z) + 13.5f, z), new Vector3(13f, 0.7f, 0.7f), mRail, g);
			}, 30, p.radius * 0.6f);
			TryPlace(p, 2.4f, 2f, (float x, float z) =>
			{
				footprints.Add(new Rect(x - 1.2f, z - 1f, 2.4f, 2f));
				Fixtures.Add(new Fixture
				{
					kind = "recycleur",
					pos = new Vector3(x, HeightAt(x, z), z),
					yaw = Rnd() * 360f
				});
			}, 40, p.radius * 0.6f);
		}

		private void Dome(Poi p)
		{
			if (p != null)
			{
				Transform transform = Group(p.displayName);
				Vector3 vector = At(p, 0f, 0f);
				float[] array = new float[5] { 0f, 72f, 144f, 216f, 288f };
				foreach (float y in array)
				{
					Vector3 vector2 = Quaternion.Euler(0f, y, 0f) * Vector3.forward * 7.7f;
					Box("Pied", vector + vector2 + Vector3.up * 14f / 2f, new Vector3(0.9f, 14f, 0.9f), mRail, transform);
				}
				GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
				gameObject.hideFlags = Hide;
				gameObject.name = "Dôme";
				gameObject.transform.SetParent(transform, worldPositionStays: false);
				gameObject.transform.position = vector + Vector3.up * 20.6f;
				gameObject.transform.localScale = new Vector3(22f, 15.4f, 22f);
				gameObject.GetComponent<MeshRenderer>().sharedMaterial = mSilo;
				Box("Plateforme sommitale", vector + Vector3.up * 28.4f, new Vector3(5f, 0.3f, 5f), mMetal, transform);
				for (int j = 0; j < 16; j++)
				{
					float num = (float)j * 30f;
					Vector3 vector3 = Quaternion.Euler(0f, num, 0f) * Vector3.forward * 12.6f;
					Box("Marche", vector + vector3 + Vector3.up * (1f + (float)j * 1.76875f), new Vector3(2.4f, 0.25f, 3.6f), mMetal, transform, num + 90f, col: true, 0f, -25f);
					if (Reel && monde >= 2)
					{
						// un montant sous chaque marche : l'escalier ne flotte plus
						float haut = 1f + (float)j * 1.76875f;
						Vector3 pied = vector + Quaternion.Euler(0f, num, 0f) * Vector3.forward * 13.9f;
						float bas = HeightAt(pied.x, pied.z) - 0.4f;
						Box("Montant", new Vector3(pied.x, (bas + vector.y + haut) * 0.5f, pied.z), new Vector3(0.18f, vector.y + haut - bas, 0.18f), mRail, transform, num, col: false);
					}
				}
				TierCrate(vector + Vector3.up * 28.55f, LootTable.Militaire, 0f, transform);
				footprints.Add(new Rect(vector.x - 11f - 3f, vector.z - 11f - 3f, 28f, 28f));
			}
		}

		private void Airfield(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform transform = Group(p.displayName);
			Vector3 vector = At(p, 0f, 0f);
			float num = Rnd() * 180f;
			Quaternion quaternion = Quaternion.Euler(0f, num, 0f);
			Material material = new Material(mConcrete)
			{
				name = "Piste"
			};
			material.SetColor("_BaseColor", new Color(0.32f, 0.32f, 0.33f));
			Box("Piste", vector + Vector3.up * 0.05f + quaternion * new Vector3(0f, 0f, -16f), new Vector3(18f, 0.3f, 120f), material, transform, num);
			for (int i = 0; i < 10; i++)
			{
				Box("Marquage", vector + Vector3.up * 0.22f + quaternion * new Vector3(0f, 0f, -70f + (float)i * 12f), new Vector3(0.8f, 0.02f, 5f), mPlaster, transform, num, col: false);
			}
			footprints.Add(new Rect(vector.x - 62f, vector.z - 62f, 124f, 124f));
			for (int j = 0; j < 2; j++)
			{
				Vector3 vector2 = vector + quaternion * new Vector3(20f, 0f, -5f + (float)j * 28f);
				Hollow("Hangar", vector2.x, vector2.z, 22f, 16f, 8f, mMetal, mRoof, Usage.Entrepot, transform);
			}
			Vector3 vector3 = vector + quaternion * new Vector3(-20f, 0f, 25f);
			Tower("Tour de contrôle", vector3.x, vector3.z, 2.4f, 14f, mConcrete, transform);
			Box("Vigie", new Vector3(vector3.x, HeightAt(vector3.x, vector3.z) + 15f, vector3.z), new Vector3(6f, 3f, 6f), mBunker, transform);
			if (PropLibrary.Has("bh_avion"))
			{
				GameObject gameObject = PropLibrary.SpawnNative("bh_avion", vector + quaternion * new Vector3(-6f, 0f, -40f), num + 20f, transform, collider: true, Hide);
				if (gameObject != null)
				{
					gameObject.transform.rotation = Quaternion.Euler(4f, num + 20f, 6f);
					Poser(gameObject, 0.35f);
				}
			}
			Room(vector + quaternion * new Vector3(-20f, 0f, 5f), 7f, 5f, 3.2f, num + 90f, mBunker, transform, 1, "salle_verte", 2);
		}

		// repose un objet incliné sur le terrain, un peu enfoncé
		private void Poser(GameObject go, float enfonce)
		{
			float ecart = float.MaxValue;
			foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>())
			{
				if (mf.sharedMesh == null || !mf.sharedMesh.isReadable)
				{
					continue;
				}
				Vector3[] vs = mf.sharedMesh.vertices;
				for (int i = 0; i < vs.Length; i += Mathf.Max(1, vs.Length / 3000))
				{
					Vector3 v = mf.transform.TransformPoint(vs[i]);
					ecart = Mathf.Min(ecart, v.y - HeightAt(v.x, v.z));
				}
			}
			if (ecart < float.MaxValue)
			{
				go.transform.position += Vector3.down * (ecart + enfonce);
			}
		}

		private void PowerPlant(Poi p)
		{
			if (p != null)
			{
				Transform transform = Group(p.displayName);
				Vector3 vector = At(p, 0f, 0f);
				float num = Rnd() * 360f;
				Quaternion quaternion = Quaternion.Euler(0f, num, 0f);
				float[] array = new float[2] { -18f, 18f };
				foreach (float x in array)
				{
					Vector3 vector2 = vector + quaternion * new Vector3(x, 0f, 18f);
					Tower("Tour de refroidissement", vector2.x, vector2.z, 9f, 26f, mConcrete, transform);
				}
				Vector3 vector3 = vector + quaternion * new Vector3(0f, 0f, -8f);
				Hollow("Salle des turbines", vector3.x, vector3.z, 30f, 15f, 10f, mBrick, mRoof, Usage.Entrepot, transform);
				Vector3 vector4 = vector + quaternion * new Vector3(14f, 0f, -24f);
				Tower("Cheminée", vector4.x, vector4.z, 1.6f, 34f, mBunker, transform);
				for (int j = 0; j < 4; j++)
				{
					Box("Conduite", vector + quaternion * new Vector3(-12f + (float)j * 8f, 3f, 6f), new Vector3(1.2f, 1.2f, 14f), mRail, transform, num);
				}
				Room(vector + quaternion * new Vector3(-22f, 0f, -8f), 6f, 5f, 3.2f, num + 90f, mBunker, transform, 2, "salle_bleue", 2);
			}
		}

		private void Railyard(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform transform = Group(p.displayName);
			Vector3 vector = At(p, 0f, 0f);
			float num = Rnd() * 180f;
			Quaternion quaternion = Quaternion.Euler(0f, num, 0f);
			for (int i = 0; i < 5; i++)
			{
				float[] array = new float[2] { -0.72f, 0.72f };
				foreach (float num2 in array)
				{
					Box("Rail", vector + quaternion * new Vector3(-16f + (float)i * 7f + num2, 0.12f, 0f), new Vector3(0.12f, 0.15f, 96f), mMetal, transform, num, col: false);
				}
				for (int k = 0; k < 3; k++)
				{
					if (rng.Next(3) > 0)
					{
						Box("Wagon", vector + quaternion * new Vector3(-16f + (float)i * 7f, 2.1f, -36f + (float)k * 30f + Rnd() * 6f), new Vector3(3f, 3.3f, 12f), mContainers[rng.Next(3)], transform, num);
					}
				}
			}
			footprints.Add(new Rect(vector.x - 50f, vector.z - 50f, 100f, 100f));
			Vector3 vector2 = vector + quaternion * new Vector3(26f, 0f, 0f);
			Hollow("Bâtiment de la gare", vector2.x, vector2.z, 10f, 20f, 6f, mBrick, mRoof, Usage.Bureau, transform);
			Room(vector + quaternion * new Vector3(26f, 0f, 26f), 6f, 5f, 3.2f, num - 90f, mBunker, transform, 1, "salle_verte", 2);
		}

		private void Water(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform g = Group(p.displayName);
			Material w = new Material(mBunker)
			{
				name = "Eau des bassins"
			};
			w.SetColor("_BaseColor", new Color(0.12f, 0.16f, 0.12f));
			w.SetFloat("_Smoothness", 0.92f);
			for (int i = 0; i < 4; i++)
			{
				TryPlace(p, 15f, 15f, (float x, float z) =>
				{
					Tower("Bassin", x, z, 7f, 1.6f, mConcrete, g);
					Solid("Eau", new Vector3(x, HeightAt(x, z) + 1.55f, z), new Vector3(12.5f, 0.05f, 12.5f), w, w, 1f, 1f, collider: false, g);
				}, 40, p.radius * 0.8f);
			}
			TryPlace(p, 13f, 9f, (float x, float z) =>
			{
				Hollow("Bâtiment technique", x, z, 12f, 8f, 5f, mConcrete, mRoof, Usage.Atelier, g);
			}, 60, p.radius * 0.6f);
			TryPlace(p, 7f, 6f, (float x, float z) =>
			{
				Room(new Vector3(x, HeightAt(x, z), z), 6f, 5f, 3.2f, Rnd() * 360f, mBunker, g, 1, "salle_verte", 2);
			}, 60, p.radius * 0.7f);
		}

		private void Launch(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform g = Group(p.displayName);
			Vector3 vector = At(p, 0f, 0f);
			float num = Rnd() * 360f;
			Quaternion quaternion = Quaternion.Euler(0f, num, 0f);
			Fence(p, p.radius * 0.95f, 4f, 0.5f, mBunker, g, num, num + 180f);
			Vector3 vector2 = vector + quaternion * new Vector3(0f, 0f, 22f);
			Box("Aire de lancement", vector2 + Vector3.up * -0.2f, new Vector3(22f, 1.6f, 22f), mConcrete, g, num);
			dalles.Add((vector2 + Vector3.up * 0.6f, quaternion, 22f, 22f));
			Reserver(vector2.x, vector2.z, 24f);
			Box("Tour de lancement", vector2 + quaternion * new Vector3(6f, 25f, 0f), new Vector3(3f, 50f, 3f), mRail, g, num).GetComponent<MeshRenderer>().enabled = !(Reel && monde >= 2);
			GameObject gameObject = new GameObject("Fusée");
			gameObject.hideFlags = Hide;
			gameObject.transform.SetParent(g, worldPositionStays: false);
			gameObject.transform.position = vector2 + Vector3.up * 0.6f;
			if (Reel && monde >= 2)
			{
				Fusee(gameObject.transform.position, num, g);
			}
			else
			{
				gameObject.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Cylinder(2f, 38f);
				gameObject.AddComponent<MeshRenderer>().sharedMaterial = mPlaster;
			}
			CapsuleCollider capsuleCollider = gameObject.AddComponent<CapsuleCollider>();
			capsuleCollider.radius = 2f;
			capsuleCollider.height = 38f;
			capsuleCollider.center = Vector3.up * 19f;
			Vector3 vector3 = vector + quaternion * new Vector3(0f, 0f, -22f);
			Hollow("Hall d'assemblage", vector3.x, vector3.z, 32f, 18f, 14f, mMetal, mRoof, Usage.Entrepot, g);
			Room(vector + quaternion * new Vector3(-24f, 0f, 0f), 9f, 7f, 3.6f, num + 90f, mBunker, g, 2, "salle_bleue", 2);
			Room(vector + quaternion * new Vector3(24f, 0f, 0f), 7f, 5f, 3.4f, num - 90f, mBunker, g, 3, "salle_rouge", 3);
			float[] array = new float[2] { 45f, 225f };
			foreach (float num2 in array)
			{
				Vector3 vector4 = quaternion * (Quaternion.Euler(0f, num2, 0f) * Vector3.forward * (p.radius * 0.75f));
				Watchtower(vector.x + vector4.x, vector.z + vector4.z, num + num2 + 180f, g, hostile: true, p.id);
			}
			for (int j = 0; j < 5; j++)
			{
				Vector3 pos = vector + quaternion * new Vector3(-14f + (float)j * 7f, 0f, 4f);
				pos.y = HeightAt(pos.x, pos.z);
				SoldierPosts.Add(new Post
				{
					pos = pos,
					yaw = num + Rnd() * 360f,
					hostile = true,
					zone = p.id
				});
			}
			Vector3 pos2 = vector + quaternion * new Vector3(20f, 0f, -3f);
			pos2.y = HeightAt(pos2.x, pos2.z);
			SoldierPosts.Add(new Post
			{
				pos = pos2,
				yaw = num + 180f,
				hostile = true,
				zone = p.id,
				heavy = true
			});
			for (int k = 0; k < 3; k++)
			{
				TryPlace(p, 2.4f, 2.4f, (float x, float z) =>
				{
					Sandbags(x, z, Rnd() * 360f, g);
				}, 40, p.radius * 0.6f);
			}
		}

		private void Excavator(Poi p)
		{
			if (p != null)
			{
				Transform transform = Group(p.displayName);
				Vector3 vector = At(p, 0f, 0f);
				float num = Rnd() * 360f;
				Quaternion quaternion = Quaternion.Euler(0f, num, 0f);
				Material m = new Material(mRail)
				{
					name = "Excavatrice (jaune)"
				};
				float[] array = new float[2] { -6f, 6f };
				foreach (float x in array)
				{
					Box("Chenille", vector + quaternion * new Vector3(x, 1.5f, 0f), new Vector3(4f, 3f, 18f), mBunker, transform, num);
				}
				Box("Corps", vector + quaternion * new Vector3(0f, 8f, 0f), new Vector3(16f, 10f, 14f), m, transform, num);
				Box("Cabine", vector + quaternion * new Vector3(4f, 14.5f, -5f), new Vector3(5f, 3f, 4f), mBunker, transform, num);
				Box("Flèche", vector + quaternion * new Vector3(0f, 16f, 22f), new Vector3(3f, 3f, 34f), m, transform, num, col: true, -25f);
				GameObject gameObject = new GameObject("Roue-pelle");
				gameObject.hideFlags = Hide;
				gameObject.transform.SetParent(transform, worldPositionStays: false);
				gameObject.transform.position = vector + quaternion * new Vector3(0f, 24f, 38f);
				gameObject.transform.rotation = quaternion * Quaternion.Euler(0f, 0f, 90f);
				gameObject.AddComponent<MeshFilter>().sharedMesh = Reel ? RouePelle() : MeshFactory.Cylinder(9f, 2.5f);
				gameObject.AddComponent<MeshRenderer>().sharedMaterials = (Reel ? new Material[2] { mPeintJaune, mTole } : new Material[1] { mRail });
				if (Reel)
				{
					MachineExcavatrice(vector, quaternion, transform);
				}
				gameObject.AddComponent<Spin>().speed = 6f;
				gameObject.GetComponent<Spin>().axis = Vector3.up;
				footprints.Add(new Rect(vector.x - 25f, vector.z - 25f, 50f, 50f));
				Fixtures.Add(new Fixture
				{
					kind = "excavatrice",
					pos = vector + quaternion * new Vector3(-11f, 0f, -8f),
					yaw = num + 90f
				});
				Box("Escalier", vector + quaternion * new Vector3(-10f, 6.5f, 4f), new Vector3(2f, 0.3f, 16f), mMetal, transform, num, col: true, -32f);
			}
		}

		private void Lab(Poi p)
		{
			if (p != null)
			{
				Transform transform = Group(p.displayName);
				Vector3 vector = new Vector3(p.position.x, 0f, p.position.z);
				Vector2[] array = new Vector2[4]
				{
					new Vector2(-3f, -3f),
					new Vector2(3f, -3f),
					new Vector2(-3f, 3f),
					new Vector2(3f, 3f)
				};
				for (int i = 0; i < array.Length; i++)
				{
					Vector2 vector2 = array[i];
					GameObject gameObject = new GameObject("Flotteur");
					gameObject.hideFlags = Hide;
					gameObject.transform.SetParent(transform, worldPositionStays: false);
					gameObject.transform.position = new Vector3(vector.x + vector2.x, -1.2f, vector.z + vector2.y);
					gameObject.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Cylinder(1f, 2.2f);
					gameObject.AddComponent<MeshRenderer>().sharedMaterial = Reel ? mPeintJaune : mRed;
				}
				Vector4[] array2 = new Vector4[4]
				{
					new Vector4(0f, 5.5f, 13f, 2f),
					new Vector4(0f, -5.5f, 13f, 2f),
					new Vector4(5.5f, 0f, 2f, 9f),
					new Vector4(-5.5f, 0f, 2f, 9f)
				};
				for (int i = 0; i < array2.Length; i++)
				{
					Vector4 vector3 = array2[i];
					Box("Plateforme de la bouée", vector + new Vector3(vector3.x, 1.15f, vector3.y), new Vector3(vector3.z, 0.3f, vector3.w), mMetal, transform);
				}
				Vector3 vector4 = new Vector3(vector.x, -27f, vector.z);
				GameObject gameObject2 = new GameObject("Feu de la bouée");
				gameObject2.hideFlags = Hide;
				gameObject2.transform.SetParent(transform, worldPositionStays: false);
				gameObject2.transform.position = vector + Vector3.up * 5f;
				Lights.Point(gameObject2, new Color(1f, 0.3f, 0.2f), 3000f, 25f, shadows: false).gameObject.AddComponent<Blink>();
				Material material = new Material(mBunker)
				{
					name = "Parois du laboratoire"
				};
				material.SetColor("_BaseColor", new Color(0.62f, 0.66f, 0.68f));
				Box("Hall (sol)", vector4 + Vector3.down * 0.25f, new Vector3(22f, 0.5f, 16f), material, transform);
				array2 = new Vector4[4]
				{
					new Vector4(0f, 6.25f, 22f, 3.5f),
					new Vector4(0f, -6.25f, 22f, 3.5f),
					new Vector4(7.25f, 0f, 7.5f, 9f),
					new Vector4(-7.25f, 0f, 7.5f, 9f)
				};
				for (int i = 0; i < array2.Length; i++)
				{
					Vector4 vector5 = array2[i];
					Box("Hall (plafond)", vector4 + new Vector3(vector5.x, 4.75f, vector5.y), new Vector3(vector5.z, 0.5f, vector5.w), material, transform);
				}
				Stairwell(new Vector3(vector.x, 1.3f, vector.z), vector4.y, Vector3.forward, land: true, transform, material, mMetal, vector4.y + 4.5f);
				Vector3 vector6 = new Vector3(vector.x + 14f, HeightAt(vector.x + 14f, vector.z), vector.z);
				Box("Sas sous-marin", vector6 + Vector3.up * 1f, new Vector3(3f, 2f, 3f), mBunker, transform).AddComponent<Lift>().Set(vector4 + new Vector3(8f, 0.9f, 2f), "Entrer dans le laboratoire (sas)");
				GameObject gameObject3 = new GameObject("Balise du sas");
				gameObject3.hideFlags = Hide;
				gameObject3.transform.SetParent(transform, worldPositionStays: false);
				gameObject3.transform.position = vector6 + Vector3.up * 2.4f;
				Lights.Point(gameObject3, new Color(0.3f, 1f, 0.6f), 2000f, 12f, shadows: false).gameObject.AddComponent<Blink>();
				Box("Sas vers la mer", vector4 + new Vector3(10.4f, 1.4f, 2f), new Vector3(0.4f, 2.8f, 2.4f), mBunker, transform).AddComponent<Lift>().Set(vector6 + new Vector3(-2.5f, 1.2f, 0f), "Sortir par le sas (plongée)");
				array2 = new Vector4[3]
				{
					new Vector4(0f, -8f, 22f, 0.5f),
					new Vector4(-11f, 0f, 0.5f, 16f),
					new Vector4(11f, 0f, 0.5f, 16f)
				};
				for (int i = 0; i < array2.Length; i++)
				{
					Vector4 vector7 = array2[i];
					Box("Hall (paroi)", vector4 + new Vector3(vector7.x, 2.25f, vector7.y), new Vector3(vector7.z, 4.5f, vector7.w), material, transform);
				}
				float[] array3 = new float[2] { -7f, 7f };
				foreach (float x in array3)
				{
					Box("Hall (paroi)", vector4 + new Vector3(x, 2.25f, 8f), new Vector3(8f, 4.5f, 0.5f), material, transform);
				}
				Box("Couloir (sol)", vector4 + new Vector3(0f, -0.25f, 15f), new Vector3(6f, 0.5f, 14f), material, transform);
				Box("Couloir (plafond)", vector4 + new Vector3(0f, 3.75f, 15f), new Vector3(6f, 0.5f, 14f), material, transform);
				array3 = new float[2] { -3f, 3f };
				foreach (float x2 in array3)
				{
					Box("Couloir (paroi)", vector4 + new Vector3(x2, 1.75f, 15f), new Vector3(0.5f, 3.5f, 14f), material, transform);
				}
				Room(vector4 + new Vector3(0f, 0f, 26f), 8f, 7f, 3.4f, 0f, material, transform, 2, "salle_bleue", 3);
				Room(vector4 + new Vector3(-8f, 0f, 3f), 6f, 5f, 3.2f, -90f, material, transform, 3, "salle_rouge", 3);
				for (int j = 0; j < 4; j++)
				{
					GameObject gameObject4 = new GameObject("Néon");
					gameObject4.hideFlags = Hide;
					gameObject4.transform.SetParent(transform, worldPositionStays: false);
					gameObject4.transform.position = vector4 + new Vector3(-6f + (float)j * 4f, 4.2f, (j % 2 == 0) ? (-2f) : 3f);
					Lights.Point(gameObject4, new Color(0.75f, 0.9f, 1f), 6000f, 16f, shadows: false);
				}
				GameObject gameObject5 = new GameObject("Néon du couloir");
				gameObject5.hideFlags = Hide;
				gameObject5.transform.SetParent(transform, worldPositionStays: false);
				gameObject5.transform.position = vector4 + new Vector3(0f, 3.3f, 15f);
				Lights.Point(gameObject5, new Color(0.75f, 0.9f, 1f), 4000f, 14f, shadows: false);
				TierCrate(vector4 + new Vector3(8f, 0f, -5f), LootTable.Militaire, 0f, transform);
				TierCrate(vector4 + new Vector3(8.5f, 0f, 4f), LootTable.Medical, 90f, transform);
				TierCrate(vector4 + new Vector3(-9f, 0f, -5f), LootTable.Outils, 0f, transform);
				Vector3[] array4 = new Vector3[4]
				{
					new Vector3(5f, 0f, 0f),
					new Vector3(-4f, 0f, -3f),
					new Vector3(0f, 0f, 14f),
					new Vector3(3f, 0f, 5f)
				};
				foreach (Vector3 vector8 in array4)
				{
					SoldierPosts.Add(new Post
					{
						pos = vector4 + vector8,
						yaw = Rnd() * 360f,
						hostile = true,
						zone = p.id
					});
				}
			}
		}

		private void Terminal(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform g = Group(p.displayName);
			for (int i = 0; i < 16; i++)
			{
				bool r = Rnd() < 0.5f;
				TryPlace(p, r ? 6.4f : 2.6f, r ? 2.6f : 6.4f, (float x, float z) =>
				{
					footprints.Add(new Rect(x - 3.2f, z - 3.2f, 6.4f, 6.4f));
					int num2 = 1 + rng.Next(3);
					for (int j = 0; j < num2; j++)
					{
						Solid("Conteneur", new Vector3(x, HeightAt(x, z) + 1.3f + (float)j * 2.6f, z), new Vector3(r ? 6.2f : 2.5f, 2.6f, r ? 2.5f : 6.2f), mContainers[rng.Next(3)], null, 3f, 3f, collider: true, g);
					}
				});
			}
			for (int num = 0; num < 2; num++)
			{
				TryPlace(p, 12f, 6f, (float x, float z) =>
				{
					float num2 = HeightAt(x, z);
					float[] array = new float[2] { -5f, 5f };
					foreach (float num3 in array)
					{
						Box("Portique (pied)", new Vector3(x + num3, num2 + 9f, z), new Vector3(1f, 18f, 1f), mRail, g);
						Reserver(x + num3, z, 2.4f);
					}
					Box("Portique (poutre)", new Vector3(x, num2 + 18f, z), new Vector3(12f, 1.4f, 1.4f), mRail, g);
				}, 40, p.radius * 0.8f);
			}
			TryPlace(p, 19f, 11f, (float x, float z) =>
			{
				Hollow("Entrepôt du terminal", x, z, 18f, 10f, 7f, mMetal, mRoof, Usage.Entrepot, g);
			}, 60, p.radius * 0.7f);
			TryPlace(p, 2.4f, 2f, (float x, float z) =>
			{
				footprints.Add(new Rect(x - 1.2f, z - 1f, 2.4f, 2f));
				Fixtures.Add(new Fixture
				{
					kind = "recycleur",
					pos = new Vector3(x, HeightAt(x, z), z),
					yaw = Rnd() * 360f
				});
			}, 40, p.radius * 0.6f);
		}

		public void Stairwell(Vector3 top, float bottomY, Vector3 doorDir, bool land, Transform g, Material wall, Material floor, float wallBottom = float.NaN)
		{
			float num = top.y - bottomY;
			int num2 = Mathf.Max(2, Mathf.CeilToInt(num / 1.6f));
			float num3 = num / (float)num2;
			Vector3[] array = new Vector3[4]
			{
				new Vector3(-2.9f, 0f, -2.9f),
				new Vector3(2.9f, 0f, -2.9f),
				new Vector3(2.9f, 0f, 2.9f),
				new Vector3(-2.9f, 0f, 2.9f)
			};
			Quaternion rot = Quaternion.LookRotation(doorDir);
			int num4 = (-(num2 - 1) % 4 + 4) % 4;
			for (int i = 0; i <= num2; i++)
			{
				float num5 = top.y - (float)i * num3;
				Vector3 l = array[(i + num4) % 4];
				Box("Palier", P(l) + Vector3.up * (num5 - 0.15f), new Vector3(2.2f, 0.3f, 2.2f), floor, g, rot.eulerAngles.y);
				if (i == num2)
				{
					break;
				}
				Vector3 l2 = array[(i + num4 + 1) % 4];
				Vector3 vector = P(l) + Vector3.up * num5;
				Vector3 vector2 = P(l2) + Vector3.up * (num5 - num3);
				Vector3 vector3 = vector2 - vector;
				Vector3 normalized = new Vector3(vector3.x, 0f, vector3.z).normalized;
				Vector3 vector4 = vector + normalized * 1.1f;
				Vector3 vector5 = vector2 - normalized * 1.1f;
				Vector3 c = (vector4 + vector5) / 2f + Vector3.down * 0.15f;
				Vector3 eulerAngles = Quaternion.LookRotation(vector5 - vector4).eulerAngles;
				Box("Volée", c, new Vector3(2.2f, 0.3f, (vector5 - vector4).magnitude + 0.3f), floor, g, eulerAngles.y, col: true, eulerAngles.x);
				if (i % 3 == 1)
				{
					GameObject gameObject = new GameObject("Lampe de l'escalier");
					gameObject.hideFlags = Hide;
					gameObject.transform.SetParent(g, worldPositionStays: false);
					gameObject.transform.position = new Vector3(top.x, num5 + 2.2f, top.z);
					Lights.Point(gameObject, new Color(1f, 0.85f, 0.65f), 2500f, 12f, shadows: false);
				}
			}
			int num6 = (num4 + 3) % 4;
			Vector3 l3 = (array[num6] + array[(num6 + 1) % 4]) / 2f;
			Box("Palier d'entrée", P(l3) + Vector3.up * (top.y - 0.15f), (Mathf.Abs(l3.x) > 0.1f) ? new Vector3(2.2f, 0.3f, 5.8f) : new Vector3(5.8f, 0.3f, 2.2f), floor, g, rot.eulerAngles.y);
			float num7 = (float.IsNaN(wallBottom) ? bottomY : wallBottom);
			float num8 = top.y + 3.2f;
			if (land && Reel && monde >= 2 && g.name == "Tunnels")
			{
				BoucheMetro(top, rot * l3.normalized, g);
			}
			for (int j = 0; j < 4; j++)
			{
				Vector3 normalized2 = (array[j] + array[(j + 1) % 4]).normalized;
				Vector3 l4 = normalized2 * 4.25f;
				float yaw = rot.eulerAngles.y + ((Mathf.Abs(normalized2.x) > 0.5f) ? 90f : 0f);
				List<Vector2> list = new List<Vector2>();
				if (j == 2 && float.IsNaN(wallBottom))
				{
					list.Add(new Vector2(bottomY, bottomY + 3f));
				}
				if (j == num6)
				{
					list.Add(new Vector2(top.y, top.y + 2.4f));
				}
				float num9 = num7;
				foreach (Vector2 item in list)
				{
					if (item.x > num9)
					{
						Box("Paroi de la cage", P(l4) + Vector3.up * (num9 + item.x) / 2f, new Vector3(8.8f, item.x - num9, 0.5f), wall, g, yaw);
					}
					float[] array2 = new float[2] { -2.9f, 2.9f };
					foreach (float num10 in array2)
					{
						Vector3 vector6 = rot * (Quaternion.Euler(0f, (Mathf.Abs(normalized2.x) > 0.5f) ? 90f : 0f, 0f) * Vector3.right) * num10;
						Box("Montant", P(l4) + vector6 + Vector3.up * (item.x + item.y) / 2f, new Vector3(3f, item.y - item.x, 0.5f), wall, g, yaw);
					}
					num9 = item.y;
				}
				if (num8 > num9)
				{
					Box("Paroi de la cage", P(l4) + Vector3.up * (num9 + num8) / 2f, new Vector3(8.8f, num8 - num9, 0.5f), wall, g, yaw);
				}
			}
			Box("Toit de l'édicule", new Vector3(top.x, num8 + 0.15f, top.z), new Vector3(9.4f, 0.3f, 9.4f), Reel ? mBunker : mRed, g, rot.eulerAngles.y);
			if (Reel)
			{
				Edicule(new Vector3(top.x, num8 + 0.15f, top.z), rot.eulerAngles.y, g);
			}
			Box("Fond de la cage", new Vector3(top.x, bottomY - 0.25f, top.z), new Vector3(8.6f, 0.5f, 8.6f), floor, g, rot.eulerAngles.y);
			DryBoxes.Add(new Bounds(new Vector3(top.x, (bottomY + num8) / 2f, top.z), new Vector3(9f, num8 - bottomY + 1f, 9f)));
			if (bottomY < 0.5f)
			{
				if (cubeMesh == null)
				{
					GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
					cubeMesh = gameObject2.GetComponent<MeshFilter>().sharedMesh;
					if (Application.isPlaying)
					{
						UnityEngine.Object.Destroy(gameObject2);
					}
					else
					{
						UnityEngine.Object.DestroyImmediate(gameObject2);
					}
				}
				GameObject gameObject3 = new GameObject("Exclusion de l'eau");
				gameObject3.hideFlags = Hide;
				gameObject3.transform.SetParent(g, worldPositionStays: false);
				gameObject3.transform.position = new Vector3(top.x, (bottomY + num8) / 2f, top.z);
				gameObject3.transform.rotation = Quaternion.LookRotation(doorDir);
				gameObject3.transform.localScale = new Vector3(8.6f, num8 - bottomY, 8.6f);
				gameObject3.AddComponent<WaterExcluder>().SetExclusionMesh(cubeMesh);
			}
			footprints.Add(new Rect(top.x - 5.5f, top.z - 5.5f, 11f, 11f));
			if (land)
			{
				Hole(top, 4.6f);
			}
			Vector3 P(Vector3 vector7)
			{
				return new Vector3(top.x, 0f, top.z) + rot * vector7;
			}
		}

		private void Hole(Vector3 c, float halfSize)
		{
			if (!(Terrain == null))
			{
				TerrainData terrainData = Terrain.terrainData;
				int holesResolution = terrainData.holesResolution;
				if (holesResolution > 0)
				{
					int num = Mathf.Clamp(Mathf.FloorToInt((c.x - halfSize + half) / size * (float)holesResolution), 0, holesResolution - 1);
					int num2 = Mathf.Clamp(Mathf.CeilToInt((c.x + halfSize + half) / size * (float)holesResolution), 0, holesResolution - 1);
					int num3 = Mathf.Clamp(Mathf.FloorToInt((c.z - halfSize + half) / size * (float)holesResolution), 0, holesResolution - 1);
					bool[,] holes = new bool[Mathf.Clamp(Mathf.CeilToInt((c.z + halfSize + half) / size * (float)holesResolution), 0, holesResolution - 1) - num3 + 1, num2 - num + 1];
					terrainData.SetHoles(num, num3, holes);
				}
			}
		}

		private void BuildTunnels()
		{
			TunnelLoop.Clear();
			List<Poi> list = new List<Poi>();
			string[] stationIds = StationIds;
			foreach (string id in stationIds)
			{
				Poi poi = Get(id);
				if (poi != null)
				{
					list.Add(poi);
				}
			}
			if (list.Count < 2)
			{
				return;
			}
			list.Sort((Poi a, Poi b) => Mathf.Atan2(a.position.z, a.position.x).CompareTo(Mathf.Atan2(b.position.z, b.position.x)));
			Transform transform = Group("Tunnels");
			Material material = new Material(mBunker)
			{
				name = "Paroi du tunnel"
			};
			material.SetColor("_BaseColor", new Color(0.42f, 0.42f, 0.4f));
			Material material2 = new Material(mConcrete)
			{
				name = "Sol du tunnel"
			};
			material2.SetColor("_BaseColor", new Color(0.3f, 0.29f, 0.27f));
			foreach (Poi item in list)
			{
				Vector3 vector = ((item.id == "gare") ? (item.position + new Vector3(-38f, 0f, -38f)) : item.position);
				TunnelLoop.Add(new Vector3(vector.x, -32f, vector.z));
			}
			for (int num = 0; num < TunnelLoop.Count; num++)
			{
				Vector3 vector2 = TunnelLoop[num];
				Vector3 vector3 = TunnelLoop[(num + 1) % TunnelLoop.Count];
				if (TunnelLoop.Count == 2 && num == 1)
				{
					break;
				}
				Vector3 forward = vector3 - vector2;
				float magnitude = forward.magnitude;
				Vector3 vector4 = (vector2 + vector3) / 2f;
				float y = Quaternion.LookRotation(forward).eulerAngles.y;
				Quaternion quaternion = Quaternion.Euler(0f, y, 0f);
				Box("Sol", vector4 + Vector3.down * 0.25f, new Vector3(8f, 0.5f, magnitude - 18.4f), material2, transform, y);
				Box("Voûte", vector4 + Vector3.up * 6.25f, new Vector3(9f, 0.5f, magnitude - 18.4f), material, transform, y);
				float[] array = new float[2] { -4.25f, 4.25f };
				foreach (float x in array)
				{
					Box("Paroi", vector4 + quaternion * new Vector3(x, 3f, 0f), new Vector3(0.5f, 6.5f, magnitude - 18.4f), material, transform, y);
				}
				array = new float[2] { -0.72f, 0.72f };
				foreach (float num2 in array)
				{
					Box("Rail", vector4 + quaternion * new Vector3(num2 - 1.2f, 0.1f, 0f), new Vector3(0.1f, 0.18f, magnitude + 1f), mMetal, transform, y, col: false);
				}
				Box("Trottoir", vector4 + quaternion * new Vector3(2.7f, 0.25f, 0f), new Vector3(2.4f, 0.5f, magnitude - 18.4f), material2, transform, y);
				for (float num3 = 20f; num3 < magnitude - 20f; num3 += 45f)
				{
					GameObject gameObject = new GameObject("Lampe de tunnel")
					{
						hideFlags = Hide
					};
					gameObject.transform.SetParent(transform, worldPositionStays: false);
					gameObject.transform.position = vector2 + forward.normalized * num3 + Vector3.up * 5.6f + quaternion * new Vector3(3.6f, 0f, 0f);
					Lights.Point(gameObject, new Color(1f, 0.82f, 0.6f), 7000f, 26f, shadows: false);
					Box("Applique", gameObject.transform.position, new Vector3(0.3f, 0.15f, 0.6f), mRed, transform, y, col: false);
				}
			}
			Material quaiMur = (Res("M_metro") != null) ? Photo("M_metro", null, 0.45f) : material;
			for (int num4 = 0; num4 < list.Count; num4++)
			{
				_ = list[num4];
				Vector3 vector5 = TunnelLoop[num4];
				Box("Quai", vector5 + new Vector3(0f, 0.4f, 0f), new Vector3(16f, 0.8f, 16f), material2, transform);
				Box("Plafond du quai", vector5 + Vector3.up * 7f, new Vector3(18f, 0.5f, 18f), material, transform);
				Box("Dalle du quai", vector5 + Vector3.down * 0.25f, new Vector3(21f, 0.5f, 21f), material2, transform);
				List<Vector3> list2 = new List<Vector3>();
				int count = TunnelLoop.Count;
				if (count > 1)
				{
					list2.Add((TunnelLoop[(num4 + 1) % count] - vector5).normalized);
					list2.Add((TunnelLoop[(num4 + count - 1) % count] - vector5).normalized);
				}
				Vector3 vector6 = Vector3.forward;
				float num5 = -1f;
				Vector3[] array2 = new Vector3[4]
				{
					Vector3.forward,
					Vector3.back,
					Vector3.left,
					Vector3.right
				};
				foreach (Vector3 vector7 in array2)
				{
					float num6 = 180f;
					foreach (Vector3 item2 in list2)
					{
						num6 = Mathf.Min(num6, Vector3.Angle(vector7, item2));
					}
					if (num6 > num5)
					{
						num5 = num6;
						vector6 = vector7;
					}
				}
				list2.Add(vector6);
				for (int num7 = 0; num7 < 16; num7++)
				{
					float num8 = (float)num7 * 22.5f;
					Vector3 vector8 = Quaternion.Euler(0f, num8, 0f) * Vector3.forward;
					bool flag = false;
					foreach (Vector3 item3 in list2)
					{
						if (Vector3.Angle(vector8, item3) < 30f)
						{
							flag = true;
						}
					}
					if (!flag)
					{
						Box("Mur du quai", vector5 + vector8 * 9.6f + Vector3.up * 3.5f, new Vector3(4f, 7.5f, 0.5f), quaiMur, transform, num8);
					}
				}
				array2 = new Vector3[4]
				{
					new Vector3(-7.5f, 3.5f, -7.5f),
					new Vector3(7.5f, 3.5f, -7.5f),
					new Vector3(-7.5f, 3.5f, 7.5f),
					new Vector3(7.5f, 3.5f, 7.5f)
				};
				foreach (Vector3 vector9 in array2)
				{
					Box("Pilier du quai", vector5 + vector9, new Vector3(1f, 7f, 1f), quaiMur, transform);
				}
				GameObject gameObject2 = new GameObject("Éclairage du quai");
				gameObject2.hideFlags = Hide;
				gameObject2.transform.SetParent(transform, worldPositionStays: false);
				gameObject2.transform.position = vector5 + Vector3.up * 6.2f;
				Lights.Point(gameObject2, new Color(0.95f, 0.9f, 0.8f), 9000f, 28f, shadows: false);
				Vector3 vector10 = vector5 + vector6 * 15f;
				float y2 = HeightAt(vector10.x, vector10.z);
				Stairwell(new Vector3(vector10.x, y2, vector10.z), vector5.y, -vector6, land: true, transform, material, material2);
				Box("Couloir de l'escalier", vector5 + vector6 * 10.2f + Vector3.down * 0.25f, (Mathf.Abs(vector6.x) > 0.5f) ? new Vector3(2.4f, 0.5f, 3.6f) : new Vector3(3.6f, 0.5f, 2.4f), material2, transform);
				Box("Couloir de l'escalier (plafond)", vector5 + vector6 * 10.2f + Vector3.up * 3.6f, (Mathf.Abs(vector6.x) > 0.5f) ? new Vector3(2.4f, 0.4f, 3.6f) : new Vector3(3.6f, 0.4f, 2.4f), material, transform);
				float[] array = new float[2] { -1.9f, 1.9f };
				foreach (float num9 in array)
				{
					Vector3 vector11 = Vector3.Cross(Vector3.up, vector6) * num9;
					Box("Couloir de l'escalier (paroi)", vector5 + vector6 * 10.2f + vector11 + Vector3.up * 1.7f, (Mathf.Abs(vector6.x) > 0.5f) ? new Vector3(2.4f, 3.6f, 0.4f) : new Vector3(0.4f, 3.6f, 2.4f), material, transform);
				}
				TierCrate(vector5 + new Vector3(5.5f, 0.8f, -6f), (num4 % 2 == 0) ? LootTable.Militaire : LootTable.Outils, 0f, transform);
				TierCrate(vector5 + new Vector3(6.5f, 0.8f, 5.5f), LootTable.Basique, 90f, transform);
				if (num4 % 2 == 1)
				{
					TierCrate(vector5 + new Vector3(-6f, 0.8f, 6f), LootTable.Elite, 45f, transform);
				}
				SoldierPosts.Add(new Post
				{
					pos = vector5 + new Vector3(4f, 0.8f, 3f),
					yaw = UnityEngine.Random.value * 360f,
					hostile = true,
					zone = "tunnel"
				});
				SoldierPosts.Add(new Post
				{
					pos = vector5 + new Vector3(-3f, 0.8f, 4f),
					yaw = UnityEngine.Random.value * 360f,
					hostile = true,
					zone = "tunnel"
				});
			}
			GameObject gameObject3 = new GameObject("Ambiance des tunnels");
			gameObject3.hideFlags = Hide;
			gameObject3.transform.SetParent(transform, worldPositionStays: false);
			gameObject3.transform.position = new Vector3(0f, -29f, 0f);
			BoxCollider boxCollider = gameObject3.AddComponent<BoxCollider>();
			boxCollider.isTrigger = true;
			boxCollider.size = new Vector3(size * 1.2f, 20f, size * 1.2f);
			Volume volume = gameObject3.AddComponent<Volume>();
			volume.isGlobal = false;
			volume.priority = 50f;
			volume.blendDistance = 2f;
			VolumeProfile volumeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
			volumeProfile.name = "Tunnels";
			IndirectLightingController indirectLightingController = volumeProfile.Add<IndirectLightingController>(overrides: true);
			indirectLightingController.indirectDiffuseLightingMultiplier.Override(0.04f);
			indirectLightingController.reflectionLightingMultiplier.Override(0.08f);
			volumeProfile.Add<Fog>(overrides: true).enabled.Override(x: false);
			volume.sharedProfile = volumeProfile;
			GameObject gameObject4 = new GameObject("Train du métro");
			gameObject4.hideFlags = Hide;
			gameObject4.transform.SetParent(transform, worldPositionStays: false);
			gameObject4.AddComponent<MetroTrain>().Build(TunnelLoop, mHull, mBunker, mMetal);
		}

		private void BuildWilds(TerrainData td)
		{
			Wilds.Clear();
			if (!PropLibrary.Has("stone_fire_pit"))
			{
				return;
			}
			Transform g = Group("Petits lieux");
			float num = 150f;
			for (float num2 = 0f - half + 80f; num2 < half - 80f; num2 += num)
			{
				for (float num3 = 0f - half + 80f; num3 < half - 80f; num3 += num)
				{
					bool flag = false;
					for (int i = 0; i < 6; i++)
					{
						if (flag)
						{
							break;
						}
						float num4 = num3 + (Rnd() - 0.5f) * num * 0.8f;
						float num5 = num2 + (Rnd() - 0.5f) * num * 0.8f;
						float num6 = HeightAt(num4, num5);
						float num7 = RoadDistAt(num4, num5);
						if (num6 < 1.6f || SlopeAt(num4, num5) > 0.3f || PoiNear(num4, num5, 8f) != null || num7 < 5.5f)
						{
							continue;
						}
						float num8 = 0f;
						for (int j = 0; j < 4; j++)
						{
							num8 = Mathf.Max(num8, Mathf.Abs(HeightAt(num4 + j switch
							{
								1 => -5f, 
								0 => 5f, 
								_ => 0f, 
							}, num5 + j switch
							{
								3 => -5f, 
								2 => 5f, 
								_ => 0f, 
							}) - num6));
						}
						if (num8 > 1.3f)
						{
							continue;
						}
						Rect rect = new Rect(num4 - 7f, num5 - 7f, 14f, 14f);
						bool flag2 = false;
						foreach (Rect footprint in footprints)
						{
							if (footprint.Overlaps(rect))
							{
								flag2 = true;
								break;
							}
						}
						if (flag2 || Near(Rocks, num4, num5, 6f) || Near(Ores, num4, num5, 6f) || Near(Sulfur, num4, num5, 6f) || Near(Crates, num4, num5, 5f) || Zones.Safe(new Vector3(num4, num6, num5)))
						{
							continue;
						}
						Biome biome = BiomeAt(num4, num5);
						float num9 = Rnd();
						if (num7 < 16f)
						{
							if (num9 < 0.5f)
							{
								Accident(num4, num5, g);
							}
							else
							{
								Checkpoint(num4, num5, g);
							}
						}
						else
						{
							switch (biome)
							{
							case Biome.Forest:
								if (num9 < 0.45f)
								{
									Bivouac(num4, num5, g);
								}
								else if (num9 < 0.8f)
								{
									LogCamp(num4, num5, g);
								}
								else
								{
									Stash(num4, num5, g);
								}
								break;
							case Biome.Arid:
							case Biome.Marsh:
							case Biome.Beach:
								if (num9 < 0.55f)
								{
									Dump(num4, num5, g);
								}
								else
								{
									Stash(num4, num5, g);
								}
								break;
							default:
								if (num9 < 0.4f)
								{
									Bivouac(num4, num5, g);
								}
								else if (num9 < 0.65f)
								{
									Dump(num4, num5, g);
								}
								else if (num9 < 0.85f)
								{
									Stash(num4, num5, g);
								}
								else
								{
									LogCamp(num4, num5, g);
								}
								break;
							}
						}
						footprints.Add(rect);
						Wilds.Add(new Vector4(num4, num6, num5, 7f));
						flag = true;
					}
				}
			}
			if (Wilds.Count <= 0 || !(td != null))
			{
				return;
			}
			List<TreeInstance> list = new List<TreeInstance>();
			TreeInstance[] treeInstances = td.treeInstances;
			TreeInstance[] array = treeInstances;
			for (int k = 0; k < array.Length; k++)
			{
				TreeInstance item = array[k];
				float num10 = item.position.x * size - half;
				float num11 = item.position.z * size - half;
				bool flag3 = false;
				foreach (Vector4 wild in Wilds)
				{
					if ((num10 - wild.x) * (num10 - wild.x) + (num11 - wild.z) * (num11 - wild.z) < 30f)
					{
						flag3 = true;
						break;
					}
				}
				if (!flag3)
				{
					list.Add(item);
				}
			}
			if (list.Count != treeInstances.Length)
			{
				td.SetTreeInstances(list.ToArray(), snapToHeightmap: false);
			}
			static bool Near(List<Transform> l, float x, float z, float r)
			{
				foreach (Transform item2 in l)
				{
					if (item2 != null && new Vector2(item2.position.x - x, item2.position.z - z).sqrMagnitude < r * r)
					{
						return true;
					}
				}
				return false;
			}
		}

		private GameObject Wp(Transform g, string id, float x, float z, float yaw, float sz, bool collider = true, bool byHeight = false)
		{
			if (!PropLibrary.Has(id))
			{
				return null;
			}
			return PropLibrary.Spawn(id, new Vector3(x, HeightAt(x, z), z), yaw, sz, g, collider, byHeight, Hide);
		}

		private void WBarrel(Transform g, float x, float z)
		{
			GameObject gameObject = Wp(g, "barrel_03", x, z, Rnd() * 360f, 0.9f, collider: true, byHeight: true);
			if (gameObject != null)
			{
				Barrels.Add(gameObject.transform);
			}
		}

		private void WCrate(Transform g, float x, float z, LootTable t)
		{
			TierCrate(new Vector3(x, HeightAt(x, z), z), t, Rnd() * 360f, g);
		}

		private Vector2 Ring(float rMin, float rMax)
		{
			float f = Rnd() * MathF.PI * 2f;
			float num = rMin + Rnd() * (rMax - rMin);
			return new Vector2(Mathf.Cos(f) * num, Mathf.Sin(f) * num);
		}

		private void Bivouac(float x, float z, Transform g)
		{
			float num = Rnd() * 360f;
			Vector3 vector = Quaternion.Euler(0f, num, 0f) * Vector3.forward;
			Wp(g, (Rnd() < 0.7f) ? "sf_tente_bache" : "sf_tente_militaire", x - vector.x * 3.2f, z - vector.z * 3.2f, num, 4.2f);
			Wp(g, "stone_fire_pit", x, z, Rnd() * 360f, 1.1f);
			for (int i = 0; i < 2 + rng.Next(2); i++)
			{
				Vector3 vector2 = Quaternion.Euler(0f, num + 70f + (float)i * 75f, 0f) * Vector3.forward * 1.6f;
				Wp(g, "tree_stump_01", x + vector2.x, z + vector2.z, Rnd() * 360f, 0.75f);
			}
			if (PropLibrary.Has("bh_sac_couchage"))
			{
				Vector3 vector3 = Quaternion.Euler(0f, num + 200f, 0f) * Vector3.forward * 2.2f;
				PropLibrary.SpawnNative("bh_sac_couchage", new Vector3(x + vector3.x, HeightAt(x + vector3.x, z + vector3.z), z + vector3.z), Rnd() * 360f, g, collider: false, Hide);
			}
			Vector2 vector4 = Ring(2.2f, 3.4f);
			WCrate(g, x + vector4.x, z + vector4.y, (!(Rnd() < 0.6f)) ? LootTable.Nature : LootTable.Vivres);
			if (Rnd() < 0.5f)
			{
				Vector2 vector5 = Ring(1.2f, 2.6f);
				Wp(g, "vintage_oil_lamp", x + vector5.x, z + vector5.y, Rnd() * 360f, 0.3f, collider: false, byHeight: true);
			}
			if (Rnd() < 0.5f)
			{
				Vector2 vector6 = Ring(2f, 4f);
				Wp(g, "trashbag", x + vector6.x, z + vector6.y, Rnd() * 360f, 0.6f);
			}
		}

		private void Accident(float x, float z, Transform g)
		{
			string[] array = new string[5] { "sf_epave_suv", "sf_epave_berline", "sf_epave_berline2", "sf_epave_pickup", "covered_car" };
			float num = Rnd() * 360f;
			for (int i = 0; i < 2; i++)
			{
				Vector3 vector = Quaternion.Euler(0f, num + (float)i * 180f, 0f) * Vector3.forward * 2.6f;
				string text = array[rng.Next(array.Length)];
				if (!PropLibrary.Has(text))
				{
					text = "covered_car";
				}
				GameObject gameObject = Wp(g, text, x + vector.x, z + vector.z, num + 90f + (float)i * 35f + (Rnd() - 0.5f) * 40f, text.Contains("pickup") ? 5.3f : 4.6f);
				if (gameObject != null)
				{
					gameObject.name = "Épave";
					gameObject.AddComponent<LootCrate>().table = LootTable.Voiture;
					Crates.Add(gameObject.transform);
				}
			}
			for (int j = 0; j < 1 + rng.Next(3); j++)
			{
				Vector2 vector2 = Ring(3.5f, 5.5f);
				WBarrel(g, x + vector2.x, z + vector2.y);
			}
			for (int k = 0; k < 2; k++)
			{
				Vector2 vector3 = Ring(2f, 5f);
				Wp(g, (Rnd() < 0.5f) ? "cardboard_box_01" : "old_tyre", x + vector3.x, z + vector3.y, Rnd() * 360f, 0.6f);
			}
		}

		private void Checkpoint(float x, float z, Transform g)
		{
			float num = Rnd() * 360f;
			Vector3 vector = Quaternion.Euler(0f, num, 0f) * Vector3.forward;
			Vector3 vector2 = new Vector3(vector.z, 0f, 0f - vector.x);
			for (int i = -1; i <= 1; i++)
			{
				Vector3 vector3 = new Vector3(x, 0f, z) + vector2 * ((float)i * 2.6f) + vector * 3.5f;
				Wp(g, "concrete_road_barrier", vector3.x, vector3.z, num + 90f + (Rnd() - 0.5f) * 14f, 2.2f);
			}
			if (PropLibrary.Has("bh_sacs_sable"))
			{
				for (int j = 0; j < 2; j++)
				{
					Vector3 vector4 = new Vector3(x, 0f, z) + vector2 * ((j == 0) ? (-4.2f) : 4.2f) + vector * 1.2f;
					PropLibrary.SpawnNative("bh_sacs_sable", new Vector3(vector4.x, HeightAt(vector4.x, vector4.z), vector4.z), num + ((j == 0) ? 60f : (-60f)), g, collider: true, Hide);
				}
			}
			Vector3 vector5 = new Vector3(x, 0f, z) - vector * 3.4f;
			Wp(g, "sf_tente_militaire", vector5.x, vector5.z, num, 4.6f);
			Vector3 vector6 = new Vector3(x, 0f, z) + vector2 * 3.2f - vector * 0.6f;
			WCrate(g, vector6.x, vector6.z, (Rnd() < 0.3f) ? LootTable.Militaire : LootTable.Outils);
			Vector3 vector7 = new Vector3(x, 0f, z) - vector2 * 3f - vector * 0.4f;
			WBarrel(g, vector7.x, vector7.z);
			if (Rnd() < 0.5f)
			{
				WBarrel(g, vector7.x + 0.8f, vector7.z + 0.4f);
			}
		}

		private void LogCamp(float x, float z, Transform g)
		{
			float num = Rnd() * 360f;
			Vector3 vector = Quaternion.Euler(0f, num, 0f) * Vector3.right;
			if (PropLibrary.Has("sf_tronc_tombe"))
			{
				for (int i = 0; i < 3; i++)
				{
					Vector3 vector2 = new Vector3(x, 0f, z) + vector * ((i == 2) ? 0f : (((float)i - 0.5f) * 0.9f));
					GameObject gameObject = Wp(g, "sf_tronc_tombe", vector2.x, vector2.z, num, 4.5f + Rnd());
					if (gameObject != null)
					{
						gameObject.transform.position += Vector3.up * ((i == 2) ? 0.42f : (-0.1f));
					}
				}
			}
			for (int j = 0; j < 3 + rng.Next(3); j++)
			{
				Vector2 vector3 = Ring(3f, 6.5f);
				Wp(g, "tree_stump_01", x + vector3.x, z + vector3.y, Rnd() * 360f, 0.8f + Rnd() * 0.4f);
			}
			Vector2 vector4 = Ring(2.6f, 3.6f);
			WCrate(g, x + vector4.x, z + vector4.y, LootTable.Outils);
			if (Rnd() < 0.6f)
			{
				Vector2 vector5 = Ring(2.5f, 4f);
				Wp(g, "tool_cart", x + vector5.x, z + vector5.y, Rnd() * 360f, 0.95f);
			}
		}

		private void Dump(float x, float z, Transform g)
		{
			Wp(g, (Rnd() < 0.5f) ? "sofa_02" : "old_bed_frame", x, z, Rnd() * 360f, 2f);
			for (int i = 0; i < 4 + rng.Next(3); i++)
			{
				Vector2 vector = Ring(1.4f, 4.5f);
				Wp(g, (i % 2 == 0) ? "old_tyre" : "trashbag", x + vector.x, z + vector.y, Rnd() * 360f, 0.62f);
			}
			for (int j = 0; j < 2; j++)
			{
				Vector2 vector2 = Ring(1.6f, 4f);
				Wp(g, "cardboard_box_01", x + vector2.x, z + vector2.y, Rnd() * 360f, 0.5f);
			}
			Vector2 vector3 = Ring(2.5f, 4f);
			WBarrel(g, x + vector3.x, z + vector3.y);
			Vector2 vector4 = Ring(2f, 3.5f);
			WCrate(g, x + vector4.x, z + vector4.y, LootTable.Basique);
		}

		private void Stash(float x, float z, Transform g)
		{
			int num = 4 + rng.Next(3);
			float num2 = Rnd() * 360f;
			for (int i = 0; i < num; i++)
			{
				if (i != 0)
				{
					Vector3 vector = Quaternion.Euler(0f, num2 + (float)i * 360f / (float)num, 0f) * Vector3.forward * (3.8f + Rnd() * 0.8f);
					GameObject gameObject = Wp(g, (i % 2 == 0) ? "boulder_01" : "rock_moss_set_01", x + vector.x, z + vector.z, Rnd() * 360f, 3.2f + Rnd() * 1.6f);
					if (gameObject != null)
					{
						gameObject.transform.position += Vector3.down * 0.25f;
					}
				}
			}
			WorldGenerator worldGenerator = this;
			Transform g2 = g;
			float x2 = x;
			float z2 = z;
			LootTable t;
			if (Rnd() < 0.18f)
			{
				t = LootTable.Elite;
			}
			else
			{
				t = ((Rnd() < 0.5f) ? LootTable.Outils : LootTable.Vivres);
			}
			worldGenerator.WCrate(g2, x2, z2, t);
		}

		private void Offshore()
		{
			Offshore("plateforme");
			Offshore("petite_plateforme");
			Offshore("labo");
		}

		private void Offshore(string id)
		{
			Poi poi = Get(id);
			if (poi == null || !Shores.TryGetValue(id, out var value))
			{
				return;
			}
			float x = 1f;
			float z = 0f;
			float num = 1E+09f;
			for (int i = 0; i < 24; i++)
			{
				float num2 = Mathf.Cos((float)i * 0.2618f);
				float num3 = Mathf.Sin((float)i * 0.2618f);
				float num4 = HeightAt(value.x + num2 * 70f, value.z + num3 * 70f);
				if (num4 < num)
				{
					num = num4;
					x = num2;
					z = num3;
				}
			}
			Vector3 vector = new Vector3(x, 0f, z);
			Vector3 vector2 = value + vector * 140f;
			for (int j = 0; j < 12; j++)
			{
				if (!(HeightAt(vector2.x, vector2.z) > -7f))
				{
					break;
				}
				vector2 += vector * 15f;
			}
			float num5 = half - 45f;
			while ((Mathf.Abs(vector2.x) > num5 || Mathf.Abs(vector2.z) > num5) && (vector2 - value).magnitude > 60f)
			{
				vector2 -= vector * 10f;
			}
			poi.position = new Vector3(vector2.x, 10.4f, vector2.z);
		}

		private void BuildZones()
		{
			if (DebugSkip != 1)
			{
				mHull = new Material(mMetal)
				{
					name = "Coque"
				};
				mHull.SetColor("_BaseColor", new Color(0.5f, 0.2f, 0.13f));
				mDeck = new Material(mMetal)
				{
					name = "Pont"
				};
				mDeck.SetColor("_BaseColor", new Color(0.42f, 0.44f, 0.4f));
				mRail = new Material(mMetal)
				{
					name = "Garde-corps"
				};
				mRail.SetColor("_BaseColor", new Color(0.75f, 0.6f, 0.15f));
				if (!Redessiner("garde"))
				{
					Garde(Get("garde"));
				}
				if (!Redessiner("avant_poste_n"))
				{
					Outpost(Get("avant_poste_n"));
				}
				if (!Redessiner("avant_poste_s"))
				{
					Outpost(Get("avant_poste_s"));
				}
				if (!Redessiner("bunker"))
				{
					Bunker(Get("bunker"));
				}
				Cargo(Get("cargo"));
				Platform(Get("plateforme"));
				if (!Redessiner("ferme"))
				{
					Farm(Get("ferme"));
				}
				if (!Redessiner("village"))
				{
					Village(Get("village"));
				}
				Quarry(Get("carriere"));
				BuildMonuments();
				BuildTunnels();
			}
		}

		private GameObject Box(string name, Vector3 c, Vector3 s, Material m, Transform g, float yaw = 0f, bool col = true, float pitch = 0f, float roll = 0f)
		{
			GameObject gameObject = Solid(name, c, s, m, m, 4f, 4f, col, g);
			gameObject.transform.rotation = Quaternion.Euler(pitch, yaw, roll);
			return gameObject;
		}

		// pan de clôture posé sur le terrain : poteaux plantés, traverses inclinées d'un poteau à l'autre.
		// Deux traverses « de base » gardent le même nombre de tirages qu'avant ; les autres pièces n'en font aucun.
		private void Cloture(float x, float z, float angle, float longueur, float bas, float haut, Transform g)
		{
			Vector3 dir = Quaternion.Euler(0f, angle + 90f, 0f) * Vector3.right;
			int n = Mathf.Max(2, Mathf.RoundToInt(longueur / 2.6f));
			rng.Next(4);
			rng.Next(4);
			Vector3 prec = default;
			for (int i = 0; i <= n; i++)
			{
				Vector3 q = new Vector3(x, 0f, z) + dir * (((float)i / (float)n - 0.5f) * longueur);
				q.y = HeightAt(q.x, q.z);
				Quaternion droit = Quaternion.Euler(0f, angle + 90f, 0f);
				Piece("Poteau de clôture", q + Vector3.up * (haut * 0.5f - 0.1f), droit, new Vector3(0.13f, haut + 0.5f, 0.13f), mPlanks, g, true);
				if (i > 0)
				{
					Vector3 d = q - prec;
					Quaternion rot = Quaternion.LookRotation(d) * Quaternion.Euler(0f, -90f, 0f);
					Vector3 cote = Vector3.Cross(Vector3.up, d).normalized * 0.09f;
					Piece("Clôture", (q + prec) / 2f + Vector3.up * bas + cote, rot, new Vector3(d.magnitude + 0.1f, 0.12f, 0.05f), mPlanks, g, true);
					Piece("Clôture", (q + prec) / 2f + Vector3.up * haut + cote, rot, new Vector3(d.magnitude + 0.1f, 0.12f, 0.05f), mPlanks, g, true);
				}
				prec = q;
			}
		}

		// bloc posé sans aucun tirage au hasard
		private GameObject Piece(string nom, Vector3 c, Quaternion rot, Vector3 s, Material m, Transform parent, bool solide)
		{
			GameObject go = new GameObject(nom)
			{
				hideFlags = Hide
			};
			go.transform.SetParent(parent, worldPositionStays: false);
			go.transform.SetPositionAndRotation(c, rot);
			go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Box(s, 2f, 2f);
			go.AddComponent<MeshRenderer>().sharedMaterials = new Material[2] { m, m };
			if (solide)
			{
				go.AddComponent<BoxCollider>().size = s;
			}
			go.transform.localScale = Ecart(s);
			return go;
		}

		// Tout ce qui est posé à plat sur un terrain en pente laissait un jour dessous : soubassement de béton sous les ouvrages,
		// cales sous les conteneurs, et les petites pièces redescendent au sol.
		private void Ancrer()
		{
			HashSet<string> socle = new HashSet<string> { "Mur d'enceinte", "Bloc", "Sol", "Socle", "Local technique", "Piste", "Îlot", "Pompe", "Bunker", "Pilier", "Pied", "Enceinte" };
			HashSet<string> poser = new HashSet<string> { "Tas de ferraille", "Chariot" };
			foreach (Poi poi in Pois)
			{
				Transform g = _root.Find(poi.displayName);
				if (g == null)
				{
					continue;
				}
				List<(Transform t, Bounds b)> blocs = new List<(Transform, Bounds)>();
				foreach (Transform t in g)
				{
					MeshFilter mf = t.GetComponent<MeshFilter>();
					if (mf != null && mf.sharedMesh != null && mf.sharedMesh.name == "Bloc")
					{
						blocs.Add((t, t.GetComponent<MeshRenderer>().bounds));
					}
				}
				foreach (var (t, b) in blocs)
				{
					bool cale = t.name == "Conteneur";
					if ((!cale && !socle.Contains(t.name) && !poser.Contains(t.name)) || t.up.y < 0.999f)
					{
						continue;
					}
					bool porte = false;
					foreach (var (u, c) in blocs)
					{
						if (u != t && c.min.y < b.min.y - 0.05f && c.max.y > b.min.y - 0.06f && c.min.x < b.center.x && c.max.x > b.center.x && c.min.z < b.center.z && c.max.z > b.center.z)
						{
							porte = true;
							break;
						}
					}
					if (porte)
					{
						continue;
					}
					Vector3 s = Vector3.Scale(t.GetComponent<MeshFilter>().sharedMesh.bounds.size, t.localScale);
					float pied = t.position.y - s.y / 2f, sol = float.MaxValue;
					for (int i = -2; i <= 2; i++)
					{
						for (int j = -2; j <= 2; j++)
						{
							Vector3 q = t.TransformPoint(Vector3.Scale(t.GetComponent<MeshFilter>().sharedMesh.bounds.extents, new Vector3((float)i / 2f, 0f, (float)j / 2f)));
							sol = Mathf.Min(sol, HeightAt(q.x, q.z));
						}
					}
					float vide = pied - sol;
					if (vide < 0.04f || vide > 5f || pied < 0.3f)
					{
						continue;
					}
					if (poser.Contains(t.name))
					{
						foreach (var (u, c) in blocs)
						{
							// la pile entière descend ensemble
							if (u != t && u.name == t.name && Mathf.Abs(u.position.x - t.position.x) < 1.2f && Mathf.Abs(u.position.z - t.position.z) < 1.2f)
							{
								u.position += Vector3.down * vide;
							}
						}
						t.position += Vector3.down * vide;
					}
					else if (cale)
					{
						for (int i = 0; i < 4; i++)
						{
							Vector3 q = t.position + t.rotation * new Vector3(((i & 1) * 2 - 1) * (s.x / 2f - 0.3f), 0f, ((i & 2) - 1) * (s.z / 2f - 0.3f));
							float h = pied - HeightAt(q.x, q.z);
							if (h > 0.03f)
							{
								Piece("Cale", new Vector3(q.x, pied - h / 2f - 0.1f, q.z), t.rotation, new Vector3(0.45f, h + 0.2f, 0.45f), mConcrete, g, true);
							}
						}
					}
					else
					{
						Material m = (t.name == "Pilier" || t.name == "Pied" || t.name == "Enceinte") ? t.GetComponent<MeshRenderer>().sharedMaterials[0] : mConcrete;
						Piece("Soubassement", new Vector3(t.position.x, pied - (vide + 0.3f) / 2f + 0.02f, t.position.z), t.rotation, new Vector3(s.x - 0.02f, vide + 0.34f, s.z - 0.02f), m, g, true);
					}
				}
			}
		}

		private void Fence(Poi p, float r, float h, float thick, Material m, Transform g, params float[] gates)
		{
			int num = 18;
			for (int i = 0; i < num; i++)
			{
				float num2 = (float)i * 360f / (float)num;
				float num3 = (float)(i + 1) * 360f / (float)num;
				float current = (num2 + num3) / 2f;
				bool flag = false;
				foreach (float target in gates)
				{
					if (Mathf.Abs(Mathf.DeltaAngle(current, target)) < 360f / (float)num * 0.6f)
					{
						flag = true;
					}
				}
				if (!flag)
				{
					Vector3 vector = p.position + Quaternion.Euler(0f, num2, 0f) * Vector3.forward * r;
					Vector3 vector2 = p.position + Quaternion.Euler(0f, num3, 0f) * Vector3.forward * r;
					Vector3 vector3 = (vector + vector2) / 2f;
					float num4 = Mathf.Min(HeightAt(vector.x, vector.z), HeightAt(vector2.x, vector2.z), HeightAt(vector3.x, vector3.z));
					Box("Enceinte", new Vector3(vector3.x, num4 + h / 2f - 0.6f, vector3.z), new Vector3((vector2 - vector).magnitude + thick, h + 1.2f, thick), m, g, Quaternion.LookRotation(vector2 - vector).eulerAngles.y - 90f);
					footprints.Add(new Rect(vector3.x - 2f, vector3.z - 2f, 4f, 4f));
				}
			}
		}

		private float Watchtower(float x, float z, float yaw, Transform g, bool hostile, string zone)
		{
			float num = HeightAt(x, z);
			Quaternion quaternion = Quaternion.Euler(0f, yaw, 0f);
			footprints.Add(new Rect(x - 2f, z - 2f, 4f, 4f));
			Vector2[] array = new Vector2[4]
			{
				new Vector2(-1.2f, -1.2f),
				new Vector2(1.2f, -1.2f),
				new Vector2(-1.2f, 1.2f),
				new Vector2(1.2f, 1.2f)
			};
			for (int i = 0; i < array.Length; i++)
			{
				Vector2 vector = array[i];
				Vector3 vector2 = quaternion * new Vector3(vector.x, 0f, vector.y);
				Box("Pied", new Vector3(x + vector2.x, num + 3f, z + vector2.z), new Vector3(0.22f, 6.6f, 0.22f), mPlanks, g, yaw);
			}
			Box("Plancher", new Vector3(x, num + 5.2f, z), new Vector3(3f, 0.2f, 3f), mPlanks, g, yaw);
			for (int j = 0; j < 4; j++)
			{
				Vector3 vector3 = Quaternion.Euler(0f, yaw + (float)j * 90f, 0f) * new Vector3(0f, 0f, 1.45f);
				Box("Garde-corps", new Vector3(x + vector3.x, num + 5.85f, z + vector3.z), new Vector3(3f, 1.1f, 0.08f), mPlanks, g, yaw + (float)j * 90f);
			}
			Box("Toit", new Vector3(x, num + 7.6f, z), new Vector3(3.4f, 0.12f, 3.4f), (mRoof != null) ? mRoof : mPlanks, g, yaw);
			for (int k = 0; k < 8; k++)
			{
				Vector3 vector4 = quaternion * new Vector3(0f, 0f, -1.6f);
				Box("Échelon", new Vector3(x + vector4.x, num + 0.5f + (float)k * 0.62f, z + vector4.z), new Vector3(0.6f, 0.06f, 0.06f), mPlanks, g, yaw, col: false);
			}
			Vector3 vector5 = quaternion * new Vector3(0f, 0f, -1.6f);
			Box("Échelle", new Vector3(x + vector5.x, num + 2.6f, z + vector5.z), new Vector3(0.7f, 5.4f, 0.1f), mPlanks, g, yaw, col: true, -6f).GetComponent<MeshRenderer>().enabled = false;
			SoldierPosts.Add(new Post
			{
				pos = new Vector3(x, num + 5.35f, z),
				yaw = yaw,
				hostile = hostile,
				zone = zone
			});
			return num + 5.3f;
		}

		private void Sandbags(float x, float z, float yaw, Transform g)
		{
			float num = SolAt(x, z);
			for (int i = 0; i < 2; i++)
			{
				for (int j = 0; j < 2; j++)
				{
					Vector3 vector = Quaternion.Euler(0f, yaw, 0f) * new Vector3((float)i * 0.08f, 0f, ((float)j - 0.5f) * 0.3f);
					PropLibrary.Spawn("bh_sacs_sable", new Vector3(x + vector.x, num - 0.04f + (float)i * 0.38f, z + vector.z), yaw + (float)j * 180f, 2f - (float)i * 0.15f, g, i == 0 && j == 0, byHeight: false, Hide);
				}
			}
			footprints.Add(new Rect(x - 1.2f, z - 1.2f, 2.4f, 2.4f));
		}

		private void Floodlight(Vector3 at, float yaw, Transform g)
		{
			Box("Mât", at + Vector3.up * 3f, new Vector3(0.15f, 6f, 0.15f), mMetal, g, yaw);
			Box("Projecteur", at + Vector3.up * 6f, new Vector3(0.6f, 0.4f, 0.3f), mMetal, g, yaw, col: false);
			GameObject gameObject = new GameObject("Projecteur (lumière)");
			gameObject.hideFlags = Hide;
			gameObject.transform.SetParent(g, worldPositionStays: false);
			gameObject.transform.position = at + Vector3.up * 5.9f;
			gameObject.transform.rotation = Quaternion.Euler(35f, yaw, 0f);
			Lights.Spot(gameObject, new Color(1f, 0.92f, 0.8f), 0f, 40f, 70f, 40f, shadows: false);
			gameObject.AddComponent<NightLight>().nightIntensity = 9000f;
		}

		private void RoomCrate(Vector3 pos, string place, float yaw, Transform g)
		{
			string id;
			if (place == "salle_rouge" || place == "salle_bleue")
			{
				id = "wooden_military_crate";
			}
			else
			{
				id = (PropLibrary.Has("wooden_military_crate") ? "wooden_military_crate" : "ammo_box");
			}
			GameObject gameObject = PropLibrary.Spawn(id, pos, yaw, 1.1f, g, collider: true, byHeight: false, Hide);
			if (!(gameObject == null))
			{
				gameObject.name = "Caisse (" + place + ")";
				gameObject.AddComponent<LootCrate>().table = LootCrate.TableFor(place);
				Crates.Add(gameObject.transform);
			}
		}

		private void Room(Vector3 c, float w, float d, float h, float yaw, Material m, Transform g, int level, string place, int crates, bool roof = true)
		{
			Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
			Box("Mur", P(0f, h / 2f, d / 2f), new Vector3(w, h, 0.35f), m, g, yaw);
			Box("Mur", P((0f - w) / 2f, h / 2f, 0f), new Vector3(0.35f, h, d), m, g, yaw);
			Box("Mur", P(w / 2f, h / 2f, 0f), new Vector3(0.35f, h, d), m, g, yaw);
			float num = (w - 1.6f) / 2f;
			Box("Mur", P((0f - w) / 2f + num / 2f, h / 2f, (0f - d) / 2f), new Vector3(num, h, 0.35f), m, g, yaw);
			Box("Mur", P(w / 2f - num / 2f, h / 2f, (0f - d) / 2f), new Vector3(num, h, 0.35f), m, g, yaw);
			Box("Linteau", P(0f, (h + 2.4f) / 2f, (0f - d) / 2f), new Vector3(1.6f, h - 2.4f, 0.35f), m, g, yaw);
			if (roof)
			{
				Box("Plafond", P(0f, h + 0.15f, 0f), new Vector3(w + 0.4f, 0.3f, d + 0.4f), m, g, yaw);
			}
			Box("Sol", P(0f, -0.1f, 0f), new Vector3(w, 0.25f, d), m, g, yaw);
			if (c.y - HeightAt(c.x, c.z) < 0.5f)
			{
				Perron(g, P(0f, 0.03f, (0f - d) / 2f - 0.17f), rot);
			}
			footprints.Add(new Rect(c.x - Mathf.Max(w, d) / 2f - 1f, c.z - Mathf.Max(w, d) / 2f - 1f, Mathf.Max(w, d) + 2f, Mathf.Max(w, d) + 2f));
			CardDoor cardDoor = Box("Porte blindée", P(0f, 1.2f, (0f - d) / 2f), new Vector3(1.6f, 2.4f, 0.2f), mMetal, g, yaw).AddComponent<CardDoor>();
			cardDoor.level = level;
			cardDoor.index = CardDoors.Count;
			CardDoors.Add(cardDoor);
			GameObject gameObject = PropLibrary.Spawn("bh_lecteur", P(1.25f, 1.15f, (0f - d) / 2f - 0.2f), yaw + 180f, 0.12f, g, collider: true, byHeight: false, Hide);
			if (gameObject != null)
			{
				gameObject.name = "Lecteur de carte";
				gameObject.transform.rotation = Quaternion.Euler(0f, yaw + 180f, 0f);
				cardDoor.reader = gameObject.transform;
				gameObject.AddComponent<CardReader>().door = cardDoor;
			}
			GameObject gameObject2 = new GameObject("Voyant")
			{
				hideFlags = Hide
			};
			gameObject2.transform.SetParent(g, worldPositionStays: false);
			gameObject2.transform.position = P(0f, 2.7f, (0f - d) / 2f - 0.3f);
			Lights.Point(gameObject2, CardDoor.LevelColor(level), 120f, 4f, shadows: false);
			cardDoor.lamp = gameObject2.GetComponent<Light>();
			for (int i = 0; i < crates; i++)
			{
				RoomCrate(P((0f - w) / 2f + 1f + (float)i * Mathf.Max(1.3f, (w - 2f) / (float)Mathf.Max(1, crates - 1)), 0f, d / 2f - 0.8f), place, yaw, g);
			}
			Vector3 P(float lx, float ly, float lz)
			{
				return c + rot * new Vector3(lx, ly, lz);
			}
		}

		private void Garde(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform g = Group(p.displayName);
			float x = p.position.x;
			float z = p.position.z;
			float y = p.position.y;
			Fence(p, p.radius * 0.95f, 4f, 0.6f, mBunker, g, 0f, 180f);
			float[] array = new float[4] { 45f, 135f, 225f, 315f };
			foreach (float num in array)
			{
				Vector3 vector = Quaternion.Euler(0f, num, 0f) * Vector3.forward * (p.radius * 0.95f - 4f);
				Watchtower(x + vector.x, z + vector.z, num + 180f, g, hostile: false, p.id);
			}
			array = new float[2] { 0f, 180f };
			foreach (float num2 in array)
			{
				Vector3 vector2 = Quaternion.Euler(0f, num2, 0f) * Vector3.forward;
				Vector3 vector3 = Quaternion.Euler(0f, num2 + 90f, 0f) * Vector3.forward;
				Vector3 vector4 = p.position + vector2 * (p.radius * 0.95f);
				float[] array2 = new float[2] { -1f, 1f };
				foreach (float num3 in array2)
				{
					Vector3 vector5 = vector4 - vector2 * 3f + vector3 * num3 * 4.5f;
					Sandbags(vector5.x, vector5.z, num2 + 90f, g);
					SoldierPosts.Add(new Post
					{
						pos = new Vector3(vector5.x, HeightAt(vector5.x, vector5.z), vector5.z) - vector2 * 1.2f,
						yaw = num2,
						hostile = false,
						zone = p.id
					});
					Floodlight(new Vector3(vector5.x, HeightAt(vector5.x, vector5.z), vector5.z) + vector3 * num3 * 1.5f, num2 + 180f, g);
				}
			}
			TryPlace(p, 20f, 11f, (float x2, float z2) =>
			{
				Hollow("Caserne", x2, z2, 18f, 10f, 4f, mConcrete, mRoof, Usage.Bureau, g);
			}, 60, p.radius * 0.55f);
			for (int num4 = 0; num4 < 4; num4++)
			{
				TryPlace(p, 4.6f, 3.6f, (float num5, float num6) =>
				{
					footprints.Add(new Rect(num5 - 2.3f, num6 - 1.8f, 4.6f, 3.6f));
					Tent(num5, num6, g);
				}, 40, p.radius * 0.7f);
			}
			Fixtures.Add(new Fixture
			{
				kind = "comptoir",
				pos = new Vector3(x, y, z + 4f),
				yaw = 180f
			});
			Fixtures.Add(new Fixture
			{
				kind = "recycleur",
				pos = new Vector3(x - 6f, y, z - 3f),
				yaw = 90f
			});
			Fixtures.Add(new Fixture
			{
				kind = "recycleur",
				pos = new Vector3(x + 6f, y, z - 3f),
				yaw = -90f
			});
			footprints.Add(new Rect(x - 9f, z - 6f, 18f, 12f));
			SoldierPosts.Add(new Post
			{
				pos = new Vector3(x + 2.5f, y, z + 5.5f),
				yaw = 180f,
				hostile = false,
				zone = p.id
			});
			Box("Hélisurface", new Vector3(x, y - 0.1f, z - p.radius * 0.45f), new Vector3(14f, 0.3f, 14f), mConcrete, g);
			footprints.Add(new Rect(x - 7f, z - p.radius * 0.45f - 7f, 14f, 14f));
			Box("Marquage", new Vector3(x, y + 0.06f, z - p.radius * 0.45f), new Vector3(1f, 0.02f, 6f), mRail, g, 0f, col: false);
			Box("Marquage", new Vector3(x - 2f, y + 0.06f, z - p.radius * 0.45f), new Vector3(1f, 0.02f, 6f), mRail, g, 0f, col: false);
			Box("Marquage", new Vector3(x + 2f, y + 0.06f, z - p.radius * 0.45f), new Vector3(1f, 0.02f, 6f), mRail, g, 0f, col: false);
			Box("Marquage", new Vector3(x, y + 0.06f, z - p.radius * 0.45f), new Vector3(5f, 0.02f, 1f), mRail, g, 0f, col: false);
		}

		private void Outpost(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform g = Group(p.displayName);
			float x = p.position.x;
			float z = p.position.z;
			float y = p.position.y;
			for (int i = 0; i < 14; i++)
			{
				float num = (float)i * 360f / 14f;
				if (i % 5 != 0)
				{
					Vector3 vector = Quaternion.Euler(0f, num, 0f) * Vector3.forward * p.radius * 0.9f;
					float x2 = x + vector.x;
					float z2 = z + vector.z;
					if (PropLibrary.Spawn("concrete_road_barrier", new Vector3(x2, HeightAt(x2, z2), z2), num + 90f, 2.6f, g, collider: true, byHeight: false, Hide) == null)
					{
						Box("Barrière", new Vector3(x2, HeightAt(x2, z2) + 0.5f, z2), new Vector3(2.6f, 1.1f, 0.5f), mBarrier, g, num + 90f);
					}
				}
			}
			float num2 = Rnd() * 360f;
			Room(new Vector3(x, y, z), 7f, 5.5f, 3.2f, num2, mBunker, g, 1, "salle_verte", 2);
			float[] array = new float[2] { 60f, 240f };
			foreach (float num3 in array)
			{
				Vector3 vector2 = Quaternion.Euler(0f, num3 + num2, 0f) * Vector3.forward * (p.radius * 0.6f);
				Watchtower(x + vector2.x, z + vector2.z, num3 + num2 + 180f, g, hostile: true, p.id);
			}
			for (int k = 0; k < 2; k++)
			{
				TryPlace(p, 4.6f, 3.6f, (float num5, float num6) =>
				{
					footprints.Add(new Rect(num5 - 2.3f, num6 - 1.8f, 4.6f, 3.6f));
					Tent(num5, num6, g);
				}, 40, p.radius * 0.75f);
			}
			for (int num4 = 0; num4 < 3; num4++)
			{
				TryPlace(p, 2.4f, 2.4f, (float x3, float z3) =>
				{
					Sandbags(x3, z3, Rnd() * 360f, g);
					SoldierPosts.Add(new Post
					{
						pos = new Vector3(x3, HeightAt(x3, z3), z3) + Vector3.right * 1.3f,
						yaw = Rnd() * 360f,
						hostile = true,
						zone = p.id
					});
				}, 40, p.radius * 0.7f);
			}
			TryPlace(p, 2.4f, 2f, (float num5, float num6) =>
			{
				footprints.Add(new Rect(num5 - 1.2f, num6 - 1f, 2.4f, 2f));
				Fixtures.Add(new Fixture
				{
					kind = "recycleur",
					pos = new Vector3(num5, HeightAt(num5, num6), num6),
					yaw = Rnd() * 360f
				});
			}, 40, p.radius * 0.6f);
			Floodlight(new Vector3(x + 4f, HeightAt(x + 4f, z + 4f), z + 4f), 45f, g);
		}

		private void Bunker(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform g = Group(p.displayName);
			float x = p.position.x;
			float z = p.position.z;
			float y = p.position.y;
			float yaw = Rnd() * 360f;
			Room(new Vector3(x, y, z), 14f, 11f, 4.2f, yaw, mBunker, g, 2, "salle_bleue", 2);
			Room(new Vector3(x, y, z) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, 2.2f), 7f, 4.5f, 3.2f, yaw, mBunker, g, 3, "salle_rouge", 3);
			SoldierPosts.Add(new Post
			{
				pos = new Vector3(x, y, z) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(-4.5f, 0f, -3f),
				yaw = yaw + 180f,
				hostile = true,
				zone = p.id
			});
			SoldierPosts.Add(new Post
			{
				pos = new Vector3(x, y, z) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(4.5f, 0f, -3f),
				yaw = yaw + 180f,
				hostile = true,
				zone = p.id
			});
			for (int i = 0; i < 3; i++)
			{
				TryPlace(p, 2.4f, 2.4f, (float x2, float z2) =>
				{
					Sandbags(x2, z2, yaw + 90f, g);
					SoldierPosts.Add(new Post
					{
						pos = new Vector3(x2, HeightAt(x2, z2), z2) + Vector3.forward * 1.3f,
						yaw = Rnd() * 360f,
						hostile = true,
						zone = p.id
					});
				}, 40, p.radius * 0.8f);
			}
			Vector3 vector = Quaternion.Euler(0f, yaw + 120f, 0f) * Vector3.forward * (p.radius * 0.7f);
			Watchtower(x + vector.x, z + vector.z, yaw, g, hostile: true, p.id);
			Tower("Bouche d'aération", x + 9f, z - 9f, 0.6f, 3f, mBunker, g);
		}

		private void Cargo(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform g = Group(p.displayName);
			float x = 1f;
			float z = 0f;
			float num = 1E+09f;
			for (int i = 0; i < 24; i++)
			{
				float num2 = Mathf.Cos((float)i * 0.2618f);
				float num3 = Mathf.Sin((float)i * 0.2618f);
				float num4 = HeightAt(p.position.x + num2 * 60f, p.position.z + num3 * 60f);
				if (num4 < num)
				{
					num = num4;
					x = num2;
					z = num3;
				}
			}
			Vector3 vector = new Vector3(x, 0f, z);
			float y = Quaternion.LookRotation(vector).eulerAngles.y;
			Quaternion rot = Quaternion.Euler(0f, y, 0f);
			Vector3 mid = p.position + vector * 34f;
			Quaternion gite = Quaternion.AngleAxis(3f, rot * Vector3.forward);
			Vector3 quille = new Vector3(mid.x, 1f, mid.z);
			Box("Coque", P(0f, 1f, 0f), new Vector3(14f, 12f, 72f), mHull, g, y, col: true);
			Box("Proue", P(0f, 1f, -39f), new Vector3(9.8f, 12f, 6f), mHull, g, y, col: true);
			Box("Pont", P(0f, 7.05f, 0f), new Vector3(13.6f, 0.12f, 71.6f), mDeck, g, y, col: false);
			for (int j = -1; j <= 1; j += 2)
			{
				Box("Bastingage", P((float)j * 6.9f, 7.6f, 0f), new Vector3(0.12f, 1.1f, 72f), mRail, g, y, col: true);
			}
			Box("Château", P(0f, 12f, 29f), new Vector3(13f, 10f, 10f), mDeck, g, y, col: true);
			Box("Passerelle de commandement", P(0f, 18f, 29f), new Vector3(16f, 2.4f, 5f), mDeck, g, y, col: true);
			Box("Vitres", P(0f, 18.3f, 26.45f), new Vector3(15.8f, 1f, 0.05f), mRed, g, y, col: false).GetComponent<MeshRenderer>().sharedMaterial = mBunker;
			Room(P(0f, 7.05f, 21.5f), 6f, 4.5f, 3f, y + 180f, mDeck, g, 2, "salle_bleue", 2);
			for (int k = 0; k < 12; k++)
			{
				float lx = (float)(k % 3 - 1) * 3.4f;
				float lz = -28f + (float)(k / 3) * 7.5f;
				if (k != 4)
				{
					Box("Conteneur", P(lx, 8.35f, lz), new Vector3(2.5f, 2.6f, 6.2f), mContainers[rng.Next(3)], g, y, col: true);
					if (k % 2 == 0)
					{
						Box("Conteneur", P(lx, 10.95f, lz), new Vector3(2.5f, 2.6f, 6.2f), mContainers[rng.Next(3)], g, y, col: true);
					}
				}
			}
			Fixtures.Add(new Fixture
			{
				kind = "caisse_verrouillee",
				pos = Penche(P(0f, 7.13f, -20.5f)),
				yaw = y
			});
			for (int l = 0; l < 4; l++)
			{
				RoomCrate(P((float)((l % 2 != 0) ? 1 : (-1)) * 5.6f, 7.1f, -30f + (float)l * 12f), "cargo", y, g);
			}
			// la gîte s'applique d'un coup à tout le navire : pont, cabines, conteneurs et caisses restent posés les uns sur les autres
			foreach (Transform t in g)
			{
				t.SetPositionAndRotation(quille + gite * (t.position - quille), gite * t.rotation);
			}
			Vector3 vector2 = p.position - vector * 4f;
			float y2 = HeightAt(vector2.x, vector2.z);
			Vector3 vector3 = P(0f, 7f, -35f);
			Vector3 forward = vector3 - new Vector3(vector2.x, y2, vector2.z);
			float magnitude = forward.magnitude;
			Box("Rampe", (vector3 + new Vector3(vector2.x, y2, vector2.z)) / 2f, new Vector3(3f, 0.3f, magnitude), mDeck, g).transform.rotation = Quaternion.LookRotation(forward);
			for (int m = 0; m < 6; m++)
			{
				SoldierPosts.Add(new Post
				{
					pos = Penche(P((float)((m % 2 != 0) ? 1 : (-1)) * 4.6f, 7.15f, -26f + (float)m * 9f)),
					yaw = y + 180f,
					hostile = true,
					zone = p.id
				});
			}
			footprints.Add(new Rect(mid.x - 45f, mid.z - 45f, 90f, 90f));
			Vector3 Penche(Vector3 v)
			{
				return quille + gite * (v - quille);
			}
			Vector3 P(float x2, float ly, float z2)
			{
				return new Vector3(mid.x, 0f, mid.z) + rot * new Vector3(x2, ly, z2);
			}
		}

		private void Platform(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform transform = Group(p.displayName);
			Vector3 position = p.position;
			float num = 10f;
			float num2 = 16.5f;
			Vector3 vector = (Shores.TryGetValue(p.id, out var value) ? value : position);
			Vector2[] array = new Vector2[4]
			{
				new Vector2(-12f, -12f),
				new Vector2(12f, -12f),
				new Vector2(-12f, 12f),
				new Vector2(12f, 12f)
			};
			for (int i = 0; i < array.Length; i++)
			{
				Vector2 vector2 = array[i];
				GameObject gameObject = new GameObject("Pilier");
				gameObject.hideFlags = Hide;
				gameObject.transform.SetParent(transform, worldPositionStays: false);
				gameObject.transform.position = new Vector3(position.x + vector2.x, -30f, position.z + vector2.y);
				gameObject.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Cylinder(1.3f, 30f + num);
				gameObject.AddComponent<MeshRenderer>().sharedMaterial = mRail;
				CapsuleCollider capsuleCollider = gameObject.AddComponent<CapsuleCollider>();
				capsuleCollider.radius = 1.3f;
				capsuleCollider.height = 30f + num;
				capsuleCollider.center = new Vector3(0f, (30f + num) / 2f, 0f);
			}
			Box("Pont inférieur", new Vector3(position.x, num - 0.3f, position.z), new Vector3(32f, 0.6f, 32f), mDeck, transform);
			Box("Pont supérieur", new Vector3(position.x + 5f, num2 - 0.3f, position.z + 5f), new Vector3(20f, 0.6f, 20f), mDeck, transform);
			for (int j = 0; j < 4; j++)
			{
				Vector3 vector3 = Quaternion.Euler(0f, (float)j * 90f, 0f) * Vector3.forward;
				Box("Garde-corps", new Vector3(position.x, num + 0.55f, position.z) + vector3 * 15.9f, new Vector3(32f, 1.1f, 0.1f), mRail, transform, (float)j * 90f);
			}
			array = new Vector2[4]
			{
				new Vector2(-4f, -4f),
				new Vector2(14f, -4f),
				new Vector2(-4f, 14f),
				new Vector2(14f, 14f)
			};
			for (int i = 0; i < array.Length; i++)
			{
				Vector2 vector4 = array[i];
				Box("Poteau", new Vector3(position.x + vector4.x, (num + num2) / 2f - 0.3f, position.z + vector4.y), new Vector3(0.6f, num2 - num, 0.6f), mRail, transform);
			}
			Vector3 vector5 = new Vector3(position.x - 10f, num, position.z + 8f);
			Vector3 vector6 = new Vector3(position.x - 5f, num2, position.z + 8f);
			Vector3 forward = vector6 - vector5;
			Box("Escalier", (vector5 + vector6) / 2f, new Vector3(2f, 0.25f, 0.1f), mDeck, transform).transform.localScale = Vector3.one;
			Box("Escalier", (vector5 + vector6) / 2f + Vector3.left * 0f, new Vector3(2.2f, 0.25f, forward.magnitude + 0.5f), mDeck, transform).transform.rotation = Quaternion.LookRotation(forward);
			Tower("Torchère", position.x + 13f, position.z - 13f, 0.5f, 22f, mRail, transform);
			Transform transform2 = transform.Find("Torchère");
			if (transform2 != null)
			{
				transform2.position = new Vector3(position.x + 13f, num - 0.8f, position.z - 13f);
			}
			Box("Grue (fût)", new Vector3(position.x - 12f, num + 6f, position.z - 12f), new Vector3(1.4f, 12f, 1.4f), mRail, transform);
			Box("Grue (flèche)", new Vector3(position.x - 5f, num + 12f, position.z - 12f), new Vector3(16f, 0.8f, 0.8f), mRail, transform, 0f, col: false, 0f, -12f);
			Room(new Vector3(position.x - 6f, num, position.z - 4f), 7f, 5f, 3.2f, 180f, mDeck, transform, 2, "salle_bleue", 2);
			Fixtures.Add(new Fixture
			{
				kind = "caisse_verrouillee",
				pos = new Vector3(position.x + 9f, num2, position.z + 9f),
				yaw = 30f
			});
			Fixtures.Add(new Fixture
			{
				kind = "recycleur",
				pos = new Vector3(position.x + 8f, num, position.z - 10f),
				yaw = 0f
			});
			for (int k = 0; k < 3; k++)
			{
				RoomCrate(new Vector3(position.x + 2f + (float)k * 3f, num, position.z - 13.5f), "plateforme", 0f, transform);
			}
			SoldierPosts.Add(new Post
			{
				pos = new Vector3(position.x + 2f, num2, position.z + 2f),
				yaw = 225f,
				hostile = true,
				zone = p.id
			});
			SoldierPosts.Add(new Post
			{
				pos = new Vector3(position.x + 12f, num2, position.z + 12f),
				yaw = 45f,
				hostile = true,
				zone = p.id
			});
			array = new Vector2[4]
			{
				new Vector2(-12f, 4f),
				new Vector2(10f, -6f),
				new Vector2(0f, -12f),
				new Vector2(-2f, 10f)
			};
			for (int i = 0; i < array.Length; i++)
			{
				Vector2 vector7 = array[i];
				SoldierPosts.Add(new Post
				{
					pos = new Vector3(position.x + vector7.x, num, position.z + vector7.y),
					yaw = Rnd() * 360f,
					hostile = true,
					zone = p.id
				});
			}
			Vector3 vector8 = new Vector3(vector.x, Mathf.Max(HeightAt(vector.x, vector.z), 0.5f) + 0.2f, vector.z);
			Vector3 vector9 = new Vector3(position.x, num - 0.3f, position.z) + (vector8 - new Vector3(position.x, num, position.z)).normalized * 16f;
			vector9.y = num - 0.3f;
			Vector3 vector10 = vector9 - vector8;
			int num3 = Mathf.CeilToInt(new Vector2(vector10.x, vector10.z).magnitude / 12f);
			for (int l = 0; l < num3; l++)
			{
				Vector3 vector11 = vector8 + vector10 * ((float)l / (float)num3);
				Vector3 vector12 = vector8 + vector10 * ((float)(l + 1) / (float)num3);
				Vector3 vector13 = (vector11 + vector12) / 2f;
				Vector3 forward2 = vector12 - vector11;
				Box("Passerelle", vector13, new Vector3(2.4f, 0.3f, forward2.magnitude + 0.1f), mDeck, transform).transform.rotation = Quaternion.LookRotation(forward2);
				float[] array2 = new float[2] { -1.15f, 1.15f };
				foreach (float x in array2)
				{
					Box("Rambarde", vector13 + Quaternion.LookRotation(forward2) * new Vector3(x, 0.6f, 0f), new Vector3(0.06f, 1f, forward2.magnitude), mRail, transform).transform.rotation = Quaternion.LookRotation(forward2);
				}
				if (l % 2 == 0 && HeightAt(vector13.x, vector13.z) < 0f)
				{
					GameObject gameObject2 = new GameObject("Pilotis");
					gameObject2.hideFlags = Hide;
					gameObject2.transform.SetParent(transform, worldPositionStays: false);
					float num4 = HeightAt(vector13.x, vector13.z) - 2f;
					gameObject2.transform.position = new Vector3(vector13.x, num4, vector13.z);
					gameObject2.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Cylinder(0.35f, vector13.y - num4);
					gameObject2.AddComponent<MeshRenderer>().sharedMaterial = mRail;
				}
			}
			footprints.Add(new Rect(vector.x - 4f, vector.z - 4f, 8f, 8f));
		}

		private void Farm(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform g = Group(p.displayName);
			TryPlace(p, 13f, 10f, (float x2, float z2) =>
			{
				Hollow("Ferme", x2, z2, 12f, 9f, 6f, mPlaster, mRoof, Usage.Maison, g);
			}, 60, p.radius * 0.5f);
			TryPlace(p, 17f, 11f, (float x2, float z2) =>
			{
				Hollow("Grange", x2, z2, 16f, 10f, 7f, mPlanks, mRoof, Usage.Entrepot, g);
			}, 60, p.radius * 0.7f);
			TryPlace(p, 6.6f, 6.6f, (float x2, float z2) =>
			{
				Tower("Silo", x2, z2, 2.6f, 11f, mSilo, g);
			});
			for (int num = 0; num < 10; num++)
			{
				float num2 = (float)num * 36f;
				Vector3 vector = Quaternion.Euler(0f, num2, 0f) * Vector3.forward * p.radius;
				float x = p.position.x + vector.x;
				float z = p.position.z + vector.z;
				if (num % 4 != 0)
				{
					Cloture(x, z, num2, 8f, 0.5f, 0.9f, g);
				}
			}
		}

		private void Village(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform g = Group(p.displayName);
			Material[] array = new Material[3] { mPlaster, mBrick, mConcrete };
			for (int i = 0; i < 9; i++)
			{
				float w = 7f + Rnd() * 4f;
				float d = 7f + Rnd() * 4f;
				float h = 3.2f * (float)(1 + rng.Next(2));
				Material s = array[rng.Next(3)];
				TryPlace(p, w, d, (float x, float z) =>
				{
					Hollow("Maison", x, z, w, d, h, s, mRoof, Usage.Maison, g);
				});
			}
			TryPlace(p, 4f, 4f, (float x, float z) =>
			{
				Tower("Clocher", x, z, 1.8f, 16f, mBrick, g);
			}, 60, p.radius * 0.4f);
		}

		private void Quarry(Poi p)
		{
			if (p == null)
			{
				return;
			}
			Transform g = Group(p.displayName);
			TryPlace(p, 7f, 6f, (float x, float z) =>
			{
				Hollow("Cabane de chantier", x, z, 6f, 5f, 3f, mMetal, mRoof, Usage.Atelier, g);
			}, 60, p.radius * 0.5f);
			for (int num = 0; num < 8; num++)
			{
				TryPlace(p, 3f, 3f, (float x, float z) =>
				{
					PropLibrary.Spawn("boulder_01", new Vector3(x, HeightAt(x, z) - 0.3f, z), Rnd() * 360f, 3f + Rnd() * 2.5f, g, collider: true, byHeight: false, Hide);
					footprints.Add(new Rect(x - 2f, z - 2f, 4f, 4f));
				}, 30, p.radius);
			}
		}

		private void Start()
		{
			if (Application.isPlaying && !(UnityEngine.Object.FindAnyObjectByType<NetBoot>() != null))
			{
				if (randomSeedOnPlay)
				{
					seed = UnityEngine.Random.Range(1, 99999);
				}
				Generate();
			}
		}

		private static float Smooth(float a, float b, float x)
		{
			float num = Mathf.Clamp01((x - a) / (b - a));
			return num * num * (3f - 2f * num);
		}

		private float N(float x, float z, float wavelength, float off)
		{
			return Mathf.PerlinNoise(x / wavelength + off + ox, z / wavelength + off * 0.71f + oz) * 2f - 1f;
		}

		private float Fbm(float x, float z, float wavelength, int oct, float off)
		{
			float num = 0f;
			float num2 = 0.5f;
			float num3 = 0f;
			float num4 = wavelength;
			for (int i = 0; i < oct; i++)
			{
				num += num2 * N(x, z, num4, off + (float)i * 17.3f);
				num3 += num2;
				num2 *= 0.5f;
				num4 /= 2.03f;
			}
			return Mathf.Clamp(num / num3 * 1.7f, -1f, 1f);
		}

		private float Gi(float w)
		{
			return Mathf.Clamp((w + half) / Cell, 0f, (float)heightRes - 1.001f);
		}

		public float HeightAt(float x, float z)
		{
			if (hm == null)
			{
				return 0f;
			}
			float num = Gi(x);
			float num2 = Gi(z);
			int num3 = (int)num;
			int num4 = (int)num2;
			float t = num - (float)num3;
			float t2 = num2 - (float)num4;
			return Mathf.Lerp(Mathf.Lerp(hm[num4, num3], hm[num4, num3 + 1], t), Mathf.Lerp(hm[num4 + 1, num3], hm[num4 + 1, num3 + 1], t), t2);
		}

		public float SlopeAtPublic(float x, float z)
		{
			return SlopeAt(x, z);
		}

		private float SlopeAt(float x, float z)
		{
			float cell = Cell;
			return new Vector2(HeightAt(x + cell, z) - HeightAt(x - cell, z), HeightAt(x, z + cell) - HeightAt(x, z - cell)).magnitude / (2f * cell);
		}

		public Biome BiomeAt(float x, float z)
		{
			if (biome == null)
			{
				return Biome.Forest;
			}
			int num = Mathf.Clamp((int)((x + half) / size * (float)alphaRes), 0, alphaRes - 1);
			int num2 = Mathf.Clamp((int)((z + half) / size * (float)alphaRes), 0, alphaRes - 1);
			return (Biome)biome[num2, num];
		}

		internal float RoadDistAt(float x, float z)
		{
			int num = Mathf.Clamp((int)((x + half) / size * (float)alphaRes), 0, alphaRes - 1);
			int num2 = Mathf.Clamp((int)((z + half) / size * (float)alphaRes), 0, alphaRes - 1);
			return roadDist[num2, num];
		}

		private Poi PoiNear(float x, float z, float margin)
		{
			foreach (Poi poi in Pois)
			{
				if (new Vector2(poi.position.x - x, poi.position.z - z).magnitude < poi.radius + margin)
				{
					return poi;
				}
			}
			return SurPlan(x, z);
		}

		public Poi PoiAt(Vector3 pos, float margin = 8f)
		{
			foreach (Poi poi in Pois)
			{
				if (new Vector2(poi.position.x - pos.x, poi.position.z - pos.z).magnitude < poi.radius + margin || (plans.TryGetValue(poi.id, out Plan q) && Dedans(q, pos, margin - 6f)))
				{
					return poi;
				}
			}
			return null;
		}

		private float Rnd()
		{
			return (float)rng.NextDouble();
		}

		private static Material Mat(Texture2D tex, Color tint, float smoothness = 0.08f, Texture2D normal = null, float metallic = 0f)
		{
			Material material = Mats.Lit(tint, smoothness, metallic);
			Mats.Albedo(material, tex);
			Mats.Normal(material, normal);
			return material;
		}

		private static Material CutoutMat(Texture2D tex, Color tint)
		{
			Material material = Mat(tex, tint, 0.05f);
			Mats.Cutout(material, 0.38f);
			Mats.SameNormalBothSides(material);
			return material;
		}

		private void Clear()
		{
			Transform transform = base.transform.Find("Monde généré");
			while (transform != null)
			{
				transform.parent = null;
				if (Application.isPlaying)
				{
					UnityEngine.Object.Destroy(transform.gameObject);
				}
				else
				{
					UnityEngine.Object.DestroyImmediate(transform.gameObject);
				}
				transform = base.transform.Find("Monde généré");
			}
			Pois.Clear();
			Roads.Clear();
			Openings.Clear();
			Crates.Clear();
			Rocks.Clear();
			Ores.Clear();
			Barrels.Clear();
			Sulfur.Clear();
			Berries.Clear();
			Mushrooms.Clear();
			Amanitas.Clear();
			Nettles.Clear();
			footprints.Clear();
			batis.Clear();
			ruines.Clear();
			dalles.Clear();
			nBloc = 0;
		}

		/// Règles de génération actuelles. Une ancienne sauvegarde garde les siennes, sinon ses arbres et ses caisses changeraient de place. Bit 2 (valeur 4) : né avec la troisième passe des lieux, rien à épargner (voir Epargner).
		public const int Monde = 6;

		internal int monde = Monde;

		private int generatedMonde = -1;

		public void Prepare(int graine, int regles)
		{
			if (GeneratedSeed != graine || generatedMonde != regles)
			{
				seed = graine;
				monde = regles;
				Generate();
				generatedMonde = regles;
			}
		}

		[ContextMenu("Générer l'île")]
		public void Generate()
		{
			Clear();
			Vitres.Clear();
			GeneratedSeed = -1;
			GameObject gameObject = new GameObject("Monde généré")
			{
				hideFlags = Hide
			};
			_root = gameObject.transform;
			_root.SetParent(transform, worldPositionStays: false);
			rng = new System.Random(seed);
			ox = Rnd() * 4000f;
			oz = Rnd() * 4000f;
			K = size / 800f;
			half = size / 2f;
			BuildHeights();
			PickPois();
			BuildRoads();
			BuildMaterials();
			TerrainData td = BuildTerrain();
			BuildWater();
			BuildPlaces();
			BuildZones();
			Completer();
			Ancrer();
			BuildVegetation(td);
			BuildCrates();
			BuildDressing();
			BuildOres();
			BuildForage(td);
			BuildWilds(td);
			Garnir();
			BuildMap();
			if (ControleMonde.On)
			{
				ControleMonde.Ecrire(_root, this);
			}
			MergeAll();
			GeneratedSeed = seed;
			generatedMonde = monde;
			RuePluie.Creer(this, _root);
			PluieIle.Creer(this, _root);
			LampesIle.Creer(this, _root);
			LueursIle.Creer(this, _root);
			ImageIle.Creer(this, _root);
			ImpactsIle.Creer(_root);
		}

		private void BuildHeights()
		{
			int num = heightRes;
			hm = new float[num, num];
			float[,] array = new float[num, num];
			for (int i = 0; i < num; i++)
			{
				for (int j = 0; j < num; j++)
				{
					float num2 = 0f - half + (float)j * Cell;
					float num3 = 0f - half + (float)i * Cell;
					float num4 = num2 / size;
					float num5 = num3 / size;
					float x = Mathf.Sqrt(num4 * num4 + num5 * num5) * 2f + Fbm(num2, num3, 170f * K, 3, 3f) * 0.3f;
					float num6 = Smooth(0.95f, 0.42f, x);
					float num7 = 0.5f + Fbm(num2, num3, 140f * K, 5, 10f) * 0.95f;
					float num8 = Smooth(0f, 0.42f, Fbm(num2, num3, 250f * K, 2, 50f) * 0.9f + num5 * 0.75f - 0.08f);
					float f = Mathf.Max(0f, 1f - Mathf.Abs(Fbm(num2, num3, 95f * K, 4, 80f)) * 2.2f);
					float num9 = Smooth(0.3f, 0.5f, N(num2, num3, 105f * K, 200f)) * (1f - num8) * 10f;
					hm[i, j] = num6 * (4f + num7 * 13f + num8 * Mathf.Pow(f, 1.5f) * 50f - num9) - (1f - num6) * 10f - 1.6f + Fbm(num2, num3, 17f, 2, 300f) * 0.6f * num6;
					array[i, j] = num8 * num6;
				}
			}
			Oases();
			for (int k = 0; k < 4; k++)
			{
				float[,] array2 = (float[,])hm.Clone();
				for (int l = 1; l < num - 1; l++)
				{
					for (int m = 1; m < num - 1; m++)
					{
						float num10 = array[l, m];
						if (!(num10 < 0.05f))
						{
							float b = (array2[l - 1, m - 1] + array2[l - 1, m] + array2[l - 1, m + 1] + array2[l, m - 1] + array2[l, m] + array2[l, m + 1] + array2[l + 1, m - 1] + array2[l + 1, m] + array2[l + 1, m + 1]) / 9f;
							hm[l, m] = Mathf.Lerp(array2[l, m], b, Mathf.Clamp01(num10 * 1.3f));
						}
					}
				}
			}
		}

		private float Temp(float x, float z, float h)
		{
			return 0.56f - z / size * 1.05f + Fbm(x, z, 210f * K, 2, 300f) * 0.1f - Mathf.Max(0f, h) / 110f;
		}

		private void Oases()
		{
			OasisList.Clear();
			int num = heightRes;
			int i = 0;
			int num2 = 0;
			for (; i < 400; i++)
			{
				if (num2 >= Mathf.RoundToInt(5f * Area))
				{
					break;
				}
				float num3 = (Rnd() - 0.5f) * size * 0.8f;
				float num4 = (Rnd() - 0.5f) * size * 0.8f;
				float num5 = HeightAt(num3, num4);
				if (num5 < 3f || num5 > 25f || Temp(num3, num4, num5) < 0.74f)
				{
					continue;
				}
				bool flag = true;
				foreach (Vector3 oasis in OasisList)
				{
					if (new Vector2(oasis.x - num3, oasis.z - num4).magnitude < 150f)
					{
						flag = false;
					}
				}
				if (!flag)
				{
					continue;
				}
				float num6 = 13f + Rnd() * 9f;
				int num7 = Mathf.RoundToInt(Gi(num3));
				int num8 = Mathf.RoundToInt(Gi(num4));
				int num9 = Mathf.CeilToInt(num6 * 1.8f / Cell);
				for (int j = Mathf.Max(0, num8 - num9); j <= Mathf.Min(num - 1, num8 + num9); j++)
				{
					for (int k = Mathf.Max(0, num7 - num9); k <= Mathf.Min(num - 1, num7 + num9); k++)
					{
						float magnitude = new Vector2(0f - half + (float)k * Cell - num3, 0f - half + (float)j * Cell - num4).magnitude;
						hm[j, k] = Mathf.Lerp(hm[j, k], Mathf.Min(hm[j, k], -1.4f + magnitude / num6 * 2.2f), Smooth(num6 * 1.8f, num6 * 0.6f, magnitude));
					}
				}
				OasisList.Add(new Vector3(num3, 0f, num4));
				num2++;
			}
		}

		private float Moist(float x, float z)
		{
			return 0.5f + Fbm(x, z, 160f * K, 3, 400f) * 0.75f;
		}

		private void PickPois()
		{
			(string, string, float)[] array = new (string, string, float)[38]
			{
				("camp", "Camp de quarantaine", 28f),
				("helix", "Complexe Helix Biotech", 40f),
				("port", "Port de pêche", 34f),
				("radio", "Station radio", 20f),
				("harlow", "Ville de Harlow", 62f),
				("hopital", "Hôpital St-Agnes", 38f),
				("usine", "Usine chimique", 44f),
				("garde", "Base de la Garde", 52f),
				("avant_poste_n", "Avant-poste Nord", 28f),
				("avant_poste_s", "Avant-poste Sud", 28f),
				("bunker", "Bunker de Vauclair", 30f),
				("cargo", "Cargo échoué", 46f),
				("plateforme", "Plateforme Delta-7", 30f),
				("ferme", "Ferme des Aulnes", 34f),
				("village", "Hameau de Morvan", 46f),
				("carriere", "Carrière Saint-Roch", 40f),
				("nomades", "Camp des Nomades", 44f),
				("pecheurs", "Village de pêcheurs", 34f),
				("ranch", "Ranch des Trois-Chênes", 38f),
				("aerodrome", "Aérodrome de Valmont", 72f),
				("lancement", "Site de lancement Orion", 72f),
				("centrale", "Centrale électrique", 56f),
				("gare", "Gare de triage", 56f),
				("epuration", "Station d'épuration", 44f),
				("excavatrice", "Excavatrice géante", 46f),
				("terminal", "Terminal maritime", 50f),
				("petite_plateforme", "Plateforme Delta-3", 22f),
				("supermarche", "Supermarché", 32f),
				("station_n", "Station-service du col", 22f),
				("station_s", "Station-service des dunes", 22f),
				("phare", "Phare de la Pointe", 20f),
				("antenne", "Antenne satellite", 28f),
				("decharge", "Décharge", 36f),
				("dome", "Le Dôme", 26f),
				("metro_n", "Station de métro Nord", 14f),
				("metro_e", "Station de métro Est", 14f),
				("metro_o", "Station de métro Ouest", 14f),
				("labo", "Laboratoire sous-marin Abysse", 20f)
			};
			if (DebugSkip == 2)
			{
				array = Array.FindAll(array, ((string id, string name, float r) d) => d.r != 0f && Array.IndexOf(new string[7] { "camp", "helix", "port", "radio", "harlow", "hopital", "usine" }, d.id) >= 0);
			}
			List<Cand> list = new List<Cand>();
			for (int num = 12; num < heightRes - 12; num += 8)
			{
				for (int num2 = 12; num2 < heightRes - 12; num2 += 8)
				{
					float num3 = 0f - half + (float)num2 * Cell;
					float num4 = 0f - half + (float)num * Cell;
					float num5 = hm[num, num2];
					if (num5 < 1.2f)
					{
						continue;
					}
					float num6 = 0f;
					bool coast = false;
					for (int num7 = 0; num7 < 8; num7++)
					{
						float num8 = Mathf.Cos((float)num7 * 0.785f);
						float num9 = Mathf.Sin((float)num7 * 0.785f);
						num6 = Mathf.Max(num6, Mathf.Abs(HeightAt(num3 + num8 * 30f, num4 + num9 * 30f) - num5), Mathf.Abs(HeightAt(num3 + num8 * 15f, num4 + num9 * 15f) - num5));
						if (HeightAt(num3 + num8 * 55f, num4 + num9 * 55f) < -0.3f)
						{
							coast = true;
						}
					}
					list.Add(new Cand
					{
						x = num3,
						z = num4,
						h = num5,
						flat = num6,
						coast = coast,
						dc = Mathf.Sqrt(num3 * num3 + num4 * num4)
					});
				}
			}
			Vector3 vector = Vector3.zero;
			(string, string, float)[] array2 = array;
			for (int num10 = 0; num10 < array2.Length; num10++)
			{
				(string, string, float) tuple = array2[num10];
				Cand cand = default;
				float num11 = float.NegativeInfinity;
				bool flag = false;
				int num12 = 1;
				while (num12 >= 0 && !flag)
				{
					float[] array3 = new float[3] { 190f, 140f, 100f };
					foreach (float num14 in array3)
					{
						foreach (Cand item in list)
						{
							bool flag2 = true;
							foreach (Poi poi4 in Pois)
							{
								if (new Vector2(poi4.position.x - item.x, poi4.position.z - item.z).magnitude < num14)
								{
									flag2 = false;
									break;
								}
							}
							if (!flag2)
							{
								continue;
							}
							float magnitude = new Vector2(item.x - vector.x, item.z - vector.z).magnitude;
							bool flag3;
							float num15;
							switch (tuple.Item1)
							{
							case "camp":
							{
								float num17 = Temp(item.x, item.z, item.h);
								flag3 = item.h > 3f && item.h < 16f && item.flat < 4f && !item.coast && num17 > 0.42f && num17 < 0.64f && Moist(item.x, item.z) > 0.45f;
								num15 = (0f - item.flat) * 2f - item.dc / 45f;
								break;
							}
							case "helix":
								flag3 = item.h > 26f;
								num15 = item.h * 0.2f + magnitude / 50f - item.flat * 0.35f;
								break;
							case "port":
								flag3 = item.h > 1.3f && item.h < 6f && item.coast;
								num15 = 0f - item.flat - item.h * 0.3f;
								break;
							case "radio":
								flag3 = item.h > 16f && item.h < 50f;
								num15 = item.h * 0.3f - item.flat * 0.5f;
								break;
							case "harlow":
								flag3 = item.h > 3f && item.h < 18f && item.flat < 6f && !item.coast;
								num15 = (0f - item.flat) * 3f - Mathf.Abs(magnitude - 270f) / 70f;
								break;
							case "hopital":
								flag3 = item.h > 3f && item.h < 20f && item.flat < 5f;
								num15 = 0f - item.flat - Mathf.Abs(magnitude - 210f) / 80f;
								break;
							case "garde":
								flag3 = item.h > 3f && item.h < 20f && item.flat < 5f && !item.coast;
								num15 = (0f - item.flat) * 2f - Mathf.Abs(magnitude - 420f * K / 1.25f) / 60f;
								break;
							case "avant_poste_n":
								flag3 = item.h > 5f && item.h < 40f && item.flat < 7f;
								num15 = item.z / (size * 0.05f) - item.flat;
								break;
							case "avant_poste_s":
								flag3 = item.h > 5f && item.h < 40f && item.flat < 7f;
								num15 = (0f - item.z) / (size * 0.05f) - item.flat;
								break;
							case "bunker":
								flag3 = item.h > 20f;
								num15 = item.h * 0.2f - item.flat * 0.4f + magnitude / 200f;
								break;
							case "cargo":
							{
								flag3 = item.coast && item.h > 1.2f && item.h < 5f;
								Poi poi = Get("port");
								num15 = 0f - item.flat + ((poi != null) ? (new Vector2(item.x - poi.position.x, item.z - poi.position.z).magnitude / 60f) : 0f);
								break;
							}
							case "plateforme":
							{
								flag3 = item.coast && item.h > 1.2f && item.h < 8f;
								float num16 = 0f;
								foreach (Poi poi5 in Pois)
								{
									if (poi5.id == "port" || poi5.id == "cargo")
									{
										num16 += new Vector2(item.x - poi5.position.x, item.z - poi5.position.z).magnitude;
									}
								}
								num15 = num16 / 80f - item.flat * 0.3f;
								break;
							}
							case "ferme":
								flag3 = item.h > 3f && item.h < 18f && item.flat < 5f && !item.coast;
								num15 = 0f - item.flat - Mathf.Abs(magnitude - 330f * K / 1.25f) / 90f;
								break;
							case "village":
								flag3 = item.h > 3f && item.h < 18f && item.flat < 5f && !item.coast;
								num15 = 0f - item.flat - Mathf.Abs(magnitude - 650f * K / 1.25f) / 90f;
								break;
							case "carriere":
								flag3 = item.h > 12f && item.h < 45f;
								num15 = (0f - item.flat) * 0.3f + item.h * 0.05f;
								break;
							case "nomades":
							{
								flag3 = item.h > 3f && item.h < 22f && item.flat < 6f && !item.coast;
								Poi poi2 = Get("garde");
								num15 = 0f - item.flat + ((poi2 != null) ? (new Vector2(item.x - poi2.position.x, item.z - poi2.position.z).magnitude / 90f) : 0f);
								break;
							}
							case "labo":
							case "phare":
							case "pecheurs":
							case "terminal":
							case "petite_plateforme":
							{
								flag3 = item.coast && item.h > 1.2f && item.h < ((tuple.Item1 == "phare") ? 14f : 6f);
								float num18 = 0f;
								foreach (Poi poi6 in Pois)
								{
									if (poi6.id == "port" || poi6.id == "cargo" || poi6.id == "plateforme" || poi6.id == "pecheurs" || poi6.id == "terminal")
									{
										num18 += Mathf.Min(600f, new Vector2(item.x - poi6.position.x, item.z - poi6.position.z).magnitude);
									}
								}
								num15 = num18 / 120f - item.flat * 0.3f + ((tuple.Item1 == "phare") ? (item.h * 0.2f) : 0f);
								break;
							}
							case "lancement":
							case "aerodrome":
								flag3 = item.h > 3f && item.h < 18f && item.flat < 3.5f && !item.coast;
								num15 = (0f - item.flat) * 3f + magnitude / 300f;
								break;
							case "centrale":
							case "epuration":
								flag3 = item.h > 2f && item.h < 12f && item.flat < 4f;
								num15 = 0f - item.flat - item.h * 0.1f;
								break;
							case "antenne":
							case "excavatrice":
								flag3 = item.h > 14f && item.h < 45f;
								num15 = item.h * 0.1f - item.flat * 0.25f;
								break;
							case "station_n":
								flag3 = item.h > 3f && item.h < 30f && item.flat < 5f;
								num15 = item.z / (size * 0.05f) - item.flat;
								break;
							case "metro_n":
								flag3 = item.h > 3f && item.h < 35f && item.flat < 6f;
								num15 = item.z / (size * 0.05f) - item.flat * 0.5f;
								break;
							case "metro_e":
								flag3 = item.h > 3f && item.h < 35f && item.flat < 6f;
								num15 = item.x / (size * 0.05f) - item.flat * 0.5f;
								break;
							case "metro_o":
								flag3 = item.h > 3f && item.h < 35f && item.flat < 6f;
								num15 = (0f - item.x) / (size * 0.05f) - item.flat * 0.5f;
								break;
							case "station_s":
								flag3 = item.h > 3f && item.h < 30f && item.flat < 5f;
								num15 = (0f - item.z) / (size * 0.05f) - item.flat;
								break;
							default:
								flag3 = item.h > 3f && item.h < 20f && item.flat < 5f;
								num15 = 0f - item.flat;
								break;
							}
							if (num12 != 1 || flag3)
							{
								if (num12 == 0)
								{
									num15 = 0f - item.flat - Mathf.Abs(item.h - 8f) * 0.2f;
								}
								if (num15 > num11)
								{
									num11 = num15;
									cand = item;
									flag = true;
								}
							}
						}
						if (flag)
						{
							break;
						}
					}
					num12--;
				}
				if (!flag)
				{
					cand = list[rng.Next(list.Count)];
				}
				Poi poi3 = new Poi
				{
					id = tuple.Item1,
					displayName = tuple.Item2,
					radius = tuple.Item3,
					position = new Vector3(cand.x, Mathf.Max(cand.h, 1.9f), cand.z),
					discovered = (tuple.Item1 == "camp")
				};
				Pois.Add(poi3);
				if (tuple.Item1 == "camp")
				{
					vector = poi3.position;
				}
				if (tuple.Item1 == "plateforme" || tuple.Item1 == "petite_plateforme" || tuple.Item1 == "labo")
				{
					Shores[tuple.Item1] = poi3.position;
					continue;
				}
				int num19 = Mathf.RoundToInt(Gi(poi3.position.x));
				int num20 = Mathf.RoundToInt(Gi(poi3.position.z));
				int num21 = Mathf.CeilToInt((tuple.Item3 + 22f) / Cell);
				for (int num22 = Mathf.Max(0, num20 - num21); num22 <= Mathf.Min(heightRes - 1, num20 + num21); num22++)
				{
					for (int num23 = Mathf.Max(0, num19 - num21); num23 <= Mathf.Min(heightRes - 1, num19 + num21); num23++)
					{
						float num24 = Smooth(tuple.Item3 + 20f, tuple.Item3, new Vector2(0f - half + (float)num23 * Cell - poi3.position.x, 0f - half + (float)num22 * Cell - poi3.position.z).magnitude);
						if (num24 > 0f)
						{
							hm[num22, num23] = Mathf.Lerp(hm[num22, num23], poi3.position.y, num24);
						}
					}
				}
			}
			ShelterCenter = vector;
			SpawnPoint = vector + new Vector3(0f, 0.2f, 1.5f);
			Tracer();
			Offshore();
		}

		private Poi Get(string id)
		{
			return Pois.Find((Poi p) => p.id == id);
		}

		private void BuildRoads()
		{
			List<(int, int)> list = new List<(int, int)>();
			List<int> list2 = new List<int> { 0 };
			while (list2.Count < Pois.Count)
			{
				float num = float.MaxValue;
				int item = 0;
				int num2 = 0;
				foreach (int item2 in list2)
				{
					for (int i = 0; i < Pois.Count; i++)
					{
						if (!list2.Contains(i) && D(item2, i) < num)
						{
							num = D(item2, i);
							item = item2;
							num2 = i;
						}
					}
				}
				list2.Add(num2);
				list.Add((item, num2));
			}
			List<(int, int, float)> list3 = new List<(int, int, float)>();
			for (int a = 0; a < Pois.Count; a++)
			{
				int b;
				for (b = a + 1; b < Pois.Count; b++)
				{
					if (!list.Exists(((int a, int b) e) => (e.a == a && e.b == b) || (e.a == b && e.b == a)))
					{
						list3.Add((a, b, D(a, b)));
					}
				}
			}
			list3.Sort(((int a, int b, float d) p, (int a, int b, float d) q) => p.d.CompareTo(q.d));
			for (int num3 = 0; num3 < Mathf.Min(2, list3.Count); num3++)
			{
				list.Add((list3[num3].Item1, list3[num3].Item2));
			}
			roadDist = new float[alphaRes, alphaRes];
			for (int num4 = 0; num4 < alphaRes; num4++)
			{
				for (int num5 = 0; num5 < alphaRes; num5++)
				{
					roadDist[num4, num5] = 999f;
				}
			}
			float num6 = size / (float)alphaRes;
			for (int num7 = 0; num7 < list.Count; num7++)
			{
				Poi de = Pois[list[num7].Item1], vers = Pois[list[num7].Item2];
				Vector3 vector = PorteVers(de, vers) ?? Gate(de);
				Vector3 vector2 = PorteVers(vers, de) ?? Gate(vers);
				float magnitude = new Vector2(vector2.x - vector.x, vector2.z - vector.z).magnitude;
				int num8 = Mathf.Max(4, Mathf.RoundToInt(magnitude / 3f));
				float num9 = (0f - (vector2.z - vector.z)) / magnitude;
				float num10 = (vector2.x - vector.x) / magnitude;
				float num11 = Mathf.Min(26f, magnitude * 0.13f);
				List<Vector3> list4 = new List<Vector3>(num8 + 1);
				for (int num12 = 0; num12 <= num8; num12++)
				{
					float num13 = (float)num12 / (float)num8;
					float num14 = N(num13 * magnitude, (float)num7 * 91f, 70f, 500f + (float)num7 * 31.7f) * 1.6f * num11 * Mathf.Sin(MathF.PI * num13);
					float x = Mathf.Lerp(vector.x, vector2.x, num13) + num9 * num14;
					float z = Mathf.Lerp(vector.z, vector2.z, num13) + num10 * num14;
					list4.Add(new Vector3(x, Mathf.Max(1.3f, HeightAt(x, z)), z));
				}
				for (int num15 = 0; num15 < 3; num15++)
				{
					float[] array = new float[list4.Count];
					for (int num16 = 0; num16 < list4.Count; num16++)
					{
						array[num16] = list4[num16].y;
					}
					for (int num17 = 1; num17 < num8; num17++)
					{
						float num18 = 0f;
						int num19 = 0;
						for (int num20 = -7; num20 <= 7; num20++)
						{
							if (num17 + num20 >= 0 && num17 + num20 <= num8)
							{
								num18 += array[num17 + num20];
								num19++;
							}
						}
						Vector3 value = list4[num17];
						value.y = num18 / (float)num19;
						list4[num17] = value;
					}
				}
				foreach (Vector3 item3 in list4)
				{
					int num21 = Mathf.RoundToInt(Gi(item3.x));
					int num22 = Mathf.RoundToInt(Gi(item3.z));
					int num23 = Mathf.CeilToInt(13f / Cell);
					for (int num24 = Mathf.Max(0, num22 - num23); num24 <= Mathf.Min(heightRes - 1, num22 + num23); num24++)
					{
						for (int num25 = Mathf.Max(0, num21 - num23); num25 <= Mathf.Min(heightRes - 1, num21 + num23); num25++)
						{
							float magnitude2 = new Vector2(0f - half + (float)num25 * Cell - item3.x, 0f - half + (float)num24 * Cell - item3.z).magnitude;
							float num26 = Smooth(13f, 5.5f, magnitude2);
							if (num26 > 0f)
							{
								hm[num24, num25] = Mathf.Lerp(hm[num24, num25], item3.y, num26);
							}
						}
					}
					int num27 = (int)((item3.x + half) / num6);
					int num28 = (int)((item3.z + half) / num6);
					int num29 = Mathf.CeilToInt(10f / num6);
					for (int num30 = Mathf.Max(0, num28 - num29); num30 <= Mathf.Min(alphaRes - 1, num28 + num29); num30++)
					{
						for (int num31 = Mathf.Max(0, num27 - num29); num31 <= Mathf.Min(alphaRes - 1, num27 + num29); num31++)
						{
							float magnitude3 = new Vector2(0f - half + ((float)num31 + 0.5f) * num6 - item3.x, 0f - half + ((float)num30 + 0.5f) * num6 - item3.z).magnitude;
							if (magnitude3 < roadDist[num30, num31])
							{
								roadDist[num30, num31] = magnitude3;
							}
						}
					}
				}
				Roads.Add(list4);
			}
			Rues();
			float D(int index, int index2)
			{
				return new Vector2(Pois[index].position.x - Pois[index2].position.x, Pois[index].position.z - Pois[index2].position.z).magnitude;
			}
		}

		private Vector3 Gate(Poi p)
		{
			if (!(p.id == "camp"))
			{
				return p.position;
			}
			return p.position + new Vector3(0f, 0f, -16f);
		}

		private static Texture2D Res(string name)
		{
			return Resources.Load<Texture2D>("Textures/" + name);
		}

		private static Material Photo(string name, Texture2D fallback, float smoothness = 0.12f, float metallic = 0f, float bump = 1f)
		{
			Texture2D texture2D = Res(name);
			Material material = Mat((texture2D != null) ? texture2D : fallback, Color.white, smoothness, (texture2D != null) ? Res(name + "_nor") : null, metallic);
			if (material.HasProperty("_NormalScale"))
			{
				material.SetFloat("_NormalScale", bump);
			}
			if (texture2D != null)
			{
				Mats.Mask(material, Res(name + "_mask"), Mathf.Clamp(smoothness * 3f, 0.25f, 0.8f), (metallic > 0f) ? Mathf.Max(metallic, 0.4f) : 0f);
			}
			return material;
		}

		private void BuildMaterials()
		{
			mConcrete = Photo("F_concrete", ProcTex.Facade(Palette.Concrete, brick: false, seed + 1), 0.1f);
			mBrick = Photo("F_brick", ProcTex.Facade(Palette.Brick, brick: true, seed + 2), 0.08f);
			mPlaster = Photo("F_plaster", ProcTex.Facade(Palette.Plaster, brick: false, seed + 3), 0.1f);
			if (Res("W_brique") != null && Resources.Load<GameObject>("Kit/kit_porte") != null)
			{
				mBrick = Photo("W_brique", null, 0.08f);
				Mats.Tiling(mBrick, new Vector2(3.3333333f, 3.3333333f));
				mPlaster = Photo("W_enduit", null, 0.1f);
				Mats.Tiling(mPlaster, new Vector2(2.6666667f, 2.6666667f));
				mConcrete = Photo("W_beton", null, 0.1f);
				Mats.Tiling(mConcrete, new Vector2(2.6666667f, 2.6666667f));
				if (Res("R_tuiles") != null && Res("W_enduit_use") != null)
				{
					mTuiles = Photo("R_tuiles", null, 0.15f);
					mArdoise = Photo("R_ardoise", null, 0.18f);
					mBitume = Photo("R_bitume", null, 0.16f);
					mEnduitUse = Photo("W_enduit_use", null, 0.1f);
					Mats.Tiling(mEnduitUse, new Vector2(2.6666667f, 2.6666667f));
					mEnduitOcre = Photo("W_enduit_ocre", null, 0.1f);
					Mats.Tiling(mEnduitOcre, new Vector2(2.6666667f, 2.6666667f));
					mBriquePeinte = Photo("W_brique_peinte", null, 0.08f);
					Mats.Tiling(mBriquePeinte, new Vector2(3.3333333f, 3.3333333f));
					mBetonTache = Photo("W_beton_tache", null, 0.1f);
					Mats.Tiling(mBetonTache, new Vector2(2.6666667f, 2.6666667f));
				}
			}
			mBunker = Photo("M_bunker", ProcTex.Concrete(Palette.Concrete * 0.8f, seed + 4), 0.1f);
			mMetal = Photo("M_corrugated", ProcTex.Corrugated(new Color(0.62f, 0.64f, 0.63f), seed + 5), 0.3f, 0.3f);
			Toles();
			mSilo = Photo("M_metal", ProcTex.Corrugated(new Color(0.62f, 0.64f, 0.63f), seed + 5), 0.3f, 0.3f);
			mPlanks = Photo("M_planks", ProcTex.Planks(Palette.Wood, seed + 6), 0.08f);
			mRoof = Photo("M_roof", ProcTex.Concrete(Palette.Shadow * 1.3f, seed + 7), 0.08f);
			mCrate = Mat(ProcTex.Crate(seed + 8), Color.white);
			mBarrier = Photo("M_bunker", ProcTex.Concrete(Palette.Concrete * 1.1f, seed + 9), 0.1f);
			if (Kenney.On)
			{
				mConcrete = F("A9A9C2");
				mBrick = F("B9B3D6");
				mPlaster = F("D9D2E9");
				mBunker = F("8E90A6");
				mMetal = F("9FB3C2", 0.3f, 0.2f);
				mSilo = F("B8C4CC", 0.3f, 0.2f);
				mPlanks = F("B5714A");
				mRoof = F("5F5F7A");
				mBarrier = F("C9C9D9");
				if (Mega)
				{
					mBrick = Q("RedBrick", Color.white);
					mConcrete = Q("Concrete", Color.white);
					mPlaster = Q("Concrete", new Color(1f, 0.96f, 0.9f));
					mBunker = Q("Concrete", new Color(0.8f, 0.82f, 0.85f));
					mBarrier = Q("Concrete", new Color(1.05f, 1.05f, 1.05f));
					mMetal = Q("MetalConcrete", Color.white, 0.3f, 0.2f);
					mSilo = Q("MetalConcrete", new Color(0.9f, 0.95f, 1f), 0.3f, 0.2f);
					mRoof = Q("Concrete_Asphalt", Color.white);
				}
			}
			mTent = Mat(null, Palette.Hex("6C7358"));
			Mats.DoubleSided(mTent);
			mRed = Mat(null, Palette.Hex("B02A1C"));
			Mats.Emissive(mRed, new Color(1f, 0.15f, 0.08f), 4000f);
			mRed.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
			mContainers = new Material[3]
			{
				Mat(ProcTex.Corrugated(Palette.Hex("9A4A36"), seed + 10), Color.white, 0.3f, null, 0.3f),
				Mat(ProcTex.Corrugated(Palette.Hex("3F6477"), seed + 11), Color.white, 0.3f, null, 0.3f),
				Mat(ProcTex.Corrugated(Palette.Hex("566B4B"), seed + 12), Color.white, 0.3f, null, 0.3f)
			};
			if (Reel)
			{
				Peintures();
				if (mTuiles != null)
				{
					mBardage = Photo("W_bardage", null, 0.1f);
					Mats.Tiling(mBardage, new Vector2(3.6f, 3.6f));
					mBardageUse = Photo("W_bardage_use", null, 0.1f);
					Mats.Tiling(mBardageUse, new Vector2(3.6f, 3.6f));
					mBardeaux = Photo("R_bardeaux", null, 0.1f);
					mTuilesMousse = Photo("R_tuiles_mousse", null, 0.12f);
				}
				mContainers[0] = Photo("M_cont_rouge", null, 0.25f);
				mContainers[1] = Photo("M_cont_bleu", null, 0.25f);
				mContainers[2] = Photo("M_cont_vert", null, 0.25f);
			}
			static Material F(string hex, float sm = 0.12f, float mt = 0f)
			{
				Material material = Mats.Lit(Palette.Hex(hex), sm, mt);
				material.name = "Aplat " + hex;
				return material;
			}
			static Material Q(string tex, Color tint, float sm = 0.1f, float mt = 0f)
			{
				Material material = Mats.Lit(tint, sm, mt);
				material.name = "Ville " + tex;
				Texture2D texture2D = Resources.Load<Texture2D>("Kenney/Q_Ville/Textures/T_" + tex + "_BaseColor");
				Texture2D texture2D2 = Resources.Load<Texture2D>("Kenney/Q_Ville/Textures/T_" + tex + "_Normal");
				if (texture2D != null)
				{
					Mats.Albedo(material, texture2D);
				}
				if (texture2D2 != null)
				{
					Mats.Normal(material, texture2D2, 0.8f);
				}
				return material;
			}
		}

		private static Color Stylize(Color c)
		{
			Color.RGBToHSV(c, out var H, out var S, out var V);
			return Color.HSVToRGB(H, Mathf.Clamp01(S * 1.35f + 0.08f), Mathf.Clamp01(V * 1.3f + 0.06f));
		}

		private TerrainData BuildTerrain()
		{
			int num = heightRes;
			int num2 = alphaRes;
			float num3 = maxHeight + seaDepth;
			TerrainData terrainData = new TerrainData
			{
				heightmapResolution = num,
				alphamapResolution = num2,
				baseMapResolution = 1024
			};
			terrainData.size = new Vector3(size, num3, size);
			float[,] array = new float[num, num];
			for (int i = 0; i < num; i++)
			{
				for (int j = 0; j < num; j++)
				{
					array[i, j] = Mathf.Clamp01((hm[i, j] + seaDepth) / num3);
				}
			}
			terrainData.SetHeights(0, 0, array);
			terrainData.terrainLayers = new TerrainLayer[8]
			{
				Layer("forest", Palette.Forest * 1.25f, Palette.Forest * 0.95f, 0.22f, 0.18f, 11f, 5f, 2.4f),
				Layer("prairie", Palette.Prairie * 1.15f, Palette.Hex("8C8650"), 0.2f, 0.16f, 23f, 4.6f, 2f),
				Layer("sand", Palette.Sand, Palette.Sand * 0.86f, 0.1f, 0.08f, 37f, 7f, 1.2f),
				Layer("rock", Palette.Rock, Palette.Rock * 0.6f, 0.34f, 0.2f, 41f, 16f, 4.5f, 0.04f),
				Layer("snow", Palette.Snow, Palette.Snow * 0.92f, 0.04f, 0.02f, 53f, 16f, 0.5f, 0.04f),
				Layer("mud", Palette.Mud, Palette.Mud * 0.7f, 0.25f, 0.2f, 67f, 6f, 2.6f, 0.2f),
				Layer("asphalt", Palette.Asphalt, Palette.Asphalt * 0.75f, 0.14f, 0.3f, 79f, 12f, 1.8f, 0.12f),
				Layer("leaves", Palette.Forest, Palette.Mud, 0.25f, 0.2f, 91f, 4f, 2.4f)
			};
			float[,,] array2 = new float[num2, num2, 8];
			biome = new byte[num2, num2];
			float num4 = size / (float)num2;
			float[] w = new float[8];
			for (int k = 0; k < num2; k++)
			{
				for (int l = 0; l < num2; l++)
				{
					float num5 = 0f - half + ((float)l + 0.5f) * num4;
					float num6 = 0f - half + ((float)k + 0.5f) * num4;
					float num7 = HeightAt(num5, num6);
					float x = SlopeAt(num5, num6);
					float x2 = Temp(num5, num6, num7);
					float x3 = Moist(num5, num6);
					float num8 = Smooth(0.66f, 0.76f, x2) * Smooth(0.8f, 0.55f, x3);
					float num9 = Smooth(0.58f, 0.68f, x3) * Smooth(9f, 4f, num7) * Smooth(0.28f, 0.36f, x2) * (1f - num8);
					float num10 = Mathf.Max(Smooth(0.3f, 0.22f, x2), Smooth(40f, 50f, num7));
					float num11 = Smooth(2.3f, 1f, num7);
					float num12 = Smooth(0.5f, 0.85f, x);
					float num13 = Smooth(0.38f, 0.56f, x3);
					for (int m = 0; m < 8; m++)
					{
						w[m] = 0f;
					}
					w[1] = 1f;
					Mix(0, num13);
					// taches de sol à trois échelles : feuilles mortes, terre nue, cailloux, pour casser l'aplat
					float grand = Fbm(num5, num6, 58f, 2, 1300f), moyen = Fbm(num5, num6, 19f, 2, 1700f), petit = Fbm(num5, num6, 6.5f, 2, 2100f);
					Mix(0, 0.75f * Smooth(0.12f, 0.42f, grand + petit * 0.5f));
					Mix(5, 0.8f * Smooth(0.2f, 0.46f, moyen + petit * 0.55f) * (1f - num13 * 0.4f));
					Mix(7, Mathf.Max(num13 * 0.9f, 0.35f) * Smooth(-0.02f, 0.3f, moyen * 0.8f - grand * 0.5f + petit * 0.45f));
					Mix(3, 0.7f * Smooth(0.22f, 0.42f, x + petit * 0.25f + grand * 0.12f));
					Mix(2, num8);
					Mix(5, num9);
					Mix(2, num11);
					Mix(3, num12);
					// hors du grand froid, la neige des hauteurs ne tient que par plaques : la roche reste visible
					float neige = Mathf.Max(Smooth(0.3f, 0.22f, x2) * Mathf.Lerp(0.15f, 1f, Smooth(-0.28f, 0.06f, moyen + petit * 0.5f + grand * 0.4f)), Smooth(40f, 50f, num7) * 0.7f * Smooth(0.0f, 0.3f, moyen + petit * 0.6f));
					Mix(3, 0.75f * num10);
					Mix(4, neige * (1f - num12 * 0.6f) * Mathf.Lerp(1f, 0.35f, Smooth(0.18f, 0.44f, moyen + petit * 0.6f) * (1f - Smooth(0.3f, 0.12f, x2))));
					if (num7 < 0.2f)
					{
						Mix(2, Smooth(0.2f, -1.5f, num7) * 0.8f);
					}
					Poi poi = PoiNear(num5, num6, 0f);
					if (poi != null)
					{
						float num14 = Smooth(poi.radius, poi.radius * 0.7f, new Vector2(poi.position.x - num5, poi.position.z - num6).magnitude);
						if (IsUrban(poi.id))
						{
							float num15 = Fbm(num5, num6, 7f, 3, 900f);
							Mix(6, num14 * Mathf.Clamp01(0.85f - Mathf.Max(0f, num15) * 0.9f));
							Mix(5, num14 * Mathf.Clamp01(num15 * 0.6f));
							Mix(1, num14 * Mathf.Clamp01(num15 - 0.35f));
						}
						else
						{
							Mix(5, 0.55f * num14);
						}
					}
					float num16 = roadDist[k, l];
					if (num16 < 8f)
					{
						Mix(5, Smooth(7.5f, 3.6f, num16) * 0.75f);
						Mix(6, Smooth(3.9f, 3f, num16));
					}
					for (int n = 0; n < 8; n++)
					{
						array2[k, l, n] = w[n];
					}
					ref byte reference = ref biome[k, l];
					int b;
					if (num10 > 0.5f)
					{
						b = 3;
					}
					else if (num12 > 0.6f)
					{
						b = 6;
					}
					else if (num11 > 0.5f)
					{
						b = 5;
					}
					else if (num9 > 0.5f)
					{
						b = 4;
					}
					else
					{
						b = ((num8 > 0.5f) ? 2 : ((!(num13 > 0.5f)) ? 1 : 0));
					}
					reference = (byte)b;
				}
			}
			terrainData.SetAlphamaps(0, 0, array2);
			GameObject gameObject = Terrain.CreateTerrainGameObject(terrainData);
			gameObject.name = "Terrain";
			gameObject.hideFlags = Hide;
			gameObject.transform.SetParent(_root, worldPositionStays: false);
			gameObject.transform.position = new Vector3(0f - half, 0f - seaDepth, 0f - half);
			Terrain = gameObject.GetComponent<Terrain>();
			Terrain.materialTemplate = Mats.Terrain();
			Terrain.heightmapPixelError = 5f;
			Terrain.basemapDistance = 600f;
			Terrain.shadowCastingMode = ShadowCastingMode.On;
			Terrain.treeDistance = 1200f;
			Terrain.treeBillboardDistance = 1200f;
			Terrain.treeCrossFadeLength = 20f;
			Terrain.treeMaximumFullLODCount = 12000;
			Terrain.detailObjectDistance = 120f;
			Terrain.detailObjectDensity = 1f;
			// sans instanciation : en mode instancié la carte des normales du terrain n'était pas générée
			// (normalmapTexture vide), le sol avait des normales tournées vers le bas et ne recevait jamais le soleil
			Terrain.drawInstanced = false;
			Terrain.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
			return terrainData;
			static TerrainLayer Layer(string photo, Color a, Color color, float contrast, float grain, float s, float tile, float bump, float smooth = 0.03f)
			{
				Texture2D texture2D = (Kenney.On ? null : Res("T_" + photo));
				if (Kenney.On)
				{
					a = Stylize(a);
					color = Stylize(color);
					contrast *= 1.1f;
					grain *= 0.55f;
					bump *= 0.45f;
				}
				if (texture2D != null)
				{
					TerrainLayer terrainLayer = new TerrainLayer
					{
						diffuseTexture = texture2D,
						normalMapTexture = Res("T_" + photo + "_nor"),
						maskMapTexture = Res("T_" + photo + "_mask"),
						tileSize = new Vector2(tile * 0.75f, tile * 0.75f),
						normalScale = 1f,
						smoothness = 0.1f,
						metallic = 0f
					};
					terrainLayer.maskMapRemapMin = new Vector4(0f, 0f, 0f, 0f);
					terrainLayer.maskMapRemapMax = new Vector4(0f, 1f, 1f, (photo == "asphalt") ? 0.45f : 0.35f);
					if (photo == "mud")
					{
						terrainLayer.diffuseRemapMax = new Vector4(1.75f, 1.6f, 1.45f, 1f);
					}
					return terrainLayer;
				}
				Texture2D diffuseTexture = ProcTex.Ground(a, color, contrast, grain, s, out var normal, bump, 512, smooth);
				return new TerrainLayer
				{
					diffuseTexture = diffuseTexture,
					normalMapTexture = normal,
					tileSize = new Vector2(tile, tile),
					normalScale = 1f,
					smoothness = 0.1f,
					metallic = 0f
				};
			}
			void Mix(int idx, float a)
			{
				for (int num17 = 0; num17 < 8; num17++)
				{
					w[num17] *= 1f - a;
				}
				w[idx] += a;
			}
		}

		private void BuildWater()
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Plane);
			gameObject.name = "Mer";
			gameObject.hideFlags = Hide;
			Collider component = gameObject.GetComponent<Collider>();
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(component);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(component);
			}
			gameObject.transform.SetParent(_root, worldPositionStays: false);
			gameObject.transform.localScale = new Vector3(600f, 1f, 600f);
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Plane);
			gameObject2.name = "Fond marin";
			gameObject2.hideFlags = Hide;
			gameObject2.transform.SetParent(_root, worldPositionStays: false);
			gameObject2.transform.position = new Vector3(0f, -40f, 0f);
			gameObject.GetComponent<MeshRenderer>().enabled = false;
			GameObject gameObject3 = new GameObject("Océan");
			gameObject3.hideFlags = Hide;
			gameObject3.transform.SetParent(_root, worldPositionStays: false);
			gameObject3.transform.position = Vector3.zero;
			WaterSurface waterSurface = gameObject3.AddComponent<WaterSurface>();
			waterSurface.surfaceType = WaterSurfaceType.OceanSeaLake;
			waterSurface.geometryType = WaterGeometryType.Infinite;
			waterSurface.repetitionSize = 500f;
			waterSurface.largeWindSpeed = 18f;
			waterSurface.largeChaos = 0.85f;
			waterSurface.largeBand0Multiplier = 0.55f;
			waterSurface.largeBand1Multiplier = 0.6f;
			waterSurface.scatteringColor = Palette.Water;
			waterSurface.absorptionDistance = 6f;
			waterSurface.foam = true;
			waterSurface.simulationFoamAmount = 0.5f;
			waterSurface.largeWindSpeed = 26f;
			waterSurface.largeBand0Multiplier = 0.8f;
			waterSurface.largeBand1Multiplier = 0.75f;
			waterSurface.ripples = true;
			waterSurface.ripplesWindSpeed = 12f;
			waterSurface.ripplesChaos = 0.8f;
			waterSurface.largeCurrentSpeedValue = 0.6f;
			waterSurface.caustics = true;
			waterSurface.causticsIntensity = 0.6f;
			waterSurface.underWater = false;
			waterSurface.startSmoothness = 0.9f;
			waterSurface.endSmoothness = 0.78f;
			waterSurface.scriptInteractions = true;
		}

		// Deux blocs voisins ont souvent des faces exactement au même endroit : leurs textures se mélangeaient en scintillant.
		// Chacun grossit donc de 0 à 6 mm, jamais de la même valeur que ses voisins ; grossir ne crée aucun jour entre deux murs.
		private int nBloc;

		private Vector3 Ecart(Vector3 s)
		{
			float e = 0.006f * Mathf.Repeat((float)(nBloc++ % 4181) * 0.618034f, 1f);
			return new Vector3((s.x + e) / s.x, (s.y + e) / s.y, (s.z + e) / s.z);
		}

		private GameObject Solid(string name, Vector3 center, Vector3 s, Material side, Material roof, float tu = 16f, float tv = 14f, bool collider = true, Transform parent = null)
		{
			GameObject gameObject = new GameObject(name)
			{
				hideFlags = Hide
			};
			gameObject.transform.SetParent((parent != null) ? parent : _root, worldPositionStays: false);
			gameObject.transform.position = center;
			gameObject.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Box(s, tu, tv, (float)rng.Next(4) * 0.25f);
			gameObject.AddComponent<MeshRenderer>().sharedMaterials = new Material[2]
			{
				side,
				(roof != null) ? roof : side
			};
			gameObject.transform.localScale = Ecart(s);
			if (collider)
			{
				gameObject.AddComponent<BoxCollider>().size = s;
			}
			return gameObject;
		}

		private GameObject Building(string name, float x, float z, float w, float d, float h, Material side, Material roof, float tu = 16f, float tv = 14f, Transform parent = null)
		{
			float num = HeightAt(x, z) - 0.8f;
			footprints.Add(new Rect(x - w / 2f, z - d / 2f, w, d));
			return Solid(name, new Vector3(x, num + (h + 0.8f) / 2f, z), new Vector3(w, h + 0.8f, d), side, roof, tu, tv, collider: true, parent);
		}

		private bool Free(float x, float z, float w, float d, float margin)
		{
			Rect other = new Rect(x - w / 2f - margin, z - d / 2f - margin, w + margin * 2f, d + margin * 2f);
			foreach (Rect footprint in footprints)
			{
				if (footprint.Overlaps(other))
				{
					return false;
				}
			}
			for (float num = (0f - w) / 2f; num <= w / 2f + 0.01f; num += Mathf.Min(3f, w))
			{
				for (float num2 = (0f - d) / 2f; num2 <= d / 2f + 0.01f; num2 += Mathf.Min(3f, d))
				{
					if (RoadDistAt(x + num, z + num2) < 5f || HeightAt(x + num, z + num2) < 0.8f)
					{
						return false;
					}
				}
			}
			return true;
		}

		private bool TryPlace(Poi p, float w, float d, Action<float, float> fn, int tries = 40, float rMax = -1f)
		{
			if (rMax < 0f)
			{
				rMax = p.radius * 0.8f;
			}
			for (int i = 0; i < tries; i++)
			{
				float f = Rnd() * MathF.PI * 2f;
				float num = (0.2f + Rnd() * 0.8f) * rMax;
				float num2 = p.position.x + Mathf.Cos(f) * num;
				float num3 = p.position.z + Mathf.Sin(f) * num;
				if (Free(num2, num3, w, d, 3f))
				{
					fn(num2, num3);
					return true;
				}
			}
			// le hasard n'a rien trouvé : la route traverse souvent le centre du lieu. On parcourt alors tout le terrain
			// et on prend la place libre la plus proche et la plus plate.
			if (monde >= 1 && w * d >= 12f)
			{
				float portee = Mathf.Max(rMax, p.radius) * 1.25f + Mathf.Max(w, d) * 0.5f;
				float mieux = float.MaxValue, mx = 0f, mz = 0f;
				for (float a = 0f - portee; a <= portee; a += 2f)
				{
					for (float b = 0f - portee; b <= portee; b += 2f)
					{
						float dist = Mathf.Sqrt(a * a + b * b);
						if (dist > portee || dist >= mieux || !Free(p.position.x + a, p.position.z + b, w, d, 2f))
						{
							continue;
						}
						float bas = float.MaxValue, haut = float.MinValue;
						for (int i = 0; i < 9; i++)
						{
							float h = HeightAt(p.position.x + a + ((float)(i % 3) - 1f) * w / 2f, p.position.z + b + ((float)(i / 3) - 1f) * d / 2f);
							bas = Mathf.Min(bas, h);
							haut = Mathf.Max(haut, h);
						}
						float cout = dist + 14f * Mathf.Max(0f, haut - bas - 0.5f);
						if (haut - bas < 2.2f && cout < mieux)
						{
							mieux = cout;
							mx = p.position.x + a;
							mz = p.position.z + b;
						}
					}
				}
				if (mieux < float.MaxValue)
				{
					fn(mx, mz);
					if (ControleMonde.On)
					{
						ControleMonde.Refus.Add("repris\t" + p.id + "\t" + w + "\t" + d + "\t" + mx + "\t" + mz);
					}
					return true;
				}
			}
			if (ControleMonde.On)
			{
				ControleMonde.Refus.Add("rate\t" + p.id + "\t" + w + "\t" + d + "\t" + rMax + "\t" + tries);
			}
			return false;
		}

		private Transform Group(string name)
		{
			GameObject gameObject = new GameObject(name);
			gameObject.hideFlags = Hide;
			gameObject.transform.SetParent(_root, worldPositionStays: false);
			return gameObject.transform;
		}

		private void BuildPlaces()
		{
			Material[] array = new Material[3] { mConcrete, mBrick, mPlaster };
			Poi poi = Get("camp");
			Transform g = Group(poi.displayName);
			float cx = poi.position.x;
			float cz = poi.position.z;
			float y = poi.position.y;
			Wall(-2.9f, 4f, 4.2f, 0.3f);
			Wall(2.9f, 4f, 4.2f, 0.3f);
			Wall(-2.9f, -4f, 4.2f, 0.3f);
			Wall(2.9f, -4f, 4.2f, 0.3f);
			Wall(5f, -2.4f, 0.3f, 3.2f);
			Wall(5f, 2.4f, 0.3f, 3.2f);
			Wall(-5f, 0f, 0.3f, 8.3f);
			Vector4[] array2 = new Vector4[3]
			{
				new Vector4(0f, 4f, 1.6f, 0.3f),
				new Vector4(0f, -4f, 1.6f, 0.3f),
				new Vector4(5f, 0f, 0.3f, 1.6f)
			};
			for (int i = 0; i < array2.Length; i++)
			{
				Vector4 vector = array2[i];
				Solid("Linteau", new Vector3(cx + vector.x, y + 2.65f, cz + vector.y), new Vector3(vector.z, 0.7f, vector.w), mPlanks, null, 2f, 2f, collider: false, g);
			}
			Material material = Photo("M_corrugated", ProcTex.Concrete(Palette.Shadow * 1.4f, seed + 21), 0.35f, 0.45f);
			Material material2 = Photo("M_bark", ProcTex.Bark(Palette.Bark, seed + 22), 0.05f);
			Solid("Toit", new Vector3(cx, y + 3.12f, cz), new Vector3(11.4f, 0.12f, 9.4f), material, material, 3f, 3f, collider: true, g);
			float[] array3 = new float[2] { -4.7f, 4.7f };
			foreach (float num in array3)
			{
				Solid("Rive", new Vector3(cx, y + 3.02f, cz + num), new Vector3(11.4f, 0.22f, 0.06f), mPlanks, null, 6f, 1f, collider: false, g);
			}
			array3 = new float[2] { -5.7f, 5.7f };
			foreach (float num2 in array3)
			{
				Solid("Rive", new Vector3(cx + num2, y + 3.02f, cz), new Vector3(0.06f, 0.22f, 9.4f), mPlanks, null, 1f, 6f, collider: false, g);
			}
			for (int j = -2; j <= 2; j++)
			{
				Solid("Chevron", new Vector3(cx + (float)j * 2.4f, y + 2.98f, cz), new Vector3(0.12f, 0.16f, 9.2f), mPlanks, null, 1f, 4f, collider: false, g);
			}
			Vector2[] array4 = new Vector2[4]
			{
				new Vector2(-5.05f, -4.05f),
				new Vector2(5.05f, -4.05f),
				new Vector2(-5.05f, 4.05f),
				new Vector2(5.05f, 4.05f)
			};
			for (int i = 0; i < array4.Length; i++)
			{
				Vector2 vector2 = array4[i];
				Solid("Poteau", new Vector3(cx + vector2.x, y + 1.45f, cz + vector2.y), new Vector3(0.3f, 3.3f, 0.3f), material2, material2, 1f, 2f, collider: true, g);
			}
			array3 = new float[2] { -4.1f, 4.1f };
			foreach (float num3 in array3)
			{
				float[] array5 = new float[2] { -0.85f, 0.85f };
				foreach (float num4 in array5)
				{
					Solid("Montant", new Vector3(cx + num4, y + 1.25f, cz + num3), new Vector3(0.14f, 2.6f, 0.4f), material2, material2, 1f, 2f, collider: false, g);
				}
			}
			Clutter("stone_fire_pit", 1.5f, 8.2f, 1.4f, Rnd() * 360f);
			Clutter("old_tyre", -6.3f, 2.6f, 0.75f, Rnd() * 360f);
			Clutter("old_tyre", -6.4f, 3.4f, 0.75f, Rnd() * 360f);
			Clutter("barrel_03", 6.1f, -3.4f, 0.62f, Rnd() * 360f);
			Clutter("barrel_03", 6.2f, -2.6f, 0.62f, Rnd() * 360f);
			Clutter("wooden_military_crate", -3.2f, -5.1f, 1.1f, 6f);
			Clutter("wooden_crate_02", -2.1f, -5.2f, 0.7f, -12f);
			Clutter("trashbag", 3.6f, -4.9f, 0.7f, Rnd() * 360f, col: false);
			Clutter("trashbag", 4.2f, -5.2f, 0.6f, Rnd() * 360f, col: false);
			Clutter("barrel_stove", -6.2f, -1.2f, 0.7f, 90f);
			Solid("Plancher", new Vector3(cx, y - 0.2f, cz), new Vector3(10f, 0.5f, 8f), mPlanks, null, 2f, 2f, collider: true, g);
			footprints.Add(new Rect(cx - 6.5f, cz - 5.5f, 13f, 11f));
			(string, Vector3)[] array6 = new (string, Vector3)[3]
			{
				("porte nord", new Vector3(0f, 0f, 4f)),
				("porte sud", new Vector3(0f, 0f, -4f)),
				("fenêtre est", new Vector3(5f, 0f, 0f))
			};
			for (int i = 0; i < array6.Length; i++)
			{
				(string, Vector3) tuple = array6[i];
				Transform transform = new GameObject("Ouverture : " + tuple.Item1)
				{
					hideFlags = Hide
				}.transform;
				transform.SetParent(g, worldPositionStays: false);
				transform.position = new Vector3(cx, y, cz) + tuple.Item2;
				transform.rotation = Quaternion.LookRotation(-tuple.Item2.normalized);
				transform.gameObject.AddComponent<Barricade>().Setup(tuple.Item1, mPlanks);
				Openings.Add(transform);
			}
			GameObject gameObject = new GameObject("Lanterne");
			gameObject.hideFlags = Hide;
			gameObject.transform.SetParent(g, worldPositionStays: false);
			gameObject.transform.position = new Vector3(cx, y + 2.4f, cz);
			Lights.Point(gameObject, Palette.SunDusk, 0f, 11f, shadows: true);
			gameObject.AddComponent<NightLight>().nightIntensity = (Kenney.On ? 600f : 110f);
			for (int l = 0; l < 4; l++)
			{
				TryPlace(poi, 4.6f, 3.6f, (float x, float z) =>
				{
					footprints.Add(new Rect(x - 2.3f, z - 1.8f, 4.6f, 3.6f));
					Tent(x, z, g);
				}, 40, 24f);
			}
			for (int num5 = 0; num5 < 9; num5++)
			{
				TryPlace(poi, 3f, 0.6f, (float x, float z) =>
				{
					footprints.Add(new Rect(x - 1.5f, z - 0.3f, 3f, 0.6f));
					if (PropLibrary.Spawn("concrete_road_barrier", new Vector3(x, HeightAt(x, z), z), (Rnd() < 0.5f) ? 0f : 90f, 2.2f, g, collider: true, byHeight: false, Hide) == null)
					{
						Solid("Barrière", new Vector3(x, HeightAt(x, z) + 0.35f, z), new Vector3(3f, 1.1f, 0.5f), mBarrier, null, 4f, 4f, collider: true, g);
					}
				}, 30, 26f);
			}
			if (!Redessiner("harlow"))
			{
			Poi poi2 = Get("harlow");
			Transform g2 = Group(poi2.displayName);
			for (int num6 = 0; num6 < 16; num6++)
			{
				float w = 8f + Rnd() * 10f;
				float d = 8f + Rnd() * 10f;
				float h = 3.5f * (float)(1 + rng.Next(4));
				Material s = array[rng.Next(3)];
				TryPlace(poi2, w, d, (float x, float z) =>
				{
					Hollow("Immeuble", x, z, w, d, h, s, mRoof, (!(Rnd() < 0.75f)) ? Usage.Bureau : Usage.Maison, g2);
				});
			}
			}
			Poi poi3 = Get("hopital");
			Transform g3 = Group(poi3.displayName);
			TryPlace(poi3, 32f, 14f, (float x, float z) =>
			{
				Hollow("Bâtiment principal", x, z, 32f, 14f, 14f, mPlaster, mRoof, Usage.Hopital, g3);
				if (Free(x - 10f, z + 15.5f, 12f, 16f, 0.2f))
				{
					Hollow("Aile", x - 10f, z + 15.2f, 12f, 16f, 10.5f, mPlaster, mRoof, Usage.Hopital, g3);
				}
			}, 80, poi3.radius * 0.5f);
			TryPlace(poi3, 7f, 6f, (float x, float z) =>
			{
				Hollow("Annexe", x, z, 7f, 6f, 3.5f, mConcrete, mRoof, Usage.Maison, g3);
			});
			Poi poi4 = Get("usine");
			Transform g4 = Group(poi4.displayName);
			TryPlace(poi4, 28f, 17f, (float x, float z) =>
			{
				Hollow("Hangar", x, z, 28f, 17f, 9f, mMetal, mRoof, Usage.Entrepot, g4);
			}, 80, poi4.radius * 0.5f);
			for (int num7 = 0; num7 < 3; num7++)
			{
				TryPlace(poi4, 6.6f, 6.6f, (float x, float z) =>
				{
					Tower("Silo", x, z, 3f, 10f, mSilo, g4);
				});
			}
			TryPlace(poi4, 3f, 3f, (float x, float z) =>
			{
				Tower("Cheminée", x, z, 1.2f, 28f, mBunker, g4);
			});
			TryPlace(poi4, 10f, 8f, (float x, float z) =>
			{
				Hollow("Atelier", x, z, 10f, 8f, 5f, mBrick, mRoof, Usage.Atelier, g4);
			});
			Poi poi5 = Get("radio");
			Transform g5 = Group(poi5.displayName);
			TryPlace(poi5, 5f, 4f, (float x, float z) =>
			{
				Building("Local technique", x, z, 5f, 4f, 3f, mConcrete, mRoof, 16f, 14f, g5);
			}, 40, 13f);
			TryPlace(poi5, 1.6f, 1.6f, (float x, float z) =>
			{
				Building("Pylône", x, z, 0.6f, 0.6f, 42f, mMetal, null, 4f, 4f, g5);
				float num18 = HeightAt(x, z);
				for (int n = 1; n < 4; n++)
				{
					Solid("Traverse", new Vector3(x, num18 + (float)n * 10.5f, z), new Vector3(3.2f - (float)n * 0.6f, 0.16f, 0.16f), mMetal, null, 4f, 4f, collider: false, g5);
				}
				GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
				gameObject2.hideFlags = Hide;
				gameObject2.name = "Balise";
				gameObject2.transform.SetParent(g5, worldPositionStays: false);
				gameObject2.transform.position = new Vector3(x, num18 + 42.4f, z);
				gameObject2.transform.localScale = Vector3.one * 0.7f;
				gameObject2.GetComponent<MeshRenderer>().sharedMaterial = mRed;
			}, 40, 10f);
			if (!Redessiner("port"))
			{
			Poi poi6 = Get("port");
			Transform g6 = Group(poi6.displayName);
			TryPlace(poi6, 18f, 10f, (float x, float z) =>
			{
				Hollow("Entrepôt", x, z, 18f, 10f, 6f, mMetal, mRoof, Usage.Entrepot, g6);
			}, 80);
			for (int num8 = 0; num8 < 9; num8++)
			{
				bool r = Rnd() < 0.5f;
				Material m = mContainers[rng.Next(3)];
				TryPlace(poi6, r ? 6f : 2.4f, r ? 2.4f : 6f, (float x, float z) =>
				{
					footprints.Add(new Rect(x - 3f, z - 3f, 6f, 6f));
					Solid("Conteneur", new Vector3(x, HeightAt(x, z) + 1.2f, z), new Vector3(r ? 6f : 2.4f, 2.6f, r ? 2.4f : 6f), m, null, 3f, 3f, collider: true, g6);
				});
			}
			float num9 = 1f;
			float num10 = 0f;
			float num11 = 1E+09f;
			for (int num12 = 0; num12 < 16; num12++)
			{
				float num13 = Mathf.Cos((float)num12 * 0.3927f);
				float num14 = Mathf.Sin((float)num12 * 0.3927f);
				float num15 = HeightAt(poi6.position.x + num13 * 55f, poi6.position.z + num14 * 55f);
				if (num15 < num11)
				{
					num11 = num15;
					num9 = num13;
					num10 = num14;
				}
			}
			Solid("Ponton", new Vector3(poi6.position.x + num9 * 46f, 1.15f, poi6.position.z + num10 * 46f), new Vector3(4f, 0.5f, 40f), mPlanks, null, 2f, 2f, collider: true, g6).transform.rotation = Quaternion.LookRotation(new Vector3(num9, 0f, num10));
			}
			Poi poi7 = Get("helix");
			Transform g7 = Group(poi7.displayName);
			TryPlace(poi7, 30f, 19f, (float x, float z) =>
			{
				Building("Bunker", x, z, 30f, 19f, 7f, mBunker, mRoof, 8f, 8f, g7);
				Solid("Étage", new Vector3(x + 6f, HeightAt(x, z) + 9f, z), new Vector3(11f, 4f, 11f), mBunker, mRoof, 8f, 8f, collider: true, g7);
			}, 80, poi7.radius * 0.4f);
			for (int num16 = 0; num16 < 2; num16++)
			{
				TryPlace(poi7, 10f, 8f, (float x, float z) =>
				{
					Building("Bloc", x, z, 10f, 8f, 4.5f, mBunker, mRoof, 8f, 8f, g7);
				});
			}
			for (int num17 = 0; num17 < 12; num17++)
			{
				bool r2 = Rnd() < 0.5f;
				TryPlace(poi7, r2 ? 9f : 0.7f, r2 ? 0.7f : 9f, (float x, float z) =>
				{
					Building("Mur d'enceinte", x, z, r2 ? 9f : 0.7f, r2 ? 0.7f : 9f, 3.2f, mBunker, null, 8f, 8f, g7);
				}, 30, poi7.radius);
			}
			void Clutter(string id, float lx, float lz, float size, float yaw, bool col = true)
			{
				float num18 = cx + lx;
				float num19 = cz + lz;
				if (PropLibrary.Spawn(id, new Vector3(num18, HeightAt(num18, num19), num19), yaw, size, g, col, byHeight: false, Hide) != null)
				{
					footprints.Add(new Rect(num18 - size * 0.5f, num19 - size * 0.5f, size, size));
				}
			}
			void Wall(float x, float z, float x2, float z2)
			{
				Solid("Mur", new Vector3(cx + x, y + 1.5f - 0.2f, cz + z), new Vector3(x2, 3.4f, z2), mPlanks, null, 2f, 2f, collider: true, g);
			}
		}

		private void Tent(float x, float z, Transform parent)
		{
			string text = ((Rnd() < 0.6f) ? "sf_tente_militaire" : "sf_tente_bache");
			if (!(PropLibrary.Spawn(text, new Vector3(x, HeightAt(x, z), z), (Rnd() < 0.5f) ? 0f : (90f + (Rnd() - 0.5f) * 10f), (text == "sf_tente_militaire") ? 4.6f : 4.2f, parent, collider: true, byHeight: false, Hide) != null))
			{
				MeshBuilder meshBuilder = new MeshBuilder(1);
				float y = 0f;
				Vector3 vector = new Vector3(-2.2f, y, -1.6f);
				Vector3 vector2 = new Vector3(2.2f, y, -1.6f);
				Vector3 vector3 = new Vector3(2.2f, y, 1.6f);
				Vector3 vector4 = new Vector3(-2.2f, y, 1.6f);
				Vector3 vector5 = new Vector3(-2.2f, 1.9f, 0f);
				Vector3 vector6 = new Vector3(2.2f, 1.9f, 0f);
				meshBuilder.Quad(0, vector, vector2, vector6, vector5, new Vector3(0f, 0.6f, -0.8f).normalized);
				meshBuilder.Quad(0, vector3, vector4, vector5, vector6, new Vector3(0f, 0.6f, 0.8f).normalized);
				meshBuilder.Quad(0, vector4, vector, vector5, vector5, Vector3.left);
				meshBuilder.Quad(0, vector2, vector3, vector6, vector6, Vector3.right);
				GameObject gameObject = new GameObject("Tente");
				gameObject.hideFlags = Hide;
				gameObject.transform.SetParent(parent, worldPositionStays: false);
				gameObject.transform.position = new Vector3(x, HeightAt(x, z) - 0.05f, z);
				gameObject.AddComponent<MeshFilter>().sharedMesh = meshBuilder.Build("Tente");
				gameObject.AddComponent<MeshRenderer>().sharedMaterial = mTent;
				gameObject.AddComponent<BoxCollider>();
			}
		}

		private void Tower(string name, float x, float z, float r, float h, Material m, Transform parent)
		{
			footprints.Add(new Rect(x - r, z - r, r * 2f, r * 2f));
			GameObject gameObject = new GameObject(name);
			gameObject.hideFlags = Hide;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.position = new Vector3(x, HeightAt(x, z) - 0.8f, z);
			gameObject.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Cylinder(r, h + 0.8f);
			gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
			CapsuleCollider capsuleCollider = gameObject.AddComponent<CapsuleCollider>();
			capsuleCollider.radius = r;
			capsuleCollider.height = h + 0.8f;
			capsuleCollider.center = new Vector3(0f, (h + 0.8f) / 2f, 0f);
			if (Reel && monde >= 2 && name == "Tour de refroidissement")
			{
				gameObject.GetComponent<MeshRenderer>().enabled = false;
				TourRefroidissement(new Vector3(x, HeightAt(x, z), z), r, h, parent);
			}
			if (Reel && monde >= 2 && name == "Silo")
			{
				// fût à tôle, dôme et échelle ; l'emprise ajoutée par le dessin est retirée pour ne rien déplacer autour
				gameObject.GetComponent<MeshRenderer>().enabled = false;
				int emprises = footprints.Count;
				Silo(new Vector3(x, HeightAt(x, z), z), r, h, parent);
				footprints.RemoveRange(emprises, footprints.Count - emprises);
			}
			if (Reel && (name == "Clocher" || name == "Cheminée"))
			{
				gameObject.GetComponent<MeshRenderer>().enabled = false;
				Vector3 sol = new Vector3(x, HeightAt(x, z), z);
				if (name == "Clocher")
				{
					Clocher(sol, h, parent);
				}
				else
				{
					CheminUsine(sol, r, h, parent);
				}
			}
		}

		private GameObject TreePrefab(string name, Mesh mesh, Material[] mats, float trunkR, float trunkH, Transform holder)
		{
			GameObject gameObject = new GameObject(name)
			{
				hideFlags = Hide
			};
			gameObject.transform.SetParent(holder, worldPositionStays: false);
			gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
			meshRenderer.sharedMaterials = mats;
			if (trunkR > 0f)
			{
				CapsuleCollider capsuleCollider = gameObject.AddComponent<CapsuleCollider>();
				capsuleCollider.radius = trunkR;
				capsuleCollider.height = trunkH;
				capsuleCollider.center = new Vector3(0f, trunkH / 2f, 0f);
			}
			LODGroup lODGroup = gameObject.AddComponent<LODGroup>();
			lODGroup.SetLODs(new LOD[1]
			{
				new LOD(0.012f, new Renderer[1] { meshRenderer })
			});
			lODGroup.RecalculateBounds();
			return gameObject;
		}

		private static Mesh GrassClump()
		{
			if (grassClump != null)
			{
				return grassClump;
			}
			List<Vector3> list = new List<Vector3>();
			List<Vector2> list2 = new List<Vector2>();
			List<int> list3 = new List<int>();
			List<Vector3> list4 = new List<Vector3>();
			for (int i = 0; i < 3; i++)
			{
				Quaternion quaternion = Quaternion.Euler(0f, (float)i * 60f, 0f);
				int count = list.Count;
				list.Add(quaternion * new Vector3(-0.5f, 0f, 0f));
				list.Add(quaternion * new Vector3(0.5f, 0f, 0f));
				list.Add(quaternion * new Vector3(0.55f, 1f, 0.08f));
				list.Add(quaternion * new Vector3(-0.45f, 1f, 0.08f));
				list2.Add(new Vector2(0f, 0f));
				list2.Add(new Vector2(1f, 0f));
				list2.Add(new Vector2(1f, 1f));
				list2.Add(new Vector2(0f, 1f));
				for (int j = 0; j < 4; j++)
				{
					list4.Add(Vector3.up);
				}
				list3.AddRange(new int[6]
				{
					count,
					count + 2,
					count + 1,
					count,
					count + 3,
					count + 2
				});
			}
			grassClump = new Mesh
			{
				name = "Touffe d'herbe"
			};
			grassClump.SetVertices(list);
			grassClump.SetUVs(0, list2);
			grassClump.SetNormals(list4);
			grassClump.SetTriangles(list3, 0);
			grassClump.RecalculateBounds();
			grassClump.RecalculateTangents();
			return grassClump;
		}

		private GameObject KenneyTree(string name, Transform holder)
		{
			string n = name.ToLowerInvariant();
			float num = 0.3f;
			bool flag = Kenney.Has("Nature/tree_oak");
			string text;
			float num2;
			if (n.Contains("buisson"))
			{
				text = (flag ? "Nature/plant_bushLarge" : "Ville/hedge");
				num2 = 1.6f;
				num = 0f;
			}
			else if (n.Contains("mort") || n.Contains("dead"))
			{
				text = ((n.Contains("trunk") & flag) ? "Nature/log_large" : "Ville/tree-high-crooked");
				num2 = (n.Contains("trunk") ? 1.2f : 8f);
				num = (n.Contains("trunk") ? 0f : 0.3f);
			}
			else if (n.Contains("sec"))
			{
				text = (flag ? "Nature/tree_oak_fall" : "Ville/tree-crooked");
				num2 = 7f;
			}
			else if (n.Contains("palm"))
			{
				text = (flag ? "Nature/tree_palmTall" : "Ville/tree-high-round");
				num2 = 8f;
				num = 0.22f;
			}
			else if (n.Contains("bouleau"))
			{
				if (flag)
				{
					if (n.EndsWith("_a"))
					{
						text = "Nature/tree_thin";
					}
					else
					{
						text = (n.EndsWith("_b") ? "Nature/tree_tall" : "Nature/tree_default");
					}
				}
				else
				{
					text = "Ville/tree-high-round";
				}
				num2 = 10f;
				num = 0.22f;
			}
			else if (n.Contains("jeune") || n.Contains("sapling"))
			{
				text = (flag ? "Nature/tree_pineSmallB" : "Ville/tree");
				num2 = 3.5f;
				num = 0.12f;
			}
			else if (n.Contains("enneig"))
			{
				text = (flag ? "Nature/tree_pineRoundB" : "Ville/tree-high");
				num2 = 9f;
			}
			else if (n.Contains("sapin") || n.Contains("pin") || n.Contains("epicea"))
			{
				if (flag)
				{
					if (n.EndsWith("_a"))
					{
						text = "Nature/tree_pineTallA";
					}
					else if (n.EndsWith("_b"))
					{
						text = "Nature/tree_pineTallB";
					}
					else if (n.EndsWith("_c"))
					{
						text = "Nature/tree_pineTallC";
					}
					else if (n.Contains("noble"))
					{
						text = "Nature/tree_pineRoundC";
					}
					else if (n.Contains("haut"))
					{
						text = "Nature/tree_pineTallD";
					}
					else
					{
						text = (n.Contains("epicea") ? "Nature/tree_pineTallB_detailed" : "Nature/tree_pineDefaultA");
					}
				}
				else
				{
					text = "Ville/tree-high";
				}
				num2 = ((n.Contains("haut") || n.Contains("epicea")) ? 13f : 10f);
			}
			else if (n.Contains("island"))
			{
				text = (flag ? "Nature/tree_detailed" : "Ville/tree");
				num2 = 7f;
			}
			else
			{
				text = (flag ? "Nature/tree_oak" : "Ville/tree");
				num2 = 7f;
			}
			if (Kenney.Has("Q_Stylise/PineTree_1"))
			{
				if (n.Contains("buisson"))
				{
					text = "Q_Stylise/Bush_Large";
				}
				else if ((!n.Contains("mort") && !n.Contains("dead")) || !n.Contains("trunk"))
				{
					if (!n.Contains("mort") && !n.Contains("dead"))
					{
						if (n.Contains("sec"))
						{
							text = "Q_Stylise/MapleTree_2";
						}
						else if (n.Contains("palm"))
						{
							text = "Q_Stylise/PalmTree_1";
						}
						else if (n.Contains("bouleau"))
						{
							text = v("Q_Stylise/BirchTree_1", "Q_Stylise/BirchTree_2", "Q_Stylise/BirchTree_3");
						}
						else if (!n.Contains("jeune") && !n.Contains("sapling"))
						{
							if (n.Contains("enneig"))
							{
								text = "Q_Stylise/PineTree_5";
							}
							else if (n.Contains("sapin") || n.Contains("pin") || n.Contains("epicea"))
							{
								if (n.EndsWith("_a"))
								{
									text = "Q_Stylise/PineTree_1";
								}
								else if (n.EndsWith("_b"))
								{
									text = "Q_Stylise/PineTree_2";
								}
								else if (n.EndsWith("_c"))
								{
									text = "Q_Stylise/PineTree_4";
								}
								else
								{
									text = (n.Contains("noble") ? "Q_Stylise/PineTree_5" : "Q_Stylise/PineTree_2");
								}
							}
							else if (n.Contains("island"))
							{
								text = "Q_Stylise/NormalTree_1";
							}
							else
							{
								text = ((!n.Contains("feuillu")) ? "Q_Stylise/MapleTree_1" : "Q_Stylise/NormalTree_2");
							}
						}
						else
						{
							text = "Q_Stylise/PineTree_3";
						}
					}
					else
					{
						text = (n.Contains("pin") ? "Q_Stylise/DeadTree_9" : v("Q_Stylise/DeadTree_1", "Q_Stylise/DeadTree_2", "Q_Stylise/DeadTree_4"));
					}
				}
				else
				{
					text = "Q_Nature/WoodLog_Moss";
					num2 = 0.9f;
				}
			}
			GameObject gameObject = new GameObject("kenney_" + text)
			{
				hideFlags = Hide
			};
			gameObject.transform.SetParent(holder, worldPositionStays: false);
			GameObject gameObject2 = Kenney.Spawn(text, gameObject.transform, Hide);
			if (gameObject2 == null)
			{
				Kill(gameObject);
				return null;
			}
			Renderer[] componentsInChildren = gameObject2.GetComponentsInChildren<Renderer>();
			Bounds bounds = componentsInChildren[0].bounds;
			Renderer[] array = componentsInChildren;
			foreach (Renderer renderer in array)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			gameObject2.transform.localScale *= num2 / Mathf.Max(0.01f, bounds.size.y);
			bounds = componentsInChildren[0].bounds;
			array = componentsInChildren;
			foreach (Renderer renderer2 in array)
			{
				bounds.Encapsulate(renderer2.bounds);
			}
			gameObject2.transform.position += Vector3.up * (gameObject.transform.position.y - bounds.min.y) + new Vector3(gameObject.transform.position.x - bounds.center.x, 0f, gameObject.transform.position.z - bounds.center.z);
			array = componentsInChildren;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].shadowCastingMode = ShadowCastingMode.On;
			}
			LODGroup lODGroup = gameObject.AddComponent<LODGroup>();
			lODGroup.SetLODs(new LOD[1]
			{
				new LOD(0.012f, componentsInChildren)
			});
			lODGroup.RecalculateBounds();
			if (num > 0f)
			{
				CapsuleCollider capsuleCollider = gameObject.AddComponent<CapsuleCollider>();
				capsuleCollider.radius = num;
				capsuleCollider.height = num2 * 0.6f;
				capsuleCollider.center = new Vector3(0f, num2 * 0.3f, 0f);
			}
			return gameObject;
			string v(string a, string b, string c)
			{
				if (!n.EndsWith("_a"))
				{
					if (!n.EndsWith("_b"))
					{
						return c;
					}
					return b;
				}
				return a;
			}
		}

		private void BuildVegetation(TerrainData td)
		{
			Transform holder = new GameObject("Modèles d'arbres")
			{
				hideFlags = Hide
			}.transform;
			holder.SetParent(_root, worldPositionStays: false);
			holder.position = new Vector3(0f, -500f, 0f);
			Material material = Photo("M_bark", ProcTex.Bark(Palette.Bark, seed), 0.05f);
			Material material2 = Photo("M_bark", ProcTex.Bark(Palette.DeadWood, seed + 1), 0.05f);
			material2.SetColor("_BaseColor", new Color(0.75f, 0.73f, 0.7f));
			Material material3 = Photo("M_palm", ProcTex.Bark(Palette.Hex("6B5A44"), seed + 2), 0.05f);
			Texture2D photo = Resources.Load<Texture2D>("Vegetation/feuillage/branche_sapin_diff");
			Texture2D nor = Resources.Load<Texture2D>("Vegetation/feuillage/branche_sapin_nor");
			Texture2D photo2 = Resources.Load<Texture2D>("Vegetation/feuillage/feuillage_diff");
			Texture2D nor2 = Resources.Load<Texture2D>("Vegetation/feuillage/feuillage_nor");
			Material material4 = Foliage(photo, nor, ProcTex.PineBranch(Palette.Pine, seed), new Color(0.85f, 0.92f, 0.85f));
			Material material5 = Foliage(photo, nor, ProcTex.PineBranch(Palette.Hex("8FA49A"), seed + 3), new Color(0.95f, 1f, 1f));
			Material material6 = Foliage(photo2, nor2, ProcTex.LeafCluster(Palette.Leaf, seed), Color.white);
			Material material7 = Foliage(photo2, nor2, ProcTex.LeafCluster(Palette.Hex("6B7436"), seed + 4), new Color(1f, 0.82f, 0.5f));
			Material material8 = Foliage(photo2, nor2, ProcTex.LeafCluster(Palette.Hex("45552F"), seed + 5), new Color(0.8f, 0.9f, 0.75f));
			Material material9 = CutoutMat(ProcTex.PalmFrond(Palette.Palm, seed), Color.white);
			GameObject[] array = new GameObject[7]
			{
				TreePrefab("Pin", MeshFactory.Pine(seed), new Material[2] { material, material4 }, 0.3f, 9f, holder),
				TreePrefab("Pin enneigé", MeshFactory.Pine(seed + 1), new Material[2] { material, material5 }, 0.3f, 9f, holder),
				TreePrefab("Feuillu", MeshFactory.Broadleaf(seed), new Material[2] { material, material6 }, 0.34f, 5f, holder),
				TreePrefab("Feuillu sec", MeshFactory.Broadleaf(seed + 1), new Material[2] { material, material7 }, 0.34f, 5f, holder),
				TreePrefab("Palmier", MeshFactory.Palm(seed), new Material[2] { material3, material9 }, 0.26f, 7f, holder),
				TreePrefab("Arbre mort", MeshFactory.DeadTree(seed), new Material[1] { material2 }, 0.26f, 5f, holder),
				TreePrefab("Buisson", MeshFactory.Bush(seed), new Material[1] { material8 }, 0f, 0f, holder)
			};
			bool flag = Vegetation.Has("island_tree_02");
			if (flag)
			{
				List<GameObject> list = new List<GameObject>(array);
				list.Add(Vegetation.Prefab("fir_sapling_medium", holder, 0.12f, 3f));
				list.Add(Vegetation.Prefab("island_tree_02", holder, 0.3f, 6f));
				list.Add(Vegetation.Prefab("island_tree_02", holder, 0.3f, 6f));
				list.Add(Vegetation.Prefab("dead_tree_trunk_02", holder, 0.35f, 2f));
				if (!list.Contains(null))
				{
					array = list.ToArray();
				}
				else
				{
					flag = false;
				}
			}
			List<int> list2 = new List<int>();
			List<int> list3 = new List<int>();
			List<int> list4 = new List<int>();
			List<int> list5 = new List<int>();
			List<GameObject> list6;
			if (flag)
			{
				list6 = new List<GameObject>(array);
				string[] array2 = new string[7] { "sapin_a", "sapin_b", "sapin_c", "sapin_noble", "sapin_haut", "epicea", "pin_sylvestre" };
				foreach (string id in array2)
				{
					AddTree(id, 0.32f, 7f, list2);
				}
				array2 = new string[3] { "bouleau_a", "bouleau_b", "bouleau_c" };
				foreach (string id2 in array2)
				{
					AddTree(id2, 0.18f, 6f, list3);
				}
				array2 = new string[3] { "arbre_mort_a", "arbre_mort_b", "pin_mort" };
				foreach (string id3 in array2)
				{
					AddTree(id3, 0.25f, 6f, list4);
				}
				AddTree("sapin_jeune", 0.1f, 2f, list5);
				// style réaliste : pas de palmier procédural, des pins sylvestres scannés sur la côte et les zones sèches
				if (!Kenney.On && Vegetation.Has("pin_sylvestre"))
				{
					GameObject pinCotier = Vegetation.Prefab("pin_sylvestre", holder, 0.32f, 7f);
					if (pinCotier != null)
					{
						pinCotier.name = "pin_sylvestre_cotier";
						list6[4] = pinCotier;
					}
				}
				array = list6.ToArray();
			}
			bool flag2 = list2.Count > 0 && list3.Count > 0 && list4.Count > 0 && list5.Count > 0;
			if (Kenney.On && Kenney.Has("Ville/tree"))
			{
				for (int j = 0; j < array.Length; j++)
				{
					GameObject gameObject = KenneyTree((array[j] != null) ? array[j].name : "", holder);
					if (gameObject != null)
					{
						array[j] = gameObject;
					}
				}
			}
			for (int num10 = 0; num10 < array.Length; num10++)
			{
				// vent : les arbres se balancent (les pins et les arbres morts moins), les feuilles frémissent
				if (array[num10] == null)
				{
					continue;
				}
				string text10 = array[num10].name.ToLowerInvariant();
				float amplitude = 0.22f;
				float fremissement = 0.03f;
				if (text10.Contains("mort") || text10.Contains("dead") || text10.Contains("trunk") || text10.Contains("log"))
				{
					amplitude = 0.05f;
					fremissement = 0f;
				}
				else if (text10.Contains("buisson") || text10.Contains("bush"))
				{
					amplitude = 0.07f;
					fremissement = 0.02f;
				}
				else if (text10.Contains("palm"))
				{
					amplitude = 0.35f;
					fremissement = 0.04f;
				}
				else if (text10.Contains("sapin") || text10.Contains("pin") || text10.Contains("fir") || text10.Contains("epicea"))
				{
					amplitude = 0.16f;
					fremissement = 0.015f;
				}
				// au loin, l'arbre devient deux panneaux croisés portant son image (gros gain en triangles et en appels de dessin)
				if (!Kenney.On)
				{
					TreeImpostor.Add(array[num10]);
				}
				Vent.Prototype(array[num10], amplitude, fremissement);
			}
			TreePrototype[] array3 = new TreePrototype[array.Length];
			for (int k = 0; k < array.Length; k++)
			{
				array3[k] = new TreePrototype
				{
					prefab = array[k]
				};
			}
			td.treePrototypes = array3;
			td.RefreshPrototypes();
			List<TreeInstance> trees = new List<TreeInstance>();
			for (int l = 0; (float)l < (float)treeAttempts * Area; l++)
			{
				float num = (Rnd() - 0.5f) * (size - 24f);
				float num2 = (Rnd() - 0.5f) * (size - 24f);
				float num3 = HeightAt(num, num2);
				if (num3 < 1.1f || RoadDistAt(num, num2) < 7.5f || PoiNear(num, num2, -4f) != null || SlopeAt(num, num2) > 0.75f)
				{
					continue;
				}
				Biome biome = BiomeAt(num, num2);
				float num4 = Smooth(-0.25f, 0.25f, Fbm(num, num2, 55f, 2, 700f));
				float num5 = Rnd();
				float num6 = 0.8f + Rnd() * 0.6f;
				bool flag3 = false;
				foreach (Vector3 oasis in OasisList)
				{
					if (new Vector2(oasis.x - num, oasis.z - num2).magnitude < 40f)
					{
						flag3 = true;
					}
				}
				if (flag3 && (biome == Biome.Arid || biome == Biome.Beach || biome == Biome.Prairie))
				{
					if (num5 < 0.45f)
					{
						Put(4, num, num2, num6 * 1.1f);
					}
					continue;
				}
				switch (biome)
				{
				case Biome.Forest:
					if (flag2)
					{
						if (num5 < 0.42f * num4 + 0.08f)
						{
							Put(Pick(list2), num, num2, num6 * 0.9f);
						}
						else if (num5 < 0.55f * num4 + 0.12f)
						{
							Put(Pick(list3), num, num2, num6 * 0.85f);
						}
						else if (num5 < 0.66f * num4 + 0.14f)
						{
							Put((Rnd() < 0.6f) ? 8 : 9, num, num2, num6 * ((Rnd() < 0.5f) ? 1.6f : 2.2f));
						}
						else if (num5 < 0.74f * num4 + 0.17f)
						{
							Put(Pick(list5), num, num2, num6 * 0.9f);
						}
						else if (num5 < 0.74f * num4 + 0.2f)
						{
							Put(Pick(list4), num, num2, num6 * 0.9f);
						}
					}
					else if (num5 < 0.36f * num4 + 0.07f)
					{
						Put(0, num, num2, num6 * 1.15f);
					}
					else if (num5 < 0.66f * num4 + 0.1f)
					{
						if (flag)
						{
							Put((Rnd() < 0.6f) ? 8 : 9, num, num2, num6 * ((Rnd() < 0.5f) ? 1.6f : 2.2f));
						}
						else
						{
							Put((Rnd() < 0.8f) ? 2 : 3, num, num2, num6 * 1.1f);
						}
					}
					else if (num5 < 0.78f)
					{
						if (flag)
						{
							Put(8, num, num2, num6 * 0.75f);
						}
						else
						{
							Put(6, num, num2, num6);
						}
					}
					break;
				case Biome.Snow:
					if (flag2)
					{
						if (num5 < 0.24f * num4 + 0.02f)
						{
							Put(Pick(list2), num, num2, num6 * 0.85f);
						}
						else if (num5 < 0.3f)
						{
							Put(Pick(list5), num, num2, num6);
						}
					}
					else if (num5 < 0.2f * num4)
					{
						Put(1, num, num2, num6 * 1.1f);
					}
					break;
				case Biome.Marsh:
					if (flag2)
					{
						if (num5 < 0.14f)
						{
							Put(Pick(list4), num, num2, num6 * 0.8f);
						}
						else if (num5 < 0.24f)
						{
							Put(Pick(list3), num, num2, num6 * 0.75f);
						}
						else if (num5 < 0.32f)
						{
							Put(10, num, num2, num6);
						}
					}
					else if (num5 < 0.26f)
					{
						if (flag && Rnd() < 0.35f)
						{
							Put(10, num, num2, num6);
						}
						else
						{
							Put(5, num, num2, num6);
						}
					}
					else if (num5 < 0.4f && !flag)
					{
						Put(6, num, num2, num6 * 0.9f);
					}
					break;
				case Biome.Prairie:
					if (flag2)
					{
						if (num5 < 0.025f)
						{
							Put(Pick(list3), num, num2, num6);
						}
						else if (num5 < 0.04f)
						{
							Put(8, num, num2, num6 * 2f);
						}
						else if (num5 < 0.05f)
						{
							Put(Pick(list2), num, num2, num6);
						}
					}
					else if (num5 < 0.05f)
					{
						if (flag)
						{
							Put(8, num, num2, num6 * 2f);
						}
						else
						{
							Put((Rnd() < 0.5f) ? 2 : 3, num, num2, num6 * 1.2f);
						}
					}
					else if (num5 < 0.13f && !flag)
					{
						Put(6, num, num2, num6);
					}
					break;
				case Biome.Arid:
					if (num5 < 0.06f + ((num3 < 6f) ? 0.1f : 0f))
					{
						Put(4, num, num2, num6);
					}
					else if (num5 < 0.1f)
					{
						Put(5, num, num2, num6 * 0.6f);
					}
					break;
				}
			}
			td.SetTreeInstances(trees.ToArray(), snapToHeightmap: false);
			if (PropLibrary.Has("sf_tronc_tombe"))
			{
				Transform parent = Group("Troncs tombés");
				int num7 = 0;
				for (int m = 0; m < 4000; m++)
				{
					if (num7 >= Mathf.RoundToInt(size * size / 6000f))
					{
						break;
					}
					float x = (Rnd() - 0.5f) * (size - 24f);
					float z = (Rnd() - 0.5f) * (size - 24f);
					if (BiomeAt(x, z) == Biome.Forest && !(RoadDistAt(x, z) < 6f) && PoiNear(x, z, 0f) == null && !(SlopeAt(x, z) > 0.35f) && PropLibrary.Spawn("sf_tronc_tombe", new Vector3(x, HeightAt(x, z) - 0.12f, z), Rnd() * 360f, 6f + Rnd() * 4f, parent, collider: true, byHeight: false, Hide) != null)
					{
						num7++;
					}
				}
			}
			if (!Kenney.On)
			{
				ForestFloor(trees);
			}
			int num8 = detailRes;
			td.SetDetailResolution(num8, 32);
			td.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
			Texture2D blades = ProcTex.GrassBlades(seed);
			List<DetailPrototype> list7 = new List<DetailPrototype>
			{
				Grass(Palette.Hex("6F8248"), 0.5f, 0.9f, "verte"),
				Grass(Palette.Hex("A39A5C"), 0.4f, 0.8f, "sèche"),
				Grass(Palette.Hex("5A6C3E"), 0.6f, 1.1f, "haute")
			};
			if (!Kenney.On)
			{
				// style réaliste : touffes d'herbe scannées (Poly Haven) à la place des herbes procédurales
				(string id, float minS, float maxS, Color sain, Color sec)[] herbes = new(string, float, float, Color, Color)[3]
				{
					("grass_medium_01__mid_a", 3.4f, 4.8f, new Color(0.95f, 0.97f, 0.9f), new Color(0.92f, 0.86f, 0.66f)),
					("grass_medium_01__large_a", 3.2f, 4.4f, new Color(1f, 0.9f, 0.68f), new Color(0.88f, 0.76f, 0.52f)),
					("grass_medium_01__tall_a", 3.2f, 4.4f, new Color(0.9f, 0.95f, 0.85f), new Color(0.95f, 0.88f, 0.66f))
				};
				for (int numH = 0; numH < herbes.Length; numH++)
				{
					DetailPrototype detailH = LitterProto(herbes[numH].id, 0.02f, 0.25f, herbes[numH].minS, herbes[numH].maxS, holder);
					if (detailH != null)
					{
						detailH.healthyColor = herbes[numH].sain;
						detailH.dryColor = herbes[numH].sec;
						detailH.noiseSpread = 0.35f;
						list7[numH] = detailH;
					}
				}
			}
			bool flag4 = Kenney.Has("Q_Stylise/Grass_Large_Extruded");
			DetailPrototype detailPrototype = (Kenney.On ? KDetail(flag4 ? "Q_Stylise/Grass_Large_Extruded" : "Nature/grass_large", 0.9f, 1.5f) : Real("grass_medium_02", 3, 0.8f, 1.3f));
			DetailPrototype detailPrototype2 = (Kenney.On ? KDetail(flag4 ? "Q_Stylise/Plant_1" : "Nature/plant_bushSmall", 0.7f, 1.1f) : Real("fern_02", 3, 0.7f, 1.2f));
			DetailPrototype detailPrototype3 = (Kenney.On ? KDetail((!flag4) ? ((rng.Next(3) == 0) ? "Nature/flower_redA" : ((rng.Next(2) == 0) ? "Nature/flower_yellowA" : "Nature/flower_purpleA")) : ((rng.Next(3) == 0) ? "Q_Stylise/Flower_3_Clump" : ((rng.Next(2) == 0) ? "Q_Stylise/Flower_4_Clump" : "Q_Stylise/Flower_1_Clump")), 0.8f, 1.3f) : Real("dandelion_01", 3, 0.8f, 1.2f));
			bool flag5 = detailPrototype != null && detailPrototype2 != null && detailPrototype3 != null;
			if (flag5)
			{
				list7.Add(detailPrototype);
				list7.Add(detailPrototype2);
				list7.Add(detailPrototype3);
			}
			foreach (DetailPrototype item in list7)
			{
				// vent : l'herbe ondule nettement, les plantes et les fleurs un peu moins
				string text9 = ((item != null && item.prototype != null) ? item.prototype.name.ToLowerInvariant() : "");
				bool flag9 = text9.Contains("flower") || text9.Contains("fleur") || text9.Contains("dandelion") || text9.Contains("fern") || text9.Contains("plant");
				Vent.Prototype(item?.prototype, flag9 ? 0.06f : 0.1f, flag9 ? 0.012f : 0.01f);
			}
			int litterFirst = list7.Count;
			List<(string id, float weight, float minS, float maxS)> litter = new List<(string, float, float, float)>();
			if (!Kenney.On && flag5 && Array.IndexOf(Environment.GetCommandLineArgs(), "-sans-debris") < 0)
			{
				// sol forestier : écorces, branches mortes, radicelles, petites plantes, cailloux (instanciés par le terrain)
				(string, float, float, float, float, float)[] array0 = new(string, float, float, float, float, float)[15]
				{
					("bark_debris_01__a", 0.1f, 0.8f, 1.6f, 0.02f, 1f),
					("bark_debris_01__b", 0.1f, 0.8f, 1.6f, 0.02f, 1f),
					("bark_debris_01__c", 0.1f, 0.8f, 1.6f, 0.02f, 1f),
					("bark_debris_01__d", 0.1f, 0.8f, 1.6f, 0.02f, 1f),
					("dry_branches_medium_01__a", 0.08f, 0.8f, 1.5f, 0.02f, 1f),
					("dry_branches_medium_01__b", 0.1f, 0.8f, 1.5f, 0.02f, 1f),
					("dry_branches_medium_01__c", 0.1f, 0.8f, 1.5f, 0.02f, 1f),
					("root_cluster_02__c", 0.05f, 0.8f, 1.4f, 0.05f, 1f),
					("root_cluster_02__e", 0.05f, 0.8f, 1.4f, 0.05f, 1f),
					("weed_plant_02__a", 0.1f, 1.8f, 3.2f, 0f, 0.35f),
					("weed_plant_02__c", 0.1f, 1.8f, 3.2f, 0f, 0.35f),
					("shrub_03__a", 0.07f, 2f, 3.5f, 0f, 0.35f),
					("shrub_03__b", 0.07f, 2f, 3.5f, 0f, 0.35f),
					("rock_07", 0.1f, 1f, 3f, 0.3f, 1f),
					("stone_01", 0.1f, 1.5f, 4f, 0.3f, 1f)
				};
				for (int num0 = 0; num0 < array0.Length; num0++)
				{
					(string, float, float, float, float, float) tuple0 = array0[num0];
					DetailPrototype detailPrototype0 = LitterProto(tuple0.Item1, tuple0.Item5, tuple0.Item6, tuple0.Item3, tuple0.Item4, holder);
					if (detailPrototype0 != null)
					{
						list7.Add(detailPrototype0);
						litter.Add((tuple0.Item1, tuple0.Item2, tuple0.Item3, tuple0.Item4));
					}
				}
			}
			td.detailPrototypes = list7.ToArray();
			td.wavingGrassTint = Palette.Hex("C8D2B4");
			td.wavingGrassAmount = 0.25f;
			td.wavingGrassStrength = 0.35f;
			td.wavingGrassSpeed = 0.4f;
			int[,] array4 = new int[num8, num8];
			int[,] array5 = new int[num8, num8];
			int[,] array6 = new int[num8, num8];
			int[,] array7 = new int[num8, num8];
			int[,] array8 = new int[num8, num8];
			int[,] array9 = new int[num8, num8];
			float num9 = size / (float)num8;
			bool[,] array10 = new bool[num8, num8];
			foreach (Rect footprint in footprints)
			{
				int num10 = Mathf.Max(0, (int)((footprint.xMin + half) / num9));
				int num11 = Mathf.Min(num8 - 1, (int)((footprint.xMax + half) / num9));
				int num12 = Mathf.Max(0, (int)((footprint.yMin + half) / num9));
				int num13 = Mathf.Min(num8 - 1, (int)((footprint.yMax + half) / num9));
				for (int n = num12; n <= num13; n++)
				{
					for (int num14 = num10; num14 <= num11; num14++)
					{
						array10[n, num14] = true;
					}
				}
			}
			float[,] canopy = ((!Kenney.On && flag5) ? Canopy(trees, num8) : null);
			float[,] array11 = new float[num8, num8];
			for (int num15 = 0; num15 < num8; num15++)
			{
				for (int num16 = 0; num16 < num8; num16++)
				{
					array11[num15, num16] = (array10[num15, num16] ? 0f : 99f);
				}
			}
			for (int num17 = 0; num17 < num8; num17++)
			{
				for (int num18 = 0; num18 < num8; num18++)
				{
					float num19 = array11[num17, num18];
					if (num18 > 0)
					{
						num19 = Mathf.Min(num19, array11[num17, num18 - 1] + 1f);
					}
					if (num17 > 0)
					{
						num19 = Mathf.Min(num19, array11[num17 - 1, num18] + 1f);
					}
					if (num18 > 0 && num17 > 0)
					{
						num19 = Mathf.Min(num19, array11[num17 - 1, num18 - 1] + 1.414f);
					}
					if (num18 < num8 - 1 && num17 > 0)
					{
						num19 = Mathf.Min(num19, array11[num17 - 1, num18 + 1] + 1.414f);
					}
					array11[num17, num18] = num19;
				}
			}
			for (int num20 = num8 - 1; num20 >= 0; num20--)
			{
				for (int num21 = num8 - 1; num21 >= 0; num21--)
				{
					float num22 = array11[num20, num21];
					if (num21 < num8 - 1)
					{
						num22 = Mathf.Min(num22, array11[num20, num21 + 1] + 1f);
					}
					if (num20 < num8 - 1)
					{
						num22 = Mathf.Min(num22, array11[num20 + 1, num21] + 1f);
					}
					if (num21 < num8 - 1 && num20 < num8 - 1)
					{
						num22 = Mathf.Min(num22, array11[num20 + 1, num21 + 1] + 1.414f);
					}
					if (num21 > 0 && num20 < num8 - 1)
					{
						num22 = Mathf.Min(num22, array11[num20 + 1, num21 - 1] + 1.414f);
					}
					array11[num20, num21] = num22;
				}
			}
			for (int num23 = 0; num23 < num8; num23++)
			{
				for (int num24 = 0; num24 < num8; num24++)
				{
					float num25 = 0f - half + ((float)num24 + 0.5f) * num9;
					float num26 = 0f - half + ((float)num23 + 0.5f) * num9;
					if (array10[num23, num24])
					{
						continue;
					}
					float num27 = HeightAt(num25, num26);
					if (num27 < 0.6f)
					{
						continue;
					}
					float num28 = Fbm(num25, num26, 6f, 2, 77f) * 1.6f;
					float num29 = Smooth(0.6f, 1.25f, num27) * Smooth(3.2f, 6.5f, RoadDistAt(num25, num26) + num28) * Smooth(0.6f, 2.6f, array11[num23, num24] + num28 * 0.6f);
					float a = Mathf.Abs(num25 - ShelterCenter.x) - 6.5f;
					float b = Mathf.Abs(num26 - ShelterCenter.z) - 5.5f;
					num29 *= Smooth(-0.5f, 2.5f, Mathf.Max(a, b) + num28);
					if (!(num29 < 0.02f))
					{
						float num30 = 1f;
						Poi poi = PoiNear(num25, num26, 2f);
						if (poi != null)
						{
							float num31 = new Vector2(poi.position.x - num25, poi.position.z - num26).magnitude - poi.radius;
							num30 = Mathf.Lerp(IsUrban(poi.id) ? 0.2f : 0.55f, 1f, Smooth(-8f, 2f, num31 + num28));
						}
						num30 *= num29;
						float num32 = Rnd();
						// plaques d'herbe : ici vertes et rases, là sèches et hautes (pas de tirage : bruit fixe)
						float plaque = Kenney.On ? 0.5f : Smooth(-0.2f, 0.35f, Fbm(num25, num26, 27f, 3, 311f));
						float epars = Kenney.On ? 1f : Mathf.Lerp(0.35f, 1.25f, Smooth(-0.55f, 0.15f, Fbm(num25, num26, 9f, 2, 523f)));
						switch (BiomeAt(num25, num26))
						{
						case Biome.Forest:
						{
							// réaliste : sous-bois dégagé sous les arbres (mousse, fougères, débris), herbe dans les clairières
							float num0 = ((canopy != null) ? Mathf.Clamp01(canopy[num23, num24] / 2f) : 0f);
							float num1 = 1f - 0.75f * num0;
							array4[num23, num24] = D(num30 * num1 * (5f + num32 * 5f) * (Kenney.On ? 1f : (epars * (1.2f - 0.8f * plaque))));
							if (!Kenney.On)
							{
								array5[num23, num24] = Fixe(num30 * num1 * plaque * epars * (3f + num32 * 4f), num23, num24);
								array6[num23, num24] = Fixe(num30 * num1 * plaque * epars * 2.2f * num32, num24, num23);
							}
							array7[num23, num24] = D(num30 * num1 * (2f + 3.5f * num32));
							array8[num23, num24] = ((num32 > 0.5f - 0.3f * num0) ? D(num30 * (2f + 1.5f * num0) + 0.5f) : 0);
							array9[num23, num24] = ((num32 > 0.93f && Rnd() < num30) ? 1 : 0);
							break;
						}
						case Biome.Prairie:
							array4[num23, num24] = D(num30 * (4.5f + num32 * 4f) * (Kenney.On ? 1f : (epars * (1.25f - 0.95f * plaque))));
							array5[num23, num24] = D(num30 * (4f + num32 * 5f) * (Kenney.On ? 1f : (epars * (0.45f + 1.1f * plaque))));
							if (!Kenney.On)
							{
								array6[num23, num24] = Fixe(num30 * plaque * epars * (1f + 3f * num32), num24, num23);
							}
							array7[num23, num24] = D(num30 * (3f + 3.5f * num32));
							array9[num23, num24] = ((num32 > 0.72f && Rnd() < num30) ? ((!(num32 > 0.9f)) ? 1 : 2) : 0);
							break;
						case Biome.Arid:
							array5[num23, num24] = ((num32 < (Kenney.On ? 0.25f : (0.15f + 0.6f * plaque)) * num30) ? 1 : 0);
							break;
						case Biome.Marsh:
							array6[num23, num24] = D(num30 * (4f + num32 * 6f));
							break;
						}
					}
				}
			}
			td.SetDetailLayer(0, 0, 0, array4);
			td.SetDetailLayer(0, 0, 1, array5);
			td.SetDetailLayer(0, 0, 2, array6);
			if (flag5)
			{
				td.SetDetailLayer(0, 0, 3, array7);
				td.SetDetailLayer(0, 0, 4, array8);
				td.SetDetailLayer(0, 0, 5, array9);
			}
			if (litter.Count > 0)
			{
				LitterLayers(td, canopy ?? Canopy(trees, num8), litter, litterFirst, num8, array10);
			}
			Terrain.Flush();
			Mesh[] array12 = new Mesh[3]
			{
				MeshFactory.Rock(seed),
				MeshFactory.Rock(seed + 1),
				MeshFactory.Rock(seed + 2)
			};
			Texture2D tex = ProcTex.Ground(Palette.Rock, Palette.Rock * 0.6f, 0.34f, 0.2f, 41f, out var normal, 4.5f, 256, 1f);
			Material material10 = ((Res("T_rock") != null) ? Mat(Res("T_rock"), new Color(0.92f, 0.9f, 0.88f), 0.1f, Res("T_rock_nor")) : Mat(tex, Color.white, 0.12f, normal));
			Mats.Tiling(material10, new Vector2(1f, 1f));
			Transform parent2 = Group("Rochers");
			bool flag6 = PropLibrary.Has("boulder_01");
			int num33 = 0;
			int num34 = 0;
			while ((float)num33 < (float)(flag6 ? (rockCount / 2) : rockCount) * Area && (float)num34 < (float)(rockCount * 30) * Area)
			{
				float x2 = (Rnd() - 0.5f) * (size - 24f);
				float z2 = (Rnd() - 0.5f) * (size - 24f);
				float num35 = HeightAt(x2, z2);
				if (!(num35 < 0.3f) && !(RoadDistAt(x2, z2) < 6f) && PoiNear(x2, z2, 0f) == null)
				{
					Biome biome2 = BiomeAt(x2, z2);
					float num36;
					switch (biome2)
					{
					default:
						num36 = 0.12f;
						break;
					case Biome.Beach:
						num36 = 0.25f;
						break;
					case Biome.Arid:
					case Biome.Snow:
						num36 = 0.5f;
						break;
					case Biome.Rock:
						num36 = 1f;
						break;
					}
					float num37 = num36;
					if (!(Rnd() > num37))
					{
						float num38 = 0.5f + Rnd() * Rnd() * 3.2f;
						if (flag6)
						{
							string text = (((biome2 == Biome.Forest || biome2 == Biome.Prairie || biome2 == Biome.Marsh) && Rnd() < 0.6f) ? "rock_moss_set_01" : "boulder_01");
							if (text == "boulder_01" && PropLibrary.Has("namaqualand_boulder_04") && Rnd() < 0.6f)
							{
								text = (new string[3] { "namaqualand_boulder_02", "namaqualand_boulder_04", "namaqualand_boulder_05" })[rng.Next(3)];
							}
							GameObject gameObject2 = PropLibrary.Spawn(text, new Vector3(x2, num35 - 0.25f * num38, z2), Rnd() * 360f, num38 * ((text == "boulder_01") ? 1.3f : 2.4f), parent2, collider: true, byHeight: false, Hide);
							if (gameObject2 != null)
							{
								gameObject2.transform.position += Vector3.down * 0.18f * num38;
								if (SlopeAt(x2, z2) > 0.95f)
								{
									// collé à une falaise : enfoui, et non supprimé, pour garder le même numéro dans les sauvegardes
									gameObject2.transform.position += Vector3.down * 60f;
								}
								if (num38 < 1.6f)
								{
									Rocks.Add(gameObject2.transform);
								}
							}
							num33++;
						}
						else
						{
							GameObject gameObject3 = new GameObject("Rocher");
							gameObject3.hideFlags = Hide;
							gameObject3.transform.SetParent(parent2, worldPositionStays: false);
							gameObject3.transform.position = new Vector3(x2, num35 - 0.15f * num38, z2);
							gameObject3.transform.rotation = Quaternion.Euler(Rnd() * 20f - 10f, Rnd() * 360f, Rnd() * 20f - 10f);
							gameObject3.transform.localScale = new Vector3(num38 * (0.8f + Rnd() * 0.5f), num38 * (0.7f + Rnd() * 0.5f), num38);
							gameObject3.AddComponent<MeshFilter>().sharedMesh = array12[rng.Next(3)];
							gameObject3.AddComponent<MeshRenderer>().sharedMaterial = material10;
							SphereCollider sphereCollider = gameObject3.AddComponent<SphereCollider>();
							sphereCollider.radius = 0.85f;
							sphereCollider.center = new Vector3(0f, 0.25f, 0f);
							num33++;
						}
					}
				}
				num34++;
			}
			BuildCliffs();
			void AddTree(string id4, float r, float h, List<int> into)
			{
				GameObject gameObject4 = (Vegetation.Has(id4) ? Vegetation.Prefab(id4, holder, r, h) : null);
				if (!(gameObject4 == null))
				{
					into.Add(list6.Count);
					list6.Add(gameObject4);
				}
			}
			// arrondi au hasard sans toucher au tirage de l'île (les caisses et les arbres viennent après)
			static int Fixe(float v, int i, int j)
			{
				float f = Mathf.Sin((float)i * 12.9898f + (float)j * 78.233f) * 43758.547f;
				return (int)Mathf.Floor(v + (f - Mathf.Floor(f)));
			}
			int D(float v)
			{
				float num39 = Mathf.Floor(v);
				return (int)num39 + ((Rnd() < v - num39) ? 1 : 0);
			}
			static Material Foliage(Texture2D texture2D, Texture2D tex2, Texture2D fallback, Color tint)
			{
				Material material11 = CutoutMat((texture2D != null) ? texture2D : fallback, (texture2D != null) ? tint : Color.white);
				if (texture2D != null)
				{
					Mats.Normal(material11, tex2, 0.7f);
				}
				return material11;
			}
			DetailPrototype Grass(Color tint, float minH, float maxH, string name)
			{
				if (Kenney.On)
				{
					tint = Stylize(tint);
				}
				Material material11 = Mats.Lit(tint, 0.05f);
				material11.name = "Herbe " + name;
				Mats.Albedo(material11, blades);
				Mats.Cutout(material11, 0.35f);
				Mats.SameNormalBothSides(material11);
				GameObject gameObject4 = new GameObject("Touffe " + name)
				{
					hideFlags = Hide
				};
				gameObject4.transform.SetParent(holder, worldPositionStays: false);
				gameObject4.AddComponent<MeshFilter>().sharedMesh = GrassClump();
				MeshRenderer meshRenderer = gameObject4.AddComponent<MeshRenderer>();
				meshRenderer.sharedMaterial = material11;
				meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
				return new DetailPrototype
				{
					prototype = gameObject4,
					usePrototypeMesh = true,
					renderMode = DetailRenderMode.VertexLit,
					useInstancing = true,
					healthyColor = new Color(0.92f, 0.95f, 0.86f),
					dryColor = new Color(1f, 0.88f, 0.62f),
					minWidth = 0.7f,
					maxWidth = 1.2f,
					minHeight = minH,
					maxHeight = maxH,
					noiseSpread = 0.22f
				};
			}
			DetailPrototype KDetail(string text2, float minH, float maxH)
			{
				if (!Kenney.Has(text2))
				{
					return null;
				}
				GameObject gameObject4 = Kenney.Spawn(text2, holder, Hide);
				MeshFilter[] componentsInChildren = gameObject4.GetComponentsInChildren<MeshFilter>();
				if (componentsInChildren.Length == 0)
				{
					Kill(gameObject4);
					return null;
				}
				List<CombineInstance> list8 = new List<CombineInstance>();
				List<Material> list9 = new List<Material>();
				Matrix4x4 worldToLocalMatrix = holder.worldToLocalMatrix;
				MeshFilter[] array13 = componentsInChildren;
				foreach (MeshFilter meshFilter in array13)
				{
					MeshRenderer component = meshFilter.GetComponent<MeshRenderer>();
					for (int num40 = 0; num40 < meshFilter.sharedMesh.subMeshCount; num40++)
					{
						list8.Add(new CombineInstance
						{
							mesh = meshFilter.sharedMesh,
							subMeshIndex = num40,
							transform = worldToLocalMatrix * meshFilter.transform.localToWorldMatrix
						});
						list9.Add(component.sharedMaterials[Mathf.Min(num40, component.sharedMaterials.Length - 1)]);
					}
				}
				Mesh mesh = new Mesh
				{
					name = text2 + " (détail)"
				};
				mesh.CombineMeshes(list8.ToArray(), mergeSubMeshes: false, useMatrices: true);
				mesh.RecalculateUVDistributionMetrics(); // sans elle, le chargement progressif garde des images trop petites (murs flous de près)
				float num41 = 0.6f / Mathf.Max(0.05f, mesh.bounds.size.y);
				Vector3[] vertices = mesh.vertices;
				for (int num42 = 0; num42 < vertices.Length; num42++)
				{
					vertices[num42] *= num41;
				}
				mesh.vertices = vertices;
				mesh.RecalculateBounds();
				Kill(gameObject4);
				GameObject gameObject5 = new GameObject(text2 + " (détail)")
				{
					hideFlags = Hide
				};
				gameObject5.transform.SetParent(holder, worldPositionStays: false);
				gameObject5.AddComponent<MeshFilter>().sharedMesh = mesh;
				MeshRenderer meshRenderer = gameObject5.AddComponent<MeshRenderer>();
				meshRenderer.sharedMaterials = list9.ToArray();
				meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
				return new DetailPrototype
				{
					prototype = gameObject5,
					usePrototypeMesh = true,
					renderMode = DetailRenderMode.VertexLit,
					useInstancing = true,
					healthyColor = Color.white,
					dryColor = new Color(1f, 0.92f, 0.75f),
					minWidth = minH,
					maxWidth = maxH,
					minHeight = minH,
					maxHeight = maxH,
					noiseSpread = 0.4f
				};
			}
			int Pick(List<int> list8)
			{
				return list8[rng.Next(list8.Count)];
			}
			void Put(int proto, float num41, float num42, float s)
			{
				float num39 = 0.78f + Rnd() * 0.3f;
				float num40 = 0.06f + 0.45f * s * Mathf.Min(SlopeAt(num41, num42), 1f);
				float y = Mathf.Clamp01((HeightAt(num41, num42) + seaDepth - num40) / (maxHeight + seaDepth));
				trees.Add(new TreeInstance
				{
					prototypeIndex = proto,
					position = new Vector3((num41 + half) / size, y, (num42 + half) / size),
					widthScale = s * (0.9f + Rnd() * 0.25f),
					heightScale = s,
					rotation = Rnd() * MathF.PI * 2f,
					color = new Color(num39, num39, num39 * (0.92f + Rnd() * 0.1f)),
					lightmapColor = Color.white
				});
			}
			DetailPrototype Real(string text2, int lod, float minH, float maxH)
			{
				GameObject gameObject4 = Vegetation.DetailPrefab(text2, lod, holder);
				if (gameObject4 == null)
				{
					return null;
				}
				MeshRenderer[] componentsInChildren = gameObject4.GetComponentsInChildren<MeshRenderer>();
				for (int num39 = 0; num39 < componentsInChildren.Length; num39++)
				{
					componentsInChildren[num39].shadowCastingMode = (text2.StartsWith("fern") ? ShadowCastingMode.On : ShadowCastingMode.Off);
				}
				return new DetailPrototype
				{
					prototype = gameObject4,
					usePrototypeMesh = true,
					renderMode = DetailRenderMode.VertexLit,
					useInstancing = true,
					healthyColor = Color.white,
					dryColor = new Color(0.9f, 0.85f, 0.7f),
					minWidth = minH,
					maxWidth = maxH,
					minHeight = minH,
					maxHeight = maxH,
					noiseSpread = 0.4f
				};
			}
		}

		private static float CliffFaceYaw(string id)
		{
			if (cliffFace.TryGetValue(id, out var value))
			{
				return value;
			}
			GameObject gameObject = Resources.Load<GameObject>("Props/" + id + "/" + id);
			Vector3 zero = Vector3.zero;
			if (gameObject != null)
			{
				MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>();
				foreach (MeshFilter obj in componentsInChildren)
				{
					Mesh sharedMesh = obj.sharedMesh;
					Vector3[] vertices = sharedMesh.vertices;
					int[] triangles = sharedMesh.triangles;
					Quaternion rotation = obj.transform.rotation;
					for (int j = 0; j < triangles.Length; j += 3)
					{
						zero += rotation * Vector3.Cross(vertices[triangles[j + 1]] - vertices[triangles[j]], vertices[triangles[j + 2]] - vertices[triangles[j]]);
					}
				}
			}
			zero.y = 0f;
			value = ((zero.sqrMagnitude > 1E-08f) ? Quaternion.LookRotation(zero.normalized).eulerAngles.y : 0f);
			cliffFace[id] = value;
			return value;
		}

		private void BuildCliffs()
		{
			string[] array = new string[2] { "namaqualand_cliff_01", "namaqualand_cliff_02" };
			if (!PropLibrary.Has(array[0]))
			{
				return;
			}
			Transform parent = Group("Falaises");
			int num = Mathf.RoundToInt(size * size / 7000f);
			int num2 = 0;
			for (int i = 0; i < num * 40; i++)
			{
				if (num2 >= num)
				{
					break;
				}
				float num3 = (Rnd() - 0.5f) * (size - 40f);
				float num4 = (Rnd() - 0.5f) * (size - 40f);
				float num5 = HeightAt(num3, num4);
				if (num5 < 2.5f)
				{
					continue;
				}
				float num6 = HeightAt(num3 + 2.5f, num4) - HeightAt(num3 - 2.5f, num4);
				float num7 = HeightAt(num3, num4 + 2.5f) - HeightAt(num3, num4 - 2.5f);
				if (Mathf.Sqrt(num6 * num6 + num7 * num7) / 5f < 0.75f || RoadDistAt(num3, num4) < 12f || PoiNear(num3, num4, 6f) != null)
				{
					continue;
				}
				Vector3 normalized = new Vector3(0f - num6, 0f, 0f - num7).normalized;
				string id = array[rng.Next(array.Length)];
				float num8 = 9f + Rnd() * 10f;
				Vector3 vector = new Vector3(0f - normalized.z, 0f, normalized.x);
				bool flag = true;
				Vector3[] array2 = new Vector3[3]
				{
					vector * num8 * 0.45f,
					-vector * num8 * 0.45f,
					normalized * 3f
				};
				for (int j = 0; j < array2.Length; j++)
				{
					Vector3 vector2 = array2[j];
					if (HeightAt(num3 + vector2.x, num4 + vector2.z) < num5 - num8 * 0.3f)
					{
						flag = false;
						break;
					}
				}
				if (!flag || HeightAt(num3 - normalized.x * num8 * 0.3f, num4 - normalized.z * num8 * 0.3f) < num5 + num8 * 0.15f)
				{
					continue;
				}
				float num9 = CliffFaceYaw(id);
				GameObject gameObject = PropLibrary.Spawn(id, new Vector3(num3, num5, num4), Quaternion.LookRotation(normalized).eulerAngles.y - num9 + (Rnd() - 0.5f) * 20f, num8, parent, collider: false, byHeight: false, Hide);
				if (!(gameObject == null))
				{
					gameObject.transform.position -= Vector3.up * num8 * 0.22f;
					MeshFilter[] componentsInChildren = gameObject.GetComponentsInChildren<MeshFilter>();
					foreach (MeshFilter meshFilter in componentsInChildren)
					{
						meshFilter.gameObject.AddComponent<MeshCollider>().sharedMesh = meshFilter.sharedMesh;
					}
					num2++;
				}
			}
		}

		private void BuildOres()
		{
			if (!PropLibrary.Has("boulder_01"))
			{
				return;
			}
			Transform parent = Group("Filons");
			Material material = new Material(PropLibrary.Mat("boulder_01"))
			{
				name = "Filon de minerai"
			};
			material.SetColor("_BaseColor", new Color(0.78f, 0.68f, 0.6f));
			material.SetFloat("_Smoothness", 0.2f);
			material.SetFloat("_Metallic", 0.1f);
			Material material2 = Mats.Lit(new Color(0.42f, 0.42f, 0.41f), 0.5f, 0.95f);
			material2.name = "Veine de métal";
			Material material3 = Mats.Lit(new Color(0.5f, 0.27f, 0.13f), 0.3f, 0.4f);
			material3.name = "Veine rouillée";
			Material material4 = Mats.Lit(new Color(0.86f, 0.72f, 0.16f), 0.5f);
			material4.name = "Cristaux de soufre";
			float num = size * size / 1000000f;
			int num2 = 0;
			int num3 = 0;
			while ((float)num2 < 340f * num && (float)num3 < 18000f * num)
			{
				Poi poi = Get("carriere");
				bool flag = poi != null && Rnd() < 0.12f;
				float num5;
				float num6;
				if (flag)
				{
					float f = Rnd() * 6.283f;
					float num4 = Rnd() * poi.radius * 0.9f;
					num5 = poi.position.x + Mathf.Cos(f) * num4;
					num6 = poi.position.z + Mathf.Sin(f) * num4;
				}
				else
				{
					num5 = (Rnd() - 0.5f) * (size - 30f);
					num6 = (Rnd() - 0.5f) * (size - 30f);
				}
				float num7 = HeightAt(num5, num6);
				if (!(num7 < 1.2f) && !(RoadDistAt(num5, num6) < 6f) && !(flag ? (!Free(num5, num6, 2.6f, 2.6f, 0.6f)) : (PoiNear(num5, num6, 4f) != null)) && !(SlopeAt(num5, num6) > 0.7f))
				{
					if (flag)
					{
						footprints.Add(new Rect(num5 - 1.3f, num6 - 1.3f, 2.6f, 2.6f));
					}
					float num8;
					switch (BiomeAt(num5, num6))
					{
					default:
						num8 = 0.08f;
						break;
					case Biome.Arid:
					case Biome.Snow:
						num8 = 0.45f;
						break;
					case Biome.Rock:
						num8 = 1f;
						break;
					}
					float num9 = num8;
					if (flag || !(Rnd() > num9))
					{
						GameObject gameObject = PropLibrary.Spawn("boulder_01", new Vector3(num5, num7, num6), Rnd() * 360f, 1.9f + Rnd() * 0.6f, parent, collider: true, byHeight: false, Hide);
						if (!(gameObject == null))
						{
							gameObject.transform.localScale = Vector3.Scale(gameObject.transform.localScale, new Vector3(1f, 1.45f, 1f));
							gameObject.name = "Filon";
							gameObject.transform.position += Vector3.down * 0.25f;
							MeshRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<MeshRenderer>();
							foreach (MeshRenderer meshRenderer in componentsInChildren)
							{
								Material[] sharedMaterials = meshRenderer.sharedMaterials;
								for (int j = 0; j < sharedMaterials.Length; j++)
								{
									sharedMaterials[j] = material;
								}
								meshRenderer.sharedMaterials = sharedMaterials;
							}
							Veins(gameObject, material2, 10 + rng.Next(6), crystals: false);
							Veins(gameObject, material3, 5 + rng.Next(4), crystals: false);
							Bare(num5, num6, 2.2f);
							Ores.Add(gameObject.transform);
							num2++;
						}
					}
				}
				num3++;
			}
			Material material5 = new Material(PropLibrary.Mat("boulder_01"))
			{
				name = "Filon de soufre"
			};
			material5.SetColor("_BaseColor", new Color(1.05f, 0.92f, 0.45f));
			material5.SetFloat("_Smoothness", 0.18f);
			int num10 = 0;
			int num11 = 0;
			while ((float)num10 < 260f * num && (float)num11 < 18000f * num)
			{
				Poi poi2 = Get("carriere");
				bool flag2 = poi2 != null && Rnd() < 0.12f;
				float num13;
				float num14;
				if (flag2)
				{
					float f2 = Rnd() * 6.283f;
					float num12 = Rnd() * poi2.radius * 0.9f;
					num13 = poi2.position.x + Mathf.Cos(f2) * num12;
					num14 = poi2.position.z + Mathf.Sin(f2) * num12;
				}
				else
				{
					num13 = (Rnd() - 0.5f) * (size - 30f);
					num14 = (Rnd() - 0.5f) * (size - 30f);
				}
				float num15 = HeightAt(num13, num14);
				if (!(num15 < 1.2f) && !(RoadDistAt(num13, num14) < 6f) && !(flag2 ? (!Free(num13, num14, 2.6f, 2.6f, 0.6f)) : (PoiNear(num13, num14, 4f) != null)) && !(SlopeAt(num13, num14) > 0.7f))
				{
					if (flag2)
					{
						footprints.Add(new Rect(num13 - 1.3f, num14 - 1.3f, 2.6f, 2.6f));
					}
					float num16;
					switch (BiomeAt(num13, num14))
					{
					default:
						num16 = 0.06f;
						break;
					case Biome.Snow:
						num16 = 0.35f;
						break;
					case Biome.Arid:
					case Biome.Rock:
						num16 = 1f;
						break;
					}
					float num17 = num16;
					if (flag2 || !(Rnd() > num17))
					{
						GameObject gameObject2 = PropLibrary.Spawn("boulder_01", new Vector3(num13, num15, num14), Rnd() * 360f, 1.8f + Rnd() * 0.6f, parent, collider: true, byHeight: false, Hide);
						if (!(gameObject2 == null))
						{
							gameObject2.transform.localScale = Vector3.Scale(gameObject2.transform.localScale, new Vector3(1f, 1.45f, 1f));
							gameObject2.name = "Filon de soufre";
							gameObject2.transform.position += Vector3.down * 0.25f;
							MeshRenderer[] componentsInChildren = gameObject2.GetComponentsInChildren<MeshRenderer>();
							foreach (MeshRenderer meshRenderer2 in componentsInChildren)
							{
								Material[] sharedMaterials2 = meshRenderer2.sharedMaterials;
								for (int k = 0; k < sharedMaterials2.Length; k++)
								{
									sharedMaterials2[k] = material5;
								}
								meshRenderer2.sharedMaterials = sharedMaterials2;
							}
							Veins(gameObject2, material4, 16 + rng.Next(8), crystals: true);
							Bare(num13, num14, 2.2f);
							Sulfur.Add(gameObject2.transform);
							num10++;
						}
					}
				}
				num11++;
			}
		}

		private void Bare(float x, float z, float r)
		{
			if (Terrain == null)
			{
				return;
			}
			TerrainData terrainData = Terrain.terrainData;
			int detailResolution = terrainData.detailResolution;
			if (detailResolution <= 0)
			{
				return;
			}
			int num = Mathf.RoundToInt((x + half) / size * (float)detailResolution);
			int num2 = Mathf.RoundToInt((z + half) / size * (float)detailResolution);
			int num3 = Mathf.CeilToInt(r / size * (float)detailResolution) + 1;
			int num4 = Mathf.Clamp(num - num3, 0, detailResolution - 1);
			int num5 = Mathf.Clamp(num2 - num3, 0, detailResolution - 1);
			int num6 = Mathf.Clamp(num + num3, 0, detailResolution - 1) - num4 + 1;
			int num7 = Mathf.Clamp(num2 + num3, 0, detailResolution - 1) - num5 + 1;
			for (int i = 0; i < terrainData.detailPrototypes.Length; i++)
			{
				int[,] detailLayer = terrainData.GetDetailLayer(num4, num5, num6, num7, i);
				for (int j = 0; j < num7; j++)
				{
					for (int k = 0; k < num6; k++)
					{
						float num8 = num4 + k - num;
						float num9 = num5 + j - num2;
						if (num8 * num8 + num9 * num9 <= (float)(num3 * num3))
						{
							detailLayer[j, k] = 0;
						}
					}
				}
				terrainData.SetDetailLayer(num4, num5, i, detailLayer);
			}
		}

		private void Veins(GameObject rock, Material m, int count, bool crystals)
		{
			MeshRenderer[] componentsInChildren = rock.GetComponentsInChildren<MeshRenderer>();
			if (componentsInChildren.Length == 0)
			{
				return;
			}
			Bounds bounds = componentsInChildren[0].bounds;
			MeshRenderer[] array = componentsInChildren;
			foreach (MeshRenderer meshRenderer in array)
			{
				bounds.Encapsulate(meshRenderer.bounds);
			}
			if (cubeMesh == null)
			{
				GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
				cubeMesh = gameObject.GetComponent<MeshFilter>().sharedMesh;
				if (Application.isPlaying)
				{
					UnityEngine.Object.Destroy(gameObject);
				}
				else
				{
					UnityEngine.Object.DestroyImmediate(gameObject);
				}
			}
			CombineInstance[] array2 = new CombineInstance[count];
			Matrix4x4 worldToLocalMatrix = rock.transform.worldToLocalMatrix;
			for (int j = 0; j < count; j++)
			{
				Vector3 normalized = new Vector3(Rnd() - 0.5f, Rnd() * 0.8f + 0.15f, Rnd() - 0.5f).normalized;
				float num = (crystals ? 0.05f : 0.08f) + Rnd() * (crystals ? 0.06f : 0.1f);
				Vector3 pos = bounds.center + Vector3.Scale(normalized, bounds.extents) * (crystals ? 0.86f : 0.74f);
				Quaternion q = Quaternion.LookRotation(normalized) * Quaternion.Euler(90f + (Rnd() - 0.5f) * 60f, 45f + Rnd() * 30f, (Rnd() - 0.5f) * 40f);
				Vector3 s = (crystals ? new Vector3(num * 0.55f, num * 2.2f, num * 0.55f) : new Vector3(num * 2.2f, num * 0.22f, num * 1.1f));
				array2[j] = new CombineInstance
				{
					mesh = cubeMesh,
					transform = worldToLocalMatrix * Matrix4x4.TRS(pos, q, s)
				};
			}
			Mesh mesh = new Mesh
			{
				name = "Veines"
			};
			mesh.CombineMeshes(array2, mergeSubMeshes: true, useMatrices: true);
			mesh.RecalculateUVDistributionMetrics(); // sans elle, le chargement progressif garde des images trop petites (murs flous de près)
			GameObject gameObject2 = new GameObject("Veines");
			gameObject2.hideFlags = Hide;
			gameObject2.transform.SetParent(rock.transform, worldPositionStays: false);
			gameObject2.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer meshRenderer2 = gameObject2.AddComponent<MeshRenderer>();
			meshRenderer2.sharedMaterial = m;
			meshRenderer2.shadowCastingMode = ShadowCastingMode.Off;
		}

		public bool IsFreshWater(float x, float z)
		{
			if (seaGrid == null)
			{
				BuildSeaGrid();
			}
			int length = seaGrid.GetLength(0);
			int num = Mathf.Clamp((int)((x + half) / 4f), 0, length - 1);
			int num2 = Mathf.Clamp((int)((z + half) / 4f), 0, length - 1);
			return !seaGrid[num2, num];
		}

		private void BuildSeaGrid()
		{
			int num = Mathf.CeilToInt(size / 4f) + 1;
			seaGrid = new bool[num, num];
			bool[,] array = new bool[num, num];
			for (int i = 0; i < num; i++)
			{
				for (int j = 0; j < num; j++)
				{
					array[i, j] = HeightAt(0f - half + (float)j * 4f, 0f - half + (float)i * 4f) < 0.05f;
				}
			}
			Queue<Vector2Int> queue = new Queue<Vector2Int>();
			for (int k = 0; k < num; k++)
			{
				Vector2Int[] array2 = new Vector2Int[4]
				{
					new Vector2Int(k, 0),
					new Vector2Int(k, num - 1),
					new Vector2Int(0, k),
					new Vector2Int(num - 1, k)
				};
				for (int l = 0; l < array2.Length; l++)
				{
					Vector2Int item = array2[l];
					if (array[item.y, item.x] && !seaGrid[item.y, item.x])
					{
						seaGrid[item.y, item.x] = true;
						queue.Enqueue(item);
					}
				}
			}
			while (queue.Count > 0)
			{
				Vector2Int vector2Int = queue.Dequeue();
				for (int m = -1; m <= 1; m++)
				{
					for (int n = -1; n <= 1; n++)
					{
						int num2 = vector2Int.x + n;
						int num3 = vector2Int.y + m;
						if (num2 >= 0 && num3 >= 0 && num2 < num && num3 < num && !seaGrid[num3, num2] && array[num3, num2])
						{
							seaGrid[num3, num2] = true;
							queue.Enqueue(new Vector2Int(num2, num3));
						}
					}
				}
			}
			bool[,] array3 = (bool[,])seaGrid.Clone();
			for (int num4 = 1; num4 < num - 1; num4++)
			{
				for (int num5 = 1; num5 < num - 1; num5++)
				{
					if (!array3[num4, num5] && (array3[num4 - 1, num5] || array3[num4 + 1, num5] || array3[num4, num5 - 1] || array3[num4, num5 + 1]))
					{
						seaGrid[num4, num5] = true;
					}
				}
			}
		}

		/// Sol forestier photoréaliste (style réaliste uniquement) : racines au pied des arbres, écorces, branches mortes,
		/// souches, rochers moussus, affleurements rocheux, buissons et cailloux, posés en suivant la pente du terrain.
		/// Générateur aléatoire séparé : le reste du monde (butin, lieux) reste identique quel que soit le style graphique.
		private void ForestFloor(List<TreeInstance> trees)
		{
			if (!PropLibrary.Has("pine_roots__a"))
			{
				return;
			}
			System.Random r = new System.Random(seed * 7919 + 31);
			Transform g = Group("Sol forestier");
			string[] roots = new string[6] { "pine_roots__a", "pine_roots__b", "root_cluster_02__a", "root_cluster_02__f", "root_cluster_02__d", "single_root" };
			string[] bushes = new string[4] { "shrub_02__a", "shrub_02__b", "shrub_02__c", "shrub_02__d" };
			string[] mossy = new string[7] { "rock_moss_set_02__rock07", "rock_moss_set_02__rock08", "rock_moss_set_02__rock09", "rock_moss_set_02__rock10", "rock_moss_set_02__rock11", "rock_moss_set_02__rock12", "rock_moss_set_02__rock13" };
			List<Vector2> forest = new List<Vector2>();
			foreach (TreeInstance tree in trees)
			{
				float x = tree.position.x * size - half;
				float z = tree.position.z * size - half;
				Biome biome = BiomeAt(x, z);
				if (biome == Biome.Forest || biome == Biome.Marsh)
				{
					forest.Add(new Vector2(x, z));
					if (R() < 0.16f && Ok(x, z, 0.8f))
					{
						Put(roots[r.Next(roots.Length)], x, z, tree.widthScale * (0.75f + R() * 0.4f), 0.04f, col: false, tilt: 0.6f);
					}
				}
			}
			if (forest.Count == 0)
			{
				return;
			}
			// écorces, branches, petites plantes et cailloux : détails du terrain instanciés (voir LitterLayers)
			int n;
			n = Mathf.RoundToInt(700f * Area);
			for (int k = 0; k < n; k++)
			{
				Vector2 c3 = Near(2f, 10f);
				if (Ok(c3.x, c3.y, 0.6f))
				{
					Put(bushes[r.Next(bushes.Length)], c3.x, c3.y, 0.7f + R() * 0.6f, 0.05f, col: false, tilt: 0.25f);
				}
			}
			n = Mathf.RoundToInt(450f * Area);
			for (int m = 0; m < n; m++)
			{
				Vector2 c5 = Near(2f, 16f);
				if (Ok(c5.x, c5.y, 0.8f))
				{
					float s = 0.5f + R() * R() * 1.8f;
					Put(mossy[r.Next(mossy.Length)], c5.x, c5.y, s, 0.22f, s > 0.8f, tilt: 0.7f);
				}
			}
			n = Mathf.RoundToInt(170f * Area);
			for (int num = 0; num < n; num++)
			{
				Vector2 c6 = Near(2f, 8f);
				if (Ok(c6.x, c6.y, 0.5f))
				{
					Put("tree_stump_02", c6.x, c6.y, 0.8f + R() * 0.5f, 0.06f, col: true, tilt: 0.5f);
				}
			}
			n = Mathf.RoundToInt(70f * Area);
			for (int num2 = 0; num2 < n; num2++)
			{
				Vector2 c7 = Near(3f, 12f);
				if (Ok(c7.x, c7.y, 0.45f))
				{
					Put("root_cluster_01", c7.x, c7.y, 0.8f + R() * 0.4f, 0.12f, col: true, tilt: 0.5f);
				}
			}
			// affleurements rocheux sur les pentes boisées et rocheuses
			int placed = 0;
			for (int num3 = 0; num3 < 6000; num3++)
			{
				if (placed >= Mathf.RoundToInt(160f * Area))
				{
					break;
				}
				float x2 = (R() - 0.5f) * (size - 40f);
				float z2 = (R() - 0.5f) * (size - 40f);
				Biome biome2 = BiomeAt(x2, z2);
				float slope = SlopeAt(x2, z2);
				if ((biome2 == Biome.Forest || biome2 == Biome.Rock || biome2 == Biome.Prairie || biome2 == Biome.Snow) && slope > 0.3f && slope < 1.2f && HeightAt(x2, z2) > 2f && RoadDistAt(x2, z2) > 10f && PoiNear(x2, z2, 8f) == null)
				{
					Put((R() < 0.5f) ? "rock_face_01" : "rock_face_02", x2, z2, 0.9f + R() * 1.6f, 0.3f, col: true, tilt: 0.85f);
					placed++;
				}
			}
			bool Ok(float x, float z, float maxSlope)
			{
				if (HeightAt(x, z) > 0.7f && SlopeAt(x, z) < maxSlope && RoadDistAt(x, z) > 4.5f)
				{
					return PoiNear(x, z, 2f) == null;
				}
				return false;
			}
			Vector2 Near(float rMin, float rMax)
			{
				Vector2 vector = forest[r.Next(forest.Count)];
				float f = R() * MathF.PI * 2f;
				float num4 = rMin + (rMax - rMin) * Mathf.Sqrt(R());
				return vector + new Vector2(Mathf.Cos(f), Mathf.Sin(f)) * num4;
			}
			void Put(string id, float x, float z, float k, float sink, bool col, float tilt)
			{
				Vector3 vector2 = PropLibrary.NativeDims(id);
				float num5 = Mathf.Max(vector2.x, vector2.z) * k;
				float y = HeightAt(x, z);
				float yaw = R() * 360f;
				GameObject gameObject = PropLibrary.Spawn(id, new Vector3(x, y, z), yaw, num5, g, col, byHeight: false, Hide);
				if (!(gameObject == null))
				{
					float num6 = 0.6f;
					Vector3 vector3 = new Vector3(HeightAt(x - num6, z) - HeightAt(x + num6, z), 2f * num6, HeightAt(x, z - num6) - HeightAt(x, z + num6));
					Vector3 toDirection = Vector3.Slerp(Vector3.up, vector3.normalized, tilt);
					gameObject.transform.rotation = Quaternion.FromToRotation(Vector3.up, toDirection) * Quaternion.Euler(0f, yaw, 0f);
					gameObject.transform.position = new Vector3(x, y - sink * vector2.y * k, z);
				}
			}
			float R()
			{
				return (float)r.NextDouble();
			}
		}

		/// Détail du terrain à partir d'un décor photogrammétrique (niveau de détail 1, maillage recopié et posé au sol).
		private static DetailPrototype LitterProto(string id, float sink, float align, float minS, float maxS, Transform holder)
		{
			int num = id.IndexOf("__", StringComparison.Ordinal);
			string text = ((num > 0) ? id.Substring(0, num) : id);
			GameObject gameObject = Resources.Load<GameObject>("Props/" + text + "/" + id);
			if (gameObject == null)
			{
				return null;
			}
			Transform transform = (id.StartsWith("rock_") || id.StartsWith("stone_") || id.StartsWith("weed_") || id.StartsWith("shrub_") || id.StartsWith("root_") || id.StartsWith("grass_")) ? gameObject.transform.Find(id + "_LOD2") : null;
			transform = transform ?? gameObject.transform.Find(id + "_LOD1") ?? gameObject.transform.Find(id + "_LOD0");
			MeshFilter meshFilter = ((transform != null) ? transform.GetComponent<MeshFilter>() : gameObject.GetComponentInChildren<MeshFilter>());
			if (meshFilter == null || meshFilter.sharedMesh == null || !meshFilter.sharedMesh.isReadable)
			{
				return null;
			}
			Matrix4x4 matrix4x = gameObject.transform.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
			Mesh mesh = UnityEngine.Object.Instantiate(meshFilter.sharedMesh);
			mesh.name = id + " (détail)";
			Vector3[] vertices = mesh.vertices;
			Vector3[] normals = mesh.normals;
			float num2 = float.MaxValue;
			float num3 = float.MinValue;
			for (int i = 0; i < vertices.Length; i++)
			{
				vertices[i] = matrix4x.MultiplyPoint3x4(vertices[i]);
				num2 = Mathf.Min(num2, vertices[i].y);
				num3 = Mathf.Max(num3, vertices[i].y);
			}
			float num4 = num2 + sink * (num3 - num2);
			for (int j = 0; j < vertices.Length; j++)
			{
				vertices[j].y -= num4;
			}
			// herbe : version allégée (135 triangles au lieu de 359) : l'herbe est le plus gros coût du rendu
			// (≈ 40 millions de triangles par image mesurés au village en ULTRA), la différence se voit à peine
			bool herbe = id.StartsWith("grass_");
			for (int k = 0; k < normals.Length; k++)
			{
				normals[k] = matrix4x.MultiplyVector(normals[k]).normalized;
				if (herbe)
				{
					// brins d'herbe : normales vers le ciel, comme une prairie éclairée par le haut (sinon brins noirs à contre-jour)
					normals[k] = Vector3.Slerp(Vector3.up, normals[k], 0.25f).normalized;
				}
			}
			mesh.vertices = vertices;
			mesh.normals = normals;
			mesh.RecalculateBounds();
			mesh.RecalculateTangents();
			GameObject gameObject2 = new GameObject(id + " (détail)")
			{
				hideFlags = Hide
			};
			gameObject2.transform.SetParent(holder, worldPositionStays: false);
			gameObject2.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer meshRenderer = gameObject2.AddComponent<MeshRenderer>();
			Material matL = PropLibrary.Mat(id);
			if (herbe && matL != null)
			{
				matL = new Material(matL) { name = id + " (herbe)" };
				Mats.DoubleSided(matL);
				Mats.SameNormalBothSides(matL);
				// herbe mate : sans reflet bleuté du ciel sur les brins
				matL.SetTexture("_MaskMap", null);
				matL.DisableKeyword("_MASKMAP");
				matL.SetFloat("_Smoothness", 0.1f);
				matL.SetFloat("_Metallic", 0f);
				Texture2D sec = (id.Contains("large") || id.Contains("tall")) ? Resources.Load<Texture2D>("Props/grass_medium_01/grass_medium_01_sec_diff_hd") : null;
				if (sec != null)
				{
					// hautes herbes sèches, couleur paille
					Mats.Albedo(matL, sec);
				}
				matL.SetColor("_BaseColor", (sec != null) ? new Color(1f, 1f, 1f) : new Color(1.05f, 1f, 0.85f));
			}
			meshRenderer.sharedMaterial = matL;
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off; // l'occlusion ambiante et les ombres de contact suffisent pour des objets au ras du sol
			return new DetailPrototype
			{
				prototype = gameObject2,
				usePrototypeMesh = true,
				renderMode = DetailRenderMode.VertexLit,
				useInstancing = true,
				healthyColor = Color.white,
				dryColor = Color.white,
				minWidth = minS,
				maxWidth = maxS,
				minHeight = minS,
				maxHeight = maxS,
				noiseSpread = 0.3f,
				alignToGround = align
			};
		}

		/// Densité du sol forestier : plus d'écorces et de branches sous les arbres, rien sur les routes, l'eau et les bâtiments.
		/// Générateur séparé : ne change pas le reste du monde.
		/// Densité d'arbres autour de chaque case de détail (0 en terrain découvert, ~2 et plus en forêt dense).
		private static float[,] Canopy(List<TreeInstance> trees, int res)
		{
			float[,] array = new float[res, res];
			foreach (TreeInstance tree in trees)
			{
				int num = Mathf.Clamp((int)(tree.position.x * (float)res), 0, res - 1);
				int num2 = Mathf.Clamp((int)(tree.position.z * (float)res), 0, res - 1);
				for (int i = -2; i <= 2; i++)
				{
					for (int j = -2; j <= 2; j++)
					{
						int num3 = num2 + i;
						int num4 = num + j;
						if (num3 >= 0 && num4 >= 0 && num3 < res && num4 < res)
						{
							array[num3, num4] += ((Mathf.Abs(i) + Mathf.Abs(j) <= 2) ? 0.5f : 0.2f);
						}
					}
				}
			}
			return array;
		}

		private void LitterLayers(TerrainData td, float[,] array, List<(string id, float weight, float minS, float maxS)> litter, int first, int res, bool[,] blocked)
		{
			System.Random random = new System.Random(seed * 131 + 7);
			int[][,] array2 = new int[litter.Count][,];
			for (int k = 0; k < litter.Count; k++)
			{
				array2[k] = new int[res, res];
			}
			float num5 = size / (float)res;
			for (int l = 0; l < res; l++)
			{
				for (int m = 0; m < res; m++)
				{
					if (blocked[l, m])
					{
						continue;
					}
					float x = 0f - half + ((float)m + 0.5f) * num5;
					float z = 0f - half + ((float)l + 0.5f) * num5;
					Biome biome = BiomeAt(x, z);
					if ((biome != Biome.Forest && biome != Biome.Marsh && biome != Biome.Prairie) || HeightAt(x, z) < 0.8f || RoadDistAt(x, z) < 4f || SlopeAt(x, z) > 0.8f || PoiNear(x, z, 1f) != null)
					{
						continue;
					}
					float num6 = Mathf.Clamp01(array[l, m] / 2f);
					float num7 = ((biome == Biome.Forest) ? (0.25f + 1.6f * num6) : (0.6f * num6));
					for (int n = 0; n < litter.Count; n++)
					{
						float num8 = num7 * litter[n].weight * 1.5f;
						int num9 = (int)num8;
						if (random.NextDouble() < (double)(num8 - (float)num9))
						{
							num9++;
						}
						array2[n][l, m] = num9;
					}
				}
			}
			long num11 = 0L;
			for (int num10 = 0; num10 < litter.Count; num10++)
			{
				td.SetDetailLayer(0, 0, first + num10, array2[num10]);
				foreach (int item in array2[num10])
				{
					num11 += item;
				}
			}
			Debug.Log("Sol forestier : " + litter.Count + " types de débris, " + num11 + " au total sur la carte");
		}

		private void BuildForage(TerrainData td)
		{
			seaGrid = null;
			BuildSeaGrid();
			for (int i = 0; i < 32; i++)
			{
				if (i != 1)
				{
					Physics.IgnoreLayerCollision(1, i, ignore: true);
				}
			}
			Physics.IgnoreLayerCollision(1, 1, ignore: true);
			Transform transform = Group("Cueillette");
			Material[] array = new Material[3]
			{
				Mats.Lit(new Color(0.32f, 0.04f, 0.1f), 0.78f),
				Mats.Lit(new Color(0.1f, 0.1f, 0.26f), 0.72f),
				Mats.Lit(new Color(0.55f, 0.06f, 0.07f), 0.8f)
			};
			Mesh mesh = null;
			int num = 0;
			int num2 = 0;
			while ((float)num < 230f * Area && (float)num2 < 20000f * Area)
			{
				float x = (Rnd() - 0.5f) * (size - 40f);
				float z = (Rnd() - 0.5f) * (size - 40f);
				float num3 = HeightAt(x, z);
				if (!(num3 < 1.3f) && !(RoadDistAt(x, z) < 5f) && PoiNear(x, z, 3f) == null && !(SlopeAt(x, z) > 0.5f))
				{
					Biome biome = BiomeAt(x, z);
					if (!(Rnd() > biome switch
					{
						Biome.Marsh => 0.5f, 
						Biome.Prairie => 0.55f, 
						Biome.Forest => 0.8f, 
						_ => 0f, 
					}))
					{
						GameObject gameObject = Vegetation.Prefab("buisson", transform);
						if (gameObject == null)
						{
							break;
						}
						float num4 = 0.6f + Rnd() * 0.25f;
						gameObject.name = "Buisson de baies";
						gameObject.transform.position = new Vector3(x, num3 - 0.05f, z);
						gameObject.transform.rotation = Quaternion.Euler(0f, Rnd() * 360f, 0f);
						gameObject.transform.localScale = Vector3.one * num4;
						if (mesh == null)
						{
							mesh = BerryClusters(gameObject);
						}
						if (mesh != null)
						{
							GameObject gameObject2 = new GameObject("Baies");
							gameObject2.hideFlags = Hide;
							gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
							gameObject2.AddComponent<MeshFilter>().sharedMesh = mesh;
							MeshRenderer meshRenderer = gameObject2.AddComponent<MeshRenderer>();
							meshRenderer.sharedMaterial = array[rng.Next(array.Length)];
							meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
							LODGroup componentInChildren = gameObject.GetComponentInChildren<LODGroup>();
							if (componentInChildren != null)
							{
								LOD[] lODs = componentInChildren.GetLODs();
								for (int j = 0; j < lODs.Length; j++)
								{
									List<Renderer> list = new List<Renderer>(lODs[j].renderers) { meshRenderer };
									lODs[j].renderers = list.ToArray();
								}
								componentInChildren.SetLODs(lODs);
							}
						}
						PropLibrary.TuneLods(gameObject, gameObject.GetComponentInChildren<LODGroup>(), null, 1.4f);
						Pickup(gameObject, new Vector3(0.9f, 1f, 0.9f), new Vector3(0f, 0.5f, 0f));
						Berries.Add(gameObject.transform);
						num++;
					}
				}
				num2++;
			}
			TreeInstance[] treeInstances = td.treeInstances;
			Vector3 position = Terrain.GetPosition();
			int num5 = 0;
			int num6 = 0;
			while ((float)num5 < 300f * Area && (float)num6 < 12000f * Area && treeInstances.Length != 0)
			{
				TreeInstance treeInstance = treeInstances[rng.Next(treeInstances.Length)];
				if (treeInstance.prototypeIndex != 6)
				{
					Vector3 vector = position + Vector3.Scale(treeInstance.position, td.size);
					Biome biome2 = BiomeAt(vector.x, vector.z);
					if (biome2 == Biome.Forest || biome2 == Biome.Marsh || (biome2 == Biome.Snow && Rnd() < 0.3f))
					{
						float f = Rnd() * MathF.PI * 2f;
						float num7 = 0.7f + Rnd() * 1.1f;
						float num8 = vector.x + Mathf.Cos(f) * num7;
						float num9 = vector.z + Mathf.Sin(f) * num7;
						float num10 = HeightAt(num8, num9);
						if (!(num10 < 1.2f) && !(RoadDistAt(num8, num9) < 4f) && PoiNear(num8, num9, 2f) == null && !(SlopeAt(num8, num9) > 0.6f))
						{
							bool flag = Rnd() < 0.17f;
							string id = (flag ? "sf_amanite" : "sf_cepe");
							GameObject gameObject3 = new GameObject(flag ? "Amanites" : "Cèpes")
							{
								hideFlags = Hide
							};
							gameObject3.transform.SetParent(transform, worldPositionStays: false);
							gameObject3.transform.position = new Vector3(num8, num10, num9);
							int num11 = 1 + ((Rnd() < 0.55f) ? 1 : 0) + ((Rnd() < 0.25f) ? 1 : 0);
							for (int k = 0; k < num11; k++)
							{
								Vector2 vector2 = ((k == 0) ? Vector2.zero : (Random2() * 0.16f));
								float num12 = HeightAt(num8 + vector2.x, num9 + vector2.y);
								float num13 = (flag ? 0.15f : 0.11f) + Rnd() * (flag ? 0.09f : 0.09f);
								GameObject gameObject4 = PropLibrary.Spawn(id, new Vector3(num8 + vector2.x, num12 - 0.01f, num9 + vector2.y), Rnd() * 360f, num13, gameObject3.transform, collider: false, byHeight: true, Hide);
								if (gameObject4 != null)
								{
									gameObject4.transform.rotation = Quaternion.Euler(Rnd() * 10f - 5f, Rnd() * 360f, Rnd() * 10f - 5f);
									MeshRenderer[] componentsInChildren = gameObject4.GetComponentsInChildren<MeshRenderer>();
									for (int l = 0; l < componentsInChildren.Length; l++)
									{
										componentsInChildren[l].shadowCastingMode = ShadowCastingMode.Off;
									}
								}
							}
							if (gameObject3.transform.childCount == 0)
							{
								Kill(gameObject3);
							}
							else
							{
								Pickup(gameObject3, new Vector3(0.5f, 0.3f, 0.5f), new Vector3(0f, 0.12f, 0f));
								(flag ? Amanitas : Mushrooms).Add(gameObject3.transform);
								num5++;
							}
						}
					}
				}
				num6++;
			}
			int num14 = 0;
			for (int m = 0; (float)num14 < 240f * Area && (float)m < 20000f * Area; m++)
			{
				float num16;
				float num17;
				if (Pois.Count > 0 && Rnd() < 0.45f)
				{
					Poi poi = Pois[rng.Next(Pois.Count)];
					if (IsUrban(poi.id))
					{
						continue;
					}
					float f2 = Rnd() * MathF.PI * 2f;
					float num15 = poi.radius + 2f + Rnd() * 14f;
					num16 = poi.position.x + Mathf.Cos(f2) * num15;
					num17 = poi.position.z + Mathf.Sin(f2) * num15;
				}
				else
				{
					num16 = (Rnd() - 0.5f) * (size - 40f);
					num17 = (Rnd() - 0.5f) * (size - 40f);
					Biome biome3 = BiomeAt(num16, num17);
					if ((biome3 != Biome.Prairie && biome3 != Biome.Forest && biome3 != Biome.Marsh) || Rnd() > 0.5f)
					{
						continue;
					}
				}
				float num18 = HeightAt(num16, num17);
				if (num18 < 1.2f || RoadDistAt(num16, num17) < 4f || PoiNear(num16, num17, 1f) != null || SlopeAt(num16, num17) > 0.55f)
				{
					continue;
				}
				GameObject gameObject5 = new GameObject("Orties")
				{
					hideFlags = Hide
				};
				gameObject5.transform.SetParent(transform, worldPositionStays: false);
				gameObject5.transform.position = new Vector3(num16, num18, num17);
				int num19 = 1 + rng.Next(3);
				for (int n = 0; n < num19; n++)
				{
					GameObject gameObject6 = Vegetation.Prefab("ortie", gameObject5.transform);
					if (gameObject6 == null)
					{
						break;
					}
					Vector2 vector3 = ((n == 0) ? Vector2.zero : (Random2() * 0.35f));
					gameObject6.transform.position = new Vector3(num16 + vector3.x, HeightAt(num16 + vector3.x, num17 + vector3.y) - 0.02f, num17 + vector3.y);
					gameObject6.transform.rotation = Quaternion.Euler(0f, Rnd() * 360f, 0f);
					gameObject6.transform.localScale = Vector3.one * (2.6f + Rnd() * 1.4f);
					PropLibrary.TuneLods(gameObject6, gameObject6.GetComponentInChildren<LODGroup>(), null, 0.75f);
				}
				if (gameObject5.transform.childCount == 0)
				{
					Kill(gameObject5);
					continue;
				}
				Pickup(gameObject5, new Vector3(0.7f, 0.8f, 0.7f), new Vector3(0f, 0.4f, 0f));
				Nettles.Add(gameObject5.transform);
				num14++;
			}
			static void Pickup(GameObject go, Vector3 size, Vector3 center)
			{
				go.layer = 1;
				BoxCollider boxCollider = go.AddComponent<BoxCollider>();
				boxCollider.size = size;
				boxCollider.center = center;
				boxCollider.isTrigger = true;
			}
		}

		private void Kill(GameObject go)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(go);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(go);
			}
		}

		private Vector2 Random2()
		{
			float f = Rnd() * MathF.PI * 2f;
			float num = Mathf.Sqrt(Rnd());
			return new Vector2(Mathf.Cos(f), Mathf.Sin(f)) * num;
		}

		private Mesh BerryClusters(GameObject bush)
		{
			MeshFilter componentInChildren = bush.GetComponentInChildren<MeshFilter>();
			if (componentInChildren == null || componentInChildren.sharedMesh == null)
			{
				return null;
			}
			Mesh sharedMesh = componentInChildren.sharedMesh;
			Vector3[] vertices = sharedMesh.vertices;
			Vector3[] normals = sharedMesh.normals;
			if (vertices.Length == 0)
			{
				return null;
			}
			Matrix4x4 matrix4x = bush.transform.worldToLocalMatrix * componentInChildren.transform.localToWorldMatrix;
			Bounds bounds = new Bounds(matrix4x.MultiplyPoint3x4(vertices[0]), Vector3.zero);
			for (int i = 0; i < vertices.Length; i += 7)
			{
				bounds.Encapsulate(matrix4x.MultiplyPoint3x4(vertices[i]));
			}
			Mesh mesh = LowSphere();
			Vector3[] vertices2 = mesh.vertices;
			Vector3[] normals2 = mesh.normals;
			int[] triangles = mesh.triangles;
			List<Vector3> list = new List<Vector3>();
			List<Vector3> list2 = new List<Vector3>();
			List<int> list3 = new List<int>();
			System.Random lrng = new System.Random(12345);
			int num = 0;
			for (int j = 0; j < 6000; j++)
			{
				if (num >= 40)
				{
					break;
				}
				int num2 = lrng.Next(vertices.Length);
				Vector3 vector = matrix4x.MultiplyPoint3x4(vertices[num2]);
				if (normals.Length <= num2)
				{
					_ = Vector3.up;
				}
				else
				{
					_ = matrix4x.MultiplyVector(normals[num2]).normalized;
				}
				float num3 = (vector.y - bounds.min.y) / Mathf.Max(0.01f, bounds.size.y);
				if (num3 < 0.3f || num3 > 0.95f)
				{
					continue;
				}
				Vector3 vector2 = new Vector3(vector.x - bounds.center.x, 0f, vector.z - bounds.center.z);
				if (vector2.magnitude / Mathf.Max(0.01f, Mathf.Max(bounds.extents.x, bounds.extents.z)) < 0.55f)
				{
					continue;
				}
				Vector3 normalized = vector2.normalized;
				Vector3 vector3 = vector + normalized * 0.03f;
				int num4 = 3 + lrng.Next(5);
				for (int k = 0; k < num4; k++)
				{
					float num5 = (0.009f + R() * 0.005f) / Mathf.Max(0.0001f, bush.transform.localScale.x) * 0.85f;
					Vector3 vector4 = vector3 + new Vector3(R() - 0.5f, R() - 0.7f, R() - 0.5f) * 0.06f;
					int count = list.Count;
					for (int l = 0; l < vertices2.Length; l++)
					{
						list.Add(vector4 + vertices2[l] * num5);
						list2.Add(normals2[l]);
					}
					for (int m = 0; m < triangles.Length; m++)
					{
						list3.Add(count + triangles[m]);
					}
				}
				num++;
			}
			Mesh mesh2 = new Mesh
			{
				name = "Grappes de baies"
			};
			if (list.Count > 65000)
			{
				mesh2.indexFormat = IndexFormat.UInt32;
			}
			mesh2.SetVertices(list);
			mesh2.SetNormals(list2);
			mesh2.SetTriangles(list3, 0);
			mesh2.RecalculateBounds();
			return mesh2;
			float R()
			{
				return (float)lrng.NextDouble();
			}
		}

		private static Mesh LowSphere()
		{
			List<Vector3> list = new List<Vector3>();
			List<int> list2 = new List<int>();
			for (int i = 0; i <= 4; i++)
			{
				float f = MathF.PI * (float)i / 4f;
				for (int j = 0; j <= 6; j++)
				{
					float f2 = MathF.PI * 2f * (float)j / 6f;
					list.Add(new Vector3(Mathf.Sin(f) * Mathf.Cos(f2), Mathf.Cos(f), Mathf.Sin(f) * Mathf.Sin(f2)));
				}
			}
			for (int k = 0; k < 4; k++)
			{
				for (int l = 0; l < 6; l++)
				{
					int num = k * 7 + l;
					int num2 = num + 6 + 1;
					list2.Add(num);
					list2.Add(num + 1);
					list2.Add(num2);
					list2.Add(num + 1);
					list2.Add(num2 + 1);
					list2.Add(num2);
				}
			}
			Mesh mesh = new Mesh();
			mesh.SetVertices(list);
			mesh.SetNormals(list);
			mesh.SetTriangles(list2, 0);
			return mesh;
		}

		private void BuildCrates()
		{
			Transform g = Group("Caisses");
			Mesh mesh = MeshFactory.Box(new Vector3(0.95f, 0.7f, 0.65f), 0.95f, 0.7f);
			foreach (Poi poi in Pois)
			{
				foreach (var item3 in CrateMix(poi.id))
				{
					LootTable item = item3.Item1;
					int item2 = item3.Item2;
					int num = 0;
					int num2 = 0;
					while (num < item2 && num2 < 120)
					{
						float f = Rnd() * MathF.PI * 2f;
						float num3 = (0.2f + Rnd() * 0.8f) * poi.radius;
						float x = poi.position.x + Mathf.Cos(f) * num3;
						float z = poi.position.z + Mathf.Sin(f) * num3;
						if (!(RoadDistAt(x, z) < 4f) && !(HeightAt(x, z) < 1f) && Free(x, z, 1.2f, 1.2f, 0.4f))
						{
							TierCrate(new Vector3(x, SolAt(x, z), z), item, Rnd() * 360f, g);
							num++;
						}
						num2++;
					}
				}
			}
			int num4 = 0;
			int num5 = 0;
			while ((float)num4 < 20f * Area && (float)num5 < 900f * Area)
			{
				float x2 = (Rnd() - 0.5f) * size * 0.8f;
				float z2 = (Rnd() - 0.5f) * size * 0.8f;
				if (!(HeightAt(x2, z2) < 1.5f) && !(RoadDistAt(x2, z2) < 4f) && (monde < 1 || Free(x2, z2, 0.8f, 0.8f, 0.3f)))
				{
					Crate(x2, z2, "nature");
					num4++;
				}
				num5++;
			}
			void Crate(float x3, float z3, string place)
			{
				bool flag = place == "camp" || place == "helix" || place == "radio";
				string text;
				if (place == "hopital")
				{
					text = "medical_box";
				}
				else if (flag)
				{
					text = (PropLibrary.Has("wooden_military_crate") ? "wooden_military_crate" : "ammo_box");
				}
				else
				{
					text = (((place == "usine" || place == "port") && Rnd() < 0.5f) ? "wooden_crate_02" : "cardboard_box_01");
				}
				GameObject gameObject = PropLibrary.Spawn(text, new Vector3(x3, HeightAt(x3, z3), z3), Rnd() * 360f, text switch
				{
					"wooden_crate_02" => 0.9f, 
					"wooden_military_crate" => 1.15f, 
					"ammo_box" => 0.7f, 
					"medical_box" => 0.62f, 
					_ => 0.66f, 
				}, g, collider: true, byHeight: false, Hide);
				if (gameObject != null)
				{
					gameObject.name = "Caisse (" + place + ")";
				}
				else
				{
					gameObject = new GameObject("Caisse (" + place + ")")
					{
						hideFlags = Hide
					};
					gameObject.transform.SetParent(g, worldPositionStays: false);
					gameObject.transform.position = new Vector3(x3, HeightAt(x3, z3) + 0.34f, z3);
					gameObject.transform.rotation = Quaternion.Euler(0f, Rnd() * 360f, 0f);
					gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
					gameObject.AddComponent<MeshRenderer>().sharedMaterials = new Material[2] { mCrate, mCrate };
					gameObject.AddComponent<BoxCollider>().size = new Vector3(0.95f, 0.7f, 0.65f);
				}
				gameObject.AddComponent<LootCrate>().table = LootCrate.TableFor(place);
				Crates.Add(gameObject.transform);
			}
		}

		private static bool IsUrban(string id)
		{
			switch (id)
			{
			default:
				return id == "helix";
			case "harlow":
			case "port":
			case "hopital":
			case "usine":
				return true;
			}
		}

		private void BuildStreetFurniture(Transform g)
		{
			foreach (Poi poi in Pois)
			{
				if (!IsUrban(poi.id))
				{
					continue;
				}
				foreach (List<Vector3> road in Roads)
				{
					for (int i = 2; i < road.Count - 2; i += 9)
					{
						Vector3 vector = road[i];
						if (!(new Vector2(vector.x - poi.position.x, vector.z - poi.position.z).magnitude > poi.radius * 0.95f))
						{
							Vector3 vector2 = road[i - 1];
							Vector3 vector3 = road[i + 1] - vector2;
							vector3.y = 0f;
							vector3.Normalize();
							Vector3 vector4 = new Vector3(0f - vector3.z, 0f, vector3.x) * ((i / 9 % 2 == 0) ? 1f : (-1f));
							Vector3 pos = vector + vector4 * 5.2f;
							pos.y = HeightAt(pos.x, pos.z);
							if (PropLibrary.Has("street_lamp_01") && Free(pos.x, pos.z, 0.8f, 0.8f, 0f))
							{
								footprints.Add(new Rect(pos.x - 0.4f, pos.z - 0.4f, 0.8f, 0.8f));
								PropLibrary.Spawn((Rnd() < 0.7f) ? "street_lamp_01" : "street_lamp_02", pos, Quaternion.LookRotation(-vector4).eulerAngles.y, 4.3f, g, collider: true, byHeight: true, Hide);
							}
							if (i % 27 == 2 && PropLibrary.Has("water_manhole_cover"))
							{
								Vector3 pos2 = vector;
								pos2.y = HeightAt(pos2.x, pos2.z) + 0.02f;
								PropLibrary.Spawn("water_manhole_cover", pos2, Rnd() * 360f, 0.75f, g, collider: false, byHeight: false, Hide);
							}
						}
					}
				}
				int num = ((poi.id == "harlow") ? 5 : 2);
				int num2 = ((poi.id == "harlow") ? 9 : 4);
				for (int j = 0; j < num; j++)
				{
					TryPlace(poi, 0.7f, 0.7f, (float x, float z) =>
					{
						footprints.Add(new Rect(x - 0.35f, z - 0.35f, 0.7f, 0.7f));
						PropLibrary.Spawn("fire_hydrant", new Vector3(x, HeightAt(x, z), z), Rnd() * 360f, 0.55f, g, collider: true, byHeight: false, Hide);
					}, 20);
				}
				for (int num3 = 0; num3 < num2; num3++)
				{
					TryPlace(poi, 1.8f, 0.8f, (float x, float z) =>
					{
						footprints.Add(new Rect(x - 0.9f, z - 0.4f, 1.8f, 0.8f));
						PropLibrary.Spawn("metal_trash_can", new Vector3(x, HeightAt(x, z), z), Rnd() * 360f, 1.7f, g, collider: true, byHeight: false, Hide);
					}, 20);
				}
			}
		}

		private void BuildDressing()
		{
			if (!PropLibrary.Has("covered_car"))
			{
				return;
			}
			Transform g = Group("Décors");
			BuildStreetFurniture(g);
			string[] wrecks = new string[6] { "sf_epave_suv", "sf_epave_berline", "sf_epave_berline2", "sf_epave_pickup", "sf_epave_pickup2", "covered_car" };
			foreach (List<Vector3> road in Roads)
			{
				for (int i = 8; i < road.Count - 8; i += 14)
				{
					if (!(Rnd() > 0.32f))
					{
						Vector3 vector = road[i - 1];
						Vector3 forward = road[i + 1] - vector;
						forward.y = 0f;
						forward.Normalize();
						Vector3 vector2 = new Vector3(0f - forward.z, 0f, forward.x) * ((Rnd() < 0.5f) ? 1f : (-1f));
						Vector3 at = road[i] + vector2 * (3.2f + Rnd() * 2.5f);
						at.y = HeightAt(at.x, at.z);
						if (PoiNear(at.x, at.z, 2f) == null && !(HeightAt(at.x, at.z) < 1f))
						{
							Car(Wreck(at, Quaternion.LookRotation(forward).eulerAngles.y + (Rnd() - 0.5f) * 30f, g));
						}
					}
				}
			}
			foreach (Poi poi in Pois)
			{
				int num;
				if (poi.id == "harlow")
				{
					num = 6;
				}
				else
				{
					num = ((poi.id == "port" || poi.id == "hopital") ? 3 : ((!(poi.id == "camp")) ? 1 : 2));
				}
				for (int j = 0; j < num; j++)
				{
					TryPlace(poi, 2.2f, 4.6f, (float num7, float num8) =>
					{
						footprints.Add(new Rect(num7 - 1.2f, num8 - 2.4f, 2.4f, 4.8f));
						Car(Wreck(new Vector3(num7, HeightAt(num7, num8), num8), Rnd() * 360f, g));
					}, 30);
				}
				if ((poi.id == "camp" || poi.id == "hopital") && PropLibrary.Has("sf_camion_ural"))
				{
					TryPlace(poi, 3f, 7.8f, (float num7, float num8) =>
					{
						footprints.Add(new Rect(num7 - 1.6f, num8 - 4f, 3.2f, 8f));
						Car(PropLibrary.Spawn("sf_camion_ural", new Vector3(num7, HeightAt(num7, num8), num8), Rnd() * 360f, 7.4f, g, collider: true, byHeight: false, Hide));
					}, 30);
				}
				int num2;
				if (poi.id == "usine")
				{
					num2 = 10;
				}
				else if (poi.id == "port")
				{
					num2 = 7;
				}
				else if (poi.id == "harlow")
				{
					num2 = 6;
				}
				else
				{
					num2 = ((poi.id == "camp") ? 4 : 3);
				}
				for (int num3 = 0; num3 < num2; num3++)
				{
					TryPlace(poi, 1.2f, 1.2f, (float num7, float num8) =>
					{
						footprints.Add(new Rect(num7 - 0.6f, num8 - 0.6f, 1.2f, 1.2f));
						Barrel(PropLibrary.Spawn("barrel_03", new Vector3(num7, HeightAt(num7, num8), num8), Rnd() * 360f, 0.9f, g, collider: true, byHeight: true, Hide));
						if (Rnd() < 0.4f)
						{
							PropLibrary.Spawn("metal_jerrycan", new Vector3(num7 + 0.8f, HeightAt(num7 + 0.8f, num8 + 0.3f), num8 + 0.3f), Rnd() * 360f, 0.45f, g, collider: true, byHeight: true, Hide);
						}
						if (Rnd() < 0.35f)
						{
							Barrel(PropLibrary.Spawn("barrel_03", new Vector3(num7 + 0.7f, HeightAt(num7 + 0.7f, num8 - 0.5f), num8 - 0.5f), Rnd() * 360f, 0.9f, g, collider: true, byHeight: true, Hide));
						}
					}, 30);
				}
			}
			int num4 = 0;
			int num5 = 0;
			while ((float)num4 < 70f * Area && (float)num5 < 4000f * Area)
			{
				float x = (Rnd() - 0.5f) * (size - 30f);
				float z = (Rnd() - 0.5f) * (size - 30f);
				float num6 = HeightAt(x, z);
				Biome biome = BiomeAt(x, z);
				if (!(num6 < 1.2f) && (biome == Biome.Forest || biome == Biome.Marsh || biome == Biome.Prairie) && !(RoadDistAt(x, z) < 6f) && PoiNear(x, z, 0f) == null && !(SlopeAt(x, z) > 0.5f))
				{
					bool flag = Rnd() < 0.3f;
					GameObject gameObject = PropLibrary.Spawn(flag ? "dead_tree_trunk" : "tree_stump_01", new Vector3(x, num6, z), Rnd() * 360f, flag ? (4.5f + Rnd() * 2f) : (0.9f + Rnd() * 0.5f), g, collider: true, byHeight: false, Hide);
					if (gameObject != null)
					{
						gameObject.transform.position += Vector3.down * (flag ? 0.15f : 0.08f);
					}
					num4++;
				}
				num5++;
			}
			void Barrel(GameObject b)
			{
				if (b != null)
				{
					Barrels.Add(b.transform);
				}
			}
			void Car(GameObject c)
			{
				if (!(c == null))
				{
					c.name = "Épave";
					c.AddComponent<LootCrate>().table = LootTable.Voiture;
					Crates.Add(c.transform);
				}
			}
			GameObject Wreck(Vector3 vector3, float yaw, Transform parent)
			{
				string text = wrecks[rng.Next(wrecks.Length)];
				if (!PropLibrary.Has(text))
				{
					text = "covered_car";
				}
				string id = text;
				Vector3 pos = vector3;
				float yaw2 = yaw;
				float num7;
				if (text.Contains("pickup"))
				{
					num7 = 5.3f;
				}
				else
				{
					num7 = ((text == "covered_car") ? 4.4f : 4.7f);
				}
				return PropLibrary.Spawn(id, pos, yaw2, num7, parent, collider: true, byHeight: false, Hide);
			}
		}

		private void BuildMap()
		{
			Color32[] array = new Color32[262144];
			Color[] array2 = new Color[7]
			{
				Palette.Forest,
				Palette.Prairie,
				Palette.Sand,
				Palette.Snow,
				Palette.Mud,
				Palette.Sand * 1.05f,
				Palette.Rock
			};
			for (int i = 0; i < 512; i++)
			{
				for (int j = 0; j < 512; j++)
				{
					float num = 0f - half + ((float)j + 0.5f) / 512f * size;
					float num2 = 0f - half + ((float)i + 0.5f) / 512f * size;
					float num3 = HeightAt(num, num2);
					Color a = array2[(uint)BiomeAt(num, num2)];
					float num4 = Mathf.Clamp(0.85f + (HeightAt(num + 3f, num2) - HeightAt(num - 3f, num2) - HeightAt(num, num2 + 3f) + HeightAt(num, num2 - 3f)) * 0.06f, 0.5f, 1.2f);
					a *= num4;
					a = Color.Lerp(a, new Color(0.13f, 0.25f, 0.31f), Smooth(0.1f, -4f, num3));
					float num5 = RoadDistAt(num, num2);
					if (num5 < 5f && num3 > 0.5f)
					{
						a = Color.Lerp(a, new Color(0.82f, 0.8f, 0.7f), Smooth(5f, 2.5f, num5));
					}
					if (CalmRadius > 0f && Mathf.Abs(new Vector2(num - CalmCenter.x, num2 - CalmCenter.z).magnitude - CalmRadius) < size / 512f * 1.6f && Mathf.Repeat(Mathf.Atan2(num2 - CalmCenter.z, num - CalmCenter.x) * 40f, 2f) < 1.2f)
					{
						a = new Color(0.45f, 0.95f, 0.6f);
					}
					a.a = 1f;
					array[i * 512 + j] = a;
				}
			}
			MapTexture = new Texture2D(512, 512, TextureFormat.RGBA32, mipChain: false)
			{
				wrapMode = TextureWrapMode.Clamp,
				name = "Carte de l'île"
			};
			MapTexture.SetPixels32(array);
			MapTexture.Apply(updateMipmaps: false);
		}
	}
}
