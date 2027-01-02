class_name Recit
extends RefCounted
## Le scénario, en données : chapitres, étapes, textes à lire, remarques, butin. Voir HISTOIRE.md.

const CHAPITRES: Array = ["Prologue", "La maison", "Le camp 4", "Le convoi", "La colline", "Ta voix", "Canal 3"]

## type : aller (rejoindre le point à moins de r mètres), objet (prendre ou lire), combat (se dégager), radio (utiliser le poste), tenir (l'appel), fin.
## lieu + dec (écart dans le repère du lieu) ou pos [x, z]. heure : [heure, durée du passage, pluie].
## dit : paroles à l'entrée. cine : film joué quand l'étape est finie. lire : texte affiché par l'objet.
const ETAPES: Array = [
	{"id": "depart", "ch": 0, "type": "aller", "lieu": "maison", "dec": [0.0, -5.2], "r": 7.0, "objectif": "Suivre le sentier jusqu'à la maison des Varenne", "heure": [19.25, 120.0, 0.0],
		"dit": [["Trois soirs sans la voix d'Élise. Elle m'avait dit d'attendre. J'ai trop attendu.", 5.5], ["La maison d'abord. Si elle est passée, elle aura laissé un mot.", 5.0]],
		"rappel": "La maison est au bout du sentier, vers l'ouest, derrière les sapins.", "cine": "maison"},
	{"id": "mot", "ch": 1, "type": "objet", "objet": "papier", "lieu": "maison", "dec": [0.0, 0.0], "objectif": "Entrer et lire le mot d'Élise", "heure": [19.5, 90.0, 0.0],
		"dit": [["La lanterne brûle encore. Quelqu'un est passé.", 4.5]], "action": "Lire le mot d'Élise", "lire": "mot_elise",
		"rappel": "Le mot est par terre, au rez-de-chaussée, en face de la porte."},
	{"id": "recepteur", "ch": 1, "type": "objet", "objet": "recepteur", "lieu": "maison_etage", "dec": [0.0, 0.0], "objectif": "Monter à l'étage prendre le récepteur d'Élise", "heure": [19.7, 90.0, 0.0],
		"action": "Prendre le récepteur", "dit_fin": [["Canal 6. Notre canal, quand on était enfants. Il y a quelque chose, sous le souffle.", 5.5]],
		"rappel": "L'escalier est contre le mur du fond, à droite en entrant."},
	{"id": "attaque", "ch": 1, "type": "combat", "nombre": 3, "lieu": "maison", "dec": [0.0, 0.0], "duree": 75.0, "fuite": 42.0, "objectif": "Repousser les infectés, ou quitter la maison", "heure": [19.8, 60.0, 0.0],
		"dit": [["Ils ont entendu le souffle. Ils arrivent.", 4.0]], "rappel": "Tirez par les fenêtres, ou partez par la porte vers le sentier."},
	{"id": "sentier", "ch": 2, "type": "aller", "lieu": "camp", "dec": [0.0, 0.0], "r": 15.0, "objectif": "Suivre le sentier jusqu'au camp 4", "heure": [20.1, 200.0, 0.0],
		"dit": [["« Suivez le sentier, passez le ponton, montez vers le feu. » Je connais son texte par cœur.", 6.5]],
		"rappel": "Le sentier descend vers le lac, passe le ponton, puis remonte vers le camp.", "cine": "camp"},
	{"id": "radio", "ch": 2, "type": "radio", "objectif": "Examiner la radio du camp", "heure": [20.25, 60.0, 0.0], "action": "Examiner la radio",
		"dit": [["Personne. Le feu brûle encore.", 4.0]],
		"dit_fin": [["Elle n'est pas en panne. Plus de batterie, plus de fusible. Les vis sont rangées à côté.", 6.0], ["Quelqu'un l'a fait taire avec soin. Comme on ferme les yeux à un mort.", 5.0]],
		"rappel": "La radio est sur la table, près du feu."},
	{"id": "registre", "ch": 2, "type": "objet", "objet": "papier", "pos": [44.9, 90.6], "objectif": "Trouver le registre du camp, devant la tente", "heure": [20.35, 60.0, 0.0],
		"action": "Lire le registre", "lire": "registre", "dit_fin": [["Deux cent douze personnes. Où sont-elles ?", 4.5]], "rappel": "Le registre est par terre, à l'entrée de la grande tente."},
	{"id": "convoi", "ch": 3, "type": "aller", "lieu": "route", "dec": [0.0, 0.0], "r": 15.0, "objectif": "Rejoindre le convoi sur la route, à l'est", "heure": [20.6, 120.0, 0.0],
		"dit": [["Le convoi est parti par la route avec la batterie. Il n'a pas pu aller loin.", 5.5]],
		"rappel": "Le sentier part derrière le camion et rejoint la route. Une balise clignote près des épaves.", "cine": "convoi"},
	{"id": "batterie", "ch": 3, "type": "objet", "objet": "bh_batterie", "lieu": "route", "dec": [0.0, 0.0], "objectif": "Prendre la batterie près du pick-up", "heure": [20.7, 60.0, 0.0],
		"action": "Prendre la batterie", "dit_fin": [["Encore chargée. Elle tiendra une heure, pas plus.", 4.0]], "rappel": "La batterie est au sol, à côté du pick-up."},
	{"id": "ordre", "ch": 3, "type": "objet", "objet": "papier", "lieu": "route", "dec": [0.9, 1.3], "objectif": "Lire l'ordre de mission du convoi", "action": "Lire l'ordre", "lire": "ordre",
		"dit_fin": [["Une bande. Ce n'était pas elle, le soir. C'était une bande.", 5.0], ["Et la ligne 4… la ligne des haut-parleurs. C'est moi qui l'ai réparée. Jour 16.", 6.0]], "rappel": "La feuille est à deux pas de la batterie."},
	{"id": "degager", "ch": 3, "type": "combat", "nombre": 5, "lieu": "route", "dec": [0.0, 0.0], "duree": 90.0, "fuite": 45.0, "objectif": "Se dégager du convoi", "heure": [20.9, 90.0, 0.0],
		"dit": [["Ça bouge dans le fossé.", 3.0]], "rappel": "Éloignez-vous des épaves par le sentier, ou tirez dans les fûts rouges quand ils s'approchent."},
	{"id": "falaise", "ch": 4, "type": "aller", "pos": [-37.0, -73.0], "r": 12.0, "objectif": "Suivre la piste d'Élise vers la falaise", "heure": [21.7, 200.0, 0.0],
		"dit": [["Le registre disait : « Varenne, partie par la falaise, avec le fusible. »", 5.5], ["Après la maison, à la clairière, un sentier monte à droite.", 5.0]],
		"rappel": "À la clairière, prenez le sentier qui monte vers l'ouest, entre les rochers.", "cine": "falaise"},
	{"id": "colline", "ch": 4, "type": "aller", "lieu": "colline", "dec": [0.0, 0.0], "r": 8.0, "objectif": "Monter vers la lumière, au sommet de la colline", "heure": [21.9, 90.0, 0.0],
		"dit": [["Une lampe, là-haut. Élise ?", 4.0]], "rappel": "Le sentier tourne derrière la falaise. Gardez la lampe rouge en vue."},
	{"id": "bande", "ch": 4, "type": "objet", "objet": "magnetophone", "abri": true, "objectif": "Écouter la bande laissée par Élise", "action": "Écouter la bande", "rester": true,
		"dit": [["Son sac. Son manteau. Elle n'est plus là.", 4.5]], "rappel": "Le magnétophone est sur la caisse, à côté de la lanterne.", "cine": "bande"},
	{"id": "fusible", "ch": 4, "type": "objet", "objet": "bh_fusible", "abri": true, "dec": [0.32, 0.12], "objectif": "Prendre le fusible", "action": "Prendre le fusible", "heure": [22.0, 60.0, 0.0],
		"dit_fin": [["J'ai porté leur voix jusqu'ici. Je vais porter la mienne. Un appel. Un seul.", 6.0]], "rappel": "Le fusible est posé à côté du magnétophone."},
	{"id": "retour", "ch": 5, "type": "aller", "lieu": "camp", "dec": [0.0, 0.0], "r": 14.0, "objectif": "Ramener la batterie et le fusible au camp 4", "heure": [22.5, 200.0, 0.35],
		"dit": [["Le bruit videra la côte. Le bateau pourra accoster. Il suffit de rester en vie dessous.", 5.5]], "rappel": "Redescendez par le même sentier : la clairière, le ponton, puis le camp."},
	{"id": "preparer", "ch": 5, "type": "objet", "objet": "ammo_box", "pos": [52.0, 84.6], "objectif": "Prendre les munitions du camion avant l'appel", "action": "Prendre les munitions", "munitions": [["fusil_assaut", 90], ["fusil_pompe", 10]],
		"dit": [["Dès que ça parle, ils viennent tous. Il me faut de quoi tenir.", 5.0]], "rappel": "La caisse est contre le camion, à droite du feu."},
	{"id": "appel", "ch": 5, "type": "radio", "objectif": "Remettre la radio en marche et lancer l'appel", "action": "Lancer l'appel", "heure": [22.6, 40.0, 0.6],
		"dit": [["Batterie, fusible. Canal 3.", 4.0]], "rappel": "La radio est sur la table, près du feu. Les fûts rouges sont derrière les barrières.", "cine": "appel"},
	{"id": "tenir", "ch": 5, "type": "tenir", "objectif": "Tenir le camp pendant l'appel", "heure": [22.8, 60.0, 0.8], "rappel": "Restez près du feu. Le signal coupe si vous vous éloignez trop."},
	{"id": "ponton", "ch": 5, "type": "aller", "lieu": "ponton", "dec": [0.0, 0.0], "r": 3.5, "objectif": "Courir au ponton", "heure": [23.0, 30.0, 0.3],
		"dit": [["La côte est vide. C'est maintenant.", 3.5]], "rappel": "Courez vers la fumée rouge, au bout du ponton, sur le lac.", "cine": "fin"},
	{"id": "fin", "ch": 6, "type": "fin", "objectif": ""},
]

