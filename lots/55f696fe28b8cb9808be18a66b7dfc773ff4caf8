using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BlightedHorizon
{
	public static class Harvest
	{
		public enum Kind : byte
		{
			Arbre = 0,
			Rocher = 1,
			Filon = 2,
			Fut = 3,
			Soufre = 4,
			Baies = 5,
			Champignon = 6,
			Amanite = 7,
			Ortie = 8
		}

		public class Node
		{
			public int id;

			public Kind kind;

			public Vector3 pos;

			public float scale;

			public Transform t;

			public bool gone;

			public Vector3 baseScale;
		}

		public const int RockBase = 1000000;

		public const int OreBase = 2000000;

		public const int BarrelBase = 3000000;

		public const int SulfurBase = 4000000;

		public const int BerryBase = 5000000;

		public const int MushroomBase = 6000000;

		public const int AmanitaBase = 7000000;

		public const int NettleBase = 8000000;

		public static bool QuietFx;

		private static readonly Dictionary<int, Node> nodes = new Dictionary<int, Node>();

		private static readonly Dictionary<Transform, Node> byTransform = new Dictionary<Transform, Node>();

		private static readonly List<Node> trees = new List<Node>();

		private static TreeInstance[] treeSource;

		private static Terrain terrain;

		private static bool treesDirty;

		private static float rebuildT;

		private static readonly Dictionary<int, float> reserve = new Dictionary<int, float>();

		public static IEnumerable<Node> All => nodes.Values;

		public static int Count => nodes.Count;

		public static bool Pickable(Kind k)
		{
			return (int)k >= 5;
		}

		public static bool Shrinks(Kind k)
		{
			if (k != Kind.Rocher && k != Kind.Filon)
			{
				return k == Kind.Soufre;
			}
			return true;
		}

		public static void Build(WorldGenerator w)
		{
			nodes.Clear();
			byTransform.Clear();
			trees.Clear();
			reserve.Clear();
			terrain = w.Terrain;
			treeSource = ((terrain != null) ? terrain.terrainData.treeInstances : new TreeInstance[0]);
			TerrainData terrainData = ((terrain != null) ? terrain.terrainData : null);
			for (int i = 0; i < treeSource.Length; i++)
			{
				TreeInstance treeInstance = treeSource[i];
				if (treeInstance.prototypeIndex != 6)
				{
					Node node = new Node
					{
						id = i,
						kind = Kind.Arbre,
						scale = treeInstance.heightScale,
						pos = terrain.GetPosition() + Vector3.Scale(treeInstance.position, terrainData.size)
					};
					nodes[i] = node;
					trees.Add(node);
				}
			}
			Reg(w.Rocks, 1000000, Kind.Rocher);
			Reg(w.Ores, 2000000, Kind.Filon);
			Reg(w.Barrels, 3000000, Kind.Fut);
			Reg(w.Sulfur, 4000000, Kind.Soufre);
			Reg(w.Berries, 5000000, Kind.Baies);
			Reg(w.Mushrooms, 6000000, Kind.Champignon);
			Reg(w.Amanitas, 7000000, Kind.Amanite);
			Reg(w.Nettles, 8000000, Kind.Ortie);
			RefreshCollider();
			static void Reg(List<Transform> list, int baseId, Kind k)
			{
				for (int j = 0; j < list.Count; j++)
				{
					if (!(list[j] == null))
					{
						Node node2 = new Node
						{
							id = baseId + j,
							kind = k,
							t = list[j],
							pos = list[j].position,
							scale = list[j].lossyScale.x,
							baseScale = list[j].localScale
						};
						nodes[node2.id] = node2;
						byTransform[list[j]] = node2;
					}
				}
			}
		}

		/// Numéros de tout ce qui pousse ou affleure à moins de `r` mètres d'une des positions.
		public static List<int> Autour(List<Vector3> positions, float r)
		{
			var l = new List<int>();
			foreach (Node n in nodes.Values)
			{
				foreach (Vector3 p in positions)
				{
					if ((new Vector2(p.x, p.z) - new Vector2(n.pos.x, n.pos.z)).sqrMagnitude < r * r)
					{
						l.Add(n.id);
						break;
					}
				}
			}
			return l;
		}

		private static void RefreshCollider()
		{
			if (!(terrain == null))
			{
				TerrainCollider component = terrain.GetComponent<TerrainCollider>();
				if (!(component == null))
				{
					TerrainData terrainData = terrain.terrainData;
					component.terrainData = null;
					component.terrainData = terrainData;
				}
			}
		}

		public static Node FromHit(RaycastHit hit)
		{
			if (hit.collider is TerrainCollider)
			{
				Node result = null;
				float num = 1.3f;
				{
					foreach (Node tree in trees)
					{
						if (tree.gone)
						{
							continue;
						}
						float num2 = tree.pos.x - hit.point.x;
						float num3 = tree.pos.z - hit.point.z;
						if (!(Mathf.Abs(num2) > num) && !(Mathf.Abs(num3) > num))
						{
							float num4 = Mathf.Sqrt(num2 * num2 + num3 * num3);
							if (num4 < num && hit.point.y > tree.pos.y - 0.5f && hit.point.y < tree.pos.y + 8f)
							{
								num = num4;
								result = tree;
							}
						}
					}
					return result;
				}
			}
			Transform transform = hit.collider.transform;
			while (transform != null)
			{
				if (byTransform.TryGetValue(transform, out var value))
				{
					if (!value.gone)
					{
						return value;
					}
					return null;
				}
				transform = transform.parent;
			}
			return null;
		}

		public static Node Get(int id)
		{
			if (!nodes.TryGetValue(id, out var value))
			{
				return null;
			}
			return value;
		}

		public static float Fraction(Node n)
		{
			if (n == null || !reserve.TryGetValue(n.id, out var value))
			{
				return 1f;
			}
			return Mathf.Clamp01(value / Capacity(n));
		}

		public static void ShowWear(int id, float frac)
		{
			Node node = Get(id);
			if (node != null && !(node.t == null) && Shrinks(node.kind) && !node.gone)
			{
				node.t.localScale = node.baseScale * Mathf.Lerp(0.5f, 1f, frac);
			}
		}

		public static string Name(Kind k)
		{
			return k switch
			{
				Kind.Arbre => "Arbre", 
				Kind.Rocher => "Rocher", 
				Kind.Filon => "Filon de minerai", 
				Kind.Soufre => "Filon de soufre", 
				Kind.Baies => "Buisson de baies", 
				Kind.Champignon => "Cèpes", 
				Kind.Amanite => "Amanites", 
				Kind.Ortie => "Chanvre sauvage", 
				_ => "Fût", 
			};
		}

		public static string PickVerb(Kind k)
		{
			return k switch
			{
				Kind.Amanite => "Ramasser les amanites (toxiques)", 
				Kind.Ortie => "Récolter le chanvre (fibres → tissu)", 
				Kind.Baies => "Cueillir les baies", 
				_ => "Ramasser les cèpes", 
			};
		}

		private static float Capacity(Node n)
		{
			switch (n.kind)
			{
			case Kind.Arbre:
				return Mathf.Round(120f + 140f * Mathf.Clamp01((n.scale - 0.7f) / 0.9f));
			case Kind.Rocher:
				return 120f + 80f * Mathf.Clamp01(n.scale);
			case Kind.Filon:
			case Kind.Soufre:
				return 300f;
			default:
				return 50f;
			}
		}

		public static string Strike(Node n, float woodPower, float stonePower, float damage, out bool depleted)
		{
			depleted = false;
			if (n == null || n.gone)
			{
				return "";
			}
			if (!reserve.TryGetValue(n.id, out var value))
			{
				value = Capacity(n);
			}
			StringBuilder stringBuilder = new StringBuilder();
			switch (n.kind)
			{
			case Kind.Arbre:
			{
				int num2 = Mathf.Min(Mathf.RoundToInt(12f * woodPower), Mathf.CeilToInt(value));
				if (num2 > 0)
				{
					value -= (float)num2;
					stringBuilder.Append("bois:").Append(num2).Append(';');
				}
				break;
			}
			case Kind.Rocher:
			{
				int num = Mathf.Min(Mathf.RoundToInt(14f * stonePower), Mathf.CeilToInt(value));
				if (num > 0)
				{
					value -= (float)num;
					stringBuilder.Append("pierre:").Append(num).Append(';');
					if (UnityEngine.Random.value < 0.15f)
					{
						stringBuilder.Append("minerai:").Append(UnityEngine.Random.Range(1, 4)).Append(';');
					}
				}
				break;
			}
			case Kind.Filon:
			{
				int num3 = Mathf.Min(Mathf.RoundToInt(9f * stonePower), Mathf.CeilToInt(value));
				if (num3 > 0)
				{
					value -= (float)num3;
					stringBuilder.Append("minerai:").Append(num3).Append(';')
						.Append("pierre:")
						.Append(Mathf.RoundToInt(6f * stonePower))
						.Append(';');
					if (UnityEngine.Random.value < 0.22f)
					{
						stringBuilder.Append("minerai_riche:").Append(1 + ((stonePower > 1.2f) ? 1 : 0)).Append(';');
					}
				}
				break;
			}
			case Kind.Soufre:
			{
				int num4 = Mathf.Min(Mathf.RoundToInt(9f * stonePower), Mathf.CeilToInt(value));
				if (num4 > 0)
				{
					value -= (float)num4;
					stringBuilder.Append("soufre_brut:").Append(num4).Append(';')
						.Append("pierre:")
						.Append(Mathf.RoundToInt(5f * stonePower))
						.Append(';');
				}
				break;
			}
			case Kind.Baies:
				stringBuilder.Append("baies:").Append(UnityEngine.Random.Range(3, 7)).Append(';');
				value = 0f;
				break;
			case Kind.Champignon:
				stringBuilder.Append("champignon:").Append(Mathf.Max(1, (!(n.t != null)) ? 1 : n.t.childCount)).Append(';');
				value = 0f;
				break;
			case Kind.Amanite:
				stringBuilder.Append("amanite:").Append(Mathf.Max(1, (!(n.t != null)) ? 1 : n.t.childCount)).Append(';');
				value = 0f;
				break;
			case Kind.Ortie:
				stringBuilder.Append("tissu:").Append(UnityEngine.Random.Range(4, 8)).Append(';');
				value = 0f;
				break;
			case Kind.Fut:
			{
				value -= Mathf.Max(damage, 8f);
				if (!(value <= 0f))
				{
					break;
				}
				LootTableSO lootTableSO = ((DataRegistry.Data != null) ? DataRegistry.Data.Loot("baril") : null);
				if (lootTableSO != null)
				{
					foreach (ItemStack item in lootTableSO.Roll(new System.Random(UnityEngine.Random.Range(int.MinValue, int.MaxValue))))
					{
						stringBuilder.Append(item).Append(';');
					}
				}
				else
				{
					stringBuilder.Append("ferraille:").Append(UnityEngine.Random.Range(12, 30)).Append(';');
					if (UnityEngine.Random.value < 0.45f)
					{
						stringBuilder.Append("pieces:").Append(UnityEngine.Random.Range(1, 3)).Append(';');
					}
					if (UnityEngine.Random.value < 0.25f)
					{
						stringBuilder.Append("poudre:").Append(UnityEngine.Random.Range(5, 15)).Append(';');
					}
				}
				if (UnityEngine.Random.value < 0.12f)
				{
					stringBuilder.Append("balles:").Append(UnityEngine.Random.Range(2, 6)).Append(';');
				}
				if (UnityEngine.Random.value < 0.18f)
				{
					stringBuilder.Append("carburant:").Append(UnityEngine.Random.Range(2, 6)).Append(';');
				}
				if (UnityEngine.Random.value < 0.08f)
				{
					stringBuilder.Append((UnityEngine.Random.value < 0.5f) ? "tuyau:1;" : "tole:1;");
				}
				if (UnityEngine.Random.value < 0.3f)
				{
					stringBuilder.Append("bons:").Append(UnityEngine.Random.Range(1, 4)).Append(';');
				}
				if (UnityEngine.Random.value < 0.25f)
				{
					StringBuilder stringBuilder2 = stringBuilder;
					string value2;
					if (UnityEngine.Random.value < 0.5f)
					{
						value2 = "ressort:1;";
					}
					else
					{
						value2 = ((UnityEngine.Random.value < 0.6f) ? "engrenages:1;" : "ruban:1;");
					}
					stringBuilder2.Append(value2);
				}
				break;
			}
			}
			reserve[n.id] = value;
			if (value <= 0f)
			{
				depleted = true;
				reserve.Remove(n.id);
			}
			return stringBuilder.ToString();
		}

		public static void SetGone(int id, bool gone, bool animate)
		{
			Node node = Get(id);
			if (node == null || node.gone == gone)
			{
				return;
			}
			node.gone = gone;
			if (QuietFx)
			{
				animate = false;
			}
			if (node.t != null && !gone)
			{
				node.t.localScale = node.baseScale;
			}
			if (node.kind == Kind.Arbre)
			{
				treesDirty = true;
				if ((gone & animate) && GameManager.I != null)
				{
					GameManager.I.StartCoroutine(Fall(node));
				}
			}
			else
			{
				if (!(node.t != null))
				{
					return;
				}
				Transform transform = ((node.kind == Kind.Baies) ? node.t.Find("Baies") : null);
				if ((gone & animate) && !Pickable(node.kind))
				{
					Shatter(node);
				}
				if (transform != null)
				{
					transform.gameObject.SetActive(!gone);
				}
				else
				{
					node.t.gameObject.SetActive(!gone);
				}
				if ((gone & animate) && GameAudio.I != null)
				{
					if (Pickable(node.kind))
					{
						GameAudio.I.Play("Search", node.pos + Vector3.up * 0.3f, 0.5f, 10f, 0.1f, 1.2f);
					}
					else
					{
						GameAudio.I.Play((node.kind == Kind.Fut) ? "Break" : "Stone", node.pos + Vector3.up);
					}
				}
			}
		}

		private static void Shatter(Node n)
		{
			MeshRenderer[] componentsInChildren = n.t.GetComponentsInChildren<MeshRenderer>();
			if (componentsInChildren.Length != 0)
			{
				Bounds bounds = componentsInChildren[0].bounds;
				MeshRenderer[] array = componentsInChildren;
				foreach (MeshRenderer meshRenderer in array)
				{
					bounds.Encapsulate(meshRenderer.bounds);
				}
				float num = Mathf.Max(0.3f, bounds.extents.magnitude * 0.7f);
				if (n.kind == Kind.Fut)
				{
					Fx.Debris(bounds.center, num, componentsInChildren[0].sharedMaterial, 7, new Vector2(0.18f, 0.35f), 3.5f);
					Fx.Dust(bounds.center, num, new Color(0.35f, 0.3f, 0.26f), 12, 0.8f);
				}
				else
				{
					Fx.Debris(bounds.center, num, componentsInChildren[0].sharedMaterial, 6 + Mathf.RoundToInt(num * 4f), new Vector2(0.2f, 0.45f) * Mathf.Clamp(num, 0.5f, 1.4f), 3f, PrimitiveType.Cube, "boulder_01");
					Fx.Dust(bounds.center, num, (n.kind == Kind.Soufre) ? new Color(0.72f, 0.66f, 0.42f) : new Color(0.5f, 0.48f, 0.45f), 40, 1.4f);
					Fx.Shake(bounds.center, 0.25f, 8f);
				}
			}
		}

		public static void Tick()
		{
			if (!treesDirty || terrain == null)
			{
				return;
			}
			rebuildT -= Time.deltaTime;
			if (rebuildT > 0f)
			{
				return;
			}
			rebuildT = 0.25f;
			treesDirty = false;
			List<TreeInstance> list = new List<TreeInstance>(treeSource.Length);
			for (int i = 0; i < treeSource.Length; i++)
			{
				if (!nodes.TryGetValue(i, out var value) || !value.gone)
				{
					list.Add(treeSource[i]);
				}
			}
			terrain.terrainData.SetTreeInstances(list.ToArray(), snapToHeightmap: false);
			terrain.Flush();
			RefreshCollider();
		}

		private static IEnumerator Fall(Node n)
		{
			TreeInstance treeInstance = treeSource[n.id];
			GameObject prefab = terrain.terrainData.treePrototypes[treeInstance.prototypeIndex].prefab;
			if (GameAudio.I != null)
			{
				GameAudio.I.Play("HitWood", n.pos + Vector3.up * 2f, 1f, 45f, 0.05f, 0.6f);
				GameAudio.I.Play("Break", n.pos + Vector3.up * 2f, 1f, 50f, 0.05f, 0.7f);
			}
			if (!(prefab == null))
			{
				GameObject go = UnityEngine.Object.Instantiate(prefab);
				go.hideFlags = HideFlags.None;
				Collider[] componentsInChildren = go.GetComponentsInChildren<Collider>();
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					UnityEngine.Object.Destroy(componentsInChildren[i]);
				}
				go.transform.position = n.pos;
				go.transform.rotation = Quaternion.Euler(0f, treeInstance.rotation * 57.29578f, 0f);
				go.transform.localScale = new Vector3(treeInstance.widthScale, treeInstance.heightScale, treeInstance.widthScale);
				Vector3 axis = Quaternion.Euler(0f, UnityEngine.Random.value * 360f, 0f) * Vector3.right;
				Quaternion start = go.transform.rotation;
				float t = 0f;
				float v = 0f;
				while (t < 1f)
				{
					v += Time.deltaTime * 2.2f;
					t = Mathf.Min(1f, t + v * Time.deltaTime);
					go.transform.rotation = Quaternion.AngleAxis(t * 88f, axis) * start;
					yield return null;
				}
				if (GameAudio.I != null)
				{
					GameAudio.I.Play("Bang", n.pos + axis * 4f, 1f, 50f, 0.05f, 0.5f);
				}
				yield return new WaitForSeconds(4f);
				for (float k = 0f; k < 1f; k += Time.deltaTime / 1.5f)
				{
					go.transform.position = n.pos + Vector3.down * k * 2.5f;
					yield return null;
				}
				UnityEngine.Object.Destroy(go);
			}
		}
	}
}
