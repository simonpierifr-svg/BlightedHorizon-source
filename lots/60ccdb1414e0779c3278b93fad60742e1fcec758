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

		public void Init(Image bg, RectTransform bar, TMP_Text label, bool primary)
		{
			this.bg = bg;
			this.bar = bar;
			this.label = label;
			this.primary = primary;
			baseBg = bg.color;
			basePos = label.rectTransform.anchoredPosition;
		}

		public void SetBase(Color c)
		{
			baseBg = c;
			Apply();
		}

		public void OnPointerEnter(PointerEventData e)
		{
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
			float num = (over ? 1f : 0f);
			if (!Mathf.Approximately(t, num))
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
			bg.color = (primary ? Color.Lerp(baseBg, Palette.Hex("FFD45A"), num) : Color.Lerp(baseBg, new Color(0.16f, 0.19f, 0.2f, 0.9f), num));
			if (bar != null)
			{
				bar.sizeDelta = new Vector2(4f + 6f * num, 0f);
			}
			if (label != null)
			{
				label.rectTransform.anchoredPosition = basePos + new Vector2(6f * num, 0f);
				if (!primary)
				{
					label.color = Color.Lerp(UI.Ink, UI.Accent, num);
				}
			}
		}
	}
}
