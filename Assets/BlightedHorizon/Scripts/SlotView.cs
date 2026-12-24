using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlightedHorizon
{
	public class SlotView : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
	{
		public InventoryUI ui;

		public InventoryUI.Owner owner;

		public int index;

		private RawImage icon;

		private TMP_Text amount;

		private TMP_Text keyLabel;

		private RectTransform cond;

		private RectTransform frameRt;

		private Image condImg;

		private Image frame;

		private Image bg;

		private string shownId;

		public static SlotView Make(InventoryUI ui, Transform parent, Vector2 pos, float size, InventoryUI.Owner owner, int index, string key)
		{
			RectTransform rectTransform = UI.Panel(parent, "Cadre", new Vector2(0f, 1f), new Vector2(0f, 1f), pos + new Vector2(-2f, 2f), new Vector2(size + 4f, size + 4f), UI.Accent);
			Image component = rectTransform.GetComponent<Image>();
			component.raycastTarget = false;
			RectTransform rectTransform2 = UI.Panel(parent, (owner == InventoryUI.Owner.Container ? "Case coffre " : "Case ") + index, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, new Vector2(size, size), UI.SlotColor);
			SlotView slotView = rectTransform2.gameObject.AddComponent<SlotView>();
			slotView.ui = ui;
			slotView.owner = owner;
			slotView.index = index;
			slotView.frame = component;
			component.enabled = false;
			slotView.frameRt = rectTransform;
			slotView.bg = rectTransform2.GetComponent<Image>();
			RectTransform rectTransform3 = UI.Rect(rectTransform2, "Icône", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-12f, -12f));
			slotView.icon = rectTransform3.gameObject.AddComponent<RawImage>();
			slotView.icon.raycastTarget = false;
			slotView.icon.enabled = false;
			slotView.amount = UI.Label(rectTransform2, "Quantité", "", 20f, UI.Ink, new Vector2(0f, 0f - size + 28f), new Vector2(size - 8f, 26f), TextAlignmentOptions.BottomRight);
			slotView.amount.outlineWidth = 0.2f;
			slotView.amount.outlineColor = Color.black;
			if (key != null)
			{
				slotView.keyLabel = UI.Label(rectTransform2, "Touche", key, 16f, UI.Mute, new Vector2(6f, -4f), new Vector2(60f, 22f));
			}
			slotView.cond = UI.Panel(rectTransform2, "État", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(3f, 3f), new Vector2(5f, size - 6f), Palette.Hex("6FA86F"));
			slotView.cond.pivot = Vector2.zero;
			slotView.cond.anchoredPosition = new Vector2(3f, 3f);
			slotView.condImg = slotView.cond.GetComponent<Image>();
			slotView.condImg.raycastTarget = false;
			slotView.cond.gameObject.SetActive(value: false);
			return slotView;
		}

		public void Show(ItemStack st, bool selected)
		{
			frame.enabled = selected;
			float num = (selected ? 1.08f : 1f);
			transform.localScale = Vector3.one * num;
			if (frameRt != null)
			{
				frameRt.localScale = Vector3.one * num;
			}
			if (bg != null)
			{
				bg.color = (selected ? new Color(0.14f, 0.16f, 0.17f, 0.88f) : UI.SlotColor);
			}
			if (keyLabel != null)
			{
				keyLabel.color = (selected ? UI.Accent : UI.Mute);
			}
			if (st.IsEmpty)
			{
				icon.enabled = false;
				amount.text = "";
				cond.gameObject.SetActive(value: false);
				shownId = null;
				return;
			}
			if (shownId != st.id)
			{
				shownId = st.id;
				icon.texture = IconFactory.Get(st.id);
			}
			icon.enabled = true;
			amount.text = ((st.amount > 1) ? ("×" + st.amount) : "");
			ItemDef def = st.Def;
			bool flag = def != null && def.maxCondition > 0f;
			cond.gameObject.SetActive(flag);
			if (flag)
			{
				float num2 = Mathf.Clamp01(st.condition / def.maxCondition);
				cond.sizeDelta = new Vector2(5f, (((RectTransform)transform).sizeDelta.y - 6f) * num2);
				condImg.color = Color.Lerp(Palette.Hex("C8472F"), Palette.Hex("6FA86F"), num2);
			}
		}

		public void OnBeginDrag(PointerEventData e)
		{
			if (ui.IsOpen)
			{
				ui.BeginDrag(this);
			}
		}

		public void OnDrag(PointerEventData e)
		{
			ui.DragTo(e.position);
		}

		public void OnEndDrag(PointerEventData e)
		{
			if (ui.Dragging)
			{
				GameObject gameObject = e.pointerCurrentRaycast.gameObject;
				if (gameObject == null || gameObject.GetComponent<DropZone>() != null)
				{
					ui.DropOutside(e.position);
				}
				else
				{
					ui.EndDrag();
				}
			}
		}

		public void OnDrop(PointerEventData e)
		{
			ui.DropOn(this);
		}

		public void OnPointerEnter(PointerEventData e)
		{
			if (ui.IsOpen)
			{
				ui.Hover(this);
			}
		}

		public void OnPointerExit(PointerEventData e)
		{
			if (ui.IsOpen)
			{
				ui.Unhover(this);
			}
		}

		public void OnPointerClick(PointerEventData e)
		{
			if (ui.IsOpen && e.button == PointerEventData.InputButton.Right && !GameInput.UsingPad)
			{
				ui.QuickMove(this);
			}
			else if (ui.IsOpen && e.button == PointerEventData.InputButton.Left && (GameInput.UsingPad || e.clickCount == 2))
			{
				ui.Use(this);
			}
		}
	}
}
