---
tags: [unreal, audit]
date: 2027-01-01
---
# MIGRATION : du jeu Godot vers Unreal Engine 5

Phase 1, partie faite sans le PC : lecture du projet Godot (branche `godot`, commit 451ba9f8cdaf, environ 9 700 lignes). Valeurs relevées dans le code. Reste à faire sur le PC : version d'Unreal, Visual Studio, pilote et place disque.

Distances en mètres ici ; Unreal compte en centimètres (x 100).

## 1. Joueur (phase 2)
- [ ] Marche 2,9 m/s, course 5,5, accroupi 1,45, en visant 1,7, nage 1,7. Saut 4,3 m/s, gravité 11,5
- [ ] Hauteur 1,78 debout, 1,12 accroupi ; marches franchies jusqu'à 0,38 ; ne se relève pas sous un plafond bas
- [ ] Inertie au départ et à l'arrêt, ralenti en montée et dans l'eau, recul à 78 %
- [ ] Endurance 100 : course -9,5 par s, retour 11 à 17 par s, saut -6 ; essoufflé à 0, reprend à 28
- [ ] Santé 100 ; sans soin, remonte seule jusqu'à 34 après 9 s sans coup
- [ ] Chute : dégâts au-delà de 10,5 m/s
- [ ] Nage avec courant de surface, arme rangée, tir impossible
- [ ] Mort : chute de la caméra, retour au début de l'étape
- [ ] Aide à la visée à la manette seulement ; vibrations
- [ ] Action : portée 2,5 m, texte à l'écran, touche adaptée à l'appareil utilisé

## 2. Commandes (phase 2)
| Action | PS5 | Clavier |
|---|---|---|
| Marcher, regarder | sticks | ZQSD, souris |
| Viser, tirer | L2, R2 | clic droit, gauche |
| Changer d'objet | L1, R1 | molette, 1 à 4 |
| Recharger, utiliser | carré, triangle | R, E |
| Sauter, s'accroupir | croix, rond | Espace, C |
| Courir, crosse | L3, R3 | Maj, V |
| Lampe, soin, cocktail | haut, bas, droite | F, H, G |
| Sac, pause | pavé, Options | Tab, Échap |

Pas de touche pour se retourner. Tous les menus se font à la manette.

## 3. Armes (phase 4)
| | Fusil d'assaut | Pistolet | Fusil de chasse |
|---|---|---|---|
| Dégâts | 34 | 30 | 9 plombs de 15 |
| Cadence | 0,10 s, auto | 0,15 s | 0,32 s |
| Chargeur, réserve, maximum | 30, 90, 240 | 8, 40, 96 | 2, 20, 48 |
| Portée | 400 m | 160 m | 70 m |
| Dispersion hanche, visée | 1,5°, 0,10° | 1,2°, 0,16° | 3,1°, 2,0° |
| Recharge, à vide | 2,5 s, 3,25 s | 1,95 s, 2,45 s | 2,85 s |
| Bruit entendu à | 75 m | 60 m | 90 m |

- [ ] Quatrième objet : lampe torche ; lampe aussi sur chaque arme
- [ ] Dispersion qui chauffe, recul de l'arme et de la caméra, arme relevée contre un mur
- [ ] Pièces mobiles : chargeur, levier, culasse, canons basculants ; douilles ; flash
- [ ] Impacts selon la matière, balle qui traverse en perdant de la force
- [ ] Coup de crosse : 38 de dégâts, 1,75 m, 12 d'endurance

## 4. Infectés (phase 5)
Six modèles et leur santé : Rôdeur 100, Femme 85, Hazmat 120 (plus lent), Ouvrier 115, Soldat 140, Écorché 90. Coup : 14, portée 1,75 m. Course 3,5 m/s.
- [ ] Huit états : errer, écouter, chercher, poursuivre, attaquer, tituber, chute, mort
- [ ] Vue 30 m, champ 124° ; x 0,55 si le joueur est accroupi, x 1,45 avec la lampe ; repérage progressif
- [ ] Ouïe : pas 7 m, course 17 m, accroupi 2,5 m, tirs ci-dessus ; direction moins précise de loin
- [ ] Alerte des voisins à 20 m, encerclement, 2 attaquants à la fois, mémoire du dernier endroit vu
- [ ] Dégâts par zone : tête x 4, torse x 1, bras x 0,5 à 0,6, jambes x 0,55 à 0,7
- [ ] Jambe à 30 de dégâts : tombe, puis se relève et boite ; bras blessé : frappe à 60 %
- [ ] Recul local de l'os touché, puis corps physique à la mort ; sang au sol et sur le corps
- [ ] 14 vivants au plus hors vagues ; réapparition entre 38 et 130 m, jamais dans l'image ; 10 corps gardés
- [ ] Passent par les trous des murs : navigation refaite autour du joueur

