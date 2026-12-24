using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BlightedHorizon.EditorTools
{
    /// <summary>
    /// Réglages d'import de Assets/Resources/Rue/ d'après la fin du nom : _nor = relief, _mask / _lin = linéaire, le reste = couleur.
    /// ATTENTION : cette classe ne doit définir ni OnPreprocessTexture, ni OnPreprocessModel, ni OnPreprocessAudio. Unity mêle la liste des classes
    /// qui les définissent à l'empreinte de CHAQUE texture, modèle ou son : en ajouter une réimporterait tout le projet (des heures, et le disque plein).
    /// Images et modèles passent donc par PropImportSettings, qui existait déjà ; les sons sont réglés après leur premier import.
    /// </summary>
    public class RueImport : AssetPostprocessor
    {
        public static bool Concerne(string p) => p.Replace('\\', '/').StartsWith("Assets/Resources/Rue/", StringComparison.Ordinal);

        static bool Fin(string n, string f) => n.EndsWith(f, StringComparison.OrdinalIgnoreCase);

        /// Images dont le bord ne doit pas revenir de l'autre côté : particules, décalques, planches et cartes posées une seule fois.
        static readonly string[] SansRepetition = { "coulure", "mousse", "volutes_lin", "couronnes", "brume", "goutte", "flaques_lin", "interieurs" };

        public static void Texture(TextureImporter ti, string chemin)
        {
            string n = Path.GetFileNameWithoutExtension(chemin);
            bool relief = Fin(n, "_nor"), lineaire = Fin(n, "_mask") || Fin(n, "_lin");
            ti.textureType = relief ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !relief && !lineaire;
            ti.mipmapEnabled = true;
            ti.streamingMipmaps = false;    // textures posées par script ou en global : le chargement progressif les laisserait floues
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            // carte des creux du sol : les blocs de la compression se verraient dans le bord des flaques
            if (n == "flaques_lin") ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = Array.IndexOf(SansRepetition, n) >= 0 ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            ti.anisoLevel = 8;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            // couleur étendue sous les pixels transparents : pas de liseré sombre au bord des découpes
            ti.alphaIsTransparency = !relief && !lineaire && ti.DoesSourceTextureHaveAlpha();
        }

        public static void Modele(ModelImporter mi)
        {
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.isReadable = true;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.addCollider = false;
        }

        static void OnPostprocessAllAssets(string[] importes, string[] supprimes, string[] deplaces, string[] anciens)
        {
            foreach (string p in importes)
            {
                if (!Concerne(p) || !(AssetImporter.GetAtPath(p) is AudioImporter ai)) continue;
                AudioImporterSampleSettings s = ai.defaultSampleSettings;
                // les boucles restent compressées en mémoire, les petits bruits sont prêts à jouer
                AudioClipLoadType type = new FileInfo(p).Length > 60000 ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                if (s.loadType == type && s.compressionFormat == AudioCompressionFormat.Vorbis && Mathf.Abs(s.quality - 0.6f) < 0.01f) continue;
                s.loadType = type; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.6f;
                ai.defaultSampleSettings = s;
                ai.SaveAndReimport();
            }
        }
    }
}
