---
tags: [suivi]
date: 2027-01-01
---
# État du jeu au 1er janvier 2027

Les notes du codex datent de la livraison 23 : les objets, textures et lieux refaits depuis n'ont pas encore été réévalués.

## Version Godot 4 (2 janvier 2027)
- **Ajouté** : voix françaises pour les 103 paroles du jeu (10 personnages, environ 9 minutes), réglage Voix, musique qui baisse sous les voix. Histoire enrichie : messages d'Élise sur le canal 6, caporal Morel, faute de Sacha (la ligne 4), sirène du nord, nouvelle fin.
- **Vérifié sur le serveur** : histoire complète par le robot 33 sur 33 sans mort, mission 85, pensées et messages 18, voix 17, sauvegarde 18 et 9, joueur 125. Prononciation contrôlée par reconnaissance vocale.
- **Pas vérifié** : voix jamais écoutées par une personne, Windows, images par seconde, manette.
- **Fabrication** : `jeu/outils/voix.py`, voix de référence dans `jeu/outils/voix_ref`.

## Version Godot 3 (1er janvier 2027)
- **Ajouté** : destruction (murs pierre par pierre, plancher, toit, vitres, câbles, 19 modèles, arbres) avec une résistance par matière et sauvegarde des dégâts ; nouvelle histoire guidée en 5 chapitres, 20 étapes et 9 cinématiques ; repère qui suit les sentiers ; mort = retour au début de l'étape.
- **Corrigé** : pierres cassées trop blanches et lisses, fusée qui teintait tout l'écran, chaises et cartons brillants comme des miroirs.
- **Vérifié sur le serveur** : histoire complète jouée par le robot (33 sur 33, dont 1 partie sans mort), murs 14, objets 25, fûts 11, mission 85, sauvegarde 18 et 9, joueur 125 ; aucun échec. Contenu exporté relancé et vu en image.
- **Pas vérifié** : Windows, images par seconde, vraie manette, son jamais écouté, infecté passant par un trou de mur.
- **Limites** : radio, table de la radio, ponton, terrain et rochers incassables ; la pluie n'entre pas par un toit percé.
- **Suite demandée** : tout refaire sous Unreal, voir [[Migration Unreal]] (phase 1 commencée, le reste demande le PC).

