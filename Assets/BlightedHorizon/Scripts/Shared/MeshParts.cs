using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	// Repère les pièces détachées d'un maillage (chargeur, canons basculants, barillet, pompe) : morceaux reliés entre eux,
	// choisis d'après leur place dans l'arme. Fractions de la longueur : z depuis la crosse, h depuis le bas.
	public static class MeshParts
	{
		public struct Rule
		{
			public float zMin;
			public float zMax;
			/// <summary>Le morceau doit descendre au moins jusque-là.</summary>
			public float lowest;
			/// <summary>Le morceau ne doit pas dépasser cette hauteur.</summary>
			public float highest;

			public Rule(float zMin, float zMax, float lowest, float highest)
			{
				this.zMin = zMin;
				this.zMax = zMax;
				this.lowest = lowest;
				this.highest = highest;
			}

			public bool Accepts(float z0, float z1, float h0, float h1)
			{
				return z0 >= zMin && z1 <= zMax && h0 <= lowest && h1 <= highest;
			}
		}

		private static int Root(int[] up, int i)
		{
			while (up[i] != i)
			{
				up[i] = up[up[i]];
				i = up[i];
			}
			return i;
		}

		/// <summary>Pour chaque sommet, vrai s'il appartient à une pièce retenue par la règle. Null si aucune pièce ne convient.</summary>
		public static bool[] Select(Vector3[] v, IList<int[]> submeshes, Vector3 min, float length, Rule rule)
		{
			int n = v.Length;
			int[] up = new int[n];
			// sommets confondus (coutures de texture, arêtes vives) : un seul point
			Dictionary<Vector3Int, int> at = new Dictionary<Vector3Int, int>(n);
			float grid = 20000f / length;
			for (int i = 0; i < n; i++)
			{
				Vector3 p = (v[i] - min) * grid;
				Vector3Int key = new Vector3Int((int)Mathf.Round(p.x), (int)Mathf.Round(p.y), (int)Mathf.Round(p.z));
				if (at.TryGetValue(key, out int first))
				{
					up[i] = first;
				}
				else
				{
					at[key] = i;
					up[i] = i;
				}
			}
			foreach (int[] t in submeshes)
			{
				for (int i = 0; i + 2 < t.Length; i += 3)
				{
					int a = Root(up, t[i]);
					int b = Root(up, t[i + 1]);
					up[b] = a;
					int c = Root(up, t[i + 2]);
					up[c] = Root(up, a);
				}
			}
			Vector4[] box = new Vector4[n];
			bool[] seen = new bool[n];
			for (int i = 0; i < n; i++)
			{
				int r = Root(up, i);
				float z = (v[i].z - min.z) / length;
				float h = (v[i].y - min.y) / length;
				if (!seen[r])
				{
					seen[r] = true;
					box[r] = new Vector4(z, z, h, h);
				}
				else
				{
					Vector4 b = box[r];
					box[r] = new Vector4(Mathf.Min(b.x, z), Mathf.Max(b.y, z), Mathf.Min(b.z, h), Mathf.Max(b.w, h));
				}
			}
			bool[] keep = new bool[n];
			bool any = false;
			for (int i = 0; i < n; i++)
			{
				Vector4 b = box[Root(up, i)];
				keep[i] = rule.Accepts(b.x, b.y, b.z, b.w);
				any |= keep[i];
			}
			return any ? keep : null;
		}
	}
}
