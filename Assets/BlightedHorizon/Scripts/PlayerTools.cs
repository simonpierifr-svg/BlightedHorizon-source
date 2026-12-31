using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	public class PlayerTools : NetworkBehaviour
	{
		public static bool TestAim;
		// captures : -viser garde l'arme en visée
		public static bool ForceAim;

		private readonly Dictionary<string, string> loaded = new Dictionary<string, string>();

		private readonly Dictionary<string, string> preferred = new Dictionary<string, string>();

		private float torchT;

		private readonly Dictionary<string, int> mags = new Dictionary<string, int>();

		private PlayerController pc;

		private PlayerStats stats;

		private PlayerInventory pinv;

		private ViewModel vm;

		private float cooldown;

		private float reloadT;

		private float reloadDur = 1.8f;

		private string reloadId;

		private float useT;

		private float useDur = 1f;

		private string useId;

		private int useSlot;

		private Transform tpHolder;

		private string tpId = "?";

		private GameObject tpModel;

		private Renderer[] tpRends;

		private int tpShadowMode = -1;

		private Piece piece;

		private float placeYaw;

		private Transform ghost;

		private string ghostKey;

		private static Material ghostOk;

		private static Material ghostBad;

		private bool ghostValid;

		private Transform tinted;

		private bool tintedOk;

		private int pBuilding;

		private Vector3Int pCell;

		private byte pEdge;

		private Vector3 pOrigin;

		private float pYaw;

		private Vector3 pPos;

		private Quaternion pRot;

		private string pWhy;

		private readonly RaycastHit[] hits = new RaycastHit[24];

		private readonly Collider[] overlap = new Collider[16];

		public static int TestLeft;

		public static int TestRight;

		private float sipT;

		private float lastShotT = -99f;

		private ItemDef chargeDef;

		private float chargeT;

		private float comboT;

		private float shoveCd;

		private int comboIdx;

		private bool charging;

		private bool queued;

		private bool repeatHarvest;

		private const float HeavyAfter = 0.28f;

		private readonly Collider[] meleeNear = new Collider[32];

		private readonly List<MonoBehaviour> struck = new List<MonoBehaviour>();

		private static Material chipMat;

		private GameObject bobber;

		private float biteAt;

		private float biteEnd;

		private Vector3 castFrom;

		private bool biting;

		private static Material brass;

		private static Material redShell;

		public int MagSize
		{
			get
			{
				ItemDef itemDef = ((pinv != null) ? pinv.HeldDef : null);
				if (itemDef == null || itemDef.kind != ItemKind.Gun)
				{
					return 0;
				}
				return itemDef.mag;
			}
		}

		public string Prompt { get; private set; }

		public float Spread { get; private set; }

		public bool Aiming { get; private set; }

		// captures de contrôle : arme chargée sans passer par le rechargement
		public void TestLoad(string gun, string ammo)
		{
			mags[gun] = 1;
			loaded[gun] = ammo;
		}

		/// <summary>Munitions restées dans les chargeurs, à rendre dans la sauvegarde.</summary>
		public IEnumerable<ItemStack> LoadedAmmo()
		{
			foreach (KeyValuePair<string, int> mag in mags)
			{
				ItemDef gun = Items.Get(mag.Key);
				if (gun != null && mag.Value > 0)
				{
					yield return ItemStack.Of(loaded.TryGetValue(mag.Key, out var ammo) ? ammo : gun.ammo, mag.Value);
				}
			}
		}

		public int Mag
		{
			get
			{
				string text = ((pinv != null) ? pinv.HeldId : null);
				if (text == null || !mags.TryGetValue(text, out var value))
				{
					return 0;
				}
				return value;
			}
			private set
			{
				string heldId = pinv.HeldId;
				if (!string.IsNullOrEmpty(heldId))
				{
					mags[heldId] = value;
				}
			}
		}

		public float Progress
		{
			get
			{
				if (!(reloadT > 0f))
				{
					if (!(useT > 0f))
					{
						return 0f;
					}
					return 1f - useT / useDur;
				}
				return 1f - reloadT / reloadDur;
			}
		}

		public string ProgressLabel { get; private set; }

		public Piece BuildPiece => piece;

		private GameSettings S => GameManager.I.settings;

		private Camera Cam => pc.cam;

		private void Awake()
		{
			pc = GetComponent<PlayerController>();
			stats = GetComponent<PlayerStats>();
			pinv = GetComponent<PlayerInventory>();
		}

		public override void OnNetworkDespawn()
		{
			HideGhost();
			EndFishing();
			if (vm != null)
			{
				UnityEngine.Object.Destroy(vm.gameObject);
			}
		}

		// l'élan d'un coup chargé ne survit ni à la mort, ni à la nage, ni à un menu
		private void DropCharge()
		{
			if (charging && vm != null)
			{
				vm.CancelCharge();
			}
			charging = (queued = (repeatHarvest = false));
		}

		private void LateUpdate()
		{
			if (pc.Rig == null || pc.Rig.fistR == null)
			{
				return;
			}
			string text = pinv.HeldId;
			ItemDef itemDef = Items.Get(text);
			if (itemDef != null && (itemDef.kind == ItemKind.Deployable || itemDef.kind == ItemKind.BuildPlan))
			{
				text = "";
			}
			if (text != tpId)
			{
				tpId = text;
				if (tpModel != null)
				{
					UnityEngine.Object.Destroy(tpModel);
				}
				if (tpHolder == null)
				{
					tpHolder = new GameObject("Main droite").transform;
					tpHolder.SetParent(pc.Rig.fistR, worldPositionStays: false);
				}
				tpHolder.localScale = Vector3.one / Mathf.Max(0.0001f, pc.Rig.fistR.lossyScale.x);
				tpModel = ((text.Length > 0) ? HeldModels.Create(text, tpHolder) : null);
				if (IsOwner && tpModel != null)
				{
					Light[] componentsInChildren = tpModel.GetComponentsInChildren<Light>();
					for (int i = 0; i < componentsInChildren.Length; i++)
					{
						componentsInChildren[i].enabled = false;
					}
				}
			}
			if (tpHolder == null)
			{
				return;
			}
			bool flag = itemDef != null && itemDef.kind == ItemKind.Gun;
			pc.Rig.Aim(flag && !stats.IsDead && (Aiming || Time.time - lastShotT < 3f || (pc.IsMoving && !pc.IsRunning)));
			if (flag)
			{
				bool flag2 = Aiming || Time.time - lastShotT < 3f;
				Vector3 position = pc.Rig.fistR.position;
				if (flag2 || (pc.IsMoving && !pc.IsRunning))
				{
					tpHolder.position = Vector3.Lerp(position, transform.position + Vector3.up * (pc.IsCrouching ? 1f : 1.38f) + transform.right * 0.18f, 0.5f);
					tpHolder.rotation = Quaternion.Euler(flag2 ? Mathf.Clamp(pc.Pitch, -50f, 50f) : 12f, pc.Yaw, 0f);
				}
				else
				{
					tpHolder.position = position + transform.forward * 0.06f;
					tpHolder.rotation = Quaternion.Euler((itemDef.id == "pistolet" || itemDef.id == "revolver") ? 70f : 45f, pc.Yaw - 12f, 0f);
				}
			}
			else if (itemDef != null && HeldModels.HasEdge(itemDef.id))
			{
				tpHolder.localPosition = Vector3.zero;
				Vector3 vector = Quaternion.LookRotation(transform.forward, Vector3.up) * Quaternion.Euler(-40f, 0f, 0f) * Vector3.forward;
				tpHolder.rotation = Quaternion.LookRotation(vector, Vector3.ProjectOnPlane(transform.forward, vector));
			}
			else
			{
				tpHolder.localPosition = Vector3.zero;
				tpHolder.rotation = Quaternion.LookRotation(transform.forward, Vector3.up) * Quaternion.Euler(-40f, 0f, 0f);
			}
			if (tpModel != null)
			{
				if (tpRends == null || tpRends.Length == 0 || tpRends[0] == null || !tpRends[0].transform.IsChildOf(tpModel.transform))
				{
					tpRends = tpModel.GetComponentsInChildren<Renderer>();
					tpShadowMode = -1;
				}
				int num = ((!IsOwner || !pc.InFirstPerson) ? 1 : 3);
				if (num != tpShadowMode)
				{
					tpShadowMode = num;
					Renderer[] array = tpRends;
					foreach (Renderer renderer in array)
					{
						if (renderer != null)
						{
							renderer.shadowCastingMode = (ShadowCastingMode)num;
						}
					}
				}
			}
			if (tpModel != null)
			{
				tpModel.SetActive(!stats.IsDead);
			}
		}

		private void Update()
		{
			if (!IsOwner || !IsSpawned)
			{
				return;
			}
			if (vm == null && Cam != null)
			{
				vm = ViewModel.Create(pc);
			}
			GameManager i = GameManager.I;
			if (i == null || !i.Ready || Cam == null)
			{
				return;
			}
			float deltaTime = Time.deltaTime;
			cooldown -= deltaTime;
			if (stats.IsDead)
			{
				HideGhost();
				Prompt = null;
				reloadT = (useT = 0f);
				DropCharge();
				EndFishing();
				return;
			}
			if (bobber != null && (pc.Swimming || pinv.HeldId != "canne_peche"))
			{
				EndFishing();
			}
			Keyboard current = Keyboard.current;
			ItemDef heldDef = pinv.HeldDef;
			Spread = 0.004f + stats.stress / 100f * 0.035f + (pc.IsMoving ? 0.012f : 0f) + (pc.IsRunning ? 0.03f : 0f) + ((stats.stamina < 15f) ? 0.01f : 0f) - (pc.IsCrouching ? 0.003f : 0f) + (pc.Grounded ? 0f : 0.04f);
			ItemDef itemDef = Items.Get(pinv.HeldId);
			_ = Mouse.current;
			Aiming = itemDef != null && itemDef.kind == ItemKind.Gun && reloadT <= 0f && !pc.IsRunning && ((TestAim && Application.isEditor) || ForceAim || (GameInput.Held(Act.Aim) && Cursor.lockState == CursorLockMode.Locked)) && !stats.IsDead;
			if (Aiming)
			{
				Spread *= 0.35f;
			}
			if (vm != null)
			{
				vm.Aiming = Aiming;
				vm.ArrowReady = false;
				vm.ArrowId = null;
				if (itemDef != null && (itemDef.id == "arc" || itemDef.id == "arbalete"))
				{
					// flèche encochée, ou celle qu'on va chercher pendant le rechargement
					vm.ArrowReady = Mag > 0;
					vm.ArrowId = ((Mag > 0) ? (loaded.TryGetValue(itemDef.id, out var arrow) ? arrow : itemDef.ammo) : ((reloadT > 0f) ? AmmoFor(itemDef) : null));
				}
			}
			bool flag = heldDef != null && heldDef.damage > 0f;
			WeakSpot.Tick(new Ray(Cam.transform.position, Cam.transform.forward), flag ? heldDef.range : 1.8f, flag ? heldDef.woodPower : 0f, flag ? heldDef.stonePower : 0f);
			Actions(deltaTime, heldDef);
			if (pc.Swimming)
			{
				// les deux mains servent à nager : l'objet est rangé, on peut seulement ramasser, ouvrir ou monter en barque
				HideGhost();
				reloadT = (useT = 0f);
				DropCharge();
				Aiming = false;
				bool hitAny = !InventoryUI.TypingOrOpen && (GameHud.I == null || !GameHud.I.MapOpen);
				RaycastHit seen = default;
				bool sees = hitAny && Look(4.5f, out seen);
				Prompt = hitAny ? (Forage(current, sees, seen) ?? Interact(current, sees, seen, null)) : null;
				GameInput.WestTaken = Prompt != null;
				return;
			}
			if (InventoryUI.TypingOrOpen || (GameHud.I != null && GameHud.I.MapOpen))
			{
				HideGhost();
				DropCharge();
				Prompt = null;
				return;
			}
			bool flag2 = Cursor.lockState == CursorLockMode.Locked;
			bool flag3 = flag2 && GameInput.Down(Act.Attack);
			bool rmb = flag2 && GameInput.Down(Act.Aim);
			bool flag4 = flag2 && GameInput.Held(Act.Attack);
			if (Application.isEditor)
			{
				if (TestLeft > 0)
				{
					TestLeft--;
					flag3 = true;
				}
				if (TestRight > 0)
				{
					TestRight--;
					rmb = true;
				}
			}
			bool any = Look(4.5f, out var best);
			string text = null;
			if (heldDef != null && heldDef.kind == ItemKind.BuildPlan)
			{
				text = BuildPlanMode(flag3, rmb, any, best);
			}
			else if (heldDef != null && heldDef.kind == ItemKind.Deployable)
			{
				text = DeployMode(heldDef, flag3, current, any, best);
			}
			else
			{
				HideGhost();
				if (heldDef != null && heldDef.id == "canne_peche")
				{
					text = FishMode(flag3);
				}
				else if (heldDef != null && heldDef.kind == ItemKind.Hammer)
				{
					text = HammerMode(heldDef, flag3, rmb, current, any, best);
				}
				else if (heldDef != null && heldDef.kind == ItemKind.Gun)
				{
					text = GunMode(heldDef, heldDef.auto ? (flag4 | flag3) : flag3, current);
				}
				else if (heldDef != null && heldDef.kind == ItemKind.Throwable)
				{
					text = ThrowMode(heldDef, flag3);
				}
				else if (heldDef != null && (heldDef.kind == ItemKind.Food || heldDef.kind == ItemKind.Medical))
				{
					text = ConsumeMode(heldDef, flag3);
				}
				else
				{
					MeleeInput(heldDef, flag3, flag4, rmb, deltaTime);
				}
			}
			string text2 = Forage(current, any, best) ?? Interact(current, any, best, heldDef);
			Prompt = text2 ?? text;
			GameInput.WestTaken = text2 != null;
		}

		private void Actions(float dt, ItemDef def)
		{
			if (def != null && def.light > 0f && !pc.Swimming)
			{
				torchT += dt;
				if (torchT >= 1f)
				{
					torchT = 0f;
					pinv.WearHeld(1f);
				}
			}
			if (reloadT > 0f)
			{
				if (def == null || def.kind != ItemKind.Gun || def.id != reloadId)
				{
					reloadT = 0f;
					return;
				}
				reloadT -= dt;
				if (reloadT <= 0f)
				{
					string text = AmmoFor(def);
					int num = Mathf.Min(def.mag - Mag, pinv.inv.Count(text));
					pinv.Remove(text, num);
					Mag += num;
					if (num > 0)
					{
						loaded[def.id] = text;
					}
					if (GameAudio.I != null)
					{
						GameAudio.I.Play2D("Pickup", 0.5f);
					}
				}
			}
			if (!(useT > 0f))
			{
				return;
			}
			if (pinv.selected != useSlot || pinv.HeldId != useId)
			{
				useT = 0f;
				return;
			}
			useT -= dt;
			if (useT <= 0f)
			{
				string msg = stats.Consume(def);
				pinv.ConsumeHeld();
				Say(msg);
			}
		}

		private bool Look(float range, out RaycastHit best)
		{
			best = default;
			float num = float.MaxValue;
			int num2 = Physics.RaycastNonAlloc(Cam.transform.position, Cam.transform.forward, hits, range + (pc.InFirstPerson ? 0f : 3f), -1, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < num2; i++)
			{
				RaycastHit raycastHit = hits[i];
				if (!(raycastHit.transform == transform) && !raycastHit.transform.IsChildOf(transform) && raycastHit.distance < num && !DejaMort(raycastHit.transform))
				{
					num = raycastHit.distance;
					best = raycastHit;
				}
			}
			if (num == float.MaxValue || best.collider is TerrainCollider)
			{
				int num3 = Physics.SphereCastNonAlloc(Cam.transform.position, 0.2f, Cam.transform.forward, hits, range + (pc.InFirstPerson ? 0f : 3f), -1, QueryTriggerInteraction.Ignore);
				float num4 = ((num == float.MaxValue) ? float.MaxValue : (num + 0.3f));
				float num5 = float.MaxValue;
				RaycastHit raycastHit2 = default;
				for (int j = 0; j < num3; j++)
				{
					RaycastHit raycastHit3 = hits[j];
					if (!(raycastHit3.distance <= 0f) && !(raycastHit3.collider is TerrainCollider) && !(raycastHit3.transform == transform) && !raycastHit3.transform.IsChildOf(transform) && raycastHit3.distance < num5 && raycastHit3.distance < num4 && !DejaMort(raycastHit3.transform))
					{
						num5 = raycastHit3.distance;
						raycastHit2 = raycastHit3;
					}
				}
				if (num5 < float.MaxValue)
				{
					best = raycastHit2;
					num = num5;
				}
			}
			if (num < float.MaxValue && !pc.InFirstPerson && Vector3.Distance(best.point, transform.position + Vector3.up * 1.5f) > range)
			{
				return false;
			}
			return num < float.MaxValue;
		}

		private static void Say(string msg)
		{
			if (!string.IsNullOrEmpty(msg) && GameHud.I != null)
			{
				GameHud.I.Toast(msg, 1.4f);
			}
		}

		private static string Key(string k)
		{
			return UI.Key(k);
		}

		private string Forage(Keyboard kb, bool any, RaycastHit hit)
		{
			Transform transform = Cam.transform;
			float num = 2.6f + (pc.InFirstPerson ? 0f : 3f);
			if (Physics.Raycast(transform.position, transform.forward, out var hitInfo, num, 2, QueryTriggerInteraction.Collide) && (!any || hitInfo.distance <= hit.distance + 0.3f))
			{
				Harvest.Node node = Harvest.FromHit(hitInfo);
				if (node != null && Harvest.Pickable(node.kind))
				{
					if (GameInput.Down(Act.Interact))
					{
						NetGame.I.HarvestRpc(node.id, 0f, 0f, 0f);
						if (pc.Rig != null)
						{
							pc.Rig.PickUp();
						}
						if (vm != null)
						{
							vm.Swing(0.4f);
						}
						if (node.kind == Harvest.Kind.Ortie && pinv.inv.slots[34].IsEmpty)
						{
							stats.health = Mathf.Max(1f, stats.health - 3f);
							Say("Aïe, les orties piquent ! (des gants protègent)");
						}
					}
					return Key("E") + "  " + Harvest.PickVerb(node.kind);
				}
			}
			GameManager i = GameManager.I;
			if (i == null || i.world == null)
			{
				return null;
			}
			Vector3 forward = transform.forward;
			if (forward.y > -0.08f)
			{
				return null;
			}
			float num2 = (0f - transform.position.y) / forward.y;
			if (num2 <= 0f || num2 > num + 0.8f || (any && hit.distance < num2))
			{
				return null;
			}
			Vector3 pos = transform.position + forward * num2;
			if (i.world.HeightAt(pos.x, pos.z) > -0.05f)
			{
				return null;
			}
			bool flag = i.world.IsFreshWater(pos.x, pos.z);
			sipT -= Time.deltaTime;
			if (GameInput.Down(Act.Interact) && sipT <= 0f)
			{
				sipT = 1.1f;
				if (vm != null)
				{
					vm.Swing(0.4f);
				}
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("Splat", pos, 0.35f, 8f, 0.1f, 1.6f);
				}
				if (flag)
				{
					stats.thirst = Mathf.Min(100f, stats.thirst + 9f);
					stats.infection = Mathf.Min(100f, stats.infection + 0.4f);
				}
				else
				{
					stats.thirst = Mathf.Max(0f, stats.thirst - 4f);
					Say("L'eau de mer est salée : elle assoiffe encore plus");
				}
			}
			if (flag && GameInput.Down(Act.Alt))
			{
				pinv.Give("eau_sale", 1);
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("Splat", pos, 0.4f, 8f, 0.1f, 1.3f);
				}
			}
			if (!flag)
			{
				return Key("E") + "  Boire l'eau de mer";
			}
			return Key("E") + "  Boire l'eau du lac (pas très saine)    " + Key("X") + "  Remplir une bouteille d'eau sale";
		}

		private string Interact(Keyboard kb, bool any, RaycastHit hit, ItemDef def)
		{
			GameManager i = GameManager.I;
			if (any && hit.distance < 3.2f)
			{
				Document document = hit.collider.GetComponentInParent<Document>();
				if (document != null)
				{
					return Documents.Interagir(document);
				}
				Habitant habitant = hit.collider.GetComponentInParent<Habitant>();
				if (habitant != null)
				{
					return Habitants.Interagir(habitant, pinv);
				}
				LootCrate componentInParent = hit.collider.GetComponentInParent<LootCrate>();
				if (componentInParent != null)
				{
					if (GameInput.Down(Act.Interact))
					{
						if (pc.Rig != null)
						{
							pc.Rig.PickUp();
						}
						if (GameAudio.I != null)
						{
							GameAudio.I.Play("Search", componentInParent.transform.position, 0.8f, 12f);
						}
						NoiseSystem.Emit(transform.position, S.noiseSearch);
						CrateContainer.Request(componentInParent.index);
					}
					return Key("E") + "  Fouiller " + componentInParent.Label + (componentInParent.searched ? "  <color=#9AA6A2>(déjà fouillé)</color>" : "");
				}
				Animal componentInParent2 = hit.collider.GetComponentInParent<Animal>();
				if (componentInParent2 != null && componentInParent2.Dead && !componentInParent2.Skinned)
				{
					bool blade = def != null && (def.id == "machette" || def.id == "hachette" || def.id == "pied_de_biche" || def.id.StartsWith("couteau") || def.id == "epee" || def.id == "hache_pierre");
					if (GameInput.Down(Act.Interact))
					{
						componentInParent2.SkinRpc(blade);
						if (vm != null)
						{
							vm.Swing(0.5f);
						}
					}
					return componentInParent2.Prompt(blade).Replace("<b>E</b>", Key("E"));
				}
				Vehicle componentInParent3 = hit.collider.GetComponentInParent<Vehicle>();
				if (componentInParent3 != null && pc.CanRide)
				{
					if (!componentInParent3.Free)
					{
						return "Quelqu'un est déjà sur " + componentInParent3.Label;
					}
					if (GameInput.Down(Act.Interact))
					{
						pc.StartRiding(componentInParent3);
						string msg;
						if (GameInput.UsingPad)
						{
							msg = "Stick gauche : avancer et tourner · L3 : " + (componentInParent3.IsBoat ? "plein gaz" : "galop") + " · " + GameInput.West + " : descendre";
						}
						else
						{
							msg = (componentInParent3.IsBoat ? "Z/S : avancer, reculer · Q/D : tourner · Maj : plein gaz · E : descendre" : "Z : avancer (Maj : galop) · Q/D : tourner · E : descendre");
						}
						Say(msg);
					}
					return Key("E") + "  " + (componentInParent3.IsBoat ? "Prendre la barre de " : "Monter sur ") + componentInParent3.Label;
				}
				Lift componentInParent4 = hit.collider.GetComponentInParent<Lift>();
				if (componentInParent4 != null)
				{
					if (GameInput.Down(Act.Interact))
					{
						CharacterController component = GetComponent<CharacterController>();
						component.enabled = false;
						transform.position = componentInParent4.target;
						component.enabled = true;
						if (GameAudio.I != null)
						{
							GameAudio.I.Play2D("Open", 0.6f);
							GameAudio.I.Play2D("Hammer", 0.3f);
						}
						Say((componentInParent4.target.y < -17f) ? "Métro : le train fait le tour des stations. Attention aux mercenaires." : "Retour à la surface");
					}
					return Key("E") + "  " + componentInParent4.label;
				}
				CardReader componentInParent5 = hit.collider.GetComponentInParent<CardReader>();
				if (componentInParent5 != null && componentInParent5.door != null)
				{
					return ReaderPrompt(componentInParent5.door, kb);
				}
				Deployable componentInParent6 = hit.collider.GetComponentInParent<Deployable>();
				if (componentInParent6 != null)
				{
					string localName = Raid.LocalName;
					if (def != null && def.id == "cadenas" && !componentInParent6.Locked && (componentInParent6.IsDoor || (componentInParent6.IsContainer && componentInParent6.Kind != "sac")))
					{
						if (GameInput.Down(Act.Interact))
						{
							componentInParent6.LockRpc();
							pinv.ConsumeHeld();
							if (vm != null)
							{
								vm.Swing(0.4f);
							}
							Say("Cadenas posé : toi et les autorisés de l'armoire à outils");
						}
						return Key("E") + "  Poser le cadenas sur " + componentInParent6.Label.ToLowerInvariant();
					}
					if (def != null && def.id == "serrure_code" && !componentInParent6.Locked && (componentInParent6.IsDoor || (componentInParent6.IsContainer && componentInParent6.Kind != "sac")))
					{
						if (GameInput.Down(Act.Interact))
						{
							Deployable target = componentInParent6;
							CodePrompt.Ask("Choisis le code (4 chiffres)", (string c) =>
							{
								target.CodeLockRpc(c);
								Say("Serrure posée, code " + c);
							});
						}
						return Key("E") + "  Poser la serrure à code sur " + componentInParent6.Label.ToLowerInvariant();
					}
					if (componentInParent6.hasCode.Value && !componentInParent6.CanAccess(localName))
					{
						if (GameInput.Down(Act.Interact))
						{
							Deployable target2 = componentInParent6;
							CodePrompt.Ask("Code de la serrure", (string c) =>
							{
								target2.TryCodeRpc(c);
							});
						}
						return Key("E") + "  Taper le code";
					}
					if (componentInParent6.Kind == "table_recherche")
					{
						Recipe recipe = ((def != null) ? Research.RecipeFor(def.id) : null);
						if (GameInput.Down(Act.Interact))
						{
							pinv.Research();
							if (vm != null)
							{
								vm.Swing(0.4f);
							}
						}
						return Key("E") + ((recipe != null) ? ("  Rechercher le plan : " + def.name + " <color=#9AA6A2>(" + Research.Cost(recipe) + " ferraille)</color>") : "  Table de recherche : prends en main l'objet à étudier");
					}
					if (componentInParent6.Kind == "armoire_outils" && GameInput.Down(Act.Alt) && componentInParent6.IsAuthorized(localName))
					{
						InventoryUI.I.OpenContainer(componentInParent6);
					}
					if (GameInput.Down(Act.Interact) && componentInParent6.Kind == "armoire_outils")
					{
						componentInParent6.AuthRpc();
						if (vm != null)
						{
							vm.Swing(0.4f);
						}
					}
					else if (GameInput.Down(Act.Interact))
					{
						if (componentInParent6.IsContainer && !componentInParent6.CanAccess(localName))
						{
							Say("Verrouillé par un cadenas");
							if (GameAudio.I != null)
							{
								GameAudio.I.Play("Empty", componentInParent6.transform.position + Vector3.up, 0.8f, 10f);
							}
						}
						else if (componentInParent6.IsContainer)
						{
							InventoryUI.I.OpenContainer(componentInParent6);
						}
						else if (componentInParent6.Kind == "armoire_outils")
						{
							componentInParent6.AuthRpc();
							if (vm != null)
							{
								vm.Swing(0.4f);
							}
						}
						else if (componentInParent6.Kind == "comptoir")
						{
							InventoryUI.I.OpenTrade();
						}
						else if (componentInParent6.Kind == "caisse_verrouillee")
						{
							componentInParent6.ToggleRpc();
						}
						else if (componentInParent6.Kind == "table_cartes")
						{
							InventoryUI.I.OpenCards();
						}
						else if (componentInParent6.Kind == "roue")
						{
							if (pinv.inv.Count("bons") >= 10)
							{
								pinv.Remove("bons", 10);
								componentInParent6.BetRpc();
								Say("La roue tourne…");
							}
							else
							{
								Say("Il faut " + 10 + " bons pour miser");
							}
						}
						else if (componentInParent6.Kind == "feu" || componentInParent6.IsDoor || componentInParent6.Kind == "piege")
						{
							componentInParent6.ToggleRpc();
						}
						else if (componentInParent6.Kind == "etabli_reparation")
						{
							Say(pinv.RepairHeld());
							if (vm != null)
							{
								vm.Swing(0.4f);
							}
						}
					}
					bool flag = componentInParent6.Kind != "sac" && componentInParent6.Kind != "largage" && !componentInParent6.World && (!componentInParent6.IsContainer || componentInParent6.View.Serialize().Length == 0) && componentInParent6.CanAccess(localName) && Raid.CanBuild(componentInParent6.transform.position, localName);
					if (flag && GameInput.Down(Act.Alt))
					{
						componentInParent6.PickUpRpc();
					}
					return componentInParent6.Prompt().Replace("<b>E</b>", Key("E")) + (flag ? ("    " + Key("X") + "  Ramasser") : "");
				}
			}
			Barricade barricade = null;
			float num = 2.7f;
			foreach (Barricade barricade2 in i.barricades)
			{
				float num2 = Vector3.Distance(barricade2.transform.position, transform.position);
				if (num2 < num)
				{
					num = num2;
					barricade = barricade2;
				}
			}
			if (barricade != null)
			{
				GameSettings s = S;
				int num3 = s.barricadeWoodCost * 10;
				if (GameInput.Down(Act.Barricade))
				{
					BuildBarricade(barricade, num3);
				}
				if (GameInput.Down(Act.Alt) && barricade.IsUp)
				{
					NetGame.I.ClearBarricadeRpc(barricade.index);
					pinv.Give("bois", num3 / 2);
					if (GameAudio.I != null)
					{
						GameAudio.I.Play("Break", barricade.transform.position, 0.8f, 20f);
					}
					NoiseSystem.Emit(barricade.transform.position, 10f);
				}
				if (!barricade.IsUp)
				{
					return Key("B") + "  Barricader la " + barricade.label + " (" + num3 + " bois, bruyant)";
				}
				return Key("B") + "  Renforcer la " + barricade.label + " (" + Mathf.RoundToInt(barricade.health) + "/" + Mathf.RoundToInt(s.barricadeMaxHealth) + ", " + num3 + " bois)    " + Key("X") + "  Démonter";
			}
			return null;
		}

		private void BuildBarricade(Barricade bar, int cost)
		{
			GameSettings s = S;
			if (bar.health >= s.barricadeMaxHealth)
			{
				Say("Barricade au maximum");
				return;
			}
			if (pinv.inv.Count("bois") < cost)
			{
				Say("Il faut " + cost + " bois");
				return;
			}
			if (!bar.IsUp)
			{
				Vector3 vector = bar.transform.InverseTransformPoint(transform.position);
				bool flag = Mathf.Abs(vector.z) < 0.65f && Mathf.Abs(vector.x) < 1.3f;
				foreach (Infected item in Infected.All)
				{
					if (!item.Dead && Vector3.Distance(item.transform.position, bar.transform.position) < 1.1f)
					{
						flag = true;
					}
				}
				if (flag)
				{
					Say("Recule : l'ouverture est occupée");
					return;
				}
			}
			pinv.Remove("bois", cost);
			NetGame.I.BuildBarricadeRpc(bar.index, s.barricadeHealthPerBuild, s.barricadeMaxHealth);
			if (vm != null)
			{
				vm.Swing(0.35f);
			}
		}

		private bool IsWeapon(ItemDef def)
		{
			if (def != null)
			{
				return def.damage > 0f;
			}
			return false;
		}

		private float BaseCd(ItemDef def)
		{
			if (!IsWeapon(def))
			{
				return 0.5f;
			}
			return def.cooldown;
		}

		private void MeleeInput(ItemDef def, bool down, bool held, bool rmb, float dt)
		{
			comboT -= dt;
			shoveCd -= dt;
			if (comboT <= 0f)
			{
				comboIdx = 0;
			}
			if (def != chargeDef)
			{
				chargeDef = def;
				charging = (queued = (repeatHarvest = false));
				comboIdx = 0;
				if (vm != null)
				{
					vm.CancelCharge();
				}
			}
			if (rmb && shoveCd <= 0f && !charging)
			{
				Shove();
				return;
			}
			if (cooldown > 0f)
			{
				if (down && cooldown < BaseCd(def) * 0.5f)
				{
					queued = true;
				}
				return;
			}
			if (!charging && (down || queued || (repeatHarvest & held)))
			{
				queued = false;
				charging = true;
				chargeT = 0f;
				repeatHarvest = AimingAtHarvest(def);
				if (repeatHarvest)
				{
					charging = false;
					Attack(def, heavy: false, 0f);
					return;
				}
			}
			if (charging)
			{
				chargeT += dt;
				float num = Mathf.Clamp01((chargeT - 0.28f) / 0.55f);
				if (chargeT >= 0.28f && vm != null)
				{
					vm.Charge(num, 2);
				}
				if (!held || chargeT > 2.5f)
				{
					charging = false;
					bool flag = chargeT >= 0.28f;
					Attack(def, flag, flag ? num : 0f);
				}
			}
		}

		private bool AimingAtHarvest(ItemDef def)
		{
			float num = (IsWeapon(def) ? def.range : 1.8f);
			if (!Physics.Raycast(Cam.transform.position, Cam.transform.forward, out var hitInfo, num + 0.3f, -5, QueryTriggerInteraction.Ignore))
			{
				return false;
			}
			Harvest.Node node = Harvest.FromHit(hitInfo);
			if (node != null)
			{
				return !Harvest.Pickable(node.kind);
			}
			return false;
		}

		private void Melee(ItemDef def)
		{
			if (cooldown <= 0f)
			{
				Attack(def, heavy: false, 0f);
			}
		}

		private void Attack(ItemDef def, bool heavy, float k)
		{
			float num = (heavy ? (12f + 8f * k) : 5f);
			bool flag = stats.stamina < num;
			stats.stamina = Mathf.Max(0f, stats.stamina - num);
			bool flag2 = comboT > 0f && !heavy;
			int num2 = (heavy ? 2 : (comboIdx % 2));
			bool flag3 = !heavy && comboIdx % 3 == 2;
			float num3 = (cooldown = BaseCd(def) * (heavy ? 1.15f : (flag2 ? 0.85f : 1f)) * (flag ? 1.4f : 1f));
			comboIdx = ((!heavy) ? (comboIdx + 1) : 0);
			comboT = num3 + 0.55f;
			if (vm != null)
			{
				vm.CancelCharge();
				vm.Swing(num3, num2, heavy);
			}
			if (pc.Rig != null)
			{
				pc.Rig.Attack();
			}
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Swing", transform.position + Vector3.up * 1.4f, heavy ? 0.7f : 0.45f, 8f, 0.08f, heavy ? 0.8f : 1.05f);
			}
			FxRpc(1, transform.position);
			pc.Punch(heavy ? (-1.5f) : (-0.5f), num2 switch
			{
				1 => -0.6f, 
				0 => 0.6f, 
				_ => 0f, 
			});
			float mult = (heavy ? (1.6f + 0.9f * k) : (flag3 ? 1.15f : 1f)) * (flag ? 0.7f : 1f);
			StartCoroutine(Strike(def, num3 * (heavy ? 0.12f : 0.3f), heavy, mult, num2));
		}

		private void Shove()
		{
			if (!(stats.stamina < 6f))
			{
				stats.stamina -= 10f;
				shoveCd = 0.75f;
				cooldown = Mathf.Max(cooldown, 0.35f);
				if (vm != null)
				{
					vm.Shove(0.4f);
				}
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("Swing", transform.position + Vector3.up * 1.3f, 0.5f, 8f, 0.05f, 0.75f);
				}
				StartCoroutine(ShoveHit());
			}
		}

		private IEnumerator ShoveHit()
		{
			yield return new WaitForSeconds(0.1f);
			Vector3 position = Cam.transform.position;
			Vector3 normalized = Vector3.ProjectOnPlane(Cam.transform.forward, Vector3.up).normalized;
			bool flag = false;
			int num = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 1f + normalized * 1.1f, 1.3f, meleeNear, -1, QueryTriggerInteraction.Ignore);
			struck.Clear();
			for (int i = 0; i < num; i++)
			{
				Collider collider = meleeNear[i];
				if (collider.transform.IsChildOf(transform))
				{
					continue;
				}
				Infected componentInParent = collider.GetComponentInParent<Infected>();
				if (!(componentInParent == null) && !componentInParent.Dead && !struck.Contains(componentInParent))
				{
					Vector3 vector = componentInParent.transform.position - transform.position;
					vector.y = 0f;
					if (!(Vector3.Angle(normalized, vector) > 70f))
					{
						struck.Add(componentInParent);
						flag = true;
						componentInParent.Knock(vector, 1.6f, 1.1f);
						componentInParent.Hit(3f, -1, sever: false, collider.ClosestPoint(position), normalized);
					}
				}
			}
			for (int j = 0; j < num; j++)
			{
				Collider collider2 = meleeNear[j];
				Animal componentInParent2 = collider2.GetComponentInParent<Animal>();
				if (!(componentInParent2 == null) && !componentInParent2.Dead && !struck.Contains(componentInParent2))
				{
					struck.Add(componentInParent2);
					flag = true;
					componentInParent2.Hit(4f, collider2.ClosestPoint(position), normalized);
				}
			}
			if (flag)
			{
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("HitBody", position + normalized, 0.6f, 12f, 0.1f, 0.8f);
				}
				pc.Punch(1.2f, 0f);
				if (vm != null)
				{
					vm.HitStop(0.05f);
				}
				GameInput.Rumble(0.4f, 0.2f, 0.12f);
				NoiseSystem.Emit(transform.position, S.noiseMelee);
			}
		}

		private MonoBehaviour EnemyOf(Collider c)
		{
			if (c == null || c.transform.IsChildOf(transform))
			{
				return null;
			}
			Infected componentInParent = c.GetComponentInParent<Infected>();
			if (componentInParent != null)
			{
				if (!componentInParent.Dead)
				{
					return componentInParent;
				}
				return null;
			}
			Soldier componentInParent2 = c.GetComponentInParent<Soldier>();
			if (componentInParent2 != null)
			{
				if (!componentInParent2.Dead)
				{
					return componentInParent2;
				}
				return null;
			}
			Animal componentInParent3 = c.GetComponentInParent<Animal>();
			if (componentInParent3 != null)
			{
				if (!componentInParent3.Dead)
				{
					return componentInParent3;
				}
				return null;
			}
			PlayerController componentInParent4 = c.GetComponentInParent<PlayerController>();
			if (componentInParent4 != null && componentInParent4 != pc && !componentInParent4.Stats.IsDead)
			{
				return componentInParent4;
			}
			return null;
		}

		private IEnumerator Strike(ItemDef def, float delay, bool heavy, float mult, int dir)
		{
			yield return new WaitForSeconds(delay);
			if (stats.IsDead)
			{
				yield break;
			}
			bool flag = IsWeapon(def);
			float num = (flag ? def.damage : S.fistDamage) * mult;
			float num2 = (flag ? def.range : 1.8f) + (heavy ? 0.2f : 0f);
			float num3 = (flag ? def.woodPower : 0f);
			float num4 = (flag ? def.stonePower : 0f);
			Vector3 vector = Cam.transform.position;
			Vector3 vector2 = Cam.transform.forward;
			if (!pc.InFirstPerson)
			{
				vector = transform.position + Vector3.up * 1.5f;
				vector2 = Quaternion.Euler(Mathf.Clamp(pc.Pitch, -30f, 40f), pc.Yaw, 0f) * Vector3.forward;
			}
			Vector3 axis = ((dir == 2) ? Cam.transform.right : Cam.transform.up);
			RaycastHit hit = default;
			float num5 = float.MaxValue;
			struck.Clear();
			List<(MonoBehaviour, RaycastHit)> list = new List<(MonoBehaviour, RaycastHit)>();
			for (int i = -2; i <= 2; i++)
			{
				Vector3 direction = Quaternion.AngleAxis((float)i * ((dir == 2) ? 9f : 15f), axis) * vector2;
				int num6 = Physics.SphereCastNonAlloc(vector, (i == 0) ? 0.2f : 0.15f, direction, hits, num2, -5, QueryTriggerInteraction.Ignore);
				for (int j = 0; j < num6; j++)
				{
					RaycastHit raycastHit = hits[j];
					if (raycastHit.distance <= 0f || raycastHit.transform.IsChildOf(transform))
					{
						continue;
					}
					MonoBehaviour monoBehaviour = EnemyOf(raycastHit.collider);
					if (monoBehaviour != null)
					{
						if (!struck.Contains(monoBehaviour))
						{
							struck.Add(monoBehaviour);
							list.Add((monoBehaviour, raycastHit));
						}
					}
					else if (i == 0 && raycastHit.distance < num5)
					{
						num5 = raycastHit.distance;
						hit = raycastHit;
					}
				}
			}
			if (list.Count == 0)
			{
				int num7 = Physics.OverlapSphereNonAlloc(vector + vector2 * num2 * 0.55f, num2 * 0.6f, meleeNear, -5, QueryTriggerInteraction.Ignore);
				for (int k = 0; k < num7; k++)
				{
					MonoBehaviour monoBehaviour2 = EnemyOf(meleeNear[k]);
					if (!(monoBehaviour2 == null) && !struck.Contains(monoBehaviour2))
					{
						Vector3 vector3 = meleeNear[k].ClosestPoint(vector);
						Vector3 to = vector3 - vector;
						if (!(to.magnitude > num2) && !(Vector3.Angle(vector2, to) > 32f) && (!Physics.Raycast(vector, to.normalized, out var hitInfo, to.magnitude - 0.05f, -5, QueryTriggerInteraction.Ignore) || !(EnemyOf(hitInfo.collider) == null)))
						{
							struck.Add(monoBehaviour2);
							list.Add((monoBehaviour2, new RaycastHit
							{
								point = vector3,
								distance = to.magnitude,
								normal = -to.normalized
							}));
						}
					}
				}
			}
			list.Sort(((MonoBehaviour who, RaycastHit hit) a, (MonoBehaviour who, RaycastHit hit) b) => a.hit.distance.CompareTo(b.hit.distance));
			if (list.Count > 0 && num5 < list[0].Item2.distance - 0.1f && Harvest.FromHit(hit) == null)
			{
				list.Clear();
			}
			if (list.Count > 0)
			{
				int num8 = ((!heavy) ? 1 : 3);
				bool flag2 = false;
				for (int num9 = 0; num9 < list.Count && num9 < num8; num9++)
				{
					flag2 |= HitFoe(list[num9].Item1, list[num9].Item2, def, (num9 == 0) ? num : (num * 0.6f), vector2, heavy);
				}
				if (GameHud.I != null)
				{
					GameHud.I.HitMarker(flag2);
				}
				if (vm != null)
				{
					vm.HitStop(heavy ? 0.1f : 0.055f);
				}
				pc.Punch(heavy ? 2.6f : 1.1f, dir switch
				{
					1 => 0.8f, 
					0 => -0.8f, 
					_ => 0f, 
				});
				GameInput.Rumble(heavy ? 0.8f : 0.45f, heavy ? 0.5f : 0.25f, heavy ? 0.18f : 0.1f);
				NoiseSystem.Emit(transform.position, S.noiseMelee);
				pinv.WearHeld(heavy ? 2f : 1f);
			}
			else
			{
				if (num5 == float.MaxValue)
				{
					yield break;
				}
				if (vm != null)
				{
					vm.HitStop(0.04f);
				}
				pc.Punch(0.8f, 0f);
				Harvest.Node node = Harvest.FromHit(hit);
				if (node != null && !Harvest.Pickable(node.kind))
				{
					bool num10 = node.kind == Harvest.Kind.Fut || ((node.kind == Harvest.Kind.Arbre) ? (num3 > 0f) : (num4 > 0f));
					byte kind = (byte)((node.kind == Harvest.Kind.Arbre) ? 2u : ((node.kind == Harvest.Kind.Fut) ? 4u : 3u));
					PlayHit(kind, hit.point);
					FxRpc(kind, hit.point);
					if (!num10)
					{
						Say((node.kind == Harvest.Kind.Arbre) ? "Il faut un outil pour couper du bois" : "Il faut un outil pour casser la roche");
						yield break;
					}
					if (WeakSpot.Consume(node, hit.point, vector))
					{
						num3 *= 1.8f;
						num4 *= 1.8f;
						if (GameAudio.I != null)
						{
							GameAudio.I.Play("Stone", hit.point, 1f, 22f, 0.05f, 1.35f);
						}
						if (GameHud.I != null)
						{
							GameHud.I.HitMarker();
						}
					}
					else if (node.kind == Harvest.Kind.Filon || node.kind == Harvest.Kind.Soufre)
					{
						Fx.Sparks(hit.point, hit.normal, 6, 3f);
					}
					NetGame.I.HarvestRpc(node.id, num3, num4, num);
					pinv.WearHeld(1f);
					Chips(hit.point, hit.normal, node.kind);
				}
				else
				{
					BuildingBlock componentInParent = hit.collider.GetComponentInParent<BuildingBlock>();
					Deployable componentInParent2 = hit.collider.GetComponentInParent<Deployable>();
					PlayHit((byte)((componentInParent != null || componentInParent2 != null) ? 2 : 3), hit.point);
					NetworkObject networkObject;
					if (componentInParent != null)
					{
						networkObject = componentInParent.NetworkObject;
					}
					else
					{
						networkObject = ((componentInParent2 != null) ? componentInParent2.NetworkObject : null);
					}
					if (networkObject != null)
					{
						NetGame.I.DamageStructureRpc(networkObject, num * (1f + num3), 0);
						pinv.WearHeld(1f);
					}
					else if (DecorPhysique.Frapper(hit.collider, hit.point, vector2, heavy ? 30f : 18f))
					{
						FxRpc(7, hit.point);
					}
				}
			}
		}

		private bool HitFoe(MonoBehaviour who, RaycastHit hit, ItemDef def, float dmg, Vector3 dir, bool heavy)
		{
			if (who is Infected infected)
			{
				int num = -1;
				float distance = 9f;
				Transform transform = ((infected.rig != null) ? infected.rig.NearestLimb(hit.point, out distance) : null);
				if (transform != null && distance < 0.35f)
				{
					num = infected.BoneIndex(transform);
				}
				bool flag = def != null && (def.id.Contains("machette") || def.id.Contains("hach") || def.id == "epee" || def.id.Contains("couteau"));
				bool flag2 = ((num != 0) ? (num > 0 && (flag | heavy) && UnityEngine.Random.value < (heavy ? 0.45f : 0.2f) && dmg >= 30f) : ((def != null && def.id == "pied_de_biche" && UnityEngine.Random.value < 0.25f) || dmg >= infected.health));
				if (num == 0 && !flag2)
				{
					dmg *= 1.6f;
				}
				bool flag3 = dmg >= infected.health;
				Arcade.Damage(hit.point, dmg, (num == 0) | heavy, flag3);
				Infected infected2 = infected;
				float damage = dmg;
				int part;
				if (flag2)
				{
					part = num;
				}
				else
				{
					part = ((num == 0) ? (-1) : num);
				}
				infected2.Hit(damage, part, flag2, hit.point, dir);
				infected.Knock(dir, heavy ? 1.3f : 0.35f, heavy ? 0.9f : 0.3f);
				if (def != null && def.incendiary && UnityEngine.Random.value < 0.6f)
				{
					infected.Ignite(5f);
				}
				if (GameAudio.I != null)
				{
					GameAudio.I.Play((def != null && def.id == "pied_de_biche") ? "HitWood" : "HitBody", hit.point, heavy ? 1f : 0.85f, 18f, 0.08f, heavy ? 0.85f : 1f);
				}
				return flag3;
			}
			if (who is Soldier soldier)
			{
				Arcade.Damage(hit.point, dmg, heavy);
				NetGame.I.HitSoldierRpc(soldier.NetworkObject, dmg, hit.point);
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("HitBody", hit.point, 0.85f, 18f);
				}
				return false;
			}
			if (who is Animal animal)
			{
				Arcade.Damage(hit.point, dmg, heavy);
				animal.Hit(dmg, hit.point, dir);
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("HitBody", hit.point, 0.85f, 18f);
				}
				return false;
			}
			if (who is PlayerController playerController)
			{
				NetGame.I.HitPlayerRpc(playerController.OwnerClientId, dmg, hit.point, dir);
				return false;
			}
			return false;
		}

		private string ReaderPrompt(CardDoor door, Keyboard kb)
		{
			string id = CardDoor.CardFor(door.level);
			string text = CardDoor.ColorName(door.level);
			if (door.Open)
			{
				return "Porte ouverte";
			}
			if (!door.Powered)
			{
				if (pinv.inv.Count("fusible") == 0)
				{
					return "Lecteur hors tension : il faut un <b>fusible</b>";
				}
				if (GameInput.Down(Act.Interact))
				{
					pinv.Remove("fusible", 1);
					NetGame.I.PowerDoorRpc(door.index);
					if (vm != null)
					{
						vm.Swing(0.4f);
					}
					Say("Fusible remplacé : le lecteur est sous tension");
				}
				return Key("E") + "  Remplacer le fusible du lecteur";
			}
			if (pinv.inv.Count(id) == 0)
			{
				return "Lecteur " + text + " : il faut une <b>carte d'accès " + text + "</b>";
			}
			if (GameInput.Down(Act.Interact))
			{
				pinv.Remove(id, 1);
				NetGame.I.OpenDoorRpc(door.index);
				if (vm != null)
				{
					vm.Swing(0.4f);
				}
				Say("Carte acceptée");
			}
			return Key("E") + "  Passer la carte d'accès " + text;
		}

		private static void PlayHit(byte kind, Vector3 at)
		{
			if (!(GameAudio.I == null))
			{
				switch (kind)
				{
				case 1:
					GameAudio.I.Play("Swing", at, 0.45f, 8f);
					break;
				case 2:
					GameAudio.I.Play("HitWood", at, 0.9f, 25f);
					break;
				case 3:
					GameAudio.I.Play("Stone", at, 1f, 22f, 0.1f, 0.7f);
					GameAudio.I.Play("HitWood", at, 0.35f, 18f, 0.1f, 1.6f);
					break;
				case 4:
					GameAudio.I.Play("Bang", at, 0.7f, 30f, 0.1f, 1.3f);
					break;
				case 5:
					GameAudio.I.Play("Pistol", at, 1f, 120f, 0.04f);
					break;
				}
			}
		}

		[Rpc(SendTo.NotMe)]
		private void FxRpc(byte kind, Vector3 at)
		{
			if (kind == 1 && pc.Rig != null)
			{
				pc.Rig.Attack();
			}
			if (kind == 5)
			{
				lastShotT = Time.time;
				if (pc.Rig != null)
				{
					pc.Rig.Shoot();
				}
				MuzzleLight(at);
			}
			if (kind == 6 || kind == 7)
			{
				// balle (6) ou coup (7) d'un autre joueur sur un petit objet du décor
				DecorPhysique.FrapperDeLoin(at, transform.position + Vector3.up * 1.4f, kind == 6 ? 4f : 20f);
			}
			PlayHit(kind, at);
		}

		private static void Chips(Vector3 at, Vector3 normal, Harvest.Kind kind)
		{
			for (int i = 0; i < 5; i++)
			{
				GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
				UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
				gameObject.transform.position = at + normal * 0.05f;
				gameObject.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.02f, 0.05f) * ((kind == Harvest.Kind.Arbre) ? new Vector3(1f, 0.4f, 1.8f).magnitude : 1f);
				gameObject.transform.rotation = UnityEngine.Random.rotation;
				MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
				component.sharedMaterial = Prim.Mat(kind switch
				{
					Harvest.Kind.Fut => Palette.Hex("6E5040"), 
					Harvest.Kind.Arbre => Palette.Hex("B89A70"), 
					_ => Palette.Hex("8C8A84"), 
				}, 0.1f);
				component.shadowCastingMode = ShadowCastingMode.Off;
				Rigidbody rigidbody = gameObject.AddComponent<Rigidbody>();
				rigidbody.mass = 0.05f;
				rigidbody.linearVelocity = (normal + UnityEngine.Random.insideUnitSphere * 0.8f + Vector3.up * 0.6f) * UnityEngine.Random.Range(1.5f, 3.5f);
				gameObject.AddComponent<SphereCollider>().radius = 0.3f;
				UnityEngine.Object.Destroy(gameObject, 2.5f);
			}
		}

		private string AmmoFor(ItemDef def)
		{
			if (Mag > 0 && loaded.TryGetValue(def.id, out var value))
			{
				return value;
			}
			if (preferred.TryGetValue(def.id, out var value2) && pinv.inv.Count(value2) > 0)
			{
				return value2;
			}
			if (pinv.inv.Count(def.ammo) > 0 || def.altAmmo == null)
			{
				return def.ammo;
			}
			string[] altAmmo = def.altAmmo;
			foreach (string text in altAmmo)
			{
				if (pinv.inv.Count(text) > 0)
				{
					return text;
				}
			}
			return def.ammo;
		}

		private void CycleAmmo(ItemDef def)
		{
			if (def.altAmmo == null)
			{
				return;
			}
			List<string> list = new List<string> { def.ammo };
			list.AddRange(def.altAmmo);
			string text = AmmoFor(def);
			int num = Mathf.Max(0, list.IndexOf(text));
			for (int i = 1; i <= list.Count; i++)
			{
				string text2 = list[(num + i) % list.Count];
				if (!(text2 != text) || pinv.inv.Count(text2) > 0)
				{
					if (text2 == text)
					{
						break;
					}
					if (Mag > 0 && loaded.TryGetValue(def.id, out var value))
					{
						pinv.Give(value, Mag);
						Mag = 0;
					}
					preferred[def.id] = text2;
					Say("Munition : " + Items.Get(text2).name);
					reloadDur = def.reload;
					reloadT = reloadDur;
					reloadId = def.id;
					ProgressLabel = "Rechargement";
					if (vm != null)
					{
						vm.Reload(reloadDur);
					}
					return;
				}
			}
			Say("Pas d'autre munition");
		}

		private string GunMode(ItemDef def, bool lmb, Keyboard kb)
		{
			if (GameInput.Down(Act.AmmoCycle) && reloadT <= 0f)
			{
				CycleAmmo(def);
			}
			int num = pinv.inv.Count(AmmoFor(def));
			if (GameInput.Down(Act.Reload) && reloadT <= 0f && Mag < def.mag && num > 0)
			{
				reloadDur = def.reload;
				reloadT = reloadDur;
				reloadId = def.id;
				ProgressLabel = "Rechargement";
				if (GameAudio.I != null)
				{
					GameAudio i = GameAudio.I;
					string key;
					if (def.id == "fusil_pompe")
					{
						key = "ShotgunPump";
					}
					else
					{
						key = ((def.id == "pistolet" || def.id == "fusil_assaut" || def.id == "fusil_chasse" || def.id == "pm" || def.id == "revolver") ? "Reload" : "Empty");
					}
					i.Play2D(key, 0.6f);
				}
				if (vm != null)
				{
					vm.Reload(reloadDur);
				}
			}
			if (lmb && cooldown <= 0f && reloadT <= 0f)
			{
				if (Mag <= 0)
				{
					if (GameAudio.I != null)
					{
						GameAudio.I.Play2D("Empty", 0.7f);
					}
					cooldown = 0.3f;
					string msg;
					if (num <= 0)
					{
						msg = "Plus de munitions";
					}
					else
					{
						msg = ((def.mag == 1) ? (GameInput.Label("R") + " pour armer") : ("Chargeur vide : " + GameInput.Label("R") + " pour recharger"));
					}
					Say(msg);
				}
				else
				{
					Fire(def);
				}
			}
			if (reloadT > 0f)
			{
				return null;
			}
			if (Mag == 0 && num > 0)
			{
				return Key("R") + "  Recharger";
			}
			if (def.altAmmo == null)
			{
				return null;
			}
			return "<size=80%>" + Items.Get(AmmoFor(def)).name + "  ·  " + Key("T") + " changer</size>";
		}

		private void Fire(ItemDef def)
		{
			string text = (loaded.TryGetValue(def.id, out var value) ? value : def.ammo);
			ItemDef itemDef = Items.Get(text);
			float num = text switch
			{
				"fleche_feu" => 0.9f, 
				"cartouches_artisanales" => 0.85f, 
				"fleche_os" => 1.25f, 
				_ => 1f, 
			};
			float num2 = ((text == "cartouches_artisanales") ? 1.35f : 1f);
			bool ignite = itemDef?.incendiary ?? false;
			Mag--;
			cooldown = def.cooldown;
			lastShotT = Time.time;
			bool flag = def.projectile > 0f;
			if (!flag)
			{
				Gunshot(def.id, transform.position + Vector3.up * 1.4f);
				FxRpc(5, transform.position + Vector3.up * 1.4f);
			}
			else if (GameAudio.I != null)
			{
				GameAudio.I.Play("Swing", transform.position + Vector3.up * 1.4f, 0.6f, 10f, 0.05f, 1.4f);
			}
			if (pc.Rig != null)
			{
				pc.Rig.Shoot();
			}
			if (vm != null)
			{
				vm.Recoil();
			}
			for (int i = 0; i < Mathf.Max(1, def.pellets); i++)
			{
				Vector3 normalized = (Cam.transform.forward + UnityEngine.Random.insideUnitSphere * (Spread * 0.5f + def.spread * num2 * (Aiming ? 0.5f : 1f))).normalized;
				Vector3 vector = Cam.transform.position + normalized * 0.3f;
				if (flag)
				{
					Projectile.Launch(this, def, vector, normalized * def.projectile, num, ignite, text);
					continue;
				}
				Shot(def, vector, normalized, def.damage * num, 150f, ignite);
				if (i == 0 && UnityEngine.Random.value < 0.6f)
				{
					Vector3 to = (Physics.Raycast(vector, normalized, out var hitInfo, 150f, -5, QueryTriggerInteraction.Ignore) ? hitInfo.point : (vector + normalized * 150f));
					Tracer.Show(Cam.transform.position + Cam.transform.forward * 0.7f + Cam.transform.right * 0.1f - Cam.transform.up * 0.08f, to);
				}
			}
			if (!flag && def.id != "fusil_artisanal")
			{
				Shell(def.id == "fusil_pompe" || def.id == "fusil_a_pompe");
			}
			stats.stress = Mathf.Min(100f, stats.stress + (flag ? 0.5f : 3f));
			pc.Kick(def.recoil);
			pinv.WearHeld(0.5f);
			NoiseSystem.Emit(transform.position, def.noise);
			GameInput.Rumble(Mathf.Clamp01(def.recoil / 6f) * 0.6f + 0.1f, Mathf.Clamp01(def.recoil / 4f) * 0.7f + 0.2f, def.auto ? 0.06f : 0.12f);
			if (!flag)
			{
				if (GameHud.I != null)
				{
					GameHud.I.MuzzleFlash();
				}
				MuzzleLight(Cam.transform.position + Cam.transform.forward * 0.6f);
			}
		}

		private void Gunshot(string id, Vector3 at)
		{
			if (!(GameAudio.I == null))
			{
				string text;
				switch (id)
				{
				default:
					text = "Pistol";
					break;
				case "fusil_assaut":
				case "pm":
					text = "AK";
					break;
				case "fusil_pompe":
				case "fusil_a_pompe":
				case "fusil_artisanal":
					text = "Shotgun";
					break;
				case "fusil_chasse":
					text = "Rifle";
					break;
				}
				string key = text;
				float pitch = id switch
				{
					"fusil_artisanal" => 0.9f, 
					"pm" => 1.18f, 
					"revolver" => 0.86f, 
					_ => 1f, 
				};
				GameAudio i = GameAudio.I;
				float maxDistance;
				switch (id)
				{
				default:
					maxDistance = 220f;
					break;
				case "fusil_chasse":
					maxDistance = 280f;
					break;
				case "revolver":
					maxDistance = 190f;
					break;
				case "pistolet":
				case "pm":
					maxDistance = 150f;
					break;
				}
				i.Play(key, at, 1f, maxDistance, 0.03f, pitch);
			}
		}

		private void EndFishing()
		{
			if (bobber != null)
			{
				UnityEngine.Object.Destroy(bobber);
			}
			bobber = null;
			biting = false;
		}

		private string FishMode(bool lmb)
		{
			if (bobber != null && (pinv.HeldId != "canne_peche" || Vector3.Distance(transform.position, castFrom) > 4f))
			{
				EndFishing();
			}
			if (bobber == null)
			{
				if (!lmb)
				{
					return "<size=80%>" + Key("Clic") + "  Lancer la ligne (vise l'eau)</size>";
				}
				WorldGenerator world = GameManager.I.world;
				Vector3 position = Cam.transform.position;
				Vector3 forward = Cam.transform.forward;
				Vector3? vector = null;
				for (float num = 2f; num < 18f; num += 0.5f)
				{
					Vector3 vector2 = position + forward * num;
					if (vector2.y <= 0.15f)
					{
						if (world.HeightAt(vector2.x, vector2.z) < -0.4f)
						{
							vector = new Vector3(vector2.x, 0f, vector2.z);
						}
						break;
					}
					if (Physics.Raycast(position, forward, num, -5, QueryTriggerInteraction.Ignore))
					{
						break;
					}
				}
				if (!vector.HasValue)
				{
					Say("Vise une étendue d'eau assez profonde");
					return null;
				}
				bobber = GameObject.CreatePrimitive(PrimitiveType.Sphere);
				UnityEngine.Object.Destroy(bobber.GetComponent<Collider>());
				bobber.name = "Bouchon";
				bobber.transform.localScale = Vector3.one * 0.07f;
				bobber.transform.position = vector.Value;
				bobber.GetComponent<MeshRenderer>().sharedMaterial = Prim.Mat(Palette.Hex("D9442E"), 0.4f);
				castFrom = transform.position;
				biteAt = Time.time + UnityEngine.Random.Range(5f, 15f);
				biting = false;
				if (vm != null)
				{
					vm.Swing(0.5f);
				}
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("Water", vector.Value, 0.6f, 15f, 0.1f, 1.4f);
				}
				return null;
			}
			Vector3 position2 = bobber.transform.position;
			if (!biting && Time.time >= biteAt)
			{
				biting = true;
				biteEnd = Time.time + 1.6f;
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("Water", position2, 1f, 20f, 0.1f, 0.8f);
				}
			}
			bobber.transform.position = new Vector3(position2.x, biting ? (-0.08f + Mathf.Sin(Time.time * 30f) * 0.04f) : (Mathf.Sin(Time.time * 2f) * 0.02f), position2.z);
			if (biting && Time.time > biteEnd)
			{
				biting = false;
				biteAt = Time.time + UnityEngine.Random.Range(5f, 12f);
				Say("Le poisson s'est échappé…");
			}
			if (lmb)
			{
				if (biting)
				{
					float value = UnityEngine.Random.value;
					string text;
					if (value < 0.08f)
					{
						text = "ferraille";
					}
					else
					{
						text = ((value < 0.12f) ? "bons" : "poisson_cru");
					}
					int num2;
					if (text == "poisson_cru")
					{
						num2 = ((!(UnityEngine.Random.value < 0.25f)) ? 1 : 2);
					}
					else
					{
						num2 = ((text == "bons") ? UnityEngine.Random.Range(2, 6) : UnityEngine.Random.Range(3, 8));
					}
					pinv.Give(text, num2);
					pinv.WearHeld(4f);
					string msg;
					if (text == "poisson_cru")
					{
						msg = ((num2 > 1) ? "Deux poissons !" : "Un poisson !");
					}
					else
					{
						msg = ((text == "bons") ? "Une bourse de bons accrochée à l'hameçon !" : "Des débris de métal…");
					}
					Say(msg);
					if (GameHud.I != null)
					{
						GameHud.I.HitMarker();
					}
				}
				else
				{
					Say("Ligne remontée");
				}
				if (vm != null)
				{
					vm.Swing(0.4f);
				}
				EndFishing();
				return null;
			}
			if (!biting)
			{
				return "<size=80%>On attend que ça morde…  " + Key("Clic") + "  remonter la ligne</size>";
			}
			return "<color=#F2C53D><b>ÇA MORD !</b></color>  " + Key("Clic") + "  Ferrer";
		}

		private IEnumerator ThrowLater(string id, float delay)
		{
			yield return new WaitForSeconds(delay);
			if (!stats.IsDead && !(pinv.HeldId != id))
			{
				Vector3 forward = Cam.transform.forward;
				Thrown.Launch(id, Cam.transform.position + forward * 0.5f + Cam.transform.right * 0.15f - Vector3.up * 0.1f, (forward + Vector3.up * 0.2f).normalized * 15f, transform);
				pinv.ConsumeHeld();
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("Swing", transform.position + Vector3.up * 1.4f, 0.7f, 10f, 0.05f, 0.8f);
				}
				NoiseSystem.Emit(transform.position, 6f);
			}
		}

		private string ThrowMode(ItemDef def, bool lmb)
		{
			if (lmb && cooldown <= 0f && !stats.IsDead)
			{
				cooldown = 1.1f;
				if (vm != null)
				{
					vm.Gesture(ViewModel.Gest.Throw, 0.75f);
				}
				StartCoroutine(ThrowLater(def.id, 0.4f));
			}
			return "<size=80%>" + Key("Clic gauche") + "  Lancer</size>";
		}

		/// Un corps qui tombe ne protège pas ceux qui sont derrière lui.
		private static bool DejaMort(Transform t)
		{
			Infected z = t.GetComponentInParent<Infected>();
			return z != null && z.Dead;
		}

		public bool Shot(ItemDef def, Vector3 from, Vector3 dir, float damage, float range, bool ignite = false)
		{
			int num = Physics.RaycastNonAlloc(from, dir, hits, range, -1, QueryTriggerInteraction.Ignore);
			RaycastHit hit = default;
			float num2 = float.MaxValue;
			for (int i = 0; i < num; i++)
			{
				RaycastHit raycastHit = hits[i];
				if (!(raycastHit.transform == base.transform) && !raycastHit.transform.IsChildOf(base.transform) && raycastHit.distance < num2 && !DejaMort(raycastHit.transform))
				{
					num2 = raycastHit.distance;
					hit = raycastHit;
				}
			}
			bool flag = num2 < float.MaxValue;
			Infected infected = null;
			Transform transform = null;
			Vector3 vector = (flag ? hit.point : (from + dir * range));
			float num3 = (flag ? hit.distance : range);
			foreach (Infected item in Infected.All)
			{
				if (item.Dead || item.rig == null)
				{
					continue;
				}
				Transform[] array = new Transform[5]
				{
					item.rig.head,
					item.rig.foreArmL,
					item.rig.foreArmR,
					item.rig.armL,
					item.rig.armR
				};
				foreach (Transform transform2 in array)
				{
					if (!(transform2 == null) && !item.rig.IsSevered(transform2))
					{
						float num4 = Vector3.Dot(transform2.position - from, dir);
						if (!(num4 <= 0f) && !(num4 > num3 + 0.3f) && Vector3.Distance(from + dir * num4, transform2.position) < ((transform2 == item.rig.head) ? 0.17f : 0.12f))
						{
							num3 = num4;
							infected = item;
							transform = transform2;
							vector = transform2.position;
						}
					}
				}
			}
			if ((infected == null) & flag)
			{
				infected = hit.collider.GetComponentInParent<Infected>();
			}
			if (infected != null && !infected.Dead)
			{
				int num5 = ((transform != null) ? infected.BoneIndex(transform) : (-1));
				bool flag2 = num5 == 0 || (num5 < 0 && infected.HeadshotAt(vector));
				bool kill = (flag2 && damage >= 30f && !infected.Brute) || infected.health <= (flag2 ? (damage * 2.5f) : damage);
				if (IsOwner && GameHud.I != null)
				{
					GameHud.I.HitMarker(kill);
				}
				if (IsOwner)
				{
					Arcade.Damage(vector, flag2 ? (damage * 2.5f) : damage, flag2, kill);
				}
				if (flag2 && damage >= 30f && !infected.Brute)
				{
					infected.Hit(999f, 0, sever: true, vector, dir);
					Say("Tir à la tête");
				}
				else
				{
					infected.Hit(flag2 ? (damage * 2.5f) : damage, num5, num5 > 0 && UnityEngine.Random.value < ((damage >= 40f) ? 0.6f : 0.25f), vector, dir);
				}
				if (ignite)
				{
					infected.Ignite(7f);
				}
				return true;
			}
			if (!flag)
			{
				return false;
			}
			Animal componentInParent = hit.collider.GetComponentInParent<Animal>();
			if (componentInParent != null)
			{
				componentInParent.Hit(damage, hit.point, dir);
				if (IsOwner && GameHud.I != null)
				{
					GameHud.I.HitMarker();
				}
				if (IsOwner)
				{
					Arcade.Damage(hit.point, damage);
				}
				return true;
			}
			Soldier componentInParent2 = hit.collider.GetComponentInParent<Soldier>();
			if (componentInParent2 != null && !componentInParent2.Dead)
			{
				bool flag3 = DamageRules.ZoneAt(hit.point.y - componentInParent2.transform.position.y) == HitZone.Head;
				if (IsOwner)
				{
					Arcade.Damage(hit.point, flag3 ? (damage * 2.2f) : damage, flag3);
				}
				NetGame.I.HitSoldierRpc(componentInParent2.NetworkObject, damage, hit.point);
				Gore.Burst(hit.point, -dir, 10, 2f);
				if (flag3)
				{
					Say("Tir à la tête");
				}
				return true;
			}
			PlayerController componentInParent3 = hit.collider.GetComponentInParent<PlayerController>();
			if (componentInParent3 != null && componentInParent3 != pc)
			{
				bool flag4 = DamageRules.ZoneAt(hit.point.y - componentInParent3.transform.position.y) == HitZone.Head;
				NetGame.I.HitPlayerRpc(componentInParent3.OwnerClientId, damage, hit.point, dir);
				if (flag4)
				{
					Say("Tir à la tête");
				}
				return true;
			}
			Harvest.Node node = Harvest.FromHit(hit);
			if (node != null && node.kind == Harvest.Kind.Fut)
			{
				NetGame.I.HarvestRpc(node.id, 0f, 0f, damage);
			}
			BuildingBlock componentInParent4 = hit.collider.GetComponentInParent<BuildingBlock>();
			Deployable deployable = ((componentInParent4 == null) ? hit.collider.GetComponentInParent<Deployable>() : null);
			if (componentInParent4 != null || deployable != null)
			{
				NetGame.I.DamageStructureRpc((componentInParent4 != null) ? componentInParent4.NetworkObject : deployable.NetworkObject, damage, 1);
			}
			if (IsOwner && DecorPhysique.Frapper(hit.collider, hit.point, dir, Mathf.Clamp(damage * 0.14f, 1.5f, 9f)))
			{
				FxRpc(6, hit.point);
			}
			Impact(hit.point, hit.normal);
			return true;
		}

		private void Shell(bool shotgun)
		{
			if (!(Cam == null))
			{
				GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
				UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
				gameObject.name = "Douille";
				if (brass == null)
				{
					brass = Mats.Lit(new Color(0.78f, 0.6f, 0.25f), 0.75f, 1f);
					redShell = Mats.Lit(new Color(0.6f, 0.1f, 0.08f), 0.45f);
				}
				MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
				component.sharedMaterial = (shotgun ? redShell : brass);
				component.shadowCastingMode = ShadowCastingMode.Off;
				Transform transform = Cam.transform;
				gameObject.transform.position = transform.position + transform.forward * 0.35f + transform.right * 0.14f - transform.up * 0.1f;
				gameObject.transform.rotation = transform.rotation * Quaternion.Euler(0f, 0f, 90f);
				gameObject.transform.localScale = (shotgun ? new Vector3(0.02f, 0.03f, 0.02f) : new Vector3(0.009f, 0.013f, 0.009f));
				CapsuleCollider capsuleCollider = gameObject.AddComponent<CapsuleCollider>();
				capsuleCollider.radius = 0.5f;
				capsuleCollider.height = 2f;
				gameObject.layer = 2;
				Rigidbody rigidbody = gameObject.AddComponent<Rigidbody>();
				rigidbody.mass = 0.01f;
				rigidbody.linearVelocity = transform.right * UnityEngine.Random.Range(1.6f, 2.4f) + transform.up * UnityEngine.Random.Range(1.2f, 2f) - transform.forward * 0.3f;
				rigidbody.angularVelocity = UnityEngine.Random.insideUnitSphere * 25f;
				UnityEngine.Object.Destroy(gameObject, 4f);
			}
		}

		private static void Impact(Vector3 at, Vector3 normal)
		{
			Fx.Dust(at + normal * 0.05f, 0.12f, new Color(0.5f, 0.47f, 0.42f), 4, 0.6f);
			Fx.Sparks(at, normal, 4, 3.5f);
			for (int i = 0; i < 4; i++)
			{
				GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
				UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
				gameObject.transform.position = at + normal * 0.03f;
				gameObject.transform.localScale = Vector3.one * 0.02f;
				MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
				component.sharedMaterial = Prim.Mat(Palette.Hex("8C8A84"), 0.1f);
				component.shadowCastingMode = ShadowCastingMode.Off;
				Rigidbody rigidbody = gameObject.AddComponent<Rigidbody>();
				rigidbody.mass = 0.02f;
				rigidbody.linearVelocity = (normal + UnityEngine.Random.insideUnitSphere) * 3f;
				UnityEngine.Object.Destroy(gameObject, 1.2f);
			}
		}

		private static void MuzzleLight(Vector3 at)
		{
			GameObject gameObject = new GameObject("Éclair de tir");
			gameObject.transform.position = at;
			Lights.Point(gameObject, new Color(1f, 0.78f, 0.45f), 30000f, 10f, shadows: false);
			UnityEngine.Object.Destroy(gameObject, 0.05f);
		}

		private string ConsumeMode(ItemDef def, bool lmb)
		{
			if (lmb && useT <= 0f)
			{
				if (def.kind == ItemKind.Medical && def.heal > 0f && stats.health >= 99.5f && stats.infection <= 0f && stats.BleedT <= 0f)
				{
					Say("Tu n'es pas blessé");
					return null;
				}
				ref float reference = ref useDur;
				float num;
				if (def.kind == ItemKind.Food)
				{
					num = 1.3f;
				}
				else
				{
					num = ((def.heal >= 50f) ? 3f : 1.8f);
				}
				reference = num;
				useT = useDur;
				useId = def.id;
				useSlot = pinv.selected;
				PlayerTools playerTools = this;
				string progressLabel;
				if (def.kind != ItemKind.Food)
				{
					progressLabel = "Soins";
				}
				else
				{
					progressLabel = ((def.thirst > 0f) ? "Boire" : "Manger");
				}
				playerTools.ProgressLabel = progressLabel;
				if (vm != null)
				{
					ViewModel viewModel = vm;
					ViewModel.Gest g;
					if (def.kind != ItemKind.Food)
					{
						g = ((def.id == "seringue" || def.id == "inhibiteur") ? ViewModel.Gest.Inject : ((!(def.id == "bandage") && !(def.id == "trousse") && !(def.id == "kit_couture")) ? ViewModel.Gest.Eat : ViewModel.Gest.Bandage));
					}
					else
					{
						g = ((!(def.thirst > def.hunger)) ? ViewModel.Gest.Eat : ViewModel.Gest.Drink);
					}
					viewModel.Gesture(g, useDur);
				}
			}
			if (useT > 0f)
			{
				return null;
			}
			string text;
			if (def.kind != ItemKind.Food)
			{
				text = ((def.infection < 0f && def.heal <= 0f) ? "Injecter" : "Se soigner");
			}
			else
			{
				text = ((def.thirst > 0f) ? "Boire" : "Manger");
			}
			return Key("Clic") + "  " + text;
		}

		private string HammerMode(ItemDef def, bool lmb, bool rmb, Keyboard kb, bool any, RaycastHit hit)
		{
			BuildingBlock buildingBlock = ((any && hit.distance < 4.5f) ? hit.collider.GetComponentInParent<BuildingBlock>() : null);
			if (buildingBlock == null)
			{
				if (lmb)
				{
					Melee(def);
				}
				return null;
			}
			if (!Raid.CanBuild(buildingBlock.transform.position, Raid.LocalName))
			{
				if (lmb)
				{
					Melee(def);
				}
				return "<color=#C8472F>Base d'un autre survivant : son armoire à outils t'interdit d'y toucher</color>";
			}
			int value = buildingBlock.tier.Value;
			int num = value + 1;
			string text = "<b>" + BuildingBlock.PieceNames[(uint)buildingBlock.P] + "</b> en " + BuildingBlock.TierNames[value].ToLowerInvariant() + "  <color=#9AA6A2>" + Mathf.CeilToInt(buildingBlock.health.Value) + " / " + Mathf.RoundToInt(buildingBlock.MaxHealth) + "</color>";
			string text2;
			if (num < 5)
			{
				(string, int) tuple = BuildingBlock.TierCost[num];
				bool flag = pinv.inv.Count(tuple.Item1) >= tuple.Item2;
				text2 = Key("Clic gauche") + "  Améliorer en " + BuildingBlock.TierNames[num].ToLowerInvariant() + " <color=" + (flag ? "#9AA6A2" : "#C8472F") + ">(" + tuple.Item2 + " " + Items.Get(tuple.Item1).name.ToLowerInvariant() + ")</color>";
				if (lmb && cooldown <= 0f)
				{
					if (!flag)
					{
						Say("Il faut " + tuple.Item2 + " " + Items.Get(tuple.Item1).name.ToLowerInvariant());
					}
					else
					{
						buildingBlock.UpgradeRpc((byte)num);
						cooldown = 0.6f;
						if (vm != null)
						{
							vm.Swing(0.5f);
						}
						NoiseSystem.Emit(buildingBlock.transform.position, S.noiseBuild * 0.5f);
					}
				}
			}
			else
			{
				text2 = "<color=#9AA6A2>Niveau maximum</color>";
			}
			(string, int) tuple2 = BuildingBlock.TierCost[value];
			int num2 = Mathf.Max(1, Mathf.CeilToInt((float)tuple2.Item2 * 0.2f));
			if (rmb && cooldown <= 0f && buildingBlock.health.Value < buildingBlock.MaxHealth - 0.5f)
			{
				if (pinv.inv.Count(tuple2.Item1) < num2)
				{
					Say("Il faut " + num2 + " " + Items.Get(tuple2.Item1).name.ToLowerInvariant());
				}
				else
				{
					buildingBlock.RepairRpc();
					cooldown = 0.6f;
					if (vm != null)
					{
						vm.Swing(0.5f);
					}
				}
			}
			if (GameInput.Down(Act.Alt))
			{
				buildingBlock.DemolishRpc();
				if (vm != null)
				{
					vm.Swing(0.5f);
				}
			}
			return text + "\n" + text2 + "    " + Key("Clic droit") + "  Réparer    " + Key("X") + "  Démolir";
		}

		private string DeployMode(ItemDef def, bool lmb, Keyboard kb, bool any, RaycastHit hit)
		{
			if (GameInput.Down(Act.Reload))
			{
				placeYaw += 90f;
			}
			bool door = def.id.StartsWith("porte");
			ghostValid = false;
			pWhy = null;
			if (door)
			{
				BuildingBlock buildingBlock = null;
				float num = 3.5f;
				Vector3 b = (any ? hit.point : (Cam.transform.position + Cam.transform.forward * 3f));
				foreach (BuildingBlock item in BuildingBlock.All)
				{
					if (!(item == null) && item.P == Piece.Encadrement && !(item.DoorSocket == null))
					{
						float num2 = Vector3.Distance(item.DoorSocket.position + Vector3.up * 1.1f, b);
						if (num2 < num)
						{
							num = num2;
							buildingBlock = item;
						}
					}
				}
				if (buildingBlock == null)
				{
					HideGhost();
					return "Vise un encadrement de porte";
				}
				pPos = buildingBlock.DoorSocket.position;
				pRot = buildingBlock.DoorSocket.rotation;
				pYaw = pRot.eulerAngles.y;
				ghostValid = true;
				foreach (Deployable item2 in Deployable.All)
				{
					if (item2 != null && item2.IsDoor && Vector3.Distance(item2.transform.position, pPos) < 0.4f)
					{
						ghostValid = false;
						pWhy = "Il y a déjà une porte";
					}
				}
			}
			else
			{
				if (!any || hit.distance > 4.5f || hit.normal.y < 0.65f)
				{
					HideGhost();
					return "Vise un sol plat";
				}
				pPos = hit.point;
				pYaw = pc.Yaw + 180f + placeYaw;
				pRot = Quaternion.Euler(0f, pYaw, 0f);
				Vector3 vector = Deployable.Footprint(def.id);
				int num3 = Physics.OverlapBoxNonAlloc(pPos + Vector3.up * (vector.y / 2f + 0.08f), vector * 0.45f, overlap, pRot, -1, QueryTriggerInteraction.Ignore);
				ghostValid = true;
				for (int i = 0; i < num3; i++)
				{
					Collider collider = overlap[i];
					if (!(collider is TerrainCollider) && !(collider == hit.collider) && !collider.transform.IsChildOf(transform) && !DejaMort(collider.transform))
					{
						ghostValid = false;
						pWhy = "Pas assez de place";
						break;
					}
				}
			}
			ShowGhost("D:" + def.id, () => (!door) ? Deployable.Model(def.id, Vector3.zero, 0f, null, colliders: false) : DoorGhost());
			if (ghost != null)
			{
				ghost.SetPositionAndRotation(pPos, pRot);
			}
			Tint(ghostValid);
			if (lmb && ghostValid && cooldown <= 0f)
			{
				cooldown = 0.5f;
				NetGame.I.PlaceDeployableRpc(def.id, pPos, pYaw, 24 + pinv.selected);
				if (def.id == "lit")
				{
					Say("Lit de camp posé : tu réapparaîtras ici");
				}
			}
			if (pWhy == null)
			{
				return Key("Clic") + "  Poser " + def.name.ToLowerInvariant() + (door ? "" : ("    " + Key("R") + "  Tourner"));
			}
			return "<color=#C8472F>" + pWhy + "</color>";
		}

		private static GameObject DoorGhost()
		{
			GameObject gameObject = new GameObject("Porte (aperçu)");
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
			UnityEngine.Object.Destroy(gameObject2.GetComponent<Collider>());
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localPosition = new Vector3(0f, 1.1f, 0f);
			gameObject2.transform.localScale = new Vector3(1.08f, 2.18f, 0.07f);
			return gameObject;
		}

		private string BuildPlanMode(bool lmb, bool rmb, bool any, RaycastHit hit)
		{
			if (rmb)
			{
				piece = (Piece)((int)(piece + 1) % BuildingBlock.PieceNames.Length);
				if (GameAudio.I != null)
				{
					GameAudio.I.Play2D("Pickup", 0.3f);
				}
			}
			Vector3 vector = ((any && hit.distance < 6f) ? hit.point : (Cam.transform.position + Cam.transform.forward * 5f));
			BuildingBlock buildingBlock = (any ? hit.collider.GetComponentInParent<BuildingBlock>() : null);
			float num = 7f;
			if (buildingBlock == null)
			{
				foreach (BuildingBlock item in BuildingBlock.All)
				{
					if (!(item == null))
					{
						float num2 = Vector3.Distance(item.transform.position, vector);
						if (num2 < num)
						{
							num = num2;
							buildingBlock = item;
						}
					}
				}
			}
			ghostValid = false;
			pWhy = null;
			if (buildingBlock != null)
			{
				pBuilding = buildingBlock.building.Value;
				pOrigin = buildingBlock.origin.Value;
				pYaw = buildingBlock.yaw.Value;
				Vector3 vector2 = Quaternion.Inverse(BuildingBlock.Rot(pYaw)) * (vector - pOrigin) / 3f;
				int num3 = Mathf.RoundToInt(vector2.x);
				int num4 = Mathf.RoundToInt(vector2.z);
				float num5 = vector2.x - (float)num3;
				float num6 = vector2.z - (float)num4;
				int y = Mathf.Max(0, Mathf.FloorToInt(vector2.y + 0.12f));
				pEdge = 0;
				switch (piece)
				{
				case Piece.Fondation:
					pCell = new Vector3Int(num3, 0, num4);
					if (BuildingBlock.Find(pBuilding, Piece.Fondation, pCell, 0) != null)
					{
						pCell += ((Mathf.Abs(num5) > Mathf.Abs(num6)) ? new Vector3Int((num5 > 0f) ? 1 : (-1), 0, 0) : new Vector3Int(0, 0, (num6 > 0f) ? 1 : (-1)));
					}
					break;
				case Piece.Sol:
					pCell = new Vector3Int(num3, Mathf.Max(1, Mathf.RoundToInt(vector2.y)), num4);
					if (BuildingBlock.Find(pBuilding, Piece.Sol, pCell, 0) != null)
					{
						pCell += ((Mathf.Abs(num5) > Mathf.Abs(num6)) ? new Vector3Int((num5 > 0f) ? 1 : (-1), 0, 0) : new Vector3Int(0, 0, (num6 > 0f) ? 1 : (-1)));
					}
					break;
				case Piece.Escalier:
					pCell = new Vector3Int(num3, y, num4);
					break;
				case Piece.Triangle:
				{
					pCell = new Vector3Int(num3, 0, num4);
					pEdge = (byte)((!(Mathf.Abs(num5) > Mathf.Abs(num6))) ? ((!(num6 > 0f)) ? 2u : 0u) : ((num5 > 0f) ? 1u : 3u));
					if (!(BuildingBlock.Find(pBuilding, Piece.Fondation, pCell, 0) == null))
					{
						break;
					}
					for (byte b = 0; b < 4; b++)
					{
						Vector3Int c = pCell - BuildingBlock.Dir(b);
						if (BuildingBlock.Find(pBuilding, Piece.Fondation, c, 0) != null)
						{
							pCell = c;
							pEdge = b;
							break;
						}
					}
					break;
				}
				default:
					pCell = new Vector3Int(num3, y, num4);
					pEdge = (byte)((!(Mathf.Abs(num5) > Mathf.Abs(num6))) ? ((!(num6 > 0f)) ? 2u : 0u) : ((num5 > 0f) ? 1u : 3u));
					BuildingBlock.Canon(ref pCell, ref pEdge);
					break;
				}
				ghostValid = BuildingBlock.CanPlace(piece, pBuilding, pCell, pEdge, firstOfBuilding: false, out pWhy);
				if (ghostValid && piece == Piece.Fondation)
				{
					BuildingBlock.Place(piece, pOrigin, pYaw, pCell, 0, out var pos, out var _);
					float num7 = GameManager.I.world.HeightAt(pos.x, pos.z);
					if (num7 < pos.y - 1.7f)
					{
						ghostValid = false;
						pWhy = "Trop haut au-dessus du sol";
					}
					else if (num7 > pos.y + 0.4f)
					{
						ghostValid = false;
						pWhy = "Le terrain est trop haut ici";
					}
				}
			}
			else
			{
				pBuilding = 0;
				pCell = Vector3Int.zero;
				pEdge = 0;
				pYaw = pc.Yaw;
				if (piece != Piece.Fondation)
				{
					pWhy = "Commence par une fondation (clic droit pour changer de pièce)";
					pOrigin = vector;
				}
				else if (!any || hit.distance > 6f || hit.normal.y < 0.55f)
				{
					pWhy = "Vise le sol";
					pOrigin = vector;
				}
				else
				{
					WorldGenerator world = GameManager.I.world;
					Quaternion quaternion = BuildingBlock.Rot(pYaw);
					float num8 = float.MaxValue;
					float num9 = float.MinValue;
					Vector3[] array = new Vector3[5]
					{
						new Vector3(-1.5f, 0f, -1.5f),
						new Vector3(1.5f, 0f, -1.5f),
						new Vector3(-1.5f, 0f, 1.5f),
						new Vector3(1.5f, 0f, 1.5f),
						Vector3.zero
					};
					foreach (Vector3 vector3 in array)
					{
						Vector3 vector4 = vector + quaternion * vector3;
						float b2 = world.HeightAt(vector4.x, vector4.z);
						num8 = Mathf.Min(num8, b2);
						num9 = Mathf.Max(num9, b2);
					}
					pOrigin = new Vector3(vector.x, num9 + 0.15f, vector.z);
					if (num9 - num8 > 1.25f)
					{
						pWhy = "Terrain trop pentu";
					}
					else if (num9 < 0.3f)
					{
						pWhy = "Pas dans l'eau";
					}
					else
					{
						int num10 = Physics.OverlapBoxNonAlloc(pOrigin + Vector3.up * 1f, new Vector3(1.45f, 0.8f, 1.45f), overlap, quaternion, -1, QueryTriggerInteraction.Ignore);
						ghostValid = true;
						for (int j = 0; j < num10; j++)
						{
							if (!(overlap[j] is TerrainCollider) && !overlap[j].transform.IsChildOf(transform) && !DejaMort(overlap[j].transform))
							{
								ghostValid = false;
								pWhy = "Quelque chose gêne";
								break;
							}
						}
					}
				}
			}
			ShowGhost("B:" + piece, () =>
			{
				GameObject gameObject = new GameObject("Aperçu");
				BuildingBlock.BuildGeometry(piece, ghostOk, gameObject.transform, colliders: false);
				return gameObject;
			});
			BuildingBlock.Place(piece, pOrigin, pYaw, pCell, pEdge, out var pos2, out var rot2);
			if (ghost != null)
			{
				ghost.SetPositionAndRotation(pos2, rot2);
			}
			Tint(ghostValid);
			(string, int) tuple = BuildingBlock.TierCost[0];
			bool flag = pinv.inv.Count(tuple.Item1) >= tuple.Item2;
			if (lmb && cooldown <= 0f)
			{
				if (!ghostValid)
				{
					Say(pWhy ?? "Impossible ici");
				}
				else if (!flag)
				{
					Say("Il faut " + tuple.Item2 + " bois");
				}
				else
				{
					cooldown = 0.35f;
					NetGame.I.PlaceBlockRpc((byte)piece, pBuilding, pCell, pEdge, pOrigin, pYaw);
					if (GameAudio.I != null)
					{
						GameAudio.I.Play("Hammer", pos2 + Vector3.up, 0.8f);
					}
					if (vm != null)
					{
						vm.Swing(0.35f);
					}
				}
			}
			string text = "<b>" + BuildingBlock.PieceNames[(uint)piece] + "</b> en paille <color=" + (flag ? "#9AA6A2" : "#C8472F") + ">(" + tuple.Item2 + " bois)</color>";
			return text + ((pWhy != null) ? ("  <color=#C8472F>" + pWhy + "</color>") : "") + "\n" + Key("Clic gauche") + "  Construire    " + Key("Clic droit") + "  Changer de pièce    <color=#9AA6A2>le marteau renforce</color>";
		}

		private void ShowGhost(string key, Func<GameObject> make)
		{
			if (ghostKey == key && ghost != null)
			{
				ghost.gameObject.SetActive(value: true);
				return;
			}
			HideGhost();
			ghostKey = key;
			GameObject gameObject = make();
			if (!(gameObject == null))
			{
				ghost = gameObject.transform;
				Collider[] componentsInChildren = gameObject.GetComponentsInChildren<Collider>();
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					UnityEngine.Object.Destroy(componentsInChildren[i]);
				}
				Renderer[] componentsInChildren2 = gameObject.GetComponentsInChildren<Renderer>();
				foreach (Renderer obj in componentsInChildren2)
				{
					obj.shadowCastingMode = ShadowCastingMode.Off;
					obj.receiveShadows = false;
				}
			}
		}

		private void HideGhost()
		{
			if (ghost != null)
			{
				UnityEngine.Object.Destroy(ghost.gameObject);
			}
			ghost = null;
			ghostKey = null;
		}

		private void Tint(bool ok)
		{
			if (ghost == null)
			{
				return;
			}
			if (ghostOk == null)
			{
				ghostOk = GhostMat(new Color(0.35f, 0.75f, 1f, 0.32f));
				ghostBad = GhostMat(new Color(1f, 0.3f, 0.2f, 0.32f));
			}
			// recoloré seulement quand l'aperçu ou son état change
			if (tinted == ghost && tintedOk == ok)
			{
				return;
			}
			tinted = ghost;
			tintedOk = ok;
			Material material = (ok ? ghostOk : ghostBad);
			Renderer[] componentsInChildren = ghost.GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in componentsInChildren)
			{
				Material[] sharedMaterials = renderer.sharedMaterials;
				for (int j = 0; j < sharedMaterials.Length; j++)
				{
					sharedMaterials[j] = material;
				}
				renderer.sharedMaterials = sharedMaterials;
			}
		}

		private static Material GhostMat(Color c)
		{
			Material material = Mats.Lit(c, 0.6f);
			material.name = "Aperçu";
			Mats.Transparent(material);
			Mats.Emissive(material, c, 60f);
			return material;
		}

	}
}
