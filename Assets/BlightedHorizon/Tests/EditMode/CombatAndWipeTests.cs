using NUnit.Framework;

namespace BlightedHorizon.Tests
{
    public class CombatTests
    {
        [Test] public void TirALaTete_DoubleEtDemiLeCorps()
        {
            Assert.AreEqual(30f, DamageRules.Final(30f, HitZone.Body, 0f), 1e-4);
            Assert.AreEqual(30f * DamageRules.HeadMul, DamageRules.Final(30f, HitZone.Head, 0f), 1e-4);
            Assert.That(DamageRules.HeadMul, Is.InRange(2f, 2.5f));
        }

        [Test] public void Armure_ReduitEtEstPlafonnee()
        {
            Assert.AreEqual(15f, DamageRules.Final(30f, HitZone.Body, 0.5f), 1e-4);
            Assert.AreEqual(30f * (1f - DamageRules.ArmorCap), DamageRules.Final(30f, HitZone.Body, 0.99f), 1e-4);
        }

        [Test] public void ZoneSelonLaHauteurDuPoint()
        {
            Assert.AreEqual(HitZone.Head, DamageRules.ZoneAt(1.65f)); Assert.AreEqual(HitZone.Body, DamageRules.ZoneAt(1.1f)); Assert.AreEqual(HitZone.Limb, DamageRules.ZoneAt(0.4f));
        }

        [Test] public void Validation_RefusePorteeCadenceEtPlafonneLesDegats()
        {
            var pistol = Items.Get("pistolet");
            Assert.AreEqual(-1f, DamageRules.Validate(pistol, 20f, 500f, 1f), "trop loin");
            Assert.AreEqual(-1f, DamageRules.Validate(pistol, 20f, 10f, 0.01f), "trop rapide");
            Assert.AreEqual(DamageRules.MaxBase(pistol), DamageRules.Validate(pistol, 9999f, 10f, 1f), 1e-4, "dégâts annoncés plafonnés");
            var bat = Items.Get("batte"); Assert.AreEqual(-1f, DamageRules.Validate(bat, 20f, 8f, 1f), "mêlée à 8 m");
        }

        [Test] public void Munitions_RechargerConsommeLInventaire()
        {
            Items.Creative = false; var pistol = Items.Get("pistolet"); var inv = new Inventory(6); inv.Add(pistol.ammo, 25);
            int mag = 0; int n = UnityEngine.Mathf.Min(pistol.mag - mag, inv.Count(pistol.ammo)); inv.Remove(pistol.ammo, n); mag += n;
            Assert.AreEqual(pistol.mag, mag); Assert.AreEqual(25 - pistol.mag, inv.Count(pistol.ammo));
        }
    }

    public class WorldRestoreAndWipeTests
    {
        static WorldSave Base()
        {
            var w = new WorldSave { seed = 9 };
            w.blocks.Add(new WorldSave.Block { piece = (byte)0, tier = 3, building = 2, health = 900f });
            w.blocks.Add(new WorldSave.Block { piece = (byte)6, tier = 4, building = 2, edge = 1, health = 2000f });
            w.placed.Add(new WorldSave.Placed { kind = "porte_metal", lockOwner = "Ana", code = "4321", auth = ";Ana;Bob;", active = true });
            w.placed.Add(new WorldSave.Placed { kind = "armoire_outils", auth = ";Ana;", contents = "0=bois:500:0;1=pierre:300:0;" });
            w.placed.Add(new WorldSave.Placed { kind = "coffre", contents = "0=metal:120:0;5=fusil_assaut:1:80;" });
            w.placed.Add(new WorldSave.Placed { kind = "sac_couchage", ownerId = 3 });
            w.depleted.Add(1000123); w.searched.Add(4);
            w.survivors.Add(new WorldSave.Survivor { name = "Ana", inventory = "0=bois:10:0;", blueprints = "fusil_assaut," });
            return w;
        }

        [Test] public void Restauration_FideleDesStructuresSerruresArmoireEtCoffre()
        {
            var r = WorldSave.FromJson(Base().ToJson());
            Assert.AreEqual(2, r.blocks.Count); Assert.AreEqual(4, r.blocks[1].tier); Assert.AreEqual(6, r.blocks[1].piece);
            var door = r.placed.Find(p => p.kind == "porte_metal"); Assert.AreEqual("4321", door.code); Assert.AreEqual(";Ana;Bob;", door.auth); Assert.IsTrue(door.active);
            var tc = r.placed.Find(p => p.kind == "armoire_outils"); Assert.AreEqual(";Ana;", tc.auth);
            var inv = new Inventory(24); inv.Deserialize(tc.contents); Assert.AreEqual(500, inv.Count("bois"));
            var chest = new Inventory(18); chest.Deserialize(r.placed.Find(p => p.kind == "coffre").contents); Assert.AreEqual(120, chest.Count("metal")); Assert.AreEqual(80f, chest.slots[5].condition, 1e-3);
            Assert.AreEqual(3ul, r.placed.Find(p => p.kind == "sac_couchage").ownerId);
        }

        [Test] public void WipeCarte_EffaceLeMondeGardeSurvivantsEtPlans()
        {
            var w = Base(); w.WipeMap(false);
            Assert.AreEqual(0, w.blocks.Count); Assert.AreEqual(0, w.placed.Count); Assert.AreEqual(0, w.depleted.Count); Assert.AreEqual(0, w.searched.Count);
            Assert.AreEqual("fusil_assaut,", w.Find("Ana").blueprints);
        }

        [Test] public void WipeComplet_EffaceAussiInventairesEtPlans()
        {
            var w = Base(); w.hasPlayer = true; w.WipeMap(true);
            Assert.AreEqual(0, w.blocks.Count); Assert.AreEqual(0, w.survivors.Count); Assert.IsFalse(w.hasPlayer);
        }
    }
}
