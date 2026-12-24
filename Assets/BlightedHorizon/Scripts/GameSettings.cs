using UnityEngine;

namespace BlightedHorizon
{
	[CreateAssetMenu(menuName = "Blighted Horizon/Réglages de jeu", fileName = "Reglages")]
	public class GameSettings : ScriptableObject
	{
		[Header("Besoins vitaux (par seconde)")]
		public float hungerPerSec = 1f / 22f;

		public float thirstPerSec = 1f / 15f;

		public float starveDamage = 0.5f;

		public float thirstDamage = 0.8f;

		public float staminaDrain = 11f;

		public float staminaRegen = 8f;

		public float startHunger = 70f;

		public float startThirst = 60f;

		[Header("Nage (mètres et mètres par seconde)")]
		public float swimSpeed = 1.5f;

		public float swimSprint = 2.7f;

		public float swimVertical = 1.4f;

		[Tooltip("Hauteur des yeux au-dessus de l'eau en surface.")]
		public float swimEye = 0.16f;

		[Tooltip("Profondeur d'eau à partir de laquelle on nage.")]
		public float swimDepth = 1.3f;

		[Tooltip("Hauteur maximale d'un quai qu'on peut escalader depuis l'eau, au-dessus des pieds.")]
		public float swimClimb = 2.3f;

		[Header("Bruit : portée en mètres")]
		public float noiseCrouch = 2f;

		public float noiseWalk = 6f;

		public float noiseRun = 12f;

		public float noiseSearch = 4f;

		public float noiseMelee = 8f;

		public float noiseBuild = 25f;

		public float noisePistol = 60f;

		[Header("Armes")]
		public float pipeDamage = 35f;

		public float pipeRange = 2.4f;

		public float pipeCooldown = 0.7f;

		public float fistDamage = 12f;

		public float pistolDamage = 50f;

		public float pistolCooldown = 0.5f;

		public int pipeDurability = 40;

		[Header("Infectés")]
		public float biteDamage = 12f;

		public float biteInfection = 8f;

		public float walkerHealth = 100f;

		public float walkerSpeedDay = 1.3f;

		public float walkerSpeedNight = 2.3f;

		public float runnerHealth = 60f;

		public float runnerSpeed = 4.8f;

		public float sightDay = 16f;

		public float sightNight = 9f;

		public int ambientDay = 5;

		public int ambientNight = 9;

		public int ambientNearPlace = 6;

		public int maxInfected = 40;

		[Header("Horde de nuit")]
		public int waveBase = 3;

		public int wavePerDay = 2;

		public int waveMax = 28;

		[Header("Joueurs contre joueurs et raids")]
		[Tooltip("Les joueurs peuvent se blesser entre eux et détruire les bases des autres.")]
		public bool pvp = true;

		[Header("Hordes")]
		[Tooltip("Première nuit de horde, puis une horde toutes les N nuits, de plus en plus grosse.")]
		public int hordeFirstDay = 3;

		[Header("Hordes")]
		[Tooltip("Première nuit de horde, puis une horde toutes les N nuits, de plus en plus grosse.")]
		public int hordeEvery = 3;

		[Header("Hordes")]
		[Tooltip("Première nuit de horde, puis une horde toutes les N nuits, de plus en plus grosse.")]
		public int hordeBase = 18;

		[Header("Hordes")]
		[Tooltip("Première nuit de horde, puis une horde toutes les N nuits, de plus en plus grosse.")]
		public int hordeGrowth = 10;

		[Header("Hordes")]
		[Tooltip("Première nuit de horde, puis une horde toutes les N nuits, de plus en plus grosse.")]
		public int hordeMax = 70;

		[Header("Barricades")]
		public int barricadeWoodCost = 2;

		public float barricadeHealthPerBuild = 60f;

		public float barricadeMaxHealth = 180f;

		public float infectedBarricadeDamage = 12f;

		[Header("Objets")]
		public float foodValue = 35f;

		public float waterValue = 40f;

		public float bandageValue = 35f;

		public float inhibitorValue = 30f;

		public int startWood = 4;

		public int startFood = 1;

		public int startWater = 1;

		public int startBandage = 1;

		public int startAmmo = 2;

		[Header("Volumes (0 à 1)")]
		[Range(0f, 1f)]
		public float masterVolume = 1f;

		[Range(0f, 1f)]
		public float sfxVolume = 1f;

		[Range(0f, 1f)]
		public float ambienceVolume = 0.8f;

		[Range(0f, 1f)]
		public float musicVolume = 0.7f;
	}
}
