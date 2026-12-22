# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Überblick

HS-Raumbuch verwaltet Raumdaten für die Bauplanung als Mehrbenutzer-Webanwendung: C#, .NET 10, Blazor (Interactive Server), EF Core mit SQLite, als Windows-Dienst im Firmennetz. Die VB6-Altanwendung von 2003 liegt nur zum Nachschlagen in `vb6/Raumbuch/`, ihr Aufbau und Datenmodell stehen in `docs/Altsystem.md`.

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

Umgebungsvariablen für die Tests: `HSRB_EXE` prüft ein fertiges Paket statt des Entwicklungsstands, `HSRB_BILDER` legt Bildschirmfotos aller Seiten ab, `HSRB_AUSGABE` die erzeugten Excel-, PDF- und IFC-Dateien, `HSRB_DOKUBILDER=<docs>` erneuert mit dem Test `Dokubilder` die Bilder für README und Handbuch und mit `HandbuchTests` die Dateien `docs/Manual.*.html`. Letzteres ist nach jeder Änderung an Handbuch, Oberflächentexten, Design oder Version nötig, sonst schlagen Test und `build.ps1` fehl.

## Architektur

`Core` (Modell, Berechnung, Prüfung, Listen, Texte) ← `Data` (EF Core, Rechte, Protokoll) ← `Export` (Ausgaben, Importe) ← `Web` (Blazor, Anmeldung, Dienst).

**Feldangaben steuern alles.** Das Attribut `[Feld(...)]` an den Modelleigenschaften ist die einzige Quelle für Formulare, Fachlisten, Excel-Vorlage und -Import, PDF, IFC-Merkmale, Rechte, „Werte übernehmen“, Verlauf und Konfliktdialog. Ein neues Feld braucht: Eigenschaft mit `[Feld]`, Texte `F_<Name>` in vier Sprachen, Migration. Eigene Masken nur, wo das nicht reicht.

**Kosten** (`Kostenrechnung.cs`) sind ein eigenes Recht (`Projektrolle.Kosten`), das der Dienst prüft: Preise dürfen ohne dieses Recht auch in Ausgaben, Verlauf und JSON nicht erscheinen. Kostenrahmen und Kostenberechnung werden nie addiert.

**Handbuch:** `Web/Handbuch/<sprache>.md`, online unter `/handbuch`. `{{Schluessel}}` setzt den Oberflächentext ein, `bild:name` ein Bild aus `wwwroot/handbuch/<sprache>/`. Überschriften brauchen `{#kennung}`, in allen Sprachen dieselbe; der Knopf „?“ verweist darauf (`Kapitel` in `Hauptlayout.razor`).

**`Liste.Alle`** (`Core/Fachlogik/Listen.cs`) beschreibt die Fachlisten. Die Reihenfolge ist zugleich die Importreihenfolge (Räume vor Wänden vor Fenstern).

**Berechnete Werte werden nie gespeichert** (`Berechnung.cs`). Bei der Lüftung ist je nach `Luftvorgabe` entweder Luftwechsel oder Zuluft führend.

**Alle Zugriffe laufen über `Raumbuchdienst`.** Dort sitzen Rechteprüfung, Eindeutigkeit, Versionsvergleich (`Version` je Datensatz, sonst Konflikt mit beiden Ständen) und Protokoll. Oberfläche und Endpunkte prüfen Rechte nur zusätzlich für die Anzeige.

**Ereignisse aus anderen Sitzungen** (`Aenderungsmelder`, `Anwesenheit`) kommen mit der Sprache des Auslösers an. Handler deshalb immer in `Sitzung.InMeinerSprache(...)` ausführen, sonst vermischen sich die Sprachen.

**Anmeldeseiten** (`Web/Konto/`) setzen Cookies und laufen ohne Interaktivität (`ExcludeFromInteractiveRouting`), alle übrigen ohne Prerendering.

**Texte** liegen nur in `Core/Texte*.resx` (Englisch ist die neutrale Fassung). Zugriff in Razor über `T("…")` und `F("…", …)`. Präfixe: `F_` Feld, `B_` berechnet, `G_` Gruppe, `Typ_`/`Typen_`, `E_` Enum, `K_` Katalog, `Pruef_`, `A_` Ausgabe, `I_` Import, `U_` Oberfläche, `C_` Konsole, `H_` Hilfe.

**Design:** `src/HSRaumbuch.Web/wwwroot/design/` und `Design/` sind Kopien aus `D:\Claude\HS-CoopDesign\design-web\`. Nur dort ändern und mit `Design-Abgleich.ps1 -Projekt D:\Claude\HS-Raumbuch` übernehmen. Eigenes CSS gehört in `wwwroot/app.css`.

## Zu beachten

- **PDFsharp-MigraDoc bleibt auf 6.2.4** (`[6.2.4]`): letzte Fassung unter MIT, ab 6.5.0 gilt AGPL-3.0. `THIRD-PARTY-NOTICES.txt` bei Paketänderungen nachführen.
- Der Datenordner (`%ProgramData%\HubeSoft\HS-Raumbuch`) enthält Kennwort-Prüfwerte und den Zertifikatsschlüssel. Das Setup beschränkt ihn auf Administratoren und das Dienstkonto.
- Die `AppId` in `installer/HS-Raumbuch.iss` nie ändern. Die Version steht nur in `src/Directory.Build.props`; `build.ps1` verlangt sie auch in allen vier `ReadMe*.txt`.
- Die Ausgabe ist an VDI 6070 nur orientiert. Keine Konformität behaupten; der Normtext liegt nicht vor.
- `vb6/Raumbuch/VDI3805/` enthält Herstellerdaten und Normentwürfe und ist von Git ausgeschlossen. Beispieldaten in Tests und Demoprojekt sind frei erfunden, das soll so bleiben.
- VB6-Quellen sind Windows-1252 mit CRLF. Gebaut werden können sie hier nicht (keine VB6-IDE, Datenbanken entfernt).
