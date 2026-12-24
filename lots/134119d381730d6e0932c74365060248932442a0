using System;
using UnityEngine;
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
		private Bounds itemBounds;
		private bool hasBounds;
		private float gripW;
		private float leftW;
		private Vector3 lastAnimOff;
		private Quaternion lastShoulderOut;
		// œil dans le repère du bras et recul de l'épaule : mêmes valeurs que le rendu hors moteur
		private static readonly Vector3 GripEye = new Vector3(0.03f, -0.035f, 0.03f);
		private static readonly Vector3 GripShoulder = new Vector3(0.05f, -0.12f, -0.05f);
		private static readonly Vector3 GripAxis = new Vector3(-0.18f, 0.82f, 0.55f);
		private static readonly Vector3 GripBack = new Vector3(-0.12f, 0.54f, -0.84f);
		private static readonly Vector3 GripHandle = new Vector3(0.15f, -0.18f, 0.38f);
		private static readonly Vector3 GripRound = new Vector3(0.13f, -0.14f, 0.37f);
		private static readonly Vector3 GripPistol = new Vector3(0.083f, -0.187f, 0.372f);
		private static readonly float[] KPistolR = new float[8] { 0.4f, 0.5f, 0.85f, 0.85f, 0.85f, 0.35f, 0.5f, 0.4f };
		private static readonly float[] KPistolL = new float[5] { 0.25f, 0.75f, 0.75f, 0.75f, 0.8f };
		private static readonly Vector3 GripRifle = new Vector3(0.11f, -0.18f, 0.23f);
		private static readonly float[] KRifleR = new float[8] { 0.5f, 0.5f, 0.9f, 0.9f, 0.9f, 0.35f, 0.5f, 0.4f };
		private static readonly float[] KRifleL = new float[5] { 0.3f, 0.6f, 0.6f, 0.62f, 0.65f };
		private readonly float[] kBuf = new float[5];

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
				Material[] sharedMaterials = skinnedMeshRenderer.sharedMaterials;
				for (int j = 0; j < sharedMaterials.Length; j++)
				{
					string text = ((sharedMaterials[j] != null) ? sharedMaterials[j].name.Split(' ')[0].ToLowerInvariant() : "bras");
					Material material = Mats.Lit(Color.white, (text == "gant") ? 0.25f : 0.08f);
					Mats.Albedo(material, Resources.Load<Texture2D>("FirstPerson/Bras_" + text + "_diff"));
					Mats.Normal(material, Resources.Load<Texture2D>("FirstPerson/Bras_" + text + "_normal"));
					sharedMaterials[j] = material;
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
		private bool Section(float f0, float f1, out Vector2 lo, out Vector2 hi)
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
				if (mesh == null || !mesh.isReadable)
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
			}
			return any;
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
				if (!grip.left.ok || id == "arc")
				{
					return 0;
				}
				if (!Handgun(id))
				{
					// arme longue : main droite à la poignée (30 % de la longueur depuis la crosse), juste sous la
					// ligne du dessus ; main gauche sous le garde-main (45 %)
					gripPoint = new Vector3(c.x, c.y - sz.y * 0.1f, itemBounds.min.z + sz.z * 0.3f);
					gripPointL = new Vector3(c.x, itemBounds.max.y - 0.03f, itemBounds.min.z + sz.z * 0.45f);
					if (Section(0.27f, 0.33f, out Vector2 lo, out Vector2 hi))
					{
						gripPoint.x = (lo.x + hi.x) * 0.5f;
						gripPoint.y = hi.y - Mathf.Clamp((hi.y - lo.y) * 0.45f, 0.02f, 0.05f);
					}
					if (Section(0.42f, 0.48f, out Vector2 lo2, out Vector2 hi2))
					{
						gripPointL.x = (lo2.x + hi2.x) * 0.5f;
						gripPointL.y = hi2.y - Mathf.Min(0.03f, (hi2.y - lo2.y) * 0.5f);
					}
					gripRadius = 0.017f;
					return 4;
				}
				// crosse : bas de la poignée (18 % de la hauteur), 2,5 cm devant l'arrière
				gripPoint = new Vector3(c.x, itemBounds.min.y + sz.y * 0.18f, itemBounds.min.z + 0.025f);
				gripRadius = 0.016f;
				return 3;
			}
			if (def.kind == ItemKind.BuildPlan || def.kind == ItemKind.Wear || def.kind == ItemKind.Deployable)
			{
				return 0;
			}
			float a = Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z));
			float cmin = Mathf.Min(sz.x, Mathf.Min(sz.y, sz.z));
			float b = sz.x + sz.y + sz.z - a - cmin;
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
				return 1;
			}
			if (alongZ && a > 1.8f * b)
			{
				gripPoint = c;
				gripRadius = Mathf.Clamp((b + cmin) * 0.25f, 0.012f, 0.045f);
				return 2;
			}
			gripPoint = c;
			gripRadius = Mathf.Clamp(b * 0.5f, 0.02f, 0.07f);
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
			armsRoot.localPosition = armsRootBase + GripShoulder * w;
			if (gripKind == 3 || gripKind == 4)
			{
				bool longGun = gripKind == 4;
				float aimS = aimT * aimT * (3f - 2f * aimT);
				Vector3 off = AnimOffset(refGun) * (1f - aimS);
				float k = 1f - aimS;
				Quaternion toe = longGun ? Quaternion.Euler(-3f * k, -4f * k, -8f * k) : Quaternion.Euler(-2f * k, -7f * k, -5f * k);
				item.rotation = Quaternion.Slerp(rig.rotation, base.transform.rotation, aimS) * toe * Quaternion.Euler((0f - kickT) * (longGun ? 20f : 40f), 0f, 0f);
				Vector3 rest = rig.TransformPoint((longGun ? GripRifle : GripPistol) + off) - item.rotation * gripPoint;
				item.position = rest;
				if (aimT > 0f)
				{
					// en visée, l'arme de poing reste à bout de bras (10 cm plus loin qu'avant) pour que les mains
					// l'atteignent ; l'arme longue a la crosse à l'épaule, 2 cm derrière l'œil
					// arme longue : la poignée reste au moins 13 cm sous l'œil (sinon l'avant-bras droit passe devant)
					float ay = longGun ? Mathf.Min(0f - gunTop - 0.012f, -0.13f - gripPoint.y) : (0f - gunTop - 0.012f);
					Vector3 b = base.transform.TransformPoint(new Vector3(0f, ay, gunBack + (longGun ? -0.02f : 0.1f)) + kick * 0.5f);
					item.position = Vector3.Lerp(rest, b, aimS);
				}
				return;
			}
			Vector3 o = AnimOffset(refIdle);
			Quaternion rot;
			Vector3 at;
			if (gripKind == 5)
			{
				rot = Quaternion.Euler(-15f, 25f, 0f);
				at = GripRound;
			}
			else
			{
				Vector3 ax = GripAxis.normalized;
				rot = Quaternion.LookRotation(ax, Vector3.ProjectOnPlane(Vector3.forward + Vector3.left * 0.45f, ax).normalized);
				at = GripHandle;
			}
			item.localRotation = rot;
			item.localPosition = at + o - rot * gripPoint;
		}

		private void ApplyGrip(float dt)
		{
			float w = gripW * gripW * (3f - 2f * gripW);
			if (w <= 0f)
			{
				return;
			}
			HandGrip.Side r = grip.right;
			if (gripKind == 3)
			{
				Vector3 g = item.TransformPoint(gripPoint);
				Vector3 ax = item.TransformDirection(new Vector3(0f, 0.96f, 0.28f));
				HandGrip.Curl(r, KPistolR, w);
				HandGrip.Hold(r, g, ax, item.TransformDirection(Vector3.right), 0.016f, w);
				// main gauche : enveloppe la droite, lâche l'arme pendant le rechargement
				leftW = Mathf.MoveTowards(leftW, (Time.time < reloadUntil) ? 0f : 1f, dt * 6f);
				float wl = w * leftW * leftW * (3f - 2f * leftW);
				HandGrip.Curl(grip.left, KPistolL, wl);
				HandGrip.Hold(grip.left, item.TransformPoint(gripPoint + new Vector3(-0.03f, -0.02f, 0.005f)), ax, item.TransformDirection(new Vector3(-1f, -0.6f, 0f)), 0.03f, wl);
			}
			else if (gripKind == 4)
			{
				// épaulé : coude droit écarté vers l'extérieur, gauche vers le bas, sinon l'avant-bras droit passe devant l'œil
				float aimS = aimT * aimT * (3f - 2f * aimT);
				HandGrip.Curl(r, KRifleR, w);
				HandGrip.Hold(r, item.TransformPoint(gripPoint), item.TransformDirection(new Vector3(0f, 0.9f, 0.43f).normalized), item.TransformDirection(Vector3.right), gripRadius, w, rig.TransformDirection(new Vector3(1f, -0.25f, -0.2f)), aimS);
				leftW = Mathf.MoveTowards(leftW, (Time.time < reloadUntil) ? 0f : 1f, dt * 6f);
				float wl = w * leftW * leftW * (3f - 2f * leftW);
				HandGrip.Curl(grip.left, KRifleL, wl);
				HandGrip.Hold(grip.left, item.TransformPoint(gripPointL), item.TransformDirection(Vector3.forward), item.TransformDirection(new Vector3(-0.6f, -0.8f, 0f)), 0.03f, wl, rig.TransformDirection(new Vector3(-0.4f, -0.9f, 0f)), aimS);
			}
			else if (gripKind == 5)
			{
				// objet rond dans la paume, doigts refermés dessus : plus il est petit, plus ils se ferment
				float e = 0.3f + Mathf.Clamp((0.05f - gripRadius) * 4f, -0.1f, 0.15f);
				kBuf[0] = 0.35f + e;
				kBuf[1] = 0.45f + e;
				kBuf[2] = 0.45f + e;
				kBuf[3] = 0.5f + e;
				kBuf[4] = 0.55f + e;
				HandGrip.Curl(r, kBuf, w);
				HandGrip.Hold(r, item.TransformPoint(gripPoint), rig.TransformDirection(new Vector3(-0.7f, 0.4f, 0.6f).normalized), rig.TransformDirection(new Vector3(0f, -0.6f, -0.8f)), gripRadius, w);
			}
			else
			{
				float kk = Mathf.Clamp(0.95f - (gripRadius - 0.016f) * 8f, 0.55f, 1f);
				for (int i = 0; i < 5; i++)
				{
					kBuf[i] = kk;
				}
				HandGrip.Curl(r, kBuf, w);
				HandGrip.Hold(r, item.TransformPoint(gripPoint), rig.TransformDirection(GripAxis.normalized), rig.TransformDirection(GripBack), gripRadius, w);
			}
			if (r.shoulder != null)
			{
				lastShoulderOut = r.shoulder.localRotation;
			}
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
			if (realArms && !gunPose && item == null)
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
			}
			else
			{
				Use(duration);
			}
		}

		public void Recoil()
		{
			kickT = 0.12f;
			// arme légère : le canon se relève ; arme lourde : elle pousse dans l'épaule
			float w = motion.weight;
			float steady = 1f - 0.55f * aimT;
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
			string heldId = pc.Inventory.HeldId;
			if (heldId != itemId)
			{
				itemId = heldId;
				if (item != null)
				{
					UnityEngine.Object.Destroy(item.gameObject);
				}
				item = null;
				gripKind = 0;
				ItemDef itemDef = Items.Get(heldId);
				gunPose = itemDef != null && itemDef.kind == ItemKind.Gun;
				motion.weight = HandMotion.Weight(heldId, (itemDef != null) ? itemDef.kind : ItemKind.Resource);
				motion.Draw();
				oneHand = itemDef != null && !gunPose;
				if (realArms)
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
						if (gripKind != 0)
						{
							item.SetParent(rig, worldPositionStays: false);
							gripW = 1f;
							leftW = (gripKind == 3 || gripKind == 4) ? 1f : 0f;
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
			if (gestT > 0f)
			{
				GesturePose(1f - gestT / gestDur, out pos, out rot, out hideItem);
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
						PlayArm(clipRun, 0.3f);
					}
					else
					{
						PlayArm(clipGunIdle, 0.25f);
					}
				}
				else if (pc.IsRunning && !gunPose)
				{
					PlayArm(clipRun, 0.3f);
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
			if (!gunPose && item != null && (swingT > 0f || chargeK >= 0f || shoveT > 0f))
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
			Quaternion quaternion2 = ((useT > 0f) ? Quaternion.Euler(-40f * Mathf.Sin(Mathf.Clamp01(1f - useT) * MathF.PI), 30f, 0f) : Quaternion.identity);
			Vector3 vector4 = ((useT > 0f) ? (new Vector3(-0.12f, 0.08f, -0.05f) * Mathf.Sin(Mathf.Clamp01(1f - useT) * MathF.PI)) : Vector3.zero);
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
				leftArm.localScale = (oneHand ? (Vector3.one * 0.0001f) : Vector3.one);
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
			}
			else if (realArms && armsRoot != null)
			{
				gripW = 0f;
				armsRoot.localPosition = armsRootBase;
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
		}
	}
}
