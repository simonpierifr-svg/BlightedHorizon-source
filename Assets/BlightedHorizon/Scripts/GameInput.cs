using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace BlightedHorizon
{
	public static class GameInput
	{
		private struct TapHold
		{
			public bool tap;

			public bool hold;

			private float t;

			private bool fired;

			private bool down;

			private bool was;

			public void Update(bool pressed, float dt, bool blocked)
			{
				tap = (hold = false);
				// seul un nouvel appui compte : un bouton resté enfoncé en fermant un menu ne déclenche rien
				bool fresh = pressed && !was;
				was = pressed;
				if (blocked)
				{
					down = false;
				}
				else if (fresh)
				{
					down = true;
					t = 0f;
					fired = false;
				}
				else if (pressed && down)
				{
					t += dt;
					if (!fired && t >= 0.32f)
					{
						hold = true;
						fired = true;
					}
				}
				else if (down)
				{
					down = false;
					if (!fired)
					{
						tap = true;
					}
				}
			}
		}

		private enum Family
		{
			Xbox = 0,
			PlayStation = 1,
			Switch = 2
		}

		public static float PadSensitivity = 1f;

		public static bool InvertY;

		private static bool crouchLatch;

		private static bool sprintLatch;

		private static float stillT;

		public static bool RumbleOn = true;

		private static TapHold north;

		private static TapHold west;

		/// <summary>Le carré sert à « utiliser » ce que le joueur a devant lui : il ne recharge pas en même temps.</summary>
		public static bool WestTaken;

		private static TapHold up;

		private static TapHold dn;

		public static Gamepad Pad => Gamepad.current;

		private static UnityEngine.InputSystem.Controls.ButtonControl Touch => (Pad as DualShockGamepad)?.touchpadButton;

		public static bool UsingPad { get; private set; }

		public static bool UiOpen { get; private set; }

		private static Family Fam
		{
			get
			{
				Gamepad pad = Pad;
				if (pad == null)
				{
					return Family.Xbox;
				}
				if (pad is DualShockGamepad)
				{
					return Family.PlayStation;
				}
				string text = pad.displayName + " " + pad.description.product;
				if (text.Contains("Pro Controller") || text.Contains("Switch") || text.Contains("Joy-Con"))
				{
					return Family.Switch;
				}
				if (text.Contains("DualSense") || text.Contains("DualShock") || text.Contains("Wireless Controller"))
				{
					return Family.PlayStation;
				}
				return Family.Xbox;
			}
		}

		public static string South
		{
			get
			{
				if (Fam != Family.PlayStation)
				{
					if (Fam != Family.Switch)
					{
						return "A";
					}
					return "B";
				}
				return "CROIX";
			}
		}

		public static string East
		{
			get
			{
				if (Fam != Family.PlayStation)
				{
					if (Fam != Family.Switch)
					{
						return "B";
					}
					return "A";
				}
				return "ROND";
			}
		}

		public static string West
		{
			get
			{
				if (Fam != Family.PlayStation)
				{
					if (Fam != Family.Switch)
					{
						return "X";
					}
					return "Y";
				}
				return "CARRÉ";
			}
		}

		public static string North
		{
			get
			{
				if (Fam != Family.PlayStation)
				{
					if (Fam != Family.Switch)
					{
						return "Y";
					}
					return "X";
				}
				return "TRIANGLE";
			}
		}

		public static string LB
		{
			get
			{
				if (Fam != Family.PlayStation)
				{
					if (Fam != Family.Switch)
					{
						return "LB";
					}
					return "L";
				}
				return "L1";
			}
		}

		public static string RB
		{
			get
			{
				if (Fam != Family.PlayStation)
				{
					if (Fam != Family.Switch)
					{
						return "RB";
					}
					return "R";
				}
				return "R1";
			}
		}

		public static string LT
		{
			get
			{
				if (Fam != Family.PlayStation)
				{
					if (Fam != Family.Switch)
					{
						return "LT";
					}
					return "ZL";
				}
				return "L2";
			}
		}

		public static string RT
		{
			get
			{
				if (Fam != Family.PlayStation)
				{
					if (Fam != Family.Switch)
					{
						return "RT";
					}
					return "ZR";
				}
				return "R2";
			}
		}

		public static string Select
		{
			get
			{
				if (Fam != Family.PlayStation)
				{
					if (Fam != Family.Switch)
					{
						return "VUE";
					}
					return "−";
				}
				return (Pad != null && (Pad.displayName + Pad.description.product).Contains("DualSense")) ? "CREATE" : "SHARE";
			}
		}

		public static string Start
		{
			get
			{
				if (Fam != Family.PlayStation)
				{
					if (Fam != Family.Switch)
					{
						return "MENU";
					}
					return "+";
				}
				return "OPTIONS";
			}
		}

		public static Vector2 Move
		{
			get
			{
				Vector2 result = new Vector2((KHeld(Key.D) ? 1 : 0) - (KHeld(Key.A) ? 1 : 0), (KHeld(Key.W) ? 1 : 0) - (KHeld(Key.S) ? 1 : 0));
				Gamepad pad = Pad;
				if (pad != null)
				{
					Vector2 vector = pad.leftStick.ReadValue();
					if (vector.sqrMagnitude > 0.02f)
					{
						result += vector;
					}
				}
				if (!(result.sqrMagnitude > 1f))
				{
					return result;
				}
				return result.normalized;
			}
		}

		public static string Label(string key)
		{
			if (!UsingPad)
			{
				return key;
			}
			string text = key.ToUpperInvariant();
			if (text != null)
			{
				switch (text.Length)
				{
				case 1:
					switch (text[0])
					{
					case 'B':
					case 'E':
						return West;
					case 'X':
						return North;
					case 'R':
						return West;
					case 'T':
						return West + " (maintenir)";
					case 'F':
						return North + " (maintenir)";
					case 'V':
						return "R3";
					case 'M':
						return "▲ (maintenir)";
					case 'C':
						return East;
					case 'H':
						return Select;
					}
					break;
				case 3:
					switch (text[0])
					{
					case 'M':
						if (!(text == "MAJ"))
						{
							break;
						}
						return "L3";
					case 'T':
						if (!(text == "TAB"))
						{
							break;
						}
						return "▲";
					case '1':
						if (!(text == "1–6"))
						{
							break;
						}
						return LB + " / " + RB;
					}
					break;
				case 6:
					if (!(text == "ESPACE"))
					{
						break;
					}
					return South;
				case 5:
					if (!(text == "ÉCHAP"))
					{
						break;
					}
					return Start;
				case 4:
					if (!(text == "CLIC"))
					{
						break;
					}
					goto IL_01be;
				case 11:
					if (!(text == "CLIC GAUCHE"))
					{
						break;
					}
					goto IL_01be;
				case 10:
					{
						if (!(text == "CLIC DROIT"))
						{
							break;
						}
						return LT;
					}
					IL_01be:
					return RT;
				}
			}
			return key;
		}

		private static bool KDown(Key k)
		{
			return Keyboard.current?[k].wasPressedThisFrame ?? false;
		}

		private static bool KHeld(Key k)
		{
			return Keyboard.current?[k].isPressed ?? false;
		}

		public static bool Down(Act a)
		{
			Gamepad pad = Pad;
			Mouse current = Mouse.current;
			switch (a)
			{
			case Act.Jump:
				if (!KDown(Key.Space))
				{
					return pad?.buttonSouth.wasPressedThisFrame ?? false;
				}
				return true;
			case Act.Attack:
				if (current == null || !current.leftButton.wasPressedThisFrame)
				{
					return pad?.rightTrigger.wasPressedThisFrame ?? false;
				}
				return true;
			case Act.Aim:
				if (current == null || !current.rightButton.wasPressedThisFrame)
				{
					return pad?.leftTrigger.wasPressedThisFrame ?? false;
				}
				return true;
			case Act.Interact:
				if (!KDown(Key.E))
				{
					return pad?.buttonWest.wasPressedThisFrame ?? false;
				}
				return true;
			case Act.Barricade:
				if (!KDown(Key.B))
				{
					return pad?.buttonWest.wasPressedThisFrame ?? false;
				}
				return true;
			case Act.Alt:
				if (!KDown(Key.X))
				{
					return north.tap;
				}
				return true;
			case Act.Reload:
				if (!KDown(Key.R))
				{
					return west.tap;
				}
				return true;
			case Act.AmmoCycle:
				if (!KDown(Key.T))
				{
					return west.hold;
				}
				return true;
			case Act.Inventory:
				if (!KDown(Key.Tab))
				{
					// le pavé tactile de la manette PlayStation ouvre et ferme le sac
					return up.tap || (Touch?.wasPressedThisFrame ?? false);
				}
				return true;
			case Act.Map:
				if (!KDown(Key.M))
				{
					return up.hold;
				}
				return true;
			case Act.View:
				if (!KDown(Key.V))
				{
					return pad?.rightStickButton.wasPressedThisFrame ?? false;
				}
				return true;
			case Act.Torch:
				if (!KDown(Key.F))
				{
					return north.hold;
				}
				return true;
			case Act.Pause:
				if (!KDown(Key.Escape))
				{
					return pad?.startButton.wasPressedThisFrame ?? false;
				}
				return true;
			case Act.Back:
				if (!KDown(Key.Escape))
				{
					return pad?.buttonEast.wasPressedThisFrame ?? false;
				}
				return true;
			case Act.Help:
				return KDown(Key.H) || (!UiOpen && (pad?.selectButton.wasPressedThisFrame ?? false));
			case Act.Perf:
				return KDown(Key.F3);
			case Act.SlotNext:
				if (!UiOpen && pad != null)
				{
					return pad.rightShoulder.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame;
				}
				return false;
			case Act.SlotPrev:
				if (!UiOpen && pad != null)
				{
					return pad.leftShoulder.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame;
				}
				return false;
			case Act.Craft:
				if (!dn.tap)
				{
					return dn.hold;
				}
				return true;
			default:
				return false;
			}
		}

		public static bool Held(Act a)
		{
			Gamepad pad = Pad;
			Mouse current = Mouse.current;
			switch (a)
			{
			case Act.Crouch:
				if (!KHeld(Key.C))
				{
					return crouchLatch;
				}
				return true;
			case Act.Sprint:
				if (!KHeld(Key.LeftShift))
				{
					return sprintLatch;
				}
				return true;
			case Act.Attack:
				if (current == null || !current.leftButton.isPressed)
				{
					return pad?.rightTrigger.isPressed ?? false;
				}
				return true;
			case Act.Aim:
				if (current == null || !current.rightButton.isPressed)
				{
					return pad?.leftTrigger.isPressed ?? false;
				}
				return true;
			case Act.Jump:
			case Act.SwimUp:
				if (!KHeld(Key.Space))
				{
					return pad?.buttonSouth.isPressed ?? false;
				}
				return true;
			case Act.SwimDown:
				if (!KHeld(Key.C))
				{
					return pad?.buttonEast.isPressed ?? false;
				}
				return true;
			default:
				return false;
			}
		}

		public static Vector2 PadLook(float dt, bool aiming)
		{
			Gamepad pad = Pad;
			if (pad == null)
			{
				return Vector2.zero;
			}
			Vector2 vector = pad.rightStick.ReadValue();
			float magnitude = vector.magnitude;
			if (magnitude < 0.1f)
			{
				return Vector2.zero;
			}
			vector *= Mathf.Pow(Mathf.Clamp01(magnitude), 0.8f);
			float num = PadSensitivity * (aiming ? 0.45f : 1f);
			return new Vector2(vector.x * 230f * num * dt, vector.y * 165f * num * dt * (InvertY ? (-1f) : 1f));
		}

		public static void Rumble(float low, float high, float seconds)
		{
			Gamepad pad = Pad;
			if (pad != null && UsingPad && RumbleOn)
			{
				pad.SetMotorSpeeds(low, high);
				InputDriver.StopRumbleAt = Time.unscaledTime + seconds;
			}
		}

		internal static void Tick(bool uiOpen)
		{
			Gamepad pad = Pad;
			if (pad != null && PadActivity(pad))
			{
				UsingPad = true;
			}
			else if (KeyboardMouseActivity())
			{
				UsingPad = false;
			}
			UiOpen = uiOpen;
			if (pad == null)
			{
				UsingPad = false;
				crouchLatch = (sprintLatch = false);
				north = (west = (up = (dn = default)));
				return;
			}
			// une image qui traîne ne doit pas transformer un appui court en appui long
			float unscaledDeltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
			north.Update(pad.buttonNorth.isPressed || pad.buttonNorth.wasPressedThisFrame, unscaledDeltaTime, uiOpen);
			west.Update(pad.buttonWest.isPressed || pad.buttonWest.wasPressedThisFrame, unscaledDeltaTime, uiOpen || WestTaken);
			up.Update(pad.dpad.up.isPressed || pad.dpad.up.wasPressedThisFrame, unscaledDeltaTime, uiOpen);
			dn.Update(pad.dpad.down.isPressed || pad.dpad.down.wasPressedThisFrame, unscaledDeltaTime, uiOpen);
			if (!uiOpen)
			{
				if (pad.buttonEast.wasPressedThisFrame)
				{
					crouchLatch = !crouchLatch;
				}
				if (pad.leftStickButton.wasPressedThisFrame)
				{
					sprintLatch = !sprintLatch;
					if (sprintLatch)
					{
						crouchLatch = false;
					}
				}
				if (pad.buttonSouth.wasPressedThisFrame)
				{
					crouchLatch = false;
				}
			}
			if (pad.leftStick.ReadValue().magnitude < 0.2f)
			{
				stillT += Time.unscaledDeltaTime;
				if (stillT > 0.25f)
				{
					sprintLatch = false;
				}
			}
			else
			{
				stillT = 0f;
			}
			if (KHeld(Key.C) || KHeld(Key.LeftShift))
			{
				crouchLatch = false;
				sprintLatch = false;
			}
		}

		private static bool PadActivity(Gamepad p)
		{
			if (p.leftStick.ReadValue().sqrMagnitude > 0.09f || p.rightStick.ReadValue().sqrMagnitude > 0.09f)
			{
				return true;
			}
			if (p.leftTrigger.ReadValue() > 0.3f || p.rightTrigger.ReadValue() > 0.3f)
			{
				return true;
			}
			if (Touch != null && Touch.wasPressedThisFrame)
			{
				return true;
			}
			if (!p.buttonSouth.wasPressedThisFrame && !p.buttonEast.wasPressedThisFrame && !p.buttonWest.wasPressedThisFrame && !p.buttonNorth.wasPressedThisFrame && !p.startButton.wasPressedThisFrame && !p.selectButton.wasPressedThisFrame && !p.leftShoulder.wasPressedThisFrame && !p.rightShoulder.wasPressedThisFrame)
			{
				return p.dpad.ReadValue().sqrMagnitude > 0.1f;
			}
			return true;
		}

		private static bool KeyboardMouseActivity()
		{
			Keyboard current = Keyboard.current;
			if (current != null && current.anyKey.wasPressedThisFrame)
			{
				return true;
			}
			Mouse current2 = Mouse.current;
			if (current2 == null || current2.name.StartsWith("VirtualMouse"))
			{
				return false;
			}
			if (!(current2.delta.ReadValue().sqrMagnitude > 4f) && !current2.leftButton.wasPressedThisFrame)
			{
				return current2.rightButton.wasPressedThisFrame;
			}
			return true;
		}
	}
}
