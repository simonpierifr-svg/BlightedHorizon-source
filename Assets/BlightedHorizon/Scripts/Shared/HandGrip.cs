using UnityEngine;

namespace BlightedHorizon
{
	// Prise en main procédurale des bras en vue 1re personne.
	// L'objet est placé devant la caméra, puis chaque main va le saisir : le bras est plié par cinématique
	// inverse à deux os (épaule → coude → poignet), la main est orientée pour que le « tunnel » du poing
	// (axe auriculaire → index) suive l'axe de prise de l'objet, et les doigts se referment entre la main
	// ouverte (pose de liaison) et le poing serré (pose de repos animée) selon la taille de ce qu'ils tiennent.
	// Réglages mesurés hors moteur sur le maillage animé (rendu logiciel avec des objets simplifiés).
	public class HandGrip
	{
		public class Side
		{
			/// <summary>Flexion ajoutée à chaque doigt, en degrés (pouce compris) : vie, détente pressée, prise qui se referme.</summary>
			public readonly float[] extra = new float[5];

			public Transform shoulder;
			public Transform elbow;
			public Transform wrist;
			public float sign;
			// repère de prise dans le repère local du poignet (pose poing)
			public Vector3 center;
			public Vector3 axis;
			public Vector3 back;
			public Transform[][] fingers = new Transform[5][];
			public Quaternion[][] open = new Quaternion[5][];
			public Quaternion[][] fist = new Quaternion[5][];
			public bool ok;
			// doigts dépliés dans l'axe de la main et charnière de chaque phalange, dans le repère de son os parent :
			// la flexion est une vraie rotation de charnière, sans la torsion qu'ajoutait le mélange main ouverte / poing
			public Quaternion[][] straight = new Quaternion[5][];
			public Vector3[][] hinge = new Vector3[5][];
			public bool hinged;
			// axe du dos de la main dans le repère de l'os qui porte l'index (écartement latéral)
			public Vector3 lateral;
			// décalage d'épaule en cours (voir Shift)
			public bool shifted;
			public Vector3 shiftBase;
			public Vector3 shiftOut;
		}

		public readonly Side right = new Side { sign = 1f };
		public readonly Side left = new Side { sign = -1f };

		// pouce, index, majeur, annulaire, auriculaire
		private static readonly string[][] FingerBones = new string[5][]
		{
			new string[3] { "Finger_1_2", "Finger_1_3", "Finger_1_4" },
			new string[3] { "Finger_2_1", "Finger_2_2", "Finger_2_3" },
			new string[3] { "Finger_3_1", "Finger_3_2", "Finger_3_3" },
			new string[3] { "Finger_4_1", "Finger_4_2", "Finger_4_3" },
			new string[3] { "Finger_5_1", "Finger_5_2", "Finger_5_3" }
		};

		private static Transform Find(Transform[] all, string prefix)
		{
			foreach (Transform t in all)
			{
				if (t.name.StartsWith(prefix) && !t.name.Contains("_end"))
				{
					return t;
				}
			}
			return null;
		}

		// à appeler deux fois : openPose = true avant d'échantillonner l'animation (rotations de la pose de
		// liaison, main ouverte), puis openPose = false une fois la pose de repos (poing) échantillonnée
		public void Capture(Transform[] all, bool openPose)
		{
			CaptureSide(right, all, ".R", openPose);
			CaptureSide(left, all, ".L", openPose);
		}

