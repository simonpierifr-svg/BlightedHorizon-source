using System.Collections.Generic;

namespace BlightedHorizon
{
	public static class Items
	{
		public static bool Creative;

		private static readonly Dictionary<string, ItemDef> db;

		public static readonly string[] WearSlots;

		public static IEnumerable<ItemDef> All => db.Values;

		public static ItemDef Define(string id)
		{
			ItemDef itemDef = Get(id);
			if (itemDef != null)
			{
				return itemDef;
			}
			itemDef = new ItemDef
			{
				id = id,
				name = id
			};
			db[id] = itemDef;
			return itemDef;
		}

		public static ItemDef Get(string id)
		{
			if (id == null || !db.TryGetValue(id, out var value))
			{
				return null;
			}
			return value;
		}

		/// Résistance d'un objet posé quand il est neuf.
		public static float Solidite(string kind)
		{
			return kind switch
			{
				"armoire_outils" => 1000f,
				"porte_metal" => 1200f,
				"porte_bois" => 300f,
				"sacs_sable" => 1500f,
				"barricade_piques" => 600f,
				"piege" => 150f,
				_ => 200f,
			};
		}

		/// L'objet a un état qu'on peut réparer ; condition maximale dans max. Un objet à poser neuf porte 0, abîmé sa résistance restante.
		public static bool Usable(ItemDef d, out float max)
		{
			max = ((d == null) ? 0f : ((d.kind == ItemKind.Deployable) ? Solidite(d.id) : d.maxCondition));
			return max > 0f;
		}

		/// État de 0 à 1 pour l'affichage ; -1 quand il n'y a rien à montrer (ressource, objet à poser neuf).
		public static float Etat(ItemStack st)
		{
			ItemDef d = st.Def;
			if (st.IsEmpty || !Usable(d, out float max) || (d.kind == ItemKind.Deployable && st.condition <= 0f))
			{
				return -1f;
			}
			return UnityEngine.Mathf.Clamp01(st.condition / max);
		}

		/// Condition à donner à un objet posé qu'on ramasse : 0 s'il est intact.
		public static float EtatRamasse(string kind, float resistance)
		{
			return (resistance >= Solidite(kind) - 0.5f) ? 0f : UnityEngine.Mathf.Max(1f, UnityEngine.Mathf.Round(resistance));
		}

		private static ItemDef Add(string id, string name, ItemKind kind, int stack, string desc)
		{
			ItemDef itemDef = new ItemDef
			{
				id = id,
				name = name,
				kind = kind,
				stack = stack,
				desc = desc
			};
			db[id] = itemDef;
			return itemDef;
		}

