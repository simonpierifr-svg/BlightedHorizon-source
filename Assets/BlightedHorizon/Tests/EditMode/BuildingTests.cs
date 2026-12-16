using System.Collections.Generic;
using NUnit.Framework;

namespace BlightedHorizon.Tests
{
    public class BuildingTests
    {
        [SetUp] public void Setup() { Items.Creative = false; }

        [Test] public void CinqNiveauxDePaillesAuMetalRenforce() { Assert.AreEqual(5, BuildingRules.Count); Assert.AreEqual(BuildingRules.Count, BuildingRules.Health.Length); Assert.Greater(BuildingRules.Health[BuildingRules.Hqm], BuildingRules.Health[BuildingRules.Metal]); }

        [Test] public void Amelioration_SeulementVersLeHaut() { Assert.IsTrue(BuildingRules.CanUpgrade(0, 1)); Assert.IsTrue(BuildingRules.CanUpgrade(1, 4)); Assert.IsFalse(BuildingRules.CanUpgrade(2, 2)); Assert.IsFalse(BuildingRules.CanUpgrade(3, 1)); Assert.IsFalse(BuildingRules.CanUpgrade(4, 5)); }

        [Test] public void Destruction_ExplosifsPassentLaPierreLesCoupsNon()
        {
            float h = BuildingRules.Health[BuildingRules.Stone];
            Assert.AreEqual(h, BuildingRules.ApplyDamage(h, 500f, DmgKind.Bullet, BuildingRules.Stone));
            Assert.AreEqual(0f, BuildingRules.ApplyDamage(h, 10000f, DmgKind.Explosive, BuildingRules.Stone));
            Assert.Less(BuildingRules.ApplyDamage(25f, 10f, DmgKind.Melee, BuildingRules.Twig), 25f);
        }

        [Test] public void Entretien_CoutProportionnelAuxPiecesEtAuTemps()
        {
            var cost = BuildingRules.Upkeep(new[] { 1, 1, 2 }, 1f);
            Assert.AreEqual(2 * 100 * BuildingRules.UpkeepRate, cost["bois"], 1e-4); Assert.AreEqual(150 * BuildingRules.UpkeepRate, cost["pierre"], 1e-4);
        }

        [Test] public void Entretien_PayeDansLArmoireEtAccumuleLesFractions()
        {
            var cupboard = new Inventory(24); cupboard.Add("bois", 100); var debt = new Dictionary<string, float>();
            var cost = BuildingRules.Upkeep(new[] { 1 }, 0.5f); // 5 bois
            Assert.IsTrue(BuildingRules.PayUpkeep(cupboard, cost, debt)); Assert.AreEqual(95, cupboard.Count("bois"));
            var small = BuildingRules.Upkeep(new[] { 1 }, 0.05f); // 0,5 bois : rien de retiré, la dette s'accumule
            Assert.IsTrue(BuildingRules.PayUpkeep(cupboard, small, debt)); Assert.AreEqual(95, cupboard.Count("bois"));
            Assert.IsTrue(BuildingRules.PayUpkeep(cupboard, small, debt)); Assert.AreEqual(94, cupboard.Count("bois"));
        }

        [Test] public void Entretien_ImpayeNeRetireRien()
        {
            var cupboard = new Inventory(24); cupboard.Add("bois", 3); var debt = new Dictionary<string, float>();
            Assert.IsFalse(BuildingRules.PayUpkeep(cupboard, BuildingRules.Upkeep(new[] { 1, 2 }, 1f), debt));
            Assert.AreEqual(3, cupboard.Count("bois"));
        }

        [Test] public void Degradation_LaPailleTombeEnUneHeure() { Assert.AreEqual(BuildingRules.Health[0], BuildingRules.Decay(0, BuildingRules.DecayHours[0]), 1e-3); Assert.Less(BuildingRules.Decay(4, 1f), BuildingRules.Health[4]); }
    }
}
