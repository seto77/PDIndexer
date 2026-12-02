<!-- 260601Cl: migrated from legacy docx + yseto.net web manual -->
# Profili di diffrazione

Questa pagina descrive i "dati di profilo" stessi (il set di dati misurato) che PDIndexer gestisce, e come caricarli, visualizzarli ed esportarli. Le elaborazioni applicate dopo il caricamento — smoothing, sottrazione del fondo e così via — vengono eseguite nella finestra [Parametri del profilo](4-profile-parameter.md). Per l'elenco completo delle estensioni di file supportate, vedere [Formati di file](appendix/file-formats.md).

![Finestra principale di PDIndexer con un profilo al centro e le liste dei profili e dei cristalli a destra.](../assets/cap-it-auto/FormMain.png)

## Che cos'è un profilo

Un profilo è un set di dati unidimensionale di tipo "asse orizzontale vs. intensità" ottenuto da una misura di diffrazione da polveri. L'asse orizzontale è espresso in uno dei modi seguenti, a seconda della geometria di misura:

- \( 2\theta \) (angolo di diffrazione) per la diffrazione a dispersione angolare (diffrazione di raggi X ordinaria)
- Energia per le misure a dispersione di energia (raggi X bianchi, rivelazione SSD)
- Tempo di volo per il metodo dei neutroni a tempo di volo (TOF)
- In ogni caso, i dati possono anche essere gestiti internamente dopo la conversione nella distanza interplanare (valore d) \( d \) o nel vettore di scattering \( q \)

L'asse verticale è l'intensità di diffrazione, che può essere mostrata come `Conteggi grezzi` o come conteggi divisi per il tempo di esposizione in secondi (`Conteggi per passo (CPS)`), su scala lineare o logaritmica (vedere `Asse verticale` nella pagina [Finestra principale](1-main-window.md)). L'asse dell'energia dei neutroni non è attualmente disponibile perché la conversione non è corretta. Utilizzare TOF o d.

## Formati di input supportati

`File` ▸ `Leggi profilo/i` carica il formato nativo di PDIndexer, così come l'output di altri programmi e i formati di testo generici.

| Estensione | Contenuto |
| --- | --- |
| `pdi` / `pdi2` | Formato di profilo nativo di PDIndexer (include le impostazioni degli assi e le informazioni di elaborazione) |
| `csv` | Output di WinPIP (separato da virgole) |
| `chi` | Output di Fit2D |
| `tsv` | Testo separato da tabulazioni |
| `ras` | Formato Rigaku (RAS) |
| `nxs` | Formato NeXus |
| `npd` / `xbm` / `rpt` (`rpf`) | Dati grezzi SSD (rivelatore a stato solido) |
| Altro testo | Qualsiasi testo a due colonne angolo (o valore d)–intensità è generalmente leggibile |

!!! note "Lettura di testo generico"
    I file memorizzati come testo angolo–intensità possono di solito essere letti anche se non appartengono a uno dei formati standard sopra elencati. Se il tipo di asse orizzontale o la lunghezza d'onda/energia non possono essere determinati, specificarli nella finestra di dialogo `Convertitore di dati` descritta di seguito.

La specifica dettagliata di ciascun formato è raccolta in [Formati di file](appendix/file-formats.md).

## Come caricare

I profili possono essere caricati in diversi modi.

- **Menu** — `File` ▸ `Leggi profilo/i`. È possibile selezionare più file contemporaneamente.
- **Trascinamento (drag and drop)** — Trascinare i file da Esplora file sulla finestra principale.
- **Watch Clipboard** — Quando `Opzioni` ▸ `Monitora appunti` è abilitato, i profili/cristalli copiati da altre applicazioni (ad es. IPAnalyzer o CSManager) vengono importati automaticamente.
- **Watch File** — Quando `Opzioni` ▸ `Monitora file` è abilitato e una cartella viene scelta con `Imposta la cartella da monitorare`, i file di profilo `pdi` appena creati in quella cartella vengono letti automaticamente. Questo è comodo per la visualizzazione in tempo reale durante una misura continua.

!!! tip "Allineare automaticamente l'asse orizzontale"
    Selezionando `Dopo la lettura del profilo, cambia l'asse orizzontale` la visualizzazione dell'asse orizzontale viene commutata per corrispondere al profilo appena caricato immediatamente dopo la sua lettura.

## Modalità Single Profile e Multi Profiles

Cambiare la modalità di visualizzazione con `Profilo singolo/multiplo` sul lato destro della finestra principale.

- `Profilo singolo` — Il caricamento di un nuovo profilo sostituisce i dati precedenti; viene mostrato un solo profilo alla volta.
- `Profili multipli` — I profili caricati vengono sovrapposti. Usare `Incremento di intensità per profilo` per sfalsare leggermente l'intensità di ciascun profilo, così da rendere più facile distinguere le diverse curve. Abilitando `Change automatically color` viene assegnato automaticamente un colore di disegno a ciascun profilo.

## Elenco di controllo dei profili

L'elenco `Profilo` sul lato destro della finestra principale mostra tutti i profili caricati.

- Solo i profili selezionati vengono disegnati nel visualizzatore centrale. Usare `Seleziona/Deseleziona tutto` per commutarli tutti insieme.
- Fare clic sulla colonna `Colore` per cambiare il colore di disegno di ciascun profilo.
- Riordinare le voci nell'elenco per regolare l'ordine di disegno della sovrapposizione.
- L'elenco è disabilitato nella modalità `Profilo singolo` e mostra più profili nella modalità `Profili multipli`.

