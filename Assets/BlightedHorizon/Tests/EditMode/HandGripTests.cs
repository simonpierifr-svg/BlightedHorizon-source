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
				Assert.That((c - target).magnitude, Is.LessThan(0.002f));
				Assert.That(Vector3.Angle(wr.rotation * s.axis, axis), Is.LessThan(0.5f));
				Assert.That(Vector3.Distance(sh.position, el.position), Is.EqualTo(0.347f).Within(0.001f));
				Assert.That(Vector3.Distance(el.position, wr.position), Is.EqualTo(0.246f).Within(0.001f));
			}
			finally
			{
				Object.DestroyImmediate(root.gameObject);
			}
		}
	}
}
