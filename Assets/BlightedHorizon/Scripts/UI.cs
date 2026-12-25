using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace BlightedHorizon
{
	public static class UI
	{
		private static TMP_FontAsset display;

		private static TMP_FontAsset body;

		private static TMP_FontAsset bodyBold;

		private static Sprite hGrad;

		private static Sprite vGrad;

		private static Sprite soft;

		private static Sprite vignette;

		// couleurs lues une fois : relire le texte hexadécimal à chaque appel allouait de la mémoire à chaque image
		public static readonly Color Ink = Palette.Hex("ECEFEC");

		public static readonly Color Mute = Palette.Hex("B4BDB9");

		public static readonly Color Accent = Palette.Tape;

		public static readonly Color Danger = Palette.Hex("D9442E");

		public static readonly Color PanelColor = Alpha(Palette.Hex("0A0D0F"), 0.78f);

		public static readonly Color SlotColor = Alpha(Palette.Hex("161B1E"), 0.72f);

		public static Color Alpha(Color c, float a)
		{
			c.a = a;
			return c;
		}

		// --- taille de l'interface, réglée dans le menu

		public const float TailleMin = 0.8f;

		public const float TailleMax = 1.4f;

		private const string TailleCle = "interface.taille";

		private static float taille;

		private static readonly List<(CanvasScaler s, float max)> echelles = new List<(CanvasScaler, float)>();

		/// <summary>Taille de l'interface (1 = normale). Gardée d'une partie à l'autre et appliquée tout de suite.</summary>
		public static float Taille
		{
			get
			{
				if (taille <= 0f)
				{
					taille = Mathf.Clamp(PlayerPrefs.GetFloat(TailleCle, 1f), TailleMin, TailleMax);
				}
				return taille;
			}
			set
			{
				taille = Mathf.Clamp(Mathf.Round(value * 10f) / 10f, TailleMin, TailleMax);
				PlayerPrefs.SetFloat(TailleCle, taille);
				echelles.RemoveAll(x => x.s == null);
				foreach ((CanvasScaler s, float max) in echelles)
				{
					Regler(s, max);
				}
			}
		}

		/// <summary>Cadre 1920×1080 qui suit le réglage de taille ; max évite qu'une grande fenêtre sorte de l'écran.</summary>
		public static void Echelle(CanvasScaler s, float max = TailleMax)
		{
			s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			s.matchWidthOrHeight = 0.5f;
			echelles.RemoveAll(x => x.s == null);
			echelles.Add((s, max));
			Regler(s, max);
		}

		private static void Regler(CanvasScaler s, float max)
		{
			s.referenceResolution = new Vector2(1920f, 1080f) / Mathf.Min(Taille, max);
		}

		// --- ombre portée des textes posés sur le décor

		private static readonly Dictionary<TMP_FontAsset, Material> ombres = new Dictionary<TMP_FontAsset, Material>();

		/// <summary>
		/// Ombre fine et douce, une seule matière par police : tous les textes partent dans le même lot.
		/// Les deux mots-clés vont ensemble : c'est la seule variante du shader gardée dans le jeu compilé
		/// (par « LiberationSans SDF - Drop Shadow » dans les ressources de TextMesh Pro).
		/// </summary>
		public static void Ombrer(TMP_Text t)
		{
			TMP_FontAsset f = t.font;
			if (f == null || f.material == null)
			{
				return;
			}
			if (!ombres.TryGetValue(f, out var m) || m == null)
			{
				m = new Material(f.material) { name = f.name + " (ombre)" };
				m.EnableKeyword(ShaderUtilities.Keyword_Outline);
				m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
				m.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
				m.SetColor(ShaderUtilities.ID_UnderlayColor, Color.black);
				m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.15f);
				m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.15f);
				// décalage + épaisseur + flou = 1 : au-delà, TextMesh Pro réduit le tout pour rester dans la marge de la police
				m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.55f);
				m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.3f);
				ombres[f] = m;
			}
			t.fontSharedMaterial = m;
		}

		// --- curseur de la manette (voir InputDriver)

		private static VirtualMouseInput curseur;

		private static bool Curseur()
		{
			if (curseur == null)
			{
				curseur = Object.FindAnyObjectByType<VirtualMouseInput>();
			}
			return curseur != null && curseur.enabled && curseur.virtualMouse != null && curseur.virtualMouse.added;
		}

		/// <summary>Position du curseur de la manette à l'écran ; faux s'il n'est pas affiché.</summary>
		public static bool LireCurseur(out Vector2 p)
		{
			bool ok = Curseur();
			p = ok ? curseur.virtualMouse.position.ReadValue() : Vector2.zero;
			return ok;
		}

		public static void PlacerCurseur(Vector2 p)
		{
			if (Curseur())
			{
				InputState.Change(curseur.virtualMouse.position, p);
				curseur.cursorTransform.anchoredPosition = p;
			}
		}

		public static void PlacerCurseur(RectTransform r)
		{
			PlacerCurseur(Centre(r));
		}

		public static Vector2 Centre(RectTransform r)
		{
			return RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(r.rect.center));
		}

		// --- typographie française

		/// <summary>Espaces insécables avant ; : ! ? » et après « : le signe ne part jamais seul à la ligne.</summary>
		public static string Fr(string s)
		{
			if (string.IsNullOrEmpty(s))
			{
				return s;
			}
			return s.Replace(" ;", "\u00a0;").Replace(" :", "\u00a0:").Replace(" !", "\u00a0!").Replace(" ?", "\u00a0?").Replace("« ", "«\u00a0").Replace(" »", "\u00a0»").Replace(" %", "\u00a0%");
		}

		private static Sprite cadre;

		/// <summary>Filet de 2 unités, vide au milieu (image en mode Sliced, sans centre).</summary>
		public static Sprite Cadre
		{
			get
			{
				if (cadre == null)
				{
					Texture2D t = new Texture2D(8, 8, TextureFormat.RGBA32, mipChain: false);
					Color32[] px = new Color32[64];
					for (int i = 0; i < 64; i++)
					{
						px[i] = new Color32(255, 255, 255, 255);
					}
					t.SetPixels32(px);
					t.Apply();
					cadre = Sprite.Create(t, new Rect(0f, 0f, 8f, 8f), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(2f, 2f, 2f, 2f));
				}
				return cadre;
			}
		}

		/// <summary>Voile rond : transparent au centre, plein au bord.</summary>
		public static Sprite Vignette
		{
			get
			{
				if (vignette != null)
				{
					return vignette;
				}
				Texture2D t = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: false)
				{
					wrapMode = TextureWrapMode.Clamp
				};
				Color32[] px = new Color32[16384];
				for (int i = 0; i < 128; i++)
				{
					for (int j = 0; j < 128; j++)
					{
						float d = new Vector2(j / 127f - 0.5f, i / 127f - 0.5f).magnitude * 2f;
						px[i * 128 + j] = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.25f, d)));
					}
				}
				t.SetPixels32(px);
				t.Apply();
				return vignette = Sprite.Create(t, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f));
			}
		}

		public static TMP_FontAsset Display
		{
			get
			{
				if (!(display != null))
				{
					return display = MakeFont("BarlowCondensed-SemiBold");
				}
				return display;
			}
		}

		public static TMP_FontAsset Body
		{
			get
			{
				if (!(body != null))
				{
					return body = MakeFont("Barlow-Medium");
				}
				return body;
			}
		}

		public static TMP_FontAsset BodyBold
		{
			get
			{
				if (!(bodyBold != null))
				{
					return bodyBold = MakeFont("Barlow-SemiBold");
				}
				return bodyBold;
			}
		}

		public static Sprite HGradient
		{
			get
			{
				if (!(hGrad != null))
				{
					return hGrad = Gradient(horizontal: true);
				}
				return hGrad;
			}
		}

		public static Sprite VGradient
		{
			get
			{
				if (!(vGrad != null))
				{
					return vGrad = Gradient(horizontal: false);
				}
				return vGrad;
			}
		}

		public static Sprite Soft
		{
			get
			{
				if (soft != null)
				{
					return soft;
				}
				Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: false)
				{
					wrapMode = TextureWrapMode.Clamp
				};
				for (int i = 0; i < 128; i++)
				{
					for (int j = 0; j < 128; j++)
					{
						float t = new Vector2((float)j / 127f - 0.5f, (float)i / 127f - 0.5f).magnitude * 2f;
						texture2D.SetPixel(j, i, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, t)));
					}
				}
				texture2D.Apply();
				return soft = Sprite.Create(texture2D, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f));
			}
		}

		private static TMP_FontAsset MakeFont(string file)
		{
			Font font = Resources.Load<Font>("Fonts/" + file);
			if (font == null)
			{
				return null;
			}
			TMP_FontAsset tMP_FontAsset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
			if (tMP_FontAsset != null)
			{
				tMP_FontAsset.name = file;
				TMP_FontAsset defaultFontAsset = TMP_Settings.defaultFontAsset;
				if (defaultFontAsset != null)
				{
					tMP_FontAsset.fallbackFontAssetTable = new List<TMP_FontAsset> { defaultFontAsset };
				}
			}
			return tMP_FontAsset;
		}

		public static void Style(TMP_Text t, bool display)
		{
			TMP_FontAsset tMP_FontAsset = (display ? Display : Body);
			if (tMP_FontAsset != null)
			{
				t.font = tMP_FontAsset;
			}
			t.characterSpacing = (display ? 1.5f : 0.5f);
		}

		private static Sprite Gradient(bool horizontal)
		{
			Texture2D texture2D = new Texture2D(horizontal ? 256 : 4, horizontal ? 4 : 256, TextureFormat.RGBA32, mipChain: false)
			{
				wrapMode = TextureWrapMode.Clamp
			};
			for (int i = 0; i < 256; i++)
			{
				float a = Mathf.SmoothStep(1f, 0f, (float)i / 255f);
				for (int j = 0; j < 4; j++)
				{
					texture2D.SetPixel(horizontal ? i : j, horizontal ? j : i, new Color(1f, 1f, 1f, a));
				}
			}
			texture2D.Apply();
			return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f));
		}

		public static RectTransform Rect(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
		{
			RectTransform rectTransform = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
			rectTransform.SetParent(parent, worldPositionStays: false);
			rectTransform.anchorMin = aMin;
			rectTransform.anchorMax = aMax;
			rectTransform.pivot = new Vector2((aMin.x == aMax.x) ? aMin.x : 0.5f, (aMin.y == aMax.y) ? aMin.y : 0.5f);
			if (aMin == new Vector2(0f, 0.5f) && aMax == aMin)
			{
				rectTransform.pivot = new Vector2(0f, 0.5f);
			}
			rectTransform.anchoredPosition = pos;
			rectTransform.sizeDelta = size;
			return rectTransform;
		}

		public static RectTransform Panel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color color)
		{
			RectTransform rectTransform = Rect(parent, name, aMin, aMax, pos, size);
			Image image = rectTransform.gameObject.AddComponent<Image>();
			image.color = color;
			image.raycastTarget = color.a > 0.3f;
			return rectTransform;
		}

		public static TMP_Text Label(Transform parent, string name, string text, float size, Color color, Vector2 pos, Vector2 box, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
		{
			RectTransform rectTransform = Rect(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, box);
			rectTransform.pivot = new Vector2(0f, 1f);
			rectTransform.anchoredPosition = pos;
			TextMeshProUGUI textMeshProUGUI = rectTransform.gameObject.AddComponent<TextMeshProUGUI>();
			textMeshProUGUI.text = text;
			textMeshProUGUI.fontSize = size;
			textMeshProUGUI.color = color;
			textMeshProUGUI.alignment = align;
			textMeshProUGUI.raycastTarget = false;
			Style(textMeshProUGUI, size >= 26f || text.StartsWith("<b>"));
			textMeshProUGUI.textWrappingMode = TextWrappingModes.Normal;
			textMeshProUGUI.richText = true;
			return textMeshProUGUI;
		}

		public static Button Button(Transform parent, string name, string text, Vector2 pos, Vector2 size, bool primary, UnityAction onClick)
		{
			RectTransform rectTransform = Rect(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
			rectTransform.pivot = new Vector2(0f, 1f);
			rectTransform.anchoredPosition = pos;
			Image image = rectTransform.gameObject.AddComponent<Image>();
			image.color = (primary ? Accent : new Color(0.06f, 0.08f, 0.09f, 0.72f));
			Button button = rectTransform.gameObject.AddComponent<Button>();
			button.targetGraphic = image;
			button.transition = Selectable.Transition.None;
			// sans cela le dernier bouton cliqué reste sélectionné, et CROIX l'actionne en plus de ce que vise le curseur
			button.navigation = new Navigation { mode = Navigation.Mode.None };
			button.onClick.AddListener(onClick);
			button.onClick.AddListener(() =>
			{
				if (GameAudio.I != null)
				{
					GameAudio.I.Play2D("Pickup", 0.35f);
				}
			});
			RectTransform rectTransform2 = Panel(rectTransform, "Accent", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(4f, 0f), primary ? Palette.Hex("0B0E10") : Accent);
			rectTransform2.pivot = new Vector2(0f, 0.5f);
			rectTransform2.anchoredPosition = Vector2.zero;
			rectTransform2.GetComponent<Image>().raycastTarget = false;
			TMP_Text tMP_Text = Label(size: (size.y < 54f || size.x < 120f) ? 24 : 28, parent: rectTransform, name: "Texte", text: text.Replace("<b>", "").Replace("</b>", ""), color: primary ? Palette.Hex("0B0E10") : Ink, pos: Vector2.zero, box: size, align: (size.x < 120f) ? TextAlignmentOptions.Center : TextAlignmentOptions.Center);
			Style(tMP_Text, display: true);
			tMP_Text.characterSpacing = 5f;
			tMP_Text.fontStyle = FontStyles.Normal;
			rectTransform.gameObject.AddComponent<HoverFx>().Init(button, image, rectTransform2, tMP_Text, primary);
			return button;
		}

		public static TMP_InputField Input(Transform parent, string name, string value, Vector2 pos, Vector2 size)
		{
			RectTransform rectTransform = Rect(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
			rectTransform.pivot = new Vector2(0f, 1f);
			rectTransform.anchoredPosition = pos;
			Image image = rectTransform.gameObject.AddComponent<Image>();
			image.color = new Color(0.04f, 0.05f, 0.06f, 0.8f);
			RectTransform rectTransform2 = Panel(rectTransform, "Trait", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), new Color(1f, 1f, 1f, 0.25f));
			rectTransform2.pivot = new Vector2(0.5f, 0f);
			rectTransform2.anchoredPosition = Vector2.zero;
			RectTransform rectTransform3 = Rect(rectTransform, "Zone", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -8f));
			rectTransform3.gameObject.AddComponent<RectMask2D>();
			TextMeshProUGUI textMeshProUGUI = Rect(rectTransform3, "Texte", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<TextMeshProUGUI>();
			textMeshProUGUI.fontSize = 26f;
			textMeshProUGUI.color = Ink;
			textMeshProUGUI.alignment = TextAlignmentOptions.Left;
			textMeshProUGUI.textWrappingMode = TextWrappingModes.NoWrap;
			Style(textMeshProUGUI, display: true);
			TMP_InputField tMP_InputField = rectTransform.gameObject.AddComponent<TMP_InputField>();
			tMP_InputField.textViewport = rectTransform3;
			tMP_InputField.textComponent = textMeshProUGUI;
			tMP_InputField.targetGraphic = image;
			tMP_InputField.text = value;
			tMP_InputField.caretColor = Accent;
			tMP_InputField.caretWidth = 2;
			return tMP_InputField;
		}

		private static readonly Dictionary<string, string> touches = new Dictionary<string, string>();

		private static bool touchesPad;

		private static Gamepad touchesManette;

		/// <summary>Nom de la touche, au clavier ou à la manette selon ce que le joueur tient. Texte gardé : l'aide le redemande à chaque image.</summary>
		public static string Key(string k)
		{
			if (touchesPad != GameInput.UsingPad || touchesManette != GameInput.Pad)
			{
				touchesPad = GameInput.UsingPad;
				touchesManette = GameInput.Pad;
				touches.Clear();
			}
			if (!touches.TryGetValue(k, out var s))
			{
				s = Touche(GameInput.Label(k));
				touches[k] = s;
			}
			return s;
		}

		/// <summary>Un nom de touche mis en valeur, sans pavé derrière.</summary>
		public static string Touche(string nom)
		{
			return "<color=#F2CB5E><b>" + nom + "</b></color>";
		}
	}
}