## Version Godot 2 (1er janvier 2027)
- **Ajouté** : nuit qui tombe pendant la mission, pluie, sac de 12 cases, objets à ramasser, soins, 4 recettes, cocktail incendiaire, fûts rouges qui explosent en chaîne, 3 mots à lire, sauvegarde automatique avec « Continuer », qualité automatique sous 50 images par seconde, volumes Son et Musique.
- **Corrigé** : intérieur de la maison trop clair, flaques en rubans, fenêtres de tente blanches, trame sous le ponton, doigt qui dépassait derrière la crosse du fusil de chasse, lisibilité de la barre de santé.
- **Guide** : Jolt, Recast, FastNoise Lite, meshoptimizer et Material Maker utilisés. Terrain3D et Effekseer compilés et essayés puis écartés (pas mieux que l'existant). Voxel Tools écarté (pas d'usage). ozz et raylib ne conviennent pas à Godot.
- **Vérifié sur le serveur** : mission complète 22 sur 22 (4 parties ; le robot est mort puis réapparu dans 2 d'entre elles), joueur 125 sur 125, reprise 8 sur 8, fûts 11 sur 11, contenu exporté vu en image.
- **Pas vérifié** : Windows, images par seconde, vraie manette, son jamais écouté.
- **Défauts connus** : sous-bois très sombre la nuit, ombres tramées en qualité basse, sable clair face au soleil.

## Version Godot, première livraison (1er janvier 2027)
Un morceau de l'île refait sous Godot 4.8 pour le comparer à Unity. La version Unity (livraison 25) ne change pas.
- **Où** : dépôt de livraison, branche `godot` (656 Mo, 7 parties, INSTALLER.bat). Sources : dépôt source, branche `godot`.
- **Contenu** : écran titre, intro filmée, mission « Dernier signal » de 5 à 10 minutes, scène de fin. Quatre objets en main : fusil d'assaut, pistolet, fusil de chasse, lampe. Six infectés.
- **Pas repris d'Unity** : multijoueur, inventaire, fabrication, construction, villes, véhicules, sauvegarde.
- **Vérifié sur le serveur** : mission finie par un robot à la manette, 22 contrôles sur 22 ; joueur 65 sur 65 ; infectés 38 sur 38 ; contenu livré lancé, joué un moment et vu en image.
- **Pas vérifié** : le .exe et l'installeur sous Windows, images par seconde, vraie manette, vibrations, son.
- **Défauts connus** : reflets tramés sous le ponton, ombres tramées en qualité basse, corps qui passe brièvement assis en tombant.

## Fait dans la dernière version Unity (livraison 25)
- Corps : un infecté tué tombe selon la physique, poussé par la balle, le coup ou l'explosion. Dix corps au plus à la fois, 6 secondes, puis figés.
- Foules : les infectés d'un groupe gardent leurs distances (voisin moyen à 1,06 m au lieu de 0,70 m), méthode de Recast/Detour.
- Décor : une soixantaine de types d'objets légers bougent sous les balles, les coups, les explosions et les véhicules. Leur nouvelle place n'est pas enregistrée et peut différer entre joueurs.
- Explosions : flammes, fumée, poussière et trace au sol refaites avec FastNoise Lite.
- Hordes : corps d'infectés allégés au loin avec meshoptimizer, environ 2 millions de triangles en moins sur 10,5 (30 infectés, 1080p), sans différence visible.
- Une balle et la touche d'action traversent un corps déjà mort ; une charge plantée dans un corps explose bien.
- En multijoueur, tous les joueurs doivent avoir cette version.

## Dépôts du guide « jeux triple A » : ce qui a servi
- Utilisés : meshoptimizer, FastNoise Lite, Recast/Detour (réécrit en C#).
- Remplacé : Jolt ne se branche pas dans Unity ; même effet avec la physique d'Unity.
- Écartés : Effekseer (pas de bibliothèque Windows fournie, rendu peu réaliste, HDRP 17.6 non prouvé), Terrain3D et Voxel Tools (Godot seulement), ozz et raylib (autre moteur).
- Pas fait : Material Maker.
- Essayé puis retiré : meshoptimizer sur le décor, aucun gain mesuré.
- En réserve : ombres des façades de Harlow allégées (environ 11 % de triangles d'ombre en moins, jamais lancé en jeu), dans `Outils/propositions/ombres_facades.patch`.

## Vérifié sur le serveur, pas encore sur le PC (livraison 25)
- Combat 36/36, corps et foule 10/10, décor 6/6, sauvegarde 4/4 puis relecture 13/13, fabrication 10/10, quai 17/17, sac après la mort 10/10.
- Mort et réapparition 17/18 : un infecté a mordu le joueur juste après son retour, ce n'est pas un défaut.
- Images par seconde et multijoueur : non mesurés.

## Fait dans la livraison 24
- **Lieux** : complexe Helix, cargo échoué avec passerelle, haies du village, marais, laboratoire Abysse, carrière, ranch, terres arides.
- **Textures** : 44 fichiers refaits (routes, falaises, sols, murs, plafonds) et tôles sans tache répétée.
- **Objets** : 36 modèles refaits, vêtements, gants, masque à gaz et épaves retravaillés.
- **Sauvegarde** : barricades et caisses entamées gardées, objet abîmé qui reste abîmé, vague de nuit qui ne repart pas.
- **Bogues** : descente de barque au quai, sac jeté derrière un mur ou sous l'eau, flamme de la torche, icône du feu de camp.

## Vérifié sur le serveur, pas encore sur le PC (livraison 24)
- 95 tests automatiques sur 95.
- Barque au quai 17 sur 17, mort 18 sur 18, sac de mort 10 sur 10, fabrication à la manette 10 sur 10.
- Enregistrer puis reprendre une partie : 4 sur 4, puis 13 sur 13.
- Lieux, icônes et objets en main regardés en image.
- Loup : attaque et mort vues en image. L'essai chronométré échoue sur le serveur, trop lent (plus de 20 s par image) ; il passait sur le PC en livraison 23, et le code du loup n'a pas changé.
- En ligne en version principale sur GitHub le 31 décembre.
- **Images par seconde non mesurées** : le serveur n'a pas de carte graphique.

## Fait dans la livraison 23
- **Objets lointains** : canapés, chaises, climatiseurs et lampadaires n'apparaissent plus troués.
- **Loup** : il mord vraiment et tombe sur le flanc en mourant.
- **Barque** : on ne voit plus la mer à travers la coque.
- **Nuits sans pluie** : plus claires loin des lampes.
- **Fondations** : dessous fermé.
- **Icônes** : âne et roue debout, cartes d'accès bien colorées.

## Fait dans la livraison 22
- **Dix lieux enrichis** : nomades, camp, radio, plateformes en mer, épuration, gare, décharge, dôme, hôpital, supermarché.
- **Constructions du joueur** : planches, pierre, tôle et blindage en relief.
- **Animaux** : sanglier refait, pelage du loup réparé, attaques et morts corrigées.
- **Arbres, neige, béton cassé** : textures refaites.
- **Infectés** : visages nets de près, nouveau visage du soldat.
- **Barque, combinaison, veste en panneaux, lingots** : nouveaux modèles.
- **Affichage** : jauges qui s'effacent, boussole avec la quête, taille réglable.
- **Bogues** : objets perdus, sauvegarde, descente de véhicule, réapparition, dégâts entre joueurs.

## Vérifié sur le PC (RTX 5060 portable), livraison 23
- Barque : monter, avancer, descendre au large, remonter (8 contrôles sur 8 avec le loup).
- Sac à la manette et coffre : 14 sur 14.
- Mort et réapparition, avec et sans sac de couchage : 18 sur 18.
- Combats contre les six infectés : 36 sur 36.
- Objets lointains, canapé et nuit sèche regardés en image.
- Livraison 23 complète lancée sur le PC : village, Harlow et gare visités, aucune erreur. En ligne en version principale sur GitHub.
- Dossier prêt à installer : `Téléchargements\BlightedHorizon-livraison-23`, puis `INSTALLER.bat`.

## Images par seconde, livraison 23 (2560 × 1600)
| Lieu | Moment | Images/s |
|---|---|---|
| Plateforme en mer | jour | 100 |
| Épuration | jour | 78 |
| Gare | jour | 75 |
| Gare | nuit sèche | 77 |
| Hôpital | jour | 69 |
| Nomades | jour | 63 |
| Décharge | jour | 62 |
| Harlow (ville) | nuit, pluie | 61 à 63 |
| Village | jour | 50 à 60 selon la mesure |
| Village | nuit sèche | 62 |
| Radio, supermarché | jour | 57 |
| Camp | jour | 56 |
| Camp | nuit sèche | 59 |
| Harlow (ville) | jour | 55 |
| Dôme | jour | 52 |

L'ancienne mesure « Ville 64 » était fausse : le point de vue était sous le terrain.

## Pas encore vérifié
- Livraisons 24 et 25 lancées sur le PC.
- Reprise d'une vraie ancienne partie (les formats anciens passent les tests automatiques).
- Dessous des fondations, plantes en pot et dernière teinte des cartes d'accès : corrigés, pas revus en image.

Voir [[Reste à faire]].