		// la pose enregistrée dans le prefab est déjà le poing de l'animation de repos : la vraie main ouverte
		// est la pose de liaison du maillage, retrouvée à partir des matrices de liaison (bindposes)
		public int CaptureOpenFromBindPose(SkinnedMeshRenderer[] smrs)
		{
			var world = new System.Collections.Generic.Dictionary<Transform, Quaternion>();
			var place = new System.Collections.Generic.Dictionary<Transform, Vector3>();
			foreach (SkinnedMeshRenderer smr in smrs)
			{
				if (smr == null || smr.sharedMesh == null)
				{
					continue;
				}
				Matrix4x4[] bp = smr.sharedMesh.bindposes;
				Transform[] bones = smr.bones;
				for (int i = 0; i < bones.Length && i < bp.Length; i++)
				{
					if (bones[i] != null && !world.ContainsKey(bones[i]))
					{
						Matrix4x4 m = bp[i].inverse;
						world[bones[i]] = m.rotation;
						place[bones[i]] = m.GetColumn(3);
					}
				}
			}
			int n = 0;
			foreach (Side s in new Side[2] { right, left })
			{
				for (int i = 0; i < 5; i++)
				{
					if (s.fingers[i] == null)
					{
						continue;
					}
					for (int j = 0; j < 3; j++)
					{
						Transform t = s.fingers[i][j];
						if (t != null && t.parent != null && world.TryGetValue(t, out Quaternion qb) && world.TryGetValue(t.parent, out Quaternion qp))
						{
							s.open[i][j] = Quaternion.Inverse(qp) * qb;
							n++;
						}
					}
				}
				Straighten(s, world, place);
			}
			return n;
		}

		// amplitude de chaque phalange poing serré, et écart latéral naturel de chaque doigt (degrés)
		public static readonly float[] MaxBend = new float[3] { 78f, 100f, 62f };
		private static readonly float[] Fan = new float[5] { 0f, 4f, 0f, -3f, -7f };

		private static void Straighten(Side s, System.Collections.Generic.Dictionary<Transform, Quaternion> world, System.Collections.Generic.Dictionary<Transform, Vector3> place)
		{
			s.hinged = false;
			if (s.wrist == null || s.fingers[1] == null || s.fingers[1][0] == null || s.fingers[4][0] == null || !place.ContainsKey(s.wrist) || !place.ContainsKey(s.fingers[1][0]) || !place.ContainsKey(s.fingers[4][0]))
			{
				return;
			}
			Vector3 index = place[s.fingers[1][0]];
			Vector3 pinky = place[s.fingers[4][0]];
			Vector3 f = ((index + pinky) * 0.5f - place[s.wrist]).normalized;
			Vector3 bk = Vector3.Cross((index - pinky).normalized, f).normalized * s.sign;
			for (int i = 1; i < 5; i++)
			{
				s.straight[i] = new Quaternion[3];
				s.hinge[i] = new Vector3[3];
				Vector3 fi = Quaternion.AngleAxis(Fan[i] * -s.sign, bk) * f;
				Vector3 h = Vector3.Cross(bk, fi).normalized;
				Transform t = s.fingers[i][0];
				if (t == null || t.parent == null || !world.TryGetValue(t.parent, out Quaternion parent))
				{
					return;
				}
				if (i == 1)
				{
					s.lateral = Quaternion.Inverse(parent) * bk;
				}
				for (int j = 0; j < 3; j++)
				{
					if (s.fingers[i][j] == null || !world.TryGetValue(s.fingers[i][j], out Quaternion q))
					{
						return;
					}
					// l'os d'une phalange est dirigé selon son axe Y
					Quaternion n = Quaternion.FromToRotation(q * Vector3.up, fi) * q;
					s.straight[i][j] = Quaternion.Inverse(parent) * n;
					s.hinge[i][j] = Quaternion.Inverse(parent) * h;
					parent = n;
				}
			}
			s.hinged = true;
		}

		private static Quaternion Bent(Side s, int i, int j, float angle)
		{
			return Quaternion.AngleAxis(angle, s.hinge[i][j]) * s.straight[i][j];
		}

		// longueur de la dernière phalange, de l'os au bout de la pulpe
		private const float TipLength = 0.021f;
		private const float FingerRadius = 0.0085f;
		private const float PalmRadius = 0.0165f;

