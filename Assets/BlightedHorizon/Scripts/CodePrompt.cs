using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BlightedHorizon
{
	public class CodePrompt : MonoBehaviour
	{
		private RectTransform root;

		private TMP_InputField field;

		private TMP_Text title;

		private TMP_Text annuler;

		private bool pad;

		private Action<string> done;

		public static CodePrompt I { get; private set; }

		public static bool Open
		{
			get
			{
				if (I != null && I.root != null)
				{
					return I.root.gameObject.activeSelf;
				}
				return false;
			}
		}

		public static void Ask(string caption, Action<string> onCode)
		{
			if (I == null)
			{
				GameObject gameObject = new GameObject("Saisie du code");
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
				I = gameObject.AddComponent<CodePrompt>();
				I.Build();
			}
			I.title.text = caption;
			I.Manette();
			I.field.text = "";
			I.done = onCode;
			I.root.gameObject.SetActive(value: true);
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
			if (!GameInput.UsingPad)
			{
				I.field.ActivateInputField();
			}
			if (EventSystem.current != null && !GameInput.UsingPad)
			{
				EventSystem.current.SetSelectedGameObject(I.field.gameObject);
			}
		}

		private void Build()
		{
			Canvas canvas = gameObject.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = 60;
			CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
			UI.Echelle(canvasScaler);
			gameObject.AddComponent<GraphicRaycaster>();
			root = UI.Panel(transform, "Serrure à code", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440f, 610f), UI.PanelColor);
			title = UI.Label(root, "Titre", "", 30f, UI.Ink, new Vector2(20f, -24f), new Vector2(400f, 50f), TextAlignmentOptions.Top);
			field = UI.Input(root, "Code", "", new Vector2(90f, -84f), new Vector2(260f, 64f));
			field.characterLimit = 4;
			field.contentType = TMP_InputField.ContentType.Pin;
			field.onSubmit.AddListener((string _) =>
			{
				Submit();
			});
			// pavé de chiffres : le code se tape aussi à la souris et à la manette
			string[] keys = new string[12] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "EFF.", "0", "OK" };
			for (int i = 0; i < 12; i++)
			{
				string key = keys[i];
				UI.Button(root, "Touche " + key, key, new Vector2(65f + i % 3 * 108f, -172f - i / 3 * 86f), new Vector2(98f, 76f), key == "OK", () =>
				{
					Press(key);
				});
			}
			annuler = UI.Button(root, "Annuler", "ANNULER", new Vector2(65f, -528f), new Vector2(314f, 54f), primary: false, Close).GetComponentInChildren<TMP_Text>();
			root.gameObject.SetActive(value: false);
		}

		// à la manette le code se tape sur le pavé : le champ ne prend pas la main, sinon CROIX validerait en même temps qu'elle tape
		private void Manette()
		{
			pad = GameInput.UsingPad;
			field.interactable = !pad;
			annuler.text = (pad ? (GameInput.East + "  ANNULER") : "ANNULER");
		}

		private void Press(string key)
		{
			if (key == "OK")
			{
				Submit();
			}
			else if (key == "EFF.")
			{
				field.text = (field.text.Length > 0) ? field.text.Substring(0, field.text.Length - 1) : "";
			}
			else if (field.text.Length < 4)
			{
				field.text += key;
			}
		}

		/// <summary>Chiffres déjà tapés (essai automatique de la manette).</summary>
		public static int Typed => Open ? I.field.text.Length : 0;

		private void Submit()
		{
			string text = field.text;
			if (text.Length != 4)
			{
				title.text = "Le code fait 4 chiffres";
				return;
			}
			Action<string> action = done;
			Close();
			action?.Invoke(text);
		}

		private void Close()
		{
			root.gameObject.SetActive(value: false);
			Cursor.lockState = CursorLockMode.Locked;
			Cursor.visible = false;
			done = null;
		}

		private void Update()
		{
			if (!Open)
			{
				return;
			}
			if (pad != GameInput.UsingPad)
			{
				Manette();
			}
			if (GameInput.Down(Act.Back))
			{
				Close();
			}
		}
	}
}
