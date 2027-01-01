class_name ArmesJoueur
extends RefCounted
## Fiches des objets tenus. Positions en mètres dans le repère de l'arme (canon vers -Z).

static func fiches() -> Array[Dictionary]:
	return [
		{
			"nom": "fusil_assaut", "titre": "Fusil d'assaut", "auto": true, "cadence": 0.1, "degats": 34.0, "plombs": 1, "portee": 400.0,
			"dispersion": 1.5, "dispersion_vise": 0.10, "chauffe": 0.35, "chargeur": 30, "reserve": 90, "reserve_max": 240, "force": 7.0, "bruit": 75.0,
			"son": "Weapons/AK", "son_db": -3.0,
			"pieces": ["corps", "chargeur", "levier"], "prise_d": "fusil_d", "prise_g": "fusil_g",
			"repos": [Vector3(0.112, -0.188, -0.560), Vector3(0.6, 3.2, -4.0)], "course": [Vector3(-0.030, 0.030, 0.060), Vector3(-6, 32, 14)],
			"epaule_d": Vector3(0.20, -0.40, 0.24), "epaule_g": Vector3(-0.15, -0.41, -0.03),
			"mire_arriere": Vector3(-0.0071, 0.1300, -0.02), "mire_avant": Vector3(-0.0071, 0.1279, -0.405), "oeil": 0.31, "fov_vise": 46.0,
			"bouche": [Vector3(-0.0062, 0.0755, -0.455)], "ejection": Vector3(0.020, 0.090, 0.02), "poignee": Vector3(-0.005, 0.0, 0.19),
			"lampe": Transform3D(Basis.IDENTITY, Vector3(0.0235, 0.070, -0.235)), "lampe_fixe": Vector3(-0.024, 0.0, 0.0),
			"recul": Vector3(0.0, 0.006, 0.034), "recul_rot": Vector3(1.5, 0.45, 1.1), "recul_cam": Vector2(0.62, 0.26), "flash": 0.30, "recharge": 2.5, "recharge_vide": 3.25,
		},
		{
			"nom": "pistolet", "titre": "Pistolet", "auto": false, "cadence": 0.15, "degats": 30.0, "plombs": 1, "portee": 160.0,
			"dispersion": 1.2, "dispersion_vise": 0.16, "chauffe": 0.5, "chargeur": 8, "reserve": 40, "reserve_max": 96, "force": 4.5, "bruit": 60.0,
			"son": "Weapons/Pistol", "son_db": -4.0,
			"pieces": ["corps", "culasse"], "prise_d": "pistolet_d", "prise_g": "pistolet_g",
			"repos": [Vector3(0.085, -0.140, -0.500), Vector3(1.2, 4.0, -3.0)], "course": [Vector3(-0.01, -0.02, 0.09), Vector3(24, 14, 6)],
			"epaule_d": Vector3(0.21, -0.34, 0.10), "epaule_g": Vector3(-0.17, -0.34, 0.03),
			"mire_arriere": Vector3(-0.0003, 0.0641, 0.07), "mire_avant": Vector3(-0.0003, 0.0643, -0.10), "oeil": 0.40, "fov_vise": 52.0,
			"bouche": [Vector3(-0.0005, 0.0465, -0.116)], "ejection": Vector3(0.010, 0.056, 0.005), "poignee": Vector3(0.0, -0.02, 0.07),
			"lampe": Transform3D(Basis.IDENTITY.scaled(Vector3.ONE * 0.72), Vector3(0.0, 0.0155, -0.074)), "lampe_fixe": Vector3(0.0, 0.016, 0.0),
			"recul": Vector3(0.0, 0.010, 0.030), "recul_rot": Vector3(5.2, 0.9, 1.4), "recul_cam": Vector2(1.15, 0.35), "flash": 0.21, "recharge": 1.95, "recharge_vide": 2.45,
		},
		{
			"nom": "fusil_pompe", "titre": "Fusil de chasse", "auto": false, "cadence": 0.32, "degats": 15.0, "plombs": 9, "portee": 70.0,
			"dispersion": 3.1, "dispersion_vise": 2.0, "chauffe": 0.8, "chargeur": 2, "reserve": 20, "reserve_max": 48, "force": 3.2, "bruit": 90.0,
			"son": "Weapons/Shotgun", "son_db": -2.0,
			"pieces": ["corps", "canons"], "prise_d": "pompe_d", "prise_g": "pompe_g",
			"repos": [Vector3(0.112, -0.178, -0.580), Vector3(0.8, 3.0, -4.0)], "course": [Vector3(-0.030, 0.025, 0.060), Vector3(-6, 31, 14)],
			"epaule_d": Vector3(0.20, -0.40, 0.24), "epaule_g": Vector3(-0.15, -0.40, -0.05),
			"mire_arriere": Vector3(0.0, 0.1030, -0.045), "mire_avant": Vector3(0.0, 0.1062, -0.475), "oeil": 0.42, "fov_vise": 52.0,
			"bouche": [Vector3(0, 0.0585, -0.505), Vector3(0, 0.0845, -0.505)], "ejection": Vector3(0.0, 0.08, -0.03), "poignee": Vector3(0.0, 0.02, 0.18),
			"lampe": Transform3D(Basis.IDENTITY, Vector3(0.0, 0.0310, -0.375)), "lampe_fixe": Vector3(0.0, 0.020, 0.0),
			"recul": Vector3(0.0, 0.016, 0.075), "recul_rot": Vector3(5.5, 1.2, 2.5), "recul_cam": Vector2(3.0, 0.8), "flash": 0.42, "recharge": 2.85, "recharge_vide": 2.85,
		},
		{
			"nom": "lampe", "titre": "Lampe torche", "auto": false, "cadence": 0.5, "degats": 0.0, "plombs": 0, "portee": 0.0,
			"dispersion": 0.0, "dispersion_vise": 0.0, "chauffe": 0.0, "chargeur": 0, "reserve": 0, "reserve_max": 0, "force": 0.0, "bruit": 0.0, "son": "", "son_db": 0.0,
			"pieces": [], "prise_d": "torche_d", "prise_g": "ouverte_g",
			"repos": [Vector3(0.150, -0.150, -0.400), Vector3(3.0, 5.0, 0.0)], "course": [Vector3(0.0, 0.0, 0.03), Vector3(12, 14, -6)],
			"epaule_d": Vector3(0.24, -0.34, 0.12), "epaule_g": Vector3(-0.24, -0.45, 0.1),
			"mire_arriere": Vector3(0, 0, 0.08), "mire_avant": Vector3(0, 0, -0.08), "oeil": 0.4, "fov_vise": 56.0,
			"bouche": [Vector3(0, 0, -0.08)], "ejection": Vector3.ZERO, "poignee": Vector3(0, 0, 0.02),
			"lampe": Transform3D.IDENTITY, "lampe_fixe": Vector3.ZERO,
			"recul": Vector3.ZERO, "recul_rot": Vector3.ZERO, "recul_cam": Vector2.ZERO, "flash": 0.0, "recharge": 1.0, "recharge_vide": 1.0,
		},
	]
