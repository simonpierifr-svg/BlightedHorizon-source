using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlightedHorizon
{
	public static class Vegetation
	{
		private static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

		public static bool Has(string id)
		{
			return Resources.Load<GameObject>("Vegetation/" + id + "/" + id) != null;
		}

		// Images identiques d'un arbre à l'autre : une seule en mémoire vidéo, chargée depuis le dossier du premier.
		private static string Source(string id, string part)
		{
			switch (id)
			{
			case "sapin_b":
			case "sapin_c":
			case "sapin_jeune":
				return (part == "billboard") ? id : "sapin_a";
			case "sapin_haut":
				return (part == "leaves") ? "sapin_noble" : "pin_sylvestre";
			case "sapin_noble":
				return (part == "leaves") ? id : "pin_sylvestre";
			case "arbre_mort_a":
			case "arbre_mort_b":
				return "pin_sylvestre";
			case "bouleau_b":
			case "bouleau_c":
				return (part == "trunk") ? "bouleau_a" : id;
			case "fir_sapling_medium":
				return (part == "twigs") ? "sapin_noble" : "pin_sylvestre";
			default:
				return id;
			}
		}

		private static string Fichier(string id, string part)
		{
			return (id != "fir_sapling_medium") ? part : ((part == "twigs") ? "leaves" : "trunk");
		}

		// Nuance propre à chaque essence : une forêt n'a pas un seul vert.
		private static Color Teinte(string id, string part)
		{
			if (part == "trunk")
			{
				return (id == "epicea") ? new Color(0.6f, 0.56f, 0.53f) : Color.white;
			}
			switch (id)
			{
			case "pin_sylvestre":
				return new Color(0.92f, 0.93f, 0.9f);
			case "sapin_noble":
				return new Color(0.88f, 0.95f, 0.96f);
			case "sapin_haut":
				return new Color(0.86f, 0.87f, 0.8f);
			case "epicea":
				return new Color(0.86f, 0.91f, 0.9f);
			case "fir_sapling_medium":
				return (part == "twigs") ? new Color(0.95f, 1f, 0.92f) : Color.white;
			case "sapin_a":
			case "sapin_jeune":
				return new Color(1f, 0.92f, 0.98f);
			case "sapin_b":
				return new Color(0.92f, 0.88f, 1f);
			case "sapin_c":
				return new Color(1f, 0.94f, 0.88f);
			default:
				return Color.white;
			}
		}

		private static string Part(string id, string matName)
		{
			string text = matName.ToLowerInvariant();
			// jeunes sapins : le second matériau du modèle porte les rameaux d'aiguilles
			if (id == "fir_sapling_medium" && text.Contains("dead"))
			{
				return "twigs";
			}
			string[] array = new string[5] { "leaves", "twigs", "trunk", "branches", "billboard" };
			foreach (string text2 in array)
			{
				if (text.Contains(text2))
				{
					return text2;
				}
			}
			return "base";
		}

		public static Material Mat(string id, string part)
		{
			string text = id + "/" + part;
			if (mats.TryGetValue(text, out var value) && value != null)
			{
				return value;
			}
			string source = Source(id, part);
			if (source != id && Resources.Load<Texture2D>("Vegetation/" + source + "/" + source + "_" + Fichier(id, part) + "_diff") == null)
			{
				source = id;
			}
			string fichier = "Vegetation/" + source + "/" + source + "_" + ((source != id) ? Fichier(id, part) : part);
			Texture2D texture2D = Resources.Load<Texture2D>(fichier + "_diff");
			if (texture2D == null && part == "twigs")
			{
				texture2D = Resources.Load<Texture2D>("Vegetation/" + id + "/" + id + "_leaves_diff");
			}
			if (texture2D == null && part != "base")
			{
				texture2D = Resources.Load<Texture2D>("Vegetation/" + id + "/" + id + "_base_diff");
			}
			Texture2D tex = Resources.Load<Texture2D>(fichier + "_nor");
			int num;
			switch (part)
			{
			default:
				if (!id.Contains("grass") && !id.Contains("fern") && !id.Contains("dandelion") && !(id == "buisson"))
				{
					num = ((id == "ortie") ? 1 : 0);
					break;
				}
				goto case "leaves";
			case "leaves":
			case "twigs":
			case "billboard":
				num = 1;
				break;
			}
			bool flag = (byte)num != 0;
			value = Mats.Lit(Teinte(id, part), flag ? 0.25f : 0.1f);
			value.name = text;
			Mats.Albedo(value, texture2D);
			Mats.Normal(value, tex, 0.8f);
			if (flag)
			{
				Mats.Cutout(value, 0.45f);
				Mats.SameNormalBothSides(value);
			}
			mats[text] = value;
			return value;
		}

		public static GameObject Prefab(string id, Transform holder, float trunkRadius = 0f, float trunkHeight = 0f)
		{
			GameObject gameObject = Resources.Load<GameObject>("Vegetation/" + id + "/" + id);
			if (gameObject == null)
			{
				return null;
			}
			GameObject gameObject2 = Object.Instantiate(gameObject, holder, worldPositionStays: false);
			gameObject2.name = id;
			gameObject2.hideFlags = WorldGenerator.Hide;
			MeshRenderer[] componentsInChildren = gameObject2.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
			foreach (MeshRenderer meshRenderer in componentsInChildren)
			{
				Material[] sharedMaterials = meshRenderer.sharedMaterials;
				for (int j = 0; j < sharedMaterials.Length; j++)
				{
					sharedMaterials[j] = Mat(id, Part(id, (sharedMaterials[j] != null) ? sharedMaterials[j].name : ""));
				}
				meshRenderer.sharedMaterials = sharedMaterials;
				meshRenderer.shadowCastingMode = ShadowCastingMode.On;
			}
			AlignLods(gameObject2);
			if (gameObject2.GetComponent<LODGroup>() == null)
			{
				LODGroup lODGroup = gameObject2.AddComponent<LODGroup>();
				lODGroup.SetLODs(new LOD[1]
				{
					new LOD(0.012f, gameObject2.GetComponentsInChildren<Renderer>(includeInactive: true))
				});
				lODGroup.RecalculateBounds();
			}
			if (trunkRadius > 0f)
			{
				CapsuleCollider capsuleCollider = gameObject2.AddComponent<CapsuleCollider>();
				capsuleCollider.radius = trunkRadius;
				capsuleCollider.height = trunkHeight;
				capsuleCollider.center = new Vector3(0f, trunkHeight / 2f, 0f);
			}
			return gameObject2;
		}

		private static void AlignLods(GameObject go)
		{
			LODGroup component = go.GetComponent<LODGroup>();
			if (component == null)
			{
				return;
			}
			LOD[] lODs = component.GetLODs();
			if (lODs.Length < 2 || !Measure(lODs[0].renderers, out var b))
			{
				return;
			}
			for (int i = 1; i < lODs.Length; i++)
			{
				if (!Measure(lODs[i].renderers, out var b2))
				{
					continue;
				}
				Vector3 vector = new Vector3(b.center.x - b2.center.x, b.min.y - b2.min.y, b.center.z - b2.center.z);
				if (vector.magnitude < 0.05f * b.size.magnitude)
				{
					continue;
				}
				Renderer[] renderers = lODs[i].renderers;
				foreach (Renderer renderer in renderers)
				{
					if (renderer != null && renderer.transform != go.transform)
					{
						renderer.transform.position += vector;
					}
				}
			}
			static bool Measure(Renderer[] rs, out Bounds reference)
			{
				reference = default;
				bool flag = true;
				foreach (Renderer renderer2 in rs)
				{
					if (renderer2 != null)
					{
						if (flag)
						{
							reference = renderer2.bounds;
							flag = false;
						}
						else
						{
							reference.Encapsulate(renderer2.bounds);
						}
					}
				}
				return !flag;
			}
		}

		public static GameObject DetailPrefab(string id, int lod, Transform holder)
		{
			GameObject gameObject = Prefab(id, holder);
			if (gameObject == null)
			{
				return null;
			}
			LODGroup component = gameObject.GetComponent<LODGroup>();
			Renderer renderer = null;
			if (component != null)
			{
				LOD[] lODs = component.GetLODs();
				LOD lOD = lODs[Mathf.Min(lod, lODs.Length - 1)];
				if (lOD.renderers.Length != 0)
				{
					renderer = lOD.renderers[0];
				}
			}
			if (renderer == null)
			{
				renderer = gameObject.GetComponentInChildren<MeshRenderer>();
			}
			GameObject gameObject2 = new GameObject(id + " (détail)")
			{
				hideFlags = WorldGenerator.Hide
			};
			gameObject2.transform.SetParent(holder, worldPositionStays: false);
			Mesh sharedMesh = renderer.GetComponent<MeshFilter>().sharedMesh;
			Quaternion quaternion = Quaternion.Inverse(gameObject.transform.rotation) * renderer.transform.rotation;
			Mesh mesh = Object.Instantiate(sharedMesh);
			mesh.name = sharedMesh.name + " (détail)";
			Vector3[] vertices = mesh.vertices;
			Vector3[] normals = mesh.normals;
			for (int i = 0; i < vertices.Length; i++)
			{
				vertices[i] = quaternion * vertices[i];
			}
			for (int j = 0; j < normals.Length; j++)
			{
				normals[j] = Vector3.Lerp(quaternion * normals[j], Vector3.up, 0.6f).normalized;
			}
			mesh.vertices = vertices;
			mesh.normals = normals;
			mesh.RecalculateBounds();
			mesh.RecalculateTangents();
			gameObject2.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer meshRenderer = gameObject2.AddComponent<MeshRenderer>();
			meshRenderer.sharedMaterials = renderer.sharedMaterials;
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			gameObject2.transform.localScale = renderer.transform.lossyScale;
			if (Application.isPlaying)
			{
				Object.Destroy(gameObject);
			}
			else
			{
				Object.DestroyImmediate(gameObject);
			}
			return gameObject2;
		}
	}
}
