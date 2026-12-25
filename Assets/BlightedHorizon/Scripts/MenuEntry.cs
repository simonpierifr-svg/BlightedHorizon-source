using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlightedHorizon
{
	public class MenuEntry : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, IPointerClickHandler
	{
		public Action action;

		public Action<RectTransform> fill;

		private NetBoot boot;

		private TMP_Text label;

		private TMP_Text hint;

		private RectTransform bar;

		private bool over;

		private bool selected;

		private float t;

		private Vector2 basePos;

		private bool drawn;

		private bool drawnSelected;

		public static MenuEntry Make(Transform parent, string text, string hintText, Vector2 pos, NetBoot boot, Action<RectTransform> fill)
		{
			RectTransform rectTransform = UI.Rect(parent, "Entrée " + text, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, new Vector2(420f, 66f));
			rectTransform.pivot = new Vector2(0f, 1f);
			rectTransform.anchoredPosition = pos;
			rectTransform.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
			MenuEntry menuEntry = rectTransform.gameObject.AddComponent<MenuEntry>();
			menuEntry.boot = boot;
			menuEntry.fill = fill;
			menuEntry.bar = UI.Panel(rectTransform, "Accent", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(0f, 40f), UI.Accent);
			menuEntry.bar.pivot = new Vector2(0f, 0.5f);
			menuEntry.bar.anchoredPosition = new Vector2(0f, 4f);
			menuEntry.label = UI.Label(rectTransform, "Texte", text, 50f, UI.Mute, new Vector2(0f, 0f), new Vector2(420f, 58f));
			menuEntry.label.font = UI.Display;
			menuEntry.label.characterSpacing = 3f;
			menuEntry.label.fontStyle = FontStyles.Bold;
			menuEntry.hint = UI.Label(rectTransform, "Aide", hintText, 17f, UI.Mute, new Vector2(4f, -50f), new Vector2(420f, 22f));
			menuEntry.hint.alpha = 0f;
			menuEntry.basePos = menuEntry.label.rectTransform.anchoredPosition;
			return menuEntry;
		}

		public void SetSelected(bool s)
		{
			selected = s;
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

		public void OnPointerClick(PointerEventData e)
		{
			if (GameAudio.I != null)
			{
				GameAudio.I.Play2D("Pickup", 0.35f);
			}
			boot.Select(this);
		}

		private void Update()
		{
			float target = ((over || selected) ? 1f : 0f);
			if (drawn && t == target && drawnSelected == selected)
			{
				return;
			}
			drawn = true;
			drawnSelected = selected;
			t = Mathf.MoveTowards(t, target, Time.unscaledDeltaTime * 6f);
			float num = 1f - (1f - t) * (1f - t);
			bar.sizeDelta = new Vector2(6f * num, 40f);
			label.rectTransform.anchoredPosition = basePos + new Vector2(22f * num, 0f);
			label.color = Color.Lerp(UI.Mute, selected ? UI.Ink : Color.Lerp(UI.Ink, UI.Accent, 0.5f), num);
			hint.alpha = num * 0.9f;
			hint.rectTransform.anchoredPosition = new Vector2(4f + 22f * num, -50f);
		}
	}
}
