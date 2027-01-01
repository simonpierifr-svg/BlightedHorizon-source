extends Resource
## Données partagées par les six infectés : squelette en mètres, peau, animations, vitesse d'appui des pieds.
@export var noms: PackedStringArray
@export var parents: PackedInt32Array
@export var repos: Array[Transform3D]      ## pose locale de repos
@export var globales: Array[Transform3D]   ## pose de repos dans le modèle
@export var peau: Skin
@export var animations: AnimationLibrary
@export var vitesses: Dictionary = {}      ## nom -> vitesse d'avance (m/s) par image du cycle, pour des pieds qui ne glissent pas
@export var moyennes: Dictionary = {}      ## nom -> vitesse moyenne (m/s)
