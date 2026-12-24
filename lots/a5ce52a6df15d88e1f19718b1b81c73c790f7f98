# Rue de Harlow, la nuit, sous la pluie — plan commun

Branche `travail/rue-pluie`. Projet : `/home/user/BlightedHorizon` (Unity 6000.6.8f1, HDRP 17.6, C#, île générée par code).
Cible visuelle : `/tmp/claude-0/s/856564966519/scratchpad/cible_pluie/q.jpg` et `f2.png f8.png f14.png f20.png` au même endroit (REGARDE-LES avec Read avant de commencer).
Ce qu'on y voit : nuit noire, chaussée presque miroir avec reflets étirés des néons, enseignes verticales magenta/cyan/ambre très saturées sur façades sombres, écrans géants, brume colorée par les lumières au fond de la rue, réverbères froids et chauds, pluie fine éclairée, éclaboussures, feu lointain, contraste fort, noirs profonds mais lisibles.
On s'inspire de l'ambiance : AUCUN nom, logo ou texte de la vidéo ne doit être repris (pas de « Kvartal », « Orbis », « Vantar », « Nocturne »…). Le jeu se passe dans une ville française abandonnée, encore branchée sur un vieux réseau de secours : HARLOW.

## Le lieu (coordonnées du plan)
- Rue principale le long de x, de -72 à 72, z = 0. Chaussée |z| < 3,6 (goudron peint sur le terrain). Trottoirs de 3,6 à 6 (dessus à y ≈ 0,13, bordure à 3,6). Façades à |z| = 7. Deux rues traversent à x = -31 et x = 31 (pas de trottoir à moins de ~5 m de leur axe). Place de la mairie au nord, |x| < 13, z de 6 à 19,5.
- Bâtiments : tableau `FacadeRue.Toutes` (nom, x, largeur, hauteur, z, côté). La porte est au milieu de la façade (~1,4 m de large, 2,3 m de haut) ; enseignes peintes existantes centrées vers y = 3,6 au-dessus des portes ; stores jusqu'à y ≈ 3. Ne pas couvrir ça.
- Réverbères du jeu (`street_lamp_01/02`, 4,3 m) à z ≈ ±5,2, tous les ~27 m, sans lumière propre. Plaques d'égout sur l'axe.
- Le sol est presque plat ; utiliser `c.Sol(x, z)` pour s'y poser.

## Code
- Tout est dans `Assets/BlightedHorizon/Scripts/Rue/`, un fichier par agent, espace de noms `BlightedHorizon`, commentaires en français, style du dépôt.
- Contrat : `Contrat.cs` (À LIRE, ne pas modifier). Chaque agent écrit UNE classe `public sealed class <NomDuFichier> : IElementRue` avec constructeur sans paramètre. `RuePluie.cs` (agent Assembleur) les crée, calcule Nuit/Pluie/Mouille/Force et appelle Construire/Animer/Eteindre.
- L'élément ne doit rien changer hors de la rue, ni dans la sauvegarde, ni sur le réseau, ni dans la partie serveur : purement visuel ou sonore. Aucun tirage dans `Rnd()` du générateur ni `UnityEngine.Random` pendant Construire (utiliser `new System.Random(graine fixe)`), sinon l'île change.
- Pas de collider sur ce qui est à moins de 2,2 m du sol dans la rue, sauf MobilierRue (qui garde libre |z| < 2,6 sur toute la longueur).
- Jamais toucher un matériau partagé du jeu : le cloner. Jamais modifier un fichier existant ni celui d'un autre agent. Besoin d'une accroche ailleurs → la demander dans le rapport.
- Zéro allocation par image dans Animer. Pas de `Find` par image. Vérifier null. Une ressource absente ne doit jamais casser le jeu : l'élément s'efface en silence.
- Ressources : `Assets/Resources/Rue/<NomDuFichier>/…` chargées par `Resources.Load("Rue/<NomDuFichier>/…")`. Total ≤ 12 Mo par agent, textures ≤ 2048 (≤ 1024 si possible). Tout est fabriqué par toi (Python : PIL, numpy) ou CC0, avec une ligne de source dans `Assets/Resources/Rue/<NomDuFichier>/CREDITS.txt`. Pas de fichier .meta à écrire : Unity les crée. Les réglages d'import (sRGB, relief) seront faits par l'Assembleur d'après la fin du nom : `_nor` = relief, `_mask`/`_lin` = linéaire, le reste = couleur ; ajoute `_1024` etc. inutile.
- Valeurs réglables regroupées en `const`/champs statiques en haut du fichier.

## Matières (HDRP dans un jeu compilé : les variantes de shader absentes du build sont invisibles)
- Partir de `Mats.*` (`Assets/BlightedHorizon/Scripts/Mats.cs`) : `Mats.Lit`, `Albedo`, `Normal`, `Mask`, `Emissive(m, couleur, nits)`, `Transparent`, `Particles(additif, intensité, lumière)`, et des matériaux modèles de `Assets/Resources/Materiaux/` (`Resources.Load<Material>("Materiaux/LitLueur")`, `LitTransparentLueur`, `D_*` pour les décalques…). Tout autre jeu de mots-clés est à signaler dans le rapport (l'Assembleur ajoutera un .mat modèle).
- Shaders à soi : `Assets/Resources/Shaders/Rue<Nom>.shader`, un seul par agent au plus, unlit de préférence, en suivant les shaders maison existants (`BlightedHorizon/Particules`, `Flamme.shader`, `CielNuit.shader`) pour l'exposition et l'espace caméra-relatif. Toujours prévoir un repli si `Shader.Find` rend null.
- Particules : le shader maison prend `_BaseMap`, `_Intensity`, `_UseExposure`.

## Shader de surface mouillée (contrat entre SolMouille, MursMouilles et RidesFlaques)
- `Assets/Resources/Shaders/RueMouillee.shader` (agent SolMouille) : copie de HDRP/Lit sur le modèle de `LitVent.shader`, mêmes propriétés que HDRP/Lit (donc `materiau.shader = …` garde les textures), plus : `_RueEau` (0-1 quantité d'eau), `_RueMur` (0 sol, 1 mur), `_RueFlaques` (texture de hauteur des flaques, monde plan), `_RueRepere` (float4 : centre x,z du lieu + cos,sin du lacet, pour repasser en coordonnées du plan).
- Globales posées par RuePluie : `_RueTemps`, `_RuePluieForce`.
- `Assets/Resources/Shaders/RueRides.hlsl` (agent RidesFlaques) : `float2 RueRides(float2 planXZ, float temps, float force)` → pente de la surface de l'eau (dx, dz), rides d'impact de gouttes + clapot du vent. Autonome, sans texture.
- `Assets/Resources/Shaders/RueMur.hlsl` (agent MursMouilles) : `void RueMur(float3 planPos, float3 planNormale, float temps, float eau, inout float3 couleur, inout float rugositeLisse, inout float3 normaleMonde)` → filets d'eau qui coulent, bas de mur trempé, assombrissement. Autonome.

## Lumière : ordre de grandeur commun
- Nuit du jeu : lune 0,5 lux, ciel 0,06 lux ; exposition visée dans la rue EV100 ≈ 3,5 à 5 (agent ImageCinema, volume local). Avec cela : néons 250 à 900 nits, écrans 150 à 400 nits, vitrines 40 à 150 nits, fenêtres 8 à 40 nits, réverbères 2500 à 6000 lumens, lumières de néon 200 à 900 lumens (portée 6 à 12 m).
- Palette : magenta `#FF2D9B`, cyan `#22E0F0`, ambre `#FFA326`, rouge `#FF3B30`, vert pharmacie `#26F07A`, blanc froid `#CFE4FF`, sodium `#FFB257`. Dominantes : bout ouest cyan/magenta, centre ambre + magenta, bout est rouge + cyan.
- Ombres portées : 6 lumières au plus dans toute la rue (agent Reverberes seulement). Total des lumières ponctuelles ≤ 48 : Reverberes 14, Neons 16, EcransGeants 4, FenetresEclairees 8, MobilierRue 6. Brouillard : `HDAdditionalLightData.volumetricDimmer` réglé par chacun sur ses lumières (réverbères 1, néons 0,6, vitrines 0).
- Utiliser `Lights.Point/Spot` puis ajuster. Multiplier les intensités par `c.Nuit`/`c.Force`.

## Propriété des fichiers (jamais deux agents sur le même)
| # | Agent | Fichiers |
|---|---|---|
| 1 | SolMouille | `Rue/SolMouille.cs`, `Shaders/RueMouillee.shader`, `Resources/Rue/SolMouille/` : nappe de chaussée (x ±72, plus l'amorce des croisements) 1 à 2 cm au-dessus du terrain, goudron usé, fissures, marquages, flaques |
| 2 | TrottoirsMouilles | `Rue/TrottoirsMouilles.cs`, son dossier : dalles mouillées posées sur les trottoirs existants, bordures, caniveau où l'eau court |
| 3 | MursMouilles | `Rue/MursMouilles.cs`, `Shaders/RueMur.hlsl`, son dossier : façades du jeu clonées en version mouillée (la nuit de pluie seulement), coulures |
| 4 | Reflets | `Rue/Reflets.cs` : réflexions à l'écran réglées pour sol lisse (volume local), sondes de réflexion en boîte capturées une fois la rue allumée, option miroir plan en qualité ultra |
| 5 | Neons | `Rue/Neons.cs`, son dossier : enseignes en tubes, verticales en drapeau et bandeaux, clignotements, leurs lumières |
| 6 | EcransGeants | `Rue/EcransGeants.cs`, son shader, son dossier : 4 à 6 écrans et affiches lumineuses animés, trame, parasites |
| 7 | Reverberes | `Rue/Reverberes.cs`, son dossier : lumière des réverbères du jeu + potences suspendues au-dessus de la rue, cônes visibles, ombres |
| 8 | FenetresEclairees | `Rue/FenetresEclairees.cs`, son dossier : fenêtres d'étage allumées avec rideaux et silhouettes de meubles, vitrines éclairées |
| 9 | BrouillardEclaire | `Rue/BrouillardEclaire.cs`, son dossier : brouillard volumétrique local, nappes basses, profondeur au bout de la rue |
| 10 | PluieRue | `Rue/PluieRue.cs`, son shader, son dossier : rideaux de pluie proches et lointains, éclairés par les lumières |
| 11 | Eclaboussures | `Rue/Eclaboussures.cs`, son dossier : couronnes et gouttelettes au sol, sur trottoirs, rebords et mobilier |
| 12 | RidesFlaques | `Rue/RidesFlaques.cs`, `Shaders/RueRides.hlsl`, son dossier : rides d'impact, ronds et pas du joueur dans l'eau |
| 13 | Gouttieres | `Rue/Gouttieres.cs`, son dossier : gouttières, descentes, filets d'eau, gouttes des stores et corniches |
| 14 | VapeurRue | `Rue/VapeurRue.cs`, son dossier : vapeur des plaques d'égout et bouches d'aération, fumée lointaine |
| 15 | MobilierRue | `Rue/MobilierRue.cs`, son dossier : barrières rayées, câbles et guirlandes au-dessus de la rue, portique HARLOW, climatiseurs, boîtiers, carcasse de voiture qui brûle au bout est |
| 16 | ImageCinema | `Rue/ImageCinema.cs`, son dossier : volume local (exposition, halo, contraste, teinte, vignettage, grain) |
| 17 | GouttesObjectif | `Rue/GouttesObjectif.cs`, son shader, son dossier : gouttes discrètes sur l'image, arme et mains mouillées |
| 18 | SonsPluie | `Rue/SonsPluie.cs`, son dossier : pluie sur goudron, tôle, stores, gouttière, bourdonnement des néons, le tout dans l'espace |
| 19 | Assembleur | `Rue/RuePluie.cs`, accroches dans les fichiers existants, `Editor/RueImport.cs`, .mat modèles, compilation, lancement, captures |
| 20 | Verificateur | rien dans le projet ; grille et rapport dans `/tmp/claude-0/s/856564966519/scratchpad/rue/verif/` |

## Machine
4 cœurs, ~2 Go de disque libre pour tout le monde, pas de carte graphique. **Seul l'Assembleur lance Unity ou le jeu.** Les autres : pas de Unity, pas de Blender, pas de commande de plus d'une minute de calcul, pas de git, pas de sous-agent, pas de téléchargement de plus de 5 Mo.
Vérifier son fichier : `/tmp/claude-0/s/856564966519/scratchpad/verif_rue.sh MonFichier.cs` (compile seul, ~10 s, doit dire COMPILE OK).
Fichiers temporaires : `/tmp/claude-0/s/856564966519/scratchpad/rue/<NomDuFichier>/`.
Regarder ses propres textures avec Read avant de rendre.

## Points de vue avant/après (même graine 4242, heure 720)
`/tmp/claude-0/s/856564966519/scratchpad/rue_vues.txt`, « avant » dans `/tmp/claude-0/s/856564966519/scratchpad/avant_rue/`.

## Rapport de chaque agent (≤ 25 lignes)
Fichiers écrits, résultat de la compilation, coût (lumières, particules, triangles, Mo), mots-clés de shader particuliers, accroches demandées, ce qui n'a pas pu être vérifié.

# AMENDEMENT 1 — demande du client (PRIME sur tout ce qui précède)
Le client : « je ne veux pas que tu refasses le jeu de la vidéo, mais juste que tu adaptes ce style graphique et cette qualité à MON jeu. »
Donc : Harlow reste Harlow, petite ville française abandonnée d'une île de survie. On prend de la vidéo la QUALITÉ (sol mouillé, reflets, lumière dans la brume, pluie, contraste), PAS le décor cyberpunk.
1. **Lumières : peu de sources, fortes, crédibles, abîmées.** Réverbères sodium et blanc froid qui grésillent, enseignes de commerces d'époque à moitié mortes, feux de baril, gyrophare, quelques fenêtres. L'obscurité domine entre les îlots de lumière.
2. **Neons** : 5 ou 6 enseignes à tubes en tout, vieilles et rouillées, sur les commerces qui existent (HÔTEL en drapeau, CINÉMA, PHARMACIE avec croix verte, CAFÉ, GARAGE, éventuellement TABAC). Lettres mortes, tubes cassés. ≤ 8 lumières. Pas de drapeaux en série, pas de pictogrammes futuristes.
3. **EcransGeants** : plus d'écrans géants. Le fichier et la classe gardent leur nom et deviennent « panneaux lumineux usés » : fronton à lettres et ampoules du cinéma, un caisson publicitaire rétroéclairé jauni sur pied, un panneau d'information municipal à diodes ambre (avis d'évacuation) à demi mort. ≤ 3 lumières.
4. **MobilierRue** : pas de portique HARLOW lumineux ni de parabole futuriste ; à la place 2 ou 3 feux de baril (z ≈ ±4,6, sur trottoir), barrières de barrage militaire, gyrophare, câbles, carcasse qui brûle.
5. **VapeurRue** : 1 ou 2 plaques qui fument au plus ; surtout la fumée des feux.
6. **MursMouilles** : discret, ne pas laquer. **BrouillardEclaire** : les ennemis restent lisibles à 30 m.
7. **La pluie suit la météo du jeu** : `c.Pluie` vient de `Weather.I.Rain` (0,6 pluie, 1 orage), `c.Mouille` monte en ~30 s et sèche en ~3 min, jour comme nuit ; les lumières suivent la nuit, qu'il pleuve ou non. Par temps clair et de jour, la rue doit être identique au jeu actuel.
8. **Rien ne mouille sous abri** : intérieurs, dessous de stores et auvents, tunnel, arme en main sous un toit.
9. Mesures de la cible (vidéo compressée, indicatif) : médiane 37-44 sur 255, 5 % les plus sombres à 19-27, 1 % seulement au-dessus de 200, couleurs vives sur 0,3 à 2 % de l'image. Pluie visible surtout devant les lumières. Flaques nettes, bitume flou.
10. Disque : 2 Go libres pour tous. ≤ 6 Mo par agent.
11. **Unités des lumières** : dans Unity 6, `Light.intensity` d'un point/spot est en candelas, et `Lights.Point/Spot` ne convertissent pas. Pour N lumens réels, donner N / 12,57. Toutes les valeurs en lumens du plan sont des lumens réels.
12. `Force` vaut 1 près de la rue chaque nuit, même par temps sec.
13. **Luminances émissives revues** (simulation ACES d'ImageCinema, exposition EV 3,5-5 + compensation du jeu 1,3) : couleur pâle dès 40 nits, blanche dès 120. Faces colorées : 5 à 25 nits ; seul le cœur mince des tubes et les ampoules montent à 60-150. Remplace les 250-900 nits du plan. Garder ces valeurs en champs statiques réglables. Volumes de la rue : priorité 52 au plus.
