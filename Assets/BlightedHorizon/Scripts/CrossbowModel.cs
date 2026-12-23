using UnityEngine;

namespace BlightedHorizon
{
	// Arbalète artisanale affichée en jeu : le fût est un maillage partagé, l'arc d'acier et la corde un maillage
	// propre à chaque arbalète, refait quand la corde bouge. La forme vient de CrossbowShape.
	public class CrossbowModel : MonoBehaviour
	{
		private static Mesh body;
		private static readonly Material[] mats = new Material[CrossbowShape.Materials];

		private readonly CrossbowShape shape = new CrossbowShape();
		private Mesh bow;
		private MeshFilter filter;
		private MeshRenderer bowRenderer;
		private float shownArmed = -1f;
		private float shownVib;

		// milieu de la corde, dans le repère de l'arbalète
		public Vector3 Nock => shape.Nock;

		public static CrossbowModel Create(Transform parent = null)
		{
			GameObject go = new GameObject("Arbalète");
			if (parent != null)
			{
				go.transform.SetParent(parent, worldPositionStays: false);
			}
			CrossbowModel c = go.AddComponent<CrossbowModel>();
			c.Build();
			return c;
		}

		private static Material Mat(int i)
		{
			if (mats[i] == null)
			{
				switch (i)
				{
				case CrossbowShape.Wood:
					mats[i] = BowModel.Textured("bh_batte/bh_batte_bois", new Color(0.95f, 0.9f, 0.84f), 0.34f, 0.9f);
					break;
				case CrossbowShape.Leather:
					mats[i] = BowModel.Textured("bh_epee/bh_epee_cuir", new Color(0.72f, 0.66f, 0.62f), 0.38f, 1f);
					break;
				case CrossbowShape.Twine:
					mats[i] = BowModel.Textured("bh_fleche_os/bh_fleche_os_lien", new Color(0.86f, 0.8f, 0.72f), 0.12f, 0.6f);
					break;
				case CrossbowShape.Steel:
					mats[i] = Metal("bh_epee/bh_epee_lame", new Color(0.62f, 0.62f, 0.64f), 0.52f, 0.85f);
					break;
				case CrossbowShape.Rust:
					mats[i] = Metal("bh_epee/bh_epee_garde", new Color(0.62f, 0.52f, 0.46f), 0.34f, 0.65f);
					break;
				case CrossbowShape.Cord:
					mats[i] = Mats.Lit(new Color(0.55f, 0.49f, 0.38f), 0.22f);
					break;
				default:
					mats[i] = Mats.Lit(new Color(0.12f, 0.085f, 0.06f), 0.25f);
					break;
				}
			}
			return mats[i];
		}

		private static Material Metal(string path, Color tint, float smooth, float metallic)
		{
			Material m = BowModel.Textured(path, tint, smooth, 1f);
			m.SetFloat("_Metallic", metallic);
			return m;
		}

		// maillage et matières d'une forme : une sous-partie par matière réellement utilisée
		private static Material[] Fill(Mesh m, CrossbowShape s, bool layout)
		{
			m.SetVertices(s.v);
			m.SetNormals(s.n);
			m.SetTangents(s.t);
			if (!layout)
			{
				return null;
			}
			m.SetUVs(0, s.uv);
			int used = 0;
			for (int i = 0; i < CrossbowShape.Materials; i++)
			{
				used += (s.tris[i].Count > 0) ? 1 : 0;
			}
			Material[] r = new Material[used];
			m.subMeshCount = used;
			used = 0;
			for (int i = 0; i < CrossbowShape.Materials; i++)
			{
				if (s.tris[i].Count > 0)
				{
					m.SetTriangles(s.tris[i], used, calculateBounds: false);
					r[used++] = Mat(i);
				}
			}
			return r;
		}

		private static Material[] bodyMats;

		private void Build()
		{
			if (body == null || bodyMats == null || bodyMats[0] == null)
			{
				body = new Mesh { name = "Arbalète fût", hideFlags = HideFlags.DontSave };
				shape.BuildBody();
				bodyMats = Fill(body, shape, layout: true);
				body.RecalculateBounds();
			}
			gameObject.AddComponent<MeshFilter>().sharedMesh = body;
			gameObject.AddComponent<MeshRenderer>().sharedMaterials = bodyMats;
			GameObject go = new GameObject("Arc d'acier");
			go.transform.SetParent(transform, worldPositionStays: false);
			filter = go.AddComponent<MeshFilter>();
			bowRenderer = go.AddComponent<MeshRenderer>();
			bow = new Mesh { name = "Arbalète arc", hideFlags = HideFlags.DontSave };
			bow.MarkDynamic();
			Pose(0f, 0f);
		}

		// armed : 0 corde au repos, 1 corde retenue par la noix ; vib : vibration de la corde après le tir
		public void Pose(float armed, float vib)
		{
			if (Mathf.Abs(armed - shownArmed) < 0.002f && Mathf.Abs(vib - shownVib) < 0.0002f)
			{
				return;
			}
			bool first = shownArmed < 0f;
			shownArmed = armed;
			shownVib = vib;
			shape.BuildBow(armed, vib);
			Material[] m = Fill(bow, shape, first);
			bow.RecalculateBounds();
			if (first)
			{
				filter.sharedMesh = bow;
				bowRenderer.sharedMaterials = m;
			}
		}

		private void OnDestroy()
		{
			if (bow != null)
			{
				Destroy(bow);
			}
		}
	}
}
