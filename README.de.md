[English](README.md) · **Deutsch** · [Español](README.es.md) · [Français](README.fr.md)

# HS-Raumbuch

HS-Raumbuch ist ein kostenloses, quelloffenes Raumbuch für Bauvorhaben. Alle Angaben zu den Räumen stehen an einer Stelle, und das ganze Team arbeitet gleichzeitig im Browser daran: vom ersten Raumprogramm bis zur Abnahme auf der Baustelle.

Die Idee ist nicht neu: Das erste Raumbuch von HubeSoft.de entstand 2003 als Windows-Programm in Visual Basic 6. HS-Raumbuch führt die Erfahrung daraus weiter, wurde 2026 aber vollständig neu entwickelt: als Webanwendung für das ganze Team.

<p>
  <img src="docs/screenshot-de-hell.png" alt="Raum mit Fachreitern in heller Darstellung" width="49%">
  <img src="docs/screenshot-de-dunkel.png" alt="Raumliste in dunkler Darstellung" width="49%">
</p>

## Wofür es gedacht ist

Der Schwerpunkt liegt auf **Entwurf, Ausführungsplanung und Baustelle**. HS-Raumbuch richtet sich an Architektur- und Ingenieurbüros, Fachplaner, Bauleitungen und Bauherren, die Raumdaten bisher in vielen Excel-Listen pflegen.

- **Entwurf:** Bedarf festlegen, Räume erzeugen, Flächen und Kostenrahmen im Blick behalten
- **Ausführungsplanung:** Aufbauten, Türen, Fenster und Technik je Raum beschreiben, Mengen und Kosten berechnen
- **Baustelle:** Stand und Termine verfolgen, Mängel erfassen, Gewerke abnehmen

Wartungstermine sind ebenfalls enthalten. Ein vollständiges System für die Gebäudebewirtschaftung ist HS-Raumbuch nicht.

## Stärken

- **Läuft im Browser.** An den Arbeitsplätzen wird nichts installiert. Büro und Baustelle nutzen dieselbe Webanwendung, am PC, Tablet oder Smartphone.
- **Für viele gleichzeitig gemacht.** Das ganze Team arbeitet mit eigenen Konten und Rechten am selben Projekt. Änderungen anderer erscheinen sofort. Bei gleichzeitigen Änderungen wählst du, was gilt; nichts wird still überschrieben.
- **Eine Quelle für alle.** Jede Angabe steht nur einmal. Mengen, Kosten und Berichte entstehen daraus und passen immer zusammen.
- **Jeder Raum in 3D.** Wände, Fenster, Türen und Heizkörper werden direkt aus den Raumdaten gezeichnet. Drehen, zoomen und verschieben geht im Browser, ohne CAD-Programm und ohne Zusatzmodul. Mit einem IFC-Modell siehst du auch das ganze Gebäude mit seinen Räumen.
- **Deine Daten bleiben bei dir.** Das Programm läuft auf einem eigenen Windows-Rechner im Netz, ohne Cloud, ohne Abo und ohne Begrenzung der Nutzerzahl.
- **Schnell eingerichtet.** Ein Installationsprogramm genügt. Datenbankserver, IIS oder .NET sind nicht nötig, die Arbeitsplätze brauchen nur einen Browser.
- **Nachvollziehbar.** Der Verlauf zeigt, wer wann was geändert hat, mit altem und neuem Wert.
- **Viersprachig und barrierearm.** Deutsch, Englisch, Spanisch und Französisch, jeder in seiner Sprache am selben Projekt. Vollständig per Tastatur bedienbar, mit heller, dunkler und Kontrastdarstellung.

## 3D-Ansichten

Beide Ansichten laufen im Browser und entstehen aus den Raumdaten und der IFC-Datei. Die Bilder zeigen das Beispielprojekt mit einem erfundenen Gebäude.

