# Blighted Horizon, version Godot 4.8 : contrat commun

But : un morceau d'île jouable (environ 400 x 400 m) qui impressionne tout de suite. Réaliste, sombre, fin de journée d'automne après la pluie : forêt de sapins, brume éclairée par un soleil bas, lac, sentier boueux, ferme ou maison en ruine, camion et épaves, camp militaire abandonné, infectés.
Cible : RTX 5060 portable 8 Go, 2560x1600 avec FSR, 60 images/s visées. Manette PS5 d'abord, clavier/souris ensuite. Textes en français.

## Dossiers et propriétaires (ne jamais écrire hors du sien)
- `monde/` : agent MONDE. Scène `monde/monde.tscn`, racine `Monde` (script `monde/monde.gd`).
- `joueur/` : agent JOUEUR. Scène `joueur/joueur.tscn`, racine `CharacterBody3D` dans le groupe `joueur`.
- `infectes/` : agent INFECTES. Scène `infectes/infecte.tscn` et `infectes/meute.gd` (apparition).
- `main.tscn`, `main.gd`, `project.godot`, `import/`, `sons/`, `CONTRAT.md` : intégrateur seul. Besoin d'un réglage : l'écrire dans le rapport.

## Interfaces
- Monde : `func hauteur(x: float, z: float) -> float` ; `func depart() -> Transform3D` ; `func lieux_infectes() -> Array[Vector3]` ; `const EAU := 0.0` (niveau du lac) ; sol, bâtiments et rochers en couche physique 1 ; signal `pret`. Tout est généré avec une graine fixe. Métadonnée `matiere` ("terre", "boue", "bois", "pierre", "metal", "eau") sur les corps statiques ; `func matiere(p: Vector3) -> String` pour le sol.
- Dégâts : tout ce qui se blesse possède `func toucher(degats: float, point: Vector3, direction: Vector3, os: String, force: float) -> void`. Le joueur aussi (os = "").
- Bruit : `get_tree().call_group("infectes", "entendre", position, rayon)`.
- Joueur : `var sante`, signal `mort`, `func secouer(force: float)`, nœud caméra `%Camera`.
- Infecté : groupe `infectes`, `@export var modele: String` (Rodeur, Femme, Hazmat, Ouvrier, Soldat, Ecorche), signal `tue`.
- Couches physiques : 1 monde, 2 joueur, 3 infectés (zones touchées), 4 corps morts, 5 objets.
- Le jeu doit supporter l'absence des autres parties (tests isolés).

## Règles
- GDScript typé, Jolt, Forward+. Pas de module compilé. Modèles dans `import/<nom>/<nom>.gltf` (déjà texturés, en mètres sauf mention ; taille réelle à vérifier). Aucune ressource extérieure sans licence CC0 ou CC BY créditée.
- Images : `/home/user/godot/photo.sh <options>` (rendu logiciel lent, une seule instance grâce à un verrou : attendre son tour, garder les essais courts et en 960x540). Une image prend quelques secondes, donc piloter les essais en temps de jeu fixe (`--fixed-fps 30`), jamais en secondes réelles. Regarder ses images avant de dire que c'est fini.
- Vérification du code sans image : `../godot --headless --path . ...`. L'import des fichiers : `flock /home/user/godot/rendu.lock ../godot --headless --path . --import`.

## Ajouts (mission, dossier `jeu/` : intégrateur)
- Objet utilisable : corps en couche 5 (ou 1) qui possède `func texte_action() -> String` et `func interagir(joueur: Node3D) -> void`. Le joueur vise à moins de 2,5 m, affiche le texte avec la touche (triangle / E) et appelle `interagir(self)`. Chercher la méthode sur le corps touché puis sur ses parents.
- Joueur : `func ajouter_munitions(arme: String, n: int) -> void` ("fusil_assaut", "pistolet", "fusil_pompe"), `func soigner(n: float) -> void`, `func message(texte: String, duree: float) -> void` (sous-titre bas), `func objectif(texte: String) -> void` (ligne discrète en haut à gauche), `var actif: bool` (false : ni entrées, ni interface, ni caméra courante, pour les cinématiques).
- Monde : `func lieu(nom: String) -> Transform3D` pour "maison" (sol intérieur du rez-de-chaussée), "maison_etage", "camp" (à côté du feu), "radio" (table ou caisse libre du camp, dessus), "route" (près de l'épave du pickup), "ponton" (bout du ponton), "colline" (point haut dégagé). Y posé exactement sur la surface, -Z vers le dégagement.
- Meute : `func vague(centre: Vector3, nombre: int) -> void` (fait apparaître un groupe hors de vue à 45-70 m, qui sait déjà où aller).
