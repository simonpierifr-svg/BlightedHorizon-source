using NUnit.Framework;
using UnityEngine;

namespace BlightedHorizon.Tests
{
	public class HandMotionTests
	{
		private static void Run(HandMotion m, int frames, float dt, Vector2 look, Vector3 vel, bool grounded = true, float land = 0f, float bobAmp = 0f, float stamina = 1f)
		{
			for (int i = 0; i < frames; i++)
			{
				m.Update(dt, look, vel, grounded, land, i * 0.2f, bobAmp, stamina, 0f);
			}
		}

		[Test]
		public void Spring_ConvergesToTarget_AtLowAndHighFrameRates()
		{
			foreach (float dt in new[] { 1f / 144f, 1f / 20f })
			{
				var s = new HandMotion.Spring();
				for (int i = 0; i < (int)(3f / dt); i++)
				{
					s.Step(Vector3.one, 5f, 0.5f, dt);
				}
				Assert.That((s.x - Vector3.one).magnitude, Is.LessThan(0.01f), "dt=" + dt);
			}
		}

		[Test]
		public void Settles_WhenPlayerIsStill()
		{
			var m = new HandMotion { weight = 0.5f };
			Run(m, 50, 1f / 60f, new Vector2(4f, 0f), Vector3.zero);
			Run(m, 240, 1f / 60f, Vector2.zero, Vector3.zero);
			Assert.That(m.Position.magnitude, Is.LessThan(0.005f));
			Assert.That(Quaternion.Angle(m.Rotation, Quaternion.identity), Is.LessThan(1.2f));
		}

		[Test]
		public void HeavyItem_LagsMoreThanLightItem()
		{
			var light = new HandMotion { weight = HandMotion.Weight("couteau", ItemKind.Melee) };
			var heavy = new HandMotion { weight = HandMotion.Weight("masse", ItemKind.Melee) };
			Run(light, 10, 1f / 60f, new Vector2(3f, 0f), Vector3.zero);
			Run(heavy, 10, 1f / 60f, new Vector2(3f, 0f), Vector3.zero);
			Assert.That(Quaternion.Angle(heavy.Rotation, Quaternion.identity), Is.GreaterThan(Quaternion.Angle(light.Rotation, Quaternion.identity)));
		}

		[Test]
		public void Landing_PushesHandsDown()
		{
			var m = new HandMotion { weight = 0.5f };
			Run(m, 60, 1f / 60f, Vector2.zero, Vector3.zero);
			Run(m, 20, 1f / 60f, Vector2.zero, Vector3.zero, grounded: false);
			float minY = 0f;
			for (int i = 0; i < 20; i++)
			{
				m.Update(1f / 60f, Vector2.zero, Vector3.zero, true, 0.4f, 0f, 0f, 1f, 0f);
				minY = Mathf.Min(minY, m.Position.y);
			}
			Assert.That(minY, Is.LessThan(-0.003f));
		}

		[Test]
		public void Draw_StartsLowAndReturnsToRest()
		{
			var m = new HandMotion { weight = 0.6f };
			m.Draw();
			m.Update(1f / 60f, Vector2.zero, Vector3.zero, true, 0f, 0f, 0f, 1f, 0f);
			Assert.That(m.Position.y, Is.LessThan(-0.08f));
			Run(m, 180, 1f / 60f, Vector2.zero, Vector3.zero);
			Assert.That(m.Position.magnitude, Is.LessThan(0.006f));
		}

		[Test]
		public void Recoil_RaisesMuzzleThenRecovers()
		{
			var m = new HandMotion { weight = 0.3f };
			Run(m, 60, 1f / 60f, Vector2.zero, Vector3.zero);
			m.Recoil(200f, 0.8f, 0f);
			m.Update(1f / 60f, Vector2.zero, Vector3.zero, true, 0f, 0f, 0f, 1f, 0f);
			Assert.That(m.Rotation.eulerAngles.x, Is.GreaterThan(180f), "le canon doit se relever (tangage négatif)");
			Run(m, 120, 1f / 60f, Vector2.zero, Vector3.zero);
			Assert.That(Quaternion.Angle(m.Rotation, Quaternion.identity), Is.LessThan(1.2f));
		}

		[Test]
		public void Aiming_ReducesWalkMotion()
		{
			var free = new HandMotion();
			var aim = new HandMotion();
			float a = 0f, b = 0f;
			for (int i = 0; i < 240; i++)
			{
				free.Update(1f / 60f, Vector2.zero, Vector3.zero, true, 0f, i * 0.15f, 1f, 1f, 0f);
				aim.Update(1f / 60f, Vector2.zero, Vector3.zero, true, 0f, i * 0.15f, 1f, 1f, 1f);
				a = Mathf.Max(a, free.Position.magnitude);
				b = Mathf.Max(b, aim.Position.magnitude);
			}
			Assert.That(b, Is.LessThan(a * 0.5f));
		}
	}
}
