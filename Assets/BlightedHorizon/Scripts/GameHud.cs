using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace BlightedHorizon
{
	/// <summary>
	/// Affichage en jeu. Rien n'a de panneau : textes et barres tiennent sur le décor par une ombre fine.
	/// Heure et objectif en haut à gauche, cap au centre, besoins en bas à gauche (visibles quand il le faut), arme en bas à droite.
	/// Cadre de 1920×1080 (voir UI.Echelle), marge de 40, lignes de 26.
	/// </summary>
	public class GameHud : MonoBehaviour
	{
		private const float Marge = 40f, Ligne = 26f, Boussole = 440f, Champ = 75f;

		private class Jauge
		{
			public CanvasGroup groupe;

			public RectTransform niveau;

			public TMP_Text valeur;

			// sous ce seuil la barre reste affichée ; pas = baisse qui la fait revenir un instant
			public float seuil, pas;

			public float montre = -1f, repere = -1f, jusqua;

			public int ecrit = int.MinValue;
		}

		private class FeedRow
		{
			public RawImage icon;

			public TMP_Text text;

			public CanvasGroup group;

			public string id;

			public int amount;

			public float t = -99f;
		}

		private class Lieu
		{
			public Poi poi;

			public TMP_Text nom;

			public int etat = -1;
		}

		private TMP_Text clockText, questText, placeText, chipsText, weaponName, ammoText, promptText, toastText, noiseLabel, progressText, hintText, perfText;

		private TMP_Text placeKicker, placeName, placeSub;

		private TMP_Text helpTitle, helpLeft, helpRight, helpFoot;

		private TMP_Text mapInfo, mapClose;

		private TMP_Text deathTitle, deathBody, deathCause;

		private TMP_Text[] deathStats;

		private Image flash, virus, dark, muzzle, dmgImg, condFillImg, questBar, ammoHalo, promptHalo;

		private CanvasGroup toastGroup, placeGroup, clockGroup, questGroup, compassGroup, lieuGroup, noiseGroup, hitGroup, crossGroup, armeGroup;

		private Canvas vitalCanvas;

		private RectTransform racine, mapPlayer, progressFill, progressRoot, noiseFill, condRoot, condFill, hit, dmgDir, objectif, coastButton;

		private readonly RectTransform[] crossLines = new RectTransform[5];

		private readonly Image[] hitImg = new Image[4];

		private readonly Graphic[] compassMarks = new Graphic[24];

		private CanvasRenderer objectifRendu;

		private GameObject mapRoot, deathRoot, helpRoot, hudRoot, bedButton;

		private RawImage mapImage;

		private Jauge health, hunger, thirst, stamina, infection;

		private readonly FeedRow[] feed = new FeedRow[6];

		private readonly List<Lieu> lieux = new List<Lieu>();

		private readonly List<TMP_Text> eventMarks = new List<TMP_Text>();

		private readonly StringBuilder sb = new StringBuilder(256);

		private static readonly Dictionary<string, string> upper = new Dictionary<string, string>();

		private int kClock = int.MinValue, kPlace = int.MinValue, kChips = int.MinValue, kWeapon = int.MinValue, kProg = int.MinValue, kNoise = int.MinValue;

		private string kQuest = "", lastPrompt;

		private float capVu = float.NaN, visee = -1f;

		private bool viseeArme, menuAvant, kit;

		private float toastT, flashA, muzzleA, helpT = 9f, hintT, placeT = -99f, lieuT = -99f, questT = -99f, armeT = -99f, hitT, deathT, deathNum, litT, dmgT, lentT, carteT;

		private bool helpChecked, helpForPad, deathShown, hitKill;

		private Vector3 dmgFrom;

		private Vector3? ciblePos;

		private string deathReason;

		private int perfN;

		private float perfSum, perfWorst, perfT;

		private readonly FrameTiming[] timings = new FrameTiming[1];

		private static readonly Vector2 HG = new Vector2(0f, 1f), HD = new Vector2(1f, 1f), BG = Vector2.zero, BD = new Vector2(1f, 0f), C5 = new Vector2(0.5f, 0.5f), HC = new Vector2(0.5f, 1f), BC = new Vector2(0.5f, 0f);

		// valeurs écrites en dur : une fonction de Unity n'est pas permise pendant la construction d'un composant
		private static readonly Color Vert = (Color)new Color32(0x8F, 0xC0, 0x7A, 0xFF), Piste = new Color(0f, 0f, 0f, 0.5f), Alerte = (Color)new Color32(0xF0, 0x70, 0x5C, 0xFF), Rougi = (Color)new Color32(0xF2, 0xB8, 0xAE, 0xFF);

		// teinte des mentions secondaires dans les textes composés
		private const string Gris = "<color=#D6DCD9>", Rouge = "<color=#F0705C>", Ambre = "<color=#F2CB5E>";

		public static GameHud I { get; private set; }

		public bool MapOpen { get; private set; }

		private static Color Ink => UI.Ink;

		private static Color Mute => UI.Mute;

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

		// --- briques

		private static RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
		{
			RectTransform r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
			r.SetParent(parent, worldPositionStays: false);
			r.anchorMin = aMin;
			r.anchorMax = aMax;
			r.pivot = pivot;
			r.anchoredPosition = pos;
			r.sizeDelta = size;
			return r;
		}

		private static Image Box(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color, Sprite sprite = null)
		{
			Image image = Rect(name, parent, aMin, aMax, pivot, pos, size).gameObject.AddComponent<Image>();
			image.color = color;
			image.raycastTarget = false;
			image.sprite = sprite;
			image.canvasRenderer.cullTransparentMesh = true;
			return image;
		}

		private static TMP_Text Text(string name, Transform parent, Vector2 ancre, Vector2 pivot, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align, bool display = false)
		{
			TextMeshProUGUI t = Rect(name, parent, ancre, ancre, pivot, pos, size).gameObject.AddComponent<TextMeshProUGUI>();
			t.fontSize = fontSize;
			t.color = color;
			t.alignment = align;
			t.raycastTarget = false;
			t.richText = true;
			t.textWrappingMode = TextWrappingModes.Normal;
			t.canvasRenderer.cullTransparentMesh = true;
			UI.Style(t, display);
			UI.Ombrer(t);
			return t;
		}

		private static void Ombre(Graphic g)
		{
			Shadow s = g.gameObject.AddComponent<Shadow>();
			s.effectColor = new Color(0f, 0f, 0f, 0.7f);
			s.effectDistance = new Vector2(1f, -1f);
		}

		// tache d'ombre sans bord derrière un bloc de texte : invisible la nuit, elle le détache d'un ciel blanc ou de la neige
		private static Image Halo(Transform parent, Vector2 ancre, Vector2 centre, Vector2 taille, float force)
		{
			return Box("Ombre", parent, ancre, ancre, C5, centre, taille, new Color(0f, 0f, 0f, force), UI.Soft);
		}

		private static CanvasGroup Groupe(RectTransform r, float alpha)
		{
			CanvasGroup g = r.gameObject.AddComponent<CanvasGroup>();
			g.interactable = false;
			g.blocksRaycasts = false;
			g.alpha = alpha;
			return g;
		}

		// calque à part : ce qui bouge à chaque image n'oblige pas à refaire tout l'affichage
		private static Canvas Calque(RectTransform r)
		{
			Canvas c = r.gameObject.AddComponent<Canvas>();
			c.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
			return c;
		}

		private static void Fondu(CanvasGroup g, float cible, float pas)
		{
			if (g.alpha != cible)
			{
				g.alpha = Mathf.MoveTowards(g.alpha, cible, pas);
			}
		}

		// un voile plein écran invisible est éteint, pas dessiné pour rien
		private static void Voile(Image v, float a)
		{
			bool vu = a > 0.004f;
			if (v.enabled != vu)
			{
				v.enabled = vu;
			}
			if (vu && v.color.a != a)
			{
				v.color = UI.Alpha(v.color, a);
			}
		}

		private static Jauge Barre(Transform parent, string nom, int rang, Color couleur, float epaisseur, float seuil, float pas)
		{
			RectTransform r = Rect("Jauge " + nom, parent, BG, BG, BG, new Vector2(0f, rang * Ligne), new Vector2(270f, 24f));
			Jauge j = new Jauge { seuil = seuil, pas = pas, groupe = Groupe(r, 0f) };
			Halo(r, new Vector2(0f, 0.5f), new Vector2(130f, 0f), new Vector2(400f, 66f), 0.2f);
			TMP_Text t = Text("Nom", r, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(92f, 24f), 16f, Ink, TextAlignmentOptions.MidlineLeft, display: true);
			t.text = nom;
			t.characterSpacing = 3f;
			t.textWrappingMode = TextWrappingModes.NoWrap;
			RectTransform fond = Box("Piste", r, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(92f, 0f), new Vector2(134f, epaisseur + 4f), Piste).rectTransform;
			RectTransform course = Rect("Course", fond, Vector2.zero, Vector2.one, C5, Vector2.zero, new Vector2(-4f, -4f));
			j.niveau = Box("Niveau", course, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, couleur).rectTransform;
			j.valeur = Text("Valeur", r, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(236f, 0f), new Vector2(40f, 24f), 18f, Ink, TextAlignmentOptions.MidlineLeft, display: true);
			return j;
		}

		private void Build()
		{
			GameObject go = new GameObject("Interface", typeof(RectTransform));
			go.transform.SetParent(transform, worldPositionStays: false);
			Canvas canvas = go.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = 10;
			UI.Echelle(go.AddComponent<CanvasScaler>());
			go.AddComponent<GraphicRaycaster>();
			racine = (RectTransform)go.transform;
			dark = Box("VignetteStress", racine, BG, HD, C5, Vector2.zero, Vector2.zero, Color.clear, UI.Vignette);
			virus = Box("VignetteInfection", racine, BG, HD, C5, Vector2.zero, Vector2.zero, UI.Alpha(Palette.Virus, 0f), UI.Vignette);
			flash = Box("FlashDegats", racine, BG, HD, C5, Vector2.zero, Vector2.zero, new Color(0.7f, 0.08f, 0.05f, 0f), UI.Vignette);
			muzzle = Box("FlashTir", racine, BG, HD, C5, Vector2.zero, Vector2.zero, new Color(1f, 0.9f, 0.7f, 0f));
			RectTransform hud = Rect("Hud", racine, BG, HD, C5, Vector2.zero, Vector2.zero);
			hudRoot = hud.gameObject;
			BuildCap(hud);
			BuildHaut(hud);
			BuildBas(hud);
			BuildCentre(hud);
			BuildAnnonces();
			BuildAide();
			BuildCarte();
			BuildMort();
		}

		private void BuildCap(Transform hud)
		{
			RectTransform b = Rect("Boussole", hud, HC, HC, HC, new Vector2(0f, -26f), new Vector2(Boussole, 28f));
			Calque(b);
			compassGroup = Groupe(b, 1f);
			Halo(b, C5, Vector2.zero, new Vector2(Boussole + 160f, 110f), 0.18f);
			string[] caps = new string[8] { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };
			for (int k = 0; k < 24; k++)
			{
				if (k % 3 == 0)
				{
					TMP_Text t = Text("Cap " + caps[k / 3], b, C5, C5, Vector2.zero, new Vector2(44f, 28f), (k % 6 == 0) ? 22f : 17f, Ink, TextAlignmentOptions.Center, display: true);
					t.text = caps[k / 3];
					compassMarks[k] = t;
				}
				else
				{
					Image i = Box("Graduation " + k * 15, b, C5, C5, C5, Vector2.zero, new Vector2(2f, 7f), Ink);
					Ombre(i);
					compassMarks[k] = i;
				}
			}
			Image milieu = Box("Repère", b, HC, HC, HC, new Vector2(0f, 8f), new Vector2(2f, 8f), UI.Accent);
			Ombre(milieu);
			Image o = Box("Objectif", b, BC, BC, C5, new Vector2(0f, -8f), new Vector2(9f, 9f), UI.Accent);
			o.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
			Ombre(o);
			objectif = o.rectTransform;
			objectifRendu = o.canvasRenderer;
			objectif.gameObject.SetActive(value: false);
			RectTransform l = Rect("Lieu", hud, HC, HC, HC, new Vector2(0f, -72f), new Vector2(700f, 26f));
			lieuGroup = Groupe(l, 0f);
			Halo(l, C5, Vector2.zero, new Vector2(620f, 90f), 0.18f);
			placeText = Text("Nom", l, HC, HC, Vector2.zero, new Vector2(700f, 26f), 19f, Ink, TextAlignmentOptions.Top);
			RectTransform n = Rect("Bruit", hud, HC, HC, HC, new Vector2(0f, -100f), new Vector2(120f, 26f));
			noiseGroup = Groupe(n, 0f);
			noiseLabel = Text("Portée", n, HC, HC, Vector2.zero, new Vector2(160f, 20f), 16f, Ink, TextAlignmentOptions.Top, display: true);
			RectTransform fond = Box("Piste", n, BC, BC, BC, Vector2.zero, new Vector2(120f, 4f), Piste).rectTransform;
			noiseFill = Box("Niveau", fond, BG, HG, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, -2f), Ink).rectTransform;
		}

		private void BuildHaut(Transform hud)
		{
			RectTransform h = Rect("Repères", hud, HG, HG, HG, Vector2.zero, new Vector2(520f, 140f));
			clockGroup = Groupe(h, 1f);
			Halo(h, HG, new Vector2(230f, -70f), new Vector2(820f, 260f), 0.24f);
			clockText = Text("Heure", h, HG, HG, new Vector2(Marge, -26f), new Vector2(520f, 36f), 30f, Ink, TextAlignmentOptions.TopLeft, display: true);
			clockText.textWrappingMode = TextWrappingModes.NoWrap;
			questText = Text("Objectif", h, HG, HG, new Vector2(Marge + 14f, -72f), new Vector2(640f, 60f), 19f, Ink, TextAlignmentOptions.TopLeft);
			questText.lineSpacing = 4f;
			questGroup = Groupe(questText.rectTransform, 0f);
			questBar = Box("Trait", questText.rectTransform, HG, HG, HG, new Vector2(-14f, -1f), new Vector2(3f, 46f), UI.Accent);
			perfText = Text("Performances", hud, HD, HD, new Vector2(-Marge, -26f), new Vector2(640f, 120f), 18f, Ink, TextAlignmentOptions.TopRight, display: true);
			perfText.gameObject.SetActive(value: false);
		}

		private void BuildBas(Transform hud)
		{
			RectTransform v = Rect("Besoins", hud, BG, BG, BG, new Vector2(Marge, 28f), new Vector2(270f, 5f * Ligne));
			vitalCanvas = Calque(v);
			stamina = Barre(v, "ENDURANCE", 0, Palette.Hex("D9DEDB"), 3f, 96f, 999f);
			thirst = Barre(v, "SOIF", 1, Palette.Hex("78AEC2"), 4f, 35f, 5f);
			hunger = Barre(v, "FAIM", 2, Palette.Hex("D0A24C"), 4f, 35f, 5f);
			health = Barre(v, "SANTÉ", 3, Palette.Hex("C94E3C"), 6f, 70f, 1f);
			infection = Barre(v, "INFECTION", 4, Palette.Hex("A98AD8"), 4f, -1f, 2f);
			chipsText = Text("États", v, HG, BG, new Vector2(0f, 6f), new Vector2(520f, 26f), 18f, Ink, TextAlignmentOptions.BottomLeft, display: true);
			chipsText.characterSpacing = 3f;
			RectTransform a = Rect("Arme", hud, BD, BD, BD, new Vector2(-Marge, 28f), new Vector2(420f, 90f));
			ammoHalo = Halo(a, BD, new Vector2(-60f, 30f), new Vector2(320f, 170f), 0.24f);
			ammoText = Text("Munitions", a, BD, BD, Vector2.zero, new Vector2(300f, 48f), 42f, Ink, TextAlignmentOptions.BottomRight, display: true);
			ammoText.textWrappingMode = TextWrappingModes.NoWrap;
			weaponName = Text("Nom", a, BD, BD, Vector2.zero, new Vector2(420f, 26f), 20f, Ink, TextAlignmentOptions.BottomRight, display: true);
			weaponName.characterSpacing = 3f;
			weaponName.textWrappingMode = TextWrappingModes.NoWrap;
			weaponName.overflowMode = TextOverflowModes.Ellipsis;
			armeGroup = Groupe(weaponName.rectTransform, 0f);
			condRoot = Box("État", weaponName.rectTransform, BD, BD, BD, new Vector2(0f, -10f), new Vector2(120f, 6f), Piste).rectTransform;
			RectTransform course = Rect("Course", condRoot, Vector2.zero, Vector2.one, C5, Vector2.zero, new Vector2(-2f, -2f));
			condFillImg = Box("Niveau", course, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, Vert);
			condFill = condFillImg.rectTransform;
			RectTransform butin = Rect("Butin", hud, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-Marge, -40f), new Vector2(360f, 210f));
			for (int l = 0; l < feed.Length; l++)
			{
				RectTransform r = Rect("Ligne " + l, butin, BD, BD, BD, new Vector2(0f, l * 36f), new Vector2(360f, 32f));
				FeedRow f = new FeedRow { group = Groupe(r, 0f) };
				f.icon = Rect("Icône", r, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(30f, 30f)).gameObject.AddComponent<RawImage>();
				f.icon.raycastTarget = false;
				f.text = Text("Texte", r, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(320f, 32f), 19f, Ink, TextAlignmentOptions.MidlineRight, display: true);
				feed[l] = f;
			}
		}

		private void BuildCentre(Transform hud)
		{
			RectTransform v = Rect("Viseur", hud, C5, C5, C5, Vector2.zero, new Vector2(80f, 80f));
			crossGroup = Groupe(v, 1f);
			for (int m = 0; m < 5; m++)
			{
				Vector2 taille = (m == 4) ? new Vector2(3f, 3f) : ((m % 2 == 0) ? new Vector2(2f, 8f) : new Vector2(8f, 2f));
				Image i = Box((m == 4) ? "Point" : ("Trait " + m), v, C5, C5, C5, Vector2.zero, taille, new Color(1f, 1f, 1f, 0.85f));
				Ombre(i);
				crossLines[m] = i.rectTransform;
				i.gameObject.SetActive(m == 4);
			}
			hit = Rect("Touche", hud, C5, C5, C5, Vector2.zero, new Vector2(60f, 60f));
			hitGroup = Groupe(hit, 0f);
			for (int n = 0; n < 4; n++)
			{
				Quaternion q = Quaternion.Euler(0f, 0f, 45f + n * 90f);
				hitImg[n] = Box("X" + n, hit, C5, C5, C5, q * Vector3.up * 13f, new Vector2(2f, 10f), Color.white);
				hitImg[n].rectTransform.localRotation = q;
			}
			dmgDir = Rect("Direction des dégâts", hud, C5, C5, C5, Vector2.zero, new Vector2(10f, 10f));
			dmgImg = Box("Arc", dmgDir, C5, C5, C5, new Vector2(0f, 150f), new Vector2(190f, 26f), new Color(0.85f, 0.15f, 0.1f, 0f), UI.Soft);
			dmgImg.enabled = false;
			promptHalo = Halo(hud, C5, new Vector2(0f, -124f), new Vector2(760f, 120f), 0.2f);
			promptHalo.enabled = false;
			promptText = Text("Invite", hud, C5, C5, new Vector2(0f, -124f), new Vector2(1200f, 80f), 23f, Ink, TextAlignmentOptions.Center);
			promptText.lineSpacing = 10f;
			progressRoot = Rect("Progression", hud, C5, C5, C5, new Vector2(0f, -178f), new Vector2(220f, 34f));
			progressText = Text("Texte", progressRoot, HC, HC, Vector2.zero, new Vector2(500f, 24f), 18f, Ink, TextAlignmentOptions.Top, display: true);
			progressText.characterSpacing = 3f;
			RectTransform fond = Box("Piste", progressRoot, BC, BC, BC, Vector2.zero, new Vector2(220f, 7f), Piste).rectTransform;
			RectTransform course = Rect("Course", fond, Vector2.zero, Vector2.one, C5, Vector2.zero, new Vector2(-4f, -4f));
			progressFill = Box("Niveau", course, BG, HG, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, UI.Accent).rectTransform;
			progressRoot.gameObject.SetActive(value: false);
		}

		private void BuildAnnonces()
		{
			RectTransform avis = Rect("Annonce", racine, HC, HC, HC, new Vector2(0f, -134f), new Vector2(1100f, 90f));
			toastGroup = Groupe(avis, 0f);
			Halo(avis, HC, new Vector2(0f, -24f), new Vector2(900f, 150f), 0.24f);
			toastText = Text("Texte", avis, HC, HC, Vector2.zero, new Vector2(1100f, 90f), 25f, Ink, TextAlignmentOptions.Top);
			toastText.lineSpacing = 6f;
			// au-dessus du sac : « il manque du bois » se lit pendant qu'on fabrique
			Canvas devant = Calque(avis);
			devant.overrideSorting = true;
			devant.sortingOrder = 30;
			RectTransform r = Rect("TitreLieu", racine, HC, HC, HC, new Vector2(0f, -210f), new Vector2(1100f, 130f));
			placeGroup = Groupe(r, 0f);
			placeKicker = Text("Mention", r, HC, HC, Vector2.zero, new Vector2(1100f, 24f), 17f, UI.Accent, TextAlignmentOptions.Top, display: true);
			placeKicker.characterSpacing = 8f;
			placeName = Text("Nom", r, HC, HC, new Vector2(0f, -24f), new Vector2(1100f, 60f), 46f, Ink, TextAlignmentOptions.Top, display: true);
			placeName.characterSpacing = 5f;
			placeSub = Text("Sous", r, HC, HC, new Vector2(0f, -84f), new Vector2(1100f, 28f), 19f, Ink, TextAlignmentOptions.Top);
			// rappel discret des touches principales (l'aide complète ne s'ouvre seule qu'à la première partie)
			hintText = Text("Rappel des touches", racine, BC, BC, new Vector2(0f, 104f), new Vector2(1100f, 30f), 19f, Ink, TextAlignmentOptions.Bottom);
			hintText.alpha = 0f;
		}

		private void BuildAide()
		{
			RectTransform a = Box("Aide", racine, C5, C5, C5, new Vector2(0f, 10f), new Vector2(1180f, 520f), new Color(0.03f, 0.04f, 0.045f, 0.9f)).rectTransform;
			helpRoot = a.gameObject;
			Box("Trait", a, HG, HD, HG, Vector2.zero, new Vector2(0f, 2f), UI.Accent);
			helpTitle = Text("Titre", a, HG, HG, new Vector2(40f, -28f), new Vector2(1100f, 90f), 20f, Ink, TextAlignmentOptions.TopLeft);
			helpLeft = Text("Colonne 1", a, HG, HG, new Vector2(40f, -128f), new Vector2(500f, 300f), 20f, Ink, TextAlignmentOptions.TopLeft);
			helpRight = Text("Colonne 2", a, HG, HG, new Vector2(560f, -128f), new Vector2(590f, 300f), 20f, Ink, TextAlignmentOptions.TopLeft);
			helpLeft.lineSpacing = helpRight.lineSpacing = 24f;
			helpFoot = Text("Notes", a, BG, BG, new Vector2(40f, 26f), new Vector2(1100f, 60f), 18f, Mute, TextAlignmentOptions.BottomLeft);
			helpRoot.SetActive(value: false);
		}

		private void BuildCarte()
		{
			RectTransform c = Box("Carte", racine, BG, HD, C5, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.035f, 0.86f)).rectTransform;
			mapRoot = c.gameObject;
			Calque(c);
			mapImage = Rect("ImageCarte", c, C5, C5, C5, Vector2.zero, new Vector2(900f, 900f)).gameObject.AddComponent<RawImage>();
			mapImage.raycastTarget = false;
			Text("Titre", c, HG, HG, new Vector2(48f, -44f), new Vector2(380f, 50f), 40f, Ink, TextAlignmentOptions.TopLeft, display: true).text = "CARTE";
			Text("Légende", c, HG, HG, new Vector2(48f, -100f), new Vector2(380f, 60f), 19f, Mute, TextAlignmentOptions.TopLeft).text = "Les lieux se révèlent quand tu t'en approches.";
			for (int k = 0; k < 2; k++)
			{
				Box("Losange " + k, c, HG, HG, C5, new Vector2(56f, -176f - k * 30f), new Vector2(12f, 12f), (k == 0) ? UI.Accent : UI.Danger).rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
				Text("Sens " + k, c, HG, new Vector2(0f, 0.5f), new Vector2(80f, -176f - k * 30f), new Vector2(330f, 28f), 19f, Ink, TextAlignmentOptions.MidlineLeft).text = (k == 0) ? "Abri du camp" : "Lieu à fouiller";
			}
			mapInfo = Text("Objectifs", c, HG, HG, new Vector2(48f, -250f), new Vector2(380f, 560f), 20f, Ink, TextAlignmentOptions.TopLeft);
			mapInfo.lineSpacing = 6f;
			mapClose = Text("Fermer", c, BG, BG, new Vector2(48f, 40f), new Vector2(380f, 30f), 20f, Ink, TextAlignmentOptions.BottomLeft);
			mapRoot.SetActive(value: false);
		}

		private void BuildMort()
		{
			Image fond = Box("EcranMort", racine, BG, HD, C5, Vector2.zero, Vector2.zero, new Color(0.05f, 0.01f, 0.01f, 0.88f));
			fond.raycastTarget = true;
			deathRoot = fond.gameObject;
			Transform d = deathRoot.transform;
			Box("Halo", d, BG, HD, C5, Vector2.zero, Vector2.zero, new Color(0.6f, 0.05f, 0.03f, 0.35f), UI.Vignette);
			deathTitle = Text("Titre", d, C5, C5, new Vector2(0f, 190f), new Vector2(1300f, 120f), 96f, Palette.Hex("E8D8D4"), TextAlignmentOptions.Center, display: true);
			deathCause = Text("Cause", d, C5, C5, new Vector2(0f, 104f), new Vector2(1200f, 40f), 26f, Palette.Hex("F0705C"), TextAlignmentOptions.Center, display: true);
			deathCause.characterSpacing = 5f;
			deathBody = Text("Texte", d, C5, C5, new Vector2(0f, 46f), new Vector2(1000f, 70f), 22f, Ink, TextAlignmentOptions.Center);
			deathStats = new TMP_Text[3];
			string[] noms = new string[3] { "NUITS SURVÉCUES", "INFECTÉS TUÉS", "TON SAC" };
			for (int k = 0; k < 3; k++)
			{
				RectTransform r = Rect("Bilan " + k, d, C5, C5, C5, new Vector2(-300 + k * 300, -84f), new Vector2(270f, 100f));
				Box("Trait", r, HG, HD, HG, Vector2.zero, new Vector2(0f, 2f), new Color(0.85f, 0.27f, 0.18f, 0.9f));
				deathStats[k] = Text("Valeur", r, HC, HC, new Vector2(0f, -10f), new Vector2(260f, 60f), 46f, Ink, TextAlignmentOptions.Top, display: true);
				Text("Nom", r, BC, BC, new Vector2(0f, 6f), new Vector2(260f, 24f), 17f, Mute, TextAlignmentOptions.Bottom, display: true).text = noms[k];
			}
			RectTransform b = Rect("Boutons", d, C5, C5, C5, new Vector2(0f, -230f), new Vector2(940f, 64f));
			coastButton = (RectTransform)UI.Button(b, "Côte", "RÉAPPARAÎTRE SUR LA CÔTE", new Vector2(0f, 0f), new Vector2(460f, 64f), primary: false, () =>
			{
				Respawn(bed: false);
			}).transform;
			bedButton = UI.Button(b, "Lit", "RÉAPPARAÎTRE SUR MON LIT", new Vector2(480f, 0f), new Vector2(460f, 64f), primary: true, () =>
			{
				Respawn(bed: true);
			}).gameObject;
			deathRoot.SetActive(value: false);
		}

		// --- carte

		private void BuildMapMarkers(GameManager gm)
		{
			// nouvelle île sans quitter la scène : on repart de la carte nue
			foreach (Transform t in mapImage.transform)
			{
				Destroy(t.gameObject);
			}
			lieux.Clear();
			eventMarks.Clear();
			mapImage.texture = gm.world.MapTexture;
			RectTransform carte = mapImage.rectTransform;
			float size = gm.world.size;
			foreach (Poi poi in gm.world.Pois)
			{
				Vector2 a = new Vector2(poi.position.x / size + 0.5f, poi.position.z / size + 0.5f);
				Box("Lieu_" + poi.id, carte, a, a, C5, Vector2.zero, new Vector2(13f, 13f), (poi.id == "camp") ? UI.Accent : UI.Danger).rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
				lieux.Add(new Lieu
				{
					poi = poi,
					nom = Text("Nom_" + poi.id, carte, a, BC, new Vector2(0f, 10f), new Vector2(300f, 26f), 18f, Ink, TextAlignmentOptions.Bottom, display: true)
				});
			}
			mapPlayer = Box("Joueur", carte, BG, BG, new Vector2(0.5f, 0.3f), Vector2.zero, new Vector2(10f, 22f), Color.white).rectTransform;
			Ombre(mapPlayer.GetComponent<Image>());
		}

		private void UpdateMap(GameManager gm, PlayerController me)
		{
			if (mapPlayer == null || mapImage.texture != gm.world.MapTexture)
			{
				BuildMapMarkers(gm);
				carteT = 0f;
			}
			float size = gm.world.size;
			Vector3 p = me.transform.position;
			mapPlayer.anchorMin = mapPlayer.anchorMax = new Vector2(p.x / size + 0.5f, p.z / size + 0.5f);
			mapPlayer.localEulerAngles = new Vector3(0f, 0f, 0f - me.Yaw);
			if (Time.unscaledTime < carteT)
			{
				return;
			}
			carteT = Time.unscaledTime + 0.5f;
			Vector2 place = racine.rect.size;
			// la carte garde la place de la colonne de gauche, même avec une grande interface
			float cote = Mathf.Min(900f, place.y - 80f, place.x - 500f);
			mapImage.rectTransform.sizeDelta = new Vector2(cote, cote);
			mapImage.rectTransform.anchoredPosition = new Vector2(Mathf.Max(0f, 460f + cote * 0.5f - place.x * 0.5f), 0f);
			foreach (Lieu l in lieux)
			{
				int etat = (l.poi.id == "camp") ? 2 : (l.poi.discovered ? 1 : 0);
				if (etat != l.etat)
				{
					l.etat = etat;
					l.nom.text = (etat == 2) ? "ABRI" : ((etat == 1) ? Upper(l.poi.displayName) : "?");
				}
			}
			int n = 0;
			foreach (Deployable d in Deployable.All)
			{
				if (d != null && (d.Kind == "largage" || (d.Kind == "caisse_verrouillee" && d.Hacking)))
				{
					bool largage = d.Kind == "largage";
					Repere(n++, d.transform.position, size, largage ? "LARGAGE\n▼" : "CAISSE EN OUVERTURE\n▼", largage ? UI.Accent : UI.Danger, 0f);
				}
			}
			foreach ((Vector3 pos, string nom) in Quetes.Points())
			{
				Repere(n++, pos, size, "●\n" + Upper(nom), UI.Accent, 1f);
			}
			Vector3? home = HomeOf(gm, me);
			if (home.HasValue)
			{
				Repere(n++, home.Value, size, "■\nBASE", Ink, 1f);
			}
			for (; n < eventMarks.Count; n++)
			{
				eventMarks[n].gameObject.SetActive(value: false);
			}
			string quetes = Quetes.Lignes();
			sb.Clear().Append("<b>OBJECTIFS</b>\n").Append((quetes.Length > 0) ? quetes : (Gris + "Aucun. Parle aux habitants des camps.</color>"));
			sb.Append("\n\n<b>BILAN</b>\n").Append(Gris).Append("Nuits survécues :</color>  ").Append(gm.Nights).Append('\n').Append(Gris).Append("Infectés tués :</color>  ").Append(gm.Kills);
			if (gm.Players.Count > 1)
			{
				sb.Append('\n').Append(Gris).Append("Survivants :</color>  ").Append(gm.Players.Count);
			}
			mapInfo.text = UI.Fr(sb.ToString());
		}

		// pivot : 0 = la pointe du bas touche l'endroit, 1 = le signe du haut est dessus
		private void Repere(int n, Vector3 pos, float size, string texte, Color couleur, float pivot)
		{
			if (n >= eventMarks.Count)
			{
				eventMarks.Add(Text("Événement", mapImage.rectTransform, C5, C5, Vector2.zero, new Vector2(300f, 48f), 17f, couleur, TextAlignmentOptions.Center, display: true));
			}
			TMP_Text t = eventMarks[n];
			RectTransform r = t.rectTransform;
			r.anchorMin = r.anchorMax = new Vector2(pos.x / size + 0.5f, pos.z / size + 0.5f);
			r.pivot = new Vector2(0.5f, pivot);
			r.anchoredPosition = new Vector2(0f, (pivot > 0.5f) ? 10f : -4f);
			t.alignment = (pivot > 0.5f) ? TextAlignmentOptions.Top : TextAlignmentOptions.Bottom;
			t.gameObject.SetActive(value: true);
			t.text = texte;
			t.color = couleur;
		}

		// --- appels du jeu

		public void Toast(string msg, float duration = 3f)
		{
			if (!string.IsNullOrEmpty(msg))
			{
				toastText.text = UI.Fr(msg);
				toastText.color = (msg.IndexOf("horde", System.StringComparison.OrdinalIgnoreCase) >= 0) ? Rougi : Ink;
				toastT = duration;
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
			carteT = 0f;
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
			placeName.text = Upper(name);
			placeSub.text = UI.Fr(sub);
			placeT = Time.time;
		}

		public void Pickup(string id, int amount)
		{
			ItemDef def = Items.Get(id);
			if (def == null)
			{
				return;
			}
			foreach (FeedRow f in feed)
			{
				if (f.id == id && Time.time - f.t < 3f)
				{
					f.amount += amount;
					f.t = Time.time;
					RowText(f, def);
					return;
				}
			}
			for (int n = feed.Length - 1; n > 0; n--)
			{
				feed[n].id = feed[n - 1].id;
				feed[n].amount = feed[n - 1].amount;
				feed[n].t = feed[n - 1].t;
				feed[n].icon.texture = feed[n - 1].icon.texture;
				feed[n].text.text = feed[n - 1].text.text;
			}
			FeedRow premier = feed[0];
			premier.id = id;
			premier.amount = amount;
			premier.t = Time.time;
			premier.icon.texture = IconFactory.Get(id);
			RowText(premier, def);
		}

		private static void RowText(FeedRow r, ItemDef d)
		{
			r.text.text = d.name + "  " + Ambre + "+" + r.amount + "</color>";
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

		// --- aide : deux colonnes, la touche à gauche, ce qu'elle fait à droite

		private void TextesAide(bool pad)
		{
			helpForPad = pad;
			int nuits = (GameManager.I != null && GameManager.I.settings != null) ? GameManager.I.settings.hordeEvery : 3;
			helpTitle.text = "<size=170%><b>" + (pad ? "COMMANDES DE LA MANETTE" : "COMMANDES") + "</b></size>\n" + Gris + "Récolte, fabrique, bâtis ta base et protège-la avec une armoire à outils. Toutes les " + nuits + " nuits, une horde marche sur toi.</color>";
			string L(string touche, string effet) => UI.Touche(touche) + "<pos=" + (pad ? 160 : 140) + ">" + effet + "\n";
			if (pad)
			{
				helpLeft.text = L("STICK GAUCHE", "Se déplacer") + L("STICK DROIT", "Regarder") + L("L3", "Courir") + L("R3", "Changer de vue") + L(GameInput.South, "Sauter, grimper") + L(GameInput.East, "S'accroupir, fermer un menu") + L(GameInput.Start, "Pause et réglages") + L(GameInput.Select, "Cette aide");
				helpRight.text = L(GameInput.RT, "Utiliser, tirer, frapper " + Gris + "(maintenir : coup chargé)</color>") + L(GameInput.LT, "Viser, repousser") + L(GameInput.LB + " / " + GameInput.RB, "Changer d'objet") + L(GameInput.West, "Fouiller, parler, recharger " + Gris + "(maintenir : munition)</color>") + L(GameInput.North, "Ramasser, démolir " + Gris + "(maintenir : lampe)</color>") + L("▲", "Sac " + Gris + "(maintenir : carte)</color>") + L("▼", "Fabrication");
				helpFoot.text = "Dans le sac, la croix directionnelle passe d'une case à l'autre, le stick gauche déplace le curseur, le stick droit fait défiler.";
				hintText.text = UI.Touche(GameInput.Select) + "  aide      " + UI.Touche("▲") + "  sac      " + UI.Touche("▼") + "  fabrication      " + UI.Touche(GameInput.Start) + "  réglages";
				mapClose.text = UI.Touche(GameInput.East) + "  Fermer";
			}
			else
			{
				helpLeft.text = L("Z Q S D", "Se déplacer") + L("MAJ", "Courir") + L("C", "S'accroupir") + L("ESPACE", "Sauter, grimper") + L("V", "Changer de vue") + L("F", "Lampe") + L("M", "Carte") + L("H", "Cette aide");
				helpRight.text = L("1 à 6", "Objet en main") + L("CLIC", "Utiliser, tirer, frapper " + Gris + "(maintenir : coup chargé)</color>") + L("CLIC DROIT", "Viser, repousser") + L("R · T", "Recharger · changer de munition") + L("E", "Fouiller, parler, ouvrir") + L("X", "Ramasser, démolir") + L("TAB", "Sac et fabrication") + L("ÉCHAP", "Pause et réglages");
				helpFoot.text = UI.Fr("F3 : performances · F11 : photo 8K · en pause, C : mode créatif, S : survie\nUne manette branchée est reconnue automatiquement.");
				hintText.text = UI.Touche("H") + "  aide      " + UI.Touche("TAB") + "  sac et fabrication      " + UI.Touche("M") + "  carte      " + UI.Touche("ÉCHAP") + "  réglages";
				mapClose.text = UI.Touche("M") + "  Fermer";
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

		// --- chaque image

		private void Update()
		{
			GameManager gm = GameManager.I;
			PlayerController me = (gm != null) ? gm.LocalPlayer : null;
			if (gm == null || !gm.Ready || me == null || Cinematique.Active)
			{
				hudRoot.SetActive(value: false);
				helpRoot.SetActive(value: false);
				deathRoot.SetActive(value: false);
				if (MapOpen)
				{
					ToggleMap();
				}
				toastGroup.alpha = 0f;
				placeGroup.alpha = 0f;
				hintText.alpha = 0f;
				capVu = float.NaN;
				return;
			}
			float dt = Time.deltaTime;
			PlayerStats stats = me.Stats;
			bool isDead = stats.IsDead;
			bool sac = InventoryUI.I != null && InventoryUI.I.IsOpen;
			bool pause = GraphicsOptions.I != null && GraphicsOptions.I.IsOpen;
			bool menu = sac || pause || Documents.Ouvert;
			if (!InventoryUI.Typing)
			{
				if (GameInput.Down(Act.Help))
				{
					helpT = helpRoot.activeSelf ? 0f : 9999f;
				}
				if (GameInput.Down(Act.Map) && !isDead && !sac && !Documents.Ouvert)
				{
					ToggleMap();
				}
				if (GameInput.Down(Act.Perf))
				{
					perfText.gameObject.SetActive(!perfText.gameObject.activeSelf);
				}
			}
			if (!kit || GameInput.UsingPad != helpForPad)
			{
				kit = true;
				TextesAide(GameInput.UsingPad);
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
			if (helpT > 0f && helpT < 9000f)
			{
				helpT -= dt;
			}
			helpRoot.SetActive(helpT > 0f && !isDead && !pause);
			hintT -= dt;
			float ha = (helpRoot.activeSelf || isDead || menu || MapOpen) ? 0f : (Mathf.Clamp01(hintT / 1.5f) * Mathf.Clamp01((10f - hintT) * 2f));
			if (hintText.alpha != ha)
			{
				hintText.alpha = ha;
			}
			hudRoot.SetActive(!isDead);
			toastT -= dt;
			Fondu(toastGroup, (toastT > 0f) ? 1f : 0f, dt * 4f);
			float depuis = Time.time - placeT;
			placeGroup.alpha = menu ? 0f : ((depuis < 0.6f) ? (depuis / 0.6f) : ((depuis < 3.6f) ? 1f : Mathf.Clamp01(1f - (depuis - 3.6f) / 1.2f)));
			flashA = Mathf.MoveTowards(flashA, 0f, dt * 2.2f);
			muzzleA = Mathf.MoveTowards(muzzleA, 0f, dt * 3f);
			Voile(flash, flashA);
			Voile(muzzle, muzzleA);
			Voile(virus, isDead ? 0f : (Mathf.Clamp01((stats.infection - 45f) / 55f) * (0.5f + Mathf.Sin(Time.time * 3f) * 0.1f)));
			Voile(dark, isDead ? 0f : (Mathf.Clamp01(stats.stress / 100f) * 0.7f + Mathf.Clamp01((30f - stats.health) / 30f) * 0.4f));
			if (isDead)
			{
				capVu = float.NaN;
				UpdateDeath(gm, me, stats);
				return;
			}
			if (deathRoot.activeSelf)
			{
				HideDeath();
			}
			if (Time.unscaledTime >= lentT)
			{
				lentT = Time.unscaledTime + 0.25f;
				UpdateLent(gm, me, stats);
			}
			float vite = Time.unscaledDeltaTime * 6f;
			Fondu(clockGroup, menu ? 0f : 0.95f, vite);
			Fondu(questGroup, (menu || kQuest.Length == 0) ? 0f : ((Time.time - questT < 12f) ? 1f : 0.9f), (Time.time - questT < 1f || menu) ? vite : dt);
			Fondu(compassGroup, menu ? 0f : 1f, vite);
			Fondu(lieuGroup, (!menu && Time.time - lieuT < 6f && depuis > 5f) ? 1f : 0f, dt * 2f);
			UpdateCap(me);
			UpdateBruit(dt, menu);
			UpdateBesoins(stats, dt, sac);
			UpdateArme(me, dt, menu);
			UpdateCentre(me, dt);
			for (int k = 0; k < feed.Length; k++)
			{
				FeedRow f = feed[k];
				float age = Time.time - f.t;
				float a = (f.id == null) ? 0f : ((age < 0.15f) ? (age / 0.15f) : Mathf.Clamp01(1f - (age - 3.2f) / 0.8f));
				if (f.group.alpha != a)
				{
					f.group.alpha = a;
				}
			}
			if (MapOpen)
			{
				UpdateMap(gm, me);
			}
		}

		// quatre fois par seconde : ce qui se compose en texte et ne change qu'à la minute
		private void UpdateLent(GameManager gm, PlayerController me, PlayerStats stats)
		{
			DayNightCycle cycle = gm.cycle;
			Vector3 p = me.transform.position;
			bool nuit = cycle.IsNight;
			int minute = Mathf.FloorToInt(cycle.Hours * 60f);
			int horde = gm.NextHordeDay(cycle.day);
			bool ceSoir = horde == cycle.day;
			int vivants = (ceSoir && nuit) ? gm.AliveInfected : 0;
			int kc = (((minute * 397) ^ cycle.day) * 397 ^ horde) * 397 ^ (vivants * 2 + (nuit ? 1 : 0));
			if (kc != kClock)
			{
				kClock = kc;
				sb.Clear().Append((minute / 60 % 24).ToString("00")).Append(':').Append((minute % 60).ToString("00"));
				sb.Append("<size=62%><space=14>").Append(nuit ? "<color=#CFC2F0>NUIT " : (Gris + "JOUR ")).Append(cycle.day).Append("</color>");
				if (horde >= 0)
				{
					sb.Append("<space=14>");
					int dans = horde - cycle.day;
					if (!ceSoir)
					{
						sb.Append((dans == 1) ? Ambre : Gris).Append((dans == 1) ? "HORDE DEMAIN" : ("HORDE DANS " + dans + " JOURS"));
					}
					else if (nuit)
					{
						sb.Append(Rouge).Append("NUIT DE HORDE · ").Append(vivants).Append((vivants > 1) ? " INFECTÉS" : " INFECTÉ");
					}
					else
					{
						sb.Append(Rouge).Append("HORDE CE SOIR");
					}
					sb.Append("</color>");
				}
				clockText.text = sb.Append("</size>").ToString();
			}
			// lieu et temps qu'il fait : affichés un moment quand ils changent
			Poi poi = gm.world.PoiAt(p);
			int temps = (NetGame.I != null) ? NetGame.I.weather.Value : 0;
			bool sure = Zones.Safe(p);
			int zone = sure ? 1 : ((Zones.MilitaryAt(p) != null) ? 2 : (Zones.Calm(p) ? 3 : 0));
			int kp = ((((poi != null) ? poi.GetHashCode() : (7919 * (int)(stats.CurrentBiome + 1))) * 31) ^ temps) * 31 ^ zone;
			if (kp != kPlace)
			{
				kPlace = kp;
				lieuT = Time.time;
				placeText.text = ((poi != null) ? poi.displayName : BiomeName(stats.CurrentBiome)) + ((temps > 0) ? ("  " + Gris + "·  " + Weather.Names[temps].ToLowerInvariant() + "</color>") : "")
					+ zone switch
					{
						1 => "  ·  <color=#A9D696>zone sûre</color>",
						2 => "  ·  " + Rouge + "zone militaire</color>",
						3 => "  ·  <color=#A9D6C4>terres calmes</color>",
						_ => "",
					};
			}
			UpdateObjectif(p);
			bool air = stats.oxygen < stats.OxygenMax - 0.5f;
			int etats = ((stats.BleedT > 0f) ? 1 : 0) | ((stats.Cold > 0.1f) ? 2 : 0) | (stats.NearFire() ? 4 : 0) | ((stats.stress > 70f) ? 8 : 0) | (stats.SenseActive ? 16 : 0) | (stats.invincible ? 32 : 0) | ((stats.wet > 25f) ? 64 : 0) | (air ? 128 : 0);
			etats = etats * 1000 + (air ? Mathf.CeilToInt(stats.oxygen) : 0);
			if (etats != kChips)
			{
				kChips = etats;
				sb.Clear();
				if (air)
				{
					Etat("AIR " + Mathf.CeilToInt(stats.oxygen) + " S", (stats.oxygen < 8f) ? "F0705C" : "A9D3EE");
				}
				if (stats.BleedT > 0f)
				{
					Etat("SAIGNEMENT", "F0705C");
				}
				if (stats.Cold > 0.1f)
				{
					Etat("FROID", "A9D3EE");
				}
				if (stats.wet > 25f)
				{
					Etat("MOUILLÉ", "8CC4E6");
				}
				if (stats.NearFire())
				{
					Etat("AU CHAUD", "F2CB5E");
				}
				if (stats.stress > 70f)
				{
					Etat("PANIQUE", "E4E8E4");
				}
				if (stats.SenseActive)
				{
					Etat("SENS MUTANT", "CFC2F0");
				}
				if (stats.invincible)
				{
					Etat("INVINCIBLE", "A9D696");
				}
				chipsText.text = sb.ToString();
			}
			void Etat(string t, string couleur)
			{
				sb.Append("<color=#").Append(couleur).Append('>').Append(t).Append("</color>   ");
			}
		}

		private void UpdateObjectif(Vector3 moi)
		{
			Quete q = Quetes.Suivie(out int autres);
			string texte = "";
			ciblePos = null;
			if (q != null)
			{
				bool finie = Quetes.Remplie(q);
				texte = "<b>" + q.titre + "</b>\n" + (finie ? "<color=#A9D696>" : Gris) + UI.Fr(Quetes.Suite(q));
				if (Quetes.Cible(q, out Vector3 but))
				{
					ciblePos = but;
					float d = new Vector2(but.x - moi.x, but.z - moi.z).magnitude;
					if (d > 15f)
					{
						texte += "  ·  " + ((d < 1000f) ? (Mathf.RoundToInt(d / 10f) * 10 + " m") : ((d / 1000f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + " km"));
					}
				}
				texte += "</color>" + ((autres > 0) ? ("  <size=85%>" + Gris + "(+" + autres + " sur la carte)</color></size>") : "");
				string cle = q.id + (finie ? "!" : "") + Quetes.Avancement(q);
				if (cle != kQuest)
				{
					kQuest = cle;
					questT = Time.time;
				}
				questBar.color = finie ? Vert : UI.Accent;
			}
			else
			{
				kQuest = "";
			}
			if (questText.text != texte)
			{
				questText.text = texte;
			}
			if (objectif.gameObject.activeSelf != ciblePos.HasValue)
			{
				objectif.gameObject.SetActive(ciblePos.HasValue);
				capVu = float.NaN;
			}
		}

		private void UpdateCap(PlayerController me)
		{
			float cap = me.Yaw;
			if (Mathf.Abs(cap - capVu) < 0.05f && !(ciblePos.HasValue && me.IsMoving))
			{
				return;
			}
			capVu = cap;
			for (int k = 0; k < compassMarks.Length; k++)
			{
				float d = Mathf.DeltaAngle(cap, k * 15f), a = Mathf.Abs(d);
				// la transparence passe par le rendu : changer la couleur d'un texte le recalculerait en entier
				float vu = Mathf.Clamp01((Champ - a) / 25f) * ((k % 3 == 0) ? 1f : 0.7f);
				compassMarks[k].canvasRenderer.SetAlpha(vu);
				if (vu > 0f)
				{
					compassMarks[k].rectTransform.anchoredPosition = new Vector2(d / Champ * Boussole * 0.5f, 0f);
				}
			}
			if (ciblePos.HasValue)
			{
				Vector3 v = ciblePos.Value - me.transform.position;
				float d = Mathf.DeltaAngle(cap, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg);
				objectif.anchoredPosition = new Vector2(Mathf.Clamp(d / Champ, -1f, 1f) * Boussole * 0.5f, -8f);
				objectifRendu.SetAlpha((Mathf.Abs(d) > Champ) ? 0.5f : 1f);
			}
		}

		private void UpdateBruit(float dt, bool menu)
		{
			// seulement quand on s'entend de loin : courir, bâtir, tirer
			float r = NoiseSystem.LastRadius;
			bool fort = r >= 10f && !menu;
			Fondu(noiseGroup, fort ? 1f : 0f, dt * 3f);
			int n = Mathf.RoundToInt(r);
			if (fort && n != kNoise)
			{
				kNoise = n;
				noiseLabel.text = "BRUIT  " + n + " M";
				noiseFill.anchorMax = new Vector2(Mathf.Clamp01(r / 60f), 1f);
			}
		}

		private void UpdateBesoins(PlayerStats st, float dt, bool sac)
		{
			if (sac != menuAvant)
			{
				// le sac ouvert assombrit l'écran : les besoins passent devant, on les lit pendant qu'on choisit quoi manger
				menuAvant = sac;
				vitalCanvas.overrideSorting = sac;
				vitalCanvas.sortingOrder = sac ? 21 : 10;
			}
			Regler(health, st.health, st.health <= 25f, sac, dt);
			Regler(hunger, st.hunger, st.hunger <= 15f, sac, dt);
			Regler(thirst, st.thirst, st.thirst <= 15f, sac, dt);
			Regler(stamina, st.stamina, false, sac, dt);
			Regler(infection, st.infection, st.infection >= 70f, (sac && st.infection > 0.5f) || st.infection >= 25f, dt);
		}

		private static void Regler(Jauge j, float v, bool alerte, bool force, float dt)
		{
			v = Mathf.Clamp(v, 0f, 100f);
			float t = Time.time;
			if (j.repere < 0f)
			{
				j.repere = v;
				j.jusqua = t + ((v > 0.5f) ? 8f : 0f);
			}
			else if (v > j.repere + 1.5f || v < j.repere - j.pas)
			{
				j.repere = v;
				j.jusqua = t + 4f;
			}
			bool vu = force || v <= j.seuil || t < j.jusqua;
			if (j.montre < 0f || (j.groupe.alpha <= 0f && !vu))
			{
				j.montre = v;
			}
			// presque vide : la ligne entière bat lentement
			Fondu(j.groupe, vu ? (alerte ? (0.7f + 0.3f * Mathf.Cos(t * 5f)) : 1f) : 0f, dt * (vu ? 6f : 1.2f));
			if (!vu && j.groupe.alpha <= 0f)
			{
				return;
			}
			float m = Mathf.MoveTowards(j.montre, v, dt * 60f);
			if (m != j.montre || j.ecrit == int.MinValue)
			{
				j.montre = m;
				j.niveau.anchorMax = new Vector2(m / 100f, 1f);
			}
			int n = Mathf.RoundToInt(v);
			if (n != j.ecrit)
			{
				j.ecrit = n;
				j.valeur.SetText("{0}", n);
				j.valeur.color = alerte ? Alerte : Ink;
			}
		}

		private void UpdateArme(PlayerController me, float dt, bool menu)
		{
			PlayerTools tools = me.Tools;
			ItemStack held = me.Inventory.Held;
			ItemDef def = held.Def;
			bool arme = def != null && def.kind == ItemKind.Gun;
			int reserve = arme ? me.Inventory.inv.Count(def.ammo) : 0;
			int cle = (def == null) ? (-1) : ((def.id.GetHashCode() * 397) ^ (arme ? (tools.Mag * 7919 + reserve) : 0));
			if (cle != kWeapon)
			{
				string nom = (def == null) ? "" : Upper(def.name);
				if (weaponName.text != nom)
				{
					weaponName.text = nom;
					armeT = Time.time;
				}
				kWeapon = cle;
				ammoText.text = arme ? (((tools.Mag == 0) ? Rouge : "") + tools.Mag + ((tools.Mag == 0) ? "</color>" : "") + "<size=52%><space=8>" + Gris + "/ " + reserve + "</color></size>") : "";
				ammoHalo.enabled = arme;
				weaponName.rectTransform.anchoredPosition = new Vector2(0f, arme ? 50f : 14f);
			}
			// le nom s'efface : l'objet est déjà dans la main. Un outil presque cassé reste signalé.
			float etat = (!arme && def != null && def.maxCondition > 0f) ? Mathf.Clamp01(held.condition / def.maxCondition) : -1f;
			bool use = etat >= 0f && etat < 0.25f;
			Fondu(armeGroup, (!menu && (use || Time.time - armeT < 3.5f)) ? 1f : 0f, dt * 3f);
			if (condRoot.gameObject.activeSelf != etat >= 0f)
			{
				condRoot.gameObject.SetActive(etat >= 0f);
			}
			if (etat >= 0f && condFill.anchorMax.x != etat)
			{
				condFill.anchorMax = new Vector2(etat, 1f);
				condFillImg.color = Color.Lerp(UI.Danger, Vert, etat);
			}
		}

		private void UpdateCentre(PlayerController me, float dt)
		{
			PlayerTools tools = me.Tools;
			string invite = tools.Prompt ?? "";
			if ((object)invite != lastPrompt && invite != lastPrompt)
			{
				lastPrompt = invite;
				promptText.text = UI.Fr(invite);
				promptHalo.enabled = invite.Length > 0;
			}
			ItemDef def = me.Inventory.Held.Def;
			bool arme = def != null && def.kind == ItemKind.Gun;
			Fondu(crossGroup, tools.Aiming ? 0f : 1f, dt * 10f);
			if (arme != viseeArme)
			{
				viseeArme = arme;
				visee = -1f;
				for (int k = 0; k < 4; k++)
				{
					crossLines[k].gameObject.SetActive(arme);
				}
			}
			float ecart = 12f + tools.Spread * 320f;
			if (arme && Mathf.Abs(ecart - visee) > 0.1f)
			{
				visee = ecart;
				crossLines[0].anchoredPosition = new Vector2(0f, ecart);
				crossLines[1].anchoredPosition = new Vector2(ecart, 0f);
				crossLines[2].anchoredPosition = new Vector2(0f, 0f - ecart);
				crossLines[3].anchoredPosition = new Vector2(0f - ecart, 0f);
			}
			if (hitT > -0.1f)
			{
				hitT -= dt;
				hitGroup.alpha = Mathf.Clamp01(hitT / 0.12f);
				hit.localScale = Vector3.one * (1f + Mathf.Clamp01(hitT / 0.28f) * 0.25f);
				for (int k = 0; k < hitImg.Length; k++)
				{
					hitImg[k].color = hitKill ? UI.Danger : Color.white;
				}
			}
			if (dmgT > 0f)
			{
				dmgT -= dt;
				Voile(dmgImg, Mathf.Clamp01(dmgT / 0.5f) * 0.85f);
				Camera cam = Camera.main;
				if (dmgT > 0f && cam != null)
				{
					Vector3 to = dmgFrom - cam.transform.position;
					to.y = 0f;
					Vector3 forward = cam.transform.forward;
					forward.y = 0f;
					if (to.sqrMagnitude > 0.01f && forward.sqrMagnitude > 0.01f)
					{
						dmgDir.localEulerAngles = new Vector3(0f, 0f, 0f - Vector3.SignedAngle(forward, to, Vector3.up));
					}
				}
			}
			float avance = tools.Progress;
			if (progressRoot.gameObject.activeSelf != avance > 0f)
			{
				progressRoot.gameObject.SetActive(avance > 0f);
			}
			if (avance > 0f)
			{
				progressFill.anchorMax = new Vector2(Mathf.Clamp01(avance), 1f);
				int h = (tools.ProgressLabel ?? "").GetHashCode();
				if (h != kProg)
				{
					kProg = h;
					progressText.text = Upper(tools.ProgressLabel);
				}
			}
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
				deathNum = -1f;
				litT = 0f;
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
					text2 = "NOYADE : PLUS D'AIR";
					break;
				case "besoin":
					text2 = "FAIM OU SOIF";
					break;
				case "virus":
					text2 = "INFECTION À 100\u00a0%";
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
				deathStats[2].text = "<size=55%>LÀ OÙ TU ES TOMBÉ</size>";
			}
			float num = Mathf.Clamp01((Time.time - deathT) / 1.2f);
			if (num != deathNum)
			{
				deathNum = num;
				deathTitle.characterSpacing = Mathf.Lerp(24f, 8f, 1f - (1f - num) * (1f - num));
				deathTitle.alpha = num;
			}
			if (Time.unscaledTime < litT)
			{
				return;
			}
			litT = Time.unscaledTime + 0.5f;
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
