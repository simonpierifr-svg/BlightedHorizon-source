using UnityEngine;

namespace BlightedHorizon
{
	public interface IDamageable
	{
		Vector3 Position { get; }

		void DamageOnServer(float amount);
	}
}
