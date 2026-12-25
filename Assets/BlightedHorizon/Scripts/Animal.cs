using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	public class Animal : NetworkBehaviour
	{
		public static readonly List<Animal> All = new List<Animal>();

		public static readonly string[] Kinds = new string[4] { "biche", "cerf", "sanglier", "loup" };

		private readonly NetworkVariable<byte> kind = new NetworkVariable<byte>(0);

		private readonly NetworkVariable<bool> deadVar = new NetworkVariable<bool>(value: false);

		private readonly NetworkVariable<bool> skinned = new NetworkVariable<bool>(value: false);

		private readonly NetworkVariable<float> speedVar = new NetworkVariable<float>(0f);

		private readonly NetworkVariable<bool> attackVar = new NetworkVariable<bool>(value: false);

		private readonly NetworkVariable<bool> stalkVar = new NetworkVariable<bool>(value: false);

		// broute : décidé par le serveur, sinon les autres joueurs ne voient jamais l'animal manger
		private readonly NetworkVariable<bool> eatVar = new NetworkVariable<bool>(value: false);

		private float health;

		private float fallT = -1f;

		private float wanderT;

		private float fleeT;

		private float attackT;

		private float vy;

		private float stepT;

		private float sentSpeed = -1f;

		private float calmT;

		private Vector3 goal;

		private Vector3 threat;

		private bool charging;

		private byte pendingKind;

		private Animation anim;

		private string clipIdle;

		private string clipWalk;

		private string clipRun;

		private string clipDie;

		private string clipEat;

		private string clipAttack;

		private string clipCreep;

		private Transform model;

		private CapsuleCollider body;

		private Quaternion modelRot = Quaternion.identity;

		private Vector3 modelPos;

		private float cryT = 10f;

		// allure du clip de marche (m/s au sol à vitesse 1, mesurée sur les modèles) ; 0 : inconnue
		private float walkPace;

		private float detourT;

		private float detourAngle = 70f;

		public string Kind => Kinds[kind.Value % Kinds.Length];

		public bool Dead => deadVar.Value;

		public bool Skinned => skinned.Value;

		public bool Aggressive
		{
			get
			{
				if (!(Kind == "sanglier"))
				{
					return Kind == "loup";
				}
				return true;
			}
		}

		public bool Predator => Kind == "loup";

		public string Label
		{
			get
			{
				if (!(Kind == "biche"))
				{
					if (!(Kind == "cerf"))
					{
						if (!(Kind == "loup"))
						{
							return "le sanglier";
						}
						return "le loup";
					}
					return "le cerf";
				}
				return "la biche";
			}
		}

		private float MaxHealth
		{
			get
			{
				if (!(Kind == "sanglier"))
				{
					if (!(Kind == "cerf"))
					{
						if (!(Kind == "loup"))
						{
							return 90f;
						}
						return 75f;
					}
					return 130f;
				}
				return 160f;
			}
		}

		private float Height
		{
			get
			{
				if (!(Kind == "sanglier"))
				{
					if (!(Kind == "cerf"))
					{
						if (!(Kind == "loup"))
						{
							return 1.45f;
						}
						return 0.9f;
					}
					return 2.3f;
				}
				return 0.95f;
			}
		}

		private float WalkSpeed
		{
			get
			{
				if (!(Kind == "sanglier"))
				{
					if (!(Kind == "loup"))
					{
						return 1.5f;
					}
					return 1.6f;
				}
				return 1.3f;
			}
		}

		private float RunSpeed
		{
			get
			{
				if (!(Kind == "sanglier"))
				{
					if (!(Kind == "loup"))
					{
						return 9.5f;
					}
					return 8.2f;
				}
				return 6.5f;
			}
		}

		public void Setup(byte k)
		{
			pendingKind = k;
		}

		public override void OnNetworkSpawn()
		{
			if (IsServer)
			{
				kind.Value = pendingKind;
				health = MaxHealth;
				goal = transform.position;
			}
			All.Add(this);
			BuildModel();
			NetworkVariable<bool> networkVariable = deadVar;
			networkVariable.OnValueChanged = (NetworkVariable<bool>.OnValueChangedDelegate)Delegate.Combine(networkVariable.OnValueChanged, (NetworkVariable<bool>.OnValueChangedDelegate)((bool a, bool b) =>
			{
				if (b)
				{
					DieVisual();
				}
			}));
			if (Dead)
			{
				DieVisual();
				FreezeDead();
			}
			NetworkVariable<bool> networkVariable2 = skinned;
			networkVariable2.OnValueChanged = (NetworkVariable<bool>.OnValueChangedDelegate)Delegate.Combine(networkVariable2.OnValueChanged, (NetworkVariable<bool>.OnValueChangedDelegate)((bool a, bool b) =>
			{
				if (b && model != null)
				{
					model.gameObject.SetActive(value: false);
				}
			}));
			if (Skinned && model != null)
			{
				model.gameObject.SetActive(value: false);
			}
		}

		public override void OnNetworkDespawn()
		{
			All.Remove(this);
		}

		private void BuildModel()
		{
			string text = ((Kind == "biche") ? "cerf" : Kind);
			GameObject gameObject = (Kenney.On ? Resources.Load<GameObject>("Animals/Q/" + Kind) : null);
			GameObject gameObject2 = ((gameObject != null) ? gameObject : Resources.Load<GameObject>("Animals/" + text + "/" + text));
			if (gameObject2 == null)
			{
				return;
			}
			GameObject gameObject3 = UnityEngine.Object.Instantiate(gameObject2, base.transform, worldPositionStays: false);
			model = gameObject3.transform;
			gameObject3.name = "Modèle";
			if (gameObject != null)
			{
				Renderer[] componentsInChildren = gameObject3.GetComponentsInChildren<Renderer>();
				foreach (Renderer renderer in componentsInChildren)
				{
					Material[] sharedMaterials = renderer.sharedMaterials;
					for (int j = 0; j < sharedMaterials.Length; j++)
					{
						sharedMaterials[j] = Kenney.ColorMat("Q_Animaux", sharedMaterials[j]);
					}
					renderer.sharedMaterials = sharedMaterials;
					renderer.shadowCastingMode = ShadowCastingMode.On;
					if (renderer is SkinnedMeshRenderer skinnedMeshRenderer)
					{
						skinnedMeshRenderer.updateWhenOffscreen = true;
					}
				}
			}
			else
			{
				Transform transform = null;
				Transform[] componentsInChildren2 = gameObject3.GetComponentsInChildren<Transform>();
				foreach (Transform transform2 in componentsInChildren2)
				{
					if (transform2.name.ToLowerInvariant().Contains("head") && transform2.GetComponent<Renderer>() == null)
					{
						transform = transform2;
						break;
					}
				}
				if (transform != null)
				{
					MeshRenderer[] componentsInChildren3 = gameObject3.GetComponentsInChildren<MeshRenderer>();
					foreach (MeshRenderer meshRenderer in componentsInChildren3)
					{
						string text2 = meshRenderer.name.ToLowerInvariant();
						if (text2.Contains("horn") || text2.Contains("chifre") || text2.Contains("antler"))
						{
							meshRenderer.transform.SetParent(transform, worldPositionStays: true);
						}
					}
				}
				Texture2D[] array = Resources.LoadAll<Texture2D>("Animals/" + text);
				Renderer[] componentsInChildren;
				if (Kind == "biche")
				{
					componentsInChildren = gameObject3.GetComponentsInChildren<Renderer>();
					foreach (Renderer renderer2 in componentsInChildren)
					{
						string text3 = renderer2.name.ToLowerInvariant();
						if (text3.Contains("horn") || text3.Contains("chifre"))
						{
							renderer2.gameObject.SetActive(value: false);
							UnityEngine.Object.Destroy(renderer2.gameObject);
						}
					}
				}
				componentsInChildren = gameObject3.GetComponentsInChildren<Renderer>();
				foreach (Renderer renderer3 in componentsInChildren)
				{
					Material[] sharedMaterials2 = renderer3.sharedMaterials;
					for (int k = 0; k < sharedMaterials2.Length; k++)
					{
						string text4 = ((sharedMaterials2[k] != null) ? sharedMaterials2[k].name.ToLowerInvariant().Split(' ')[0] : "");
						Texture2D tex = null;
						Texture2D tex2 = null;
						Texture2D[] array2 = array;
						foreach (Texture2D texture2D in array2)
						{
							string text5 = texture2D.name.ToLowerInvariant();
							if ((text4.Length > 0 && text5.Contains(text4)) || (array.Length <= 2 && text5.EndsWith("_diff")))
							{
								if (text5.Contains("normal"))
								{
									tex2 = texture2D;
								}
								else
								{
									tex = texture2D;
								}
							}
						}
						Color value;
						if (text4.Contains("eye"))
						{
							value = new Color(0.05f, 0.04f, 0.03f);
						}
						else if (text4.Contains("claw"))
						{
							value = new Color(0.12f, 0.1f, 0.08f);
						}
						else
						{
							value = (text4.Contains("teeth") ? new Color(0.75f, 0.7f, 0.6f) : Color.white);
						}
						Material material = Mats.Lit(value, text4.Contains("eye") ? 0.8f : 0.2f);
						Mats.Albedo(material, tex);
						Mats.Normal(material, tex2, 0.8f);
						material.name = Kind + " " + text4;
						sharedMaterials2[k] = material;
						if (text4.Contains("fur"))
						{
							Mats.Cutout(material, 0.35f);
						}
					}
					renderer3.sharedMaterials = sharedMaterials2;
					renderer3.shadowCastingMode = ShadowCastingMode.On;
					if (renderer3 is SkinnedMeshRenderer skinnedMeshRenderer2)
					{
						skinnedMeshRenderer2.updateWhenOffscreen = true;
					}
				}
			}
			Renderer[] componentsInChildren4 = gameObject3.GetComponentsInChildren<Renderer>();
			if (componentsInChildren4.Length != 0)
			{
				Bounds bounds = CharacterRig.MeasuredBounds(componentsInChildren4);
				if (bounds.size.y > 0.001f)
				{
					model.localScale *= Height / bounds.size.y;
				}
				bounds = CharacterRig.MeasuredBounds(componentsInChildren4);
				model.position += Vector3.up * (base.transform.position.y - bounds.min.y);
				Quaternion rotation = base.transform.rotation;
				base.transform.rotation = Quaternion.identity;
				Transform transform3 = null;
				Transform[] componentsInChildren2 = gameObject3.GetComponentsInChildren<Transform>();
				foreach (Transform transform4 in componentsInChildren2)
				{
					if (transform4.name.ToLowerInvariant().Contains("head") && transform4.GetComponent<Renderer>() == null)
					{
						transform3 = transform4;
						break;
					}
				}
				Vector3 vector = ((transform3 != null) ? base.transform.InverseTransformPoint(transform3.position) : Vector3.zero);
				vector.y = 0f;
				if (vector.sqrMagnitude > 0.01f)
				{
					model.RotateAround(base.transform.position, Vector3.up, (0f - Mathf.Atan2(vector.x, vector.z)) * 57.29578f);
				}
				else if (bounds.size.x > bounds.size.z * 1.2f)
				{
					model.localRotation = Quaternion.Euler(0f, 90f, 0f) * model.localRotation;
				}
				bounds = CharacterRig.MeasuredBounds(componentsInChildren4);
				Vector3 vector2 = base.transform.InverseTransformPoint(bounds.center);
				base.transform.rotation = rotation;
				modelRot = model.localRotation;
				modelPos = model.localPosition;
				if (Kind == "loup" && !Kenney.On && (clipAttack == null || clipDie == null)) gestes = GestesLoup.Creer(model);
				body = base.gameObject.AddComponent<CapsuleCollider>();
				body.direction = 2;
				body.radius = Height * 0.32f;
				body.height = bounds.size.z * 0.9f;
				body.center = new Vector3(vector2.x, Height * 0.55f, vector2.z);
			}
			anim = gameObject3.GetComponentInChildren<Animation>();
			if (anim != null)
			{
				foreach (AnimationState item in anim)
				{
					string text6 = item.clip.name.ToLowerInvariant();
					if (text6.Contains("run"))
					{
						clipRun = item.name;
					}
					else if (text6.Contains("walk"))
					{
						clipWalk = item.name;
					}
					else if (text6.Contains("die"))
					{
						if (clipDie == null)
						{
							clipDie = item.name;
						}
					}
					else if (text6.Contains("creep"))
					{
						clipCreep = item.name;
					}
					else if (text6.Contains("eat"))
					{
						clipEat = item.name;
					}
					else if (text6.Contains("attack"))
					{
						clipAttack = item.name;
					}
					else if (text6.EndsWith("idle.000") || text6.EndsWith("idle"))
					{
						if (clipIdle == null)
						{
							clipIdle = item.name;
						}
					}
					else if ((text6.Contains("default") || text6.Contains("stand")) && clipIdle == null)
					{
						clipIdle = item.name;
					}
				}
			}
			if (clipWalk == null)
			{
				clipWalk = clipRun;
			}
			if (clipRun == null)
			{
				clipRun = clipWalk;
			}
			if (gameObject == null)
			{
				walkPace = Kind == "sanglier" ? 0.58f : Kind == "loup" ? 1.12f : Kind == "cerf" ? 2.45f : 1.55f;
			}
			if (anim != null && clipDie != null)
			{
				anim[clipDie].wrapMode = WrapMode.ClampForever;
			}
			if (clipIdle == null)
			{
				clipIdle = clipEat;
			}
			if (anim != null && clipIdle != null)
			{
				anim.Play(clipIdle);
			}
		}

		private void DieVisual()
		{
			if (clipDie != null)
			{
				Play(clipDie, 0.15f, 1f);
			}
			else if (fallT < 0f)
			{
				fallT = 0f;
				// sans clip de mort, la course ou l'attaque en boucle continuerait sur le cadavre
				Play(clipIdle, 0.2f, 1f);
			}
		}

		// animal déjà mort à l'arrivée d'un joueur : directement dans sa pose finale
		private void FreezeDead()
		{
			if (clipDie != null)
			{
				if (anim != null)
				{
					anim.Play(clipDie);
					anim[clipDie].normalizedTime = 1f;
				}
				return;
			}
			fallT = 1f;
			if (anim != null && clipIdle != null)
			{
				anim[clipIdle].speed = 0f;
			}
		}

		private void Play(string clip, float fade, float speed)
		{
			if (!(anim == null) && clip != null)
			{
				anim[clip].speed = speed;
				if (!anim.IsPlaying(clip))
				{
					anim.CrossFade(clip, fade);
				}
			}
		}

		public void Hit(float damage, Vector3 point, Vector3 dir)
		{
			HitRpc(damage, point, dir);
		}

		[Rpc(SendTo.Server)]
		private void HitRpc(float damage, Vector3 point, Vector3 dir, RpcParams p = default(RpcParams))
		{
			if (Dead)
			{
				return;
			}
			float num = ((NetGame.I != null) ? NetGame.I.ValidateHit(p.Receive.SenderClientId, damage, point, transform, Height, out var _) : damage);
			if (!(num < 0f))
			{
				Blesser(num, point, dir);
			}
		}

		// piège, explosion, feu : dégâts décidés par le serveur, sans contrôle d'arme ni de distance
		public void HitServeur(float damage, Vector3 point, Vector3 dir)
		{
			if (IsServer && !Dead)
			{
				Blesser(damage, point, dir);
			}
		}

		private void Blesser(float damage, Vector3 point, Vector3 dir)
		{
			{
				health -= damage;
				HitFxRpc(point, dir);
				PlayerController playerController = GameManager.I.NearestPlayer(transform.position, out var _);
				threat = ((playerController != null) ? playerController.transform.position : (point - dir * 10f));
				if (Predator && health < MaxHealth * 0.3f)
				{
					charging = false;
					fleeT = 25f;
				}
				else if (Aggressive)
				{
					charging = true;
					AlertPack();
				}
				else
				{
					fleeT = 12f;
				}
				if (health <= 0f)
				{
					deadVar.Value = true;
					speedVar.Value = 0f;
					StartCoroutine(Rot());
				}
			}
		}

		[Rpc(SendTo.Everyone)]
		private void HitFxRpc(Vector3 point, Vector3 dir)
		{
			Gore.Burst(point, dir, 25, 2.5f);
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("HitBody", point, 0.7f, 15f);
			}
		
		}

		private IEnumerator Rot()
		{
			yield return new WaitForSeconds(600f);
			if (IsSpawned)
			{
				NetworkObject.Despawn();
			}
		}

		[Rpc(SendTo.Server)]
		public void SkinRpc(bool blade, RpcParams p = default(RpcParams))
		{
			if (Dead && !Skinned)
			{
				skinned.Value = true;
				int num = ((Kind == "cerf") ? 5 : ((Kind == "sanglier") ? 4 : ((Kind == "loup") ? 2 : 3))) + (blade ? 2 : 0);
				int num2 = ((Kind == "sanglier" || Kind == "loup") ? 2 : 3) + (blade ? 1 : 0);
				int num3 = ((Kind == "cerf") ? 12 : ((Kind == "sanglier") ? 9 : ((Kind == "loup") ? 6 : 8))) + (blade ? 4 : 0);
				int num4 = ((Kind == "sanglier") ? 10 : ((Kind == "cerf") ? 8 : 5)) + (blade ? 3 : 0);
				NetGame.GiveTo(p.Receive.SenderClientId, "viande_crue:" + num + ";peau:" + num2 + ";os:" + num3 + ";graisse:" + num4 + ";");
				SkinFxRpc();
				StartCoroutine(DespawnSoon());
			}
		
		}

		[Rpc(SendTo.Everyone)]
		private void SkinFxRpc()
		{
			Gore.Burst(transform.position + Vector3.up * 0.4f, Vector3.up, 40, 2f);
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Splat", transform.position, 0.8f, 15f);
			}
		
		}

		private GestesLoup gestes;

		// morsure et chute du loup : le modèle n'a pas ces mouvements, ils s'ajoutent aux os après l'animation de repos
		private void LateUpdate()
		{
			if (gestes != null && model != null && IsSpawned) gestes.Appliquer(transform, Dead ? 0f : (attackVar.Value ? 1f : 0f), fallT, Time.deltaTime);
		}

		private IEnumerator DespawnSoon()
		{
			yield return new WaitForSeconds(3f);
			if (IsSpawned)
			{
				NetworkObject.Despawn();
			}
		}

		public void Remove()
		{
			if (IsServer && IsSpawned)
			{
				NetworkObject.Despawn();
			}
		}

		private void Update()
		{
			GameManager i = GameManager.I;
			if (i == null || !i.Ready || !IsSpawned)
			{
				return;
			}
			float deltaTime = Time.deltaTime;
			if (fallT >= 0f && model != null)
			{
				if (fallT < 1f)
				{
					fallT = Mathf.Min(1f, fallT + deltaTime * 2f);
					if (clipIdle != null && anim != null)
					{
						anim[clipIdle].speed = 1f - fallT;
					}
				}
				model.localRotation = Quaternion.Euler(0f, 0f, 88f * fallT * fallT) * modelRot;
				model.localPosition = modelPos + Vector3.up * (Height * (gestes != null ? 0.15f : 0.22f) * fallT);
			}
			if (!Dead)
			{
				float value = speedVar.Value;
				if (attackVar.Value && clipAttack != null)
				{
					Play(clipAttack, 0.1f, 1.2f);
				}
				else if (attackVar.Value)
				{
					if (gestes != null) { Play(clipIdle, 0.12f, 1.4f); }
					else { Play(clipRun, 0.1f, 0.7f); }
				}
				else if (stalkVar.Value && clipCreep != null && value > 0.2f)
				{
					Play(clipCreep, 0.3f, Mathf.Clamp(value / ((walkPace > 0f) ? 1.6f : 1.1f), 0.5f, 1.5f));
				}
				else if (value > 3f)
				{
					Play(clipRun, 0.2f, Mathf.Clamp(value / RunSpeed * 1.2f, 0.6f, 1.6f));
				}
				else if (value > 0.2f)
				{
					Play(clipWalk, 0.25f, (clipWalk == clipRun) ? Mathf.Clamp(value / RunSpeed * 1.4f, 0.3f, 0.8f) : ((walkPace > 0f) ? Mathf.Clamp(value / walkPace, 0.5f, 2.4f) : 1f));
				}
				else
				{
					Play((eatVar.Value && clipEat != null) ? clipEat : clipIdle, 0.4f, 1f);
				}
				stepT -= value * deltaTime;
				if (stepT <= 0f && value > 0.5f)
				{
					stepT = ((Kind == "sanglier" || Kind == "loup") ? 0.9f : 1.6f);
					if (Predator)
					{
						stepT = 99f;
					}
					if (GameAudio.I != null && !Predator)
					{
						GameAudio.I.Step(transform.position, i.world.BiomeAt(transform.position.x, transform.position.z), water: false, (value > 3f) ? 0.5f : 0.25f, 18f);
					}
				}
			}
			if (IsServer && !Dead)
			{
				Think(i, deltaTime);
			}
		}

		private void Think(GameManager gm, float dt)
		{
			Vector3 position = transform.position;
			PlayerController playerController = gm.NearestPlayer(position, out var dist);
			float num;
			if (playerController == null)
			{
				num = 0f;
			}
			else if (playerController.IsCrouching)
			{
				num = 9f;
			}
			else
			{
				num = (playerController.IsRunning ? 35f : 22f);
			}
			if (Predator)
			{
				num = ((playerController != null && playerController.IsCrouching) ? 14f : 32f) * (gm.cycle.IsNight ? 1.4f : 1f);
			}
			if (playerController != null && dist < num && fleeT <= 0f)
			{
				threat = playerController.transform.position;
				if (Predator)
				{
					if (!charging)
					{
						charging = true;
						AlertPack();
						CryRpc(0);
					}
				}
				else if (Aggressive)
				{
					if (dist < 7f && !charging)
					{
						charging = true;
						CryRpc(2);
					}
				}
				else
				{
					fleeT = Mathf.Max(fleeT, 6f);
				}
			}
			if (Predator && charging && playerController != null && dist < 11f)
			{
				foreach (Deployable item in Deployable.All)
				{
					if (item != null && item.Kind == "feu" && item.active.Value && Vector3.Distance(item.transform.position, playerController.transform.position) < 7f)
					{
						charging = false;
						fleeT = 5f;
						threat = item.transform.position;
						break;
					}
				}
			}
			fleeT -= dt;
			calmT -= dt;
			cryT -= dt;
			if (cryT <= 0f)
			{
				cryT = 12f + UnityEngine.Random.value * 30f;
				if (Predator && !charging && gm.cycle.IsNight && UnityEngine.Random.value < 0.5f)
				{
					CryRpc(1);
				}
				else if (Kind == "sanglier" && UnityEngine.Random.value < 0.6f)
				{
					CryRpc(2);
				}
			}
			Vector3 vector;
			float num2;
			if (charging && playerController != null && !playerController.Stats.IsDead)
			{
				vector = playerController.transform.position - position;
				vector.y = 0f;
				bool flag = Predator && vector.magnitude > 13f;
				if (stalkVar.Value != flag)
				{
					stalkVar.Value = flag;
				}
				if (vector.magnitude < 1.6f)
				{
					num2 = 0f;
					attackT -= dt;
					if (!attackVar.Value)
					{
						attackVar.Value = true;
					}
					if (attackT <= 0f)
					{
						attackT = (Predator ? 0.9f : 1.1f);
						playerController.Stats.HurtRpc(Predator ? 10f : 14f);
					}
				}
				else
				{
					num2 = (flag ? 1.2f : RunSpeed);
					if (attackVar.Value)
					{
						attackVar.Value = false;
					}
				}
				if (dist > (Predator ? 60f : 30f))
				{
					charging = false;
				}
			}
			else if (fleeT > 0f)
			{
				if (stalkVar.Value)
				{
					stalkVar.Value = false;
				}
				if (attackVar.Value)
				{
					attackVar.Value = false;
				}
				vector = position - threat;
				vector.y = 0f;
				num2 = RunSpeed;
			}
			else
			{
				if (attackVar.Value)
				{
					attackVar.Value = false;
				}
				if (stalkVar.Value)
				{
					stalkVar.Value = false;
				}
				wanderT -= dt;
				if (wanderT <= 0f)
				{
					wanderT = 4f + UnityEngine.Random.value * 8f;
					if (UnityEngine.Random.value < 0.45f)
					{
						goal = position;
						calmT = wanderT;
					}
					else
					{
						float f = UnityEngine.Random.value * MathF.PI * 2f;
						goal = position + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * (4f + UnityEngine.Random.value * 10f);
					}
				}
				vector = goal - position;
				vector.y = 0f;
				num2 = ((vector.magnitude > 0.6f) ? WalkSpeed : 0f);
			}
			if (vector.sqrMagnitude > 0.01f)
			{
				vector.Normalize();
				Vector3 vector2 = position + vector * 1.5f;
				// le joueur chargé n'est pas un obstacle : sinon l'animal se détourne au moment de mordre et tremble
				bool blocked = Physics.Raycast(position + Vector3.up * 0.7f, vector, out RaycastHit wall, 1.4f, -1, QueryTriggerInteraction.Ignore) && !(charging && wall.collider.GetComponentInParent<PlayerController>() != null);
				if (blocked || gm.world.HeightAt(vector2.x, vector2.z) < 0.4f)
				{
					// un seul côté gardé pendant le contournement : le tirer à chaque image annulait le virage
					if (Time.time > detourT)
					{
						detourAngle = (UnityEngine.Random.value < 0.5f) ? 70f : (-70f);
					}
					detourT = Time.time + 0.8f;
					vector = Quaternion.Euler(0f, detourAngle, 0f) * vector;
					if (fleeT <= 0f)
					{
						wanderT = 0f;
					}
				}
				transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(vector), Mathf.Min(1f, dt * 5f));
			}
			Vector3 position2 = position + transform.forward * num2 * dt;
			position2.y = gm.world.HeightAt(position2.x, position2.z);
			transform.position = position2;
			bool eating = calmT > 0f && num2 == 0f && fleeT <= 0f && !charging;
			if (eatVar.Value != eating)
			{
				eatVar.Value = eating;
			}
			if (Mathf.Abs(num2 - sentSpeed) > 0.3f || (num2 == 0f && sentSpeed != 0f))
			{
				sentSpeed = num2;
				speedVar.Value = num2;
			}
		}

		[Rpc(SendTo.Everyone)]
		private void CryRpc(byte cry)
		{
			if (!(GameAudio.I == null) && !(model == null))
			{
				Vector3 pos = transform.position + Vector3.up * 0.7f;
				switch (cry)
				{
				case 0:
					GameAudio.I.Play("WolfGrowl", pos, 1f, 30f, 0.1f, 0.9f);
					break;
				case 1:
					GameAudio.I.Play("WolfHowl", pos, 1f, 180f, 0.08f, 0.82f);
					break;
				default:
					GameAudio.I.Play("Boar", pos, 0.9f, 25f, 0.12f);
					break;
				}
			}
		}

		public void Hear(Vector3 pos, float radius)
		{
			if (Dead || !IsServer)
			{
				return;
			}
			float num = Vector3.Distance(pos, transform.position);
			if (num >= radius)
			{
				return;
			}
			bool flag = radius >= 30f;
			if (!Aggressive || (flag && !charging))
			{
				threat = pos;
				fleeT = Mathf.Max(fleeT, flag ? 12f : 8f);
				charging = false;
			}
			else if (Predator && !charging && fleeT <= 0f && num < 40f)
			{
				GameManager i = GameManager.I;
				float dist = 999f;
				if (((i != null) ? i.NearestPlayer(pos, out dist) : null) != null && dist < 5f)
				{
					charging = true;
					AlertPack();
					CryRpc(0);
				}
			}
		}

		private void AlertPack()
		{
			if (!Predator)
			{
				return;
			}
			foreach (Animal item in All)
			{
				if (item != this && item.Predator && !item.Dead && item.fleeT <= 0f && Vector3.Distance(item.transform.position, transform.position) < 35f)
				{
					item.charging = true;
				}
			}
		}

		public string Prompt(bool blade)
		{
			if (!Dead || Skinned)
			{
				return null;
			}
			return "<b>E</b>  Dépecer " + Label + (blade ? "" : "  <color=#9AA6A2>(un outil tranchant donne plus)</color>");
		}








	}
}