## 5. Destruction (Chaos, phases 3 et 6)
- [ ] Maison : enduit, puis pierres et mortier une par une ; murs creusés des deux côtés ; effondrement de ce qui n'est plus porté
- [ ] Poutres, planches, tuiles, vitres (6), cadres (70), câbles électriques dans les murs
- [ ] 19 modèles avec résistance propre : carton 15, sac-poubelle 22, tente 25 par morceau, chaise 30, caisse 60, jerrican 60, caisse militaire 80, fût d'essence 90, fût 120, table 120, barque 120, sacs de sable 120, pneu 150, poteau 220, barrière béton 260, foyer 300, camion et épaves 320
- [ ] Arbres : entaille, chute du côté tiré, souche, dégâts en tombant
- [ ] Fûts rouges : explosion sur 6 m, réaction en chaîne
- [ ] Dégâts gardés dans la sauvegarde
- [ ] Exceptions voulues : radio et sa table, ponton, terrain, rochers
- Repères mesurés au fusil : vitre 1 balle, mur 13, plancher 18, bouleau 30

## 6. Survie (phase 7)
- [ ] Sac de 9 cases et 3 réserves de munitions, ouvert sans pause
- [ ] 12 objets : bandage (+35), bandage propre (+75), tissu, alcool, ferraille, poudre, conserve (+15), eau (souffle et +5), cocktail, 3 munitions
- [ ] 4 recettes : bandage (2 tissus), bandage propre (bandage + alcool), cartouches (ferraille + poudre : 15, 10 ou 5), cocktail (alcool + tissu)
- [ ] Soin interrompu par un coup ; jeter et reprendre un objet
- [ ] Feu au sol : 6 s, 2,1 m, toutes les 0,5 s : 17 à un infecté, 6 au joueur
- [ ] 15 lots d'objets, 5 lots de munitions et 3 trousses posés sur l'île

## 7. Histoire (phase 7)
- [ ] 5 chapitres, 20 étapes, 9 cinématiques (Sequencer) ; textes dans `jeu/recit.gd`, plans dans `jeu/scenes.gd`
- [ ] Repère qui suit les sentiers, distance, carte de chapitre, leçons de touches, rappel après 60 s sans progrès
- [ ] 3 lectures obligatoires et 5 feuilles facultatives, 7 remarques au passage
- [ ] Combats : 3 dans la maison, 5 au convoi ; appel radio de 100 s avec vagues de 5, 6 et 8 (à 3, 34 et 66 s), à moins de 45 m du camp
- [ ] Cinématique passée en tenant croix 0,8 s, sans perdre d'évènement
- [ ] 103 paroles doublées en français (`sons/voix/fr`), sous-titres calés sur les voix ; 7 messages captés par le récepteur ; réglage Voix
- [ ] Fusée rouge, bateau, écran de fin avec temps, infectés abattus et morts ; rejouer
- [ ] Sauvegarde à chaque étape et toutes les 45 s au calme. Les parties Godot ne passeront pas dans Unreal

## 8. Carte (phases 3 et 6)
400 x 400 m. Relief repris en Landscape depuis `monde/cuit/relief.res`. Points (x, z) : maison (47, -66), camp (46, 86), lac (-72, 48), colline (-93, -90), clairière (-6, -8). Route et 2 sentiers : points dans `monde/relief.gd`.
- [ ] Forêt (épicéas, sapins, pins, bouleaux, arbres morts), fougères, orties, rochers, souches
- [ ] Maison à étage en ruine, camp, convoi, ponton et barque, falaise, abri d'Élise et son antenne

## 9. Ambiance (phase 8)
- [ ] Heure de 19 h à 23 h, réglée par l'histoire ; pluie de 0 à 1 en 8 s ; rien ne mouille sous un toit
- [ ] Pas selon le sol : herbe, boue, bois, pierre, métal, eau
- [ ] Feu, lanternes allumées le soir, balise, lucioles de la radio, musique de tension, battement de cœur

## 10. Interface (phase 9)
- [ ] Écran titre (Jouer, Continuer, Réglages), affichage discret, sens des coups reçus
- [ ] Sensibilité, axe inversé, vibrations, 4 qualités, qualité automatique sous 50 images/s, résolution de rendu, plein écran, son, musique
- [ ] À ajouter pour Unreal : flou de mouvement et secousses désactivables, commandes modifiables, DLSS

## 11. Modèles
82 modèles dans `import/` (233 Mo), textures du monde 188 Mo, sons 5,7 Mo ; licences dans `CREDITS.txt`. Réutilisables tels quels dans Unreal pour commencer. À remplacer d'abord, car trop simples pour viser Bodycam : bateau, radio, magnétophone, bras, infectés.

