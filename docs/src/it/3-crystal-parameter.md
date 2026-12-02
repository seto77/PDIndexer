<!-- 260601Cl: migrated from legacy docx + yseto.net web manual -->
# Parametri del cristallo

Facendo clic sull'icona `Parametri del cristallo` nella barra degli strumenti della finestra principale si apre la sotto-finestra mostrata di seguito. Qui si imposta di quali cristalli visualizzare i picchi di diffrazione e come tali picchi vengono disegnati. Nella parte inferiore della finestra è integrato un database di cristalli per cercare e importare strutture.

![La finestra Parametri del cristallo](../assets/cap-it-auto/FormCrystal.png)

La finestra è divisa in quattro aree principali.

| Area | Scopo |
| --- | --- |
| `Opzioni dei picchi di diffrazione` | Come vengono visualizzate le linee di diffrazione |
| `Elenco cristalli` | Una checklist di cristalli condivisa con la finestra principale |
| `Informazioni sul cristallo` | Parametri dettagliati per il cristallo selezionato (a schede) |
| `Database dei cristalli` | Ricerca e importazione basate su AMCSD |

---

## Diffraction Peak Option

Configura la visualizzazione delle linee di diffrazione.

### Show peaks over profiles

Seleziona se le linee di diffrazione vengono disegnate sovrapposte ai dati del profilo.

### Calculate intensity ratio {#calculate-intensity-ratio}

Seleziona se le intensità di diffrazione (i loro rapporti) vengono calcolate a partire dai dati strutturali.

