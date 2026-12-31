using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
	/// <summary>
	/// Petits objets de décor qui basculent, roulent ou volent quand un souffle, une balle, un coup ou une monture les atteint.
	/// Un objet n'a de corps physique que pendant son mouvement ; au repos il redevient un simple décor. Tout est local à chaque joueur.
	/// </summary>
	public class DecorPhysique : MonoBehaviour
	{
		private enum Matiere : byte { Metal, Bois, Plastique, Mou }

		private readonly struct Fiche
		{
			public readonly float masse;
			public readonly Matiere matiere;
			public readonly bool rond;

			public Fiche(float masse, Matiere matiere, bool rond = false)
			{
				this.masse = masse;
				this.matiere = matiere;
				this.rond = rond;
			}
		}

		/// Seuls ces modèles bougent. Masses à vide, en kilos. Les variantes « nom__a » partagent la fiche de « nom ».
		private static readonly Dictionary<string, Fiche> Fiches = new Dictionary<string, Fiche>
		{
			// sièges
			{ "painted_wooden_chair_01", new Fiche(4.5f, Matiere.Bois) },
			{ "painted_wooden_chair_02", new Fiche(5f, Matiere.Bois) },
			{ "plastic_monobloc_chair_01", new Fiche(2.5f, Matiere.Plastique) },
			{ "SchoolChair_01", new Fiche(5f, Matiere.Metal) },
			{ "Rockingchair_01", new Fiche(9f, Matiere.Bois) },
			{ "metal_stool_01", new Fiche(5f, Matiere.Metal, true) },
			{ "side_table_01", new Fiche(5f, Matiere.Bois) },
			{ "wheelchair_01", new Fiche(16f, Matiere.Metal) },
			// ce qui roule
			{ "old_tyre", new Fiche(9f, Matiere.Mou, true) },
			{ "rusted_wheel_rim_01", new Fiche(9f, Matiere.Metal, true) },
			{ "Barrel_01", new Fiche(18f, Matiere.Metal, true) },
			{ "Barrel_02", new Fiche(17f, Matiere.Metal, true) },
			{ "barrel_03", new Fiche(18f, Matiere.Metal, true) },
			{ "wine_barrel_01", new Fiche(42f, Matiere.Bois, true) },
			{ "wooden_barrels_01__a", new Fiche(38f, Matiere.Bois, true) },
			{ "wooden_barrels_01__b", new Fiche(38f, Matiere.Bois, true) },
			{ "wooden_barrels_01__c", new Fiche(14f, Matiere.Bois) },
			{ "wooden_barrels_01__d", new Fiche(9f, Matiere.Bois) },
			{ "propane_tank", new Fiche(14f, Matiere.Metal, true) },
			{ "wooden_bucket_01", new Fiche(2.5f, Matiere.Bois, true) },
			// bidons et contenants
			{ "metal_jerrycan", new Fiche(4.5f, Matiere.Metal) },
			{ "metal_jerrycan_green", new Fiche(4.5f, Matiere.Metal) },
			{ "plastic_jerrycan", new Fiche(1.2f, Matiere.Plastique) },
			{ "plastic_container", new Fiche(3f, Matiere.Plastique) },
			{ "industrial_pastic_container", new Fiche(3f, Matiere.Plastique) },
			{ "plastic_crate_01", new Fiche(1.6f, Matiere.Plastique) },
			{ "plastic_crate_02", new Fiche(1.8f, Matiere.Plastique) },
			{ "cardboard_box_01", new Fiche(1.2f, Matiere.Mou) },
			{ "trashbag", new Fiche(4f, Matiere.Mou) },
			{ "wicker_basket_01", new Fiche(0.7f, Matiere.Mou) },
			{ "wooden_crate_01", new Fiche(7f, Matiere.Bois) },
			{ "wooden_crate_02", new Fiche(20f, Matiere.Bois) },
			{ "old_military_crate", new Fiche(18f, Matiere.Bois) },
			{ "ammo_box", new Fiche(4f, Matiere.Metal) },
			{ "medical_box", new Fiche(2f, Matiere.Plastique) },
			{ "vintage_suitcase", new Fiche(5f, Matiere.Mou) },
			// menus objets
			{ "plastic_bottle_gallon", new Fiche(0.25f, Matiere.Plastique, true) },
			{ "bleach_bottle", new Fiche(0.2f, Matiere.Plastique) },
			{ "can_rusted", new Fiche(0.15f, Matiere.Metal, true) },
			{ "oil_tin", new Fiche(0.5f, Matiere.Metal) },
			{ "pot_enamel_01", new Fiche(1.2f, Matiere.Metal) },
			{ "brass_pot_01", new Fiche(1.5f, Matiere.Metal, true) },
			{ "watering_can_metal_01", new Fiche(1.2f, Matiere.Metal) },
			{ "potted_plant_04", new Fiche(1.3f, Matiere.Bois) },
			{ "wooden_broom", new Fiche(0.9f, Matiere.Bois) },
			{ "boombox", new Fiche(5f, Matiere.Plastique) },
			{ "television_02", new Fiche(12f, Matiere.Plastique) },
			{ "WetFloorSign_01", new Fiche(1.2f, Matiere.Plastique) },
			{ "hand_truck", new Fiche(14f, Matiere.Metal) },
			{ "wooden_ladder", new Fiche(8f, Matiere.Bois) },
		};

		public const int MaxActifs = 40;

		/// Au-delà, un « petit objet » est forcément une mise à l'échelle inhabituelle : on n'y touche pas.
		private const float TailleMax = 1.7f;

		/// En dessous de cette masse, l'objet déplacé ne barre plus le passage (couche des petits objets), comme les boîtes au sol.
		private const float MasseSolide = 12f;

		/// Couche pendant le mouvement : la couche 8 traverse le sol, la couche 2 (comme les débris) non.
		private const int CoucheMobile = 2;

		private const int ReveilsParImage = 8;

		private sealed class Forme
		{
			public Bounds boite;
			public int axe;
		}

		private sealed class Actif
		{
			public Transform t;
			public Fiche fiche;
			public Rigidbody corps;
			public GameObject choc;
			public DecorContact contact;
			public readonly List<Collider> eteints = new List<Collider>();
			public Vector3 depart;
			public Quaternion rotationDepart;
			public float hauteur;
			public bool surTerrain;
			public int secours;
			public float age;
			public float calme;
			public float recu;
			public float son;
			public bool attente;
		}

		private struct Demande
		{
			public Transform t;
			public float distance;
			public Vector3 vitesse;
			public Vector3 rotation;
			public Vector3 impulsion;
			public Vector3 point;
			public bool balle;
			public bool souffle;
			public Vector3 origine;
		}

		private static DecorPhysique instance;

		private static readonly Dictionary<string, Forme> formes = new Dictionary<string, Forme>();

		private static readonly Mesh[] rouleaux = new Mesh[3];

		private static readonly PhysicsMaterial[] matieres = new PhysicsMaterial[4];

		private static readonly Collider[] touches = new Collider[512];

		private static readonly Collider[] proches = new Collider[48];

		private static readonly HashSet<Transform> vus = new HashSet<Transform>();

		private static readonly HashSet<Transform> groupes = new HashSet<Transform>();

		private static readonly List<MonoBehaviour> scripts = new List<MonoBehaviour>();

		private static readonly List<Transform> enfants = new List<Transform>();

		private readonly List<Actif> actifs = new List<Actif>();

		private readonly List<Demande> demandes = new List<Demande>();

		private float sonGlobal;

		private static float passage;

		/// Nombre d'objets en mouvement (ou qui attendent qu'on s'écarte pour redevenir solides).
		public static int EnMouvement => instance != null ? instance.actifs.Count + instance.demandes.Count : 0;

		private static DecorPhysique Moteur
		{
			get
			{
				if (instance == null)
				{
					var go = new GameObject("Décor mobile");
					DontDestroyOnLoad(go);
					instance = go.AddComponent<DecorPhysique>();
				}
				// dort (aucune mise à jour) dès que tout est retombé
				instance.enabled = true;
				return instance;
			}
		}

		// ============================================================ DÉCLENCHEURS

		/// <summary>Souffle d'une explosion : appelé chez chaque joueur par Fx.Explosion. Renvoie le nombre d'objets concernés.</summary>
		public static int Souffle(Vector3 centre, float rayon)
		{
			if (!Application.isPlaying)
			{
				return 0;
			}
			float portee = rayon * 1.7f;
			int n = Physics.OverlapSphereNonAlloc(centre, portee, touches, -1, QueryTriggerInteraction.Ignore);
			vus.Clear();
			groupes.Clear();
			int total = 0;
			for (int i = 0; i < n; i++)
			{
				LODGroup lod = touches[i].GetComponentInParent<LODGroup>();
				if (lod == null || !vus.Add(lod.transform))
				{
					continue;
				}
				if (lod.transform.parent != null)
				{
					groupes.Add(lod.transform.parent);
				}
				total += Souffler(lod.transform, centre, rayon, portee);
			}
			// objets sans collision (posés sur une table, empilés) : cherchés parmi les voisins de ceux qu'on a touchés
			foreach (Transform g in groupes)
			{
				for (int i = 0; i < g.childCount; i++)
				{
					Transform t = g.GetChild(i);
					if ((t.position - centre).sqrMagnitude < portee * portee && vus.Add(t))
					{
						total += Souffler(t, centre, rayon, portee);
					}
				}
			}
			vus.Clear();
			groupes.Clear();
			Array.Clear(touches, 0, n);
			if (total > 0)
			{
				// du plus proche au plus lointain, comme l'onde
				instance.demandes.Sort((a, b) => a.distance.CompareTo(b.distance));
			}
			return total;
		}

		private static int Souffler(Transform t, Vector3 centre, float rayon, float portee)
		{
			// un objet déjà en l'air est repris par un second souffle
			if (!Fichee(t.name, out Fiche f) || (!t.TryGetComponent(out DecorContact _) && !EstMobile(t)))
			{
				return 0;
			}
			Bounds b = Encombrement(t);
			Vector3 vers = b.center - centre;
			float d = vers.magnitude;
			if (d >= portee)
			{
				return 0;
			}
			Vector3 s = b.size;
			float surface = (s.x * s.y + s.y * s.z + s.z * s.x) / 3f;
			float k = Mathf.Pow(1f - d / portee, 1.5f);
			float dv = Mathf.Min(120f * surface * (rayon / 5f) * k / f.masse, 7f);
			if (dv < 0.45f)
			{
				return 0;
			}
			Vector3 dir = d > 0.05f ? vers / d : Vector3.up;
			dir = (new Vector3(dir.x, Mathf.Max(dir.y, 0f) + UnityEngine.Random.Range(0.25f, 0.5f), dir.z) + UnityEngine.Random.insideUnitSphere * 0.15f).normalized;
			Vector3 bascule = Vector3.Cross(Vector3.up, dir);
			Moteur.demandes.Add(new Demande
			{
				t = t,
				distance = d,
				vitesse = dir * dv,
				rotation = Vector3.ClampMagnitude(bascule * (dv / Mathf.Max(0.2f, s.y)) * UnityEngine.Random.Range(0.5f, 1.1f) + UnityEngine.Random.insideUnitSphere * dv * 0.5f, 16f),
				souffle = true,
				origine = centre + Vector3.up * 0.4f
			});
			return 1;
		}

		/// <summary>
		/// Balle, flèche ou coup au corps à corps ; `impulsion` en N·s (balle 2 à 9, coup 12 à 30).
		/// Vrai si l'objet réagit et que l'événement mérite d'être signalé aux autres joueurs.
		/// </summary>
		public static bool Frapper(Collider touche, Vector3 point, Vector3 direction, float impulsion)
		{
			if (touche == null || direction.sqrMagnitude < 0.0001f)
			{
				return false;
			}
			direction = (direction.normalized + Vector3.up * 0.12f).normalized;
			DecorContact c = touche.GetComponentInParent<DecorContact>();
			if (c != null)
			{
				Actif a = instance != null ? instance.Trouver(c.transform) : null;
				if (a == null || a.corps == null)
				{
					return false;
				}
				a.corps.AddForceAtPosition(direction * Mathf.Min(impulsion, a.fiche.masse * 5f), point, ForceMode.Impulse);
				a.calme = 0f;
				bool signaler = Time.time - a.recu > 0.12f;
				a.recu = Time.time;
				return signaler;
			}
			LODGroup lod = touche.GetComponentInParent<LODGroup>();
			if (lod == null || !Fichee(lod.name, out Fiche f) || impulsion / f.masse < 0.2f || !EstMobile(lod.transform))
			{
				return false;
			}
			DecorPhysique m = Moteur;
			bool nouveau = true;
			foreach (Demande q in m.demandes)
			{
				nouveau &= q.t != lod.transform;
			}
			// réveil à la prochaine image : une flèche a le temps de se planter dans le vrai modèle
			m.demandes.Add(new Demande
			{
				t = lod.transform,
				impulsion = direction * Mathf.Min(impulsion, f.masse * 5f),
				point = point,
				balle = true
			});
			return nouveau;
		}

		/// <summary>Tir ou coup d'un autre joueur, connu seulement par son point d'arrivée et sa position.</summary>
		public static void FrapperDeLoin(Vector3 point, Vector3 tireur, float impulsion)
		{
			int n = Physics.OverlapSphereNonAlloc(point, 0.2f, proches, -1, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < n; i++)
			{
				if (Frapper(proches[i], point, point - tireur, impulsion))
				{
					break;
				}
			}
		}

		/// <summary>Une monture passe : ce qui est léger est bousculé. Sans effet à petite allure.</summary>
		public static void Bousculer(Vector3 centre, Vector3 vitesse, float rayon)
		{
			if (vitesse.sqrMagnitude < 6f || (Time.time < passage && passage - Time.time < 1f))
			{
				return;
			}
			int n = Physics.OverlapSphereNonAlloc(centre, rayon, proches, -1, QueryTriggerInteraction.Ignore);
			vitesse = Vector3.ClampMagnitude(vitesse, 11f);
			for (int i = 0; i < n; i++)
			{
				LODGroup lod = proches[i].GetComponentInParent<LODGroup>();
				if (lod == null || !Fichee(lod.name, out Fiche f) || lod.GetComponent<DecorContact>() != null || !EstMobile(lod.transform))
				{
					continue;
				}
				Vector3 ecart = Encombrement(lod.transform).center - centre;
				ecart.y = 0f;
				float part = 150f / (150f + f.masse);
				Moteur.demandes.Add(new Demande
				{
					t = lod.transform,
					vitesse = (vitesse * 0.7f + ecart.normalized * vitesse.magnitude * 0.35f + Vector3.up * 1.2f) * part,
					rotation = Vector3.Cross(Vector3.up, vitesse) * 0.8f
				});
			}
			// une seule recherche tous les dixièmes de seconde
			passage = Time.time + 0.1f;
		}

		// ============================================================ CE QUI PEUT BOUGER

		private static bool Fichee(string nom, out Fiche f)
		{
			if (Fiches.TryGetValue(nom, out f))
			{
				return true;
			}
			int i = nom.IndexOf("__", StringComparison.Ordinal);
			return i > 0 && Fiches.TryGetValue(nom.Substring(0, i), out f);
		}

		/// Vrai pour un modèle du décor resté entier : pas fusionné, pas interactif, pas récoltable, pas attaché à quelque chose qui vit.
		private static bool EstMobile(Transform t)
		{
			// la fusion des monuments retire maillage et affichage ; un objet encore individuel garde les siens et son groupe de niveaux
			if (t == null || !t.gameObject.activeInHierarchy || !t.TryGetComponent(out LODGroup lod) || !lod.enabled)
			{
				return false;
			}
			MeshRenderer r = t.GetComponentInChildren<MeshRenderer>();
			if (r == null || !r.enabled || !r.TryGetComponent(out MeshFilter mf) || mf.sharedMesh == null || mf.sharedMesh.name.StartsWith("Fusion", StringComparison.Ordinal))
			{
				return false;
			}
			if (t.GetComponentInParent<Rigidbody>() != null || t.GetComponentInChildren<Light>() != null || t.GetComponentInChildren<ParticleSystem>() != null)
			{
				return false;
			}
			// caisse à butin, porte, objet posé, document… : tout script vaut refus, sauf une flèche plantée ou une tache projetée
			t.GetComponentsInChildren(true, scripts);
			foreach (MonoBehaviour s in scripts)
			{
				if (!(s is Projectile) && !(s is DecalProjector))
				{
					return false;
				}
			}
			WorldGenerator monde = GameManager.I != null ? GameManager.I.world : null;
			for (Transform p = t.parent; p != null && (monde == null || p != monde.transform); p = p.parent)
			{
				if (p.TryGetComponent(out MonoBehaviour _))
				{
					return false;
				}
			}
			if (monde != null && monde.Barrels.Contains(t))
			{
				return false;
			}
			Vector3 taille = Encombrement(t).size;
			return Mathf.Max(taille.x, Mathf.Max(taille.y, taille.z)) < TailleMax;
		}

		private static Forme FormeDe(Transform t, Fiche f)
		{
			if (formes.TryGetValue(t.name, out Forme forme))
			{
				return forme;
			}
			Renderer[] rs = null;
			if (t.TryGetComponent(out LODGroup lod) && lod.lodCount > 0)
			{
				rs = lod.GetLODs()[0].renderers;
			}
			if (rs == null || rs.Length == 0)
			{
				rs = t.GetComponentsInChildren<MeshRenderer>();
			}
			Bounds b = default;
			bool vide = true;
			foreach (Renderer r in rs)
			{
				if (r == null || !r.TryGetComponent(out MeshFilter mf) || mf.sharedMesh == null)
				{
					continue;
				}
				Matrix4x4 m = t.worldToLocalMatrix * r.transform.localToWorldMatrix;
				Bounds l = mf.sharedMesh.bounds;
				for (int k = 0; k < 8; k++)
				{
					Vector3 p = m.MultiplyPoint3x4(l.center + Vector3.Scale(l.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1)));
					if (vide)
					{
						b = new Bounds(p, Vector3.zero);
						vide = false;
					}
					else
					{
						b.Encapsulate(p);
					}
				}
			}
			forme = new Forme { boite = b, axe = -1 };
			if (f.rond && !vide)
			{
				// l'axe d'un objet rond est celui dont les deux autres dimensions se ressemblent le plus ; à égalité, le plus vertical
				Vector3 s = b.size;
				float mieux = float.MaxValue;
				for (int a = 0; a < 3; a++)
				{
					float u = s[(a + 1) % 3], v = s[(a + 2) % 3];
					Vector3 axe = Vector3.zero;
					axe[a] = 1f;
					float note = Mathf.Abs(u - v) / Mathf.Max(u, v) - 0.08f * Mathf.Abs(t.TransformDirection(axe).y);
					if (note < mieux)
					{
						mieux = note;
						forme.axe = a;
					}
				}
			}
			formes[t.name] = forme;
			return forme;
		}

		private static Bounds Encombrement(Transform t)
		{
			Fichee(t.name, out Fiche f);
			Bounds l = FormeDe(t, f).boite;
			Matrix4x4 m = t.localToWorldMatrix;
			Vector3 e = l.extents;
			Vector3 taille = default;
			for (int i = 0; i < 3; i++)
			{
				taille[i] = 2f * (Mathf.Abs(m[i, 0]) * e.x + Mathf.Abs(m[i, 1]) * e.y + Mathf.Abs(m[i, 2]) * e.z);
			}
			return new Bounds(m.MultiplyPoint3x4(l.center), taille);
		}

		/// Prisme à seize pans de diamètre et de hauteur 1 : convexe, léger, et il roule.
		private static Mesh Rouleau(int axe)
		{
			if (rouleaux[axe] != null)
			{
				return rouleaux[axe];
			}
			const int N = 16;
			var v = new Vector3[N * 2];
			var t = new List<int>();
			for (int i = 0; i < N; i++)
			{
				float a = i * Mathf.PI * 2f / N;
				for (int k = 0; k < 2; k++)
				{
					Vector3 p = default;
					p[axe] = k - 0.5f;
					p[(axe + 1) % 3] = Mathf.Cos(a) * 0.5f;
					p[(axe + 2) % 3] = Mathf.Sin(a) * 0.5f;
					v[i * 2 + k] = p;
				}
				int s = (i + 1) % N;
				t.AddRange(new[] { i * 2, s * 2, i * 2 + 1, s * 2, s * 2 + 1, i * 2 + 1 });
				if (i > 1)
				{
					t.AddRange(new[] { 0, i * 2, i * 2 - 2, 1, i * 2 - 1, i * 2 + 1 });
				}
			}
			var mesh = new Mesh { name = "Rouleau " + axe };
			mesh.vertices = v;
			mesh.SetTriangles(t, 0);
			mesh.RecalculateBounds();
			return rouleaux[axe] = mesh;
		}

		private static PhysicsMaterial MatierePhysique(Matiere m)
		{
			if (matieres[(int)m] == null)
			{
				(float frottement, float rebond) = m switch
				{
					Matiere.Metal => (0.45f, 0.18f),
					Matiere.Bois => (0.55f, 0.12f),
					Matiere.Plastique => (0.4f, 0.22f),
					_ => (0.75f, 0.1f),
				};
				matieres[(int)m] = new PhysicsMaterial("Décor " + m)
				{
					dynamicFriction = frottement,
					staticFriction = frottement + 0.1f,
					bounciness = rebond
				};
			}
			return matieres[(int)m];
		}

		// ============================================================ RÉVEIL ET RETOUR AU REPOS

		private Actif Trouver(Transform t)
		{
			foreach (Actif a in actifs)
			{
				if (a.t == t)
				{
					return a;
				}
			}
			return null;
		}

		private Actif Reveiller(Transform t, int etage = 0)
		{
			Actif a = Trouver(t);
			if (a != null)
			{
				if (a.attente)
				{
					DonnerCorps(a);
				}
				return a;
			}
			if (actifs.Count >= MaxActifs || etage > 6 || !EstMobile(t) || !Fichee(t.name, out Fiche f))
			{
				return null;
			}
			// ce qui est posé dessus doit suivre ; si quelque chose de fixe y repose, on ne touche à rien
			if (!Dessus(t, out List<Transform> poses))
			{
				return null;
			}
			a = new Actif { t = t, fiche = f, depart = t.position, rotationDepart = t.rotation, recu = Time.time };
			Bounds b = Encombrement(t);
			a.hauteur = b.extents.y;
			WorldGenerator monde = GameManager.I != null ? GameManager.I.world : null;
			a.surTerrain = monde != null && b.center.y > monde.HeightAt(b.center.x, b.center.z) - 0.1f;
			foreach (Collider c in t.GetComponentsInChildren<Collider>())
			{
				if (c.enabled && !c.isTrigger)
				{
					a.eteints.Add(c);
				}
			}
			actifs.Add(a);
			DonnerCorps(a);
			if (poses != null)
			{
				foreach (Transform p in poses)
				{
					Reveiller(p, etage + 1);
				}
			}
			return a;
		}

		private void DonnerCorps(Actif a)
		{
			a.attente = false;
			a.age = 0f;
			a.calme = 0f;
			a.secours = 0;
			foreach (Collider c in a.eteints)
			{
				if (c != null)
				{
					c.enabled = false;
				}
			}
			Forme f = FormeDe(a.t, a.fiche);
			a.choc = new GameObject("Choc mobile") { layer = CoucheMobile };
			a.choc.transform.SetParent(a.t, worldPositionStays: false);
			a.choc.transform.localPosition = f.boite.center;
			// un rien plus petit que le modèle : pas de frottement contre le mur voisin au départ
			a.choc.transform.localScale = Vector3.Max(f.boite.size * 0.98f, Vector3.one * (0.02f / Mathf.Max(1e-4f, a.t.lossyScale.x)));
			Collider forme;
			if (f.axe >= 0)
			{
				MeshCollider mc = a.choc.AddComponent<MeshCollider>();
				mc.convex = true;
				mc.sharedMesh = Rouleau(f.axe);
				forme = mc;
			}
			else
			{
				forme = a.choc.AddComponent<BoxCollider>();
			}
			forme.sharedMaterial = MatierePhysique(a.fiche.matiere);
			// ne pousse ni ne retient le joueur pendant sa course
			PlayerController joueur = GameManager.I != null ? GameManager.I.LocalPlayer : null;
			if (joueur != null)
			{
				foreach (Collider c in joueur.GetComponents<Collider>())
				{
					if (c.enabled)
					{
						Physics.IgnoreCollision(forme, c);
					}
				}
			}
			Rigidbody r = a.t.gameObject.AddComponent<Rigidbody>();
			r.mass = a.fiche.masse;
			r.linearDamping = 0.05f;
			r.angularDamping = a.fiche.rond ? 0.5f : 0.3f;
			r.maxAngularVelocity = 18f;
			r.maxLinearVelocity = 14f;
			r.maxDepenetrationVelocity = 1.5f;
			r.interpolation = RigidbodyInterpolation.Interpolate;
			r.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
			a.corps = r;
			a.contact = a.t.gameObject.AddComponent<DecorContact>();
			a.contact.moteur = this;
		}

		private void RetirerCorps(Actif a)
		{
			if (a.contact != null)
			{
				Destroy(a.contact);
			}
			if (a.corps != null)
			{
				Destroy(a.corps);
			}
			if (a.choc != null)
			{
				// une flèche plantée pendant le mouvement reste sur l'objet
				for (int i = a.choc.transform.childCount - 1; i >= 0; i--)
				{
					a.choc.transform.GetChild(i).SetParent(a.t, worldPositionStays: true);
				}
				a.choc.SetActive(false);
				Destroy(a.choc);
			}
			a.contact = null;
			a.corps = null;
			a.choc = null;
		}

		/// Objets posés sur `t`. Faux si l'un d'eux n'a pas le droit de bouger : il resterait en l'air.
		private static bool Dessus(Transform t, out List<Transform> poses)
		{
			poses = null;
			Bounds b = Encombrement(t);
			// voisins avec collision
			int n = Physics.OverlapBoxNonAlloc(new Vector3(b.center.x, b.max.y + 0.03f, b.center.z), new Vector3(b.extents.x * 0.7f, 0.05f, b.extents.z * 0.7f), proches, Quaternion.identity, -1, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < n; i++)
			{
				Collider c = proches[i];
				if (c is TerrainCollider || c is CharacterController || c.transform.IsChildOf(t) || c.bounds.min.y < b.max.y - 0.12f || c.GetComponentInParent<Rigidbody>() != null)
				{
					continue;
				}
				LODGroup lod = c.GetComponentInParent<LODGroup>();
				if (lod == null || !Fichee(lod.name, out _) || !EstMobile(lod.transform))
				{
					return false;
				}
				if (poses == null || !poses.Contains(lod.transform))
				{
					(poses ??= new List<Transform>()).Add(lod.transform);
				}
			}
			// voisins sans collision : le haut d'une pile, une lampe, une flamme
			if (t.parent == null)
			{
				return true;
			}
			for (int i = 0; i < t.parent.childCount; i++)
			{
				Transform v = t.parent.GetChild(i);
				Vector3 p = v.position;
				if (v == t || Mathf.Abs(p.x - b.center.x) > b.extents.x + 0.6f || Mathf.Abs(p.z - b.center.z) > b.extents.z + 0.6f || p.y < b.min.y - 0.1f || p.y > b.max.y + 1.2f)
				{
					continue;
				}
				if (Fichee(v.name, out _) && v.TryGetComponent(out LODGroup _))
				{
					Bounds h = Encombrement(v);
					if (Pose(h) && (poses == null || !poses.Contains(v)))
					{
						if (!EstMobile(v))
						{
							return false;
						}
						(poses ??= new List<Transform>()).Add(v);
					}
					continue;
				}
				Renderer r = v.GetComponentInChildren<Renderer>();
				if (r != null ? Pose(r.bounds) : (v.GetComponentInChildren<Light>() != null && b.Contains(new Vector3(p.x, Mathf.Min(p.y, b.center.y), p.z)) && p.y < b.max.y + 0.6f))
				{
					return false;
				}
			}
			return true;

			bool Pose(Bounds h) => h.min.y > b.max.y - 0.12f && h.min.y < b.max.y + 0.06f && Mathf.Abs(h.center.x - b.center.x) < b.extents.x + 0.05f && Mathf.Abs(h.center.z - b.center.z) < b.extents.z + 0.05f;
		}

		private void Update()
		{
			Traiter();
			float dt = Time.deltaTime;
			WorldGenerator monde = GameManager.I != null ? GameManager.I.world : null;
			for (int i = actifs.Count - 1; i >= 0; i--)
			{
				Actif a = actifs[i];
				if (a.t == null)
				{
					actifs.RemoveAt(i);
					continue;
				}
				a.age += dt;
				if (a.attente)
				{
					// plus personne dedans : l'objet redevient solide
					if ((Time.frameCount + i) % 12 == 0 && Rendre(a, a.age > 30f))
					{
						actifs.RemoveAt(i);
					}
					continue;
				}
				if (a.corps == null || !a.t.gameObject.activeInHierarchy)
				{
					Poser(a, i);
					continue;
				}
				Vector3 centre = a.corps.worldCenterOfMass;
				if (a.surTerrain && monde != null)
				{
					float sol = monde.HeightAt(centre.x, centre.z);
					if (centre.y < sol - 0.5f)
					{
						// passé sous le terrain : ramené dessus une fois, sinon à sa place d'origine
						if (++a.secours > 1)
						{
							Ramener(a, i);
							continue;
						}
						a.corps.position += Vector3.up * (sol + a.hauteur + 0.05f - centre.y);
						a.corps.linearVelocity = Vector3.zero;
						continue;
					}
				}
				Vector3 ecart = a.t.position - a.depart;
				if (ecart.y < -45f || ecart.sqrMagnitude > 60f * 60f)
				{
					Ramener(a, i);
					continue;
				}
				// ce qui dévale une pente finit par s'arrêter
				ecart.y = 0f;
				float frein = Mathf.Max(Mathf.InverseLerp(9f, 16f, ecart.magnitude), Mathf.InverseLerp(7f, 14f, a.age));
				a.corps.angularDamping = Mathf.Lerp(a.fiche.rond ? 0.5f : 0.3f, 6f, frein);
				if (a.contact != null && a.contact.AuSol)
				{
					a.corps.linearDamping = Mathf.Lerp(0.05f, 3f, frein);
				}
				float v = a.corps.linearVelocity.magnitude;
				bool immobile = a.contact != null && a.contact.AuSol && v < 0.07f && a.corps.angularVelocity.magnitude < 0.2f;
				a.calme = immobile ? a.calme + dt : 0f;
				if (a.corps.IsSleeping() || a.calme > 0.5f || (a.age > 18f && v < 0.6f) || a.age > 40f)
				{
					Poser(a, i);
				}
			}
			if (actifs.Count == 0 && demandes.Count == 0)
			{
				enabled = false;
			}
		}

		private void Traiter()
		{
			int n = Mathf.Min(demandes.Count, ReveilsParImage);
			for (int i = 0; i < n; i++)
			{
				Demande d = demandes[i];
				if (d.t == null || (d.souffle && Abrite(d)))
				{
					continue;
				}
				Actif a = Reveiller(d.t);
				if (a == null || a.corps == null)
				{
					continue;
				}
				if (d.balle)
				{
					a.corps.AddForceAtPosition(d.impulsion, d.point, ForceMode.Impulse);
				}
				else
				{
					a.corps.linearVelocity = d.vitesse;
					a.corps.angularVelocity = d.rotation;
				}
				a.calme = 0f;
			}
			demandes.RemoveRange(0, n);
		}

		/// Un mur entre l'explosion et l'objet le protège ; un autre petit objet, non.
		private static bool Abrite(Demande d)
		{
			if (d.distance < 1.2f || !Physics.Linecast(d.origine, Encombrement(d.t).center, out RaycastHit h, ~((1 << 2) | (1 << PropLibrary.SmallLayer)), QueryTriggerInteraction.Ignore))
			{
				return false;
			}
			if (h.collider is CharacterController || h.collider.transform.IsChildOf(d.t))
			{
				return false;
			}
			LODGroup lod = h.collider.GetComponentInParent<LODGroup>();
			return lod == null || !Fichee(lod.name, out _);
		}

		private void Ramener(Actif a, int i)
		{
			RetirerCorps(a);
			a.t.SetPositionAndRotation(a.depart, a.rotationDepart);
			Rendre(a, true);
			actifs.RemoveAt(i);
		}

		private void Poser(Actif a, int i)
		{
			RetirerCorps(a);
			// déplacé, un objet léger ne doit ni barrer une porte ni coincer quelqu'un
			if (a.fiche.masse < MasseSolide && (a.t.position - a.depart).sqrMagnitude > 0.04f)
			{
				foreach (Collider c in a.eteints)
				{
					if (c != null)
					{
						c.gameObject.layer = PropLibrary.SmallLayer;
					}
				}
			}
			if (Rendre(a, false))
			{
				actifs.RemoveAt(i);
				return;
			}
			a.attente = true;
			a.age = 0f;
		}

		/// Rallume les collisions d'origine. Faux si quelqu'un se tient dedans : on attend qu'il s'écarte.
		private static bool Rendre(Actif a, bool force)
		{
			bool solide = false;
			foreach (Collider c in a.eteints)
			{
				solide |= c != null && c.gameObject.layer != PropLibrary.SmallLayer;
			}
			if (solide)
			{
				Bounds b = Encombrement(a.t);
				int n = Physics.OverlapBoxNonAlloc(b.center, b.extents + Vector3.one * 0.05f, proches, Quaternion.identity, -1, QueryTriggerInteraction.Ignore);
				bool dedans = false;
				for (int i = 0; i < n; i++)
				{
					dedans |= proches[i] is CharacterController;
				}
				if (dedans && !force)
				{
					return false;
				}
				if (dedans)
				{
					// quelqu'un campe dessus : il le traversera
					foreach (Collider c in a.eteints)
					{
						if (c != null)
						{
							c.gameObject.layer = PropLibrary.SmallLayer;
						}
					}
				}
			}
			foreach (Collider c in a.eteints)
			{
				if (c != null)
				{
					c.enabled = true;
				}
			}
			return true;
		}

		// ============================================================ CHOCS

		internal void Contact(DecorContact source, Collision c)
		{
			Actif a = Trouver(source.transform);
			if (a == null || a.corps == null || c.contactCount == 0)
			{
				return;
			}
			float v = c.relativeVelocity.magnitude;
			Vector3 point = c.GetContact(0).point;
			if (v > 1.1f && Time.time - a.son > 0.16f && Time.time > sonGlobal)
			{
				a.son = Time.time;
				sonGlobal = Time.time + 0.045f; // la réserve de sources est partagée avec tout le jeu
				Son(a.fiche, point, Mathf.InverseLerp(0.8f, 6f, v));
			}
			if (v > 3.2f && a.fiche.masse > 3f && c.collider is TerrainCollider)
			{
				Fx.Dust(point, 0.25f, new Color(0.45f, 0.4f, 0.33f), 3, 0.5f);
			}
			// réaction en chaîne : le bidon lancé renverse la chaise
			if (v < 1.5f || c.rigidbody != null)
			{
				return;
			}
			LODGroup lod = c.collider.GetComponentInParent<LODGroup>();
			if (lod == null || !Fichee(lod.name, out Fiche f) || demandes.Count > MaxActifs)
			{
				return;
			}
			float dv = Mathf.Min(c.impulse.magnitude * 0.6f / f.masse, 4f);
			if (dv < 0.35f || !EstMobile(lod.transform))
			{
				return;
			}
			Vector3 dir = Encombrement(lod.transform).center - a.corps.worldCenterOfMass;
			dir.y = Mathf.Max(0f, dir.y);
			demandes.Add(new Demande { t = lod.transform, balle = true, point = point, impulsion = dir.normalized * dv * f.masse });
		}

		private static void Son(Fiche f, Vector3 point, float force)
		{
			if (GameAudio.I == null)
			{
				return;
			}
			float volume = Mathf.Lerp(0.12f, 0.75f, force) * Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(0.2f, 6f, f.masse));
			float aigu = Mathf.Lerp(1.5f, 0.9f, Mathf.InverseLerp(0.2f, 20f, f.masse));
			switch (f.matiere)
			{
			case Matiere.Metal:
				GameAudio.I.Play("Bang", point, volume, 28f, 0.12f, aigu * 1.3f);
				break;
			case Matiere.Bois:
				GameAudio.I.Play("HitWood", point, volume, 24f, 0.12f, aigu);
				break;
			case Matiere.Plastique:
				GameAudio.I.Play("HitWood", point, volume * 0.6f, 18f, 0.15f, aigu * 1.35f);
				break;
			default:
				GameAudio.I.Play("Stone", point, volume * 0.6f, 15f, 0.12f, 0.6f);
				break;
			}
		}

		private void OnDestroy()
		{
			if (instance == this)
			{
				instance = null;
			}
		}
	}

	/// <summary>Présent seulement pendant le mouvement d'un petit objet : transmet ses chocs.</summary>
	public class DecorContact : MonoBehaviour
	{
		/// Touche quelque chose en ce moment.
		public bool AuSol => Time.time - dernier < 0.15f;

		private float dernier = -1f;

		internal DecorPhysique moteur;

		private void OnCollisionEnter(Collision c)
		{
			dernier = Time.time;
			if (moteur != null)
			{
				moteur.Contact(this, c);
			}
		}

		private void OnCollisionStay(Collision c)
		{
			dernier = Time.time;
		}
	}
}
