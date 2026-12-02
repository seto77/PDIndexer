<!-- 261201Cl added -->
# Recherche de phases

![Recherche de phases](../assets/cap-fr-manual/FormPhaseFinder.png)

La Recherche de phases cherche dans la base de données (AMCSD et, au choix, COD) les cristaux qui expliquent les pics d'un profil, et les présente du plus vraisemblable au moins vraisemblable. Lorsqu'on sélectionne un candidat, ses raies de diffraction sont superposées au profil, ce qui permet de le vérifier avant de l'ajouter à la liste des cristaux.

On l'ouvre avec le bouton `Recherche de phases (K)` de la barre d'outils de la fenêtre principale, ou avec `Ctrl+Shift+K`.

!!! note "Axe horizontal"
    La recherche utilise les distances d : la source et la longueur d'onde (l'angle de diffraction en EDX, la longueur de vol en TOF, etc.) doivent être réglées correctement. Vérifiez-les dans [Paramètres du profil](4-profile-parameter.md).

## Procédure de base

1. Sélectionnez un profil dans la fenêtre principale.
2. Cliquez sur `Rechercher`. Les pics sont détectés automatiquement (cercles rouges) et les candidats sont listés. La première fois, la préparation de la base de données prend un certain temps.
3. Sélectionnez un candidat pour afficher ses raies sur le profil.
4. Cliquez sur `▸` à gauche d'un nom pour ouvrir les entrées de la phase (auteurs, températures, pressions et compositions différents). Sélectionnez une entrée pour afficher les raies correspondant à ses paramètres de maille.
5. Cliquez sur `Ajouter à la liste des cristaux` pour ajouter le candidat sélectionné à la liste des cristaux. La liste n'est pas modifiée avant.

## Pics utilisés pour la recherche

