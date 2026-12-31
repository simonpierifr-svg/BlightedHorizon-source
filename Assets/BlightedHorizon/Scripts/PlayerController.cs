using System;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	[RequireComponent(typeof(CharacterController))]
	public class PlayerController : NetworkBehaviour
	{
		public Camera cam;

		public float walkSpeed = 3.4f;

		public float runSpeed = 6.2f;

		public float crouchSpeed = 1.6f;

		public float mouseSensitivity = 0.11f;

		public float gravity = 20f;

		public float jumpHeight = 1.05f;

		private const float StandH = 1.8f;

		private const float CrouchH = 1.2f;

		private const float EyeStand = 1.62f;

		private const float EyeCrouch = 1.08f;

		public bool firstPerson = true;

		[HideInInspector]
		public bool canRun = true;

		[HideInInspector]
		public bool inputEnabled = true;

		[HideInInspector]
		public float speedFactor = 1f;

		public Vector3 shoulderOffset = new Vector3(0.5f, 0.15f, -3f);

		public static bool AutoWalk;

		private readonly NetworkVariable<bool> crouchVar = new NetworkVariable<bool>(value: false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

		private readonly NetworkVariable<bool> swimVar = new NetworkVariable<bool>(value: false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

		private readonly NetworkVariable<bool> torchVar = new NetworkVariable<bool>(value: false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

		private CharacterController cc;

		private NetworkTransform nt;

		private float yaw;

		private float pitch = 2f;

		private float vy;

		private float walkT;

		private float bobT;

		private float bobAmp;

		private float camDist = 3f;

		private float stepT;

		private float landT;

		private float eyeH = 1.62f;

		private float layT;

		private bool crouching;

		private bool wasGrounded = true;

		private Vector3 hVel;

		private Vector3 groundNormal = Vector3.up;

		private float coyoteT;

		private float jumpBufT;

		private float airPeak;

		private bool grounded;

		private bool steep;

		private Vector2 punch;

		private Vector2 punchVel;

		public static bool HeadBob = true;


		private bool flying;

		private Transform body;

		private Renderer[] bodyRenderers;

		private Light torch;

		private Vector3 lastPos;

		private static readonly float[] RecoilPattern = new float[8] { 0.12f, -0.22f, 0.3f, -0.1f, 0.25f, -0.3f, 0.18f, -0.05f };

		private int recoilIdx;

		private float recoilBack;

		private float lastKickT;

		private float ridingT;

		private float leftT = -9f;

		private float mantleDur = 0.32f;

		private float mantleT;

		private Vector3 mantleFrom;

		private Vector3 mantleTo;

		private Vector3 mantleBord;

		public PlayerStats Stats { get; private set; }

		public PlayerInventory Inventory { get; private set; }

		public PlayerTools Tools { get; private set; }

		public CharacterRig Rig { get; private set; }

		public bool IsRunning { get; private set; }

		public bool IsCrouching
		{
			get
			{
				if (!IsOwner)
				{
					return crouchVar.Value;
				}
				return crouching;
			}
		}

		public bool IsMoving { get; private set; }

		public float Yaw => yaw;

		public float Pitch => pitch;

		/// <summary>Oriente le regard (outils de capture et de test).</summary>
		public void SetLook(float yawDeg, float pitchDeg)
		{
			yaw = yawDeg;
			pitch = pitchDeg;
		}

		public bool TorchOn => torchVar.Value;

		public bool InFirstPerson
		{
			get
			{
				if (firstPerson)
				{
					if (!(Stats == null))
					{
						return !Stats.IsDead;
					}
					return true;
				}
				return false;
			}
		}

		public float Bob => bobT;

		/// <summary>Amplitude des pas 0..1 (0 à l'arrêt, 1 en course).</summary>
		public float BobAmp => bobAmp;

		/// <summary>Intensité de l'atterrissage en cours (0 si aucun).</summary>
		public float LandT => landT;

		public bool Grounded => grounded;

		public bool Swimming { get; private set; }

		public bool HeadUnderwater { get; private set; }

		/// <summary>Nage du joueur local (brassées, plongée, vagues).</summary>
		public readonly Swimmer Swim = new Swimmer();

		private void StartSwim()
		{
			float eye = transform.position.y + eyeH;
			Swim.Enter(new Vector3(hVel.x, Mathf.Clamp(vy, -16f, 3f), hVel.z), transform.position);
			crouching = false;
			crouchVar.Value = false;
			Swimming = true;
			swimVar.Value = true;
			SetHeight(1.2f);
			Place(new Vector3(transform.position.x, eye - Swimmer.Eye, transform.position.z));
			eyeH = Swimmer.Eye;
			vy = 0f;
			grounded = false;
			bobAmp = 0f;
		}

		// reprend pied : les yeux ne sautent pas, le corps se redresse dessous
		private void StopSwim(float floor)
		{
			float eye = transform.position.y + eyeH;
			Swimming = false;
			swimVar.Value = false;
			HeadUnderwater = false;
			float feet = Mathf.Max(floor + 0.02f, eye - EyeStand);
			Place(new Vector3(transform.position.x, feet, transform.position.z));
			eyeH = Mathf.Clamp(eye - feet, 0.6f, EyeStand);
			crouching = !CanStand();
			crouchVar.Value = crouching;
			SetHeight(crouching ? CrouchH : StandH);
			hVel = new Vector3(Swim.vel.x, 0f, Swim.vel.z);
			vy = Mathf.Min(0f, Swim.vel.y);
			airPeak = feet;
			grounded = false;
		}

		private void Place(Vector3 p)
		{
			bool on = cc.enabled;
			cc.enabled = false;
			transform.position = p;
			cc.enabled = on;
		}

		/// <summary>Vrai si le joueur nage : le reste du déplacement à pied est alors ignoré.</summary>
		private bool SwimTick(float dt, WorldGenerator world, bool blocked)
		{
			Vector3 p = transform.position;
			GameSettings s = GameManager.I != null ? GameManager.I.settings : null;
			bool sea = Riding == null && world != null && s != null && p.y < 1f && !Zones.Dry(p) && world.HeightAt(p.x, p.z) < 0f;
			if (!sea)
			{
				if (Swimming)
				{
					StopSwim(float.MinValue);
				}
				HeadUnderwater = false;
				return false;
			}
			float floor = world.HeightAt(p.x, p.z);
			if (Physics.SphereCast(p + Vector3.up * 0.9f, 0.2f, Vector3.down, out var hit, 3.5f, -261, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(transform))
			{
				floor = Mathf.Max(floor, hit.point.y);
			}
			if (!Swimming)
			{
				if (mantleT <= 0f && !(PlayerStats.Creative && flying) && p.y < 0f - s.swimDepth && floor < 0f - s.swimDepth)
				{
					StartSwim();
					p = transform.position;
				}
				else
				{
					HeadUnderwater = cam != null && p.y < -0.6f && cam.transform.position.y < Sea.Height(cam.transform.position) - 0.02f;
					return false;
				}
			}
			else if (floor > 0.15f - s.swimDepth && p.y - floor < 0.9f && Swim.vel.y < 1f)
			{
				StopSwim(floor);
				return false;
			}
			bool typing = InventoryUI.Typing | blocked;
			Vector2 move = typing ? Vector2.zero : GameInput.Move;
			bool sprint = !typing && GameInput.Held(Act.Sprint) && move.y > 0.1f && canRun && Stats.stamina > 1f;
			bool up = !typing && GameInput.Held(Act.SwimUp);
			bool down = !typing && GameInput.Held(Act.SwimDown);
			IsMoving = move.sqrMagnitude > 0.0025f;
			IsRunning = sprint;
			Quaternion look = Quaternion.Euler(0f, yaw, 0f);
			transform.rotation = look;
			if (up && move.y > 0.1f && !Swim.diving && Stats.stamina >= 4f && TryMantle(look * Vector3.forward, s.swimClimb))
			{
				Stats.stamina -= 4f;
				Swimming = false;
				swimVar.Value = false;
				HeadUnderwater = false;
				SetHeight(StandH);
				airPeak = p.y;
				Fx.Splash(new Vector3(p.x, Swim.water, p.z), 0.4f);
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("Water", p, 0.7f, 20f, 0.08f, 0.9f);
				}
				return false;
			}
			if (!cc.enabled)
			{
				cc.enabled = true;
			}
			// petits pas : sur une image lente, un seul grand pas ferait rebondir le nageur hors de l'eau
			int nPas = Mathf.Clamp(Mathf.CeilToInt(dt / 0.034f), 1, 12);
			float pas = dt / nPas;
			for (int k = 0; k < nPas; k++)
			{
				Vector3 v = Swim.Tick(pas, s, move, yaw, pitch, up, down, sprint, speedFactor, transform.position);
				CollisionFlags touched = cc.Move(v * pas);
				if ((touched & CollisionFlags.Sides) != 0)
				{
					Swim.vel.x = cc.velocity.x;
					Swim.vel.z = cc.velocity.z;
				}
				if (((touched & CollisionFlags.Below) != 0 && v.y < 0f) || ((touched & CollisionFlags.Above) != 0 && v.y > 0f))
				{
					Swim.vel.y = 0f;
				}
			}
			vy = 0f;
			hVel = Vector3.zero;
			grounded = false;
			airPeak = transform.position.y;
			HeadUnderwater = cam != null && cam.transform.position.y < Swim.water - 0.02f;
			UnderwaterFx.Tick(HeadUnderwater);
			return true;
		}

		public Vehicle Riding { get; private set; }

		/// <summary>Faux juste après être descendu : le même appui ne doit pas faire remonter.</summary>
		public bool CanRide => Riding == null && Time.time - leftT > 0.3f;

		/// <summary>Position à enregistrer : à côté du véhicule, pas dedans ; en haut du mur en cours d'escalade.</summary>
		public Vector3 SavePosition => (Riding != null) ? ExitSpot(Riding) : ((mantleT > 0f) ? mantleTo : transform.position);

		public void Punch(float pitchDeg, float yawDeg)
		{
			punchVel += new Vector2(pitchDeg, yawDeg) * 18f;
		}

		private void Awake()
		{
			cc = GetComponent<CharacterController>();
			nt = GetComponent<NetworkTransform>();
			cc.height = 1.8f;
			cc.radius = 0.3f;
			cc.center = new Vector3(0f, 0.9f, 0f);
			cc.slopeLimit = 50f;
			cc.stepOffset = 0.45f;
			cc.skinWidth = 0.03f;
			cc.minMoveDistance = 0f;
			Stats = GetComponent<PlayerStats>();
			Inventory = GetComponent<PlayerInventory>();
			Tools = GetComponent<PlayerTools>();
			BuildBody();
		}

		public override void OnNetworkSpawn()
		{
			name = "Joueur " + (OwnerClientId + 1);
			if (GameManager.I != null && !GameManager.I.Players.Contains(this))
			{
				GameManager.I.Players.Add(this);
			}
			yaw = transform.eulerAngles.y;
			lastPos = transform.position;
			if (IsOwner)
			{
				GameManager.I.LocalPlayer = this;
				if (cam == null)
				{
					cam = Camera.main;
				}
				if (cam != null)
				{
					cam.nearClipPlane = 0.04f;
					torch = MakeTorch(cam.transform, Vector3.zero);
				}
				Cursor.lockState = CursorLockMode.Locked;
				Cursor.visible = false;
			}
			else
			{
				torch = MakeTorch(transform, new Vector3(0.25f, 1.45f, 0.3f));
				torch.shadows = LightShadows.None;
			}
		}

		public override void OnNetworkDespawn()
		{
			if (GameManager.I != null)
			{
				GameManager.I.Players.Remove(this);
				if (GameManager.I.LocalPlayer == this)
				{
					GameManager.I.LocalPlayer = null;
					UnderwaterFx.Stop();
				}
			}
		}

		private static Light MakeTorch(Transform parent, Vector3 local)
		{
			GameObject gameObject = new GameObject("Lampe torche");
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = local;
			Light light = Lights.Spot(gameObject, Palette.SunDay, 900f, 45f, 55f, 25f, shadows: true);
			light.enabled = false;
			return light;
		}

		public void Kick(float degrees)
		{
			pitch = Mathf.Clamp(pitch - degrees, -89f, 89f);
			yaw += RecoilPattern[recoilIdx++ % RecoilPattern.Length] * degrees;
			recoilBack += degrees * 0.85f;
			lastKickT = Time.time;
		}

		private void RecoverRecoil(float dt)
		{
			if (Time.time - lastKickT > 0.35f)
			{
				recoilIdx = 0;
			}
			if (!(recoilBack <= 0f) && !(Time.time - lastKickT < 0.08f))
			{
				float num = Mathf.Min(recoilBack, (4f + recoilBack * 5f) * dt);
				pitch = Mathf.Clamp(pitch + num, -89f, 89f);
				recoilBack -= num;
			}
		}

		public void Teleport(Vector3 p)
		{
			StopRiding();
			mantleT = 0f;
			cc.enabled = false;
			transform.position = p;
			cc.enabled = true;
			if (Swimming)
			{
				Swimming = false;
				swimVar.Value = false;
				HeadUnderwater = false;
				SetHeight(StandH);
				eyeH = EyeStand;
			}
			vy = 0f;
			lastPos = p;
			hVel = Vector3.zero;
			airPeak = p.y;
			if (nt != null && IsSpawned && IsOwner)
			{
				nt.Teleport(p, transform.rotation, transform.localScale);
			}
		}

		private static void Survivor(Material m)
		{
			if (m.HasProperty("_BaseColor"))
			{
				Color color = m.GetColor("_BaseColor");
				string text = m.name.ToLowerInvariant();
				if (text.Contains("skin"))
				{
					m.SetColor("_BaseColor", Palette.Hex("A07A62"));
					m.SetFloat("_Smoothness", 0.25f);
				}
				else if (text.Contains("face") || text.Contains("eye"))
				{
					m.SetColor("_BaseColor", Palette.Hex("2A2420"));
				}
				else if (!text.Contains("hair"))
				{
					if (text.Contains("pant"))
					{
						color = Palette.Hex("4E4A3C");
					}
					else
					{
						color = ((text.Contains("shoe") || text.Contains("boot")) ? Palette.Hex("2E2620") : Palette.Hex("4A5442"));
					}
					color.a = 1f;
					m.SetColor("_BaseColor", color);
					m.SetFloat("_Smoothness", 0.12f);
				}
			}
		}

		private void BuildBody()
		{
			body = new GameObject("Corps").transform;
			body.SetParent(transform, worldPositionStays: false);
			Rig = (Kenney.On ? CharacterRig.Spawn(Kenney.Survivors[(uint)(OwnerClientId % (ulong)Kenney.Survivors.Length)], body, 1.78f) : CharacterRig.Spawn("Soldat_Mercenaire", body, 1.78f, null, (OwnerClientId % 2 == 0) ? "brun" : "gris"));
			if (Rig == null)
			{
				Rig = CharacterRig.Spawn("Casual2_Male", body, 1.78f, Survivor);
			}
			bodyRenderers = ((!(Rig != null)) ? new Renderer[0] : new Renderer[1] { Rig.skin });
		}

		private void Update()
		{
			float deltaTime = Time.deltaTime;
			Vector3 vector = transform.position - lastPos;
			vector.y = 0f;
			lastPos = transform.position;
			float speed = vector.magnitude / Mathf.Max(deltaTime, 0.0001f);
			bool flag = Stats != null && Stats.IsDead;
			if (Rig != null && !flag)
			{
				Rig.Move(speed, 1.25f);
			}
			body.localScale = new Vector3(1f, Mathf.Lerp(body.localScale.y, (IsCrouching && !flag) ? 0.78f : 1f, deltaTime * 12f), 1f);
			// vu par les autres : le nageur s'allonge sous la surface au lieu de marcher debout dans l'eau
			bool laid = !flag && (IsOwner ? Swimming : swimVar.Value);
			layT = Mathf.MoveTowards(layT, laid ? 1f : 0f, deltaTime * 2.5f);
			float lay = layT * layT * (3f - 2f * layT);
			body.localRotation = Quaternion.Euler(74f * lay, 0f, 0f);
			body.localPosition = new Vector3(0f, 0.72f, -0.95f) * lay;
			if (torch != null)
			{
				torch.enabled = TorchOn && !flag;
			}
			if (!flag)
			{
				Footsteps(vector.magnitude, speed);
			}
			if (!IsOwner || !IsSpawned)
			{
				return;
			}
			Mouse current = Mouse.current;
			bool flag2 = InventoryUI.TypingOrOpen || (GameHud.I != null && GameHud.I.MapOpen);
			if (flag || !inputEnabled)
			{
				bool isMoving = (IsRunning = false);
				IsMoving = isMoving;
				Gravity(deltaTime, Vector3.zero);
				return;
			}
			if (!flag2 && current != null && current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
			{
				Cursor.lockState = CursorLockMode.Locked;
				Cursor.visible = false;
			}
			if (!flag2 && GameInput.Down(Act.View))
			{
				firstPerson = !firstPerson;
			}
			if (!flag2 && GameInput.Down(Act.Torch))
			{
				torchVar.Value = !torchVar.Value;
				if (GameAudio.I != null)
				{
					GameAudio.I.Play2D("Torch", 0.6f);
				}
			}
			if (current != null && Cursor.lockState == CursorLockMode.Locked && !flag2)
			{
				Vector2 vector2 = current.delta.ReadValue();
				yaw += vector2.x * mouseSensitivity;
				pitch = Mathf.Clamp(pitch - vector2.y * mouseSensitivity, -89f, 89f);
			}
			if (!flag2)
			{
				Vector2 vector3 = GameInput.PadLook(deltaTime, Tools != null && Tools.Aiming);
				yaw += vector3.x;
				pitch = Mathf.Clamp(pitch - vector3.y, -89f, 89f);
			}
			RecoverRecoil(deltaTime);
			WorldGenerator worldGenerator = ((GameManager.I != null) ? GameManager.I.world : null);
			Vector3 position = transform.position;
			if (SwimTick(deltaTime, worldGenerator, flag2))
			{
				return;
			}
			UnderwaterFx.Tick(HeadUnderwater);
			if (Riding != null)
			{
				ridingT += deltaTime;
				if (Riding.IsSpawned && (!(ridingT > 2f) || Riding.rider.Value == OwnerClientId))
				{
					Vector2 vector6 = ((InventoryUI.Typing | flag2) ? Vector2.zero : GameInput.Move);
					float y2 = vector6.y;
					float x2 = vector6.x;
					if (Riding.IsOwner)
					{
						Riding.Drive(y2, x2, GameInput.Held(Act.Sprint), deltaTime);
					}
					if (cc.enabled)
					{
						cc.enabled = false;
					}
					transform.position = Riding.Seat;
					vy = 0f;
					bool isMoving = (IsRunning = false);
					IsMoving = isMoving;
					if (!flag2 && GameInput.Down(Act.Interact) && ridingT > 0.3f)
					{
						StopRiding();
					}
					return;
				}
				StopRiding();
			}
			bool typing = InventoryUI.Typing;
			Vector2 vector7 = ((typing || (flag2 && GameInput.UsingPad)) ? Vector2.zero : GameInput.Move);
			float x3 = vector7.x;
			float num2 = vector7.y;
			if (AutoWalk)
			{
				num2 = 1f;
				yaw += 25f * deltaTime;
			}
			IsMoving = x3 * x3 + num2 * num2 > 0.0025f;
			bool flag6 = !typing && GameInput.Held(Act.Crouch);
			if (!flag6 && crouching && !CanStand())
			{
				flag6 = true;
			}
			if (flag6 != crouching)
			{
				crouching = flag6;
				crouchVar.Value = flag6;
				SetHeight(flag6 ? 1.2f : 1.8f);
			}
			IsRunning = IsMoving && !typing && GameInput.Held(Act.Sprint) && !crouching && num2 > 0.1f && canRun;
			float num3 = (crouching ? crouchSpeed : (IsRunning ? runSpeed : walkSpeed)) * speedFactor;
			if (num2 < -0.1f && !IsRunning)
			{
				num3 *= 0.8f;
			}
			if (transform.position.y < -0.15f && !Zones.Underground(transform.position))
			{
				// plus l'eau est haute, plus elle freine
				num3 *= Mathf.Lerp(0.9f, 0.42f, Mathf.InverseLerp(-0.15f, -1.2f, transform.position.y));
			}
			Quaternion quaternion = Quaternion.Euler(0f, yaw, 0f);
			Vector3 vector8 = quaternion * Vector3.ClampMagnitude(new Vector3(x3, 0f, num2), 1f) * num3;
			float num4;
			if (grounded)
			{
				num4 = ((vector8.sqrMagnitude >= hVel.sqrMagnitude) ? 40f : 30f);
			}
			else
			{
				num4 = 6f;
			}
			hVel = Vector3.MoveTowards(hVel, vector8, num4 * deltaTime);
			if (PlayerStats.Creative)
			{
				if (!flying && !grounded && !typing && !flag2 && GameInput.Down(Act.Jump))
				{
					flying = true;
				}
				if (flying)
				{
					float num5 = ((typing | flag2) ? 0f : ((GameInput.Held(Act.Jump) ? 1f : 0f) - (GameInput.Held(Act.Crouch) ? 1f : 0f)));
					hVel = Vector3.MoveTowards(hVel, vector8 * 2.5f, 60f * deltaTime);
					vy = 0f;
					cc.Move((hVel + Vector3.up * num5 * 7f) * deltaTime);
					Probe();
					transform.rotation = quaternion;
					airPeak = transform.position.y;
					if (grounded && num5 <= 0f)
					{
						flying = false;
					}
					return;
				}
			}
			else
			{
				flying = false;
			}
			if (mantleT > 0f)
			{
				mantleT -= deltaTime;
				float num6 = Mathf.Clamp01(1f - mantleT / mantleDur);
				float t = num6 * num6 * (3f - 2f * num6);
				Vector3 position2 = Vector3.Lerp(Vector3.Lerp(mantleFrom, mantleBord, num6 * 3f), mantleTo, t);
				position2.y = Mathf.Lerp(mantleFrom.y, mantleTo.y, Mathf.Clamp01(num6 * 1.6f)) + Mathf.Sin(num6 * MathF.PI) * 0.12f;
				cc.enabled = false;
				transform.position = position2;
				cc.enabled = true;
				transform.rotation = quaternion;
				vy = 0f;
				hVel = quaternion * Vector3.forward * 1.5f;
				landT = 0.12f;
				if (mantleT <= 0f)
				{
					grounded = true;
					airPeak = position2.y;
				}
				return;
			}
			if (!typing && !flag2 && num2 > 0.1f && !crouching && (GameInput.Down(Act.Jump) || (!grounded && GameInput.Held(Act.Jump))) && Stats.stamina >= 4f && TryMantle(quaternion * Vector3.forward))
			{
				Stats.stamina -= 4f;
				jumpBufT = 0f;
				if (Rig != null)
				{
					Rig.Jump();
				}
				if (GameAudio.I != null)
				{
					GameAudio.I.Play2D("Swing", 0.2f);
				}
				return;
			}
			if (!typing && !flag2 && GameInput.Down(Act.Jump))
			{
				jumpBufT = 0.15f;
			}
			else
			{
				jumpBufT -= deltaTime;
			}
			coyoteT = ((grounded && !steep) ? 0.12f : (coyoteT - deltaTime));
			if (jumpBufT > 0f && coyoteT > 0f && vy <= 0.5f && !crouching && Stats.stamina >= 4f)
			{
				vy = Mathf.Sqrt(2f * gravity * jumpHeight);
				jumpBufT = (coyoteT = 0f);
				grounded = false;
				Stats.stamina -= 6f;
				if (Rig != null)
				{
					Rig.Jump();
				}
				if (GameAudio.I != null)
				{
					GameAudio.I.Play2D("Swing", 0.15f);
				}
			}
			Gravity(deltaTime, hVel);
			transform.rotation = quaternion;
			if (IsMoving && grounded)
			{
				walkT += deltaTime * hVel.magnitude * 1.9f;
			}
			bobAmp = Mathf.Lerp(bobAmp, (IsMoving && grounded) ? Mathf.Clamp01(hVel.magnitude / runSpeed) : 0f, deltaTime * 8f);
			bobT = walkT;
			landT = Mathf.Max(0f, landT - deltaTime);
		}

		public void StartRiding(Vehicle v)
		{
			Riding = v;
			ridingT = 0f;
			v.MountRpc();
		}

		public void StopRiding()
		{
			Vehicle riding = Riding;
			Riding = null;
			if (!(riding == null))
			{
				if (riding.IsSpawned)
				{
					riding.DismountRpc();
				}
				leftT = Time.time;
				transform.position = ExitSpot(riding);
				cc.enabled = true;
			}
		}

		// place libre où descendre : côtés, puis arrière et avant, sinon sur le véhicule ; ni dans un mur ni au fond de l'eau.
		// Le sec (quai, berge) passe avant l'eau où l'on a pied, qui passe avant la nage : accosté à gauche, on ne tombe pas à droite.
		private Vector3 ExitSpot(Vehicle v)
		{
			Transform t = v.transform;
			GameManager g = GameManager.I;
			bool barque = v.IsBoat;
			float haut = (barque ? 2.6f : 1.5f);
			int essais = (barque ? 8 : 4);
			int meilleur = int.MaxValue;
			Vector3 choix = t.position + Vector3.up * 1.7f;
			for (int i = 0; i < essais; i++)
			{
				bool cote = i % 4 < 2;
				Vector3 dir = cote ? t.right : (-t.forward);
				float ecart = (barque ? (cote ? ((i < 4) ? 2f : 3f) : ((i < 4) ? 3.4f : 4.6f)) : (cote ? 1.4f : 1.7f));
				Vector3 p = t.position + dir * ((i % 2 == 0) ? ecart : (0f - ecart)) + Vector3.up * haut;
				bool touche = Physics.Raycast(p, Vector3.down, out var sol, haut + 4.5f, -261, QueryTriggerInteraction.Ignore);
				if (touche)
				{
					p = sol.point + Vector3.up * 0.1f;
				}
				int rang = 0;
				if (g != null && g.world != null && g.world.HeightAt(p.x, p.z) < 0f && !Zones.Dry(p))
				{
					float nage = -0.1f - g.settings.swimDepth;
					if (!touche || p.y < nage)
					{
						p.y = nage;
						rang = 2;
					}
					else if (p.y < -0.3f)
					{
						rang = 1;
					}
				}
				else if (!touche)
				{
					rang = 4;
				}
				if (touche && rang < 2 && sol.normal.y < 0.7f)
				{
					rang = 3;
				}
				if (rang >= meilleur || Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 1.45f, 0.27f, -261, QueryTriggerInteraction.Ignore))
				{
					continue;
				}
				// un mur entre les deux : on regarde à hauteur d'homme jusqu'au-dessus du véhicule, puis on descend (le bord d'un quai n'est pas un mur)
				Vector3 dessus = new Vector3(t.position.x, Mathf.Max(p.y, t.position.y) + 1f, t.position.z);
				if (Mur(p + Vector3.up, dessus, v) || Mur(dessus, t.position + Vector3.up, v))
				{
					continue;
				}
				meilleur = rang;
				choix = p;
			}
			return choix;
		}

		private static bool Mur(Vector3 de, Vector3 vers, Vehicle v)
		{
			return Physics.Linecast(de, vers, out var mur, -261, QueryTriggerInteraction.Ignore) && mur.collider.GetComponentInParent<Vehicle>() != v;
		}

		private void Gravity(float dt, Vector3 move)
		{
			if (!cc.enabled)
			{
				return;
			}
			if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hitInfo, 0.8f, -261, QueryTriggerInteraction.Ignore))
			{
				TrainCar componentInParent = hitInfo.collider.GetComponentInParent<TrainCar>();
				if (componentInParent != null && componentInParent.train != null)
				{
					cc.Move(componentInParent.train.Delta);
				}
			}
			if (grounded && steep)
			{
				Vector3 normalized = Vector3.ProjectOnPlane(Vector3.down, groundNormal).normalized;
				move = Vector3.ProjectOnPlane(move, groundNormal) * 0.3f + normalized * 5f;
			}
			if (grounded && vy <= 0f)
			{
				vy = -2f;
			}
			else
			{
				vy -= gravity * dt;
			}
			vy = Mathf.Max(vy, -45f);
			float num = vy;
			bool flag = grounded;
			// chute dans l'eau profonde : on s'arrête juste sous la surface, la nage prend le relais à l'image suivante
			Vector3 chute = Vector3.up * vy * dt;
			if (vy < 0f && GameManager.I != null && GameManager.I.world != null)
			{
				Vector3 la = transform.position;
				float seuil = 0f - GameManager.I.settings.swimDepth;
				if (la.y >= seuil && la.y + chute.y < seuil - 0.3f && !Zones.Dry(la) && GameManager.I.world.HeightAt(la.x, la.z) < seuil - 0.6f)
				{
					chute.y = seuil - 0.3f - la.y;
				}
			}
			if ((cc.Move(move * dt + chute) & CollisionFlags.Above) != 0 && vy > 0f)
			{
				vy = 0f;
			}
			Probe();
			if ((!grounded & flag) && num <= 0f && Physics.SphereCast(transform.position + Vector3.up * (cc.radius + 0.05f), cc.radius * 0.9f, Vector3.down, out var hitInfo2, 0.45f, -261, QueryTriggerInteraction.Ignore) && Vector3.Angle(hitInfo2.normal, Vector3.up) < cc.slopeLimit)
			{
				cc.Move(Vector3.down * (hitInfo2.distance + 0.02f));
				Probe();
			}
			if (!grounded)
			{
				airPeak = Mathf.Max(airPeak, transform.position.y);
			}
			if (grounded && !flag)
			{
				Land(0f - num);
			}
			if (grounded)
			{
				airPeak = transform.position.y;
			}
		}

		private bool TryMantle(Vector3 fwd, float reach = 1.7f)
		{
			Vector3 position = transform.position;
			int layerMask = -261;
			RaycastHit hitInfo = default;
			bool wall = Physics.SphereCast(position + Vector3.up * 0.75f, 0.18f, fwd, out hitInfo, 0.75f, layerMask, QueryTriggerInteraction.Ignore) || Physics.SphereCast(position + Vector3.up * 1.35f, 0.18f, fwd, out hitInfo, 0.75f, layerMask, QueryTriggerInteraction.Ignore);
			// depuis l'eau, le bord d'un quai ou d'un pont est mince : on le cherche sur toute la hauteur que les bras atteignent
			for (float h = 1.05f; !wall && reach > 1.7f && h < reach; h += 0.3f)
			{
				wall = Physics.SphereCast(position + Vector3.up * h, 0.18f, fwd, out hitInfo, 0.75f, layerMask, QueryTriggerInteraction.Ignore);
			}
			// le nageur a glissé sous le bord : on recule jusqu'à l'air libre, puis on cherche le bord depuis là
			Vector3 depart = position;
			if (reach > 1.7f && (!wall || Physics.Raycast(position + Vector3.up, Vector3.up, 1.4f, layerMask, QueryTriggerInteraction.Ignore)))
			{
				wall = false;
				for (float recul = 0.2f; !wall && recul < 1.5f; recul += 0.2f)
				{
					Vector3 q = depart - fwd * recul;
					if (Physics.Raycast(q + Vector3.up, Vector3.up, reach, layerMask, QueryTriggerInteraction.Ignore) || Physics.CheckSphere(q + Vector3.up * 1.4f, cc.radius, layerMask, QueryTriggerInteraction.Ignore))
					{
						continue;
					}
					for (float h = 1.05f; !wall && h < reach; h += 0.2f)
					{
						wall = Physics.SphereCast(q + Vector3.up * h, 0.12f, fwd, out hitInfo, 0.9f, layerMask, QueryTriggerInteraction.Ignore);
					}
					position = q;
				}
			}
			if (!wall)
			{
				return false;
			}
			if (hitInfo.collider.GetComponentInParent<CharacterController>() != null || hitInfo.collider.attachedRigidbody != null)
			{
				return false;
			}
			if (!Physics.Raycast(position + fwd * (hitInfo.distance + 0.18f + cc.radius + 0.12f) + Vector3.up * (reach + 0.5f), Vector3.down, out var hitInfo2, reach + 0.5f, layerMask, QueryTriggerInteraction.Ignore))
			{
				return false;
			}
			float num = hitInfo2.point.y - position.y;
			if (num < 0.5f || num > reach || Vector3.Angle(hitInfo2.normal, Vector3.up) > cc.slopeLimit)
			{
				return false;
			}
			float num2 = cc.radius * 0.95f;
			Vector3 vector = hitInfo2.point + Vector3.up * 0.06f;
			if (Physics.CheckCapsule(vector + Vector3.up * num2, vector + Vector3.up * (1.8f - num2), num2, layerMask, QueryTriggerInteraction.Ignore))
			{
				return false;
			}
			if (Physics.Raycast(position + Vector3.up * 1.6f, Vector3.up, num + 0.3f, layerMask, QueryTriggerInteraction.Ignore))
			{
				return false;
			}
			mantleFrom = depart;
			mantleBord = position;
			mantleTo = vector;
			mantleDur = 0.32f * Mathf.Lerp(0.8f, 1.3f, Mathf.InverseLerp(0.5f, 1.7f, num)) * ((reach > 1.7f) ? 2f : 1f);
			mantleT = mantleDur;
			return true;
		}

		private void Probe()
		{
			float num = cc.radius * 0.92f;
			Vector3 origin = transform.position + Vector3.up * (num + 0.06f);
			if (Physics.SphereCast(origin, num, Vector3.down, out var hitInfo, 0.14f, -261, QueryTriggerInteraction.Ignore) && hitInfo.collider.transform != transform)
			{
				groundNormal = hitInfo.normal;
				grounded = true;
				steep = Vector3.Angle(hitInfo.normal, Vector3.up) > cc.slopeLimit && (!Physics.Raycast(origin, Vector3.down, out var hitInfo2, 0.5f, -261, QueryTriggerInteraction.Ignore) || !(Vector3.Angle(hitInfo2.normal, Vector3.up) <= cc.slopeLimit));
			}
			else
			{
				grounded = cc.isGrounded;
				groundNormal = Vector3.up;
				steep = false;
			}
		}

		private void Land(float impact)
		{
			landT = Mathf.Clamp(impact / 12f, 0.08f, 0.45f);
			if (impact > 4f && GameAudio.I != null && GameManager.I != null && GameManager.I.world != null)
			{
				GameAudio.I.Step(transform.position, GameManager.I.world.BiomeAt(transform.position.x, transform.position.z), water: false, Mathf.Clamp01(impact / 10f), 18f);
			}
			if (impact > 9.5f && Stats != null && !Zones.Safe(transform.position))
			{
				float num = (impact - 9.5f) * 9f;
				Stats.HurtRpc(num);
				Punch(6f + num * 0.2f, 0f);
				if (IsOwner)
				{
					NoiseSystem.Emit(transform.position, 14f, footstep: true);
				}
			}
		}

		private void SetHeight(float h)
		{
			cc.height = h;
			cc.center = new Vector3(0f, h / 2f, 0f);
		}

		private bool CanStand()
		{
			float num = cc.radius * 0.95f;
			RaycastHit hitInfo;
			return !Physics.SphereCast(transform.position + Vector3.up * (1.2f - num), num, Vector3.up, out hitInfo, 0.6199999f, -261, QueryTriggerInteraction.Ignore);
		}

		private void OnControllerColliderHit(ControllerColliderHit hit)
		{
			Rigidbody attachedRigidbody = hit.collider.attachedRigidbody;
			if (!(attachedRigidbody == null) && !attachedRigidbody.isKinematic && !(hit.moveDirection.y < -0.3f))
			{
				attachedRigidbody.AddForceAtPosition(new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z) * Mathf.Min(hVel.magnitude, 6f) * 0.6f, hit.point, ForceMode.Impulse);
			}
		}

		private void Footsteps(float moved, float speed)
		{
			if (!(IsOwner ? grounded : cc.isGrounded) && IsOwner)
			{
				return;
			}
			stepT -= moved;
			if (stepT > 0f || speed < 0.4f)
			{
				return;
			}
			bool flag = speed > 4.8f;
			bool isCrouching = IsCrouching;
			ref float reference = ref stepT;
			float num;
			if (flag)
			{
				num = 1.55f;
			}
			else
			{
				num = (isCrouching ? 0.75f : 1.15f);
			}
			reference = num;
			GameManager i = GameManager.I;
			if (!(i == null) && i.Ready)
			{
				bool flag2 = transform.position.y < -0.25f && !Zones.Underground(transform.position);
				Biome biome = i.world.BiomeAt(transform.position.x, transform.position.z);
				if (GameAudio.I != null)
				{
					GameAudio i2 = GameAudio.I;
					Vector3 position = transform.position;
					Biome biome2 = biome;
					bool water = flag2;
					float volume;
					if (isCrouching)
					{
						volume = 0.22f;
					}
					else
					{
						volume = (flag ? 0.8f : 0.48f);
					}
					i2.Step(position, biome2, water, volume, IsOwner ? 18f : 28f);
				}
				if (IsOwner)
				{
					GameSettings settings = i.settings;
					NoiseSystem.Emit(transform.position, (isCrouching ? settings.noiseCrouch : (flag ? settings.noiseRun : settings.noiseWalk)) + (flag2 ? 4f : 0f), footstep: true);
				}
			}
		}

		private void LateUpdate()
		{
			if (!IsOwner || cam == null || Cinematique.Active)
			{
				return;
			}
			bool inFirstPerson = InFirstPerson;
			Quaternion quaternion = Quaternion.Euler(pitch, yaw, 0f);
			eyeH = Mathf.Lerp(eyeH, Swimming ? Swimmer.Eye : (crouching ? 1.08f : 1.62f), Time.deltaTime * (mantleT > 0f ? 5f : 12f));
			float num = eyeH;
			punchVel += (-punch * 220f - punchVel * 22f) * Time.deltaTime;
			punch += punchVel * Time.deltaTime;
			Vector3 vector = transform.position + Vector3.up * num;
			Renderer[] array = bodyRenderers;
			foreach (Renderer renderer in array)
			{
				if (renderer != null)
				{
					renderer.shadowCastingMode = ((!inFirstPerson) ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly);
				}
			}
			if (inFirstPerson)
			{
				Vector3 vector2 = new Vector3(Mathf.Cos(bobT) * 0.035f, Mathf.Abs(Mathf.Sin(bobT)) * 0.05f - 0.025f, 0f) * (HeadBob ? bobAmp : 0f) + Vector3.down * Mathf.Sin(Mathf.Clamp01(landT / 0.45f) * MathF.PI) * landT * 0.35f;
				Quaternion quaternion2 = Quaternion.Euler(0f - punch.x, punch.y, Mathf.Cos(bobT) * 0.6f * (HeadBob ? bobAmp : 0f));
				if (layT > 0f && HeadBob)
				{
					// la tête monte à chaque brassée et roule en crawl
					float ph = Swim.phase * MathF.PI * 2f;
					float cr = Swim.crawl;
					vector2 += new Vector3(0f, (Mathf.Sin(ph - 0.6f) * 0.03f * (1f - cr) + Mathf.Sin(ph * 2f) * 0.012f * cr) * Mathf.Lerp(0.4f, 1f, Swim.power), 0f) * layT;
					quaternion2 *= Quaternion.Euler(Mathf.Sin(ph) * -0.9f * (1f - cr) * layT * Swim.power, 0f, Mathf.Sin(ph) * (0.4f + 2f * cr) * layT);
				}
				cam.transform.SetPositionAndRotation(vector + quaternion * (Vector3.forward * 0.12f + vector2), quaternion * quaternion2);
				return;
			}
			if (Stats != null && Stats.IsDead)
			{
				quaternion = Quaternion.Euler(35f, yaw + Time.time * 6f, 0f);
			}
			Vector3 vector3 = vector + quaternion * new Vector3(0.18f, 0f, 0f);
			Vector3 vector4 = vector + quaternion * shoulderOffset - vector3;
			float magnitude = vector4.magnitude;
			vector4 /= magnitude;
			float num2 = magnitude;
			if (Physics.SphereCast(vector3, 0.22f, vector4, out var hitInfo, magnitude, -1, QueryTriggerInteraction.Ignore) && hitInfo.transform != transform)
			{
				num2 = Mathf.Max(0.3f, hitInfo.distance - 0.05f);
			}
			camDist = ((num2 < camDist) ? num2 : Mathf.Lerp(camDist, num2, Time.deltaTime * 6f));
			cam.transform.SetPositionAndRotation(vector3 + vector4 * camDist, quaternion);
		}



	}
}
