# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Überblick

HS-Raumbuch verwaltet Raumdaten für die Bauplanung als Mehrbenutzer-Webanwendung: C#, .NET 10, Blazor (Interactive Server), EF Core mit SQLite, als Windows-Dienst im Firmennetz. Der Quellcode der VB6-Altanwendung gehört **nicht** ins Repository: `vb6/` und `docs/Altsystem.md` gibt es nur lokal, sie sind von Git ausgeschlossen und dürfen nie veröffentlicht werden.

## Befehle

```powershell
dotnet build HS-Raumbuch.slnx
dotnet test HS-Raumbuch.slnx                                                    # alles, die Webtests brauchen Microsoft Edge
dotnet test tests/HSRaumbuch.Core.Tests --filter "FullyQualifiedName~Berechnung" # einzelne Tests
.\tools\Pruefe-Sprachen.ps1                                                      # Texte in allen vier Sprachen vollständig?
.\build.ps1 [-OhneTests] [-OhneSetup]                                            # dist\: Paket, ZIP, Setup (Inno Setup 6)
dotnet run --project src/HSRaumbuch.Web -- /data:D:\Temp\rb /demo                # Beispielprojekt, Passwort steht in der Konsole
dotnet ef migrations add <Name> --project src/HSRaumbuch.Data                    # vorher einmal: dotnet tool restore
```

Umgebungsvariablen für die Tests: `HSRB_GAEB_XSD` zeigt auf einen Ordner mit den Schemapaketen „Leistungsverzeichnis“ von gaeb.de (3.3 und 3.4, wahlweise mit der X84-Prüfdatei des BVBS) und schaltet die Schemaprüfung ein; ohne sie werden diese Tests übersprungen. Schemas und Prüfdateien haben keine geklärte Lizenz und gehören nicht ins Repository. `HSRB_EXE` prüft ein fertiges Paket statt des Entwicklungsstands, `HSRB_BILDER` legt Bildschirmfotos aller Seiten ab, `HSRB_AUSGABE` die erzeugten Excel-, PDF- und IFC-Dateien, `HSRB_DOKUBILDER=<docs>` erneuert mit dem Test `Dokubilder` die Bilder für README und Handbuch und mit `HandbuchTests` die Dateien `docs/Manual.*.html` und `.pdf`. Letzteres ist nach jeder Änderung an Handbuch, Oberflächentexten, Design oder Version nötig, sonst schlagen Test und `build.ps1` fehl.

## Architektur

`Core` (Modell, Berechnung, Prüfung, Listen, Texte) ← `Data` (EF Core, Rechte, Protokoll) ← `Export` (Ausgaben, Importe) ← `Web` (Blazor, Anmeldung, Dienst).

**Feldangaben steuern alles.** Das Attribut `[Feld(...)]` an den Modelleigenschaften ist die einzige Quelle für Formulare, Fachlisten, Excel-Vorlage und -Import, PDF, IFC-Merkmale, Rechte, „Werte übernehmen“, Verlauf und Konfliktdialog. Ein neues Feld braucht: Eigenschaft mit `[Feld]`, Texte `F_<Name>` in vier Sprachen, Migration. Eigene Masken nur, wo das nicht reicht.

**Soll und Ist** (`SollIst.cs`): Die Liste `Anforderungen` ist die einzige Quelle für Vergleich, Anzeige und IFC. Sollfelder heißen an `Raum`, `Raumeinheit` und `Raumtyp` gleich (Gruppe `Soll`), es gilt Raum vor Raumeinheit vor Bedarf (nur Fläche) vor Raumtyp. Brandschutzklassen werden nur auf Gleichheit verglichen, eine Rangfolge nie angenommen. Ohne Istwert ist eine Anforderung offen, nie erfüllt. Sollwerte werden nie als Istwerte eingetragen.

**Raumeinheiten** (`Raumeinheiten.cs`): Treppenhäuser, Schächte und Atrien fassen Räume eines Gebäudes über Geschosse zusammen, unabhängig vom Bereich. Gesamthöhe, Geschosse und Fläche sind nur berechnet; fehlt ein Maß, bleibt die Höhe leer. `Ausstattung` gehört zu genau einem Raum **oder** einer Raumeinheit (`RaumId`/`RaumeinheitId`) und ist deshalb kein `IRaumteil`. Die gemeinsame Ausstattung kommt über `Projektdaten.Einheiten` genau einmal in Mengen, Kosten und Fristen; bei einer Auswahl einzelner Räume oder Geschosse ist diese Liste leer.

