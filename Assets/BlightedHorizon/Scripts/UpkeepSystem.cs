using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace BlightedHorizon
{
	public class UpkeepSystem : MonoBehaviour
	{
		public const float Interval = 60f;

		public static readonly Dictionary<ulong, bool> Paid = new Dictionary<ulong, bool>();

		private readonly Dictionary<ulong, Dictionary<string, float>> debt = new Dictionary<ulong, Dictionary<string, float>>();

		private float t = 60f;

		public static UpkeepSystem I { get; private set; }

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Boot()
		{
			if (!(I != null))
			{
				GameObject gameObject = new GameObject("Entretien des bases");
				Object.DontDestroyOnLoad(gameObject);
				I = gameObject.AddComponent<UpkeepSystem>();
			}
		}

		private void Update()
		{
			NetworkManager singleton = NetworkManager.Singleton;
			GameManager i = GameManager.I;
			if (!(singleton == null) && singleton.IsServer && !(i == null) && i.Ready)
			{
				t -= Time.deltaTime;
				if (!(t > 0f))
				{
					t = 60f;
					Tick(1f / 60f);
				}
			}
			else if (debt.Count > 0 || Paid.Count > 0)
			{
				// partie quittée : les numéros d'objets resservent dans la suivante
				debt.Clear();
				Paid.Clear();
				t = 60f;
			}
		}

		public void Tick(float hours)
		{
			Dictionary<Deployable, List<BuildingBlock>> dictionary = new Dictionary<Deployable, List<BuildingBlock>>();
			List<BuildingBlock> list = new List<BuildingBlock>();
			foreach (BuildingBlock item in BuildingBlock.All)
			{
				if (item == null || !item.IsSpawned)
				{
					continue;
				}
				Deployable deployable = Raid.CupboardAt(item.transform.position);
				if (deployable == null)
				{
					list.Add(item);
					continue;
				}
				if (!dictionary.TryGetValue(deployable, out var value))
				{
					value = (dictionary[deployable] = new List<BuildingBlock>());
				}
				value.Add(item);
			}
			foreach (KeyValuePair<Deployable, List<BuildingBlock>> item2 in dictionary)
			{
				Deployable key = item2.Key;
				List<int> list3 = new List<int>();
				foreach (BuildingBlock item3 in item2.Value)
				{
					list3.Add(item3.tier.Value);
				}
				Inventory inventory = new Inventory(key.Slots);
				inventory.Deserialize(key.contents.Value.ToString());
				if (!debt.TryGetValue(key.NetworkObjectId, out var value2))
				{
					value2 = (debt[key.NetworkObjectId] = new Dictionary<string, float>());
				}
				bool flag = BuildingRules.PayUpkeep(inventory, BuildingRules.Upkeep(list3, hours), value2);
				Paid[key.NetworkObjectId] = flag;
				if (flag)
				{
					key.contents.Value = inventory.Serialize();
				}
				else
				{
					list.AddRange(item2.Value);
				}
			}
			foreach (BuildingBlock item4 in list)
			{
				Decay(item4, hours);
			}
		}

		private static void Decay(BuildingBlock b, float hours)
		{
			if (!(b == null) && b.IsSpawned)
			{
				b.health.Value -= BuildingRules.Decay(b.tier.Value, hours);
				if (b.health.Value <= 0f)
				{
					b.Demolish(byOwner: false);
				}
			}
		}
	}
}
