using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	public class MeshBuilder
	{
		public readonly List<Vector3> V = new List<Vector3>();

		public readonly List<Vector3> N = new List<Vector3>();

		public readonly List<Vector2> UV = new List<Vector2>();

		public readonly List<List<int>> Sub = new List<List<int>>();

		public MeshBuilder(int subMeshes)
		{
			for (int i = 0; i < subMeshes; i++)
			{
				Sub.Add(new List<int>());
			}
		}

		private int Add(Vector3 p, Vector3 n, Vector2 uv)
		{
			V.Add(p);
			N.Add(n);
			UV.Add(uv);
			return V.Count - 1;
		}

		private void Tri(int sub, int a, int b, int c, Vector3 facing)
		{
			if (Vector3.Dot(Vector3.Cross(V[b] - V[a], V[c] - V[a]), facing) >= 0f)
			{
				Sub[sub].Add(a);
				Sub[sub].Add(b);
				Sub[sub].Add(c);
			}
			else
			{
				Sub[sub].Add(a);
				Sub[sub].Add(c);
				Sub[sub].Add(b);
			}
		}

		public void Quad(int sub, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal, Vector2 uv0, Vector2 uv1, Vector2 uv2, Vector2 uv3, Vector3? facing = null)
		{
			int a = Add(p0, normal, uv0);
			int b = Add(p1, normal, uv1);
			int num = Add(p2, normal, uv2);
			int c = Add(p3, normal, uv3);
			Vector3 facing2 = facing ?? normal;
			Tri(sub, a, b, num, facing2);
			Tri(sub, a, num, c, facing2);
		}

		public void Quad(int sub, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal)
		{
			Quad(sub, p0, p1, p2, p3, normal, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
		}

		public void Cylinder(int sub, Vector3 a, Vector3 b, float ra, float rb, int seg, float vTile = 1f)
		{
			Vector3 normalized = (b - a).normalized;
			Vector3 lhs = normalized;
			Vector3 normalized2 = Vector3.Cross(rhs: (Mathf.Abs(lhs.y) > 0.9f) ? Vector3.right : Vector3.up, lhs: lhs).normalized;
			Vector3 vector = Vector3.Cross(normalized, normalized2);
			int count = V.Count;
			float magnitude = (b - a).magnitude;
			for (int i = 0; i <= seg; i++)
			{
				float f = (float)i / (float)seg * MathF.PI * 2f;
				Vector3 vector2 = normalized2 * Mathf.Cos(f) + vector * Mathf.Sin(f);
				Add(a + vector2 * ra, vector2, new Vector2((float)i / (float)seg * 2f, 0f));
				Add(b + vector2 * rb, vector2, new Vector2((float)i / (float)seg * 2f, magnitude * vTile));
			}
			for (int j = 0; j < seg; j++)
			{
				int num = count + j * 2;
				Vector3 facing = N[num] + N[num + 2];
				Tri(sub, num, num + 1, num + 2, facing);
				Tri(sub, num + 1, num + 3, num + 2, facing);
			}
		}

		public void Blob(int sub, Vector3 c, Vector3 radii, int lon, int lat, float rough, float seed)
		{
			int count = V.Count;
			for (int i = 0; i <= lat; i++)
			{
				for (int j = 0; j <= lon; j++)
				{
					float f = (float)j / (float)lon * MathF.PI * 2f;
					float f2 = (float)i / (float)lat * MathF.PI;
					Vector3 vector = new Vector3(Mathf.Sin(f2) * Mathf.Cos(f), Mathf.Cos(f2), Mathf.Sin(f2) * Mathf.Sin(f));
					float num = 1f + (Mathf.PerlinNoise(vector.x * 1.7f + seed, vector.z * 1.7f + vector.y * 1.3f + seed) - 0.5f) * 2f * rough;
					Add(c + Vector3.Scale(vector, radii) * num, vector, new Vector2((float)j / (float)lon * 2f, (float)i / (float)lat));
				}
			}
			for (int k = 0; k < lat; k++)
			{
				for (int l = 0; l < lon; l++)
				{
					int num2 = count + k * (lon + 1) + l;
					int b = num2 + 1;
					int num3 = num2 + lon + 1;
					int num4 = num3 + 1;
					Vector3 facing = N[num2] + N[num4];
					if (k > 0)
					{
						Tri(sub, num2, b, num4, facing);
					}
					if (k < lat - 1)
					{
						Tri(sub, num2, num4, num3, facing);
					}
				}
			}
		}

		public Mesh Build(string name, bool recalcNormals = false)
		{
			Mesh mesh = new Mesh
			{
				name = name
			};
			if (V.Count > 65000)
			{
				mesh.indexFormat = IndexFormat.UInt32;
			}
			mesh.SetVertices(V);
			mesh.SetNormals(N);
			mesh.SetUVs(0, UV);
			mesh.subMeshCount = Sub.Count;
			for (int i = 0; i < Sub.Count; i++)
			{
				mesh.SetTriangles(Sub[i], i);
			}
			if (recalcNormals)
			{
				mesh.RecalculateNormals();
			}
			mesh.RecalculateTangents();
			mesh.RecalculateBounds();
			mesh.RecalculateUVDistributionMetrics(); // sans elle, le chargement progressif garde des images trop petites (murs flous de près)
			return mesh;
		}
	}
}
