**English** · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md)

# HS-Raumbuch

HS-Raumbuch is a free, open-source room book (room data sheets) for construction projects. All room information is kept in one place, and the whole team works on it at the same time in the browser: from the first room programme to acceptance on site.

The idea is not new: the first room book by HubeSoft.de was created in 2003 as a Windows program in Visual Basic 6. HS-Raumbuch builds on that experience, but was developed completely from scratch in 2026: as a web application for the whole team.

<p>
  <img src="docs/screenshot-en-hell.png" alt="Room with specialist tabs in light appearance" width="49%">
  <img src="docs/screenshot-en-dunkel.png" alt="Room list in dark appearance" width="49%">
</p>

## What it is made for

The focus is on **design, construction documents and the building site**. HS-Raumbuch is for architects, engineers, specialist planners, site managers and clients who currently keep room data in many separate Excel lists.

- **Design:** define requirements, create rooms, keep an eye on areas and the cost framework
- **Construction documents:** describe finishes, doors, windows and services for each room, calculate quantities and costs
- **Building site:** follow status and schedule, record defects, accept trades

Maintenance dates are included as well. HS-Raumbuch is not a complete facility management system.

## Strengths

- **Runs in the browser.** Nothing is installed at the workplaces. Office and building site use the same web application, on a PC, tablet or smartphone.
- **Made for many users at once.** The whole team works on the same project with their own accounts and rights. Changes by others appear immediately. If two people change the same thing, you choose which version counts; nothing is overwritten silently.
- **One source for everyone.** Each piece of information is entered once. Quantities, costs and reports are derived from it and always match.
- **Every room in 3D.** Walls, windows, doors and radiators are drawn directly from the room data. Rotate, zoom and pan in the browser, without CAD software or a plug-in. If you have an IFC model, you also see the whole building with its rooms.
- **Your data stays with you.** The program runs on your own Windows computer in the network: no cloud, no subscription, no limit on the number of users.
- **Set up quickly.** One installer is all you need. No database server, IIS or .NET required; workplaces only need a browser.
- **Traceable.** The history shows who changed what and when, with old and new values.
- **Four languages, accessible.** German, English, Spanish and French, with everyone using their own language in the same project. Fully keyboard operable, with light, dark and contrast themes.

## 3D views

Both views run in the browser and are drawn from the room data and the IFC file. The pictures show the demo project with an invented building.

<table>
  <tr>
    <td width="50%" valign="top"><a href="src/HSRaumbuch.Web/wwwroot/handbuch/en/raum-3d.png"><img src="src/HSRaumbuch.Web/wwwroot/handbuch/en/raum-3d.png" alt="Single room in 3D with dimensions, windows, door and radiator"></a><br>A single room, drawn from its walls, windows, doors and radiators</td>
    <td width="50%" valign="top"><a href="docs/modell-en-deckend.png"><img src="docs/modell-en-deckend.png" alt="Whole building in 3D with solid components"></a><br>The whole building from an IFC file</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><a href="docs/modell-en-durchsichtig.png"><img src="docs/modell-en-durchsichtig.png" alt="Transparent building with its rooms and a highlighted door"></a><br>Rooms inside the building; the door in orange is in the room book but missing from the model</td>
    <td width="50%" valign="top"><a href="docs/modell-en-geschoss.png"><img src="docs/modell-en-geschoss.png" alt="Ground floor of the building with a selected room"></a><br>A single storey with a selected room</td>
  </tr>
</table>

## Features

**Rooms and components**
- Project → building → floor → zone → room, with search and room tree
- Architecture, walls, windows with sun protection, doors with access control, floor and ceiling structures with colours
- Heating, cooling, ventilation, radiators, sanitary fixtures, service connections, drainage
- Luminaires, power and data connections, fire detectors
- Fire, sound and thermal protection, accessibility, hygiene, drinking water
- Furniture, equipment and laboratory fittings
- Volumes, wall areas, skirting and air volumes are always calculated
- 3D view of each room to rotate and zoom, from the imported outline or calculated from the walls
- Model view of the whole building from an IFC file: show single storeys, click a room and open its data
- See differences: doors and windows that are in the room book but missing from the IFC model are highlighted and listed
- Room data back into the model: a copy of the IFC file whose rooms carry the room book data as properties; everything else stays unchanged
- Stairwells, shafts and atria across several storeys: requirements, smoke extraction and shared equipment once for the whole unit, areas and components per storey
- Reference indicator and classification code for buildings, rooms and components, also via Excel and in IFC
- Own properties for rooms, for example as required by the client: text, number, yes/no or selection, with targets on the room type, in lists, Excel and IFC
- Duplicate rooms, copy values from other rooms, attach plans and photos

**Requirements and costs**
- Room types with requirements, own targets per room, target/actual comparison (met, deviation, open), create missing rooms at the click of a button
- Areas according to the German standard DIN 277
- Cost framework from the requirements and cost calculation from quantities and prices, structured by DIN 276
- Central price list and separate prices for each project, list of missing prices
- Quantities per trade for Excel as a basis for tenders
- Tendering with GAEB DA XML 3.3 and 3.4 (German exchange format): export specification (X81), cost estimate (X82) and request for bids (X83), import bids (X84) and take over prices

**Project development**
- Record and compare planning states, with a chart and differences in quantities and costs
- All changes for any period, filtered by person and type

**Building site**
- Status per room and trade, schedule as a bar chart, delays highlighted
- Checklists, defects with photos, deadlines and companies, also on a tablet
- Acceptance with a report and signature fields, checklist also for printing

