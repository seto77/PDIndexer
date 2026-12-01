<!-- 260601Cl: migrated from legacy docx + yseto.net web manual -->
# Beugungspeak-Anpassung

Das Werkzeug `Reflexe anpassen (F)` passt die Peaks eines Beugungsprofils mit einer geeigneten Funktion an, leitet aus jeder Peakposition 2θ den Netzebenenabstand (d-Wert) ab und verfeinert die Gitterkonstanten mit der Methode der kleinsten Quadrate. Es wird über die Symbolleiste des Hauptfensters gestartet.

![Gesamtes Fenster der Peak-Anpassung](../assets/cap-de-auto/FormFitting.png)

## Grundlegender Arbeitsablauf

1. Wählen Sie in der Kristallliste den Zielkristall aus (im Multiprofil-Modus auch das Profil, mit dem Sie arbeiten möchten).
2. Ziehen Sie im Hauptfenster die Beugungslinien mit der Maus so, dass sie möglichst genau mit den gemessenen Peaks zusammenfallen.
3. Wählen Sie aus der Beugungspeak-Liste (einem Listenfeld mit Kontrollkästchen) die Indizes der Beugungslinien, die Sie anpassen möchten.
4. Sobald genügend unabhängige Indizes gewählt sind, damit die Berechnung der kleinsten Quadrate lösbar wird, erscheinen die wahrscheinlichsten Gitterkonstanten mit ihren Fehlern im Bereich `Optimierte Gitterkonstanten` unten rechts.
5. Drücken Sie `Auf den Kristall anwenden`, um die verfeinerten Gitterkonstanten in das Hauptprogramm zurückzuschreiben.

!!! note "Kristall prüfen und auswählen"
    Die Kristallliste spiegelt die des Hauptfensters wider. Damit die Anpassung wirksam wird, muss der Zielkristall sowohl angehakt als auch ausgewählt sein.

## Kristallliste

![Kristallliste](../assets/cap-de-auto/FormFitting.groupBox1.png)

Die Kristallliste oben links enthält dieselben Kristalle wie das Hauptfenster. Der Kristall, den Sie hier anhaken und auswählen, wird zum Ziel der Anpassung. Siehe [Kristallparameter](3-crystal-parameter.md) für Einzelheiten.

## Beugungspeak-Liste

![Beugungspeak-Liste](../assets/cap-de-auto/FormFitting.groupBox5.png)

Hier werden die Beugungslinien des ausgewählten Kristalls aufgelistet. Das Aktivieren des Kontrollkästchens einer Zeile macht diese Beugungslinie zu einem Anpassungsziel. Die Liste enthält Spalten wie die folgenden.

| Spalte | Inhalt |
| --- | --- |
| `Auswahl` | Ob die Linie in die Anpassung einbezogen wird |
| `Peakfarbe` | Anzeigefarbe |
| `Kristall` | Kristallname |
| `HKL` | Reflexionsindizes |
| `Ber. X` | Berechnete Beugungslinienposition |
| `Funkt.` | Verwendete Peak-Funktion |
| `X` | Durch Anpassung erhaltene Peakposition |
| `X-Fehler` | Fehler der Peakposition |
| `FWHM` | Halbwertsbreite |
| `Intensität` | Peak-Intensität |
| `Gewicht` | Gewicht in der Anpassung nach kleinsten Quadraten |
| `R` | Residuenindex der Anpassung |

Mit den Schaltflächen unterhalb der Liste werden die Ergebnisse exportiert.

- `In Zwischenablage kopieren`: Kopiert die Tabelle in die Zwischenablage. Sie kann direkt in Excel und ähnliche Anwendungen eingefügt werden.
- `Als CSV speichern`: Speichert die Tabelle als `.csv`-Datei. `Signif. Stellen` legt die Anzahl der in der Tabelle angezeigten signifikanten Stellen fest.
- `Peaks löschen`: Löscht alle manuell zum Flexible Crystal hinzugefügten Peaks.

## Fitting option (Fitting-Optionen)

![Fitting-Optionen](../assets/cap-de-auto/FormFitting.groupBox3.png)

Hier nehmen Sie die detaillierten Einstellungen vor, die beim Anpassen der Peak-Profile verwendet werden.

### Search Range / Initial FWHM

![Suchbereich und Anfangs-FWHM](../assets/cap-de-auto/FormFitting.groupBox3.groupBox2.png)

- `Suchbereich`: Legt den Bereich fest, über den die Anpassung durchgeführt wird. Das heißt, der Bereich innerhalb von ±`Suchbereich` um die berechnete Beugungslinienposition wird als Anpassungsziel für diesen Peak genommen.
- `Anfangs-FWHM`: Gibt die anfängliche Halbwertsbreite der Profilfunktion an. Sie wird als Startwert für die Konvergenz der kleinsten Quadrate verwendet.

Durch Drücken von `Auf alle anwenden` werden die aktuellen Einstellungen auf einmal auf alle Beugungslinien angewendet.

### Peak function (Peak-Funktion)

Wählt die für die Anpassung verwendete Peak-Funktion.

