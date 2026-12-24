using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
	/// <summary>Hauteur réelle de la mer, vagues comprises (0 tant que la carte graphique n'a pas répondu).</summary>
	public static class Sea
	{
		private static WaterSurface surf;

		private static float next;

		private static Vector3 candidate;

		public static float Height(Vector3 p)
		{
			if (surf == null)
			{
				if (Time.unscaledTime < next)
				{
					return 0f;
				}
				next = Time.unscaledTime + 2f;
				surf = Object.FindAnyObjectByType<WaterSurface>();
				if (surf == null)
				{
					return 0f;
				}
				surf.scriptInteractions = true;
				candidate = p;
			}
			WaterSearchParameters wsp = new WaterSearchParameters
			{
				startPositionWS = candidate,
				targetPositionWS = p,
				error = 0.02f,
				maxIterations = 6
			};
			if (!surf.ProjectPointOnWaterSurface(wsp, out var wsr))
			{
				return 0f;
			}
			candidate = wsr.candidateLocationWS;
			float y = wsr.projectedPositionWS.y;
			return float.IsNaN(y) ? 0f : Mathf.Clamp(y, -1.6f, 1.6f);
		}
	}

	/// <summary>
	/// Nage du joueur local : inertie de l'eau, brassées, plongée et remontée. Le déplacement lui-même reste
	/// fait par PlayerController ; les valeurs réglables sont dans GameSettings.
	/// </summary>
	public class Swimmer
	{
		/// <summary>Hauteur des yeux au-dessus des pieds pendant la nage.</summary>
		public const float Eye = 1f;

		public Vector3 vel;

		/// <summary>Sous la surface parce que le joueur l'a voulu.</summary>
		public bool diving;

		/// <summary>Avancement de la brassée en cours, 0 à 1.</summary>
		public float phase;

		/// <summary>0 : sur place, 1 : nage.</summary>
		public float power;

		/// <summary>0 : brasse, 1 : crawl (nage rapide en surface).</summary>
		public float crawl;

		/// <summary>Hauteur de l'eau autour du nageur, vagues lissées.</summary>
		public float water;

		private int strokes;

		private float bubbleT;

		private float splashT;

		private static bool told;

		public void Enter(Vector3 velocity, Vector3 pos)
		{
			vel = velocity;
			diving = false;
			phase = 0.55f;
			power = 0f;
			crawl = 0f;
			water = Sea.Height(pos);
			float hit = Mathf.Clamp01((-velocity.y - 1.5f) / 11f);
			Vector3 at = new Vector3(pos.x, water, pos.z);
			Fx.Splash(at + new Vector3(velocity.x, 0f, velocity.z) * 0.12f, 0.25f + 0.75f * hit);
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Water", at, 0.45f + 0.55f * hit, 18f + 22f * hit, 0.05f, 0.95f - 0.3f * hit);
				if (hit > 0.25f)
				{
					GameAudio.I.Play("Water", at, hit, 40f, 0.05f, 0.55f);
				}
			}
			if (hit > 0.2f)
			{
				GameInput.Rumble(0.25f + 0.5f * hit, 0.2f, 0.18f);
			}
			if (!told && GameHud.I != null)
			{
				told = true;
				GameHud.I.Toast(GameInput.UsingPad
					? ("NAGE : " + GameInput.South + " remonter, " + GameInput.East + " plonger. Face à un quai : avance avec " + GameInput.South)
					: "NAGE : Espace remonter, C plonger. Face à un quai : avance avec Espace", 6f);
			}
		}

		/// <summary>Vitesse voulue pour cette image. eye : hauteur des yeux ; move : stick gauche ou ZQSD.</summary>
		public Vector3 Tick(float dt, GameSettings s, Vector2 move, float yaw, float pitch, bool up, bool down, bool sprint, float factor, Vector3 pos)
		{
			float eye = pos.y + Eye;
			water = Mathf.Lerp(water, Sea.Height(pos), 1f - Mathf.Exp(-7f * dt));
			bool moving = move.sqrMagnitude > 0.0025f;
			bool wantDown = down || (move.y > 0.3f && pitch > 38f);
			if (!diving && wantDown && eye < water + s.swimEye + 0.25f)
			{
				diving = true;
				vel.y -= 0.9f;
				Sound(pos, 0.5f, 0.75f);
				Fx.Splash(new Vector3(pos.x, water, pos.z), 0.2f);
			}
			else if (diving && !wantDown && eye > water - 0.06f)
			{
				diving = false;
				Sound(pos, 0.55f, 1.05f);
				Fx.Splash(new Vector3(pos.x, water, pos.z), 0.25f);
			}
			power = Mathf.MoveTowards(power, moving ? 1f : 0f, dt * 2.5f);
			crawl = Mathf.MoveTowards(crawl, (sprint && !diving) ? 1f : 0f, dt * 2f);
			phase += dt * Mathf.Lerp(0.5f, sprint ? 0.95f : 0.68f, power);
			// brasse : on avance quand les bras tirent puis quand les jambes poussent ; crawl : poussée presque continue
			float pull = Mathf.Max(0f, Mathf.Sin((Mathf.Repeat(phase, 1f) - 0.12f) * Mathf.PI / 0.62f)) * ((Mathf.Repeat(phase, 1f) > 0.12f && Mathf.Repeat(phase, 1f) < 0.74f) ? 1f : 0f);
			float thrust = Mathf.Lerp(0.62f + 0.85f * pull, 1f + 0.12f * Mathf.Sin(phase * Mathf.PI * 4f), crawl);
			Vector3 stick = Vector3.ClampMagnitude(new Vector3(move.x * 0.75f, 0f, (move.y < 0f) ? (move.y * 0.6f) : move.y), 1f);
			Vector3 want = Quaternion.Euler(diving ? pitch : 0f, yaw, 0f) * stick * ((sprint ? s.swimSprint : s.swimSpeed) * factor * thrust);
			float drag = 1f - Mathf.Exp(-2.4f * dt);
			vel.x = Mathf.Lerp(vel.x, want.x, drag);
			vel.z = Mathf.Lerp(vel.z, want.z, drag);
			if (diving)
			{
				float y = want.y + (up ? s.swimVertical : (down ? (0f - s.swimVertical) : (moving ? 0.1f : 0.4f)));
				vel.y = Mathf.Lerp(vel.y, y, drag);
			}
			else
			{
				// flotte : le corps revient à la surface et suit la vague
				float gap = water + s.swimEye - eye;
				if (gap < -0.35f)
				{
					vel.y -= 14f * dt;
				}
				else
				{
					vel.y = Mathf.Lerp(vel.y, Mathf.Clamp(gap * 5f, -2f, 2.1f), 1f - Mathf.Exp((gap > 0.4f ? -3.2f : -7f) * dt));
				}
			}
			bool under = eye < water - 0.02f;
			int n = Mathf.FloorToInt(phase * ((crawl > 0.5f) ? 2f : 1f) + 0.7f);
			if (n != strokes)
			{
				strokes = n;
				if (power > 0.4f)
				{
					Sound(pos, under ? 0.12f : (sprint ? 0.42f : 0.22f), under ? 0.6f : 1f);
					if (!under)
					{
						NoiseSystem.Emit(pos, sprint ? s.noiseRun : s.noiseSearch);
						Vector3 side = Quaternion.Euler(0f, yaw, 0f) * new Vector3((crawl > 0.5f) ? ((n % 2 == 0) ? 0.22f : -0.22f) : 0f, 0f, 0.75f);
						Fx.Splash(new Vector3(pos.x, water, pos.z) + side, 0.03f + 0.13f * crawl);
					}
				}
			}
			bubbleT -= dt;
			if (under && bubbleT <= 0f)
			{
				bubbleT = Random.Range(1.6f, 3f);
				Fx.Bubbles(new Vector3(pos.x, eye - 0.12f, pos.z) + Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward * 0.35f, 9);
			}
			return vel;
		}

		private static void Sound(Vector3 pos, float volume, float pitch)
		{
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Water", pos, volume, 16f, 0.12f, pitch);
			}
		}
	}
}
