using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace BlightedHorizon.Tests
{
    public class DataAndSaveTests
    {
        [Test] public void LootTable_TirageDeterministeEtPondere()
        {
            var bois = ScriptableObject.CreateInstance<ItemDefinitionSO>(); bois.id = "bois";
            var metal = ScriptableObject.CreateInstance<ItemDefinitionSO>(); metal.id = "metal";
            var t = ScriptableObject.CreateInstance<LootTableSO>(); t.rollsMin = 5; t.rollsMax = 5;
            t.entries.Add(new LootTableSO.Entry { item = bois, weight = 1f, min = 2, max = 4 }); t.entries.Add(new LootTableSO.Entry { item = metal, weight = 0f, min = 1, max = 1 });
            var a = t.Roll(new System.Random(42)); var b = t.Roll(new System.Random(42));
            Assert.AreEqual(5, a.Count); for (int i = 0; i < a.Count; i++) { Assert.AreEqual("bois", a[i].id); Assert.AreEqual(a[i].amount, b[i].amount); Assert.That(a[i].amount, Is.InRange(2, 4)); }
        }

        [Test] public void Recette_SO_VersRecette()
        {
            var res = ScriptableObject.CreateInstance<ItemDefinitionSO>(); res.id = "hachette";
            var ing = ScriptableObject.CreateInstance<ItemDefinitionSO>(); ing.id = "bois";
            var r = ScriptableObject.CreateInstance<RecipeDefinitionSO>(); r.result = res; r.amount = 2; r.craftTime = 3f; r.workbenchLevel = 2;
            r.ingredients.Add(new RecipeDefinitionSO.Ingredient { item = ing, amount = 50 });
            var rec = r.ToRecipe(); Assert.AreEqual("hachette", rec.result); Assert.AreEqual(2, rec.tier); Assert.AreEqual(("bois", 50), rec.cost[0]);
        }

        [Test] public void Objet_SO_AppliqueSesValeurs()
        {
            var so = ScriptableObject.CreateInstance<ItemDefinitionSO>(); so.CopyFrom(Items.Get("bandage")); so.maxStack = 7; so.heal = 33f;
            var d = new ItemDef { id = "bandage" }; so.ApplyTo(d); Assert.AreEqual(7, d.stack); Assert.AreEqual(33f, d.heal);
        }

        [Test] public void Sauvegarde_AllerRetourJsonEtFichier()
        {
            var w = new WorldSave { seed = 1234, day = 3, time = 140f };
            w.blocks.Add(new WorldSave.Block { piece = 6, tier = 4, edge = 2, building = 1, x = 1, y = 0, z = -2, health = 1800f });
            w.placed.Add(new WorldSave.Placed { kind = "coffre", contents = "0=bois:50:0;", code = "1234" });
            w.survivors.Add(new WorldSave.Survivor { name = "Ana", inventory = "3=metal:10:0;", blueprints = "fusil_assaut," });
            var dir = Path.Combine(Path.GetTempPath(), "bh_tests_" + System.Guid.NewGuid().ToString("N")); var path = Path.Combine(dir, "ile.json");
            WorldSave.Write(path, w); var r = WorldSave.Read(path);
            Assert.AreEqual(1234, r.seed); Assert.AreEqual(6, r.blocks[0].piece); Assert.AreEqual(4, r.blocks[0].tier); Assert.AreEqual("1234", r.placed[0].code);
            Assert.AreEqual("3=metal:10:0;", r.Find("Ana").inventory); Assert.IsNull(r.Find("Inconnu"));
            Assert.AreEqual(1, WorldSave.Wipe(dir)); Assert.IsNull(WorldSave.Read(path));
            Directory.Delete(dir);
        }
    }
}
