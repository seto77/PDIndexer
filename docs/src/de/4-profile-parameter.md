<!-- 260601Cl: migrated from legacy docx + yseto.net web manual -->
# Profilparameter

Ein Klick auf das Symbol `Profilparameter (P)` im Hauptfenster öffnet dieses Unterfenster. Hier nehmen Sie detaillierte Einstellungen für die geladenen Profile vor und wenden verschiedene numerische Verarbeitungen an.

![Das gesamte Profilparameter-Fenster](../assets/cap-de-auto/FormProfileSetting.png)

Die linke Seite des Fensters enthält die [Profil-Prüfliste](#profile), und die rechte Seite ist in drei Registerkartenseiten unterteilt — [Profilverarbeitung](#profile-processing), [Achseneinstellung](#axis-setting) und [Profiloperator](#profile-operator). Jeder Verarbeitungsschritt kann mit einem Kontrollkästchen ein-/ausgeschaltet werden und wird von oben nach unten in Reihenfolge angewendet.

!!! note
    Die in diesem Fenster vorgenommenen Einstellungen werden in Echtzeit auf die Profile im [Hauptfenster](1-main-window.md) übertragen. Die Anzeigeeinheit der horizontalen Achse wählen Sie auf der Registerkarte `Horizontale Achse` des Hauptfensters. Für Einstellungen auf der Kristallseite, wie die Indexbeschriftungen der Beugungslinien, siehe [Kristallparameter](3-crystal-parameter.md).

---

## Profil-Prüfliste {#profile}

Die Liste auf der linken Seite des Fensters zeigt dieselben Informationen wie die Profil-Prüfliste im Hauptfenster. Die Auswahl eines Profils in der Liste macht es zum Ziel der Verarbeitung und der Einstellungen auf der rechten Seite des Fensters.

| Element | Beschreibung |
| --- | --- |
| `↑` `↓` (Aufwärts-/Abwärtspfeil-Schaltflächen) | Ändern die Reihenfolge der Profile in der Liste. Wählen Sie mit `Ctrl` oder `Shift` mehrere Zeilen aus, um sie gemeinsam zu verschieben. Dies ist auch mit `Alt` + `↑` / `↓` möglich. |
| `Löschen` | Löscht das ausgewählte Profil. Wird das zu löschende Profil als Untergrund für andere Profile verwendet, wird die Untergrundsubtraktion für diese Profile nach Ihrer Bestätigung deaktiviert. |
| `Alle löschen` | Löscht alle Profile. |

Im Bereich `Grundeigenschaften` unterhalb der Liste bearbeiten Sie die grundlegenden Attribute des ausgewählten Profils.

| Element | Beschreibung |
| --- | --- |
| `Line color` (Linienfarbe) | Klicken Sie, um die Zeichenfarbe des ausgewählten Profils zu ändern. |
| `Line width` (Linienbreite) | Legt die Linienstärke des Profils fest (`pt`). |
| `Profilname` | Legt den Namen des Profils fest. |
| `Kommentar` | Ein Kommentarfeld zur freien Eingabe. |

---

## Profilverarbeitung {#profile-processing}

Auf der Registerkarte `Profilverarbeitung` wenden Sie verschiedene numerische Verarbeitungen auf das ausgewählte Profil an. Die Schritte 1–7 können jeweils unabhängig mit einem Kontrollkästchen aktiviert werden, und die aktivierten werden in numerischer Reihenfolge angewendet.

### 1. 2θ offset {#two-theta-offset}

![2θ-Offset-Bereich](../assets/cap-de-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelTwoThetaOffset.png)

`1. 2θ-Offset (für winkeldispersive Diffraktometrie)` korrigiert den Winkel winkeldispersiver Daten. Der Korrekturausdruck ist eine quadratische Funktion von \( \tan\theta \).

$$ \Delta(2\theta) = a_0 + a_1 \tan\theta + a_2 \tan^2\theta $$

Wenn das Profil ein internes Standardmaterial (eine Probe mit bekannten Gitterkonstanten) enthält, drücken Sie die Schaltfläche `Kalibrierung mit internem Standard` und folgen Sie den Meldungen; die Koeffizienten der quadratischen Funktion werden dann automatisch bestimmt. Im Kalibrierungsdialog werden beobachtete Peakpositionen den theoretischen Peakpositionen des Standards zugeordnet und die Koeffizienten angepasst. Stellen Sie für die Kalibrierung die horizontale Achse auf 2θ in Grad bei der Wellenlänge der Messung ein. Die Koeffizienten bleiben unverändert, wenn weniger Reflexe markiert sind als Koeffizienten vorhanden sind, wenn das Residuum nicht kleiner wird oder wenn die bisherigen Koeffizienten ein kleineres Residuum ergeben. Die Korrektur wird auf das gemessene 2θ (in Grad, bei der Messwellenlänge) vor der Umrechnung der horizontalen Achse angewendet und wirkt daher auch bei anderen Achsen, etwa d, und anderen Einheiten. Die Verschiebung der horizontalen Achse wird danach addiert. Ist die Verschiebung bei der Kalibrierung eingeschaltet, werden die Koeffizienten so bestimmt, dass die verschobenen Positionen auf den Linien des Standards liegen (die Verschiebung geht in a0 ein).

![2θ-Kalibrierungsdialog](../assets/cap-de-auto/FormTwoThetaCalibration.png)

Die Schaltfläche `Zurücksetzen` setzt die von Ihnen festgelegten Offset-Koeffizienten zurück.

!!! tip
    Interne Standards sind üblicherweise Materialien mit präzise bestimmten Gitterkonstanten, wie Si oder LaB₆. Nach der Kalibrierung werden die korrigierten 2θ-Werte direkt in allen nachfolgenden Analysen verwendet.

### 2. Mask and Interpolation {#mask}

![Masken- und Interpolationsbereich](../assets/cap-de-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelMaskingMode.png)

`2. Maske und Interpolation` maskiert einen angegebenen Winkelbereich (oder Energiebereich) und interpoliert das Profil unter Verwendung der Intensitäten außerhalb des maskierten Bereichs.

| Element | Beschreibung |
| --- | --- |
| `Maskenbereich festlegen` | Legt den zu maskierenden Bereich der horizontalen Achse fest. |
| `Point No.` | Legt die Anzahl der Endpunkte (je Seite) fest, die für die Interpolation verwendet werden. |
| `Polynomial order` (Polynomgrad) | Legt den Grad des für die Interpolation verwendeten Polynoms fest. |
| `Maskenbereiche speichern` / `Maskierungsbereiche einlesen` | Speichern die konfigurierten Maskenbereiche in einer Datei oder lesen sie zurück. |
| `Löschen` / `Alle löschen` | Löschen einen einzelnen Maskenbereich oder alle. |

### 3. Smoothing {#smoothing}

![Glättungsbereich](../assets/cap-de-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelSmoothing.png)

`3. Glättung` wendet eine Glättung auf das ausgewählte Profil an. Der Glättungsalgorithmus ist die `Savitzky-Golay`-Methode.

Bei dieser Methode wird für jede betrachtete \(x\)-Position eine Anpassung nach der Methode der kleinsten Quadrate mit einem Polynom vom Grad `Order` an die Daten innerhalb von \(\pm\) `Point No.` um diesen Punkt durchgeführt, und der Wert der resultierenden Funktion \(F(x)\) wird als neue Intensität an dieser \(x\)-Position übernommen.

!!! note
    Bei `Order` \(= 1\) ist die Savitzky–Golay-Glättung äquivalent zu einem einfachen gleitenden Mittelwert. Eine Erhöhung von `Order` erhält die Peakformen besser, während eine Erhöhung von `Point No.` die Glättung verstärkt.

### 4. Bandpass filter {#bandpass}

![Bandpassfilter-Bereich](../assets/cap-de-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelBandPassFilter.png)

`4. Bandpassfilter` verwendet eine Fourier-Transformation (FFT), um Komponenten oberhalb oder unterhalb angegebener Frequenzen abzuschneiden.

| Element | Beschreibung |
| --- | --- |
| `Hochfreq. abschneiden über` | Entfernt Komponenten mit einer höheren Frequenz als dem angegebenen Wert (reduziert Hochfrequenzrauschen). |
| `Niederfreq. abschneiden unter` | Entfernt Komponenten mit einer niedrigeren Frequenz als dem angegebenen Wert (entfernt einen langsam veränderlichen Untergrund). |

### 5. Remove Kα2 {#remove-ka2}

`5. Kα2 entfernen (falls Kα1 als Röntgenquelle verwendet wird)`: Wenn das ausgewählte Profil mit Röntgenstrahlen gemessen wurde, bei denen Kα1 und Kα2 nicht getrennt sind, und es unter Angabe von Kα1 geladen wurde, entfernt das Aktivieren dieser Option die von Kα2 stammende Beugungsintensität.

!!! warning
    Diese Verarbeitung ist nur wirksam, wenn Kα1 als Röntgenquelle ausgewählt ist. Prüfen und stellen Sie die Einheit der horizontalen Achse und den Strahlungstyp auf der Registerkarte [Achseneinstellung](#axis-setting) ein.

### 6. Background {#background}

![Untergrundsubtraktions-Bereich](../assets/cap-de-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelBackgroundSubtraction.png)

`6. Untergrund` subtrahiert den Untergrund vom Profil. Es gibt zwei Methoden.

#### B-Spline curve

Ein Druck auf `Auto-Erkennung` berechnet und subtrahiert den Untergrund automatisch. Mit `Point No.` legen Sie die maximale Anzahl der automatisch zu suchenden Untergrund-Kontrollpunkte fest.

Sie können die Kontrollpunkte auch manuell ändern. Ziehen Sie die runden Kontrollpunkte, die im Hauptfenster gezeichnet sind, mit der Maus, um eine geeignete Kurve zu erstellen.

#### Reference

Sie können ein anderes Profil als Untergrund für das ausgewählte Profil angeben. Das Aktivieren von `Untergrundprofil anzeigen` zeigt das als Untergrund verwendete Profil an. Als Referenz können nur Profile aus der Liste verwendet werden. Beim Öffnen einer `pdi2`-Datei wird der Untergrund aus einem Referenzprofil deaktiviert. Wählen Sie das Referenzprofil erneut aus.

!!! note
    Die Untergrundsubtraktion (Schritt 6) ist von der Massenanwendung ausgeschlossen, die mit der unten beschriebenen Schaltfläche `Auf alle Profile anwenden (ohne Untergrundeinstellung)` durchgeführt wird.

### 7. Normalize intensity {#normalize}

![Intensitätsnormierungs-Bereich](../assets/cap-de-auto/FormProfileSetting.tabControl1.tabPage2.flowLayoutPanel1.flowLayoutPanelNormarizeIntensity.png)

`7. Intensität normieren` normiert das Profil so, dass der Mittelwert (`Mittelwert`) oder das Maximum (`maximum`) über einen angegebenen Bereich der horizontalen Achse zu einer angegebenen Intensität wird.

| Element | Beschreibung |
| --- | --- |
| `Mittelwert` / `maximum` | Wählen Sie, ob der Mittelwert oder das Maximum innerhalb des Bereichs als Referenz verwendet wird. |
| `intensity between` | Legt den Zielbereich der horizontalen Achse fest. |
| `to` | Legt den Ziel-Intensitätswert nach der Normierung fest. |

### Schaltfläche „Apply for all profiles“ {#apply-all}

Die Schaltfläche `Auf alle Profile anwenden (ohne Untergrundeinstellung)` wendet die Einstellungen der Schritte 1–7, **ausgenommen** `6. Untergrund`, auf alle Profile gleichzeitig an.

---

## Achseneinstellung {#axis-setting}

Auf der Registerkarte `Achseneinstellung` setzen Sie den ursprünglichen Typ der horizontalen Achse, die Wellenlänge, den Take-off-Winkel und die Belichtungszeit des ausgewählten Profils neu. Die Anzeigeeinheit der horizontalen Achse wird nicht hier, sondern auf der Registerkarte `Horizontale Achse` des Hauptfensters gewählt.

| Element | Beschreibung |
| --- | --- |
| `Einstellung der horizontalen Achse` | Legt den ursprünglichen Typ der horizontalen Achse, die Wellenlänge und den Take-off-Winkel fest; `Ändern` schreibt sie in das ausgewählte Profil zurück. Mit `Verschieben` können Sie auch die gesamte horizontale Achse verschieben. Die Verschiebung wird in der Einheit der angezeigten Achse addiert (in Å, wenn d angezeigt wird). Bei in 2θ gemessenen Profilen korrigieren Sie einen konstanten Versatz stattdessen mit a0 des [1. 2θ offset](#two-theta-offset): Er wirkt auf das gemessene 2θ und ist daher auf jeder Achse richtig. Die Verschiebung ist für Profile gedacht, für die der 2θ-Offset nicht gilt (energiedispersiv, TOF und andere). |
| `Exposure Time` (Belichtungszeit) | Legt die im CPS-Modus (`(for CPS mode)`) verwendete Belichtungszeit (`sec.`) fest. |
| `Einstellung der vertikalen Achse` | Einstellungen zur vertikalen Achse. |

!!! note
    Ein Klick auf `Ändern` schreibt den ursprünglichen Achsentyp, den Take-off-Winkel, die Wellenlänge und die Belichtungszeit in das Profil zurück. Anders als die rein anzeigebezogene Achsenumschaltung im Hauptfenster beeinflusst dies, wie die Daten selbst interpretiert werden. Da Wellenlänge und Take-off-Winkel die Berechnung der Beugungslinienpositionen direkt beeinflussen, stellen Sie die korrekten Werte ein. Auch eine beim Import falsch gewählte Eingabeeinheit lässt sich hier korrigieren (die gemessenen X-Werte bleiben dabei unverändert).

---

## Profiloperator {#profile-operator}

Auf der Registerkarte `Profiloperator` führen Sie die Mittelung mehrerer Profile und arithmetische Operationen zwischen Profilen durch.

Nachdem Sie die Zielprofile für die Berechnung und die gewünschte Operation angegeben haben, drücken Sie die Schaltfläche `Berechnen`; das Ergebnis wird als neues Profil hinzugefügt. Die Berechnungen verwenden die linearen Intensitäten, auch wenn die Intensitätsachse logarithmisch dargestellt wird. Fehlt bei einem der Profile eine Fehlerangabe oder liegt ein Punkt außerhalb des Messbereichs eines Profils, hat auch das Ergebnis an dieser Stelle keine Fehlerangabe (NaN).

| Modus | Beschreibung |
| --- | --- |
| `Mittelung` | Mittelt mehrere Profile. |
| `Profil und Wert` | Operiert zwischen einem Profil und einem Skalarwert. |
| `Zwei Profile` | Führt eine arithmetische Operation (wie Addition) zwischen zwei Profilen durch. |

Mit `Ausgabename des Profils` können Sie den Namen des erzeugten Profils angeben (der Standardwert ist `Result #01`).

!!! tip
    Dies kann beispielsweise verwendet werden, um mehrere Messungen zu mitteln und das S/N-Verhältnis zu verbessern, oder um die Differenz zweier Profile zu bilden, um die Änderung zwischen ihnen zu extrahieren.
