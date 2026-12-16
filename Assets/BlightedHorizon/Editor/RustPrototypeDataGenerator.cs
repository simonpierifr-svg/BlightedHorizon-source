using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BlightedHorizon.EditorTools
{
    /// <summary>
    /// Tools/RustPrototype/Generate Default Data : crée tous les ScriptableObject de test à partir des bases du jeu —
    /// un ItemDefinitionSO par objet, un RecipeDefinitionSO par recette, les tables de butin (baril, caisse, caisse militaire)
    /// et les 5 matériaux de construction — plus la base racine Resources/RustPrototype/GameData chargée au démarrage.
    /// Relancer l'outil régénère les assets (les valeurs du jeu font foi).
    /// </summary>
    public static class RustPrototypeDataGenerator
    {
        public const string Root = "Assets/BlightedHorizon/ScriptableObjects";
        public const string DbPath = "Assets/BlightedHorizon/Resources/RustPrototype/GameData.asset";

        [MenuItem("Tools/RustPrototype/Generate Default Data")]
        public static void GenerateMenu() { var db = Generate(); EditorUtility.DisplayDialog("Rust Prototype", "Données générées :\n" + db.items.Count + " objets, " + db.recipes.Count + " recettes, " + db.lootTables.Count + " tables de butin, " + db.buildingTiers.Count + " matériaux.", "OK"); }

        public static GameDataSO Generate()
        {
            foreach (var d in new[] { Root + "/Items", Root + "/Recipes", Root + "/LootTables", Root + "/BuildingTiers", Path.GetDirectoryName(DbPath) }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
            var db = LoadOrCreate<GameDataSO>(DbPath); db.items.Clear(); db.recipes.Clear(); db.lootTables.Clear(); db.buildingTiers.Clear();

            // objets (les valeurs viennent des bases du code ; l'icône est prise si elle existe déjà en sprite)
            var byId = new Dictionary<string, ItemDefinitionSO>();
            foreach (var def in Items.All)
            {
                var so = LoadOrCreate<ItemDefinitionSO>(Root + "/Items/Item_" + def.id + ".asset"); so.CopyFrom(def);
                EditorUtility.SetDirty(so); db.items.Add(so); byId[def.id] = so;
            }
            db.items.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            // recettes (même ordre que la base du code : la file de fabrication s'y réfère par indice)
            for (int i = 0; i < Crafting.All.Count; i++)
            {
                var r = Crafting.All[i]; if (!byId.TryGetValue(r.result, out var res)) continue;
                var so = LoadOrCreate<RecipeDefinitionSO>(Root + "/Recipes/Recipe_" + i.ToString("000") + "_" + r.result + ".asset");
                so.result = res; so.amount = r.amount; so.craftTime = r.time; so.workbenchLevel = r.tier; so.tab = r.tab; so.ingredients.Clear();
                foreach (var c in r.cost) if (byId.TryGetValue(c.id, out var ing)) so.ingredients.Add(new RecipeDefinitionSO.Ingredient { item = ing, amount = c.n });
                EditorUtility.SetDirty(so); db.recipes.Add(so);
            }
            // tables de butin
            LootTableSO Table(string id, int rmin, int rmax, params (string item, float w, int min, int max)[] e)
            {
                var t = LoadOrCreate<LootTableSO>(Root + "/LootTables/Loot_" + id + ".asset"); t.tableId = id; t.rollsMin = rmin; t.rollsMax = rmax; t.entries.Clear();
                foreach (var x in e) if (byId.TryGetValue(x.item, out var so)) t.entries.Add(new LootTableSO.Entry { item = so, weight = x.w, min = x.min, max = x.max });
                EditorUtility.SetDirty(t); db.lootTables.Add(t); return t;
            }
            Table("baril", 1, 3, ("ferraille", 5f, 5, 15), ("metal", 3f, 10, 30), ("pieces", 1.5f, 1, 2), ("tissu", 2f, 5, 15), ("carburant", 1f, 1, 3), ("ressort", 1f, 1, 1), ("engrenages", 1f, 1, 1));
            Table("caisse", 2, 4, ("bandage", 3f, 1, 3), ("balles", 2f, 4, 12), ("ruban", 2f, 1, 2), ("pieces", 2f, 1, 3), ("hachette", 0.6f, 1, 1), ("pioche", 0.6f, 1, 1), ("machette", 0.5f, 1, 1), ("conserve", 2f, 1, 2), ("ferraille", 3f, 10, 25));
            Table("caisse_militaire", 2, 5, ("munitions_fusil", 2f, 6, 18), ("cartouches", 2f, 4, 12), ("pistolet", 0.8f, 1, 1), ("fusil_assaut", 0.4f, 1, 1), ("fusil_pompe", 0.5f, 1, 1), ("trousse", 1.5f, 1, 2), ("explosifs", 0.6f, 1, 2), ("circuit", 1.2f, 1, 2), ("metal_raffine", 1.5f, 5, 15), ("plastron_metal", 0.4f, 1, 1));
            // matériaux de construction (paille → métal renforcé)
            for (int t = 0; t < BuildingRules.Count; t++)
            {
                var so = LoadOrCreate<BuildingTierSO>(Root + "/BuildingTiers/Tier_" + t + "_" + BuildingRules.Names[t].Replace(' ', '_') + ".asset");
                so.tier = t; so.displayName = BuildingRules.Names[t]; so.maxHealth = BuildingRules.Health[t]; so.genericResist = BuildingRules.Resist[t]; so.decayHours = BuildingRules.DecayHours[t];
                byId.TryGetValue(BuildingRules.UpgradeCost[t].id, out so.upgradeItem); so.upgradeAmount = BuildingRules.UpgradeCost[t].n;
                so.melee = BuildingRules.Mul[0][t]; so.bullet = BuildingRules.Mul[1][t]; so.explosive = BuildingRules.Mul[2][t]; so.fire = BuildingRules.Mul[3][t];
                EditorUtility.SetDirty(so); db.buildingTiers.Add(so);
            }
            EditorUtility.SetDirty(db); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[Rust Prototype] " + db.items.Count + " objets, " + db.recipes.Count + " recettes, " + db.lootTables.Count + " tables, " + db.buildingTiers.Count + " matériaux → " + Root);
            return db;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path); if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); return a;
        }
    }
}
