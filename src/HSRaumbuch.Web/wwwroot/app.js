// Kleine Hilfen, die Blazor nicht selbst mitbringt
document.getElementById('neu-laden')?.addEventListener('click', () => location.reload());
window.raumbuch = {
  laden(url) { const a = document.createElement('a'); a.href = url; a.download = ''; document.body.append(a); a.click(); a.remove(); },
  // Wer schon in ein Feld schreibt, behält den Fokus, sonst ginge die Eingabe verloren
  fokusSeite() { const h = document.querySelector('h1'); if (h && !document.activeElement?.matches('input, select, textarea')) { h.tabIndex = -1; h.focus(); } }
};
