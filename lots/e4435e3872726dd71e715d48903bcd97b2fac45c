using NUnit.Framework;
using UnityEngine;

namespace BlightedHorizon.Tests
{
	public class CrossbowTests
	{
		// la corde armée arrive exactement à la noix, au repos elle reste devant
		[Test]
		public void Bow_StringReachesNut()
		{
			CrossbowShape s = new CrossbowShape();
			s.BuildBow(1f, 0f);
			Assert.That(s.Nock.z, Is.EqualTo(CrossbowShape.NutZ).Within(1e-4f));
			s.BuildBow(0f, 0f);
			Assert.That(s.Nock.z, Is.EqualTo(CrossbowShape.NutZ + s.Stroke).Within(1e-3f));
			Assert.That(s.Stroke, Is.InRange(0.15f, 0.25f));
		}

		// maillage sain : pas de NaN, normales unitaires, indices valides, faces tournées vers l'extérieur
		[Test]
		public void Meshes_AreClean([Values(-1f, 0f, 0.4f, 1f)] float armed)
		{
			CrossbowShape s = new CrossbowShape();
			if (armed < 0f)
			{
				s.BuildBody();
			}
			else
			{
				s.BuildBow(armed, 0.003f);
			}
			Assert.That(s.v.Count, Is.LessThan(65000));
			for (int i = 0; i < s.v.Count; i++)
			{
				Assert.That(s.v[i].magnitude, Is.LessThan(1f), "sommet " + i);
				Assert.That(s.n[i].magnitude, Is.EqualTo(1f).Within(1e-3f), "normale " + i);
			}
			foreach (var t in s.tris)
			{
				Assert.That(t.Count % 3, Is.Zero);
				for (int i = 0; i < t.Count; i += 3)
				{
					Vector3 f = Vector3.Cross(s.v[t[i + 1]] - s.v[t[i]], s.v[t[i + 2]] - s.v[t[i]]);
					Assert.That(Vector3.Dot(f, s.n[t[i]] + s.n[t[i + 1]] + s.n[t[i + 2]]), Is.GreaterThanOrEqualTo(-1e-9f));
				}
			}
		}
	}
}
