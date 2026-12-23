using UnityEngine;

namespace BlightedHorizon
{
	// Rechargement tenu en main : où va la main gauche, comment bouge la pièce mobile, à chaque avancement p (0 à 1).
	// Tout est exprimé dans le repère de l'arme : crosse vers -Z, canon vers +Z, haut +Y. Calcul pur, sans moteur.
	public class GunReload
	{
		public enum Feed
		{
			/// <summary>Chargeur retiré par la main puis remplacé.</summary>
			Magazine,
			/// <summary>Cartouches glissées une à une.</summary>
			Shells
		}

		public enum Part
		{
			None,
			Magazine,
			/// <summary>Canons qui basculent autour d'une charnière.</summary>
			Hinge,
			/// <summary>Barillet qui sort sur la gauche.</summary>
			Cylinder,
			/// <summary>Pompe qui coulisse sous le canon.</summary>
			Pump
		}

		public Feed feed;
		public Part part;
		/// <summary>Place de la main gauche au repos (fraction de la longueur depuis la crosse).</summary>
		public float left;
		/// <summary>Creux de la main droite (fractions de la longueur : z depuis la crosse, h depuis le bas) et axe de la poignée.</summary>
		public Vector2 grip;
		public Vector3 gripAxis;
		/// <summary>Décalage latéral et demi-épaisseur de la poignée (m), mesurés sur chaque modèle.</summary>
		public float gripX;
		public float gripRadius;
		/// <summary>Point tenu sur le chargeur, ou entrée des cartouches (fractions de la longueur).</summary>
		public float portZ;
		public float portH;
		/// <summary>Sens d'introduction.</summary>
		public Vector3 into;
		/// <summary>Cartouches : direction des doigts qui les présentent (l'avant-bras arrive à l'opposé).</summary>
		public Vector3 fingers;
		public int loops = 1;
		/// <summary>Inclinaison (degrés) et décalage (m) de l'arme pendant le geste.</summary>
		public Vector3 tilt;
		public Vector3 lift;
		/// <summary>En visée, recul de la crosse derrière l'œil (m) pour que la main gauche atteigne le fût.</summary>
		public float aimBack;
		public MeshParts.Rule rule;
		public float pivotZ;
		public float pivotH;
		public float open;
		/// <summary>Demi-diamètre et longueur de la cartouche, m.</summary>
		public float shellRadius = 0.0102f;
		public float shellLength = 0.062f;
		public bool brass;

		public struct Hand
		{
			public Vector3 at;
			public Vector3 axis;
			public Vector3 back;
			public float radius;
			/// <summary>0 : main posée sous le canon ; 1 : fermée sur le chargeur ou la cartouche.</summary>
			public float hold;
			public float open;
			/// <summary>Chargeur suivi par la main (0 : en place).</summary>
			public bool carry;
			public float swing;
			public bool shell;
			/// <summary>Ouverture de la pièce mobile, 0 à 1.</summary>
			public float part;
			/// <summary>Secousse quand la pièce s'enclenche.</summary>
			public float jolt;
			public float tilt;
		}

