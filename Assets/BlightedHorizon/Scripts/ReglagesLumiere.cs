using System;
using System.Globalization;
using UnityEngine;

namespace BlightedHorizon
{
	/// <summary>Toutes les valeurs de lumière du style réaliste, réglables dans l'éditeur (Resources/Reglages/Lumiere).</summary>
	[CreateAssetMenu(menuName = "Blighted Horizon/Réglages de lumière")]
	public class ReglagesLumiere : ScriptableObject
	{
		[Header("Jour (lux)")]
		public float soleil = 110000f;
		public float cielJour = 9000f;
		[Header("Nuit (lux)")]
		public float lune = 0.5f;
		public float cielNuit = 0.06f;
		[Tooltip("Luminance de référence des étoiles et de la lune (nits)")]
		public float etoiles = 0.12f;
		[Header("Exposition automatique (EV100)")]
		public float expositionMinJour = 3f;
		public float expositionMinNuit = -0.5f;
		public float expositionMax = 15.5f;
		[Header("Image")]
		public float compensation = 0.1f;
		public float contraste = 18f;
		public float saturation = -4f;
		public float temperature = 4f;
		public float teinte = 0f;
		public float vignettage = 0.16f;
		public Vector4 ombres = new Vector4(0.98f, 0.98f, 1.04f, -0.03f);

		private static ReglagesLumiere valeurs;

		public static ReglagesLumiere Valeurs
		{
			get
			{
				if (valeurs == null)
				{
					valeurs = Resources.Load<ReglagesLumiere>("Reglages/Lumiere");
					valeurs = valeurs != null ? Instantiate(valeurs) : CreateInstance<ReglagesLumiere>();
					Essai(valeurs);
				}
				return valeurs;
			}
		}

		// essais sans recompiler : BH_LUMIERE="cielJour=8000,contraste=20" (sans effet si la variable n'existe pas)
		private static void Essai(ReglagesLumiere r)
		{
			string texte = Environment.GetEnvironmentVariable("BH_LUMIERE");
			if (string.IsNullOrEmpty(texte))
			{
				return;
			}
			foreach (string bout in texte.Split(','))
			{
				string[] kv = bout.Split('=');
				System.Reflection.FieldInfo f = (kv.Length == 2) ? typeof(ReglagesLumiere).GetField(kv[0].Trim()) : null;
				if (f != null && f.FieldType == typeof(float) && float.TryParse(kv[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
				{
					f.SetValue(r, v);
				}
			}
		}
	}
}
