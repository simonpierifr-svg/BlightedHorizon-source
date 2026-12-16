using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
	public static class Lights
	{
		public static Light Point(GameObject go, Color color, float lumens, float range, bool shadows)
		{
			go.AddHDLight(LightType.Point);
			Light component = go.GetComponent<Light>();
			component.color = color;
			component.lightUnit = LightUnit.Lumen;
			component.intensity = lumens;
			component.range = range;
			component.shadows = (shadows ? LightShadows.Soft : LightShadows.None);
			Fade(go, range);
			return component;
		}

		private static void Fade(GameObject go, float range)
		{
			HDAdditionalLightData component = go.GetComponent<HDAdditionalLightData>();
			if (!(component == null))
			{
				component.fadeDistance = Mathf.Clamp(range * 8f, 60f, 220f);
				component.shadowFadeDistance = Mathf.Min(component.shadowFadeDistance, 60f);
			}
		}

		public static Light Spot(GameObject go, Color color, float lumens, float range, float angle, float inner, bool shadows)
		{
			go.AddHDLight(LightType.Spot);
			Light component = go.GetComponent<Light>();
			component.color = color;
			component.spotAngle = angle;
			component.innerSpotAngle = inner;
			component.lightUnit = LightUnit.Lumen;
			component.intensity = lumens;
			component.range = range;
			component.shadows = (shadows ? LightShadows.Soft : LightShadows.None);
			Fade(go, range);
			return component;
		}

		public static Light Sun(GameObject go, Color color, float lux)
		{
			go.AddHDLight(LightType.Directional);
			Light component = go.GetComponent<Light>();
			component.color = color;
			component.lightUnit = LightUnit.Lux;
			component.intensity = lux;
			component.shadows = LightShadows.Soft;
			return component;
		}
	}
}
