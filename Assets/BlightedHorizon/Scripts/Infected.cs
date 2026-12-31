using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace BlightedHorizon
{
	[RequireComponent(typeof(CharacterController))]
	public class Infected : NetworkBehaviour
	{
		private enum State
		{
			Wander = 0,
			Investigate = 1,
			Chase = 2
		}

		public static readonly List<Infected> All = new List<Infected>();

		private static readonly string[] Models = new string[6] { "Infecte_Rodeur", "Infecte_Hazmat", "Infecte_Ecorche", "Infecte_Soldat", "Infecte_Femme", "Infecte_Ouvrier" };

		private static readonly byte[] RunnerModels = new byte[4] { 2, 2, 5, 3 };

		/// captures : modèle des prochains infectés (-1 = au hasard)
		public static int ModeleImpose = -1;

		private readonly NetworkVariable<byte> model = new NetworkVariable<byte>(0);

		private readonly NetworkVariable<bool> runnerVar = new NetworkVariable<bool>(value: false);

		private readonly NetworkVariable<bool> bruteVar = new NetworkVariable<bool>(value: false);

		public bool hordeMember;

		private readonly NetworkVariable<float> speedVar = new NetworkVariable<float>(0f);

		private readonly NetworkVariable<bool> deadVar = new NetworkVariable<bool>(value: false);

		private readonly NetworkVariable<bool> chasingVar = new NetworkVariable<bool>(value: false);

		private readonly NetworkVariable<byte> severed = new NetworkVariable<byte>(0);

		private readonly NetworkVariable<bool> burningVar = new NetworkVariable<bool>(value: false);

		private float burnT;

		private ParticleSystem burnFx;

		private GameObject burnLight;

		public float health = 100f;

		public CharacterRig rig;

		private State state;

		private Vector3 goal;

		private bool sees;

		private PlayerController target;

		private float wanderT;

		private float lostT;

		private float attackT = 0.5f;

		private float stagger;

		private float stuckT;

		private float sideT;

		private float sideDir = 1f;

		private float perceiveT;

		private float vy;

		private float moanT = 3f;

		private float stepT;

		private float sentSpeed = -1f;

		private float voice = 1f;

		private float bashT;

		private readonly List<Vector3> trajet = new List<Vector3>();

		private int etape;

		private float trajetT;

		private bool pendingRunner;

		private Vector3 lastPos;

		private IDamageable bashTarget;

		private CharacterController cc;

		private bool pendingBrute;

		private Vector3 knockVel;

		private float biteAt;

		private PlayerController biteTarget;

		/// Évitement entre infectés (serveur).
		public Foule.Agent foule;

		public float Rayon => cc.radius;

		// chute du corps : dernier coup reçu, gardé parce qu'il peut arriver avant ou après la mort
		private Vector3 vitesseVue;

		private Vector3 elanRecu;

		private Vector3 pointRecu;

		private float tElan = -9f;

		private float tMort = -9f;

		public bool Brute => bruteVar.Value;

		public bool Burning => burningVar.Value;

		public bool Dead => deadVar.Value;

		public bool Runner => runnerVar.Value;

		public bool IsChasing
		{
			get
			{
				if (chasingVar.Value)
				{
					return !Dead;
				}
				return false;
			}
		}

		public void Setup(bool runner, bool brute = false)
		{
			pendingRunner = runner && !brute;
			pendingBrute = brute;
		}

		private void Awake()
		{
			foule = new Foule.Agent();
			cc = GetComponent<CharacterController>();
			cc.height = 1.8f;
			cc.radius = 0.33f;
			cc.center = new Vector3(0f, 0.9f, 0f);
			cc.slopeLimit = 55f;
			cc.stepOffset = 0.4f;
		}

		public override void OnNetworkSpawn()
		{
			if (IsServer)
			{
				runnerVar.Value = pendingRunner;
				model.Value = ModeleImpose >= 0 ? (byte)ModeleImpose : (pendingRunner ? RunnerModels[UnityEngine.Random.Range(0, RunnerModels.Length)] : ((byte)UnityEngine.Random.Range(0, Models.Length)));
				bruteVar.Value = pendingBrute;
				if (pendingBrute)
				{
					model.Value = (byte)((!(UnityEngine.Random.value < 0.5f)) ? 1u : 3u);
				}
				GameSettings settings = GameManager.I.settings;
				ref float reference = ref health;
				float num;
				if (Brute)
				{
					num = settings.walkerHealth * 6f;
				}
				else
				{
					num = (Runner ? settings.runnerHealth : settings.walkerHealth);
				}
				reference = num;
				goal = transform.position;
			}
			All.Add(this);
			if (Brute)
			{
				cc.radius = 0.45f;
				cc.height = 2.2f;
				cc.center = new Vector3(0f, 1.1f, 0f);
			}
			voice = UnityEngine.Random.Range(0.82f, 1.12f) * (Runner ? 1.12f : (Brute ? 0.7f : 1f));
			moanT = UnityEngine.Random.Range(1f, 9f);
			lastPos = transform.position;
			Build();
			for (int i = 0; i < 5; i++)
			{
				if ((severed.Value & (1 << i)) != 0 && rig != null)
				{
					rig.HideBone(Bone(i));
				}
			}
			if (Dead)
			{
				cc.enabled = false;
				if (rig != null)
				{
					rig.Die(); // mort avant notre arrivée : l'animation suffit
				}
			}
			NetworkVariable<bool> networkVariable = deadVar;
			networkVariable.OnValueChanged = (NetworkVariable<bool>.OnValueChangedDelegate)Delegate.Combine(networkVariable.OnValueChanged, (NetworkVariable<bool>.OnValueChangedDelegate)((bool a, bool b) =>
			{
				if (b)
				{
					OnDiedVisual();
				}
			}));
			NetworkVariable<bool> networkVariable2 = chasingVar;
			networkVariable2.OnValueChanged = (NetworkVariable<bool>.OnValueChangedDelegate)Delegate.Combine(networkVariable2.OnValueChanged, (NetworkVariable<bool>.OnValueChangedDelegate)((bool a, bool b) =>
			{
				if (b)
				{
					Voice("Growl", 1f);
				}
			}));
			NetworkVariable<bool> networkVariable3 = burningVar;
			networkVariable3.OnValueChanged = (NetworkVariable<bool>.OnValueChangedDelegate)Delegate.Combine(networkVariable3.OnValueChanged, (NetworkVariable<bool>.OnValueChangedDelegate)((bool a, bool b) =>
			{
				BurnVisual(b);
			}));
			if (burningVar.Value)
			{
				BurnVisual(on: true);
			}
		}

		public override void OnNetworkDespawn()
		{
			All.Remove(this);
		}

		private static void Infect(Material m, bool runner)
		{
			if (!m.HasProperty("_BaseColor"))
			{
				return;
			}
			if (m.HasProperty("_BaseColorMap") && m.GetTexture("_BaseColorMap") != null)
			{
				float num = UnityEngine.Random.Range(0.78f, 1f);
				if (m.name.StartsWith("corps"))
				{
					// corps photographiés : la couleur est déjà la bonne, seule la lumière varie d'un infecté à l'autre
					m.SetColor("_BaseColor", new Color(num, num * 0.97f, num * 0.92f, 1f));
					return;
				}
				m.SetColor("_BaseColor", new Color(num * (runner ? 1f : 0.94f), num, num * (runner ? 0.9f : 0.92f), 1f));
				return;
			}
			Color color = m.GetColor("_BaseColor");
			string text = m.name.ToLowerInvariant();
			if (text.Contains("skin"))
			{
				color = (runner ? Palette.Hex("8A6E66") : Palette.Hex("7E8A72")) * UnityEngine.Random.Range(0.85f, 1.1f);
			}
			else if (text.Contains("face") || text.Contains("eye"))
			{
				color = Palette.Hex("D8D2A8");
			}
			else if (text.Contains("guts") || text.Contains("brain"))
			{
				color = Palette.Hex("6A1410");
			}
			else
			{
				float grayscale = color.grayscale;
				color = Color.Lerp(color, new Color(grayscale, grayscale * 0.95f, grayscale * 0.85f), 0.5f);
				color = Color.Lerp(color, Palette.Hex("5A5446"), 0.35f) * UnityEngine.Random.Range(0.85f, 1.1f);
			}
			color.a = 1f;
			m.SetColor("_BaseColor", color);
			m.SetFloat("_Smoothness", text.Contains("guts") ? 0.6f : 0.12f);
		}

		private void Build()
		{
			bool runner = Runner;
			if (Kenney.On)
			{
				rig = CharacterRig.Spawn(Kenney.Infected[model.Value % Kenney.Infected.Length], transform, Brute ? 2.3f : (1.7f + (float)(model.Value % 3) * 0.05f));
				if (rig != null)
				{
					rig.zombiePose = false;
					rig.ZombieArms();
					if (Brute)
					{
						rig.transform.localScale = new Vector3(1.35f, 1f, 1.35f);
					}
					return;
				}
			}
			ref CharacterRig reference = ref rig;
			string obj = Models[model.Value % Models.Length];
			Transform parent = transform;
			float height;
			if (Brute)
			{
				height = 2.2f;
			}
			else
			{
				height = ((Models[model.Value % Models.Length] == "Infecte_Femme") ? 1.63f : (1.7f + (float)(model.Value % 3) * 0.05f));
			}
			reference = CharacterRig.Spawn(obj, parent, height, (Material m) =>
			{
				Infect(m, runner);
			});
			if (rig == null)
			{
				rig = CharacterRig.Spawn((model.Value % 2 == 0) ? "Zombie_Male" : "Zombie_Female", transform, 1.7f, (Material m) =>
				{
					Infect(m, runner);
				});
			}
			if (rig != null && rig.realistic)
			{
				rig.zombiePose = false;
			}
			else if (rig != null)
			{
				rig.zombiePose = true;
				rig.zombieArms = (runner ? 0.25f : (0.55f + (float)(model.Value % 4) * 0.15f));
			}
		}

		private Transform Bone(int b)
		{
			if (!(rig == null))
			{
				return b switch
				{
					3 => rig.foreArmL, 
					2 => rig.armR, 
					1 => rig.armL, 
					0 => rig.head, 
					_ => rig.foreArmR, 
				};
			}
			return null;
		}

		public Transform Os(int i) => Bone(i);

		public int BoneIndex(Transform t)
		{
			for (int i = 0; i < 5; i++)
			{
				if (Bone(i) == t)
				{
					return i;
				}
			}
			return -1;
		}

		public void Hit(float damage, int part, bool sever, Vector3 point, Vector3 dir)
		{
			HitRpc(damage, part, sever, point, dir);
		}

		[Rpc(SendTo.Server)]
		private void HitRpc(float damage, int part, bool sever, Vector3 point, Vector3 dir)
		{
			if (Dead)
			{
				return;
			}
			bool flag = part == 0;
			// avant que le coup ne déplace l'infecté ; un tir à la tête compte 999 points de dégâts
			Vector3 elan = ElanDuCoup(flag ? Mathf.Min(damage, 60f) : damage, point, dir);
			if ((Brute & flag) && health > damage * 3f)
			{
				flag = false;
				part = -1;
				sever = false;
				damage *= 3f;
			}
			if (part >= 0 && (sever | flag) && (severed.Value & (1 << part)) == 0)
			{
				severed.Value = (byte)(severed.Value | (1 << part));
				SeverRpc(part, dir);
				if (flag)
				{
					health = 0f;
					HitFxRpc(point, dir, 70, elan);
					Die(countKill: true);
					return;
				}
			}
			health -= damage;
			stagger = Mathf.Max(stagger, 0.35f);
			state = State.Chase;
			lostT = 0f;
			PlayerController playerController = GameManager.I.NearestPlayer(transform.position, out var _);
			if (playerController != null)
			{
				goal = playerController.transform.position;
			}
			if (cc.enabled)
			{
				cc.Move(Vector3.ProjectOnPlane(dir, Vector3.up).normalized * 0.4f);
			}
			HitFxRpc(point, dir, flag ? 70 : 30, elan);
			if (health <= 0f)
			{
				Die(countKill: true);
			}
		}

		/// Vitesse (m/s) que le coup donnerait au corps s'il était mortel.
		private Vector3 ElanDuCoup(float damage, Vector3 point, Vector3 dir)
		{
			if (dir.sqrMagnitude < 0.0001f)
			{
				return Vector3.zero;
			}
			Vector3 d = dir.normalized;
			// NetGame.Explode vise toujours 1 m au-dessus des pieds, exactement
			bool souffle = damage > 20f && (point - transform.position - Vector3.up).sqrMagnitude < 0.0001f;
			float force = souffle ? Mathf.Lerp(5f, 9f, Mathf.InverseLerp(20f, 200f, damage)) : Mathf.Lerp(0.8f, 3.6f, Mathf.InverseLerp(10f, 110f, damage));
			if (souffle)
			{
				d = (d + Vector3.up * 0.55f).normalized;
			}
			return d * (force * (Brute ? 0.4f : 1f));
		}

		private void RecevoirElan(Vector3 point, Vector3 elan)
		{
			if (Dead)
			{
				if (rig != null && Time.time - tMort < 0.6f)
				{
					rig.Elan(point, elan);
				}
				return;
			}
			elanRecu = elan;
			pointRecu = point;
			tElan = Time.time;
		}

		/// Essais et captures (serveur) : tue l'infecté en donnant cette vitesse (m/s) à son corps. 2 = balle, 4 = masse, 8 = explosion.
		public void Tuer(Vector3 elan, float hauteur = 1.2f)
		{
			if (IsServer && !Dead)
			{
				HitFxRpc(transform.position + Vector3.up * hauteur, elan.normalized, 30, elan);
				Die(countKill: false);
			}
		}

		public void Knock(Vector3 dir, float dist, float stun)
		{
			KnockRpc(dir, dist, stun);
		}

		[Rpc(SendTo.Server)]
		private void KnockRpc(Vector3 dir, float dist, float stun)
		{
			if (!Dead)
			{
				float num = (Brute ? 0.2f : 1f);
				dir.y = 0f;
				dir = ((dir.sqrMagnitude > 0.0001f) ? dir.normalized : (-transform.forward));
				knockVel = dir * dist * num * 6f;
				biteTarget = null;
				stagger = Mathf.Max(stagger, stun * (Brute ? 0.35f : 1f));
				attackT = Mathf.Max(attackT, 0.6f);
				state = State.Chase;
				lostT = 0f;
				StunFxRpc();
			}
			else if (Time.time - tMort < 0.3f && dir.sqrMagnitude > 0.0001f)
			{
				// coup de mêlée mortel : la mort est passée juste avant, la poussée va au corps (la masse et les coups chargés poussent bien plus)
				dir.y = 0f;
				ElanRpc((dir.normalized + Vector3.up * 0.15f) * Mathf.Min(dist * 1.8f, 3f) * (Brute ? 0.4f : 1f));
			}
		
		}

		[Rpc(SendTo.Everyone)]
		private void ElanRpc(Vector3 elan)
		{
			RecevoirElan(transform.position + Vector3.up * 1.2f, elan);
		}

		[Rpc(SendTo.Everyone)]
		private void StunFxRpc()
		{
			if (rig != null && !Dead)
			{
				rig.Hurt();
			}
		
		}

		[Rpc(SendTo.Everyone)]
		private void HitFxRpc(Vector3 point, Vector3 dir, int amount, Vector3 elan)
		{
			RecevoirElan(point, elan);
			Gore.Burst(point, dir, amount, (amount > 50) ? 5f : 3.5f);
			if (rig != null && !Dead)
			{
				rig.Hurt();
			}
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("HitBody", transform.position + Vector3.up * 1.2f, 0.7f, 15f);
			}
		
		}

		[Rpc(SendTo.Everyone)]
		private void SeverRpc(int part, Vector3 dir)
		{
			Transform transform = Bone(part);
			if (!(rig == null) && !(transform == null))
			{
				rig.Sever(transform, dir.normalized * 3.5f + Vector3.up * 2f);
				Gore.Burst(transform.position, dir, 60, 4f);
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("Splat", transform.position, 1f, 22f);
				}
			}
		}

		public void Die(bool countKill)
		{
			if (IsServer && !Dead)
			{
				deadVar.Value = true;
				cc.enabled = false;
				speedVar.Value = 0f;
				chasingVar.Value = false;
				if (countKill && NetGame.I != null)
				{
					NetGame.I.kills.Value++;
				}
				StartCoroutine(DespawnLater(25f));
			}
		}

		private void OnDiedVisual()
		{
			tMort = Time.time;
			cc.enabled = false; // chez les clients aussi : un mort ne barre plus le passage
			if (rig != null && rig.MourirPhysique(transform, vitesseVue) && Time.time - tElan < 0.5f)
			{
				rig.Elan(pointRecu, elanRecu);
			}
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Splat", transform.position + Vector3.up, 0.9f, 20f);
			}
		}

		private IEnumerator DespawnLater(float t)
		{
			yield return new WaitForSeconds(t);
			Remove();
		}

		public void Remove()
		{
			if (IsServer && NetworkObject != null && NetworkObject.IsSpawned)
			{
				NetworkObject.Despawn();
			}
		}

		public void Investigate(Vector3 where)
		{
			if (!Dead && state != State.Chase)
			{
				state = State.Investigate;
				goal = where;
			}
		}

		public void Hear(Vector3 pos, float radius)
		{
			if (!Dead && state != State.Chase)
			{
				float num = Vector3.Distance(pos, transform.position);
				if (!(num >= radius))
				{
					Vector2 vector = UnityEngine.Random.insideUnitCircle * num * Mathf.Lerp(0.12f, 0.35f, num / radius);
					state = State.Investigate;
					goal = pos + new Vector3(vector.x, 0f, vector.y);
				}
			}
		}

		public bool HeadshotAt(Vector3 point)
		{
			if (!(rig != null))
			{
				return point.y > transform.position.y + 1.5f;
			}
			if (rig.head != null)
			{
				return Vector3.Distance(rig.head.position, point) < 0.32f;
			}
			return false;
		}

		private static float Flat(Vector3 a, Vector3 b)
		{
			a.y = 0f;
			b.y = 0f;
			return Vector3.Distance(a, b);
		}

		private bool Perceive(GameManager gm, PlayerController pc, float d, Vector3 to, bool night)
		{
			if (PlayerStats.Creative)
			{
				return false;
			}
			float num = (night ? gm.settings.sightNight : gm.settings.sightDay);
			if (pc.IsCrouching)
			{
				num *= 0.5f;
			}
			if (night && pc.TorchOn)
			{
				num *= 1.6f;
			}
			Biome biome = gm.world.BiomeAt(pc.transform.position.x, pc.transform.position.z);
			if ((biome == Biome.Forest || biome == Biome.Marsh) && !pc.IsRunning)
			{
				num *= 0.65f;
			}
			if (d < 1f)
			{
				return true;
			}
			if (d > Mathf.Max(num, 2.2f))
			{
				return false;
			}
			Vector3 start = transform.position + Vector3.up * 1.55f;
			Vector3 end = pc.transform.position + Vector3.up * (pc.IsCrouching ? 0.8f : 1.3f);
			if (Physics.Linecast(start, end, out var hitInfo, -1, QueryTriggerInteraction.Ignore) && !(hitInfo.transform == pc.transform) && !(hitInfo.collider.GetComponentInParent<Infected>() != null))
			{
				return false;
			}
			if (!(d < 2.2f))
			{
				return Vector3.Dot(transform.forward, to / d) > 0.2f;
			}
			return true;
		}

		private void Update()
		{
			GameManager i = GameManager.I;
			if (i == null || !i.Ready || !IsSpawned)
			{
				return;
			}
			float deltaTime = Time.deltaTime;
			if (!Dead)
			{
				if (rig != null)
				{
					rig.Move(speedVar.Value, Runner ? 1.1f : 1f);
				}
				moanT -= deltaTime;
				if (moanT <= 0f)
				{
					moanT = (IsChasing ? UnityEngine.Random.Range(2.5f, 5f) : UnityEngine.Random.Range(6f, 14f));
					Infected infected = this;
					string key;
					if (IsChasing)
					{
						key = ((UnityEngine.Random.value < 0.5f) ? "Ghoul" : "MoanC");
					}
					else
					{
						key = ((UnityEngine.Random.value < 0.5f) ? "Moan" : "MoanB");
					}
					infected.Voice(key, IsChasing ? 0.9f : 0.6f);
				}
				float num = Flat(transform.position, lastPos);
				if (deltaTime > 0.0001f)
				{
					vitesseVue = Vector3.Lerp(vitesseVue, Vector3.ClampMagnitude((transform.position - lastPos) / deltaTime, 8f), Mathf.Min(1f, deltaTime * 10f));
				}
				lastPos = transform.position;
				stepT -= num;
				if (stepT <= 0f)
				{
					stepT = 0.75f;
					if (GameAudio.I != null)
					{
						GameAudio.I.Step(transform.position, i.world.BiomeAt(transform.position.x, transform.position.z), water: false, 0.3f, 12f);
					}
				}
			}
			if (burnFx != null && rig != null && rig.EnChute && rig.hips != null)
			{
				burnFx.transform.position = rig.hips.position; // les flammes suivent le corps
			}
			if (IsServer && burningVar.Value)
			{
				burnT -= deltaTime;
				if (!Dead)
				{
					health -= 12f * deltaTime;
					if (health <= 0f)
					{
						Die(countKill: true);
					}
				}
				if (burnT <= (Dead ? (-6f) : 0f))
				{
					burningVar.Value = false;
				}
			}
			if (IsServer && !Dead)
			{
				Think(i, deltaTime);
			}
		}

		public void Trap(float seconds)
		{
			if (IsServer)
			{
				stagger = Mathf.Max(stagger, seconds);
			}
		}

		public void Ignite(float seconds)
		{
			if (!Dead)
			{
				IgniteRpc(seconds);
			}
		}

		[Rpc(SendTo.Server)]
		private void IgniteRpc(float seconds)
		{
			if (!Dead)
			{
				burnT = Mathf.Max(burnT, seconds);
				if (!burningVar.Value)
				{
					burningVar.Value = true;
				}
				if (state != State.Chase)
				{
					state = State.Wander;
					wanderT = 0f;
				}
			}
		}

		private void BurnVisual(bool on)
		{
			if (on && burnFx == null)
			{
				burnFx = Gore.Fire(transform, Vector3.up * 0.9f);
				burnFx.transform.localScale = new Vector3(0.8f, 1.6f, 0.8f);
				burnFx.Play();
				burnLight = new GameObject("Flammes");
				burnLight.transform.SetParent(transform, worldPositionStays: false);
				burnLight.transform.localPosition = Vector3.up * 1.1f;
				Lights.Point(burnLight, new Color(1f, 0.55f, 0.2f), 1400f, 9f, shadows: false);
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("Growl", transform.position + Vector3.up * 1.5f, 1f, 30f, 0.1f, 1.25f);
				}
			}
			else if (!on && burnFx != null)
			{
				UnityEngine.Object.Destroy(burnFx.gameObject);
				UnityEngine.Object.Destroy(burnLight);
				burnFx = null;
				burnLight = null;
			}
		}

		private void Think(GameManager gm, float dt)
		{
			GameSettings settings = gm.settings;
			bool isNight = gm.cycle.IsNight;
			Vector3 position = transform.position;
			foule.vitesse = Vector3.zero; // à l'arrêt sauf s'il marche plus bas
			target = gm.NearestPlayer(position, out var dist);
			if (target != null && Zones.Safe(target.transform.position))
			{
				target = null;
			}
			if (Zones.Safe(position))
			{
				Die(countKill: false);
				return;
			}
			Vector3 vector = ((target != null) ? target.transform.position : position);
			Vector3 vector2 = vector - position;
			vector2.y = 0f;
			dist = vector2.magnitude;
			perceiveT -= dt;
			if (perceiveT <= 0f)
			{
				perceiveT = 0.18f + UnityEngine.Random.value * 0.08f;
				sees = target != null && dist > 0.01f && Perceive(gm, target, dist, vector2, isNight);
			}
			if (sees)
			{
				state = State.Chase;
				lostT = 0f;
				goal = vector;
			}
			else if (state == State.Chase)
			{
				lostT += dt;
				if (lostT > 4f)
				{
					state = State.Investigate;
				}
			}
			if (state == State.Investigate && Flat(goal, position) < 1.2f)
			{
				state = State.Wander;
				wanderT = 1.5f + UnityEngine.Random.value * 2f;
				goal = position;
			}
			if (state == State.Wander)
			{
				wanderT -= dt;
				if (wanderT <= 0f)
				{
					wanderT = 4f + UnityEngine.Random.value * 6f;
					Vector3 vector3 = position;
					float f = UnityEngine.Random.value * MathF.PI * 2f;
					float num = 3f + UnityEngine.Random.value * 7f;
					goal = vector3 + new Vector3(Mathf.Cos(f) * num, 0f, Mathf.Sin(f) * num);
					if ((!isNight && gm.InShelter(goal)) || gm.world.HeightAt(goal.x, goal.z) < 0.3f)
					{
						goal = position;
					}
				}
			}
			if (chasingVar.Value != (state == State.Chase))
			{
				chasingVar.Value = state == State.Chase;
			}
			vy = (cc.isGrounded ? (-2f) : (vy - 22f * dt));
			if (biteTarget != null && Time.time >= biteAt)
			{
				PlayerController playerController = biteTarget;
				biteTarget = null;
				Vector3 to = playerController.transform.position - transform.position;
				to.y = 0f;
				if (stagger <= 0f && playerController.Stats != null && !playerController.Stats.IsDead && to.magnitude < 1.9f && Vector3.Angle(transform.forward, to) < 70f)
				{
					if (Brute)
					{
						playerController.Stats.HurtRpc(22f);
					}
					else
					{
						playerController.Stats.BittenRpc();
					}
				}
			}
			if (stagger > 0f)
			{
				stagger -= dt;
				cc.Move((knockVel + Vector3.up * vy) * dt);
				knockVel = Vector3.MoveTowards(knockVel, Vector3.zero, 24f * dt);
				SetSpeed(0f);
				return;
			}
			knockVel = Vector3.zero;
			Vector3 vector4 = goal;
			Barricade barricade = null;
			bool flag = gm.InShelter(goal);
			bool flag2 = gm.InShelter(position);
			if (flag != flag2)
			{
				float num2 = float.MaxValue;
				foreach (Barricade barricade2 in gm.barricades)
				{
					float num3 = Flat(barricade2.transform.position, position) + Flat(barricade2.transform.position, goal) + (barricade2.IsUp ? 5f : 0f);
					if (num3 < num2)
					{
						num2 = num3;
						barricade = barricade2;
					}
				}
				if (barricade != null)
				{
					vector4 = (flag2 ? barricade.Outside : barricade.Inside);
				}
			}
			if (barricade != null && barricade.IsUp && Flat(barricade.transform.position, position) < 1.5f)
			{
				Face(barricade.transform.position - position, dt);
				attackT -= dt;
				SetSpeed(0f);
				if (attackT <= 0f)
				{
					attackT = 1.1f;
					AttackRpc();
					NetGame.I.DamageBarricade(barricade.index, settings.infectedBarricadeDamage * (Brute ? 4f : 1f));
				}
				cc.Move(Vector3.up * vy * dt);
				return;
			}
			if (state == State.Chase && dist < 1.5f && sees && target != null)
			{
				Face(vector2, dt);
				attackT -= dt;
				SetSpeed(0f);
				if (attackT <= 0f)
				{
					attackT = (Brute ? 1.6f : 1.2f);
					AttackRpc();
					biteAt = Time.time + (Brute ? 0.6f : 0.45f);
					biteTarget = target;
				}
				cc.Move(Vector3.up * vy * dt);
				return;
			}
			if (state != State.Wander)
			{
				bashT -= dt;
				if (bashT <= 0f)
				{
					bashT = 0.4f;
					bashTarget = Blocking((etape < trajet.Count) ? (trajet[etape] - position) : (vector4 - position));
				}
				if (bashTarget is MonoBehaviour monoBehaviour && monoBehaviour != null)
				{
					Face(bashTarget.Position - position, dt);
					attackT -= dt;
					SetSpeed(0f);
					if (attackT <= 0f)
					{
						attackT = 1.2f;
						AttackRpc();
						bashTarget.DamageOnServer(settings.infectedBarricadeDamage * (Brute ? 4f : 1f));
					}
					cc.Move(Vector3.up * vy * dt);
					return;
				}
			}
			attackT = Mathf.Max(attackT, 0.45f);
			float num4 = (Runner ? settings.runnerSpeed : ((isNight ? settings.walkerSpeedNight : settings.walkerSpeedDay) * (Brute ? 0.8f : 1f)));
			num4 *= ((state == State.Chase) ? 1f : ((state == State.Investigate) ? 0.8f : 0.45f));
			Vector3 vector5 = vector4 - position;
			vector5.y = 0f;
			float magnitude = vector5.magnitude;
			if (state == State.Wander && magnitude < 0.4f)
			{
				cc.Move(Vector3.up * vy * dt);
				SetSpeed(0f);
				return;
			}
			vector5 /= Mathf.Max(magnitude, 0.001f);
			if (state != State.Wander)
			{
				vector5 = Contourner(gm, vector4, vector5, magnitude, dt);
			}
			if (sideT > 0f)
			{
				sideT -= dt;
				vector5 = (vector5 * 0.25f + new Vector3(0f - vector5.z, 0f, vector5.x) * sideDir).normalized;
			}
			// dégagement en cours : on le laisse faire ; sinon la foule corrige la vitesse
			Vector3 pas = vector5 * num4;
			if (sideT <= 0f)
			{
				bool etroit = etape < trajet.Count || (barricade != null && magnitude < 2.5f);
				pas = Foule.Choisir(this, foule, vector5, num4, (state == State.Chase) ? Mathf.Min(magnitude, dist) : magnitude, etroit, dt);
			}
			Vector3 vector6 = position + pas.normalized * 0.8f;
			bool flag3 = gm.world.HeightAt(vector6.x, vector6.z) < -0.8f;
			Vector3 b = position;
			cc.Move(((flag3 ? Vector3.zero : pas) + Vector3.up * vy) * dt);
			if (dt > 0.0001f)
			{
				foule.vitesse = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(transform.position - b, Vector3.up) / dt, num4);
			}
			// ralentir derrière les autres n'est pas être coincé
			if (Flat(transform.position, b) < 0.3f * (flag3 ? num4 : pas.magnitude) * dt)
			{
				stuckT += dt;
				if (stuckT > 0.5f)
				{
					stuckT = 0f;
					sideT = 0.9f;
					sideDir = ((UnityEngine.Random.value < 0.5f) ? 1f : (-1f));
					if (state == State.Wander)
					{
						wanderT = 0f;
					}
				}
			}
			else
			{
				stuckT = Mathf.Max(0f, stuckT - dt);
			}
			Face(pas + vector5 * (num4 * 0.5f), dt);
			SetSpeed(Flat(transform.position, b) / Mathf.Max(dt, 0.0001f));
		}

		/// Direction à suivre : tout droit si la voie est libre, sinon le long d'un trajet qui passe par les portes et les coins de mur.
		private Vector3 Contourner(GameManager gm, Vector3 but, Vector3 droit, float loin, float dt)
		{
			trajetT -= dt;
			if (trajetT <= 0f)
			{
				bool mur = Physics.SphereCast(transform.position + Vector3.up * 1.05f, 0.28f, droit, out var hit, Mathf.Min(loin, 6f), -1, QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController) && hit.collider.GetComponentInParent<PlayerController>() == null && hit.collider.GetComponentInParent<Infected>() == null;
				if (!mur)
				{
					trajet.Clear();
					trajetT = 0.35f;
				}
				else if (Chemin.Chercher(gm.world, transform.position, but, 0.26f, trajet))
				{
					etape = 0;
					trajetT = 1.1f + UnityEngine.Random.value * 0.6f;
				}
			}
			while (etape < trajet.Count && Flat(trajet[etape], transform.position) < 0.45f)
			{
				etape++;
			}
			if (etape >= trajet.Count)
			{
				return droit;
			}
			Vector3 v = trajet[etape] - transform.position;
			v.y = 0f;
			return v.normalized;
		}

		private IDamageable Blocking(Vector3 dir)
		{
			dir.y = 0f;
			if (dir.sqrMagnitude < 0.01f)
			{
				return null;
			}
			dir.Normalize();
			if (!Physics.SphereCast(transform.position + Vector3.up * 1f, 0.25f, dir, out var hitInfo, 1.1f, -1, QueryTriggerInteraction.Ignore))
			{
				return null;
			}
			BuildingBlock componentInParent = hitInfo.collider.GetComponentInParent<BuildingBlock>();
			if (componentInParent != null && componentInParent.P != Piece.Fondation && componentInParent.P != Piece.Sol)
			{
				return componentInParent;
			}
			Deployable componentInParent2 = hitInfo.collider.GetComponentInParent<Deployable>();
			if (componentInParent2 != null && componentInParent2.Kind != "sac" && componentInParent2.Kind != "largage" && !componentInParent2.World)
			{
				return componentInParent2;
			}
			return null;
		}

		private void SetSpeed(float v)
		{
			if (Mathf.Abs(v - sentSpeed) > 0.25f || (v == 0f && sentSpeed != 0f))
			{
				sentSpeed = v;
				speedVar.Value = v;
			}
		}

		[Rpc(SendTo.Everyone)]
		private void AttackRpc()
		{
			if (rig != null)
			{
				rig.Attack();
			}
			Voice("Growl", 1f);
		
		}

		private void Voice(string key, float volume)
		{
			if (GameAudio.I != null && !Dead)
			{
				GameAudio.I.Play(key, transform.position + Vector3.up * 1.6f, volume, 35f, 0.06f, voice);
			}
		}

		private void Face(Vector3 dir, float dt)
		{
			dir.y = 0f;
			if (!(dir.sqrMagnitude < 0.0001f))
			{
				transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Mathf.Min(1f, dt * 8f));
			}
		}










	}
}
