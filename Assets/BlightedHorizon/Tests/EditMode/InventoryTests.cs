using NUnit.Framework;

namespace BlightedHorizon.Tests
{
    public class InventoryTests
    {
        [SetUp] public void Setup() { Items.Creative = false; }

        [Test] public void Add_RemplitLesPilesPuisLesEmplacementsVides()
        {
            var inv = new Inventory(4); int stack = Items.Get("bois").stack;
            Assert.AreEqual(0, inv.Add("bois", stack + 10));
            Assert.AreEqual(stack, inv.slots[0].amount); Assert.AreEqual(10, inv.slots[1].amount);
            Assert.AreEqual(stack + 10, inv.Count("bois"));
        }

        [Test] public void Add_DebordementRenvoieLeReste()
        {
            var inv = new Inventory(2); int stack = Items.Get("pierre").stack;
            int left = inv.Add("pierre", stack * 3);
            Assert.AreEqual(stack, left); Assert.AreEqual(stack * 2, inv.Count("pierre"));
        }

        [Test] public void Add_ObjetInconnuIgnore() { var inv = new Inventory(2); Assert.AreEqual(0, inv.Add("objet_qui_n_existe_pas", 5)); Assert.IsTrue(inv.slots[0].IsEmpty); }

        [Test] public void Split_CoupeLaPileDansUnEmplacementVide()
        {
            var inv = new Inventory(4); inv.Add("bois", 100);
            Assert.IsTrue(InventoryOps.Split(inv, 0, 30));
            Assert.AreEqual(70, inv.slots[0].amount); Assert.AreEqual(30, inv.slots[1].amount); Assert.AreEqual(100, inv.Count("bois"));
        }

        [Test] public void Split_RefuseQuantiteInvalideOuSansPlace()
        {
            var inv = new Inventory(1); inv.Add("bois", 100);
            Assert.IsFalse(InventoryOps.Split(inv, 0, 0)); Assert.IsFalse(InventoryOps.Split(inv, 0, 100)); Assert.IsFalse(InventoryOps.Split(inv, 0, 10)); // pas de place
            Assert.AreEqual(100, inv.slots[0].amount);
        }

        [Test] public void Move_FusionneLesPilesIdentiques()
        {
            var inv = new Inventory(3); inv.slots[0] = ItemStack.Of("bois", 40); inv.slots[2] = ItemStack.Of("bois", 60);
            Assert.IsTrue(inv.Move(0, 2)); Assert.IsTrue(inv.slots[0].IsEmpty); Assert.AreEqual(100, inv.slots[2].amount);
        }

        [Test] public void Move_RespecteLesEmplacementsDeVetements()
        {
            var inv = new Inventory(3); inv.canHold = (i, st) => i < 2 || (st.Def != null && st.Def.kind == ItemKind.Wear);
            inv.slots[0] = ItemStack.Of("bois", 10);
            Assert.IsFalse(inv.Move(0, 2), "du bois ne va pas dans un emplacement d'équipement");
            Assert.AreEqual(10, inv.slots[0].amount);
        }

        [Test] public void Transfer_VersUnConteneurEtRetourDuSurplus()
        {
            var a = new Inventory(2); var b = new Inventory(1); int stack = Items.Get("bois").stack;
            a.slots[0] = ItemStack.Of("bois", stack); b.slots[0] = ItemStack.Of("bois", stack - 5);
            Assert.AreEqual(5, InventoryOps.Transfer(a, 0, b)); Assert.AreEqual(stack - 5, a.slots[0].amount); Assert.AreEqual(stack, b.slots[0].amount);
        }

        [Test] public void Wear_CasseLObjetAZero()
        {
            var inv = new Inventory(1); inv.slots[0] = ItemStack.Of("hachette", 1); float c = inv.slots[0].condition;
            Assert.IsFalse(InventoryOps.Wear(inv, 0, c * 0.5f)); Assert.IsTrue(InventoryOps.Wear(inv, 0, c)); Assert.IsTrue(inv.slots[0].IsEmpty);
        }

        [Test] public void Serialisation_AllerRetour()
        {
            var inv = new Inventory(5); inv.slots[1] = ItemStack.Of("metal", 33); inv.slots[4] = ItemStack.Of("pioche", 1);
            var copy = new Inventory(5); copy.Deserialize(inv.Serialize());
            Assert.AreEqual(33, copy.slots[1].amount); Assert.AreEqual("pioche", copy.slots[4].id); Assert.IsTrue(copy.slots[0].IsEmpty);
        }
    }
}
