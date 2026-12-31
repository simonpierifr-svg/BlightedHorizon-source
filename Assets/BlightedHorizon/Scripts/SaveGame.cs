using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BlightedHorizon
{
	public static class SaveGame
	{
		public class Data : WorldSave
		{
		}

		private static WorldSave pending;

		public static bool Wiped;

		public static string Root => Path.Combine(Application.persistentDataPath, "Saves");

		public static string Dir => Root;

		private static string LastFile => Path.Combine(Root, "derniere.txt");

		public static int LastSeed
		{
			get
			{
				try
				{
					if (File.Exists(LastFile) && int.TryParse(File.ReadAllText(LastFile).Trim(), out var result) && WorldSave.Exists(PathFor(result)))
					{
						return result;
					}
				}
				catch
				{
				}
				return 0;
			}
		}

		public static void ClearPending(bool full)
		{
			if (pending != null)
			{
				pending.WipeMap(full);
			}
		}

		/// Oublie les survivants de la partie précédente : ils ne doivent pas passer dans une autre île.
		public static void NewSession()
		{
			pending = null;
		}

		public static WorldSave.Survivor PendingFor(string name)
		{
			if (pending == null)
			{
				return null;
			}
			return pending.Find(name);
		}

		/// Un survivant quitte la partie : ses affaires sont gardées pour la prochaine sauvegarde (elles étaient perdues).
		public static void Retenir(string name, string inventory, string blueprints, Vector3 position)
		{
			if (string.IsNullOrEmpty(name))
			{
				return;
			}
			pending ??= new WorldSave();
			WorldSave.Survivor s = pending.Find(name);
			if (s == null)
			{
				s = new WorldSave.Survivor { name = name };
				pending.survivors.Add(s);
			}
			s.inventory = inventory;
			s.blueprints = blueprints;
			s.position = position;
		}

		public static string ServerId(int seed)
		{
			return "ile_" + seed;
		}

		public static string PathFor(int seed)
		{
			return Path.Combine(Root, ServerId(seed), "world_save.json");
		}

		public static bool Save()
		{
			if (Wiped)
			{
				return false;
			}
			NetGame i = NetGame.I;
			GameManager i2 = GameManager.I;
			if (i == null || i2 == null || !GameManager.IsServer || !i2.Ready)
			{
				return false;
			}
			Data data = new Data
			{
				seed = i.seed.Value,
				monde = i.monde.Value,
				day = i2.cycle.day,
				time = i2.cycle.time,
				nights = i.nights.Value,
				kills = i.kills.Value,
				horde = i2.HordeReste
			};
			foreach (float barricade in i.barricadeHealth)
			{
				data.barricades.Add(barricade);
			}
			foreach (KeyValuePair<int, string> caisse in i.CaissesEntamees)
			{
				data.caisses.Add(new WorldSave.Caisse
				{
					index = caisse.Key,
					contents = caisse.Value
				});
			}
			foreach (int item in i.depleted)
			{
				data.depleted.Add(item);
			}
			foreach (int searchedCrate in i.searchedCrates)
			{
				data.searched.Add(searchedCrate);
			}
			foreach (BuildingBlock item2 in BuildingBlock.All)
			{
				if (!(item2 == null) && item2.IsSpawned)
				{
					Vector3Int value = item2.cell.Value;
					data.blocks.Add(new WorldSave.Block
					{
						piece = item2.piece.Value,
						tier = item2.tier.Value,
						edge = item2.edge.Value,
						building = item2.building.Value,
						x = value.x,
						y = value.y,
						z = value.z,
						origin = item2.origin.Value,
						yaw = item2.yaw.Value,
						health = item2.health.Value
					});
				}
			}
			foreach (Deployable item3 in Deployable.All)
			{
				if (!(item3 == null) && item3.IsSpawned && !item3.World)
				{
					data.placed.Add(new WorldSave.Placed
					{
						code = item3.code.Value.ToString(),
						kind = item3.Kind,
						contents = item3.contents.Value.ToString(),
						owner = item3.owner.Value.ToString(),
						lockOwner = item3.lockOwner.Value.ToString(),
						auth = item3.auth.Value.ToString(),
						ownerId = item3.ownerId.Value,
						pos = item3.transform.position,
						yaw = item3.transform.eulerAngles.y,
						health = item3.health.Value,
						active = item3.active.Value
					});
				}
				else if (item3 != null && item3.IsSpawned && item3.Machine && item3.contents.Value.Length > 0)
				{
					data.machines.Add(new WorldSave.Machine
					{
						kind = item3.Kind,
						contents = item3.contents.Value.ToString(),
						pos = item3.transform.position
					});
				}
			}
			foreach (Vehicle item4 in Vehicle.All)
			{
				if (item4 != null && item4.IsSpawned)
				{
					data.vehicles.Add(new WorldSave.Ride
					{
						kind = item4.kindVar.Value,
						pos = item4.transform.position,
						yaw = item4.transform.eulerAngles.y
					});
				}
			}
			PlayerController localPlayer = i2.LocalPlayer;
			string localInventory = "";
			foreach (PlayerController player in i2.Players)
			{
				if (!(player == null) && !(player.Inventory == null))
				{
					string name = NetBoot.PlayerName(player.OwnerClientId);
					List<ItemStack> rest = new List<ItemStack>();
					string inventory = player.Inventory.SaveContents(rest);
					if (player == localPlayer)
					{
						localInventory = inventory;
					}
					data.survivors.Add(new WorldSave.Survivor
					{
						name = name,
						inventory = inventory,
						blueprints = player.Inventory.BlueprintList,
						position = player.SavePosition
					});
					if (rest.Count > 0)
					{
						Inventory bag = new Inventory(36);
						foreach (ItemStack item5 in rest)
						{
							bag.Add(item5);
						}
						data.placed.Add(new WorldSave.Placed
						{
							kind = "sac",
							contents = bag.Serialize(),
							owner = name,
							ownerId = player.OwnerClientId,
							pos = player.SavePosition,
							health = 200f
						});
					}
				}
			}
			if (pending != null)
			{
				foreach (WorldSave.Survivor survivor in pending.survivors)
				{
					if (data.Find(survivor.name) == null)
					{
						data.survivors.Add(survivor);
					}
				}
			}
			if (localPlayer != null && !localPlayer.Stats.IsDead)
			{
				data.hasPlayer = true;
				data.inventory = localInventory;
				data.position = localPlayer.SavePosition;
				data.health = localPlayer.Stats.health;
				data.hunger = localPlayer.Stats.hunger;
				data.thirst = localPlayer.Stats.thirst;
				data.infection = localPlayer.Stats.infection;
			}
			try
			{
				WorldSave.Write(PathFor(data.seed), data);
				File.WriteAllText(LastFile, data.seed.ToString());
				return true;
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[Blighted Horizon] Sauvegarde impossible : " + ex.Message);
				return false;
			}
		}

		public static Data Load(int seed)
		{
			try
			{
				string path = PathFor(seed);
				Data d = WorldSave.Read<Data>(path);
				if (d != null && d.monde < 2)
				{
					Migrer(d, File.Exists(path) ? path : path + ".bak");
				}
				// partie née avant la troisième passe des lieux : là où le joueur a bâti, le décor ne change pas
				WorldGenerator.Bases.Clear();
				WorldGenerator.BasesGraine = -1;
				if (d != null && (d.monde & 4) == 0)
				{
					WorldGenerator.BasesGraine = d.seed;
					foreach (WorldSave.Block b in d.blocks)
					{
						WorldGenerator.Bases.Add(b.origin);
					}
					foreach (WorldSave.Placed p in d.placed)
					{
						WorldGenerator.Bases.Add(p.pos);
					}
				}
				return d;
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[Blighted Horizon] Sauvegarde illisible : " + ex.Message);
				return null;
			}
		}

		/// Passe une ancienne partie aux nouveaux lieux : copie de sécurité, puis arbres et caisses remis à neuf (leur numérotation change).
		/// Les constructions du joueur sont signalées au générateur, qui garde l'ancien dessin des lieux où il a bâti.
		private static void Migrer(Data d, string path)
		{
			string copie = Path.Combine(Path.GetDirectoryName(path), "world_save_avant_refonte.json");
			if (!File.Exists(copie))
			{
				File.Copy(path, copie);
			}
			WorldGenerator.Proteger.Clear();
			WorldGenerator.ProtegerGraine = d.seed;
			foreach (WorldSave.Block b in d.blocks)
			{
				WorldGenerator.Proteger.Add(b.origin);
			}
			foreach (WorldSave.Placed p in d.placed)
			{
				WorldGenerator.Proteger.Add(p.pos);
			}
			d.depleted.Clear();
			d.searched.Clear();
			d.caisses.Clear();
			d.monde = 2;
			d.migre = true;
		}

		public static void ApplyWorld(Data d)
		{
			if (d.migre)
			{
				d.migre = false;
				WorldGenerator w = GameManager.I.world;
				w.Degager(ref d.position);
				foreach (WorldSave.Survivor s in d.survivors)
				{
					w.Degager(ref s.position);
				}
				foreach (WorldSave.Ride v in d.vehicles)
				{
					w.Degager(ref v.pos);
				}
				d.depleted.AddRange(Harvest.Autour(WorldGenerator.Proteger, 5f));
			}
			NetGame i = NetGame.I;
			GameManager i2 = GameManager.I;
			NetBoot i3 = NetBoot.I;
			pending = d;
			i2.cycle.day = d.day;
			i2.cycle.time = d.time;
			i.day.Value = d.day;
			i.clock.Value = d.time;
			i.nights.Value = d.nights;
			i.kills.Value = d.kills;
			foreach (int item in d.depleted)
			{
				if (!i.depleted.Contains(item))
				{
					i.depleted.Add(item);
				}
			}
			foreach (int item2 in d.searched)
			{
				if (!i.searchedCrates.Contains(item2))
				{
					i.searchedCrates.Add(item2);
				}
			}
			foreach (WorldSave.Caisse caisse in d.caisses)
			{
				i.RendreCaisse(caisse.index, caisse.contents);
			}
			for (int b = 0; b < d.barricades.Count && b < i.barricadeHealth.Count; b++)
			{
				i.barricadeHealth[b] = Mathf.Clamp(d.barricades[b], 0f, i2.settings.barricadeMaxHealth);
			}
			i2.ReprendreNuit(d.horde);
			i.ApplyDepleted();
			i.ApplyCrates();
			i.ApplyBarricades();
			foreach (WorldSave.Block block in d.blocks)
			{
				i3.SpawnBlock((Piece)block.piece, block.building, new Vector3Int(block.x, block.y, block.z), block.edge, block.origin, block.yaw, block.tier, block.health);
				i.ReserveBuilding(block.building);
			}
			foreach (WorldSave.Ride vehicle in d.vehicles)
			{
				i3.SpawnVehicle(vehicle.kind, vehicle.pos, vehicle.yaw);
			}
			foreach (WorldSave.Placed item3 in d.placed)
			{
				Deployable deployable = i3.SpawnDeployable(item3.kind, item3.pos, item3.yaw, item3.contents, item3.ownerId);
				deployable.health.Value = item3.health;
				deployable.active.Value = item3.active;
				if (!string.IsNullOrEmpty(item3.lockOwner))
				{
					deployable.lockOwner.Value = item3.lockOwner;
				}
				if (!string.IsNullOrEmpty(item3.auth))
				{
					deployable.auth.Value = item3.auth;
				}
				if (!string.IsNullOrEmpty(item3.code))
				{
					deployable.code.Value = item3.code;
					deployable.hasCode.Value = true;
				}
				if (item3.kind == "largage")
				{
					// déjà au sol : sans cette heure passée, il « descendrait » sans fin
					deployable.timer.Value = 0.001;
				}
			}
		}

		/// Rend leur contenu aux machines du monde, une fois posées ; si la machine n'est plus là, un sac attend à sa place.
		public static void ApplyMachines(Data d)
		{
			foreach (WorldSave.Machine m in d.machines)
			{
				Deployable machine = Deployable.All.Find((Deployable x) => x != null && x.Machine && x.Kind == m.kind && x.contents.Value.Length == 0 && Vector3.Distance(x.transform.position, m.pos) < 1.5f);
				if (machine != null)
				{
					machine.contents.Value = m.contents;
				}
				else
				{
					NetBoot.I.SpawnDeployable("sac", m.pos + Vector3.up * 0.1f, 0f, m.contents, ulong.MaxValue);
				}
			}
		}

		public static void ApplyPlayer(Data d, PlayerController me)
		{
			if (d != null && !(me == null))
			{
				WorldSave.Survivor survivor = d.Find(NetBoot.PlayerName(me.OwnerClientId));
				if (!d.hasPlayer)
				{
					// partie quittée mort : nouveau départ, mais les plans appris restent
					if (survivor != null)
					{
						me.Inventory.ServerLoad(me.Inventory.inv.Serialize(), survivor.blueprints);
					}
					return;
				}
				me.Inventory.ServerLoad((survivor != null) ? survivor.inventory : d.inventory, survivor?.blueprints);
				me.Stats.health = Mathf.Max(1f, d.health);
				me.Stats.hunger = d.hunger;
				me.Stats.thirst = d.thirst;
				me.Stats.infection = d.infection;
				me.Teleport(d.position + Vector3.up * 0.2f);
			}
		}

		public static int Wipe()
		{
			pending = null;
			Quetes.Effacer();
			Wiped = true;
			int num = 0;
			if (Directory.Exists(Root))
			{
				string[] directories = Directory.GetDirectories(Root);
				foreach (string text in directories)
				{
					num += WorldSave.Wipe(text);
					Directory.Delete(text);
				}
			}
			return num + WorldSave.Wipe(Root);
		}
	}
}
