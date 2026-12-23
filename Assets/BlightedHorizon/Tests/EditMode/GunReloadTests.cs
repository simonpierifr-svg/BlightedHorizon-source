using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace BlightedHorizon.Tests
{
	public class GunReloadTests
	{
		private static readonly string[] Guns = { "fusil_assaut", "pm", "fusil_chasse", "pistolet", "fusil_pompe", "fusil_a_pompe", "revolver", "fusil_artisanal" };
		private static readonly Vector3 Fore = new Vector3(0f, 0.1f, 0.5f);
		private static readonly Vector3 Pocket = new Vector3(-0.3f, -0.3f, 0.1f);
		private static readonly Vector3 Port = new Vector3(0f, 0.05f, 0.4f);

		private static GunReload.Hand At(GunReload g, float p)
		{
			return g.At(p, Fore, Vector3.forward, new Vector3(-0.6f, -0.8f, 0f), 0.03f, Pocket, Port);
		}

		// avant et après le rechargement, l'arme et la main sont exactement au repos
		[Test]
		public void Reload_StartsAndEndsAtRest([ValueSource(nameof(Guns))] string id)
		{
			GunReload g = GunReload.For(id);
			foreach (float p in new[] { 0f, 1f })
			{
				GunReload.Hand h = At(g, p);
				Assert.Less(Vector3.Distance(h.at, Fore), 1e-4f, "main à p=" + p);
				Assert.Less(h.tilt + h.part + h.hold + Mathf.Abs(h.jolt), 1e-4f, "repos à p=" + p);
				Assert.IsFalse(h.carry || h.shell);
			}
		}

		// la main ne se téléporte jamais et ses axes restent valides
		[Test]
		public void Reload_IsContinuous([ValueSource(nameof(Guns))] string id)
		{
			GunReload g = GunReload.For(id);
			Vector3 last = At(g, 0f).at;
			for (int i = 1; i <= 1000; i++)
			{
				GunReload.Hand h = At(g, i / 1000f);
				Assert.Less(Vector3.Distance(h.at, last), 0.03f, "saut à p=" + i / 1000f);
				Assert.AreEqual(1f, h.axis.magnitude, 0.01f);
				Assert.AreEqual(1f, h.back.magnitude, 0.01f);
				last = h.at;
			}
		}

		// seule la pièce du bas est détachée, même quand ses sommets sont dédoublés aux arêtes
		[Test]
		public void Select_FindsTheMagazine()
		{
			List<Vector3> v = new List<Vector3>();
			List<int> t = new List<int>();
			Box(v, t, new Vector3(0f, 0.2f, 0.5f), new Vector3(0.04f, 0.1f, 1f));
			Box(v, t, new Vector3(0f, 0.07f, 0.5f), new Vector3(0.03f, 0.14f, 0.06f));
			bool[] keep = MeshParts.Select(v.ToArray(), new List<int[]> { t.ToArray() }, new Vector3(-0.02f, 0f, 0f), 1f, new MeshParts.Rule(0.4f, 0.6f, 0.05f, 0.2f));
			for (int i = 0; i < keep.Length; i++)
			{
				Assert.AreEqual(i >= 24, keep[i], "sommet " + i);
			}
			Assert.IsNull(MeshParts.Select(v.ToArray(), new List<int[]> { t.ToArray() }, Vector3.zero, 1f, new MeshParts.Rule(0.7f, 0.8f, 0.05f, 0.2f)));
		}

		private static void Box(List<Vector3> v, List<int> t, Vector3 c, Vector3 s)
		{
			for (int a = 0; a < 3; a++)
			{
				for (int d = -1; d <= 1; d += 2)
				{
					int b = v.Count;
					for (int k = 0; k < 4; k++)
					{
						Vector3 p = Vector3.zero;
						p[a] = d;
						p[(a + 1) % 3] = ((k & 1) == 0) ? -1 : 1;
						p[(a + 2) % 3] = ((k & 2) == 0) ? -1 : 1;
						v.Add(c + Vector3.Scale(p, s) * 0.5f);
					}
					t.AddRange(new[] { b, b + 1, b + 2, b + 1, b + 3, b + 2 });
				}
			}
		}
	}
}
