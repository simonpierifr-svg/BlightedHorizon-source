using System.Collections.Generic;
using NUnit.Framework;

namespace BlightedHorizon.Tests
{
    public class CraftTests
    {
        [SetUp] public void Setup() { Items.Creative = false; }
        static Recipe Find(string id) => Crafting.All.Find(r => r.result == id);

        [Test] public void Check_RefuseSansRessources() { var inv = new Inventory(10); Assert.IsNotNull(CraftRules.Check(inv, Find("hachette"), 0, null)); }

        [Test] public void Check_AccepteEtPayeLeCout()
        {
            var r = Find("hachette"); var inv = new Inventory(10); foreach (var c in r.cost) inv.Add(c.id, c.n);
            Assert.IsNull(CraftRules.Check(inv, r, r.tier, null)); CraftRules.Pay(inv, r);
            foreach (var c in r.cost) Assert.AreEqual(0, inv.Count(c.id));
        }

        [Test] public void Check_ExigeLeNiveauDEtabli()
        {
            var r = Crafting.All.Find(x => x.tier == 1); var inv = new Inventory(10); foreach (var c in r.cost) inv.Add(c.id, c.n);
            Assert.IsNotNull(CraftRules.Check(inv, r, 0, null)); Assert.IsNull(CraftRules.Check(inv, r, 1, null));
        }

        [Test] public void Check_ExigeLePlanPourLesRecettesDAtelier()
        {
            var r = Crafting.All.Find(x => x.tier >= 2); Assert.IsNotNull(r, "au moins une recette d'atelier");
            var inv = new Inventory(20); foreach (var c in r.cost) inv.Add(c.id, c.n);
            Assert.IsNotNull(CraftRules.Check(inv, r, 3, new HashSet<string>()));
            Assert.IsNull(CraftRules.Check(inv, r, 3, new HashSet<string> { r.result }));
        }

        [Test] public void Check_QuantiteInvalideRefusee() { var r = Find("caillou"); var inv = new Inventory(4); inv.Add("pierre", 1000); Assert.IsNotNull(CraftRules.Check(inv, r, 0, null, 0)); Assert.IsNotNull(CraftRules.Check(inv, r, 0, null, 1000)); }

        [Test] public void Refund_RendLeCout() { var r = Find("hachette"); var inv = new Inventory(10); CraftRules.Refund(inv, r); foreach (var c in r.cost) Assert.AreEqual(c.n, inv.Count(c.id)); }

        [Test] public void Recherche_ApprendLePlanEtConsommeObjetEtFerraille()
        {
            var r = Crafting.All.Find(x => x.tier >= 2); var known = new HashSet<string>(); var inv = new Inventory(10);
            inv.slots[0] = ItemStack.Of(r.result, 1); inv.Add(Research.Scrap, Research.Cost(r));
            Assert.IsNull(Research.Apply(inv, 0, known));
            Assert.IsTrue(known.Contains(r.result)); Assert.AreEqual(0, inv.Count(Research.Scrap)); Assert.IsTrue(inv.slots[0].IsEmpty);
            Assert.IsNotNull(Research.Check(inv, 0, known), "rien à étudier ensuite");
        }
    }
}
