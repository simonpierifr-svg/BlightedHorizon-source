using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	/// <summary>Étoiles, Voie lactée et lune : un dôme dessiné autour de la caméra principale quand la nuit tombe.</summary>
	public class NightSky : MonoBehaviour
	{
		private static readonly int MoonDir = Shader.PropertyToID("_MoonDir");
		private static readonly int Nuit = Shader.PropertyToID("_Nuit");
		private static readonly int Clair = Shader.PropertyToID("_Clair");
		private static readonly int Tour = Shader.PropertyToID("_Tour");

		private static readonly int Nits = Shader.PropertyToID("_Nits");

		private Material material;
		private Mesh dome;

		private void LateUpdate()
		{
			DayNightCycle cycle = DayNightCycle.Instance;
			Camera camera = Camera.main;
			if (Kenney.On || cycle == null || camera == null || cycle.Night01 < 0.03f)
			{
				return;
			}
			if (material == null)
			{
				Shader shader = Resources.Load<Shader>("Shaders/CielNuit");
				if (shader == null)
				{
					enabled = false;
					return;
				}
				material = new Material(shader);
				material.SetTexture("_NoiseMap", FlameNoise.Texture());
				dome = Dome();
			}
			material.SetVector(MoonDir, cycle.MoonDirection);
			material.SetFloat(Nuit, cycle.Night01 * cycle.Night01);
			material.SetFloat(Nits, ReglagesLumiere.Valeurs.etoiles);
			material.SetFloat(Clair, Mathf.Clamp01(1f - Mathf.Max(cycle.weatherCloud * 1.15f, cycle.weatherFog)));
			material.SetFloat(Tour, (cycle.day * 0.35f) + cycle.NightProgress * 0.9f);
			RenderParams rp = new RenderParams(material)
			{
				camera = camera,
				worldBounds = new Bounds(camera.transform.position, Vector3.one * 400f),
				shadowCastingMode = ShadowCastingMode.Off,
				receiveShadows = false,
				lightProbeUsage = LightProbeUsage.Off
			};
			Graphics.RenderMesh(in rp, dome, 0, Matrix4x4.identity);
		}

		private void OnDestroy()
		{
			Destroy(material);
			Destroy(dome);
		}

		// boîte unité subdivisée : assez pour interpoler la direction sans déformation visible (elle est normalisée par pixel)
		private static Mesh Dome()
		{
			Mesh mesh = new Mesh { name = "Dôme de nuit" };
			mesh.vertices = new[]
			{
				new Vector3(-1f, -1f, -1f), new Vector3(1f, -1f, -1f), new Vector3(1f, 1f, -1f), new Vector3(-1f, 1f, -1f),
				new Vector3(-1f, -1f, 1f), new Vector3(1f, -1f, 1f), new Vector3(1f, 1f, 1f), new Vector3(-1f, 1f, 1f)
			};
			mesh.triangles = new[]
			{
				0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7, 0, 1, 5, 0, 5, 4, 3, 7, 6, 3, 6, 2, 0, 4, 7, 0, 7, 3, 1, 2, 6, 1, 6, 5
			};
			mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
			return mesh;
		}
	}
}
