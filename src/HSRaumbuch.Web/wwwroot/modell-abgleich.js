// Vergleicht die Türen und Fenster des Raumbuchs mit denen im Gebäudemodell. Rechnet nur und zeichnet nichts.
// Raumbuch: mm im Modell, x nach Osten, y nach Norden, z nach oben. Modell: m, x nach Osten, y nach oben, z nach Süden, bezogen auf „ursprung“.
const M = 0.001, WAND = 500, RAND = 150; // WAND: mm, wenn die Wanddicke nicht erfasst ist

/** Lage eines Modellbauteils zu einer Geraden: längs ab „a“ und quer nach außen, in mm. */
function lage(b, p, q) {
  const l = Math.hypot(q.x - p.x, q.y - p.y); if (l < 1) return null;
  const dx = (q.x - p.x) / l, dy = (q.y - p.y) / l; let s0 = Infinity, s1 = -Infinity, q0 = Infinity, q1 = -Infinity;
  for (const [x, y] of b.punkte) { const s = (x - p.x) * dx + (y - p.y) * dy, a = (y - p.y) * dx - (x - p.x) * dy; s0 = Math.min(s0, s); s1 = Math.max(s1, s); q0 = Math.min(q0, a); q1 = Math.max(q1, a); }
  return { l, s0, s1, q0, q1 };
}
const ueberdeckt = (a0, a1, b0, b1) => (Math.min(a1, b1) - Math.max(a0, b0)) / Math.max(1, Math.min(a1 - a0, b1 - b0)); // Anteil am kürzeren Stück

/** Abstand der Mitten in mm oder null, wenn das Modellbauteil nicht an dieser Stelle sitzt. */
function abstand(o, b) {
  const inWand = g => g && g.q1 >= -RAND && g.q0 <= (o.dicke || WAND) + RAND && g.s1 - g.s0 >= 0.8 * (g.q1 - g.q0); // sonst zählte ein Bauteil der Wand um die Ecke
  const hoehe = o.lageAngenommen || o.hoeheAngenommen ? ueberdeckt(o.boden, o.boden + o.wandhoehe, b.unten, b.oben) : ueberdeckt(o.unten, o.unten + o.hoehe, b.unten, b.oben);
  if (hoehe < 0.5) return null;
  if (!o.lageAngenommen) { const g = lage(b, o.von, o.bis); return inWand(g) && ueberdeckt(0, g.l, g.s0, g.s1) >= 0.5 ? Math.abs((g.s0 + g.s1 - g.l) / 2) : null; }
  // Abstand nicht erfasst: Es genügt ein Bauteil derselben Art irgendwo in derselben Wand
  for (let i = 1; i < o.wand.length; i++) { const g = lage(b, o.wand[i - 1], o.wand[i]); if (inWand(g) && ueberdeckt(0, g.l, g.s0, g.s1) >= 0.5) return 0; }
  return null;
}

/** Jedes Bauteil im Modell zählt höchstens einmal. Liefert die Öffnungen ohne Gegenstück und die Zahl der verglichenen. */
export function vergleichen(oeffnungen, modell) {
  const [ox, oy, oz] = modell.ursprung, bauteile = modell.oeffnungen.map(b => ({ art: b.art, unten: (b.unten + oy) / M, oben: (b.oben + oy) / M, punkte: Array.from({ length: b.punkte.length / 2 }, (_, i) => [(b.punkte[2 * i] + ox) / M, -(b.punkte[2 * i + 1] + oz) / M]) }));
  const liste = [];
  for (const o of oeffnungen) {
    const da = o.lagen.filter(l => l.raum in modell.raeume); if (!da.length) continue; // Raum gehört zu einem anderen Modell
    const fest = da.filter(l => !l.lageAngenommen), lagen = fest.length ? fest : da, partner = [];
    bauteile.forEach((b, i) => { if (b.art !== o.art) return; const a = lagen.map(l => abstand(l, b)).filter(x => x !== null); if (a.length) partner.push([Math.min(...a), i]); });
    liste.push({ kennung: o.kennung, lage: lagen[0], partner: partner.sort((a, b) => a[0] - b[0]).map(p => p[1]) });
  }
  // Größte Zuordnung: Ist der Partner vergeben, weicht der andere nach Möglichkeit aus. Bekannte Lagen zuerst, sie sind eindeutiger.
  const vergeben = new Map();
  const suchen = (o, gesehen) => o.partner.some(i => { if (gesehen.has(i)) return false; gesehen.add(i); if (vergeben.has(i) && !suchen(vergeben.get(i), gesehen)) return false; vergeben.set(i, o); return true; });
  const ohne = new Set([...liste].sort((a, b) => a.lage.lageAngenommen - b.lage.lageAngenommen).filter(o => !suchen(o, new Set())));
  return { fehlt: liste.filter(o => ohne.has(o)), verglichen: liste.length };
}