		static Items()
		{
			db = new Dictionary<string, ItemDef>();
			WearSlots = new string[5] { "Tête", "Torse", "Jambes", "Pieds", "Mains" };
			Add("bois", "Bois", ItemKind.Resource, 1000, "Récolté sur les arbres. Sert à presque tout.").tint = Palette.Hex("8A6A48");
			Add("pierre", "Pierre", ItemKind.Resource, 1000, "Récoltée sur les rochers.").tint = Palette.Hex("8C8A84");
			Add("minerai", "Minerai de métal", ItemKind.Resource, 1000, "Se fond dans un fourneau pour donner du métal.").tint = Palette.Hex("7A5A48");
			Add("metal", "Fragments de métal", ItemKind.Resource, 1000, "Métal fondu, pour les outils et la construction solide.").tint = Palette.Hex("9AA0A4");
			Add("tissu", "Tissu", ItemKind.Resource, 200, "Trouvé dans les ruines. Bandages, lit de camp.").tint = Palette.Hex("A89A80");
			Add("charbon", "Charbon", ItemKind.Resource, 1000, "Produit par le fourneau. Sert à fabriquer la poudre.").tint = Palette.Hex("2A2A2A");
			Add("poudre", "Poudre", ItemKind.Resource, 500, "Pour fabriquer des munitions.").tint = Palette.Hex("3A3A36");
			Add("pieces", "Pièces mécaniques", ItemKind.Resource, 100, "Ressorts, engrenages, vis : récupérés dans les épaves et les caisses.").tint = Palette.Hex("B08A3A");
			Add("ferraille", "Ferraille", ItemKind.Resource, 1000, "Débris de métal récupérés en cassant fûts et épaves.").tint = Palette.Hex("6E6A60");
			ItemDef itemDef = Add("caillou", "Caillou", ItemKind.Tool, 1, "Un caillou bien en main. Récolte lentement bois et pierre.");
			itemDef.damage = 12f;
			itemDef.woodPower = 0.5f;
			itemDef.stonePower = 0.5f;
			itemDef.cooldown = 0.75f;
			itemDef.range = 2f;
			itemDef.tint = Palette.Hex("8C8A84");
			ItemDef itemDef2 = Add("hachette", "Hachette", ItemKind.Tool, 1, "Abat les arbres bien plus vite.");
			itemDef2.damage = 22f;
			itemDef2.woodPower = 1.6f;
			itemDef2.stonePower = 0.3f;
			itemDef2.maxCondition = 200f;
			itemDef2.model = "hatchet";
			itemDef2.tint = Palette.Hex("8A6A48");
			ItemDef itemDef3 = Add("pioche", "Pioche", ItemKind.Tool, 1, "Casse les rochers et en extrait le minerai.");
			itemDef3.damage = 24f;
			itemDef3.woodPower = 0.3f;
			itemDef3.stonePower = 1.6f;
			itemDef3.maxCondition = 200f;
			itemDef3.cooldown = 1f;
			itemDef3.model = "picke_dirty_01";
			itemDef3.tint = Palette.Hex("8C8A84");
			ItemDef itemDef4 = Add("marteau", "Marteau", ItemKind.Hammer, 1, "Renforce (clic gauche) ou démolit (clic droit) tes constructions.");
			itemDef4.damage = 8f;
			itemDef4.model = "cross_pein_hammer";
			itemDef4.tint = Palette.Hex("B0B4B8");
			Add("plan", "Plan de construction", ItemKind.BuildPlan, 1, "Clic gauche pour poser, clic droit pour changer de pièce, R pour tourner.").tint = Palette.Hex("6FA8B8");
			ItemDef itemDef5 = Add("pied_de_biche", "Pied-de-biche", ItemKind.Melee, 1, "Arme de mêlée solide. Peut arracher une tête.");
			itemDef5.damage = 35f;
			itemDef5.cooldown = 0.7f;
			itemDef5.range = 2.4f;
			itemDef5.maxCondition = 40f;
			itemDef5.model = "crowbar_01";
			itemDef5.woodPower = 0.4f;
			itemDef5.stonePower = 0.4f;
			itemDef5.tint = Palette.Hex("8A3A2A");
			ItemDef itemDef6 = Add("lance", "Lance en bois", ItemKind.Melee, 1, "Allonge supérieure, se fabrique avec du bois.");
			itemDef6.damage = 30f;
			itemDef6.cooldown = 0.9f;
			itemDef6.range = 3f;
			itemDef6.maxCondition = 60f;
			itemDef6.tint = Palette.Hex("8A6A48");
			ItemDef itemDef7 = Add("pistolet", "Pistolet", ItemKind.Gun, 1, "Bruyant. Chaque balle compte.");
			itemDef7.damage = 50f;
			itemDef7.cooldown = 0.5f;
			itemDef7.ammo = "balles";
			itemDef7.maxCondition = 120f;
			itemDef7.noise = 60f;
			itemDef7.model = "Pistol";
			itemDef7.tint = Palette.Hex("2A2C2E");
			Add("balles", "Balles de pistolet", ItemKind.Ammo, 64, "Munitions de pistolet.").tint = Palette.Hex("B08A3A");
			ItemDef itemDef8 = Add("machette", "Machette", ItemKind.Melee, 1, "Lame lourde : tranche les membres et les branches.");
			itemDef8.damage = 40f;
			itemDef8.cooldown = 0.6f;
			itemDef8.range = 2.3f;
			itemDef8.maxCondition = 80f;
			itemDef8.woodPower = 0.7f;
			itemDef8.tint = Palette.Hex("6E6A60");
			ItemDef itemDef9 = Add("batte", "Batte de baseball", ItemKind.Melee, 1, "Assomme et fait reculer les infectés.");
			itemDef9.damage = 32f;
			itemDef9.cooldown = 0.75f;
			itemDef9.range = 2.5f;
			itemDef9.maxCondition = 70f;
			itemDef9.tint = Palette.Hex("A07A50");
			ItemDef itemDef10 = Add("masse", "Masse", ItemKind.Melee, 1, "Très lente : écrase les crânes et casse la pierre.");
			itemDef10.damage = 75f;
			itemDef10.cooldown = 1.4f;
			itemDef10.range = 2.3f;
			itemDef10.maxCondition = 120f;
			itemDef10.stonePower = 1.2f;
			itemDef10.woodPower = 0.3f;
			itemDef10.tint = Palette.Hex("5A5C5E");
			ItemDef itemDef11 = Add("fusil_chasse", "Fusil de chasse", ItemKind.Gun, 1, "Fusil à verrou, 5 coups. Précis et puissant : idéal pour chasser.");
			itemDef11.damage = 110f;
			itemDef11.cooldown = 1.3f;
			itemDef11.ammo = "munitions_fusil";
			itemDef11.mag = 5;
			itemDef11.noise = 95f;
			itemDef11.maxCondition = 150f;
			itemDef11.reload = 3f;
			itemDef11.spread = 0.0015f;
			itemDef11.recoil = 4.5f;
			itemDef11.tint = Palette.Hex("6E5038");
			ItemDef itemDef12 = Add("fusil_pompe", "Fusil à canon double", ItemKind.Gun, 1, "Deux coups de chevrotine : dévastateur de près.");
			itemDef12.damage = 16f;
			itemDef12.pellets = 9;
			itemDef12.cooldown = 0.45f;
			itemDef12.ammo = "cartouches";
			itemDef12.mag = 2;
			itemDef12.noise = 85f;
			itemDef12.maxCondition = 120f;
			itemDef12.reload = 2.4f;
			itemDef12.spread = 0.055f;
			itemDef12.recoil = 6f;
			itemDef12.tint = Palette.Hex("4A3A2A");
			ItemDef itemDef13 = Add("fusil_assaut", "Fusil d'assaut", ItemKind.Gun, 1, "Tir automatique, 30 coups. Très bruyant : toute la zone l'entend.");
			itemDef13.damage = 36f;
			itemDef13.cooldown = 0.1f;
			itemDef13.auto = true;
			itemDef13.ammo = "munitions_fusil";
			itemDef13.mag = 30;
			itemDef13.noise = 110f;
			itemDef13.maxCondition = 200f;
			itemDef13.reload = 2.6f;
			itemDef13.spread = 0.012f;
			itemDef13.recoil = 1.4f;
			itemDef13.tint = Palette.Hex("3A3226");
			ItemDef itemDef14 = Add("arc", "Arc", ItemKind.Gun, 1, "Silencieux. Les flèches suivent une vraie trajectoire.");
			itemDef14.damage = 55f;
			itemDef14.cooldown = 0.9f;
			itemDef14.ammo = "fleche";
			itemDef14.mag = 1;
			itemDef14.noise = 3f;
			itemDef14.projectile = 55f;
			itemDef14.reload = 0.7f;
			itemDef14.maxCondition = 100f;
			itemDef14.recoil = 0.5f;
			itemDef14.tint = Palette.Hex("8A6A48");
			ItemDef itemDef15 = Add("arbalete", "Arbalète", ItemKind.Gun, 1, "Silencieuse et puissante, mais longue à recharger.");
			itemDef15.damage = 95f;
			itemDef15.cooldown = 0.5f;
			itemDef15.ammo = "carreau";
			itemDef15.mag = 1;
			itemDef15.noise = 5f;
			itemDef15.projectile = 80f;
			itemDef15.reload = 2.6f;
			itemDef15.maxCondition = 120f;
			itemDef15.recoil = 1f;
			itemDef15.tint = Palette.Hex("6E5038");
			ItemDef itemDef16 = Add("viande_crue", "Viande crue", ItemKind.Food, 20, "À cuire sur un feu de camp. Crue, elle nourrit peu et rend malade.");
			itemDef16.hunger = 8f;
			itemDef16.infection = 4f;
			itemDef16.tint = Palette.Hex("A0403A");
			ItemDef itemDef17 = Add("viande_cuite", "Viande cuite", ItemKind.Food, 20, "Grillée au feu de camp : très nourrissante.");
			itemDef17.hunger = 45f;
			itemDef17.heal = 5f;
			itemDef17.tint = Palette.Hex("7A4A2A");
			Add("peau", "Peau", ItemKind.Resource, 50, "Peau d'animal : se découpe en tissu.").tint = Palette.Hex("8A6A50");
			Add("cartouches", "Cartouches de chevrotine", ItemKind.Ammo, 32, "Pour le fusil à canon double.").tint = Palette.Hex("A0302A");
			Add("munitions_fusil", "Munitions de fusil", ItemKind.Ammo, 60, "Pour le fusil de chasse et le fusil d'assaut.").tint = Palette.Hex("C09A40");
			Add("fleche", "Flèche", ItemKind.Ammo, 24, "Pour l'arc. Se ramasse si elle ne casse pas.").tint = Palette.Hex("8A6A48");
			Add("carreau", "Carreau", ItemKind.Ammo, 24, "Pour l'arbalète.").tint = Palette.Hex("6E6A60");
			ItemDef itemDef18 = Add("conserve", "Conserve", ItemKind.Food, 10, "Haricots froids. Calme la faim.");
			itemDef18.hunger = 35f;
			itemDef18.tint = Palette.Hex("A04A30");
			ItemDef itemDef19 = Add("eau", "Bouteille d'eau", ItemKind.Food, 10, "Eau potable.");
			itemDef19.thirst = 40f;
			itemDef19.tint = Palette.Hex("6FA8B8");
			ItemDef itemDef20 = Add("bandage", "Bandage", ItemKind.Medical, 10, "Soigne les blessures.");
			itemDef20.heal = 30f;
			itemDef20.tint = Palette.Hex("E0DCD0");
			ItemDef itemDef21 = Add("trousse", "Trousse de soins", ItemKind.Medical, 5, "Soigne beaucoup et réduit un peu l'infection.");
			itemDef21.heal = 70f;
			itemDef21.infection = -10f;
			itemDef21.tint = Palette.Hex("C8472F");
			ItemDef itemDef22 = Add("inhibiteur", "Inhibiteur", ItemKind.Medical, 5, "Fait redescendre l'infection.");
			itemDef22.infection = -30f;
			itemDef22.tint = Palette.Virus;
			Add("coffre", "Coffre", ItemKind.Deployable, 1, "Stocke 18 objets.").tint = Palette.Hex("8A6A48");
			Add("lit", "Lit de camp", ItemKind.Deployable, 1, "Tu réapparais ici après ta mort.").tint = Palette.Hex("4E5A44");
			Add("feu", "Feu de camp", ItemKind.Deployable, 1, "Éclaire et réchauffe. Les infectés le voient de loin.").tint = Palette.Hex("E8B923");
			Add("fourneau", "Fourneau", ItemKind.Deployable, 1, "Fond le minerai en métal (avec du bois).").tint = Palette.Hex("6E6A60");
			Add("etabli", "Établi", ItemKind.Deployable, 1, "Permet de fabriquer les objets avancés à proximité.").tint = Palette.Hex("8A6A48");
			Add("porte_bois", "Porte en bois", ItemKind.Deployable, 1, "Se pose dans un encadrement de porte.").tint = Palette.Hex("8A6A48");
			Add("porte_metal", "Porte en métal", ItemKind.Deployable, 1, "Bien plus résistante aux infectés.").tint = Palette.Hex("9AA0A4");
			Extra();
			Eco();
			Rust();
		}