| Peak-Funktion | Inhalt |
| --- | --- |
| `Einfache Suche` | Führt keine Funktionsanpassung durch; sie erkennt den intensivsten Punkt innerhalb von ±`Suchbereich` um die berechnete Beugungslinienposition als Peakposition. Da nur die Peakposition gemessen wird, haben die Halbwertsbreite, die Intensität und die Fehler den Wert NaN. Ist die Intensität im gesamten Suchbereich konstant, gilt der Peak als nicht gemessen. |
| `Symmetrisches Pseudo-Voigt` | Passt mit einer links-rechts-symmetrischen Pseudo-Voigt-Funktion an. |
| `Symmetrisches Pearson VII` | Passt mit einer links-rechts-symmetrischen Pearson-VII-Funktion an. |
| `Split-Pseudo-Voigt` | Passt mit einer links-rechts-asymmetrischen (Split-)Pseudo-Voigt-Funktion an. |
| `Split-Pearson VII` | Passt mit einer links-rechts-asymmetrischen (Split-)Pearson-VII-Funktion an. |

!!! tip "Empfohlene Funktion"
    Sofern kein besonderer Grund dagegen spricht, wird `Symmetrisches Pseudo-Voigt` wegen seiner überlegenen Stabilität empfohlen.

Die Pseudo-Voigt-Funktion ist eine Linearkombination einer Gauß-Funktion \(G(x)\) und einer Lorentz-Funktion \(L(x)\) mit dem Mischungsparameter \(\eta\), gegeben durch:

$$
\mathrm{pV}(x) = \eta\, L(x) + (1-\eta)\, G(x), \qquad 0 \le \eta \le 1
$$

wobei \(\eta\) der Anteil der Lorentz-Komponente ist. Die Split-Form stellt ein asymmetrisches Profil dar, indem Parameter wie die FWHM links und rechts der Peakposition unabhängig voneinander angesetzt werden.

### Pattern Decomposition (Musterzerlegung)

![Musterzerlegung](../assets/cap-de-auto/FormFitting.groupBox3.flowLayoutPanelPatternDecomposition.png)

Wenn sich die Suchbereiche (`Suchbereich`) von zwei oder mehr ausgewählten Beugungslinien überlappen, wählt diese Option, ob eine Musterzerlegung (gleichzeitige Anpassung der überlappenden Peaks) durchgeführt werden soll.

- `für jeden Kristall einzeln`: Führt die Musterzerlegung für jeden Kristall unabhängig durch.
- `über alle Kristalle`: Führt die Musterzerlegung über alle Kristalle hinweg durch.

## Optimized cell constants (optimierte Gitterkonstanten)

![Bereich der optimierten Gitterkonstanten](../assets/cap-de-auto/FormFitting.groupBox4.png)

Sobald genügend unabhängige Indizes gewählt sind, damit die Berechnung der kleinsten Quadrate lösbar wird, zeigt dieser Bereich die wahrscheinlichsten Gitterkonstanten \(a, b, c, \alpha, \beta, \gamma\) und das Volumen \(V\) an, jeweils mit ihrem Fehler (`±`).

!!! note "Zur NA-Anzeige"
    Wenn die Anzahl der angepassten Reflexe gleich der Anzahl der unabhängigen Gitterkonstanten ist, lassen sich aus den Residuen keine Standardfehler gewinnen, daher wird in den Fehlerfeldern `NA` angezeigt. Wenn es zu wenige unabhängige Reflexe gibt, um die Gitterkonstanten zu bestimmen, behält das Programm die ursprüngliche Zellform bei und ändert nur ihren Gesamtmaßstab, und die Fehler werden als `NA` angezeigt. Die Wahl ausreichend vieler unabhängiger Reflexe ermöglicht die Berechnung der Fehler.

- `Auf den Kristall anwenden`: Schreibt die verfeinerten Gitterkonstanten in den ausgewählten Kristall des Hauptprogramms zurück. Wird das Profil nach der Anpassung bearbeitet, etwa durch eine Verschiebung oder eine Änderung des Untergrunds, wird die Anpassung automatisch wiederholt.
- `In Zwischenablage kopieren`: Kopiert die optimierten Gitterkonstanten in die Zwischenablage.

## Remove fitted peaks (Gefittete Peaks entfernen)

Dies subtrahiert die angepassten Peaks vom Profil und gibt das Residuenprofil als neues Profil aus. Geben Sie in `Name des neuen Profils` den Zielnamen ein und drücken Sie `Gefittete Peaks entfernen`, um die Subtraktion durchzuführen. Es ist nützlich, um den Untergrund oder die Trennung überlappender Peaks zu überprüfen. Auch bei logarithmischer Intensitätsachse werden die Peaks vor der Subtraktion erneut an die linearen Intensitäten angepasst. Lässt sich auch nur ein Peak nicht anpassen, wird nichts subtrahiert und eine Meldung erscheint.

## Verwandte Werkzeuge (Send d-values)

Durch Drücken von `d-Werte senden an CellFinder && AtomicPositionFinder` werden die aus der Anpassung der angehakten Reflexe erhaltenen d-Werte an `Cell Finder` gesendet. Öffnen Sie `Cell Finder` über die Symbolleiste. <!-- 261124Cl changed (author decision): the Atomic Position Finder, not available in the current version, is no longer described -->

### Cell Finder

![Cell Finder](../assets/cap-de-auto/FormCellFinder.png)

`Cell Finder` sucht Kandidaten für die Gitterkonstanten, die eine Reihe gemessener Peakpositionen (eine Liste von d-Werten) erklären. Es wird zur Indizierung unbekannter Proben verwendet.

!!! tip "Identifizierung einer unbekannten Probe"
    Nachdem Sie die Gitterkonstanten mit `Cell Finder` bestimmt haben, registrieren Sie diesen Kristall in der Kristallliste, und Sie können die Gitterkonstanten mit der Anpassung nach kleinsten Quadraten dieses Werkzeugs weiter verfeinern.
