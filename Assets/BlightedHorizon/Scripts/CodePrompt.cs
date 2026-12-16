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
			I.field.text = "";
			I.done = onCode;
			I.root.gameObject.SetActive(value: true);
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
			I.field.ActivateInputField();
			if (EventSystem.current != null)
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
			canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
			gameObject.AddComponent<GraphicRaycaster>();
			root = UI.Panel(transform, "Serrure à code", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 260f), UI.PanelColor);
			title = UI.Label(root, "Titre", "", 30f, UI.Ink, new Vector2(0f, -24f), new Vector2(480f, 50f), TextAlignmentOptions.Top);
			field = UI.Input(root, "Code", "", new Vector2(0f, -20f), new Vector2(260f, 64f));
			field.characterLimit = 4;
			field.contentType = TMP_InputField.ContentType.Pin;
			field.onSubmit.AddListener((string _) =>
			{
				Submit();
			});
			UI.Button(root, "Valider", "VALIDER", new Vector2(-90f, -90f), new Vector2(170f, 54f), primary: true, Submit);
			UI.Button(root, "Annuler", "ANNULER", new Vector2(90f, -90f), new Vector2(170f, 54f), primary: false, Close);
			root.gameObject.SetActive(value: false);
		}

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
			if (Open && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
			{
				Close();
			}
		}
	}
}
