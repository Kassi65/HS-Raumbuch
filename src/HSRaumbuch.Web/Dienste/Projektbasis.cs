using HubeSoft.Raumbuch.Daten;
using HubeSoft.Raumbuch.Modell;
using Microsoft.AspNetCore.Components;

namespace HubeSoft.Raumbuch.Web.Dienste;

/// <summary>Grundlage der Projektseiten: Rechte laden, Fehler zeigen, bei Änderungen anderer gesammelt neu laden.</summary>
public abstract class Projektbasis : ComponentBase, IDisposable
{
    [Inject] protected Raumbuchdienst Dienst { get; set; } = default!;
    [Inject] protected Sitzung Sitzung { get; set; } = default!;
    [Inject] protected Katalogspeicher Katalog { get; set; } = default!;
    [Inject] protected NavigationManager Weg { get; set; } = default!;
    [Inject] private Aenderungsmelder Melder { get; set; } = default!;
    [Parameter] public int ProjektId { get; set; }
    protected Rechte Recht { get; private set; } = new(false, null, Fachbereich.Keiner);
    protected Nutzer Ich { get; private set; } = new("", "");
    protected string? Fehler { get; private set; }
    protected bool Bereit { get; private set; }
    private int _geladen; private CancellationTokenSource? _wartet;

    /// <summary>Daten der Seite laden; Rechte stehen schon bereit.</summary>
    protected abstract Task LadenAsync();
    /// <summary>Seiten mit Kosten weisen Nutzer ohne Kostenrecht hier ab.</summary>
    protected virtual bool Erlaubt => true;

    protected override void OnInitialized() => Melder.Geaendert += Gemeldet;
    protected override async Task OnParametersSetAsync() { if (_geladen != ProjektId) { Bereit = false; await NeuAsync(); } }

    protected async Task NeuAsync()
    {
        try
        {
            Ich = await Sitzung.NutzerAsync(); Recht = await Dienst.RechteAsync(Ich, ProjektId);
            if (!Erlaubt) throw new KeinZugriffException();
            await LadenAsync();
            (_geladen, Fehler, Bereit) = (ProjektId, null, true);
        }
        catch (Exception ex) { Fehler = Sitzung.Meldung(ex); }
        StateHasChanged();
    }

    private void Gemeldet(int projekt, int? raum, string wer)
    {
        if (projekt != ProjektId) return;
        _ = InvokeAsync(() => Sitzung.InMeinerSprache(async () =>
        {
            _wartet?.Cancel(); var c = _wartet = new();
            try { await Task.Delay(600, c.Token); await NeuAsync(); } catch (OperationCanceledException) { }
        }));
    }

    public virtual void Dispose() { Melder.Geaendert -= Gemeldet; _wartet?.Cancel(); GC.SuppressFinalize(this); }
}
