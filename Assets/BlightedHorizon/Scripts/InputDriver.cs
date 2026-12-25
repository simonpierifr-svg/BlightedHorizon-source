using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BlightedHorizon
{
	[DefaultExecutionOrder(-500)]
	public class InputDriver : MonoBehaviour
	{
		internal static float StopRumbleAt;

		private VirtualMouseInput cursor;

		private RectTransform cursorRt;

		private Image cursorImg;

		private Image cursorEdge;

		private Canvas canvas;

		private int snapSoon;

		private float padHeld;

		private float padNext;

		private static readonly List<RaycastResult> rayBuf = new List<RaycastResult>();

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Boot()
		{
			if (!(Object.FindAnyObjectByType<InputDriver>() != null))
			{
				GameObject gameObject = new GameObject("Entrées (clavier, souris, manette)");
				Object.DontDestroyOnLoad(gameObject);
				gameObject.AddComponent<InputDriver>();
			}
		}

		private void Awake()
		{
			GameInput.RumbleOn = PlayerPrefs.GetInt("manette.vibrations", 1) == 1;
			GameInput.PadSensitivity = PlayerPrefs.GetFloat("manette.sensibilite", 1f);
			GameInput.InvertY = PlayerPrefs.GetInt("manette.inverser", 0) == 1;
			InputSystem.onDeviceChange += OnDeviceChange;
			BuildCursor();
			if (Gamepad.current != null)
			{
				Debug.Log("Manette détectée : " + Gamepad.current.displayName);
			}
		}

		private void OnDestroy()
		{
			InputSystem.onDeviceChange -= OnDeviceChange;
			Gamepad.current?.SetMotorSpeeds(0f, 0f);
		}

		private void OnDeviceChange(InputDevice device, InputDeviceChange change)
		{
			if (!(device is Gamepad))
			{
				return;
			}
			switch (change)
			{
			case InputDeviceChange.Added:
			case InputDeviceChange.Reconnected:
				Say("Manette connectée : " + device.displayName, "Tous les contrôles sont disponibles à la manette.");
				break;
			case InputDeviceChange.Removed:
			case InputDeviceChange.Disconnected:
			{
				Say("Manette déconnectée", "Le clavier et la souris restent actifs.");
				GameManager i = GameManager.I;
				if (i != null && i.LocalPlayer != null && GraphicsOptions.I != null && !GraphicsOptions.I.IsOpen && GameInput.UsingPad)
				{
					GraphicsOptions.I.Open();
				}
				break;
			}
			}
		}

		private static void Say(string title, string sub)
		{
			if (GameHud.I != null)
			{
				GameHud.I.Toast(title + "\n<size=70%>" + sub + "</size>", 4f);
			}
			Debug.Log(title);
		}

		private void BuildCursor()
		{
			GameObject gameObject = new GameObject("Curseur manette", typeof(RectTransform));
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			canvas = gameObject.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = 999;
			GameObject gameObject2 = new GameObject("Pointeur", typeof(RectTransform));
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			cursorImg = gameObject2.AddComponent<Image>();
			cursorImg.color = new Color(0.95f, 0.77f, 0.24f, 0.95f);
			cursorImg.raycastTarget = false;
			cursorRt = gameObject2.GetComponent<RectTransform>();
			cursorRt.sizeDelta = new Vector2(20f, 20f);
			cursorRt.pivot = new Vector2(0.5f, 0.5f);
			cursorRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
			GameObject gameObject3 = new GameObject("Contour", typeof(RectTransform));
			gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
			cursorEdge = gameObject3.AddComponent<Image>();
			cursorEdge.color = new Color(0.04f, 0.05f, 0.06f, 0.9f);
			cursorEdge.raycastTarget = false;
			RectTransform component = gameObject3.GetComponent<RectTransform>();
			component.anchorMin = Vector2.zero;
			component.anchorMax = Vector2.one;
			component.offsetMin = new Vector2(5f, 5f);
			component.offsetMax = new Vector2(-5f, -5f);
			RectTransform rectTransform = cursorRt;
			Vector2 anchorMin = (cursorRt.anchorMax = Vector2.zero);
			rectTransform.anchorMin = anchorMin;
			cursor = gameObject.AddComponent<VirtualMouseInput>();
			cursor.cursorMode = VirtualMouseInput.CursorMode.SoftwareCursor;
			cursor.cursorTransform = cursorRt;
			cursor.cursorGraphic = cursorImg;
			cursor.cursorSpeed = 1300f;
			cursor.scrollSpeed = 25f;
			cursor.stickAction = new InputActionProperty(new InputAction("Curseur", InputActionType.Value, "<Gamepad>/leftStick", null, null, "Vector2"));
			cursor.leftButtonAction = new InputActionProperty(new InputAction("Clic", InputActionType.Button, "<Gamepad>/buttonSouth"));
			cursor.rightButtonAction = new InputActionProperty(new InputAction("Clic droit", InputActionType.Button, "<Gamepad>/buttonWest"));
			cursor.scrollWheelAction = new InputActionProperty(new InputAction("Défilement", InputActionType.Value, "<Gamepad>/rightStick", null, null, "Vector2"));
			cursor.enabled = false;
			ShowCursor(false);
		}

		// le losange a un contour : sans lui, un losange noir restait à l'écran après la fermeture d'un menu
		private void ShowCursor(bool on)
		{
			cursorImg.enabled = on;
			cursorEdge.enabled = on;
		}

		public void Snap(Vector2 dir)
		{
			EventSystem current = EventSystem.current;
			if (current == null || !cursor.enabled || cursor.virtualMouse == null || !cursor.virtualMouse.added)
			{
				return;
			}
			Vector2 anchoredPosition = cursorRt.anchoredPosition;
			Vector2 vector = anchoredPosition;
			float num = float.MaxValue;
			bool flag = false;
			PointerEventData pointerEventData = new PointerEventData(current);
			Graphic[] array = Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None);
			foreach (Graphic graphic in array)
			{
				if (!graphic.raycastTarget || !graphic.isActiveAndEnabled || graphic == cursorImg)
				{
					continue;
				}
				GameObject gameObject = graphic.gameObject;
				// serrure à code ouverte : la croix reste sur le pavé, sans partir vers la barre d'objets derrière
				if (CodePrompt.Open && !gameObject.transform.IsChildOf(CodePrompt.I.transform))
				{
					continue;
				}
				if (ExecuteEvents.GetEventHandler<IPointerClickHandler>(gameObject) != gameObject && ExecuteEvents.GetEventHandler<IBeginDragHandler>(gameObject) != gameObject)
				{
					continue;
				}
				Selectable component = gameObject.GetComponent<Selectable>();
				if (component != null && !component.IsInteractable())
				{
					continue;
				}
				RectTransform rectTransform = graphic.rectTransform;
				Vector2 vector2 = RectTransformUtility.WorldToScreenPoint(null, rectTransform.TransformPoint(rectTransform.rect.center));
				if (vector2.x < 0f || vector2.y < 0f || vector2.x > (float)Screen.width || vector2.y > (float)Screen.height)
				{
					continue;
				}
				Vector2 lhs = vector2 - anchoredPosition;
				float num2;
				if (dir == Vector2.zero)
				{
					num2 = lhs.sqrMagnitude;
				}
				else
				{
					float num3 = Vector2.Dot(lhs, dir);
					if (num3 < 6f)
					{
						continue;
					}
					num2 = num3 + Mathf.Abs(lhs.x * dir.y - lhs.y * dir.x) * 2.5f;
				}
				if (!(num2 >= num))
				{
					pointerEventData.position = vector2;
					rayBuf.Clear();
					current.RaycastAll(pointerEventData, rayBuf);
					if (rayBuf.Count != 0 && (rayBuf[0].gameObject == gameObject || rayBuf[0].gameObject.transform.IsChildOf(gameObject.transform)))
					{
						num = num2;
						vector = vector2;
						flag = true;
					}
				}
			}
			if (flag)
			{
				cursorRt.anchoredPosition = vector;
				InputState.Change(cursor.virtualMouse.position, vector);
			}
		}

		private static bool UiOpen()
		{
			bool typingOrOpen = InventoryUI.TypingOrOpen;
			bool flag = GameHud.I != null && GameHud.I.MapOpen;
			bool flag2 = GraphicsOptions.I != null && GraphicsOptions.I.IsOpen;
			bool flag3 = GameManager.I != null && GameManager.I.LocalPlayer != null && GameManager.I.Ready;
			bool flag4 = flag3 && GameManager.I.LocalPlayer.Stats != null && GameManager.I.LocalPlayer.Stats.IsDead;
			return ((typingOrOpen | flag | flag2) || !flag3) | flag4;
		}

		private void Update()
		{
			bool flag = UiOpen();
			GameInput.Tick(flag || Documents.Ouvert);
			if (StopRumbleAt > 0f && Time.unscaledTime >= StopRumbleAt)
			{
				StopRumbleAt = 0f;
				Gamepad.current?.SetMotorSpeeds(0f, 0f);
			}
			bool flag2 = ((GameInput.UsingPad && Gamepad.current != null) & flag) && (GameHud.I == null || !GameHud.I.MapOpen);
			// bouton encore enfoncé : on attend qu'il soit relâché, sinon le curseur est retiré au milieu d'un clic
			Gamepad held = Gamepad.current;
			if (cursor.enabled && !flag2 && held != null && (held.buttonSouth.isPressed || held.buttonWest.isPressed))
			{
				ShowCursor(false);
			}
			else if (flag2 != cursor.enabled)
			{
				if (flag2)
				{
					Mouse current = Mouse.current;
					cursorRt.anchoredPosition = ((current != null && !current.name.StartsWith("VirtualMouse") && !CodePrompt.Open) ? current.position.ReadValue() : new Vector2((float)Screen.width * 0.5f, (float)Screen.height * 0.5f));
				}
				if (flag2 && InventoryUI.I != null && InventoryUI.I.PadStart(out Vector2 depart))
				{
					cursorRt.anchoredPosition = depart;
				}
				cursor.enabled = flag2;
				ShowCursor(flag2);
				if (flag)
				{
					Cursor.visible = !flag2;
				}
				if (flag2)
				{
					snapSoon = 2;
				}
			}
			if (cursor.enabled && Gamepad.current != null)
			{
				if (snapSoon > 0 && --snapSoon == 0)
				{
					Snap(Vector2.zero);
				}
				Vector2 vector = Gamepad.current.dpad.ReadValue();
				Vector2 dir = ((Mathf.Abs(vector.x) > Mathf.Abs(vector.y)) ? new Vector2(Mathf.Sign(vector.x), 0f) : new Vector2(0f, Mathf.Sign(vector.y)));
				if (vector.sqrMagnitude < 0.25f)
				{
					padHeld = 0f;
					padNext = 0f;
				}
				else
				{
					if (padHeld >= padNext)
					{
						Snap(dir);
						padNext = ((padHeld == 0f) ? 0.35f : (padNext + 0.12f));
					}
					// une image lente ne doit pas compter pour un appui long
					padHeld += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
				}
			}
			if (GameInput.UsingPad && !flag && Cursor.lockState != CursorLockMode.Locked)
			{
				Cursor.lockState = CursorLockMode.Locked;
				Cursor.visible = false;
			}
		}
	}
}
