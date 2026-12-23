using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	// Arc en bois et flèches, construits par le code (maillage maison, textures déjà présentes dans Resources/Props).
	// Repère : +Y le long de l'arc, +Z vers la cible, origine au centre de la poignée ; la corde est du côté -Z.
	// Les branches plient quand on tire la corde : la longueur de la corde reste constante, la courbure est
	// recalculée pour chaque tirage. Forme et prise en main réglées hors moteur sur les mêmes formules.
	public class BowModel : MonoBehaviour
	{
		private const float Riser = BowCurve.Riser;
		private const float Limb = BowCurve.Limb;
		private const float NockArc = BowCurve.NockArc;

		// point où la flèche repose, à gauche de la poignée, juste au-dessus du poing
		public static readonly Vector3 Rest = new Vector3(-0.0215f, 0.036f, 0.004f);
		// centre du poing sur la poignée
		public static readonly Vector3 HandPoint = new Vector3(0f, -0.026f, 0f);
		public const float NockUp = 0.016f;

		private struct Part
		{
			public int start;
			public int count;
			public bool rope;
		}

		private Mesh mesh;
		private readonly List<Vector3> flat = new List<Vector3>();
		private readonly List<Vector3> flatN = new List<Vector3>();
		private readonly List<Vector4> flatT = new List<Vector4>();
		private readonly List<Vector2> uv = new List<Vector2>();
		private readonly List<int>[] tris = new List<int>[5] { new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>() };
		private Vector3[] pos;
		private Vector3[] nrm;
		private Vector4[] tan;
		private int bentCount;
		private int stringStart;
		private int servingStart;
		private const int StringRings = 17;
		private const int StringSeg = 6;
		private const int ServingRings = 5;
		private const int ServingSeg = 8;
		private float shownDraw = -1f;
		private float shownVib;
		private readonly BowCurve curve = new BowCurve();

		// milieu de la corde dans le repère de l'arc
		public Vector3 Nock { get; private set; }

		private static readonly Material[] mats = new Material[5];

		public static BowModel Create(Transform parent = null)
		{
			GameObject go = new GameObject("Arc");
			if (parent != null)
			{
				go.transform.SetParent(parent, worldPositionStays: false);
			}
			BowModel b = go.AddComponent<BowModel>();
			b.Build();
			return b;
		}

		private static Material Mat(int i)
		{
			if (mats[i] == null)
			{
				switch (i)
				{
				case 0:
					mats[i] = Textured("bh_batte/bh_batte_bois", new Color(1.1f, 1.05f, 0.95f), 0.32f, 0.8f);
					break;
				case 1:
					mats[i] = Textured("bh_epee/bh_epee_cuir", new Color(0.72f, 0.66f, 0.62f), 0.38f, 1f);
					break;
				case 2:
					mats[i] = Textured("bh_fleche_os/bh_fleche_os_lien", new Color(0.86f, 0.8f, 0.72f), 0.12f, 0.6f);
					break;
				case 3:
					mats[i] = Mats.Lit(new Color(0.55f, 0.49f, 0.38f), 0.22f);
					break;
				default:
					mats[i] = Mats.Lit(new Color(0.12f, 0.085f, 0.06f), 0.25f);
					break;
				}
			}
			return mats[i];
		}

		internal static Material Textured(string path, Color tint, float smooth, float bump)
		{
			Material m = Mats.Lit(tint, smooth);
			Mats.Albedo(m, Resources.Load<Texture2D>("Props/" + path + "_diff"));
			Mats.Normal(m, Resources.Load<Texture2D>("Props/" + path + "_normal"), bump);
			return m;
		}

		private static float Smooth(float a, float b, float x)
		{
			float t = Mathf.Clamp01((x - a) / (b - a));
			return t * t * (3f - 2f * t);
		}

		private static void Half(float arc, out float w, out float t)
		{
			float a = Mathf.Abs(arc);
			float f = Smooth(0.05f, 0.115f, a);
			float u = Mathf.Clamp01((a - Riser) / Limb);
			w = Mathf.Lerp(0.0135f, 0.0195f - 0.0125f * Mathf.Pow(u, 1.25f), f);
			t = Mathf.Lerp(0.0175f, 0.0105f - 0.005f * u, f);
			// légère irrégularité du bois taillé à la main
			float irr = 1f + 0.035f * Mathf.Sin(a * 61f + 1.3f) + 0.025f * Mathf.Sin(a * 137f + 0.4f);
			w *= irr;
			t *= irr;
		}

		// tube autour du bois, décrit « déplié » : x largeur, y épaisseur (vers la cible), z abscisse le long de l'arc
		private void Tube(int mat, float[] arc, int seg, Func<float, float, float> extra, float expo, float uvU, float uvV, bool caps)
		{
			int start = flat.Count;
			int rings = arc.Length;
			Vector3[] p = new Vector3[rings * (seg + 1)];
			for (int i = 0; i < rings; i++)
			{
				Half(arc[i], out float w, out float t);
				float shrink = (caps && (i == 0 || i == rings - 1)) ? 0.05f : 1f;
				for (int j = 0; j <= seg; j++)
				{
					float ph = Mathf.PI * 2f * (j % seg) / seg;
					float c = Mathf.Cos(ph);
					float s = Mathf.Sin(ph);
					float k = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), expo) + Mathf.Pow(Mathf.Abs(s), expo), -1f / expo);
					float x = w * c * k;
					float n = t * s * k;
					float l = Mathf.Sqrt(x * x + n * n);
					float g = ((l > 1e-6f) ? (1f + extra(arc[i], ph) / l) : 1f) * shrink;
					p[i * (seg + 1) + j] = new Vector3(x * g, n * g, arc[i]);
				}
			}
			for (int i = 0; i < rings; i++)
			{
				for (int j = 0; j <= seg; j++)
				{
					Vector3 along = p[Mathf.Min(i + 1, rings - 1) * (seg + 1) + j] - p[Mathf.Max(i - 1, 0) * (seg + 1) + j];
					Vector3 around = p[i * (seg + 1) + (j + 1) % seg] - p[i * (seg + 1) + (j + seg - 1) % seg];
					Vector3 nn = Vector3.Cross(around.normalized, along.normalized).normalized;
					if (nn == Vector3.zero)
					{
						nn = new Vector3(p[i * (seg + 1) + j].x, p[i * (seg + 1) + j].y, 0f).normalized;
					}
					flat.Add(p[i * (seg + 1) + j]);
					flatN.Add(nn);
					Vector3 td = around.normalized;
					flatT.Add(new Vector4(td.x, td.y, td.z, (Vector3.Dot(Vector3.Cross(nn, td), Vector3.forward) > 0f) ? 1f : -1f));
					uv.Add(new Vector2((float)j / seg * uvU, arc[i] * uvV));
				}
			}
			Grid(tris[mat], start, rings, seg, flat, flatN);
		}

		// triangles d'une grille anneaux × segments, tournés vers l'extérieur
		internal static void Grid(List<int> t, int start, int rings, int seg, List<Vector3> v, List<Vector3> n)
		{
			int s = seg + 1;
			int m = start + rings / 2 * s;
			Vector3 f = Vector3.Cross(v[m + s] - v[m], v[m + 1] - v[m]);
			bool flip = Vector3.Dot(f, n[m] + n[m + 1] + n[m + s]) < 0f;
			for (int i = 0; i < rings - 1; i++)
			{
				for (int j = 0; j < seg; j++)
				{
					int a = start + i * s + j;
					if (flip)
					{
						t.Add(a); t.Add(a + 1); t.Add(a + s);
						t.Add(a + 1); t.Add(a + s + 1); t.Add(a + s);
					}
					else
					{
						t.Add(a); t.Add(a + s); t.Add(a + 1);
						t.Add(a + 1); t.Add(a + s); t.Add(a + s + 1);
					}
				}
			}
		}

		private static float[] Range(float a, float b, int n)
		{
			float[] r = new float[n];
			for (int i = 0; i < n; i++)
			{
				r[i] = Mathf.Lerp(a, b, i / (n - 1f));
			}
			return r;
		}

		private void Build()
		{
			float e = Riser + Limb;
			List<float> arc = new List<float> { 0f - e };
			arc.AddRange(Range(0f - e + 0.002f, -0.12f, 34));
			arc.AddRange(Range(-0.112f, 0.112f, 29));
			arc.AddRange(Range(0.12f, e - 0.002f, 34));
			arc.Add(e);
			Tube(0, arc.ToArray(), 14, (float a, float ph) => 0f, 2.6f, 1f, 2.2f, caps: true);
			// poignée : lanière de cuir enroulée en spirale
			Tube(1, Range(-0.074f, 0.05f, 63), 18, (float a, float ph) => 0.0014f + 0.0011f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * (a / 0.0145f + ph / (Mathf.PI * 2f)))), 0.6f), 2.3f, 1f, 9f, caps: false);
			// ligatures de ficelle : bords de la poignée, milieu des branches, attaches de la corde
			Wrap(0.0475f, 0.0145f);
			Wrap(-0.0865f, 0.0145f);
			Wrap(0.205f, 0.012f);
			Wrap(-0.217f, 0.012f);
			Wrap(NockArc - 0.008f, 0.016f);
			Wrap(0f - NockArc - 0.008f, 0.016f);
			bentCount = flat.Count;
			stringStart = Rope(3, StringRings, StringSeg);
			servingStart = Rope(4, ServingRings, ServingSeg);
			pos = new Vector3[flat.Count];
			nrm = new Vector3[flat.Count];
			tan = new Vector4[flat.Count];
			for (int i = bentCount; i < tan.Length; i++)
			{
				tan[i] = new Vector4(1f, 0f, 0f, 1f);
			}
			mesh = new Mesh { name = "Arc", hideFlags = HideFlags.DontSave };
			mesh.MarkDynamic();
			Pose(0f, 0f);
			mesh.SetUVs(0, uv);
			mesh.subMeshCount = 5;
			for (int i = 0; i < 5; i++)
			{
				mesh.SetTriangles(tris[i], i, calculateBounds: false);
			}
			mesh.RecalculateBounds();
			gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer r = gameObject.AddComponent<MeshRenderer>();
			r.sharedMaterials = new Material[5] { Mat(0), Mat(1), Mat(2), Mat(3), Mat(4) };
		}

		private void Wrap(float a0, float len)
		{
			const float turn = 0.0021f;
			int turns = Mathf.RoundToInt(len / turn);
			Tube(2, Range(a0, a0 + len, turns * 4 + 1), 14, (float a, float ph) => 0.0006f + 0.0011f * Mathf.Abs(Mathf.Sin(Mathf.PI * ((a - a0) / turn + ph / (Mathf.PI * 2f)))), 2.5f, 2f, 60f, caps: false);
		}

		private int Rope(int mat, int rings, int seg)
		{
			int start = flat.Count;
			for (int i = 0; i < rings; i++)
			{
				for (int j = 0; j <= seg; j++)
				{
					float f = Mathf.PI * 2f * j / seg;
					// droite le long de Y, sert seulement à orienter les triangles
					flat.Add(new Vector3(Mathf.Cos(f), (float)i, Mathf.Sin(f)));
					flatN.Add(new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)));
					flatT.Add(new Vector4(1f, 0f, 0f, 1f));
					uv.Add(Vector2.zero);
				}
			}
			Grid(tris[mat], start, rings, seg, flat, flatN);
			return start;
		}

		private void PoseRope(int start, int rings, int seg, float radius, Func<float, Vector3> path)
		{
			for (int i = 0; i < rings; i++)
			{
				float k = i / (rings - 1f);
				Vector3 p = path(k);
				Vector3 d = (path(Mathf.Min(1f, k + 0.01f)) - path(Mathf.Max(0f, k - 0.01f))).normalized;
				Vector3 b = Vector3.Cross(Vector3.right, d).normalized;
				for (int j = 0; j <= seg; j++)
				{
					Vector3 f = flatN[start + i * (seg + 1) + j];
					Vector3 n = Vector3.right * f.x + b * f.z;
					pos[start + i * (seg + 1) + j] = p + n * radius;
					nrm[start + i * (seg + 1) + j] = n;
				}
			}
		}

		// draw : recul de la corde en mètres ; vib : vibration de la corde après le tir
		public void Pose(float draw, float vib)
		{
			draw = Mathf.Max(0f, draw);
			if (Mathf.Abs(draw - shownDraw) < 0.0004f && Mathf.Abs(vib - shownVib) < 0.0002f)
			{
				return;
			}
			bool bendChanged = Mathf.Abs(draw - shownDraw) >= 0.0004f;
			shownDraw = draw;
			shownVib = vib;
			curve.Curve(curve.Solve(draw));
			if (bendChanged)
			{
				for (int i = 0; i < bentCount; i++)
				{
					Vector3 f = flat[i];
					float sg = (f.z < 0f) ? -1f : 1f;
					curve.At(f.z, out float y, out float z, out float a);
					float c = Mathf.Cos(a);
					float s = Mathf.Sin(a) * sg;
					pos[i] = new Vector3(f.x, y * sg + f.y * s, z + f.y * c);
					Vector3 n = flatN[i];
					nrm[i] = new Vector3(n.x, n.y * s + n.z * c, n.y * c - n.z * s);
					Vector4 t = flatT[i];
					tan[i] = new Vector4(t.x, t.y * s + t.z * c, t.y * c - t.z * s, t.w);
				}
			}
			curve.At(NockArc, out float ty, out float tz, out _);
			Vector3 nock = new Vector3(0f, 0f, 0f - curve.Brace - draw + vib);
			Nock = nock;
			Vector3 top = new Vector3(0f, ty, tz);
			Vector3 bottom = new Vector3(0f, 0f - ty, tz);
			PoseRope(stringStart, StringRings, StringSeg, 0.0013f, delegate(float k)
			{
				Vector3 p = (k < 0.5f) ? Vector3.Lerp(bottom, nock, k * 2f) : Vector3.Lerp(nock, top, k * 2f - 1f);
				// onde de la corde après le tir : ventre arrondi au lieu d'un angle
				p.z += vib * (Mathf.Sin(Mathf.PI * k) - (1f - Mathf.Abs(2f * k - 1f)));
				return p;
			});
			PoseRope(servingStart, ServingRings, ServingSeg, 0.0019f, delegate(float k)
			{
				float y = Mathf.Lerp(-0.05f, 0.055f, k);
				return Vector3.Lerp(nock, (y < 0f) ? bottom : top, Mathf.Abs(y) / ty);
			});
			mesh.SetVertices(pos);
			mesh.SetNormals(nrm);
			mesh.SetTangents(tan);
			if (bendChanged)
			{
				mesh.RecalculateBounds();
			}
		}

		private void OnDestroy()
		{
			if (mesh != null)
			{
				UnityEngine.Object.Destroy(mesh);
			}
		}
	}

	// Flèches de l'arc et carreaux d'arbalète : hampe en bois, trois plumes, pointe taillée (pierre, os) ou chiffon imbibé.
	// Repère : le long de +Z, encoche à l'origine.
	public static class ArrowModel
	{
		public const float Length = 0.70f;
		public const float Total = 0.745f;

		// carreau d'arbalète : plus court, plus épais, pointe d'acier
		public const float BoltLength = 0.235f;
		public const float BoltTotal = 0.28f;

		private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
		private static readonly Dictionary<string, Material[]> mats = new Dictionary<string, Material[]>();

		private class Builder
		{
			public readonly List<Vector3> v = new List<Vector3>();
			public readonly List<Vector3> n = new List<Vector3>();
			public readonly List<Vector4> t = new List<Vector4>();
			public readonly List<Vector2> uv = new List<Vector2>();
			public readonly List<int>[] tris = new List<int>[6] { new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>() };

			public void Add(Vector3 p, Vector3 nn, Vector3 tt, Vector2 u)
			{
				v.Add(p);
				n.Add(nn);
				t.Add(new Vector4(tt.x, tt.y, tt.z, (Vector3.Dot(Vector3.Cross(nn, tt), Vector3.forward) > 0f) ? 1f : -1f));
				uv.Add(u);
			}

			public void Round(int mat, float[] z, Func<int, float, float> radius, int seg, float uvU, float uvV)
			{
				int start = v.Count;
				for (int i = 0; i < z.Length; i++)
				{
					for (int j = 0; j <= seg; j++)
					{
						float f = Mathf.PI * 2f * j / seg;
						Vector3 d = new Vector3(Mathf.Cos(f), Mathf.Sin(f), 0f);
						Add(d * radius(i, f) + Vector3.forward * z[i], d, new Vector3(0f - d.y, d.x, 0f), new Vector2((float)j / seg * uvU, z[i] * uvV));
					}
				}
				BowModel.Grid(tris[mat], start, z.Length, seg, v, n);
			}
		}

		private static float[] Range(float a, float b, int n)
		{
			float[] r = new float[n];
			for (int i = 0; i < n; i++)
			{
				r[i] = Mathf.Lerp(a, b, i / (n - 1f));
			}
			return r;
		}

		// matières : 0 bois, 1 plume du coq, 2 plumes claires, 3 ficelle, 4 pointe, 5 chiffon
		private static Mesh Build(bool fire, bool bolt)
		{
			Builder b = new Builder();
			float len = bolt ? BoltLength : Length;
			float thick = bolt ? 1.15f : 1f;
			float[] z = new float[9] { 0f, 0.001f, 0.006f, 0.012f, 0.02f, len * 0.43f, len * 0.7f, len - 0.02f, len };
			float[] r = new float[9] { 0.0028f, 0.0042f, 0.0046f, 0.0044f, 0.0039f, 0.0042f, 0.0042f, 0.004f, 0.0034f };
			b.Round(0, z, (int i, float f) => r[i] * thick, 10, 0.25f, 2.2f);
			for (int k = 0; k < 3; k++)
			{
				if (bolt)
				{
					// les plumes basses sont relevées : le carreau glisse à plat sur le rail
					Feather(b, (k == 0) ? 1 : 2, 90f + 72f * ((k == 2) ? -1 : k), 0.022f, 0.062f, 0.0115f, 0.0042f);
				}
				else
				{
					Feather(b, (k == 0) ? 1 : 2, 90f + 120f * k, 0.028f, 0.098f, 0.015f, 0.0036f);
				}
			}
			Tie(b, bolt ? 0.014f : 0.02f, 0.008f, 0.004f * thick);
			Tie(b, bolt ? 0.084f : 0.127f, 0.007f, 0.0042f * thick);
			if (fire)
			{
				float[] c = Range(len - 0.085f, len - 0.01f, 33);
				b.Round(5, c, delegate(int i, float f)
				{
					float k = i / 32f;
					return 0.0042f + Mathf.Sin(Mathf.PI * Mathf.Clamp01(k * 0.96f + 0.02f)) * (0.0062f + 0.0014f * Mathf.Abs(Mathf.Sin(Mathf.PI * (k * 7f + f / (Mathf.PI * 2f)))));
				}, 14, 1f, 14f);
			}
			else
			{
				Tie(b, len - (bolt ? 0.02f : 0.03f), bolt ? 0.016f : 0.028f, 0.0042f * thick);
			}
			Head(b, len, bolt);
			Mesh m = new Mesh { name = "Flèche", hideFlags = HideFlags.DontSave };
			m.SetVertices(b.v);
			m.SetNormals(b.n);
			m.SetTangents(b.t);
			m.SetUVs(0, b.uv);
			m.subMeshCount = 6;
			for (int i = 0; i < 6; i++)
			{
				m.SetTriangles(b.tris[i], i, calculateBounds: false);
			}
			m.RecalculateBounds();
			return m;
		}

		private static void Tie(Builder b, float z0, float len, float radius)
		{
			const float turn = 0.0014f;
			int n = (int)(len / turn) * 3 + 1;
			float[] z = Range(z0, z0 + len, n);
			b.Round(3, z, (int i, float f) => radius + 0.0004f + 0.0006f * Mathf.Abs(Mathf.Sin(Mathf.PI * (z[i] - z0) / turn)), 10, 2f, 60f);
		}

		private static void Feather(Builder b, int mat, float degrees, float z0, float len, float height, float root)
		{
			const int n = 14;
			float a = degrees * Mathf.Deg2Rad;
			Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
			Vector3 q = new Vector3(0f - d.y, d.x, 0f);
			// nervure collée à la hampe (deux premières rangées), puis la lame ; hauteur en mètres ou part de la lame
			const int rows = 5;
			float[] thick = new float[rows] { 0.0011f, 0.0008f, 0.00012f, 0f, 0f };
			// deux faces séparées : la matière n'a pas besoin d'être double face
			for (int side = 0; side < 2; side++)
			{
				int start = b.v.Count;
				Vector3 nn = (side == 0) ? q : (-q);
				for (int i = 0; i < n; i++)
				{
					float x = i / (n - 1f);
					float h = height * FeatherPaint.Outline(x);
					for (int m = 0; m < rows; m++)
					{
						float up = (m == 0) ? 0f : ((m == 1) ? 0.0010f : ((m == 2) ? 0.0016f : Mathf.Max(0.0016f, h * (m - 2) * 0.5f)));
						float t = (h > 1e-5f) ? Mathf.Min(1f, up / h) : 0f;
						float v = (m == 0) ? 0f : ((m == 1) ? (FeatherPaint.Quill * 0.6f) : ((m == 2) ? (FeatherPaint.Quill * 1.05f) : (up / height)));
						Vector3 nrm = (m < 2) ? (nn + d * (m * 1.2f)).normalized : nn;
						b.Add(d * (root + up) + q * (0.0022f * t * t) + nn * thick[m] + Vector3.forward * (z0 + len * x - 0.012f * t * Mathf.Clamp01(x * 6f + 0.25f)), nrm, Vector3.forward, new Vector2(x, v));
					}
				}
				for (int i = 0; i < n - 1; i++)
				{
					for (int m = 0; m < rows - 1; m++)
					{
						int k = start + i * rows + m;
						Tri(b, b.tris[mat], k, k + 1, k + rows, nn);
						Tri(b, b.tris[mat], k + 1, k + rows + 1, k + rows, nn);
					}
				}
			}
		}

		private static void Tri(Builder b, List<int> t, int i, int j, int k, Vector3 outward)
		{
			bool ok = Vector3.Dot(Vector3.Cross(b.v[j] - b.v[i], b.v[k] - b.v[i]), outward) >= 0f;
			t.Add(i);
			t.Add(ok ? j : k);
			t.Add(ok ? k : j);
		}

		// pointe taillée : losange aplati à facettes franches
		private static void Head(Builder b, float len, bool bolt)
		{
			float[,] prof = new float[6, 3]
			{
				{ -0.012f, 0.004f, 0.0025f },
				{ 0f, 0.0075f, 0.0033f },
				{ 0.006f, 0.0125f, 0.0036f },
				{ 0.016f, 0.0108f, 0.0032f },
				{ 0.03f, 0.0068f, 0.0024f },
				{ 0.045f, 0.0004f, 0.0003f }
			};
			if (bolt)
			{
				// pointe forgée : douille ronde puis quatre pans effilés
				prof = new float[6, 3]
				{
					{ -0.016f, 0.0056f, 0.0052f },
					{ 0f, 0.0062f, 0.0056f },
					{ 0.007f, 0.0068f, 0.006f },
					{ 0.018f, 0.0052f, 0.0046f },
					{ 0.032f, 0.0026f, 0.0023f },
					{ 0.045f, 0.0003f, 0.0003f }
				};
			}
			Vector3[] lo = new Vector3[6];
			Vector3[] hi = new Vector3[6];
			for (int i = 0; i < 5; i++)
			{
				HeadRing(lo, len + prof[i, 0], prof[i, 1], prof[i, 2]);
				HeadRing(hi, len + prof[i + 1, 0], prof[i + 1, 1], prof[i + 1, 2]);
				for (int k = 0; k < 6; k++)
				{
					int k2 = (k + 1) % 6;
					Facet(b, lo[k], lo[k2], hi[k], k);
					Facet(b, lo[k2], hi[k2], hi[k], k);
				}
			}
		}

		private static void HeadRing(Vector3[] o, float z, float w, float t)
		{
			o[0] = new Vector3(w, 0f, z);
			o[1] = new Vector3(w * 0.35f, t, z);
			o[2] = new Vector3(w * -0.3f, t * 0.9f, z);
			o[3] = new Vector3(0f - w, 0f, z);
			o[4] = new Vector3(w * -0.35f, 0f - t, z);
			o[5] = new Vector3(w * 0.3f, t * -0.9f, z);
		}

		private static void Facet(Builder b, Vector3 p, Vector3 q, Vector3 r, int k)
		{
			// à l'échelle du millimètre : sous 0,01 mm², normalized rendrait un vecteur nul
			Vector3 n = Vector3.Cross((q - p) * 1000f, (r - p) * 1000f).normalized;
			Vector3 mid = (p + q + r) / 3f;
			Vector3 outward = new Vector3(mid.x, mid.y, 0f);
			if (Vector3.Dot(n, outward) < 0f)
			{
				n = -n;
			}
			int s = b.v.Count;
			Vector3 t = Vector3.ProjectOnPlane(Vector3.right, n).normalized;
			foreach (Vector3 c in new Vector3[3] { p, q, r })
			{
				b.Add(c, n, t, new Vector2(c.x * 12f + k * 0.13f, c.z * 12f));
			}
			Tri(b, b.tris[4], s, s + 1, s + 2, n);
		}

		private static Material FeatherMat(Color plain, Color bar, float bars, int seed)
		{
			const int w = 1024;
			const int h = 160;
			Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: true) { name = "Plume", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
			t.SetPixels32(FeatherPaint.Pixels(w, h, plain, bar, bars, seed));
			t.Apply(updateMipmaps: true, makeNoLongerReadable: true);
			Material m = Mats.Lit(Color.white, 0.22f);
			Mats.Albedo(m, t);
			Mats.Cutout(m, 0.4f, doubleSided: false);
			return m;
		}

		private static Material cock;
		private static Material hen;

		private static Material[] Materials(string ammo)
		{
			if (mats.TryGetValue(ammo, out Material[] r) && r[0] != null)
			{
				return r;
			}
			if (cock == null)
			{
				cock = FeatherMat(new Color(0.5f, 0.44f, 0.36f), new Color(0.2f, 0.16f, 0.12f), 0.95f, 31);
				hen = FeatherMat(new Color(0.7f, 0.66f, 0.58f), new Color(0.42f, 0.36f, 0.28f), 0.6f, 57);
			}
			Material tip;
			switch (ammo)
			{
			case "fleche_os":
				tip = BowModel.Textured("bh_fleche_os/bh_fleche_os_os", new Color(0.92f, 0.88f, 0.8f), 0.35f, 1f);
				break;
			case "fleche_feu":
			case "carreau":
				tip = BowModel.Textured("bh_fleche_feu/bh_fleche_feu_pointe", Color.white, 0.4f, 1f);
				break;
			default:
				tip = BowModel.Textured("bh_hache_pierre/bh_hache_pierre_pierre", new Color(0.8f, 0.8f, 0.84f), 0.3f, 1f);
				break;
			}
			r = new Material[6]
			{
				BowModel.Textured("bh_fleche_os/bh_fleche_os_bois", new Color(1.2f, 1.1f, 0.95f), 0.25f, 0.5f),
				cock,
				hen,
				BowModel.Textured("bh_fleche_os/bh_fleche_os_lien", new Color(0.86f, 0.8f, 0.72f), 0.12f, 0.6f),
				tip,
				BowModel.Textured("bh_fleche_feu/bh_fleche_feu_chiffon", Color.white, 0.1f, 1f)
			};
			mats[ammo] = r;
			return r;
		}

		// munitions montrées avec ces modèles, dans la main comme sur l'arme
		public static bool Is(string id)
		{
			return id == "carreau" || id == "fleche" || id == "fleche_os" || id == "fleche_feu";
		}

		public static GameObject Create(string ammo, Transform parent = null)
		{
			if (string.IsNullOrEmpty(ammo))
			{
				ammo = "fleche";
			}
			bool fire = ammo == "fleche_feu";
			bool bolt = ammo == "carreau";
			string key = fire ? "feu" : (bolt ? "carreau" : "taillee");
			if (!meshes.TryGetValue(key, out Mesh m) || m == null)
			{
				m = Build(fire, bolt);
				meshes[key] = m;
			}
			GameObject go = new GameObject("Flèche " + ammo);
			if (parent != null)
			{
				go.transform.SetParent(parent, worldPositionStays: false);
			}
			go.AddComponent<MeshFilter>().sharedMesh = m;
			go.AddComponent<MeshRenderer>().sharedMaterials = Materials(ammo);
			return go;
		}
	}
}
