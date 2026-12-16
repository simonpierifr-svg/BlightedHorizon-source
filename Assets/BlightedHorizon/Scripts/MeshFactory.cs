using System;
using UnityEngine;

namespace BlightedHorizon
{
	public static class MeshFactory
	{
		public static Mesh Box(Vector3 s, float tileU, float tileV, float uOffset = 0f)
		{
			MeshBuilder mb = new MeshBuilder(2);
			float num = s.x / 2f;
			float num2 = s.y / 2f;
			float num3 = s.z / 2f;
			Side(new Vector3(0f - num, 0f - num2, 0f - num3), new Vector3(num, 0f - num2, 0f - num3), Vector3.back, s.x);
			Side(new Vector3(num, 0f - num2, num3), new Vector3(0f - num, 0f - num2, num3), Vector3.forward, s.x);
			Side(new Vector3(num, 0f - num2, 0f - num3), new Vector3(num, 0f - num2, num3), Vector3.right, s.z);
			Side(new Vector3(0f - num, 0f - num2, num3), new Vector3(0f - num, 0f - num2, 0f - num3), Vector3.left, s.z);
			Vector2 uv = new Vector2(s.x / 6f, s.z / 6f);
			mb.Quad(1, new Vector3(0f - num, num2, 0f - num3), new Vector3(num, num2, 0f - num3), new Vector3(num, num2, num3), new Vector3(0f - num, num2, num3), Vector3.up, Vector2.zero, new Vector2(uv.x, 0f), uv, new Vector2(0f, uv.y));
			mb.Quad(1, new Vector3(0f - num, 0f - num2, 0f - num3), new Vector3(num, 0f - num2, 0f - num3), new Vector3(num, 0f - num2, num3), new Vector3(0f - num, 0f - num2, num3), Vector3.down, Vector2.zero, new Vector2(uv.x, 0f), uv, new Vector2(0f, uv.y));
			return mb.Build("Bloc");
			void Side(Vector3 a, Vector3 b, Vector3 n, float w)
			{
				Vector3 vector = new Vector3(0f, s.y, 0f);
				mb.Quad(0, a, b, b + vector, a + vector, n, new Vector2(uOffset, 0f), new Vector2(uOffset + w / tileU, 0f), new Vector2(uOffset + w / tileU, s.y / tileV), new Vector2(uOffset, s.y / tileV));
			}
		}

		public static Mesh Cylinder(float r, float h, int seg = 18)
		{
			MeshBuilder meshBuilder = new MeshBuilder(1);
			meshBuilder.Cylinder(0, Vector3.zero, new Vector3(0f, h, 0f), r, r, seg, 0.25f);
			Vector3 vector = new Vector3(0f, h, 0f);
			for (int i = 0; i < seg; i++)
			{
				float f = (float)i / (float)seg * MathF.PI * 2f;
				float f2 = (float)(i + 1) / (float)seg * MathF.PI * 2f;
				Vector3 p = vector + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * r;
				Vector3 p2 = vector + new Vector3(Mathf.Cos(f2), 0f, Mathf.Sin(f2)) * r;
				meshBuilder.Quad(0, vector, p, p2, vector, Vector3.up);
			}
			return meshBuilder.Build("Cylindre");
		}

		public static Mesh Pine(int seed)
		{
			System.Random random = new System.Random(seed);
			MeshBuilder meshBuilder = new MeshBuilder(2);
			meshBuilder.Cylinder(0, Vector3.zero, new Vector3(0f, 9.2f, 0f), 0.24f, 0.04f, 7);
			for (int i = 0; i < 11; i++)
			{
				float t = (float)i / 10f;
				float y = 1.7f + (float)i * 0.72f;
				float num = Mathf.Lerp(2.7f, 0.55f, t);
				int num2 = ((i < 7) ? 7 : 5);
				for (int j = 0; j < num2; j++)
				{
					float f = ((float)j / (float)num2 + (float)i * 0.37f + (float)random.NextDouble() * 0.05f) * MathF.PI * 2f;
					float num3 = num * (0.85f + (float)random.NextDouble() * 0.3f);
					Vector3 vector = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
					Vector3 vector2 = Vector3.Cross(Vector3.up, vector) * num3 * 0.5f;
					Vector3 vector3 = new Vector3(0f, y, 0f);
					Vector3 vector4 = vector3 + vector * num3 - Vector3.up * num3 * 0.42f;
					meshBuilder.Quad(1, vector3 - vector2, vector3 + vector2, vector4 + vector2, vector4 - vector2, (Vector3.up * 0.75f + vector * 0.5f).normalized);
				}
			}
			for (int k = 0; k < 4; k++)
			{
				float f2 = (float)k * MathF.PI * 0.5f + 0.4f;
				Vector3 vector5 = new Vector3(Mathf.Cos(f2), 0f, Mathf.Sin(f2));
				Vector3 vector6 = Vector3.Cross(Vector3.up, vector5) * 0.22f;
				Vector3 vector7 = new Vector3(0f, 9.7f, 0f);
				Vector3 vector8 = vector7 + vector5 * 0.45f - Vector3.up * 1.1f;
				meshBuilder.Quad(1, vector7 - vector6, vector7 + vector6, vector8 + vector6, vector8 - vector6, (Vector3.up * 0.75f + vector5 * 0.5f).normalized);
			}
			return meshBuilder.Build("Pin");
		}

