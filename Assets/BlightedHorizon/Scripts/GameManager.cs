using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace BlightedHorizon
{
	public class GameManager : MonoBehaviour
	{
		public GameSettings settings;

		public WorldGenerator world;

		public DayNightCycle cycle;

		public readonly List<PlayerController> Players = new List<PlayerController>();

		public readonly List<Barricade> barricades = new List<Barricade>();

		public readonly List<LootCrate> crates = new List<LootCrate>();

		private bool wasNight;

		private float populateT;

		/// Infectés de la horde de cette nuit encore à venir ou debout : repris tels quels au chargement.
		public int HordeReste
		{
			get
			{
				int n = hordeAVenir;
				foreach (Infected z in horde)
				{
					if (z != null && !z.Dead)
					{
						n++;
					}
				}
				return cycle.IsNight ? n : 0;
			}
		}

		/// Vagues de nuit lancées depuis le début de la session (contrôle des essais).
		public int Vagues { get; private set; }

		private int hordeAVenir;

		private Coroutine hordeCo;

		private readonly List<Infected> horde = new List<Infected>();

		public static GameManager I { get; private set; }

		public PlayerController LocalPlayer { get; set; }

		public PlayerStats LocalStats
		{
			get
			{
				if (!(LocalPlayer != null))
				{
					return null;
				}
				return LocalPlayer.Stats;
			}
		}

		public bool Ready { get; private set; }

		public static bool IsServer
		{
			get
			{
				if (NetworkManager.Singleton != null)
				{
					return NetworkManager.Singleton.IsServer;
				}
				return false;
			}
		}

		public int Nights
		{
			get
			{
				if (!(NetGame.I != null))
				{
					return 0;
				}
				return NetGame.I.nights.Value;
			}
		}

		public int Kills
		{
			get
			{
				if (!(NetGame.I != null))
				{
					return 0;
				}
				return NetGame.I.kills.Value;
			}
		}

		public int WaveSize => Mathf.Min(settings.waveMax, settings.waveBase + settings.wavePerDay * cycle.day);

		public int AliveInfected
		{
			get
			{
				int num = 0;
				foreach (Infected item in Infected.All)
				{
					if (!item.Dead)
					{
						num++;
					}
				}
				return num;
			}
		}

		private void Awake()
		{
			I = this;
			if (settings == null)
			{
				settings = ScriptableObject.CreateInstance<GameSettings>();
			}
			if (world == null)
			{
				world = UnityEngine.Object.FindAnyObjectByType<WorldGenerator>();
			}
			if (cycle == null)
			{
				cycle = UnityEngine.Object.FindAnyObjectByType<DayNightCycle>();
			}
		}

		public void OnWorldReady()
		{
			ArreterHorde();
			Vagues = 0;
			barricades.Clear();
			crates.Clear();
			for (int i = 0; i < world.Openings.Count; i++)
			{
				Barricade component = world.Openings[i].GetComponent<Barricade>();
				if (component != null)
				{
					component.index = barricades.Count;
					barricades.Add(component);
				}
			}
			for (int j = 0; j < world.Crates.Count; j++)
			{
				LootCrate component2 = world.Crates[j].GetComponent<LootCrate>();
				if (component2 != null)
				{
					component2.index = crates.Count;
					crates.Add(component2);
				}
			}
			Harvest.Build(world);
			Zones.Build(world);
			wasNight = cycle.IsNight;
			NoiseSystem.LastPosition = world.ShelterCenter;
			NoiseSystem.LastRadius = 0f;
			Habitants.Peupler(world);
			Ready = true;
			if (GraphicsOptions.I != null)
			{
				GraphicsOptions.I.Apply();
			}
		}

		public void RequestPlayerRpcFromClient()
		{
			if (NetGame.I != null)
			{
				NetGame.I.RequestPlayerRpc();
			}
		}

		public bool InShelter(Vector3 p)
		{
			Vector3 shelterCenter = world.ShelterCenter;
			if (Mathf.Abs(p.x - shelterCenter.x) < 5f)
			{
				return Mathf.Abs(p.z - shelterCenter.z) < 4f;
			}
			return false;
		}

		public PlayerController NearestPlayer(Vector3 pos, out float dist)
		{
			PlayerController result = null;
			dist = float.MaxValue;
			foreach (PlayerController player in Players)
			{
				if (!(player == null) && !(player.Stats == null) && !player.Stats.IsDead)
				{
					float num = Vector3.Distance(player.transform.position, pos);
					if (num < dist)
					{
						dist = num;
						result = player;
					}
				}
			}
			return result;
		}

		public Vector3? LandSpot(Vector3 center, float minR, float maxR)
		{
			float num = world.size / 2f - 8f;
			for (int i = 0; i < 40; i++)
			{
				float f = UnityEngine.Random.value * MathF.PI * 2f;
				float num2 = UnityEngine.Random.Range(minR, maxR);
				float num3 = center.x + Mathf.Cos(f) * num2;
				float num4 = center.z + Mathf.Sin(f) * num2;
				if (Mathf.Abs(num3) > num || Mathf.Abs(num4) > num)
				{
					continue;
				}
				float num5 = world.HeightAt(num3, num4);
				Vector3 vector = new Vector3(num3, num5 + 0.15f, num4);
				if (num5 < 0.7f || InShelter(vector) || Physics.CheckSphere(vector + Vector3.up * 1f, 0.5f, -1, QueryTriggerInteraction.Ignore))
				{
					continue;
				}
				bool flag = false;
				foreach (PlayerController player in Players)
				{
					if (player != null && Vector3.Distance(player.transform.position, vector) < minR * 0.8f)
					{
						flag = true;
					}
				}
				if (!flag)
				{
					return vector;
				}
			}
			return null;
		}

		private void Update()
		{
			if (!Ready)
			{
				return;
			}
			NoiseSystem.LastRadius = Mathf.Max(0f, NoiseSystem.LastRadius - Time.deltaTime * 22f);
			if (LocalPlayer != null)
			{
				DiscoverPlaces(LocalPlayer.transform.position);
			}
			if (IsServer && !(NetGame.I == null))
			{
				bool isNight = cycle.IsNight;
				if (isNight && !wasNight)
				{
					StartNight();
				}
				if (!isNight && wasNight)
				{
					StartDay();
				}
				wasNight = isNight;
				populateT -= Time.deltaTime;
				if (populateT <= 0f)
				{
					populateT = 1.2f;
					Populate();
				}
			}
		}

		private void DiscoverPlaces(Vector3 pp)
		{
			foreach (Poi poi in world.Pois)
			{
				if (!poi.discovered && Vector3.Distance(poi.position, pp) < poi.radius + 25f)
				{
					poi.discovered = true;
					bool flag = WorldGenerator.Dense(poi.id);
					string sub;
					if (poi.id == "camp")
					{
						sub = "Abri du camp de quarantaine";
					}
					else if (Array.IndexOf(WorldGenerator.SafeIds, poi.id) >= 0)
					{
						sub = "Zone sûre : marchands, recycleur, aucun combat";
					}
					else if (Array.IndexOf(Zones.MilitaryIds, poi.id) >= 0)
					{
						sub = "Zone militaire : pas d'infectés, mais des soldats armés";
					}
					else
					{
						sub = (flag ? "Zone dense : beaucoup d'infectés, beaucoup de butin" : "Zone isolée : peu d'infectés");
					}
					if (GameHud.I != null)
					{
						GameHud.I.PlaceTitle(poi.displayName, sub);
					}
				}
			}
		}

		private void Populate()
		{
			if (Players.Count == 0)
			{
				return;
			}
			bool flag = false;
			foreach (PlayerController player in Players)
			{
				if (player != null && player.Stats != null && !player.Stats.IsDead)
				{
					flag = true;
				}
			}
			if (flag)
			{
				Infected[] array = Infected.All.ToArray();
				foreach (Infected infected in array)
				{
					if (!infected.Dead)
					{
						NearestPlayer(infected.transform.position, out var dist);
						if (dist > 150f)
						{
							infected.Remove();
						}
					}
				}
			}
			if (flag)
			{
				Animal[] array2 = Animal.All.ToArray();
				foreach (Animal animal in array2)
				{
					NearestPlayer(animal.transform.position, out var dist2);
					if (dist2 > 170f)
					{
						animal.Remove();
					}
				}
				foreach (PlayerController player2 in Players)
				{
					if (player2 == null || player2.Stats == null || player2.Stats.IsDead)
					{
						continue;
					}
					Vector3 position = player2.transform.position;
					int num = 0;
					foreach (Animal item in Animal.All)
					{
						if (!item.Dead && Vector3.Distance(item.transform.position, position) < 140f)
						{
							num++;
						}
					}
					if (num >= (cycle.IsNight ? 2 : 5) || Animal.All.Count > 12 * Players.Count)
					{
						continue;
					}
					Vector3? vector = LandSpot(position, 50f, 110f);
					if (!vector.HasValue)
					{
						continue;
					}
					Biome biome = world.BiomeAt(vector.Value.x, vector.Value.z);
					if ((biome == Biome.Forest || biome == Biome.Snow) && UnityEngine.Random.value < (cycle.IsNight ? 0.35f : 0.1f))
					{
						int num2 = UnityEngine.Random.Range(2, 4);
						for (int j = 0; j < num2; j++)
						{
							Vector3 pos = vector.Value + new Vector3(UnityEngine.Random.Range(-4f, 4f), 0f, UnityEngine.Random.Range(-4f, 4f));
							pos.y = world.HeightAt(pos.x, pos.z);
							if (pos.y > 0.5f)
							{
								NetBoot.I.SpawnAnimal(3, pos);
							}
						}
					}
					else if (biome == Biome.Forest || biome == Biome.Prairie || biome == Biome.Marsh)
					{
						byte kind = (byte)((biome == Biome.Marsh || UnityEngine.Random.value < 0.3f) ? 2u : ((!(UnityEngine.Random.value < 0.6f)) ? 1u : 0u));
						NetBoot.I.SpawnAnimal(kind, vector.Value);
					}
				}
			}
			foreach (PlayerController player3 in Players)
			{
				if (player3 == null || player3.Stats == null || player3.Stats.IsDead)
				{
					continue;
				}
				Vector3 position2 = player3.transform.position;
				int num3 = (cycle.IsNight ? settings.ambientNight : settings.ambientDay);
				bool flag2 = true;
				foreach (Poi poi in world.Pois)
				{
					if (!(poi.id == "camp") && !(Vector3.Distance(poi.position, position2) >= poi.radius + 60f))
					{
						flag2 = false;
						bool flag3 = WorldGenerator.Dense(poi.id);
						num3 += (flag3 ? Mathf.RoundToInt((float)settings.ambientNearPlace * ((poi.id == "helix" || poi.id == "harlow") ? 2.6f : 2f)) : Mathf.RoundToInt((float)settings.ambientNearPlace * 0.6f));
					}
				}
				if (flag2)
				{
					num3 = Mathf.Max(2, Mathf.RoundToInt((float)num3 * 0.6f));
				}
				if (Zones.Calm(position2))
				{
					num3 = Mathf.Max(1, Mathf.RoundToInt((float)num3 * 0.2f));
				}
				int num4 = 0;
				foreach (Infected item2 in Infected.All)
				{
					if (!item2.Dead && Vector3.Distance(item2.transform.position, position2) < 110f)
					{
						num4++;
					}
				}
				if (num4 < num3 && Infected.All.Count < settings.maxInfected * Mathf.Max(1, Players.Count))
				{
					Vector3? vector2 = LandSpot(position2, 60f, 95f);
					if (vector2.HasValue && Vector3.Distance(vector2.Value, world.ShelterCenter) > 30f)
					{
						NetBoot.I.SpawnInfected(cycle.IsNight && cycle.day >= 2 && UnityEngine.Random.value < 0.2f, vector2.Value);
					}
				}
			}
		}

		public bool IsHordeNight(int day)
		{
			GameSettings gameSettings = settings;
			if (day >= gameSettings.hordeFirstDay)
			{
				return (day - gameSettings.hordeFirstDay) % Mathf.Max(1, gameSettings.hordeEvery) == 0;
			}
			return false;
		}

		public int HordeIndex(int day)
		{
			return (day - settings.hordeFirstDay) / Mathf.Max(1, settings.hordeEvery) + 1;
		}

		public int NextHordeDay(int day)
		{
			for (int i = day; i < day + 100; i++)
			{
				if (IsHordeNight(i))
				{
					return i;
				}
			}
			return -1;
		}

		public int HordeSize(int index)
		{
			return Mathf.RoundToInt((float)Mathf.Min(settings.hordeMax, settings.hordeBase + settings.hordeGrowth * (index - 1)) * (1f + 0.5f * (float)Mathf.Max(0, Players.Count - 1)));
		}

		private Vector3 BaseOf(PlayerController pl)
		{
			Vector3 position = pl.transform.position;
			Deployable deployable = Raid.CupboardAt(position);
			if (deployable != null)
			{
				return deployable.transform.position;
			}
			Vector3 result = position;
			float num = 40f;
			foreach (BuildingBlock item in BuildingBlock.All)
			{
				if (!(item == null))
				{
					float num2 = Vector3.Distance(item.transform.position, position);
					if (num2 < num)
					{
						num = num2;
						result = item.transform.position;
					}
				}
			}
			return result;
		}

		/// Partie chargée en pleine nuit : la vague du soir est déjà passée, on ne la relance pas ; une horde entamée reprend là où elle en était.
		public void ReprendreNuit(int hordeReste)
		{
			wasNight = cycle.IsNight;
			if (wasNight && hordeReste > 0 && IsHordeNight(cycle.day))
			{
				LancerHorde(HordeIndex(cycle.day), hordeReste);
			}
		}

		// une seule horde à la fois : celle d'une partie quittée de nuit ne continue pas dans la suivante
		private void ArreterHorde()
		{
			if (hordeCo != null)
			{
				StopCoroutine(hordeCo);
				hordeCo = null;
			}
			hordeAVenir = 0;
			horde.Clear();
		}

		private void LancerHorde(int index, int size)
		{
			ArreterHorde();
			hordeCo = StartCoroutine(Horde(index, size));
		}

		private IEnumerator Horde(int index, int size)
		{
			hordeAVenir = size;
			int brutes = Mathf.Min(6, index - 1 + ((Players.Count > 1) ? 1 : 0));
			float runner = Mathf.Min(0.45f, 0.2f + 0.05f * (float)index);
			List<Infected> members = horde;
			members.Clear();
			while (cycle.IsNight)
			{
				members.RemoveAll((Infected z) => z == null || z.Dead);
				foreach (Infected item in members)
				{
					PlayerController playerController = NearestPlayer(item.transform.position, out var _);
					if (playerController != null && !item.IsChasing && !Zones.Calm(playerController.transform.position))
					{
						item.Investigate(playerController.transform.position + new Vector3(UnityEngine.Random.Range(-3f, 3f), 0f, UnityEngine.Random.Range(-3f, 3f)));
					}
				}
				int num = settings.maxInfected * Mathf.Max(1, Players.Count) + 25;
				if (hordeAVenir > 0 && AliveInfected < num)
				{
					foreach (PlayerController player in Players)
					{
						if (player == null || player.Stats == null || player.Stats.IsDead || hordeAVenir <= 0)
						{
							continue;
						}
						Vector3 vector = BaseOf(player);
						if (Zones.Calm(vector))
						{
							continue;
						}
						for (int num2 = 0; num2 < 3; num2++)
						{
							if (hordeAVenir <= 0)
							{
								break;
							}
							Vector3? vector2 = LandSpot(vector, 60f, 95f);
							if (vector2.HasValue)
							{
								bool flag = brutes > 0 && UnityEngine.Random.value < 0.35f;
								if (flag)
								{
									brutes--;
								}
								Infected infected = NetBoot.I.SpawnInfected(!flag && UnityEngine.Random.value < runner, vector2.Value, flag);
								infected.hordeMember = true;
								infected.Investigate(vector + new Vector3(UnityEngine.Random.Range(-4f, 4f), 0f, UnityEngine.Random.Range(-4f, 4f)));
								members.Add(infected);
								hordeAVenir--;
							}
						}
					}
				}
				yield return new WaitForSeconds(2.5f);
			}
			hordeAVenir = 0;
			members.Clear();
		}

		private void StartNight()
		{
			Vagues++;
			if (IsHordeNight(cycle.day))
			{
				int num = HordeIndex(cycle.day);
				int size = HordeSize(num);
				LancerHorde(num, size);
				if (Players.Count > 0)
				{
					NoiseSystem.LastPosition = Players[0].transform.position;
				}
				NetGame.I.StingRpc("StingNight");
				NetGame.I.ToastRpc("NUIT DE HORDE n°" + num + " : environ " + size + " infectés marchent sur vos bases" + ((num >= 2) ? ", avec des mastodontes" : "") + " ! (les Terres calmes sont épargnées)", 6f);
				return;
			}
			int waveSize = (Players.Count > 0) ? WaveSize : 0;
			int num2 = 0;
			for (int i = 0; i < waveSize; i++)
			{
				PlayerController playerController = Players[i % Players.Count];
				if (playerController == null || playerController.Stats.IsDead)
				{
					continue;
				}
				Vector3 position = playerController.transform.position;
				if (!Zones.Calm(position) || !(UnityEngine.Random.value < 0.75f))
				{
					Vector3? vector = LandSpot(position, 55f, 80f);
					if (vector.HasValue)
					{
						NetBoot.I.SpawnInfected(cycle.day >= 2 && UnityEngine.Random.value < 0.25f, vector.Value).Investigate(position + new Vector3(UnityEngine.Random.Range(-3f, 3f), 0f, UnityEngine.Random.Range(-3f, 3f)));
						num2++;
					}
				}
			}
			if (Players.Count > 0)
			{
				NoiseSystem.LastPosition = Players[0].transform.position;
			}
			NetGame.I.StingRpc("StingNight");
			NetGame.I.ToastRpc("La nuit tombe. " + num2 + " infectés approchent.", 4f);
		}

		private void StartDay()
		{
			NetGame i = NetGame.I;
			i.nights.Value++;
			Infected[] array = Infected.All.ToArray();
			foreach (Infected infected in array)
			{
				if (infected.Runner && !infected.Dead)
				{
					infected.Die(countKill: false);
				}
			}
			i.RefillSomeCrates(Mathf.Max(7, i.searchedCrates.Count / 3));
			SaveGame.Save();
			int value = i.nights.Value;
			if (IsHordeNight(cycle.day))
			{
				i.ToastRpc("L'aube. " + value + ((value > 1) ? " nuits survécues" : " nuit survécue") + ". ATTENTION : une horde arrive CE SOIR. Renforcez vos murs !", 6f);
			}
			else
			{
				i.ToastRpc("L'aube. Vous avez survécu à " + value + ((value > 1) ? " nuits." : " nuit."), 4f);
			}
		}

		public Vector3 RespawnPoint(ulong clientId, bool onBed)
		{
			if (onBed)
			{
				foreach (Deployable item in Deployable.All)
				{
					if (item != null && (item.Kind == "lit" || item.Kind == "sac_couchage") && item.ownerId.Value == clientId)
					{
						// à côté du lit, là où il y a la place ; sinon debout dessus
						Transform t = item.transform;
						foreach (Vector3 cote in new Vector3[4] { t.right * 1.2f, -t.right * 1.2f, t.forward * 1.6f, -t.forward * 1.6f })
						{
							Vector3 pied = t.position + cote + Vector3.up * 0.3f;
							if (!Physics.CheckCapsule(pied + Vector3.up * 0.45f, pied + Vector3.up * 1.45f, 0.27f, -261, QueryTriggerInteraction.Ignore) && !Physics.Linecast(t.position + Vector3.up * 0.9f, pied + Vector3.up * 0.9f, -261, QueryTriggerInteraction.Ignore))
							{
								return pied;
							}
						}
						return t.position + Vector3.up * 0.9f;
					}
				}
			}
			for (int i = 0; i < 60; i++)
			{
				float f = UnityEngine.Random.value * MathF.PI * 2f;
				float num = world.size * UnityEngine.Random.Range(0.3f, 0.45f);
				float num2 = Mathf.Cos(f) * num;
				float num3 = Mathf.Sin(f) * num;
				for (int j = 0; j < 60; j++)
				{
					float num4 = world.HeightAt(num2, num3);
					if (num4 > 1.2f && num4 < 6f && world.BiomeAt(num2, num3) == Biome.Beach)
					{
						return new Vector3(num2, num4 + 0.2f, num3);
					}
					if (num4 >= 6f)
					{
						break;
					}
					num2 *= 0.98f;
					num3 *= 0.98f;
				}
			}
			return LandSpot(world.ShelterCenter, 6f, 40f) ?? world.SpawnPoint;
		}

		public bool HasBed(ulong clientId)
		{
			foreach (Deployable item in Deployable.All)
			{
				if (item != null && (item.Kind == "lit" || item.Kind == "sac_couchage") && item.ownerId.Value == clientId)
				{
					return true;
				}
			}
			return false;
		}
	}
}
