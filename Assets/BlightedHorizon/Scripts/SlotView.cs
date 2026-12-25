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

		private int shownAmount = -1;

		private float shownCond = -1f;

		private bool shownSelected;

		private float size;

		// valeurs écrites en dur : une fonction de Unity n'est pas permise pendant la construction d'un composant
		private static readonly Color Good = (Color)new Color32(0x6F, 0xA8, 0x6F, 0xFF), Bad = (Color)new Color32(0xC8, 0x47, 0x2F, 0xFF), Chosen = new Color(0.14f, 0.16f, 0.17f, 0.88f);

		public static SlotView Make(InventoryUI ui, Transform parent, Vector2 pos, float size, InventoryUI.Owner owner, int index, string key)
		{
			RectTransform rectTransform = UI.Panel(parent, "Cadre", new Vector2(0f, 1f), new Vector2(0f, 1f), pos + new Vector2(-2f, 2f), new Vector2(size + 4f, size + 4f), UI.Accent);
			Image component = rectTransform.GetComponent<Image>();
			component.raycastTarget = false;
			component.sprite = UI.Cadre;
			component.type = Image.Type.Sliced;
			component.fillCenter = false;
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
			UI.Ombrer(slotView.amount);
			if (key != null)
			{
				slotView.keyLabel = UI.Label(rectTransform2, "Touche", key, 16f, UI.Mute, new Vector2(6f, -4f), new Vector2(60f, 22f));
			}
			slotView.cond = UI.Panel(rectTransform2, "État", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(3f, 3f), new Vector2(5f, size - 6f), Good);
			slotView.cond.pivot = Vector2.zero;
			slotView.cond.anchoredPosition = new Vector2(3f, 3f);
			slotView.condImg = slotView.cond.GetComponent<Image>();
			slotView.condImg.raycastTarget = false;
			slotView.cond.gameObject.SetActive(value: false);
			slotView.size = size;
			return slotView;
		}

		/// <summary>Replace une case déjà créée : les coffres se partagent les mêmes cases au lieu d'en refaire à chaque ouverture.</summary>
		public void Placer(Vector2 pos, float size, bool montre)
		{
			gameObject.SetActive(montre);
			frame.gameObject.SetActive(montre);
			if (!montre)
			{
				return;
			}
			RectTransform r = (RectTransform)transform;
			r.anchoredPosition = pos;
			r.sizeDelta = new Vector2(size, size);
			frameRt.anchoredPosition = pos + new Vector2(-2f, 2f);
			frameRt.sizeDelta = new Vector2(size + 4f, size + 4f);
			amount.rectTransform.anchoredPosition = new Vector2(0f, 0f - size + 28f);
			amount.rectTransform.sizeDelta = new Vector2(size - 8f, 26f);
			this.size = size;
			shownCond = -1f;
		}

		/// <summary>Chiffre du clavier au coin de la case : inutile à la manette, L1 et R1 changent d'objet.</summary>
		public void MontrerTouche(bool oui)
		{
			if (keyLabel != null)
			{
				keyLabel.enabled = oui;
			}
		}

		public void Show(ItemStack st, bool selected)
		{
			if (selected != shownSelected)
			{
				shownSelected = selected;
				frame.enabled = selected;
				transform.localScale = frameRt.localScale = Vector3.one * (selected ? 1.08f : 1f);
				bg.color = (selected ? Chosen : UI.SlotColor);
				if (keyLabel != null)
				{
					keyLabel.color = (selected ? UI.Accent : UI.Mute);
				}
			}
			string id = (st.IsEmpty ? null : st.id);
			int n = ((id == null) ? 0 : st.amount);
			if (id != shownId)
			{
				shownId = id;
				shownCond = -1f;
				icon.enabled = id != null;
				if (id != null)
				{
					icon.texture = IconFactory.Get(id);
				}
			}
			if (n != shownAmount)
			{
				shownAmount = n;
				amount.text = ((n > 1) ? ("×" + n) : "");
			}
			ItemDef def = ((id != null) ? st.Def : null);
			float etat = ((def != null && def.maxCondition > 0f) ? Mathf.Clamp01(st.condition / def.maxCondition) : -2f);
			if (Mathf.Abs(etat - shownCond) > 0.004f)
			{
				shownCond = etat;
				cond.gameObject.SetActive(etat >= 0f);
				if (etat >= 0f)
				{
					cond.sizeDelta = new Vector2(5f, (size - 6f) * etat);
					condImg.color = Color.Lerp(Bad, Good, etat);
				}
			}
		}

		public void OnBeginDrag(PointerEventData e)
		{
			// seul le bouton gauche (CROIX) prend l'objet ; CARRÉ appuyé en bougeant le stick range, il ne déplace pas
			if (ui.IsOpen && e.button == PointerEventData.InputButton.Left)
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
			else if (ui.IsOpen && e.button == PointerEventData.InputButton.Middle && !GameInput.UsingPad)
			{
				ui.Diviser(this);
			}
			else if (ui.IsOpen && e.button == PointerEventData.InputButton.Left && (GameInput.UsingPad || e.clickCount == 2))
			{
				ui.Use(this);
			}
		}
	}
}