const DUREE_APPEL := 100.0
const RAYON_CAMP := 45.0
const VAGUES: Array = [[3.0, 5], [34.0, 6], [66.0, 8]]
const REPLIQUES: Array = [
	[9.0, "Vigilant : « …ici le Vigilant. Je vous reçois. Ne coupez pas. »"],
	[24.0, "Ferme du Ruisseau : « Ici la ferme du Ruisseau. On est quatre. On croyait que c'était encore la bande. »"],
	[40.0, "Sacha : « Restez chez vous. N'allumez rien. Attendez le canal 3. Je reviendrai vous chercher. »"],
	[53.0, "Vigilant : « Vauclair, ici Vigilant. Je vois la côte. Elle se vide. Continuez. »"],
	[69.0, "Morel : « Ici Morel, quai nord. Je rallume la sirène. Les suivants viendront vers moi. C'est mon tour de faire du bruit. »"],
	[85.0, "Vigilant : « Deux minutes. Je mets une fusée au ponton. Si elle est rouge, vous courez. »"]]

## Voix captées en chemin par le récepteur : [id, étape, secondes après son début, texte].
## Canal 6 : les messages qu'Élise a laissés sur un relais, et que Sacha n'a jamais reçus. Canal 3 : Morel, caporal de la Garde, laissé au quai nord.
const ONDES: Array = [
	["onde_15", "sentier", 14.0, "Élise, canal 6 : « Sacha, jour 15. Ils m'ont donné un lit et une couverture. Les gens arrivent. Ils sourient. Je crois que j'ai bien fait. »"],
	["onde_22", "convoi", 12.0, "Élise, canal 6 : « Jour 22. On compte les bols, le matin. Il y en a toujours en trop. Personne ne veut me dire pourquoi. Tu m'entends, Sacha ? »"],
	["onde_morel_1", "falaise", 13.0, "Morel, canal 3 : « Il y a quelqu'un sur la route ? Ne tirez pas. Je m'appelle Morel. C'est moi qui appuyais sur le bouton, tous les soirs. »"],
	["onde_31", "falaise", 36.0, "Élise, canal 6 : « Jour 31. Ils passent ma voix la nuit. Je dors à vingt mètres, et je m'entends appeler des gens. Sacha, ne viens pas. Surtout, ne viens pas. »"],
	["onde_38", "colline", 5.0, "Élise, canal 6 : « Jour 38. J'ai le fusible. C'est fini, je me suis tue. Je monte une antenne avec ton vieux fil. Tu te moquerais de mes nœuds. »"],
	["onde_morel_2", "retour", 16.0, "Morel, canal 3 : « Ils ont embarqué sans moi. Il restait une place, ils ont pris une caisse. Si vous rallumez cette radio, dites-leur la vérité. Dites mon nom, s'il le faut. »"],
	["onde_sacha", "retour", 34.0, "Sacha : « Morel. Ici Sacha Varenne. La voix de la bande, c'était Élise. Restez sur ce canal. J'aurai besoin de vous. »"],
]