		public static GunReload For(string id)
		{
			switch (id)
			{
			case "fusil_assaut":
				return new GunReload
				{
					feed = Feed.Magazine, part = Part.Magazine, left = 0.61f, gripX = -0.007f, gripRadius = 0.012f, grip = new Vector2(0.31f, 0.135f), gripAxis = new Vector3(0f, 0.9f, 0.43f), portZ = 0.53f, portH = 0.1f, into = new Vector3(0f, 1f, 0.12f).normalized, aimBack = 0.02f,
					tilt = new Vector3(-12f, -10f, -30f), lift = new Vector3(-0.02f, 0.05f, 0f), rule = new MeshParts.Rule(0.4f, 0.62f, 0.06f, 0.227f)
				};
			case "pm":
				return new GunReload
				{
					feed = Feed.Magazine, part = Part.Magazine, left = 0.54f, gripX = 0.0095f, gripRadius = 0.026f, grip = new Vector2(0.345f, 0.335f), gripAxis = new Vector3(0f, 0.75f, 0.66f), portZ = 0.68f, portH = 0.13f, into = Vector3.up,
					tilt = new Vector3(-10f, -12f, -30f), lift = new Vector3(-0.02f, 0.06f, -0.03f), rule = new MeshParts.Rule(0.64f, 0.72f, 0.05f, 0.4f)
				};
			case "fusil_chasse":
				return new GunReload
				{
					feed = Feed.Magazine, part = Part.Magazine, left = 0.5f, gripX = 0.007f, gripRadius = 0.015f, grip = new Vector2(0.23f, 0.085f), gripAxis = new Vector3(0f, 0.75f, 0.66f), portZ = 0.352f, portH = 0.062f, into = Vector3.up, aimBack = 0.07f,
					tilt = new Vector3(-12f, -16f, -34f), lift = new Vector3(-0.02f, 0.05f, 0.06f), rule = new MeshParts.Rule(0.31f, 0.395f, 0.06f, 0.1f)
				};
			case "pistolet":
				return new GunReload
				{
					feed = Feed.Magazine, part = Part.Magazine, portZ = 0.19f, portH = -0.02f, into = new Vector3(0f, 0.96f, 0.28f).normalized,
					tilt = new Vector3(-16f, -16f, -24f), lift = new Vector3(-0.01f, 0.06f, -0.02f)
				};
			case "fusil_pompe":
				return new GunReload
				{
					feed = Feed.Shells, part = Part.Hinge, left = 0.55f, gripX = 0f, gripRadius = 0.019f, grip = new Vector2(0.325f, 0.135f), gripAxis = new Vector3(0f, 0.75f, 0.66f), portZ = 0.49f, portH = 0.2f, into = new Vector3(0f, -0.57f, 0.82f).normalized, fingers = new Vector3(0.82f, -0.42f, 0.4f).normalized, loops = 2, aimBack = 0.06f,
					tilt = new Vector3(4f, -14f, -10f), lift = new Vector3(0f, 0.02f, 0.07f), rule = new MeshParts.Rule(0.46f, 1.01f, 1f, 1f),
					pivotZ = 0.5f, pivotH = 0.138f, open = 35f
				};
			case "fusil_a_pompe":
				return new GunReload
				{
					feed = Feed.Shells, part = Part.Pump, left = 0.62f, gripX = 0f, gripRadius = 0.015f, grip = new Vector2(0.285f, 0.115f), gripAxis = new Vector3(0f, 0.8f, 0.6f), portZ = 0.47f, portH = 0.112f, into = new Vector3(0.1f, 0.4f, 0.9f).normalized, fingers = new Vector3(0.5f, 0.55f, 0.66f).normalized, loops = 3, aimBack = 0.08f,
					tilt = new Vector3(-14f, -14f, -34f), lift = new Vector3(-0.02f, 0.06f, 0f), rule = new MeshParts.Rule(0.595f, 0.78f, 0.12f, 0.16f),
					open = 0.075f
				};
			case "revolver":
				return new GunReload
				{
					feed = Feed.Shells, part = Part.Cylinder, portZ = 0.33f, portH = 0.345f, into = new Vector3(0f, -0.05f, 1f).normalized, fingers = new Vector3(0.35f, -0.15f, 0.92f).normalized, loops = 3,
					tilt = new Vector3(-6f, -22f, 12f), lift = new Vector3(-0.01f, 0.05f, -0.02f), rule = new MeshParts.Rule(0.345f, 0.4925f, 0.3f, 0.42f),
					open = 0.115f, shellRadius = 0.0046f, shellLength = 0.032f, brass = true
				};
			case "fusil_artisanal":
				return new GunReload
				{
					feed = Feed.Shells, part = Part.None, left = 0.6f, gripX = 0f, gripRadius = 0.012f, grip = new Vector2(0.31f, 0.06f), gripAxis = new Vector3(0f, 0.95f, 0.3f), portZ = 0.44f, portH = 0.2f, into = new Vector3(0f, -0.35f, 0.94f).normalized, fingers = new Vector3(0.82f, -0.42f, 0.4f).normalized, loops = 1,
					tilt = new Vector3(6f, -16f, 4f), lift = new Vector3(0f, 0f, 0.07f)
				};
			default:
				return null;
			}
		}

		/// <summary>Distance du creux de la main au milieu de la cartouche pincée, m.</summary>
		public const float Pinch = 0.058f;

		public static float Ease(float a, float b, float x)
		{
			float t = Mathf.Clamp01((x - a) / (b - a));
			return t * t * (3f - 2f * t);
		}

		// direction intermédiaire, sans annulation quand les deux sont opposées : on passe par la gauche
		private static Vector3 Turn(Vector3 a, Vector3 b, float k)
		{
			return (Vector3.Lerp(a.normalized, b.normalized, k) + Vector3.left * (0.6f * Mathf.Sin(Mathf.PI * k))).normalized;
		}

		private static float Bump(float a, float b, float x)
		{
			return Mathf.Sin(Mathf.PI * Mathf.Clamp01((x - a) / (b - a)));
		}

		/// <param name="fore">Main gauche au repos (repère de l'arme, m).</param>
		/// <param name="pocket">Poche ou cartouchière (repère de l'arme, m).</param>
		/// <param name="port">Point d'introduction (repère de l'arme, m).</param>
		public Hand At(float p, Vector3 fore, Vector3 foreAxis, Vector3 foreBack, float foreRadius, Vector3 pocket, Vector3 port)
		{
			return (feed == Feed.Magazine) ? AtMagazine(p, fore, foreAxis, foreBack, foreRadius, pocket, port) : AtShells(p, fore, foreAxis, foreBack, foreRadius, pocket, port);
		}