		/// <summary>
		/// Referme la main déjà placée par Hold sur de vrais triangles (repère monde) : la paume avance jusqu'au contact,
		/// puis chaque phalange plie jusqu'à toucher. Les segments sont l'autre main (paires de points, rayon d'un doigt).
		/// </summary>
		public static HandPose Fit(Side s, System.Collections.Generic.List<Vector3> tris, System.Collections.Generic.List<Vector3> segments, bool movePalm, float palm = 0f)
		{
			HandPose o = new HandPose();
			if (!s.ok || !s.hinged)
			{
				return o;
			}
			Vector3 bk = (s.wrist.rotation * s.back).normalized;
			o.palm = palm;
			Vector3 off = bk * palm;
			if (movePalm)
			{
				float d = 0.05f;
				for (; d > -0.09f; d -= 0.001f)
				{
					bool hit = false;
					for (int i = 1; i < 5 && !hit; i++)
					{
						Vector3 k = s.fingers[i][0].position;
						for (float u = 0.45f; u < 1.01f && !hit; u += 0.18f)
						{
							hit = Near(Vector3.Lerp(s.wrist.position, k, u) + bk * d, tris, segments, PalmRadius);
						}
					}
					if (hit)
					{
						break;
					}
				}
				if (d > -0.09f)
				{
					o.palm = d;
				}
				off = bk * o.palm;
			}
			for (int i = 1; i < 5; i++)
			{
				bool[] stop = new bool[3];
				float[] a = new float[3];
				for (int step = 0; step <= 60 && !(stop[0] && stop[1] && stop[2]); step++)
				{
					for (int j = 0; j < 3; j++)
					{
						if (!stop[j])
						{
							a[j] = MaxBend[j] * 1.12f * step / 60f;
						}
						s.fingers[i][j].localRotation = Bent(s, i, j, a[j]);
					}
					for (int j = 2; j >= 0; j--)
					{
						Vector3 p = s.fingers[i][j].position;
						Vector3 q = (j < 2) ? s.fingers[i][j + 1].position : (p + s.fingers[i][j].up * TipLength);
						bool hit = false;
						for (float u = (j == 0) ? 0.5f : 0.3f; u < 1.01f && !hit; u += 0.23f)
						{
							hit = Near(Vector3.Lerp(p, q, u) + off, tris, segments, FingerRadius);
						}
						if (hit)
						{
							// une phalange qui touche bloque aussi celles qui la portent
							for (int m = 0; m <= j; m++)
							{
								stop[m] = true;
							}
							break;
						}
					}
				}
				for (int j = 0; j < 3; j++)
				{
					o.bend[(i - 1) * 3 + j] = a[j];
				}
			}
			o.thumb = 0.55f;
			for (int step = 0; step <= 30; step++)
			{
				float k = step / 30f;
				for (int j = 0; j < 3; j++)
				{
					if (s.fingers[0][j] != null)
					{
						s.fingers[0][j].localRotation = Quaternion.SlerpUnclamped(s.open[0][j], s.fist[0][j], k);
					}
				}
				Transform t2 = s.fingers[0][1];
				Transform t3 = s.fingers[0][2];
				if (t2 == null || t3 == null)
				{
					break;
				}
				bool hit = false;
				for (float u = 0.4f; u < 1.01f && !hit; u += 0.3f)
				{
					hit = Near(Vector3.Lerp(t2.position, t3.position, u) + off, tris, segments, FingerRadius) || Near(t3.position + t3.up * (TipLength * u) + off, tris, segments, FingerRadius);
				}
				if (hit)
				{
					o.thumb = k;
					break;
				}
			}
			return o;
		}

		private static bool Near(Vector3 p, System.Collections.Generic.List<Vector3> tris, System.Collections.Generic.List<Vector3> segments, float radius)
		{
			float r2 = radius * radius;
			for (int i = 0; i + 2 < tris.Count; i += 3)
			{
				if ((Closest(p, tris[i], tris[i + 1], tris[i + 2]) - p).sqrMagnitude < r2)
				{
					return true;
				}
			}
			for (int i = 0; segments != null && i + 1 < segments.Count; i += 2)
			{
				Vector3 ab = segments[i + 1] - segments[i];
				float t = Mathf.Clamp01(Vector3.Dot(p - segments[i], ab) / Mathf.Max(1e-8f, ab.sqrMagnitude));
				float r = radius + FingerRadius;
				if ((segments[i] + ab * t - p).sqrMagnitude < r * r)
				{
					return true;
				}
			}
			return false;
		}

