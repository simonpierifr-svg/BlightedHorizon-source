# Dernier signal : le récit

## Avant la partie (ce qui s'est vraiment passé)
Vauclair, une île fermée. Jour 1 : premiers infectés. Jour 12 : la Garde coule les bateaux, « pour contenir ».
Jour 14 : elle réquisitionne Élise Varenne, opératrice radio du port, et lui fait lire un texte : « Venez au camp 4. Il y a du feu et de la place. »
Le texte passe ensuite en boucle, chaque soir, dans la radio et dans les haut-parleurs du camion. La voix appelle les habitants. Le bruit appelle les infectés.
Le camp 4 n'était pas un refuge. C'était un appât : pendant que toute la côte sud marchait vers le bruit, la Garde embarquait au nord. 212 noms sont inscrits au registre du camp.
Un caporal, Morel, lance la bande chaque soir. La ligne 4, qui alimente les haut-parleurs, a été remise en service au jour 16 par Sacha, à qui personne n'a dit à quoi elle servait.
Élise s'enfuit, comprend, et revient au jour 38 retirer le fusible. Sa propre voix se tait enfin. Elle est mordue cette nuit-là.

## Le joueur
Sacha Varenne, de la même fratrie qu'Élise, répare les lignes électriques de l'île. Élise lui a dit d'attendre : « Ne bouge pas, je viens te chercher. »
Sacha attend dans un poste de ligne et écoute la voix, tous les soirs. Au jour 38, plus rien. Au jour 41, Sacha sort.
Sacha porte deux fautes : avoir attendu, et avoir réparé la ligne. L'histoire lui demande de réparer autrement.
Les textes n'accordent jamais Sacha ; la voix enregistrée est une voix d'homme.

## Chapitres
| | Lieu, heure | Ce que fait le joueur | Ce qu'il apprend | Cinématique |
|---|---|---|---|---|
| Prologue. Jour 41 | Route, 19 h | Apprend à marcher, courir, tirer ; rejoint la maison des Varenne | La voix s'est tue il y a trois jours | « Jour 41 » : le lac, la route, le feu du camp |
| 1. La maison | Maison, 19 h 25 | Lit le mot d'Élise, monte prendre son récepteur, repousse une attaque | Élise a été réquisitionnée, elle ne reviendra pas ici | La maison éventrée, une lanterne allumée |
| 2. Le camp 4 | Sentier, ponton, camp, 20 h | Suit la voix jusqu'au camp, examine la radio, lit le registre | Le camp est vide, 212 noms. La radio n'est pas en panne : on l'a démontée avec soin | Le feu brûle encore, personne |
| 3. Le convoi | Route, 20 h 30 | Trouve le convoi, reprend la batterie, lit l'ordre, se dégage | L'ordre parle de « diffusion en boucle » : la voix était une bande | Les épaves, la balise qui clignote |
| 4. La colline | Falaise, colline, 21 h 30 | Suit une lumière, trouve l'abri d'Élise, écoute sa bande, prend le fusible | **Retournement** : le camp était l'appât, et c'est Élise qui a fait taire la radio | La lumière sur la falaise ; puis la bande (retour sur le camp, le convoi, Élise qui s'éloigne) |
| 5. Ta voix | Camp, 22 h 30, pluie | Revient, se prépare, rallume la radio, tient 100 s, court au ponton | Le bruit vide la côte : l'appât sert enfin à sauver quelqu'un | L'appel : « N'allez pas au camp 4 » ; la fusée du bateau |
| Épilogue. Canal 3 | Ponton, 23 h | (film) | Élise est sur la rive. Elle regarde partir la barque. Jour 43 : onze réponses sur le canal 3 | Le Vigilant, la rive, l'île |

## Ce que le récepteur capte en chemin
Canal 6, le canal d'enfance de Sacha et d'Élise : un relais répète les messages qu'elle lui a laissés et qui ne sont jamais arrivés (jours 15, 22, 31, 38). Elle passe de l'espoir au doute, puis à la honte, puis au calme.
Canal 3 : Morel, abandonné au quai nord par les siens. Il avoue, Sacha lui dit le nom de la voix. Pendant l'appel, Morel rallume la sirène du nord pour attirer les derniers infectés vers lui. Au jour 43, le quai nord ne répond pas.

## Les fils
- **La faute de Sacha.** « La ligne 4, c'est moi qui l'ai réparée. » Élise répond d'avance sur sa bande : « On ne savait pas, ni toi ni moi. » L'appel commence par cet aveu.
- **Morel.** L'ennemi a un nom, une peur et une dernière occasion.
- **La voix.** Au début elle guide. Au milieu on découvre qu'elle était enregistrée. À la fin Sacha la remplace par la sienne.
- **Le fusible.** Objet de quête banal, puis preuve : sans lui, plus personne n'était attiré au camp.
- **Élise.** Jamais en face. Un mot, un registre, une bande, une silhouette. Elle ne parle plus, elle n'attaque pas, elle reste sur la rive.
- **Le bruit.** Règle du jeu (les infectés entendent) et sujet de l'histoire.

## Règles d'écriture
Phrases courtes. Aucun pouvoir, aucun complot mondial : un ordre écrit, des gens laissés derrière. Personne n'explique ce que le joueur voit déjà.
À tout moment : un objectif en une phrase, un repère, un rappel après 60 s sans progrès. Aucune étape ne dépend d'un mur, d'un meuble ou d'un ennemi.

## Son
`theme_ouverture` ouvre, `theme_fin` ferme, `Tension` tient l'appel, `sirene` monte au nord. Toutes les paroles ont une voix française (`sons/voix/fr`), fabriquée par `jeu/outils/voix.py` : narration, Sacha, Élise, le capitaine du Vigilant, la ferme du Ruisseau, Morel, le greffe du camp, l'officier, un pêcheur, une mère. Voix de synthèse inventées ; aucune personne réelle n'est imitée.
Après tout changement d'une parole : relancer `repliques.gd`, puis `voix.py`.
