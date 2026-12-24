using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BlightedHorizon
{
	public class GameHud : MonoBehaviour
	{
		private class Bar
		{
			public RectTransform root;

			public RectTransform fill;

			public Image fillImg;

			public TMP_Text label;

			public TMP_Text value;

			public float shown = -1f;
		}

		private class FeedRow
		{
			public RectTransform rt;

			public RawImage icon;

			public TMP_Text text;

			public CanvasGroup group;

			public string id;

			public int amount;

			public float t = -99f;
		}

		private Canvas canvas;

		private TMP_Text dayText;

		private TMP_Text clockText;

		private TMP_Text placeText;

		private TMP_Text hordeText;

		private TMP_Text statsText;

		private TMP_Text weaponName;

		private TMP_Text ammoBig;

		private TMP_Text ammoSmall;

		private TMP_Text promptText;

		private TMP_Text toastText;

		private TMP_Text toastSub;

		private TMP_Text deathTitle;

		private TMP_Text deathBody;

		private TMP_Text deathCause;

		private TMP_Text helpText;

		private TMP_Text hintText;

		private float hintT;

		private bool helpChecked;

		private TMP_Text progressText;

		private TMP_Text chipsText;

		private TMP_Text placeKicker;

		private TMP_Text placeName;

		private TMP_Text placeSub;

		private TMP_Text headingText;

		private TMP_Text noiseLabel;

		private TMP_Text[] deathStats;

		private RectTransform cross;

		private RectTransform mapPlayer;

		private RectTransform progressFill;

		private RectTransform progressRoot;

		private RectTransform compassStrip;

		private RectTransform baseMarker;

		private RectTransform noiseFill;

		private RectTransform condRoot;

		private RectTransform condFill;

		private RectTransform hit;

		private RectTransform[] crossLines;

		private TMP_Text[] compassMarks;

		private float[] compassAngles;

		private Image flash;

		private Image virus;

		private Image dark;

		private Image muzzle;

		private Image promptBg;

		private Image toastAccent;

		private Image condFillImg;

		private Image hitImg;

		private CanvasGroup toastGroup;

		private CanvasGroup placeGroup;

		private CanvasGroup clockGroup;

		private CanvasGroup noiseGroup;

		private CanvasGroup hitGroup;

		private CanvasGroup crossGroup;

		private int kHead = int.MinValue;

		private int kBase = int.MinValue;

		private int kNoise = int.MinValue;

		private int kDay = int.MinValue;

		private int kClock = int.MinValue;

		private int kPlace = int.MinValue;

		private int kHorde = int.MinValue;

		private int kStats = int.MinValue;

		private int kChips = int.MinValue;

		private int kWeapon = int.MinValue;

		private int kProg = int.MinValue;

		private TMP_Text perfText;

		private int perfN;

		private float perfSum;

		private float perfWorst;

		private float perfT;

		private readonly FrameTiming[] timings = new FrameTiming[1];

		private string lastPrompt;

		private readonly StringBuilder chips = new StringBuilder(256);

		private static readonly Dictionary<string, string> upper = new Dictionary<string, string>();

		private GameObject mapRoot;

		private GameObject deathRoot;

		private GameObject helpRoot;

		private GameObject hudRoot;

		private GameObject bedButton;

		private RectTransform coastButton;

		private RawImage mapImage;

		private Bar health;

		private Bar hunger;

		private Bar thirst;

		private Bar stamina;

		private Bar infection;

		private readonly FeedRow[] feed = new FeedRow[6];

		private float toastT;

		private float flashA;

		private float muzzleA;

		private float helpT = 9f;

		private float placeT = -99f;

		private float hitT;

		private float deathT;

		private bool mapBuilt;

		private bool deathShown;

		private bool hitKill;

		private string deathReason;

		private Sprite vignette;

		private static readonly Vector2 C5 = new Vector2(0.5f, 0.5f);

		private readonly List<TMP_Text> eventMarks = new List<TMP_Text>();

		private RectTransform dmgDir;

		private Image dmgImg;

		private Vector3 dmgFrom;

		private float dmgT;

		private bool helpForPad;

		public static GameHud I { get; private set; }

		public bool MapOpen { get; private set; }

		private static Color Ink => UI.Ink;

		private static Color Mute => UI.Mute;

		private static Color Panel
		{
			get
			{
				Color result = Palette.Hex("080B0D");
				result.a = 0.62f;
				return result;
			}
		}

		private static string Upper(string s)
		{
			if (s == null)
			{
				return "";
			}
			if (!upper.TryGetValue(s, out var value))
			{
				value = s.ToUpperInvariant();
				upper[s] = value;
			}
			return value;
		}

		private void Awake()
		{
			I = this;
			Build();
		}

		private RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
		{
			RectTransform rectTransform = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
			rectTransform.SetParent(parent, worldPositionStays: false);
			rectTransform.anchorMin = aMin;
			rectTransform.anchorMax = aMax;
			rectTransform.pivot = pivot;
			rectTransform.anchoredPosition = pos;
			rectTransform.sizeDelta = size;
			return rectTransform;
		}

		private Image Box(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color, Sprite sprite = null)
		{
			Image image = Rect(name, parent, aMin, aMax, pivot, pos, size).gameObject.AddComponent<Image>();
			image.color = color;
			image.raycastTarget = false;
			image.sprite = sprite;
			return image;
		}

		private TMP_Text Text(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align, bool display = false)
		{
			TextMeshProUGUI textMeshProUGUI = Rect(name, parent, aMin, aMax, pivot, pos, size).gameObject.AddComponent<TextMeshProUGUI>();
			textMeshProUGUI.fontSize = fontSize;
			textMeshProUGUI.color = color;
			textMeshProUGUI.alignment = align;
			textMeshProUGUI.raycastTarget = false;
			textMeshProUGUI.richText = true;
			textMeshProUGUI.textWrappingMode = TextWrappingModes.Normal;
			UI.Style(textMeshProUGUI, display);
			textMeshProUGUI.outlineWidth = 0.12f;
			textMeshProUGUI.outlineColor = new Color32(0, 0, 0, 160);
			return textMeshProUGUI;
		}

		private Bar MakeBar(Transform parent, string label, float y, float height, Color color, bool big)
		{
			Bar bar = new Bar();
			bar.root = Rect("Jauge " + label, parent, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, y), new Vector2(380f, height + 22f));
			bar.label = Text("Nom", bar.root, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(0f, height + 2f), new Vector2(200f, 22f), 17f, Mute, TextAlignmentOptions.BottomLeft, display: true);
			bar.label.text = label;
			bar.label.characterSpacing = 3f;
			bar.value = Text("Valeur", bar.root, Vector2.zero, Vector2.zero, new Vector2(1f, 0f), new Vector2(380f, height - 2f), new Vector2(120f, big ? 40 : 26), big ? 34 : 20, Ink, TextAlignmentOptions.BottomRight, display: true);
			RectTransform rectTransform = Box("Fond", bar.root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(big ? 300 : 320, height), new Color(1f, 1f, 1f, 0.1f)).rectTransform;
			bar.fillImg = Box("Niveau", rectTransform, Vector2.zero, new Vector2(1f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, color);
			bar.fill = bar.fillImg.rectTransform;
			return bar;
		}

		private void Build()
		{
			Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: false)
			{
				wrapMode = TextureWrapMode.Clamp
			};
			Color32[] array = new Color32[16384];
			for (int i = 0; i < 128; i++)
			{
				for (int j = 0; j < 128; j++)
				{
					float value = new Vector2((float)j / 127f - 0.5f, (float)i / 127f - 0.5f).magnitude * 2f;
					array[i * 128 + j] = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.25f, value)));
				}
			}
			texture2D.SetPixels32(array);
			texture2D.Apply();
			vignette = Sprite.Create(texture2D, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f));
			GameObject gameObject = new GameObject("Interface", typeof(RectTransform));
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			canvas = gameObject.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = 10;
			CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
			canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
			canvasScaler.matchWidthOrHeight = 0.5f;
			gameObject.AddComponent<GraphicRaycaster>();
			Transform parent = gameObject.transform;
			Vector2 vector = new Vector2(0f, 1f);
			Vector2 vector2 = new Vector2(1f, 1f);
			Vector2 zero = Vector2.zero;
			Vector2 vector3 = new Vector2(1f, 0f);
			Vector2 vector4 = new Vector2(0.5f, 0.5f);
			Vector2 vector5 = new Vector2(0.5f, 1f);
			Vector2 vector6 = new Vector2(0.5f, 0f);
			dark = Box("VignetteStress", parent, Vector2.zero, Vector2.one, vector4, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f), vignette);
			virus = Box("VignetteInfection", parent, Vector2.zero, Vector2.one, vector4, Vector2.zero, Vector2.zero, new Color(Palette.Virus.r, Palette.Virus.g, Palette.Virus.b, 0f), vignette);
			flash = Box("FlashDegats", parent, Vector2.zero, Vector2.one, vector4, Vector2.zero, Vector2.zero, new Color(0.7f, 0.08f, 0.05f, 0f), vignette);
			muzzle = Box("FlashTir", parent, Vector2.zero, Vector2.one, vector4, Vector2.zero, Vector2.zero, new Color(1f, 0.9f, 0.7f, 0f));
			hudRoot = Rect("Hud", parent, Vector2.zero, Vector2.one, vector4, Vector2.zero, Vector2.zero).gameObject;
			Transform parent2 = hudRoot.transform;
			RectTransform parent3 = Rect("Boussole", parent2, vector5, vector5, vector5, new Vector2(0f, -22f), new Vector2(720f, 40f));
			Box("FondBoussole", parent3, Vector2.zero, Vector2.one, vector4, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.32f), UI.Soft);
			compassStrip = Rect("Bande", parent3, Vector2.zero, Vector2.one, vector4, Vector2.zero, Vector2.zero);
			compassStrip.gameObject.AddComponent<RectMask2D>();
			compassAngles = new float[24];
			compassMarks = new TMP_Text[24];
			string[] array2 = new string[8] { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };
			for (int k = 0; k < 24; k++)
			{
				float num = (float)k * 15f;
				compassAngles[k] = num;
				bool flag = k % 3 == 0;
				compassMarks[k] = Text("Cap" + k, compassStrip, vector4, vector4, vector4, Vector2.zero, new Vector2(60f, 34f), flag ? 26 : 15, flag ? Ink : Mute, TextAlignmentOptions.Center, display: true);
				compassMarks[k].text = (flag ? array2[k / 3] : Mathf.RoundToInt(num).ToString());
			}
			baseMarker = Text("MarqueurBase", compassStrip, vector4, vector4, vector4, new Vector2(0f, -2f), new Vector2(80f, 30f), 16f, UI.Accent, TextAlignmentOptions.Center, display: true).rectTransform;
			baseMarker.GetComponent<TMP_Text>().text = "▲\nBASE";
			Box("Repere", parent3, vector5, vector5, vector5, new Vector2(0f, 6f), new Vector2(2f, 14f), UI.Accent);
			headingText = Text("Cap", parent3, vector6, vector6, vector5, new Vector2(0f, -2f), new Vector2(120f, 24f), 17f, Mute, TextAlignmentOptions.Top, display: true);
			RectTransform rectTransform = Rect("Bruit", parent2, vector5, vector5, vector5, new Vector2(0f, -92f), new Vector2(220f, 26f));
			noiseGroup = rectTransform.gameObject.AddComponent<CanvasGroup>();
			noiseLabel = Text("BruitTexte", rectTransform, vector5, vector5, vector5, Vector2.zero, new Vector2(220f, 18f), 14f, Mute, TextAlignmentOptions.Top, display: true);
			Transform parent4 = Box("BruitFond", rectTransform, vector6, vector6, vector6, Vector2.zero, new Vector2(160f, 3f), new Color(1f, 1f, 1f, 0.15f)).transform;
			noiseFill = Box("BruitNiveau", parent4, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, UI.Accent).rectTransform;
			RectTransform parent5 = Rect("Horloge", parent2, vector, vector, vector, new Vector2(40f, -30f), new Vector2(520f, 170f));
			clockGroup = parent5.gameObject.AddComponent<CanvasGroup>();
			clockGroup.interactable = false;
			clockGroup.blocksRaycasts = false;
			Box("Fond", parent5, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), new Vector2(-40f, 0f), new Vector2(120f, 30f), Panel, UI.HGradient);
			dayText = Text("Jour", parent5, vector, vector, vector, new Vector2(0f, -4f), new Vector2(200f, 30f), 22f, UI.Accent, TextAlignmentOptions.TopLeft, display: true);
			dayText.characterSpacing = 5f;
			clockText = Text("Heure", parent5, vector, vector, vector, new Vector2(0f, -26f), new Vector2(240f, 64f), 58f, Ink, TextAlignmentOptions.TopLeft, display: true);
			placeText = Text("Lieu", parent5, vector, vector, vector, new Vector2(0f, -92f), new Vector2(500f, 28f), 21f, Ink, TextAlignmentOptions.TopLeft);
			hordeText = Text("Horde", parent5, vector, vector, vector, new Vector2(0f, -122f), new Vector2(500f, 28f), 19f, Mute, TextAlignmentOptions.TopLeft, display: true);
			hordeText.characterSpacing = 3f;
			statsText = Text("Bilan", parent2, vector2, vector2, vector2, new Vector2(-40f, -34f), new Vector2(460f, 90f), 18f, Mute, TextAlignmentOptions.TopRight, display: true);
			statsText.characterSpacing = 3f;
			statsText.lineSpacing = 10f;
			perfText = Text("Performances", parent2, vector2, vector2, vector2, new Vector2(-40f, -150f), new Vector2(640f, 120f), 18f, Ink, TextAlignmentOptions.TopRight, display: true);
			perfText.gameObject.SetActive(value: false);
			RectTransform parent6 = Rect("Vitales", parent2, zero, zero, zero, new Vector2(48f, 40f), new Vector2(420f, 260f));
			Box("Fond", parent6, Vector2.zero, Vector2.one, new Vector2(0f, 0f), new Vector2(-48f, -40f), new Vector2(160f, 70f), Panel, UI.HGradient);
			stamina = MakeBar(parent6, "ENDURANCE", 0f, 4f, Palette.Hex("D9DEDB"), big: false);
			thirst = MakeBar(parent6, "SOIF", 34f, 8f, Palette.Hex("5FB3CF"), big: false);
			hunger = MakeBar(parent6, "FAIM", 76f, 8f, Palette.Hex("E0A93A"), big: false);
			health = MakeBar(parent6, "SANTÉ", 118f, 14f, Palette.Hex("D9442E"), big: true);
			infection = MakeBar(parent6, "INFECTION", 174f, 6f, Palette.Virus, big: false);
			chipsText = Text("Etats", parent6, vector, vector, zero, new Vector2(0f, 8f), new Vector2(560f, 34f), 17f, Ink, TextAlignmentOptions.BottomLeft, display: true);
			chipsText.characterSpacing = 3f;
			RectTransform parent7 = Rect("Arme", parent2, vector3, vector3, vector3, new Vector2(-48f, 40f), new Vector2(520f, 150f));
			Box("Fond", parent7, Vector2.zero, Vector2.one, new Vector2(1f, 0f), new Vector2(48f, -40f), new Vector2(160f, 70f), new Color(Panel.r, Panel.g, Panel.b, Panel.a), UI.HGradient).rectTransform.localScale = new Vector3(-1f, 1f, 1f);
			weaponName = Text("Nom", parent7, vector2, vector2, vector2, new Vector2(0f, 0f), new Vector2(520f, 36f), 28f, Ink, TextAlignmentOptions.TopRight, display: true);
			weaponName.characterSpacing = 4f;
			weaponName.textWrappingMode = TextWrappingModes.NoWrap;
			weaponName.overflowMode = TextOverflowModes.Ellipsis;
			ammoBig = Text("Chargeur", parent7, vector3, vector3, vector3, new Vector2(-150f, -6f), new Vector2(240f, 96f), 86f, Ink, TextAlignmentOptions.BottomRight, display: true);
			ammoSmall = Text("Reserve", parent7, vector3, vector3, vector3, new Vector2(0f, 8f), new Vector2(150f, 60f), 30f, Mute, TextAlignmentOptions.BottomLeft, display: true);
			condRoot = Box("EtatFond", parent7, vector3, vector3, vector3, new Vector2(0f, 20f), new Vector2(260f, 6f), new Color(1f, 1f, 1f, 0.12f)).rectTransform;
			condFillImg = Box("Etat", condRoot, Vector2.zero, new Vector2(1f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, Palette.Hex("8FC07A"));
			condFill = condFillImg.rectTransform;
			RectTransform parent8 = Rect("Butin", parent2, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-48f, -60f), new Vector2(360f, 330f));
			for (int l = 0; l < feed.Length; l++)
			{
				FeedRow feedRow = new FeedRow();
				feedRow.rt = Rect("Ligne" + l, parent8, vector3, vector3, vector3, new Vector2(0f, l * 54), new Vector2(360f, 48f));
				feedRow.group = feedRow.rt.gameObject.AddComponent<CanvasGroup>();
				feedRow.group.alpha = 0f;
				Box("Fond", feedRow.rt, Vector2.zero, Vector2.one, vector4, Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.045f, 0.7f), UI.HGradient).rectTransform.localScale = new Vector3(-1f, 1f, 1f);
				Box("Trait", feedRow.rt, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(3f, 0f), UI.Accent);
				RectTransform rectTransform2 = Rect("Icone", feedRow.rt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(42f, 42f));
				feedRow.icon = rectTransform2.gameObject.AddComponent<RawImage>();
				feedRow.icon.raycastTarget = false;
				feedRow.text = Text("Texte", feedRow.rt, Vector2.zero, Vector2.one, vector4, new Vector2(-34f, 0f), new Vector2(-90f, 0f), 22f, Ink, TextAlignmentOptions.Right, display: true);
				feed[l] = feedRow;
			}
			RectTransform rectTransform3 = Rect("Viseur", parent2, vector4, vector4, vector4, Vector2.zero, new Vector2(80f, 80f));
			crossGroup = rectTransform3.gameObject.AddComponent<CanvasGroup>();
			cross = rectTransform3;
			crossLines = new RectTransform[5];
			for (int m = 0; m < 4; m++)
			{
				Image image = Box("Trait" + m, rectTransform3, vector4, vector4, vector4, Vector2.zero, (m % 2 == 0) ? new Vector2(2f, 10f) : new Vector2(10f, 2f), new Color(1f, 1f, 1f, 0.9f));
				image.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.6f);
				crossLines[m] = image.rectTransform;
			}
			Image image2 = Box("Point", rectTransform3, vector4, vector4, vector4, Vector2.zero, new Vector2(4f, 4f), new Color(1f, 1f, 1f, 0.9f));
			image2.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.6f);
			crossLines[4] = image2.rectTransform;
			hit = Rect("Touche", parent2, vector4, vector4, vector4, Vector2.zero, new Vector2(60f, 60f));
			hitGroup = hit.gameObject.AddComponent<CanvasGroup>();
			hitGroup.alpha = 0f;
			dmgDir = Rect("Direction des dégâts", parent2, vector4, vector4, vector4, Vector2.zero, new Vector2(10f, 10f));
			dmgImg = Box("Arc", dmgDir, vector4, vector4, vector4, new Vector2(0f, 150f), new Vector2(120f, 12f), new Color(0.85f, 0.15f, 0.1f, 0f));
			for (int n = 0; n < 4; n++)
			{
				float z = 45f + (float)n * 90f;
				Vector3 vector7 = Quaternion.Euler(0f, 0f, z) * Vector3.up;
				Image image3 = Box("X" + n, hit, vector4, vector4, vector4, vector7 * 14f, new Vector2(3f, 12f), Color.white);
				image3.rectTransform.localEulerAngles = new Vector3(0f, 0f, z);
				if (n == 0)
				{
					hitImg = image3;
				}
			}
			promptBg = Box("FondInvite", parent2, vector4, vector4, vector4, new Vector2(0f, -130f), new Vector2(900f, 70f), new Color(0f, 0f, 0f, 0.45f), UI.Soft);
			promptText = Text("Invite", parent2, vector4, vector4, vector4, new Vector2(0f, -130f), new Vector2(1300f, 80f), 24f, Ink, TextAlignmentOptions.Center);
			promptText.lineSpacing = 14f;
			UI.Style(promptText, display: false);
			progressRoot = Rect("Progression", parent2, vector4, vector4, vector4, new Vector2(0f, -200f), new Vector2(320f, 44f));
			progressText = Text("ProgressionTexte", progressRoot, vector, vector2, vector, Vector2.zero, new Vector2(0f, 26f), 18f, Ink, TextAlignmentOptions.Center, display: true);
			progressText.characterSpacing = 4f;
			Transform parent9 = Box("ProgressionFond", progressRoot, Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 5f), new Color(1f, 1f, 1f, 0.15f)).transform;
			progressFill = Box("ProgressionNiveau", parent9, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, UI.Accent).rectTransform;
			progressRoot.gameObject.SetActive(value: false);
			RectTransform rectTransform4 = Rect("Annonce", parent, vector5, vector5, vector5, new Vector2(0f, -150f), new Vector2(1500f, 120f));
			toastGroup = rectTransform4.gameObject.AddComponent<CanvasGroup>();
			toastGroup.alpha = 0f;
			Box("Fond", rectTransform4, Vector2.zero, Vector2.one, vector4, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.55f), UI.Soft);
			toastAccent = Box("Trait", rectTransform4, vector5, vector5, vector5, new Vector2(0f, -6f), new Vector2(90f, 4f), UI.Accent);
			toastText = Text("Texte", rectTransform4, Vector2.zero, Vector2.one, vector4, new Vector2(0f, -4f), new Vector2(-80f, -30f), 36f, Ink, TextAlignmentOptions.Center, display: true);
			toastText.characterSpacing = 3f;
			toastSub = toastText;
			RectTransform rectTransform5 = Rect("TitreLieu", parent, vector5, vector5, vector5, new Vector2(0f, -250f), new Vector2(1200f, 170f));
			placeGroup = rectTransform5.gameObject.AddComponent<CanvasGroup>();
			placeGroup.alpha = 0f;
			placeKicker = Text("Kicker", rectTransform5, vector5, vector5, vector5, Vector2.zero, new Vector2(1200f, 28f), 20f, UI.Accent, TextAlignmentOptions.Top, display: true);
			placeKicker.characterSpacing = 8f;
			placeName = Text("Nom", rectTransform5, vector5, vector5, vector5, new Vector2(0f, -26f), new Vector2(1200f, 90f), 78f, Ink, TextAlignmentOptions.Top, display: true);
			placeName.characterSpacing = 6f;
			placeName.fontStyle = FontStyles.Bold;
			placeSub = Text("Sous", rectTransform5, vector5, vector5, vector5, new Vector2(0f, -116f), new Vector2(1200f, 30f), 20f, Mute, TextAlignmentOptions.Top);
			helpRoot = Box("Aide", parent, vector4, vector4, vector4, new Vector2(0f, -135f), new Vector2(980f, 470f), new Color(0.03f, 0.04f, 0.045f, 0.9f)).gameObject;
			Box("Bandeau", helpRoot.transform, vector, vector2, vector, Vector2.zero, new Vector2(0f, 4f), UI.Accent);
			helpText = Text("Commandes", helpRoot.transform, Vector2.zero, Vector2.one, vector4, Vector2.zero, new Vector2(-80f, -60f), 21f, Ink, TextAlignmentOptions.TopLeft);
			helpText.lineSpacing = 26f;
			helpText.text = HelpText(pad: false);
			// rappel discret des touches principales (l'aide complète ne s'ouvre seule qu'à la première partie)
			hintText = Text("Rappel des touches", parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1200f, 36f), 21f, Ink, TextAlignmentOptions.Center);
			hintText.text = KeyChip("H") + "  aide     " + KeyChip("TAB") + "  sac et fabrication     " + KeyChip("M") + "  carte     " + KeyChip("ÉCHAP") + "  réglages";
			hintText.alpha = 0f;
			mapRoot = Box("Carte", parent, Vector2.zero, Vector2.one, vector4, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.035f, 0.82f)).gameObject;
			RectTransform rectTransform6 = Rect("ImageCarte", mapRoot.transform, vector4, vector4, vector4, new Vector2(0f, 0f), new Vector2(900f, 900f));
			mapImage = rectTransform6.gameObject.AddComponent<RawImage>();
			mapImage.raycastTarget = false;
			Text("TitreCarte", mapRoot.transform, vector, vector, vector, new Vector2(60f, -50f), new Vector2(400f, 60f), 52f, Ink, TextAlignmentOptions.TopLeft, display: true).text = "CARTE";
			Text("LegendeCarte", mapRoot.transform, vector, vector, vector, new Vector2(60f, -112f), new Vector2(380f, 200f), 19f, Mute, TextAlignmentOptions.TopLeft).text = "Les lieux se révèlent quand tu t'en approches.\n\n<color=#E8B923>◆</color>  Abri du camp\n<color=#D9442E>◆</color>  Lieu à piller\n\n" + UI.Key("M") + "  fermer";
			mapRoot.SetActive(value: false);
			deathRoot = Box("EcranMort", parent, Vector2.zero, Vector2.one, vector4, Vector2.zero, Vector2.zero, new Color(0.05f, 0.01f, 0.01f, 0.88f)).gameObject;
			deathRoot.GetComponent<Image>().raycastTarget = true;
			Box("Halo", deathRoot.transform, Vector2.zero, Vector2.one, vector4, Vector2.zero, Vector2.zero, new Color(0.6f, 0.05f, 0.03f, 0.35f), vignette);
			deathTitle = Text("Titre", deathRoot.transform, vector4, vector4, vector4, new Vector2(0f, 210f), new Vector2(1600f, 170f), 150f, Palette.Hex("E8D8D4"), TextAlignmentOptions.Center, display: true);
			deathTitle.characterSpacing = 12f;
			deathTitle.fontStyle = FontStyles.Bold;
			deathCause = Text("Cause", deathRoot.transform, vector4, vector4, vector4, new Vector2(0f, 100f), new Vector2(1300f, 40f), 26f, UI.Danger, TextAlignmentOptions.Center, display: true);
			deathCause.characterSpacing = 6f;
			deathBody = Text("Texte", deathRoot.transform, vector4, vector4, vector4, new Vector2(0f, 40f), new Vector2(1100f, 70f), 22f, Mute, TextAlignmentOptions.Center);
			deathStats = new TMP_Text[3];
			string[] array3 = new string[3] { "NUITS SURVÉCUES", "INFECTÉS TUÉS", "TON SAC" };
			for (int num2 = 0; num2 < 3; num2++)
			{
				RectTransform rectTransform7 = Box("Stat" + num2, deathRoot.transform, vector4, vector4, vector4, new Vector2(-300 + num2 * 300, -90f), new Vector2(270f, 120f), new Color(0f, 0f, 0f, 0.45f)).rectTransform;
				Box("Trait", rectTransform7, vector, vector2, vector, Vector2.zero, new Vector2(0f, 3f), new Color(0.85f, 0.27f, 0.18f, 0.9f));
				deathStats[num2] = Text("Valeur", rectTransform7, vector5, vector5, vector5, new Vector2(0f, -12f), new Vector2(260f, 64f), 54f, Ink, TextAlignmentOptions.Top, display: true);
				Text("Nom", rectTransform7, vector6, vector6, vector6, new Vector2(0f, 12f), new Vector2(260f, 24f), 16f, Mute, TextAlignmentOptions.Bottom, display: true).text = array3[num2];
			}
			RectTransform parent10 = Rect("Boutons", deathRoot.transform, vector4, vector4, vector4, new Vector2(0f, -250f), new Vector2(940f, 70f));
			coastButton = (RectTransform)UI.Button(parent10, "Côte", "RÉAPPARAÎTRE SUR LA CÔTE", new Vector2(0f, 0f), new Vector2(460f, 70f), primary: false, () =>
			{
				Respawn(bed: false);
			}).transform;
			bedButton = UI.Button(parent10, "Lit", "SUR MON LIT / SAC DE COUCHAGE", new Vector2(480f, 0f), new Vector2(460f, 70f), primary: true, () =>
			{
				Respawn(bed: true);
			}).gameObject;
			deathRoot.SetActive(value: false);
		}

		private void BuildMapMarkers(GameManager gm)
		{
			mapBuilt = true;
			mapImage.texture = gm.world.MapTexture;
			RectTransform rectTransform = mapImage.rectTransform;
			float size = gm.world.size;
			foreach (Poi poi in gm.world.Pois)
			{
				Vector2 vector = new Vector2(poi.position.x / size + 0.5f, poi.position.z / size + 0.5f);
				Box("Lieu_" + poi.id, rectTransform, vector, vector, C5, Vector2.zero, new Vector2(16f, 16f), (poi.id == "camp") ? UI.Accent : UI.Danger).rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
				Text("Nom_" + poi.id, rectTransform, vector, vector, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(360f, 28f), 20f, Ink, TextAlignmentOptions.Center, display: true).name = "Nom_" + poi.id;
			}
			mapPlayer = Box("Joueur", rectTransform, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.3f), Vector2.zero, new Vector2(14f, 26f), Color.white).rectTransform;
		}

		public void Toast(string msg, float duration = 3f)
		{
			if (!string.IsNullOrEmpty(msg))
			{
				bool flag = msg.ToUpperInvariant().Contains("HORDE");
				toastText.text = msg.ToUpperInvariant();
				toastT = duration;
				toastAccent.color = (flag ? UI.Danger : UI.Accent);
				toastText.color = (flag ? Palette.Hex("F2B8AE") : Ink);
			}
		}

		public void DamageFlash()
		{
			flashA = 0.9f;
		}

		public void MuzzleFlash()
		{
			muzzleA = 0.1f;
		}

		public void ToggleMap()
		{
			MapOpen = !MapOpen;
			mapRoot.SetActive(MapOpen);
		}

		public void HitMarker(bool kill = false, bool head = false)
		{
			hitT = 0.28f;
			hitKill = kill | head;
			if (GameAudio.I != null)
			{
				if (head)
				{
					GameAudio.I.Play2D("Stone", 0.32f);
				}
				else
				{
					GameAudio.I.Play2D("HitWood", kill ? 0.18f : 0.1f);
				}
			}
		}

		public void DamageFrom(Vector3 worldPos)
		{
			dmgFrom = worldPos;
			dmgT = 1.2f;
		}

		public void PlaceTitle(string name, string sub)
		{
			placeKicker.text = "LIEU DÉCOUVERT";
			placeName.text = name.ToUpperInvariant();
			placeSub.text = sub;
			placeT = Time.time;
		}

		public void Pickup(string id, int amount)
		{
			ItemDef itemDef = Items.Get(id);
			if (itemDef == null)
			{
				return;
			}
			FeedRow[] array = feed;
			foreach (FeedRow feedRow in array)
			{
				if (feedRow.id == id && Time.time - feedRow.t < 3f)
				{
					feedRow.amount += amount;
					feedRow.t = Time.time;
					RowText(feedRow, itemDef);
					return;
				}
			}
			for (int num = feed.Length - 1; num > 0; num--)
			{
				feed[num].id = feed[num - 1].id;
				feed[num].amount = feed[num - 1].amount;
				feed[num].t = feed[num - 1].t;
				feed[num].icon.texture = feed[num - 1].icon.texture;
				feed[num].text.text = feed[num - 1].text.text;
			}
			FeedRow obj = feed[0];
			obj.id = id;
			obj.amount = amount;
			obj.t = Time.time;
			obj.icon.texture = IconFactory.Get(id);
			RowText(obj, itemDef);
		}

		private static void RowText(FeedRow r, ItemDef d)
		{
			r.text.text = "<color=#F2C53D>+" + r.amount + "</color>  " + d.name.ToUpperInvariant();
		}

		public void ShowDeath(string reason)
		{
			deathReason = reason;
			deathShown = false;
		}

		public void HideDeath()
		{
			deathRoot.SetActive(value: false);
			deathShown = false;
			deathReason = null;
		}

		private void Respawn(bool bed)
		{
			if (NetGame.I != null)
			{
				NetGame.I.RespawnRpc(bed);
			}
		}

		private static string KeyChip(string k)
		{
			return "<mark=#F2C53D3A padding=\"9,9,5,5\"><color=#FFD75A><b> " + k + " </b></color></mark>";
		}

		private static string HelpText(bool pad)
		{
			if (pad)
			{
				return "<font-weight=700><size=170%>COMMANDES · MANETTE</size></font-weight>\n<color=#9AA6A2>Récolte, fabrique (▼), bâtis ta base, protège-la avec une armoire à outils. Toutes les 3 nuits, une horde marche sur toi.</color>\n" + K("STICK G") + "  se déplacer     " + K("L3") + "  courir     " + K(GameInput.East) + "  s'accroupir     " + K(GameInput.South) + "  sauter, grimper     " + K("STICK D") + "  regarder\n" + K(GameInput.RT) + "  utiliser, tirer, frapper     " + K(GameInput.LT) + "  viser, pousser     " + K(GameInput.LB + " " + GameInput.RB) + "  changer d'objet     " + K(GameInput.West) + "  utiliser, fouiller, recharger · maintenir : munition\n" + K(GameInput.North) + "  ramasser, démolir · maintenir : lampe     " + K("▲") + "  sac (ou pavé tactile) · maintenir : carte     " + K("▼") + "  fabrication     " + K("R3") + "  vue     " + K(GameInput.Start) + "  pause     " + K(GameInput.Select) + "  cette aide     " + K(GameInput.East) + "  fermer un menu\n<color=#C9D2CE>Corps à corps : " + GameInput.RT + " coup rapide (enchaîne) · maintenir " + GameInput.RT + " coup chargé · " + GameInput.LT + " pousser</color>\n<color=#9AA6A2><size=85%>Dans les menus, la croix saute de case en case et le stick gauche déplace le curseur librement : " + GameInput.South + " clique, " + GameInput.West + " envoie un objet d'un coup, stick droit fait défiler.</size></color>";
			}
			return "<font-weight=700><size=170%>COMMANDES</size></font-weight>\n<color=#9AA6A2>Récolte, fabrique (Tab), bâtis ta base, protège-la avec une armoire à outils. Toutes les 3 nuits, une horde marche sur toi.</color>\n" + K("Z Q S D") + "  se déplacer     " + K("MAJ") + "  courir     " + K("C") + "  s'accroupir     " + K("ESPACE") + "  sauter\n" + K("1–6") + "  objet en main     " + K("CLIC") + "  utiliser, tirer     " + K("CLIC DROIT") + "  viser     " + K("R") + "  recharger\n" + K("TAB") + "  sac et fabrication     " + K("E") + "  interagir     " + K("X") + "  ramasser, démolir     " + K("T") + "  munition\n" + K("M") + "  carte     " + K("V") + "  vue     " + K("F") + "  lampe     " + K("H") + "  cette aide     " + K("F3") + "  performances     " + K("F11") + "  photo 8K     " + K("ÉCHAP") + "  pause\n<color=#C9D2CE>Corps à corps : clic = coup rapide (les coups s'enchaînent) · clic maintenu = coup chargé, repousse · clic droit = pousser · ESPACE face à un muret, une caisse ou un rocher = grimper dessus · un infecté lève les bras avant de mordre : recule ou repousse-le</color>\n<color=#9AA6A2><size=85%>Tests : N nuit · G invincible · K kit de construction · en pause : C mode créatif, S survie · une manette branchée est reconnue automatiquement</size></color>";
			static string K(string k)
			{
				return "<mark=#F2C53D3A padding=\"9,9,5,5\"><color=#FFD75A><b> " + k + " </b></color></mark>";
			}
		}

		private void UpdatePerf()
		{
			float unscaledDeltaTime = Time.unscaledDeltaTime;
			perfN++;
			perfSum += unscaledDeltaTime;
			perfWorst = Mathf.Max(perfWorst, unscaledDeltaTime);
			perfT += unscaledDeltaTime;
			if (perfT < 0.5f)
			{
				return;
			}
			if (perfText.gameObject.activeInHierarchy)
			{
				float num = perfSum / (float)Mathf.Max(1, perfN);
				string text = "";
				FrameTimingManager.CaptureFrameTimings();
				if (FrameTimingManager.GetLatestTimings(1u, timings) != 0 && timings[0].cpuFrameTime > 0.0)
				{
					text = "\n<color=#9AA6A2>PROCESSEUR</color> " + timings[0].cpuFrameTime.ToString("F1") + " ms   <color=#9AA6A2>CARTE GRAPHIQUE</color> " + ((timings[0].gpuFrameTime > 0.0) ? (timings[0].gpuFrameTime.ToString("F1") + " ms") : "?");
				}
				DynamicResolutionHandler drs = DynamicResolutionHandler.instance;
				float rs = (drs != null) ? drs.GetCurrentScale() : 1f;
				text = text + "\n<color=#9AA6A2>RENDU</color> " + Mathf.RoundToInt(Screen.width * rs) + "×" + Mathf.RoundToInt(Screen.height * rs) + " → " + Screen.width + "×" + Screen.height + "   <color=#9AA6A2>" + GraphicsOptions.UpscalerName + "</color>" + "\n" + RenderStats.Hud();
				int num2 = Mathf.RoundToInt(1f / Mathf.Max(0.0001f, num));
				perfText.text = "<color=" + ((num2 >= 58) ? "#8FC07A" : ((num2 >= 40) ? "#E8B923" : "#D9442E")) + "><b>" + num2 + " IMAGES/S</b></color>   " + (num * 1000f).ToString("F1") + " ms   <color=#9AA6A2>PIRE</color> " + (perfWorst * 1000f).ToString("F1") + " ms" + text;
			}
			perfN = 0;
			perfSum = 0f;
			perfWorst = 0f;
			perfT = 0f;
		}

		private void Update()
		{
			GameManager i = GameManager.I;
			PlayerController playerController = ((i != null) ? i.LocalPlayer : null);
			if (i == null || !i.Ready || playerController == null)
			{
				hudRoot.SetActive(value: false);
				helpRoot.SetActive(value: false);
				deathRoot.SetActive(value: false);
				toastGroup.alpha = 0f;
				placeGroup.alpha = 0f;
				return;
			}
			_ = Keyboard.current;
			float deltaTime = Time.deltaTime;
			PlayerStats stats = playerController.Stats;
			DayNightCycle cycle = i.cycle;
			bool isDead = stats.IsDead;
			if (!InventoryUI.Typing)
			{
				if (GameInput.Down(Act.Help))
				{
					helpT = (helpRoot.activeSelf ? 0f : 9999f);
				}
				if (GameInput.Down(Act.Map) && !isDead && (InventoryUI.I == null || !InventoryUI.I.IsOpen))
				{
					ToggleMap();
				}
				if (GameInput.Down(Act.Perf))
				{
					perfText.gameObject.SetActive(!perfText.gameObject.activeSelf);
				}
			}
			if (GameInput.UsingPad != helpForPad)
			{
				helpForPad = GameInput.UsingPad;
				helpText.text = HelpText(helpForPad);
			}
			UpdatePerf();
			if (!helpChecked)
			{
				helpChecked = true;
				if (PlayerPrefs.GetInt("aide.vue", 0) == 1)
				{
					helpT = 0f;
					hintT = 10f;
				}
				else
				{
					helpT = 14f;
					PlayerPrefs.SetInt("aide.vue", 1);
					PlayerPrefs.Save();
				}
			}
			if (helpT < 9000f)
			{
				helpT -= deltaTime;
			}
			hintT -= deltaTime;
			hintText.alpha = (helpRoot.activeSelf || GameInput.UsingPad || isDead || (InventoryUI.I != null && InventoryUI.I.IsOpen) || (GraphicsOptions.I != null && GraphicsOptions.I.IsOpen)) ? 0f : Mathf.Clamp01(hintT / 1.5f) * Mathf.Clamp01((10f - hintT) * 2f);
			helpRoot.SetActive(helpT > 0f && !isDead && (GraphicsOptions.I == null || !GraphicsOptions.I.IsOpen));
			hudRoot.SetActive(!isDead);
			toastT -= deltaTime;
			toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, (toastT > 0f) ? 1f : 0f, deltaTime * 4f);
			float num = Time.time - placeT;
			CanvasGroup canvasGroup = placeGroup;
			float alpha;
			if (num < 0.6f)
			{
				alpha = num / 0.6f;
			}
			else
			{
				alpha = ((num < 3.6f) ? 1f : Mathf.Clamp01(1f - (num - 3.6f) / 1.2f));
			}
			bool menuOuvert = (InventoryUI.I != null && InventoryUI.I.IsOpen) || (GraphicsOptions.I != null && GraphicsOptions.I.IsOpen);
			if (menuOuvert)
			{
				alpha = 0f;
			}
			canvasGroup.alpha = alpha;
			clockGroup.alpha = Mathf.MoveTowards(clockGroup.alpha, menuOuvert ? 0f : 1f, Time.unscaledDeltaTime * 6f);
			flashA = Mathf.MoveTowards(flashA, 0f, deltaTime * 2.2f);
			Color color = flash.color;
			color.a = flashA;
			flash.color = color;
			muzzleA = Mathf.MoveTowards(muzzleA, 0f, deltaTime * 3f);
			Color color2 = muzzle.color;
			color2.a = muzzleA;
			muzzle.color = color2;
			Color color3 = virus.color;
			color3.a = (isDead ? 0f : (Mathf.Clamp01((stats.infection - 45f) / 55f) * (0.5f + Mathf.Sin(Time.time * 3f) * 0.1f)));
			virus.color = color3;
			Color color4 = dark.color;
			color4.a = (isDead ? 0f : (Mathf.Clamp01(stats.stress / 100f) * 0.7f + Mathf.Clamp01((30f - stats.health) / 30f) * 0.4f));
			dark.color = color4;
			if (isDead)
			{
				UpdateDeath(i, playerController, stats);
				return;
			}
			if (deathRoot.activeSelf)
			{
				HideDeath();
			}
			float yaw = playerController.Yaw;
			float num2 = 90f;
			float num3 = 720f;
			for (int j = 0; j < compassMarks.Length; j++)
			{
				float num4 = Mathf.DeltaAngle(yaw, compassAngles[j]);
				TMP_Text tMP_Text = compassMarks[j];
				if (tMP_Text.enabled = Mathf.Abs(num4) < num2)
				{
					tMP_Text.rectTransform.anchoredPosition = new Vector2(num4 / num2 * num3 * 0.5f, 0f);
					tMP_Text.alpha = 1f - Mathf.Abs(num4) / num2 * 0.8f;
				}
			}
			int num5 = Mathf.RoundToInt(Mathf.Repeat(yaw, 360f)) % 360;
			if (num5 != kHead)
			{
				kHead = num5;
				headingText.text = num5.ToString("000") + "°";
			}
			Vector3? vector = HomeOf(i, playerController);
			if (vector.HasValue)
			{
				Vector3 vector2 = vector.Value - playerController.transform.position;
				float target = Mathf.Atan2(vector2.x, vector2.z) * 57.29578f;
				float num6 = Mathf.DeltaAngle(yaw, target);
				baseMarker.gameObject.SetActive(Mathf.Abs(num6) < num2);
				baseMarker.anchoredPosition = new Vector2(num6 / num2 * num3 * 0.5f, -2f);
				int num7 = Mathf.RoundToInt(new Vector2(vector2.x, vector2.z).magnitude);
				if (num7 != kBase)
				{
					kBase = num7;
					baseMarker.GetComponent<TMP_Text>().text = "▲\nBASE " + num7 + " M";
				}
			}
			else
			{
				baseMarker.gameObject.SetActive(value: false);
			}
			float lastRadius = NoiseSystem.LastRadius;
			noiseGroup.alpha = Mathf.MoveTowards(noiseGroup.alpha, (lastRadius > 1f) ? 1f : 0f, deltaTime * 3f);
			int num8 = Mathf.RoundToInt(lastRadius);
			if (num8 != kNoise)
			{
				kNoise = num8;
				noiseLabel.text = "BRUIT  " + num8 + " M";
			}
			noiseFill.anchorMax = new Vector2(Mathf.Clamp01(lastRadius / 60f), 1f);
			float hours = cycle.Hours;
			bool isNight = cycle.IsNight;
			int num9 = cycle.day * 2 + (isNight ? 1 : 0);
			if (num9 != kDay)
			{
				kDay = num9;
				dayText.text = (isNight ? "<color=#A88BE8>NUIT " : "JOUR ") + cycle.day + (isNight ? "</color>" : "");
			}
			int num10 = Mathf.FloorToInt(hours) * 60 + Mathf.FloorToInt(hours % 1f * 60f);
			if (num10 != kClock)
			{
				kClock = num10;
				clockText.text = Mathf.FloorToInt(hours).ToString("00") + "<color=#9AA6A2>:</color>" + Mathf.FloorToInt(hours % 1f * 60f).ToString("00");
			}
			Poi poi = i.world.PoiAt(playerController.transform.position);
			int num11 = ((NetGame.I != null) ? NetGame.I.weather.Value : 0);
			int num12 = ((poi?.GetHashCode() ?? (7919 * (int)(stats.CurrentBiome + 1))) * 31) ^ num11;
			if (num12 != kPlace)
			{
				kPlace = num12;
				placeText.text = ((poi != null) ? poi.displayName : BiomeName(stats.CurrentBiome)) + ((num11 > 0) ? ("  <color=#9AA6A2>·  " + Weather.Names[num11] + "</color>") : "");
			}
			int num13 = i.NextHordeDay(cycle.day);
			int num14 = num13 * 4096 + cycle.day * 2 + (isNight ? 1 : 0);
			if (num14 != kHorde)
			{
				kHorde = num14;
				TMP_Text tMP_Text2 = hordeText;
				string text;
				if (num13 < 0)
				{
					text = "";
				}
				else
				{
					text = ((num13 == cycle.day) ? ("<color=#D9442E>● " + (isNight ? "NUIT DE HORDE" : "HORDE CE SOIR") + "</color>") : ("PROCHAINE HORDE  ·  NUIT " + num13 + "  <color=#ECEFEC>(J-" + (num13 - cycle.day) + ")</color>"));
				}
				tMP_Text2.text = text;
			}
			int num15 = i.Players.Count - 1;
			int num16 = (isNight ? i.AliveInfected : (-1));
			int num17 = (((((i.Kills * 397) ^ i.Nights) * 397) ^ num15) * 397) ^ num16;
			if (num17 != kStats)
			{
				kStats = num17;
				statsText.text = "INFECTÉS TUÉS  <color=#ECEFEC>" + i.Kills + "</color>\nNUITS SURVÉCUES  <color=#ECEFEC>" + i.Nights + "</color>" + ((num15 > 0) ? ("\nSURVIVANTS  <color=#ECEFEC>" + (num15 + 1) + "</color>") : "") + (isNight ? ("\nINFECTÉS PROCHES  <color=#D9442E>" + num16 + "</color>") : "");
			}
			SetBar(health, stats.health, stats.health <= 25f, deltaTime);
			SetBar(hunger, stats.hunger, stats.hunger <= 15f, deltaTime);
			SetBar(thirst, stats.thirst, stats.thirst <= 15f, deltaTime);
			SetBar(stamina, stats.stamina, warn: false, deltaTime);
			infection.root.gameObject.SetActive(stats.infection > 0.5f);
			if (stats.infection > 0.5f)
			{
				SetBar(infection, stats.infection, stats.infection >= 70f, deltaTime);
			}
			Vector3 position = stats.transform.position;
			bool flag2 = Zones.Safe(position);
			bool flag3 = !flag2 && Zones.MilitaryAt(position) != null;
			bool flag4 = Zones.Calm(position);
			bool flag5 = stats.oxygen < stats.OxygenMax - 0.5f;
			int num18 = (int)(((stats.BleedT > 0f) ? 1u : 0u) | (uint)((stats.Cold > 0.1f) ? 2 : 0) | (uint)(stats.NearFire() ? 4 : 0) | (uint)((stats.stress > 70f) ? 8 : 0) | (uint)(stats.SenseActive ? 16 : 0) | (uint)(stats.invincible ? 32 : 0) | (uint)(flag2 ? 64 : 0) | (uint)(flag3 ? 128 : 0) | (uint)(flag4 ? 256 : 0) | (uint)(flag5 ? 512 : 0)) | ((stats.wet > 25f) ? 1024 : 0);
			num18 = num18 * 1000 + (flag5 ? Mathf.CeilToInt(stats.oxygen) : 0);
			if (num18 != kChips)
			{
				kChips = num18;
				chips.Clear();
				if (stats.BleedT > 0f)
				{
					Chip("SAIGNE", "D9442E");
				}
				if (stats.Cold > 0.1f)
				{
					Chip("FROID", "8FC3E8");
				}
				if (stats.wet > 25f)
				{
					Chip("MOUILLÉ", "5FA8D3");
				}
				if (stats.NearFire())
				{
					Chip("PRÈS DU FEU", "E8B923");
				}
				if (stats.stress > 70f)
				{
					Chip("PANIQUE", "C9C9C9");
				}
				if (stats.SenseActive)
				{
					Chip("SENS MUTANT", "A88BE8");
				}
				if (stats.invincible)
				{
					Chip("INVINCIBLE", "8FC07A");
				}
				if (flag2)
				{
					Chip("ZONE SÛRE", "8FC07A");
				}
				else if (flag3)
				{
					Chip("ZONE MILITAIRE", "D9442E");
				}
				if (flag4)
				{
					Chip("TERRES CALMES", "7FB8A0");
				}
				if (flag5)
				{
					Chip("AIR " + Mathf.CeilToInt(stats.oxygen) + " S", (stats.oxygen < 8f) ? "D9442E" : "8FC3E8");
				}
				chipsText.text = chips.ToString();
			}
			PlayerTools tools = playerController.Tools;
			ItemStack held = playerController.Inventory.Held;
			ItemDef def = held.Def;
			int num19 = ((def != null && def.kind == ItemKind.Gun) ? playerController.Inventory.inv.Count(def.ammo) : 0);
			int num20 = ((def == null) ? (-1) : ((def.id.GetHashCode() * 397) ^ ((def.kind == ItemKind.Gun) ? (tools.Mag * 7919 + num19) : held.amount)));
			bool flag6 = num20 != kWeapon;
			kWeapon = num20;
			condRoot.gameObject.SetActive(value: false);
			if (flag6)
			{
				ammoBig.text = "";
				ammoSmall.text = "";
			}
			if (def == null)
			{
				if (flag6)
				{
					weaponName.text = "<color=#9AA6A2>MAINS NUES</color>";
				}
			}
			else
			{
				if (flag6)
				{
					weaponName.text = Upper(def.name);
				}
				if (def.kind == ItemKind.Gun)
				{
					int mag = tools.Mag;
					if (flag6)
					{
						ammoBig.text = ((mag == 0) ? "<color=#D9442E>" : "") + mag + ((mag == 0) ? "</color>" : "");
						ammoSmall.text = "/ " + num19;
					}
				}
				else if (def.maxCondition > 0f)
				{
					float num21 = Mathf.Clamp01(held.condition / def.maxCondition);
					condRoot.gameObject.SetActive(value: true);
					condFill.anchorMax = new Vector2(num21, 1f);
					condFillImg.color = Color.Lerp(UI.Danger, Palette.Hex("8FC07A"), num21);
				}
				else if (held.amount > 1)
				{
					if (flag6)
					{
						ammoBig.text = held.amount.ToString();
					}
					ammoBig.fontSize = 56f;
				}
				if (def.kind == ItemKind.Gun)
				{
					ammoBig.fontSize = 86f;
				}
			}
			string text2 = tools.Prompt ?? "";
			if ((object)text2 != lastPrompt && text2 != lastPrompt)
			{
				lastPrompt = text2;
				promptText.text = text2;
				promptBg.enabled = text2.Length > 0;
				promptBg.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(promptText.preferredWidth + 160f, 300f, 1500f), Mathf.Max(70f, promptText.preferredHeight + 40f));
			}
			bool flag7 = def != null && def.kind == ItemKind.Gun;
			float num22 = (flag7 ? (7f + tools.Spread * 320f) : 0f);
			crossGroup.alpha = Mathf.MoveTowards(crossGroup.alpha, tools.Aiming ? 0f : 1f, deltaTime * 10f);
			for (int k = 0; k < 4; k++)
			{
				crossLines[k].gameObject.SetActive(flag7);
				Vector2 vector3 = k switch
				{
					2 => Vector2.down, 
					1 => Vector2.right, 
					0 => Vector2.up, 
					_ => Vector2.left, 
				};
				crossLines[k].anchoredPosition = vector3 * (num22 + 5f);
			}
			hitT -= deltaTime;
			hitGroup.alpha = Mathf.Clamp01(hitT / 0.12f);
			if (hitImg != null && hitT > -0.1f)
			{
				for (int l = 0; l < hit.childCount; l++)
				{
					hit.GetChild(l).GetComponent<Image>().color = (hitKill ? UI.Danger : Color.white);
				}
			}
			hit.localScale = Vector3.one * (1f + Mathf.Clamp01(hitT / 0.28f) * 0.25f);
			if (dmgImg != null)
			{
				dmgT -= deltaTime;
				Color color5 = dmgImg.color;
				color5.a = Mathf.Clamp01(dmgT / 0.5f) * 0.85f;
				dmgImg.color = color5;
				Camera main = Camera.main;
				if (dmgT > 0f && main != null)
				{
					Vector3 to = dmgFrom - main.transform.position;
					to.y = 0f;
					Vector3 forward = main.transform.forward;
					forward.y = 0f;
					if (to.sqrMagnitude > 0.01f && forward.sqrMagnitude > 0.01f)
					{
						dmgDir.localEulerAngles = new Vector3(0f, 0f, 0f - Vector3.SignedAngle(forward, to, Vector3.up));
					}
				}
			}
			float progress = tools.Progress;
			progressRoot.gameObject.SetActive(progress > 0f);
			if (progress > 0f)
			{
				progressFill.anchorMax = new Vector2(progress, 1f);
				int hashCode = (tools.ProgressLabel ?? "").GetHashCode();
				if (hashCode != kProg)
				{
					kProg = hashCode;
					progressText.text = Upper(tools.ProgressLabel);
				}
			}
			FeedRow[] array = feed;
			foreach (FeedRow feedRow in array)
			{
				float num23 = Time.time - feedRow.t;
				CanvasGroup canvasGroup2 = feedRow.group;
				float alpha2;
				if (feedRow.id == null)
				{
					alpha2 = 0f;
				}
				else
				{
					alpha2 = ((num23 < 0.15f) ? (num23 / 0.15f) : Mathf.Clamp01(1f - (num23 - 3.2f) / 0.8f));
				}
				canvasGroup2.alpha = alpha2;
			}
			if (!MapOpen)
			{
				return;
			}
			if (!mapBuilt)
			{
				BuildMapMarkers(i);
			}
			float size = i.world.size;
			Vector3 position2 = playerController.transform.position;
			Vector2 vector4 = new Vector2(position2.x / size + 0.5f, position2.z / size + 0.5f);
			RectTransform rectTransform = mapPlayer;
			Vector2 anchorMin = (mapPlayer.anchorMax = vector4);
			rectTransform.anchorMin = anchorMin;
			mapPlayer.localEulerAngles = new Vector3(0f, 0f, 0f - playerController.Yaw);
			foreach (Poi poi2 in i.world.Pois)
			{
				Transform transform = mapImage.transform.Find("Nom_" + poi2.id);
				if (transform != null)
				{
					TMP_Text component = transform.GetComponent<TMP_Text>();
					string text3;
					if (poi2.id == "camp")
					{
						text3 = "ABRI";
					}
					else
					{
						text3 = (poi2.discovered ? poi2.displayName.ToUpperInvariant() : "?");
					}
					component.text = text3;
				}
			}
			int n = 0;
			foreach (Deployable item2 in Deployable.All)
			{
				if (!(item2 == null) && (item2.Kind == "largage" || (item2.Kind == "caisse_verrouillee" && item2.Hacking)))
				{
					if (n >= eventMarks.Count)
					{
						TMP_Text item = Text("Événement", mapImage.rectTransform, C5, C5, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 50f), 18f, Palette.Hex("F2C53D"), TextAlignmentOptions.Center, display: true);
						eventMarks.Add(item);
					}
					TMP_Text tMP_Text3 = eventMarks[n++];
					Vector2 vector6 = new Vector2(item2.transform.position.x / size + 0.5f, item2.transform.position.z / size + 0.5f);
					RectTransform rectTransform2 = tMP_Text3.rectTransform;
					anchorMin = (tMP_Text3.rectTransform.anchorMax = vector6);
					rectTransform2.anchorMin = anchorMin;
					tMP_Text3.gameObject.SetActive(value: true);
					tMP_Text3.text = ((item2.Kind == "largage") ? "▼\nLARGAGE" : "▼\nCAISSE EN OUVERTURE");
					tMP_Text3.color = ((item2.Kind == "largage") ? Palette.Hex("F2C53D") : UI.Danger);
				}
			}
			for (; n < eventMarks.Count; n++)
			{
				eventMarks[n].gameObject.SetActive(value: false);
			}
			void Chip(string t, string col)
			{
				chips.Append("<mark=#").Append(col).Append("40 padding=\"8,8,4,4\"><color=#")
					.Append(col)
					.Append("> ")
					.Append(t)
					.Append(" </color></mark>  ");
			}
		}

		private void SetBar(Bar b, float v, bool warn, float dt)
		{
			float num = Mathf.Clamp(v, 0f, 100f);
			b.shown = ((b.shown < 0f) ? num : Mathf.MoveTowards(b.shown, num, dt * 60f));
			b.fill.anchorMax = new Vector2(b.shown / 100f, 1f);
			b.value.text = Mathf.RoundToInt(num).ToString();
			float num2 = (warn ? (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 4f))) : 1f);
			b.label.color = (warn ? Color.Lerp(UI.Danger, Ink, 1f - num2) : Mute);
			b.value.color = (warn ? UI.Danger : Ink);
		}

		private static Vector3? HomeOf(GameManager gm, PlayerController me)
		{
			string localName = Raid.LocalName;
			Vector3? result = null;
			float num = float.MaxValue;
			foreach (Deployable item in Deployable.All)
			{
				if (!(item == null) && ((item.Kind == "armoire_outils" && item.IsAuthorized(localName)) || ((item.Kind == "lit" || item.Kind == "sac_couchage") && item.ownerId.Value == me.OwnerClientId)))
				{
					float num2 = Vector3.Distance(item.transform.position, me.transform.position);
					if (item.Kind == "armoire_outils")
					{
						num2 *= 0.5f;
					}
					if (num2 < num)
					{
						num = num2;
						result = item.transform.position;
					}
				}
			}
			return result;
		}

		private void UpdateDeath(GameManager gm, PlayerController me, PlayerStats st)
		{
			if (!deathShown)
			{
				deathShown = true;
				deathRoot.SetActive(value: true);
				mapRoot.SetActive(value: false);
				MapOpen = false;
				deathT = Time.time;
				string text = deathReason ?? st.DeathReason;
				deathTitle.text = ((text == "virus") ? "LE VIRUS A GAGNÉ" : "TU ES MORT");
				TMP_Text tMP_Text = deathCause;
				string text2;
				switch (text)
				{
				default:
					if (text.StartsWith("joueur:"))
					{
						text2 = "ABATTU PAR " + text.Substring(7).ToUpperInvariant();
						break;
					}
					goto case null;
				case null:
					text2 = "DÉVORÉ PAR LES INFECTÉS";
					break;
				case "noyade":
					text2 = "NOYÉ (PLUS D'AIR)";
					break;
				case "besoin":
					text2 = "FAIM OU SOIF";
					break;
				case "virus":
					text2 = "INFECTION À 100 %";
					break;
				}
				tMP_Text.text = text2;
				TMP_Text tMP_Text2 = deathBody;
				string text3;
				switch (text)
				{
				default:
					if (text.StartsWith("joueur:"))
					{
						text3 = "Méfie-toi des autres survivants : ils veulent ton sac. Cadenas et armoire à outils protègent ta base.";
						break;
					}
					goto case null;
				case null:
					text3 = "Construis une base solide, ferme les portes et prépare-toi avant chaque nuit de horde.";
					break;
				case "besoin":
					text3 = "Fouille les maisons et les épaves le jour, cueille, bois aux lacs et fais bouillir l'eau.";
					break;
				case "virus":
					text3 = "Tu es devenu l'un d'eux. Les inhibiteurs et les antibiotiques font redescendre la jauge.";
					break;
				}
				tMP_Text2.text = text3;
				deathStats[0].text = gm.Nights.ToString();
				deathStats[1].text = gm.Kills.ToString();
				deathStats[2].text = "<size=60%>LÀ OÙ TU ES TOMBÉ</size>";
			}
			float num = Mathf.Clamp01((Time.time - deathT) / 1.2f);
			deathTitle.characterSpacing = Mathf.Lerp(40f, 12f, 1f - (1f - num) * (1f - num));
			deathTitle.alpha = num;
			bool hasBed = gm.HasBed(me.OwnerClientId);
			bedButton.SetActive(hasBed);
			// un seul bouton : il se place au milieu
			coastButton.anchoredPosition = new Vector2(hasBed ? 0f : 240f, 0f);
		}

		private static string BiomeName(Biome b)
		{
			return b switch
			{
				Biome.Forest => "Forêt", 
				Biome.Prairie => "Prairie", 
				Biome.Arid => "Zone aride", 
				Biome.Snow => "Neige", 
				Biome.Marsh => "Marais", 
				Biome.Beach => "Plage", 
				_ => "Roche", 
			};
		}
	}
}
