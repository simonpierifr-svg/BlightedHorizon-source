using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
	public static class Mats
	{
		private static Material line;

		private static Material Template(string name, string shader)
		{
			Material material = Resources.Load<Material>("Materiaux/" + name);
			if (material != null)
			{
				return material;
			}
			Shader shader2 = Shader.Find(shader);
			if (!(shader2 != null))
			{
				return null;
			}
			return new Material(shader2);
		}

		public static Material Lit(Color? color = null, float smoothness = 0.15f, float metallic = 0f)
		{
			Material material = new Material(Template("Lit", "HDRP/Lit"));
			material.SetColor("_BaseColor", color ?? Color.white);
			material.SetFloat("_Smoothness", smoothness);
			material.SetFloat("_Metallic", metallic);
			material.enableInstancing = true;
			return material;
		}

		public static void Albedo(Material m, Texture tex)
		{
			if (tex != null)
			{
				m.SetTexture("_BaseColorMap", tex);
			}
		}

		public static Texture GetAlbedo(Material m)
		{
			if (!m.HasProperty("_BaseColorMap"))
			{
				return null;
			}
			return m.GetTexture("_BaseColorMap");
		}

		public static void Tiling(Material m, Vector2 scale)
		{
			m.SetTextureScale("_BaseColorMap", scale);
		}

		public static void Normal(Material m, Texture tex, float strength = 1f)
		{
			if (!(tex == null))
			{
				m.SetTexture("_NormalMap", tex);
				m.SetFloat("_NormalScale", strength);
				m.EnableKeyword("_NORMALMAP");
				m.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
			}
		}

		public static void Mask(Material m, Texture tex, float smoothMax = 0.75f, float metal = 0f)
		{
			if (!(tex == null) && m.HasProperty("_MaskMap"))
			{
				m.SetTexture("_MaskMap", tex);
				m.EnableKeyword("_MASKMAP");
				m.SetFloat("_SmoothnessRemapMin", 0f);
				m.SetFloat("_SmoothnessRemapMax", smoothMax);
				m.SetFloat("_AORemapMin", 0f);
				m.SetFloat("_AORemapMax", 1f);
				m.SetFloat("_MetallicRemapMin", 0f);
				m.SetFloat("_MetallicRemapMax", metal);
			}
		}

		public static void Cutout(Material m, float cutoff = 0.4f, bool doubleSided = true)
		{
			HDMaterial.SetAlphaClipping(m, value: true);
			HDMaterial.SetAlphaCutoff(m, cutoff);
			if (doubleSided)
			{
				DoubleSided(m);
			}
			HDMaterial.ValidateMaterial(m);
		}

		public static void SameNormalBothSides(Material m)
		{
			m.SetFloat("_DoubleSidedNormalMode", 2f);
			HDMaterial.ValidateMaterial(m);
		}

		public static void DoubleSided(Material m)
		{
			m.SetFloat("_DoubleSidedEnable", 1f);
			m.SetFloat("_CullMode", 0f);
			m.SetFloat("_CullModeForward", 0f);
			m.EnableKeyword("_DOUBLESIDED_ON");
			m.doubleSidedGI = true;
			HDMaterial.ValidateMaterial(m);
		}

		public static void Transparent(Material m, bool reflections = true)
		{
			HDMaterial.SetSurfaceType(m, transparent: true);
			m.SetFloat("_BlendMode", 0f);
			m.SetFloat("_ZWrite", 0f);
			if (!reflections)
			{
				m.SetFloat("_ReceivesSSRTransparent", 0f);
				m.SetFloat("_EnableFogOnTransparent", 1f);
			}
			HDMaterial.ValidateMaterial(m);
		}

		public static void Emissive(Material m, Color color, float nits)
		{
			HDMaterial.SetUseEmissiveIntensity(m, value: true);
			m.SetColor("_EmissiveColorLDR", color);
			HDMaterial.SetEmissiveIntensity(m, nits, EmissiveIntensityUnit.Nits);
			HDMaterial.ValidateMaterial(m);
		}

		public static Material Particles(bool additive = false, float intensity = 1f, bool light = false)
		{
			Material material = new Material(Template("Particules", "BlightedHorizon/Particules"));
			material.SetFloat("_SrcBlend", 5f);
			material.SetFloat("_DstBlend", additive ? 1 : 10);
			material.SetFloat("_Intensity", intensity);
			material.SetFloat("_UseExposure", light ? 1f : 0f);
			return material;
		}

		public static void ParticleTexture(Material m, Texture tex)
		{
			if (tex != null)
			{
				m.SetTexture("_BaseMap", tex);
			}
		}

		public static Material Line()
		{
			if (line == null)
			{
				line = Particles();
			}
			return line;
		}

		public static Material Terrain()
		{
			Material material = Template("Terrain", "HDRP/TerrainLit");
			if (material == null)
			{
				return null;
			}
			Material material2 = new Material(material);
			if (!Kenney.On)
			{
				material2.EnableKeyword("_MASKMAP");
			}
			material2.EnableKeyword("_NORMALMAP");
			material2.EnableKeyword("_TERRAIN_8_LAYERS");
			material2.EnableKeyword("_TERRAIN_BLEND_HEIGHT");
			if (material2.HasProperty("_HeightTransition"))
			{
				material2.SetFloat("_HeightTransition", 0.25f);
			}
			if (material2.HasProperty("_EnableHeightBlend"))
			{
				material2.SetFloat("_EnableHeightBlend", 1f);
			}
			return material2;
		}
	}
}
