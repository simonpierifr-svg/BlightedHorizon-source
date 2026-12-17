using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon.EditorTools
{
	/// Matériaux de décalques HDRP (salissures de façades, humidité et poussière des intérieurs) créés à partir des textures D_*.
	/// Appelé au début de chaque build : le shader HDRP/Decal est ainsi référencé par un asset et inclus dans le jeu.
	public static class DecalMaterials
	{
		static readonly string[] Ids = { "D_pied", "D_coulures", "D_humidite", "D_poussiere", "D_tache" };

		// bandes murales : répétées en largeur ; taches (sol, plafond) : bornées dans les deux sens
		static TextureWrapMode WrapU(string id) => id == "D_poussiere" || id == "D_tache" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;

		public static void Ensure()
		{
			Shader sh = Shader.Find("HDRP/Decal");
			if (sh == null) { Debug.LogWarning("Décalques : shader HDRP/Decal introuvable"); return; }
			foreach (string id in Ids)
			{
				string texPath = "Assets/Resources/Textures/" + id + ".png";
				var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
				if (ti == null) continue;
				if (ti.wrapModeU != WrapU(id) || ti.wrapModeV != TextureWrapMode.Clamp || ti.alphaSource != TextureImporterAlphaSource.FromInput || !ti.alphaIsTransparency)
				{
					ti.wrapModeU = WrapU(id);
					ti.wrapModeV = TextureWrapMode.Clamp;
					ti.alphaSource = TextureImporterAlphaSource.FromInput;
					ti.alphaIsTransparency = true;
					ti.sRGBTexture = true;
					ti.maxTextureSize = 1024;
					ti.SaveAndReimport();
				}
				var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
				string matPath = "Assets/Resources/Materiaux/" + id + ".mat";
				var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
				bool created = mat == null;
				if (created) mat = new Material(sh);
				mat.shader = sh;
				mat.SetTexture("_BaseColorMap", tex);
				mat.SetColor("_BaseColor", Color.white);
				mat.SetFloat("_AffectAlbedo", 1f);
				mat.SetFloat("_AffectNormal", 0f);
				mat.SetFloat("_AffectAO", 0f);
				mat.SetFloat("_AffectMetal", 0f);
				mat.SetFloat("_AffectSmoothness", 0f);
				mat.SetFloat("_AffectEmission", 0f);
				mat.SetFloat("_DecalBlend", 1f);
				mat.enableInstancing = true;
				HDMaterial.ValidateMaterial(mat);
				if (created) AssetDatabase.CreateAsset(mat, matPath);
				else EditorUtility.SetDirty(mat);
			}
			AssetDatabase.SaveAssets();
		}
	}
}