		/// <summary>Point d'un triangle le plus proche de p.</summary>
		public static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
		{
			Vector3 ab = b - a;
			Vector3 ac = c - a;
			Vector3 ap = p - a;
			float d1 = Vector3.Dot(ab, ap);
			float d2 = Vector3.Dot(ac, ap);
			if (d1 <= 0f && d2 <= 0f)
			{
				return a;
			}
			Vector3 bp = p - b;
			float d3 = Vector3.Dot(ab, bp);
			float d4 = Vector3.Dot(ac, bp);
			if (d3 >= 0f && d4 <= d3)
			{
				return b;
			}
			float vc = d1 * d4 - d3 * d2;
			if (vc <= 0f && d1 >= 0f && d3 <= 0f)
			{
				return a + ab * (d1 / Mathf.Max(1e-12f, d1 - d3));
			}
			Vector3 cp = p - c;
			float d5 = Vector3.Dot(ab, cp);
			float d6 = Vector3.Dot(ac, cp);
			if (d6 >= 0f && d5 <= d6)
			{
				return c;
			}
			float vb = d5 * d2 - d1 * d6;
			if (vb <= 0f && d2 >= 0f && d6 <= 0f)
			{
				return a + ac * (d2 / Mathf.Max(1e-12f, d2 - d6));
			}
			float va = d3 * d6 - d5 * d4;
			if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f)
			{
				return b + (c - b) * ((d4 - d3) / Mathf.Max(1e-12f, d4 - d3 + (d5 - d6)));
			}
			float n = 1f / Mathf.Max(1e-12f, va + vb + vc);
			return a + ab * (vb * n) + ac * (vc * n);
		}

		/// <summary>Os des doigts (paires de points), pour que l'autre main les évite.</summary>
		public static void Segments(Side s, System.Collections.Generic.List<Vector3> into)
		{
			for (int i = 1; i < 5; i++)
			{
				into.Add(s.wrist.position);
				into.Add(s.fingers[i][0].position);
				for (int j = 0; j < 3; j++)
				{
					Vector3 p = s.fingers[i][j].position;
					into.Add(p);
					into.Add((j < 2) ? s.fingers[i][j + 1].position : (p + s.fingers[i][j].up * TipLength));
				}
			}
		}

		private static void CaptureSide(Side s, Transform[] all, string suf, bool openPose)
		{
			s.shoulder = Find(all, "Arm_1" + suf);
			s.elbow = Find(all, "Arm_2" + suf);
			s.wrist = Find(all, "Hand_1" + suf);
			for (int i = 0; i < 5; i++)
			{
				if (s.fingers[i] == null)
				{
					s.fingers[i] = new Transform[3];
					s.open[i] = new Quaternion[3];
					s.fist[i] = new Quaternion[3];
				}
				for (int j = 0; j < 3; j++)
				{
					Transform t = Find(all, FingerBones[i][j] + suf);
					s.fingers[i][j] = t;
					if (t != null)
					{
						if (openPose)
						{
							s.open[i][j] = t.localRotation;
						}
						else
						{
							s.fist[i][j] = t.localRotation;
						}
					}
				}
			}
			if (openPose || s.shoulder == null || s.elbow == null || s.wrist == null)
			{
				return;
			}
			Transform index = Find(all, "Finger_2_1" + suf);
			Transform pinky = Find(all, "Finger_5_1" + suf);
			Transform middle = Find(all, "Finger_3_1" + suf);
			if (index == null || pinky == null || middle == null)
			{
				return;
			}
			Vector3 hp = s.wrist.position;
			Vector3 f = ((index.position + pinky.position) * 0.5f - hp).normalized;
			Vector3 ax = (index.position - pinky.position).normalized;
			Vector3 bk = Vector3.Cross(ax, f).normalized * s.sign;
			// centre du tunnel : à mi-chemin entre la paume et les deuxièmes phalanges repliées
			Vector3 palm = Vector3.Lerp(hp, middle.position, 0.6f);
			Vector3 mid = Vector3.zero;
			int n = 0;
			for (int i = 1; i < 5; i++)
			{
				Transform t2 = s.fingers[i][1];
				if (t2 != null)
				{
					mid += t2.position;
					n++;
				}
			}
			if (n == 0)
			{
				return;
			}
			Vector3 c = (palm + mid / n) * 0.5f;
			// en mètres dans le repère tourné du poignet (sans son échelle)
			s.center = Quaternion.Inverse(s.wrist.rotation) * (c - hp);
			s.axis = Quaternion.Inverse(s.wrist.rotation) * ax;
			s.back = Quaternion.Inverse(s.wrist.rotation) * bk;
			s.ok = true;
		}

