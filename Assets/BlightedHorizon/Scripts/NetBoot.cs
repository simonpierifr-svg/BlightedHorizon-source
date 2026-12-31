using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BlightedHorizon
{
	public class NetBoot : MonoBehaviour
	{
		private Canvas menu;

		private TMP_InputField ipField;

		private TMP_InputField seedField;

		private TMP_Text status;

		private TMP_Text loading;

		private RectTransform detail;

		private CanvasGroup menuGroup;

		private CanvasGroup detailGroup;

		private MenuEntry current;

		private readonly List<MenuEntry> entries = new List<MenuEntry>();

		private float startTime;

		private float startDay;

		private bool backdropReady;

		private Vector3 orbitCenter;

		private float orbitAngle;

		private const int DefaultSeed = 1717;

		private bool leaving;

		public NetworkManager manager;

		public GameObject playerPrefab;

		public GameObject infectedPrefab;

		public GameObject netGamePrefab;

		public GameObject deployablePrefab;

		public GameObject blockPrefab;

		public GameObject animalPrefab;

		public GameObject soldierPrefab;

		public GameObject vehiclePrefab;

		public ushort port = 7777;

		public static NetBoot I { get; private set; }

		public bool InSession
		{
			get
			{
				if (manager != null)
				{
					if (!manager.IsServer)
					{
						return manager.IsConnectedClient;
					}
					return true;
				}
				return false;
			}
		}

		private void BuildMenu()
		{
			GameObject gameObject = new GameObject("Menu", typeof(RectTransform));
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			menu = gameObject.AddComponent<Canvas>();
			menu.renderMode = RenderMode.ScreenSpaceOverlay;
			menu.sortingOrder = 50;
			CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
			canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
			canvasScaler.matchWidthOrHeight = 0.5f;
			gameObject.AddComponent<GraphicRaycaster>();
			menuGroup = gameObject.AddComponent<CanvasGroup>();
			Transform root = gameObject.transform;
			RectTransform rectTransform = UI.Panel(root, "Noir", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.025f, 0.03f, 1f));
			rectTransform.name = "Noir";
			RectTransform rectTransform2 = UI.Panel(root, "DegradeGauche", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(1250f, 0f), new Color(0.02f, 0.025f, 0.03f, 0.94f));
			rectTransform2.pivot = new Vector2(0f, 0.5f);
			rectTransform2.anchoredPosition = Vector2.zero;
			rectTransform2.GetComponent<Image>().sprite = UI.HGradient;
			RectTransform rectTransform3 = UI.Panel(root, "DegradeBas", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 360f), new Color(0.02f, 0.025f, 0.03f, 0.85f));
			rectTransform3.pivot = new Vector2(0.5f, 0f);
			rectTransform3.anchoredPosition = Vector2.zero;
			rectTransform3.GetComponent<Image>().sprite = UI.VGradient;
			RectTransform[] array = new RectTransform[2] { rectTransform2, rectTransform3 };
			for (int i = 0; i < array.Length; i++)
			{
				array[i].GetComponent<Image>().raycastTarget = false;
			}
			int lastSeed = SaveGame.LastSeed;
			UI.Panel(root, "TraitTitre", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(110f, -96f), new Vector2(64f, 4f), UI.Accent);
			UI.Label(root, "Zone", "ZONE DE QUARANTAINE K-17", 22f, UI.Accent, new Vector2(186f, -84f), new Vector2(700f, 30f));
			TMP_Text tMP_Text = UI.Label(root, "Titre", "BLIGHTED\nHORIZON", 168f, UI.Ink, new Vector2(104f, -110f), new Vector2(1000f, 330f));
			tMP_Text.font = UI.Display;
			tMP_Text.fontStyle = FontStyles.Bold;
			tMP_Text.lineSpacing = -28f;
			tMP_Text.characterSpacing = 4f;
			UI.Label(root, "Accroche", "SURVIE  ·  CONSTRUCTION  ·  RAIDS  ·  HORDES", 24f, UI.Mute, new Vector2(112f, -440f), new Vector2(900f, 34f)).characterSpacing = 6f;
			float y = -520f;
			MenuEntry e = Entry("JOUER", "Nouvelle partie seul sur une île", FillPlay);
			if (lastSeed > 0)
			{
				Entry("CONTINUER", "Reprendre l'île n° " + lastSeed, FillContinue);
			}
			Entry("MULTIJOUEUR", "Héberger ou rejoindre des amis", FillMulti);
			Entry("PARAMÈTRES", "Graphismes, champ de vision, souris", null).action = () =>
			{
				if (GraphicsOptions.I != null)
				{
					GraphicsOptions.I.Open();
				}
			};
			Entry("QUITTER", "Retour au bureau", null).action = () =>
			{
				Application.Quit();
			};
			detail = UI.Panel(root, "Detail", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(560f, -500f), new Vector2(660f, 430f), new Color(0.03f, 0.04f, 0.045f, 0.86f));
			detail.GetComponent<Image>().sprite = UI.HGradient;
			detailGroup = detail.gameObject.AddComponent<CanvasGroup>();
			detailGroup.alpha = 0f;
			detail.gameObject.SetActive(value: false);
			RectTransform rectTransform4 = UI.Panel(root, "Nouveautes", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-80f, 150f), new Vector2(520f, 300f), new Color(0.03f, 0.04f, 0.045f, 0.82f));
			rectTransform4.pivot = new Vector2(1f, 0f);
			rectTransform4.anchoredPosition = new Vector2(-80f, 150f);
			UI.Panel(rectTransform4, "Bandeau", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 4f), UI.Accent).pivot = new Vector2(0.5f, 1f);
			UI.Label(rectTransform4, "Titre", "NOUVEAUTÉS", 30f, UI.Ink, new Vector2(28f, -22f), new Vector2(460f, 40f));
			UI.Label(rectTransform4, "Liste", "<color=#F2C53D>●</color>  Nuits de horde qui grossissent, mastodontes\n<color=#F2C53D>●</color>  Raids : charges explosives, cadenas, armoire à outils\n<color=#F2C53D>●</color>  Combat entre survivants\n<color=#F2C53D>●</color>  Cueillette, lacs, équipement porté, 117 objets\n<color=#F2C53D>●</color>  Revolver, pistolet-mitrailleur, fusil artisanal", 20f, UI.Mute, new Vector2(28f, -72f), new Vector2(470f, 220f)).lineSpacing = 18f;
			UI.Label(root, "Version", "VERSION 0.9  ·  ACCÈS ANTICIPÉ", 18f, UI.Mute, new Vector2(110f, -1030f), new Vector2(600f, 28f)).characterSpacing = 4f;
			status = UI.Label(root, "Statut", "", 20f, UI.Ink, new Vector2(110f, -990f), new Vector2(1100f, 32f));
			loading = UI.Label(root, "Chargement", "", 18f, UI.Accent, new Vector2(1200f, -1030f), new Vector2(620f, 28f), TextAlignmentOptions.TopRight);
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
			Select(e);
			StartCoroutine(Intro(rectTransform.GetComponent<Image>()));
			StartCoroutine(Backdrop((lastSeed > 0) ? lastSeed : 1717));
			MenuEntry Entry(string label, string hint, Action<RectTransform> fill)
			{
				MenuEntry menuEntry = MenuEntry.Make(root, label, hint, new Vector2(104f, y), this, fill);
				entries.Add(menuEntry);
				y -= 74f;
				return menuEntry;
			}
		}

		private RectTransform PanelBody()
		{
			for (int num = detail.childCount - 1; num >= 0; num--)
			{
				UnityEngine.Object.Destroy(detail.GetChild(num).gameObject);
			}
			UI.Panel(detail, "Trait", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(4f, 0f), UI.Accent).pivot = new Vector2(0f, 0.5f);
			return detail;
		}

		private void FillPlay(RectTransform p)
		{
			UI.Label(p, "T", "NOUVELLE PARTIE", 40f, UI.Ink, new Vector2(40f, -30f), new Vector2(600f, 50f));
			UI.Label(p, "D", "Seul sur une île infectée. Récolte, fabrique, bâtis ta base et tiens face aux hordes : la première arrive la nuit 3.", 21f, UI.Mute, new Vector2(40f, -88f), new Vector2(580f, 80f));
			UI.Label(p, "LS", "NUMÉRO D'ÎLE", 20f, UI.Mute, new Vector2(40f, -186f), new Vector2(300f, 28f)).characterSpacing = 4f;
			seedField = UI.Input(p, "Graine", ((SaveGame.LastSeed > 0) ? UnityEngine.Random.Range(1, 99999) : 1717).ToString(), new Vector2(40f, -218f), new Vector2(260f, 56f));
			UI.Button(p, "Hasard", "AU HASARD", new Vector2(316f, -218f), new Vector2(200f, 56f), primary: false, () =>
			{
				seedField.text = UnityEngine.Random.Range(1, 99999).ToString();
			});
			UI.Label(p, "N", "Même numéro = même île.", 18f, UI.Mute, new Vector2(40f, -284f), new Vector2(560f, 26f));
			UI.Button(p, "Lancer", "LANCER LA PARTIE", new Vector2(40f, -336f), new Vector2(580f, 66f), primary: true, () =>
			{
				StartSolo();
			});
		}

		private void FillContinue(RectTransform p)
		{
			int lastSeed = SaveGame.LastSeed;
			SaveGame.Data data = ((lastSeed > 0) ? SaveGame.Load(lastSeed) : null);
			UI.Label(p, "T", "CONTINUER", 40f, UI.Ink, new Vector2(40f, -30f), new Vector2(600f, 50f));
			string text = ((data != null) ? ("Île n° <color=#ECEFEC>" + lastSeed + "</color>   ·   Jour <color=#ECEFEC>" + data.day + "</color>   ·   " + data.blocks.Count + " pièces construites   ·   " + data.placed.Count + " objets posés") : "Sauvegarde illisible.");
			UI.Label(p, "D", text, 22f, UI.Mute, new Vector2(40f, -96f), new Vector2(580f, 80f));
			UI.Label(p, "N", "Sauvegarde automatique toutes les deux minutes, à l'aube et en quittant.", 18f, UI.Mute, new Vector2(40f, -180f), new Vector2(560f, 50f));
			UI.Button(p, "Seul", "REPRENDRE SEUL", new Vector2(40f, -250f), new Vector2(580f, 66f), primary: true, () =>
			{
				Continue(host: false);
			});
			UI.Button(p, "Heberger", "REPRENDRE EN HÉBERGEANT", new Vector2(40f, -330f), new Vector2(580f, 60f), primary: false, () =>
			{
				Continue(host: true);
			});
		}

		private void FillMulti(RectTransform p)
		{
			UI.Label(p, "T", "MULTIJOUEUR", 40f, UI.Ink, new Vector2(40f, -30f), new Vector2(600f, 50f));
			UI.Label(p, "H", "HÉBERGER", 24f, UI.Accent, new Vector2(40f, -96f), new Vector2(300f, 32f));
			UI.Label(p, "HD", "Tes amis te rejoignent sur ton île (port UDP " + port + ").", 19f, UI.Mute, new Vector2(40f, -128f), new Vector2(580f, 30f));
			UI.Button(p, "Heberger", "HÉBERGER UNE PARTIE", new Vector2(40f, -166f), new Vector2(580f, 60f), primary: true, () =>
			{
				StartHosting();
			});
			UI.Label(p, "R", "REJOINDRE", 24f, UI.Accent, new Vector2(40f, -250f), new Vector2(300f, 32f));
			ipField = UI.Input(p, "Ip", "127.0.0.1", new Vector2(40f, -290f), new Vector2(360f, 58f));
			UI.Button(p, "Rejoindre", "REJOINDRE", new Vector2(416f, -290f), new Vector2(204f, 58f), primary: false, () =>
			{
				Join(ipField.text);
			});
			UI.Label(p, "N", "Sur Internet, l'hôte doit rediriger ce port vers son PC.", 18f, UI.Mute, new Vector2(40f, -362f), new Vector2(580f, 40f));
		}

		public void Select(MenuEntry e)
		{
			if (e.action != null)
			{
				e.action();
				return;
			}
			current = e;
			foreach (MenuEntry entry in entries)
			{
				entry.SetSelected(entry == e);
			}
			RectTransform obj = PanelBody();
			e.fill(obj);
			detail.gameObject.SetActive(value: true);
			StopCoroutine("SlideDetail");
			StartCoroutine("SlideDetail");
		}

		private IEnumerator SlideDetail()
		{
			float t = 0f;
			Vector2 to = new Vector2(560f, -500f);
			Vector2 from = to - new Vector2(40f, 0f);
			while (t < 1f)
			{
				t = Mathf.Min(1f, t + Time.unscaledDeltaTime * 5f);
				float num = 1f - (1f - t) * (1f - t);
				detail.anchoredPosition = Vector2.Lerp(from, to, num);
				detailGroup.alpha = num;
				yield return null;
			}
		}

		private IEnumerator Intro(Image black)
		{
			menuGroup.alpha = 0f;
			for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * 1.2f)
			{
				menuGroup.alpha = t;
				yield return null;
			}
			menuGroup.alpha = 1f;
			while (!backdropReady)
			{
				yield return null;
			}
			for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime * 0.6f)
			{
				black.color = new Color(0.02f, 0.025f, 0.03f, t);
				yield return null;
			}
			black.gameObject.SetActive(value: false);
		}

		private IEnumerator Backdrop(int seed)
		{
			DayNightCycle dayNightCycle = UnityEngine.Object.FindAnyObjectByType<DayNightCycle>();
			if (dayNightCycle != null)
			{
				startTime = dayNightCycle.time;
				startDay = dayNightCycle.day;
			}
			if (loading != null)
			{
				loading.text = "PRÉPARATION DE L'ÎLE…";
			}
			yield return null;
			yield return null;
			if (InSession)
			{
				yield break;
			}
			WorldGenerator worldGenerator = UnityEngine.Object.FindAnyObjectByType<WorldGenerator>();
			if (worldGenerator == null)
			{
				yield break;
			}
			SaveGame.Data derniere = SaveGame.Load(seed);
			worldGenerator.Prepare(seed, (derniere != null) ? derniere.monde : WorldGenerator.Monde);
			Poi poi = null;
			foreach (Poi poi2 in worldGenerator.Pois)
			{
				if (poi2.id == "harlow")
				{
					poi = poi2;
				}
			}
			if (poi == null && worldGenerator.Pois.Count > 0)
			{
				poi = worldGenerator.Pois[0];
			}
			orbitCenter = poi?.position ?? Vector3.zero;
			orbitAngle = UnityEngine.Random.value * 360f;
			backdropReady = true;
			if (loading != null)
			{
				loading.text = "";
			}
		}

		private void LateUpdate()
		{
			if (!backdropReady || InSession || menu == null || !menu.gameObject.activeSelf)
			{
				return;
			}
			DayNightCycle instance = DayNightCycle.Instance;
			if (instance != null)
			{
				instance.time = instance.dayLength * 0.93f;
			}
			Camera main = Camera.main;
			if (!(main == null))
			{
				WorldGenerator worldGenerator = UnityEngine.Object.FindAnyObjectByType<WorldGenerator>();
				if (!(worldGenerator == null))
				{
					orbitAngle += Time.unscaledDeltaTime * 2.2f;
					Vector3 vector = Quaternion.Euler(0f, orbitAngle, 0f) * new Vector3(0f, 0f, -70f);
					Vector3 vector2 = orbitCenter + vector;
					vector2.y = Mathf.Max(worldGenerator.HeightAt(vector2.x, vector2.z), 0.5f) + 16f;
					main.transform.position = vector2;
					main.transform.rotation = Quaternion.LookRotation(orbitCenter + Vector3.up * 6f - vector2);
				}
			}
		}

		private void ResetClock()
		{
			DayNightCycle instance = DayNightCycle.Instance;
			if (instance != null)
			{
				instance.time = ((startTime > 0f) ? startTime : 150f);
				instance.day = Mathf.Max(1, (int)startDay);
			}
		}

		public void LeaveToMenu()
		{
			if (!leaving)
			{
				StartCoroutine(LeaveCo());
			}
		}

		private IEnumerator LeaveCo()
		{
			leaving = true;
			if (GameManager.IsServer)
			{
				SaveGame.Save();
			}
			PlayerStats.SetCreative(on: false);
			Time.timeScale = 1f;
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
			if (manager != null)
			{
				manager.Shutdown();
				float t = 0f;
				while (manager != null && manager.ShutdownInProgress && t < 5f)
				{
					t += Time.unscaledDeltaTime;
					yield return null;
				}
			}
			yield return null;
			GameObject gameObject = ((manager != null) ? manager.gameObject : null);
			SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
			if (gameObject != null && gameObject.scene.name == "DontDestroyOnLoad")
			{
				UnityEngine.Object.Destroy(gameObject);
			}
		}

		private void SetStatus(string s)
		{
			if (status != null)
			{
				status.text = s;
			}
		}

		private void HideMenu()
		{
			if (menu != null)
			{
				menu.gameObject.SetActive(value: false);
			}
		}

		public void ShowMenu(string msg)
		{
			if (menu != null)
			{
				menu.gameObject.SetActive(value: true);
			}
			SetStatus(msg);
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
		}

		private void Awake()
		{
			I = this;
			if (manager == null)
			{
				manager = GetComponent<NetworkManager>();
			}
			GameObject[] array = new GameObject[8] { playerPrefab, infectedPrefab, netGamePrefab, deployablePrefab, blockPrefab, animalPrefab, soldierPrefab, vehiclePrefab };
			foreach (GameObject gameObject in array)
			{
				if (gameObject != null && !Listed(gameObject))
				{
					manager.AddNetworkPrefab(gameObject);
				}
			}
			manager.NetworkConfig.ConnectionApproval = false;
			manager.OnClientDisconnectCallback += (ulong id) =>
			{
				if (!manager.IsServer && id == manager.LocalClientId)
				{
					ShowMenu("Connexion perdue avec l'hôte.");
				}
			};
		}

		private void Start()
		{
			BuildMenu();
			string[] commandLineArgs = Environment.GetCommandLineArgs();
			int result = 0;
			for (int i = 0; i < commandLineArgs.Length; i++)
			{
				if (commandLineArgs[i] == "-graine" && i + 1 < commandLineArgs.Length)
				{
					int.TryParse(commandLineArgs[i + 1], out result);
				}
			}
			for (int j = 0; j < commandLineArgs.Length; j++)
			{
				if (commandLineArgs[j] == "-solo")
				{
					StartSolo(result);
				}
				else if (commandLineArgs[j] == "-continuer")
				{
					Continue(host: false);
				}
				else if (commandLineArgs[j] == "-heberger")
				{
					StartHosting(result);
				}
				else if (commandLineArgs[j] == "-rejoindre" && j + 1 < commandLineArgs.Length)
				{
					Join(commandLineArgs[j + 1]);
				}
				else if (commandLineArgs[j] == "-marche-auto")
				{
					PlayerController.AutoWalk = true;
				}
				else if (commandLineArgs[j] == "-viser")
				{
					PlayerTools.ForceAim = true;
				}
			}
		}

		private bool Listed(GameObject prefab)
		{
			foreach (NetworkPrefabsList networkPrefabsList in manager.NetworkConfig.Prefabs.NetworkPrefabsLists)
			{
				if (!(networkPrefabsList != null))
				{
					continue;
				}
				foreach (NetworkPrefab prefab2 in networkPrefabsList.PrefabList)
				{
					if (prefab2.Prefab == prefab)
					{
						return true;
					}
				}
			}
			return false;
		}

		public void StartSolo(int seed = 0)
		{
			StartAsHost(seed, solo: true, null);
		}

		public void StartHosting(int seed = 0)
		{
			StartAsHost(seed, solo: false, null);
		}

		public void Continue(bool host)
		{
			int lastSeed = SaveGame.LastSeed;
			SaveGame.Data data = ((lastSeed > 0) ? SaveGame.Load(lastSeed) : null);
			if (data == null)
			{
				ShowMenu("Aucune sauvegarde trouvée.");
			}
			else
			{
				StartAsHost(data.seed, !host, data);
			}
		}

		private void StartAsHost(int seed, bool solo, SaveGame.Data save)
		{
			SaveGame.Wiped = false;
			if (InSession)
			{
				return;
			}
			if (seed <= 0)
			{
				seed = ReadSeed();
			}
			manager.GetComponent<UnityTransport>().SetConnectionData(solo ? "127.0.0.1" : "0.0.0.0", port, solo ? "127.0.0.1" : "0.0.0.0");
			WorldGenerator worldGenerator = UnityEngine.Object.FindAnyObjectByType<WorldGenerator>();
			int monde = ((save != null) ? save.monde : WorldGenerator.Monde);
			worldGenerator.Prepare(seed, monde);
			if (save == null)
			{
				ResetClock();
			}
			if (!manager.StartHost())
			{
				ShowMenu("Impossible de démarrer la partie (port " + port + " occupé ?).");
				return;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(netGamePrefab);
			NetGame component = gameObject.GetComponent<NetGame>();
			gameObject.GetComponent<NetworkObject>().Spawn();
			component.seed.Value = seed;
			component.monde.Value = worldGenerator.monde;
			for (int i = 0; i < 3; i++)
			{
				component.barricadeHealth.Add(0f);
			}
			HideMenu();
			GameManager.I.OnWorldReady();
			Harvest.QuietFx = true;
			if (save != null)
			{
				SaveGame.ApplyWorld(save);
			}
			Respawner.Start(component, save == null);
			Zones.StartHost(worldGenerator);
			if (save != null)
			{
				SaveGame.ApplyMachines(save);
			}
			Events.StartHost();
			Harvest.QuietFx = false;
			SpawnPlayer(manager.LocalClientId);
			if (save != null)
			{
				SaveGame.ApplyPlayer(save, GameManager.I.LocalPlayer);
				if (GameHud.I != null)
				{
					GameHud.I.Toast("Partie reprise : île n° " + seed + ", jour " + save.day, 3.5f);
				}
			}
		}

		public void Join(string ip)
		{
			if (!InSession)
			{
				manager.GetComponent<UnityTransport>().SetConnectionData(string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim(), port);
				if (!manager.StartClient())
				{
					ShowMenu("Impossible de se connecter.");
				}
				else
				{
					SetStatus("Connexion à " + ip + "…");
				}
			}
		}

		public void OnSessionJoined(NetGame ng)
		{
			StartCoroutine(JoinFlow(ng));
		}

		private IEnumerator JoinFlow(NetGame ng)
		{
			SetStatus("Génération de l'île n° " + ng.seed.Value + "…");
			yield return null;
			WorldGenerator worldGenerator = UnityEngine.Object.FindAnyObjectByType<WorldGenerator>();
			worldGenerator.Prepare(ng.seed.Value, ng.monde.Value);
			GameManager.I.OnWorldReady();
			ng.ApplyCrates();
			ng.ApplyBarricades();
			ng.ApplyDepleted();
			HideMenu();
			GameManager.I.RequestPlayerRpcFromClient();
		}

		public void SpawnPlayer(ulong clientId, Vector3? at = null)
		{
			WorldGenerator worldGenerator = UnityEngine.Object.FindAnyObjectByType<WorldGenerator>();
			Vector3 position = at ?? ((GameManager.I != null && GameManager.I.world != null) ? GameManager.I.RespawnPoint(clientId, onBed: false) : (worldGenerator.SpawnPoint + new Vector3((float)(clientId % 4) * 1.2f, 0f, 0f)));
			UnityEngine.Object.Instantiate(playerPrefab, position, Quaternion.identity).GetComponent<NetworkObject>().SpawnAsPlayerObject(clientId, destroyWithScene: true);
		}

		public Animal SpawnAnimal(byte kind, Vector3 pos)
		{
			if (animalPrefab == null)
			{
				return null;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(animalPrefab, pos, Quaternion.Euler(0f, UnityEngine.Random.value * 360f, 0f));
			Animal component = gameObject.GetComponent<Animal>();
			component.Setup(kind);
			gameObject.GetComponent<NetworkObject>().Spawn(destroyWithScene: true);
			return component;
		}

		public Vehicle SpawnVehicle(byte kind, Vector3 pos, float yaw)
		{
			if (vehiclePrefab == null)
			{
				return null;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(vehiclePrefab, pos, Quaternion.Euler(0f, yaw, 0f));
			Vehicle component = gameObject.GetComponent<Vehicle>();
			component.Setup(kind);
			gameObject.GetComponent<NetworkObject>().Spawn(destroyWithScene: true);
			return component;
		}

		public Soldier SpawnSoldier(bool hostile, int post, Vector3 pos, float yaw, bool heavy = false)
		{
			if (soldierPrefab == null)
			{
				return null;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(soldierPrefab, pos, Quaternion.Euler(0f, yaw, 0f));
			Soldier component = gameObject.GetComponent<Soldier>();
			component.Setup(hostile, post, pos, yaw, heavy);
			gameObject.GetComponent<NetworkObject>().Spawn(destroyWithScene: true);
			return component;
		}

		public Infected SpawnInfected(bool runner, Vector3 pos, bool brute = false)
		{
			pos = Zones.PushOut(pos);
			GameObject gameObject = UnityEngine.Object.Instantiate(infectedPrefab, pos, Quaternion.Euler(0f, UnityEngine.Random.value * 360f, 0f));
			Infected component = gameObject.GetComponent<Infected>();
			component.Setup(runner, brute);
			gameObject.GetComponent<NetworkObject>().Spawn(destroyWithScene: true);
			return component;
		}

		public Deployable SpawnDeployable(string kind, Vector3 pos, float yaw, string contents, ulong ownerClient)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(deployablePrefab, pos, Quaternion.Euler(0f, yaw, 0f));
			Deployable component = gameObject.GetComponent<Deployable>();
			component.Setup(kind, contents, PlayerName(ownerClient), ownerClient);
			gameObject.GetComponent<NetworkObject>().Spawn(destroyWithScene: true);
			return component;
		}

		public BuildingBlock SpawnBlock(Piece piece, int building, Vector3Int cell, byte edge, Vector3 origin, float yaw, byte tier = 0, float health = -1f)
		{
			BuildingBlock.Place(piece, origin, yaw, cell, edge, out var pos, out var rot);
			GameObject gameObject = UnityEngine.Object.Instantiate(blockPrefab, pos, rot);
			BuildingBlock component = gameObject.GetComponent<BuildingBlock>();
			component.Setup(piece, building, cell, edge, origin, yaw, tier, health);
			gameObject.GetComponent<NetworkObject>().Spawn(destroyWithScene: true);
			return component;
		}

		public static string PlayerName(ulong clientId)
		{
			return clientId switch
			{
				0uL => "l'hôte", 
				ulong.MaxValue => "", 
				_ => "survivant " + (clientId + 1), 
			};
		}

		private int ReadSeed()
		{
			if (seedField != null && int.TryParse(seedField.text, out var result) && result > 0)
			{
				return result;
			}
			return UnityEngine.Random.Range(1, 99999);
		}

		// avant que le réseau ne s'arrête : ensuite le serveur n'existe plus et rien ne serait enregistré
		private void OnEnable()
		{
			Application.wantsToQuit += AvantDeQuitter;
		}

		private void OnDisable()
		{
			Application.wantsToQuit -= AvantDeQuitter;
		}

		private bool AvantDeQuitter()
		{
			OnApplicationQuit();
			return true;
		}

		private void OnApplicationQuit()
		{
			if (manager != null && manager.IsServer)
			{
				SaveGame.Save();
			}
		}
	}
}