<table>
  <tr>
    <td width="50%" valign="top"><a href="src/HSRaumbuch.Web/wwwroot/handbuch/de/raum-3d.png"><img src="src/HSRaumbuch.Web/wwwroot/handbuch/de/raum-3d.png" alt="Einzelner Raum in 3D mit Maßen, Fenstern, Tür und Heizkörper"></a><br>Ein einzelner Raum, gezeichnet aus Wänden, Fenstern, Türen und Heizkörpern</td>
    <td width="50%" valign="top"><a href="docs/modell-de-deckend.png"><img src="docs/modell-de-deckend.png" alt="Ganzes Gebäude in 3D mit deckenden Bauteilen"></a><br>Das ganze Gebäude aus einer IFC-Datei</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><a href="docs/modell-de-durchsichtig.png"><img src="docs/modell-de-durchsichtig.png" alt="Durchsichtiges Gebäude mit seinen Räumen und einer hervorgehobenen Tür"></a><br>Die Räume im Gebäude; die orange Tür steht im Raumbuch, fehlt aber im Modell</td>
    <td width="50%" valign="top"><a href="docs/modell-de-geschoss.png"><img src="docs/modell-de-geschoss.png" alt="Erdgeschoss des Gebäudes mit einem gewählten Raum"></a><br>Ein einzelnes Geschoss mit gewähltem Raum</td>
  </tr>
</table>

## Funktionen

**Räume und Bauteile**
- Projekt → Gebäude → Geschoss → Bereich → Raum, mit Suche und Raumbaum
- Architektur, Wände, Fenster mit Sonnenschutz, Türen mit Zutrittskontrolle, Boden- und Deckenaufbauten mit Farben
- Heizung, Kühlung, Lüftung, Heizkörper, Sanitärobjekte, Medienanschlüsse, Entwässerung
- Leuchten, Elektro- und Datenanschlüsse, Brandmelder
- Brand-, Schall- und Wärmeschutz, Barrierefreiheit, Hygiene, Trinkwasser
- Möbel, Geräte und Laborausstattung
- Volumen, Wandflächen, Sockelleisten und Luftmengen werden immer berechnet
- 3D-Ansicht jedes Raums zum Drehen und Zoomen, nach dem importierten Umriss oder aus den Wänden berechnet
- Modellansicht des ganzen Gebäudes aus einer IFC-Datei: Geschosse einzeln zeigen, Raum anklicken und seine Daten öffnen
- Unterschiede sehen: Türen und Fenster, die im Raumbuch stehen, aber im IFC-Modell fehlen, erscheinen hervorgehoben und als Liste
- Raumdaten zurück ins Modell: Kopie der IFC-Datei, deren Räume die Angaben des Raumbuchs als Merkmale tragen; alles andere bleibt unverändert
- Treppenhäuser, Schächte und Atrien über mehrere Geschosse: Anforderungen, Rauchableitung und gemeinsame Ausstattung einmal für die ganze Einheit, Flächen und Bauteile je Geschoss
- Referenzkennzeichen und Klassifizierungscode für Gebäude, Räume und Bauteile, auch per Excel und in IFC
- Eigene Merkmale für Räume, etwa nach Vorgabe des Auftraggebers: Text, Zahl, Ja/Nein oder Auswahl, mit Soll am Raumtyp, in Listen, Excel und IFC
- Räume duplizieren, Werte aus anderen Räumen übernehmen, Pläne und Fotos anhängen

**Bedarf und Kosten**
- Raumtypen mit Anforderungen, eigenes Soll je Raum, Soll-Ist-Vergleich (erfüllt, Abweichung, offen), fehlende Räume auf Knopfdruck erzeugen
- Flächen nach DIN 277
- Kostenrahmen aus dem Bedarf und Kostenberechnung aus Mengen und Preisen, gegliedert nach DIN 276
- Zentrale Preisliste und eigene Preise je Projekt, Liste fehlender Preise
- Mengenliste je Gewerk für Excel als Grundlage für Leistungsverzeichnisse
- Ausschreibung mit GAEB DA XML 3.3 und 3.4: Leistungsbeschreibung (X81), Kostenanschlag (X82) und Angebotsaufforderung (X83) ausgeben, Angebote (X84) einlesen und Preise übernehmen

**Entwicklung des Projekts**
- Planungsstände festhalten und vergleichen, mit Diagramm und Unterschieden bei Mengen und Kosten
- Alle Änderungen für beliebige Zeiträume, nach Person und Art gefiltert