		// avance ou recule l'épaule sans jamais cumuler : si l'animation n'a pas réécrit l'os depuis la dernière
		// image, on repart de la position d'origine et non de notre propre résultat
		public static void Shift(Side s, Vector3 delta)
		{
			if (!s.ok)
			{
				return;
			}
			Unshift(s);
			s.shiftBase = s.shoulder.localPosition;
			s.shoulder.position += delta;
			s.shiftOut = s.shoulder.localPosition;
			s.shifted = true;
		}

		public static void Unshift(Side s)
		{
			if (s.ok && s.shifted && s.shoulder != null && (s.shoulder.localPosition - s.shiftOut).sqrMagnitude < 1e-12f)
			{
				s.shoulder.localPosition = s.shiftBase;
			}
			s.shifted = false;
		}

		// referme les doigts : k = 0 main ouverte, 1 poing serré (par doigt, pouce en premier)
		// pose, poseW : doigts réglés sur l'objet tenu, et leur part ; open : main qui s'ouvre (0 à 1)
		public static void Curl(Side s, float[] k, float weight, HandPose pose = null, float poseW = 0f, float open = 0f)
		{
			if (!s.ok || weight <= 0f)
			{
				return;
			}
			if (pose == null)
			{
				poseW = 0f;
			}
			for (int i = 0; i < 5; i++)
			{
				float ki = k[Mathf.Min(i, k.Length - 1)];
				if (i == 0 && poseW > 0f)
				{
					ki = Mathf.Lerp(ki, pose.thumb * (1f - open), poseW);
				}
				for (int j = 0; j < 3; j++)
				{
					Transform t = s.fingers[i][j];
					if (t != null)
					{
						// l'index peut avoir une valeur par phalange (doigt le long du pontet)
						float kj = (i == 1 && k.Length > 5 + j) ? k[5 + j] : ki;
						Quaternion want;
						if (i > 0 && s.hinged)
						{
							float a = kj * MaxBend[j];
							if (poseW > 0f)
							{
								a = Mathf.Lerp(a, pose.bend[(i - 1) * 3 + j] * (1f - open), poseW);
							}
							want = Bent(s, i, j, a + s.extra[i] * (j == 2 ? 0.6f : 1f));
							if (i == 1 && j == 0 && poseW > 0f && pose.lift != 0f)
							{
								want = Quaternion.AngleAxis(-s.sign * pose.lift * poseW * (1f - open), s.lateral) * want;
							}
						}
						else
						{
							want = Quaternion.SlerpUnclamped(s.open[i][j], s.fist[i][j], kj);
						}
						t.localRotation = Quaternion.Slerp(t.localRotation, want, weight);
					}
				}
			}
		}

		// amène la main sur l'objet : le tunnel du poing passe par point, aligné sur axis, dos de la main vers back ;
		// radius > 1,5 cm : la paume s'écarte de l'axe (objet plus gros que le poing serré)
		public static void Hold(Side s, Vector3 point, Vector3 axis, Vector3 back, float radius, float weight)
		{
			Hold(s, point, axis, back, radius, weight, Vector3.zero, 0f);
		}

		// poleHint : direction vers laquelle plier le coude (repère monde), mélangée à celle de l'animation selon poleW
		public static void Hold(Side s, Vector3 point, Vector3 axis, Vector3 back, float radius, float weight, Vector3 poleHint, float poleW)
		{
			if (!s.ok || weight <= 0f)
			{
				return;
			}
			back = Vector3.ProjectOnPlane(back, axis);
			if (back.sqrMagnitude < 1e-6f)
			{
				back = Vector3.ProjectOnPlane(Vector3.up, axis);
			}
			Quaternion target = Quaternion.LookRotation(axis, back);
			Quaternion local = Quaternion.LookRotation(s.axis, s.back);
			Quaternion hand = target * Quaternion.Inverse(local);
			Vector3 c = s.center - s.back * (radius - 0.015f);
			Vector3 wristPos = point - hand * c;
			Quaternion animHand = s.wrist.rotation;
			Vector3 animWrist = s.wrist.position;
			TwoBone(s, Vector3.Lerp(animWrist, wristPos, weight), Quaternion.Slerp(animHand, hand, weight), poleHint, poleW);
		}

