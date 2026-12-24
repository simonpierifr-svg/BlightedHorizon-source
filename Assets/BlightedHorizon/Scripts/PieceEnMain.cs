using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	/// <summary>
	/// Les modèles posés au sol sont des petits tas (boîte et balles éparses, plusieurs rochers…). Dans la main, les
	/// morceaux qui ne touchent pas le principal flotteraient : on ne garde que celui-là.
	/// </summary>
	public static class PieceEnMain
	{
		// centre du morceau en mètres, dans le repère du modèle Blender recentré (x à droite, y vers le fond)
		private static readonly Dictionary<string, Func<float, float, bool>> Garde = new Dictionary<string, Func<float, float, bool>>
		{
			{ "balles", (x, y) => Mathf.Abs(x) < 0.036f && y > -0.0272f },
			{ "cartouches", (x, y) => Mathf.Abs(x) < 0.057f && y > -0.0285f },
			{ "engrenages", (x, y) => x * x + y * y < 0.0004f },
			{ "pieces", (x, y) => (x + 0.03f) * (x + 0.03f) + (y - 0.02f) * (y - 0.02f) < 0.0002f },
			{ "ressort", (x, y) => y > -0.02f },
			{ "minerai", (x, y) => x * x + y * y < 0.0016f },
			{ "minerai_riche", (x, y) => x * x + y * y < 0.0016f },
			{ "soufre_brut", (x, y) => x * x + y * y < 0.0016f },
			{ "soufre", (x, y) => x * x + y * y < 0.0004f },
			{ "charbon", (x, y) => x * x + y * y < 0.0006f },
			{ "bons", (x, y) => x > -0.05f },
			{ "poudre", (x, y) => (x + 0.036f) * (x + 0.036f) + (y - 0.03f) * (y - 0.03f) < 0.0009f },
			{ "chocolat", (x, y) => x < 0.072f },
		};

		private static readonly Dictionary<string, Mesh> faits = new Dictionary<string, Mesh>();

		/// <summary>Ne garde que le morceau tenu ; rend la plus grande dimension en mètres (0 si rien n'a changé).</summary>
		public static float Isoler(string id, GameObject objet, float echelle)
		{
			if (!Garde.TryGetValue(id, out var garde) || !PropLibrary.Scanne("bh_" + id))
			{
				return 0f;
			}
			LODGroup lod = objet.GetComponentInChildren<LODGroup>();
			if (lod != null)
			{
				LOD[] l = lod.GetLODs();
				for (int i = 1; i < l.Length; i++)
				{
					foreach (Renderer r in l[i].renderers)
					{
						if (r != null)
						{
							r.gameObject.SetActive(false);
							UnityEngine.Object.DestroyImmediate(r.gameObject);
						}
					}
				}
				UnityEngine.Object.DestroyImmediate(lod);
			}
			MeshFilter mf = objet.GetComponentInChildren<MeshFilter>();
			if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable)
			{
				return 0f;
			}
			if (!faits.TryGetValue(id, out Mesh m) || m == null)
			{
				m = Couper(mf, objet.transform.position, echelle, garde);
				if (m == null)
				{
					return 0f;
				}
				faits[id] = m;
			}
			mf.sharedMesh = m;
			Vector3 t = mf.GetComponent<Renderer>().bounds.size * echelle;
			return Mathf.Max(t.x, Mathf.Max(t.y, t.z));
		}

		private static Mesh Couper(MeshFilter mf, Vector3 origine, float echelle, Func<float, float, bool> garde)
		{
			Mesh source = mf.sharedMesh;
			Vector3[] v = source.vertices;
			int[] tris = source.triangles;
			int[] pere = new int[v.Length];
			Dictionary<Vector3Int, int> memes = new Dictionary<Vector3Int, int>();
			Vector3[] w = new Vector3[v.Length];
			for (int i = 0; i < v.Length; i++)
			{
				w[i] = (mf.transform.TransformPoint(v[i]) - origine) * echelle;
				Vector3Int k = Vector3Int.RoundToInt(w[i] * 20000f);
				pere[i] = memes.TryGetValue(k, out int j) ? j : i;
				memes[k] = pere[i];
			}
			int Racine(int i)
			{
				while (pere[i] != i)
				{
					i = pere[i] = pere[pere[i]];
				}
				return i;
			}
			for (int i = 0; i < tris.Length; i += 3)
			{
				pere[Racine(tris[i])] = Racine(tris[i + 1]);
				pere[Racine(tris[i + 1])] = Racine(tris[i + 2]);
			}
			Dictionary<int, Bounds> iles = new Dictionary<int, Bounds>();
			foreach (int i in tris)
			{
				int r = Racine(i);
				Bounds b = iles.TryGetValue(r, out Bounds deja) ? deja : new Bounds(w[i], Vector3.zero);
				b.Encapsulate(w[i]);
				iles[r] = b;
			}
			int[] neuf = new int[v.Length];
			Array.Fill(neuf, -1);
			List<int> pris = new List<int>();
			List<int> sortie = new List<int>();
			for (int i = 0; i < tris.Length; i++)
			{
				Vector3 c = iles[Racine(tris[i])].center;
				if (!garde(-c.x, -c.z))
				{
					continue;
				}
				if (neuf[tris[i]] < 0)
				{
					neuf[tris[i]] = pris.Count;
					pris.Add(tris[i]);
				}
				sortie.Add(neuf[tris[i]]);
			}
			if (sortie.Count == 0 || sortie.Count == tris.Length)
			{
				return null;
			}
			T[] Tri<T>(T[] a) => (a.Length == v.Length) ? pris.ConvertAll(i => a[i]).ToArray() : Array.Empty<T>();
			Mesh m = new Mesh { name = source.name + " (en main)", indexFormat = source.indexFormat };
			m.vertices = Tri(v);
			m.normals = Tri(source.normals);
			m.tangents = Tri(source.tangents);
			m.uv = Tri(source.uv);
			m.triangles = sortie.ToArray();
			m.RecalculateBounds();
			return m;
		}
	}
}
