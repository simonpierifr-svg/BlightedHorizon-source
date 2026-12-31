using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BlightedHorizon
{
	public class NetGame : NetworkBehaviour
	{
		public readonly NetworkVariable<int> seed = new NetworkVariable<int>(1717);

		public readonly NetworkVariable<int> monde = new NetworkVariable<int>(WorldGenerator.Monde);

		public readonly NetworkVariable<float> clock = new NetworkVariable<float>(150f);

		public readonly NetworkVariable<int> day = new NetworkVariable<int>(1);

		public readonly NetworkVariable<int> nights = new NetworkVariable<int>(0);

		public readonly NetworkVariable<int> kills = new NetworkVariable<int>(0);

		public readonly NetworkVariable<byte> weather = new NetworkVariable<byte>(0);

		public NetworkList<int> searchedCrates;

		public NetworkList<float> barricadeHealth;

		public NetworkList<int> depleted;

		private float clockSendT;

		private int nextBuilding = 1;

		private readonly Dictionary<int, string> crateContents = new Dictionary<int, string>();

		private readonly Dictionary<ulong, float> lastHarvest = new Dictionary<ulong, float>();

		private readonly Dictionary<ulong, float> lastHit = new Dictionary<ulong, float>();

		private readonly Dictionary<ulong, int> volley = new Dictionary<ulong, int>();

		public static NetGame I { get; private set; }

		private void Awake()
		{
			searchedCrates = new NetworkList<int>();
			barricadeHealth = new NetworkList<float>();
			depleted = new NetworkList<int>();
		}

		public override void OnNetworkSpawn()
		{
			I = this;
			if (IsServer)
			{
				SaveGame.NewSession();
			}
			searchedCrates.OnListChanged += (NetworkListEvent<int> _) =>
			{
				ApplyCrates();
			};
			barricadeHealth.OnListChanged += (NetworkListEvent<float> _) =>
			{
				ApplyBarricades();
			};
			depleted.OnListChanged += (NetworkListEvent<int> e) =>
			{
				if ((uint)e.Type == 0u)
				{
					Harvest.SetGone(e.Value, gone: true, animate: true);
				}
				else if ((uint)e.Type == 3u || (uint)e.Type == 2u)
				{
					Harvest.SetGone(e.Value, gone: false, animate: false);
				}
				else
				{
					ApplyDepleted();
				}
			};
			if (!IsServer)
			{
				NetBoot.I.OnSessionJoined(this);
			}
		}

		public override void OnNetworkDespawn()
		{
			if (I == this)
			{
				I = null;
			}
		}

		private void Update()
		{
			if (!IsSpawned)
			{
				return;
			}
			Harvest.Tick();
			if (IsServer)
			{
				Respawner.Tick(this);
				Zones.Tick();
				Events.Tick();
			}
			DayNightCycle instance = DayNightCycle.Instance;
			if (instance == null)
			{
				return;
			}
			if (IsServer)
			{
				clockSendT -= Time.deltaTime;
				if (clockSendT <= 0f)
				{
					clockSendT = 1f;
					clock.Value = instance.time;
					day.Value = instance.day;
				}
			}
			else if (Mathf.Abs(instance.time - clock.Value) > 3f || instance.day != day.Value)
			{
				instance.time = clock.Value;
				instance.day = day.Value;
			}
		}

		public void ApplyCrates()
		{
			GameManager i = GameManager.I;
			if (i == null)
			{
				return;
			}
			HashSet<int> hashSet = new HashSet<int>();
			foreach (int searchedCrate in searchedCrates)
			{
				hashSet.Add(searchedCrate);
			}
			for (int j = 0; j < i.crates.Count; j++)
			{
				if (i.crates[j] != null)
				{
					i.crates[j].SetSearched(hashSet.Contains(j));
				}
			}
		}

		public void ApplyBarricades()
		{
			GameManager i = GameManager.I;
			if (!(i == null))
			{
				for (int j = 0; j < i.barricades.Count && j < barricadeHealth.Count; j++)
				{
					i.barricades[j].SetHealth(barricadeHealth[j]);
				}
			}
		}

		/// Caisses ouvertes qui contiennent encore quelque chose, pour la sauvegarde.
		public IEnumerable<KeyValuePair<int, string>> CaissesEntamees
		{
			get
			{
				foreach (KeyValuePair<int, string> caisse in crateContents)
				{
					if (caisse.Value.Length > 0 && !searchedCrates.Contains(caisse.Key))
					{
						yield return caisse;
					}
				}
			}
		}

		public void RendreCaisse(int index, string contents)
		{
			if (GameManager.I != null && index >= 0 && index < GameManager.I.crates.Count && !searchedCrates.Contains(index))
			{
				crateContents[index] = contents;
			}
		}

		public void ResetBarricades()
		{
			for (int i = 0; i < barricadeHealth.Count; i++)
			{
				barricadeHealth[i] = 0f;
			}
		}

		public void ResetCrates()
		{
			while (searchedCrates.Count > 0)
			{
				searchedCrates.RemoveAt(searchedCrates.Count - 1);
			}
			crateContents.Clear();
			ApplyCrates();
			ResetBarricades();
		}

		public void ApplyDepleted()
		{
			foreach (int item in depleted)
			{
				Harvest.SetGone(item, gone: true, animate: false);
			}
		}

		[Rpc(SendTo.Server)]
		public void OpenCrateRpc(int index, RpcParams p = default(RpcParams))
		{
			GameManager i = GameManager.I;
			if (!(i == null) && index >= 0 && index < i.crates.Count)
			{
				if (!crateContents.TryGetValue(index, out var value))
				{
					value = (searchedCrates.Contains(index) ? "" : i.crates[index].RollLoot());
					crateContents[index] = value;
					NoiseSystem.EmitOnServer(i.crates[index].transform.position, i.settings.noiseSearch, footstep: false);
				}
				CrateContentsRpc(index, value, RpcTarget.Single(p.Receive.SenderClientId, RpcTargetUse.Temp));
			}
		}

		[Rpc(SendTo.SpecifiedInParams)]
		private void CrateContentsRpc(int index, string contents, RpcParams p)
		{
			CrateContainer.Receive(index, contents);
		
		}

		[Rpc(SendTo.Everyone)]
		private void CrateChangedRpc(int index, string contents)
		{
			CrateContainer.Receive(index, contents, changed: true);
		
		}

		[Rpc(SendTo.Server)]
		public void TakeFromCrateRpc(int index, int slot, RpcParams p = default(RpcParams))
		{
			if (!crateContents.TryGetValue(index, out var value) || value.Length == 0)
			{
				return;
			}
			Inventory inventory = new Inventory(12);
			inventory.Deserialize(value);
			PlayerInventory playerInventory = PlayerInventory.ForClient(p.Receive.SenderClientId);
			if (playerInventory == null || !playerInventory.ServerTake(inventory, slot))
			{
				return;
			}
			value = inventory.Serialize();
			crateContents[index] = value;
			if (value.Length == 0 && !searchedCrates.Contains(index))
			{
				searchedCrates.Add(index);
				Respawner.CrateEmptied(index);
			}
			CrateChangedRpc(index, value);
		}

		public void RefillCrate(int idx)
		{
			int num = searchedCrates.IndexOf(idx);
			if (num >= 0)
			{
				searchedCrates.RemoveAt(num);
			}
			crateContents.Remove(idx);
		}

		public void RefillSomeCrates(int count)
		{
			for (int i = 0; i < count; i++)
			{
				if (searchedCrates.Count <= 0)
				{
					break;
				}
				int index = UnityEngine.Random.Range(0, searchedCrates.Count);
				int key = searchedCrates[index];
				searchedCrates.RemoveAt(index);
				crateContents.Remove(key);
			}
		}

		[Rpc(SendTo.Server)]
		public void BuildBarricadeRpc(int index, float amount, float max)
		{
			if (index >= 0 && index < barricadeHealth.Count)
			{
				barricadeHealth[index] = Mathf.Min(max, barricadeHealth[index] + amount);
				NoiseSystem.EmitOnServer(GameManager.I.barricades[index].transform.position, GameManager.I.settings.noiseBuild, footstep: false);
				HammerRpc(index);
			}
		
		}

		[Rpc(SendTo.Server)]
		public void ClearBarricadeRpc(int index)
		{
			if (index >= 0 && index < barricadeHealth.Count)
			{
				barricadeHealth[index] = 0f;
			}
		
		}

		public void DamageBarricade(int index, float amount)
		{
			if (IsServer && index >= 0 && index < barricadeHealth.Count)
			{
				bool flag = barricadeHealth[index] > 0f;
				barricadeHealth[index] = Mathf.Max(0f, barricadeHealth[index] - amount);
				BangRpc(index, flag && barricadeHealth[index] <= 0f);
			}
		}

		[Rpc(SendTo.Everyone)]
		private void HammerRpc(int index)
		{
			if (GameManager.I != null)
			{
				GameManager.I.barricades[index].PlayHammer();
			}
		
		}

		[Rpc(SendTo.Everyone)]
		private void BangRpc(int index, bool broke)
		{
			Barricade barricade = ((GameManager.I != null) ? GameManager.I.barricades[index] : null);
			if (!(barricade == null))
			{
				barricade.PlayBang(broke);
				if (broke && GameHud.I != null)
				{
					GameHud.I.Toast("Une barricade a cédé", 2f);
				}
			}
		}

		[Rpc(SendTo.Server)]
		public void HarvestRpc(int node, float woodPower, float stonePower, float damage, RpcParams p = default(RpcParams))
		{
			Harvest.Node node2 = Harvest.Get(node);
			if (node2 == null || node2.gone)
			{
				return;
			}
			ulong senderClientId = p.Receive.SenderClientId;
			PlayerInventory playerInventory = PlayerInventory.ForClient(senderClientId);
			if (playerInventory == null || Vector3.Distance(playerInventory.transform.position, node2.pos) > 8f)
			{
				return;
			}
			float time = Time.time;
			if (lastHarvest.TryGetValue(senderClientId, out var value) && time - value < 0.25f)
			{
				return;
			}
			lastHarvest[senderClientId] = time;
			if (!Harvest.Pickable(node2.kind))
			{
				ItemDef itemDef = Items.Get(playerInventory.HeldId);
				if (itemDef == null || playerInventory.inv.Count(itemDef.id) <= 0)
				{
					return;
				}
				float num = 2.8799999f;
				woodPower = Mathf.Clamp(woodPower, 0f, Mathf.Max(itemDef.woodPower, 0.5f) * num);
				stonePower = Mathf.Clamp(stonePower, 0f, Mathf.Max(itemDef.stonePower, 0.5f) * num);
				damage = Mathf.Clamp(damage, 0f, Mathf.Max(itemDef.damage, 12f) * 3f);
			}
			string text = Harvest.Strike(node2, woodPower, stonePower, damage, out var flag);
			if (flag)
			{
				depleted.Add(node);
				Respawner.Depleted(node2);
			}
			else if (Harvest.Shrinks(node2.kind))
			{
				WearRpc(node, Harvest.Fraction(node2));
			}
			if (text.Length > 0)
			{
				GiveTo(p.Receive.SenderClientId, text);
			}
			Vector3 pos = node2.pos;
			float radius;
			if (node2.kind == Harvest.Kind.Fut)
			{
				radius = 14f;
			}
			else
			{
				radius = (Harvest.Pickable(node2.kind) ? 2f : 9f);
			}
			NoiseSystem.EmitOnServer(pos, radius, footstep: false);
		}

		[Rpc(SendTo.Everyone)]
		private void WearRpc(int node, float frac)
		{
			Harvest.ShowWear(node, frac);
		
		}

		public void Regrow(float fraction)
		{
			int num = Mathf.CeilToInt((float)depleted.Count * fraction);
			for (int i = 0; i < num; i++)
			{
				if (depleted.Count <= 0)
				{
					break;
				}
				depleted.RemoveAt(UnityEngine.Random.Range(0, depleted.Count));
			}
		}

		public static void GiveTo(ulong client, string stacks)
		{
			PlayerInventory playerInventory = PlayerInventory.ForClient(client);
			if (playerInventory != null)
			{
				playerInventory.ServerGive(stacks);
			}
		}

		[Rpc(SendTo.Server)]
		public void DropBagRpc(Vector3 pos, string stacks, RpcParams p = default(RpcParams))
		{
			if (string.IsNullOrEmpty(stacks))
			{
				return;
			}
			Inventory inventory = new Inventory(30);
			foreach (ItemStack item in Inventory.ParseList(stacks))
			{
				inventory.Add(item);
			}
			if (Physics.Raycast(pos + Vector3.up * 0.5f, Vector3.down, out var hitInfo, 6f, -1, QueryTriggerInteraction.Ignore))
			{
				pos = hitInfo.point;
			}
			NetBoot.I.SpawnDeployable("sac", pos, UnityEngine.Random.value * 360f, inventory.Serialize(), p.Receive.SenderClientId);
		}

		[Rpc(SendTo.Server)]
		public void PlaceDeployableRpc(string kind, Vector3 pos, float yaw, int slot, RpcParams p = default(RpcParams))
		{
			if (Items.Get(kind) == null || Items.Get(kind).kind != ItemKind.Deployable)
			{
				return;
			}
			if (!Raid.CanBuild(pos, NetBoot.PlayerName(p.Receive.SenderClientId)))
			{
				ToastToRpc("Armoire à outils d'un autre survivant : construction interdite ici", RpcTarget.Single(p.Receive.SenderClientId, RpcTargetUse.Temp));
				return;
			}
			PlayerInventory playerInventory = PlayerInventory.ForClient(p.Receive.SenderClientId);
			if (!(playerInventory == null) && playerInventory.ServerTakeOne(kind, slot, out ItemStack pose))
			{
				Deployable deployable = NetBoot.I.SpawnDeployable(kind, pos, yaw, "", p.Receive.SenderClientId);
				if (pose.condition > 0f)
				{
					// ramassé abîmé, reposé abîmé
					deployable.health.Value = Mathf.Min(deployable.health.Value, pose.condition);
				}
				PlaceFxRpc(pos);
			}
		}

		[Rpc(SendTo.Everyone)]
		private void PlaceFxRpc(Vector3 pos)
		{
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("HitWood", pos + Vector3.up * 0.5f, 0.6f, 20f);
			}
		
		}

		[Rpc(SendTo.Server)]
		public void PlaceBlockRpc(byte piece, int building, Vector3Int cell, byte edge, Vector3 origin, float yaw, RpcParams p = default(RpcParams))
		{
			bool flag = building == 0;
			if (flag)
			{
				building = nextBuilding++;
				cell = Vector3Int.zero;
			}
			if (piece != 6)
			{
				BuildingBlock.Canon(ref cell, ref edge);
			}
			BuildingBlock.Place((Piece)piece, origin, yaw, cell, edge, out var pos, out var rot);
			string why = null;
			if (!Raid.CanBuild(pos, NetBoot.PlayerName(p.Receive.SenderClientId)))
			{
				why = "Armoire à outils d'un autre survivant : construction interdite ici";
			}
			if (why != null || !BuildingBlock.CanPlace((Piece)piece, building, cell, edge, flag, out why))
			{
				ToastToRpc(why, RpcTarget.Single(p.Receive.SenderClientId, RpcTargetUse.Temp));
				return;
			}
			(string, int) tuple = BuildingBlock.TierCost[0];
			PlayerInventory playerInventory = PlayerInventory.ForClient(p.Receive.SenderClientId);
			if (playerInventory == null || !playerInventory.ServerRemove(tuple.Item1, tuple.Item2))
			{
				ToastToRpc("Il faut " + tuple.Item2 + " " + Items.Get(tuple.Item1).name.ToLowerInvariant(), RpcTarget.Single(p.Receive.SenderClientId, RpcTargetUse.Temp));
				return;
			}
			NetBoot.I.SpawnBlock((Piece)piece, building, cell, edge, origin, yaw, 0);
			GameManager i = GameManager.I;
			BuildingBlock.Place((Piece)piece, origin, yaw, cell, edge, out var pos2, out rot);
			NoiseSystem.EmitOnServer(pos2, i.settings.noiseBuild * 0.6f, footstep: false);
		}

		public void ReserveBuilding(int id)
		{
			if (id >= nextBuilding)
			{
				nextBuilding = id + 1;
			}
		}

		[Rpc(SendTo.Server)]
		public void RequestPlayerRpc(RpcParams p = default(RpcParams))
		{
			ulong senderClientId = p.Receive.SenderClientId;
			if (!NetworkManager.ConnectedClients.TryGetValue(senderClientId, out var value) || !(value.PlayerObject != null))
			{
				NetBoot.I.SpawnPlayer(senderClientId);
			}
		
		}

		[Rpc(SendTo.Server)]
		public void RespawnRpc(bool onBed, RpcParams p = default(RpcParams))
		{
			ulong senderClientId = p.Receive.SenderClientId;
			if (NetworkManager.ConnectedClients.TryGetValue(senderClientId, out var value) && !(value.PlayerObject == null))
			{
				PlayerStats stats = value.PlayerObject.GetComponent<PlayerStats>();
				if (stats.IsDead)
				{
					// invité : le sac de départ doit exister côté serveur, sinon il s'efface au premier objet utilisé
					value.PlayerObject.GetComponent<PlayerInventory>().ServerRelever();
				}
				stats.RespawnAtRpc(GameManager.I.RespawnPoint(senderClientId, onBed));
			}
		
		}

		[Rpc(SendTo.Server)]
		public void NoiseRpc(Vector3 pos, float radius, bool footstep)
		{
			NoiseSystem.EmitOnServer(pos, radius, footstep);
		
		}

		[Rpc(SendTo.Everyone)]
		public void ToastRpc(string message, float duration)
		{
			if (GameHud.I != null)
			{
				GameHud.I.Toast(message, duration);
			}
		
		}

		[Rpc(SendTo.SpecifiedInParams)]
		public void ToastToRpc(string message, RpcParams p)
		{
			if (GameHud.I != null)
			{
				GameHud.I.Toast(message, 1.6f);
			}
		
		}

		[Rpc(SendTo.Everyone)]
		public void StingRpc(string key)
		{
			if (GameAudio.I != null)
			{
				GameAudio.I.Play2D(key, 0.9f, music: true);
			}
		
		}

		[Rpc(SendTo.Server)]
		public void ImpactRpc(byte type, Vector3 pos)
		{
			float num;
			switch (type)
			{
			case 0:
				FireFxRpc(pos, 3.2f, 10f);
				NoiseSystem.EmitOnServer(pos, 25f, footstep: false);
				return;
			default:
				num = 5f;
				break;
			case 2:
				num = 3.5f;
				break;
			case 3:
				num = 4f;
				break;
			}
			float num2 = num;
			float num3 = type switch
			{
				2 => 120f, 
				3 => 250f, 
				_ => 140f, 
			};
			float amount = type switch
			{
				2 => 170f, 
				3 => 550f, 
				_ => 35f, 
			};
			GameSettings gameSettings = ((GameManager.I != null) ? GameManager.I.settings : null);
			if (gameSettings == null || gameSettings.pvp)
			{
				BlastStructures(pos, num2 * 0.8f, amount);
			}
			Infected[] array = Infected.All.ToArray();
			foreach (Infected infected in array)
			{
				if (!(infected == null) && !infected.Dead)
				{
					float num4 = Vector3.Distance(infected.transform.position + Vector3.up, pos);
					if (!(num4 > num2))
					{
						float num5 = 1f - num4 / num2;
						Vector3 normalized = (infected.transform.position - pos).normalized;
						bool flag = num5 > 0.55f && UnityEngine.Random.value < 0.6f;
						infected.Hit(num3 * num5, flag ? UnityEngine.Random.Range(1, 5) : (-1), flag, infected.transform.position + Vector3.up, normalized);
					}
				}
			}
			Animal[] array2 = Animal.All.ToArray();
			foreach (Animal animal in array2)
			{
				if (!(animal == null) && !animal.Dead)
				{
					float num6 = Vector3.Distance(animal.transform.position, pos);
					if (num6 < num2)
					{
						animal.HitServeur(num3 * (1f - num6 / num2), animal.transform.position + Vector3.up * 0.5f, (animal.transform.position - pos).normalized);
					}
				}
			}
			GameManager i2 = GameManager.I;
			if (i2 != null)
			{
				foreach (PlayerController player in i2.Players)
				{
					if (!(player == null) && !(player.Stats == null))
					{
						float num7 = Vector3.Distance(player.transform.position + Vector3.up, pos);
						if (num7 < num2)
						{
							player.Stats.HurtRpc(num3 * 0.5f * (1f - num7 / num2));
						}
					}
				}
			}
			NoiseSystem.EmitOnServer(pos, 140f, footstep: false);
			BlastFxRpc(pos, num2);
		}

		[Rpc(SendTo.Server)]
		public void DamageStructureRpc(NetworkObjectReference target, float amount, byte kind, RpcParams p = default(RpcParams))
		{
			if (!target.TryGet(out var networkObject))
			{
				return;
			}
			GameManager i = GameManager.I;
			if (i == null || (!i.settings.pvp && !Raid.CanBuild(networkObject.transform.position, NetBoot.PlayerName(p.Receive.SenderClientId))))
			{
				return;
			}
			BuildingBlock component = networkObject.GetComponent<BuildingBlock>();
			if (component != null)
			{
				component.RaidDamage(amount, (DmgKind)kind);
				return;
			}
			Deployable component2 = networkObject.GetComponent<Deployable>();
			if (component2 != null)
			{
				component2.RaidDamage(amount, (DmgKind)kind);
			}
		}

		public static void BlastStructures(Vector3 pos, float radius, float amount, DmgKind kind = DmgKind.Explosive)
		{
			HashSet<NetworkObject> hashSet = new HashSet<NetworkObject>();
			Collider[] array = Physics.OverlapSphere(pos, radius, -1, QueryTriggerInteraction.Ignore);
			foreach (Collider collider in array)
			{
				NetworkObject componentInParent = collider.GetComponentInParent<NetworkObject>();
				if (componentInParent == null || !hashSet.Add(componentInParent))
				{
					continue;
				}
				BuildingBlock component = componentInParent.GetComponent<BuildingBlock>();
				Deployable component2 = componentInParent.GetComponent<Deployable>();
				if (!(component == null) || !(component2 == null))
				{
					float num = Vector3.Distance(pos, collider.ClosestPoint(pos));
					float num2 = Mathf.Lerp(1f, 0.3f, Mathf.Clamp01(num / radius));
					if (component != null)
					{
						component.RaidDamage(amount * num2, kind);
					}
					else
					{
						component2.RaidDamage(amount * num2, kind);
					}
				}
			}
		}

		[Rpc(SendTo.Server)]
		public void HitPlayerRpc(ulong target, float damage, Vector3 point, Vector3 dir, RpcParams p = default(RpcParams))
		{
			RpcParams p2 = p;
			GameManager i = GameManager.I;
			if (i == null || !i.settings.pvp || target == p2.Receive.SenderClientId)
			{
				return;
			}
			foreach (PlayerController player in i.Players)
			{
				if (player == null || player.OwnerClientId != target || player.Stats == null || player.Stats.IsDead)
				{
					continue;
				}
				PlayerController playerController = i.Players.Find((PlayerController q) => q != null && q.OwnerClientId == p2.Receive.SenderClientId);
				if (Zones.Safe(player.transform.position) || (playerController != null && Zones.Safe(playerController.transform.position)))
				{
					Zones.MarkHostile(p2.Receive.SenderClientId, 300f);
					if (Zones.Safe(player.transform.position))
					{
						_ = GameManager.I != null;
					}
					break;
				}
				float num = ValidateHit(p2.Receive.SenderClientId, damage, point, player.transform, 1.8f, out var zone);
				if (num < 0f)
				{
					break;
				}
				PlayerInventory playerInventory = PlayerInventory.ForClient(target);
				// la zone touchée est déjà comptée par ValidateHit
				float num2 = DamageRules.Final(num, HitZone.Body, (playerInventory != null) ? playerInventory.Armor : 0f);
				player.Stats.HurtByRpc(num2, new FixedString64Bytes(NetBoot.PlayerName(p2.Receive.SenderClientId)), (playerController != null) ? playerController.transform.position : (point - dir * 5f), armorDone: true);
				HitConfirmRpc(zone == HitZone.Head, player.Stats.health - num2 <= 0f, RpcTarget.Single(p2.Receive.SenderClientId, RpcTargetUse.Temp));
				BloodFxRpc(point, dir);
			}
		}

		public float ValidateHit(ulong shooterId, float claimed, Vector3 point, Transform target, float bodyHeight, out HitZone zone)
		{
			zone = DamageRules.ZoneAt(point.y - target.position.y, bodyHeight);
			PlayerInventory playerInventory = PlayerInventory.ForClient(shooterId);
			if (playerInventory == null)
			{
				return -1f;
			}
			ItemDef itemDef = Items.Get(playerInventory.HeldId);
			if (itemDef != null && playerInventory.inv.Count(itemDef.id) <= 0 && !Items.Creative)
			{
				return -1f;
			}
			Vector3 vector = playerInventory.transform.position + Vector3.up * 1.6f;
			float distance = Vector3.Distance(vector, point);
			float num = Time.time;
			float num2 = (lastHit.TryGetValue(shooterId, out var value) ? (num - value) : 99f);
			volley.TryGetValue(shooterId, out var value2);
			if (num2 < 0.05f && value2 < Mathf.Max(2, itemDef?.pellets ?? 1))
			{
				volley[shooterId] = value2 + 1;
				num2 = 99f;
				num = value;
			}
			else
			{
				volley[shooterId] = 1;
			}
			float num3 = DamageRules.Validate(itemDef, claimed, distance, num2);
			if (num3 < 0f)
			{
				return -1f;
			}
			if (Physics.Linecast(vector, point, out var hitInfo, -261, QueryTriggerInteraction.Ignore) && !hitInfo.transform.IsChildOf(target) && !hitInfo.transform.IsChildOf(playerInventory.transform) && Vector3.Distance(hitInfo.point, point) > 0.6f)
			{
				return -1f;
			}
			lastHit[shooterId] = num;
			return num3 * DamageRules.ZoneMul(zone);
		}

		[Rpc(SendTo.SpecifiedInParams)]
		private void HitConfirmRpc(bool head, bool kill, RpcParams p)
		{
			if (GameHud.I != null)
			{
				GameHud.I.HitMarker(kill, head);
			}
		
		}

		[Rpc(SendTo.Server)]
		public void HitSoldierRpc(NetworkObjectReference soldier, float damage, Vector3 point, RpcParams p = default(RpcParams))
		{
			if (!soldier.TryGet(out var networkObject))
			{
				return;
			}
			Soldier component = networkObject.GetComponent<Soldier>();
			if (!(component == null) && !component.Dead)
			{
				float num = ValidateHit(p.Receive.SenderClientId, damage, point, component.transform, 1.8f, out var zone);
				if (!(num < 0f))
				{
					component.Damage(num, p.Receive.SenderClientId);
					HitConfirmRpc(zone == HitZone.Head, component.Dead, RpcTarget.Single(p.Receive.SenderClientId, RpcTargetUse.Temp));
				}
			}
		}

		[Rpc(SendTo.Server)]
		public void OpenDoorRpc(int index)
		{
			DoorRpc(index, 75f);
		
		}

		[Rpc(SendTo.Everyone)]
		private void DoorRpc(int index, float seconds)
		{
			WorldGenerator worldGenerator = ((GameManager.I != null) ? GameManager.I.world : null);
			if (worldGenerator != null && index >= 0 && index < worldGenerator.CardDoors.Count)
			{
				worldGenerator.CardDoors[index].SetOpen(seconds);
			}
		
		}

		[Rpc(SendTo.Server)]
		public void PowerDoorRpc(int index)
		{
			PowerRpc(index, 600f);
		
		}

		[Rpc(SendTo.Everyone)]
		private void PowerRpc(int index, float seconds)
		{
			WorldGenerator worldGenerator = ((GameManager.I != null) ? GameManager.I.world : null);
			if (worldGenerator != null && index >= 0 && index < worldGenerator.CardDoors.Count)
			{
				worldGenerator.CardDoors[index].SetPowered(seconds);
			}
		
		}

		[Rpc(SendTo.Server)]
		public void BuyVehicleRpc(byte kind, int price, RpcParams p = default(RpcParams))
		{
			RpcParams p2 = p;
			GameManager i = GameManager.I;
			PlayerController playerController = i.Players.Find((PlayerController q) => q != null && q.OwnerClientId == p2.Receive.SenderClientId);
			if (playerController == null)
			{
				return;
			}
			Vector3 position = playerController.transform.position;
			Vector3? vector = null;
			if (kind == 1)
			{
				Vector3 vector2 = position + playerController.transform.right * 2.5f;
				if (Physics.Raycast(vector2 + Vector3.up * 3f, Vector3.down, out var hitInfo, 8f, -5, QueryTriggerInteraction.Ignore))
				{
					vector2 = hitInfo.point;
				}
				vector = vector2;
			}
			else
			{
				for (float num = 6f; num < 140f; num += 6f)
				{
					if (vector.HasValue)
					{
						break;
					}
					for (int num2 = 0; num2 < 24; num2++)
					{
						if (vector.HasValue)
						{
							break;
						}
						Vector3 vector3 = position + Quaternion.Euler(0f, (float)num2 * 15f, 0f) * Vector3.forward * num;
						float num3 = i.world.HeightAt(vector3.x, vector3.z);
						if (num3 < -1.5f && num3 > -30f)
						{
							vector = new Vector3(vector3.x, 0.05f, vector3.z);
						}
					}
				}
			}
			if (!vector.HasValue)
			{
				GiveTo(p2.Receive.SenderClientId, ItemStack.Of("bons", price).ToString());
				ToastToRpc("Pas d'eau assez profonde à proximité : bons rendus. Achète-la au village de pêcheurs.", RpcTarget.Single(p2.Receive.SenderClientId, RpcTargetUse.Temp));
			}
			else
			{
				NetBoot.I.SpawnVehicle(kind, vector.Value, playerController.transform.eulerAngles.y);
			}
		}

		[Rpc(SendTo.Everyone)]
		public void PlaneRpc(Vector3 start, Vector3 end, float duration)
		{
			Events.ShowPlane(start, end, duration);
		
		}

		[Rpc(SendTo.Everyone)]
		private void BloodFxRpc(Vector3 point, Vector3 dir)
		{
			Gore.Burst(point, -dir, 14, 2f);
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("HitBody", point, 0.9f, 18f);
			}
		
		}

		[Rpc(SendTo.Everyone)]
		private void FireFxRpc(Vector3 pos, float radius, float duration)
		{
			FireZone.Spawn(pos, radius, duration, IsServer);
		
		}

		[Rpc(SendTo.Everyone)]
		private void BlastFxRpc(Vector3 pos, float radius)
		{
			Explosion.Fx(pos, radius);
		
		}






































	}
}
