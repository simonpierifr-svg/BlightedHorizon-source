class_name ScenesHistoire
extends RefCounted
## Les films du jeu, en données pour cinematique.gd.

const OUVERTURE := "res://sons/histoire/theme_ouverture.ogg"
const FIN := "res://sons/histoire/theme_fin.ogg"
const MUSIQUES: Dictionary = {"intro": OUVERTURE, "bande": OUVERTURE, "fin": FIN}

const FILMS: Dictionary = {
	"intro": [
		{"de": ["ponton", -33.0, 1.6, 8.0], "a": ["ponton", -16.0, 3.6, 10.0], "vise": ["ponton", 0.0, 2.4, 0.0], "vise_a": ["ponton", 30.0, 6.0, 14.0], "focale": [44.0, 40.0], "duree": 7.0, "textes": [[1.2, 6.2, "Île de Vauclair. Jour 41."]]},
		{"de": ["route", 6.9, 1.1, 8.3], "a": ["route", 4.4, 1.5, 10.8], "vise": ["route", -0.6, 0.9, 2.8], "vise_a": ["route", -0.6, 1.1, 2.8], "focale": [42.0, 38.0], "duree": 6.5, "textes": [[0.8, 5.9, "La Garde a coulé les bateaux. Personne ne devait repartir."]]},
		{"de": ["sol", 28.5, 1.5, 75.4], "a": ["sol", 34.5, 2.2, 79.9], "vise": ["sol", 48.0, 1.6, 90.0], "focale": [42.0, 38.0], "duree": 7.5, "sons": [[0.3, "souffle", -24.0]], "textes": [[0.8, 6.9, "« Ici Élise Varenne, camp 4. Il y a du feu et de la place. Suivez le sentier. »"]]},
		{"de": ["sol", 112.0, 2.6, -37.0], "a": ["sol", 105.0, 1.9, -39.6], "vise": ["sol", 84.0, 2.2, -45.0], "focale": [46.0, 50.0], "duree": 6.5, "textes": [[0.7, 5.9, "Tous les soirs, la même voix. Depuis trois jours, plus rien."]]}],
	"maison": [
		{"de": ["maison", -14.0, 1.8, 17.0], "a": ["maison", -8.5, 2.4, 14.0], "vise": ["maison", 1.0, 2.6, 0.0], "vise_a": ["maison", 1.0, 3.2, -1.0], "focale": [40.0, 36.0], "duree": 6.0, "textes": [[0.9, 5.4, "La maison des Varenne. Le toit a tenu d'un côté."]]},
		{"de": ["maison", -1.0, 1.35, -0.4], "a": ["maison", -1.7, 0.95, 0.3], "vise": ["maison", -3.1, 0.25, 1.1], "focale": [44.0, 34.0], "duree": 5.5, "sol": 0.2, "flou": 5.0, "textes": [[0.8, 4.9, "Une lanterne allumée. Élise n'oublie jamais une lanterne."]]}],
	"camp": [
		{"de": ["sol", 31.5, 1.7, 77.0], "a": ["sol", 37.5, 1.9, 77.6], "vise": ["sol", 46.5, 1.2, 85.0], "focale": [44.0, 38.0], "duree": 6.0, "textes": [[0.9, 5.4, "Le camp 4. Du feu, et de la place."]]},
		{"de": ["sol", 49.6, 0.9, 88.6], "a": ["sol", 48.9, 1.05, 88.0], "vise": ["sol", 46.5, 0.6, 85.0], "vise_a": ["sol", 45.0, 0.8, 84.0], "focale": [40.0, 36.0], "duree": 5.0, "textes": [[0.5, 4.4, "Les chaises sont encore autour. Aucune n'est tombée."]]},
		{"de": ["radio", 1.5, 0.62, -0.9], "a": ["radio", 1.05, 0.42, -0.5], "vise": ["radio", 0.0, 0.14, 0.0], "focale": [38.0, 32.0], "duree": 5.0, "flou": 3.0, "lampe": 0.5, "textes": [[0.5, 4.4, "C'est d'ici qu'elle parlait."]]}],
	"convoi": [
		{"de": ["sol", 125.5, 1.3, 56.5], "a": ["sol", 128.0, 1.5, 51.0], "vise": ["sol", 133.5, 1.0, 38.0], "focale": [40.0, 36.0], "duree": 6.0, "lampe": 0.6, "textes": [[0.9, 5.4, "Le convoi a fait huit cents mètres."]]},
		{"de": ["route", -7.4, 0.9, 9.4], "a": ["route", -5.6, 1.1, 9.6], "vise": ["route", -2.4, 0.9, 2.6], "vise_a": ["route", -1.6, 1.0, 2.2], "focale": [44.0, 38.0], "duree": 5.5, "lampe": 0.8, "sons": [[2.6, "res://sons/infected/Moan_02.ogg", -12.0]], "textes": [[0.5, 4.9, "Ils partaient sans le camp. La route a décidé autrement."]]}],
	"falaise": [
		{"de": ["sol", -31.0, 1.5, -66.5], "a": ["sol", -33.5, 1.9, -69.5], "vise": ["sol", -56.0, 7.0, -92.0], "vise_a": ["sol", -75.0, 8.0, -95.0], "focale": [44.0, 38.0], "duree": 6.5, "sons": [[1.2, "res://sons/Animals/WolfHowl_01.ogg", -12.0]], "textes": [[1.0, 5.9, "La falaise. Personne ne monte ici la nuit."]]},
		{"de": ["colline", 17.0, 1.2, 9.0], "a": ["colline", 13.0, 1.6, 7.0], "vise": ["colline", 0.0, 2.2, 0.0], "focale": [38.0, 32.0], "duree": 6.0, "textes": [[0.7, 5.3, "Sauf quelqu'un."]]}],
	"bande": [
		{"de": ["colline", 1.9, 1.15, 0.9], "a": ["colline", 1.3, 0.95, 0.35], "vise": ["colline", 0.0, 0.62, -1.0], "focale": [36.0, 30.0], "duree": 8.0, "flou": 3.5, "lampe": 0.25, "sons": [[0.2, "souffle", -20.0]],
			"textes": [[0.8, 3.6, "« Sacha. Si tu écoutes ça, tu n'as pas attendu. »"], [3.9, 7.6, "« La voix du soir, ce n'était pas moi. J'ai lu leur texte une seule fois, et tu as réparé leur ligne une seule fois. »"]]},
		{"de": ["sol", 30.5, 5.2, 73.5], "a": ["sol", 34.0, 4.0, 76.0], "vise": ["sol", 47.5, 1.2, 85.5], "focale": [42.0, 36.0], "duree": 9.5, "heure": 20.9, "pluie": 0.0,
			"acteurs": [{"modele": "Rodeur", "de": ["sol", 43.5, 0.0, 82.5], "vers": ["sol", 53.0, 0.0, 85.5]}, {"modele": "Ouvrier", "de": ["sol", 45.5, 0.0, 81.0], "vers": ["sol", 52.5, 0.0, 84.5]}, {"modele": "Femme", "de": ["sol", 49.5, 0.0, 83.5], "face": ["sol", 55.5, 0.0, 87.5]}, {"modele": "Soldat", "de": ["sol", 50.5, 0.0, 86.0], "face": ["sol", 55.5, 0.0, 87.5]},
				{"modele": "Hazmat", "de": ["sol", 40.0, 0.0, 78.0], "vers": ["sol", 48.0, 0.0, 83.0]}, {"modele": "Rodeur", "de": ["sol", 48.0, 0.0, 88.3], "face": ["sol", 55.5, 0.0, 87.5]}, {"modele": "Ouvrier", "de": ["sol", 51.5, 0.0, 82.0], "face": ["sol", 55.5, 0.0, 87.5]}, {"modele": "Ecorche", "de": ["sol", 37.5, 0.0, 77.5], "vers": ["sol", 47.0, 0.0, 82.5]}],
			"sons": [[0.5, "res://sons/infected/MoanC_02.ogg", -12.0], [4.0, "res://sons/infected/MoanB_02.ogg", -12.0]],
			"textes": [[0.6, 4.6, "« On ne savait pas, ni toi ni moi. Ma voix faisait venir les gens. »"], [4.9, 9.0, "« Le bruit faisait venir les autres. Le camp 4, c'était l'appât. Deux cent douze personnes. »"]]},
		{"de": ["sol", 127.6, 1.5, 15.0], "a": ["sol", 128.4, 1.6, 17.5], "vise": ["sol", 131.5, 1.0, 30.0], "focale": [40.0, 36.0], "duree": 6.5, "heure": 20.7, "lampe": 0.4, "acteurs": [{"modele": "Soldat", "de": ["sol", 128.3, 0.0, 24.0], "vers": ["sol", 124.0, 0.0, 12.0]}, {"modele": "Soldat", "de": ["sol", 133.6, 0.0, 30.5], "vers": ["sol", 126.0, 0.0, 14.0]}],
			"textes": [[0.5, 5.9, "« Pendant ce temps, la Garde embarquait au nord. J'ai pris le fusible. C'est tout ce que je pouvais faire. »"]]},
		{"de": ["colline", 2.1, 1.5, 0.2], "a": ["colline", 1.5, 1.65, 1.2], "vise": ["colline", 0.3, 1.1, 8.0], "vise_a": ["colline", -0.5, 1.0, 14.0], "focale": [44.0, 38.0], "duree": 9.5, "heure": 20.5, "acteurs": [{"modele": "Femme", "de": ["sol", -92.2, 0.0, -85.5], "vers": ["sol", -94.0, 0.0, -62.0]}],
			"textes": [[0.6, 3.6, "« L'appât marche encore. Utilise-le une fois. »"], [3.9, 6.6, "« Canal 3, le Vigilant. Il viendra si la côte est vide. »"], [6.9, 9.0, "« Avec ta voix, Sacha. Pas la mienne. Et ne me cherche pas. Je t'ai déjà trouvé la sortie. »"]]}],
	"appel": [
		{"de": ["radio", 1.35, 0.5, -0.75], "a": ["radio", 0.95, 0.36, -0.45], "vise": ["radio", 0.0, 0.16, 0.0], "focale": [36.0, 30.0], "duree": 7.0, "flou": 3.0, "lampe": 0.35, "evts": [[1.2, "radio"]], "sons": [[1.1, "res://sons/ui/Torch.ogg", -4.0]],
			"textes": [[1.6, 6.5, "« Ici Sacha Varenne. J'ai réparé la ligne qui vous a appelés. N'allez pas au camp 4. N'écoutez plus l'ancienne voix. »"]]},
		{"de": ["sol", 52.5, 4.6, 74.0], "a": ["sol", 49.0, 8.0, 71.0], "vise": ["sol", 46.5, 1.5, 85.0], "vise_a": ["sol", 44.0, 2.0, 84.0], "focale": [42.0, 46.0], "duree": 6.0, "textes": [[0.5, 5.5, "« Vigilant, ici Vauclair, canal 3. Venez au ponton. Je m'occupe du bruit. »"]]},
		{"de": ["sol", 15.0, 1.1, 70.5], "a": ["sol", 17.5, 1.3, 72.5], "vise": ["sol", 8.5, 1.3, 62.0], "focale": [40.0, 34.0], "duree": 5.0, "lampe": 1.2, "acteurs": [{"modele": "Ouvrier", "de": ["sol", 7.0, 0.0, 61.0], "vers": ["sol", 27.0, 0.0, 80.0], "presse": true}, {"modele": "Rodeur", "de": ["sol", 9.3, 0.0, 60.5], "vers": ["sol", 27.0, 0.0, 81.0], "presse": true}, {"modele": "Hazmat", "de": ["sol", 5.0, 0.0, 57.5], "vers": ["sol", 26.0, 0.0, 79.0], "presse": true}],
			"sons": [[0.4, "res://sons/infected/Ghoul_04.ogg", -10.0], [2.2, "res://sons/infected/Growl_07.ogg", -12.0]], "textes": [[0.5, 4.5, "Ils écoutent aussi."]]}],
	"fusee": [
		{"de": ["ponton", 21.0, 2.6, 12.0], "a": ["ponton", 17.0, 3.4, 9.0], "vise": ["ponton", -2.0, 2.5, 0.0], "vise_a": ["ponton", -2.0, 5.0, 0.0], "focale": [42.0, 38.0], "duree": 6.0, "evts": [[0.1, "fusee"]], "textes": [[0.8, 5.3, "Une fusée rouge. Le Vigilant est là."]]}],
	"fin": [
		{"de": ["ponton", 8.5, 2.3, 2.5], "a": ["ponton", 5.5, 2.0, 1.2], "vise": ["ponton", -24.0, 2.6, 3.5], "focale": [46.0, 40.0], "duree": 7.5, "evts": [[0.0, "bateau"]], "textes": [[0.9, 6.8, "Le Vigilant n'a pas coupé son moteur. Sacha n'a pas couru plus loin."]]},
		{"de": ["ponton", -9.0, 1.5, 4.5], "a": ["ponton", -15.0, 1.8, 6.5], "vise": ["ponton", 12.0, 1.4, -2.0], "focale": [34.0, 30.0], "duree": 9.5, "evts": [[0.0, "elise"]], "lampe": 0.0, "textes": [[1.0, 4.6, "Élise était sur la rive."], [5.0, 9.0, "Elle n'a pas avancé. Elle a levé la tête vers la voix de la radio, et elle a laissé partir la barque."]]},
		{"de": ["ponton", -44.0, 7.0, 16.0], "a": ["ponton", -62.0, 15.0, 22.0], "vise": ["ponton", 20.0, 7.0, 0.0], "vise_a": ["ponton", 40.0, 10.0, 0.0], "focale": [46.0, 50.0], "duree": 9.0, "sons": [[0.3, "souffle", -26.0]], "textes": [[0.9, 4.3, "Jour 43. Canal 3. « Ici Sacha Varenne. Qui m'entend ? »"], [4.7, 8.5, "Onze réponses. Le quai nord n'a pas répondu."], [8.8, 13.0, "Tous les soirs, Sacha laisse aussi le canal 6 allumé. Il n'y a qu'un souffle. Mais c'est le leur."]]}],
}
