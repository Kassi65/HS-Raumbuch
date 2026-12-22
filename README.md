**English** · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md)

# HS-Raumbuch

Room data for planning and operation: one central room book for the whole team, used in the browser.

<p>
  <img src="docs/screenshot-en-hell.png" alt="Room with specialist tabs in light appearance" width="49%">
  <img src="docs/screenshot-en-dunkel.png" alt="Room list in dark appearance" width="49%">
</p>

## Features

- Project → building → floor → area → room, with walls, windows, doors, HVAC, electrical/IT, protection and hygiene, and equipment
- Several people work at the same time. If two people change the same record, a dialog shows both versions; nothing is overwritten silently
- Accounts with roles per project: read, planning (per discipline), site management, administration. Costs have a separate right. Every change is recorded in the history
- Volumes, wall areas, skirting lengths and air changes are always calculated, never stored twice
- Room programme: room types with requirements, target/actual comparison, create missing rooms at the click of a button
- Costs structured by DIN 276: cost framework from the requirements, cost calculation from quantities and prices, bill of quantities for Excel
- Record and compare planning states, changes for any period
- Building site: status and schedule per room and trade, checklists, defects with photos, acceptance report
- Maintenance and flushing dates by due date
- Specialist lists with filters, sorting, saved views and bulk changes
- Output to Excel, Word, PDF, CSV, JSON and IFC 4 (rooms with property sets and quantities, no 3D geometry)
- Import with preview: Excel template, your own room lists (Excel, CSV), rooms from CAD drawings (DXF) and building models (IFC), and radiator data according to VDI 3805 part 6
- User interface and installer in German, English, Spanish and French; light, dark and Windows contrast themes; fully keyboard operable
- Data stays on your own server in a single SQLite database, with daily backups

The structure of the output is *oriented* towards VDI 6070. Conformity with the guideline has not been checked and is not claimed.

## Manual

The manual is built in: the **?** button opens the chapter for the current page. It covers installation, the certificate and every screen. It is also available as a file: [docs/Manual.en.html](docs/Manual.en.html) (download and open in a browser), and in the program folder.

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