## 12. Tous les scripts du jeu
Rôle repris de l'en-tête de chaque fichier. Sert de liste de contrôle : rien n'est migré tant que la case est vide.

**racine** : GameInstance
- [ ] `main.gd` : Assemble le monde, le joueur et les infectés. Options après « -- » :
- [ ] `planche.gd` : planche de contrôle : godot --path . -s planche.gd -- nom1,nom2,... sortie.png

**joueur** : ACharacter, Enhanced Input, UMG
- [ ] `joueur/armes.gd` : Fiches des objets tenus. Positions en mètres dans le repère de l'arme (canon vers -Z).
- [ ] `joueur/au_sol.gd` : Objet du sac posé dans le monde (jeté par le joueur, ou placé par la mission : ObjetAuSol.creer("tissu", 2)).
- [ ] `joueur/cocktail.gd` : Bouteille enflammée en vol : trajectoire calculée, brisée au premier obstacle.
- [ ] `joueur/construire.gd` : Outil : découpe les armes importées en pièces mobiles et les enregistre dans joueur/modeles/.
- [ ] `joueur/effets.gd` : Impacts, fumée, douilles, traceurs. Tout est en réserve tournante : rien n'est créé en rafale.
- [ ] `joueur/entrees.gd` : Crée les actions du jeu dans InputMap (manette PS5 d'abord, clavier par touches physiques, souris).
- [ ] `joueur/feu.gd` : Nappe de flammes laissée par un cocktail : 6 s, blesse les infectés et le joueur qui s'y trouvent.
- [ ] `joueur/interface.gd` : Affichage sobre : réticule, munitions, santé, messages, blessures, et menu pause utilisable à la manette.
- [ ] `joueur/inventaire.gd` : Sac (12 cases) et fabrication, par-dessus le jeu qui continue. Tout est dessiné ici, dans le style du menu pause.
- [ ] `joueur/joueur.gd` : Joueur à la première personne : déplacement, santé, tir, interaction. Voir CONTRAT.md pour les interfaces.
- [ ] `joueur/objets.gd` : Données des objets du sac, recettes, et modèles 3D (ceux de import/ quand ils existent, sinon construits ici).
- [ ] `joueur/prises.gd` : Fichier calculé par outils/exporte.py : prises en main (poignet dans le repère de l'objet, puis 17 os de la main).
- [ ] `joueur/sac.gd` : Contenu du sac. Les munitions ne sont pas dans les cases : ce sont les réserves des armes (joueur.reserves).
- [ ] `joueur/sons.gd` : Lots de sons tirés au hasard (res://sons/<dossier>/<nom>_NN.ogg), chargés une seule fois.
- [ ] `joueur/vue_arme.gd` : Bras et arme vus par le joueur. Repère = caméra (‑Z devant). Tout est procédural : l'arme est placée,

**infectes** : AIController, State Tree, Nav Mesh, Physics Asset
- [ ] `infectes/commun.gd` : Données partagées par les six infectés : squelette en mètres, peau, animations, vitesse d'appui des pieds.
- [ ] `infectes/corps.gd` : Zones touchées et corps physique : capsules, masses et articulations montées sur le squelette à l'échelle 1.
- [ ] `infectes/effets.gd` : Sang, taches au sol et sons, mis en commun pour tous les infectés (nombre borné, rien n'est créé en plein combat).
- [ ] `infectes/fabriquer.gd` : Fabrique les modèles remis à l'échelle 1 (mètres, face à -Z, pieds à y = 0) depuis import/Infecte_*.
- [ ] `infectes/infecte.gd` : Un infecté : sens, mémoire, déplacement, attaque, blessures par zone, puis corps physique.
- [ ] `infectes/meute.gd` : Apparition des infectés : premiers habitants, renouvellement loin et hors de vue, vagues. Poser ce nœud dans la scène principale puis appeler demarrer
- [ ] `infectes/navigation.gd` : Carte de navigation par tuiles autour du joueur, cuite en arrière-plan (Recast) à partir des hauteurs du monde et des corps de la couche 1.
- [ ] `infectes/posture.gd` : Corrections par-dessus l'animation : regard, pieds posés, recul local des os touchés, allure propre à chacun.
- [ ] `infectes/zone.gd` : Zone touchée d'un infecté, qui devient l'os physique de son corps à la mort.

**casse** : Chaos Geometry Collection
- [ ] `casse/arbres.gd` : Abattage : le tronc s'entaille, cède à la hauteur des coups, bascule à l'opposé et laisse une souche au bois clair.
- [ ] `casse/cables.gd` : Câbles électriques : tous dans un seul maillage. Quand un poteau cède, ses deux portées en sortent et pendent du voisin resté debout.
- [ ] `casse/casse.gd` : Chef d'orchestre de la destruction : débris, poussière, sons, souffle des explosions, feu, chemins des infectés, sauvegarde.
- [ ] `casse/fenetre.gd` : Une matière d'un encadrement (verre, menuiserie, pierre, zinc) : se touche et cède seule. L'encadrement tombe aussi quand le mur qui le tient disparaî
- [ ] `casse/mur.gd` : Mur de moellons : deux parements de pierres, mortier au milieu, enduit sur les deux faces.
- [ ] `casse/objet.gd` : Objet posé cassable. Petit : il éclate d'un coup. Gros : il passe en morceaux, chacun avec sa résistance, et ce qui n'est plus porté tombe.
- [ ] `casse/objets.gd` : Arme les objets posés par MondeLieux.pose : règles de résistance, morceaux partagés, empilements, câbles des poteaux.
- [ ] `casse/structure.gd` : Bois et tuiles d'un bâtiment, pièce par pièce : chaque tronçon a sa résistance et tient par ses voisins, les murs ou le sol.

**monde** : Landscape, PCG, Nanite, Lumen
- [ ] `monde/lieux.gd` : Maison en ruine, camp militaire, route, ponton. Les modèles sont calés sur le sol d'après leur vraie boîte.
- [ ] `monde/maille.gd` : Petit accumulateur de triangles : quads et poutres avec UV en mètres.
- [ ] `monde/monde.gd` : Monde de Blighted Horizon : 400 x 400 m générés avec une graine fixe.
- [ ] `monde/relief.gd` : Relief de l'île : hauteurs (513 x 513, pas de 1 m) et masques (1024 x 1024, pas de 0,5 m).
- [ ] `monde/vegetation.gd` : Forêt, sous-bois et herbe. Trois versions par arbre : complète, allégée, panneau.

**jeu** : GameMode, Sequencer, SaveGame, UMG
- [ ] `jeu/accessoires.gd` : Objets propres à l'histoire, fabriqués par le code : feuilles, récepteur, magnétophone, abri d'Élise, bateau.
- [ ] `jeu/cinematique.gd` : Lit une scène filmée décrite par données (voir scenes.gd) dans le monde du jeu. Bandes noires, sous-titres, maintien d'un bouton pour passer.
- [ ] `jeu/fluidite.gd` : Baisse l'image par paliers si le jeu passe durablement sous SEUIL images par seconde. Ne remonte jamais seul, pour éviter le va-et-vient.
- [ ] `jeu/fusee.gd` : Fusée de détresse posée : lumière, étincelles, fumée rouge haute visible de loin.
- [ ] `jeu/fut.gd` : Fût d'essence rouge : trois balles de fusil ou une flamme le font exploser. Script posé sur les fûts du décor par armer().
- [ ] `jeu/guidage.gd` : Repère à suivre (il avance le long des sentiers), distance restante, carton de chapitre, aide des touches, jauge de l'appel.
- [ ] `jeu/lecture.gd` : Une feuille lue en grand. Le jeu est en pause pendant la lecture.
- [ ] `jeu/mission.gd` : « Dernier signal » : joue les étapes de recit.gd une par une. Toujours un objectif, un repère, un rappel, un point de reprise.
- [ ] `jeu/objet.gd` : Objet que le joueur peut prendre ou utiliser (couche 5). Le modèle est posé sur le point donné.
- [ ] `jeu/radio.gd` : Poste de campagne construit en pièces simples : coffre, façade, cadran, boutons, combiné, antenne.
- [ ] `jeu/recit.gd` : Le scénario, en données : chapitres, étapes, textes à lire, remarques, butin. Voir HISTOIRE.md.
- [ ] `jeu/sauvegarde.gd` : Une partie enregistrée, en JSON versionné. Écriture dans un fichier provisoire puis remplacement : une coupure ne casse rien.
- [ ] `jeu/scenes.gd` : Les films du jeu, en données pour cinematique.gd.
- [ ] `jeu/titre.gd` : Écran titre posé sur la vraie île : caméra lente au ponton, Jouer / Réglages / Quitter, à la manette ou à la souris.
- [ ] `jeu/touches.gd` : Dessine la touche d'une action : symboles PS5 à la manette, lettre du clavier réel sinon.

**effets_jeu** : Niagara, Decals
- [ ] `effets_jeu/effets_sol.gd` : Feu au sol, explosion, fumée dense et gerbe d'eau. Images calculées par simulation de fluide (voir CREDITS).

## Franchise sur l'objectif
Le niveau Bodycam à 60 images/s en 1440p avec DLSS Qualité sur 8 Go n'est pas garanti. À mesurer dès le camp (phase 3). Solution de repli : Lumen logiciel, ombres réduites au loin, DLSS Équilibré.
