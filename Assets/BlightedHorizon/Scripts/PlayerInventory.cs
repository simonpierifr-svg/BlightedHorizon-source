using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace BlightedHorizon
{
	public class PlayerInventory : NetworkBehaviour
	{
		public class Job
		{
			public Recipe recipe;

			public float left;
		}

		private enum Op : byte
		{
			Give = 0,
			Remove = 1,
			Move = 2,
			Split = 3,
			Drop = 4,
			Consume = 5,
			Wear = 6,
			Armor = 7,
			Repair = 8,
			Craft = 9,
			Cancel = 10,
			Research = 11,
			DropAll = 12
		}

		public const int Main = 24;

		public const int Belt = 6;

		public const int Wear = 5;

		public const int WearStart = 30;

		public readonly Inventory inv = new Inventory(35);

		public readonly NetworkVariable<FixedString64Bytes> held = new NetworkVariable<FixedString64Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

		public readonly NetworkVariable<FixedString4096Bytes> state = new NetworkVariable<FixedString4096Bytes>(default, NetworkVariableReadPermission.Owner);

		public int selected;

		public readonly List<Job> queue = new List<Job>();

		public readonly HashSet<string> blueprints = new HashSet<string>();

		private uint sentSeq;

		private uint doneSeq;

		private float giveBudget = 300f;

		// gains d'un invité au-delà du débit permis : rendus un peu plus tard au lieu d'être perdus
		private readonly List<(string id, int n, float etat)> dus = new List<(string, int, float)>();

		public float Armor => Combine((ItemDef d) => d.armor, 0.75f);

		public float BiteProtect => Combine((ItemDef d) => d.biteProtect, 0.8f);

		public float Warmth
		{
			get
			{
				float num = 0f;
				for (int i = 30; i < 35; i++)
				{
					ItemDef def = inv.slots[i].Def;
					if (def != null)
					{
						num += def.warmth;
					}
				}
				return Mathf.Clamp01(num);
			}
		}

		public float Toxic => Combine((ItemDef d) => d.toxic, 1f);

		public ItemStack Held => inv.slots[24 + selected];

		public ItemDef HeldDef
		{
			get
			{
				if (!Held.IsEmpty)
				{
					return Held.Def;
				}
				return null;
			}
		}

		private FixedString64Bytes heldRead;

		private string heldText = "";

		public string HeldId
		{
			get
			{
				FixedString64Bytes value = held.Value;
				if (!heldRead.Equals(value))
				{
					heldRead = value;
					heldText = value.ToString();
				}
				return heldText;
			}
		}

		public int HeldSlot => 24 + selected;

		public string BlueprintList => string.Join(",", blueprints);

		public int BenchHere
		{
			get
			{
				int num = 0;
				foreach (Deployable item in Deployable.All)
				{
					if (item != null && Vector3.Distance(item.transform.position, transform.position) < 4.5f)
					{
						num = Mathf.Max(num, Deployable.BenchLevel(item.Kind));
					}
				}
				return num;
			}
		}

		private void Awake()
		{
			inv.addLimit = 30;
			inv.canHold = (int i, ItemStack st) => i < 30 || (st.Def != null && st.Def.kind == ItemKind.Wear && st.Def.wearSlot == i - 30);
		}

		private float Combine(Func<ItemDef, float> f, float cap)
		{
			float num = 1f;
			for (int i = 30; i < 35; i++)
			{
				ItemDef def = inv.slots[i].Def;
				if (def != null)
				{
					num *= 1f - Mathf.Clamp01(f(def));
				}
			}
			return Mathf.Min(cap, 1f - num);
		}

		public static PlayerInventory ForClient(ulong clientId)
		{
			GameManager i = GameManager.I;
			if (i == null)
			{
				return null;
			}
			foreach (PlayerController player in i.Players)
			{
				if (player != null && player.OwnerClientId == clientId)
				{
					return player.Inventory;
				}
			}
			return null;
		}

		public override void OnNetworkSpawn()
		{
			NetworkVariable<FixedString4096Bytes> networkVariable = state;
			networkVariable.OnValueChanged = (NetworkVariable<FixedString4096Bytes>.OnValueChangedDelegate)Delegate.Combine(networkVariable.OnValueChanged, (NetworkVariable<FixedString4096Bytes>.OnValueChangedDelegate)((FixedString4096Bytes a, FixedString4096Bytes b) =>
			{
				if (IsOwner && !IsServer)
				{
					ReceiveState(b.ToString());
				}
			}));
			if (IsServer)
			{
				GiveStarterKit();
				WorldSave.Survivor survivor = (IsOwner ? null : SaveGame.PendingFor(NetBoot.PlayerName(OwnerClientId)));
				if (survivor != null)
				{
					// parti mort, donc sans rien : il garde le sac de départ
					ServerLoad(string.IsNullOrEmpty(survivor.inventory) ? inv.Serialize() : survivor.inventory, survivor.blueprints);
				}
			}
			else if (IsOwner && state.Value.Length > 0)
			{
				ReceiveState(state.Value.ToString());
			}
		}

		public override void OnNetworkDespawn()
		{
			if (!IsServer || IsOwner || NetworkManager == null || NetworkManager.ShutdownInProgress)
			{
				return;
			}
			List<ItemStack> rest = new List<ItemStack>();
			SaveGame.Retenir(NetBoot.PlayerName(OwnerClientId), SaveContents(rest), BlueprintList, transform.position);
			if (rest.Count > 0)
			{
				DropOnServer(transform.position, string.Join(";", rest));
			}
		}

		/// Un invité se relève : son sac de départ est créé ici, côté serveur, comme le sien.
		public void ServerRelever()
		{
			if (IsServer && !IsOwner && !Array.Exists(inv.slots, (ItemStack s) => !s.IsEmpty))
			{
				GiveStarterKit();
			}
		}

		public void GiveStarterKit()
		{
			for (int i = 0; i < inv.slots.Length; i++)
			{
				inv.slots[i] = default;
			}
			inv.slots[24] = ItemStack.Of("caillou", 1);
			inv.slots[25] = ItemStack.Of("conserve", 1);
			inv.slots[26] = ItemStack.Of("eau", 1);
			inv.slots[27] = ItemStack.Of("bandage", 1);
			selected = 0;
			queue.Clear();
			inv.Notify();
			Publish();
		}

		private void Send(Op op, string id = "", int a = 0, int b = 0, float f = 0f, Vector3 v = default(Vector3))
		{
			if (IsServer)
			{
				Apply(op, id, a, b, f, v, server: true);
				Publish();
			}
			else
			{
				Apply(op, id, a, b, f, v, server: false);
				OpRpc((byte)op, id ?? "", a, b, f, v, ++sentSeq);
			}
		}

		[Rpc(SendTo.Server)]
		private void OpRpc(byte op, FixedString64Bytes id, int a, int b, float f, Vector3 v, uint seq, RpcParams p = default(RpcParams))
		{
			if (p.Receive.SenderClientId == OwnerClientId)
			{
				Apply((Op)op, id.ToString(), a, b, f, v, server: true);
				doneSeq = seq;
				Publish();
			}
		
		}

		private bool Apply(Op op, string id, int a, int b, float f, Vector3 v, bool server, bool trusted = false)
		{
			switch (op)
			{
			case Op.Give:
			{
				if (server && !trusted && !IsOwner && !Items.Creative)
				{
					if (a <= 0 || a > 300)
					{
						return false;
					}
					if (giveBudget < (float)a || dus.Count > 0)
					{
						if (dus.Count < 32)
						{
							dus.Add((id, a, f));
						}
						return false;
					}
					giveBudget -= a;
				}
				ItemStack st = ItemStack.Of(id, a);
				if (st.Def == null && !trusted)
				{
					return false;
				}
				if (f >= 0f)
				{
					st.condition = f;
				}
				ItemDef def = st.Def;
				bool flag = def == null || def.kind == ItemKind.Resource || def.kind == ItemKind.Ammo || def.kind == ItemKind.Wear;
				int num = inv.Add(st, (!flag) ? 24 : 0);
				if ((num > 0) & server)
				{
					st.amount = num;
					DropOnServer(transform.position + transform.forward * 0.8f + Vector3.up * 0.5f, st.ToString());
					Tell("Inventaire plein");
				}
				return true;
			}
			case Op.Remove:
				return inv.Remove(id, a);
			case Op.Move:
				return inv.Move(a, b);
			case Op.Split:
				return InventoryOps.Split(inv, a, b);
			case Op.Drop:
			{
				ItemStack itemStack = InventoryOps.Take(inv, a, b);
				if (itemStack.IsEmpty)
				{
					return false;
				}
				if (server)
				{
					DropOnServer(transform.position + transform.forward * 0.8f + Vector3.up * 0.5f, itemStack.ToString());
				}
				return true;
			}
			case Op.Consume:
				return InventoryOps.ConsumeOne(inv, a);
			case Op.Wear:
				return InventoryOps.Wear(inv, a, f);
			case Op.Armor:
			{
				bool result = false;
				for (int k = 30; k < 35; k++)
				{
					ItemDef def2 = inv.slots[k].Def;
					if (def2 != null && !(def2.maxCondition <= 0f) && !(def2.armor + def2.biteProtect <= 0.02f))
					{
						InventoryOps.Wear(inv, k, f * 0.35f);
						result = true;
					}
				}
				return result;
			}
			case Op.Repair:
				return RepairSlot(a) == null;
			case Op.Craft:
			{
				Recipe recipe = CraftRules.At(a);
				int num2 = Mathf.Clamp(b, 1, 100);
				string text = CraftRules.Check(inv, recipe, server ? BenchHere : 99, blueprints, num2);
				if (text != null)
				{
					if (server)
					{
						Tell(text);
					}
					return false;
				}
				CraftRules.Pay(inv, recipe, num2);
				for (int j = 0; j < num2; j++)
				{
					queue.Add(new Job
					{
						recipe = recipe,
						left = recipe.time
					});
				}
				return true;
			}
			case Op.Cancel:
			{
				if (a < 0 || a >= queue.Count)
				{
					return false;
				}
				Recipe recipe2 = queue[a].recipe;
				queue.RemoveAt(a);
				// inventaire plein : le surplus tombe au sol au lieu de disparaître
				foreach ((string part, int n) in recipe2.cost)
				{
					Apply(Op.Give, part, n, 0, -1f, default, server, trusted: true);
				}
				return true;
			}
			case Op.Research:
			{
				if (server && !NearKind("table_recherche", 3.5f))
				{
					Tell("Il faut être devant une table de recherche");
					return false;
				}
				string text2 = BlightedHorizon.Research.Apply(inv, a, blueprints);
				if (server)
				{
					Tell(text2 ?? ("Plan appris : " + (Items.Get(id)?.name ?? id)));
				}
				return text2 == null;
			}
			case Op.DropAll:
			{
				StringBuilder stringBuilder = new StringBuilder();
				for (int i = 0; i < inv.slots.Length; i++)
				{
					if (!inv.slots[i].IsEmpty)
					{
						stringBuilder.Append(inv.slots[i]).Append(';');
					}
					inv.slots[i] = default;
				}
				foreach (ItemStack part in QueuedParts())
				{
					stringBuilder.Append(part).Append(';');
				}
				queue.Clear();
				inv.Notify();
				if (server && stringBuilder.Length > 0)
				{
					DropOnServer(v, stringBuilder.ToString());
				}
				return true;
			}
			default:
				return false;
			}
		}

		private void Publish()
		{
			if (!IsServer || !IsSpawned)
			{
				return;
			}
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append(doneSeq).Append('|');
			foreach (string blueprint in blueprints)
			{
				stringBuilder.Append(blueprint).Append(',');
			}
			stringBuilder.Append('|');
			foreach (Job item in queue)
			{
				stringBuilder.Append(CraftRules.IndexOf(item.recipe)).Append(':').Append(item.left.ToString("0.0", CultureInfo.InvariantCulture))
					.Append(',');
			}
			stringBuilder.Append('|').Append(inv.Serialize());
			string text = stringBuilder.ToString();
			if (text.Length > 4000)
			{
				Debug.LogWarning("[Inventaire] état trop long : " + text.Length);
			}
			else
			{
				state.Value = new FixedString4096Bytes(text);
			}
		}

		private void ReceiveState(string s)
		{
			string[] array = s.Split('|');
			if (array.Length < 4 || !uint.TryParse(array[0], out var result) || result < sentSeq)
			{
				return;
			}
			blueprints.Clear();
			string[] array2 = array[1].Split(',');
			foreach (string text in array2)
			{
				if (text.Length > 0)
				{
					blueprints.Add(text);
				}
			}
			queue.Clear();
			array2 = array[2].Split(',');
			foreach (string text2 in array2)
			{
				int num = text2.IndexOf(':');
				if (num > 0)
				{
					Recipe recipe = CraftRules.At(int.Parse(text2.Substring(0, num)));
					if (recipe != null)
					{
						queue.Add(new Job
						{
							recipe = recipe,
							left = float.Parse(text2.Substring(num + 1), CultureInfo.InvariantCulture)
						});
					}
				}
			}
			inv.Deserialize(string.Join("|", array, 3, array.Length - 3));
		}

		private void Tell(string msg)
		{
			if (string.IsNullOrEmpty(msg))
			{
				return;
			}
			if (IsOwner)
			{
				if (GameHud.I != null)
				{
					GameHud.I.Toast(msg, 1.8f);
				}
			}
			else if (NetGame.I != null)
			{
				NetGame.I.ToastToRpc(msg, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
			}
		}

		// ce qui bouge ne porte pas un sac : il resterait en l'air
		private static bool Mobile(Collider c)
		{
			return c.GetComponentInParent<Vehicle>() != null || c.GetComponentInParent<CharacterController>() != null || c.GetComponentInParent<Infected>() != null || c.GetComponentInParent<Animal>() != null || c.GetComponentInParent<Soldier>() != null;
		}

		private static bool Premier(Vector3 de, Vector3 dir, float portee, out RaycastHit proche)
		{
			proche = default;
			bool vu = false;
			foreach (RaycastHit h in Physics.RaycastAll(de, dir, portee, -261, QueryTriggerInteraction.Ignore))
			{
				if ((!vu || h.distance < proche.distance) && !Mobile(h.collider))
				{
					proche = h;
					vu = true;
				}
			}
			return vu;
		}

		// devant le joueur, jamais de l'autre côté du mur qu'il touche ; en mer profonde, le sac flotte
		private Vector3 PointDeChute(Vector3 pos)
		{
			Vector3 coeur = transform.position + Vector3.up;
			Vector3 vers = new Vector3(pos.x - coeur.x, 0f, pos.z - coeur.z);
			float loin = vers.magnitude;
			pos = coeur;
			if (loin > 0.01f)
			{
				vers /= loin;
				pos += vers * (Premier(coeur, vers, loin + 0.2f, out var mur) ? Mathf.Max(0f, mur.distance - 0.2f) : loin);
			}
			bool vu = Premier(pos, Vector3.down, 7f, out var sol);
			WorldGenerator w = ((GameManager.I != null) ? GameManager.I.world : null);
			if ((!vu || sol.point.y < -1f) && w != null && w.HeightAt(pos.x, pos.z) < 0f && !Zones.Dry(pos))
			{
				// posé au fond, il serait hors de portée d'un nageur
				return new Vector3(pos.x, -0.3f, pos.z);
			}
			if (vu)
			{
				return sol.point;
			}
			return transform.position;
		}

		private void DropOnServer(Vector3 pos, string stacks)
		{
			pos = PointDeChute(pos);
			List<ItemStack> left = Inventory.ParseList(stacks);
			while (left.Count > 0 && NetBoot.I != null)
			{
				Inventory inventory = new Inventory(36);
				List<ItemStack> next = new List<ItemStack>();
				foreach (ItemStack item in left)
				{
					ItemStack rest = item;
					rest.amount = inventory.Add(item);
					if (rest.amount > 0)
					{
						next.Add(rest);
					}
				}
				string text = inventory.Serialize();
				if (text.Length > 0)
				{
					NetBoot.I.SpawnDeployable("sac", pos, UnityEngine.Random.value * 360f, text, OwnerClientId);
				}
				left = next;
			}
		}

		// ressources déjà payées de la file de fabrication
		private IEnumerable<ItemStack> QueuedParts()
		{
			if (Items.Creative)
			{
				yield break;
			}
			foreach (Job job in queue)
			{
				foreach ((string part, int n) in job.recipe.cost)
				{
					yield return ItemStack.Of(part, n);
				}
			}
		}

		/// Inventaire à enregistrer, avec la file de fabrication remboursée et les chargeurs vidés ; le trop-plein va dans rest.
		public string SaveContents(List<ItemStack> rest)
		{
			List<ItemStack> extras = new List<ItemStack>(QueuedParts());
			PlayerStats stats = GetComponent<PlayerStats>();
			PlayerTools tools = GetComponent<PlayerTools>();
			if (!Items.Creative && tools != null && (stats == null || !stats.IsDead))
			{
				extras.AddRange(tools.LoadedAmmo());
			}
			return InventoryOps.SerializeWith(inv, extras, rest);
		}

		/// Prend une case (ou tout, slot < 0) d'un conteneur ; ce qui ne tient pas y reste. Vrai si quelque chose a bougé.
		public bool ServerTake(Inventory from, int slot)
		{
			if (!IsServer || slot >= from.slots.Length)
			{
				return false;
			}
			bool moved = false;
			bool full = false;
			for (int i = Mathf.Max(slot, 0); i < ((slot < 0) ? from.slots.Length : (slot + 1)); i++)
			{
				ItemStack st = from.slots[i];
				if (st.IsEmpty)
				{
					continue;
				}
				ItemDef def = st.Def;
				bool sac = def == null || def.kind == ItemKind.Resource || def.kind == ItemKind.Ammo || def.kind == ItemKind.Wear;
				int amount = st.amount;
				st.amount = inv.Add(st, sac ? 0 : 24);
				from.slots[i] = ((st.amount > 0) ? st : default(ItemStack));
				moved |= st.amount < amount;
				full |= st.amount > 0;
			}
			if (moved)
			{
				Publish();
			}
			if (full)
			{
				Tell("Inventaire plein");
			}
			return moved;
		}

		private bool NearKind(string kind, float r)
		{
			foreach (Deployable item in Deployable.All)
			{
				if (item != null && item.Kind == kind && Vector3.Distance(item.transform.position, transform.position) < r)
				{
					return true;
				}
			}
			return false;
		}

		public void ServerGive(string stacks)
		{
			if (!IsServer)
			{
				return;
			}
			foreach (ItemStack item in Inventory.ParseList(stacks))
			{
				Apply(Op.Give, item.id, item.amount, 0, item.condition, default, server: true, trusted: true);
			}
			Publish();
		}

		/// Prend un objet à poser, celui de la case tenue si possible, avec son état.
		public bool ServerTakeOne(string id, int slot, out ItemStack pris)
		{
			pris = default;
			if (!IsServer)
			{
				return false;
			}
			if (Items.Creative)
			{
				pris = ItemStack.Of(id, 1);
				return true;
			}
			pris = InventoryOps.TakeOne(inv, id, slot);
			if (pris.IsEmpty)
			{
				return false;
			}
			Publish();
			return true;
		}

		/// Remet dans sa case ce qui n'a pas trouvé place dans un coffre.
		public void ServerRendre(int slot, ItemStack st)
		{
			if (!IsServer || st.IsEmpty)
			{
				return;
			}
			if (slot >= 0 && slot < inv.slots.Length && inv.slots[slot].IsEmpty)
			{
				inv.slots[slot] = st;
				inv.Notify();
				Publish();
			}
			else
			{
				ServerGive(st.ToString());
			}
		}

		public bool ServerRemove(string id, int n)
		{
			if (!IsServer)
			{
				return false;
			}
			bool flag = inv.Remove(id, n);
			if (flag)
			{
				Publish();
			}
			return flag;
		}

		public void ServerLoad(string inventory, string bps)
		{
			if (!IsServer)
			{
				return;
			}
			inv.Deserialize(inventory);
			blueprints.Clear();
			if (!string.IsNullOrEmpty(bps))
			{
				string[] array = bps.Split(',');
				foreach (string text in array)
				{
					if (text.Length > 0)
					{
						blueprints.Add(text);
					}
				}
			}
			Publish();
		}

		public void ServerReset()
		{
			if (IsServer)
			{
				blueprints.Clear();
				GiveStarterKit();
			}
		}

		public void Give(string id, int amount, float condition = -1f)
		{
			if (GameHud.I != null && IsOwner)
			{
				GameHud.I.Pickup(id, amount);
			}
			Send(Op.Give, id, amount, 0, condition);
		}

		public void Remove(string id, int amount)
		{
			Send(Op.Remove, id, amount);
		}

		public void Move(int from, int to)
		{
			Send(Op.Move, "", from, to);
		}

		public void Split(int slot, int amount)
		{
			Send(Op.Split, "", slot, amount);
		}

		public void Drop(int slot, int amount = -1)
		{
			Send(Op.Drop, "", slot, amount);
		}

		public void ConsumeHeld()
		{
			Send(Op.Consume, "", HeldSlot);
		}

		public void WearArmor(float damage)
		{
			Send(Op.Armor, "", 0, 0, damage);
		}

		public void CancelJob(int i)
		{
			Send(Op.Cancel, "", i);
		}

		public void DropAllOnDeath(Vector3 pos)
		{
			Send(Op.DropAll, "", 0, 0, 0f, pos);
		}

		public void Research()
		{
			string text = BlightedHorizon.Research.Check(inv, HeldSlot, blueprints);
			if (text != null)
			{
				if (GameHud.I != null)
				{
					GameHud.I.Toast(text, 1.8f);
				}
			}
			else
			{
				Send(Op.Research, Held.id, HeldSlot);
			}
		}

		public bool Knows(Recipe r)
		{
			if (CraftRules.NeedsBlueprint(r) && !Items.Creative)
			{
				return blueprints.Contains(r.result);
			}
			return true;
		}

		public void WearHeld(float amount)
		{
			ItemDef heldDef = HeldDef;
			if (heldDef == null || heldDef.maxCondition <= 0f)
			{
				return;
			}
			if (Held.condition - amount <= 0f && IsOwner)
			{
				if (GameHud.I != null)
				{
					GameHud.I.Toast(heldDef.name + " : cassé", 1.6f);
				}
				if (GameAudio.I != null)
				{
					GameAudio.I.Play2D("Break", 0.6f);
				}
			}
			Send(Op.Wear, "", HeldSlot, 0, amount);
		}

		private void Update()
		{
			if (!IsSpawned)
			{
				return;
			}
			if (IsServer)
			{
				giveBudget = Mathf.Min(300f, giveBudget + 30f * Time.deltaTime);
				if (dus.Count > 0 && giveBudget >= (float)dus[0].n)
				{
					var (id, n, etat) = dus[0];
					dus.RemoveAt(0);
					giveBudget -= n;
					Apply(Op.Give, id, n, 0, etat, default, server: true, trusted: Items.Get(id) != null);
					Publish();
				}
				if (queue.Count > 0)
				{
					Job job = queue[0];
					if (job.recipe.tier <= 0 || NearBench(job.recipe.tier))
					{
						job.left -= Time.deltaTime;
					}
					if (job.left <= 0f)
					{
						queue.RemoveAt(0);
						Apply(Op.Give, job.recipe.result, job.recipe.amount, 0, -1f, default, server: true, trusted: true);
						Publish();
						if (IsOwner && GameAudio.I != null)
						{
							GameAudio.I.Play2D("Pickup", 0.6f);
						}
						Tell("Fabriqué : " + Items.Get(job.recipe.result).name + ((job.recipe.amount > 1) ? (" ×" + job.recipe.amount) : ""));
					}
				}
			}
			else if (IsOwner && queue.Count > 0 && queue[0].left > 0f)
			{
				queue[0].left -= Time.deltaTime;
			}
			if (!IsOwner)
			{
				return;
			}
			Keyboard current = Keyboard.current;
			if (current != null && !InventoryUI.TypingOrOpen)
			{
				KeyControl[] array = new KeyControl[6] { current.digit1Key, current.digit2Key, current.digit3Key, current.digit4Key, current.digit5Key, current.digit6Key };
				for (int i = 0; i < 6; i++)
				{
					if (array[i].wasPressedThisFrame)
					{
						selected = i;
					}
				}
				float num = ((Mouse.current != null) ? Mouse.current.scroll.ReadValue().y : 0f);
				if (Mathf.Abs(num) > 0.1f)
				{
					selected = (selected + ((num < 0f) ? 1 : 5)) % 6;
				}
			}
			if (!InventoryUI.TypingOrOpen)
			{
				if (GameInput.Down(Act.SlotNext))
				{
					selected = (selected + 1) % 6;
				}
				if (GameInput.Down(Act.SlotPrev))
				{
					selected = (selected + 5) % 6;
				}
			}
			string text = (Held.IsEmpty ? "" : Held.id);
			if (HeldId != text)
			{
				held.Value = text;
			}
		}

		public bool NearBench()
		{
			return NearBench(1);
		}

		public bool NearBench(int tier)
		{
			foreach (Deployable item in Deployable.All)
			{
				if (item != null && Deployable.BenchLevel(item.Kind) >= tier && Vector3.Distance(item.transform.position, transform.position) < 4.5f)
				{
					return true;
				}
			}
			return false;
		}

		public bool CanCraft(Recipe r, int times = 1)
		{
			(string, int)[] cost = r.cost;
			for (int i = 0; i < cost.Length; i++)
			{
				(string, int) tuple = cost[i];
				if (inv.Count(tuple.Item1) < tuple.Item2 * times)
				{
					return false;
				}
			}
			return Knows(r);
		}

		public bool Craft(Recipe r, int times = 1)
		{
			string text = CraftRules.Check(inv, r, BenchHere, blueprints, times);
			if (text != null)
			{
				if (GameHud.I != null)
				{
					GameHud.I.Toast(text, 1.8f);
				}
				return false;
			}
			Send(Op.Craft, "", CraftRules.IndexOf(r), times);
			return true;
		}

		private List<(string id, int n)> RepairCost(int slot, out string why)
		{
			why = null;
			ItemStack itemStack = inv.slots[slot];
			ItemDef d = itemStack.Def;
			if (!Items.Usable(d, out float max))
			{
				why = "Rien à réparer : prenez en main un outil, une arme ou une torche";
				return null;
			}
			float etat = Items.Etat(itemStack);
			float num = ((etat < 0f) ? 0f : (1f - etat));
			if (num < 0.02f)
			{
				why = d.name + " : déjà en parfait état";
				return null;
			}
			List<(string, int)> list = new List<(string, int)>();
			Recipe recipe = Crafting.All.Find((Recipe x) => x.result == d.id);
			if (recipe != null)
			{
				(string, int)[] cost = recipe.cost;
				for (int num2 = 0; num2 < cost.Length; num2++)
				{
					(string, int) tuple = cost[num2];
					ItemDef itemDef = Items.Get(tuple.Item1);
					if (itemDef != null && itemDef.kind == ItemKind.Resource && !(tuple.Item1 == "pieces"))
					{
						int num3 = Mathf.CeilToInt((float)tuple.Item2 * 0.2f * num);
						if (num3 > 0)
						{
							list.Add((tuple.Item1, num3));
						}
					}
				}
			}
			if (list.Count == 0)
			{
				list.Add(("metal", Mathf.Max(1, Mathf.CeilToInt(10f * num))));
			}
			return list;
		}

		private string RepairSlot(int slot)
		{
			if (slot < 0 || slot >= inv.slots.Length)
			{
				return "?";
			}
			List<(string, int)> list = RepairCost(slot, out var why);
			if (list == null)
			{
				return why;
			}
			foreach (var item in list)
			{
				if (inv.Count(item.Item1) < item.Item2)
				{
					return "Ressources insuffisantes";
				}
			}
			foreach (var item2 in list)
			{
				inv.Remove(item2.Item1, item2.Item2);
			}
			ItemStack itemStack = inv.slots[slot];
			itemStack.condition = ((itemStack.Def.kind == ItemKind.Deployable) ? 0f : itemStack.Def.maxCondition);
			inv.slots[slot] = itemStack;
			inv.Notify();
			return null;
		}

		public string RepairHeld()
		{
			List<(string, int)> list = RepairCost(HeldSlot, out var why);
			if (list == null)
			{
				return why;
			}
			StringBuilder stringBuilder = new StringBuilder();
			foreach (var item in list)
			{
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append(", ");
				}
				StringBuilder stringBuilder2 = stringBuilder.Append(item.Item2).Append(' ');
				string text = Items.Get(item.Item1)?.name;
				if (text == null)
				{
					(text, _) = item;
				}
				stringBuilder2.Append(text);
			}
			foreach (var item2 in list)
			{
				if (inv.Count(item2.Item1) < item2.Item2)
				{
					return "Réparation : il faut " + stringBuilder;
				}
			}
			string text2 = HeldDef.name;
			Send(Op.Repair, "", HeldSlot);
			if (GameAudio.I != null)
			{
				GameAudio.I.Play2D("Hammer", 0.7f);
			}
			return "Réparation terminée : " + text2 + " (" + stringBuilder?.ToString() + ")";
		}




	}
}
