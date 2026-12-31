using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	public class CharacterRig : MonoBehaviour
	{
		public Animation anim;

		public SkinnedMeshRenderer skin;

		public Transform head;

		public Transform neck;

		public Transform torso;

		public Transform armL;

		public Transform armR;

		public Transform foreArmL;

		public Transform foreArmR;

		public Transform fistR;

		public Transform hips;

		public bool zombiePose;

		[Tooltip("Réduit la tête (modèles à grosse tête) pour des proportions plus humaines")]
		public float headScale = 0.66f;

		public float zombieArms = 1f;

		public bool realistic;

		private string walk;

		private string run;

		private string idle;

		private string punch;

		private string hit;

		private string death;

		private string pickup;

		private string shoot;

		private string aim;

		private float fallT = -1f;

		private float oneShotUntil;

		private float phase;

		private bool dead;

		private readonly HashSet<Transform> hidden = new HashSet<Transform>();

		private readonly List<Material> instanceMats = new List<Material>();

		private float targetHeight;

		private bool fitted;

		private float minY;

		private float jumpUntil;

		private bool aiming;

		public bool Fitted => fitted;

		private CorpsPhysique corps;

		/// Vrai tant que la physique porte le corps.
		public bool EnChute => corps != null;

		public static CharacterRig Spawn(string model, Transform parent, float height, Action<Material> tint = null, string tenue = null, string civil = null)
		{
			GameObject gameObject = Lot.Charger<GameObject>("Characters/" + model);
			if (gameObject == null)
			{
				return null;
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, parent, worldPositionStays: false);
			gameObject2.name = "Modèle " + model;
			CharacterRig characterRig = gameObject2.AddComponent<CharacterRig>();
			characterRig.anim = gameObject2.GetComponent<Animation>();
			characterRig.skin = gameObject2.GetComponentInChildren<SkinnedMeshRenderer>();
			if (characterRig.anim == null || characterRig.skin == null)
			{
				UnityEngine.Object.Destroy(gameObject2);
				return null;
			}
			Material[] sharedMaterials = characterRig.skin.sharedMaterials;
			for (int i = 0; i < sharedMaterials.Length; i++)
			{
				string text = ((sharedMaterials[i] != null) ? sharedMaterials[i].name.Split(' ')[0].ToLowerInvariant() : "");
				Texture2D texture2D = ((tenue != null) ? Lot.Charger<Texture2D>("Characters/" + model + "_" + text + "_diff_" + tenue) : null) ?? Lot.Charger<Texture2D>("Characters/" + model + "_" + text + "_diff");
				if (!(texture2D == null))
				{
					Material material = Mats.Lit(Color.white, 0.22f);
					Mats.Albedo(material, texture2D);
					Mats.Normal(material, Lot.Charger<Texture2D>("Characters/" + model + "_" + text + "_normal"));
					material.name = text;
					sharedMaterials[i] = material;
					characterRig.realistic = true;
				}
			}
			if (civil != null)
			{
				sharedMaterials = characterRig.Civil(sharedMaterials, tenue, civil);
			}
			characterRig.skin.sharedMaterials = sharedMaterials;
			if (characterRig.realistic)
			{
				characterRig.headScale = 1f;
			}
			characterRig.skin.updateWhenOffscreen = false;
			characterRig.skin.shadowCastingMode = ShadowCastingMode.On;
			gameObject2.transform.localPosition = Vector3.zero;
			gameObject2.transform.localRotation = Quaternion.identity;
			gameObject2.transform.localScale = Vector3.one;
			Transform[] componentsInChildren = gameObject2.GetComponentsInChildren<Transform>();
			foreach (Transform transform in componentsInChildren)
			{
				switch (transform.name)
				{
				case "Head":
					characterRig.head = transform;
					break;
				case "Neck":
					characterRig.neck = transform;
					break;
				case "Torso":
					characterRig.torso = transform;
					break;
				case "Hips":
					characterRig.hips = transform;
					break;
				case "UpperArm.L":
					characterRig.armL = transform;
					break;
				case "UpperArm.R":
					characterRig.armR = transform;
					break;
				case "LowerArm.L":
					characterRig.foreArmL = transform;
					break;
				case "LowerArm.R":
					characterRig.foreArmR = transform;
					break;
				case "Fist.R":
					characterRig.fistR = transform;
					break;
				}
			}
			foreach (AnimationState item in characterRig.anim)
			{
				string text2 = item.name.ToLowerInvariant();
				if (text2.EndsWith("|walk"))
				{
					characterRig.walk = item.name;
				}
				else if (text2.EndsWith("|run"))
				{
					characterRig.run = item.name;
				}
				else if (text2.EndsWith("|idle"))
				{
					characterRig.idle = item.name;
				}
				else if (text2.EndsWith("|punch"))
				{
					characterRig.punch = item.name;
				}
				else if (text2.Contains("recievehit") || text2.Contains("receivehit"))
				{
					characterRig.hit = item.name;
				}
				else if (text2.EndsWith("|defeat") || text2.Contains("death"))
				{
					characterRig.death = item.name;
				}
				else if (text2.EndsWith("|pickup"))
				{
					characterRig.pickup = item.name;
				}
				else if (text2.EndsWith("|aim"))
				{
					characterRig.aim = item.name;
				}
				else if (text2.Contains("shoot"))
				{
					characterRig.shoot = item.name;
				}
			}
			foreach (AnimationState item2 in characterRig.anim)
			{
				item2.layer = 0;
			}
			if (characterRig.punch != null)
			{
				characterRig.anim[characterRig.punch].layer = 1;
			}
			if (characterRig.hit != null)
			{
				characterRig.anim[characterRig.hit].layer = 1;
			}
			if (characterRig.pickup != null)
			{
				characterRig.anim[characterRig.pickup].layer = 1;
			}
			if (characterRig.shoot != null)
			{
				characterRig.anim[characterRig.shoot].layer = 1;
			}
			if (characterRig.torso != null && characterRig.hips != null && characterRig.torso != characterRig.hips)
			{
				string[] array = new string[5] { characterRig.punch, characterRig.hit, characterRig.pickup, characterRig.shoot, characterRig.aim };
				foreach (string text3 in array)
				{
					if (text3 != null)
					{
						characterRig.anim[text3].AddMixingTransform(characterRig.torso, recursive: true);
					}
				}
			}
			if (tint != null)
			{
				Material[] materials = characterRig.skin.materials;
				Material[] array2 = materials;
				foreach (Material material2 in array2)
				{
					tint(material2);
					characterRig.instanceMats.Add(material2);
				}
				characterRig.skin.materials = materials;
			}
			characterRig.anim.cullingType = AnimationCullingType.AlwaysAnimate;
			if (characterRig.idle != null)
			{
				characterRig.anim.Play(characterRig.idle);
			}
			characterRig.targetHeight = height;
			characterRig.skin.enabled = false;
			characterRig.phase = UnityEngine.Random.value * 10f;
			return characterRig;
		}

		/// Habit de survivant : ni casque ni sac, un bonnet de laine et, au besoin, un foulard. « visage,bonnet[,foulard] »
		private Material[] Civil(Material[] garde, string tenue, string civil)
		{
			Mesh habit = Resources.Load<Mesh>("Characters/Soldat_Garde_civil");
			if (habit == null || garde.Length < 6)
			{
				return garde;
			}
			string[] c = civil.Split(',');
			Material peau = Matiere("civil_visage_" + c[0], 0.3f);
			List<Material> m = new List<Material> { garde[3], garde[4], peau, peau, Laine(c[1]) };
			// le pantalon ne va pas avec la veste
			string bas = tenue == "terre" || tenue == "ocre" ? "ardoise" : tenue == "ardoise" ? "ocre" : "terre";
			m[1] = Matiere("Soldat_Garde_m4_diff_" + bas, 0.22f);
			if (c.Length > 2)
			{
				m.Add(Laine(c[2]));
			}
			skin.sharedMesh = habit;
			return m.ToArray();
		}

		private static Material Matiere(string texture, float lisse)
		{
			Material m = Mats.Lit(Color.white, lisse);
			Mats.Albedo(m, Resources.Load<Texture2D>("Characters/" + texture));
			m.name = texture;
			return m;
		}

		private static Material Laine(string couleur)
		{
			Material m = Matiere("civil_maille_" + couleur, 0.06f);
			Mats.Normal(m, Resources.Load<Texture2D>("Characters/civil_maille_normal"), 0.9f);
			return m;
		}

		private void FitHeight(float height, float groundY)
		{
			float num = Measure(out var _);
			if (num > 0.0001f)
			{
				transform.localScale *= height / num;
			}
			Measure(out var local2);
			transform.position += Vector3.up * (groundY - minY);
			local2.Expand(local2.size.magnitude * 0.4f);
			skin.localBounds = local2;
			float Measure(out Bounds reference)
			{
				Mesh mesh = new Mesh();
				skin.BakeMesh(mesh);
				Vector3[] vertices = mesh.vertices;
				Transform transform = skin.transform;
				float num2 = float.MaxValue;
				float num3 = float.MinValue;
				bool flag = true;
				reference = default;
				Vector3[] array = vertices;
				foreach (Vector3 vector in array)
				{
					Vector3 position = transform.position + transform.rotation * vector;
					num2 = Mathf.Min(num2, position.y);
					num3 = Mathf.Max(num3, position.y);
					Vector3 vector2 = transform.InverseTransformPoint(position);
					if (flag)
					{
						reference = new Bounds(vector2, Vector3.zero);
						flag = false;
					}
					else
					{
						reference.Encapsulate(vector2);
					}
				}
				UnityEngine.Object.Destroy(mesh);
				minY = num2;
				return num3 - num2;
			}
		}

		private void OnDestroy()
		{
			foreach (Material instanceMat in instanceMats)
			{
				if (instanceMat != null)
				{
					UnityEngine.Object.Destroy(instanceMat);
				}
			}
		}

		public static Bounds MeasuredBounds(Renderer[] rends)
		{
			bool flag = true;
			Bounds result = default;
			Mesh mesh = new Mesh();
			foreach (Renderer renderer in rends)
			{
				if (renderer == null || !renderer.gameObject.activeInHierarchy)
				{
					continue;
				}
				if (renderer is SkinnedMeshRenderer skinnedMeshRenderer)
				{
					skinnedMeshRenderer.BakeMesh(mesh);
					Transform transform = skinnedMeshRenderer.transform;
					Vector3[] vertices = mesh.vertices;
					foreach (Vector3 vector in vertices)
					{
						Vector3 vector2 = transform.position + transform.rotation * vector;
						if (flag)
						{
							result = new Bounds(vector2, Vector3.zero);
							flag = false;
						}
						else
						{
							result.Encapsulate(vector2);
						}
					}
				}
				else if (flag)
				{
					result = renderer.bounds;
					flag = false;
				}
				else
				{
					result.Encapsulate(renderer.bounds);
				}
			}
			UnityEngine.Object.Destroy(mesh);
			return result;
		}

		public void Move(float speed, float baseSpeed = 1.4f)
		{
			if (dead || anim == null || Time.time < jumpUntil)
			{
				return;
			}
			if (speed > 2.6f && run != null)
			{
				anim[run].speed = Mathf.Clamp(speed / 4.2f, 0.6f, 1.6f);
				if (!anim.IsPlaying(run))
				{
					anim.CrossFade(run, 0.2f);
				}
			}
			else if (speed > 0.15f && walk != null)
			{
				anim[walk].speed = Mathf.Clamp(speed / baseSpeed, 0.4f, 2.6f);
				if (!anim.IsPlaying(walk))
				{
					anim.CrossFade(walk, 0.2f);
				}
			}
			else if (idle != null && !anim.IsPlaying(idle))
			{
				anim.CrossFade(idle, 0.3f);
			}
		}

		private void OneShot(string clip, float speed = 1f)
		{
			if (!dead && clip != null)
			{
				AnimationState animationState = anim[clip];
				animationState.speed = speed;
				animationState.weight = 1f;
				anim.Stop(clip);
				anim.CrossFade(clip, 0.08f);
				oneShotUntil = Time.time + animationState.length / speed;
			}
		}

		public void Attack()
		{
			OneShot(punch, 1.3f);
		}

		public void Hurt()
		{
			OneShot(hit, 1.4f);
		}

		public void PickUp()
		{
			OneShot(pickup, 1.6f);
		}

		public void Shoot()
		{
			OneShot(shoot, 1.5f);
		}

		public void ZombieArms()
		{
			if (aim != null && !(armL == null) && !(armR == null))
			{
				AnimationState animationState = anim[aim];
				animationState.layer = 2;
				animationState.AddMixingTransform(armL, recursive: true);
				animationState.AddMixingTransform(armR, recursive: true);
				animationState.wrapMode = WrapMode.ClampForever;
				animationState.weight = 1f;
				animationState.enabled = true;
				animationState.time = animationState.length;
			}
		}

		public void Jump()
		{
			if (dead || anim == null)
			{
				return;
			}
			string[] array = new string[2] { walk, run };
			foreach (string text in array)
			{
				if (text != null && anim.IsPlaying(text))
				{
					anim[text].speed = 0.12f;
					jumpUntil = Time.time + 0.55f;
				}
			}
		}

		public void Aim(bool on)
		{
			if (dead || shoot == null || on == aiming)
			{
				return;
			}
			aiming = on;
			AnimationState animationState = anim[shoot];
			animationState.wrapMode = ((!on) ? WrapMode.Once : WrapMode.ClampForever);
			if (on)
			{
				animationState.weight = 1f;
				if (!anim.IsPlaying(shoot))
				{
					animationState.time = animationState.length;
					anim.CrossFade(shoot, 0.15f);
				}
			}
			else
			{
				anim.Blend(shoot, 0f, 0.35f);
			}
		}

		public void Die()
		{
			if (!dead)
			{
				dead = true;
				if (death != null)
				{
					anim.Stop();
					anim[death].speed = UnityEngine.Random.Range(1.1f, 1.5f);
					anim.Play(death);
				}
				else
				{
					fallT = 0f;
				}
			}
		}

		/// Mort avec chute physique. Joue l'animation habituelle, et rend faux, si le squelette, la distance ou le nombre de corps ne s'y prêtent pas.
		public bool MourirPhysique(Transform racine, Vector3 vitesse)
		{
			if (dead)
			{
				return false;
			}
			corps = (fitted && anim != null) ? CorpsPhysique.Creer(this, racine, vitesse) : null;
			if (corps == null)
			{
				Die();
				return false;
			}
			dead = true;
			anim.enabled = false; // sinon l'animation reprend les os
			return true;
		}

		/// Pousse un corps en train de tomber (vitesse en m/s, déjà réglée selon le coup).
		public void Elan(Vector3 point, Vector3 elan)
		{
			if (corps != null)
			{
				corps.Elan(point, elan);
			}
		}

		public void SetVisible(bool shadowsOnly)
		{
			if (skin != null)
			{
				skin.shadowCastingMode = ((!shadowsOnly) ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly);
			}
		}

		private void LateUpdate()
		{
			if (!fitted)
			{
				fitted = true;
				transform.localPosition = Vector3.zero;
				FitHeight(targetHeight, (transform.parent != null) ? transform.parent.position.y : transform.position.y);
				skin.enabled = true;
				anim.cullingType = AnimationCullingType.BasedOnRenderers;
			}
			if (corps != null && !corps.Appliquer())
			{
				corps = null; // figé : les os gardent leur dernière pose
			}
			if (zombiePose && !dead && torso != null && skin.isVisible)
			{
				float num = Time.time + phase;
				torso.localRotation *= Quaternion.Euler(14f + Mathf.Sin(num * 1.3f) * 3f, 0f, Mathf.Sin(num * 0.7f) * 5f);
				if (neck != null)
				{
					neck.localRotation *= Quaternion.Euler(8f, Mathf.Sin(num * 0.5f) * 10f, 18f + Mathf.Sin(num * 1.7f) * 6f);
				}
				if (Time.time > oneShotUntil && zombieArms > 0f)
				{
					if (armL != null)
					{
						armL.localRotation = Quaternion.Slerp(armL.localRotation, armL.localRotation * Quaternion.Euler(0f, 0f, -70f + Mathf.Sin(num * 2.1f) * 6f), zombieArms);
					}
					if (armR != null)
					{
						armR.localRotation = Quaternion.Slerp(armR.localRotation, armR.localRotation * Quaternion.Euler(0f, 0f, 70f + Mathf.Sin(num * 1.9f) * 6f), zombieArms);
					}
				}
			}
			if (fallT >= 0f && fallT < 1f)
			{
				fallT = Mathf.Min(1f, fallT + Time.deltaTime * 1.6f);
				transform.localRotation = Quaternion.Euler(-86f * fallT * fallT, 0f, 0f);
				if (idle != null)
				{
					anim[idle].speed = 1f - fallT;
				}
			}
			if (head != null && !hidden.Contains(head) && !realistic)
			{
				head.localScale = Vector3.one * headScale;
			}
			foreach (Transform item in hidden)
			{
				if (item != null)
				{
					item.localScale = Vector3.one * 0.0005f;
				}
			}
		}

		public bool IsSevered(Transform bone)
		{
			if (bone != null)
			{
				return hidden.Contains(bone);
			}
			return false;
		}

		public void HideBone(Transform bone)
		{
			if (bone != null)
			{
				hidden.Add(bone);
				Detacher(bone);
			}
		}

		private void Detacher(Transform bone)
		{
			if (corps != null)
			{
				corps.Retirer(bone);
			}
		}

		public void Revive()
		{
			if (corps != null)
			{
				corps.Annuler();
				corps = null;
			}
			if (anim != null)
			{
				anim.enabled = true;
			}
			dead = false;
			hidden.Clear();
			fallT = -1f;
			transform.localRotation = Quaternion.identity;
			if (anim != null)
			{
				anim.Stop();
				if (idle != null)
				{
					anim.Play(idle);
				}
			}
		}

		public Transform NearestLimb(Vector3 point, out float distance)
		{
			Transform result = null;
			distance = float.MaxValue;
			Transform[] array = new Transform[5] { head, foreArmL, foreArmR, armL, armR };
			foreach (Transform transform in array)
			{
				if (!(transform == null) && !hidden.Contains(transform))
				{
					float num = Vector3.Distance(transform.position, point);
					if (num < distance)
					{
						distance = num;
						result = transform;
					}
				}
			}
			return result;
		}

		private static long Arete(int a, int b)
		{
			return (a < b) ? (((long)a << 32) | (uint)b) : (((long)b << 32) | (uint)a);
		}

		public GameObject Sever(Transform bone, Vector3 impulse)
		{
			if (bone == null || skin == null || hidden.Contains(bone))
			{
				return null;
			}
			Mesh sharedMesh = skin.sharedMesh;
			if (!sharedMesh.isReadable)
			{
				hidden.Add(bone);
				Detacher(bone);
				return null;
			}
			HashSet<int> hashSet = new HashSet<int>();
			Transform[] bones = skin.bones;
			for (int i = 0; i < bones.Length; i++)
			{
				if (bones[i] != null && (bones[i] == bone || bones[i].IsChildOf(bone)))
				{
					hashSet.Add(i);
				}
			}
			Mesh mesh = new Mesh();
			skin.BakeMesh(mesh);
			Vector3[] vertices = mesh.vertices;
			Vector3[] normals = mesh.normals;
			BoneWeight[] boneWeights = sharedMesh.boneWeights;
			Transform transform = skin.transform;
			Dictionary<int, int> dictionary = new Dictionary<int, int>();
			List<Vector3> list = new List<Vector3>();
			List<Vector3> list2 = new List<Vector3>();
			// texture et relief d'origine : sans eux le membre n'a qu'une couleur unie
			Vector2[] uv = sharedMesh.uv;
			Vector4[] tangents = mesh.tangents;
			List<Vector2> uvs = new List<Vector2>();
			List<Vector4> tans = new List<Vector4>();
			Dictionary<Vector3, int> soudes = new Dictionary<Vector3, int>();
			int[] soude = new int[vertices.Length];
			for (int i = 0; i < vertices.Length; i++)
			{
				if (!soudes.TryGetValue(vertices[i], out soude[i]))
				{
					soude[i] = soudes[vertices[i]] = soudes.Count;
				}
			}
			HashSet<long> dehors = new HashSet<long>();
			List<int> bords = new List<int>();
			List<List<int>> list3 = new List<List<int>>();
			List<Material> list4 = new List<Material>();
			Vector3 position = bone.position;
			for (int j = 0; j < sharedMesh.subMeshCount; j++)
			{
				int[] triangles = sharedMesh.GetTriangles(j);
				List<int> list5 = new List<int>();
				for (int k = 0; k < triangles.Length; k += 3)
				{
					bool flag = true;
					for (int l = 0; l < 3; l++)
					{
						BoneWeight boneWeight = boneWeights[triangles[k + l]];
						if (!hashSet.Contains(boneWeight.boneIndex0) || boneWeight.weight0 < 0.5f)
						{
							flag = false;
							break;
						}
					}
					if (!flag)
					{
						for (int l = 0; l < 3; l++)
						{
							dehors.Add(Arete(soude[triangles[k + l]], soude[triangles[k + (l + 1) % 3]]));
						}
						continue;
					}
					bords.Add(triangles[k]);
					bords.Add(triangles[k + 1]);
					bords.Add(triangles[k + 2]);
					for (int m = 0; m < 3; m++)
					{
						int num = triangles[k + m];
						if (!dictionary.TryGetValue(num, out var value))
						{
							value = (dictionary[num] = list.Count);
							list.Add(transform.position + transform.rotation * vertices[num] - position);
							list2.Add((transform.rotation * normals[num]).normalized);
							uvs.Add(uv.Length > num ? uv[num] : Vector2.zero);
							Vector4 tg = tangents.Length > num ? tangents[num] : new Vector4(1f, 0f, 0f, 1f);
							Vector3 td = transform.rotation * new Vector3(tg.x, tg.y, tg.z);
							tans.Add(new Vector4(td.x, td.y, td.z, tg.w));
						}
						list5.Add(value);
					}
				}
				if (list5.Count > 0)
				{
					list3.Add(list5);
					// copie : la matière du corps est détruite avec lui, le membre lui survit
					list4.Add(new Material(skin.sharedMaterials[Mathf.Min(j, skin.sharedMaterials.Length - 1)]));
				}
			}
			UnityEngine.Object.Destroy(mesh);
			hidden.Add(bone);
			Detacher(bone);
			Gore.Stump((bone.parent != null) ? bone.parent : bone, bone.position);
			if (list.Count < 3)
			{
				return null;
			}
			// la coupe : on referme le trou, sinon le membre est creux
			List<int> coupe = new List<int>();
			Vector3 milieu = Vector3.zero;
			for (int i = 0; i < bords.Count; i += 3)
			{
				for (int l = 0; l < 3; l++)
				{
					int a = bords[i + l], b = bords[i + (l + 1) % 3];
					if (dehors.Contains(Arete(soude[a], soude[b])))
					{
						coupe.Add(dictionary[b]);
						coupe.Add(dictionary[a]);
						milieu += list[dictionary[a]] + list[dictionary[b]];
					}
				}
			}
			if (coupe.Count >= 6)
			{
				milieu /= coupe.Count;
				Vector3 centre = Vector3.zero;
				foreach (Vector3 p in list)
				{
					centre += p;
				}
				Vector3 face = (milieu - centre / list.Count).normalized;
				List<int> chair = new List<int>();
				int depart = list.Count;
				list.Add(milieu);
				foreach (int p in coupe)
				{
					list.Add(list[p]);
				}
				for (int i = 0; i < coupe.Count; i += 2)
				{
					chair.Add(depart + 1 + i);
					chair.Add(depart + 2 + i);
					chair.Add(depart);
				}
				for (int i = 0; i <= coupe.Count; i++)
				{
					list2.Add(face);
					uvs.Add(Vector2.zero);
					tans.Add(new Vector4(1f, 0f, 0f, 1f));
				}
				list3.Add(chair);
				list4.Add(Mats.Lit(new Color(0.16f, 0.02f, 0.015f), 0.45f));
			}
			Mesh mesh2 = new Mesh
			{
				name = "Membre"
			};
			mesh2.SetVertices(list);
			mesh2.SetNormals(list2);
			mesh2.SetUVs(0, uvs);
			mesh2.SetTangents(tans);
			mesh2.subMeshCount = list3.Count;
			for (int n = 0; n < list3.Count; n++)
			{
				mesh2.SetTriangles(list3[n], n);
			}
			mesh2.RecalculateBounds();
			GameObject gameObject = new GameObject("Membre arraché");
			gameObject.transform.position = position;
			gameObject.AddComponent<MeshFilter>().sharedMesh = mesh2;
			gameObject.AddComponent<MeshRenderer>().sharedMaterials = list4.ToArray();
			BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
			boxCollider.center = mesh2.bounds.center;
			boxCollider.size = Vector3.Max(mesh2.bounds.size, Vector3.one * 0.08f);
			Rigidbody rigidbody = gameObject.AddComponent<Rigidbody>();
			rigidbody.mass = 3f;
			rigidbody.linearDamping = 0.2f;
			rigidbody.angularDamping = 0.5f;
			rigidbody.AddForce(impulse, ForceMode.VelocityChange);
			rigidbody.AddTorque(UnityEngine.Random.insideUnitSphere * 6f, ForceMode.VelocityChange);
			Gib gib = gameObject.AddComponent<Gib>();
			gib.mesh = mesh2;
			gib.mats = list4;
			return gameObject;
		}
	}
}
