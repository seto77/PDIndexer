<!-- 261201Cl added -->
# Ricerca di fasi

![Ricerca di fasi](../assets/cap-it-manual/FormPhaseFinder.png)

La Ricerca di fasi cerca nel database (AMCSD e, facoltativamente, COD) i cristalli che spiegano i picchi di un profilo e li elenca a partire dal più probabile. Selezionando un candidato, le sue righe di diffrazione vengono sovrapposte al profilo, così da poterlo controllare prima di aggiungerlo all'elenco dei cristalli.

Si apre con il pulsante `Ricerca di fasi (K)` della barra degli strumenti della finestra principale oppure con `Ctrl+Shift+K`.

!!! note "Asse orizzontale"
    La ricerca usa i valori d, quindi la sorgente e la lunghezza d'onda (l'angolo di diffrazione per EDX, la lunghezza di volo per TOF, ecc.) devono essere impostate correttamente. Controllarle in [Parametri del profilo](4-profile-parameter.md).

## Procedura di base

1. Selezionare un profilo nella finestra principale.
2. Premere `Cerca`. I picchi vengono rilevati automaticamente (cerchi rossi) e i candidati elencati. La prima volta la preparazione del database richiede un po' di tempo.
3. Selezionare un candidato per mostrarne le righe sul profilo.
4. Premere `▸` a sinistra di un nome per aprire le voci della fase (autori, temperature, pressioni e composizioni diversi). Selezionare una voce per mostrare le righe con i suoi parametri di cella.
5. Premere `Aggiungi all'elenco dei cristalli` per aggiungere il candidato selezionato all'elenco dei cristalli. Prima di allora l'elenco non cambia.

## Picchi per la ricerca

| Impostazione | Descrizione |
| --- | --- |
| `Automatico` | Rileva i picchi automaticamente, a partire dai più intensi. Il numero dipende da `Sensibilità` (fino a 8, 14 e 24 con bassa, media e alta). |
| `Manuale` | Premere `Scegli sul profilo` e scegliere i picchi sul profilo. Basta anche un solo picco. |
| `Copia i picchi automatici` | Copia i picchi rilevati automaticamente nella selezione manuale, per modificarli prima della ricerca. |
| `Escludi i picchi dei cristalli spuntati (N)` | Non usa i picchi spiegati dai cristalli spuntati nell'elenco dei cristalli ([Trovare la fase successiva](#next)). Compare solo se è spuntato un cristallo con atomi. |

Nella selezione manuale si usano le operazioni seguenti. Premere `Esc` per terminare.

| Operazione | Funzione |
| --- | --- |
| `Ctrl`+clic o doppio clic | Aggiungere un picco (si aggancia al massimo vicino, tranne con `Alt` premuto) |
| Clic | Selezionare un picco |
| `Ctrl`+clic destro | Eliminare un picco |

Dopo la prima ricerca, il risultato si aggiorna automaticamente a ogni picco scelto.

## Elementi

`Elementi...` apre la tavola periodica. Scegliere gli elementi che devono essere presenti (blu) e quelli che non devono esserlo (rosso) e premere `OK`. Se gli elementi del campione sono noti, indicarli riduce molto i candidati. Per ammettere, ad esempio, solo Si e O, impostare tutti gli elementi su rosso e riportare Si e O su giallo.

## Opzioni

| Opzione | Descrizione |
| --- | --- |
| `Tolleranza su d` | Un valore d osservato corrisponde a uno del database quando la differenza relativa è entro questa tolleranza. Il valore predefinito è 0,5 %. |
| `Scalatura del reticolo` | Per campioni con reticolo contratto o espanso (alta pressione, alta temperatura, ecc.), tutti i valori d di un candidato sono scalati dello stesso rapporto. Un intervallo maggiore aumenta anche le corrispondenze casuali. |
| `Sensibilità` | Una sensibilità maggiore rileva picchi più deboli. |
| `Confronta le righe dei candidati con il profilo` | Usa le intensità, oltre alle posizioni delle righe, per ordinare i candidati (solo per profili in 2θ con raggi X monocromatici). Disattivare se le intensità non sono affidabili, ad es. con forte tessitura. |
| `Cerca di nuovo a ogni modifica` | Dopo la prima ricerca, ripete automaticamente la ricerca a ogni modifica di picchi, elementi, ecc. |
| `Cerca anche in COD` | Cerca in COD (circa 500 000 voci) oltre che in AMCSD. Viene scaricato senza chiedere se manca o non è aggiornato, e caricato al primo uso dopo ogni avvio; entrambe le operazioni richiedono tempo (`Interrompi` non interrompe lo scaricamento). COD contiene molti composti (anche organici) che spiegano solo una parte dei picchi e possono finire in alto per caso, quindi specificare gli elementi (ad es. escludere C). Il caricamento di COD richiede circa un minuto e usa circa 3 GB di memoria. |

## Tabella dei risultati

