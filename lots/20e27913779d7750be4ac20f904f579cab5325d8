using UnityEngine;

namespace BlightedHorizon
{
	/// <summary>
	/// Mouvements physiques des mains en vue à la 1re personne : ressorts amortis entraînés par le regard,
	/// les déplacements, le saut et l'atterrissage, avec un poids propre à l'objet tenu (une masse traîne,
	/// un couteau suit le regard) et une respiration qui s'accélère quand l'endurance baisse.
	/// Calcul pur, sans dépendance à la scène : testable.
	/// </summary>
	public class HandMotion
	{
		/// <summary>Ressort amorti 3D, intégré par petits pas pour rester stable même à faible fréquence d'image.</summary>
		public struct Spring
		{
			public Vector3 x;
			public Vector3 v;

			public void Step(Vector3 target, float freq, float damping, float dt)
			{
				float w = 2f * Mathf.PI * freq;
				float k = w * w;
				float c = 2f * damping * w;
				int n = Mathf.Clamp(Mathf.CeilToInt(dt * 240f), 1, 24);
				float h = dt / n;
				for (int i = 0; i < n; i++)
				{
					Vector3 a = -k * (x - target) - c * v;
					v += a * h;
					x += v * h;
				}
			}

			public void Kick(Vector3 dv)
			{
				v += dv;
			}
		}

		/// <summary>Poids ressenti (0 = très léger, 1 = très lourd) d'après l'objet.</summary>
		public static float Weight(string id, ItemKind kind)
		{
			switch (id)
			{
			case "masse":
				return 1f;
			case "fusil_assaut":
			case "fusil_a_pompe":
			case "fusil_pompe":
			case "fusil_chasse":
				return 0.8f;
			case "fusil_artisanal":
			case "pioche":
			case "pioche_pierre":
			case "batte":
			case "lance":
			case "marteau":
			case "pied_de_biche":
			case "arbalete":
				return 0.6f;
			case "hachette":
			case "hache_pierre":
			case "machette":
			case "pm":
			case "arc":
			case "canne_peche":
				return 0.45f;
			case "pistolet":
			case "revolver":
			case "torche":
				return 0.3f;
			}
			switch (kind)
			{
			case ItemKind.Melee:
				return 0.4f;
			case ItemKind.Tool:
			case ItemKind.Hammer:
				return 0.45f;
			case ItemKind.Gun:
				return 0.55f;
			case ItemKind.Throwable:
				return 0.25f;
			default:
				return 0.15f;
			}
		}

		public float weight = 0.3f;

		/// <summary>Réglage « balancement de la tête » : désactivé, les pas sont très atténués.</summary>
		public bool headBob = true;

		private Spring look;

		private Spring move;

		private Spring tilt;

		private Vector3 lastVel;

		private bool wasGrounded = true;

		private float breathT;

		private float stepT;

		/// <summary>Décalage de position (repère de la caméra).</summary>
		public Vector3 Position { get; private set; }

		/// <summary>Rotation additionnelle (repère de la caméra).</summary>
		public Quaternion Rotation { get; private set; } = Quaternion.identity;

