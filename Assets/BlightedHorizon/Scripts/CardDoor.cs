using UnityEngine;

namespace BlightedHorizon
{
	public class CardDoor : MonoBehaviour
	{
		public int index;

		public int level;

		public Transform reader;

		public Light lamp;

		private float openUntil = -1f;

		private float poweredUntil = -1f;

		private float slide;

		private Vector3 closedPos;

		private bool init;

		public bool Open => Time.time < openUntil;

		public bool Powered
		{
			get
			{
				if (level != 1)
				{
					return Time.time < poweredUntil;
				}
				return true;
			}
		}

		public static Color LevelColor(int l)
		{
			return l switch
			{
				2 => new Color(0.3f, 0.55f, 1f), 
				1 => new Color(0.25f, 0.95f, 0.35f), 
				_ => new Color(1f, 0.25f, 0.2f), 
			};
		}

		public static string CardFor(int l)
		{
			return l switch
			{
				2 => "carte_bleue", 
				1 => "carte_verte", 
				_ => "carte_rouge", 
			};
		}

		public static string ColorName(int l)
		{
			return l switch
			{
				2 => "bleue", 
				1 => "verte", 
				_ => "rouge", 
			};
		}

		public void SetOpen(float seconds)
		{
			openUntil = Time.time + seconds;
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Empty", transform.position, 1f, 15f, 0.05f, 1.6f);
				GameAudio.I.Play("Bang", transform.position, 0.5f, 25f, 0.05f, 0.6f);
			}
		}

		public void SetPowered(float seconds)
		{
			poweredUntil = Time.time + seconds;
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("Empty", transform.position, 0.8f, 12f, 0.05f, 2f);
			}
		}

		private void Update()
		{
			if (Application.isPlaying)
			{
				if (!init)
				{
					init = true;
					closedPos = transform.position;
				}
				slide = Mathf.MoveTowards(slide, Open ? 1f : 0f, Time.deltaTime * 0.8f);
				transform.position = closedPos + transform.right * slide * 1.55f;
				if (lamp != null)
				{
					Light light = lamp;
					Color color;
					if (Open)
					{
						color = Color.white;
					}
					else
					{
						color = (Powered ? LevelColor(level) : new Color(1f, 0.5f, 0.1f));
					}
					light.color = color;
					lamp.intensity = ((Powered || Open) ? 120f : (60f * ((Mathf.Sin(Time.time * 6f) > 0f) ? 1f : 0.1f)));
				}
			}
		}
	}
}