		private static void Eco()
		{
			Res("bons", "Bons de la Garde", 1000, "Monnaie de la base militaire de la Garde. On en trouve un peu partout ; le comptoir de la base les accepte.", "C9B26A");
			Res("ressort", "Ressort", 20, "Composant. Se recycle en ferraille et métal raffiné.", "8C8F92");
			Res("engrenages", "Engrenages", 20, "Composant. Se recycle en ferraille et métal.", "A08C5A");
			Res("circuit", "Circuit électronique", 20, "Composant précieux. Le recycleur en tire de la ferraille et des bons.", "3E7A46");
			Res("ruban", "Ruban adhésif", 20, "Composant. Se recycle en tissu.", "8E8E86");
			Res("batterie", "Batterie", 10, "Composant. Se recycle en ferraille, soufre et bons.", "3B4A5A");
			Res("fusible", "Fusible", 10, "Remet sous tension un lecteur de carte en panne. Se recycle en ferraille.", "D0C090");
			Res("carte_verte", "Carte d'accès verte", 1, "Ouvre les portes à lecteur vert (avant-postes militaires). Usage unique.", "3E9A52");
			Res("carte_bleue", "Carte d'accès bleue", 1, "Ouvre les portes à lecteur bleu (plateforme, cargo). Usage unique.", "3A6AB8");
			Res("carte_rouge", "Carte d'accès rouge", 1, "Ouvre la salle forte du bunker. Usage unique.", "B83A32");
			Deploy("recycleur", "Recycleur", "Machine de la base : transforme objets et composants en ressources.", "5A6A5E");
			Deploy("comptoir", "Comptoir d'échange", "Commerce contre des bons de la Garde.", "C9B26A");
			ItemDef itemDef = Add("canne_peche", "Canne à pêche", ItemKind.Tool, 1, "Clic au bord de l'eau pour lancer ; quand le bouchon plonge, clic pour ferrer.");
			itemDef.maxCondition = 80f;
			itemDef.tint = Palette.Hex("8A6A48");
			ItemDef itemDef2 = Add("poisson_cru", "Poisson cru", ItemKind.Food, 20, "À griller sur un feu de camp. Cru, il nourrit peu et peut rendre malade.");
			itemDef2.hunger = 10f;
			itemDef2.infection = 3f;
			itemDef2.tint = Palette.Hex("9AA6A2");
			ItemDef itemDef3 = Add("poisson_cuit", "Poisson grillé", ItemKind.Food, 20, "Bien nourrissant.");
			itemDef3.hunger = 30f;
			itemDef3.thirst = -2f;
			itemDef3.tint = Palette.Hex("B07A40");
			Res("bouteille_air", "Bouteille d'air comprimé", 1, "Dans le sac : deux minutes d'air de plus sous l'eau. Pour explorer les fonds et le sas du laboratoire.", "3A6AB8");
			Res("monture_ane", "Âne de bât", 1, "Monture robuste : marche, trot, galop (Maj). E pour monter et descendre.", "8A7A68");
			Res("monture_barque", "Barque à moteur", 1, "Traverse la mer et les lacs. Apparaît sur l'eau la plus proche.", "6E3A2A");
			Deploy("table_cartes", "Table de vingt-et-un", "Camp des Nomades : on mise des bons contre le croupier.", "3E6A46");
			Deploy("roue", "Roue de la fortune", "Camp des Nomades : on mise des bons, la roue décide.", "E8B923");
			Deploy("excavatrice", "Pupitre de l'excavatrice", "Avec du carburant, la machine extrait pierre, minerai et soufre.", "C9A23A");
		}