**Maintenance**
- Maintenance and flushing dates by due date, mark several as done at once

**Lists, import and output**
- Lists across all rooms with filters, sorting, saved views and bulk edits
- Import with preview: Excel template, your own room lists (Excel, CSV), CAD drawings (DXF), building models (IFC), radiator data according to VDI 3805 part 6
- Output: room data sheets (PDF, Word), quantities, property lists, security equipment, Excel, CSV, JSON, GAEB and IFC 4

**Administration and security**
- Roles per project: read, planning (per discipline), site management, administration; separate right for costs
- Customisable catalogues in four languages
- Encrypted connection with a generated certificate or your own
- Daily backup and a backup before every update

## Comparison with the VDI 6070 guideline

There is a dedicated German guideline for room books: [VDI 6070 Part 1 “Room book – General requirements and fundamentals”](https://www.vdi.de/en/home/vdi-standards/details/vdi-6070-blatt-1-raumbuch-allgemeine-anforderungen-und-grundlagen), issued in June 2024. It describes the fundamentals, an organisational structure and contents for the phases of conception, planning, construction, and operation and use. Parts 2 to 5 on the individual phases were still in preparation when it was published.

| Topic of the guideline | HS-Raumbuch | Status |
|---|---|---|
| Form: printed sheet, table, database with open interfaces or part of a BIM model | Database with a web interface; exchange via IFC, Excel, CSV and JSON; room data sheets as PDF and Word. Room data can be written to a copy of the IFC model, but not directly into a CAD program | yes |
| Room data across all trades | Architecture, HVAC, electrical/IT, protection, hygiene and equipment for each room | yes |
| Conception | Requirements, room types, target/actual comparison, cost framework | yes |
| Planning | Components and services for each room, quantities, costs, comparison of planning states | yes |
| Construction | Status, schedule, checklists, defects, acceptance per room and trade | yes |
| Operation and use | Maintenance and flushing dates, no complete facility management | partly |
| Machine-readable data, reference to IFC (DIN EN ISO 16739-1) | IFC 4 with rooms, room types, targets, equipment, doors, windows, properties and quantities; 3D geometry only for rooms from an IFC model | partly |
| Templates for printed room book sheets | Own room data sheets, not the templates of the guideline | partly |
| Organisational structure and structure attributes | Fixed structure from project to room; property list oriented towards it, not checked in detail | partly |
| Reference indicators | One indicator per building, storey, zone, room and component, unique within the project. The project defines the structure; the rules of the guideline are not built in | partly |
| Classification (DIN EN ISO 12006) | Code from a system of your choice per building, storey, zone, room unit, room, room type and component, written to IFC as a classification reference. No system is included, codes are not checked | partly |

The basis is the [publicly available part of the guideline](https://www.vdi.de/fileadmin/pages/vdi_de/redakteure/richtlinien/inhaltsverzeichnisse/3542162.pdf) with table of contents, introduction and scope. The full text was not evaluated. The comparison is our own assessment, not a check and not a claim of conformity.

Other rules HS-Raumbuch is oriented towards: DIN 276 (cost structure), DIN 277 (types of area) and VDI 3805 part 6 (reading radiator data).

## Limits

- Save DWG files as DXF first, and old `.xls` files as `.xlsx`
- The model view is for viewing only: components cannot be edited, and saved models are not part of the backup
- The IFC output contains rooms with room type, targets and equipment, doors and windows with properties and quantities. Only rooms imported from an IFC model have 3D geometry
- Own properties exist only for rooms, not for doors, windows or equipment
- GAEB for tendering only: no orders, variations, billing, bid comparison tables or older formats (GAEB 90, GAEB 2000). The files are checked against the GAEB schemas, but the interface is not certified
- Working requires a connection to the server
- The structure is *oriented* towards VDI 6070, DIN 276 and DIN 277. Conformity has not been checked and is not claimed.

## Manual

The manual covers installation, the certificate and every screen: **[Manual.en.pdf](docs/Manual.en.pdf)**. It is also built into the program: the **?** button opens the chapter for the current page.

## Installation

Requirement: Windows 10/11 or Windows Server 2019 or later (64-bit) on **one** computer in the network. The other workplaces only need a current browser.

| File | Description |
|---|---|
| `HS-Raumbuch_Setup.exe` | Installer (recommended). Sets up a Windows service and, if you like, the firewall rule. Requires administrator rights. |
| `HS-Raumbuch.zip` | Portable version for trying out: extract and run `HS-Raumbuch.exe /data:C:\Folder /demo`. This creates a sample project; the password is shown in the window. |

After installation, open <https://localhost:5443> on the server and create the administrator account. Colleagues then use `https://<server name>:5443`.

> **Certificate warning:** The program creates its own certificate, which browsers do not know. The manual describes four ways to get rid of the warning, from installing it on the devices to a purchased certificate. The [ReadMe](ReadMe.txt) has a short version.
>
> **SmartScreen note:** Program and setup are not digitally signed. Windows may report “Windows protected your PC”. Choose *More info › Run anyway*.

## Build it yourself

Required: [.NET SDK 10](https://dotnet.microsoft.com/download) and, for the setup, [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`). The tests use Microsoft Edge.

```powershell
.\build.ps1        # Tests, program, ZIP and setup → dist\
```

## License

HS-Raumbuch is licensed under the [MIT License](LICENSE.txt) – © 2026 [HubeSoft](https://hubesoft.de). Licenses of the included components: [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
