using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	public class MetroTrain : MonoBehaviour
	{
		public static readonly List<MetroTrain> All = new List<MetroTrain>();

		private readonly List<Vector3> pts = new List<Vector3>();

		private readonly List<float> cum = new List<float>();

		private const float Speed = 14f;

		private const float Stop = 14f;

		private float loopLen;

		private Transform[] cars;

		private Vector3 last;

		private bool lastSet;

		public Vector3 Delta { get; private set; }

		public void Build(List<Vector3> loop, Material body, Material roof, Material metal)
		{
			pts.Clear();
			pts.AddRange(loop);
			if (pts.Count > 2)
			{
				pts.Add(loop[0]);
			}
			cum.Clear();
			cum.Add(0f);
			for (int i = 1; i < pts.Count; i++)
			{
				cum.Add(cum[i - 1] + Vector3.Distance(pts[i - 1], pts[i]));
			}
			loopLen = cum[cum.Count - 1];
			cars = new Transform[3];
			for (int j = 0; j < 3; j++)
			{
				GameObject gameObject = new GameObject((j == 0) ? "Motrice" : "Wagon")
				{
					hideFlags = base.gameObject.hideFlags
				};
				gameObject.transform.SetParent(transform, worldPositionStays: false);
				cars[j] = gameObject.transform;
				GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
				gameObject2.name = "Plancher";
				gameObject2.hideFlags = base.gameObject.hideFlags;
				gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
				gameObject2.transform.localPosition = new Vector3(0f, 0.9f, 0f);
				gameObject2.transform.localScale = new Vector3(2.8f, 0.3f, 10f);
				gameObject2.GetComponent<MeshRenderer>().sharedMaterial = metal;
				float[] array = new float[2] { -1.35f, 1.35f };
				foreach (float x in array)
				{
					GameObject gameObject3 = GameObject.CreatePrimitive(PrimitiveType.Cube);
					gameObject3.hideFlags = base.gameObject.hideFlags;
					gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
					gameObject3.transform.localPosition = new Vector3(x, 1.5f, 0f);
					gameObject3.transform.localScale = new Vector3(0.12f, 1f, 10f);
					gameObject3.GetComponent<MeshRenderer>().sharedMaterial = body;
				}
				if (j == 0)
				{
					GameObject gameObject4 = GameObject.CreatePrimitive(PrimitiveType.Cube);
					gameObject4.hideFlags = base.gameObject.hideFlags;
					gameObject4.transform.SetParent(gameObject.transform, worldPositionStays: false);
					gameObject4.transform.localPosition = new Vector3(0f, 2.3f, 3.5f);
					gameObject4.transform.localScale = new Vector3(2.8f, 2.5f, 3f);
					gameObject4.GetComponent<MeshRenderer>().sharedMaterial = roof;
					GameObject gameObject5 = new GameObject("Phare du train");
					gameObject5.hideFlags = base.gameObject.hideFlags;
					gameObject5.transform.SetParent(gameObject.transform, worldPositionStays: false);
					gameObject5.transform.localPosition = new Vector3(0f, 2f, 5.2f);
					Lights.Spot(gameObject5, new Color(1f, 0.95f, 0.85f), 20000f, 60f, 50f, 30f, shadows: false);
				}
				gameObject.AddComponent<TrainCar>().train = this;
			}
			All.Add(this);
		}

		private void OnDestroy()
		{
			All.Remove(this);
		}

		private void Sample(float s, out Vector3 p, out Vector3 dir)
		{
			s = Mathf.Repeat(s, loopLen);
			int i;
			for (i = 1; i < cum.Count - 1 && cum[i] < s; i++)
			{
			}
			float t = Mathf.InverseLerp(cum[i - 1], cum[i], s);
			p = Vector3.Lerp(pts[i - 1], pts[i], t);
			dir = (pts[i] - pts[i - 1]).normalized;
		}

		private float Travelled(double t)
		{
			int num = cum.Count - 1;
			float num2 = loopLen / 14f + 14f * (float)num;
			float num3 = (float)(t % (double)num2);
			float result = 0f;
			for (int i = 0; i < num; i++)
			{
				float num4 = (cum[i + 1] - cum[i]) / 14f;
				if (num3 < 14f)
				{
					return cum[i];
				}
				num3 -= 14f;
				if (num3 < num4)
				{
					return cum[i] + num3 * 14f;
				}
				num3 -= num4;
				result = cum[i + 1];
			}
			return result;
		}

		private void Update()
		{
			if (!Application.isPlaying || cars == null || loopLen <= 0f)
			{
				return;
			}
			float num = Travelled(Events.NetworkTime);
			for (int i = 0; i < cars.Length; i++)
			{
				Sample(num - (float)i * 11f, out var p, out var dir);
				cars[i].position = p + Vector3.up * 0.05f;
				if (dir.sqrMagnitude > 0.01f)
				{
					cars[i].rotation = Quaternion.LookRotation(dir);
				}
			}
			Vector3 position = cars[0].position;
			Delta = (lastSet ? (position - last) : Vector3.zero);
			last = position;
			lastSet = true;
			if (Delta.magnitude > 2f)
			{
				Delta = Vector3.zero;
			}
		}
	}
}
