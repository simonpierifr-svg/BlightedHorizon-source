using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BlightedHorizon
{
	public class PlayerStats : NetworkBehaviour
	{
		public float health = 100f;

		public float hunger = 70f;

		public float thirst = 60f;

		public float stamina = 100f;

		public float stress = 10f;

		public float infection;

		public bool invincible;

		public readonly NetworkVariable<bool> deadVar = new NetworkVariable<bool>(value: false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

		private PlayerController pc;

		private PlayerInventory pinv;

		private int lastBiome = -1;

		private float lastAttackT = -99f;

		private bool guardShot;

		public float oxygen = 30f;

		private bool drowning;

		public float wet;

		private float fireCheckT;

		private bool nearFire;

		private float roofCheckT;

		private bool roof;

		public static bool Creative { get; private set; }

		public bool IsDead => deadVar.Value;

		public string DeathReason { get; private set; }

		public Biome CurrentBiome { get; private set; }

		public float MarshFog { get; private set; }

		public bool SenseActive => infection >= 50f;

		public float BleedT { get; private set; }

		private GameSettings S => GameManager.I.settings;

		public string LastAttacker { get; private set; }

		public float OxygenMax => 30f + ((pinv != null && pinv.inv.Count("bouteille_air") > 0) ? 120f : 0f);

		public float Cold
		{
			get
			{
				if (!NearFire())
				{
					return Mathf.Clamp01(Mathf.Max((CurrentBiome == Biome.Snow) ? (1f - pinv.Warmth) : 0f, wet / 100f * 0.7f * (1f - pinv.Warmth)));
				}
				return 0f;
			}
		}

		public static void SetCreative(bool on)
		{
			Creative = on;
			Items.Creative = on;
			PlayerController playerController = ((GameManager.I != null) ? GameManager.I.LocalPlayer : null);
			if (playerController != null && playerController.Stats != null)
			{
				playerController.Stats.invincible = on;
			}
			if (GameHud.I != null)
			{
				GameHud.I.Toast(on ? "MODE CRÉATIF\n<size=70%>invincible · rien n'est consommé · Espace en l'air pour voler</size>" : "MODE SURVIE");
			}
		}

		private void Awake()
		{
			pc = GetComponent<PlayerController>();
			pinv = GetComponent<PlayerInventory>();
		}

		public override void OnNetworkSpawn()
		{
			NetworkVariable<bool> networkVariable = deadVar;
			networkVariable.OnValueChanged = (NetworkVariable<bool>.OnValueChangedDelegate)Delegate.Combine(networkVariable.OnValueChanged, (NetworkVariable<bool>.OnValueChangedDelegate)((bool a, bool b) =>
			{
				if (!(pc.Rig == null))
				{
					if (b)
					{
						pc.Rig.Die();
					}
					else
					{
						pc.Rig.Revive();
					}
				}
			}));
			if (IsDead && pc.Rig != null)
			{
				pc.Rig.Die();
			}
			if (IsOwner)
			{
				ResetStats();
			}
		}

		public void ResetStats()
		{
			GameSettings s = S;
			health = 100f;
			hunger = s.startHunger;
			thirst = s.startThirst;
			stamina = 100f;
			stress = 10f;
			infection = 0f;
			BleedT = 0f;
			wet = 0f;
			oxygen = OxygenMax;
			drowning = false;
			guardShot = false;
			LastAttacker = null;
			lastAttackT = -99f;
		}

		public string Consume(ItemDef d)
		{
			if (d == null)
			{
				return null;
			}
			if (d.kind == ItemKind.Medical && d.heal > 0f && health >= 99.5f && infection <= 0f && BleedT <= 0f)
			{
				return "Tu n'es pas blessé";
			}
			hunger = Mathf.Clamp(hunger + d.hunger, 0f, 100f);
			thirst = Mathf.Clamp(thirst + d.thirst, 0f, 100f);
			health = Mathf.Min(100f, health + d.heal);
			infection = Mathf.Clamp(infection + d.infection, 0f, 100f);
			if (d.heal < 0f)
			{
				stress = Mathf.Min(100f, stress + 25f);
				if (health <= 0f)
				{
					health = 1f;
				}
				return "Empoisonné : tu te sens très mal…";
			}
			if (d.heal > 0f)
			{
				BleedT = 0f;
			}
			if (d.infection < 0f)
			{
				stress = Mathf.Max(0f, stress - 20f);
			}
			if (GameAudio.I != null)
			{
				GameAudio.I.Play2D("Pickup", 0.6f);
			}
			if (!(d.infection < 0f))
			{
				return null;
			}
			return "Infection en baisse";
		}

		[Rpc(SendTo.Owner)]
		public void HurtRpc(float damage)
		{
			ApplyHurt(damage, armorDone: false);
		
		}

		private void ApplyHurt(float damage, bool armorDone)
		{
			if (!invincible && !IsDead && (!Zones.Safe(transform.position) || guardShot))
			{
				guardShot = false;
				float num = (armorDone ? damage : (damage * (1f - pinv.Armor)));
				pinv.WearArmor(damage);
				health -= num;
				stress = Mathf.Min(100f, stress + 8f);
				BleedT = Mathf.Max(BleedT, (num > 6f) ? 5f : 2f);
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("HitBody", transform.position + Vector3.up, 0.9f, 12f);
				}
				if (GameHud.I != null)
				{
					GameHud.I.DamageFlash();
				}
				GameInput.Rumble(Mathf.Clamp01(num / 25f) * 0.8f + 0.2f, 0.35f, 0.18f);
			}
		}

		[Rpc(SendTo.Owner)]
		public void HurtByRpc(float damage, FixedString64Bytes attacker, Vector3 from, bool armorDone)
		{
			if (!invincible && !IsDead)
			{
				LastAttacker = attacker.ToString();
				lastAttackT = Time.time;
				guardShot = LastAttacker == "La Garde";
				if (GameHud.I != null)
				{
					GameHud.I.DamageFrom(from);
				}
				pc.Punch(2.5f + Mathf.Min(damage, 40f) * 0.15f, 0f);
				ApplyHurt(damage, armorDone);
			}
		}

		[Rpc(SendTo.Owner)]
		public void BittenRpc()
		{
			if (!invincible && !IsDead && !Zones.Safe(transform.position))
			{
				health -= S.biteDamage * (1f - pinv.Armor);
				infection = Mathf.Min(100f, infection + S.biteInfection * (1f - pinv.BiteProtect));
				stress = Mathf.Min(100f, stress + 12f);
				pinv.WearArmor(S.biteDamage);
				BleedT = Mathf.Max(BleedT, (pinv.Armor > 0.4f) ? 3f : 8f);
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("HitBody", transform.position + Vector3.up, 0.9f, 12f);
					GameAudio.I.Play("Splat", transform.position + Vector3.up, 0.6f, 10f);
				}
				if (GameHud.I != null)
				{
					GameHud.I.DamageFlash();
				}
				GameInput.Rumble(0.7f, 0.5f, 0.25f);
				Gore.Burst(transform.position + Vector3.up * 1.3f, -transform.forward, 18, 2f);
			}
		}

		[Rpc(SendTo.Owner)]
		public void RespawnAtRpc(Vector3 at)
		{
			// double appui sur le bouton : le survivant déjà relevé perdrait son sac
			if (!IsDead)
			{
				return;
			}
			ResetStats();
			pinv.GiveStarterKit();
			pc.Teleport(at);
			deadVar.Value = false;
			DeathReason = null;
			if (pc.Rig != null)
			{
				pc.Rig.Revive();
			}
			if (GameHud.I != null)
			{
				GameHud.I.HideDeath();
			}
			Cursor.lockState = CursorLockMode.Locked;
			Cursor.visible = false;
		
		}

		public void ReceiveLoot(string loot)
		{
			foreach (ItemStack item in Inventory.ParseList(loot))
			{
				pinv.Give(item.id, item.amount, (item.Def != null && item.Def.maxCondition > 0f) ? item.condition : (-1f));
			}
		}

		private void Die(string reason)
		{
			if (!IsDead)
			{
				DeathReason = reason;
				deadVar.Value = true;
				pc.StopRiding();
				pinv.DropAllOnDeath(transform.position + transform.forward * 0.5f);
				if (GameAudio.I != null)
				{
					GameAudio.I.Play2D("StingDeath", 1f, music: true);
				}
				if (InventoryUI.I != null)
				{
					InventoryUI.I.Close();
				}
				if (GameHud.I != null)
				{
					GameHud.I.ShowDeath(reason);
				}
				Cursor.lockState = CursorLockMode.None;
				Cursor.visible = true;
			}
		}

		private void Update()
		{
			if (!IsOwner || !IsSpawned || IsDead)
			{
				return;
			}
			GameManager i = GameManager.I;
			if (i == null || !i.Ready)
			{
				return;
			}
			if (Creative)
			{
				invincible = true;
				health = 100f;
				hunger = 100f;
				thirst = 100f;
				stamina = 100f;
				stress = 0f;
				infection = 0f;
			}
			GameSettings settings = i.settings;
			float deltaTime = Time.deltaTime;
			bool isNight = i.cycle.IsNight;
			bool flag = i.InShelter(transform.position) || UnderRoof();
			CurrentBiome = i.world.BiomeAt(transform.position.x, transform.position.z);
			if ((int)CurrentBiome != lastBiome)
			{
				lastBiome = (int)CurrentBiome;
				if (!flag && GameHud.I != null)
				{
					if (CurrentBiome == Biome.Arid)
					{
						GameHud.I.Toast("Zone aride : la soif monte deux fois plus vite");
					}
					else if (CurrentBiome == Biome.Snow)
					{
						GameHud.I.Toast("Neige : le froid t'épuise");
					}
					else if (CurrentBiome == Biome.Marsh)
					{
						GameHud.I.Toast("Marais : le brouillard toxique t'infecte");
					}
				}
			}
			if (pc.IsRunning)
			{
				stamina = Mathf.Max(0f, stamina - settings.staminaDrain * deltaTime);
			}
			else if (thirst > 0f)
			{
				stamina = Mathf.Min(100f, stamina + settings.staminaRegen * (pc.IsMoving ? 0.6f : 1f) * (1f - 0.5f * Cold) * ((Weather.I != null && !flag && !NearFire()) ? (1f - 0.4f * Weather.I.Rain) : 1f) * deltaTime);
			}
			pc.canRun = stamina > 1f;
			ref float speedFactor = ref pc.speedFactor;
			float num;
			if (hunger <= 0f || thirst <= 0f)
			{
				num = 0.8f;
			}
			else
			{
				num = ((health < 25f) ? 0.85f : 1f);
			}
			speedFactor = num;
			float num2 = (pc.IsRunning ? 1.4f : 1f);
			hunger = Mathf.Max(0f, hunger - settings.hungerPerSec * (1f + 0.5f * Cold) * num2 * deltaTime);
			float num3 = ((Weather.I != null && !flag) ? Weather.I.Rain : 0f);
			if (pc.Swimming)
			{
				wet = Mathf.Min(100f, wet + 40f * deltaTime);
			}
			else if (num3 > 0.05f)
			{
				wet = Mathf.Min(100f, wet + 6f * num3 * (1f - 0.6f * pinv.Warmth) * deltaTime);
			}
			else
			{
				wet = Mathf.Max(0f, wet - (NearFire() ? 6f : (flag ? 2f : 0.8f)) * deltaTime);
			}
			thirst = Mathf.Max(0f, thirst - settings.thirstPerSec * ((CurrentBiome == Biome.Arid) ? 2f : 1f) * num2 * deltaTime);
			float num4 = 0f;
			if (hunger <= 0f)
			{
				num4 += settings.starveDamage * deltaTime;
			}
			if (thirst <= 0f)
			{
				num4 += settings.thirstDamage * deltaTime;
			}
			if (pc.HeadUnderwater)
			{
				oxygen -= deltaTime;
				if (oxygen <= 0f)
				{
					oxygen = 0f;
					num4 += 9f * deltaTime;
					drowning = true;
				}
			}
			else
			{
				oxygen = Mathf.Min(OxygenMax, oxygen + 12f * deltaTime);
				drowning = false;
			}
			if (BleedT > 0f)
			{
				BleedT -= deltaTime;
				num4 += 0.6f * deltaTime;
				if (UnityEngine.Random.value < deltaTime * 2f)
				{
					Gore.Drip(transform.position + Vector3.up * 1f);
				}
			}
			int num5 = 0;
			foreach (Infected item in Infected.All)
			{
				if (item.IsChasing && Vector3.Distance(item.transform.position, transform.position) < 30f)
				{
					num5++;
				}
			}
			float num6 = -1.5f + (float)Mathf.Min(num5, 4) * 5f;
			if (isNight)
			{
				num6 += (flag ? 0.6f : 2.2f);
			}
			else if (flag)
			{
				num6 -= 3f;
			}
			if (health < 35f)
			{
				num6 += 1.5f;
			}
			if (NearFire())
			{
				num6 -= 2f;
			}
			stress = Mathf.Clamp(stress + num6 * deltaTime, 0f, 100f);
			if (stress > 80f)
			{
				infection += 0.2f * deltaTime;
			}
			if (CurrentBiome == Biome.Marsh && !flag)
			{
				infection += 0.14f * (1f - pinv.Toxic) * deltaTime;
			}
			MarshFog = Mathf.Lerp(MarshFog, (CurrentBiome == Biome.Marsh) ? 1f : 0f, Mathf.Min(1f, deltaTime * 0.8f));
			if (!invincible)
			{
				health -= num4;
			}
			if (infection >= 100f)
			{
				Die("virus");
			}
			else if (health <= 0f)
			{
				PlayerStats playerStats = this;
				string reason;
				if (drowning)
				{
					reason = "noyade";
				}
				else if (hunger <= 0f || thirst <= 0f)
				{
					reason = "besoin";
				}
				else
				{
					reason = ((Time.time - lastAttackT < 8f && !string.IsNullOrEmpty(LastAttacker)) ? ("joueur:" + LastAttacker) : "mort");
				}
				playerStats.Die(reason);
			}
		}

		public bool NearFire()
		{
			if (Time.time < fireCheckT)
			{
				return nearFire;
			}
			fireCheckT = Time.time + 1f;
			nearFire = false;
			foreach (Deployable item in Deployable.All)
			{
				if (item != null && item.Kind == "feu" && item.active.Value && Vector3.Distance(item.transform.position, transform.position) < 4f)
				{
					nearFire = true;
				}
			}
			return nearFire;
		}

		private bool UnderRoof()
		{
			if (Time.time < roofCheckT)
			{
				return roof;
			}
			roofCheckT = Time.time + 0.5f;
			roof = Physics.Raycast(transform.position + Vector3.up * 1.7f, Vector3.up, out var hitInfo, 6f, -1, QueryTriggerInteraction.Ignore) && hitInfo.collider.GetComponentInParent<BuildingBlock>() != null;
			return roof;
		}







	}
}
