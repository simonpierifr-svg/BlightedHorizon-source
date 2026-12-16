using UnityEngine;

namespace BlightedHorizon
{
	public class CrateContainer : IContainer
	{
		public readonly int index;

		private readonly LootCrate crate;

		public static CrateContainer Open { get; private set; }

		public Inventory View { get; } = new Inventory(12);

		public bool Loaded { get; private set; }

		public string Title
		{
			get
			{
				if (!(crate != null))
				{
					return "Caisse";
				}
				return crate.Title;
			}
		}

		public bool CanPut => false;

		public bool Valid => crate != null;

		public Vector3 Position
		{
			get
			{
				if (!(crate != null))
				{
					return Vector3.zero;
				}
				return crate.transform.position;
			}
		}

		private CrateContainer(int i)
		{
			index = i;
			crate = GameManager.I.crates[i];
		}

		public static void Request(int index)
		{
			Open = new CrateContainer(index);
			NetGame.I.OpenCrateRpc(index);
		}

		public static void Close()
		{
			Open = null;
		}

		public static void Receive(int index, string contents, bool changed = false)
		{
			if (Open == null || Open.index != index)
			{
				return;
			}
			Open.View.Deserialize(contents);
			if (!Open.Loaded)
			{
				Open.Loaded = true;
				if (InventoryUI.I != null)
				{
					InventoryUI.I.OpenContainer(Open);
				}
			}
			else if (InventoryUI.I != null)
			{
				InventoryUI.I.RefreshContainer(Open);
			}
		}

		public void Take(int slot)
		{
			NetGame.I.TakeFromCrateRpc(index, slot);
		}

		public void TakeAll()
		{
			NetGame.I.TakeFromCrateRpc(index, -1);
		}

		public void Put(int fromSlot, int toSlot)
		{
		}
	}
}