		private static ItemDef Res(string id, string name, int stack, string desc, string tint)
		{
			ItemDef itemDef = Add(id, name, ItemKind.Resource, stack, desc);
			itemDef.tint = Palette.Hex(tint);
			return itemDef;
		}

		private static ItemDef Wear(string id, string name, int slot, float armor, float bite, float warmth, float toxic, float cond, string desc, string tint)
		{
			ItemDef itemDef = Add(id, name, ItemKind.Wear, 1, desc);
			itemDef.wearSlot = slot;
			itemDef.armor = armor;
			itemDef.biteProtect = bite;
			itemDef.warmth = warmth;
			itemDef.toxic = toxic;
			itemDef.maxCondition = cond;
			itemDef.tint = Palette.Hex(tint);
			return itemDef;
		}

		private static ItemDef Melee(string id, string name, float dmg, float cd, float range, float cond, string model, string desc, string tint)
		{
			ItemDef itemDef = Add(id, name, ItemKind.Melee, 1, desc);
			itemDef.damage = dmg;
			itemDef.cooldown = cd;
			itemDef.range = range;
			itemDef.maxCondition = cond;
			itemDef.model = model;
			itemDef.tint = Palette.Hex(tint);
			return itemDef;
		}

		private static ItemDef Food(string id, string name, int stack, float hunger, float thirst, float heal, float infection, string desc, string tint)
		{
			ItemDef itemDef = Add(id, name, ItemKind.Food, stack, desc);
			itemDef.hunger = hunger;
			itemDef.thirst = thirst;
			itemDef.heal = heal;
			itemDef.infection = infection;
			itemDef.tint = Palette.Hex(tint);
			return itemDef;
		}

