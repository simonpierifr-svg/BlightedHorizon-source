# Demande du 1er janvier 2027, à faire après la destruction et l'histoire
Source Godot : ce dépôt, branche `godot` (chemin laissé vide par le joueur).
Faisable seulement sur le PC du joueur : pas d'Unreal ni de carte graphique sur le serveur.

Tu es l'équipe complète d'un studio : directeur artistique, développeur senior
Unreal Engine 5 (C++), level designer, animateur, sound designer et testeur.
Recrée TOUT mon jeu Godot sous Unreal Engine 5, du début à la fin, avec un
rendu photoréaliste visant le niveau visuel de Bodycam. FPS de survie avec
zombies, en forêt d'automne. Cible : RTX 5060 portable 8 Go, 60 images/s en
1440p avec DLSS Qualité (TSR en secours).

AUTONOMIE
- Fais toutes les phases à la suite, sans me demander de validation. Choisis
  la meilleure option et note tes choix dans DECISIONS.md.
- Si une étape bloque, essaie 3 solutions différentes, note le problème dans
  BLOCAGES.md, mets un remplacement provisoire et continue.
- Tiens PROGRESSION.md à jour : fait, en cours, reste à faire. Si la session
  s'arrête, relis-le et reprends exactement où tu en étais.
- Arrête-toi seulement pour : un achat, un compte ou mot de passe, accepter
  une licence, ou supprimer des fichiers hors du nouveau projet. Regroupe ces
  demandes et avance sur le reste en attendant.

RÈGLES
- Projet Godot en LECTURE SEULE. Projet Unreal dans un dossier séparé, avec
  Git et Git LFS, un commit par étape.
- Gameplay en C++, Blueprints pour les réglages. Pilote l'éditeur avec le MCP
  Unreal s'il est connecté, sinon avec des scripts Python.
- Assets gratuits à licence compatible uniquement. Source et licence dans
  ASSETS.md. Pas d'arbres, d'armes ou de personnages en formes simples, sauf
  remplacement provisoire signalé.

PHASES
1. AUDIT : outils installés, espace disque, lecture complète du projet Godot.
   Liste toutes les mécaniques dans MIGRATION.md. Aucune ne doit être oubliée.
2. BASE : projet UE5 C++, commandes, joueur, caméra, interactions, sauvegarde.
3. CAMP : Lumen, Nanite, Virtual Shadow Maps, soleil bas d'automne, brouillard
   léger, sol boueux, flaques réfléchissantes, tente, camion, feu, sacs de
   sable. Cette zone fixe la qualité de toute la carte.
4. ARMES : toutes celles du jeu, avec bras réalistes, inertie, recul, visée,
   rechargement, balistique, douilles et impacts selon la matière.
5. ZOMBIES : tous les types, peau et blessures réalistes, perception,
   déplacement, attaques, réactions aux impacts, ragdoll.
6. CARTE : forêt dense avec PCG, route, maison abandonnée avec intérieur, lac
   avec le plugin Water, ponton, barque. World Partition pour les performances.
7. SURVIE : inventaire, santé, butin, objectifs et toute autre mécanique de
   MIGRATION.md.
8. AMBIANCE : cycle jour/nuit, météo, sons spatialisés, pas selon le sol.
9. INTERFACE : menus, HUD discret, options graphiques, sonores et commandes.
   Flou de mouvement et secousses désactivables.
10. FINITION : performances, niveaux de qualité, bugs, version .exe Windows.

VÉRIFICATION AVANT DE PASSER À LA PHASE SUIVANTE
- Le projet compile, zéro erreur dans le journal, le jeu se lance.
- Teste réellement chaque mécanique ajoutée.
- Captures à positions fixes : regarde-les et note-les sur 10 face à une vraie
  photo. Sous 8, corrige, 3 passes maximum, puis note ce qui manque.
- Mesure avec stat unit et stat gpu, et surveille la mémoire vidéo.
- Ne déclare jamais terminé ce qui n'a pas été testé.

À LA FIN
Donne-moi le .exe, les captures de chaque zone, les images/s mesurées, les
mécaniques reprises et la liste honnête de ce qui reste imparfait.

Commence maintenant par la phase 1 et enchaîne jusqu'à la phase 10.
