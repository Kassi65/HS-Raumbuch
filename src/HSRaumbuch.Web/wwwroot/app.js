// Kleine Hilfen, die Blazor nicht selbst mitbringt
document.getElementById('neu-laden')?.addEventListener('click', () => location.reload());
window.raumbuch = {
  laden(url) { const a = document.createElement('a'); a.href = url; a.download = ''; document.body.append(a); a.click(); a.remove(); },
  fokusSeite() { const h = document.querySelector('h1'); if (h) { h.tabIndex = -1; h.focus(); } }
};