		/// <param name="lookDelta">rotation de la vue cette image, en degrés (x = lacet, y = tangage)</param>
		/// <param name="localVel">vitesse du joueur dans le repère de la caméra (m/s)</param>
		/// <param name="bobPhase">phase de pas (radians, avance avec la distance parcourue)</param>
		/// <param name="bobAmp">amplitude de pas 0..1 (0 à l'arrêt, 1 en course)</param>
		/// <param name="stamina01">endurance 0..1</param>
		/// <param name="steady">0..1 : 1 en visée (mouvements fortement réduits)</param>
		public void Update(float dt, Vector2 lookDelta, Vector3 localVel, bool grounded, float landImpact, float bobPhase, float bobAmp, float stamina01, float steady)
		{
			if (dt <= 0f)
			{
				return;
			}
			dt = Mathf.Min(dt, 0.1f);
			float heavy = Mathf.Clamp01(weight);
			// un objet lourd répond plus lentement et dépasse davantage sa position
			float freq = Mathf.Lerp(7.5f, 4.2f, heavy);
			float damp = Mathf.Lerp(0.62f, 0.48f, heavy);
			float lag = Mathf.Lerp(0.6f, 1.25f, heavy) * (1f - 0.8f * steady);
			// regard : l'objet traîne derrière la vue (rotation opposée), puis rattrape avec un léger dépassement
			Vector2 rate = lookDelta / dt;
			Vector3 lookTarget = new Vector3(Mathf.Clamp(rate.y * 0.012f, -5f, 5f), Mathf.Clamp(-rate.x * 0.012f, -6f, 6f), Mathf.Clamp(rate.x * 0.008f, -4f, 4f)) * lag;
			look.Step(lookTarget, freq, damp, dt);
			// déplacement : l'objet est poussé à l'opposé de l'accélération (démarrage, arrêt, pas de côté)
			Vector3 accel = (localVel - lastVel) / dt;
			lastVel = localVel;
			accel = Vector3.ClampMagnitude(accel, 40f);
			Vector3 moveTarget = new Vector3(-localVel.x * 0.004f, 0f, -Mathf.Max(0f, localVel.z) * 0.0025f) * lag;
			move.Step(moveTarget, freq * 0.8f, damp, dt);
			move.Kick(new Vector3(-accel.x, -accel.y * 0.6f, -accel.z) * 0.00045f * lag * dt * 60f);
			// pas de côté : l'objet s'incline dans le sens opposé, comme un poignet qui encaisse l'inertie
			tilt.Step(new Vector3(0f, 0f, Mathf.Clamp(-localVel.x * 0.9f, -5f, 5f) * lag), freq * 0.7f, damp, dt);
			// décollage : l'objet monte un peu par inertie ; atterrissage : il plonge selon la violence du choc
			if (wasGrounded && !grounded)
			{
				move.Kick(new Vector3(0f, -0.06f, 0f) * lag);
			}
			if (!wasGrounded && grounded)
			{
				move.Kick(new Vector3(0f, -Mathf.Lerp(0.25f, 0.9f, Mathf.Clamp01(landImpact / 0.45f)), 0.05f) * lag);
				look.Kick(new Vector3(Mathf.Lerp(30f, 110f, Mathf.Clamp01(landImpact / 0.45f)), 0f, 0f) * lag);
			}
			wasGrounded = grounded;
			// pas : trajectoire en huit (gauche-droite à chaque pas, vers le bas à chaque appui), roulis synchronisé
			stepT = Mathf.Lerp(stepT, bobAmp, dt * 6f);
			float a = stepT * Mathf.Lerp(1f, 0.75f, heavy) * (1f - 0.85f * steady) * (headBob ? 1f : 0.35f);
			Vector3 stepPos = new Vector3(Mathf.Sin(bobPhase) * 0.011f, -Mathf.Abs(Mathf.Cos(bobPhase)) * 0.012f + 0.006f, 0f) * a;
			Vector3 stepRot = new Vector3(Mathf.Abs(Mathf.Cos(bobPhase)) * 1.2f, Mathf.Sin(bobPhase) * 0.8f, Mathf.Sin(bobPhase) * 1.4f) * a;
			// respiration : lente au repos, rapide et ample quand on est à bout de souffle
			float tired = 1f - Mathf.Clamp01(stamina01);
			breathT += dt * Mathf.Lerp(1.4f, 3.6f, tired * tired);
			float b = Mathf.Lerp(1f, 3.2f, tired * tired) * (1f - 0.6f * steady) * (1f - 0.7f * stepT);
			Vector3 breathPos = new Vector3(Mathf.Sin(breathT * 0.5f) * 0.0012f, Mathf.Sin(breathT) * 0.0022f, 0f) * b;
			Vector3 breathRot = new Vector3(Mathf.Sin(breathT) * 0.35f, Mathf.Sin(breathT * 0.5f) * 0.25f, 0f) * b;
			Vector3 lp = new Vector3(look.x.y * 0.0012f, -look.x.x * 0.0012f, 0f);
			Position = move.x + lp + stepPos + breathPos;
			Vector3 e = look.x + tilt.x + stepRot + breathRot;
			Rotation = Quaternion.Euler(e.x, e.y, e.z);
		}

		/// <summary>Sortie d'un objet : il monte du bas de l'écran, plus lentement s'il est lourd.</summary>
		public void Draw()
		{
			move.x = new Vector3(0.02f, -0.16f, -0.05f);
			move.v = Vector3.zero;
			look.x = new Vector3(32f, -6f, 10f);
			look.v = Vector3.zero;
		}

		/// <summary>Contact d'une frappe : l'outil rebondit vers l'arrière et le haut (amorti par le poids).</summary>
		public void Impact(float k)
		{
			float m = Mathf.Lerp(1.2f, 0.7f, Mathf.Clamp01(weight));
			move.Kick(new Vector3(0f, 0.04f, -0.5f) * k * m);
			look.Kick(new Vector3(-140f, 0f, 35f) * k * m);
		}

		/// <summary>Recul d'un tir : relèvement du canon et poussée vers l'épaule, retour par le ressort.</summary>
		public void Recoil(float flip, float push, float side)
		{
			move.Kick(new Vector3(0f, push * 0.08f, -push));
			look.Kick(new Vector3(-flip, side * flip * 0.4f, side * flip * 0.6f));
		}

		public void Reset()
		{
			look = default;
			move = default;
			tilt = default;
			lastVel = Vector3.zero;
		}
	}
}
