using UnityEngine;

namespace BlightedHorizon
{
	// Forme de l'arc : une demi-branche vue de profil (l'autre est symétrique), poignée droite puis branche
	// courbée vers la corde (-Z) et bout recourbé vers la cible. Quand on tire, la corde garde sa longueur :
	// c'est la courbure des branches qui augmente.
	public class BowCurve
	{
		public const float Riser = 0.075f;
		public const float Limb = 0.53f;
		public const float NockArc = Riser + Limb * 0.965f;
		private const float Recurve = 0.6f;
		private const float Bend0 = 0.84f;
		private const int Steps = 48;

		private readonly float[] cy = new float[Steps + 2];
		private readonly float[] cz = new float[Steps + 2];
		private readonly float[] ca = new float[Steps + 2];
		private float stringLen;

		// distance de la poignée à la corde au repos
		public float Brace { get; private set; }

		private static float Smooth(float a, float b, float x)
		{
			float t = Mathf.Clamp01((x - a) / (b - a));
			return t * t * (3f - 2f * t);
		}

		private static float Angle(float u, float bend)
		{
			return bend * u - Recurve * Smooth(0.72f, 1f, u);
		}

		// demi-branche : position (y, z) et angle à chaque pas ; l'indice 0 est le centre de la poignée
		public void Curve(float bend)
		{
			float ds = Limb / Steps;
			float y = Riser;
			float z = 0f;
			cy[0] = 0f;
			cz[0] = 0f;
			ca[0] = 0f;
			cy[1] = Riser;
			cz[1] = 0f;
			ca[1] = Angle(0f, bend);
			for (int i = 0; i < Steps; i++)
			{
				float t = Angle((i + 0.5f) / Steps, bend);
				y += Mathf.Cos(t) * ds;
				z -= Mathf.Sin(t) * ds;
				cy[i + 2] = y;
				cz[i + 2] = z;
				ca[i + 2] = Angle((i + 1f) / Steps, bend);
			}
		}

		public void At(float arc, out float y, out float z, out float angle)
		{
			float a = Mathf.Abs(arc);
			int i;
			float t;
			if (a < Riser)
			{
				i = 0;
				t = a / Riser;
			}
			else
			{
				float s = Mathf.Min((a - Riser) / Limb * Steps, Steps - 0.0001f);
				i = 1 + (int)s;
				t = s - (int)s;
			}
			y = Mathf.LerpUnclamped(cy[i], cy[i + 1], t);
			z = Mathf.LerpUnclamped(cz[i], cz[i + 1], t);
			angle = Mathf.LerpUnclamped(ca[i], ca[i + 1], t);
		}

		// courbure telle que la corde garde sa longueur pour ce tirage (dichotomie)
		public float Solve(float draw)
		{
			Curve(Bend0);
			At(NockArc, out float y, out float z, out _);
			Brace = 0f - z;
			stringLen = 2f * y;
			if (draw <= 0.0005f)
			{
				return Bend0;
			}
			float lo = Bend0;
			float hi = 2.2f;
			for (int i = 0; i < 20; i++)
			{
				float m = (lo + hi) * 0.5f;
				if (StringLength(m, draw) > stringLen)
				{
					lo = m;
				}
				else
				{
					hi = m;
				}
			}
			return (lo + hi) * 0.5f;
		}

		// longueur de corde qu'il faudrait pour cette courbure et ce tirage
		public float StringLength(float bend, float draw)
		{
			Curve(bend);
			At(NockArc, out float y, out float z, out _);
			float dz = 0f - Brace - draw - z;
			return 2f * Mathf.Sqrt(y * y + dz * dz);
		}
	}
}
