using UnityEngine;

namespace BlightedHorizon
{
	public static class Explosion
	{
		public static void Fx(Vector3 pos, float radius)
		{
			BlightedHorizon.Fx.Explosion(pos, radius);
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Thunder", pos, 1f, 400f, 0.05f, 1.9f);
				GameAudio.I.Play("Break", pos, 1f, 60f, 0.1f, 0.6f);
			}
			GameManager i = GameManager.I;
			PlayerController playerController = ((i != null) ? i.LocalPlayer : null);
			if (playerController != null)
			{
				float num = Vector3.Distance(playerController.transform.position, pos);
				if (num < radius * 4f)
				{
					playerController.Kick(14f * (1f - num / (radius * 4f)));
				}
			}
		}
	}
}
