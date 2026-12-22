#Requires -Version 5.1
<#
  Baut HS-Raumbuch.exe (64 Bit) und erstellt die Weitergabe-Pakete:
    dist\HS-Raumbuch\             (eigenständig, keine .NET-Installation nötig)
    dist\HS-Raumbuch.zip          (portable Version)
    dist\HS-Raumbuch_Setup.exe    (Installationsprogramm, benötigt Inno Setup 6)
  Die Dateinamen enthalten bewusst keine Versionsnummer; ein neuer Build ersetzt den alten.
  Programmname (<AssemblyName>) steht in src\HSRaumbuch.Web\HSRaumbuch.Web.csproj, die Version (<Version>)
  ausschließlich in src\Directory.Build.props.
  -OhneTests überspringt die Tests (falls ein Ordner tests\ existiert), -OhneSetup das Installationsprogramm.
#>
param([switch]$OhneTests, [switch]$OhneSetup)
$ErrorActionPreference = 'Stop'
$root    = $PSScriptRoot
$projekt = Join-Path $root 'src\HSRaumbuch.Web\HSRaumbuch.Web.csproj'
$props   = Join-Path $root 'src\Directory.Build.props'

$version = ([xml](Get-Content -LiteralPath $props -Raw -Encoding UTF8)).Project.PropertyGroup.Version |
           Where-Object { $_ } | Select-Object -First 1
$prog    = ([xml](Get-Content -LiteralPath $projekt -Raw -Encoding UTF8)).Project.PropertyGroup.AssemblyName |
           Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw "<Version> fehlt in $props." }
if (-not $prog)    { throw "<AssemblyName> fehlt in $projekt." }

# Alle vier ReadMe-Dateien müssen zur Version passen (Kopfzeile und Versionsliste)
$v = [regex]::Escape($version)
foreach ($datei in 'ReadMe.txt', 'ReadMe.de.txt', 'ReadMe.es.txt', 'ReadMe.fr.txt') {
    $readme = Get-Content -LiteralPath (Join-Path $root $datei) -Raw -Encoding UTF8
    if ($readme -notmatch "(?m)^$([regex]::Escape($prog)) $v\s*$" -or $readme -notmatch "(?m)^$v\s") {
        throw "$datei nennt '$prog $version' nicht in Kopfzeile und Versionsliste – bitte nachtragen."
    }
}

# Texte: alle Schlüssel in allen vier Sprachen, gleiche Platzhalter
& (Join-Path $root 'tools\Pruefe-Sprachen.ps1')

if (-not $OhneTests) {
    Write-Host 'Führe Tests aus (Projekte gleichzeitig, braucht Microsoft Edge) …'
    & dotnet test (Join-Path $root 'HS-Raumbuch.slnx') --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { throw "Tests fehlgeschlagen (Exitcode $LASTEXITCODE)." }
}

$dist  = Join-Path $root 'dist'
$paket = Join-Path $dist $prog
if (Test-Path -LiteralPath $paket) { Remove-Item -LiteralPath $paket -Recurse -Force }

Write-Host "Baue $prog $version …"
& dotnet publish $projekt -c Release -r win-x64 --self-contained true -o $paket --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw "dotnet publish fehlgeschlagen (Exitcode $LASTEXITCODE)." }

# Nur weitergeben, was zum Ausführen nötig ist; web.config gilt nur für IIS
Get-ChildItem -LiteralPath $paket -File |
    Where-Object { $_.Extension -eq '.pdb' -or $_.Name -in 'web.config', 'createdump.exe' } |
    Remove-Item -Force
foreach ($datei in 'LICENSE.txt', 'THIRD-PARTY-NOTICES.txt', 'ReadMe.txt', 'ReadMe.de.txt', 'ReadMe.es.txt', 'ReadMe.fr.txt') {
    Copy-Item -LiteralPath (Join-Path $root $datei) $paket
}
# Handbuch als HTML und PDF; im Paket liegen die Bilder unter wwwroot\handbuch
foreach ($sprache in 'de', 'en', 'es', 'fr') {
    $handbuch = Get-Content -LiteralPath (Join-Path $root "docs\Manual.$sprache.html") -Raw -Encoding UTF8
    if (-not $handbuch.Contains(" · $version</div>")) { throw "docs\Manual.$sprache.html passt nicht zur Version $version – mit HSRB_DOKUBILDER neu erzeugen (siehe CLAUDE.md)." }
    [IO.File]::WriteAllText((Join-Path $paket "Manual.$sprache.html"), $handbuch.Replace('../src/HSRaumbuch.Web/wwwroot/', 'wwwroot/'))
    Copy-Item -LiteralPath (Join-Path $root "docs\Manual.$sprache.pdf") $paket
}

$zip = "$paket.zip"
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -Path $paket -DestinationPath $zip

if ($OhneSetup) { Write-Host "Fertig: $paket`n        $zip"; return }

# Installationsprogramm mit Inno Setup 6 (https://jrsoftware.org/isinfo.php)
$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
          "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
          "$env:ProgramFiles\Inno Setup 6\ISCC.exe") |
        Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 nicht gefunden (ISCC.exe). Installieren: winget install JRSoftware.InnoSetup --scope user' }

$setup = Join-Path $dist "${prog}_Setup.exe"
if (Test-Path -LiteralPath $setup) { Remove-Item -LiteralPath $setup -Force }
Write-Host "Erstelle Installationsprogramm …"
& $iscc /Q "/DAppVersion=$version" "/DSourceDir=$paket" "/DOutputDir=$dist" (Join-Path $root 'installer\HS-Raumbuch.iss')
if ($LASTEXITCODE -ne 0) { throw "Inno Setup fehlgeschlagen (Exitcode $LASTEXITCODE)." }

Write-Host "Fertig: $paket"
Write-Host "        $zip"
Write-Host "        $setup"