**Ja/Nein-Felder** sind `bool?`: leer heißt „nicht angegeben“ und wird nirgends als „Nein“ ausgegeben. Einfaches `bool` nur für Schalter der Fachlogik.

**Kosten** (`Kostenrechnung.cs`) sind ein eigenes Recht (`Projektrolle.Kosten`), das der Dienst prüft: Preise dürfen ohne dieses Recht auch in Ausgaben, Verlauf und JSON nicht erscheinen. Kostenrahmen und Kostenberechnung werden nie addiert. Felder mit `NurAdmin` (Prozentsätze des Projekts) ändern nur Administratoren, nicht die Projektverwaltung.

**GAEB** (`Gaeb.cs`, `GaebLesen.cs`): Dateien entstehen nur aus einer gespeicherten `Ausschreibung`, einem eingefrorenen Leistungsverzeichnis (gepacktes JSON aus `Leistungsgruppe`/`Leistung`, Eigenschaften nie umbenennen). Ein Angebot enthält nur Ordnungszahlen und Preise und ist ohne diesen Stand nicht zuzuordnen. Eigene Preise stehen ausschließlich in X82.

**Kennzeichen und Klassifizierung:** Arten mit Referenzkennzeichen tragen `IGekennzeichnet`, Raumtypen nur `IKlassifiziert`. Das Kennzeichen ist im Projekt über alle Arten eindeutig; eine neue Art gehört deshalb auch in `Kennzeichnung.Alle` und in `MitKennzeichen` (`Raumbuchdienst.cs`). Klassifikationen werden nicht mitgeliefert, Aufbau und Codes nicht geprüft.

**IFC** (`Ifc.cs`, `IfcMerkmale.cs`, `IfcLesen.cs`, `IfcGeometrie.cs`): Eigene Eigenschaften bestimmt nur `IfcMerkmale.cs`. Texte stehen in der `Austauschsprache` des Projekts, nicht in der des Nutzers. `Raum.IfcId` (GlobalId aus dem Modell) und `Raum.Lage` (Modellkoordinaten in mm) setzt nur der Import; Kopien von Räumen haben beides nicht. Nur Räume mit Umriss, Lage und Höhe werden mit Geometrie ausgegeben, eine Lage wird nie angenommen. Nicht lesbare Geometrie wird in der Vorschau gemeldet und nicht angenähert.

**Rückweg ins Modell** (`IfcAnreichern.cs`, `StepText.cs`): Die Raumdaten werden in den Text der IFC-Datei eingefügt, nie über xbim gespeichert, denn xbim rundet Zahlen und lässt Unbekanntes weg. Alles Fremde bleibt bytegleich, ersetzt werden nur eigene Sätze `HSRaumbuch_…`, die abgelegte Datei bleibt unverändert. GlobalIds bildet nur `Kennungen.cs`; die Berechnung nie ändern.

**Eigene Merkmale** (`Merkmaldefinition.cs`, `Eigenmerkmale.cs`): Ein Merkmal ist ein `Feld` mit dem Namen `M_<Kennung>`, Werte stehen als sortiertes JSON in `Zusatzwerte` an `Raum` (Ist), `Raumtyp` und `Raumeinheit` (Soll). Wer Felder dieser Arten durchläuft, nimmt neben `Feld.Von` auch `Eigenmerkmale.Felder(projekt, typ)`. Rechte, Prüfung, Verlauf und Konflikte gelten je Merkmal, nie für die ganze Spalte. Die Kennung ist unveränderlich; belegte Merkmale werden stillgelegt, nicht gelöscht.

**Handbuch:** `Web/Handbuch/<sprache>.md`, online unter `/handbuch`. `{{Schluessel}}` setzt den Oberflächentext ein, `bild:name` ein Bild aus `wwwroot/handbuch/<sprache>/`. Überschriften brauchen `{#kennung}`, in allen Sprachen dieselbe; der Knopf „?“ verweist darauf (`Kapitel` in `Hauptlayout.razor`).

**3D-Ansicht:** `Raumform.cs` berechnet die Form eines Raums (importierter `Raum.Umriss` vor Wandlängen vor flächengleichem Rechteck; Wände mit Himmelsrichtung im Namen kommen auf die passende Seite), `wwwroot/raum3d.js` zeichnet sie nur. three.js liegt in `wwwroot/lib/three/` (Fassung in `THIRD-PARTY-NOTICES.txt`), geändert ist allein der Importpfad in `OrbitControls.js`: Eine Import-Map würde die CSP sperren.

