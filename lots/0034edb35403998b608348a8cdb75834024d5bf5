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
			if (!(InProps(assetPath) && FbxFolder(assetPath)) && !InWeapons(assetPath)) return;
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
			}
		}
	}
}
