using System.Collections.Generic;
using UnityEngine;

namespace BlightedHorizon
{
	/// <summary>
	/// Vent sur la végétation : remplace le shader HDRP/Lit des matériaux d'herbe, de buissons et d'arbres
	/// par BlightedHorizon/LitVent (même rendu, sommets déplacés par le vent). Sans ce shader, rien ne change.
	/// </summary>
	public static class Vent
	{
		private static readonly Dictionary<string, Material> clones = new Dictionary<string, Material>();

		private static readonly HashSet<string> keywordSets = new HashSet<string>();

		private static readonly int GlobalId = UnityEngine.Shader.PropertyToID("_VentGlobal");

		private static Shader shader;

		private static bool tried;

		private static float gustSeed = 0.37f;

		public static bool On => WindShader != null;

		private static Shader WindShader
		{
			get
			{
				if (!tried)
				{
					tried = true;
					Material material = Resources.Load<Material>("Materiaux/vent/vent_a");
					shader = (material != null && material.shader != null && material.shader.isSupported) ? material.shader : null;
					if (shader != null)
					{
						SetGlobal(0.3f, 0f);
					}
				}
				return shader;
			}
		}

		/// <summary>Force du vent selon la météo (0 calme, 1 tempête).</summary>
		public static void SetGlobal(float storm, float time)
		{
			float a = 0.55f + Mathf.Sin(time * 0.0031f + gustSeed) * 0.25f;
			Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
			float strength = Mathf.Lerp(0.8f, 2.2f, Mathf.Clamp01(storm));
			float gust = Mathf.Lerp(0.35f, 1.1f, Mathf.Clamp01(storm));
			UnityEngine.Shader.SetGlobalVector(GlobalId, new Vector4(dir.x, dir.y, strength, gust));
		}

		/// <summary>
		/// Donne le vent à tous les rendus d'un modèle (prototype d'arbre, de buisson ou d'herbe).
		/// amplitude et fremissement en mètres, mesurés en haut du modèle.
		/// </summary>
		public static void Prototype(GameObject go, float amplitude, float fremissement)
		{
			if (go == null || WindShader == null)
			{
				return;
			}
			Renderer[] renderers = go.GetComponentsInChildren<Renderer>(includeInactive: true);
			if (renderers.Length == 0)
			{
				return;
			}
			Bounds bounds = renderers[0].bounds;
			foreach (Renderer r in renderers)
			{
				bounds.Encapsulate(r.bounds);
			}
			float height = Mathf.Max(0.2f, bounds.size.y);
			foreach (Renderer r in renderers)
			{
				if (r is ParticleSystemRenderer)
				{
					continue;
				}
				Matrix4x4 m = r.transform.localToWorldMatrix;
				float s0 = Mathf.Max(1e-4f, new Vector3(m.m01, m.m11, m.m21).magnitude);
				float baseOffset = (r.transform.position.y - bounds.min.y) / s0;
				Material[] mats = r.sharedMaterials;
				for (int i = 0; i < mats.Length; i++)
				{
					Material src = mats[i];
					if (src == null)
					{
						continue;
					}
					float flutter = IsLeaf(src) ? fremissement : 0f;
					mats[i] = Clone(src, amplitude / s0, height / s0, baseOffset, flutter / s0);
				}
				r.sharedMaterials = mats;
			}
		}

		private static bool IsLeaf(Material m)
		{
			if (m.IsKeywordEnabled("_ALPHATEST_ON"))
			{
				return true;
			}
			string n = m.name.ToLowerInvariant();
			string[] leafy = new string[11] { "leaf", "leaves", "feuill", "needle", "twig", "frond", "herbe", "grass", "flower", "fleur", "bush" };
			foreach (string k in leafy)
			{
				if (n.Contains(k))
				{
					return true;
				}
			}
			return false;
		}

		private static Material Clone(Material src, float force, float hauteur, float baseOffset, float flutter)
		{
			if (src.shader == null || (src.shader.name != "HDRP/Lit" && src.shader != shader))
			{
				return src;
			}
			string key = src.GetHashCode() + "|" + force.ToString("0.###") + "|" + hauteur.ToString("0.##") + "|" + baseOffset.ToString("0.##") + "|" + flutter.ToString("0.###");
			if (clones.TryGetValue(key, out var value) && value != null)
			{
				return value;
			}
			value = new Material(src);
			int renderQueue = src.renderQueue;
			value.shader = shader;
			value.renderQueue = renderQueue;
			value.name = src.name + " (vent)";
			value.enableInstancing = true;
			value.SetFloat("_VentForce", force);
			value.SetFloat("_VentHauteur", hauteur);
			value.SetFloat("_VentBase", baseOffset);
			value.SetFloat("_VentFlutter", flutter);
			clones[key] = value;
			string keywords = string.Join(" ", value.shaderKeywords);
			if (keywordSets.Add(keywords))
			{
				Debug.Log("Vent : variante " + keywords);
			}
			return value;
		}
	}
}
