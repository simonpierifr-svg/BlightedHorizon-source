using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
	/// Intérieurs des bâtiments réalistes : sous un plafond, la lumière indirecte du ciel est fortement atténuée
	/// (la pièce n'est éclairée que par les fenêtres et les portes), et l'exposition s'adapte comme un œil.
	/// Un seul volume global dont le poids suit la position de la caméra : pas de collider, rien ne gêne les tirs.
	public class InteriorAmbience : MonoBehaviour
	{
		private const float Cell = 32f;

		private const float Blend = 0.8f;

		private readonly List<Bounds> boxes = new List<Bounds>();

		private readonly Dictionary<long, List<int>> grid = new Dictionary<long, List<int>>();

		private Volume volume;

		private VolumeProfile profile;

		private static long Key(int cx, int cz)
		{
			return ((long)cx << 32) ^ (uint)cz;
		}

		public void Add(Bounds b)
		{
			int item = boxes.Count;
			boxes.Add(b);
			int num = Mathf.FloorToInt((b.min.x - Blend) / Cell);
			int num2 = Mathf.FloorToInt((b.max.x + Blend) / Cell);
			int num3 = Mathf.FloorToInt((b.min.z - Blend) / Cell);
			int num4 = Mathf.FloorToInt((b.max.z + Blend) / Cell);
			for (int i = num; i <= num2; i++)
			{
				for (int j = num3; j <= num4; j++)
				{
					long key = Key(i, j);
					if (!grid.TryGetValue(key, out var value))
					{
						value = (grid[key] = new List<int>());
					}
					value.Add(item);
				}
			}
		}

		private void Awake()
		{
			volume = base.gameObject.AddComponent<Volume>();
			volume.isGlobal = true;
			volume.priority = 55f; // au-dessus des réglages globaux (50), sous le flou des menus (60)
			volume.weight = 0f;
			volume.enabled = false;
			profile = ScriptableObject.CreateInstance<VolumeProfile>();
			profile.name = "Intérieurs";
			IndirectLightingController indirectLightingController = profile.Add<IndirectLightingController>(overrides: true);
			indirectLightingController.indirectDiffuseLightingMultiplier.Override(0.3f);
			indirectLightingController.reflectionLightingMultiplier.Override(0.35f);
			// la lumière renvoyée par les murs et le sol est plus chaude que le ciel bleu qui entre
			profile.Add<WhiteBalance>(overrides: true).temperature.Override(22f);
			// filtre chaud seul (sans toucher à l'exposition ni au contraste réglés globalement)
			profile.Add<ColorAdjustments>().colorFilter.Override(new Color(1f, 0.93f, 0.84f));
			volume.sharedProfile = profile;
		}

		private void LateUpdate()
		{
			Camera main = Camera.main;
			if (main == null)
			{
				return;
			}
			Vector3 position = main.transform.position;
			float num = 0f;
			if (grid.TryGetValue(Key(Mathf.FloorToInt(position.x / Cell), Mathf.FloorToInt(position.z / Cell)), out var value))
			{
				foreach (int item in value)
				{
					float num2 = Mathf.Sqrt(boxes[item].SqrDistance(position));
					num = Mathf.Max(num, 1f - num2 / Blend);
				}
			}
			volume.weight = num;
			volume.enabled = num > 0.001f;
		}

		private void OnDestroy()
		{
			if (profile != null)
			{
				Object.Destroy(profile);
			}
		}
	}
}
