using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	/// <summary>Pose d'une main sur un objet : recul de la paume (m), pouce (0 ouvert, 1 fermé) et angle de chaque phalange (degrés).</summary>
	[Serializable]
	public class HandPose
	{
		public float palm;
		public float thumb = 0.5f;
		// index relevé vers la détente (degrés, vers le pouce)
		public float lift;
		// index, majeur, annulaire, auriculaire × trois phalanges
		public float[] bend = new float[12];
	}

	/// <summary>
	/// Doigts réglés objet par objet : chaque phalange se referme jusqu'à toucher le vrai maillage (HandGrip.Fit).
	/// Calculé une fois par la planche de contrôle (-regler-doigts), puis simplement relu en jeu.
	/// </summary>
	public class HandPoses : ScriptableObject
	{
		[Serializable]
		public class Entry
		{
			public string id;
			public bool hasLeft;
			public HandPose right = new HandPose();
			public HandPose left = new HandPose();
		}

		public List<Entry> entries = new List<Entry>();

		private static HandPoses loaded;

		public static Entry For(string id)
		{
			if (loaded == null)
			{
				loaded = Resources.Load<HandPoses>("Prises/DoigtsParObjet");
				if (loaded == null)
				{
					return null;
				}
			}
			foreach (Entry e in loaded.entries)
			{
				if (e.id == id)
				{
					return e;
				}
			}
			return null;
		}
	}
}