		private static void Deploy(string id, string name, string desc, string tint)
		{
			Add(id, name, ItemKind.Deployable, 1, desc).tint = Palette.Hex(tint);
		}

		private static void Extra()
		{
			Res("soufre_brut", "Minerai de soufre", 1000, "Pierre jaune des filons de soufre. Se fond au fourneau.", "D8C04A");
			Res("soufre", "Soufre", 1000, "Fondu au fourneau. Avec du charbon, il donne la poudre.", "E8D25A");
			Res("minerai_riche", "Minerai riche", 1000, "Rare, dans les filons de métal. Se fond en métal raffiné.", "8A6E5E");
			Res("metal_raffine", "Métal raffiné", 1000, "Métal de haute qualité : armures et armes avancées.", "C8CED2");
			Res("os", "Fragments d'os", 1000, "Récupérés en dépeçant. Outils, flèches et armures primitives.", "E0D8C0");
			Res("graisse", "Graisse animale", 1000, "Récupérée en dépeçant. Mélangée au tissu, elle donne du carburant.", "E8DCA8");
			Res("carburant", "Carburant artisanal", 500, "Brûle longtemps : lanternes, cocktails Molotov, fourneau.", "9A5A2A");
			Res("corde", "Corde", 50, "Tissu tressé. Armures en bois, pièges, outils.", "B09A70");
			Res("bache", "Bâche", 20, "Grande toile imperméable. Collecteur d'eau, sac de couchage.", "5E6E5A");
			Res("tuyau", "Tuyau métallique", 20, "Canon d'arme artisanale. Récupéré ou fabriqué à l'établi.", "7E8488");
			Res("lame", "Lame métallique", 20, "Pour couteaux, épées et pièges.", "A8AEB2");
			Res("tole", "Tôle", 20, "Plaque de métal : armures et protections.", "8A9094");
			Res("panneau", "Panneau routier", 20, "Arraché au bord des routes : une armure de fortune.", "C8B040");
			Res("kit_couture", "Kit de couture", 20, "Fil et aiguilles : vêtements et protections solides.", "8A6A50");
			ItemDef itemDef = Add("hache_pierre", "Hachette en pierre", ItemKind.Tool, 1, "Une pierre taillée liée à un manche. Abat les arbres.");
			itemDef.damage = 16f;
			itemDef.woodPower = 1f;
			itemDef.stonePower = 0.2f;
			itemDef.maxCondition = 120f;
			itemDef.model = "wooden_axe";
			itemDef.tint = Palette.Hex("8C8A84");
			ItemDef itemDef2 = Add("pioche_pierre", "Pioche en pierre", ItemKind.Tool, 1, "Primitive mais efficace sur les rochers.");
			itemDef2.damage = 18f;
			itemDef2.woodPower = 0.2f;
			itemDef2.stonePower = 1f;
			itemDef2.cooldown = 1f;
			itemDef2.maxCondition = 120f;
			itemDef2.model = "picke_dirty_01";
			itemDef2.tint = Palette.Hex("8C8A84");
			ItemDef itemDef3 = Add("torche", "Torche", ItemKind.Tool, 1, "Éclaire la nuit en main et peut enflammer un infecté. Se consume lentement.");
			itemDef3.damage = 10f;
			itemDef3.woodPower = 0.2f;
			itemDef3.cooldown = 0.8f;
			itemDef3.maxCondition = 300f;
			itemDef3.light = 1f;
			itemDef3.incendiary = true;
			itemDef3.tint = Palette.Hex("E8A030");
			Melee("couteau_os", "Couteau en os", 18f, 0.45f, 1.8f, 80f, "machete", "Rapide. Dépèce mieux que les mains nues.", "E0D8C0");
			Melee("massue_os", "Massue en os", 30f, 0.9f, 2.3f, 90f, "baseball_bat", "Lourde et brutale.", "D8CCB0");
			Melee("lance_pierre", "Lance en pierre", 38f, 0.9f, 3.1f, 90f, null, "Pointe de pierre : plus de dégâts que la lance en bois.", "8C8A84");
			Melee("couteau", "Couteau de combat", 26f, 0.38f, 1.9f, 160f, "machete", "Rapide et précis ; dépèce parfaitement.", "5A5C5E");
			Melee("epee", "Épée de récupération", 46f, 0.85f, 2.6f, 220f, "machete", "Tôle aiguisée sur un manche : tranche les membres.", "8A9094");
			ItemDef itemDef4 = Add("revolver", "Revolver", ItemKind.Gun, 1, "Six coups, fiable. Utilise les balles de pistolet.");
			itemDef4.damage = 45f;
			itemDef4.cooldown = 0.35f;
			itemDef4.ammo = "balles";
			itemDef4.mag = 6;
			itemDef4.noise = 60f;
			itemDef4.maxCondition = 140f;
			itemDef4.reload = 2.4f;
			itemDef4.spread = 0.006f;
			itemDef4.recoil = 3f;
			itemDef4.tint = Palette.Hex("4A4C4E");
			ItemDef itemDef5 = Add("fusil_artisanal", "Fusil artisanal", ItemKind.Gun, 1, "Un tuyau, une gâchette : un coup de chevrotine, puis il faut recharger.");
			itemDef5.damage = 14f;
			itemDef5.pellets = 8;
			itemDef5.cooldown = 0.6f;
			itemDef5.ammo = "cartouches_artisanales";
			itemDef5.altAmmo = new string[1] { "cartouches" };
			itemDef5.mag = 1;
			itemDef5.noise = 80f;
			itemDef5.maxCondition = 70f;
			itemDef5.reload = 2.2f;
			itemDef5.spread = 0.065f;
			itemDef5.recoil = 6f;
			itemDef5.tint = Palette.Hex("6E6A60");
			ItemDef itemDef6 = Add("pm", "Pistolet-mitrailleur", ItemKind.Gun, 1, "Tir automatique rapide, chargeur de 24. Utilise les balles de pistolet.");
			itemDef6.damage = 26f;
			itemDef6.cooldown = 0.09f;
			itemDef6.auto = true;
			itemDef6.ammo = "balles";
			itemDef6.mag = 24;
			itemDef6.noise = 90f;
			itemDef6.maxCondition = 180f;
			itemDef6.reload = 2.3f;
			itemDef6.spread = 0.018f;
			itemDef6.recoil = 1.1f;
			itemDef6.tint = Palette.Hex("2E3032");
			Get("arc").altAmmo = new string[2] { "fleche_os", "fleche_feu" };
			Get("fusil_pompe").altAmmo = new string[1] { "cartouches_artisanales" };
			ItemDef itemDef7 = Add("fusil_a_pompe", "Fusil à pompe", ItemKind.Gun, 1, "Six cartouches de chevrotine, réarmement à la pompe entre chaque coup. L'arme des soldats pour le combat rapproché.");
			itemDef7.damage = 15f;
			itemDef7.pellets = 8;
			itemDef7.cooldown = 0.85f;
			itemDef7.ammo = "cartouches";
			itemDef7.altAmmo = new string[1] { "cartouches_artisanales" };
			itemDef7.mag = 6;
			itemDef7.noise = 85f;
			itemDef7.maxCondition = 160f;
			itemDef7.reload = 3.4f;
			itemDef7.spread = 0.045f;
			itemDef7.recoil = 5.5f;
			itemDef7.tint = Palette.Hex("4A3A2A");
			Add("fleche_os", "Flèche en os", ItemKind.Ammo, 24, "Pointe en os : plus de dégâts qu'une flèche simple.").tint = Palette.Hex("E0D8C0");
			ItemDef itemDef8 = Add("fleche_feu", "Flèche incendiaire", ItemKind.Ammo, 24, "Enflamme l'infecté touché : il brûle et panique.");
			itemDef8.incendiary = true;
			itemDef8.tint = Palette.Hex("E86A20");
			Add("cartouches_artisanales", "Cartouches artisanales", ItemKind.Ammo, 32, "Poudre et graviers : moins précises, faciles à fabriquer.").tint = Palette.Hex("8A6A48");
			ItemDef itemDef9 = Add("molotov", "Cocktail Molotov", ItemKind.Throwable, 5, "Clic gauche pour lancer : une flaque de feu qui embrase les infectés.");
			itemDef9.fireRadius = 3.2f;
			itemDef9.damage = 30f;
			itemDef9.noise = 25f;
			itemDef9.tint = Palette.Hex("C86A20");
			ItemDef itemDef10 = Add("grenade", "Grenade artisanale", ItemKind.Throwable, 5, "Clic gauche pour lancer : explose au bout de trois secondes. Très bruyante.");
			itemDef10.blastRadius = 5f;
			itemDef10.damage = 140f;
			itemDef10.noise = 140f;
			itemDef10.tint = Palette.Hex("4E5A44");
			Res("explosifs", "Explosifs", 100, "Mélange instable pour charges de démolition.", "8A3A2A");
			ItemDef itemDef11 = Add("charge_artisanale", "Charge artisanale", ItemKind.Throwable, 10, "Clic gauche : se colle au mur et explose après 5 s. Ouvre portes et murs (la mèche rate parfois).");
			itemDef11.blastRadius = 3.5f;
			itemDef11.damage = 120f;
			itemDef11.noise = 150f;
			itemDef11.tint = Palette.Hex("8A7448");
			ItemDef itemDef12 = Add("charge_demolition", "Charge de démolition", ItemKind.Throwable, 10, "Clic gauche : se colle et explose après 8 s. Perce la pierre et le métal.");
			itemDef12.blastRadius = 4f;
			itemDef12.damage = 250f;
			itemDef12.noise = 200f;
			itemDef12.tint = Palette.Hex("6A6A5A");
			Res("cadenas", "Cadenas", 5, "Tiens-le et appuie sur E devant une porte ou un coffre : seuls toi et les autorisés de l'armoire à outils pourront ouvrir.", "8C8A84");
			Wear("bandana", "Bandana", 0, 0f, 0.05f, 0f, 0.15f, 80f, "Filtre un peu l'air du marais.", "8A3A2A");
			Wear("bonnet", "Bonnet de laine", 0, 0.02f, 0f, 0.25f, 0f, 80f, "Garde la tête au chaud.", "4E5A44");
			Wear("casque_os", "Casque en os", 0, 0.15f, 0.12f, 0.05f, 0f, 120f, "Crâne et fragments d'os : protège des coups.", "E0D8C0");
			Wear("casque_chantier", "Casque de chantier", 0, 0.18f, 0.1f, 0f, 0f, 150f, "Trouvé sur les chantiers. Solide.", "E8B923");
			Wear("masque_gaz", "Masque à gaz", 0, 0.05f, 0.15f, 0f, 0.85f, 200f, "Respire dans le brouillard toxique du marais.", "3A3A36");
			Wear("masque_metal", "Masque en métal", 0, 0.35f, 0.4f, 0f, 0.1f, 300f, "Lourd mais presque impossible à mordre.", "8A9094");
			Wear("chemise_toile", "Chemise en toile", 1, 0.05f, 0.05f, 0.15f, 0f, 80f, "Un peu de protection et de chaleur.", "A89A80");
			Wear("poncho_peau", "Poncho en peau", 1, 0.1f, 0.1f, 0.45f, 0f, 120f, "Chaud : indispensable dans la neige.", "8A6A50");
			Wear("plastron_bois", "Plastron en bois", 1, 0.25f, 0.2f, 0.05f, 0f, 160f, "Planches liées à la corde : arrête bien des morsures.", "8A6A48");
			Wear("veste_panneau", "Veste en panneaux", 1, 0.35f, 0.3f, 0.05f, 0f, 220f, "Panneaux routiers cousus : solide.", "C8B040");
			Wear("plastron_metal", "Plastron en métal", 1, 0.5f, 0.45f, 0f, 0f, 350f, "La meilleure protection du torse.", "8A9094");
			Wear("doudoune", "Veste chaude", 1, 0.08f, 0.1f, 0.7f, 0f, 160f, "Trouvée dans les maisons. Très chaude.", "5A6E8A");
			Wear("combinaison", "Combinaison NRBC", 1, 0.1f, 0.35f, 0.2f, 1f, 250f, "Étanche : immunise contre le brouillard toxique.", "C8B040");
			Wear("pantalon_toile", "Pantalon en toile", 2, 0.05f, 0.05f, 0.15f, 0f, 80f, "Simple et léger.", "A89A80");
			Wear("pantalon_peau", "Pantalon en peau", 2, 0.1f, 0.1f, 0.4f, 0f, 120f, "Chaud et résistant.", "8A6A50");
			Wear("jambieres_bois", "Jambières en bois", 2, 0.2f, 0.2f, 0.05f, 0f, 150f, "Protègent les mollets des morsures.", "8A6A48");
			Wear("kilt_panneau", "Jupe en panneaux", 2, 0.3f, 0.25f, 0f, 0f, 200f, "Panneaux routiers en jupe d'armure.", "C8B040");
			Wear("bottes_peau", "Bottes en peau", 3, 0.05f, 0.1f, 0.3f, 0f, 100f, "Pieds au chaud et au sec.", "8A6A50");
			Wear("bottes", "Bottes de combat", 3, 0.1f, 0.15f, 0.25f, 0f, 200f, "Militaires, très solides.", "3A3226");
			Wear("gants_toile", "Gants en toile", 4, 0.02f, 0.1f, 0.15f, 0f, 80f, "Les mains ne gèlent plus.", "A89A80");
			Wear("gants_cuir", "Gants en cuir", 4, 0.05f, 0.2f, 0.2f, 0f, 150f, "Protègent des griffures.", "6A4A30");
			ItemDef itemDef13 = Add("seringue", "Seringue de soin", ItemKind.Medical, 5, "Soin rapide et efficace.");
			itemDef13.heal = 45f;
			itemDef13.infection = -5f;
			itemDef13.tint = Palette.Hex("B8D0D8");
			ItemDef itemDef14 = Add("antibiotiques", "Antibiotiques", ItemKind.Medical, 5, "Freinent l'infection et soignent un peu.");
			itemDef14.infection = -15f;
			itemDef14.heal = 10f;
			itemDef14.tint = Palette.Hex("E0E4E8");
			Food("baies", "Baies sauvages", 20, 6f, 5f, 1f, 0f, "Cueillies en forêt. Un petit en-cas.", "8A2A4A");
			Food("champignon", "Champignon", 20, 10f, 0f, 0f, 0f, "Cueilli en forêt. Mieux vaut le cuire.", "C8B090");
			Food("champignon_cuit", "Champignon grillé", 20, 18f, 0f, 2f, 0f, "Grillé au feu de camp.", "8A6A48");
			Food("amanite", "Amanite", 20, 3f, -12f, -22f, 0f, "Champignon vénéneux aux couleurs vives. Le manger rend très malade.", "D07A20");
			Food("eau_sale", "Eau sale", 10, 0f, 25f, 0f, 4f, "Puisée dans un lac ou une rivière. À faire bouillir sur le feu.", "6E7A5A");
			Food("conserve_thon", "Conserve de thon", 10, 30f, 5f, 2f, 0f, "Protéines en boîte.", "5A6E8A");
			Food("barre_cereales", "Barre de céréales", 10, 18f, 0f, 0f, 0f, "Légère et nourrissante.", "C8A050");
			Food("chocolat", "Tablette de chocolat", 10, 14f, 0f, 3f, 0f, "Un réconfort : fait baisser le stress.", "5A3A2A");
			Deploy("grand_coffre", "Grand coffre", "Stocke 36 objets.", "6E5038");
			Deploy("cache", "Cache", "Petit coffre de 6 objets, discret.", "6E6A60");
			Deploy("sac_couchage", "Sac de couchage", "Point de réapparition bon marché.", "5E6E5A");
			Deploy("lanterne", "Lanterne", "Éclaire autour d'elle (brûle du carburant).", "E8B923");
			Deploy("barricade_piques", "Barricade à piques", "Bloque le passage et blesse les infectés qui la touchent.", "8A6A48");
			Deploy("sacs_sable", "Sacs de sable", "Muret solide contre les hordes.", "A89A70");
			Deploy("piege", "Piège à mâchoires", "Immobilise et blesse le premier infecté ou animal qui marche dessus.", "6E6A60");
			Deploy("collecteur_eau", "Collecteur d'eau", "Récupère l'eau de pluie : bouteilles d'eau potable.", "5E6E5A");
			Deploy("etabli_2", "Atelier", "Établi de niveau 2 : armes et armures avancées.", "6E6A60");
			Deploy("etabli_3", "Atelier avancé", "Établi de niveau 3 : le meilleur équipement.", "4A4C4E");
			Deploy("etabli_reparation", "Établi de réparation", "Répare l'objet tenu en échange de matériaux.", "8A5A2A");
			Deploy("armoire_outils", "Armoire à outils", "Protège ta base (30 m) : seuls les autorisés y construisent et ouvrent les cadenas. E pour s'autoriser.", "7A6A4A");
		}

		private static void Rust()
		{
			Res("serrure_code", "Serrure à code", 5, "Se pose sur une porte ou un coffre : choisis un code à 4 chiffres ; qui le connaît peut entrer.", "6A7078");
			Deploy("table_recherche", "Table de recherche", "Étudie un objet tenu en main contre de la ferraille : son plan est appris (recettes d'atelier).", "4A6A8A");
		}
	}
}
