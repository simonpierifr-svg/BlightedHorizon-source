using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlightedHorizon
{
	public class WorldPersistenceManager : MonoBehaviour
	{
		public const float AutoSaveInterval = 120f;

		private float t = 120f;

		public static WorldPersistenceManager I { get; private set; }

		private static bool Host
		{
			get
			{
				if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && GameManager.I != null)
				{
					return GameManager.I.Ready;
				}
				return false;
			}
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Boot()
		{
			if (!(I != null))
			{
				GameObject gameObject = new GameObject("Persistance du monde");
				Object.DontDestroyOnLoad(gameObject);
				I = gameObject.AddComponent<WorldPersistenceManager>();
			}
		}

		private void Update()
		{
			if (!Host)
			{
				t = 120f;
				return;
			}
			t -= Time.unscaledDeltaTime;
			if (t <= 0f)
			{
				t = 120f;
				SaveNow(announce: false);
			}
			Keyboard current = Keyboard.current;
			if (current != null && !InventoryUI.TypingOrOpen)
			{
				bool num = current.leftCtrlKey.isPressed || current.rightCtrlKey.isPressed;
				if (current.f5Key.wasPressedThisFrame)
				{
					SaveNow(announce: true);
				}
				if (num && current.f9Key.wasPressedThisFrame)
				{
					Wipe(full: false);
				}
				if (num && current.f10Key.wasPressedThisFrame)
				{
					Wipe(full: true);
				}
			}
		}

		public static void SaveNow(bool announce)
		{
			if (Host)
			{
				bool flag = SaveGame.Save();
				if (announce && NetGame.I != null)
				{
					NetGame.I.ToastRpc(flag ? "Monde sauvegardé" : "Sauvegarde impossible", 1.6f);
				}
			}
		}

		public static void Wipe(bool full)
		{
			if (!Host)
			{
				return;
			}
			NetGame i = NetGame.I;
			BuildingBlock[] array = BuildingBlock.All.ToArray();
			foreach (BuildingBlock buildingBlock in array)
			{
				if (buildingBlock != null && buildingBlock.IsSpawned)
				{
					buildingBlock.NetworkObject.Despawn();
				}
			}
			Deployable[] array2 = Deployable.All.ToArray();
			foreach (Deployable deployable in array2)
			{
				if (deployable != null && deployable.IsSpawned && !deployable.World)
				{
					deployable.NetworkObject.Despawn();
				}
			}
			if (i != null)
			{
				while (i.depleted.Count > 0)
				{
					i.depleted.RemoveAt(i.depleted.Count - 1);
				}
				i.ResetCrates();
			}
			if (full)
			{
				foreach (PlayerController player in GameManager.I.Players)
				{
					if (player != null && player.Inventory != null)
					{
						player.Inventory.ServerReset();
					}
				}
			}
			SaveGame.ClearPending(full);
			SaveGame.Wiped = false;
			SaveGame.Save();
			if (i != null)
			{
				i.ToastRpc(full ? "WIPE COMPLET : monde, inventaires et plans remis à zéro" : "WIPE DE LA CARTE : constructions et objets posés effacés", 3f);
			}
			Debug.Log("[Persistance] " + (full ? "wipe complet" : "wipe de la carte"));
		}
	}
}
