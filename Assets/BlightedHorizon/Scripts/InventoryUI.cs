using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BlightedHorizon
{
	public class InventoryUI : MonoBehaviour
	{
		public enum Owner
		{
			Player = 0,
			Container = 1
		}

		private RectTransform cardsRoot;

		private TMP_Text cardsDealer;

		private TMP_Text cardsPlayer;

		private TMP_Text cardsMsg;

		private TMP_Text cardsWallet;

		private Button bDeal;

		private Button bHit;

		private Button bStand;

		private readonly List<int> deck = new List<int>();

		private readonly List<int> hand = new List<int>();

		private readonly List<int> dealer = new List<int>();

		private bool inRound;

		private const int CardBet = 10;

		private static readonly string[] Ranks = new string[13]
		{
			"As", "2", "3", "4", "5", "6", "7", "8", "9", "10",
			"Valet", "Dame", "Roi"
		};

		private static readonly string[] Suits = new string[4] { "pique", "cœur", "carreau", "trèfle" };

		private RectTransform tradeRoot;

		private TMP_Text tradeWallet;

		private TMP_Text tradeMsg;

		private readonly List<(Button b, Economy.Offer o, bool buy)> tradeButtons = new List<(Button, Economy.Offer, bool)>();

		private Canvas canvas;

		private RectTransform root;

		private RectTransform panel;

		private RectTransform beltRoot;

		private RectTransform bagRoot;

		private RectTransform craftRoot;

		private RectTransform contRoot;

		private RectTransform dragIcon;

		private RectTransform infoRoot;

		private readonly SlotView[] playerSlots = new SlotView[35];

		private readonly List<SlotView> contSlots = new List<SlotView>();

		private TMP_Text infoName;

		private TMP_Text infoDesc;

		// manette : ce que font les boutons sur la case visée
		private TMP_Text padHelp;

		private SlotView hovered;

		// le joueur a choisi lui-même la case de la barre avec L1 / R1 depuis l'ouverture du sac
		private bool handChosen;

		private TMP_Text contTitle;

		private TMP_Text queueText;

		private TMP_Text craftName;

		private TMP_Text craftDesc;

		private TMP_Text craftCost;

		private TMP_Text craftInfo;

		private TMP_Text contHint;

		private RawImage craftIcon;

		private Button craftButton;

		private Button toggleButton;

		private Button takeAllButton;

		private TMP_Text toggleLabel;

		private readonly List<HoverFx> tabButtons = new List<HoverFx>();

		private class Ligne
		{
			public Button bouton;

			public HoverFx survol;

			public RawImage icone;

			public TMP_Text texte;

			public Recipe recette;

			public PlayerInventory.Job tache;

			// ce qui est déjà affiché : rien n'est réécrit tant que rien ne change
			public int etat = -1;
		}

		private static readonly Color RowOn = new Color(0.24f, 0.2f, 0.08f, 0.94f), RowOff = new Color(0.06f, 0.08f, 0.09f, 0.78f), TabOn = new Color(0.32f, 0.27f, 0.1f, 0.94f), TabOff = new Color(1f, 1f, 1f, 0.06f);

		// lignes de recettes et tâches réutilisées : les refaire à chaque changement du sac coûtait cher et faisait perdre des appuis
		private readonly List<Ligne> recipeRows = new List<Ligne>();

		private readonly List<Ligne> queueRows = new List<Ligne>();

		private readonly List<ScrollRect> tradeScrolls = new List<ScrollRect>();

		private CanvasGroup beltGroup;

		private PlayerStats stats;

		private int vuSelected = -1, vuBelt, vuFile = -1, vuAide = -1, vuFiche, vuProtection = -1;

		private float beltT, croixT;

		private bool vuPad;

		private RectTransform recipeList;

		private RectTransform queueRow;

		private string tab = "Outils";

		public string OngletActif => tab;

		private Recipe selected;

		private IContainer container;

		private float refreshT;

		private bool dirty = true;

		private bool craftDirty = true;

		private PlayerInventory bound;

		private static readonly Vector2 TL = new Vector2(0f, 1f);

		private const float Cell = 92f;

		private const float Gap = 8f;

		private TMP_Text protectionLabel;

		private ScrollRect recipeScroll;

		private SlotView dragging;

		public bool Playing
		{
			get
			{
				if (cardsRoot != null)
				{
					return cardsRoot.gameObject.activeSelf;
				}
				return false;
			}
		}

		public bool Trading
		{
			get
			{
				if (tradeRoot != null)
				{
					return tradeRoot.gameObject.activeSelf;
				}
				return false;
			}
		}

		public static InventoryUI I { get; private set; }

		public bool IsOpen { get; private set; }

		public static bool Typing
		{
			get
			{
				EventSystem current = EventSystem.current;
				GameObject gameObject = ((current != null) ? current.currentSelectedGameObject : null);
				TMP_InputField tMP_InputField = ((gameObject != null) ? gameObject.GetComponent<TMP_InputField>() : null);
				if (tMP_InputField != null)
				{
					return tMP_InputField.isFocused;
				}
				return false;
			}
		}

		public static bool TypingOrOpen
		{
			get
			{
				if ((!(I != null) || !I.IsOpen) && !Typing && !CodePrompt.Open)
				{
					if (GraphicsOptions.I != null)
					{
						return GraphicsOptions.I.IsOpen;
					}
					return false;
				}
				return true;
			}
		}

		public int ClosedFrame { get; private set; } = -1;

		private PlayerInventory Me
		{
			get
			{
				if (!(GameManager.I != null) || !(GameManager.I.LocalPlayer != null))
				{
					return null;
				}
				return GameManager.I.LocalPlayer.Inventory;
			}
		}

		public bool Dragging => dragging != null;

		private void BuildCards()
		{
			cardsRoot = UI.Rect(panel, "Vingt-et-un", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 600f));
			cardsRoot.pivot = TL;
			cardsRoot.anchoredPosition = new Vector2(20f, 360f);
			UI.Label(cardsRoot, "Titre", "<b>VINGT-ET-UN</b>", 28f, UI.Ink, Vector2.zero, new Vector2(400f, 40f));
			cardsWallet = UI.Label(cardsRoot, "Bons", "", 22f, UI.Accent, new Vector2(400f, 0f), new Vector2(300f, 40f), TextAlignmentOptions.TopRight);
			UI.Label(cardsRoot, "Croupier (titre)", "CROUPIER", 18f, UI.Mute, new Vector2(0f, -60f), new Vector2(700f, 26f));
			cardsDealer = UI.Label(cardsRoot, "Croupier", "", 22f, UI.Ink, new Vector2(0f, -88f), new Vector2(700f, 90f));
			UI.Label(cardsRoot, "Toi (titre)", "TA MAIN", 18f, UI.Mute, new Vector2(0f, -190f), new Vector2(700f, 26f));
			cardsPlayer = UI.Label(cardsRoot, "Toi", "", 22f, UI.Ink, new Vector2(0f, -218f), new Vector2(700f, 90f));
			cardsMsg = UI.Label(cardsRoot, "Message", "", 22f, UI.Accent, new Vector2(0f, -320f), new Vector2(700f, 60f));
			bDeal = UI.Button(cardsRoot, "Distribuer", "MISER " + 10 + " BONS", new Vector2(0f, -400f), new Vector2(220f, 56f), primary: true, Deal);
			bHit = UI.Button(cardsRoot, "Tirer", "TIRER", new Vector2(240f, -400f), new Vector2(200f, 56f), primary: false, Hit);
			bStand = UI.Button(cardsRoot, "Rester", "RESTER", new Vector2(460f, -400f), new Vector2(200f, 56f), primary: false, Stand);
			UI.Label(cardsRoot, "Règles", "Le plus près de 21 sans dépasser. Figures = 10, As = 1 ou 11. Le croupier tire jusqu'à 17.\nGagné : ×2 · Vingt-et-un d'entrée : ×2,5 · Égalité : mise rendue.", 17f, UI.Mute, new Vector2(0f, -470f), new Vector2(700f, 80f));
			cardsRoot.gameObject.SetActive(value: false);
		}

		public void OpenCards()
		{
			if (cardsRoot == null)
			{
				BuildCards();
			}
			container = null;
			Open();
			craftRoot.gameObject.SetActive(value: false);
			contRoot.gameObject.SetActive(value: false);
			if (tradeRoot != null)
			{
				tradeRoot.gameObject.SetActive(value: false);
			}
			cardsRoot.gameObject.SetActive(value: true);
			if (!inRound)
			{
				cardsMsg.text = "Mise " + 10 + " bons pour commencer.";
			}
			ShowCards(reveal: false);
		}

		private void HideCards()
		{
			if (cardsRoot != null)
			{
				cardsRoot.gameObject.SetActive(value: false);
			}
		}

		private int Draw()
		{
			if (deck.Count < 10)
			{
				deck.Clear();
				for (int i = 0; i < 104; i++)
				{
					deck.Add(i % 52);
				}
			}
			int index = Random.Range(0, deck.Count);
			int result = deck[index];
			deck.RemoveAt(index);
			return result;
		}

		private static int Score(List<int> h)
		{
			int num = 0;
			int num2 = 0;
			foreach (int item in h)
			{
				int num3 = item % 13;
				num += ((num3 == 0) ? 11 : Mathf.Min(10, num3 + 1));
				if (num3 == 0)
				{
					num2++;
				}
			}
			while (num > 21 && num2-- > 0)
			{
				num -= 10;
			}
			return num;
		}

		private static string Name(int c)
		{
			return Ranks[c % 13] + " de " + Suits[c / 13];
		}

		private string Hand(List<int> h, bool hideSecond)
		{
			List<string> list = new List<string>();
			for (int i = 0; i < h.Count; i++)
			{
				list.Add((hideSecond && i == 1) ? "(carte cachée)" : Name(h[i]));
			}
			return string.Join(" · ", list);
		}

		private void ShowCards(bool reveal)
		{
			PlayerInventory me = Me;
			if (me != null)
			{
				cardsWallet.text = "<b>" + me.inv.Count("bons") + "</b> bons";
			}
			cardsDealer.text = ((dealer.Count == 0) ? "—" : (Hand(dealer, !reveal) + (reveal ? ("   <color=#B4BDB9>(" + Score(dealer) + ")</color>") : "")));
			cardsPlayer.text = ((hand.Count == 0) ? "—" : (Hand(hand, hideSecond: false) + "   <color=#B4BDB9>(" + Score(hand) + ")</color>"));
			bDeal.interactable = !inRound;
			bHit.interactable = inRound;
			bStand.interactable = inRound;
		}

		private void Deal()
		{
			PlayerInventory me = Me;
			if (me == null || inRound)
			{
				return;
			}
			if (me.inv.Count("bons") < 10)
			{
				cardsMsg.text = "Il te faut " + 10 + " bons.";
				return;
			}
			me.Remove("bons", 10);
			hand.Clear();
			dealer.Clear();
			hand.Add(Draw());
			dealer.Add(Draw());
			hand.Add(Draw());
			dealer.Add(Draw());
			inRound = true;
			cardsMsg.text = "Tirer ou rester ?";
			if (GameAudio.I != null)
			{
				GameAudio.I.Play2D("Pickup", 0.4f);
			}
			if (Score(hand) == 21)
			{
				Finish();
			}
			else
			{
				ShowCards(reveal: false);
				Viser(bHit);
			}
		}

		// le bouton qui vient de servir est éteint : le curseur de la manette va sur le suivant
		private static void Viser(Button b)
		{
			if (GameInput.UsingPad)
			{
				UI.PlacerCurseur((RectTransform)b.transform);
			}
		}

		private void Hit()
		{
			if (inRound)
			{
				hand.Add(Draw());
				if (GameAudio.I != null)
				{
					GameAudio.I.Play2D("Pickup", 0.3f);
				}
				if (Score(hand) > 21)
				{
					inRound = false;
					cardsMsg.text = "<color=#F0705C>Tu dépasses 21 : perdu.</color>";
					ShowCards(reveal: true);
					Viser(bDeal);
				}
				else
				{
					ShowCards(reveal: false);
				}
			}
		}

		private void Stand()
		{
			if (inRound)
			{
				Finish();
			}
		}

		private void Finish()
		{
			PlayerInventory me = Me;
			inRound = false;
			int num = Score(hand);
			bool flag = num == 21 && hand.Count == 2;
			while (Score(dealer) < 17)
			{
				dealer.Add(Draw());
			}
			int num2 = Score(dealer);
			int num3 = 0;
			string text;
			if (flag && (num2 != 21 || dealer.Count != 2))
			{
				num3 = 25;
				text = "Vingt-et-un d'entrée ! +" + num3 + " bons";
			}
			else if (num2 > 21 || num > num2)
			{
				num3 = 20;
				text = "Gagné ! +" + num3 + " bons";
			}
			else if (num == num2)
			{
				num3 = 10;
				text = "Égalité : mise rendue";
			}
			else
			{
				text = "<color=#F0705C>Le croupier gagne (" + num2 + ").</color>";
			}
			if (num3 > 0 && me != null)
			{
				me.Give("bons", num3);
			}
			cardsMsg.text = text;
			ShowCards(reveal: true);
			Viser(bDeal);
			if (GameAudio.I != null)
			{
				GameAudio.I.Play2D((num3 > 10) ? "Pickup" : "Empty", 0.5f);
			}
		}

		private void BuildTrade()
		{
			tradeRoot = UI.Rect(panel, "Comptoir", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 760f));
			tradeRoot.pivot = TL;
			tradeRoot.anchoredPosition = new Vector2(20f, 400f);
			UI.Label(tradeRoot, "Titre", "<b>COMPTOIR DE LA GARDE</b>", 28f, UI.Ink, Vector2.zero, new Vector2(500f, 40f));
			tradeWallet = UI.Label(tradeRoot, "Bons", "", 24f, UI.Accent, new Vector2(470f, 0f), new Vector2(290f, 40f), TextAlignmentOptions.TopRight);
			tradeMsg = UI.Label(tradeRoot, "Message", "", 18f, UI.Mute, new Vector2(0f, -36f), new Vector2(760f, 26f));
			Column("ACHETER", Economy.Sells, buy: true, 0f);
			Column("VENDRE", Economy.Buys, buy: false, 400f);
			tradeRoot.gameObject.SetActive(value: false);
		}

		private void Column(string title, Economy.Offer[] offers, bool buy, float x)
		{
			UI.Label(tradeRoot, title, "<b>" + title + "</b>", 20f, UI.Mute, new Vector2(x, -68f), new Vector2(360f, 28f));
			RectTransform rectTransform = UI.Rect(tradeRoot, title + " (vue)", TL, TL, new Vector2(x, -100f), new Vector2(360f, 640f));
			rectTransform.pivot = TL;
			rectTransform.anchoredPosition = new Vector2(x, -100f);
			rectTransform.gameObject.AddComponent<RectMask2D>();
			rectTransform.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
			RectTransform rectTransform2 = UI.Rect(rectTransform, "Liste", TL, TL, Vector2.zero, new Vector2(360f, (float)offers.Length * 62f));
			rectTransform2.pivot = TL;
			rectTransform2.anchoredPosition = Vector2.zero;
			ScrollRect scrollRect = rectTransform.gameObject.AddComponent<ScrollRect>();
			scrollRect.content = rectTransform2;
			scrollRect.viewport = rectTransform;
			scrollRect.horizontal = false;
			scrollRect.movementType = ScrollRect.MovementType.Clamped;
			scrollRect.scrollSensitivity = 40f;
			tradeScrolls.Add(scrollRect);
			for (int i = 0; i < offers.Length; i++)
			{
				Economy.Offer offer = offers[i];
				ItemDef itemDef = Items.Get(offer.id);
				if (itemDef != null)
				{
					RectTransform parent = UI.Panel(rectTransform2, itemDef.name, TL, TL, new Vector2(0f, (float)(-i) * 62f), new Vector2(360f, 56f), UI.SlotColor);
					RawImage rawImage = UI.Rect(parent, "Icône", TL, TL, new Vector2(4f, -4f), new Vector2(48f, 48f)).gameObject.AddComponent<RawImage>();
					rawImage.texture = IconFactory.Get(offer.id);
					rawImage.raycastTarget = false;
					UI.Label(parent, "Nom", itemDef.name + ((offer.n > 1) ? ("  ×" + offer.n) : ""), 18f, UI.Ink, new Vector2(60f, -6f), new Vector2(170f, 46f));
					Economy.Offer oo = offer;
					bool bb = buy;
					Button item = UI.Button(parent, "Prix", (buy ? "" : "+") + offer.price + " BONS", new Vector2(236f, -6f), new Vector2(118f, 44f), buy, () =>
					{
						TradeClick(oo, bb);
					});
					tradeButtons.Add((item, offer, buy));
				}
			}
		}

		private void TradeClick(Economy.Offer o, bool buy)
		{
			PlayerInventory me = Me;
			if (!(me == null))
			{
				tradeMsg.text = (buy ? Economy.Buy(me, o) : Economy.Sell(me, o));
				if (GameAudio.I != null)
				{
					GameAudio.I.Play2D("Pickup", 0.5f);
				}
				dirty = true;
				RefreshTrade();
			}
		}

		private void RefreshTrade()
		{
			PlayerInventory me = Me;
			if (me == null || tradeRoot == null)
			{
				return;
			}
			int num = me.inv.Count("bons");
			tradeWallet.text = "<b>" + num + "</b> bons";
			foreach (var tradeButton in tradeButtons)
			{
				Button item = tradeButton.b;
				Economy.Offer item2 = tradeButton.o;
				bool item3 = tradeButton.buy;
				item.interactable = (item3 ? (num >= item2.price) : (me.inv.Count(item2.id) >= item2.n));
			}
		}

		public void OpenTrade()
		{
			if (tradeRoot == null)
			{
				BuildTrade();
			}
			container = null;
			Open();
			craftRoot.gameObject.SetActive(value: false);
			contRoot.gameObject.SetActive(value: false);
			tradeRoot.gameObject.SetActive(value: true);
			tradeMsg.text = "Les bons se trouvent dans les caisses, sur les morts et en recyclant l'électronique.";
			RefreshTrade();
		}

		private void HideTrade()
		{
			if (tradeRoot != null)
			{
				tradeRoot.gameObject.SetActive(value: false);
			}
		}

		private void Awake()
		{
			I = this;
			Build();
		}

		private void Build()
		{
			GameObject gameObject = new GameObject("Inventaire", typeof(RectTransform));
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			canvas = gameObject.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = 20;
			CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
			// au-delà de 1,15 les deux colonnes sortiraient de l'écran
			UI.Echelle(canvasScaler, 1.15f);
			gameObject.AddComponent<GraphicRaycaster>();
			root = (RectTransform)gameObject.transform;
			float num = 592f;
			beltRoot = UI.Rect(root, "Barre rapide", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(num, 92f));
			beltRoot.pivot = new Vector2(0.5f, 0f);
			beltRoot.anchoredPosition = new Vector2(0f, 26f);
			beltGroup = beltRoot.gameObject.AddComponent<CanvasGroup>();
			for (int i = 0; i < 6; i++)
			{
				playerSlots[24 + i] = SlotView.Make(this, beltRoot, new Vector2((float)i * 100f, 0f), 92f, Owner.Player, 24 + i, (i + 1).ToString());
			}
			panel = UI.Panel(root, "Fenêtre", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.035f, 0.72f));
			panel.gameObject.AddComponent<DropZone>().ui = this;
			// le fond couvre tout l'écran : il passe derrière la barre rapide, sinon elle ne reçoit ni curseur ni clic
			panel.SetAsFirstSibling();
			RectTransform rectTransform = (bagRoot = UI.Rect(panel, "Sac", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-700f, 360f), new Vector2(num, 560f)));
			rectTransform.pivot = TL;
			rectTransform.anchoredPosition = new Vector2(-700f, 380f);
			UI.Label(rectTransform, "Titre", "<b>SAC</b>", 26f, UI.Ink, new Vector2(0f, 0f), new Vector2(num, 40f));
			for (int j = 0; j < 24; j++)
			{
				playerSlots[j] = SlotView.Make(this, rectTransform, new Vector2((float)(j % 6) * 100f, -48f - (float)(j / 6) * 100f), 92f, Owner.Player, j, null);
			}
			infoRoot = UI.Panel(rectTransform, "Fiche", TL, TL, new Vector2(0f, -454f), new Vector2(num, 130f), UI.PanelColor);
			infoName = UI.Label(infoRoot, "Nom", "", 26f, UI.Ink, new Vector2(16f, -12f), new Vector2(num - 32f, 34f));
			RectTransform rectTransform2 = UI.Rect(panel, "Équipement", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92f, 540f));
			rectTransform2.pivot = TL;
			rectTransform2.anchoredPosition = new Vector2(-90f, 380f);
			UI.Label(rectTransform2, "Titre", "<b>PORTÉ</b>", 22f, UI.Ink, new Vector2(0f, 0f), new Vector2(132f, 40f));
			for (int k = 0; k < 5; k++)
			{
				playerSlots[30 + k] = SlotView.Make(this, rectTransform2, new Vector2(0f, -48f - (float)k * 100f), 92f, Owner.Player, 30 + k, Items.WearSlots[k]);
			}
			protectionLabel = UI.Label(rectTransform2, "Protection", "", 16f, UI.Mute, new Vector2(0f, -548f), new Vector2(110f, 100f));
			infoDesc = UI.Label(infoRoot, "Texte", "", 19f, UI.Mute, new Vector2(16f, -50f), new Vector2(num - 32f, 76f));
			padHelp = UI.Label(infoRoot, "Aide manette", "", 20f, UI.Ink, new Vector2(0f, -142f), new Vector2(num, 90f));
			padHelp.lineSpacing = 8f;
			BuildCrafting();
			BuildContainer();
			queueText = UI.Label(root, "File", "", 19f, UI.Ink, new Vector2(0f, 0f), new Vector2(520f, 80f), TextAlignmentOptions.BottomRight);
			UI.Ombrer(queueText);
			RectTransform rectTransform3 = queueText.rectTransform;
			Vector2 anchorMin = (rectTransform3.anchorMax = new Vector2(1f, 0f));
			rectTransform3.anchorMin = anchorMin;
			rectTransform3.pivot = new Vector2(1f, 0f);
			rectTransform3.anchoredPosition = new Vector2(-40f, 132f);
			dragIcon = UI.Rect(root, "Objet glissé", TL, TL, Vector2.zero, new Vector2(82f, 82f));
			dragIcon.pivot = new Vector2(0.5f, 0.5f);
			dragIcon.gameObject.AddComponent<RawImage>().raycastTarget = false;
			dragIcon.gameObject.SetActive(value: false);
			panel.gameObject.SetActive(value: false);
			beltRoot.gameObject.SetActive(value: false);
		}

		private void BuildCrafting()
		{
			craftRoot = UI.Rect(panel, "Fabrication", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 760f));
			craftRoot.pivot = TL;
			craftRoot.anchoredPosition = new Vector2(20f, 380f);
			UI.Label(craftRoot, "Titre", "<b>FABRICATION</b>", 26f, UI.Ink, Vector2.zero, new Vector2(700f, 40f));
			for (int i = 0; i < Crafting.Tabs.Length; i++)
			{
				string t = Crafting.Tabs[i];
				float num = 700f / (float)Crafting.Tabs.Length;
				Button button = UI.Button(craftRoot, "Onglet " + t, t.ToUpperInvariant(), new Vector2((float)i * num, -48f), new Vector2(num - 6f, 44f), primary: false, () =>
				{
					Onglet(t);
				});
				TMP_Text componentInChildren = button.GetComponentInChildren<TMP_Text>();
				componentInChildren.enableAutoSizing = true;
				componentInChildren.fontSizeMin = 14f;
				componentInChildren.fontSizeMax = 19f;
				componentInChildren.characterSpacing = 1f;
				componentInChildren.textWrappingMode = TextWrappingModes.NoWrap;
				tabButtons.Add(button.GetComponent<HoverFx>());
			}
			RectTransform rectTransform = UI.Rect(craftRoot, "Recettes (vue)", TL, TL, new Vector2(0f, -104f), new Vector2(330f, 520f));
			rectTransform.pivot = TL;
			rectTransform.anchoredPosition = new Vector2(0f, -104f);
			rectTransform.gameObject.AddComponent<RectMask2D>();
			rectTransform.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
			recipeList = UI.Rect(rectTransform, "Recettes", TL, TL, Vector2.zero, new Vector2(330f, 520f));
			recipeList.pivot = new Vector2(0f, 1f);
			RectTransform rectTransform2 = recipeList;
			Vector2 anchorMin = (recipeList.anchorMax = new Vector2(0f, 1f));
			rectTransform2.anchorMin = anchorMin;
			recipeScroll = rectTransform.gameObject.AddComponent<ScrollRect>();
			recipeScroll.content = recipeList;
			recipeScroll.viewport = rectTransform;
			recipeScroll.horizontal = false;
			recipeScroll.vertical = true;
			recipeScroll.movementType = ScrollRect.MovementType.Clamped;
			recipeScroll.scrollSensitivity = 40f;
			RectTransform parent = UI.Panel(craftRoot, "Détail", TL, TL, new Vector2(346f, -104f), new Vector2(354f, 520f), UI.PanelColor);
			craftIcon = UI.Rect(parent, "Icône", TL, TL, new Vector2(16f, -16f), new Vector2(110f, 110f)).gameObject.AddComponent<RawImage>();
			craftIcon.raycastTarget = false;
			craftName = UI.Label(parent, "Nom", "", 26f, UI.Ink, new Vector2(140f, -18f), new Vector2(200f, 70f));
			craftInfo = UI.Label(parent, "Infos", "", 17f, UI.Mute, new Vector2(140f, -90f), new Vector2(200f, 40f));
			craftDesc = UI.Label(parent, "Texte", "", 18f, UI.Mute, new Vector2(16f, -140f), new Vector2(322f, 100f));
			craftCost = UI.Label(parent, "Coût", "", 20f, UI.Ink, new Vector2(16f, -250f), new Vector2(322f, 150f));
			craftCost.lineSpacing = 8f;
			craftButton = UI.Button(parent, "Fabriquer", "FABRIQUER", new Vector2(16f, -440f), new Vector2(322f, 60f), primary: true, () =>
			{
				Fabriquer(selected);
			});
			queueRow = UI.Rect(craftRoot, "File d'attente", TL, TL, new Vector2(0f, -636f), new Vector2(700f, 110f));
			queueRow.pivot = TL;
			queueRow.anchoredPosition = new Vector2(0f, -636f);
		}

		private void Onglet(string t)
		{
			tab = t;
			selected = null;
			craftDirty = (dirty = true);
			if (recipeScroll != null)
			{
				recipeScroll.verticalNormalizedPosition = 1f;
			}
		}

		private void Fabriquer(Recipe recette)
		{
			PlayerInventory me = Me;
			if (me == null || recette == null)
			{
				return;
			}
			selected = recette;
			craftDirty = (dirty = true);
			if (me.Craft(recette))
			{
				if (GameAudio.I != null)
				{
					GameAudio.I.Play2D("Pickup", 0.4f);
				}
				GameInput.Rumble(0.1f, 0.25f, 0.06f);
			}
		}

		private void BuildContainer()
		{
			contRoot = UI.Rect(panel, "Contenant", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 700f));
			contRoot.pivot = TL;
			contRoot.anchoredPosition = new Vector2(20f, 380f);
			contTitle = UI.Label(contRoot, "Titre", "", 26f, UI.Ink, Vector2.zero, new Vector2(700f, 40f));
			takeAllButton = UI.Button(contRoot, "Tout prendre", "TOUT PRENDRE", new Vector2(0f, -540f), new Vector2(260f, 56f), primary: true, () =>
			{
				if (container != null)
				{
					container.TakeAll();
					if (GameAudio.I != null)
					{
						GameAudio.I.Play2D("Pickup", 0.5f);
					}
				}
			});
			toggleButton = UI.Button(contRoot, "Allumer", "ALLUMER", new Vector2(280f, -540f), new Vector2(240f, 56f), primary: false, () =>
			{
				if (container is Deployable deployable)
				{
					deployable.ToggleRpc();
				}
			});
			toggleLabel = toggleButton.GetComponentInChildren<TMP_Text>();
			contHint = UI.Label(contRoot, "Aide", "", 18f, UI.Mute, new Vector2(0f, -608f), new Vector2(700f, 60f));
			contRoot.gameObject.SetActive(value: false);
		}

		public void Toggle()
		{
			if (IsOpen)
			{
				Close();
			}
			else
			{
				Open();
			}
		}

		public void Open()
		{
			if (!(Me == null))
			{
				IsOpen = true;
				panel.gameObject.SetActive(value: true);
				dirty = (craftDirty = true);
				handChosen = false;
				Hover(null);
				Cursor.lockState = CursorLockMode.None;
				Cursor.visible = true;
				if (GameAudio.I != null)
				{
					GameAudio.I.Play2D("Search", 0.25f);
				}
			}
		}

		public void Close()
		{
			if (IsOpen)
			{
				IsOpen = false;
				panel.gameObject.SetActive(value: false);
				EndDrag();
				ClosedFrame = Time.frameCount;
				container = null;
				CrateContainer.Close();
				contRoot.gameObject.SetActive(value: false);
				craftRoot.gameObject.SetActive(value: true);
				HideTrade();
				HideCards();
				PlayerController playerController = ((GameManager.I != null) ? GameManager.I.LocalPlayer : null);
				if (playerController != null && !playerController.Stats.IsDead)
				{
					Cursor.lockState = CursorLockMode.Locked;
					Cursor.visible = false;
				}
			}
		}

		public void OpenContainer(IContainer c)
		{
			container = c;
			Open();
			craftRoot.gameObject.SetActive(value: false);
			contRoot.gameObject.SetActive(value: true);
			int num = c.View.slots.Length;
			float num2 = ((num > 18) ? 84f : 92f);
			for (int i = 0; i < Mathf.Max(num, contSlots.Count); i++)
			{
				Vector2 pos = new Vector2((float)(i % 6) * (num2 + 8f), -48f - (float)(i / 6) * (num2 + 8f));
				if (i >= contSlots.Count)
				{
					contSlots.Add(SlotView.Make(this, contRoot, pos, num2, Owner.Container, i, null));
				}
				contSlots[i].Placer(pos, num2, i < num);
			}
			contTitle.text = "<b>" + c.Title.ToUpperInvariant() + "</b>";
			float num3 = -48f - (float)Mathf.CeilToInt((float)num / 6f) * (num2 + 8f) - 8f;
			((RectTransform)takeAllButton.transform).anchoredPosition = new Vector2(0f, num3);
			((RectTransform)toggleButton.transform).anchoredPosition = new Vector2(280f, num3);
			contHint.rectTransform.anchoredPosition = new Vector2(0f, num3 - 68f);
			bool active = c is Deployable deployable && (deployable.Kind == "fourneau" || deployable.Kind == "feu" || deployable.Kind == "lanterne" || deployable.Kind == "recycleur" || deployable.Kind == "excavatrice");
			toggleButton.gameObject.SetActive(active);
			AideContenant();
			dirty = true;
		}

		private void AideContenant()
		{
			if (container == null)
			{
				return;
			}
			string text = ((container is Deployable deployable2) ? deployable2.Kind : "");
			contHint.text = text switch
			{
				"collecteur_eau" => "La pluie remplit les bouteilles d'eau potable.", 
				"lanterne" => "Mets du carburant et allume : elle éclaire longtemps.", 
				"fourneau" => "Bois ou carburant, puis minerai, soufre ou minerai riche : allume, ils fondent. Le bois laisse du charbon.", 
				"feu" => "Viande crue, champignons, eau sale : allume, ça cuit et ça bout tout seul.", 
				"recycleur" => "Rangée du HAUT : objets à recycler (composants, outils, armes, vêtements). Mets en marche : les produits sortent dans la rangée du BAS.", 
				"excavatrice" => "Rangée du HAUT : carburant. Mets en marche : la roue-pelle extrait pierre, minerai et soufre dans la rangée du BAS.", 
				_ => (!container.CanPut) ? "" : (GameInput.UsingPad ? (GameInput.South + " sur un objet de ton sac pour le ranger ici.") : "Glisse tes objets ici pour les ranger."), 
			};
		}

		public void RefreshContainer(IContainer c)
		{
			if (container == c)
			{
				dirty = true;
			}
		}

		public void CloseContainerIf(IContainer c)
		{
			if (container == c)
			{
				Close();
			}
		}

		public void Move(SlotView from, SlotView to)
		{
			PlayerInventory me = Me;
			if (me == null || from == to)
			{
				return;
			}
			if (from.owner == Owner.Player && to.owner == Owner.Player)
			{
				me.Move(from.index, to.index);
				if (to.index >= 24 && to.index < 30 && GameInput.UsingPad)
				{
					me.selected = to.index - 24;
				}
			}
			else if (from.owner == Owner.Player && to.owner == Owner.Container)
			{
				if (container != null && container.CanPut)
				{
					container.Put(from.index, to.index);
				}
			}
			else if (from.owner == Owner.Container && to.owner == Owner.Player && container != null)
			{
				container.Take(from.index);
			}
			if (GameAudio.I != null)
			{
				GameAudio.I.Play2D("Pickup", 0.25f);
			}
			dirty = true;
		}

		public void QuickMove(SlotView s)
		{
			PlayerInventory me = Me;
			if (me == null)
			{
				return;
			}
			if (s.owner == Owner.Container)
			{
				if (container != null)
				{
					container.Take(s.index);
				}
				return;
			}
			ItemStack itemStack = me.inv.slots[s.index];
			if (itemStack.IsEmpty)
			{
				return;
			}
			if (container != null && container.CanPut)
			{
				container.Put(s.index, -1);
				return;
			}
			if (s.index >= 30)
			{
				Ranger(me, s.index, 0, 24);
				return;
			}
			if (itemStack.Def != null && itemStack.Def.kind == ItemKind.Wear)
			{
				me.Move(s.index, 30 + itemStack.Def.wearSlot);
				dirty = true;
				return;
			}
			bool flag = s.index >= 24;
			int num = ((!flag) ? 24 : 0);
			int num2 = (flag ? 24 : 30);
			Ranger(me, s.index, num, num2);
		}

		private void Ranger(PlayerInventory me, int de, int debut, int fin)
		{
			dirty = true;
			for (int i = debut; i < fin; i++)
			{
				if (me.inv.slots[i].IsEmpty)
				{
					me.Move(de, i);
					return;
				}
			}
			Refus((debut >= 24) ? "La barre rapide est pleine." : "Plus de place dans le sac.");
		}

		private void Refus(string pourquoi)
		{
			infoDesc.text = "<color=#F0705C>" + pourquoi + "</color>";
			if (GameAudio.I != null)
			{
				GameAudio.I.Play2D("Empty", 0.4f);
			}
		}

		/// <summary>Coupe une pile en deux : R3 à la manette, clic du milieu à la souris.</summary>
		public void Diviser(SlotView s)
		{
			PlayerInventory me = Me;
			if (me == null || s == null || Dragging)
			{
				return;
			}
			ItemStack st = StackOf(s);
			if (st.IsEmpty)
			{
				return;
			}
			if (s.owner == Owner.Container)
			{
				Refus("Prends la pile dans ton sac pour la diviser.");
				return;
			}
			if (st.amount < 2)
			{
				Refus("Il n'y en a qu'un : rien à diviser.");
				return;
			}
			bool place = false;
			for (int i = 0; i < me.inv.addLimit && !place; i++)
			{
				place = me.inv.slots[i].IsEmpty;
			}
			if (!place)
			{
				Refus("Il faut une case vide pour diviser la pile.");
				return;
			}
			me.Split(s.index, st.amount / 2);
			dirty = true;
			if (GameAudio.I != null)
			{
				GameAudio.I.Play2D("Pickup", 0.3f);
			}
		}

		private static bool Holdable(ItemDef d)
		{
			return d != null && d.kind != ItemKind.Resource && d.kind != ItemKind.Ammo && d.kind != ItemKind.Wear;
		}

		/// <summary>Un seul appui (CROIX, ou double clic à la souris) : l'objet va dans la main.</summary>
		public void Use(SlotView s)
		{
			PlayerInventory me = Me;
			if (me == null)
			{
				return;
			}
			ItemStack st = StackOf(s);
			bool belt = s.owner == Owner.Player && s.index >= 24 && s.index < 30;
			// un coffre est ouvert : l'appui fait passer l'objet d'un côté à l'autre
			if (s.owner == Owner.Container || (container != null && container.CanPut))
			{
				if (!st.IsEmpty)
				{
					QuickMove(s);
				}
				return;
			}
			if (belt)
			{
				me.selected = s.index - 24;
				handChosen = true;
			}
			else if (st.IsEmpty)
			{
				return;
			}
			else if (s.index >= 30 || (st.Def != null && st.Def.kind == ItemKind.Wear))
			{
				QuickMove(s);
			}
			else if (!Holdable(st.Def))
			{
				Refus("Cet objet ne se tient pas en main.");
				return;
			}
			else
			{
				int to = me.selected;
				if (!handChosen && !me.inv.slots[24 + to].IsEmpty)
				{
					for (int i = 0; i < 6; i++)
					{
						if (me.inv.slots[24 + i].IsEmpty)
						{
							to = i;
							break;
						}
					}
				}
				me.Move(s.index, 24 + to);
				me.selected = to;
			}
			if (GameAudio.I != null)
			{
				GameAudio.I.Play2D("Pickup", 0.3f);
			}
			GameInput.Rumble(0.1f, 0.25f, 0.06f);
			dirty = true;
		}

		/// <summary>Case où poser le curseur de la manette à l'ouverture : le premier objet qui se tient en main.</summary>
		public bool PadStart(out Vector2 screen)
		{
			screen = Vector2.zero;
			PlayerInventory me = Me;
			if (!IsOpen || me == null)
			{
				return false;
			}
			if (Playing || Trading)
			{
				Button b = (inRound ? bHit : bDeal);
				if (Trading)
				{
					b = tradeButtons[0].b;
					foreach (var t in tradeButtons)
					{
						if (t.b.interactable)
						{
							b = t.b;
							break;
						}
					}
				}
				screen = UI.Centre((RectTransform)b.transform);
				return true;
			}
			SlotView best = playerSlots[0];
			if (container != null)
			{
				for (int i = contSlots.Count - 1; i >= 0; i--)
				{
					if (i < container.View.slots.Length && !container.View.slots[i].IsEmpty)
					{
						best = contSlots[i];
					}
				}
			}
			else
			{
				for (int j = 0; j < 24; j++)
				{
					if (Holdable(me.inv.slots[j].Def))
					{
						best = playerSlots[j];
						break;
					}
				}
			}
			screen = UI.Centre((RectTransform)best.transform);
			return true;
		}

		private Ligne Visee(List<Ligne> lignes)
		{
			foreach (Ligne l in lignes)
			{
				if (l.bouton.gameObject.activeInHierarchy && l.survol.Pointed)
				{
					return l;
				}
			}
			return null;
		}

		private void PadHelp()
		{
			bool pad = GameInput.UsingPad && IsOpen;
			ItemStack st = (pad && hovered != null) ? StackOf(hovered) : default;
			bool fabrique = pad && craftRoot.gameObject.activeSelf;
			bool recette = fabrique && Visee(recipeRows) != null;
			bool tache = fabrique && !recette && Visee(queueRows) != null;
			// l'aide ne se réécrit que si la case visée, son contenu ou le bouton visé a changé
			int cle = 0;
			if (pad)
			{
				cle = (((hovered != null) ? (hovered.index + 1 + ((hovered.owner == Owner.Container) ? 100 : 0)) : 0) * 65536) ^ ((st.IsEmpty ? 0 : st.id.GetHashCode()) * 31) ^ ((st.amount > 1) ? 64 : 0) ^ (recette ? 128 : 0) ^ (tache ? 256 : 0) ^ (fabrique ? 512 : 0) ^ ((container != null) ? 1024 : 0) ^ (Dragging ? 2048 : 0) ^ (Playing ? 4096 : 0) ^ (Trading ? 8192 : 0);
			}
			if (cle == vuAide)
			{
				return;
			}
			vuAide = cle;
			if (!pad)
			{
				padHelp.text = "";
				return;
			}
			string K(string b, string t) => UI.Touche(b) + "\u00a0" + t.Replace(' ', '\u00a0') + "    ";
			string text = "";
			if (Dragging)
			{
				text = K("CROIX DIRECTIONNELLE", "Choisir la case") + "\nRelâche " + UI.Touche(GameInput.South) + " pour poser";
				padHelp.text = text;
				return;
			}
			if (hovered != null && !st.IsEmpty)
			{
				bool belt = hovered.owner == Owner.Player && hovered.index >= 24 && hovered.index < 30, worn = hovered.owner == Owner.Player && hovered.index >= 30;
				if (hovered.owner == Owner.Container)
				{
					text = K(GameInput.South, "Prendre");
				}
				else if (container != null && container.CanPut)
				{
					text = K(GameInput.South, "Déposer");
				}
				else if (worn)
				{
					text = K(GameInput.South, "Enlever");
				}
				else if (st.Def != null && st.Def.kind == ItemKind.Wear)
				{
					text = K(GameInput.South, "Porter");
				}
				else
				{
					text = (Holdable(st.Def) ? K(GameInput.South, "Prendre en main") : "") + K(GameInput.West, belt ? "Ranger dans le sac" : "Mettre dans la barre");
				}
				if (hovered.owner == Owner.Player)
				{
					text += ((st.amount > 1) ? K("R3", "Diviser") : "") + K(GameInput.North, "Jeter");
				}
				text += K(GameInput.South + " maintenu", "Déplacer");
			}
			else if (recette)
			{
				text = K(GameInput.South, "Voir la recette") + K(GameInput.West, "Fabriquer");
			}
			else if (tache)
			{
				text = K(GameInput.South, "Annuler cette fabrication");
			}
			else if (Playing || Trading)
			{
				text = K(GameInput.South, "Choisir");
			}
			padHelp.text = text + ((text.Length > 0) ? "\n" : "") + (Trading ? "" : K(GameInput.LB + " / " + GameInput.RB, "Objet en main")) + (fabrique ? K(GameInput.LT + " / " + GameInput.RT, "Onglet") : "") + K(GameInput.East, "Fermer");
		}

		public void Drop(SlotView s)
		{
			PlayerInventory me = Me;
			if (me == null || s.owner != Owner.Player)
			{
				return;
			}
			ItemStack itemStack = me.inv.slots[s.index];
			if (!itemStack.IsEmpty)
			{
				me.Drop(s.index);
				if (GameHud.I != null)
				{
					GameHud.I.Toast("Jeté : " + (itemStack.Def?.name ?? "Objet inconnu") + ((itemStack.amount > 1) ? (" ×" + itemStack.amount) : ""), 1.4f);
				}
			}
		}

		public ItemStack StackOf(SlotView s)
		{
			if (s.owner == Owner.Player)
			{
				PlayerInventory me = Me;
				if (!(me != null))
				{
					return default;
				}
				return me.inv.slots[s.index];
			}
			if (container == null || s.index >= container.View.slots.Length)
			{
				return default;
			}
			return container.View.slots[s.index];
		}

		public void BeginDrag(SlotView s)
		{
			ItemStack itemStack = StackOf(s);
			if (!itemStack.IsEmpty)
			{
				dragging = s;
				dragIcon.gameObject.SetActive(value: true);
				dragIcon.GetComponent<RawImage>().texture = IconFactory.Get(itemStack.id);
			}
		}

		public void DragTo(Vector2 screen)
		{
			if (!(dragging == null))
			{
				RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var localPoint);
				RectTransform rectTransform = dragIcon;
				Vector2 anchorMin = (dragIcon.anchorMax = new Vector2(0.5f, 0.5f));
				rectTransform.anchorMin = anchorMin;
				dragIcon.anchoredPosition = localPoint;
			}
		}

		public void DropOn(SlotView target)
		{
			SlotView from = dragging;
			if (from != null && target != null)
			{
				Move(from, target);
			}
			EndDrag();
			// le stick a bougé un peu pendant l'appui : c'était un simple appui, pas un déplacement
			if (from != null && from == target && GameInput.UsingPad)
			{
				Use(target);
			}
		}

		public void DropOutside(Vector2 screen)
		{
			bool flag = RectTransformUtility.RectangleContainsScreenPoint(bagRoot, screen) || RectTransformUtility.RectangleContainsScreenPoint(beltRoot, screen) || (craftRoot.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(craftRoot, screen)) || (contRoot.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(contRoot, screen));
			if (dragging != null && !flag)
			{
				Drop(dragging);
			}
			EndDrag();
		}

		public void EndDrag()
		{
			dragging = null;
			if (dragIcon != null)
			{
				dragIcon.gameObject.SetActive(value: false);
			}
		}

		public void Unhover(SlotView s)
		{
			if (hovered == s)
			{
				hovered = null;
			}
		}

		public void Hover(SlotView s)
		{
			hovered = s;
			ItemStack itemStack = ((s != null) ? StackOf(s) : default(ItemStack));
			vuFiche = CleFiche(itemStack);
			if (itemStack.IsEmpty)
			{
				infoName.text = "<color=#B4BDB9>" + ((s != null) ? "Case vide" : "Choisis un objet") + "</color>";
				infoDesc.text = GameInput.UsingPad ? "Croix directionnelle : passer d'une case à l'autre." : "Double clic : prendre en main · clic droit : déplacer vite · clic du milieu : diviser la pile. Glisse un objet hors de la fenêtre pour le jeter.";
				return;
			}
			ItemDef def = itemStack.Def;
			if (def == null)
			{
				infoName.text = "<b>Objet inconnu</b>";
				infoDesc.text = "Cet objet vient d'une autre version du jeu. Il est gardé tel quel.";
				return;
			}
			infoName.text = "<b>" + def.name + "</b>" + ((itemStack.amount > 1) ? ("  <color=#B4BDB9>×" + itemStack.amount + "</color>") : "");
			float etat = Items.Etat(itemStack);
			string text = ((etat >= 0f) ? ("\n<color=#E4E8E4>État " + Mathf.RoundToInt(etat * 100f) + " %</color>") : "");
			if (def.damage > 0f)
			{
				text = text + ((text.Length > 0) ? "  " : "\n") + "<color=#E4E8E4>Dégâts " + def.damage + "</color>";
			}
			infoDesc.text = UI.Fr(def.desc + text);
		}

		private static int CleFiche(ItemStack st)
		{
			if (st.IsEmpty)
			{
				return 0;
			}
			return (st.id.GetHashCode() * 397 ^ st.amount) * 101 + Mathf.RoundToInt(Items.Etat(st) * 100f);
		}

		private void Update()
		{
			GameManager i = GameManager.I;
			PlayerInventory me = Me;
			bool flag = i != null && i.Ready && me != null;
			if (flag && (stats == null || bound != me))
			{
				stats = me.GetComponent<PlayerStats>();
			}
			beltRoot.gameObject.SetActive(flag && !stats.IsDead);
			if (!flag)
			{
				if (IsOpen)
				{
					Close();
				}
				queueText.text = "";
				vuFile = -1;
				return;
			}
			if (bound != me)
			{
				if (bound != null)
				{
					bound.inv.Changed -= MarkDirty;
				}
				bound = me;
				me.inv.Changed += MarkDirty;
				dirty = true;
			}
			if (!Typing)
			{
				if ((GameInput.Down(Act.Inventory) || GameInput.Down(Act.Craft)) && !stats.IsDead && (GameHud.I == null || !GameHud.I.MapOpen))
				{
					Toggle();
				}
				else if (IsOpen && GameInput.Down(Act.Back))
				{
					Close();
				}
			}
			if (IsOpen && !Typing && !Trading && GameInput.UsingPad && GameInput.Pad != null)
			{
				int step = (GameInput.Pad.rightShoulder.wasPressedThisFrame ? 1 : 0) - (GameInput.Pad.leftShoulder.wasPressedThisFrame ? 1 : 0);
				if (step != 0)
				{
					me.selected = (me.selected + step + 6) % 6;
					handChosen = true;
					dirty = true;
				}
				if (GameInput.Pad.buttonWest.wasPressedThisFrame && hovered != null && !Dragging)
				{
					QuickMove(hovered);
					dirty = true;
				}
				if (GameInput.Pad.buttonNorth.wasPressedThisFrame && hovered != null && !Dragging)
				{
					Drop(hovered);
					dirty = true;
				}
				if (GameInput.Pad.rightStickButton.wasPressedThisFrame && hovered != null)
				{
					Diviser(hovered);
				}
				if (craftRoot.gameObject.activeSelf && !Dragging)
				{
					int page = (GameInput.Pad.rightTrigger.wasPressedThisFrame ? 1 : 0) - (GameInput.Pad.leftTrigger.wasPressedThisFrame ? 1 : 0);
					if (page != 0)
					{
						int n = Crafting.Tabs.Length;
						Onglet(Crafting.Tabs[(System.Array.IndexOf(Crafting.Tabs, tab) + page + n) % n]);
					}
					if (hovered == null && GameInput.Pad.buttonWest.wasPressedThisFrame)
					{
						Ligne l = Visee(recipeRows);
						if (l != null)
						{
							Fabriquer(l.recette);
						}
					}
				}
			}
			if (IsOpen)
			{
				SuivreCroix();
			}
			if (vuPad != GameInput.UsingPad)
			{
				vuPad = GameInput.UsingPad;
				vuAide = -1;
				for (int k = 24; k < 30; k++)
				{
					playerSlots[k].MontrerTouche(!vuPad);
				}
				AideContenant();
				Hover(hovered);
			}
			PadHelp();
			Barre(me);
			if (container != null && (!container.Valid || Vector3.Distance(container.Position, me.transform.position) > 4.5f))
			{
				Close();
			}
			refreshT -= Time.deltaTime;
			if (refreshT <= 0f)
			{
				refreshT = 0.25f;
				dirty = true;
			}
			if (dirty)
			{
				dirty = false;
				Refresh(me);
			}
			int attente = me.queue.Count;
			int cle = (attente == 0 || IsOpen) ? 0 : ((((me.queue[0].recipe.result.GetHashCode() * 31) ^ Mathf.CeilToInt(me.queue[0].left)) * 31 ^ attente) * 2 + (loinEtabli ? 1 : 0));
			if (cle != vuFile)
			{
				vuFile = cle;
				if (cle == 0)
				{
					queueText.text = "";
				}
				else
				{
					PlayerInventory.Job job = me.queue[0];
					queueText.text = "<color=#B4BDB9>Fabrication :</color> " + Items.Get(job.recipe.result).name + "  " + (loinEtabli ? ("<color=#F0705C>reviens près de l'établi" + ((job.recipe.tier > 1) ? (" (niveau " + job.recipe.tier + ")") : "") + "</color>") : (Mathf.CeilToInt(job.left) + " s")) + ((attente > 1) ? ("  <color=#B4BDB9>+" + (attente - 1) + "</color>") : "");
				}
			}
		}

		private bool loinEtabli;

		// barre rapide : petite et discrète en jeu, en taille réelle quand le sac est ouvert
		private void Barre(PlayerInventory me)
		{
			if (me.selected != vuSelected)
			{
				vuSelected = me.selected;
				beltT = Time.time;
				dirty = true;
			}
			float taille = (IsOpen ? 1f : 0.68f);
			if (beltRoot.localScale.x != taille)
			{
				beltRoot.localScale = Vector3.one * taille;
			}
			float cible = ((IsOpen || Time.time - beltT < 3f) ? 1f : 0.45f);
			if (beltGroup.alpha != cible)
			{
				beltGroup.alpha = (IsOpen ? 1f : Mathf.MoveTowards(beltGroup.alpha, cible, Time.unscaledDeltaTime * ((cible > 0.9f) ? 6f : 1.5f)));
			}
		}

		// croix directionnelle dans une liste plus longue que sa fenêtre : la liste avance avec le curseur au lieu de le laisser sortir
		private void SuivreCroix()
		{
			Gamepad pad = GameInput.Pad;
			if (pad == null || !GameInput.UsingPad)
			{
				return;
			}
			if (pad.dpad.ReadValue().sqrMagnitude > 0.25f)
			{
				croixT = Time.unscaledTime + 0.5f;
			}
			else if (pad.leftStick.ReadValue().sqrMagnitude > 0.06f || pad.rightStick.ReadValue().sqrMagnitude > 0.06f)
			{
				croixT = 0f;
			}
			if (Time.unscaledTime > croixT || !UI.LireCurseur(out Vector2 p))
			{
				return;
			}
			if (Trading)
			{
				foreach (ScrollRect t in tradeScrolls)
				{
					Avancer(t, p);
				}
			}
			else if (craftRoot.gameObject.activeInHierarchy)
			{
				Avancer(recipeScroll, p);
			}
		}

		private static void Avancer(ScrollRect liste, Vector2 p)
		{
			RectTransform vue = liste.viewport;
			if (!RectTransformUtility.RectangleContainsScreenPoint(vue, p) || !RectTransformUtility.ScreenPointToLocalPointInRectangle(vue, p, null, out Vector2 l))
			{
				return;
			}
			const float bord = 100f;
			float y = liste.content.anchoredPosition.y, reste = Mathf.Max(0f, liste.content.rect.height - vue.rect.height);
			float bas = bord - (l.y - vue.rect.yMin), haut = bord - (vue.rect.yMax - l.y);
			float pas = ((bas > 0f) ? Mathf.Min(bas, reste - y) : ((haut > 0f) ? (0f - Mathf.Min(haut, y)) : 0f));
			if (Mathf.Abs(pas) < 0.5f)
			{
				return;
			}
			pas = Mathf.Clamp(pas, -1400f * Time.unscaledDeltaTime, 1400f * Time.unscaledDeltaTime);
			liste.velocity = Vector2.zero;
			liste.content.anchoredPosition = new Vector2(liste.content.anchoredPosition.x, y + pas);
			UI.PlacerCurseur(p + new Vector2(0f, pas * vue.lossyScale.y));
		}

		private void MarkDirty()
		{
			dirty = (craftDirty = true);
		}

		private void Refresh(PlayerInventory me)
		{
			int contenu = 17;
			for (int i = 0; i < playerSlots.Length; i++)
			{
				ItemStack st = me.inv.slots[i];
				playerSlots[i].Show(st, i == 24 + me.selected);
				if (i >= 24 && i < 30)
				{
					contenu = contenu * 31 + (st.IsEmpty ? 0 : (st.id.GetHashCode() ^ st.amount));
				}
			}
			if (contenu != vuBelt)
			{
				vuBelt = contenu;
				beltT = Time.time;
			}
			loinEtabli = me.queue.Count > 0 && me.queue[0].recipe.tier > 0 && !me.NearBench(me.queue[0].recipe.tier);
			if (!IsOpen)
			{
				return;
			}
			if (hovered != null && CleFiche(StackOf(hovered)) != vuFiche)
			{
				Hover(hovered);
			}
			int protection = Mathf.RoundToInt(me.Armor * 100f) + 101 * (Mathf.RoundToInt(me.BiteProtect * 100f) + 101 * (Mathf.RoundToInt(me.Warmth * 100f) + 401 * Mathf.RoundToInt(me.Toxic * 100f)));
			if (protection != vuProtection)
			{
				vuProtection = protection;
				protectionLabel.text = "Armure " + Mathf.RoundToInt(me.Armor * 100f) + " %\nMorsure " + Mathf.RoundToInt(me.BiteProtect * 100f) + " %\nFroid " + Mathf.RoundToInt(me.Warmth * 100f) + " %" + ((me.Toxic > 0.05f) ? ("\nFiltre " + Mathf.RoundToInt(me.Toxic * 100f) + " %") : "");
			}
			if (container != null)
			{
				for (int j = 0; j < contSlots.Count && j < container.View.slots.Length; j++)
				{
					contSlots[j].Show(container.View.slots[j], selected: false);
				}
			}
			if (container is Deployable deployable && (deployable.Kind == "fourneau" || deployable.Kind == "feu" || deployable.Kind == "lanterne" || deployable.Kind == "recycleur" || deployable.Kind == "excavatrice"))
			{
				TMP_Text tMP_Text = toggleLabel;
				string text;
				if (deployable.Kind == "excavatrice")
				{
					text = (deployable.active.Value ? "ARRÊTER" : "DÉMARRER");
				}
				else if (deployable.Kind == "recycleur")
				{
					text = (deployable.active.Value ? "ARRÊTER" : "RECYCLER");
				}
				else
				{
					text = (deployable.active.Value ? "ÉTEINDRE" : "ALLUMER");
				}
				tMP_Text.text = "<b>" + text + "</b>";
			}
			if (Trading)
			{
				RefreshTrade();
			}
			if (!IsOpen || container != null)
			{
				return;
			}
			if (craftDirty)
			{
				craftDirty = false;
				RefreshCrafting(me);
				return;
			}
			RefreshQueue(me);
		}

		private void RefreshCrafting(PlayerInventory me)
		{
			for (int k = 0; k < tabButtons.Count; k++)
			{
				tabButtons[k].SetBase((Crafting.Tabs[k] == tab) ? TabOn : TabOff);
			}
			int num = 0;
			foreach (Recipe recette in Crafting.All)
			{
				if (recette.tab != tab)
				{
					continue;
				}
				if (selected == null)
				{
					selected = recette;
				}
				if (num >= recipeRows.Count)
				{
					recipeRows.Add(NouvelleRecette(num));
				}
				Ligne l = recipeRows[num++];
				bool possible = me.CanCraft(recette);
				int etat = ((recette == selected) ? 1 : 0) | (possible ? 2 : 0);
				if (l.recette == recette && l.etat == etat)
				{
					continue;
				}
				bool autre = l.recette != recette;
				l.recette = recette;
				l.etat = etat;
				ItemDef itemDef = Items.Get(recette.result);
				if (autre)
				{
					l.bouton.name = "Recette " + itemDef.name;
					l.icone.texture = IconFactory.Get(recette.result);
				}
				l.bouton.gameObject.SetActive(value: true);
				l.survol.SetBase((recette == selected) ? RowOn : RowOff);
				l.icone.color = (possible ? Color.white : new Color(1f, 1f, 1f, 0.45f));
				l.texte.text = (possible ? "<color=#E4E8E4>" : "<color=#98A29E>") + itemDef.name + ((recette.amount > 1) ? (" ×" + recette.amount) : "") + "</color>" + ((recette.tier > 0) ? ("  <size=75%><color=#E8B923>ÉTABLI " + recette.tier + "</color></size>") : "");
			}
			for (int k = num; k < recipeRows.Count; k++)
			{
				if (recipeRows[k].recette != null)
				{
					recipeRows[k].recette = null;
					recipeRows[k].bouton.gameObject.SetActive(value: false);
				}
			}
			recipeList.sizeDelta = new Vector2(330f, Mathf.Max(520f, (float)num * 66f));
			if (selected != null)
			{
				ItemDef itemDef2 = Items.Get(selected.result);
				craftIcon.texture = IconFactory.Get(selected.result);
				craftName.text = "<b>" + itemDef2.name + "</b>" + ((selected.amount > 1) ? (" ×" + selected.amount) : "");
				craftInfo.text = Mathf.RoundToInt(selected.time) + " s" + ((selected.tier > 0) ? ("  ·  <color=#E8B923>" + ((selected.tier == 1) ? "établi" : ((selected.tier == 2) ? "atelier (niv. 2)" : "atelier avancé (niv. 3)")) + "</color>") : "");
				if (itemDef2.kind == ItemKind.Wear)
				{
					craftDesc.text = itemDef2.desc + "\n<color=#B4BDB9>" + Items.WearSlots[itemDef2.wearSlot] + " · armure " + Mathf.RoundToInt(itemDef2.armor * 100f) + " % · morsure " + Mathf.RoundToInt(itemDef2.biteProtect * 100f) + " % · chaleur " + Mathf.RoundToInt(itemDef2.warmth * 100f) + " %" + ((itemDef2.toxic > 0f) ? (" · filtre " + Mathf.RoundToInt(itemDef2.toxic * 100f) + " %") : "") + "</color>";
				}
				if (itemDef2.kind != ItemKind.Wear)
				{
					craftDesc.text = UI.Fr(itemDef2.desc);
				}
				StringBuilder stringBuilder = new StringBuilder();
				(string, int)[] cost = selected.cost;
				for (int num2 = 0; num2 < cost.Length; num2++)
				{
					(string, int) tuple = cost[num2];
					int num3 = me.inv.Count(tuple.Item1);
					stringBuilder.Append((num3 >= tuple.Item2) ? "<color=#E4E8E4>" : "<color=#F0705C>").Append(Items.Get(tuple.Item1).name).Append("  ")
						.Append(tuple.Item2)
						.Append("</color>  <color=#B4BDB9>(")
						.Append(num3)
						.Append(")</color>\n");
				}
				craftCost.text = stringBuilder.ToString();
				craftButton.interactable = me.CanCraft(selected);
			}
			RefreshQueue(me);
		}

		private Ligne NouvelleRecette(int rang)
		{
			Ligne l = new Ligne();
			l.bouton = UI.Button(recipeList, "Recette", "", new Vector2(0f, -rang * 66), new Vector2(330f, 60f), primary: false, () =>
			{
				selected = l.recette;
				craftDirty = (dirty = true);
			});
			l.survol = l.bouton.GetComponent<HoverFx>();
			l.icone = UI.Rect(l.bouton.transform, "Icône", TL, TL, new Vector2(6f, -4f), new Vector2(52f, 52f)).gameObject.AddComponent<RawImage>();
			l.icone.raycastTarget = false;
			l.texte = l.bouton.GetComponentInChildren<TMP_Text>();
			l.texte.alignment = TextAlignmentOptions.MidlineLeft;
			l.texte.rectTransform.anchoredPosition = new Vector2(70f, 0f);
			l.texte.rectTransform.sizeDelta = new Vector2(250f, 60f);
			l.texte.fontSize = 21f;
			l.texte.characterSpacing = 1f;
			return l;
		}

		private void RefreshQueue(PlayerInventory me)
		{
			int n = Mathf.Min(me.queue.Count, 7);
			for (int k = 0; k < Mathf.Max(n, queueRows.Count); k++)
			{
				if (k >= queueRows.Count)
				{
					Ligne q = new Ligne();
					q.bouton = UI.Button(queueRow, "Tâche", "", new Vector2(k * 96, 0f), new Vector2(88f, 88f), primary: false, () =>
					{
						// la file avance toute seule : on annule la tâche affichée, pas celle qui a pris sa place
						PlayerInventory moi = Me;
						int rang = ((moi != null) ? moi.queue.IndexOf(q.tache) : (-1));
						if (rang >= 0)
						{
							moi.CancelJob(rang);
						}
						craftDirty = (dirty = true);
					});
					q.survol = q.bouton.GetComponent<HoverFx>();
					q.icone = UI.Rect(q.bouton.transform, "Icône", TL, TL, new Vector2(10f, -4f), new Vector2(66f, 66f)).gameObject.AddComponent<RawImage>();
					q.icone.raycastTarget = false;
					q.texte = q.bouton.GetComponentInChildren<TMP_Text>();
					q.texte.alignment = TextAlignmentOptions.Bottom;
					q.texte.fontSize = 18f;
					q.texte.characterSpacing = 1f;
					queueRows.Add(q);
				}
				Ligne l = queueRows[k];
				PlayerInventory.Job job = ((k < n) ? me.queue[k] : null);
				if (l.tache != job)
				{
					l.tache = job;
					l.etat = -1;
					if (job != null)
					{
						l.icone.texture = IconFactory.Get(job.recipe.result);
					}
				}
				l.bouton.gameObject.SetActive(job != null);
				int reste = ((k == 0 && job != null) ? Mathf.CeilToInt(job.left) : 0);
				if (reste != l.etat)
				{
					l.etat = reste;
					l.texte.text = ((reste > 0) ? (reste + " s") : "");
				}
			}
		}
	}
}
