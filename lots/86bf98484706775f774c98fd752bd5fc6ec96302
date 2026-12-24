using NUnit.Framework;
using UnityEngine;

namespace BlightedHorizon.Tests
{
	public class HandGripTests
	{
		[Test]
		public void TwistAngle_ExtractsRotationAroundAxis()
		{
			Quaternion q = Quaternion.AngleAxis(20f, Vector3.right) * Quaternion.AngleAxis(30f, Vector3.up);
			Assert.That(HandGrip.TwistAngle(q, Vector3.up), Is.EqualTo(30f).Within(0.01f));
			Assert.That(HandGrip.TwistAngle(Quaternion.AngleAxis(-50f, Vector3.up), Vector3.up), Is.EqualTo(-50f).Within(0.01f));
			Assert.That(HandGrip.TwistAngle(Quaternion.AngleAxis(40f, Vector3.right), Vector3.up), Is.EqualTo(0f).Within(0.01f));
		}

		// bras de synthèse (os orientés +Y vers l'enfant, comme le rig) : la main doit amener le centre du poing
		// sur le point visé, dans l'orientation demandée, sans changer la longueur des os
		[Test]
		public void Hold_PutsFistTunnelOnTarget()
		{
			Transform root = new GameObject("racine").transform;
			try
			{
				Transform sh = new GameObject("épaule").transform;
				sh.SetParent(root, false);
				sh.rotation = Quaternion.FromToRotation(Vector3.up, new Vector3(0.1f, -0.6f, 0.75f));
				Transform el = new GameObject("coude").transform;
				el.SetParent(sh, false);
				el.localPosition = new Vector3(0f, 0.347f, 0f);
				el.localRotation = Quaternion.Euler(-70f, 0f, 0f);
				Transform wr = new GameObject("poignet").transform;
				wr.SetParent(el, false);
				wr.localPosition = new Vector3(0f, 0.246f, 0f);
				HandGrip.Side s = new HandGrip.Side
				{
					shoulder = sh,
					elbow = el,
					wrist = wr,
					sign = 1f,
					center = new Vector3(0.01f, 0.06f, -0.02f),
					axis = new Vector3(0f, 0f, -1f),
					back = new Vector3(1f, 0f, 0f),
					ok = true
				};
				Vector3 target = new Vector3(0.12f, -0.2f, 0.38f);
				Vector3 axis = new Vector3(-0.18f, 0.82f, 0.55f).normalized;
				Vector3 back = new Vector3(-0.12f, 0.54f, -0.84f);
				for (int i = 0; i < 3; i++)
				{
					HandGrip.Hold(s, target, axis, back, 0.016f, 1f);
				}
				Vector3 c = wr.position + wr.rotation * (s.center - s.back * 0.001f);
				Vector3 local = new Vector3(-0.015f, 0.11f, 0.01f);
				Assert.That((c - target).magnitude, Is.LessThan(0.002f));
				Assert.That(Vector3.Angle(wr.rotation * s.axis, axis), Is.LessThan(0.5f));
				// corde de l'arc : c'est le creux des doigts, et non le centre du poing, qui vient sur la cible
				for (int i = 0; i < 3; i++)
				{
					HandGrip.HoldAt(s, local, target, axis, back, 1f, Vector3.down, 1f);
				}
				Assert.That((wr.position + wr.rotation * local - target).magnitude, Is.LessThan(0.002f));
				Assert.That(Vector3.Distance(sh.position, el.position), Is.EqualTo(0.347f).Within(0.001f));
				Assert.That(Vector3.Distance(el.position, wr.position), Is.EqualTo(0.246f).Within(0.001f));
			}
			finally
			{
				Object.DestroyImmediate(root.gameObject);
			}
		}

		[Test]
		public void Closest_FindsNearestPointOfTriangle()
		{
			Vector3 a = Vector3.zero, b = Vector3.right, c = Vector3.up;
			Assert.That((HandGrip.Closest(new Vector3(0.2f, 0.3f, 0.7f), a, b, c) - new Vector3(0.2f, 0.3f, 0f)).magnitude, Is.LessThan(1e-4f));
			Assert.That((HandGrip.Closest(new Vector3(-1f, -2f, 0f), a, b, c) - a).magnitude, Is.LessThan(1e-4f));
			Assert.That((HandGrip.Closest(new Vector3(1f, 1f, 0f), a, b, c) - new Vector3(0.5f, 0.5f, 0f)).magnitude, Is.LessThan(1e-4f));
		}

		// chaque arme à feu a ses doigts réglés, les deux mains comprises, et aucune phalange ne dépasse son amplitude
		[Test]
		public void HandPoses_CoverEveryGun()
		{
			foreach (ItemDef d in Items.All)
			{
				if (d.kind != ItemKind.Gun)
				{
					continue;
				}
				HandPoses.Entry e = HandPoses.For(d.id);
				Assert.That(e, Is.Not.Null, d.id);
				Assert.That(e.hasLeft, Is.True, d.id);
				foreach (HandPose p in new HandPose[2] { e.right, e.left })
				{
					Assert.That(p.bend.Length, Is.EqualTo(12), d.id);
					for (int i = 0; i < 12; i++)
					{
						Assert.That(p.bend[i], Is.InRange(0f, HandGrip.MaxBend[i % 3] * 1.13f), d.id + " " + i);
					}
				}
			}
		}
	}
}
