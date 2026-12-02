<!-- 260601Cl: migrated from legacy docx + yseto.net web manual -->
# Parametri del profilo

Facendo clic sull'icona `Parametri profilo (P)` nella finestra principale si apre questa sottofinestra. Qui si effettuano le impostazioni dettagliate per i profili caricati e si applicano vari trattamenti numerici.

![L'intera finestra Parametri del profilo](../assets/cap-it-auto/FormProfileSetting.png)

Il lato sinistro della finestra contiene la [Lista di controllo dei profili](#profile), mentre il lato destro è suddiviso in tre pagine a schede — [Elaborazione del profilo](#profile-processing), [Impostazione degli assi](#axis-setting) e [Operatore di profilo](#profile-operator). Ciascuna fase di elaborazione può essere attivata/disattivata con una casella di spunta e viene applicata in ordine dall'alto verso il basso.

!!! note
    Le impostazioni effettuate in questa finestra si riflettono in tempo reale sui profili nella [finestra principale](1-main-window.md). L'unità di visualizzazione dell'asse orizzontale si sceglie nella scheda `Asse orizzontale` della finestra principale. Per le impostazioni sul lato del cristallo, come le etichette degli indici delle linee di diffrazione, vedere [Crystal Parameter](3-crystal-parameter.md).

---

## Lista di controllo dei profili {#profile}

La lista sul lato sinistro della finestra mostra le stesse informazioni della Lista di controllo dei profili nella finestra principale. Selezionando un profilo nella lista, questo diventa l'oggetto delle elaborazioni e delle impostazioni sul lato destro della finestra.

| Voce | Descrizione |
| --- | --- |
| `↑` `↓` (pulsanti freccia su/giù) | Cambiano l'ordine dei profili nella lista. Selezionare più righe con `Ctrl` o `Shift` per spostarle insieme. È possibile spostarle anche con `Alt` + `↑` / `↓`. |
| `Elimina` | Elimina il profilo selezionato. Se il profilo da eliminare è usato come fondo per altri profili, la sottrazione del fondo per questi ultimi viene disattivata dopo la conferma. |
| `Elimina tutto` | Elimina tutti i profili. |

Nell'area `Proprietà di base` sotto la lista si modificano gli attributi di base del profilo selezionato.

| Voce | Descrizione |
| --- | --- |
| `Line color` | Fare clic per cambiare il colore di tracciamento del profilo selezionato. |
| `Line width` | Imposta lo spessore della linea del profilo (`pt`). |
| `Nome profilo` | Imposta il nome del profilo. |
| `Commento` | Un campo di commento a testo libero. |

---

## Elaborazione del profilo {#profile-processing}

Nella scheda `Elaborazione profilo` si applicano vari trattamenti numerici al profilo selezionato. Le fasi 1–7 possono essere abilitate indipendentemente con una casella di spunta, e quelle abilitate vengono applicate in ordine numerico.

### 1. Offset 2θ {#two-theta-offset}

![Pannello offset 2θ](../assets/cap-it-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelTwoThetaOffset.png)

`1. Offset 2θ (per diffrattometria a dispersione angolare)` corregge l'angolo dei dati a dispersione angolare. L'espressione di correzione è una funzione quadratica di \( \tan\theta \).

$$ \Delta(2\theta) = a_0 + a_1 \tan\theta + a_2 \tan^2\theta $$

Se il profilo contiene uno standard interno (un campione con parametri reticolari noti), premere il pulsante `Calibrazione con standard interno` e seguire i messaggi; i coefficienti della funzione quadratica vengono quindi determinati automaticamente. Nella finestra di dialogo di calibrazione, le posizioni dei picchi osservati vengono associate alle posizioni teoriche dei picchi dello standard e i coefficienti vengono adattati. Per la calibrazione, impostare l'asse orizzontale su 2θ in gradi alla lunghezza d'onda della misura. I coefficienti rimangono invariati se il numero di riflessioni spuntate è inferiore al numero di coefficienti, se il residuo non diminuisce o se i coefficienti in uso danno un residuo minore. La correzione è applicata al 2θ misurato (in gradi, alla lunghezza d'onda della misura) prima della conversione dell'asse orizzontale, quindi agisce anche con altri assi, come d, e altre unità. Lo spostamento dell'asse orizzontale viene aggiunto dopo. Se lo spostamento è attivo durante la calibrazione, i coefficienti vengono scelti in modo che le posizioni spostate coincidano con le linee dello standard (lo spostamento confluisce in a0).

![Finestra di dialogo di calibrazione 2θ](../assets/cap-it-auto/FormTwoThetaCalibration.png)

Il pulsante `Reimposta` ripristina i coefficienti di offset impostati.

!!! tip
    Come standard interni si usano comunemente materiali con parametri reticolari determinati con precisione, come Si o LaB₆. Dopo la calibrazione, i valori 2θ corretti vengono utilizzati direttamente in tutte le analisi successive.

### 2. Maschera e interpolazione {#mask}

![Pannello maschera e interpolazione](../assets/cap-it-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelMaskingMode.png)

`2. Maschera e interpolazione` maschera un intervallo angolare specificato (o un intervallo di energia) e interpola il profilo utilizzando le intensità esterne all'intervallo mascherato.

| Voce | Descrizione |
| --- | --- |
| `Imposta intervallo maschera` | Specifica l'intervallo dell'asse orizzontale da mascherare. |
| `Point No.` | Specifica il numero di punti finali (per ciascun lato) usati per l'interpolazione. |
| `Polynomial order` | Specifica il grado del polinomio usato per l'interpolazione. |
| `Salva intervalli maschera` / `Leggi intervalli di mascheratura` | Salva gli intervalli di mascheramento configurati in un file, oppure li rilegge. |
| `Elimina` / `Elimina tutto` | Elimina un singolo intervallo di mascheramento, oppure tutti. |

### 3. Smoothing {#smoothing}

![Pannello smoothing](../assets/cap-it-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelSmoothing.png)

`3. Lisciamento` applica lo smoothing al profilo selezionato. L'algoritmo di smoothing è il metodo `Savitzky-Golay`.

In questo metodo, per ciascuna posizione \(x\) di interesse, viene eseguito un adattamento ai minimi quadrati con un polinomio di grado `Order` sui dati entro \(\pm\) `Point No.` da quel punto, e il valore della funzione risultante \(F(x)\) viene adottato come nuova intensità in quella posizione \(x\).

!!! note
    Quando `Order` \(= 1\), lo smoothing di Savitzky–Golay è equivalente a una semplice media mobile. Aumentando `Order` si preservano meglio le forme dei picchi, mentre aumentando `Point No.` si rafforza lo smoothing.

### 4. Filtro passa-banda {#bandpass}

![Pannello filtro passa-banda](../assets/cap-it-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelBandPassFilter.png)

`4. Filtro passa-banda` usa una trasformata di Fourier (FFT) per tagliare le componenti al di sopra o al di sotto di frequenze specificate.

| Voce | Descrizione |
| --- | --- |
| `Taglia alte freq. oltre` | Rimuove le componenti con frequenza superiore al valore specificato (riduce il rumore ad alta frequenza). |
| `Taglia basse freq. sotto` | Rimuove le componenti con frequenza inferiore al valore specificato (rimuove un fondo che varia lentamente). |

### 5. Rimuovi Kα2 {#remove-ka2}

`5. Rimuovi Kα2 (se Kα1 è usata come sorgente di raggi X)`: se il profilo selezionato è stato misurato con raggi X in cui Kα1 e Kα2 non sono separati, ed è stato caricato specificando Kα1, spuntando questa opzione si rimuove l'intensità di diffrazione originata da Kα2.

!!! warning
    Questa elaborazione è efficace solo quando Kα1 è selezionato come sorgente di raggi X. Verificare e impostare l'unità dell'asse orizzontale e il tipo di radiazione nella scheda [Impostazione degli assi](#axis-setting).

### 6. Fondo {#background}

![Pannello sottrazione del fondo](../assets/cap-it-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelBackgroundSubtraction.png)

`6. Fondo` sottrae il fondo dal profilo. Esistono due metodi.

#### B-Spline curve

Premendo `Rilevamento auto.` si calcola e si sottrae automaticamente il fondo. Con `Point No.` si imposta il numero massimo di punti di controllo del fondo da ricercare automaticamente.

È inoltre possibile cambiare manualmente i punti di controllo. Trascinare con il mouse i punti di controllo tondi disegnati sulla finestra principale per creare una curva appropriata.

#### Reference

È possibile specificare un altro profilo come fondo per il profilo selezionato. Spuntando `Mostra profilo di fondo` si visualizza il profilo utilizzato come fondo. Solo i profili presenti nell'elenco possono essere usati come riferimento. All'apertura di un file `pdi2`, il fondo ricavato da un profilo di riferimento è disattivato. Selezionare di nuovo il profilo di riferimento.

!!! note
    La sottrazione del fondo (fase 6) è esclusa dall'applicazione in blocco eseguita dal pulsante `Applica a tutti i profili (senza impostazione del fondo)` descritto di seguito.

### 7. Normalizza intensità {#normalize}

![Pannello normalizza intensità](../assets/cap-it-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelNormarizeIntensity.png)

`7. Normalizza intensità` normalizza il profilo in modo che la `Media` o il `Massimo` su un intervallo dell'asse orizzontale specificato assuma un'intensità specificata.

| Voce | Descrizione |
| --- | --- |
| `Media` / `Massimo` | Sceglie se usare come riferimento la media o il massimo all'interno dell'intervallo. |
| `in the range` | Specifica l'intervallo dell'asse orizzontale di destinazione. |
| `to` | Specifica il valore di intensità di destinazione dopo la normalizzazione. |

### Pulsante Apply for all profiles {#apply-all}

Il pulsante `Applica a tutti i profili (senza impostazione del fondo)` applica in una sola volta le impostazioni delle fasi 1–7, **escludendo 6. Fondo**, a tutti i profili.

---

## Impostazione degli assi {#axis-setting}

Nella scheda `Impostazione assi` si reimpostano il tipo di asse orizzontale di origine, la lunghezza d'onda, l'angolo di take-off e il tempo di esposizione del profilo selezionato. L'unità di visualizzazione dell'asse orizzontale non si sceglie qui, ma nella scheda `Asse orizzontale` della finestra principale.

| Voce | Descrizione |
| --- | --- |
| `Impostazione asse orizzontale` | Imposta il tipo di asse orizzontale di origine, la lunghezza d'onda e l'angolo di take-off; `Cambia` li riscrive nel profilo selezionato. Con `Trasla` è anche possibile traslare l'intero asse orizzontale. La traslazione si somma nell'unità dell'asse visualizzato (in Å se è visualizzato d). Per i profili misurati in 2θ, correggere uno scostamento costante con a0 dell'[1. Offset 2θ](#two-theta-offset): si applica al 2θ misurato ed è quindi corretto su qualsiasi asse. La traslazione serve per i profili a cui l'offset 2θ non si applica (a dispersione di energia, TOF e altri). |
| `Exposure Time` | Imposta il tempo di esposizione (`sec.`) usato in modalità CPS (`(for CPS mode)`). |
| `Impostazione asse verticale` | Impostazioni relative all'asse verticale. |

!!! note
    Facendo clic su `Cambia`, il tipo di asse di origine, l'angolo di take-off, la lunghezza d'onda e il tempo di esposizione vengono riscritti nel profilo. A differenza della commutazione degli assi solo per la visualizzazione nella finestra principale, influisce sul modo in cui i dati stessi vengono interpretati. Poiché la lunghezza d'onda e l'angolo di take-off influenzano direttamente il calcolo delle posizioni delle linee di diffrazione, impostare i valori corretti. Qui è possibile correggere anche un'unità di input scelta per errore durante l'importazione (i valori misurati di X rimangono invariati).

---

## Operatore di profilo {#profile-operator}

Nella scheda `Operatore di profilo` si esegue la media di più profili e operazioni aritmetiche tra profili.

Dopo aver specificato i profili di destinazione per il calcolo e l'operazione che si desidera eseguire, premere il pulsante `Calcola`; il risultato viene aggiunto come nuovo profilo. Le operazioni utilizzano le intensità in scala lineare anche quando l'asse dell'intensità è logaritmico. Se per uno dei profili manca l'errore o se un punto è fuori dal suo intervallo di misura, anche l'errore del risultato è indeterminato (NaN) in quel punto.

| Modalità | Descrizione |
| --- | --- |
| `Media` | Esegue la media di più profili. |
| `Profilo e valore` | Opera tra un profilo e un valore scalare. |
| `Due profili` | Esegue un'operazione aritmetica (come l'addizione) tra due profili. |

Con `Nome di output del profilo` è possibile specificare il nome del profilo generato (il valore predefinito è `Result #01`).

!!! tip
    Questo può essere usato, ad esempio, per mediare più misurazioni al fine di migliorare il rapporto S/N, oppure per calcolare la differenza di due profili al fine di estrarre la variazione tra essi.
