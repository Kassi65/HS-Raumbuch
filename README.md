**English** · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md)

# HS-Raumbuch

HS-Raumbuch is a free, open-source room book (room data sheets) for construction projects. All room information is kept in one place, and the whole team works on it at the same time in the browser: from the first room programme to acceptance on site.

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

- **One source for everyone.** Each piece of information is entered once. Quantities, costs and reports are derived from it and always match.
- **Real teamwork.** Changes by others appear immediately. If two people change the same thing, you choose which version counts; nothing is overwritten silently.
- **Your data stays with you.** The program runs on your own Windows computer in the network: no cloud, no subscription, no limit on the number of users.
- **Set up quickly.** One installer is all you need. No database server, IIS or .NET required; workplaces only need a browser.
- **Traceable.** The history shows who changed what and when, with old and new values.
- **Four languages, accessible.** German, English, Spanish and French, with everyone using their own language in the same project. Fully keyboard operable, with light, dark and contrast themes.

## Features

**Rooms and components**
- Project → building → floor → zone → room, with search and room tree
- Architecture, walls, windows with sun protection, doors with access control, floor and ceiling structures with colours
- Heating, cooling, ventilation, radiators, sanitary fixtures, service connections, drainage
- Luminaires, power and data connections, fire detectors
- Fire, sound and thermal protection, accessibility, hygiene, drinking water
- Furniture, equipment and laboratory fittings
- Volumes, wall areas, skirting and air volumes are always calculated
- Duplicate rooms, copy values from other rooms, attach plans and photos

**Requirements and costs**
- Room types with requirements, target/actual comparison, create missing rooms at the click of a button
- Areas according to the German standard DIN 277
- Cost framework from the requirements and cost calculation from quantities and prices, structured by DIN 276
- Central price list and separate prices for each project, list of missing prices
- Quantities per trade for Excel as a basis for tenders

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
- Output: room data sheets (PDF, Word), quantities, property lists, security equipment, Excel, CSV, JSON and IFC 4

**Administration and security**
- Roles per project: read, planning (per discipline), site management, administration; separate right for costs
- Customisable catalogues in four languages
- Encrypted connection with a generated certificate or your own
- Daily backup and a backup before every update

## Limits

- Save DWG files as DXF first, and old `.xls` files as `.xlsx`
- No 3D view; the IFC output contains rooms, doors and windows with properties and quantities, but no geometry
- No GAEB files (German tender exchange format)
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
