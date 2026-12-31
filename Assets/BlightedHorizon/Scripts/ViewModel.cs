using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	public class ViewModel : MonoBehaviour
	{
		public enum Gest
		{
			None = 0,
			Eat = 1,
			Drink = 2,
			Bandage = 3,
			Inject = 4,
			Throw = 5
		}

		private Quaternion restHand = Quaternion.identity;

		private float wallT;

		private float runFov;

		private Transform rig;

		private Transform hand;

		private Transform item;

		private string itemId = "?";

		private float swingT;

		private float swingDur = 0.3f;

		private float useT;

		private float useDur = 1f;

		private float kickT;

		private bool gunPose;

		private Animation armAnim;

		private Transform handBone;

		private Transform leftArm;

		private bool realArms;

		private bool oneHand;

		private string clipIdle;

		private string clipWalk;

		private string clipRun;

		private string clipPunch;

		private string clipEquip;

		private string clipGrip;

		private string clipGunIdle;

		private string clipAim;

		private string clipReload;

		public bool Aiming;

		// arc : flèche encochée (ou que la main va chercher pendant le rechargement), prête à tirer
		public string ArrowId;
		public bool ArrowReady;

		private float aimT;

		private float reloadUntil;

		private float gunTop;

		private float gunBack;

		private PlayerController pc;

		private Vector2 sway;

		private readonly HandMotion motion = new HandMotion();

		// pose des mains corrigée après l'animation : l'animation d'origine tend les poings droit devant
		// l'œil, on ne voyait que le dos du gant en raccourci (effet « moufle ») ; on tourne les poignets
		// pour montrer les jointures et les doigts, et on allonge les pouces sur l'arme de poing
		private struct BoneFix
		{
			public Transform t;
			public Quaternion lastOut;
			public Quaternion lastBase;
		}

		private BoneFix wristR;
		private BoneFix wristL;
		private Quaternion wristFixR = Quaternion.identity;
		private Quaternion wristFixL = Quaternion.identity;
		private BoneFix[] thumbs = new BoneFix[0];
		private float poseFixW = 1f;
		// centre du « tunnel » du poing (entre la paume et les phalanges repliées), dans le repère de la main
		private Vector3 gripLocal = Vector3.zero;

		// prise en main procédurale (voir HandGrip) : 0 aucune (ancien placement), 1 manche, 2 petit cylindre,
		// 3 arme de poing à deux mains, 5 objet rond tenu dans la paume
		private HandGrip grip;
		private Transform armsRoot;
		private Vector3 armsRootBase;
		private Vector3 refIdle;
		private Vector3 refGun;
		private int gripKind;
		private Vector3 gripPoint;
		private Vector3 gripPointL;
		private float gripRadius = 0.016f;
		// rechargement tenu en main (voir GunReload) : pièce mobile de l'arme, cartouche présentée, coup de pompe
		private GunReload plan;
		private Transform part;
		private Transform shell;
		private float rackT;
		private static readonly Vector3 Pocket = new Vector3(-0.17f, -0.46f, 0.14f);
		private static readonly float[] KMag = new float[5] { 0.45f, 0.72f, 0.75f, 0.78f, 0.8f };
		private static readonly float[] KPinch = new float[5] { 0.35f, 0.42f, 0.45f, 0.7f, 0.8f };
		private static readonly Dictionary<Mesh, Mesh[]> splits = new Dictionary<Mesh, Mesh[]>();
		private Bounds itemBounds;
		private bool hasBounds;
		private float gripW;
		private float leftW;
		private Vector3 lastAnimOff;
		private Quaternion lastShoulderOut;
		// œil dans le repère du bras et recul de l'épaule : mêmes valeurs que le rendu hors moteur
		private static readonly Vector3 GripEye = new Vector3(0.03f, -0.035f, 0.03f);
		private static readonly Vector3 GripShoulder = new Vector3(0.05f, -0.12f, -0.05f);
		private static readonly Vector3 GripAxis = new Vector3(-0.3f, 0.9f, -0.32f);
		private static readonly Vector3 GripBack = new Vector3(0.93f, 0.3f, -0.1f);
		// outils à manche : le coude reste sous la main, l'avant-bras monte du bas de l'image au lieu d'entrer par le côté
		private static readonly Vector3 MancheCoude = new Vector3(0.2f, -1f, 0f);
		private static readonly Vector3 MancheEpaule = new Vector3(0.03f, -0.18f, 0.03f);
		private static readonly Vector3 GripHandle = new Vector3(0.13f, -0.17f, 0.42f);
		// outil long (pioche, hache, batte, torche) : penché vers l'avant, sinon sa tête sort de l'image par le haut
		private static readonly Vector3 LongAxis = new Vector3(-0.42f, 0.68f, 0.5f);
		private static readonly Vector3 LongHandle = new Vector3(0.15f, -0.21f, 0.42f);
		private bool LongManche => gripKind == 1 && itemBounds.size.z > 0.42f;
		private static readonly Quaternion RotRound = Quaternion.Euler(-15f, 25f, 0f);
		private static readonly Vector3 GripPalm = new Vector3(0.12f, -0.15f, 0.36f);
		private static readonly float[] KPalm = new float[5] { 0.7f, 0.3f, 0.33f, 0.4f, 0.48f };
		private Quaternion palmRot = Quaternion.identity;

		// main ouverte devant soi : direction des doigts et dos de la main, dans le repère du bras
		private static void PalmFrame(out Vector3 fingers, out Vector3 back)
		{
			fingers = new Vector3(-0.6f, 0.7f, 0.35f).normalized;
			back = Vector3.ProjectOnPlane(new Vector3(0f, 0.2f, 1f), fingers).normalized;
		}

		private static readonly Vector3 GripHang = new Vector3(0.17f, -0.17f, 0.42f);
		private static readonly Vector3 GripRound = new Vector3(0.13f, -0.14f, 0.37f);
		private static readonly Vector3 GripPistol = new Vector3(0.05f, -0.15f, 0.46f);
		private static readonly float[] KPistolR = new float[8] { 0.4f, 0.5f, 0.85f, 0.85f, 0.85f, 0.35f, 0.5f, 0.4f };
		private static readonly float[] KPistolL = new float[5] { 0.25f, 0.75f, 0.75f, 0.75f, 0.8f };
		private static readonly Vector3 GripRifle = new Vector3(0.12f, -0.2f, 0.17f);
		private static readonly Vector3 GripCross = new Vector3(0.1f, -0.18f, 0.24f);
		private static readonly float[] KCrossHook = new float[5] { 0.35f, 0.7f, 0.72f, 0.72f, 0.74f };
		private static readonly float[] KRifleR = new float[8] { 0.5f, 0.5f, 0.9f, 0.9f, 0.9f, 0.35f, 0.5f, 0.4f };
		// main gauche sous le garde-main : le fût traverse la paume en biais, l'avant-bras arrive de l'arrière et d'en bas
		private static readonly Vector3 ForeAxis = new Vector3(-0.6f, 0f, 0.8f);
		private static readonly Vector3 ForeBack = new Vector3(0.2f, -0.95f, 0.2f);
		private static readonly Vector3 ForeShift = new Vector3(0f, -0.12f, 0.12f);
		// objet rond : la main l'empoigne par la droite, pouce au-dessus, doigts devant
		private static readonly Vector3 RoundAxis = new Vector3(0.42f, 0.855f, -0.27f);
		private static readonly Vector3 RoundBack = new Vector3(0.9f, -0.4f, 0.13f);
		private static readonly Vector3 RightShift = new Vector3(0.04f, 0f, -0.1f);
		private static readonly Vector3 RightPole = new Vector3(0.7f, -0.7f, 0f);
		private static readonly Vector3 ForePole = new Vector3(-0.5f, -0.85f, 0f);
		private float gripRadiusL = 0.025f;
		// doigts réglés sur le vrai maillage de l'objet (HandPoses)
		private HandPose poseR;
		private HandPose poseL;
		// index de la main droite sur une arme : allongé vers la détente (degrés par phalange)
		private static readonly float[] TriggerFinger = new float[3] { 14f, 34f, 22f };

		private static float Palm(HandPose pose)
		{
			return (pose != null) ? pose.palm : 0f;
		}
		private Vector2 foreSize;
		private static readonly float[] KRifleL = new float[5] { 0.3f, 0.6f, 0.6f, 0.62f, 0.65f };
		private readonly float[] kBuf = new float[5];
		// arc : poignée dans la main gauche, corde dans la droite. Positions dans le repère du bras, réglées hors
		// moteur ; les épaules avancent (gauche) et reculent (droite) comme un archer de profil
		private static readonly Vector3 GripBowHip = new Vector3(-0.02f, -0.18f, 0.46f);
		private static readonly Vector3 GripBowAim = new Vector3(0.065f, -0.112f, 0.5f);
		private static readonly Quaternion RotBowHip = Quaternion.Euler(-4f, -6f, -58f);
		private static readonly Quaternion RotBowAim = Quaternion.Euler(-6f, -8f, -20f);
		private static readonly Vector3 BowString = new Vector3(0f, -0.006f, -0.012f);
		private static readonly float[] KBowL = new float[5] { 0.8f, 0.95f, 0.95f, 0.95f, 0.95f };
		// trois doigts en crochet sur la corde : la base reste presque droite, les deux dernières phalanges se replient
		private static readonly HandPose BowHook = new HandPose { thumb = 0.8f, bend = new float[12] { 14f, 74f, 42f, 16f, 80f, 44f, 20f, 78f, 42f, 42f, 78f, 40f } };
		private static readonly float[] KBowHook = new float[5] { 0.45f, 0.62f, 0.66f, 0.66f, 0.7f };
		private const float BowDraw = 0.14f;
		private const float BowRelease = 0.4f;
		private BowModel bow;
		private CrossbowModel cross;
		private float armed;
		private GameObject nocked;
		private string nockedId;
		private float drawT;
		private float releaseT;
		private float releasePower;
		private float reloadDur = 1f;

		private Quaternion lastCam;

		private Vector3 lastPos;

		private bool motionInit;

		private int swingDir;

		private bool swingHeavy;

		private float chargeK;

		private float hitStopT;

		private float shoveT;

		private float shoveDur = 0.4f;

		private Gest gest;

		private float gestT;

		private float gestDur = 1f;

		public static ViewModel Create(PlayerController pc)
		{
			GameObject gameObject = new GameObject("Vue 1re personne");
			gameObject.transform.SetParent(pc.cam.transform, worldPositionStays: false);
			ViewModel viewModel = gameObject.AddComponent<ViewModel>();
			viewModel.pc = pc;
			viewModel.Build();
			return viewModel;
		}

		private void Build()
		{
			rig = new GameObject("Bras").transform;
			rig.SetParent(transform, worldPositionStays: false);
			if (Kenney.On)
			{
				BuildBlockArms();
			}
			else if (!BuildRealArms())
			{
				hand = new GameObject("Main").transform;
				hand.SetParent(rig, worldPositionStays: false);
				Material mat = Prim.Mat(Palette.Hex("434C3C"), 0.08f);
				Resources.Load<Texture2D>("Textures/M_planks");
				Material mat2 = Prim.Mat(Palette.Hex("2B241E"), 0.3f);
				Prim.Part(PrimitiveType.Capsule, "Avant-bras", new Vector3(0.05f, -0.07f, -0.2f), new Vector3(0.085f, 0.2f, 0.085f), mat, hand, new Vector3(70f, 0f, -14f));
				Prim.Part(PrimitiveType.Cylinder, "Poignet", new Vector3(0.01f, -0.01f, -0.04f), new Vector3(0.075f, 0.03f, 0.075f), mat, hand, new Vector3(70f, 0f, -14f));
				Prim.Part(PrimitiveType.Cube, "Gant", new Vector3(0f, 0f, 0f), new Vector3(0.085f, 0.075f, 0.1f), mat2, hand, new Vector3(0f, 0f, 8f));
				Prim.Part(PrimitiveType.Capsule, "Doigts", new Vector3(-0.01f, -0.005f, 0.045f), new Vector3(0.07f, 0.04f, 0.05f), mat2, hand, new Vector3(0f, 0f, 90f));
				Prim.Part(PrimitiveType.Capsule, "Pouce", new Vector3(-0.045f, 0.02f, 0.03f), new Vector3(0.03f, 0.035f, 0.03f), mat2, hand, new Vector3(50f, 0f, 30f));
				Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>();
				foreach (Renderer obj in componentsInChildren)
				{
					obj.shadowCastingMode = ShadowCastingMode.Off;
					obj.receiveShadows = true;
				}
			}
		}

		private void BuildBlockArms()
		{
			hand = new GameObject("Main").transform;
			hand.SetParent(rig, worldPositionStays: false);
			Color value = Palette.Hex("3F6F5A");
			Color value2 = Palette.Hex("C68B62");
			Texture2D texture2D = ((pc.Rig != null && pc.Rig.skin != null) ? (Mats.GetAlbedo(pc.Rig.skin.sharedMaterial) as Texture2D) : null);
			if (texture2D != null && texture2D.isReadable)
			{
				value = texture2D.GetPixelBilinear(0.53f, 0.42f);
				value2 = texture2D.GetPixelBilinear(0.53f, 0.3f);
			}
			Material mat = Mats.Lit(value, 0.12f);
			Material mat2 = Mats.Lit(value2, 0.2f);
			Prim.Part(PrimitiveType.Cube, "Manche", new Vector3(0.03f, -0.07f, -0.24f), new Vector3(0.11f, 0.11f, 0.42f), mat, hand, new Vector3(-8f, 0f, 0f));
			Prim.Part(PrimitiveType.Cube, "Main", new Vector3(0f, -0.02f, -0.01f), new Vector3(0.105f, 0.105f, 0.12f), mat2, hand, Vector3.zero);
			Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>();
			foreach (Renderer obj in componentsInChildren)
			{
				obj.shadowCastingMode = ShadowCastingMode.Off;
				obj.receiveShadows = true;
			}
			Collider[] componentsInChildren2 = GetComponentsInChildren<Collider>();
			for (int i = 0; i < componentsInChildren2.Length; i++)
			{
				UnityEngine.Object.Destroy(componentsInChildren2[i]);
			}
		}

		/// <summary>Matière d'une partie du bras ; la peau laisse passer la lumière (diffusion sous la surface).</summary>
		private static Material ArmMaterial(string part)
		{
			Material m;
			Material skin = (part == "peau") ? Resources.Load<Material>("Materiaux/Peau") : null;
			if (skin != null)
			{
				m = new Material(skin);
				m.SetColor("_BaseColor", Color.white);
				m.SetFloat("_DiffusionProfileHash", System.BitConverter.Int32BitsToSingle(SkinProfile));
				m.SetFloat("_SubsurfaceMask", 0.55f);
			}
			else
			{
				m = Mats.Lit(Color.white, 0.2f);
			}
			string path = "FirstPerson/Bras_" + part;
			Mats.Albedo(m, Resources.Load<Texture2D>(path + "_diff"));
			Mats.Normal(m, Resources.Load<Texture2D>(path + "_normal"));
			Mats.Mask(m, Resources.Load<Texture2D>(path + "_mask"), 1f, 1f);
			HDMaterial.ValidateMaterial(m);
			return m;
		}

		// profil « peau » de HDRP, présent dans le profil de volume par défaut
		private const int SkinProfile = 1075477546;

		// --- vie des mains : la prise se referme en sortant l'objet, l'index presse la détente, les doigts ne sont jamais figés
		private float closeT = 1f;
		private float triggerT;

		private void FingerLife(float dt)
		{
			closeT = Mathf.MoveTowards(closeT, 1f, dt * 2.3f);
			triggerT = Mathf.MoveTowards(triggerT, 0f, dt * 5.5f);
			float now = Time.time;
			float effort = Mathf.Clamp01(kickT / 0.12f) + ((swingT > 0f) ? 0.6f : 0f);
			for (int side = 0; side < 2; side++)
			{
				HandGrip.Side s = (side == 0) ? grip.right : grip.left;
				for (int i = 0; i < 5; i++)
				{
					// les doigts se ferment l'un après l'autre, de l'auriculaire à l'index
					float late = (4 - i) * 0.09f + side * 0.22f;
					float open = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((closeT - late) / 0.42f));
					float alive = (Mathf.PerlinNoise(now * 0.55f + i * 3.7f, side * 9f + i) - 0.5f) * 3f * (1f - 0.7f * aimT);
					s.extra[i] = -34f * open + alive + 1.6f * effort;
				}
			}
			if (gunPose)
			{
				float pull = triggerT * triggerT * (3f - 2f * triggerT);
				grip.right.extra[1] += 9f * pull;
			}
		}

		private bool BuildRealArms()
		{
			GameObject gameObject = Resources.Load<GameObject>("FirstPerson/Bras");
			if (gameObject == null)
			{
				return false;
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, rig, worldPositionStays: false);
			gameObject2.name = "Bras réalistes";
			armAnim = gameObject2.GetComponentInChildren<Animation>();
			SkinnedMeshRenderer componentInChildren = gameObject2.GetComponentInChildren<SkinnedMeshRenderer>();
			if (armAnim == null || componentInChildren == null)
			{
				UnityEngine.Object.Destroy(gameObject2);
				return false;
			}
			Transform transform = null;
			Transform[] componentsInChildren = gameObject2.GetComponentsInChildren<Transform>();
			foreach (Transform transform2 in componentsInChildren)
			{
				if (transform2.name.StartsWith("Hand_1.R"))
				{
					handBone = transform2;
				}
				else if (transform2.name.StartsWith("Arm_1.L"))
				{
					leftArm = transform2;
				}
				else if (transform2.name.StartsWith("Finger_3_1.R"))
				{
					transform = transform2;
				}
			}
			if (handBone == null)
			{
				UnityEngine.Object.Destroy(gameObject2);
				return false;
			}
			SkinnedMeshRenderer[] componentsInChildren2 = gameObject2.GetComponentsInChildren<SkinnedMeshRenderer>();
			foreach (SkinnedMeshRenderer skinnedMeshRenderer in componentsInChildren2)
			{
				// avant-bras, main et mitaine d'un côté, manche et montre de l'autre
				string[] parts = (skinnedMeshRenderer.sharedMesh.name == "Object_8") ? new string[2] { "gant", "peau" } : new string[2] { "manche", "montre" };
				Material[] sharedMaterials = new Material[parts.Length];
				for (int j = 0; j < parts.Length; j++)
				{
					sharedMaterials[j] = ArmMaterial(parts[j]);
				}
				skinnedMeshRenderer.sharedMaterials = sharedMaterials;
				skinnedMeshRenderer.shadowCastingMode = ShadowCastingMode.Off;
				skinnedMeshRenderer.updateWhenOffscreen = true;
			}
			foreach (AnimationState item in armAnim)
			{
				string text2 = item.name.ToLowerInvariant();
				item.layer = 0;
				if (text2.EndsWith("|idle"))
				{
					clipIdle = item.name;
				}
				else if (text2.EndsWith("|walk"))
				{
					clipWalk = item.name;
				}
				else if (text2.EndsWith("|run"))
				{
					clipRun = item.name;
				}
				else if (text2.EndsWith("|punch"))
				{
					clipPunch = item.name;
					item.layer = 1;
				}
				else if (text2.EndsWith("|equip"))
				{
					clipEquip = item.name;
					item.layer = 1;
				}
				else if (text2.EndsWith("|grip"))
				{
					clipGrip = item.name;
					item.wrapMode = WrapMode.ClampForever;
				}
				else if (text2.EndsWith("|gunidle"))
				{
					clipGunIdle = item.name;
				}
				else if (text2.EndsWith("|aim"))
				{
					clipAim = item.name;
				}
				else if (text2.EndsWith("|reload"))
				{
					clipReload = item.name;
					item.layer = 1;
				}
			}
			armAnim.cullingType = AnimationCullingType.AlwaysAnimate;
			if (clipIdle == null)
			{
				clipIdle = clipGrip;
			}
			armsRoot = gameObject2.transform;
			armsRootBase = armsRoot.localPosition;
			grip = new HandGrip();
			// pose de liaison du prefab = main ouverte (avant toute évaluation de l'animation)
			grip.Capture(componentsInChildren, openPose: true);
			if (clipIdle != null)
			{
				armAnim[clipIdle].clip.SampleAnimation(armAnim.gameObject, 0f);
				grip.Capture(componentsInChildren, openPose: false);
				grip.CaptureOpenFromBindPose(componentsInChildren2);
				refIdle = armsRoot.InverseTransformPoint(handBone.position);
				refGun = refIdle;
				if (clipGunIdle != null)
				{
					armAnim[clipGunIdle].clip.SampleAnimation(armAnim.gameObject, 0f);
					refGun = armsRoot.InverseTransformPoint(handBone.position);
					armAnim[clipIdle].clip.SampleAnimation(armAnim.gameObject, 0f);
				}
				armAnim.Play(clipIdle);
			}
			SetupHandPose(componentsInChildren);
			Transform transform3 = base.transform;
			Vector3 normalized = (transform3.forward * 0.55f + transform3.up * 0.85f).normalized;
			Vector3 forward = Vector3.right;
			float num = -2f;
			Vector3[] array = new Vector3[4]
			{
				Vector3.right,
				-Vector3.right,
				Vector3.forward,
				-Vector3.forward
			};
			foreach (Vector3 vector in array)
			{
				float num2 = Vector3.Dot(handBone.TransformDirection(vector), normalized);
				if (num2 > num)
				{
					num = num2;
					forward = vector;
				}
			}
			hand = new GameObject("Main").transform;
			hand.SetParent(handBone, worldPositionStays: false);
			Vector3 vector2 = ((transform != null) ? Vector3.Lerp(handBone.position, transform.position, 0.6f) : (handBone.position + handBone.up * 0.06f));
			hand.position = vector2 - base.transform.up * 0.012f;
			hand.localRotation = Quaternion.LookRotation(forward, Vector3.up);
			hand.localScale = new Vector3(1f / handBone.lossyScale.x, 1f / handBone.lossyScale.y, 1f / handBone.lossyScale.z);
			restHand = Quaternion.Inverse(base.transform.rotation) * hand.rotation;
			// les objets à manche passaient devant les doigts : on les met à mi-chemin entre la paume et les
			// phalanges repliées, là où le poing se referme réellement
			Vector3 mid = Vector3.zero;
			int nMid = 0;
			foreach (string fn in new string[4] { "Finger_2_2.R", "Finger_3_2.R", "Finger_4_2.R", "Finger_5_2.R" })
			{
				Transform ft = FindBone(componentsInChildren, fn);
				if (ft != null)
				{
					mid += ft.position;
					nMid++;
				}
			}
			gripLocal = (nMid > 0) ? (hand.InverseTransformPoint(mid / nMid) * 0.5f) : Vector3.zero;
			realArms = true;
			return true;
		}

		private static Transform FindBone(Transform[] all, string prefix)
		{
			foreach (Transform t in all)
			{
				if (t.name.StartsWith(prefix))
				{
					return t;
				}
			}
			return null;
		}

		// rotation locale qui fait rouler le poing autour de l'axe index→auriculaire (le « tunnel » du poing,
		// où passe le manche) : l'objet reste dans la paume, mais le dos de la main et les doigts se tournent vers l'œil
		private static Quaternion WristRoll(Transform handB, Transform index, Transform pinky, float degrees)
		{
			if (handB == null || index == null || pinky == null)
			{
				return Quaternion.identity;
			}
			Vector3 axis = (index.position - pinky.position).normalized;
			return Quaternion.Inverse(handB.rotation) * Quaternion.AngleAxis(degrees, axis) * handB.rotation;
		}

		private void SetupHandPose(Transform[] all)
		{
			Transform handL = FindBone(all, "Hand_1.L");
			wristR.t = handBone;
			wristL.t = handL;
			// 40° : mesuré hors moteur sur le maillage animé (rendu logiciel avec un manche simulé)
			wristFixR = WristRoll(handBone, FindBone(all, "Finger_2_1.R"), FindBone(all, "Finger_5_1.R"), 40f);
			wristFixL = WristRoll(handL, FindBone(all, "Finger_2_1.L"), FindBone(all, "Finger_5_1.L"), -40f);
			System.Collections.Generic.List<BoneFix> list = new System.Collections.Generic.List<BoneFix>();
			foreach (string n in new string[6] { "Finger_1_2.R", "Finger_1_3.R", "Finger_1_4.R", "Finger_1_2.L", "Finger_1_3.L", "Finger_1_4.L" })
			{
				Transform t = FindBone(all, n);
				if (t != null && !t.name.Contains("_end"))
				{
					list.Add(new BoneFix { t = t });
				}
			}
			thumbs = list.ToArray();
			// la main de repos sert aussi au placement des objets : on la corrige tout de suite
			poseFixW = 1f;
			ApplyHandPose(0f, true);
		}

		// rotation animée de l'os ; si l'animation n'a rien réécrit depuis la dernière correction,
		// on repart de la valeur d'avant pour ne pas cumuler la correction
		private static Quaternion BoneBase(ref BoneFix b)
		{
			Quaternion q = b.t.localRotation;
			if (Mathf.Abs(Quaternion.Dot(q, b.lastOut)) > 0.9999995f)
			{
				q = b.lastBase;
			}
			b.lastBase = q;
			return q;
		}

		private static void SetBone(ref BoneFix b, Quaternion q)
		{
			b.t.localRotation = q;
			b.lastOut = q;
		}

		private void ApplyHandPose(float dt, bool snap = false)
		{
			if (!realArms && !snap)
			{
				return;
			}
			float target = gunPose ? 0f : 1f;
			poseFixW = snap ? target : Mathf.MoveTowards(poseFixW, target, dt * 4f);
			float w = poseFixW * poseFixW * (3f - 2f * poseFixW);
			if (wristR.t != null)
			{
				Quaternion q = BoneBase(ref wristR);
				SetBone(ref wristR, Quaternion.Slerp(q, q * wristFixR, w));
			}
			if (wristL.t != null)
			{
				Quaternion q2 = BoneBase(ref wristL);
				SetBone(ref wristL, Quaternion.Slerp(q2, q2 * wristFixL, w));
			}
			// arme de poing : pouces allongés le long de la carcasse au lieu d'être repliés dans le poing
			float g = 1f - w;
			for (int i = 0; i < thumbs.Length; i++)
			{
				Quaternion q3 = BoneBase(ref thumbs[i]);
				SetBone(ref thumbs[i], Quaternion.Slerp(q3, Quaternion.Slerp(Quaternion.identity, q3, 0.55f), g));
			}
		}

		private static bool Handgun(string id)
		{
			return id == "pistolet" || id == "revolver";
		}

		private Quaternion EdgeRoll(string id)
		{
			if (!HeldModels.HasEdge(id))
			{
				return Quaternion.identity;
			}
			Vector3 normalized = new Vector3(-0.18f, 0.82f, 0.55f).normalized;
			Vector3 normalized2 = Vector3.ProjectOnPlane(Vector3.forward + Vector3.left * 0.45f, normalized).normalized;
			return Quaternion.Inverse(restHand) * Quaternion.LookRotation(normalized, normalized2);
		}

		private void MeasureGun()
		{
			gunTop = 0.05f;
			gunBack = 0.25f;
			if (item == null)
			{
				return;
			}
			bool flag = true;
			Bounds bounds = default;
			MeshFilter[] componentsInChildren = item.GetComponentsInChildren<MeshFilter>();
			foreach (MeshFilter meshFilter in componentsInChildren)
			{
				if (meshFilter.sharedMesh == null)
				{
					continue;
				}
				Bounds bounds2 = meshFilter.sharedMesh.bounds;
				for (int j = 0; j < 8; j++)
				{
					Vector3 position = bounds2.center + Vector3.Scale(bounds2.extents, new Vector3(((j & 1) != 0) ? 1 : (-1), ((j & 2) != 0) ? 1 : (-1), ((j & 4) != 0) ? 1 : (-1)));
					Vector3 vector = item.InverseTransformPoint(meshFilter.transform.TransformPoint(position));
					if (flag)
					{
						bounds = new Bounds(vector, Vector3.zero);
						flag = false;
					}
					else
					{
						bounds.Encapsulate(vector);
					}
				}
			}
			hasBounds = !flag;
			itemBounds = bounds;
			if (!flag)
			{
				gunTop = bounds.max.y;
				gunBack = 0f - bounds.min.z;
			}
		}

		// centre (x, y) et demi-largeur de la section du bas de l'objet (le manche), si le maillage est lisible ;
		// la boîte englobante d'une hachette est décalée par la tête et ne donne pas l'axe du manche
		private bool HandleSection(out Vector2 center, out float half)
		{
			center = Vector2.zero;
			half = 0f;
			if (!Section(0f, 0.22f, out Vector2 lo, out Vector2 hi))
			{
				return false;
			}
			center = (lo + hi) * 0.5f;
			half = Mathf.Max(hi.x - lo.x, hi.y - lo.y) * 0.5f;
			return true;
		}

		// étendue (x, y) des sommets de l'objet entre deux fractions de sa longueur, comptées depuis l'arrière
		private bool Section(float f0, float f1, out Vector2 lo, out Vector2 hi, Transform skip = null, bool exact = false)
		{
			lo = Vector2.zero;
			hi = Vector2.zero;
			if (item == null || !hasBounds)
			{
				return false;
			}
			float z0 = itemBounds.min.z + itemBounds.size.z * f0;
			float z1 = itemBounds.min.z + itemBounds.size.z * f1;
			bool any = false;
			foreach (MeshFilter mf in item.GetComponentsInChildren<MeshFilter>())
			{
				Mesh mesh = mf.sharedMesh;
				if (mesh == null || !mesh.isReadable || (skip != null && mf.transform.IsChildOf(skip)))
				{
					continue;
				}
				Vector3[] v = mesh.vertices;
				Matrix4x4 m = item.worldToLocalMatrix * mf.transform.localToWorldMatrix;
				for (int i = 0; i < v.Length; i++)
				{
					Vector3 p = m.MultiplyPoint3x4(v[i]);
					if (p.z < z0 || p.z > z1)
					{
						continue;
					}
					if (!any)
					{
						lo = hi = new Vector2(p.x, p.y);
						any = true;
					}
					else
					{
						lo = Vector2.Min(lo, new Vector2(p.x, p.y));
						hi = Vector2.Max(hi, new Vector2(p.x, p.y));
					}
				}
				// les grandes faces n'ont aucun sommet dans la tranche : on coupe aussi leurs arêtes
				int[] tri = exact ? mesh.triangles : System.Array.Empty<int>();
				for (int i = 0; i < tri.Length; i++)
				{
					Vector3 a = m.MultiplyPoint3x4(v[tri[i]]);
					Vector3 b = m.MultiplyPoint3x4(v[tri[(i % 3 == 2) ? (i - 2) : (i + 1)]]);
					for (int e = 0; e < 2; e++)
					{
						float z = (e == 0) ? z0 : z1;
						if ((a.z - z) * (b.z - z) < 0f)
						{
							Vector3 q = Vector3.Lerp(a, b, (z - a.z) / (b.z - a.z));
							lo = any ? Vector2.Min(lo, new Vector2(q.x, q.y)) : new Vector2(q.x, q.y);
							hi = any ? Vector2.Max(hi, new Vector2(q.x, q.y)) : new Vector2(q.x, q.y);
							any = true;
						}
					}
				}
			}
			return any;
		}

		/// <summary>Prise et taille de l'objet tenu, pour la planche de contrôle.</summary>
		public string GripInfo => "prise " + gripKind + " taille " + itemBounds.size.ToString("F3") + " rayon " + gripRadius.ToString("F3") + ((part != null) ? " pièce mobile" : "") + ((gripKind == 4) ? (" garde-main " + foreSize.ToString("F3") + " en " + gripPointL.ToString("F3")) : "") + " | " + Poignet(grip?.right) + " | " + Poignet(grip?.left);

		// contrôle de la pose : flexion et inclinaison du poignet en degrés, place de la main et du coude à l'écran (0 à 1)
		private string Poignet(HandGrip.Side s)
		{
			Camera cam = Camera.main;
			if (s == null || !s.ok || cam == null)
			{
				return "-";
			}
			Quaternion h = s.wrist.rotation;
			Vector3 back = h * s.back;
			Vector3 axis = h * s.axis;
			Vector3 fingers = Vector3.Cross(back, axis) * s.sign;
			Vector3 fore = (s.wrist.position - s.elbow.position).normalized;
			float flexion = Vector3.SignedAngle(Vector3.ProjectOnPlane(fore, axis), Vector3.ProjectOnPlane(fingers, axis), axis) * s.sign;
			float inclinaison = 90f - Vector3.Angle(fore, axis);
			Vector3 m = cam.WorldToViewportPoint(h * s.center + s.wrist.position);
			Vector3 c = cam.WorldToViewportPoint(s.elbow.position);
			Vector3 e = rig.InverseTransformPoint(s.shoulder.position);
			return ((s.sign > 0f) ? "D" : "G") + " flexion " + flexion.ToString("0") + " inclinaison " + inclinaison.ToString("0") + " main " + m.x.ToString("0.00") + ";" + m.y.ToString("0.00") + " coude " + c.x.ToString("0.00") + ";" + c.y.ToString("0.00") + " épaule " + e.ToString("F2") + " bras " + Vector3.Distance(s.shoulder.position, s.elbow.position).ToString("0.00") + "+" + Vector3.Distance(s.elbow.position, s.wrist.position).ToString("0.00");
		}

		/// <summary>Points tenus par les deux mains (repère monde), pour les vues de contrôle.</summary>
		public Vector3 HeldPoint(bool left)
		{
			return (item == null) ? transform.position : item.TransformPoint((left && gripKind == 4) ? gripPointL : gripPoint);
		}

		/// <summary>Oublie les doigts réglés, pour repartir de la prise de base avant un nouveau calcul.</summary>
		public void ForgetFingers()
		{
			poseR = null;
			poseL = null;
		}

		/// <summary>Referme les deux mains sur le vrai maillage de l'objet tenu. Seulement pour la planche de contrôle : le résultat est enregistré.</summary>
		public HandPoses.Entry FitFingers(string id)
		{
			if (item == null || gripKind == 0 || gripKind == 9)
			{
				return null;
			}
			HandPoses.Entry e = new HandPoses.Entry { id = id };
			bool gun = gripKind == 3 || gripKind == 4 || gripKind == 7;
			if (gripKind != 6)
			{
				e.right = HandGrip.Fit(grip.right, Triangles(grip.right.wrist.position), null, movePalm: gripKind != 8);
				if (gun)
				{
					for (int j = 0; j < 3; j++)
					{
						e.right.bend[j] = TriggerFinger[j];
					}
					e.right.lift = 18f;
					if (gripKind != 3)
					{
						// sur une crosse, le pouce passe par-dessus au lieu de rester tendu
						e.right.thumb = Mathf.Max(e.right.thumb, 0.42f);
					}
					// majeur et annulaire butent sur le pontet : ils passent derrière, repliés comme l'auriculaire
					for (int j = 0; j < 3; j++)
					{
						e.right.bend[6 + j] = Mathf.Max(e.right.bend[6 + j], e.right.bend[9 + j] * 1.1f);
						e.right.bend[3 + j] = Mathf.Max(e.right.bend[3 + j], e.right.bend[6 + j] * 0.94f);
					}
				}
				poseR = e.right;
			}
			if (gun || gripKind == 6)
			{
				List<Vector3> other = null;
				if (gripKind == 3)
				{
					// la main gauche se referme par-dessus la droite, déjà réglée
					other = new List<Vector3>();
					HandGrip.Curl(grip.right, KPistolR, 1f, poseR, 1f);
					HandGrip.Segments(grip.right, other);
				}
				e.hasLeft = true;
				e.left = HandGrip.Fit(grip.left, Triangles(grip.left.wrist.position), other, movePalm: gripKind != 3, palm: 0.006f);
				poseL = e.left;
			}
			return e;
		}

		// sommets et triangles d'un maillage, relus sur la carte graphique s'il n'est pas lisible par le programme
		private static bool Geometry(Mesh mesh, out Vector3[] v, out int[] tri)
		{
			v = null;
			tri = null;
			if (mesh.isReadable)
			{
				v = mesh.vertices;
				tri = mesh.triangles;
				return true;
			}
			VertexAttributeFormat fmt = mesh.GetVertexAttributeFormat(VertexAttribute.Position);
			if (fmt != VertexAttributeFormat.Float32 && fmt != VertexAttributeFormat.Float16)
			{
				return false;
			}
			int stream = mesh.GetVertexAttributeStream(VertexAttribute.Position);
			int start = mesh.GetVertexAttributeOffset(VertexAttribute.Position);
			using (GraphicsBuffer vb = mesh.GetVertexBuffer(stream))
			using (GraphicsBuffer ib = mesh.GetIndexBuffer())
			{
				byte[] raw = new byte[vb.count * vb.stride];
				vb.GetData(raw);
				v = new Vector3[mesh.vertexCount];
				for (int i = 0; i < v.Length; i++)
				{
					int o = i * vb.stride + start;
					v[i] = (fmt == VertexAttributeFormat.Float32) ? new Vector3(BitConverter.ToSingle(raw, o), BitConverter.ToSingle(raw, o + 4), BitConverter.ToSingle(raw, o + 8)) : new Vector3(Mathf.HalfToFloat(BitConverter.ToUInt16(raw, o)), Mathf.HalfToFloat(BitConverter.ToUInt16(raw, o + 2)), Mathf.HalfToFloat(BitConverter.ToUInt16(raw, o + 4)));
				}
				byte[] idx = new byte[ib.count * ib.stride];
				ib.GetData(idx);
				List<int> all = new List<int>();
				for (int s = 0; s < mesh.subMeshCount; s++)
				{
					SubMeshDescriptor d = mesh.GetSubMesh(s);
					for (int i = 0; d.topology == MeshTopology.Triangles && i < d.indexCount; i++)
					{
						int o = (d.indexStart + i) * ib.stride;
						all.Add(d.baseVertex + ((ib.stride == 2) ? BitConverter.ToUInt16(idx, o) : BitConverter.ToInt32(idx, o)));
					}
				}
				tri = all.ToArray();
			}
			return true;
		}

		// triangles de l'objet proches de la main (repère monde)
		private List<Vector3> Triangles(Vector3 near)
		{
			List<Vector3> t = new List<Vector3>();
			foreach (MeshFilter mf in item.GetComponentsInChildren<MeshFilter>())
			{
				Mesh mesh = mf.sharedMesh;
				MeshRenderer mr = mf.GetComponent<MeshRenderer>();
				if (mesh == null || mr == null || !mr.enabled || (nocked != null && mf.transform.IsChildOf(nocked.transform)) || !Geometry(mesh, out Vector3[] v, out int[] tri))
				{
					continue;
				}
				for (int i = 0; i < v.Length; i++)
				{
					v[i] = mf.transform.TransformPoint(v[i]);
				}
				for (int i = 0; i + 2 < tri.Length; i += 3)
				{
					if ((HandGrip.Closest(near, v[tri[i]], v[tri[i + 1]], v[tri[i + 2]]) - near).sqrMagnitude < 0.0484f)
					{
						t.Add(v[tri[i]]);
						t.Add(v[tri[i + 1]]);
						t.Add(v[tri[i + 2]]);
					}
				}
			}
			return t;
		}

		/// <summary>Profil de l'arme par tranches, sans la pièce mobile : largeur, bas et haut (mm) à chaque fraction de la longueur.</summary>
		public string Profile()
		{
			System.Text.StringBuilder sb = new System.Text.StringBuilder("profil");
			for (float f = 0.2f; f < 0.99f; f += 0.04f)
			{
				if (Section(f - 0.02f, f + 0.02f, out Vector2 lo, out Vector2 hi, part, exact: true))
				{
					sb.Append(" " + f.ToString("F2") + ":" + ((hi.x - lo.x) * 1000f).ToString("F0") + "/" + (lo.y * 1000f).ToString("F0") + "/" + (hi.y * 1000f).ToString("F0"));
				}
			}
			return sb.ToString();
		}

		private int ChooseGrip(string id, ItemDef def)
		{
			if (!realArms || grip == null || !grip.right.ok || def == null || item == null || !hasBounds || armsRoot == null)
			{
				return 0;
			}
			Vector3 sz = itemBounds.size;
			Vector3 c = itemBounds.center;
			if (def.kind == ItemKind.Gun)
			{
				if (!grip.left.ok)
				{
					return 0;
				}
				if (id == "arc")
				{
					bow = item.GetComponentInChildren<BowModel>();
					gripPoint = BowModel.HandPoint;
					gripRadius = 0.0195f;
					return (bow != null) ? 6 : 0;
				}
				if (id == "arbalete")
				{
					cross = item.GetComponentInChildren<CrossbowModel>();
					gripPoint = Vector3.zero;
					gripPointL = CrossbowShape.Fore - CrossbowShape.Grip;
					gripRadius = 0.017f;
					armed = ArrowReady ? 1f : 0f;
					return (cross != null) ? 7 : 0;
				}
				plan = GunReload.For(id);
				if (!Handgun(id))
				{
					float at = (plan != null) ? plan.left : 0.45f;
					// arme longue : main droite à la poignée (30 % de la longueur depuis la crosse), juste sous la
					// ligne du dessus ; main gauche sous le garde-main (45 %)
					gripPoint = new Vector3(c.x, c.y - sz.y * 0.1f, itemBounds.min.z + sz.z * 0.3f);
					gripPointL = new Vector3(c.x, itemBounds.max.y - 0.03f, itemBounds.min.z + sz.z * at);
					if (Section(0.27f, 0.33f, out Vector2 lo, out Vector2 hi))
					{
						gripPoint.x = (lo.x + hi.x) * 0.5f;
						gripPoint.y = hi.y - Mathf.Clamp((hi.y - lo.y) * 0.45f, 0.02f, 0.05f);
					}
					if (plan != null)
					{
						// vraie poignée de chaque arme : la section mesurée prenait la lunette ou le boîtier pour la crosse
						gripPoint.y = itemBounds.min.y + plan.grip.y * sz.z;
						gripPoint.z = itemBounds.min.z + plan.grip.x * sz.z;
						gripPoint.x = c.x + plan.gripX;
					}
					gripRadius = (plan != null) ? plan.gripRadius : 0.017f;
					SplitPart();
					// le chargeur détaché ne compte pas dans la section : la main se calait dessous au lieu du garde-main
					Transform mag = (plan != null && plan.part == GunReload.Part.Magazine) ? part : null;
					if (Section(at - 0.03f, at + 0.03f, out Vector2 lo2, out Vector2 hi2, mag, exact: true))
					{
						// la paume soutient le dessous du garde-main
						gripPointL.x = (lo2.x + hi2.x) * 0.5f;
						gripRadiusL = Mathf.Clamp((hi2.x - lo2.x) * 0.5f, 0.018f, 0.032f);
						gripPointL.y = lo2.y + gripRadiusL;
						foreSize = hi2 - lo2;
					}
					return 4;
				}
				// crosse : bas de la poignée (18 % de la hauteur), 2,5 cm devant l'arrière
				gripPoint = new Vector3(c.x, itemBounds.min.y + sz.y * 0.18f, itemBounds.min.z + 0.025f);
				gripRadius = 0.016f;
				SplitPart();
				return 3;
			}
			if (def.kind == ItemKind.BuildPlan || def.kind == ItemKind.Wear || def.kind == ItemKind.Deployable)
			{
				return 0;
			}
			if (id == "carburant" && sz.y > 0.4f)
			{
				// l'origine du modèle est la poignée
				gripPoint = Vector3.zero;
				gripRadius = 0.012f;
				return 8;
			}
			if (id == "batterie")
			{
				// portée par sa poignée, au milieu du couvercle
				gripPoint = new Vector3(c.x + 0.03f, itemBounds.max.y - 0.01f, c.z);
				gripRadius = 0.012f;
				return 8;
			}
			float a = Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z));
			float cmin = Mathf.Min(sz.x, Mathf.Min(sz.y, sz.z));
			float b = sz.x + sz.y + sz.z - a - cmin;
			if ((id == "seringue" || id == "grenade") && sz.z >= a * 0.95f)
			{
				// auto-injecteur, grenade : serrés dans le poing
				gripPoint = c;
				gripRadius = Mathf.Clamp(b * 0.5f, 0.01f, 0.03f);
				return 1;
			}
			if (id != "bandage" && a < 0.17f && (cmin < 0.03f || b < 0.07f || id == "serrure_code"))
			{
				// carte, cartouches, fusible, barre… : posé dans la main ouverte et tenu par le pouce, face vers l'œil
				PalmFrame(out Vector3 f, out Vector3 back);
				Vector3 along = (sz.z >= a) ? Vector3.forward : ((sz.y >= a) ? Vector3.up : Vector3.right);
				Vector3 face = (sz.y <= cmin) ? Vector3.up : ((sz.z <= cmin) ? Vector3.back : Vector3.left);
				if (id == "serrure_code")
				{
					// le clavier est sur l'autre face
					face = -face;
				}
				palmRot = Quaternion.LookRotation(f, -back) * Quaternion.Inverse(Quaternion.LookRotation(along, face));
				gripPoint = c + Quaternion.Inverse(palmRot) * (f * (0.02f - a * 0.5f) + back * ((id == "balles" ? 0.062f : 0.019f) + cmin * 0.5f) /* boîte creuse : posée sur le bout des doigts, sinon ils en traversent le fond */);
				gripRadius = 0.016f;
				return 9;
			}
			if (cmin < 0.012f)
			{
				// feuille, carte : la paume ne se referme pas dessus
				return 0;
			}
			bool alongZ = sz.z >= a * 0.95f;
			if (alongZ && (HeldModels.HasEdge(id) || a > 0.3f))
			{
				// manche : l'origine de l'objet est déjà le point de prise (HeldModels.Align)
				gripPoint = new Vector3(0f, 0f, 0.012f);
				gripRadius = 0.016f;
				if (HandleSection(out Vector2 sc, out float half))
				{
					gripPoint.x = sc.x;
					gripPoint.y = sc.y;
					gripRadius = Mathf.Clamp(half, 0.012f, 0.03f);
				}
				if (Mouvements.Famille(id) == "lourd" && sz.z > 0.6f && Mouvements.Prets)
				{
					gripPointL = new Vector3(gripPoint.x, gripPoint.y, itemBounds.min.z + 0.055f);
					gripPoint.z = Mathf.Max(gripPoint.z, gripPointL.z + 0.2f);
				}
				return 1;
			}
			if (alongZ && a > 1.8f * b)
			{
				gripPoint = c;
				gripRadius = Mathf.Clamp((b + cmin) * 0.25f, 0.012f, 0.045f);
				return 2;
			}
			gripPoint = c;
			// demi-épaisseur vue par la paume : un paquet large repose sur la main ouverte au lieu d'être traversé
			Vector3 palm = Quaternion.Inverse(RotRound) * new Vector3(0f, 0.6f, 0.8f);
			gripRadius = Mathf.Clamp((Mathf.Abs(palm.x) * sz.x + Mathf.Abs(palm.y) * sz.y + Mathf.Abs(palm.z) * sz.z) * 0.5f, 0.02f, 0.15f);
			gripRadius = Mathf.Max(0.02f, Mathf.Lerp(Mathf.Min(gripRadius, b * 0.5f), gripRadius, Mathf.InverseLerp(0.05f, 0.09f, gripRadius)));
			if (id == "conserve" && sz.y > 0.13f)
			{
				// la main entoure la boîte, pas le couvercle relevé
				gripPoint = new Vector3(c.x, itemBounds.min.y + 0.05f, itemBounds.max.z - 0.039f);
				gripRadius = 0.039f;
			}
			return 5;
		}

		// déplacement de la main animée par rapport à sa pose de repos (sortie, marche, course, rechargement),
		// dans le repère du bras : l'objet le suit pour garder la vie de l'animation
		private Vector3 AnimOffset(Vector3 reference)
		{
			HandGrip.Side r = grip.right;
			if (r.shoulder != null && Mathf.Abs(Quaternion.Dot(r.shoulder.localRotation, lastShoulderOut)) > 0.9999995f)
			{
				// l'animation n'a pas réécrit le bras depuis la dernière prise : on ne relit pas notre propre sortie
				return lastAnimOff;
			}
			Vector3 d = Vector3.ClampMagnitude(armsRoot.InverseTransformPoint(handBone.position) - reference, 0.35f) * 0.7f;
			lastAnimOff = rig.InverseTransformVector(armsRoot.TransformVector(d));
			return lastAnimOff;
		}

		private void PlaceGripItem(Vector3 kick)
		{
			float w = gripW * gripW * (3f - 2f * gripW);
			armsRoot.localPosition = armsRootBase + Ess("sh", GripShoulder) * w;
			if (gripKind == 6)
			{
				PlaceBow(kick);
				return;
			}
			if (gripKind == 3 || gripKind == 4 || gripKind == 7)
			{
				bool longGun = gripKind != 3;
				float aimS = aimT * aimT * (3f - 2f * aimT);
				GunReload.Hand sway = (plan != null) ? plan.Sway(BowReload()) : default;
				aimS *= 1f - sway.tilt;
				Vector3 off = AnimOffset(refGun) * ((1f - aimS) * (1f - 0.75f * sway.tilt));
				float k = 1f - aimS;
				Quaternion toe = longGun ? Quaternion.Euler(Ess("rt", new Vector3(-3f, -4f, -8f)) * k) : Quaternion.Euler(Ess("gt", new Vector3(-2f, -7f, -5f)) * k);
				item.rotation = Quaternion.Slerp(rig.rotation, base.transform.rotation, aimS) * toe * Quaternion.Euler((0f - kickT) * (longGun ? 20f : 40f), 0f, 0f);
				Vector3 hipAt = longGun ? ((gripKind == 7) ? Ess("cg", GripCross) : Ess("rg", GripRifle)) : Ess("gg", GripPistol);
				if (gripKind == 7)
				{
					// rechargement : l'arbalète se baisse et se tourne vers la main gauche qui tend la corde
					float p = BowReload();
					float t = Smooth01(0f, 0.12f, p) * (1f - Smooth01(0.86f, 1f, p));
					item.rotation *= Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(14f, -28f, -20f), t);
					hipAt += new Vector3(0f, -0.01f, -0.04f) * t;
				}
				if (plan != null)
				{
					// l'arme se lève et montre son puits de chargeur ou sa culasse ; petite secousse quand la pièce s'enclenche
					item.rotation *= Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(plan.tilt), sway.tilt) * Quaternion.Euler(-1.5f * sway.jolt, 0f, 0f);
					// arme longue : elle s'éloigne un peu de l'œil, sinon le gant droit bouche le bas de l'image
					hipAt += (plan.lift + (longGun ? new Vector3(0f, 0.01f, 0.09f) : new Vector3(0f, 0f, -0.1f))) * sway.tilt + new Vector3(0f, 0.006f * sway.jolt, (longGun ? -0.45f : 0f) * plan.aimBack);
				}
				Vector3 rest = rig.TransformPoint(hipAt + off) - item.rotation * gripPoint;
				item.position = rest;
				if (aimT > 0f)
				{
					// en visée, l'arme de poing reste à bout de bras (20 cm devant l'épaulé) pour que les mains
					// l'atteignent ; l'arme longue a la crosse à l'épaule, 2 cm derrière l'œil
					// arme longue : la poignée reste au moins 15 cm sous l'œil (13 pour l'arbalète), sinon l'avant-bras droit passe devant
					float ay = longGun ? Mathf.Min(0f - gunTop - 0.012f, ((plan != null) ? -0.15f : -0.13f) - gripPoint.y) : (0f - gunTop - 0.012f);
					Vector3 b = base.transform.TransformPoint(new Vector3(0f, ay, gunBack + (longGun ? (-0.02f - ((plan != null) ? plan.aimBack : 0f)) : 0.2f)) + kick * 0.5f);
					item.position = Vector3.Lerp(rest, b, aimS);
				}
				return;
			}
			Vector3 o = AnimOffset(refIdle);
			Quaternion rot;
			Vector3 at;
			if (gripKind == 5)
			{
				rot = Quaternion.Euler(Ess("pr", RotRound.eulerAngles));
				at = Ess("pg", GripRound);
			}
			else if (gripKind == 8)
			{
				// bras le long du corps, l'objet pend sous la main et balance un peu avec la marche
				rot = Quaternion.Euler(4f, -10f, 3f);
				at = Ess("dg", GripHang);
			}
			else if (gripKind == 9)
			{
				rot = palmRot;
				at = Ess("mg", GripPalm);
			}
			else
			{
				Vector3 ax = AxeManche.normalized;
				rot = Quaternion.LookRotation(ax, Vector3.ProjectOnPlane(Ess("hr", new Vector3(-0.45f, 0f, 1f)), ax).normalized);
				at = DeuxMains ? Ess("tg", DeuxPrise) : Ess("hg", LongManche ? LongHandle : GripHandle);
			}
			reposAt = at;
			reposRot = rot;
			item.localRotation = rot;
			item.localPosition = at + o - rot * gripPoint;
		}

		private float PoingsW => (item == null && Mouvements.Prets && acte != null && acte.StartsWith("poing_")) ? Smooth01(0f, 0.14f, acteP) * (1f - Smooth01(0.72f, 1f, acteP)) : 0f;

		private float swimT;

		private static readonly Vector3 SwimShoulder = new Vector3(0f, -0.13f, -0.06f);

		private static readonly float[] KSwim = new float[5] { 0.25f, 0.1f, 0.07f, 0.1f, 0.16f };

		// une étape du geste : instant, place de la paume, direction des doigts, dos de la main (main droite, repère des yeux)
		private struct SwimKey
		{
			public float t;

			public Vector3 at;

			public Vector3 fingers;

			public Vector3 back;

			public SwimKey(float t, Vector3 at, Vector3 fingers, Vector3 back)
			{
				this.t = t;
				this.at = at;
				this.fingers = fingers;
				this.back = back;
			}
		}

		// brasse : bras tendus devant, tirage vers l'extérieur, mains ramenées sous le menton, puis on les relance
		private static readonly SwimKey[] Breast = new SwimKey[6]
		{
			new SwimKey(0f, new Vector3(0.07f, -0.17f, 0.6f), new Vector3(-0.08f, 0.02f, 1f), new Vector3(0.25f, 1f, 0f)),
			new SwimKey(0.14f, new Vector3(0.13f, -0.17f, 0.59f), new Vector3(0.2f, 0f, 1f), new Vector3(-0.35f, 0.9f, 0.1f)),
			new SwimKey(0.34f, new Vector3(0.38f, -0.2f, 0.44f), new Vector3(0.45f, -0.25f, 0.9f), new Vector3(-0.2f, 0.65f, 0.7f)),
			new SwimKey(0.52f, new Vector3(0.29f, -0.31f, 0.29f), new Vector3(-0.35f, -0.4f, 0.85f), new Vector3(0.45f, 0.3f, 0.8f)),
			new SwimKey(0.68f, new Vector3(0.08f, -0.27f, 0.3f), new Vector3(-0.15f, 0.2f, 1f), new Vector3(0.85f, 0.5f, 0f)),
			new SwimKey(1f, new Vector3(0.07f, -0.17f, 0.6f), new Vector3(-0.08f, 0.02f, 1f), new Vector3(0.25f, 1f, 0f))
		};

		// crawl : la main entre devant, passe sous le corps, ressort au coude et revient au-dessus de l'eau
		private static readonly SwimKey[] Crawl = new SwimKey[6]
		{
			new SwimKey(0f, new Vector3(0.13f, -0.1f, 0.62f), new Vector3(0f, -0.2f, 1f), new Vector3(0.1f, 1f, 0.15f)),
			new SwimKey(0.2f, new Vector3(0.12f, -0.27f, 0.55f), new Vector3(0f, -0.75f, 0.7f), new Vector3(0.1f, 0.6f, 0.8f)),
			new SwimKey(0.42f, new Vector3(0.13f, -0.47f, 0.24f), new Vector3(-0.1f, -1f, 0.1f), new Vector3(0.1f, 0.1f, 1f)),
			new SwimKey(0.6f, new Vector3(0.25f, -0.42f, 0f), new Vector3(0f, -0.9f, -0.4f), new Vector3(0.4f, -0.2f, 0.9f)),
			new SwimKey(0.8f, new Vector3(0.36f, -0.08f, 0.26f), new Vector3(-0.2f, -0.45f, 0.85f), new Vector3(0.45f, 0.85f, 0.2f)),
			new SwimKey(1f, new Vector3(0.13f, -0.1f, 0.62f), new Vector3(0f, -0.2f, 1f), new Vector3(0.1f, 1f, 0.15f))
		};

		private static SwimKey At(SwimKey[] k, float t)
		{
			t = Mathf.Repeat(t, 1f);
			int i = 0;
			while (i < k.Length - 2 && t > k[i + 1].t)
			{
				i++;
			}
			float u = Mathf.InverseLerp(k[i].t, k[i + 1].t, t);
			u = u * u * (3f - 2f * u);
			return new SwimKey(t, Vector3.Lerp(k[i].at, k[i + 1].at, u), Vector3.Slerp(k[i].fingers.normalized, k[i + 1].fingers.normalized, u), Vector3.Slerp(k[i].back.normalized, k[i + 1].back.normalized, u));
		}

		private static SwimKey Mix(SwimKey a, SwimKey b, float w)
		{
			return new SwimKey(a.t, Vector3.Lerp(a.at, b.at, w), Vector3.Slerp(a.fingers.normalized, b.fingers.normalized, w), Vector3.Slerp(a.back.normalized, b.back.normalized, w));
		}

		private void SwimArm(HandGrip.Side s, Swimmer swim, float shift, float w)
		{
			// sur place : les mains godillent à plat sous la surface
			float q = swim.phase * Mathf.PI * 2f + shift * 0.6f;
			SwimKey still = new SwimKey(0f, new Vector3(0.27f + 0.08f * Mathf.Sin(q), -0.3f + 0.015f * Mathf.Cos(q * 2f), 0.4f), new Vector3(-0.15f + 0.3f * Mathf.Cos(q), -0.05f, 1f), new Vector3(0.3f * Mathf.Cos(q), 1f, 0.1f));
			SwimKey k = Mix(still, Mix(At(Breast, swim.phase), At(Crawl, swim.phase + shift), swim.crawl), swim.power);
			float side = s.sign;
			Vector3 at = new Vector3(k.at.x * side, k.at.y, k.at.z) + GripEye;
			Vector3 f = new Vector3(k.fingers.x * side, k.fingers.y, k.fingers.z).normalized;
			Vector3 back = Vector3.ProjectOnPlane(new Vector3(k.back.x * side, k.back.y, k.back.z), f).normalized;
			HandGrip.Curl(s, KSwim, w);
			// coude vers l'extérieur ; en crawl il passe au-dessus de l'eau pendant le retour du bras
			float high = swim.crawl * swim.power * Mathf.Clamp01(Mathf.Sin((Mathf.Repeat(swim.phase + shift, 1f) - 0.55f) * Mathf.PI / 0.45f)) * ((Mathf.Repeat(swim.phase + shift, 1f) > 0.55f) ? 1f : 0f);
			Vector3 pole = new Vector3(0.9f * side, Mathf.Lerp(-0.45f, 0.6f, high), -0.2f);
			HandGrip.Hold(s, rig.TransformPoint(at), rig.TransformDirection(Vector3.Cross(f, back) * side), rig.TransformDirection(back), 0.015f, w, rig.TransformDirection(pole), 1f);
		}

		// captures de contrôle : fige le rechargement de l'arc à cet avancement (0 à 1) ; négatif = normal
		public static float TestReload = -1f;

		private bool BowReloading => TestReload >= 0f || Time.time < reloadUntil;

		// avancement du rechargement de l'arc : 0 au départ, 1 à la fin (ou hors rechargement)
		private float BowReload()
		{
			if (TestReload >= 0f)
			{
				return TestReload;
			}
			return (Time.time < reloadUntil) ? Mathf.Clamp01(1f - (reloadUntil - Time.time) / Mathf.Max(0.05f, reloadDur)) : 1f;
		}

		private static float Smooth01(float a, float b, float x)
		{
			float t = Mathf.Clamp01((x - a) / (b - a));
			return t * t * (3f - 2f * t);
		}

		private void PlaceBow(Vector3 kick)
		{
			float dt = Time.deltaTime;
			float aimS = aimT * aimT * (3f - 2f * aimT);
			bool reloading = BowReloading;
			leftW = Mathf.MoveTowards(leftW, reloading ? 0f : 1f, dt * 5f);
			// la main animée ne donne qu'un léger mouvement (marche, course) : la pose vient de l'archer
			Vector3 off = AnimOffset(refGun) * ((1f - aimS) * Mathf.Lerp(0.2f, 0.6f, leftW));
			Quaternion tilt = Quaternion.Euler(5f * (1f - leftW), 0f, -10f * (1f - leftW));
			item.rotation = Quaternion.Slerp(rig.rotation * RotBowHip * tilt, base.transform.rotation * RotBowAim, aimS) * Quaternion.Euler(kickT * -25f, 0f, 0f);
			Vector3 hip = rig.TransformPoint(GripBowHip + off);
			Vector3 aim = base.transform.TransformPoint(GripBowAim - GripEye + kick * 0.3f);
			item.position = Vector3.Lerp(hip, aim, aimS) - item.rotation * gripPoint;
			// la corde se tend en visée quand une flèche est encochée, et repart d'un coup au tir
			releaseT = Mathf.Max(0f, releaseT - dt);
			bool pull = Aiming && ArrowReady && !reloading && releaseT <= 0f;
			drawT = pull ? Mathf.MoveTowards(drawT, 1f, dt * 2.6f) : Mathf.MoveTowards(drawT, 0f, dt * ((releaseT > 0f) ? 30f : 3.5f));
			float since = BowRelease - releaseT;
			float vib = (releaseT > 0f) ? (releasePower * 0.013f * Mathf.Exp(since * -11f) * Mathf.Sin(since * 150f)) : 0f;
			bow.Pose(0.008f + BowDraw * drawT * drawT * (3f - 2f * drawT), vib);
		}

		private void ShowArrow(string id)
		{
			if (id != nockedId || (id != null && nocked == null))
			{
				if (nocked != null)
				{
					UnityEngine.Object.Destroy(nocked);
				}
				nocked = null;
				nockedId = id;
				if (id != null)
				{
					nocked = ArrowModel.Create(id, (bow != null) ? bow.transform : cross.transform);
					nocked.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
				}
			}
		}

		private void GripBow(HandGrip.Side r, float w)
		{
			float aimS = aimT * aimT * (3f - 2f * aimT);
			HandGrip.Side l = grip.left;
			// archer de profil : épaule gauche en avant, droite en retrait et plus basse (hors champ)
			HandGrip.Shift(l, rig.TransformVector(Vector3.Lerp(new Vector3(-0.05f, 0f, 0f), new Vector3(-0.1f, -0.05f, 0.13f), aimS) * w));
			HandGrip.Shift(r, rig.TransformVector(Vector3.Lerp(new Vector3(0.03f, -0.05f, 0f), new Vector3(0.1f, -0.2f, -0.08f), aimS) * w));
			Transform b = bow.transform;
			Vector3 up = b.TransformDirection(Vector3.up);
			HandGrip.Curl(l, KBowL, w, poseL, 1f);
			HandGrip.Hold(l, item.TransformPoint(gripPoint), up, b.TransformDirection(new Vector3(-1f, 0f, -0.2f)), gripRadius + Palm(poseL), w, rig.TransformDirection(new Vector3(-0.7f, -0.7f, 0f)), aimS);
			// main droite : crochet sur la corde ; elle s'ouvre et recule au tir, puis va chercher une flèche en bas à droite
			float p = BowReload();
			float fetch = Smooth01(0f, 0.36f, p) * (1f - Smooth01(0.44f, 0.94f, p));
			float open = (releaseT > 0f) ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((BowRelease - releaseT) / BowRelease)) : 0f;
			Vector3 hook = b.TransformPoint(bow.Nock + BowString + new Vector3(0.03f, 0f, -0.06f) * open);
			Vector3 hand = Vector3.Lerp(hook, rig.TransformPoint(new Vector3(0.26f, -0.42f, 0.08f)), fetch);
			Vector3 ax = Vector3.Slerp(up, rig.TransformDirection(new Vector3(-0.3f, 0.5f, 0.8f).normalized), fetch * 0.8f);
			Vector3 back = Vector3.Slerp(b.TransformDirection(new Vector3(1f, 0f, 0.1f)), rig.TransformDirection(new Vector3(0.9f, 0.4f, 0f)), fetch * 0.8f);
			float loosen = Mathf.Max(open * 0.75f, 0.25f * fetch * (1f - Smooth01(0.36f, 0.44f, p)));
			for (int i = 0; i < 5; i++)
			{
				kBuf[i] = KBowHook[i] * (1f - loosen);
			}
			HandGrip.Curl(r, kBuf, w, BowHook, 1f, loosen);
			HandGrip.HoldAt(r, HandGrip.Hook(r), hand, ax, back, w, rig.TransformDirection(Vector3.Lerp(new Vector3(1f, -0.6f, 0f), new Vector3(1f, 0.4f, 0f), aimS)), 1f);
			// flèche : encochée, ou portée par la main droite pendant qu'elle remonte vers la corde
			bool reloading = BowReloading;
			ShowArrow((ArrowId != null && (reloading ? (p > 0.4f) : ArrowReady)) ? ArrowId : null);
			if (nocked != null)
			{
				Vector3 nock = bow.Nock + new Vector3(0f, BowModel.NockUp, 0.001f);
				Quaternion set = Quaternion.LookRotation(BowModel.Rest - nock, Vector3.up);
				nocked.transform.localPosition = nock;
				nocked.transform.localRotation = set;
				if (fetch > 0f)
				{
					nocked.transform.position += hand - hook;
					nocked.transform.rotation = Quaternion.Slerp(nocked.transform.rotation, rig.rotation * Quaternion.Euler(-38f, -28f, 0f), fetch);
				}
			}
		}

		private void ApplyGrip(float dt)
		{
			float w = gripW * gripW * (3f - 2f * gripW);
			if (w <= 0f)
			{
				return;
			}
			FingerLife(dt);
			HandGrip.Side r = grip.right;
			if (gripKind == 6)
			{
				GripBow(r, w);
			}
			else if (gripKind == 7)
			{
				GripCrossbow(r, w);
			}
			else if (gripKind == 3)
			{
				Vector3 g = item.TransformPoint(gripPoint);
				Vector3 ax = item.TransformDirection(new Vector3(0f, 0.96f, 0.28f));
				HandGrip.Curl(r, KPistolR, w, poseR, 1f);
				Epauler(r, rig.TransformVector(Ess("gs", new Vector3(0.03f, -0.12f, 0.05f)) * w));
				HandGrip.Hold(r, g, ax, item.TransformDirection(Vector3.right), 0.016f + Palm(poseR), w, rig.TransformDirection(Ess("rp", new Vector3(0.6f, -0.8f, 0f))), Ess("rw", 1f));
				if (plan != null)
				{
					GripLeft(w, longGun: false);
				}
				else
				{
				// main gauche : enveloppe la droite, lâche l'arme pendant le rechargement
				leftW = Mathf.MoveTowards(leftW, (Time.time < reloadUntil) ? 0f : 1f, dt * 6f);
				float wl = w * leftW * leftW * (3f - 2f * leftW);
				HandGrip.Curl(grip.left, KPistolL, wl);
				HandGrip.Hold(grip.left, item.TransformPoint(gripPoint + new Vector3(-0.03f, -0.02f, 0.005f)), ax, item.TransformDirection(new Vector3(-1f, -0.6f, 0f)), 0.03f, wl);
				}
			}
			else if (gripKind == 4)
			{
				// épaulé : les deux coudes vers le bas, sinon l'avant-bras droit barre la ligne de visée ; sur une crosse droite,
				// le poignet se redresse
				float aimS = aimT * aimT * (3f - 2f * aimT);
				Vector3 stock = (plan != null) ? plan.gripAxis : new Vector3(0f, 0.9f, 0.43f);
				if (plan != null && stock.z > 0.5f)
				{
					stock = Vector3.Lerp(stock, new Vector3(0f, 0.95f, 0.3f), aimS);
				}
				HandGrip.Curl(r, KRifleR, w, poseR, 1f);
				// à la hanche, l'épaule recule et le coude s'écarte : l'avant-bras arrive de l'arrière, sans casser le poignet
				Epauler(r, rig.TransformVector(Vector3.Lerp(Ess("rs", RightShift), new Vector3(0.02f, -0.08f, 0f), aimS) * w));
				HandGrip.Hold(r, item.TransformPoint(gripPoint), item.TransformDirection(stock.normalized), item.TransformDirection(Vector3.right), gripRadius + Palm(poseR), w, rig.TransformDirection(Vector3.Slerp(Ess("rp", RightPole), new Vector3(0.4f, -1f, -0.1f), aimS)), 1f);
				if (plan != null)
				{
					GripLeft(w, longGun: true);
				}
				else
				{
				leftW = Mathf.MoveTowards(leftW, (Time.time < reloadUntil) ? 0f : 1f, dt * 6f);
				float wl = w * leftW * leftW * (3f - 2f * leftW);
				HandGrip.Curl(grip.left, KRifleL, wl);
				HandGrip.Hold(grip.left, item.TransformPoint(gripPointL), item.TransformDirection(Vector3.forward), item.TransformDirection(new Vector3(-0.6f, -0.8f, 0f)), 0.03f, wl, rig.TransformDirection(new Vector3(-0.4f, -0.9f, 0f)), aimS);
				}
			}
			else if (gripKind == 5)
			{
				// objet rond dans la paume, doigts refermés dessus : plus il est petit, plus ils se ferment
				float e = 0.3f + Mathf.Clamp((0.05f - gripRadius) * ((gripRadius < 0.05f) ? 8f : 4f), -0.1f, 0.24f);
				float flat = Mathf.InverseLerp(0.05f, 0.085f, gripRadius);
				kBuf[0] = Mathf.Lerp(0.35f + e, 0.1f, flat);
				kBuf[1] = Mathf.Lerp(0.45f + e, 0.14f, flat);
				kBuf[2] = Mathf.Lerp(0.45f + e, 0.12f, flat);
				kBuf[3] = Mathf.Lerp(0.5f + e, 0.14f, flat);
				kBuf[4] = Mathf.Lerp(0.55f + e, 0.2f, flat);
				for (int i = 0; i < 5; i++)
				{
					kBuf[i] = Mathf.Clamp01(kBuf[i] + Ess("pk", 0f));
				}
				poseR = EssDoigts(poseR);
				HandGrip.Curl(r, kBuf, w, poseR, 1f);
				Epauler(r, Vector3.zero);
				HandGrip.Hold(r, item.TransformPoint(gripPoint), geste * rig.TransformDirection(Ess("pa", RoundAxis).normalized), geste * rig.TransformDirection(Ess("pb", RoundBack)), gripRadius + Palm(poseR), w, rig.TransformDirection(Ess("pp", new Vector3(0.6f, -0.8f, 0f))), Ess("pw", 0f));
				Recaler(r, gripRadius + Palm(poseR), w);
			}
			else if (gripKind == 9)
			{
				PalmFrame(out Vector3 f, out Vector3 back);
				Quaternion un = Quaternion.Inverse(palmRot);
				HandGrip.Curl(r, KPalm, w);
				Epauler(r, Vector3.zero);
				HandGrip.Hold(r, item.TransformPoint(gripPoint), item.TransformDirection(un * Vector3.Cross(f, back)), item.TransformDirection(un * back), gripRadius, w, rig.TransformDirection(new Vector3(0.8f, -0.7f, -0.2f)), 1f);
			}
			else if (gripKind == 8)
			{
				for (int i = 0; i < 5; i++)
				{
					kBuf[i] = 0.95f;
				}
				HandGrip.Curl(r, kBuf, w, poseR, 1f);
				HandGrip.Hold(r, item.TransformPoint(gripPoint), item.TransformDirection(Vector3.forward), item.TransformDirection(new Vector3(0.35f, 0.94f, 0f)), gripRadius + Palm(poseR), w, rig.TransformDirection(new Vector3(0.8f, -0.6f, -0.3f)), 1f);
			}
			else
			{
				float kk = Mathf.Clamp(0.95f - (gripRadius - 0.016f) * 8f, 0.55f, 1f);
				for (int i = 0; i < 5; i++)
				{
					kBuf[i] = kk;
				}
				HandGrip.Curl(r, kBuf, w, poseR, 1f);
				Epauler(r, rig.TransformVector(Ess("hs", MancheEpaule) * w));
				HandGrip.Hold(r, item.TransformPoint(gripPoint), geste * rig.TransformDirection(AxeManche.normalized), geste * rig.TransformDirection(DeuxMains ? Ess("tb", DeuxDos) : Ess("hb", GripBack)), gripRadius + Palm(poseR), w, rig.TransformDirection(Ess("hp", MancheCoude)), Ess("hw", 1f));
				Recaler(r, gripRadius + Palm(poseR), w);
				if (DeuxMains)
				{
					// main gauche au bout du manche, pouce vers la tête de l'outil
					HandGrip.Side l = grip.left;
					for (int i = 0; i < 5; i++)
					{
						kBuf[i] = kk;
					}
					HandGrip.Curl(l, kBuf, w);
					HandGrip.Shift(l, rig.TransformVector(Ess("tl", new Vector3(0.06f, -0.16f, 0.1f)) * w + pose.epaule));
					HandGrip.Hold(l, item.TransformPoint(gripPointL), geste * rig.TransformDirection(AxeManche.normalized), geste * rig.TransformDirection(Ess("tc", new Vector3(-0.85f, 0.25f, -0.35f))), gripRadius + 0.012f, w, rig.TransformDirection(new Vector3(-0.5f, -1f, 0f)), 1f);
				}
			}
			MainGauche(w);
			if (r.shoulder != null)
			{
				lastShoulderOut = r.shoulder.localRotation;
			}
		}

		// ------------------------------------------------------------ mouvements animés dans Blender

		// captures de contrôle : fige ce mouvement à cet avancement
		public static string TestGeste;
		public static float TestInstant;

		private Mouvements.Pose pose = Mouvements.Pose.Repos;
		private Mouvements.Pose action = Mouvements.Pose.Repos;
		private Mouvements.Pose depart = Mouvements.Pose.Repos;
		private Quaternion geste = Quaternion.identity;
		private string acte;
		private float acteP;
		private Vector3 reposAt = new Vector3(0.14f, -0.18f, 0.42f);
		private Quaternion reposRot = Quaternion.identity;
		private float fondu = 1f;
		private float sortieT;
		private float sortieDur = 0.5f;
		private float reculT;
		private float reculDur = 0.3f;
		private float courseW;
		private float calme;
		private float voirT;
		private float voirDur;

		// outil lourd : la main droite glisse vers la tête, la gauche tient le bout du manche
		private static readonly Vector3 DeuxAxe = new Vector3(-0.28f, 0.72f, 0.5f);
		private static readonly Vector3 DeuxPrise = new Vector3(0.12f, -0.17f, 0.45f);
		private static readonly Vector3 DeuxDos = new Vector3(0.93f, 0.3f, -0.1f);
		private bool DeuxMains => gripKind == 1 && Mouvements.Prets && itemBounds.size.z > 0.6f && Mouvements.Famille(itemId) == "lourd";
		private Vector3 AxeManche => DeuxMains ? Ess("ta", DeuxAxe) : Ess("ha", LongManche ? LongAxis : GripAxis);

		// l'épaule suit le buste ; si la main part plus loin que le bras, le corps se penche au lieu de lâcher l'objet
		private void Epauler(HandGrip.Side s, Vector3 monde)
		{
			monde += rig.TransformVector(pose.epaule);
			HandGrip.Shift(s, monde);
			if (item == null || s.shoulder == null)
			{
				return;
			}
			float bras = Vector3.Distance(s.shoulder.position, s.elbow.position) + Vector3.Distance(s.elbow.position, s.wrist.position);
			Vector3 v = item.TransformPoint(gripPoint) - s.shoulder.position;
			float trop = v.magnitude - (bras + 0.03f);
			if (trop > 0f)
			{
				HandGrip.Shift(s, monde + v.normalized * trop);
			}
		}

		// bras tendu à fond : la main s'arrête avant la cible ; l'objet reste dans son creux au lieu de continuer sans elle
		private void Recaler(HandGrip.Side s, float rayon, float w)
		{
			if (w < 0.99f || item == null || !s.ok || acte == null)
			{
				return;
			}
			Vector3 creux = s.wrist.position + s.wrist.rotation * (s.center - s.back * (rayon - 0.015f));
			item.position += Vector3.ClampMagnitude(creux - item.TransformPoint(gripPoint), 0.15f);
		}

		// main gauche libre : bandage, piqûre, lancer, bousculade
		private void MainGauche(float w)
		{
			if (pose.gauche <= 0f || DeuxMains && acte != "bousculade")
			{
				return;
			}
			HandGrip.Side l = grip.left;
			bool arme = gripKind == 3 || gripKind == 4 || gripKind == 7 || DeuxMains;
			float k = arme ? Smooth01(0f, 0.16f, acteP) * (1f - Smooth01(0.72f, 1f, acteP)) : 1f;
			if (k <= 0f || gripKind == 6)
			{
				return;
			}
			Vector3 f = pose.gRot * Vector3.forward;
			Vector3 back = pose.gRot * Vector3.up;
			for (int i = 0; i < 5; i++)
			{
				kBuf[i] = pose.poing;
			}
			HandGrip.Curl(l, kBuf, w * k);
			HandGrip.Shift(l, rig.TransformVector(new Vector3(0f, -0.12f, 0.02f) - pose.epaule * 0.5f) * k);
			HandGrip.Hold(l, rig.TransformPoint(pose.gPos + GripEye), rig.TransformDirection(-Vector3.Cross(f, back)), rig.TransformDirection(back), 0.015f, w * k, rig.TransformDirection(new Vector3(-0.8f, -0.7f, -0.1f)), 1f);
		}

		// poings nus : les deux mains en garde, puis le direct
		private void Poings(float w)
		{
			HandGrip.Side r = grip.right;
			for (int i = 0; i < 5; i++)
			{
				kBuf[i] = 1f;
			}
			HandGrip.Curl(r, kBuf, w);
			HandGrip.Shift(r, rig.TransformVector(pose.epaule) * w);
			HandGrip.Hold(r, rig.TransformPoint(new Vector3(0.13f, -0.2f, 0.32f) + pose.main + GripEye), rig.TransformDirection(pose.rot * Vector3.Cross(new Vector3(-0.15f, 0.45f, 0.88f).normalized, new Vector3(0.8f, 0.55f, -0.15f).normalized)), rig.TransformDirection(pose.rot * new Vector3(0.8f, 0.55f, -0.15f)), 0.015f, w, rig.TransformDirection(new Vector3(0.8f, -0.7f, -0.1f)), 1f);
			for (int i = 0; i < 5; i++)
			{
				kBuf[i] = pose.poing;
			}
			Vector3 f = pose.gRot * Vector3.forward;
			Vector3 back = pose.gRot * Vector3.up;
			HandGrip.Curl(grip.left, kBuf, w);
			HandGrip.Shift(grip.left, rig.TransformVector(pose.epaule * -1f) * w);
			HandGrip.Hold(grip.left, rig.TransformPoint(pose.gPos + GripEye), rig.TransformDirection(-Vector3.Cross(f, back)), rig.TransformDirection(back), 0.015f, w, rig.TransformDirection(new Vector3(-0.8f, -0.7f, -0.1f)), 1f);
		}

		private string Genre()
		{
			return gripKind == 3 ? "poing" : (gripKind == 4 || gripKind == 7) ? "longue" : (gripKind == 1 || gripKind == 2) ? "outil" : "objet";
		}

		// quel mouvement joue-t-on, et où en est-il ?
		private string Choisir(out float p)
		{
			p = 0f;
			if (TestGeste != null)
			{
				p = TestInstant;
				return TestGeste;
			}
			if (gestT > 0f)
			{
				p = 1f - gestT / gestDur;
				return gest == Gest.Eat ? "manger" : gest == Gest.Drink ? "boire" : gest == Gest.Bandage ? "bandage" : gest == Gest.Inject ? "piqure" : "lancer";
			}
			if (shoveT > 0f)
			{
				p = 1f - shoveT / shoveDur;
				return "bousculade";
			}
			if (!gunPose && item != null && chargeK >= 0f)
			{
				p = Ease(Mathf.Clamp01(chargeK * 3f + 0.12f));
				return Mouvements.Famille(itemId) + "_charge";
			}
			if (!gunPose && swingT > 0f)
			{
				p = 1f - swingT / swingDur;
				if (item == null)
				{
					return (swingDir == 1) ? "poing_gauche" : "poing_droit";
				}
				return Mouvements.Famille(itemId) + ((swingHeavy || swingDir == 2) ? "_haut" : (swingDir == 1) ? "_gauche" : "_droite");
			}
			if (useT > 0f)
			{
				p = 1f - Mathf.Clamp01(useT / useDur);
				return "utiliser";
			}
			if (gunPose && plan != null && BowReloading)
			{
				p = BowReload();
				return plan.part == GunReload.Part.Hinge ? "rech_bascule" : plan.part == GunReload.Part.Cylinder ? "rech_barillet" : plan.feed == GunReload.Feed.Magazine ? "rech_chargeur" : "rech_cartouches";
			}
			if (sortieT > 0f && item != null)
			{
				p = 1f - sortieT / sortieDur;
				return "sortir_" + Genre();
			}
			if (voirT > 0f)
			{
				p = 1f - voirT / voirDur;
				return "voir_" + Genre();
			}
			return null;
		}

		private void Mouvoir(float dt)
		{
			sortieT = Mathf.Max(0f, sortieT - dt);
			voirT = Mathf.Max(0f, voirT - dt);
			reculT = Mathf.Max(0f, reculT - dt);
			string a = Choisir(out float p);
			// immobile et tranquille depuis un moment : on regarde ce qu'on tient
			bool agite = pc.IsMoving || Aiming || a != null && voirT <= 0f || GameInputActif || InventoryUI.TypingOrOpen || item == null;
			calme = agite ? 0f : calme + dt;
			if (agite && voirT > 0f)
			{
				voirT = 0f;
				a = Choisir(out p);
			}
			if (calme > 22f && gripKind != 0 && gripKind != 6)
			{
				Mouvements.Clip v = Mouvements.Trouve("voir_" + Genre());
				calme = -UnityEngine.Random.Range(5f, 25f);
				if (v != null)
				{
					voirT = voirDur = v.duree;
				}
			}
			if (a != acte || p < acteP - 0.02f)
			{
				depart = action;
				fondu = (a != null && a.StartsWith("sortir_")) ? 1f : 0f;
				acte = a;
			}
			acteP = p;
			fondu = (TestGeste != null) ? 1f : Mathf.MoveTowards(fondu, 1f, dt / ((a == null) ? 0.16f : 0.07f));
			Mouvements.Clip c = Mouvements.Trouve(a);
			Mouvements.Pose vise = (c != null) ? c.A(p) : Mouvements.Pose.Repos;
			if (c != null && c.Tenu)
			{
				vise = vise.Depuis(reposAt, reposRot);
			}
			if (chargeK > 0.95f)
			{
				// l'effort de tenir l'arme levée
				vise.rot *= Quaternion.Euler(Mathf.Sin(Time.time * 47f) * 0.5f, 0f, Mathf.Sin(Time.time * 39f) * 0.35f);
			}
			action = Mouvements.Pose.Melange(depart, vise, fondu * fondu * (3f - 2f * fondu));
			if (c == null || vise.gauche <= 0f)
			{
				action.gauche = 0f;
			}
			pose = action;
		}

		private bool GameInputActif => sway.sqrMagnitude > 1e-7f;

		// pose complète de l'image : action + course + recul
		private Mouvements.Pose Complete(float dt)
		{
			float vise = aimT * aimT * (3f - 2f * aimT);
			bool libre = acte == null || acte.StartsWith("voir_");
			courseW = Mathf.MoveTowards(courseW, (pc.IsRunning && pc.IsMoving && libre && pc.Grounded) ? 1f : 0f, dt * 4.5f);
			Mouvements.Pose t = action;
			if (gripKind == 3 || gripKind == 4 || gripKind == 7)
			{
				t = Mouvements.Pose.Melange(t, Mouvements.Pose.Repos, 0.8f * vise);
				t.gauche = action.gauche;
			}
			Mouvements.Clip c = Mouvements.Trouve("course_" + Genre());
			if (c != null && courseW > 0f && gripKind != 6)
			{
				float w = courseW * courseW * (3f - 2f * courseW) * (1f - vise);
				t = t.Plus(c.A(pc.Bob / (2f * Mathf.PI)), w);
			}
			if (reculT > 0f && (gripKind == 3 || gripKind == 4 || gripKind == 7))
			{
				Mouvements.Clip k = Mouvements.Trouve((gripKind == 3) ? "recul_poing" : (motion.weight > 0.7f && plan != null && plan.feed == GunReload.Feed.Shells) ? "recul_lourde" : "recul_longue");
				if (k != null)
				{
					t = t.Plus(k.A(1f - reculT / reculDur), 1f - 0.55f * vise);
				}
			}
			return t;
		}

		// amène l'objet (et les mains avec lui) sur la trajectoire
		private void Animer(float dt)
		{
			pose = Complete(dt);
			Quaternion r = rig.rotation;
			geste = r * pose.rot * Quaternion.Inverse(r);
			Vector3 g = item.TransformPoint(gripPoint) + rig.TransformVector(pose.main);
			item.rotation = geste * item.rotation;
			item.position += g - item.TransformPoint(gripPoint);
		}


		private const float RackTime = 0.62f;

		// détache la pièce mobile du maillage de l'arme (chargeur, canons, barillet, pompe) pour pouvoir la bouger
		private void SplitPart()
		{
			part = null;
			if (plan == null || plan.part == GunReload.Part.None)
			{
				return;
			}
			part = new GameObject("Pièce mobile").transform;
			part.SetParent(item, worldPositionStays: false);
			if (plan.rule.zMax <= 0f)
			{
				// chargeur caché dans la crosse : absent du modèle, construit ici
				Material steel = Mats.Lit(new Color(0.13f, 0.13f, 0.14f), 0.5f, 0.8f);
				Vector3 up = plan.into;
				Vector3 foot = Port() + up * 0.012f;
				Vector3 euler = Quaternion.LookRotation(Vector3.Cross(Vector3.right, up), up).eulerAngles;
				Prim.Part(PrimitiveType.Cube, "Chargeur", foot + up * 0.042f, new Vector3(0.019f, 0.084f, 0.027f), steel, part, euler);
				Prim.Part(PrimitiveType.Cube, "Talon", foot, new Vector3(0.023f, 0.007f, 0.034f), steel, part, euler);
				return;
			}
			bool found = false;
			foreach (MeshFilter mf in item.GetComponentsInChildren<MeshFilter>())
			{
				Mesh mesh = mf.sharedMesh;
				if (mesh == null || !mesh.isReadable)
				{
					continue;
				}
				if (!splits.TryGetValue(mesh, out Mesh[] two) || (two.Length == 2 && two[0] == null))
				{
					two = Split(mesh, item.worldToLocalMatrix * mf.transform.localToWorldMatrix);
					splits[mesh] = two;
				}
				if (two.Length != 2)
				{
					continue;
				}
				found = true;
				GameObject go = new GameObject("Pièce");
				go.layer = mf.gameObject.layer;
				go.transform.SetParent(mf.transform, worldPositionStays: false);
				go.transform.SetParent(part, worldPositionStays: true);
				go.AddComponent<MeshFilter>().sharedMesh = two[1];
				go.AddComponent<MeshRenderer>().sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials;
				mf.sharedMesh = two[0];
			}
			if (!found)
			{
				UnityEngine.Object.Destroy(part.gameObject);
				part = null;
			}
		}

		private Mesh[] Split(Mesh mesh, Matrix4x4 m)
		{
			Vector3[] v = mesh.vertices;
			for (int i = 0; i < v.Length; i++)
			{
				v[i] = m.MultiplyPoint3x4(v[i]);
			}
			List<int[]> subs = new List<int[]>();
			for (int s = 0; s < mesh.subMeshCount; s++)
			{
				subs.Add(mesh.GetTriangles(s));
			}
			bool[] keep = MeshParts.Select(v, subs, itemBounds.min, itemBounds.size.z, plan.rule);
			if (keep == null)
			{
				return new Mesh[0];
			}
			Mesh[] two = new Mesh[2] { UnityEngine.Object.Instantiate(mesh), UnityEngine.Object.Instantiate(mesh) };
			for (int k = 0; k < 2; k++)
			{
				two[k].name = mesh.name + ((k == 0) ? " (corps)" : " (pièce)");
				two[k].hideFlags = HideFlags.DontSave;
				for (int s = 0; s < subs.Count; s++)
				{
					int[] t = subs[s];
					List<int> mine = new List<int>(t.Length);
					for (int i = 0; i + 2 < t.Length; i += 3)
					{
						if (keep[t[i]] == (k == 1))
						{
							mine.Add(t[i]);
							mine.Add(t[i + 1]);
							mine.Add(t[i + 2]);
						}
					}
					two[k].SetTriangles(mine, s, calculateBounds: false);
				}
			}
			return two;
		}

		// point d'introduction dans le repère de l'arme
		private Vector3 Port()
		{
			float len = itemBounds.size.z;
			Vector3 q = new Vector3(gripPoint.x, itemBounds.min.y + plan.portH * len, itemBounds.min.z + plan.portZ * len);
			return (plan.part == GunReload.Part.Cylinder) ? (q + CylinderOut * (plan.open * len)) : q;
		}

		private static readonly Vector3 CylinderOut = new Vector3(-0.9f, -0.25f, 0f);

		// essais de réglage lancés par la planche de contrôle
		public static Dictionary<string, float[]> Essai;

		private static Vector3 Ess(string k, Vector3 d)
		{
			return (Essai != null && Essai.TryGetValue(k, out float[] a) && a.Length > 2) ? new Vector3(a[0], a[1], a[2]) : d;
		}

		// « doigts=12 angles » et « paume=recul,pouce » : une pose de main droite à l'essai
		private static HandPose EssDoigts(HandPose d)
		{
			if (Essai == null || !Essai.TryGetValue("doigts", out float[] a) || a.Length < 12) return d;
			return new HandPose { bend = a, palm = Essai.TryGetValue("paume", out float[] b) ? b[0] : d?.palm ?? 0f, thumb = b != null && b.Length > 1 ? b[1] : d?.thumb ?? 0.5f };
		}

		private static float Ess(string k, float d)
		{
			return (Essai != null && Essai.TryGetValue(k, out float[] a) && a.Length > 0) ? a[0] : d;
		}

		// main gauche des armes à feu : sous le fût (ou autour de la main droite), et au rechargement elle retire et remet le
		// chargeur ou glisse les cartouches
		private void GripLeft(float w, bool longGun)
		{
			HandGrip.Side l = grip.left;
			float p = BowReload();
			float len = itemBounds.size.z;
			Vector3 port = Port();
			Vector3 fore = longGun ? gripPointL : (gripPoint + new Vector3(-0.03f, -0.02f, 0.005f));
			Vector3 foreAxis = longGun ? Ess("fa", ForeAxis).normalized : new Vector3(0f, 0.96f, 0.28f);
			Vector3 foreBack = longGun ? Ess("fb", ForeBack).normalized : new Vector3(-1f, -0.6f, 0f);
			float foreR = longGun ? (gripRadiusL + Ess("fr", 0f)) : 0.03f;
			fore += longGun ? Ess("fo", Vector3.zero) : Vector3.zero;
			Vector3 pocket = item.InverseTransformPoint(rig.TransformPoint(Pocket));
			GunReload.Hand h = plan.At(p, fore, foreAxis, foreBack, foreR, pocket, port);
			// fusil à pompe : la main ramène la pompe après chaque tir
			rackT = Mathf.Max(0f, rackT - Time.deltaTime);
			float slide = h.part;
			if (rackT > 0f)
			{
				slide = Mathf.Max(slide, Mathf.Sin(Mathf.PI * Mathf.Clamp01((RackTime - rackT - 0.14f) / (RackTime - 0.14f))));
			}
			Vector3 at = h.at;
			if (plan.part == GunReload.Part.Pump)
			{
				at += Vector3.back * (slide * plan.open * len * (1f - h.hold));
			}
			// l'épaule gauche avance vers le fût (tireur de profil) ; arme de poing : seulement pendant le rechargement
			HandGrip.Shift(l, rig.TransformVector(longGun ? Ess("fs", ForeShift) * w : Vector3.Lerp(Ess("gls", new Vector3(-0.02f, -0.12f, 0.08f)), new Vector3(0f, -0.06f, 0.19f), h.tilt) * w));
			float[] rest = longGun ? KRifleL : KPistolL;
			float[] shut = (plan.feed == GunReload.Feed.Magazine) ? KMag : KPinch;
			for (int i = 0; i < 5; i++)
			{
				kBuf[i] = Mathf.Lerp(rest[i] + (longGun ? Ess("fk", 0f) : 0f), shut[i], h.hold) * (1f - Mathf.Clamp01(h.open));
			}
			HandGrip.Curl(l, kBuf, w, poseL, 1f - h.hold, Mathf.Clamp01(h.open));
			Vector3 pole = Vector3.Lerp(longGun ? Ess("fp", ForePole) : Ess("glp", new Vector3(-0.4f, -0.9f, 0f)), new Vector3(-1f, -0.75f, 0f), h.hold);
			// en sortant l'arme, la main gauche arrive d'en bas après la droite
			float arrive = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(closeT / 0.75f));
			Vector3 come = rig.TransformVector(new Vector3(-0.06f, -0.15f, -0.05f) * arrive);
			HandGrip.Hold(l, item.TransformPoint(at) + come, item.TransformDirection(h.axis), item.TransformDirection(h.back), h.radius + Palm(poseL) * (1f - h.hold), w, rig.TransformDirection(pole), longGun ? 1f : Ess("glw", 1f));
			MovePart(h, port, slide, len);
			ShowShell(h);
		}

		private void MovePart(GunReload.Hand h, Vector3 port, float open, float len)
		{
			if (part == null)
			{
				return;
			}
			Vector3 pos = Vector3.zero;
			Quaternion rot = Quaternion.identity;
			switch (plan.part)
			{
			case GunReload.Part.Magazine:
				if (h.carry)
				{
					rot = Quaternion.Euler(-35f * h.swing, 0f, 20f * h.swing);
					pos = h.at - rot * port;
				}
				break;
			case GunReload.Part.Hinge:
			{
				Vector3 pivot = new Vector3(gripPoint.x, itemBounds.min.y + plan.pivotH * len, itemBounds.min.z + plan.pivotZ * len);
				rot = Quaternion.Euler(plan.open * open, 0f, 0f);
				pos = pivot - rot * pivot;
				break;
			}
			case GunReload.Part.Cylinder:
				pos = CylinderOut * (plan.open * len * open);
				break;
			case GunReload.Part.Pump:
				pos = Vector3.back * (plan.open * len * open);
				break;
			}
			part.localPosition = pos;
			part.localRotation = rot;
		}

		// cartouche au bout des doigts
		private void ShowShell(GunReload.Hand h)
		{
			if (!h.shell)
			{
				if (shell != null && shell.gameObject.activeSelf)
				{
					shell.gameObject.SetActive(false);
				}
				return;
			}
			if (shell == null)
			{
				shell = new GameObject("Cartouche").transform;
				shell.SetParent(item, worldPositionStays: false);
				float r = plan.shellRadius * 2f;
				float n = plan.shellLength;
				Material brass = Mats.Lit(new Color(0.78f, 0.58f, 0.27f), 0.6f, 1f);
				Vector3 along = new Vector3(90f, 0f, 0f);
				if (plan.brass)
				{
					Prim.Part(PrimitiveType.Cylinder, "Douille", new Vector3(0f, 0f, n * -0.15f), new Vector3(r, n * 0.35f, r), brass, shell, along);
					Prim.Part(PrimitiveType.Capsule, "Ogive", new Vector3(0f, 0f, n * 0.25f), new Vector3(r * 0.9f, n * 0.22f, r * 0.9f), Mats.Lit(new Color(0.62f, 0.38f, 0.25f), 0.5f, 1f), shell, along);
				}
				else
				{
					Prim.Part(PrimitiveType.Cylinder, "Étui", new Vector3(0f, 0f, n * 0.12f), new Vector3(r, n * 0.38f, r), Mats.Lit(new Color(0.5f, 0.07f, 0.05f), 0.35f), shell, along);
					Prim.Part(PrimitiveType.Cylinder, "Culot", new Vector3(0f, 0f, n * -0.36f), new Vector3(r * 1.06f, n * 0.14f, r * 1.06f), brass, shell, along);
				}
				foreach (Renderer x in shell.GetComponentsInChildren<Renderer>())
				{
					x.shadowCastingMode = ShadowCastingMode.Off;
				}
			}
			shell.gameObject.SetActive(true);
			shell.localPosition = h.at + plan.fingers * GunReload.Pinch;
			shell.localRotation = Quaternion.LookRotation(plan.into, Vector3.up);
		}

		// arbalète : main droite à la poignée ; la gauche soutient le fût, et au rechargement tire la corde jusqu'à la
		// noix, va chercher un carreau, le pose sur le rail puis revient sous le fût
		private void GripCrossbow(HandGrip.Side r, float w)
		{
			float aimS = aimT * aimT * (3f - 2f * aimT);
			HandGrip.Side l = grip.left;
			float p = BowReload();
			bool reloading = BowReloading;
			float toString = Smooth01(0f, 0.14f, p);
			float pull = Smooth01(0.17f, 0.46f, p);
			float toPocket = Smooth01(0.48f, 0.61f, p);
			float toRail = Smooth01(0.64f, 0.82f, p);
			float toFore = Smooth01(0.86f, 1f, p);
			// corde
			releaseT = Mathf.Max(0f, releaseT - Time.deltaTime);
			if (reloading)
			{
				armed = pull;
			}
			else if (ArrowReady)
			{
				armed = 1f;
			}
			else if (releaseT > 0f || Time.time > reloadUntil + 0.15f)
			{
				armed = Mathf.MoveTowards(armed, 0f, Time.deltaTime * 45f);
			}
			float since = BowRelease - releaseT;
			float vib = (releaseT > 0f && armed < 0.05f) ? (0.006f * Mathf.Exp(since * -12f) * Mathf.Sin(since * 170f)) : 0f;
			cross.Pose(armed, vib);
			Transform c = cross.transform;
			// main droite
			HandGrip.Curl(r, KRifleR, w, poseR, 1f);
			HandGrip.Hold(r, c.TransformPoint(CrossbowShape.Grip), c.TransformDirection(CrossbowShape.GripAxis), c.TransformDirection(Vector3.right), gripRadius + Palm(poseR), w, rig.TransformDirection(new Vector3(1f, -0.25f, -0.2f)), aimS);
			// main gauche : épaule avancée et basse, l'avant-bras arrive par-dessous sans cacher la vue
			HandGrip.Shift(l, rig.TransformVector((Vector3.Lerp(new Vector3(0f, -0.1f, 0.12f), new Vector3(0.01f, -0.15f, 0.16f), aimS) + new Vector3(0f, 0.03f, 0.05f) * (Smooth01(0f, 0.12f, p) * (1f - Smooth01(0.86f, 1f, p)))) * w));
			Vector3 fore = c.TransformPoint(CrossbowShape.Fore);
			Vector3 pocket = rig.TransformPoint(new Vector3(-0.17f, -0.46f, 0.14f));
			Vector3 rail = c.TransformPoint(new Vector3(-0.004f, 0.012f, 0.17f));
			Vector3 at = Vector3.Lerp(fore, c.TransformPoint(cross.Nock + new Vector3(-0.022f, 0.006f, 0f)), toString);
			at = Vector3.Lerp(at, pocket, toPocket);
			at = Vector3.Lerp(at, rail, toRail);
			at = Vector3.Lerp(at, fore, toFore);
			// passage du dessous au dessus du fût par la gauche, jamais à travers
			at += c.TransformDirection(Vector3.left) * (0.075f * (Mathf.Sin(Mathf.PI * toString) + Mathf.Sin(Mathf.PI * toFore)));
			// comme sur un fusil : la main arrive de biais par l'arrière, le poignet reste droit
			Vector3 fa = ForeAxis.normalized;
			Vector3 ax = Vector3.Slerp(fa, Vector3.right, toString);
			ax = Vector3.Slerp(ax, new Vector3(0.2f, 0.5f, 0.85f).normalized, toPocket);
			ax = Vector3.Slerp(ax, Vector3.forward, toRail);
			ax = Vector3.Slerp(ax, fa, toFore);
			Vector3 low = ForeBack.normalized;
			Vector3 back = Turn(low, new Vector3(-0.15f, 1f, -0.25f), toString);
			back = Turn(back, new Vector3(-0.9f, 0.3f, 0f), toPocket);
			back = Turn(back, new Vector3(-0.75f, 0.7f, -0.1f), toRail);
			back = Turn(back, low, toFore);
			float hold = toString * (1f - toFore);
			float loose = Mathf.Sin(Mathf.PI * toString) * 0.5f + Mathf.Sin(Mathf.PI * toFore) * 0.4f;
			for (int i = 0; i < 5; i++)
			{
				kBuf[i] = Mathf.Lerp(KRifleL[i], KCrossHook[i], hold) * (1f - Mathf.Clamp01(loose));
			}
			HandGrip.Curl(l, kBuf, w, poseL, 1f - hold, Mathf.Clamp01(loose));
			HandGrip.Hold(l, at, c.TransformDirection(ax), c.TransformDirection(back), Mathf.Lerp(0.026f, 0.016f, hold) + Palm(poseL) * (1f - hold), w, rig.TransformDirection(new Vector3(-0.35f - 0.4f * hold, -1f, 0f)), 1f);
			// carreau : dans la main gauche à partir de la poche, puis posé contre la corde
			ShowArrow((ArrowId != null && (reloading ? (p > 0.6f) : ArrowReady)) ? ArrowId : null);
			if (nocked != null)
			{
				Transform n = nocked.transform;
				n.localPosition = cross.Nock + new Vector3(0f, 0f, 0.0015f);
				n.localRotation = Quaternion.identity;
				float away = reloading ? (1f - toRail) : 0f;
				if (away > 0f)
				{
					n.rotation = Quaternion.Slerp(n.rotation, rig.rotation * Quaternion.Euler(-30f, 20f, 0f), away);
					n.position += at - rail;
				}
			}
		}

		// direction intermédiaire, sans annulation quand les deux sont opposées : on passe par la gauche
		private static Vector3 Turn(Vector3 a, Vector3 b, float k)
		{
			return (Vector3.Lerp(a.normalized, b.normalized, k) + Vector3.left * Mathf.Sin(Mathf.PI * k)).normalized;
		}

		private void PlayArm(string clip, float fade, float speed = 1f)
		{
			if (!(armAnim == null) && clip != null)
			{
				armAnim[clip].speed = speed;
				if (!armAnim.IsPlaying(clip))
				{
					armAnim.CrossFade(clip, fade);
				}
			}
		}

		private void OneShotArm(string clip, float duration)
		{
			if (!(armAnim == null) && clip != null)
			{
				AnimationState animationState = armAnim[clip];
				animationState.speed = animationState.length / Mathf.Max(0.1f, duration);
				animationState.weight = 1f;
				armAnim.Stop(clip);
				armAnim.CrossFade(clip, 0.06f);
			}
		}

		public void Swing(float duration)
		{
			Swing(duration, 0, heavy: false);
		}

		public void Swing(float duration, int dir, bool heavy)
		{
			swingT = duration;
			swingDur = duration;
			swingDir = dir;
			swingHeavy = heavy;
			chargeK = -1f;
			if (realArms && !gunPose && item == null && !Mouvements.Prets)
			{
				OneShotArm(clipPunch, duration);
			}
		}

		public void Charge(float k, int dir)
		{
			chargeK = k;
			swingDir = dir;
			swingT = 0f;
		}

		public void CancelCharge()
		{
			chargeK = -1f;
		}

		public void HitStop(float t)
		{
			hitStopT = Mathf.Max(hitStopT, t);
			motion.Impact(Mathf.Clamp01(t / 0.1f));
		}

		public void Shove(float dur)
		{
			shoveT = (shoveDur = dur);
		}

		private static float Ease(float t)
		{
			return t * t * (3f - 2f * t);
		}

		private static void ArcKeys(int dir, out Vector3 wp, out Vector3 wr, out Vector3 sp, out Vector3 sr)
		{
			switch (dir)
			{
			case 1:
				wp = new Vector3(-0.16f, 0.07f, -0.03f);
				wr = new Vector3(-25f, -50f, -35f);
				sp = new Vector3(0.1f, -0.06f, 0.14f);
				sr = new Vector3(30f, 45f, 20f);
				break;
			case 2:
				wp = new Vector3(0.01f, 0.16f, -0.12f);
				wr = new Vector3(-75f, 5f, 0f);
				sp = new Vector3(-0.03f, -0.13f, 0.16f);
				sr = new Vector3(70f, -5f, 0f);
				break;
			default:
				wp = new Vector3(0.07f, 0.09f, -0.07f);
				wr = new Vector3(-40f, 35f, 30f);
				sp = new Vector3(-0.2f, -0.07f, 0.13f);
				sr = new Vector3(45f, -60f, -25f);
				break;
			}
		}

		private void MeleePose(out Vector3 pos, out Quaternion rot)
		{
			pos = Vector3.zero;
			rot = Quaternion.identity;
			ArcKeys(swingDir, out var wp, out var wr, out var sp, out var sr);
			if (chargeK >= 0f)
			{
				float num = Ease(Mathf.Clamp01(chargeK * 3f));
				float num2 = 1f + 0.3f * chargeK;
				float num3 = ((chargeK > 0.95f) ? (Mathf.Sin(Time.time * 60f) * 0.6f) : 0f);
				pos = wp * num * num2;
				rot = Quaternion.Euler(wr * num * num2 + new Vector3(num3, num3 * 0.5f, 0f));
			}
			else if (shoveT > 0f)
			{
				float num4 = 1f - shoveT / shoveDur;
				float num5 = ((num4 < 0.35f) ? Ease(num4 / 0.35f) : (1f - Ease((num4 - 0.35f) / 0.65f)));
				pos = new Vector3(-0.12f, -0.03f, 0.2f) * num5;
				rot = Quaternion.Euler(15f * num5, -25f * num5, 70f * num5);
			}
			else if (!(swingT <= 0f) && !(item == null))
			{
				float num6 = 1f - swingT / swingDur;
				float num7 = (swingHeavy ? 0.1f : 0.22f);
				float num8 = (swingHeavy ? 0.38f : 0.48f);
				if (num6 < num7)
				{
					float num9 = Ease(num6 / num7);
					pos = wp * num9;
					rot = Quaternion.Euler(wr * num9);
				}
				else if (num6 < num8)
				{
					float num10 = (num6 - num7) / (num8 - num7);
					num10 = num10 * num10 * num10 * 0.35f + num10 * 0.65f;
					pos = Vector3.Lerp(wp, sp, num10);
					rot = Quaternion.Slerp(Quaternion.Euler(wr), Quaternion.Euler(sr), num10);
				}
				else
				{
					float t = Ease((num6 - num8) / (1f - num8));
					pos = Vector3.Lerp(sp, Vector3.zero, t);
					rot = Quaternion.Slerp(Quaternion.Euler(sr), Quaternion.identity, t);
				}
			}
		}

		public void Use(float duration)
		{
			useT = duration;
			useDur = Mathf.Max(0.1f, duration);
		}

		public void Gesture(Gest g, float duration)
		{
			gest = g;
			gestT = (gestDur = Mathf.Max(0.2f, duration));
			useT = 0f;
		}

		private void GesturePose(float k, out Vector3 pos, out Quaternion rot, out bool hideItem)
		{
			pos = Vector3.zero;
			rot = Quaternion.identity;
			hideItem = false;
			float num = Mathf.Clamp01(k / 0.2f) * Mathf.Clamp01((1f - k) / 0.2f);
			float num2 = num * num * (3f - 2f * num);
			switch (gest)
			{
			case Gest.Eat:
				pos = new Vector3(-0.2f, 0.16f, -0.12f) * num2 + Vector3.up * 0.012f * Mathf.Sin(k * 40f) * num2;
				rot = Quaternion.Euler(-35f * num2, 25f * num2, 10f * num2);
				break;
			case Gest.Drink:
				pos = new Vector3(-0.19f, 0.2f, -0.1f) * num2;
				rot = Quaternion.Euler(-70f * num2 - 12f * Mathf.Clamp01((k - 0.3f) / 0.4f) * num2, 20f * num2, 25f * num2);
				break;
			case Gest.Bandage:
			{
				float f = k * MathF.PI * 7f;
				pos = (new Vector3(-0.22f, -0.1f, 0.05f) + new Vector3(Mathf.Cos(f), Mathf.Sin(f), 0f) * 0.045f) * num2;
				rot = Quaternion.Euler(20f * num2, 35f * num2, Mathf.Sin(f) * 25f * num2);
				break;
			}
			case Gest.Inject:
			{
				float num6 = Mathf.Clamp01((k - 0.45f) / 0.1f) * Mathf.Clamp01((0.75f - k) / 0.1f);
				pos = new Vector3(-0.2f, -0.05f, 0.02f) * num2 + new Vector3(-0.04f, 0f, -0.03f) * num6;
				rot = Quaternion.Euler(15f * num2, 60f * num2, -20f * num2);
				break;
			}
			case Gest.Throw:
			{
				float num3 = Mathf.Clamp01(k / 0.45f);
				float num4 = Mathf.Clamp01((k - 0.45f) / 0.2f);
				float num5 = Mathf.Clamp01((k - 0.7f) / 0.3f);
				pos = new Vector3(0.05f, 0.18f, -0.18f) * num3 * (1f - num4) + new Vector3(-0.08f, 0.02f, 0.25f) * num4 * (1f - num5);
				rot = Quaternion.Euler(-60f * num3 * (1f - num4) + 70f * num4 * (1f - num5), 0f, -15f * num3);
				hideItem = k > 0.55f;
				break;
			}
			}
		}

		public void Reload(float duration)
		{
			if (realArms && clipReload != null)
			{
				OneShotArm(clipReload, duration);
				reloadUntil = Time.time + duration;
				reloadDur = duration;
			}
			else
			{
				Use(duration);
			}
		}

		public void Recoil()
		{
			kickT = Mouvements.Prets ? 0f : 0.12f;
			triggerT = 1f;
			reculDur = (Mouvements.Trouve((gripKind == 3) ? "recul_poing" : (motion.weight > 0.7f && plan != null && plan.feed == GunReload.Feed.Shells) ? "recul_lourde" : "recul_longue")?.duree) ?? 0.3f;
			reculT = reculDur;
			if (gripKind == 7)
			{
				releaseT = BowRelease;
			}
			if (plan != null && plan.part == GunReload.Part.Pump)
			{
				rackT = RackTime;
			}
			if (gripKind == 6)
			{
				// la corde claque, la main droite s'ouvre et recule
				releaseT = BowRelease;
				releasePower = Mathf.Max(0.4f, drawT);
			}
			// arme légère : le canon se relève ; arme lourde : elle pousse dans l'épaule
			float w = motion.weight;
			float steady = 1f - 0.55f * aimT;
			steady *= Mouvements.Prets ? 0.4f : 1f;
			motion.Recoil(Mathf.Lerp(260f, 150f, w) * steady, Mathf.Lerp(0.6f, 1.1f, w) * steady, UnityEngine.Random.Range(-1f, 1f));
		}

		private void LateUpdate()
		{
			if (pc == null)
			{
				UnityEngine.Object.Destroy(base.gameObject);
				return;
			}
			bool inFirstPerson = pc.InFirstPerson;
			rig.gameObject.SetActive(inFirstPerson);
			if (!inFirstPerson)
			{
				return;
			}
			// en nageant, les deux mains sont libres : l'objet tenu est rangé et ressort en reprenant pied
			string heldId = pc.Swimming ? null : pc.Inventory.HeldId;
			if (heldId != itemId)
			{
				itemId = heldId;
				if (item != null)
				{
					UnityEngine.Object.Destroy(item.gameObject);
				}
				item = null;
				gripKind = 0;
				if (grip != null)
				{
					HandGrip.Unshift(grip.left);
					HandGrip.Unshift(grip.right);
				}
				plan = null;
				part = null;
				shell = null;
				rackT = 0f;
				bow = null;
				cross = null;
				nocked = null;
				nockedId = null;
				drawT = 0f;
				releaseT = 0f;
				reloadUntil = 0f;
				ItemDef itemDef = Items.Get(heldId);
				gunPose = itemDef != null && itemDef.kind == ItemKind.Gun;
				motion.weight = HandMotion.Weight(heldId, (itemDef != null) ? itemDef.kind : ItemKind.Resource);
				if (!Mouvements.Prets)
				{
					motion.Draw();
				}
				sortieT = 0f;
				reculT = 0f;
				voirT = 0f;
				calme = 0f;
				closeT = 0f;
				oneHand = itemDef != null && !gunPose;
				if (realArms && !Mouvements.Prets)
				{
					OneShotArm(clipEquip, 0.45f);
				}
				if (itemDef != null && itemDef.kind != ItemKind.Deployable)
				{
					GameObject gameObject = HeldModels.Create(heldId, hand);
					if (gameObject != null)
					{
						item = gameObject.transform;
						MeasureGun();
						item.localPosition = new Vector3(0f, 0.01f, 0f) + ((realArms && !gunPose) ? gripLocal : Vector3.zero);
						item.localRotation = (realArms ? EdgeRoll(heldId) : Quaternion.Euler(gunPose ? 0f : (-62f), 0f, 0f));
						gripKind = ChooseGrip(heldId, itemDef);
						HandPoses.Entry pose = (gripKind != 0) ? HandPoses.For(heldId) : null;
						poseR = pose?.right;
						poseL = (pose != null && pose.hasLeft) ? pose.left : null;
						if (gripKind != 0)
						{
							sortieDur = (Mouvements.Trouve("sortir_" + Genre())?.duree) ?? 0.5f;
							sortieT = sortieDur;
							acte = null;
							item.SetParent(rig, worldPositionStays: false);
							gripW = 1f;
							leftW = (gripKind == 3 || gripKind == 4 || gripKind == 6 || gripKind == 7) ? 1f : 0f;
						}
						Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>();
						for (int i = 0; i < componentsInChildren.Length; i++)
						{
							componentsInChildren[i].shadowCastingMode = ShadowCastingMode.Off;
						}
					}
				}
			}
			float deltaTime = Time.deltaTime;
			if (hitStopT > 0f)
			{
				hitStopT -= deltaTime;
			}
			else
			{
				swingT = Mathf.Max(0f, swingT - deltaTime);
			}
			shoveT = Mathf.Max(0f, shoveT - deltaTime);
			useT = Mathf.Max(0f, useT - deltaTime);
			kickT = Mathf.Max(0f, kickT - deltaTime);
			gestT = Mathf.Max(0f, gestT - deltaTime);
			Vector3 pos = Vector3.zero;
			Quaternion rot = Quaternion.identity;
			bool hideItem = false;
			bool blender = realArms && Mouvements.Prets && (gripKind != 0 || item == null);
			if (gestT > 0f)
			{
				GesturePose(1f - gestT / gestDur, out pos, out rot, out hideItem);
				if (blender)
				{
					pos = Vector3.zero;
					rot = Quaternion.identity;
				}
			}
			else
			{
				gest = Gest.None;
			}
			if (item != null && item.gameObject.activeSelf == hideItem)
			{
				item.gameObject.SetActive(!hideItem);
			}
			Mouse current = Mouse.current;
			Vector2 vector = ((current != null && Cursor.lockState == CursorLockMode.Locked) ? current.delta.ReadValue() : Vector2.zero);
			if (!InventoryUI.TypingOrOpen)
			{
				// même balancement de l'arme au stick droit qu'à la souris
				vector += GameInput.PadLook(deltaTime, Aiming) * 8f;
			}
			sway = Vector2.Lerp(sway, Vector2.ClampMagnitude(vector * 0.0009f, 0.03f), deltaTime * 8f);
			Vector3 vector2;
			if (realArms && gripKind != 0)
			{
				// prise procédurale : l'objet est placé dans le repère du bras, les mains viennent le saisir
				vector2 = -GripEye;
			}
			else if (realArms)
			{
				// poignets tournés (voir ApplyHandPose) : les poings descendent un peu, on remonte et rapproche les bras
				vector2 = (oneHand ? new Vector3(-0.03f, 0.05f, -0.035f) : new Vector3(0f, 0.05f, -0.035f));
				if (gunPose)
				{
					// arme de poing : bras relevés et avancés pour voir le pistolet au-dessus de la barre d'objets
					// (avant, les mains restaient collées au bas de l'écran) ; arme longue : un peu moins
					vector2 = (Handgun(itemId) ? new Vector3(-0.015f, 0.075f, 0.01f) : new Vector3(0f, 0.045f, -0.02f)) * (1f - aimT);
				}
			}
			else
			{
				vector2 = (gunPose ? new Vector3(0.2f, -0.2f, 0.42f) : new Vector3(0.27f, -0.26f, 0.42f));
			}
			swimT = Mathf.MoveTowards(swimT, pc.Swimming ? 1f : 0f, deltaTime * 2.8f);
			float swimW = swimT * swimT * (3f - 2f * swimT);
			if (realArms)
			{
				vector2 = Vector3.Lerp(vector2, -GripEye, Mathf.Max(swimW, PoingsW));
			}
			float bob = pc.Bob;
			float num = ((!pc.IsMoving) ? 0.25f : (pc.IsRunning ? 1.6f : 1f)) * ((realArms && clipWalk != null) ? 0.35f : 1f);
			if (realArms)
			{
				if (gunPose && clipGunIdle != null)
				{
					if (Aiming && clipAim != null)
					{
						PlayArm(clipAim, 0.18f);
					}
					else if (pc.IsRunning)
					{
						PlayArm(Mouvements.Prets ? clipGunIdle : clipRun, 0.3f);
					}
					else
					{
						PlayArm(clipGunIdle, 0.25f);
					}
				}
				else if (pc.Swimming)
				{
					PlayArm(clipIdle, 0.3f);
				}
				else if (pc.IsRunning && !gunPose)
				{
					PlayArm((Mouvements.Prets && gripKind != 0) ? clipWalk : clipRun, 0.3f);
				}
				else if (pc.IsMoving)
				{
					PlayArm(clipWalk, 0.3f, 1.1f);
				}
				else
				{
					PlayArm(clipIdle, 0.4f);
				}
				aimT = Mathf.MoveTowards(aimT, Aiming ? 1f : 0f, deltaTime * 6f);
				Camera cam = pc.cam;
				float num2 = ((GraphicsOptions.I != null) ? GraphicsOptions.I.fov : 70f);
				runFov = Mathf.MoveTowards(runFov, (pc.IsRunning && pc.IsMoving) ? 1f : 0f, deltaTime * 3f);
				if (cam != null)
				{
					cam.fieldOfView = Mathf.Lerp(num2 * (1f + 0.06f * runFov), num2 * 0.78f, aimT * aimT * (3f - 2f * aimT));
				}
				num *= 1f - 0.8f * aimT;
				sway *= 1f - 0.6f * aimT * deltaTime * 10f;
			}
			Vector3 vector3 = new Vector3(Mathf.Cos(bob) * 0.012f, Mathf.Abs(Mathf.Sin(bob)) * 0.014f, 0f) * num + new Vector3(0f, Mathf.Sin(Time.time * 1.6f) * 0.003f, 0f);
			if (realArms)
			{
				// mains réelles : inertie, pas, respiration et poids de l'objet viennent du système à ressorts
				Transform ct = pc.cam.transform;
				Vector3 wp = pc.transform.position;
				if (!motionInit || deltaTime <= 0f || (wp - lastPos).sqrMagnitude > 25f)
				{
					motionInit = true;
					lastCam = ct.rotation;
					lastPos = wp;
					motion.Reset();
				}
				Vector3 d = (Quaternion.Inverse(lastCam) * ct.rotation).eulerAngles;
				Vector2 look = new Vector2(Mathf.DeltaAngle(0f, d.y), Mathf.DeltaAngle(0f, d.x));
				Vector3 vel = (deltaTime > 0f) ? Vector3.ClampMagnitude((wp - lastPos) / deltaTime, 15f) : Vector3.zero;
				lastCam = ct.rotation;
				lastPos = wp;
				float stamina = (pc.Stats != null) ? (pc.Stats.stamina / 100f) : 1f;
				motion.headBob = PlayerController.HeadBob;
				motion.Update(deltaTime, look, ct.InverseTransformDirection(vel), pc.Grounded, pc.LandT, bob, pc.BobAmp, stamina, aimT);
				vector3 = Vector3.zero;
				sway = Vector2.zero;
			}
			Quaternion quaternion = (pc.IsRunning ? Quaternion.Euler(10f, -25f, 8f) : Quaternion.identity);
			float num3 = ((swingDur > 0f) ? (1f - swingT / swingDur) : 1f);
			Quaternion rot2 = Quaternion.identity;
			Vector3 pos2 = Vector3.zero;
			if (blender)
			{
				Mouvoir(deltaTime);
			}
			else if (!gunPose && item != null && (swingT > 0f || chargeK >= 0f || shoveT > 0f))
			{
				MeleePose(out pos2, out rot2);
				if (realArms)
				{
					rot2 = Quaternion.Slerp(Quaternion.identity, rot2, 0.75f);
				}
			}
			else if (!gunPose && shoveT > 0f)
			{
				MeleePose(out pos2, out rot2);
			}
			else if (swingT > 0f && !gunPose && clipPunch == null)
			{
				float t = Mathf.Clamp01(num3 / 0.3f);
				float num4 = Mathf.Clamp01((num3 - 0.3f) / 0.35f);
				float num5 = Mathf.Clamp01((num3 - 0.65f) / 0.35f);
				float num6 = (Mathf.Lerp(0f, -45f, t) + Mathf.Lerp(0f, 115f, num4) - Mathf.Lerp(0f, 70f, num5)) * (realArms ? 0.5f : 1f);
				rot2 = Quaternion.Euler(num6, (0f - num6) * 0.25f, (0f - num6) * 0.15f);
				pos2 = new Vector3(-0.08f * num4 * (1f - num5), -0.03f * num4, 0.12f * num4 * (1f - num5));
			}
			Quaternion quaternion2 = ((useT > 0f && !blender) ? Quaternion.Euler(-40f * Mathf.Sin(Mathf.Clamp01(1f - useT) * MathF.PI), 30f, 0f) : Quaternion.identity);
			Vector3 vector4 = ((useT > 0f && !blender) ? (new Vector3(-0.12f, 0.08f, -0.05f) * Mathf.Sin(Mathf.Clamp01(1f - useT) * MathF.PI)) : Vector3.zero);
			Vector3 vector5 = new Vector3(0f, 0.01f, -0.05f) * (kickT / 0.12f);
			Transform transform = pc.cam.transform;
			float num7 = 0f;
			if (Physics.SphereCast(transform.position, 0.08f, transform.forward, out var hitInfo, 0.75f, -5, QueryTriggerInteraction.Ignore) && !hitInfo.transform.IsChildOf(pc.transform))
			{
				num7 = 1f - hitInfo.distance / 0.75f;
			}
			wallT = Mathf.Lerp(wallT, (swingT > 0f) ? 0f : num7, deltaTime * 10f);
			rig.localPosition = vector2 + vector3 + pos2 + vector4 + vector5 + pos + new Vector3(0f - sway.x, 0f - sway.y, 0f) + new Vector3(0.02f, -0.06f, -0.16f) * wallT;
			rig.localRotation = ((realArms && clipRun != null) ? Quaternion.identity : quaternion) * rot2 * quaternion2 * rot * Quaternion.Euler((0f - kickT) * (realArms ? 15f : 60f) + 25f * wallT, -10f * wallT, 0f);
			if (realArms)
			{
				rig.localPosition += motion.Position;
				rig.localRotation = motion.Rotation * rig.localRotation;
			}
			if (realArms && leftArm != null)
			{
				leftArm.localScale = ((oneHand && !DeuxMains && (pose.gauche <= 0f || !blender)) ? (Vector3.one * 0.0001f) : Vector3.one);
			}
			if (realArms)
			{
				Vector3 vector6 = new Vector3(0.09f, -0.06f, 0f);
				rig.localPosition += vector6 - rig.localRotation * vector6;
			}
			if (realArms && gripKind != 0 && item != null)
			{
				gripW = Mathf.MoveTowards(gripW, hideItem ? 0f : 1f, deltaTime * 5f);
				PlaceGripItem(vector5);
				geste = Quaternion.identity;
				if (blender)
				{
					Animer(deltaTime);
				}
			}
			else if (realArms && armsRoot != null)
			{
				gripW = 0f;
				armsRoot.localPosition = armsRootBase + SwimShoulder * Mathf.Max(swimW, PoingsW);
			}
			if (realArms && gunPose && item != null && gripKind == 0)
			{
				// léger pincement vers le centre et inclinaison : on voit le flanc de l'arme au lieu d'un canon pointé
				// droit vers l'horizon ; disparaît en visée pour rester aligné avec le guidon
				float k = 1f - aimT * aimT * (3f - 2f * aimT);
				Quaternion toe = Handgun(itemId) ? Quaternion.Euler(-2f * k, -7f * k, -5f * k) : Quaternion.Euler(0f, -3f * k, -2f * k);
				item.rotation = base.transform.rotation * toe * Quaternion.Euler((0f - kickT) * 40f, 0f, 0f);
				// arme de poing : la crosse descend dans le poing au lieu de flotter au-dessus des jointures
				Vector3 rest = item.parent.TransformPoint(new Vector3(0f, 0.01f, 0f)) + base.transform.rotation * (Handgun(itemId) ? new Vector3(0f, -0.028f, -0.01f) : Vector3.zero);
				item.position = rest;
				if (aimT > 0f)
				{
					Vector3 b = base.transform.TransformPoint(new Vector3(0f, 0f - gunTop - 0.012f, gunBack + 0.02f) + vector5 * 0.5f);
					item.position = Vector3.Lerp(rest, b, aimT * aimT * (3f - 2f * aimT));
				}
			}
			ApplyHandPose(deltaTime);
			if (realArms && gripKind != 0 && item != null)
			{
				ApplyGrip(deltaTime);
			}
			else if (realArms && swimW > 0f && grip != null)
			{
				SwimArm(grip.right, pc.Swim, 0f, swimW);
				SwimArm(grip.left, pc.Swim, 0.5f, swimW);
			}
			else if (PoingsW > 0f && grip != null)
			{
				Poings(PoingsW);
			}
		}
	}
}
