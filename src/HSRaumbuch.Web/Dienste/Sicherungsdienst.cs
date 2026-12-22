using HubeSoft.Raumbuch.Daten;

namespace HubeSoft.Raumbuch.Web.Dienste;

/// <summary>Sichert täglich zur eingestellten Stunde und hält Projektstände fest. War der Rechner dann aus, wird beim Start nachgeholt.</summary>
public sealed class Sicherungsdienst(Pfade pfade, Einstellungen e, Raumbuchdienst dienst, ILogger<Sicherungsdienst> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ende)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMinutes(1), ende);
            while (true)
            {
                var stunde = Math.Clamp(e.BackupHour, 0, 23);
                var faellig = DateTime.Today.AddHours(stunde);
                if (faellig > DateTime.Now) faellig = faellig.AddDays(-1);
                if (Letzte() < faellig)
                    try
                    {
                        log.LogInformation("Sicherung erstellt: {Datei}", await Datenbankpflege.SichernAsync(pfade.Datenbank, pfade.Sicherungen));
                        Datenbankpflege.Aufraeumen(pfade.Sicherungen, Math.Max(1, e.BackupKeep));
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException) { log.LogError(ex, "Sicherung fehlgeschlagen"); }
                try { await dienst.StaendeAutomatischAsync(DateTime.UtcNow); }
                catch (Exception ex) when (ex is not OperationCanceledException) { log.LogError(ex, "Projektstände konnten nicht gespeichert werden"); }
                await Task.Delay(TimeSpan.FromMinutes(20), ende);
            }
        }
        catch (OperationCanceledException) { }
    }

    public DateTime Letzte() => Directory.Exists(pfade.Sicherungen)
        ? Directory.EnumerateFiles(pfade.Sicherungen, "raumbuch-*-auto.db").Select(File.GetLastWriteTime).DefaultIfEmpty().Max() : default;
}