## Textes longs, affichés sur une feuille : [titre, texte]
const LECTURES: Dictionary = {
	"mot_elise": ["Élise, jour 14", "Sacha,\n\nLa Garde est venue me chercher. Il leur faut quelqu'un qui parle bien à la radio. Ils m'ont donné un texte à lire, et un lit au camp 4.\n\nNe bouge pas de ton poste. Je viens te chercher dès que je peux.\n\nMon vieux récepteur est à l'étage. Si tu passes ici malgré tout, prends-le. Canal 6."],
	"registre": ["Camp 4, registre des entrées", "Jour 15 : 31 personnes. Jour 20 : 90. Jour 29 : 212.\nElles disent toutes la même chose : « On a suivi la voix. »\n\nJour 30 : les haut-parleurs restent allumés la nuit. Les infectés arrivent aussi. Nous demandons de couper. Refusé.\n\nJour 33 : la Garde part par la route. Nous n'irons pas avec eux.\n\nJour 38 : Varenne est revenue dans la nuit. Elle a pris le fusible et elle est partie par la falaise. Le convoi a la batterie."],
	"ordre": ["Ordre 7, à détruire après lecture", "Embarquement du personnel : quai nord, jour 33.\n\nMessage Varenne enregistré le jour 14. Diffusion en boucle, radio et haut-parleurs, jusqu'à la fin de l'embarquement.\n\nLe bruit doit tenir les infectés au sud.\n\nHaut-parleurs sur la ligne 4, remise en service jour 16 par S. Varenne. Cette personne n'a pas été informée de l'usage.\n\nOpérateur de la bande : caporal Morel.\n\nNe pas informer les civils du camp 4."],
	"jour12": ["Carnet, jour 12", "Ils ont coulé les bateaux un par un. « Pour contenir. » Seul le Vigilant était en mer. Il répond encore, la nuit, sur le canal 3."],
	"barriere": ["Papier sous une pierre", "La route est coupée des deux côtés. On a tiré sur les phares, puis les uns sur les autres. Ne prenez pas la route. Je pars à pied vers le quai nord. Caporal Morel."],
	"enfant": ["Dessin d'enfant", "Au dos, d'une écriture d'adulte : « La dame de la radio a dit qu'il y avait du feu et de la place. On part demain matin. »"],
	"camp": ["Feuille arrachée", "Il y a du feu et de la place. C'est vrai. C'est tout ce qui est vrai."],
	"colline": ["Élise, jour 39", "J'ai mal au bras, et chaud. Je redescends avant la nuit. Je ne veux pas que tu me trouves ici."],
}
## Feuilles à trouver, sans obligation : [id, clé du texte, lieu ou [x, z], écart]
const FEUILLES: Array = [["enfant", "maison_etage", [-0.3, -0.5]], ["barriere", "route", [-1.3, -1.2]], ["camp", "camp", [-0.7, 2.2]], ["jour12", "ponton", [-0.5, 1.2]], ["colline", "colline", [1.3, -1.7]]]

