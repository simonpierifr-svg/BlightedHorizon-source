using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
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

		public static Color Ink => Palette.Hex("ECEFEC");

		public static Color Mute => Palette.Hex("9AA6A2");

		public static Color Accent => Palette.Tape;

		public static Color Danger => Palette.Hex("D9442E");

		public static Color PanelColor
		{
			get
			{
				Color result = Palette.Hex("0A0D0F");
				result.a = 0.78f;
				return result;
			}
		}

		public static Color SlotColor
		{
			get
			{
				Color result = Palette.Hex("161B1E");
				result.a = 0.72f;
				return result;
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
			rectTransform.gameObject.AddComponent<HoverFx>().Init(image, rectTransform2, tMP_Text, primary);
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

		public static string Key(string k)
		{
			return "<mark=#F2C53D3A padding=\"9,9,5,5\"><color=#FFD75A><b> " + GameInput.Label(k) + " </b></color></mark>";
		}
	}
}