| Colonna | Descrizione |
| --- | --- |
| `Cristallo` | Le voci con lo stesso nome e gruppo spaziale sono raggruppate in una fase. Il numero di voci è indicato tra parentesi. |
| `Corrisp.` | Numero di picchi corrispondenti / numero di picchi usati nella ricerca. Il confronto è con le 16 righe più intense del candidato nell'intervallo misurato. |
| `Accordo` | Da 0 a 100. Quota delle altezze dei picchi usati che la fase spiega, meno le righe attese che mancano nel profilo. Le righe nascoste da altri picchi non sono penalizzate. |
| `Scarto` | Scarto quadratico medio delle differenze relative di d dei picchi corrispondenti. |
| `Scala` | Scala applicata al reticolo del candidato per adattarlo alla misura (se si usa `Scalatura del reticolo`). |

Le fasi molto meno probabili delle altre e le fasi dei cristalli spuntati (finché i loro picchi sono esclusi) sono normalmente nascoste. Con `Mostra altre N` vengono mostrate.

!!! warning "Significato dell'accordo"
    L'accordo non è una probabilità né una frazione di fase e non è confrontabile tra profili.

Quando si seleziona un candidato, i segni sul profilo hanno il significato seguente. Se i candidati non sono stati confrontati con il profilo (opzione disattivata, oppure EDX, TOF, neutroni, elettroni, ecc.), tutte le righe hanno un ◇ arancione, che ci sia o no un picco.

| Segno | Significato |
| --- | --- |
| ◇ arancione | C'è un picco corrispondente |
| ◇ grigio | Incerto (nascosto da altri picchi o debole) |
| × rosso | Più basso del previsto, o nessun picco |

## Trovare la fase successiva {#next}

In una miscela si possono escludere i picchi delle fasi già trovate e cercare la fase successiva con i picchi rimanenti.

1. Premere `Aggiungi all'elenco dei cristalli` per un candidato. `Escludi i picchi dei cristalli spuntati (N)` si attiva automaticamente (salvo che sia già stato modificato manualmente) e i segni dei picchi spiegati dalla fase diventano vuoti.
2. Vengono elencati i candidati per i picchi rimanenti. I picchi esclusi sono sostituiti dai successivi per intensità.
3. Aggiungere la fase trovata e ripetere finché non restano picchi non spiegati.

I picchi esclusi sono quelli spiegati dai **cristalli spuntati** dell'elenco. Anche una sostanza nota dall'inizio, come uno standard di pressione, può essere esclusa spuntandola nell'elenco. Togliere la spunta a un cristallo per recuperarne i picchi. Quanto meglio sono adattati i parametri di cella, tanto più esatta è l'esclusione dei picchi.

!!! tip "Se la seconda fase o le successive non vengono trovate"
    Nei campioni con molte righe sovrapposte (ad es. le rocce), la seconda fase e le successive possono non comparire in cima. Provare a indicare gli elementi, a scegliere solo i picchi non sovrapposti o ad aumentare `Sensibilità`.

## Come sono ordinati i candidati

Con `Confronta le righe dei candidati con il profilo` attivo, i candidati sono ordinati in base al punteggio seguente.

$$ \text{punteggio} = \frac{K}{n} + 2A - 0.25\,\frac{\delta}{t} $$

\(n\) è il numero di picchi usati, \(K\) il numero di picchi corrispondenti, \(A\) l'accordo (da 0 a 1), \(\delta\) lo scarto e \(t\) la tolleranza. Per l'accordo, le intensità del candidato sono moltiplicate per un fattore comune \(s\), scelto in modo da rendere massimo il valore seguente.

$$ A = \max_s \frac{\sum_p \min(H_p,\; s\,C_p) - 2\sum_j \max(0,\; 0.7\,s\,I_j - h_j - 3\sigma_j)}{\sum_p H_p} $$

\(H_p\) e \(C_p\) sono le altezze osservata e calcolata dei picchi usati. Quando i picchi dei cristalli spuntati sono esclusi, \(H_p\) è l'altezza che resta dopo aver sottratto il contributo di quei cristalli (\(h_j\) non cambia). \(I_j\), \(h_j\) e \(\sigma_j\) sono l'altezza calcolata di una riga del candidato, l'altezza osservata nella sua posizione e il rumore. Il secondo termine è la penalità per le righe attese che mancano. Altezze osservate maggiori, dovute a righe di altre fasi, non sono penalizzate, quindi il metodo è adatto alle miscele.

Se l'opzione è disattivata, i candidati sono ordinati per numero di picchi corrispondenti, scarto e a seconda che le righe corrispondenti siano o meno righe intense del candidato. Per EDX, TOF, neutroni ed elettroni contano solo il numero di picchi corrispondenti e lo scarto.

## Note

- Si possono confrontare solo profili misurati in 2θ con raggi X monocromatici. Per EDX, TOF, neutroni ed elettroni si usano solo le posizioni, confrontate con le 16 righe più intense per i raggi X.
- Il database contiene solo righe con d > 0,8 Å. I picchi con d minore non corrispondono ad alcun candidato; non includerli nella selezione manuale.
- Le fasi con la stessa struttura e reticoli simili (soluzioni solide, ecc.) possono essere difficili da distinguere. Considerare anche i parametri di cella e la composizione.
- Le fasi che non sono nel database non possono essere trovate.
- I candidati sono solo proposte. Confermarli, ad es., affinando i parametri di cella ([Fitting dei picchi di diffrazione](6-fitting-diffraction-peaks.md)) o con un'analisi Rietveld.