!!! note
    Se le posizioni atomiche non sono state inserite, le intensità non vengono calcolate indipendentemente dallo stato della casella. Vedi la [scheda Info atomi](#atom-info-tab) per l'inserimento dei dati atomici.

### Scalable intensity

Seleziona se tutte le linee di diffrazione possono essere scalate globalmente senza modificare i loro rapporti di intensità relativi.

### Show peaks under profile

Seleziona se i picchi di diffrazione vengono disegnati sotto il profilo.

#### Peak height

Imposta l'altezza, in pixel (`pixel`), dei picchi disegnati sotto il profilo.

### Combine peaks with identical d-spacings {#combine-identical-d}

Seleziona se le riflessioni con esattamente la stessa distanza d vengono disegnate come un'unica linea con le intensità sommate. È attivata per impostazione predefinita. L'elenco delle riflessioni è costruito con il gruppo puntuale, quindi le riflessioni non equivalenti cristallograficamente ma sempre sovrapposte in un diffrattogramma di polveri restano riflessioni distinte: ad esempio (hkl) e (−h−k−l) di un cristallo senza centro di simmetria, (120) e (210) nel gruppo puntuale 23, o (333) e (511) nel sistema cubico. Se la casella è selezionata, vengono disegnate come un'unica linea e sono mostrati tutti i loro indici (ad es. `1 1 1 + 1 1 -1`); deselezionandola vengono disegnate e adattate separatamente. Se `Combina i picchi adiacenti` è attivo con una soglia maggiore di 0, quell'opzione ha la precedenza e unisce anche queste riflessioni.

### Combine adjacent peaks

Seleziona se unire le intensità dei picchi che, pur essendo cristallograficamente non equivalenti, hanno valori di 2θ quasi identici o esattamente identici.

Ad esempio, nel sistema cubico i piani (333) e (115) sono non equivalenti ma hanno esattamente la stessa distanza interplanare (valore d), quindi si sovrappongono nell'osservazione. Selezionando questa casella è possibile visualizzarne l'intensità combinata.

| Elemento | Descrizione |
| --- | --- |
| `Soglia angolare` | Quanto devono essere vicini i picchi per essere uniti, espresso in gradi (`°`). |
| `Soglia di energia` | Per i dati a dispersione di energia, l'intervallo di unione espresso in energia (`eV`). |

!!! tip
    Il vecchio manuale indicava la soglia in ångström, ma la versione attuale la specifica in gradi (`°`) o in energia (`eV`) a seconda del tipo di asse orizzontale.

### Hide peaks below

Seleziona se rimuovere i picchi troppo deboli rispetto alla riflessione più intensa. Il valore di taglio è espresso come rapporto rispetto alla linea più intensa (`rel.%`).

### Show peak indices

Seleziona per quali cristalli etichettare gli indici delle linee di diffrazione (indici di Miller).

| Opzione | Destinazione |
| --- | --- |
| `tutti i cristalli spuntati` | Ogni cristallo selezionato |
| `solo il cristallo selezionato` | Solo il cristallo attualmente selezionato nell'elenco |

---

## Crystal List

![L'elenco dei cristalli](../assets/cap-it-auto/FormCrystal.splitContainer1.groupBox3.crystalControl.png)

Mostra le stesse informazioni dell'elenco dei cristalli nella finestra principale. I cristalli selezionati hanno le loro linee di diffrazione disegnate nella finestra principale. Ogni riga mostra una casella di controllo (`Spunta`), un colore di disegno (`Colore picco`) e il nome del cristallo (`Cristallo`).

### Pulsanti freccia su/giù (↑ / ↓)

Cambiano l'ordine dei cristalli.

!!! note
    L'elenco iniziale dei cristalli riserva il Flexible Crystal in cima e i dieci standard di pressione successivi (per l'equazione di stato, EOS); queste righe non possono essere riordinate. Vedi [Equazione di stato](5-equation-of-states.md) per i dettagli.

### Add

Aggiunge all'elenco, come nuova voce, il cristallo configurato nell'area Crystal Information a destra (descritta di seguito).

### Replace

Sostituisce il cristallo attualmente selezionato con quello configurato nell'area Crystal Information a destra.

### Delete

Rimuove dall'elenco il cristallo attualmente selezionato.

### Delete all

Rimuove dall'elenco tutti i cristalli non riservati (dopo una conferma).

---

## Crystal Information {#crystal-information}

![Il controllo Crystal Information](../assets/cap-it-auto/FormCrystal.splitContainer1.groupBox3.crystalControl.tabControl.tabPageBasicInfo.png)

Modifica e visualizza le informazioni dettagliate del cristallo selezionato su diverse schede. Le schede principali sono:

| Scheda | Contenuto |
| --- | --- |
| `Info base` | Parametri reticolari, sistema cristallino, gruppo spaziale e altre informazioni di base |
| `Info atomi` | Tipi di atomo, occupazioni, coordinate e fattori di temperatura |
| `Rif.` | Informazioni di riferimento sull'articolo di origine, sugli autori e così via |
| `EOS` | Impostazioni dell'equazione di stato per la compressione e l'espansione termica |

### Scheda Info base

Imposta informazioni di base come i parametri reticolari (a, b, c, α, β, γ), il sistema cristallino e il gruppo spaziale. La scelta di un gruppo spaziale vincola automaticamente i parametri reticolari modificabili e i gradi di libertà delle coordinate atomiche.

!!! tip
    Facendo clic con il tasto destro su un campo di parametro reticolare si apre un menu che ripristina i parametri reticolari ai valori all'avvio dell'applicazione (o al momento in cui la struttura è stata importata dal database). Ciò è utile quando si desidera tornare ai valori di riferimento originali dopo averli modificati tramite il fitting.

### Scheda Info atomi {#atom-info-tab}

![La scheda Info atomi](../assets/cap-it-auto/FormCrystal.splitContainer1.groupBox3.crystalControl.tabControl.tabPageAtom.png)

Imposta per ciascun atomo l'elemento, l'occupazione, le coordinate frazionarie e i fattori di temperatura isotropi/anisotropi. Quando qui vengono inserite le posizioni atomiche, le intensità di diffrazione possono essere calcolate tramite [Calculate intensity ratio](#calculate-intensity-ratio).

### Scheda Ref.

![La scheda Ref.](../assets/cap-it-auto/FormCrystal.splitContainer1.groupBox3.crystalControl.tabControl.tabPageReference.png)

Contiene le informazioni di riferimento, come il titolo dell'articolo, il nome della rivista e gli autori che sono la fonte della struttura cristallina. Le strutture importate dal database dei cristalli hanno queste informazioni compilate automaticamente.

### Scheda EOS

![La scheda EOS](../assets/cap-it-auto/FormCrystal.splitContainer1.groupBox3.crystalControl.tabControl.tabPageEOS.png)

Imposta l'equazione di stato (EOS) per ciascun cristallo, che governa il modo in cui i parametri reticolari cambiano con la pressione e la temperatura. I principali campi di input sono:

| Campo | Descrizione |
| --- | --- |
| `Use EOS` | Abilita il calcolo della pressione EOS per questo cristallo. |
| `T0` / `Temperatura` | Temperatura di riferimento / misurata. |
| `V0` | Volume di riferimento della cella elementare. |
| `K0`, `K'0` | Modulo di compressibilità isotermo e la sua derivata rispetto alla pressione. |
| Forma isoterma | `BM3` (Birch-Murnaghan del terzo ordine, predefinito) / `BM4` / `Vinet` / `AP2` / `Keane`. |
| Pressione termica | `Mie-Grüneisen` (predefinito; parametri \( \gamma_0, \theta_0, q \)) / `T-dependence K0&V0`. |

Vedi [Equazione di stato](5-equation-of-states.md) per le formule e le definizioni dei simboli.

---

## Crystal database

![Il database dei cristalli](../assets/cap-it-auto/FormCrystal.splitContainer1.groupBox4.crystalDatabaseControl.png)

Fornisce funzioni di ricerca e importazione per più di 20.000 strutture cristalline. Questo database è basato sull'American Mineralogist Crystal Structure Database (AMCSD).

!!! warning "Citation"
    Quando utilizzi questi dati cristallografici, leggi attentamente <http://rruff.geo.arizona.edu/AMS/amcsd.php> e assicurati di citare il seguente riferimento.

    > Downs, R.T. and Hall-Wallace, M. (2003) The American Mineralogist Crystal Structure Database. *American Mineralogist* **88**, 247-250.

### Tabella

Elenca i cristalli contenuti nel database. Se vengono inserite condizioni di ricerca, vengono mostrati solo i cristalli che le soddisfano.

Selezionando un qualsiasi cristallo nella tabella si trasferiscono le sue informazioni a [Crystal Information](#crystal-information). Per aggiungerlo all'elenco dei cristalli, premi il pulsante `Aggiungi` o `Sostituisci` nell'area Crystal List.

### Opzioni di ricerca

![Opzioni di ricerca](../assets/cap-it-auto/FormCrystal.splitContainer1.groupBox4.panel1.searchCrystalControl.png)

Inserisci le condizioni di ricerca. Dopo averle inserite, premi il pulsante `Cerca` o il tasto Invio. Ogni condizione può essere abilitata o disabilitata con la sua casella di controllo.

#### Name

Inserisci il nome del cristallo.

#### Elements

![Ricerca per elemento e parametri di cella](../assets/cap-it-auto/FormCrystal.splitContainer1.groupBox4.panel1.searchCrystalControl.flowLayoutPanel1.groupBoxCellParameter.png)

Premendo il pulsante `Tavola periodica` si apre una finestra separata in cui scegliere gli elementi da cercare. Ogni pulsante di elemento cambia il proprio stato ogni volta che lo si preme.

I pulsanti nella parte superiore della finestra cambiano lo stato di tutti gli elementi contemporaneamente.

| Pulsante | Significato |
| --- | --- |
| `may or not include` | L'elemento può essere presente o meno (rimuove tutti i vincoli sugli elementi). |
| `must include` | Deve includere (vengono mantenuti solo i cristalli che contengono tutti gli elementi specificati). |
| `must exclude` | Deve escludere (vengono rimossi i cristalli che contengono uno qualsiasi degli elementi specificati). |

!!! tip
    Selezionando `Ignora fattore di diffusione` è possibile eseguire la ricerca senza tenere conto dei fattori di scattering.

#### Reference

Inserisci il titolo dell'articolo, il nome della rivista o il nome dell'autore.

#### Crystal System

Cerca specificando il sistema cristallino.

#### Cell Params

Inserisci i parametri reticolari e la tolleranza consentita.

#### d-spacing

![Ricerca per distanza interplanare (valore d)](../assets/cap-it-auto/FormCrystal.splitContainer1.groupBox4.panel1.searchCrystalControl.flowLayoutPanel1.groupBoxDspacing.png)

Inserisci la distanza interplanare (valore d) di una riflessione intensa e la tolleranza consentita.

#### Density

![Ricerca per densità](../assets/cap-it-auto/FormCrystal.splitContainer1.groupBox4.panel1.searchCrystalControl.flowLayoutPanel1.groupBoxDensity.png)

Inserisci la densità e la tolleranza consentita.
