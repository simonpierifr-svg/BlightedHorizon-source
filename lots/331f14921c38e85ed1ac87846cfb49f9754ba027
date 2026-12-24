using UnityEditor;

namespace BlightedHorizon.EditorTools
{
	/// Réglages d'import des décors photogrammétriques (FBX + textures JPG/PNG du dossier Resources/Props).
	/// Les anciens décors (prefabs + PNG) ne sont pas concernés : seuls les FBX et les textures *_hd.jpg / *_mask_hd.png des dossiers à FBX le sont.
	public class PropImportSettings : AssetPostprocessor
	{
		static bool InProps(string p) => p.Replace('\\', '/').Contains("/Resources/Props/");

		static bool FbxFolder(string p)
		{
			string dir = System.IO.Path.GetDirectoryName(p);
			return System.IO.Directory.GetFiles(dir, "*.fbx").Length > 0;
		}

		static bool InWeapons(string p) => p.Replace('\\', '/').Contains("/Resources/Weapons/") && System.IO.Directory.GetFiles(System.IO.Path.GetDirectoryName(p), "*.fbx").Length > 0;

		// façades et toitures photo ajoutées pour les bâtiments réalistes (les anciennes W_brique/W_enduit/W_beton gardent leurs réglages)
		static readonly string[] Facades = { "R_tuiles", "R_ardoise", "R_bitume", "W_enduit_use", "W_enduit_ocre", "W_brique_peinte", "W_beton_tache",
			"I_parquet", "I_chevrons", "I_carrelage", "I_lino", "I_garage", "I_moquette", "I_peinture", "I_parpaing", "I_platre_blanc", "I_enduit_bleu", "I_plafond_platre", "I_dalles_plafond", "I_peint_vert" };

		static bool NewFacade(string p)
		{
			if (!p.Replace('\\', '/').Contains("/Resources/Textures/")) return false;
			string n = System.IO.Path.GetFileNameWithoutExtension(p);
			foreach (string f in Facades) if (n == f || n.StartsWith(f + "_")) return true;
			return false;
		}

		void OnPreprocessModel()
		{
			if (InWeapons(assetPath) && assetPath.EndsWith(".fbx"))
			{
				// armes : les noms de matériaux (pièces) servent à retrouver les textures
				var wi = (ModelImporter)assetImporter;
				wi.importAnimation = false;
				wi.animationType = ModelImporterAnimationType.None;
				wi.importCameras = false;
				wi.importLights = false;
				wi.importNormals = ModelImporterNormals.Import;
				wi.importTangents = ModelImporterTangents.CalculateMikk;
				return;
			}
			if (RueImport.Concerne(assetPath)) { RueImport.Modele((ModelImporter)assetImporter); return; }
			if (!InProps(assetPath) || !assetPath.EndsWith(".fbx")) return;
			var mi = (ModelImporter)assetImporter;
			mi.materialImportMode = ModelImporterMaterialImportMode.None;
			mi.importAnimation = false;
			mi.animationType = ModelImporterAnimationType.None;
			mi.importCameras = false;
			mi.importLights = false;
			mi.importBlendShapes = false;
			mi.isReadable = true; // les petits débris deviennent des détails du terrain (maillage recopié)
			mi.meshCompression = ModelImporterMeshCompression.Low;
			mi.importNormals = ModelImporterNormals.Import;
			mi.importTangents = ModelImporterTangents.CalculateMikk;
			mi.useFileScale = true;
			mi.globalScale = 1f;
			mi.addCollider = false;
		}

		void OnPreprocessTexture()
		{
			if (RueImport.Concerne(assetPath)) { RueImport.Texture((TextureImporter)assetImporter, assetPath); return; }
			if (!(InProps(assetPath) && FbxFolder(assetPath)) && !InWeapons(assetPath) && !NewFacade(assetPath) && !assetPath.Contains("/Resources/Characters/civil_")) return;
			var ti = (TextureImporter)assetImporter;
			string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
			ti.mipmapEnabled = true;
			ti.maxTextureSize = 2048;
			ti.textureCompression = TextureImporterCompression.CompressedHQ;
			ti.anisoLevel = 4;
			if (n.Contains("_nor"))
			{
				ti.textureType = TextureImporterType.NormalMap;
				ti.sRGBTexture = false;
			}
			else if (n.Contains("_mask"))
			{
				ti.textureType = TextureImporterType.Default;
				ti.sRGBTexture = false;
				ti.alphaSource = TextureImporterAlphaSource.FromInput;
			}
			else
			{
				ti.textureType = TextureImporterType.Default;
				ti.sRGBTexture = true;
				if (n.EndsWith("_diff_decoupe_hd") || n.EndsWith("_diff_hd") && assetPath.EndsWith(".png") && (n.StartsWith("grass_") || n.StartsWith("shrub_") || n.StartsWith("weed_")))
				{
					// plantes découpées : la surface couverte reste la même au loin, sinon les brins disparaissent
					ti.alphaIsTransparency = true;
					ti.alphaSource = TextureImporterAlphaSource.FromInput;
					ti.mipMapsPreserveCoverage = true;
					ti.alphaTestReferenceValue = 0.5f;
				}
			}
		}
	}
}
