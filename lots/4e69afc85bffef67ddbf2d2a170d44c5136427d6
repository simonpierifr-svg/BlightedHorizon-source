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
						world[bones[i]] = bp[i].inverse.rotation;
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
			}
			return n;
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
		public static void Curl(Side s, float[] k, float weight)
		{
			if (!s.ok || weight <= 0f)
			{
				return;
			}
			for (int i = 0; i < 5; i++)
			{
				float ki = k[Mathf.Min(i, k.Length - 1)];
				for (int j = 0; j < 3; j++)
				{
					Transform t = s.fingers[i][j];
					if (t != null)
					{
						// l'index peut avoir une valeur par phalange (doigt le long du pontet)
						float kj = (i == 1 && k.Length > 5 + j) ? k[5 + j] : ki;
						Quaternion want = Quaternion.SlerpUnclamped(s.open[i][j], s.fist[i][j], kj);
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
