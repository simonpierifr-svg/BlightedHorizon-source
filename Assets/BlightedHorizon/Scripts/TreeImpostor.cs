using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	/// <summary>
	/// Imposteurs d'arbres : au loin, un arbre de plusieurs milliers de triangles est remplacé par deux panneaux croisés
	/// portant son image (couleur + relief), dessinée ici par un petit rastériseur logiciel à partir du maillage lui-même.
	/// Indépendant de la carte graphique et du pipeline : même résultat partout.
	/// </summary>
	public static class TreeImpostor
	{
		/// <summary>Hauteur relative à l'écran sous laquelle l'arbre passe en imposteur (avant biais de LOD).</summary>
		public const float SwitchHeight = 0.1f;

		private const int ViewHeight = 512;

		private struct Src
		{
			public Color32[] px;
			public int w, h;
			public Color tint;
			public float cutoff;
			public Vector4 st;
		}

		private static readonly Dictionary<Texture, Color32[]> texCache = new Dictionary<Texture, Color32[]>();
		private static readonly Dictionary<Texture, Vector2Int> texSize = new Dictionary<Texture, Vector2Int>();

		public static int Made { get; private set; }

		/// <summary>Dossier où écrire les images d'imposteurs pour contrôle (outil de capture), sinon null.</summary>
		public static string Dump;

		/// <summary>Ajoute un niveau imposteur après le dernier niveau de détail si celui-ci reste lourd. Renvoie vrai si ajouté.</summary>
		public static bool Add(GameObject tree, int minTriangles = 400)
		{
			if (tree == null)
			{
				return false;
			}
			LODGroup lg = tree.GetComponent<LODGroup>();
			if (lg == null)
			{
				return false;
			}
			LOD[] lods = lg.GetLODs();
			if (lods.Length == 0)
			{
				return false;
			}
			// on dessine l'imposteur d'après le niveau le plus détaillé, on le compare au dernier
			Renderer[] best = lods[0].renderers;
			if (Triangles(lods[lods.Length - 1].renderers) < minTriangles)
			{
				return false;
			}
			Matrix4x4 toLocal = tree.transform.worldToLocalMatrix;
			var tris = new List<(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Vector2 ua, Vector2 ub, Vector2 uc, int src)>();
			var srcs = new List<Src>();
			Bounds bounds = default;
			bool first = true;
			foreach (Renderer r in best)
			{
				if (r == null || !(r is MeshRenderer) || !r.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null)
				{
					continue;
				}
				Mesh mesh = mf.sharedMesh;
				if (!mesh.isReadable)
				{
					return false;
				}
				Matrix4x4 m = toLocal * r.transform.localToWorldMatrix;
				Matrix4x4 mn = m.inverse.transpose;
				Vector3[] v = mesh.vertices;
				Vector3[] n = mesh.normals;
				Vector2[] uv = mesh.uv;
				if (uv == null || uv.Length != v.Length)
				{
					continue;
				}
				for (int i = 0; i < v.Length; i++)
				{
					v[i] = m.MultiplyPoint3x4(v[i]);
					if (first)
					{
						bounds = new Bounds(v[i], Vector3.zero);
						first = false;
					}
					else
					{
						bounds.Encapsulate(v[i]);
					}
				}
				Material[] mats = r.sharedMaterials;
				for (int s = 0; s < mesh.subMeshCount; s++)
				{
					Material mat = (s < mats.Length) ? mats[s] : null;
					int si = srcs.Count;
					srcs.Add(MakeSrc(mat));
					int[] idx = mesh.GetTriangles(s);
					for (int k = 0; k + 2 < idx.Length; k += 3)
					{
						int i0 = idx[k], i1 = idx[k + 1], i2 = idx[k + 2];
						Vector3 n0 = (n != null && n.Length == v.Length) ? mn.MultiplyVector(n[i0]).normalized : Vector3.up;
						Vector3 n1 = (n != null && n.Length == v.Length) ? mn.MultiplyVector(n[i1]).normalized : Vector3.up;
						Vector3 n2 = (n != null && n.Length == v.Length) ? mn.MultiplyVector(n[i2]).normalized : Vector3.up;
						tris.Add((v[i0], v[i1], v[i2], n0, n1, n2, uv[i0], uv[i1], uv[i2], si));
					}
				}
			}
			if (first || tris.Count == 0 || bounds.size.y < 0.5f)
			{
				return false;
			}
			// deux vues : de face (regard +Z, droite +X) et de côté (regard +X, droite -Z)
			Vector3[] fwd = { Vector3.forward, Vector3.right };
			Vector3[] right = { Vector3.right, Vector3.back };
			float[] rmin = new float[2], rmax = new float[2];
			for (int vi = 0; vi < 2; vi++)
			{
				rmin[vi] = float.MaxValue;
				rmax[vi] = float.MinValue;
				foreach (var t in tris)
				{
					float a = Vector3.Dot(t.a, right[vi]), b = Vector3.Dot(t.b, right[vi]), c = Vector3.Dot(t.c, right[vi]);
					rmin[vi] = Mathf.Min(rmin[vi], Mathf.Min(a, Mathf.Min(b, c)));
					rmax[vi] = Mathf.Max(rmax[vi], Mathf.Max(a, Mathf.Max(b, c)));
				}
			}
			float h = bounds.size.y;
			float[] halfW = { Mathf.Max(0.1f, (rmax[0] - rmin[0]) * 0.5f), Mathf.Max(0.1f, (rmax[1] - rmin[1]) * 0.5f) };
			float[] zmin = new float[2], zmax = new float[2];
			for (int vi = 0; vi < 2; vi++)
			{
				zmin[vi] = float.MaxValue;
				zmax[vi] = float.MinValue;
				foreach (var t in tris)
				{
					float a = Vector3.Dot(t.a, fwd[vi]);
					zmin[vi] = Mathf.Min(zmin[vi], a);
					zmax[vi] = Mathf.Max(zmax[vi], a);
				}
			}
			float widest = Mathf.Max(rmax[0] - rmin[0], rmax[1] - rmin[1]);
			int H = ViewHeight;
			int W = Mathf.Clamp(Mathf.NextPowerOfTwo(Mathf.CeilToInt(H * widest / h)), 64, 512);
			int AW = W * 2;
			var col = new Color32[AW * H];
			var nor = new Color32[AW * H];
			var depth = new float[AW * H];
			for (int i = 0; i < depth.Length; i++)
			{
				depth[i] = float.MaxValue;
				nor[i] = new Color32(128, 128, 255, 255);
			}
			for (int vi = 0; vi < 2; vi++)
			{
				// la même échelle sur les deux axes, centrée : l'image n'est pas déformée
				float cR = (rmin[vi] + rmax[vi]) * 0.5f;
				float half = Mathf.Max(rmax[vi] - rmin[vi], h * W / H) * 0.5f;
				rmin[vi] = cR - half;
				rmax[vi] = cR + half;
				float sx = W / (rmax[vi] - rmin[vi]);
				float sy = H / h;
				int ox = vi * W;
				Vector3 f = fwd[vi], rt = right[vi];
				foreach (var t in tris)
				{
					Vector2 p0 = new Vector2((Vector3.Dot(t.a, rt) - rmin[vi]) * sx, (t.a.y - bounds.min.y) * sy);
					Vector2 p1 = new Vector2((Vector3.Dot(t.b, rt) - rmin[vi]) * sx, (t.b.y - bounds.min.y) * sy);
					Vector2 p2 = new Vector2((Vector3.Dot(t.c, rt) - rmin[vi]) * sx, (t.c.y - bounds.min.y) * sy);
					float z0 = Vector3.Dot(t.a, f), z1 = Vector3.Dot(t.b, f), z2 = Vector3.Dot(t.c, f);
					float area = (p1.x - p0.x) * (p2.y - p0.y) - (p2.x - p0.x) * (p1.y - p0.y);
					if (Mathf.Abs(area) < 1e-6f)
					{
						continue;
					}
					int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.x, Mathf.Min(p1.x, p2.x))));
					int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(p0.x, Mathf.Max(p1.x, p2.x))));
					int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.y, Mathf.Min(p1.y, p2.y))));
					int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y))));
					Src s = srcs[t.src];
					for (int y = y0; y <= y1; y++)
					{
						for (int x = x0; x <= x1; x++)
						{
							float px = x + 0.5f, py = y + 0.5f;
							float w0 = ((p1.x - px) * (p2.y - py) - (p2.x - px) * (p1.y - py)) / area;
							float w1 = ((p2.x - px) * (p0.y - py) - (p0.x - px) * (p2.y - py)) / area;
							float w2 = 1f - w0 - w1;
							if (w0 < 0f || w1 < 0f || w2 < 0f)
							{
								continue;
							}
							float z = w0 * z0 + w1 * z1 + w2 * z2;
							int pi = y * AW + ox + x;
							if (z >= depth[pi])
							{
								continue;
							}
							Vector2 uv = t.ua * w0 + t.ub * w1 + t.uc * w2;
							Color c = Sample(s, uv);
							if (c.a < s.cutoff)
							{
								continue;
							}
							depth[pi] = z;
							// ombre interne du feuillage, absente d'un simple panneau : cœur, fond et bas de l'arbre plus sombres
							float rim = Mathf.Clamp01(Mathf.Abs((px / sx + rmin[vi]) - cR) / halfW[vi]);
							float deep = Mathf.Clamp01((z - zmin[vi]) / Mathf.Max(0.01f, zmax[vi] - zmin[vi]));
							float ao = Mathf.Lerp(0.5f, 1f, Mathf.Pow(rim, 0.8f)) * Mathf.Lerp(1f, 0.65f, deep) * Mathf.Lerp(0.75f, 1f, py / H);
							// la couleur est ici en valeurs sRGB : sans cette conversion l'ombre comptait deux fois et l'arbre lointain virait au noir
							ao = Mathf.Pow(ao, 0.4545f);
							float grey = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
							c = Color.Lerp(new Color(grey, grey, grey), c, 0.8f) * ao;
							col[pi] = new Color(c.r, c.g, c.b, 1f);
							Vector3 nn = (t.na * w0 + t.nb * w1 + t.nc * w2).normalized;
							Vector3 ts = new Vector3(Vector3.Dot(nn, rt), nn.y, -Vector3.Dot(nn, f));
							// normale tournée vers le fond : ramenée vers le spectateur sans inverser haut et bas (sinon le dessus passait à l'ombre)
							ts.z = Mathf.Abs(ts.z);
							// relief adouci, un peu relevé vers le ciel : le volume de l'arbre compte plus que chaque aiguille
							ts = Vector3.Lerp(ts, new Vector3(0f, 0.35f, 0.94f), 0.2f).normalized;
							nor[pi] = new Color32((byte)(ts.x * 127.5f + 127.5f), (byte)(ts.y * 127.5f + 127.5f), (byte)(ts.z * 127.5f + 127.5f), 255);
						}
					}
				}
			}
			Dilate(col, AW, H);
			Texture2D albedo = new Texture2D(AW, H, TextureFormat.RGBA32, mipChain: true, linear: false)
			{
				name = tree.name + " imposteur",
				wrapMode = TextureWrapMode.Clamp,
				anisoLevel = 4
			};
			albedo.SetPixels32(col);
			albedo.Apply(updateMipmaps: true, makeNoLongerReadable: false);
			KeepCoverage(albedo, 0.5f);
			Texture2D normal = new Texture2D(AW, H, TextureFormat.RGBA32, mipChain: true, linear: true)
			{
				name = tree.name + " imposteur relief",
				wrapMode = TextureWrapMode.Clamp
			};
			normal.SetPixels32(nor);
			normal.Apply(updateMipmaps: true, makeNoLongerReadable: false);
			if (!string.IsNullOrEmpty(Dump))
			{
				try
				{
					System.IO.File.WriteAllBytes(System.IO.Path.Combine(Dump, "imposteur_" + tree.name + ".png"), albedo.EncodeToPNG());
				}
				catch (System.Exception)
				{
				}
			}
			albedo.Compress(highQuality: true);
			normal.Compress(highQuality: true);
			albedo.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			normal.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			Material mat2 = Mats.Lit(Color.white, 0.08f);
			mat2.name = tree.name + " imposteur";
			Mats.Albedo(mat2, albedo);
			Mats.Normal(mat2, normal, 1f);
			Mats.Cutout(mat2, 0.5f);
			mat2.SetFloat("_DoubleSidedNormalMode", 1f);
			UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(mat2);
			Mesh quad = Cross(bounds, rmin, rmax);
			quad.name = tree.name + " imposteur";
			GameObject go = new GameObject("Imposteur")
			{
				hideFlags = tree.hideFlags
			};
			go.transform.SetParent(tree.transform, worldPositionStays: false);
			go.AddComponent<MeshFilter>().sharedMesh = quad;
			MeshRenderer mr = go.AddComponent<MeshRenderer>();
			mr.sharedMaterial = mat2;
			mr.shadowCastingMode = ShadowCastingMode.On;
			mr.receiveShadows = true;
			// les niveaux détaillés s'arrêtent au seuil de l'imposteur, qui garde l'ancienne distance d'effacement
			float cull = lods[lods.Length - 1].screenRelativeTransitionHeight;
			var list = new List<LOD>();
			float floor = SwitchHeight;
			for (int i = lods.Length - 1; i >= 0; i--)
			{
				lods[i].screenRelativeTransitionHeight = Mathf.Max(lods[i].screenRelativeTransitionHeight, floor);
				floor = lods[i].screenRelativeTransitionHeight + 0.01f;
			}
			list.AddRange(lods);
			list.Add(new LOD(Mathf.Min(cull, SwitchHeight * 0.5f), new Renderer[] { mr }));
			lg.SetLODs(list.ToArray());
			lg.RecalculateBounds();
			Made++;
			return true;
		}

		private static long Triangles(Renderer[] rs)
		{
			long t = 0;
			foreach (Renderer r in rs)
			{
				if (r != null && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
				{
					for (int i = 0; i < mf.sharedMesh.subMeshCount; i++)
					{
						t += (long)mf.sharedMesh.GetIndexCount(i) / 3;
					}
				}
			}
			return t;
		}

		private static Src MakeSrc(Material m)
		{
			Src s = new Src { tint = Color.white, cutoff = 0f, st = new Vector4(1f, 1f, 0f, 0f) };
			if (m == null)
			{
				return s;
			}
			if (m.HasProperty("_BaseColor"))
			{
				s.tint = m.GetColor("_BaseColor");
			}
			if (m.HasProperty("_AlphaCutoffEnable") && m.GetFloat("_AlphaCutoffEnable") > 0.5f && m.HasProperty("_AlphaCutoff"))
			{
				s.cutoff = Mathf.Max(0.05f, m.GetFloat("_AlphaCutoff"));
			}
			if (m.HasProperty("_BaseColorMap"))
			{
				Texture tex = m.GetTexture("_BaseColorMap");
				s.st = m.GetVector("_BaseColorMap_ST");
				if (tex != null)
				{
					s.px = Readable(tex, out Vector2Int size);
					s.w = size.x;
					s.h = size.y;
				}
			}
			return s;
		}

		// copie lisible (au plus 1024 px) d'une texture importée non lisible
		private static Color32[] Readable(Texture tex, out Vector2Int size)
		{
			if (texCache.TryGetValue(tex, out var px))
			{
				size = texSize[tex];
				return px;
			}
			int w = Mathf.Max(4, tex.width), h = Mathf.Max(4, tex.height);
			while (w > 1024 || h > 1024)
			{
				w /= 2;
				h /= 2;
			}
			RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
			Graphics.Blit(tex, rt);
			RenderTexture prev = RenderTexture.active;
			RenderTexture.active = rt;
			Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false, linear: false);
			t.ReadPixels(new Rect(0f, 0f, w, h), 0, 0);
			t.Apply(updateMipmaps: false);
			RenderTexture.active = prev;
			RenderTexture.ReleaseTemporary(rt);
			px = t.GetPixels32();
			Object.Destroy(t);
			size = new Vector2Int(w, h);
			texCache[tex] = px;
			texSize[tex] = size;
			return px;
		}

		private static Color Sample(Src s, Vector2 uv)
		{
			if (s.px == null)
			{
				return s.tint;
			}
			float u = uv.x * s.st.x + s.st.z, v = uv.y * s.st.y + s.st.w;
			u -= Mathf.Floor(u);
			v -= Mathf.Floor(v);
			int x = Mathf.Min(s.w - 1, (int)(u * s.w));
			int y = Mathf.Min(s.h - 1, (int)(v * s.h));
			Color32 c = s.px[y * s.w + x];
			return new Color(c.r / 255f * s.tint.r, c.g / 255f * s.tint.g, c.b / 255f * s.tint.b, c.a / 255f * s.tint.a);
		}

		// étend la couleur des bords sous les pixels transparents (pas de liseré sombre une fois filtré)
		private static void Dilate(Color32[] c, int w, int h)
		{
			var next = new Color32[c.Length];
			for (int pass = 0; pass < 6; pass++)
			{
				System.Array.Copy(c, next, c.Length);
				bool any = false;
				for (int y = 0; y < h; y++)
				{
					for (int x = 0; x < w; x++)
					{
						int i = y * w + x;
						if (c[i].a != 0)
						{
							continue;
						}
						int r = 0, g = 0, b = 0, n = 0;
						for (int dy = -1; dy <= 1; dy++)
						{
							for (int dx = -1; dx <= 1; dx++)
							{
								int xx = x + dx, yy = y + dy;
								if (xx < 0 || yy < 0 || xx >= w || yy >= h)
								{
									continue;
								}
								Color32 q = c[yy * w + xx];
								if (q.a != 0 || (q.r | q.g | q.b) != 0)
								{
									r += q.r;
									g += q.g;
									b += q.b;
									n++;
								}
							}
						}
						if (n > 0 && (c[i].r | c[i].g | c[i].b) == 0)
						{
							next[i] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 0);
							any = true;
						}
					}
				}
				System.Array.Copy(next, c, c.Length);
				if (!any)
				{
					break;
				}
			}
		}

		// garde la même surface couverte à chaque niveau de mip (sinon l'arbre lointain s'effiloche puis disparaît)
		private static void KeepCoverage(Texture2D t, float cutoff)
		{
			float target = Coverage(t.GetPixels32(0), 1f, cutoff);
			for (int m = 1; m < t.mipmapCount; m++)
			{
				Color32[] p = t.GetPixels32(m);
				float lo = 0.5f, hi = 8f;
				for (int it = 0; it < 12; it++)
				{
					float mid = (lo + hi) * 0.5f;
					if (Coverage(p, mid, cutoff) < target)
					{
						lo = mid;
					}
					else
					{
						hi = mid;
					}
				}
				float k = (lo + hi) * 0.5f;
				for (int i = 0; i < p.Length; i++)
				{
					p[i].a = (byte)Mathf.Min(255f, p[i].a * k);
				}
				t.SetPixels32(p, m);
			}
			t.Apply(updateMipmaps: false, makeNoLongerReadable: false);
		}

		private static float Coverage(Color32[] p, float k, float cutoff)
		{
			int n = 0;
			byte c = (byte)(cutoff * 255f);
			for (int i = 0; i < p.Length; i++)
			{
				if (p[i].a * k >= c)
				{
					n++;
				}
			}
			return (float)n / p.Length;
		}

		private static Mesh Cross(Bounds b, float[] rmin, float[] rmax)
		{
			float y0 = b.min.y, y1 = b.max.y;
			Vector3 c = b.center;
			var v = new Vector3[8];
			var uv = new Vector2[8];
			var n = new Vector3[8];
			var t = new Vector4[8];
			// face : plan z = centre, axe droit +X, regard +Z → normale -Z
			v[0] = new Vector3(rmin[0], y0, c.z); v[1] = new Vector3(rmax[0], y0, c.z); v[2] = new Vector3(rmax[0], y1, c.z); v[3] = new Vector3(rmin[0], y1, c.z);
			uv[0] = new Vector2(0f, 0f); uv[1] = new Vector2(0.5f, 0f); uv[2] = new Vector2(0.5f, 1f); uv[3] = new Vector2(0f, 1f);
			// côté : plan x = centre, axe droit -Z, regard +X → normale -X
			v[4] = new Vector3(c.x, y0, -rmin[1]); v[5] = new Vector3(c.x, y0, -rmax[1]); v[6] = new Vector3(c.x, y1, -rmax[1]); v[7] = new Vector3(c.x, y1, -rmin[1]);
			uv[4] = new Vector2(0.5f, 0f); uv[5] = new Vector2(1f, 0f); uv[6] = new Vector2(1f, 1f); uv[7] = new Vector2(0.5f, 1f);
			for (int i = 0; i < 4; i++)
			{
				n[i] = Vector3.back;
				t[i] = new Vector4(1f, 0f, 0f, -1f);
				n[i + 4] = Vector3.left;
				t[i + 4] = new Vector4(0f, 0f, -1f, -1f);
			}
			// signe -1 : la bitangente (cross(normale, tangente) * signe) pointe vers le haut, comme la coordonnée v
			Mesh m = new Mesh();
			m.vertices = v;
			m.uv = uv;
			m.normals = n;
			m.tangents = t;
			// sens tel que la face avant regarde le spectateur (normale vers lui)
			m.triangles = new int[12] { 0, 2, 1, 0, 3, 2, 4, 6, 5, 4, 7, 6 };
			m.RecalculateBounds();
			m.UploadMeshData(markNoLongerReadable: true);
			return m;
		}
	}
}