**Modellansicht** (`Modellseite.razor`, `modell3d.js`, `ifc-leser.js`): web-ifc liest im Browser in einem Web Worker die Bauteile, die Räume zeichnet `modell3d.js` aus den Raumbuchdaten (`Umriss`, `Lage`), verknüpft über die GlobalId. Dateien liegen gepackt in `modelle\` im Datenordner, nicht in der Datenbank und nicht in der Sicherung; Zugriff nur über `Raumbuchdienst.Modelle.cs`. `wwwroot/lib/web-ifc/` (MPL-2.0, 0.0.81) bleibt unverändert; bei einer neuen Fassung den Quellverweis und die enthaltenen Bibliotheken in `THIRD-PARTY-NOTICES.txt` prüfen. `'wasm-unsafe-eval'` steht nur in der CSP der Antwort für `ifc-leser.js`, nie in der der Seiten.

**Unterschiede zum Modell** (`Modelloeffnungen.cs`, `modell-abgleich.js`): Türen und Fenster aus dem Raumbuch werden im Browser über Art, Wand, Lage und Höhe mit `IfcDoor`/`IfcWindow` verglichen, nie gespeichert und nie in die Datei geschrieben. Ist die Lage in der Wand nicht erfasst, genügt ein freies Bauteil derselben Art in derselben Wand; ein gemeldeter Unterschied muss stimmen. Das Beispielprojekt passt zu `Musterhaus.ifc`, nur die Tür „T U.1“ fehlt dort mit Absicht.

**`Liste.Alle`** (`Core/Fachlogik/Listen.cs`) beschreibt die Fachlisten. Die Reihenfolge ist zugleich die Importreihenfolge (Raumeinheiten vor Räumen vor Wänden vor Fenstern).

**Berechnete Werte werden nie gespeichert** (`Berechnung.cs`). Bei der Lüftung ist je nach `Luftvorgabe` entweder Luftwechsel oder Zuluft führend.

**Alle Zugriffe laufen über `Raumbuchdienst`.** Dort sitzen Rechteprüfung, Eindeutigkeit, Versionsvergleich (`Version` je Datensatz, sonst Konflikt mit beiden Ständen) und Protokoll. Oberfläche und Endpunkte prüfen Rechte nur zusätzlich für die Anzeige.

**Ereignisse aus anderen Sitzungen** (`Aenderungsmelder`, `Anwesenheit`) kommen mit der Sprache des Auslösers an. Handler deshalb immer in `Sitzung.InMeinerSprache(...)` ausführen, sonst vermischen sich die Sprachen.

**Anmeldeseiten** (`Web/Konto/`) setzen Cookies und laufen ohne Interaktivität (`ExcludeFromInteractiveRouting`), alle übrigen ohne Prerendering.

**Texte** liegen nur in `Core/Texte*.resx` (Englisch ist die neutrale Fassung). Zugriff in Razor über `T("…")` und `F("…", …)`. Präfixe: `F_` Feld, `B_` berechnet, `G_` Gruppe, `Typ_`/`Typen_`, `E_` Enum, `K_` Katalog, `Pruef_`, `A_` Ausgabe, `I_` Import, `U_` Oberfläche, `C_` Konsole, `H_` Hilfe.

**Design:** `src/HSRaumbuch.Web/wwwroot/design/` und `Design/` sind Kopien des gemeinsamen HubeSoft-Designs und werden hier nicht direkt geändert. Eigenes CSS gehört in `wwwroot/app.css`.

## Zu beachten

- **PDFsharp-MigraDoc bleibt auf 6.2.4** (`[6.2.4]`): letzte Fassung unter MIT, ab 6.5.0 gilt AGPL-3.0. `THIRD-PARTY-NOTICES.txt` bei Paketänderungen nachführen.
- Der Datenordner (`%ProgramData%\HubeSoft\HS-Raumbuch`) enthält Kennwort-Prüfwerte und den Zertifikatsschlüssel. Das Setup beschränkt ihn auf Administratoren und das Dienstkonto.
- Die `AppId` in `installer/HS-Raumbuch.iss` nie ändern. Die Version steht nur in `src/Directory.Build.props`; `build.ps1` verlangt sie auch in allen vier `ReadMe*.txt`.
- Die Ausgabe ist an VDI 6070 nur orientiert. Keine Konformität behaupten; der Normtext liegt nicht vor.
- Beispieldaten in Tests und Demoprojekt sind frei erfunden, das soll so bleiben.
- Das GitHub-Repository `Kassi65/HS-Raumbuch` ist öffentlich (MIT). Commit-Adresse ist die anonyme von GitHub.