		private static void Canopy(MeshBuilder mb, int sub, System.Random rng, Vector3 c, Vector3 radii, int count, float size)
		{
			for (int i = 0; i < count; i++)
			{
				float num = (float)rng.NextDouble() * 2f - 1f;
				float f = (float)rng.NextDouble() * MathF.PI * 2f;
				float num2 = Mathf.Sqrt(1f - num * num);
				Vector3 vector = new Vector3(Mathf.Cos(f) * num2, num, Mathf.Sin(f) * num2);
				Vector3 vector2 = c + Vector3.Scale(vector, radii) * (0.5f + 0.5f * (float)rng.NextDouble());
				Vector3 normalized = (vector + new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 1.2f).normalized;
				Vector3 lhs = normalized;
				Vector3 normalized2 = Vector3.Cross(rhs: (Mathf.Abs(lhs.y) > 0.9f) ? Vector3.right : Vector3.up, lhs: lhs).normalized;
				Vector3 vector3 = Vector3.Cross(normalized, normalized2);
				float num3 = size * (0.75f + (float)rng.NextDouble() * 0.5f) * 0.5f;
				mb.Quad(sub, vector2 - normalized2 * num3 - vector3 * num3, vector2 + normalized2 * num3 - vector3 * num3, vector2 + normalized2 * num3 + vector3 * num3, vector2 - normalized2 * num3 + vector3 * num3, (vector2 - c + Vector3.up * 0.8f).normalized);
			}
		}

		public static Mesh Broadleaf(int seed)
		{
			System.Random random = new System.Random(seed);
			MeshBuilder meshBuilder = new MeshBuilder(2);
			Vector3 vector = new Vector3(0.15f, 3.7f, 0.05f);
			meshBuilder.Cylinder(0, Vector3.zero, vector, 0.3f, 0.19f, 7);
			Vector3 vector2 = new Vector3(0.15f, 5.7f, 0.05f);
			for (int i = 0; i < 4; i++)
			{
				float f = ((float)i / 4f + (float)random.NextDouble() * 0.15f) * MathF.PI * 2f;
				meshBuilder.Cylinder(0, vector - Vector3.up * 0.3f, vector2 + new Vector3(Mathf.Cos(f) * 1.5f, -0.2f + (float)random.NextDouble() * 0.9f, Mathf.Sin(f) * 1.5f), 0.14f, 0.04f, 5);
			}
			Canopy(meshBuilder, 1, random, vector2, new Vector3(2.7f, 2f, 2.7f), 95, 2.1f);
			return meshBuilder.Build("Feuillu");
		}

		public static Mesh Bush(int seed)
		{
			System.Random rng = new System.Random(seed);
			MeshBuilder meshBuilder = new MeshBuilder(1);
			Canopy(meshBuilder, 0, rng, new Vector3(0f, 0.55f, 0f), new Vector3(1f, 0.6f, 1f), 30, 1.1f);
			return meshBuilder.Build("Buisson");
		}

		public static Mesh Palm(int seed)
		{
			System.Random random = new System.Random(seed);
			MeshBuilder meshBuilder = new MeshBuilder(2);
			for (int i = 0; i < 6; i++)
			{
				meshBuilder.Cylinder(0, P((float)i / 6f), P((float)(i + 1) / 6f), Mathf.Lerp(0.22f, 0.13f, (float)i / 6f), Mathf.Lerp(0.22f, 0.13f, (float)(i + 1) / 6f), 7);
			}
			Vector3 top = P(1f);
			for (int j = 0; j < 11; j++)
			{
				float f = (float)j / 11f * MathF.PI * 2f + (float)random.NextDouble() * 0.3f;
				float len = 3.3f + (float)random.NextDouble() * 0.9f;
				float lift = 0.5f + (float)random.NextDouble() * 0.9f;
				Vector3 d = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
				Vector3 vector = Vector3.Cross(Vector3.up, d) * 0.62f;
				for (int k = 0; k < 5; k++)
				{
					float num = (float)k / 5f;
					float num2 = (float)(k + 1) / 5f;
					Vector3 vector2 = F(num);
					Vector3 vector3 = F(num2);
					meshBuilder.Quad(1, vector2 - vector, vector2 + vector, vector3 + vector, vector3 - vector, (Vector3.up + d * 0.3f).normalized, new Vector2(0f, num), new Vector2(1f, num), new Vector2(1f, num2), new Vector2(0f, num2));
				}
				Vector3 F(float s)
				{
					return top + d * len * s + Vector3.up * (lift * s - 2.5f * s * s);
				}
			}
			return meshBuilder.Build("Palmier");
			static Vector3 P(float t)
			{
				return new Vector3(1f * t * t, 7.4f * t, 0f);
			}
		}

		public static Mesh DeadTree(int seed)
		{
			System.Random random = new System.Random(seed);
			MeshBuilder meshBuilder = new MeshBuilder(1);
			meshBuilder.Cylinder(b: new Vector3(0.2f, 5.6f, 0.1f), sub: 0, a: Vector3.zero, ra: 0.27f, rb: 0.07f, seg: 6);
			for (int i = 0; i < 5; i++)
			{
				float num = 2.4f + (float)i * 0.65f;
				float f = (float)random.NextDouble() * MathF.PI * 2f;
				float num2 = 1.2f + (float)random.NextDouble() * 1.4f;
				Vector3 vector = new Vector3(0.2f * num / 5.6f, num, 0.1f * num / 5.6f);
				meshBuilder.Cylinder(0, vector, vector + new Vector3(Mathf.Cos(f) * num2, num2 * 0.7f, Mathf.Sin(f) * num2), 0.09f, 0.02f, 5);
			}
			return meshBuilder.Build("ArbreMort");
		}

		public static Mesh Rock(int seed)
		{
			MeshBuilder meshBuilder = new MeshBuilder(1);
			meshBuilder.Blob(0, new Vector3(0f, 0.3f, 0f), new Vector3(1.25f, 0.8f, 1f), 10, 7, 0.38f, (float)seed * 7.31f);
			return meshBuilder.Build("Rocher", recalcNormals: true);
		}
	}
}
