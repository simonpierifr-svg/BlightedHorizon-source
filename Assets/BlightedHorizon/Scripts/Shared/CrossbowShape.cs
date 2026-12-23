using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	// Forme de l'arbalète artisanale (fût en bois, lames de ressort de voiture, corde, poignée pistolet).
	// Géométrie pure : aucune dépendance au moteur de rendu, vérifiable hors du jeu et testée.
	// Repère : +Z vers la cible, +Y vers le haut, y = 0 sur le dessus du rail où glisse le carreau.
	public class CrossbowShape
	{
		public const int Wood = 0;
		public const int Leather = 1;
		public const int Twine = 2;
		public const int Steel = 3;
		public const int Rust = 4;
		public const int Cord = 5;
		public const int Serving = 6;
		public const int Materials = 7;

		// l'arc d'acier reprend la courbe de l'arc en bois, en plus petit
		public const float Scale = 0.6f;
		public const float ProdZ = 0.322f;
		public const float ProdY = -0.019f;
		// les branches remontent vers l'arrière : la corde arrive à hauteur du rail
		private const float Rise = 0.2f;
		// corde armée, retenue par la noix
		public const float NutZ = 0.034f;
		public const float StringY = 0.0045f;

		// centre du poing droit et axe de la poignée ; paume gauche sous le fût
		public static readonly Vector3 Grip = new Vector3(0f, -0.088f, -0.104f);
		public static readonly Vector3 GripAxis = new Vector3(0f, 0.934f, 0.357f);
		public static readonly Vector3 Fore = new Vector3(0f, -0.022f, 0.09f);

		public readonly List<Vector3> v = new List<Vector3>();
		public readonly List<Vector3> n = new List<Vector3>();
		public readonly List<Vector4> t = new List<Vector4>();
		public readonly List<Vector2> uv = new List<Vector2>();
		public readonly List<int>[] tris = new List<int>[Materials];

		private readonly BowCurve curve = new BowCurve();

		// recul de la corde entre le repos et la noix
		public float Stroke { get; private set; }

		// milieu de la corde pour le dernier appel à Bow
		public Vector3 Nock { get; private set; }

		public CrossbowShape()
		{
			for (int i = 0; i < Materials; i++)
			{
				tris[i] = new List<int>();
			}
			curve.Solve(0f);
			Stroke = ProdZ - curve.Brace * Scale - NutZ;
		}

		public void Clear()
		{
			v.Clear();
			n.Clear();
			t.Clear();
			uv.Clear();
			for (int i = 0; i < Materials; i++)
			{
				tris[i].Clear();
			}
		}

		// ---------------------------------------------------------------- outils

		private static float Smooth(float a, float b, float x)
		{
			float k = Mathf.Clamp01((x - a) / (b - a));
			return k * k * (3f - 2f * k);
		}

		// normalisation sans seuil : Vector3.normalized rend zéro sous 0,01 mm, taille courante ici
		private static Vector3 Unit(Vector3 a)
		{
			float m = a.magnitude;
			return (m > 1e-12f) ? (a / m) : Vector3.zero;
		}

		private void Add(Vector3 p, Vector3 nn, Vector3 tt, Vector2 u)
		{
			v.Add(p);
			n.Add(nn);
			t.Add(new Vector4(tt.x, tt.y, tt.z, 1f));
			uv.Add(u);
		}

		private void Face(int mat, int i, int j, int k)
		{
			bool ok = Vector3.Dot(Vector3.Cross(v[j] - v[i], v[k] - v[i]), n[i] + n[j] + n[k]) >= 0f;
			tris[mat].Add(i);
			tris[mat].Add(ok ? j : k);
			tris[mat].Add(ok ? k : j);
		}

		// grille d'anneaux fermés : normales lissées, déduites de la surface
		private void Skin(int mat, Vector3[] p, int rings, int seg, float uvU, float uvV)
		{
			int s0 = v.Count;
			int s = seg + 1;
			float run = 0f;
			for (int i = 0; i < rings; i++)
			{
				Vector3 mid = Vector3.zero;
				for (int j = 0; j < seg; j++)
				{
					mid += p[i * s + j] / seg;
				}
				if (i > 0)
				{
					run += (p[i * s] - p[(i - 1) * s]).magnitude;
				}
				for (int j = 0; j <= seg; j++)
				{
					Vector3 along = p[Mathf.Min(i + 1, rings - 1) * s + j] - p[Mathf.Max(i - 1, 0) * s + j];
					Vector3 around = p[i * s + (j + 1) % seg] - p[i * s + (j + seg - 1) % seg];
					Vector3 radial = p[i * s + j] - mid;
					Vector3 nn = Unit(Vector3.Cross(Unit(around), Unit(along)));
					if (nn == Vector3.zero)
					{
						nn = Unit(radial);
					}
					if (Vector3.Dot(nn, radial) < 0f)
					{
						nn = -nn;
					}
					if (nn == Vector3.zero)
					{
						nn = Vector3.up;
					}
					Add(p[i * s + j], nn, Unit(around), new Vector2((float)j / seg * uvU, run * uvV));
					// sens du relief : la texture monte le long de la pièce
					if (Vector3.Dot(Vector3.Cross(nn, around), along) < 0f)
					{
						Vector4 tg = t[t.Count - 1];
						tg.w = -1f;
						t[t.Count - 1] = tg;
					}
				}
			}
			for (int i = 0; i < rings - 1; i++)
			{
				for (int j = 0; j < seg; j++)
				{
					int a = s0 + i * s + j;
					Face(mat, a, a + 1, a + s);
					Face(mat, a + 1, a + s + 1, a + s);
				}
			}
		}

		// section en rectangle arrondi (superellipse) ; k = 0..1 autour de la section
		private static Vector2 Round(float k, float w, float h, float expo)
		{
			float f = Mathf.PI * 2f * k;
			float c = Mathf.Cos(f);
			float s = Mathf.Sin(f);
			float r = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), expo) + Mathf.Pow(Mathf.Abs(s), expo), -1f / expo);
			return new Vector2(c * r * w, s * r * h);
		}

		// tige ronde ou aplatie le long d'un chemin
		private void Rod(int mat, Vector3[] path, float rx, float ry, int seg, Vector3 side, float uvV = 8f)
		{
			int s = seg + 1;
			Vector3[] p = new Vector3[path.Length * s];
			for (int i = 0; i < path.Length; i++)
			{
				Vector3 d = Unit(path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]);
				Vector3 b = Unit(Vector3.Cross(side, d));
				Vector3 a = Vector3.Cross(d, b).normalized;
				float cap = (i == 0 || i == path.Length - 1) ? 0.15f : 1f;
				for (int j = 0; j <= seg; j++)
				{
					float f = Mathf.PI * 2f * (j % seg) / seg;
					p[i * s + j] = path[i] + (a * Mathf.Cos(f) * rx + b * Mathf.Sin(f) * ry) * cap;
				}
			}
			Skin(mat, p, path.Length, seg, 0.4f, uvV);
		}

		// pavé à arêtes abattues : reflets sur les bords du métal
		private void Box(int mat, Vector3 c, Vector3 half, Vector3 x, Vector3 y, float bevel = 0.0012f)
		{
			Vector3 z = Vector3.Cross(x, y);
			Vector3[] ax = new Vector3[3] { x, y, z };
			for (int a = 0; a < 3; a++)
			{
				int b = (a + 1) % 3;
				int d = (a + 2) % 3;
				for (int sg = -1; sg <= 1; sg += 2)
				{
					Vector3 nn = ax[a] * sg;
					Quad(mat, c + nn * half[a], ax[b] * (half[b] - bevel), ax[d] * (half[d] - bevel), nn);
				}
				// arêtes parallèles à l'axe a
				for (int s1 = -1; s1 <= 1; s1 += 2)
				{
					for (int s2 = -1; s2 <= 1; s2 += 2)
					{
						Vector3 nn = (ax[b] * s1 + ax[d] * s2).normalized;
						Vector3 m = c + ax[b] * (s1 * (half[b] - bevel * 0.5f)) + ax[d] * (s2 * (half[d] - bevel * 0.5f));
						Quad(mat, m, ax[a] * (half[a] - bevel), (ax[b] * s1 - ax[d] * s2) * (bevel * 0.5f), nn);
					}
				}
			}
		}

		private void Quad(int mat, Vector3 c, Vector3 a, Vector3 b, Vector3 nn)
		{
			int s = v.Count;
			Vector3 tt = Unit(a);
			Add(c - a - b, nn, tt, Planar(c - a - b, nn));
			Add(c + a - b, nn, tt, Planar(c + a - b, nn));
			Add(c + a + b, nn, tt, Planar(c + a + b, nn));
			Add(c - a + b, nn, tt, Planar(c - a + b, nn));
			Face(mat, s, s + 1, s + 2);
			Face(mat, s, s + 2, s + 3);
		}

		private static Vector2 Planar(Vector3 p, Vector3 nn)
		{
			float x = Mathf.Abs(nn.x);
			float y = Mathf.Abs(nn.y);
			float z = Mathf.Abs(nn.z);
			Vector2 u = (x >= y && x >= z) ? new Vector2(p.z, p.y) : ((y >= z) ? new Vector2(p.z, p.x) : new Vector2(p.x, p.y));
			return u * 9f;
		}

		// boulon : tête à six pans, l'axe sort de la surface
		private void Bolt(Vector3 c, Vector3 axis, float r, float h)
		{
			Vector3 a = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.8f ? Vector3.right : Vector3.up).normalized;
			Vector3 b = Vector3.Cross(axis, a);
			int top = v.Count;
			for (int k = 0; k < 6; k++)
			{
				float f = Mathf.PI / 3f * k;
				Add(c + axis * h + (a * Mathf.Cos(f) + b * Mathf.Sin(f)) * r * 0.88f, axis, a, new Vector2(0.5f + 0.06f * Mathf.Cos(f), 0.5f + 0.06f * Mathf.Sin(f)));
			}
			for (int k = 1; k < 5; k++)
			{
				Face(Steel, top, top + k, top + k + 1);
			}
			for (int k = 0; k < 6; k++)
			{
				float f0 = Mathf.PI / 3f * k;
				float f1 = Mathf.PI / 3f * (k + 1);
				Vector3 d0 = a * Mathf.Cos(f0) + b * Mathf.Sin(f0);
				Vector3 d1 = a * Mathf.Cos(f1) + b * Mathf.Sin(f1);
				Vector3 nn = (d0 + d1).normalized;
				int s = v.Count;
				Add(c + d0 * r, nn, axis, new Vector2(k * 0.1f, 0f));
				Add(c + d1 * r, nn, axis, new Vector2(k * 0.1f + 0.1f, 0f));
				Add(c + d1 * r * 0.88f + axis * h, nn, axis, new Vector2(k * 0.1f + 0.1f, 0.05f));
				Add(c + d0 * r * 0.88f + axis * h, nn, axis, new Vector2(k * 0.1f, 0.05f));
				Face(Steel, s, s + 1, s + 2);
				Face(Steel, s, s + 2, s + 3);
			}
		}

		// ---------------------------------------------------------------- fût

		// profil du fût : z, dessus, dessous, demi-largeur
		private static readonly float[,] Stock = new float[13, 4]
		{
			{ -0.342f, -0.011f, -0.119f, 0.0185f },
			{ -0.300f, -0.007f, -0.113f, 0.0205f },
			{ -0.245f, -0.007f, -0.098f, 0.0200f },
			{ -0.190f, -0.010f, -0.078f, 0.0185f },
			{ -0.145f, -0.015f, -0.058f, 0.0172f },
			{ -0.105f, -0.012f, -0.049f, 0.0172f },
			{ -0.060f, -0.003f, -0.046f, 0.0192f },
			{ 0.000f, -0.003f, -0.047f, 0.0208f },
			{ 0.070f, -0.003f, -0.044f, 0.0205f },
			{ 0.140f, -0.003f, -0.039f, 0.0190f },
			{ 0.230f, -0.003f, -0.036f, 0.0182f },
			{ 0.310f, -0.003f, -0.036f, 0.0182f },
			{ 0.345f, -0.004f, -0.034f, 0.0175f }
		};

		// profil interpolé en douceur (Catmull-Rom non uniforme simplifié)
		public static void StockAt(float z, out float top, out float bottom, out float half)
		{
			int last = Stock.GetLength(0) - 1;
			int i = 0;
			while (i < last - 1 && z > Stock[i + 1, 0])
			{
				i++;
			}
			float k = Mathf.Clamp01((z - Stock[i, 0]) / (Stock[i + 1, 0] - Stock[i, 0]));
			top = Herm(i, last, k, 1);
			bottom = Herm(i, last, k, 2);
			half = Herm(i, last, k, 3);
		}

		private static float Herm(int i, int last, float k, int c)
		{
			float h = Stock[i + 1, 0] - Stock[i, 0];
			float m0 = Slope(i, last, c) * h;
			float m1 = Slope(i + 1, last, c) * h;
			float k2 = k * k;
			float k3 = k2 * k;
			return (2f * k3 - 3f * k2 + 1f) * Stock[i, c] + (k3 - 2f * k2 + k) * m0 + (3f * k2 - 2f * k3) * Stock[i + 1, c] + (k3 - k2) * m1;
		}

		private static float Slope(int i, int last, int c)
		{
			int a = Mathf.Max(0, i - 1);
			int b = Mathf.Min(last, i + 1);
			return (Stock[b, c] - Stock[a, c]) / (Stock[b, 0] - Stock[a, 0]);
		}

		// enveloppe du fût entre deux abscisses, épaissie de extra(z, k)
		private void StockSkin(int mat, float z0, float z1, int rings, int seg, float expo, Func<float, float, float> extra, bool caps, float uvU, float uvV)
		{
			int s = seg + 1;
			int c = caps ? 2 : 0;
			Vector3[] p = new Vector3[(rings + c * 2) * s];
			for (int i = 0; i < rings + c * 2; i++)
			{
				int q = Mathf.Clamp(i - c, 0, rings - 1);
				float z = Mathf.Lerp(z0, z1, q / (rings - 1f));
				StockAt(z, out float top, out float bottom, out float half);
				float shrink = 1f;
				if (caps && (i == 0 || i == rings + 3))
				{
					shrink = 0.02f;
				}
				else if (caps && (i == 1 || i == rings + 2))
				{
					shrink = 0.9f;
				}
				float zz = z;
				if (caps && i < 2)
				{
					zz = z0 - 0.004f;
				}
				else if (caps && i > rings + 1)
				{
					zz = z1 + 0.003f;
				}
				for (int j = 0; j <= seg; j++)
				{
					float k = (j % seg + 0.5f) / seg;
					Vector2 o = Round(k, half, (top - bottom) * 0.5f, expo);
					float g = 1f + extra(z, k) / Mathf.Max(0.001f, o.magnitude);
					p[i * s + j] = new Vector3(o.x * g * shrink, (top + bottom) * 0.5f + o.y * g * shrink, zz);
				}
			}
			Skin(mat, p, rings + c * 2, seg, uvU, uvV);
		}

		private void Wrap(float z0, float len)
		{
			const float turn = 0.0022f;
			int rings = Mathf.RoundToInt(len / turn) * 4 + 1;
			StockSkin(Twine, z0, z0 + len, rings, 20, 3.4f, (float z, float k) => 0.0006f + 0.0012f * Mathf.Abs(Mathf.Sin(Mathf.PI * ((z - z0) / turn + k))), caps: false, 3f, 60f);
		}

		public void BuildBody()
		{
			Clear();
			// bois taillé à la main : léger relief irrégulier
			StockSkin(Wood, -0.342f, 0.345f, 70, 24, 3.6f, (float z, float k) => 0.0004f * Mathf.Sin(z * 71f + k * 9f) + 0.0003f * Mathf.Sin(z * 163f - k * 21f), caps: true, 1f, 2.4f);
			// talon de crosse en cuir, lié à la ficelle ; manchon de cuir sous la main gauche
			StockSkin(Leather, -0.343f, -0.296f, 9, 24, 3.4f, (float z, float k) => 0.0018f, caps: true, 1f, 7f);
			Wrap(-0.297f, 0.011f);
			StockSkin(Leather, 0.07f, 0.168f, 64, 22, 3.2f, (float z, float k) => 0.0011f + 0.0011f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * ((z - 0.07f) / 0.0165f + k))), 0.6f), caps: false, 1f, 7f);
			Wrap(0.0625f, 0.009f);
			Wrap(0.167f, 0.009f);
			PistolGrip();
			// rail : deux bandes d'acier, le carreau glisse entre les deux
			for (int s = -1; s <= 1; s += 2)
			{
				Box(Steel, new Vector3(s * 0.0072f, -0.0008f, 0.193f), new Vector3(0.0026f, 0.0028f, 0.151f), Vector3.right, Vector3.up, 0.0007f);
				// platine de détente, boulonnée sur chaque flanc
				Box(Rust, new Vector3(s * 0.0211f, -0.0245f, 0.012f), new Vector3(0.0014f, 0.0125f, 0.047f), Vector3.right, Vector3.up, 0.0009f);
				Bolt(new Vector3(s * 0.0222f, -0.0245f, -0.024f), Vector3.right * s, 0.0044f, 0.0032f);
				Bolt(new Vector3(s * 0.0222f, -0.0195f, 0.034f), Vector3.right * s, 0.0054f, 0.0036f);
				Bolt(new Vector3(s * 0.0222f, -0.0285f, 0.05f), Vector3.right * s, 0.0044f, 0.0032f);
				// étrier de fixation de l'arc : joues et boulons
				Box(Rust, new Vector3(s * 0.0202f, ProdY, ProdZ - 0.006f), new Vector3(0.0021f, 0.0175f, 0.021f), Vector3.right, Vector3.up, 0.001f);
				Bolt(new Vector3(s * 0.0222f, ProdY + 0.0105f, ProdZ - 0.018f), Vector3.right * s, 0.0036f, 0.003f);
				Bolt(new Vector3(s * 0.0222f, ProdY - 0.0105f, ProdZ - 0.018f), Vector3.right * s, 0.0036f, 0.003f);
			}
			Wrap(0.268f, 0.018f);
			// noix : le cylindre qui retient la corde
			Rod(Steel, Line(new Vector3(-0.0095f, -0.0035f, NutZ - 0.0105f), new Vector3(0.0095f, -0.0035f, NutZ - 0.0105f), 5), 0.0095f, 0.0095f, 16, Vector3.up);
			Box(Steel, new Vector3(0f, 0.0052f, NutZ - 0.009f), new Vector3(0.0032f, 0.0042f, 0.005f), Vector3.right, new Vector3(0f, 0.96f, -0.28f).normalized, 0.0008f);
			// détente et pontet
			Rod(Steel, Arc(new Vector3(0f, -0.04f, -0.043f), new Vector3(0f, -0.06f, -0.036f), new Vector3(0f, -0.079f, -0.046f), 9), 0.0036f, 0.0017f, 10, Vector3.right);
			Rod(Rust, Arc(new Vector3(0f, -0.043f, 0f), new Vector3(0f, -0.108f, -0.004f), new Vector3(0f, -0.089f, -0.088f), 19), 0.0055f, 0.0013f, 10, Vector3.right);
			// étrier de pied : sert à caler l'arbalète au sol pour l'armer
			Vector3[] st = new Vector3[31];
			for (int i = 0; i < st.Length; i++)
			{
				float f = Mathf.PI * (i / (st.Length - 1f));
				float c = Mathf.Cos(f);
				float sn = Mathf.Sin(f);
				float k = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 3.2f) + Mathf.Pow(Mathf.Abs(sn), 3.2f), -1f / 3.2f);
				float open = 0.0195f + 0.0155f * Smooth(0f, 0.3f, sn * k);
				st[i] = new Vector3(c * k * open, ProdY - 0.004f, 0.326f + sn * k * 0.098f);
			}
			Rod(Rust, st, 0.0036f, 0.0036f, 10, Vector3.up);
			// hausse à cran et arceau de guidon : le carreau passe dessous
			Box(Steel, new Vector3(0f, -0.0035f, -0.07f), new Vector3(0.0105f, 0.0022f, 0.0085f), Vector3.right, Vector3.up, 0.0008f);
			for (int s = -1; s <= 1; s += 2)
			{
				Box(Steel, new Vector3(s * 0.0083f, 0.013f, -0.066f), new Vector3(0.0019f, 0.0165f, 0.0012f), Vector3.right, Vector3.up, 0.0005f);
			}
			Box(Steel, new Vector3(0f, 0.003f, -0.066f), new Vector3(0.008f, 0.005f, 0.0012f), Vector3.right, Vector3.up, 0.0005f);
			Vector3[] hoop = new Vector3[17];
			for (int i = 0; i < hoop.Length; i++)
			{
				float f = Mathf.PI * i / (hoop.Length - 1f);
				hoop[i] = new Vector3(Mathf.Cos(f) * 0.0165f, -0.008f + Mathf.Sin(f) * 0.0285f, 0.292f);
			}
			Rod(Steel, hoop, 0.0014f, 0.0014f, 8, Vector3.forward);
			Rod(Steel, Line(new Vector3(0f, 0.019f, 0.292f), new Vector3(0f, 0.0275f, 0.292f), 4), 0.0016f, 0.0016f, 8, Vector3.right);
		}

		private void PistolGrip()
		{
			// noyau en bois puis cuir enroulé ; section allongée vers l'avant, évasée en bas
			Vector3 a = new Vector3(0f, -0.034f, -0.0835f);
			Vector3 up = GripAxis;
			Vector3 fwd = new Vector3(0f, 0f - up.z, up.y);
			Loft(Wood, a, up, fwd, 0f, 0.118f, 26, (float s, float k) => 0f, caps: true, 2.4f);
			Loft(Leather, a, up, fwd, 0.02f, 0.1f, 58, (float s, float k) => 0.001f + 0.0011f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * (s / 0.0135f + k))), 0.6f), caps: false, 8f);
			Loft(Twine, a, up, fwd, 0.099f, 0.107f, 17, (float s, float k) => 0.0008f + 0.0011f * Mathf.Abs(Mathf.Sin(Mathf.PI * (s / 0.0022f + k))), caps: false, 60f);
		}

		private void Loft(int mat, Vector3 a, Vector3 up, Vector3 fwd, float s0, float s1, int rings, Func<float, float, float> extra, bool caps, float uvV)
		{
			const int seg = 20;
			Vector3[] p = new Vector3[rings * (seg + 1)];
			for (int i = 0; i < rings; i++)
			{
				float s = Mathf.Lerp(s0, s1, i / (rings - 1f));
				float w = 0.0142f + 0.0016f * Smooth(0.085f, 0.118f, s) + 0.001f * Mathf.Sin(s * 40f);
				float d = 0.0205f - 0.0025f * Smooth(0.01f, 0.05f, s) + 0.003f * Smooth(0.08f, 0.118f, s);
				float shrink = caps ? Mathf.Sqrt(1f - Mathf.Pow(Mathf.Clamp01((s - 0.108f) / 0.0102f), 2f)) : 1f;
				for (int j = 0; j <= seg; j++)
				{
					float k = (j % seg) / (float)seg;
					Vector2 o = Round(k, w, d, 2.5f);
					float g = (1f + extra(s, k) / o.magnitude) * Mathf.Max(0.02f, shrink);
					p[i * (seg + 1) + j] = a - up * s + Vector3.right * (o.x * g) + fwd * (o.y * g);
				}
			}
			Skin(mat, p, rings, seg, 1f, uvV);
		}

		private static Vector3[] Line(Vector3 a, Vector3 b, int count)
		{
			Vector3[] p = new Vector3[count];
			for (int i = 0; i < count; i++)
			{
				p[i] = Vector3.LerpUnclamped(a, b, i / (count - 1f));
			}
			return p;
		}

		// courbe à trois points (Bézier)
		private static Vector3[] Arc(Vector3 a, Vector3 b, Vector3 c, int count)
		{
			Vector3[] p = new Vector3[count];
			for (int i = 0; i < count; i++)
			{
				float k = i / (count - 1f);
				p[i] = Vector3.LerpUnclamped(Vector3.LerpUnclamped(a, b, k), Vector3.LerpUnclamped(b, c, k), k);
			}
			return p;
		}

		// ---------------------------------------------------------------- arc d'acier et corde

		// armed : 0 corde au repos, 1 corde retenue par la noix ; vib : vibration après le tir
		public void BuildBow(float armed, float vib)
		{
			Clear();
			float draw = Stroke * Mathf.Clamp01(armed) / Scale;
			curve.Curve(curve.Solve(draw));
			Leaf(0f, 1f, 0.0046f, 0.0155f, 0.0095f, 40);
			Leaf(0.0049f, 0.62f, 0.0044f, 0.0155f, 0.0128f, 26);
			Leaf(0.0096f, 0.36f, 0.0044f, 0.0155f, 0.0142f, 18);
			// colliers qui serrent les lames, attaches de la corde
			for (int s = -1; s <= 1; s += 2)
			{
				Clamp(s * 0.13f, 0.007f, Rust, 0.0165f, -0.0035f, 0.0145f);
				Clamp(s * 0.21f, 0.006f, Rust, 0.0152f, -0.0035f, 0.0095f);
				Clamp(s * (BowCurve.NockArc - 0.006f), 0.012f, Twine, 0.0108f, -0.0038f, 0.0042f);
			}
			Vector3 tip = ProdPoint(BowCurve.NockArc, -0.002f, 0f);
			Vector3 nock = new Vector3(0f, StringY, Mathf.Lerp(ProdZ - curve.Brace * Scale, NutZ, Mathf.Clamp01(armed)) + vib);
			Nock = nock;
			Vector3 l = new Vector3(0f - tip.x, tip.y, tip.z);
			Vector3[] path = new Vector3[25];
			for (int i = 0; i < path.Length; i++)
			{
				float k = i / (path.Length - 1f);
				path[i] = (k < 0.5f) ? Vector3.LerpUnclamped(l, nock, k * 2f) : Vector3.LerpUnclamped(nock, tip, k * 2f - 1f);
				path[i].z += vib * (Mathf.Sin(Mathf.PI * k) - (1f - Mathf.Abs(2f * k - 1f)));
			}
			Rod(Cord, path, 0.0019f, 0.0019f, 8, Vector3.up, 40f);
			Vector3[] serve = new Vector3[9];
			for (int i = 0; i < serve.Length; i++)
			{
				float x = Mathf.Lerp(-0.04f, 0.04f, i / (serve.Length - 1f));
				serve[i] = Vector3.LerpUnclamped(nock, (x < 0f) ? l : tip, Mathf.Abs(x) / tip.x);
			}
			Rod(Serving, serve, 0.0025f, 0.0025f, 8, Vector3.up, 40f);
		}

		// point de la lame : arc le long de la branche (repère de l'arc), n épaisseur (vers la cible), h hauteur
		private Vector3 ProdPoint(float arc, float nn, float h)
		{
			curve.At(arc, out float y, out float z, out float ang);
			float sg = (arc < 0f) ? -1f : 1f;
			float x = y * Scale * sg + nn * Mathf.Sin(ang) * sg;
			float zz = z * Scale + nn * Mathf.Cos(ang);
			return new Vector3(x, ProdY + h - z * Scale * Rise, ProdZ + zz);
		}

		private void Leaf(float front, float reach, float thick, float h0, float h1, int half)
		{
			float e = (BowCurve.Riser + BowCurve.Limb) * reach;
			const int seg = 12;
			int rings = half * 2 + 1;
			Vector3[] p = new Vector3[rings * (seg + 1)];
			for (int i = 0; i < rings; i++)
			{
				float k = (i - half) / (float)half;
				float arc = e * k;
				float u = Mathf.Abs(k);
				float h = Mathf.Lerp(h0, h1, u * u);
				float end = (i == 0 || i == rings - 1) ? 0.1f : ((i == 1 || i == rings - 2) ? 0.93f : 1f);
				for (int j = 0; j <= seg; j++)
				{
					Vector2 o = Round((j % seg + 0.5f) / seg, thick * 0.5f, h, 7f);
					p[i * (seg + 1) + j] = ProdPoint((i == 0 || i == rings - 1) ? arc * 0.998f : arc, front + o.x * end, o.y * end);
				}
			}
			Skin((front > 0.001f) ? Rust : Steel, p, rings, seg, 0.35f, 3f);
		}

		// collier autour des lames : arc = position dans le repère de l'arc
		private void Clamp(float arc, float len, int mat, float h, float back, float front)
		{
			const int seg = 16;
			bool twine = mat == Twine;
			int rings = twine ? 25 : 5;
			Vector3[] p = new Vector3[rings * (seg + 1)];
			for (int i = 0; i < rings; i++)
			{
				float k = i / (rings - 1f);
				float a = arc + (k - 0.5f) * len / Scale;
				float grow = twine ? (0.0012f * Mathf.Abs(Mathf.Sin(Mathf.PI * k * 6f))) : ((i == 0 || i == rings - 1) ? -0.0012f : 0f);
				for (int j = 0; j <= seg; j++)
				{
					Vector2 o = Round((j % seg + 0.5f) / seg, (front - back) * 0.5f + grow, h + grow, 5f);
					p[i * (seg + 1) + j] = ProdPoint(a, (front + back) * 0.5f + o.x, o.y);
				}
			}
			Skin(mat, p, rings, seg, twine ? 3f : 0.4f, twine ? 60f : 8f);
		}
	}
}