		/// <summary>Creux du crochet formé par index, majeur et annulaire repliés (repère du poignet) : c'est là que passe la corde.</summary>
		public static Vector3 Hook(Side s)
		{
			Vector3 sum = Vector3.zero;
			for (int i = 1; i < 4; i++)
			{
				Vector3 p = s.fingers[i][2].position;
				Vector3 inner = (s.fingers[i][1].position - p).normalized + s.fingers[i][2].up;
				sum += p + ((inner.sqrMagnitude > 1e-4f) ? inner.normalized : (s.wrist.rotation * -s.back)) * (FingerRadius + 0.002f);
			}
			return Quaternion.Inverse(s.wrist.rotation) * (sum / 3f - s.wrist.position);
		}

		/// <summary>Comme Hold, mais c'est le point local du poignet donné qui vient sur la cible.</summary>
		public static void HoldAt(Side s, Vector3 local, Vector3 point, Vector3 axis, Vector3 back, float weight, Vector3 poleHint, float poleW)
		{
			if (!s.ok || weight <= 0f)
			{
				return;
			}
			Quaternion hand = Quaternion.LookRotation(axis, Vector3.ProjectOnPlane(back, axis)) * Quaternion.Inverse(Quaternion.LookRotation(s.axis, s.back));
			Hold(s, point + hand * (s.center - local), axis, back, 0.015f, weight, poleHint, poleW);
		}

		private static void TwoBone(Side s, Vector3 target, Quaternion handRot, Vector3 poleHint, float poleW)
		{
			Vector3 sp = s.shoulder.position;
			Vector3 ep = s.elbow.position;
			Vector3 wp = s.wrist.position;
			float a = Vector3.Distance(sp, ep);
			float b = Vector3.Distance(ep, wp);
			Vector3 v = target - sp;
			float len = v.magnitude;
			if (a < 1e-4f || b < 1e-4f || len < 1e-4f)
			{
				return;
			}
			Vector3 dir = v / len;
			float d = Mathf.Clamp(len, Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
			// plan du coude : celui de l'animation (garde le caractère de la pose)
			Vector3 perp = Vector3.ProjectOnPlane(ep - sp, dir);
			if (perp.sqrMagnitude < 1e-8f)
			{
				perp = Vector3.ProjectOnPlane(Vector3.down, dir);
			}
			perp.Normalize();
			Vector3 hint = Vector3.ProjectOnPlane(poleHint, dir);
			if (poleW > 0f && hint.sqrMagnitude > 1e-8f)
			{
				perp = Vector3.Slerp(perp, hint.normalized, Mathf.Clamp01(poleW)).normalized;
			}
			float cosA = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
			float sinA = Mathf.Sqrt(1f - cosA * cosA);
			Vector3 e2 = sp + a * (cosA * dir + sinA * perp);
			s.shoulder.rotation = Quaternion.FromToRotation(ep - sp, e2 - sp) * s.shoulder.rotation;
			ep = s.elbow.position;
			wp = s.wrist.position;
			s.elbow.rotation = Quaternion.FromToRotation(wp - ep, sp + dir * d - ep) * s.elbow.rotation;
			// la moitié de la torsion de la main passe dans l'avant-bras (pas d'effet « papillote » au poignet)
			Quaternion rel = Quaternion.Inverse(s.elbow.rotation) * handRot;
			float tw = TwistAngle(rel, Vector3.up);
			s.elbow.rotation = Quaternion.AngleAxis(tw * 0.5f, s.elbow.up) * s.elbow.rotation;
			s.wrist.rotation = handRot;
		}

		public static float TwistAngle(Quaternion q, Vector3 axis)
		{
			Vector3 p = Vector3.Project(new Vector3(q.x, q.y, q.z), axis);
			Quaternion t = new Quaternion(p.x, p.y, p.z, q.w);
			float n = Mathf.Sqrt(t.x * t.x + t.y * t.y + t.z * t.z + t.w * t.w);
			if (n < 1e-6f)
			{
				return 0f;
			}
			float ang = 2f * Mathf.Atan2(Vector3.Dot(new Vector3(t.x, t.y, t.z) / n, axis), t.w / n) * Mathf.Rad2Deg;
			return Mathf.DeltaAngle(0f, ang);
		}
	}
}
