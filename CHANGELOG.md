# Journal des versions — Blighted Horizon

## Arbalète refaite, ray tracing en option, photo 8K (2026-12-22)
- `CrossbowShape` (Shared, géométrie pure et testée) + `CrossbowModel` : fût en bois à poignée pistolet, arc en lames de ressort, corde et noix, détente, étrier, hausse et guidon. La corde armée est retenue par la noix ; la courbure des lames suit la corde (`BowCurve` réduit).
- `ViewModel`, prise 7 : main droite à la poignée, gauche sous le fût ; au rechargement l'arbalète se tourne, la main gauche tire la corde jusqu'à la noix, va chercher un carreau et le pose sur le rail. Le carreau n'est montré que si l'arme est chargée.
- Mains : ongles, plis aux articulations et grain fin peints à partir de la position 3D de chaque pixel (plus de couture de couleur le long des doigts) ; l'ancien relief de peau, trop fort, donnait un aspect d'écailles. Textures de la mitaine en 2048.
- `ArrowModel` fait aussi les carreaux ; même modèle sur l'arme, en vol, planté et en main.
- Normales nulles corrigées sur les petites facettes (ligatures, pointes) : `Vector3.normalized` rend zéro sous 1e-5.
- Ray tracing (`RayTracingBoot`) : option « Ray tracing » du menu pause, coupée par défaut, prise en compte au lancement. Reflets seuls, ou reflets et lumière indirecte, en mode mixte (écran puis rayons), rayon limité autour du joueur. Option coupée : le rendu est créé sans ray tracing, comme avant. Si le jeu ne tient pas 25 s en partie avec l'option, elle est coupée au lancement suivant. **Non testé sur une carte RTX** (machine de compilation sans carte graphique).
- Photo 8K (`PhotoMode`, touche F11 ; Maj + F11 sans les mains) : la vue est rendue plusieurs fois avec un décalage inférieur au pixel puis entrelacée jusqu'à 7680 pixels de large, sans tuiles. Enregistrée dans Images / Blighted Horizon.
- Plumes (`FeatherPaint`) : barbes fines, barres irrégulières, fentes et bord effiloché en découpe alpha, nervure en relief ; l'ancienne plume ressemblait à du tissu rayé.
- Rechargement des 8 autres armes à feu (`GunReload`, géométrie pure et testée) : la main gauche tient le fût, retire le chargeur, va en chercher un autre et l'enclenche ; ou elle glisse les cartouches une à une. La pièce mobile (chargeur, canons basculants, barillet, pompe) est détachée du maillage d'origine par composantes connexes (`MeshParts`). Fusil à pompe : la main ramène la pompe après chaque tir. Durées de rechargement inchangées.
- Main droite posée sur la vraie poignée de chaque arme (position, axe et épaisseur mesurés sur le modèle) ; en visée les deux coudes descendent, l'avant-bras ne barre plus la ligne de visée.
- Planche de contrôle de tous les objets tenus. Corrigés : torche et molotov invisibles en main (les particules de la flamme faussaient la mesure, l'objet était réduit à un point) ; pierre, carburant, serrure à code et bouteille d'air affichés comme un cube ; cartes, munitions, fusible cachés dans le poing (posés dans la main ouverte) ; doigts qui traversaient les objets larges.
- Sens des armes corrigé, en main comme pour les soldats : fusil d'assaut tenu canon vers l'arrière, pistolet-mitrailleur, fusil à pompe et fusil artisanal couchés sur le côté. Jerrican ramené à sa taille réelle (il faisait 1 m), batterie portée par sa poignée.
- Flammes refaites (`Shaders/Flamme`, `FlameNoise`, `FlameSway`) : langues de feu déchirées par un bruit qui monte, couleur selon la chaleur, étincelles. La flamme reste verticale quand la torche penche et se couche quand on court. Éclat borné : visible en plein jour, pas brûlé la nuit. Remplace les ronds flous partout (feu de camp, torche, molotov, flèche incendiaire, infectés en feu, feu au sol).
- Particules : la passe transparente de HDRP lie quatre cibles, le shader n'en écrivait qu'une ; la fusion lisait des valeurs indéfinies (blocs noirs et rayures autour du feu). Constaté avec le rendu logiciel de la machine de compilation, pas vérifié sur une vraie carte. Diagnostic isolé par `-diag-flamme` ; un simple masque de couleur ne suffit pas, il faut écrire les quatre cibles.
- Éclairs de tir, braises et traçantes gardent un éclat minimal en plein jour (`_Plancher`).
- Tests ajoutés : `CrossbowTests`, `PhotoGridTests`, plume, `GunReloadTests`, `FlameTests`. Captures : `-planche-mains tout|armes|id,id`, `-photo <largeur>`, `-feu` (feu de camp devant le joueur), `-heures h1,h2` (une heure par capture), `-diag-flamme`, `-etapes-arc` accepte aussi l'arbalète.

## Arc refait et tenu à deux mains (2026-12-22)
- L'ancien modèle d'arc n'avait aucune texture (gris uni) : `BowModel` le remplace par un arc construit par le code (bois, poignée en lanière de cuir, ligatures de ficelle, corde et tranche-fil), avec les textures déjà présentes dans `Resources/Props`. `BowCurve` (Shared) recalcule la courbure des branches à chaque tirage pour que la corde garde sa longueur.
- `ArrowModel` : flèches à trois plumes, pointe en pierre, en os ou chiffon incendiaire. Même modèle encoché, en vol, planté, en main et sur l'icône.
- `ViewModel`, prise 6 : main gauche sur la poignée, main droite en crochet sur la corde. En visée la corde se tend de 14 cm ; au tir elle claque et vibre, la main s'ouvre ; au rechargement la main droite va chercher une flèche en bas à droite et la remet sur la corde. Sans flèche chargée, la corde n'est pas tendue et aucune flèche n'est montrée.
- `HandGrip.Shift` : avance l'épaule gauche et recule la droite (archer de profil) sans cumul d'une image à l'autre.
- Règles de jeu inchangées (dégâts, vitesse, temps de rechargement).
- 2 tests ajoutés (`BowModelTests`). Captures : option `-etapes-arc`.

## Prises en main des armes longues (2026-12-19)
- Fusils, fusil à pompe, fusil d'assaut, pistolet-mitrailleur, arbalète, fusil artisanal : main droite à la poignée (30 % de la longueur depuis la crosse), main gauche sous le garde-main (45 %) ; hauteur de chaque prise mesurée sur la section du maillage (maillages des armes rendus lisibles).
- Visée : crosse à l'épaule, poignée au moins 13 cm sous l'œil, coude droit écarté vers l'extérieur et coude gauche vers le bas (`HandGrip.Hold` accepte une direction de coude) ; sans cela l'avant-bras droit passait devant l'œil.
- Main gauche lâchée pendant le rechargement, comme au pistolet. L'arc garde l'ancien placement.
- Captures : option `-viser` (arme tenue en visée).

## Vraies prises en main (2026-12-19)
- `HandGrip` (Shared, 2 tests) : cinématique inverse à deux os épaule → coude → poignet (plan du coude repris de l'animation, moitié de la torsion dans l'avant-bras), orientation de la main pour que le « tunnel » du poing suive l'axe de l'objet, doigts refermés entre la main ouverte et le poing selon la taille de l'objet.
- La pose du prefab était déjà le poing de l'animation de repos : la main ouverte est reconstruite depuis les matrices de liaison du maillage (doigts tendus, 72° d'écart par phalange).
- `ViewModel` : l'objet est placé devant la caméra et la main vient le saisir. Manches (hachette, pioche, couteaux, batte, torche…) : axe réel du manche mesuré sur le maillage (la tête décalait la boîte englobante de 4 cm). Petits cylindres et objets ronds (caillou, nourriture, soins) : tenus dans la paume, doigts autour. Pistolet et revolver : main droite sur la crosse, index le long du pontet, main gauche autour de la droite, lâchée pendant le rechargement ; en visée l'arme reste à bout de bras.
- Les mouvements de l'animation (sortie, marche, course, rechargement) déplacent l'objet tenu ; garde contre la relecture de la sortie de l'IK quand l'animation ne réécrit pas l'os.
- Maillages des objets à manche lisibles (Read/Write) pour la mesure.
- Armes longues et arc : ancien placement conservé pour l'instant.

