using NUnit.Framework;
using UnityEngine;

namespace BlightedHorizon.Tests
{
	public class BowModelTests
	{
		// tirer la corde plie les branches mais n'allonge pas la corde
		[Test]
		public void Solve_KeepsStringLength()
		{
			BowCurve b = new BowCurve();
			float last = b.Solve(0f);
			float rest = b.StringLength(last, 0f);
			Assert.That(b.Brace, Is.InRange(0.14f, 0.2f), "écart poignée-corde d'un vrai arc");
			foreach (float d in new float[4] { 0.02f, 0.08f, 0.15f, 0.22f })
			{
				float bend = b.Solve(d);
				Assert.That(bend, Is.GreaterThan(last), "les branches plient davantage");
				Assert.That(b.StringLength(bend, d), Is.EqualTo(rest).Within(0.0005f));
				last = bend;
			}
		}

		// décaler l'épaule à chaque image ne doit pas s'accumuler, et doit se défaire en changeant d'arme
		[Test]
		public void Shift_DoesNotAccumulate()
		{
			GameObject go = new GameObject("épaule");
			try
			{
				go.transform.localPosition = new Vector3(0.1f, 0.2f, 0.3f);
				HandGrip.Side s = new HandGrip.Side { shoulder = go.transform, ok = true };
				for (int i = 0; i < 5; i++)
				{
					HandGrip.Shift(s, new Vector3(0f, 0f, 0.13f));
				}
				Assert.That(Vector3.Distance(go.transform.localPosition, new Vector3(0.1f, 0.2f, 0.43f)), Is.LessThan(1e-4f));
				HandGrip.Unshift(s);
				Assert.That(Vector3.Distance(go.transform.localPosition, new Vector3(0.1f, 0.2f, 0.3f)), Is.LessThan(1e-4f));
			}
			finally
			{
				Object.DestroyImmediate(go);
			}
		}

		[Test]
		public void Feather_IsFrayedButKeepsItsQuill()
		{
			const int w = 256, h = 64;
			Color32[] px = FeatherPaint.Pixels(w, h, Color.white, Color.black, 0.8f, 31);
			int vane = 0;
			for (int x = 0; x < w; x++)
			{
				Assert.AreEqual(255, px[x].a, "nervure trouée en " + x);
				for (int y = 0; y < h; y++)
				{
					float over = (y + 0.5f) / h - FeatherPaint.Outline((x + 0.5f) / w);
					if (over > 0.03f && y > h * FeatherPaint.Quill) Assert.AreEqual(0, px[y * w + x].a, "débord en " + x + "," + y);
					if (px[y * w + x].a > 100) vane++;
				}
			}
			Assert.Greater(vane, w * h * 0.4f);
		}
	}
}