**Baustelle**
- Stand je Raum und Gewerk, Termine als Balkenplan, Anzeige des Verzugs
- Checklisten, Mängel mit Fotos, Fristen und Firmen, auch auf dem Tablet
- Abnahme mit Protokoll und Unterschriftsfeldern, Checkliste auch zum Ausdrucken

**Wartung**
- Wartungs- und Spültermine nach Fälligkeit, gesammelt als erledigt melden

**Listen, Import und Ausgabe**
- Fachlisten über alle Räume mit Filter, Sortierung, gespeicherten Ansichten und Sammeländerung
- Import mit Vorschau: Excel-Vorlage, eigene Raumlisten (Excel, CSV), CAD-Pläne (DXF), Gebäudemodelle (IFC), Heizkörperdaten nach VDI 3805 Blatt 6
- Ausgabe: Raumblätter (PDF, Word), Massen, Merkmallisten, Sicherheitstechnik, Excel, CSV, JSON, GAEB und IFC 4

**Verwaltung und Sicherheit**
- Rollen je Projekt: Lesen, Planung (je Fachbereich), Bauleitung, Verwaltung; eigenes Recht für Kosten
- Anpassbare Kataloge in vier Sprachen
- Verschlüsselte Verbindung mit selbst erzeugtem oder eigenem Zertifikat
- Tägliche Sicherung und Sicherung vor jedem Update

## Vergleich mit der Richtlinie VDI 6070

