// Liest ein IFC-Modell mit web-ifc in einem eigenen Thread. Liefert Dreiecke je Geschoss und Farbe, die Geschosse der Räume
// und je Tür und Fenster den Grundriss mit Unter- und Oberkante.
// Koordinaten: m, x nach Osten, y nach oben, z nach Süden, bezogen auf „ursprung“ (Modelle liegen oft weit vom Nullpunkt).
// Nur die Antwort für diese Datei erlaubt WebAssembly (Program.cs), die Seiten selbst nicht.
import * as W from './lib/web-ifc/web-ifc-api.js';

// Konvexe Hülle im Grundriss, als [x, z, …]
function huelle(punkte) {
  const p = [...punkte.values()].sort((a, b) => a[0] - b[0] || a[1] - b[1]); if (p.length < 3) return p.flat();
  const quer = (o, a, b) => (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0]);
  const halb = l => { const h = []; for (const q of l) { while (h.length > 1 && quer(h.at(-2), h.at(-1), q) <= 0) h.pop(); h.push(q); } h.pop(); return h; };
  return [...halb(p), ...halb(p.reverse())].flat();
}

function lesen(api, m) {
  const zeilen = typ => { const l = api.GetLineIDsWithType(m, typ); return Array.from({ length: l.size() }, (_, i) => api.GetLine(m, l.get(i))); };
  const text = w => w?.value?.toString().trim() || null, liste = w => (Array.isArray(w) ? w : w ? [w] : []).map(x => x.value);

  const geschosse = new Map(zeilen(W.IFCBUILDINGSTOREY).map(g => [g.expressID, { id: g.expressID, name: text(g.LongName) ?? text(g.Name) ?? `#${g.expressID}`, hoehe: Number(g.Elevation?.value ?? 0) }]));
  const ueber = new Map();
  for (const r of zeilen(W.IFCRELAGGREGATES)) for (const t of liste(r.RelatedObjects)) ueber.set(t, r.RelatingObject.value);
  for (const r of zeilen(W.IFCRELCONTAINEDINSPATIALSTRUCTURE)) for (const t of liste(r.RelatedElements)) ueber.set(t, r.RelatingStructure.value);
  const geschoss = id => { for (let i = 0; id !== undefined && i < 30; i++, id = ueber.get(id)) if (geschosse.has(id)) return id; return 0; };
  const raeume = Object.fromEntries(zeilen(W.IFCSPACE).map(r => [r.GlobalId.value, geschoss(r.expressID)]));

  // Türen und Fenster samt abgeleiteten Typen; ihre Geometrie kann auch an Einzelteilen hängen
  const arten = new Map(), oeffnungen = new Map();
  for (const [typ, art] of [[W.IFCDOOR, 'tuer'], [W.IFCWINDOW, 'fenster']]) { const l = api.GetLineIDsWithType(m, typ, true); for (let i = 0; i < l.size(); i++) arten.set(l.get(i), art); }
  const oeffnung = id => { for (let i = 0; id !== undefined && i < 5; i++, id = ueber.get(id)) if (arten.has(id)) { if (!oeffnungen.has(id)) oeffnungen.set(id, { art: arten.get(id), unten: Infinity, oben: -Infinity, punkte: new Map() }); return oeffnungen.get(id); } };

  // Erst sammeln, dann je Geschoss und Farbe zu einem Netz verbinden: Tausende einzelne Netze wären zu langsam
  const gruppen = new Map(); let ursprung = null;
  api.StreamAllMeshes(m, f => {
    const g = geschoss(f.expressID), o = oeffnung(f.expressID);
    for (let i = 0; i < f.geometries.size(); i++) {
      const p = f.geometries.get(i), form = api.GetGeometry(m, p.geometryExpressID), t = p.flatTransformation;
      const v = api.GetVertexArray(form.GetVertexData(), form.GetVertexDataSize()), n = api.GetIndexArray(form.GetIndexData(), form.GetIndexDataSize()); form.delete();
      if (!n.length) continue;
      ursprung ??= [t[12] + t[0] * v[0] + t[4] * v[1] + t[8] * v[2], t[13] + t[1] * v[0] + t[5] * v[1] + t[9] * v[2], t[14] + t[2] * v[0] + t[6] * v[1] + t[10] * v[2]];
      const orte = new Float32Array(v.length / 2); // web-ifc liefert je Ecke Ort und Normale
      for (let k = 0, z = 0; k < v.length; k += 6) for (let a = 0; a < 3; a++) orte[z++] = t[a] * v[k] + t[4 + a] * v[k + 1] + t[8 + a] * v[k + 2] + (t[12 + a] - ursprung[a]);
      if (o) for (let k = 0; k < orte.length; k += 3) {
        const [x, y, z] = orte.subarray(k, k + 3); o.unten = Math.min(o.unten, y); o.oben = Math.max(o.oben, y);
        o.punkte.set(Math.round(x * 1000) + '|' + Math.round(z * 1000), [x, z]);
      }
      const farbe = [p.color.x, p.color.y, p.color.z, p.color.w].map(w => Math.round(w * 50) / 50), s = g + '|' + farbe;
      if (!gruppen.has(s)) gruppen.set(s, { geschoss: g, farbe, teile: [] });
      gruppen.get(s).teile.push({ orte, n });
    }
  });
  const netze = [];
  for (const g of gruppen.values()) {
    const orte = new Float32Array(g.teile.reduce((s, t) => s + t.orte.length, 0)), ecken = new Uint32Array(g.teile.reduce((s, t) => s + t.n.length, 0));
    let a = 0, b = 0;
    for (const t of g.teile) { for (let i = 0; i < t.n.length; i++) ecken[b + i] = t.n[i] + a / 3; orte.set(t.orte, a); a += t.orte.length; b += t.n.length; }
    g.teile = null; netze.push({ geschoss: g.geschoss, farbe: g.farbe, orte, ecken });
  }
  return { netze, raeume, oeffnungen: [...oeffnungen.values()].map(o => ({ ...o, punkte: huelle(o.punkte) })), ursprung: ursprung ?? [0, 0, 0], geschosse: [...geschosse.values()].sort((a, b) => a.hoehe - b.hoehe) };
}

onmessage = async e => {
  try {
    const antwort = await fetch(e.data);
    if (!antwort.ok || antwort.redirected) { postMessage({ fehlt: true }); return; }
    const inhalt = new Uint8Array(await antwort.arrayBuffer()), api = new W.IfcAPI();
    api.SetWasmPath(new URL('./lib/web-ifc/', import.meta.url).href, true);
    api.SetBooleanFallback(null); // der zweite Rechner für undichte Körper kostet bei einzelnen Modellen Minuten und ändert am Bild kaum etwas
    await api.Init(undefined, true); api.SetLogLevel(W.LogLevel.LOG_LEVEL_OFF);
    const m = api.OpenModel(inhalt, { COORDINATE_TO_ORIGIN: false }); if (m < 0) throw new Error('IFC');
    const d = lesen(api, m); postMessage(d, d.netze.flatMap(n => [n.orte.buffer, n.ecken.buffer]));
  } catch (x) { postMessage({ fehler: String(x?.message ?? x) }); }
};
