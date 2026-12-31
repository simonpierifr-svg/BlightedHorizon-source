using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace BlightedHorizon.Tests
{
    /// Une partie enregistrée par une version plus ancienne se recharge sans erreur et sans rien perdre.
    public class AnciennesSauvegardesTests
    {
        // vrai fichier de la première version (ni monde, ni barricades, ni caisses), raccourci
        const string Premiere = "{\"version\":2,\"seed\":83181,\"day\":1,\"nights\":0,\"kills\":0,\"time\":169.73863220214844,\"depleted\":[1000690,1000044,1000256,1000479],\"searched\":[],\"blocks\":[],\"placed\":["
            + "{\"kind\":\"sac\",\"contents\":\"0=caillou:1:0;1=conserve:1:0;2=eau:1:0;3=bandage:1:0;\",\"owner\":\"l'hôte\",\"lockOwner\":\"\",\"auth\":\"\",\"code\":\"\",\"ownerId\":0,\"pos\":{\"x\":400.867431640625,\"y\":3.9403038024902344,\"z\":107.552490234375},\"yaw\":153.59413146972656,\"health\":200.0,\"active\":false},"
            + "{\"kind\":\"sac_couchage\",\"contents\":\"\",\"owner\":\"l'hôte\",\"lockOwner\":\"\",\"auth\":\"\",\"code\":\"\",\"ownerId\":0,\"pos\":{\"x\":401.5,\"y\":3.9,\"z\":108.0},\"yaw\":0.0,\"health\":200.0,\"active\":false}],"
            + "\"vehicles\":[],\"survivors\":[{\"name\":\"l'hôte\",\"inventory\":\"\",\"blueprints\":\"\",\"health\":0.0,\"position\":{\"x\":0.0,\"y\":0.0,\"z\":0.0}}],\"inventory\":\"\",\"health\":0.0,\"hasPlayer\":false}";

        string dir, path;

        [SetUp] public void Avant() { dir = Path.Combine(Path.GetTempPath(), "bh_tests_" + System.Guid.NewGuid().ToString("N")); path = Path.Combine(dir, "world_save.json"); Directory.CreateDirectory(dir); }
        [TearDown] public void Apres() { WorldSave.Wipe(dir); Directory.Delete(dir); }

        WorldSave Lire(string json) { File.WriteAllText(path, json); return WorldSave.Read(path); }

        [Test] public void PremiereVersion_SeRelitSansPerte()
        {
            var w = Lire(Premiere);
            Assert.AreEqual(83181, w.seed); Assert.AreEqual(4, w.depleted.Count); Assert.AreEqual(2, w.placed.Count); Assert.AreEqual("sac", w.placed[0].kind); Assert.AreEqual(200f, w.placed[1].health);
            var sac = new Inventory(36); sac.Deserialize(w.placed[0].contents);
            foreach (var id in new[] { "caillou", "conserve", "eau", "bandage" }) Assert.AreEqual(1, sac.Count(id), id);
            Assert.AreEqual(0, w.barricades.Count); Assert.AreEqual(0, w.caisses.Count); Assert.AreEqual(0, w.machines.Count); Assert.AreEqual(0, w.horde);
        }

        [Test] public void ListesAbsentes_Vides()
        {
            var w = Lire("{\"seed\":7,\"time\":12.5}");
            Assert.IsNotNull(w.blocks); Assert.IsNotNull(w.placed); Assert.IsNotNull(w.vehicles); Assert.IsNotNull(w.survivors); Assert.IsNotNull(w.caisses); Assert.AreEqual(1, w.day); Assert.IsNull(w.Find("l'hôte"));
        }

        [Test] public void ObjetPoseInconnu_SonContenuResteDansUnSac()
        {
            var w = Lire("{\"seed\":7,\"placed\":[{\"kind\":\"coffre_du_passe\",\"contents\":\"0=bois:40:0;\",\"lockOwner\":\"x\",\"code\":\"1234\",\"pos\":{\"x\":5,\"y\":1,\"z\":6},\"health\":50},{\"kind\":\"totem\",\"contents\":\"\"},{\"kind\":\"coffre\",\"contents\":\"0=eau:2:0;\"}]}");
            Assert.AreEqual(2, w.placed.Count);
            Assert.AreEqual("sac", w.placed[0].kind); Assert.AreEqual("0=bois:40:0;", w.placed[0].contents); Assert.AreEqual(5f, w.placed[0].pos.x); Assert.That(w.placed[0].code, Is.Null.Or.Empty);
            Assert.AreEqual("coffre", w.placed[1].kind); Assert.AreEqual(Items.Solidite("coffre"), w.placed[1].health);
        }

        [Test] public void PieceEtNiveauHorsLimites_Corriges()
        {
            var w = Lire("{\"seed\":7,\"blocks\":[{\"piece\":0,\"tier\":9,\"health\":10},{\"piece\":42,\"tier\":1},{\"piece\":6,\"tier\":4}]}");
            Assert.AreEqual(2, w.blocks.Count); Assert.AreEqual(4, w.blocks[0].tier); Assert.AreEqual(6, w.blocks[1].piece);
        }

        [Test] public void ObjetInconnu_GardeSaCase()
        {
            var inv = new Inventory(35); inv.Deserialize("0=bois:50:0;7=relique:3:12;24=hachette:1:41;");
            Assert.AreEqual("0=bois:50:0;7=relique:3:12;24=hachette:1:41;", inv.Serialize());
            Assert.AreEqual(0, inv.Add(new ItemStack { id = "relique", amount = 2, condition = 5f })); Assert.AreEqual(5, inv.Count("relique"));
        }

        [Test] public void CoffreRapetisse_RienNeSePerd()
        {
            var inv = new Inventory(4); var reste = new List<ItemStack>(); inv.Deserialize("0=hachette:1:10;9=pioche:1:20;10=bois:30:0;11=hachette:1:30;12=pioche:1:40;", reste);
            Assert.AreEqual("0=hachette:1:10;1=pioche:1:20;2=bois:30:0;3=hachette:1:30;", inv.Serialize()); Assert.AreEqual(1, reste.Count); Assert.AreEqual("pioche:1:40", reste[0].ToString());
        }

        [Test] public void TexteAbime_NeLevePasErreur()
        {
            var inv = new Inventory(6); Assert.DoesNotThrow(() => inv.Deserialize("x=bois:5:0;1=bois;2=bois:abc:0;3=eau:2:zz;=;;4=pierre:9:0;"));
            Assert.AreEqual(5, inv.Count("bois")); Assert.AreEqual(2, inv.Count("eau")); Assert.AreEqual(9, inv.Count("pierre"));
        }

        [Test] public void FichierCoupe_LaCopiePrendLeRelais()
        {
            WorldSave.Write(path, new WorldSave { seed = 5, day = 2 }); WorldSave.Write(path, new WorldSave { seed = 5, day = 3 });
            Assert.AreEqual(3, WorldSave.Read(path).day); File.WriteAllText(path, "{\"seed\":5,\"day\":4,\"blo");
            Assert.AreEqual(2, WorldSave.Read(path).day); File.Delete(path); Assert.IsTrue(WorldSave.Exists(path)); Assert.AreEqual(2, WorldSave.Read(path).day);
        }

        [Test] public void NouveauxChamps_AllerRetour()
        {
            var w = new WorldSave { seed = 9, horde = 14 }; w.barricades.AddRange(new[] { 0f, 75f, 180f });
            w.caisses.Add(new WorldSave.Caisse { index = 12, contents = "0=bois:7:0;" }); w.machines.Add(new WorldSave.Machine { kind = "recycleur", contents = "1=metal:4:0;", pos = new Vector3(1f, 2f, 3f) });
            WorldSave.Write(path, w); var r = WorldSave.Read(path);
            Assert.AreEqual(14, r.horde); Assert.AreEqual(75f, r.barricades[1]); Assert.AreEqual(12, r.caisses[0].index); Assert.AreEqual("0=bois:7:0;", r.caisses[0].contents); Assert.AreEqual(3f, r.machines[0].pos.z);
            r.WipeMap(false); Assert.AreEqual(0, r.barricades.Count + r.caisses.Count + r.machines.Count);
        }

        [Test] public void ObjetPose_RamasseAbimeResteAbime()
        {
            Assert.AreEqual(0f, Items.EtatRamasse("coffre", 200f)); Assert.AreEqual(90f, Items.EtatRamasse("coffre", 90.3f)); Assert.AreEqual(1f, Items.EtatRamasse("coffre", 0.2f));
            var st = ItemStack.Of("porte_metal", 1); Assert.AreEqual(-1f, Items.Etat(st), "neuf : pas de barre d'état"); st.condition = 300f; Assert.AreEqual(0.25f, Items.Etat(st), 0.001f);
            Assert.AreEqual(300f, ItemStack.Parse(st.ToString()).condition);
            Assert.AreEqual(1f, ItemStack.Parse(new ItemStack { id = "coffre", amount = 1, condition = 0.3f }.ToString()).condition, "presque détruit n'est pas neuf");
        }

        [Test] public void PrendreUnObjetAPoser_CelleDeLaMain()
        {
            var inv = new Inventory(35); inv.slots[3] = ItemStack.Of("coffre", 1); inv.slots[25] = new ItemStack { id = "coffre", amount = 1, condition = 60f };
            Assert.AreEqual(60f, InventoryOps.TakeOne(inv, "coffre", 25).condition); Assert.AreEqual(0f, InventoryOps.TakeOne(inv, "coffre", 25).condition, "case vidée : l'autre sert"); Assert.IsTrue(InventoryOps.TakeOne(inv, "coffre", 25).IsEmpty);
        }
    }
}
