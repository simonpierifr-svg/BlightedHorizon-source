using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BlightedHorizon
{
	[Serializable]
	public class WorldSave
	{
		[Serializable]
		public class Block
		{
			public byte piece;

			public byte tier;

			public byte edge;

			public int building;

			public int x;

			public int y;

			public int z;

			public Vector3 origin;

			public float yaw;

			public float health;
		}

		[Serializable]
		public class Ride
		{
			public byte kind;

			public Vector3 pos;

			public float yaw;
		}

		[Serializable]
		public class Placed
		{
			public string kind;

			public string contents;

			public string owner;

			public string lockOwner;

			public string auth;

			public string code;

			public ulong ownerId;

			public Vector3 pos;

			public float yaw;

			public float health;

			public bool active;
		}

		/// Caisse du monde déjà ouverte mais pas vidée.
		[Serializable]
		public class Caisse
		{
			public int index;

			public string contents;
		}

		/// Machine du monde (recycleur, excavatrice) où un joueur a laissé des objets.
		[Serializable]
		public class Machine
		{
			public string kind;

			public string contents;

			public Vector3 pos;
		}

		[Serializable]
		public class Survivor
		{
			public string name;

			public string inventory;

			public string blueprints;

			public float health;

			public float hunger;

			public float thirst;

			public float infection;

			public Vector3 position;
		}

		public int version = 2;

		public int seed;

		// règles de génération de l'île : 0 = sauvegardes d'avant les bâtiments manquants, qui gardent leur île telle quelle
		public int monde;

		public int day;

		public int nights;

		public int kills;

		public float time;

		public List<int> depleted = new List<int>();

		public List<int> searched = new List<int>();

		public List<Block> blocks = new List<Block>();

		public List<Placed> placed = new List<Placed>();

		public List<Ride> vehicles = new List<Ride>();

		public List<Survivor> survivors = new List<Survivor>();

		// champs ajoutés après coup : absents des anciennes sauvegardes, ils restent vides
		public List<float> barricades = new List<float>();

		public List<Caisse> caisses = new List<Caisse>();

		public List<Machine> machines = new List<Machine>();

		// infectés de la horde en cours qui restent à affronter (0 : aucune horde, ou vague déjà passée)
		public int horde;

		public string inventory;

		public float health;

		public float hunger;

		public float thirst;

		public float infection;

		public Vector3 position;

		public bool hasPlayer;

		// vrai juste après le passage d'une ancienne sauvegarde aux nouveaux lieux
		[NonSerialized]
		public bool migre;

		public Survivor Find(string name)
		{
			return survivors.Find((Survivor s) => s.name == name);
		}

		public string ToJson()
		{
			return JsonUtility.ToJson(this);
		}

		public static WorldSave FromJson(string json)
		{
			if (!string.IsNullOrEmpty(json))
			{
				return JsonUtility.FromJson<WorldSave>(json);
			}
			return null;
		}

		// objets posés du monde qui ne sont pas des objets de sac
		private static readonly string[] Speciaux = new string[8] { "sac", "largage", "caisse_verrouillee", "recycleur", "comptoir", "roue", "table_cartes", "excavatrice" };

		/// Remet d'aplomb une sauvegarde d'une autre version : listes et textes absents, valeurs hors limites, objets posés retirés du jeu.
		/// Le contenu d'un objet posé inconnu est rendu dans un sac au même endroit. Renvoie le nombre d'éléments corrigés.
		public int Completer()
		{
			int n = 0;
			depleted ??= new List<int>();
			searched ??= new List<int>();
			blocks ??= new List<Block>();
			placed ??= new List<Placed>();
			vehicles ??= new List<Ride>();
			survivors ??= new List<Survivor>();
			barricades ??= new List<float>();
			caisses ??= new List<Caisse>();
			machines ??= new List<Machine>();
			horde = Mathf.Max(0, horde);
			day = Mathf.Max(1, day);
			n += blocks.RemoveAll((Block b) => b == null || b.piece > 6);
			foreach (Block b in blocks)
			{
				if (b.tier != BuildingRules.Clamp(b.tier))
				{
					b.tier = (byte)BuildingRules.Clamp(b.tier);
					n++;
				}
			}
			n += placed.RemoveAll((Placed p) => p == null || string.IsNullOrEmpty(p.kind) && string.IsNullOrEmpty(p.contents));
			for (int i = placed.Count - 1; i >= 0; i--)
			{
				Placed p = placed[i];
				p.contents ??= "";
				if (!string.IsNullOrEmpty(p.kind) && (Items.Get(p.kind) != null || Array.IndexOf(Speciaux, p.kind) >= 0))
				{
					if (p.health <= 0f)
					{
						p.health = Items.Solidite(p.kind);
						n++;
					}
					continue;
				}
				n++;
				if (p.contents.Length == 0)
				{
					placed.RemoveAt(i);
					continue;
				}
				p.kind = "sac";
				p.health = 200f;
				p.active = false;
				p.lockOwner = p.auth = p.code = null;
			}
			survivors.RemoveAll((Survivor s) => s == null || s.name == null);
			caisses.RemoveAll((Caisse c) => c == null || string.IsNullOrEmpty(c.contents));
			machines.RemoveAll((Machine m) => m == null || string.IsNullOrEmpty(m.contents));
			return n;
		}

		/// L'écriture ne laisse jamais le joueur sans fichier entier : le précédent devient la copie .bak jusqu'à la fois suivante.
		public static void Write(string path, WorldSave d)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			string text = path + ".tmp";
			File.WriteAllText(text, d.ToJson());
			if (File.Exists(path))
			{
				if (File.Exists(path + ".bak"))
				{
					File.Delete(path + ".bak");
				}
				File.Move(path, path + ".bak");
			}
			File.Move(text, path);
		}

		public static bool Exists(string path)
		{
			return File.Exists(path) || File.Exists(path + ".bak");
		}

		public static WorldSave Read(string path)
		{
			return Read<WorldSave>(path);
		}

		/// Relit une sauvegarde de n'importe quelle version ; si le fichier est coupé ou absent, sa copie .bak prend le relais.
		public static T Read<T>(string path) where T : WorldSave
		{
			foreach (string p in new string[2] { path, path + ".bak" })
			{
				if (!File.Exists(p))
				{
					continue;
				}
				T d = null;
				try
				{
					d = JsonUtility.FromJson<T>(File.ReadAllText(p));
				}
				catch (ArgumentException)
				{
					Debug.LogWarning("[Blighted Horizon] Sauvegarde illisible : " + p);
				}
				if (d != null)
				{
					d.Completer();
					return d;
				}
			}
			return null;
		}

		public void WipeMap(bool full)
		{
			blocks.Clear();
			placed.Clear();
			depleted.Clear();
			searched.Clear();
			barricades.Clear();
			caisses.Clear();
			machines.Clear();
			if (full)
			{
				survivors.Clear();
				hasPlayer = false;
				inventory = null;
			}
		}

		public static int Wipe(string dir)
		{
			if (!Directory.Exists(dir))
			{
				return 0;
			}
			int num = 0;
			string[] files = Directory.GetFiles(dir);
			for (int i = 0; i < files.Length; i++)
			{
				File.Delete(files[i]);
				num++;
			}
			return num;
		}
	}
}
