<!-- 261201Cl added -->
# Phasensuche

![Phasensuche](../assets/cap-de-manual/FormPhaseFinder.png)

Die Phasensuche durchsucht die Datenbank (AMCSD, auf Wunsch auch COD) nach Kristallen, die die Peaks eines Profils erklären, und listet sie beginnend mit dem wahrscheinlichsten auf. Wählt man einen Kandidaten aus, werden seine Beugungslinien über das Profil gelegt, sodass man ihn prüfen kann, bevor man ihn zur Kristallliste hinzufügt.

Das Fenster wird mit der Schaltfläche `Phasensuche (K)` in der Werkzeugleiste des Hauptfensters oder mit `Ctrl+Shift+K` geöffnet.

!!! note "Horizontale Achse"
    Die Suche verwendet d-Werte; Strahlungsart und Wellenlänge (bei EDX der Beugungswinkel, bei TOF die Flugstrecke usw.) müssen daher richtig eingestellt sein. Bitte unter [Profilparameter](4-profile-parameter.md) prüfen.

## Grundlegendes Vorgehen

1. Im Hauptfenster ein Profil auswählen.
2. `Suchen` drücken. Die Peaks werden automatisch gefunden (rote Kreise) und die Kandidaten aufgelistet. Beim ersten Mal dauert die Vorbereitung der Datenbank etwas.
3. Einen Kandidaten auswählen, um seine Beugungslinien im Profil anzuzeigen.
4. Mit `▸` links vom Namen werden die Einträge der Phase geöffnet (verschiedene Autoren, Temperaturen, Drücke und Zusammensetzungen). Wählt man einen Eintrag, werden die Linien für seine Gitterkonstanten angezeigt.
5. `Zur Kristallliste hinzufügen` fügt den ausgewählten Kandidaten zur Kristallliste hinzu. Vorher wird die Liste nicht geändert.

## Peaks für die Suche

