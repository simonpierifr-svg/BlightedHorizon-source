using System.IO;
using UnityEditor;
using UnityEngine;

namespace BlightedHorizon.EditorTools
{
    /// <summary>
    /// Tools/RustPrototype/World &amp; Environment Builder :
    /// - matériaux : cuit la bibliothèque procédurale (couleur, relief, masque HDRP) en textures et matériaux dans Assets/BlightedHorizon/Generated ;
    /// - monde : lance une île de test (graine, taille) en mode jeu, sans toucher aux prefabs réseau ni aux sauvegardes ;
    /// - inspection en jeu : biome sous le joueur, compte des ressources/caisses/objets posés, liste des lieux avec téléportation ;
    /// - sauvegardes : ouvrir le dossier, sauvegarder, wipe carte / complet (hôte).
    /// </summary>
    public class WorldEnvironmentBuilder : EditorWindow
    {
        const string GenDir = "Assets/BlightedHorizon/Generated/Materials";
        int seed = 1717; int size = 1500; Vector2 scroll;

        [MenuItem("Tools/RustPrototype/World & Environment Builder")]
        static void Open() => GetWindow<WorldEnvironmentBuilder>("World & Environment");

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("Matériaux procéduraux", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Paille (branchages), maçonnerie, tôle rivetée, blindage HQM, béton fissuré, métal rouillé, sables, boue : couleur + normal map calculée depuis la hauteur + masque (métal, occlusion, lissé).", MessageType.None);
            if (GUILayout.Button("Cuire la bibliothèque de matériaux (Generated/Materials)")) BakeMaterials();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Monde de test", EditorStyles.boldLabel);
            seed = EditorGUILayout.IntField("Graine de l'île", seed);
            size = EditorGUILayout.IntSlider("Taille (m)", size, 800, 3000);
            if (GUILayout.Button(Application.isPlaying ? "Partie déjà lancée" : "Générer et jouer cette île (hôte solo)") && !Application.isPlaying) PlayIsland();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Inspection (en jeu)", EditorStyles.boldLabel);
            if (!Application.isPlaying || GameManager.I == null || !GameManager.I.Ready) EditorGUILayout.HelpBox("Lance une partie pour inspecter les biomes, ressources et lieux.", MessageType.Info);
            else Inspect();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Sauvegardes", EditorStyles.boldLabel);
            if (GUILayout.Button("Ouvrir le dossier des sauvegardes")) { Directory.CreateDirectory(SaveGame.Root); EditorUtility.RevealInFinder(SaveGame.Root); }
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Sauvegarder (F5)")) WorldPersistenceManager.SaveNow(true);
                if (GUILayout.Button("Wipe carte (Ctrl+F9)") && EditorUtility.DisplayDialog("Wipe", "Effacer constructions et objets posés ?", "Wipe", "Annuler")) WorldPersistenceManager.Wipe(false);
                if (GUILayout.Button("Wipe complet (Ctrl+F10)") && EditorUtility.DisplayDialog("Wipe", "Tout effacer, inventaires et plans compris ?", "Wipe", "Annuler")) WorldPersistenceManager.Wipe(true);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        void Inspect()
        {
            var gm = GameManager.I; var w = gm.world; var me = gm.LocalPlayer;
            if (me != null) EditorGUILayout.LabelField("Biome sous le joueur", w.BiomeAt(me.transform.position.x, me.transform.position.z).ToString());
            EditorGUILayout.LabelField("Ressources (nœuds)", Harvest.Count.ToString());
            EditorGUILayout.LabelField("Caisses de butin", gm.crates.Count.ToString());
            EditorGUILayout.LabelField("Objets posés / constructions", Deployable.All.Count + " / " + BuildingBlock.All.Count);
            EditorGUILayout.LabelField("Animaux / gardes", Animal.All.Count + " / " + Soldier.All.Count);
            EditorGUILayout.LabelField("Lieux (" + w.Pois.Count + ")", EditorStyles.miniBoldLabel);
            foreach (var p in w.Pois)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(p.displayName + "  (" + Mathf.RoundToInt(p.radius) + " m)");
                if (GUILayout.Button("Aller", GUILayout.Width(60)) && me != null) { var at = p.position + new Vector3(p.radius * 0.8f, 0, 0); at.y = w.HeightAt(at.x, at.z) + 0.3f; me.Teleport(at); }
                EditorGUILayout.EndHorizontal();
            }
            Repaint();
        }

        void PlayIsland()
        {
            var scene = EditorBuildSettings.scenes.Length > 0 ? EditorBuildSettings.scenes[0].path : null;
            if (scene != null && UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != scene) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene);
            var gen = Object.FindAnyObjectByType<WorldGenerator>(); if (gen != null) { gen.size = size; }
            SessionState.SetInt("bh.builder.seed", seed); EditorApplication.EnterPlaymode();
            EditorApplication.playModeStateChanged -= OnPlay; EditorApplication.playModeStateChanged += OnPlay;
        }
        static void OnPlay(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode) return; EditorApplication.playModeStateChanged -= OnPlay;
            int sd = SessionState.GetInt("bh.builder.seed", 1717); EditorApplication.delayCall += () => { if (NetBoot.I != null) NetBoot.I.StartSolo(sd); };
        }

        static void BakeMaterials()
        {
            Directory.CreateDirectory(GenDir); int n = 0;
            foreach (MaterialLibrary.Kind k in System.Enum.GetValues(typeof(MaterialLibrary.Kind)))
            {
                var m = MaterialLibrary.Build(k); string b = GenDir + "/" + k;
                File.WriteAllBytes(b + "_albedo.png", m.albedo.EncodeToPNG()); File.WriteAllBytes(b + "_normal.png", m.normal.EncodeToPNG()); File.WriteAllBytes(b + "_mask.png", m.mask.EncodeToPNG());
                AssetDatabase.ImportAsset(b + "_albedo.png"); AssetDatabase.ImportAsset(b + "_normal.png"); AssetDatabase.ImportAsset(b + "_mask.png");
                if (AssetImporter.GetAtPath(b + "_normal.png") is TextureImporter ni) { ni.textureType = TextureImporterType.NormalMap; ni.SaveAndReimport(); }
                if (AssetImporter.GetAtPath(b + "_mask.png") is TextureImporter mi) { mi.sRGBTexture = false; mi.SaveAndReimport(); }
                var mat = Mats.Lit(Color.white, 0.5f, 0f); mat.name = "Procédural " + k;
                Mats.Albedo(mat, AssetDatabase.LoadAssetAtPath<Texture2D>(b + "_albedo.png")); Mats.Normal(mat, AssetDatabase.LoadAssetAtPath<Texture2D>(b + "_normal.png"), 1f);
                Mats.Mask(mat, AssetDatabase.LoadAssetAtPath<Texture2D>(b + "_mask.png"), 1f, 1f);
                var path = b + ".mat"; if (File.Exists(path)) AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(mat, path); n++;
            }
            AssetDatabase.SaveAssets(); Debug.Log("[World Builder] " + n + " matériaux cuits dans " + GenDir);
        }
    }
}
