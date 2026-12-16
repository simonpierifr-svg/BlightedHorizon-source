using UnityEngine;

namespace BlightedHorizon
{
	public static class Palette
	{
		public static readonly Color Forest = Hex("4F6236");

		public static readonly Color Prairie = Hex("7A8048");

		public static readonly Color Sand = Hex("BFA678");

		public static readonly Color Rock = Hex("77736C");

		public static readonly Color Snow = Hex("E6E9EC");

		public static readonly Color Mud = Hex("4A4636");

		public static readonly Color Asphalt = Hex("3B3D3C");

		public static readonly Color Concrete = Hex("8B8D86");

		public static readonly Color Brick = Hex("7C5B4D");

		public static readonly Color Plaster = Hex("A49F8D");

		public static readonly Color Rust = Hex("7A4A32");

		public static readonly Color Wood = Hex("7A644A");

		public static readonly Color Bark = Hex("4A3A2A");

		public static readonly Color Pine = Hex("2F4A2C");

		public static readonly Color Leaf = Hex("4F6830");

		public static readonly Color Palm = Hex("5C7A3A");

		public static readonly Color DeadWood = Hex("5A554C");

		public static readonly Color Water = Hex("1D4650");

		public static readonly Color Shadow = Hex("2A3138");

		public static readonly Color Tape = Hex("E8B923");

		public static readonly Color Virus = Hex("9D6FE0");

		public static readonly Color Survivor = Hex("2F3A40");

		public static readonly Color SurvivorDark = Hex("1F262A");

		public static readonly Color Skin = Hex("9A8F84");

		public static readonly Color SunDay = Hex("FFF2DC");

		public static readonly Color SunDusk = Hex("FFA868");

		public static readonly Color Moon = Hex("7F9CC8");

		public static readonly Color FogDay = Hex("B4C2C6");

		public static readonly Color FogDusk = Hex("D89A68");

		public static readonly Color FogNight = Hex("0A1017");

		public static readonly Color SkyDay = Hex("7FA3CC");

		public static readonly Color SkyNight = Hex("05080F");

		public static readonly Color SkyTint = Hex("8A96A6");

		public static readonly Color GroundBounce = Hex("5A5548");

		public static Color Hex(string hex)
		{
			ColorUtility.TryParseHtmlString("#" + hex, out var color);
			return color;
		}
	}
}