## Pensées au passage : [id, x, z, rayon, première étape, dernière étape, texte]
const REMARQUES: Array = [
	["clairiere", 18.0, -14.0, 11.0, "sentier", "sentier", "La clairière. À droite, le chemin de la falaise. Le camp est en bas, tout droit."],
	["ponton", -3.0, 38.0, 13.0, "sentier", "sentier", "La barque est encore là. Sans rames. Ils ont pensé à tout."],
	["montee", 27.0, 80.0, 9.0, "sentier", "sentier", "Ça sent le feu de bois. Aucune voix."],
	["retour_maison", 56.0, -50.0, 12.0, "falaise", "falaise", "Trois jours qu'elle est passée par ici. Une ruine, et le même sentier."],
	["clairiere2", 18.0, -14.0, 11.0, "falaise", "falaise", "Là. Des pas dans la boue, vers la falaise. Un seul passage."],
	["silhouettes", -78.0, -101.0, 10.0, "colline", "colline", "Du fil électrique. Mon fil. Elle a monté une antenne."],
	["ponton2", -3.0, 38.0, 13.0, "retour", "retour", "Le ponton est plein d'ombres. Il faudra les attirer plus haut."],
]

## Objets du sac posés sur l'île : [lieu, décalage, objet, nombre]. Ne pas changer l'ordre : le rang est dans les sauvegardes.
const BUTIN: Array = [
	["route", [1.3, 0.6], "ferraille", 2], ["route", [-1.2, 1.6], "tissu", 2], ["route", [0.7, -1.6], "eau", 1],
	["camp", [1.8, 1.6], "tissu", 2], ["camp", [-2.1, -0.6], "conserve", 1], ["camp", [2.4, -0.9], "alcool", 1], ["camp", [0.9, 2.6], "poudre", 1],
	["maison", [0.9, -0.7], "conserve", 2], ["maison", [-1.0, -0.9], "alcool", 1], ["maison_etage", [-0.7, 0.5], "tissu", 2], ["maison_etage", [0.5, -0.6], "poudre", 1],
	["ponton", [0.45, 1.6], "ferraille", 1],
	["colline", [-1.4, 1.5], "bandage_propre", 1], ["colline", [1.9, 0.6], "eau", 1], ["colline", [-1.9, 0.3], "conserve", 1],
]
const MUNITIONS: Array = [["camp", [1.6, 1.2], "fusil_assaut", 60], ["maison", [0.8, 0.6], "fusil_pompe", 12], ["route", [1.3, 1.0], "pistolet", 30], ["ponton", [0.5, 0.8], "fusil_assaut", 30], ["colline", [-0.6, 2.2], "fusil_assaut", 60]]
const TROUSSES: Array = [["camp", [-1.5, 1.4]], ["maison_etage", [0.9, 0.5]], ["colline", [0.9, 2.1]]]

static func rang(id: String) -> int:
	for i in ETAPES.size():
		if ETAPES[i]["id"] == id:
			return i
	return 0