## Mains réalistes (2026-12-19)
- Diagnostic hors moteur (rendu logiciel du maillage animé) : l'animation de repos tendait les poings dans l'axe du regard, on ne voyait que le dos du gant en raccourci.
- `ViewModel.ApplyHandPose` : après l'animation, roulis de 40° des poings autour de l'axe index→auriculaire (le manche reste dans la paume, dos de la main et doigts tournés vers l'œil), pouces allongés sur les armes à feu ; transition en 0,25 s ; garde contre le cumul si l'animation ne réécrit pas l'os.
- Bras rapprochés et remontés pour les objets à une main et les mains nues.
- Maillage : doigts affinés de 18 % (mise à l'échelle par os dans la pose de liaison, pondérée par les poids de peau).
- Textures : mitaines en cuir sombre usé (ambientCG Leather032), peau avec pores et saleté, manches en toile fine (Fabric066 ×8, sans le damier).

## Herbe allégée et mains physiques (2026-12-19)
- Mesure A/B au village (ULTRA) : l'herbe faisait ≈ 40 M triangles sur 50 M par image, les arbres ≈ 12 700 appels de dessin, l'ombre du soleil peu.
- Herbe : version 135 triangles des touffes (au lieu de 359), distance ULTRA 93 m (au lieu de 110). Herbe 39,6 → 20,3 M triangles, image 50,4 → 29,3 M.
- Imposteurs d'arbres un peu plus tôt (seuil 0,08 → 0,1 de hauteur d'écran).
- `HandMotion` (Shared, 7 tests) : ressorts amortis pour l'inertie du regard et des déplacements, saut et atterrissage, pas en huit,
  respiration liée à l'endurance, poids par objet, sortie d'objet, rebond à l'impact et recul des armes.
- Captures : `-ab-rendu` (normal / sans herbe / sans ombres / sans arbres).

## Imposteurs d'arbres (2026-12-19)
- Mesure (ULTRA, biais de LOD 1,8) : les arbres de l'île étaient dessinés en pleine définition jusqu'à 1,4 km, soit 17 à 18 millions de triangles par image.
- `TreeImpostor` : au loin, chaque arbre devient deux panneaux croisés (couleur + relief + ombre interne), dessinés au lancement par un rastériseur logiciel à partir du maillage.
- Résultat mesuré : village 18,1 → 4,3 M triangles, forêt 17,3 → 6,2 M.
- Outils : F3 affiche appels de dessin, changements d'état et triangles ; captures `-diag-rendu` (inventaire et simulation des LOD) et `-qualite q:d`.
- GPU Resident Drawer essayé puis écarté : plantage natif au démarrage sur la machine de build.

## 4K + 60 i/s (2026-12-18)
- Mise à l'échelle : DLSS (NVIDIA RTX) en priorité, puis FSR 2, puis STP. Modules intégrés `com.unity.modules.nvidia` et `com.unity.modules.amd` ajoutés.
- Modes : NATIVE (DLAA), QUALITÉ 67 % (défaut), ÉQUILIBRÉE 58 %, PERFORMANCE 50 %. Biais de mip activé pour garder les textures nettes.
- Nouveau niveau de qualité ÉPIQUE 4K ; résolution max des ombres du soleil portée à 4096 (ULTRA était bridé à 2048).
- F3 : résolution de rendu, résolution de sortie et technique de mise à l'échelle.

## Versions antérieures
- Voir l'historique git et le README du dépôt de livraison.