| Réglage | Description |
| --- | --- |
| `Automatique` | Détecte les pics automatiquement, du plus fort au plus faible. Leur nombre dépend de `Sensibilité` (jusqu'à 8, 14 et 24 pour faible, moyenne et élevée). |
| `Manuel` | Cliquez sur `Choisir sur le profil` et choisissez les pics sur le profil. Un seul pic suffit. |
| `Copier les pics automatiques` | Copie les pics détectés automatiquement dans la sélection manuelle, pour les modifier avant la recherche. |
| `Exclure les pics des cristaux cochés (N)` | N'utilise pas les pics expliqués par les cristaux cochés dans la liste des cristaux ([Trouver la phase suivante](#next)). N'apparaît que si un cristal contenant des atomes est coché. |

Les opérations de la sélection manuelle sont les suivantes. Appuyez sur `Esc` pour terminer.

| Opération | Fonction |
| --- | --- |
| `Ctrl`+clic ou double-clic | Ajouter un pic (aligné sur le sommet voisin, sauf si `Alt` est enfoncée) |
| Clic | Sélectionner un pic |
| `Ctrl`+clic droit | Supprimer un pic |

Après la première recherche, le résultat est mis à jour automatiquement à chaque pic choisi.

## Éléments

`Éléments...` ouvre le tableau périodique. Choisissez les éléments qui doivent être présents (bleu) et ceux qui doivent être absents (rouge), puis cliquez sur `OK`. Si les éléments de l'échantillon sont connus, les indiquer réduit beaucoup le nombre de candidats. Pour n'autoriser par exemple que Si et O, mettez tous les éléments en rouge, puis remettez Si et O en jaune.

## Options

| Option | Description |
| --- | --- |
| `Tolérance sur d` | Une distance d observée concorde avec une distance de la base si leur écart relatif est inférieur à cette tolérance. La valeur par défaut est 0,5 %. |
| `Dilatation de la maille` | Pour les échantillons dont la maille est contractée ou dilatée (haute pression, haute température, etc.), toutes les distances d d'un candidat sont multipliées par un même rapport. Une plage plus large augmente aussi les concordances fortuites. |
| `Sensibilité` | Une sensibilité plus élevée détecte des pics plus faibles. |
| `Comparer les raies des candidats au profil` | Utilise les intensités, en plus des positions des raies, pour classer les candidats (profils mesurés en 2θ aux rayons X monochromatiques seulement). À désactiver si les intensités ne sont pas fiables, par exemple en cas de forte texture. |
| `Rechercher à chaque modification` | Après la première recherche, relance automatiquement la recherche à chaque modification des pics, des éléments, etc. |
| `Rechercher aussi dans COD` | Recherche aussi dans COD (environ 500 000 entrées), en plus d'AMCSD. La base est téléchargée sans confirmation si elle manque ou n'est pas à jour, et chargée à la première utilisation après chaque démarrage ; les deux prennent du temps (`Arrêter` n'interrompt pas le téléchargement). COD contient de nombreux composés (dont des composés organiques) qui n'expliquent qu'une partie des pics et peuvent se classer haut par hasard ; indiquez donc les éléments (p. ex. exclure C). Le chargement de COD prend environ une minute et utilise environ 3 Go de mémoire. |

## Tableau des résultats

| Colonne | Description |
| --- | --- |
| `Cristal` | Les entrées de même nom et de même groupe d'espace sont regroupées en une phase. Le nombre d'entrées est indiqué entre parenthèses. |
| `Coïnc.` | Nombre de pics concordants / nombre de pics utilisés pour la recherche. La comparaison porte sur les 16 raies les plus fortes du candidat dans la plage mesurée. |
| `Concord.` | 0 à 100. Part des hauteurs des pics utilisés que la phase explique, moins les raies attendues qui manquent dans le profil. Les raies masquées par d'autres pics ne sont pas pénalisées. |
| `Écart` | Écart quadratique moyen relatif sur d des pics concordants. |
| `Dilat.` | Dilatation de la maille du candidat pour l'ajuster à la mesure (si `Dilatation de la maille` est utilisée). |

Les phases bien moins probables que les autres, ainsi que celles des cristaux cochés (tant que leurs pics sont exclus), sont normalement masquées. `Afficher N autres` permet de les afficher.

!!! warning "Signification de la concordance"
    La concordance n'est ni une probabilité ni une proportion de phase, et ne peut pas être comparée entre profils.

Lorsqu'un candidat est sélectionné, les marques sur le profil ont la signification suivante. Si les candidats n'ont pas été comparés au profil (option désactivée, ou EDX, TOF, neutrons, électrons, etc.), toutes les raies portent un ◇ orange, qu'il y ait un pic ou non.

| Marque | Signification |
| --- | --- |
| ◇ orange | Un pic correspondant existe |
| ◇ grise | Indécis (masquée par d'autres pics, ou faible) |
| × rouge | Plus bas que prévu, ou pas de pic |

## Trouver la phase suivante {#next}

Dans un mélange, on peut exclure les pics des phases déjà trouvées et chercher la phase suivante avec les pics restants.

1. Cliquez sur `Ajouter à la liste des cristaux` pour un candidat. `Exclure les pics des cristaux cochés (N)` est activé automatiquement (sauf si vous l'avez déjà basculé vous-même), et les marques des pics expliqués par cette phase deviennent creuses.
2. Les candidats pour les pics restants sont listés. Les pics exclus sont remplacés par les pics suivants en intensité.
3. Ajoutez la phase trouvée et recommencez jusqu'à ce qu'il ne reste plus de pic inexpliqué.

Les pics exclus sont ceux qu'expliquent les **cristaux cochés** de la liste des cristaux. Une substance connue dès le départ, comme un étalon de pression, peut être exclue en la cochant dans la liste. Décochez un cristal pour retrouver ses pics. Plus ses paramètres de maille sont ajustés, plus ses pics sont exclus exactement.

!!! tip "Si la deuxième phase ou les suivantes ne sont pas trouvées"
    Dans les échantillons dont beaucoup de raies se superposent (roches, par exemple), la deuxième phase et les suivantes n'arrivent pas toujours en tête. Essayez d'indiquer les éléments, de ne choisir que les pics isolés, ou d'augmenter `Sensibilité`.

## Classement des candidats

Lorsque `Comparer les raies des candidats au profil` est activé, les candidats sont classés selon le score suivant.

$$ \text{score} = \frac{K}{n} + 2A - 0.25\,\frac{\delta}{t} $$

\(n\) est le nombre de pics utilisés, \(K\) le nombre de pics concordants, \(A\) la concordance (0 à 1), \(\delta\) l'écart et \(t\) la tolérance. Pour la concordance, les intensités du candidat sont multipliées par un facteur commun \(s\), choisi pour maximiser la valeur suivante.

$$ A = \max_s \frac{\sum_p \min(H_p,\; s\,C_p) - 2\sum_j \max(0,\; 0.7\,s\,I_j - h_j - 3\sigma_j)}{\sum_p H_p} $$

\(H_p\) et \(C_p\) sont les hauteurs observée et calculée des pics utilisés. Tant que les pics des cristaux cochés sont exclus, \(H_p\) est la hauteur restante après soustraction de la contribution de ces cristaux (\(h_j\) est inchangé). \(I_j\), \(h_j\) et \(\sigma_j\) sont la hauteur calculée d'une raie du candidat, la hauteur observée à sa position et le bruit. Le second terme est la pénalité pour les raies attendues qui manquent. Une hauteur observée plus grande, due aux raies d'autres phases, n'est pas pénalisée : la méthode convient donc aux mélanges.

Lorsque l'option est désactivée, les candidats sont classés selon le nombre de pics concordants, l'écart, et selon que les raies concordantes sont ou non des raies fortes du candidat. En EDX, TOF, neutrons et électrons, seuls comptent le nombre de pics concordants et l'écart.

## Remarques

- Seuls les profils mesurés en 2θ aux rayons X monochromatiques peuvent être comparés. En EDX, TOF, neutrons et électrons, seules les positions sont utilisées, et comparées aux 16 raies les plus fortes pour les rayons X.
- La base de données ne contient que les raies de d > 0,8 Å. Les pics de d plus petit ne concordent avec aucun candidat ; ne les choisissez pas dans la sélection manuelle.
- Les phases de même structure et de mailles voisines (solutions solides, etc.) sont parfois difficiles à distinguer. Tenez compte aussi des paramètres de maille et de la composition.
- Les phases absentes de la base de données ne peuvent pas être trouvées.
- Les candidats ne sont que des propositions. Confirmez-les, par exemple en affinant les paramètres de maille ([Ajustement des pics de diffraction](6-fitting-diffraction-peaks.md)) ou par une analyse Rietveld.
