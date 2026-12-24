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

		public static void Write(string path, WorldSave d)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			string text = path + ".tmp";
			File.WriteAllText(text, d.ToJson());
			if (File.Exists(path))
			{
				File.Delete(path);
			}
			File.Move(text, path);
		}

		public static WorldSave Read(string path)
		{
			if (!File.Exists(path))
			{
				return null;
			}
			return FromJson(File.ReadAllText(path));
		}

		public void WipeMap(bool full)
		{
			blocks.Clear();
			placed.Clear();
			depleted.Clear();
			searched.Clear();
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
