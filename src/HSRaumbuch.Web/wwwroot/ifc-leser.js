// Liest ein IFC-Modell mit web-ifc in einem eigenen Thread. Liefert Dreiecke je Geschoss und Farbe und die Geschosse der Räume.
// Koordinaten: m, x nach Osten, y nach oben, z nach Süden, bezogen auf „ursprung“ (Modelle liegen oft weit vom Nullpunkt).
// Nur die Antwort für diese Datei erlaubt WebAssembly (Program.cs), die Seiten selbst nicht.
import * as W from './lib/web-ifc/web-ifc-api.js';

function lesen(api, m) {
  const zeilen = typ => { const l = api.GetLineIDsWithType(m, typ); return Array.from({ length: l.size() }, (_, i) => api.GetLine(m, l.get(i))); };
  const text = w => w?.value?.toString().trim() || null, liste = w => (Array.isArray(w) ? w : w ? [w] : []).map(x => x.value);

  const geschosse = new Map(zeilen(W.IFCBUILDINGSTOREY).map(g => [g.expressID, { id: g.expressID, name: text(g.LongName) ?? text(g.Name) ?? `#${g.expressID}`, hoehe: Number(g.Elevation?.value ?? 0) }]));
  const ueber = new Map();
  for (const r of zeilen(W.IFCRELAGGREGATES)) for (const t of liste(r.RelatedObjects)) ueber.set(t, r.RelatingObject.value);
  for (const r of zeilen(W.IFCRELCONTAINEDINSPATIALSTRUCTURE)) for (const t of liste(r.RelatedElements)) ueber.set(t, r.RelatingStructure.value);
  const geschoss = id => { for (let i = 0; id !== undefined && i < 30; i++, id = ueber.get(id)) if (geschosse.has(id)) return id; return 0; };
  const raeume = Object.fromEntries(zeilen(W.IFCSPACE).map(r => [r.GlobalId.value, geschoss(r.expressID)]));

  // Erst sammeln, dann je Geschoss und Farbe zu einem Netz verbinden: Tausende einzelne Netze wären zu langsam
  const gruppen = new Map(); let ursprung = null;
  api.StreamAllMeshes(m, f => {
    const g = geschoss(f.expressID);
    for (let i = 0; i < f.geometries.size(); i++) {
      const p = f.geometries.get(i), form = api.GetGeometry(m, p.geometryExpressID), t = p.flatTransformation;
      const v = api.GetVertexArray(form.GetVertexData(), form.GetVertexDataSize()), n = api.GetIndexArray(form.GetIndexData(), form.GetIndexDataSize()); form.delete();
      if (!n.length) continue;
      ursprung ??= [t[12] + t[0] * v[0] + t[4] * v[1] + t[8] * v[2], t[13] + t[1] * v[0] + t[5] * v[1] + t[9] * v[2], t[14] + t[2] * v[0] + t[6] * v[1] + t[10] * v[2]];
      const orte = new Float32Array(v.length / 2); // web-ifc liefert je Ecke Ort und Normale
      for (let k = 0, z = 0; k < v.length; k += 6) for (let a = 0; a < 3; a++) orte[z++] = t[a] * v[k] + t[4 + a] * v[k + 1] + t[8 + a] * v[k + 2] + (t[12 + a] - ursprung[a]);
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
  return { netze, raeume, ursprung: ursprung ?? [0, 0, 0], geschosse: [...geschosse.values()].sort((a, b) => a.hoehe - b.hoehe) };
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
