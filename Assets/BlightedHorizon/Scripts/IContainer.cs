using UnityEngine;

namespace BlightedHorizon
{
	public interface IContainer
	{
		string Title { get; }

		Inventory View { get; }

		bool CanPut { get; }

		bool Valid { get; }

		Vector3 Position { get; }

		void Take(int slot);

		void TakeAll();

		void Put(int fromSlot, int toSlot);
	}
}
