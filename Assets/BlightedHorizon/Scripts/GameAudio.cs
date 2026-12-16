using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	public class GameAudio : MonoBehaviour
	{
		private readonly Dictionary<string, AudioClip[]> bank = new Dictionary<string, AudioClip[]>();

		private readonly List<AudioSource> pool = new List<AudioSource>();

		private int nextSource;

		private AudioSource wind;

		private AudioSource nightDrone;

		private AudioSource nightHorror;

		private AudioSource tension;

		private AudioSource heart;

		private AudioSource birds;

		private AudioSource crickets;

		private AudioLowPassFilter windFilter;

		private float tensionLevel;

		private float hallucinationT = 8f;

		private AudioClip heartSlow;

		private AudioClip heartFast;

		public static GameAudio I { get; private set; }

		private float Sfx
		{
			get
			{
				if (!(GameManager.I != null))
				{
					return 1f;
				}
				return GameManager.I.settings.sfxVolume * GameManager.I.settings.masterVolume;
			}
		}

		private float Amb
		{
			get
			{
				if (!(GameManager.I != null))
				{
					return 1f;
				}
				return GameManager.I.settings.ambienceVolume * GameManager.I.settings.masterVolume;
			}
		}

		private float Mus
		{
			get
			{
				if (!(GameManager.I != null))
				{
					return 1f;
				}
				return GameManager.I.settings.musicVolume * GameManager.I.settings.masterVolume;
			}
		}

		public int ClipCount
		{
			get
			{
				int num = 0;
				foreach (AudioClip[] value in bank.Values)
				{
					num += value.Length;
				}
				return num;
			}
		}

		public int PlayedCount { get; private set; }

		public float AmbienceGain => Amb;

		private void Awake()
		{
			I = this;
			AudioClip[] array = Resources.LoadAll<AudioClip>("Audio");
			foreach (AudioClip audioClip in array)
			{
				string text = audioClip.name;
				int num = text.LastIndexOf('_');
				if (num > 0 && int.TryParse(text.Substring(num + 1), out var _))
				{
					text = text.Substring(0, num);
				}
				bank[text] = (bank.TryGetValue(text, out var value) ? Append(value, audioClip) : new AudioClip[1] { audioClip });
			}
			for (int j = 0; j < 24; j++)
			{
				GameObject gameObject = new GameObject("Son " + j);
				gameObject.transform.SetParent(transform, worldPositionStays: false);
				AudioSource audioSource = gameObject.AddComponent<AudioSource>();
				audioSource.playOnAwake = false;
				audioSource.dopplerLevel = 0f;
				audioSource.rolloffMode = AudioRolloffMode.Linear;
				pool.Add(audioSource);
			}
			wind = Loop("WindDay", windFilter = null);
			windFilter = wind.gameObject.AddComponent<AudioLowPassFilter>();
			windFilter.cutoffFrequency = 22000f;
			nightDrone = Loop("NightDrone", null);
			nightHorror = Loop("NightHorror", null);
			tension = Loop("Tension", null);
			birds = Loop("Birds", null);
			crickets = Loop("Crickets", null);
			heartSlow = One("HeartSlow");
			heartFast = One("HeartFast");
			heart = Loop("HeartSlow", null);
		}

		private static AudioClip[] Append(AudioClip[] a, AudioClip c)
		{
			AudioClip[] array = new AudioClip[a.Length + 1];
			a.CopyTo(array, 0);
			array[a.Length] = c;
			return array;
		}

		private AudioClip One(string key)
		{
			if (!bank.TryGetValue(key, out var value) || value.Length == 0)
			{
				return null;
			}
			return value[0];
		}

		private AudioSource Loop(string key, AudioLowPassFilter _)
		{
			GameObject gameObject = new GameObject("Boucle " + key);
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			AudioSource audioSource = gameObject.AddComponent<AudioSource>();
			audioSource.clip = One(key);
			audioSource.loop = true;
			audioSource.volume = 0f;
			audioSource.spatialBlend = 0f;
			audioSource.playOnAwake = false;
			if (audioSource.clip != null)
			{
				audioSource.Play();
				audioSource.time = Random.Range(0f, Mathf.Max(0f, audioSource.clip.length - 0.1f));
			}
			return audioSource;
		}

		public AudioSource Play(string key, Vector3 pos, float volume = 1f, float maxDistance = 30f, float pitchJitter = 0.08f, float pitch = 1f)
		{
			if (!bank.TryGetValue(key, out var value) || value.Length == 0)
			{
				return null;
			}
			AudioSource audioSource = pool[nextSource = (nextSource + 1) % pool.Count];
			audioSource.transform.position = pos;
			audioSource.clip = value[Random.Range(0, value.Length)];
			audioSource.spatialBlend = 1f;
			audioSource.minDistance = Mathf.Min(2f, maxDistance * 0.2f);
			audioSource.maxDistance = maxDistance;
			audioSource.volume = volume * Sfx;
			audioSource.pitch = pitch * (1f + Random.Range(0f - pitchJitter, pitchJitter));
			audioSource.Play();
			PlayedCount++;
			return audioSource;
		}

		public AudioSource Loop2D(string key)
		{
			if (!bank.TryGetValue(key, out var value) || value.Length == 0)
			{
				return null;
			}
			GameObject gameObject = new GameObject("Boucle " + key);
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			AudioSource audioSource = gameObject.AddComponent<AudioSource>();
			audioSource.clip = value[0];
			audioSource.loop = true;
			audioSource.volume = 0f;
			audioSource.spatialBlend = 0f;
			audioSource.Play();
			return audioSource;
		}

		public void Play2D(string key, float volume = 1f, bool music = false)
		{
			if (bank.TryGetValue(key, out var value) && value.Length != 0)
			{
				AudioSource audioSource = pool[nextSource = (nextSource + 1) % pool.Count];
				audioSource.clip = value[Random.Range(0, value.Length)];
				audioSource.spatialBlend = 0f;
				audioSource.volume = volume * (music ? Mus : Sfx);
				audioSource.pitch = 1f;
				audioSource.Play();
				PlayedCount++;
			}
		}

		public void Step(Vector3 pos, Biome biome, bool water, float volume, float range)
		{
			string text;
			if (!water)
			{
				switch (biome)
				{
				default:
					text = "Grass";
					break;
				case Biome.Arid:
				case Biome.Beach:
				case Biome.Rock:
					text = "Stone";
					break;
				case Biome.Snow:
					text = "Snow";
					break;
				}
			}
			else
			{
				text = "Water";
			}
			string key = text;
			GameManager i = GameManager.I;
			if (!water && i != null && i.InShelter(pos))
			{
				key = "Stone";
			}
			Play(key, pos, volume, range, 0.1f);
		}

		private void Update()
		{
			GameManager i = GameManager.I;
			float deltaTime = Time.deltaTime;
			PlayerController playerController = ((i != null) ? i.LocalPlayer : null);
			if (i == null || !i.Ready || playerController == null)
			{
				return;
			}
			float night = i.cycle.Night01;
			PlayerStats stats = playerController.Stats;
			bool flag = i.InShelter(playerController.transform.position);
			bool isDead = stats.IsDead;
			float num = ((stats.CurrentBiome == Biome.Snow) ? 1.4f : 1f);
			Fade(wind, 0.42f * (1f - night * 0.6f) * num * Amb, deltaTime, 0.5f);
			windFilter.cutoffFrequency = Mathf.Lerp(windFilter.cutoffFrequency, flag ? 700f : 22000f, deltaTime * 3f);
			Fade(nightDrone, night * 0.55f * Amb, deltaTime, 0.3f);
			Fade(nightHorror, night * 0.38f * Amb, deltaTime, 0.3f);
			float num2 = ((Weather.I != null) ? Weather.I.Rain : 0f);
			float num3 = ((stats.CurrentBiome == Biome.Forest || stats.CurrentBiome == Biome.Prairie || stats.CurrentBiome == Biome.Marsh) ? 1f : 0.35f);
			if (birds != null)
			{
				Fade(birds, (1f - night) * num3 * (flag ? 0.25f : 1f) * (1f - num2) * 0.32f * Amb, deltaTime, 0.4f);
			}
			if (crickets != null)
			{
				Fade(crickets, night * num3 * (flag ? 0.3f : 1f) * (1f - num2) * 0.26f * Amb, deltaTime, 0.4f);
			}
			int num4 = 0;
			foreach (Infected item in Infected.All)
			{
				if (item.IsChasing && Vector3.Distance(item.transform.position, playerController.transform.position) < 35f)
				{
					num4++;
				}
			}
			ref float reference = ref tensionLevel;
			float current2 = tensionLevel;
			float target;
			if (isDead)
			{
				target = 0f;
			}
			else
			{
				target = ((num4 > 0) ? Mathf.Min(1f, 0.55f + (float)num4 * 0.15f) : 0f);
			}
			reference = Mathf.MoveTowards(current2, target, deltaTime * ((num4 > 0) ? 0.9f : 0.18f));
			Fade(tension, tensionLevel * 0.6f * Mus, deltaTime, 4f);
			AudioClip audioClip = ((stats.stress > 80f) ? heartFast : heartSlow);
			if (heart.clip != audioClip && audioClip != null)
			{
				heart.clip = audioClip;
				heart.Play();
			}
			Fade(heart, isDead ? 0f : (Mathf.InverseLerp(55f, 85f, stats.stress) * 0.9f * Sfx), deltaTime, 1.5f);
			if (stats.infection >= 75f && !isDead)
			{
				hallucinationT -= deltaTime;
				if (hallucinationT <= 0f)
				{
					hallucinationT = Random.Range(5f, 12f);
					Vector3 pos = playerController.transform.position + Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward * Random.Range(3f, 8f);
					Play((Random.value < 0.5f) ? "Moan" : "Ghoul", pos, 0.6f, 15f, 0.2f, 0.85f);
				}
			}
		}

		private static void Fade(AudioSource s, float target, float dt, float speed)
		{
			if (!(s == null) && !(s.clip == null))
			{
				s.volume = Mathf.MoveTowards(s.volume, Mathf.Clamp01(target), dt * speed);
			}
		}
	}
}