Für Raumbücher gibt es eine eigene Richtlinie: [VDI 6070 Blatt 1 „Raumbuch – Allgemeine Anforderungen und Grundlagen“](https://www.vdi.de/en/home/vdi-standards/details/vdi-6070-blatt-1-raumbuch-allgemeine-anforderungen-und-grundlagen), Ausgabe Juni 2024. Sie beschreibt Grundlagen, eine Gliederungsstruktur und Inhalte für die Phasen Konzeption, Planung, Errichtung sowie Betrieb und Nutzung. Die Blätter 2 bis 5 zu den einzelnen Phasen waren bei Erscheinen noch in Vorbereitung.

| Thema der Richtlinie | HS-Raumbuch | Stand |
|---|---|---|
| Form: gedrucktes Blatt, Tabelle, Datenbank mit offenen Schnittstellen oder Teil eines BIM-Modells | Datenbank mit Weboberfläche; Austausch über IFC, Excel, CSV und JSON; Raumblätter als PDF und Word. Raumdaten lassen sich in eine Kopie des IFC-Modells schreiben, aber nicht direkt in ein CAD-Programm | ja |
| Gewerkeübergreifende Raumdaten | Architektur, HLS, ELT/IT, Schutz, Hygiene und Ausstattung je Raum | ja |
| Konzeption | Bedarf, Raumtypen mit Anforderungen, Soll-Ist-Vergleich, Kostenrahmen | ja |
| Planung | Bauteile und Technik je Raum, Mengen, Kosten, Vergleich von Planungsständen | ja |
| Errichtung | Stand, Termine, Checklisten, Mängel, Abnahme je Raum und Gewerk | ja |
| Betrieb und Nutzung | Wartungs- und Spültermine, keine vollständige Bewirtschaftung | teilweise |
| Maschinenlesbare Daten, Bezug zu IFC (DIN EN ISO 16739-1) | IFC 4 mit Räumen, Raumtypen, Soll, Ausstattung, Türen, Fenstern, Merkmalen und Mengen; 3D-Geometrie nur für Räume aus einem IFC-Modell | teilweise |
| Vorlagen für gedruckte Raumbuchblätter | eigene Raumblätter, nicht die Vorlagen der Richtlinie | teilweise |
| Gliederungsstruktur und Strukturattribute | feste Gliederung vom Projekt bis zum Raum; Merkmalliste daran orientiert, nicht im Einzelnen abgeglichen | teilweise |
| Referenzkennzeichen | Ein Kennzeichen je Gebäude, Geschoss, Bereich, Raum und Bauteil, eindeutig im Projekt. Den Aufbau legt das Projekt fest, die Regeln der Richtlinie sind nicht hinterlegt | teilweise |
| Klassifizierung (DIN EN ISO 12006) | Code aus einem frei wählbaren System je Gebäude, Geschoss, Bereich, Raumeinheit, Raum, Raumtyp und Bauteil, in IFC als Klassifikationsverweis. Kein System wird mitgeliefert, Codes werden nicht geprüft | teilweise |

Grundlage ist der [öffentlich zugängliche Teil der Richtlinie](https://www.vdi.de/fileadmin/pages/vdi_de/redakteure/richtlinien/inhaltsverzeichnisse/3542162.pdf) mit Inhaltsverzeichnis, Einleitung und Anwendungsbereich. Der vollständige Text wurde nicht ausgewertet. Der Vergleich ist eine eigene Einschätzung, keine Prüfung und keine Zusage der Konformität.

Weitere Regeln, an denen sich HS-Raumbuch orientiert: DIN 276 (Gliederung der Kosten), DIN 277 (Flächenarten) und VDI 3805 Blatt 6 (Einlesen von Heizkörperdaten).

## Grenzen

- DWG-Dateien vorher als DXF speichern, alte `.xls`-Dateien als `.xlsx`
- Die Modellansicht dient nur zum Ansehen: Bauteile lassen sich nicht bearbeiten, und abgelegte Modelle sind nicht in der Sicherung enthalten
- Die IFC-Ausgabe enthält Räume mit Raumtyp, Soll und Ausstattung sowie Türen und Fenster mit Merkmalen und Mengen. 3D-Geometrie haben nur Räume, die aus einem IFC-Modell eingelesen wurden
- Eigene Merkmale gibt es nur für Räume, nicht für Türen, Fenster oder Ausstattung
- GAEB nur für die Ausschreibung: keine Aufträge, Nachträge, Abrechnung, Preisspiegel und älteren Formate (GAEB 90, GAEB 2000). Die Dateien sind gegen die Schemas des GAEB geprüft, die Schnittstelle ist aber nicht zertifiziert
- Die Arbeit braucht eine Verbindung zum Server
- Die Gliederung ist an VDI 6070, DIN 276 und DIN 277 *orientiert*. Eine Übereinstimmung ist nicht geprüft und wird nicht zugesagt.

## Handbuch

Das Handbuch erklärt Installation, Zertifikat und alle Masken: **[Manual.de.pdf](docs/Manual.de.pdf)**. Es ist auch im Programm eingebaut, der Knopf **?** öffnet das Kapitel zur aktuellen Seite.

## Installation

Voraussetzung: Windows 10/11 oder Windows Server ab 2019 (64 Bit) auf **einem** Rechner im Netz. Die übrigen Arbeitsplätze brauchen nur einen aktuellen Browser.

| Datei | Beschreibung |
|---|---|
| `HS-Raumbuch_Setup.exe` | Installationsprogramm (empfohlen). Richtet einen Windows-Dienst und auf Wunsch die Firewallregel ein. Braucht Administratorrechte. |
| `HS-Raumbuch.zip` | Portable Version zum Ausprobieren: entpacken und `HS-Raumbuch.exe /data:C:\Ordner /demo` starten. Dabei entsteht ein Beispielprojekt; das Passwort steht im Fenster. |

Nach der Installation auf dem Server <https://localhost:5443> öffnen und das Administratorkonto anlegen. Alle anderen nutzen danach `https://<Servername>:5443`.

> **Zertifikatswarnung:** Das Programm erzeugt ein eigenes Zertifikat, das Browser nicht kennen. Das Handbuch erklärt vier Wege, die Warnung zu beseitigen, vom Eintragen auf den Geräten bis zum gekauften Zertifikat. Die Kurzfassung steht in der [ReadMe](ReadMe.de.txt).
>
> **Hinweis zu SmartScreen:** Programm und Setup sind nicht digital signiert. Windows meldet eventuell „Der Computer wurde durch Windows geschützt“. Starten über *Weitere Informationen › Trotzdem ausführen*.

## Selbst bauen

Benötigt: [.NET SDK 10](https://dotnet.microsoft.com/download) und für das Setup [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`). Die Tests verwenden Microsoft Edge.

```powershell
.\build.ps1        # Tests, Programm, ZIP und Setup → dist\
```

## Lizenz

HS-Raumbuch steht unter der [MIT-Lizenz](LICENSE.txt) – © 2026 [HubeSoft](https://hubesoft.de). Lizenzen der enthaltenen Bausteine: [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