		/// <summary>Inclinaison de l'arme et secousse seules, avant de placer l'arme.</summary>
		public Hand Sway(float p)
		{
			return At(p, Vector3.zero, Vector3.forward, Vector3.down, 0.03f, Vector3.zero, Vector3.zero);
		}

		private Hand AtMagazine(float p, Vector3 fore, Vector3 foreAxis, Vector3 foreBack, float foreRadius, Vector3 pocket, Vector3 port)
		{
			float grab = Ease(0f, 0.12f, p);
			float down = Ease(0.13f, 0.22f, p);
			float away = Ease(0.19f, 0.34f, p);
			float back = Ease(0.42f, 0.59f, p);
			float up = Ease(0.6f, 0.69f, p);
			float home = Ease(0.77f, 0.95f, p);
			Vector3 below = port - into * 0.12f;
			Vector3 at = Vector3.Lerp(fore, port, grab);
			at = Vector3.Lerp(at, below, down);
			at = Vector3.Lerp(at, pocket, away);
			at = Vector3.Lerp(at, below, back);
			at = Vector3.Lerp(at, port, up);
			at = Vector3.Lerp(at, fore, home);
			at += new Vector3(-0.045f, -0.03f, 0f) * (Bump(0f, 0.12f, p) + Bump(0.77f, 0.95f, p));
			Vector3 magAxis = new Vector3(0f, 0.95f, 0.3f);
			Vector3 magBack = new Vector3(-1f, -0.2f, 0.1f);
			float on = grab * (1f - home);
			Hand h = default;
			h.at = at;
			h.axis = Turn(foreAxis, magAxis, on);
			h.back = Turn(foreBack, magBack, on);
			h.radius = Mathf.Lerp(foreRadius, 0.02f, on);
			h.hold = on;
			h.open = 0.7f * (Bump(0f, 0.12f, p) + Bump(0.73f, 0.95f, p));
			h.carry = p > 0.12f && p < 0.69f;
			h.swing = away * (1f - back);
			h.jolt = Bump(0.67f, 0.77f, p);
			h.tilt = Ease(0f, 0.13f, p) * (1f - Ease(0.84f, 1f, p));
			return h;
		}

		private Hand AtShells(float p, Vector3 fore, Vector3 foreAxis, Vector3 foreBack, float foreRadius, Vector3 pocket, Vector3 port)
		{
			bool pump = part == Part.Pump;
			float start = 0.1f;
			float end = pump ? 0.8f : 0.88f;
			float span = (end - start) / loops;
			// cartouche pincée entre le pouce et le bout des doigts, elle entre selon « into »
			Vector3 inside = port + into * (shellLength * 0.3f) - fingers * Pinch;
			Vector3 before = port - into * (shellLength * 0.5f + 0.025f) - fingers * Pinch;
			float on = Ease(0f, start, p) * (1f - Ease(end - span * 0.25f, end + 0.09f, p));
			Hand h = default;
			if (p < start)
			{
				h.at = Vector3.Lerp(fore, pocket, Ease(0f, start, p));
			}
			else
			{
				int i = Mathf.Min(loops - 1, (int)((p - start) / span));
				float q = (p - start - i * span) / span;
				Vector3 at = Vector3.Lerp(pocket, before, Ease(0f, 0.5f, q));
				at = Vector3.Lerp(at, inside, Ease(0.52f, 0.68f, q));
				bool last = i == loops - 1;
				float leave = last ? Ease(0.75f, 1f + 0.09f / span, q) : Ease(0.72f, 1f, q);
				at = Vector3.Lerp(at, last ? fore : pocket, leave);
				if (last)
				{
					at += new Vector3(-0.05f, 0f, 0f) * Mathf.Sin(Mathf.PI * leave);
				}
				h.at = at;
				h.shell = q < 0.67f;
				h.jolt = 0.35f * Bump(0.6f, 0.8f, q);
				h.open = 0.5f * Bump(0.68f, 0.95f, q);
			}
			// pouce en haut, dos de la main à gauche, doigts dans l'axe : l'avant-bras arrive par la gauche, jamais à travers l'arme
			Vector3 thumb = (Vector3.up - fingers * fingers.y).normalized;
			Vector3 shellBack = Vector3.Cross(fingers, thumb);
			if (shellBack.x > 0f)
			{
				shellBack = -shellBack;
			}
			h.axis = Turn(foreAxis, thumb, on);
			h.back = Turn(foreBack, shellBack, on);
			h.radius = Mathf.Lerp(foreRadius, 0.022f, on);
			h.hold = on;
			h.tilt = Ease(0f, 0.12f, p) * (1f - Ease(0.88f, 1f, p));
			if (pump)
			{
				// dernière cartouche dans le tube, la main reprend la pompe : un aller-retour l'envoie dans la chambre
				h.part = Bump(0.91f, 1f, p);
			}
			else
			{
				h.part = Ease(0.02f, 0.13f, p) * (1f - Ease(0.88f, 0.97f, p));
				h.jolt += Bump(0.95f, 1f, p);
			}
			return h;
		}
	}
}
