using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlightedHorizon
{
	public class HoverFx : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
	{
		private Image bg;

		private RectTransform bar;

		private TMP_Text label;

		private bool primary;

		private bool over;

		private float t;

		private Color baseBg;

		private Vector2 basePos;

		private bool placed;

		private Button button;

		private bool usable = true;

		private Color labelColor;

		// valeurs écrites en dur : une fonction de Unity n'est pas permise pendant la construction d'un composant
		private static readonly Color PrimaryOver = (Color)new Color32(0xFF, 0xD4, 0x5A, 0xFF), Over = new Color(0.16f, 0.19f, 0.2f, 0.9f), Off = new Color(0.2f, 0.21f, 0.21f, 0.75f);

		/// <summary>Le curseur (souris ou manette) est sur ce bouton.</summary>
		public bool Pointed => over;

		public void Init(Button button, Image bg, RectTransform bar, TMP_Text label, bool primary)
		{
			this.button = button;
			this.bg = bg;
			this.bar = bar;
			this.label = label;
			this.primary = primary;
			baseBg = bg.color;
			labelColor = label.color;
		}

		public void SetBase(Color c)
		{
			baseBg = c;
			Apply();
		}

		public void OnPointerEnter(PointerEventData e)
		{
			// la place du texte se lit au survol : celui qui a créé le bouton a pu le déplacer après coup
			if (!over && t <= 0f)
			{
				basePos = label.rectTransform.anchoredPosition;
				placed = true;
			}
			over = true;
			if (GameAudio.I != null)
			{
				GameAudio.I.Play2D("Search", 0.08f);
			}
		}

		public void OnPointerExit(PointerEventData e)
		{
			over = false;
		}

		private void OnDisable()
		{
			over = false;
			t = 0f;
			Apply();
		}

		private void Update()
		{
			bool libre = button == null || button.interactable;
			float num = ((over && libre) ? 1f : 0f);
			if (libre != usable)
			{
				usable = libre;
				Apply();
			}
			if (t != num)
			{
				t = Mathf.MoveTowards(t, num, Time.unscaledDeltaTime * 7f);
				Apply();
			}
		}

		private void Apply()
		{
			if (bg == null)
			{
				return;
			}
			float num = 1f - (1f - t) * (1f - t);
			// un bouton qui ne peut rien faire ne brille pas comme s'il attendait un appui
			bg.color = ((primary && !usable) ? Off : Color.Lerp(baseBg, primary ? PrimaryOver : Over, num));
			if (bar != null)
			{
				bar.sizeDelta = new Vector2(4f + 6f * num, 0f);
			}
			if (label != null)
			{
				if (placed)
				{
					label.rectTransform.anchoredPosition = basePos + new Vector2(6f * num, 0f);
				}
				label.color = (!usable) ? UI.Alpha(UI.Mute, 0.7f) : (primary ? labelColor : Color.Lerp(labelColor, UI.Accent, num));
			}
		}
	}
}
