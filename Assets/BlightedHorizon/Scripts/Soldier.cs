using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BlightedHorizon
{
	public class Soldier : NetworkBehaviour
	{
		public static readonly List<Soldier> All = new List<Soldier>();

		public readonly NetworkVariable<bool> hostileVar = new NetworkVariable<bool>(value: false);

		public readonly NetworkVariable<bool> heavyVar = new NetworkVariable<bool>(value: false);

		private bool pendingHeavy;

		private readonly NetworkVariable<bool> deadVar = new NetworkVariable<bool>(value: false);

		public readonly NetworkVariable<byte> weaponVar = new NetworkVariable<byte>(0);

		private byte pendingWeapon;

		public static readonly string[] WeaponIds = new string[3] { "fusil_assaut", "fusil_a_pompe", "pistolet" };

		private CharacterRig rig;

		private Transform gunPivot;

		private Vector3 lastPos;

		private float aimPitch;

		private float lastShot = -99f;

		private bool moving;

		private bool pendingHostile;

		private int post = -1;

		private Vector3 home;

		private float homeYaw;

		private float health = 140f;

		private float thinkT;

		private float fireT;

		private float wanderT;

		private float aggroT;

		private int burst;

		private Component target;

		private ulong aggroClient = ulong.MaxValue;

		private Vector3 goal;

		private Vector3 heardPos;

		private float heardT;

		public bool Heavy => heavyVar.Value;

		public bool Dead => deadVar.Value;

		public bool Hostile => hostileVar.Value;

		public byte Weapon => weaponVar.Value;

		private float Reach
		{
			get
			{
				if (Weapon != 1)
				{
					if (Weapon != 2)
					{
						return 70f;
					}
					return 32f;
				}
				return 20f;
			}
		}

		public void Setup(bool hostile, int postIndex, Vector3 at, float yaw, bool heavy = false)
		{
			pendingHostile = hostile;
			pendingHeavy = heavy;
			post = postIndex;
			home = at;
			homeYaw = yaw;
			goal = at;
			if (heavy)
			{
				health = 600f;
			}
			float value = UnityEngine.Random.value;
			pendingWeapon = (byte)((!heavy) ? ((byte)((!(value < (hostile ? 0.45f : 0.55f))) ? ((value < (hostile ? 0.75f : 0.8f)) ? 1u : 2u) : 0u)) : 0);
		}

		public override void OnNetworkSpawn()
		{
			if (IsServer)
			{
				hostileVar.Value = pendingHostile;
				heavyVar.Value = pendingHeavy;
				weaponVar.Value = pendingWeapon;
			}
			All.Add(this);
			lastPos = transform.position;
			if (Kenney.On)
			{
				ref CharacterRig reference = ref rig;
				string model;
				if (Heavy)
				{
					model = "Perso_h";
				}
				else
				{
					model = (Hostile ? "Perso_r" : "Perso_j");
				}
				reference = CharacterRig.Spawn(model, transform, Heavy ? 1.98f : 1.8f);
			}
			if (rig == null)
			{
				ref CharacterRig reference2 = ref rig;
				string model2 = (Hostile ? "Soldat_Mercenaire" : "Soldat_Garde");
				Transform parent = transform;
				float height = (Heavy ? 1.98f : 1.8f);
				Action<Material> tint;
				if (Heavy)
				{
					tint = HeavyTint;
				}
				else
				{
					tint = (Hostile ? new Action<Material>(MercTint) : null);
				}
				reference2 = CharacterRig.Spawn(model2, parent, height, tint);
			}
			if (rig == null)
			{
				rig = CharacterRig.Spawn("Soldier_Male", transform, Heavy ? 2f : 1.8f, Uniform);
			}
			gunPivot = new GameObject("Arme du soldat").transform;
			gunPivot.SetParent(transform, worldPositionStays: false);
			HeldModels.Create(WeaponIds[Mathf.Min(Weapon, 2)], gunPivot);
			NetworkVariable<bool> networkVariable = deadVar;
			networkVariable.OnValueChanged = (NetworkVariable<bool>.OnValueChangedDelegate)Delegate.Combine(networkVariable.OnValueChanged, (NetworkVariable<bool>.OnValueChangedDelegate)((bool a, bool b) =>
			{
				if (b && rig != null)
				{
					rig.Die();
				}
				if (b && gunPivot != null)
				{
					gunPivot.gameObject.SetActive(value: false);
				}
			}));
		}

		public override void OnNetworkDespawn()
		{
			All.Remove(this);
		}

		private static void MercTint(Material m)
		{
			if (m.HasProperty("_BaseColor"))
			{
				m.SetColor("_BaseColor", new Color(0.62f, 0.6f, 0.58f));
			}
		}

		private static void HeavyTint(Material m)
		{
			if (m.HasProperty("_BaseColor"))
			{
				m.SetColor("_BaseColor", new Color(0.38f, 0.38f, 0.4f));
				m.SetFloat("_Smoothness", 0.3f);
			}
		}

		private void Uniform(Material m)
		{
			if (!m.HasProperty("_BaseColor"))
			{
				return;
			}
			string text = m.name.ToLowerInvariant();
			if (!text.Contains("skin") && !text.Contains("face") && !text.Contains("eye") && !text.Contains("hair"))
			{
				bool flag = (IsServer ? pendingHostile : hostileVar.Value);
				if (IsServer ? pendingHeavy : heavyVar.Value)
				{
					m.SetColor("_BaseColor", text.Contains("pant") ? Palette.Hex("1E2024") : Palette.Hex("2C3036"));
					m.SetFloat("_Smoothness", 0.35f);
					m.SetFloat("_Metallic", 0.4f);
				}
				else
				{
					Color value;
					if (flag)
					{
						if (text.Contains("pant"))
						{
							value = Palette.Hex("2A2B2C");
						}
						else
						{
							value = ((text.Contains("boot") || text.Contains("shoe")) ? Palette.Hex("151515") : Palette.Hex("3A3C3E"));
						}
					}
					else if (text.Contains("pant"))
					{
						value = Palette.Hex("4A5236");
					}
					else
					{
						value = ((text.Contains("boot") || text.Contains("shoe")) ? Palette.Hex("2E2620") : Palette.Hex("5A6440"));
					}
					m.SetColor("_BaseColor", value);
					m.SetFloat("_Smoothness", 0.12f);
				}
			}
		}

		private void Update()
		{
			float deltaTime = Time.deltaTime;
			Vector3 vector = transform.position - lastPos;
			vector.y = 0f;
			lastPos = transform.position;
			moving = vector.magnitude / Mathf.Max(deltaTime, 0.0001f) > 0.3f;
			if (rig != null && !Dead)
			{
				rig.Aim(Time.time - lastShot < 4f);
			}
			if (rig != null && !Dead)
			{
				rig.Move(vector.magnitude / Mathf.Max(deltaTime, 0.0001f), 1.3f);
			}
			if (IsServer && IsSpawned && !Dead)
			{
				Think(deltaTime);
			}
		}

		private void LateUpdate()
		{
			if (!(gunPivot == null) && !(rig == null) && !Dead)
			{
				Vector3 vector = ((rig.fistR != null) ? rig.fistR.position : (transform.position + Vector3.up * 1.2f));
				if (Time.time - lastShot < 4f || moving)
				{
					gunPivot.position = Vector3.Lerp(vector, transform.position + transform.up * 1.35f + transform.right * 0.18f, 0.5f);
					gunPivot.rotation = Quaternion.Euler(aimPitch, transform.eulerAngles.y, 0f);
				}
				else
				{
					gunPivot.position = vector + transform.forward * 0.06f;
					gunPivot.rotation = Quaternion.Euler((Weapon == 2) ? 78f : 60f, transform.eulerAngles.y - ((Weapon == 2) ? 0f : 10f), 0f);
				}
			}
		}

		private bool NearAnyPlayer(float r)
		{
			GameManager i = GameManager.I;
			if (i == null)
			{
				return false;
			}
			foreach (PlayerController player in i.Players)
			{
				if (player != null && (player.transform.position - transform.position).sqrMagnitude < r * r)
				{
					return true;
				}
			}
			return false;
		}

		private void Think(float dt)
		{
			if (!NearAnyPlayer(230f))
			{
				return;
			}
			thinkT -= dt;
			aggroT -= dt;
			if (thinkT <= 0f)
			{
				thinkT = 0.35f + UnityEngine.Random.value * 0.15f;
				target = FindTarget();
			}
			if (target != null)
			{
				Vector3 vector = Chest(target);
				Vector3 forward = vector - transform.position;
				forward.y = 0f;
				if (forward.sqrMagnitude > 0.01f)
				{
					transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(forward), 360f * dt);
				}
				aimPitch = (0f - Mathf.Atan2(vector.y - (transform.position.y + 1.45f), Mathf.Max(0.5f, forward.magnitude))) * 57.29578f;
				fireT -= dt;
				if (forward.magnitude > Reach)
				{
					WorldGenerator worldGenerator = ((GameManager.I != null) ? GameManager.I.world : null);
					bool num = worldGenerator != null && home.y > worldGenerator.HeightAt(home.x, home.z) + 2f;
					Vector3 vector2 = transform.position + forward.normalized * 2.6f * dt;
					Vector3 vector3 = vector2 - home;
					vector3.y = 0f;
					if (!num && vector3.magnitude < 28f)
					{
						Step(vector2);
					}
				}
				else if (fireT <= 0f)
				{
					if (Weapon == 1)
					{
						fireT = UnityEngine.Random.Range(1f, 1.5f);
						Fire(vector);
					}
					else if (burst <= 0)
					{
						ref int reference = ref burst;
						int num2;
						if (Heavy)
						{
							num2 = UnityEngine.Random.Range(8, 14);
						}
						else
						{
							num2 = ((Weapon == 2) ? UnityEngine.Random.Range(2, 5) : UnityEngine.Random.Range(3, 5));
						}
						reference = num2;
						fireT = UnityEngine.Random.Range(1.2f, 2.2f);
					}
					else
					{
						burst--;
						ref float reference2 = ref fireT;
						float num3;
						if (Heavy)
						{
							num3 = 0.08f;
						}
						else
						{
							num3 = ((Weapon == 2) ? UnityEngine.Random.Range(0.32f, 0.5f) : 0.11f);
						}
						reference2 = num3;
						Fire(vector);
					}
				}
				return;
			}
			aimPitch = Mathf.Lerp(aimPitch, 0f, dt * 3f);
			heardT -= dt;
			if (heardT > 0f)
			{
				Vector3 forward2 = heardPos - transform.position;
				forward2.y = 0f;
				if (forward2.sqrMagnitude > 0.25f)
				{
					transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(forward2), 220f * dt);
				}
				return;
			}
			WorldGenerator worldGenerator2 = ((GameManager.I != null) ? GameManager.I.world : null);
			bool flag = worldGenerator2 != null && home.y > worldGenerator2.HeightAt(home.x, home.z) + 2f;
			wanderT -= dt;
			if (wanderT <= 0f)
			{
				wanderT = UnityEngine.Random.Range(7f, 16f);
				goal = home + ((post >= 0) ? new Vector3(UnityEngine.Random.Range(-4f, 4f), 0f, UnityEngine.Random.Range(-4f, 4f)) : Vector3.zero);
			}
			Vector3 forward3 = goal - transform.position;
			forward3.y = 0f;
			if (forward3.magnitude > 0.4f && !flag && UnityEngine.Random.value > 0.001f)
			{
				Vector3 vector4 = forward3.normalized * Mathf.Min(forward3.magnitude, 1.3f * dt);
				Vector3 vector5 = transform.position + vector4;
				if (Physics.Raycast(vector5 + Vector3.up * 1.2f, Vector3.down, out var hitInfo, 3f, -5, QueryTriggerInteraction.Ignore) && !hitInfo.collider.transform.IsChildOf(transform))
				{
					vector5.y = hitInfo.point.y;
				}
				transform.position = vector5;
				transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(forward3), 200f * dt);
			}
			else
			{
				transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, homeYaw, 0f), 60f * dt);
			}
		}

		public void Hear(Vector3 pos, float radius)
		{
			if (Dead || !IsServer || Vector3.Distance(pos, transform.position) >= radius)
			{
				return;
			}
			GameManager i = GameManager.I;
			if (i == null)
			{
				return;
			}
			PlayerController playerController = null;
			float num = 5f;
			foreach (PlayerController player in i.Players)
			{
				if (!(player == null) && !(player.Stats == null) && !player.Stats.IsDead)
				{
					float num2 = Vector3.Distance(player.transform.position, pos);
					if (num2 < num)
					{
						num = num2;
						playerController = player;
					}
				}
			}
			if (playerController == null)
			{
				if (target == null)
				{
					heardPos = pos;
					heardT = 4f;
				}
			}
			else if (Hostile ? (!Zones.Safe(playerController.transform.position)) : Zones.IsHostile(playerController.OwnerClientId))
			{
				heardPos = pos;
				heardT = 8f;
				aggroClient = playerController.OwnerClientId;
				aggroT = Mathf.Max(aggroT, 15f);
				thinkT = 0f;
			}
		}

		private void Step(Vector3 np)
		{
			if (Physics.Raycast(np + Vector3.up * 1.2f, Vector3.down, out var hitInfo, 3f, -5, QueryTriggerInteraction.Ignore) && !hitInfo.collider.transform.IsChildOf(transform))
			{
				np.y = hitInfo.point.y;
				transform.position = np;
			}
		}

		private static Vector3 Chest(Component c)
		{
			return c.transform.position + Vector3.up * ((c is Infected) ? 1.2f : 1.3f);
		}

		private bool Sees(Component c, float range)
		{
			Vector3 vector = transform.position + Vector3.up * 1.6f;
			Vector3 vector2 = Chest(c) - vector;
			float magnitude = vector2.magnitude;
			if (magnitude > range)
			{
				return false;
			}
			if (!Physics.Raycast(vector + vector2.normalized * 0.45f, vector2.normalized, out var hitInfo, magnitude, -5, QueryTriggerInteraction.Ignore))
			{
				return true;
			}
			if (!hitInfo.collider.transform.IsChildOf(c.transform))
			{
				return hitInfo.collider.GetComponentInParent(c.GetType()) == c;
			}
			return true;
		}

		private Component FindTarget()
		{
			Component result = null;
			float num = float.MaxValue;
			Vector3 position = transform.position;
			foreach (Infected item in Infected.All)
			{
				if (!(item == null) && !item.Dead)
				{
					float num2 = Vector3.Distance(item.transform.position, position);
					if (num2 < (Hostile ? 30f : 45f) && num2 < num && Sees(item, 45f))
					{
						num = num2;
						result = item;
					}
				}
			}
			GameManager i = GameManager.I;
			if (i != null)
			{
				foreach (PlayerController player in i.Players)
				{
					if (player == null || player.Stats == null || player.Stats.IsDead)
					{
						continue;
					}
					float num3 = Vector3.Distance(player.transform.position, position);
					bool flag = aggroT > 0f && player.OwnerClientId == aggroClient;
					bool num4;
					if (!Hostile)
					{
						if (!Zones.IsHostile(player.OwnerClientId))
						{
							continue;
						}
						num4 = num3 < 55f;
					}
					else
					{
						if (Zones.Safe(player.transform.position))
						{
							continue;
						}
						if (num3 < 40f)
						{
							goto IL_0187;
						}
						if (!flag)
						{
							continue;
						}
						num4 = num3 < 80f;
					}
					if (!num4)
					{
						continue;
					}
					goto IL_0187;
					IL_0187:
					if (num3 < num && Sees(player, flag ? 80f : 55f))
					{
						num = num3;
						result = player;
					}
				}
			}
			return result;
		}

		private void Fire(Vector3 aim)
		{
			Vector3 vector = transform.position + Vector3.up * 1.45f + transform.forward * 0.7f;
			float num = Vector3.Distance(vector, aim);
			bool flag = target is Infected;
			FixedString64Bytes attacker = new FixedString64Bytes(Hostile ? "Mercenaire" : "La Garde");
			if (Weapon == 1)
			{
				int num2 = 0;
				float num3 = (flag ? Mathf.Clamp(0.95f - num / 30f, 0.08f, 0.95f) : Mathf.Clamp(0.85f - num / 25f, 0.04f, 0.8f));
				for (int i = 0; i < 8; i++)
				{
					if (UnityEngine.Random.value < num3)
					{
						num2++;
					}
				}
				Vector3 normalized = (aim - vector).normalized;
				Vector3 to = vector + normalized * 40f;
				Vector3 normal = -normalized;
				if (Physics.Raycast(vector, normalized, out var hitInfo, 40f, -5, QueryTriggerInteraction.Ignore))
				{
					to = hitInfo.point;
					normal = hitInfo.normal;
				}
				if (num2 > 0)
				{
					if (target is Infected infected)
					{
						infected.Hit((float)num2 * UnityEngine.Random.Range(9f, 14f), (num2 >= 6 && UnityEngine.Random.value < 0.4f) ? UnityEngine.Random.Range(1, 5) : (-1), num2 >= 6, aim, normalized);
					}
					else if (target is PlayerController playerController)
					{
						playerController.Stats.HurtByRpc((float)num2 * UnityEngine.Random.Range(3f, 4.5f), attacker, transform.position, armorDone: false);
					}
					to = aim;
				}
				NoiseSystem.EmitOnServer(transform.position, 60f, footstep: false, fromSoldier: true);
				ShotRpc(vector, to, normal, num2 > 0, 1);
				return;
			}
			float num4 = (flag ? Mathf.Clamp(0.95f - num / ((Weapon == 2) ? 50f : 90f), 0.3f, 0.92f) : Mathf.Clamp(0.6f - num / ((Weapon == 2) ? 40f : 60f), 0.1f, 0.55f));
			bool flag2 = UnityEngine.Random.value < num4;
			Vector3 normalized2 = (aim - vector).normalized;
			if (!flag2)
			{
				normalized2 = (normalized2 + UnityEngine.Random.insideUnitSphere * 0.06f).normalized;
			}
			Vector3 to2 = vector + normalized2 * 120f;
			Vector3 normal2 = -normalized2;
			if (Physics.Raycast(vector, normalized2, out var hitInfo2, 120f, -5, QueryTriggerInteraction.Ignore))
			{
				to2 = hitInfo2.point;
				normal2 = hitInfo2.normal;
			}
			if (flag2)
			{
				if (target is Infected infected2)
				{
					Infected infected3 = infected2;
					float damage;
					if (UnityEngine.Random.value < 0.15f)
					{
						damage = 60f;
					}
					else
					{
						damage = ((Weapon == 2) ? 20f : 24f);
					}
					infected3.Hit(damage, -1, sever: false, aim, normalized2);
				}
				else if (target is PlayerController { Stats: var stats })
				{
					stats.HurtByRpc((Weapon == 2) ? UnityEngine.Random.Range(6f, 9f) : UnityEngine.Random.Range(6f, 10f), attacker, transform.position, armorDone: false);
				}
				to2 = aim;
			}
			NoiseSystem.EmitOnServer(transform.position, (Weapon == 2) ? 45f : 55f, footstep: false, fromSoldier: true);
			ShotRpc(vector, to2, normal2, flag2, Weapon);
		}

		[Rpc(SendTo.Everyone)]
		private void ShotRpc(Vector3 from, Vector3 to, Vector3 normal, bool flesh, byte weapon)
		{
			if (rig != null)
			{
				rig.Shoot();
			}
			lastShot = Time.time;
			if (GameAudio.I != null)
			{
				GameAudio.I.Play(weapon switch
				{
					2 => "Pistol", 
					1 => "Shotgun", 
					_ => "AK", 
				}, from, 1f, weapon switch
				{
					2 => 150f, 
					1 => 220f, 
					_ => 160f, 
				}, 0.06f, Hostile ? 0.95f : 1.05f);
			}
			GameObject gameObject = new GameObject("Éclair de tir");
			gameObject.transform.position = from;
			Lights.Point(gameObject, new Color(1f, 0.78f, 0.45f), weapon switch
			{
				2 => 18000f, 
				1 => 45000f, 
				_ => 30000f, 
			}, 9f, shadows: false);
			UnityEngine.Object.Destroy(gameObject, 0.05f);
			if (weapon == 1)
			{
				Vector3 normalized = (to - from).normalized;
				float num = Vector3.Distance(from, to);
				for (int i = 0; i < 5; i++)
				{
					Tracer.Show(from, from + (normalized + UnityEngine.Random.insideUnitSphere * 0.05f).normalized * num);
				}
			}
			else
			{
				Tracer.Show(from, to);
			}
			if (!flesh)
			{
				Fx.Sparks(to, normal, 5, 3f);
				Fx.Dust(to, 0.12f, new Color(0.5f, 0.47f, 0.42f), 3, 0.4f);
			}
			else
			{
				Gore.Burst(to, (to - from).normalized, 10, 2.5f);
			}
		}

		public void Damage(float dmg, ulong attacker)
		{
			if (!IsServer || Dead)
			{
				return;
			}
			health -= dmg;
			aggroClient = attacker;
			aggroT = 25f;
			thinkT = 0f;
			if (!Hostile)
			{
				Zones.MarkHostile(attacker, 300f);
			}
			HurtRpc();
			if (!(health > 0f))
			{
				deadVar.Value = true;
				Zones.SoldierDied(post);
				string s = LootCrate.Roll(LootTable.Militaire, UnityEngine.Random.Range(2, 4), 30);
				Inventory inventory = new Inventory(30);
				inventory.Deserialize(s);
				inventory.Add(ItemStack.Of("bons", UnityEngine.Random.Range(3, 12)));
				if (UnityEngine.Random.value < 0.3f)
				{
					Inventory inventory2 = inventory;
					ItemStack st;
					if (Weapon == 1)
					{
						st = ItemStack.Of("cartouches", UnityEngine.Random.Range(4, 12));
					}
					else
					{
						st = ((Weapon == 2) ? ItemStack.Of("balles", UnityEngine.Random.Range(8, 20)) : ItemStack.Of("munitions_fusil", UnityEngine.Random.Range(10, 30)));
					}
					inventory2.Add(st);
				}
				if (UnityEngine.Random.value < 0.12f)
				{
					inventory.Add(ItemStack.Of(Hostile ? "carte_verte" : "carte_bleue", 1));
				}
				if (UnityEngine.Random.value < ((Weapon == 2) ? 0.15f : 0.08f))
				{
					ItemStack st2 = ItemStack.Of(WeaponIds[Mathf.Min(Weapon, 2)], 1);
					st2.condition = st2.Def.maxCondition * UnityEngine.Random.Range(0.2f, 0.6f);
					inventory.Add(st2);
				}
				NetBoot.I.SpawnDeployable("sac", transform.position + Vector3.up * 0.2f, UnityEngine.Random.value * 360f, inventory.Serialize(), ulong.MaxValue);
				Invoke("Remove", 25f);
			}
		}

		private void Remove()
		{
			if (IsSpawned)
			{
				NetworkObject.Despawn();
			}
		}

		[Rpc(SendTo.Everyone)]
		private void HurtRpc()
		{
			if (rig != null)
			{
				rig.Hurt();
			}
			Gore.Burst(transform.position + Vector3.up * 1.3f, -transform.forward, 12, 2f);
		
		}





	}
}
