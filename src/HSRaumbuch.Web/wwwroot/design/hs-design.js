// HubeSoft-Design für Webprogramme. Quelle: HS-CoopDesign\design-web – in Programmen nicht direkt ändern.
// Im <head> ohne defer laden, damit die Darstellung vor dem ersten Zeichnen feststeht.
window.hsDesign = (() => {
  const dunkel = matchMedia('(prefers-color-scheme: dark)');
  const lesen = () => { try { return localStorage.getItem('hs-darstellung') || 'system'; } catch { return 'system'; } };
  const anwenden = () => {
    const w = lesen();
    document.documentElement.dataset.theme = w === 'dark' || (w === 'system' && dunkel.matches) ? 'dark' : 'light';
  };
  dunkel.addEventListener('change', anwenden);
  anwenden();
  // Reiter mit Pfeiltasten, Pos1 und Ende: im Browser statt im Dienst, damit schnelles Drücken nichts verschluckt
  document.addEventListener('keydown', e => {
    const jetzt = e.target.closest?.('[role=tab]');
    if (!jetzt) return;
    const alle = [...jetzt.closest('[role=tablist]').querySelectorAll('[role=tab]')], i = alle.indexOf(jetzt), n = alle.length;
    const z = { ArrowRight: (i + 1) % n, ArrowLeft: (i + n - 1) % n, Home: 0, End: n - 1 }[e.key];
    if (z === undefined) return;
    e.preventDefault(); alle[z].focus(); alle[z].click();
  });
  return {
    darstellung: lesen,
    setzeDarstellung(w) { try { localStorage.setItem('hs-darstellung', w); } catch { } anwenden(); },
    // Natives <dialog>: Fokusfang und Esc übernimmt der Browser
    dialogOeffnen(d) { if (d && !d.open) { d.showModal(); d.querySelector('[data-fokus], input, select, textarea, button')?.focus(); } },
    dialogSchliessen(d) { if (d?.open) d.close(); }
  };
})();