Le impostazioni più dettagliate del profilo (nome, stile della linea, smoothing, sottrazione del fondo, correzione degli assi, operazioni sui profili e così via) vengono effettuate nella finestra [Parametri del profilo](4-profile-parameter.md), aperta selezionando la casella `Parametri profilo` sotto l'elenco.

## Finestra di dialogo Data Converter

Quando si carica un file di testo generico il cui tipo di asse orizzontale non può essere determinato, oppure dati grezzi SSD (a dispersione di energia), si apre la finestra di dialogo `Convertitore di dati` così da poter specificare l'asse orizzontale dei dati letti e i relativi parametri.

![Finestra di dialogo Data Converter con le impostazioni dell'asse orizzontale, il tempo di esposizione e le opzioni EDX.](../assets/cap-it-auto/FormDataConverter.png)

La finestra di dialogo imposta i seguenti elementi.

| Elemento | Contenuto |
| --- | --- |
| Impostazione dell'asse orizzontale | Specifica il tipo di asse orizzontale dei dati (lunghezza d'onda/energia dei raggi X, 2θ, lunghezza/angolo TOF dei neutroni, ecc.) e i parametri della sorgente corrispondenti. |
| `Tempo di esposizione (per passo)` | Tempo di esposizione (misura) per passo di dati, in secondi. Viene usato per la conversione in CPS; i valori ≤ 0 sono trattati come 1. |
| `Deconvoluzione` | La rimozione di Kα2 è stata spostata nel modulo [Parametri del profilo](4-profile-parameter.md). Per rimuoverla, selezionare Kα1 come sorgente di raggi X. |
| `Taglio a bassa energia` sotto `Per dati SSD` | Scarta il lato a bassa energia dello spettro EDX al di sotto della soglia (eV) indicata a destra. |

Quando il tipo di asse orizzontale è a dispersione di energia (raggi X bianchi, EDX), inserire i coefficienti di calibrazione dell'energia di `E = a₀ + a₁ n + a₂ n²` (E: energia in eV, n: numero di canale) per convertire i numeri di canale in energia. Fare clic su `OK` per applicare le impostazioni e convertire i dati, oppure su `Annulla` per interrompere l'importazione. Per `nxs`, i coefficienti si impostano separatamente per ciascun rivelatore. I coefficienti e la soglia di taglio a bassa energia sono riferiti agli eV, indipendentemente dall'unità visualizzata. Al nome di ogni profilo importato viene aggiunto il numero del rivelatore (ad esempio `ch00`).

È anche possibile ricavare i coefficienti per `nxs` da un file di testo con la cronologia delle calibrazioni. Premere `Cronologia calibrazioni…` e selezionare una voce. Il formato del file è mostrato di seguito. Nella colonna `Cronologia`, selezionare quale rivelatore della cronologia (`d1`, `d2`, …) corrisponde a ciascun rivelatore della misura (`ch00`, `ch01`, …). Inizialmente `d2` è assegnato a `ch00` e `d1` a `ch01`; la selezione viene ricordata. Il testo dopo `#` o `;` è un commento. Se anche una sola riga non è leggibile, l'intero file viene scartato.

```text
[May 2025]
a0_d1 = 12.0
a1_d1 = 40.15
a2_d1 = -7.2E-06
```

## Esportazione dei profili

- `File` ▸ `Salva profilo/i` — Salva tutti i profili caricati nel formato nativo `pdi2` di PDIndexer. Le impostazioni degli assi e le informazioni di elaborazione vengono conservate.
- `File` ▸ `Esporta il/i profilo/i selezionato/i` — Esporta i profili in uno dei formati seguenti:
  - `come file CSV (valori separati da virgola)` — Salva i profili spuntati come valori separati da virgole (X, Y), tutti insieme in un unico file oppure un file per profilo. Dopo aver scelto la destinazione, rispondere `Yes` per unirli o `No` per salvarli separatamente. X è la coordinata dell'asse orizzontale visualizzato. I numeri usano sempre `.` come separatore decimale, indipendentemente dalle impostazioni internazionali. Quando l'asse dell'intensità è logaritmico, si possono esportare le intensità in scala lineare (impostazione predefinita) oppure i valori visualizzati (log10). Se si salva un file per profilo, viene chiesta un'unica conferma prima di sovrascrivere i file con lo stesso nome.
  - `come file TSV (valori separati da tabulazione)` — Salva lo stesso contenuto con separatori di tabulazione.
  - `come file GSAS` — Scrive il profilo selezionato nel formato di dati GSAS (Rietveld). L'esportazione è possibile solo quando l'asse orizzontale è 2θ o TOF neutronico. L'intensità viene scritta in scala lineare e il TOF in µs. Se non sono disponibili errori misurati e almeno un punto ha intensità negativa, il file non viene scritto. Per i punti senza errore misurato, come errore viene scritto √I per i conteggi e √(I/T) per i CPS (T è il tempo di esposizione per passo).

!!! note "Salvataggio della figura"
    Per salvare la figura visualizzata invece dei dati di profilo, usare `File` ▸ `Copia negli appunti` o `File` ▸ `Salva come Metafile` (EMF). EMF è un formato vettoriale che può essere importato in PowerPoint e Word.