| Einstellung | Beschreibung |
| --- | --- |
| `Automatisch` | Findet die Peaks automatisch, beginnend mit dem stärksten. Die Zahl hängt von `Empfindlichkeit` ab (bis zu 8, 14 und 24 bei niedrig, mittel und hoch). |
| `Manuell` | `Im Profil auswählen` drücken und Peaks im Profil auswählen. Schon ein einziger Peak genügt. |
| `Automatische Peaks kopieren` | Kopiert die automatisch gefundenen Peaks in die manuelle Auswahl, um sie vor der Suche zu bearbeiten. |
| `Peaks der markierten Kristalle (N) ausschließen` | Verwendet die Peaks nicht, die durch die in der Kristallliste markierten Kristalle erklärt werden ([Die nächste Phase finden](#next)). Erscheint nur, wenn ein Kristall mit Atomen markiert ist. |

Bei der manuellen Auswahl gelten die folgenden Bedienungen. Mit `Esc` wird sie beendet.

| Bedienung | Funktion |
| --- | --- |
| `Ctrl`+Klick oder Doppelklick | Peak hinzufügen (rastet am nahen Maximum ein, außer bei gedrückter `Alt`-Taste) |
| Klick | Peak auswählen |
| `Ctrl`+Rechtsklick | Peak löschen |

Nach der ersten Suche wird das Ergebnis bei jedem ausgewählten Peak automatisch aktualisiert.

## Elemente

`Elemente...` öffnet das Periodensystem. Elemente, die enthalten sein müssen (blau), und solche, die nicht enthalten sein dürfen (rot), auswählen und `OK` drücken. Sind die Elemente der Probe bekannt, verringert ihre Angabe die Zahl der Kandidaten erheblich. Um z. B. nur Si und O zuzulassen, alle Elemente auf rot und dann Si und O wieder auf gelb setzen.

## Optionen

| Option | Beschreibung |
| --- | --- |
| `Toleranz der d-Werte` | Ein gemessener d-Wert passt zu einem der Datenbank, wenn die relative Differenz innerhalb dieser Toleranz liegt. Standard ist 0,5 %. |
| `Gitterskalierung` | Für Proben mit gestauchtem oder gedehntem Gitter (hoher Druck, hohe Temperatur usw.) werden alle d-Werte eines Kandidaten im gleichen Verhältnis skaliert. Ein größerer Bereich führt auch zu mehr zufälligen Treffern. |
| `Empfindlichkeit` | Bei höherer Empfindlichkeit werden auch schwächere Peaks gefunden. |
| `Linien der Kandidaten mit dem Profil vergleichen` | Verwendet für die Rangfolge neben den Positionen auch die Intensitäten der Linien (nur für 2θ-Profile mit monochromatischer Röntgenstrahlung). Ausschalten, wenn die Intensitäten unzuverlässig sind, z. B. bei starker Textur. |
| `Bei jeder Änderung automatisch suchen` | Nach der ersten Suche wird bei jeder Änderung der Peaks, Elemente usw. automatisch neu gesucht. |
| `Auch COD durchsuchen` | Durchsucht zusätzlich zu AMCSD auch COD (etwa 500 000 Einträge). Fehlt COD oder ist es nicht aktuell, wird es ohne Rückfrage heruntergeladen; geladen wird es bei der ersten Verwendung nach jedem Start. Beides dauert eine Weile (`Stopp` bricht das Herunterladen nicht ab). COD enthält viele Verbindungen (auch organische), die nur einen Teil der Peaks erklären und zufällig weit oben stehen können; geben Sie daher die Elemente an (z. B. C ausschließen). Das Laden von COD dauert etwa eine Minute und belegt etwa 3 GB Arbeitsspeicher. |

## Ergebnistabelle

| Spalte | Beschreibung |
| --- | --- |
| `Kristall` | Einträge mit gleichem Namen und gleicher Raumgruppe werden zu einer Phase zusammengefasst. Die Zahl der Einträge steht in Klammern. |
| `Treffer` | Zahl der passenden Peaks / Zahl der für die Suche verwendeten Peaks. Verglichen wird mit den 16 stärksten Linien des Kandidaten im Messbereich. |
| `Übereinst.` | 0 bis 100. Anteil der Höhen der verwendeten Peaks, den die Phase erklärt, abzüglich der erwarteten Linien, die im Profil fehlen. Linien, die von anderen Peaks verdeckt werden, zählen nicht negativ. |
| `Abweich.` | Quadratisches Mittel der relativen d-Wert-Differenzen der passenden Peaks. |
| `Skal.` | Skalierung des Kandidatengitters zur Anpassung an die Messung (wenn `Gitterskalierung` verwendet wird). |

Phasen, die deutlich weniger wahrscheinlich sind als die übrigen, und die Phasen der markierten Kristalle (solange deren Peaks ausgeschlossen werden) sind normalerweise ausgeblendet. Mit `N weitere anzeigen` werden sie angezeigt.

!!! warning "Bedeutung der Übereinstimmung"
    Die Übereinstimmung ist weder eine Wahrscheinlichkeit noch ein Phasenanteil und nicht zwischen Profilen vergleichbar.

Wird ein Kandidat ausgewählt, haben die Zeichen im Profil die folgende Bedeutung. Wurden die Kandidaten nicht mit dem Profil verglichen (Option ausgeschaltet oder EDX, TOF, Neutronen, Elektronen usw.), erhalten alle Linien ein oranges ◇, unabhängig davon, ob ein Peak vorhanden ist.

| Zeichen | Bedeutung |
| --- | --- |
| Orange ◇ | Ein entsprechender Peak ist vorhanden |
| Graue ◇ | Unklar (von anderen Peaks verdeckt oder schwach) |
| Rotes × | Niedriger als erwartet oder kein Peak |

## Die nächste Phase finden {#next}

Bei einem Gemisch können die Peaks der bereits gefundenen Phasen ausgeschlossen und mit den übrigen Peaks die nächste Phase gesucht werden.

1. Einen Kandidaten mit `Zur Kristallliste hinzufügen` übernehmen. `Peaks der markierten Kristalle (N) ausschließen` wird automatisch eingeschaltet (sofern Sie es nicht schon selbst umgeschaltet haben), und die Marken der durch die Phase erklärten Peaks werden hohl.
2. Die Kandidaten für die übrigen Peaks werden aufgelistet. Anstelle der ausgeschlossenen Peaks werden die nächststärkeren verwendet.
3. Die gefundene Phase hinzufügen und dies wiederholen, bis kein unerklärter Peak übrig bleibt.

Ausgeschlossen werden die Peaks, die durch die **markierten Kristalle** der Kristallliste erklärt werden. Auch von Anfang an bekannte Stoffe, etwa ein Druckstandard, lassen sich ausschließen, indem man sie in der Kristallliste markiert. Wird die Markierung entfernt, sind die Peaks wieder verfügbar. Je besser die Gitterkonstanten angepasst sind, desto genauer werden die Peaks ausgeschlossen.

!!! tip "Wenn die zweite oder eine weitere Phase nicht gefunden wird"
    Bei Proben mit vielen überlappenden Linien (z. B. Gesteinen) stehen die zweite und weitere Phasen nicht immer oben. Es hilft, die Elemente anzugeben, nur nicht überlappende Peaks manuell auszuwählen oder `Empfindlichkeit` zu erhöhen.

## Rangfolge der Kandidaten

Ist `Linien der Kandidaten mit dem Profil vergleichen` eingeschaltet, werden die Kandidaten nach dem folgenden Wert sortiert.

$$ \text{Wert} = \frac{K}{n} + 2A - 0.25\,\frac{\delta}{t} $$

Dabei ist \(n\) die Zahl der verwendeten Peaks, \(K\) die Zahl der passenden Peaks, \(A\) die Übereinstimmung (0 bis 1), \(\delta\) die Abweichung und \(t\) die Toleranz. Für die Übereinstimmung werden die Intensitäten des Kandidaten mit einem gemeinsamen Faktor \(s\) multipliziert, der so gewählt wird, dass der folgende Wert maximal wird.

$$ A = \max_s \frac{\sum_p \min(H_p,\; s\,C_p) - 2\sum_j \max(0,\; 0.7\,s\,I_j - h_j - 3\sigma_j)}{\sum_p H_p} $$

\(H_p\) und \(C_p\) sind die gemessene und die berechnete Höhe der verwendeten Peaks. Solange die Peaks der markierten Kristalle ausgeschlossen werden, ist \(H_p\) die nach Abzug des Beitrags dieser Kristalle verbleibende Höhe (\(h_j\) bleibt unverändert). \(I_j\), \(h_j\) und \(\sigma_j\) sind die berechnete Höhe einer Linie des Kandidaten, die gemessene Höhe an ihrer Position und das Rauschen. Der zweite Term ist der Abzug für fehlende erwartete Linien. Größere gemessene Höhen durch Linien anderer Phasen führen zu keinem Abzug, sodass das Verfahren auch für Gemische geeignet ist.

Ist die Option ausgeschaltet, wird nach der Zahl der passenden Peaks, der Abweichung und danach sortiert, ob die passenden Linien zu den starken Linien des Kandidaten gehören. Bei EDX, TOF, Neutronen und Elektronen zählen nur die Zahl der passenden Peaks und die Abweichung.

## Hinweise

- Verglichen werden können nur 2θ-Profile mit monochromatischer Röntgenstrahlung. Bei EDX, TOF, Neutronen und Elektronen werden nur die Positionen verwendet und mit den 16 für Röntgenstrahlung stärksten Linien verglichen.
- Die Datenbank enthält nur Linien mit d > 0,8 Å. Peaks mit kleineren d-Werten passen zu keinem Kandidaten; bitte nicht manuell auswählen.
- Phasen mit gleicher Struktur und ähnlichem Gitter (Mischkristalle usw.) sind oft schwer zu unterscheiden. Bitte auch Gitterkonstanten und Zusammensetzung berücksichtigen.
- Phasen, die nicht in der Datenbank stehen, können nicht gefunden werden.
- Die Kandidaten sind nur Vorschläge. Bitte z. B. durch Verfeinern der Gitterkonstanten ([Anpassung der Beugungspeaks](6-fitting-diffraction-peaks.md)) oder eine Rietveld-Analyse bestätigen.
