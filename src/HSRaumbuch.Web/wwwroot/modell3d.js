// Ansicht eines ganzen Gebäudemodells. Bauteile kommen aus der IFC-Datei (ifc-leser.js), die Räume aus dem Raumbuch.
// Räume: mm im Modell, x nach Osten, y nach Norden, z nach oben. Zeichnung: m, x nach Osten, y nach oben, z nach Süden.
import * as T from './lib/three/three.module.js';
import { OrbitControls } from './lib/three/OrbitControls.js';
import { vergleichen } from './modell-abgleich.js';

const M = 0.001, kontrast = matchMedia('(forced-colors: active)');
function farbe(name) { const s = document.createElement('span'); s.style.color = name; document.body.append(s); const f = getComputedStyle(s).color; s.remove(); return new T.Color(f); }

export function starten(ziel, leser, adresse, raeume, oeffnungen, seite) {
  const maler = new T.WebGLRenderer({ antialias: true, alpha: true }); // wirft ohne WebGL
  maler.setPixelRatio(Math.min(devicePixelRatio, 2)); maler.domElement.setAttribute('aria-hidden', 'true'); ziel.append(maler.domElement);
  const szene = new T.Scene(), kamera = new T.PerspectiveCamera(40, 1, 0.1, 1000), steuerung = new OrbitControls(kamera, maler.domElement); steuerung.enableDamping = false;
  const sonne = new T.DirectionalLight(0xffffff, 1.4); sonne.position.set(3, 8, 5); szene.add(new T.HemisphereLight(0xffffff, 0x9a9a9a, 2.4), sonne);
  const bau = new T.Group(), zimmer = new T.Group(), nur = new T.Group(); szene.add(bau, zimmer, nur); // nur: Türen und Fenster, die es nur im Raumbuch gibt
  let modell = null, geschoss = null, art = 'durchsichtig', mitRaeumen = true, mitNur = true, abgleich = { fehlt: [], verglichen: 0 }, gewaehlt = null, geplant = 0, beendet = false, radius = 10;

  const zeichnen = () => {
    geplant = 0; if (beendet) return;
    // Nah- und Ferngrenze folgen dem Abstand, sonst flimmern Flächen in großen Modellen
    const d = kamera.position.distanceTo(steuerung.target); kamera.near = Math.max(d / 200, 0.02); kamera.far = d + radius * 6; kamera.updateProjectionMatrix();
    maler.render(szene, kamera);
  };
  const planen = () => { if (!geplant && !beendet) geplant = requestAnimationFrame(zeichnen); };
  const leeren = g => { for (const o of [...g.children]) { o.traverse(x => { x.geometry?.dispose(); x.material?.dispose(); }); o.removeFromParent(); } };

  function stoffe() {
    const waehlen = farbe(kontrast.matches ? 'Highlight' : 'var(--link)'), raum = farbe(kontrast.matches ? 'CanvasText' : 'var(--link)');
    for (const n of bau.children) {
      const a = n.userData.deckung, durch = art === 'durchsichtig';
      n.material.opacity = durch ? Math.min(a, 0.22) : a; n.material.transparent = durch || a < 1; n.material.depthWrite = !n.material.transparent; n.material.needsUpdate = true;
      n.visible = art !== 'aus' && (geschoss === null || n.userData.geschoss === geschoss);
    }
    const betont = zimmer.children.some(n => n.userData.id === gewaehlt); // die übrigen treten zurück, sonst geht ein Raum im Inneren unter
    for (const n of zimmer.children) {
      const an = n.userData.id === gewaehlt;
      n.material.color.copy(an ? waehlen : raum); n.material.opacity = an ? 0.85 : betont ? 0.05 : 0.28; n.children[0].material.color.copy(raum); n.children[0].material.opacity = betont && !an ? 0.2 : 1;
      n.visible = (mitRaeumen || an) && (geschoss === null || n.userData.geschoss === geschoss);
    }
    const orange = farbe(kontrast.matches ? 'LinkText' : 'var(--nur-raumbuch)'), kante = farbe(kontrast.matches ? 'CanvasText' : 'var(--text)');
    for (const n of nur.children) {
      n.material.color.copy(orange); n.children[0].material.color.copy(kante);
      n.material.depthTest = n.children[0].material.depthTest = art === 'deckend'; // sonst ginge eine Tür im Inneren hinter den durchscheinenden Räumen unter
      n.visible = mitNur && (geschoss === null || n.userData.geschoss === geschoss);
    }
    planen();
  }

  function nurBauen() {
    leeren(nur); abgleich = vergleichen(oeffnungen, modell);
    const [ox, oy, oz] = modell.ursprung;
    for (const { lage: l } of abgleich.fehlt) {
      const [x, y] = [l.bis.x - l.von.x, l.bis.y - l.von.y].map(w => w * M), breite = Math.hypot(x, y), dicke = (l.dicke || 200) * M; if (breite < 0.001) continue;
      // Quer durch die Wand und beidseits etwas darüber hinaus, sonst verschwindet der Körper in ihr
      const g = new T.BoxGeometry(breite, l.hoehe * M, dicke + 0.08), n = new T.Mesh(g, new T.MeshLambertMaterial({ transparent: true })); n.renderOrder = 3; // nach den Räumen
      const mitte = [(l.von.x + l.bis.x) / 2 * M - y / breite * dicke / 2, (l.von.y + l.bis.y) / 2 * M + x / breite * dicke / 2];
      n.position.set(mitte[0] - ox, (l.unten + l.hoehe / 2) * M - oy, -mitte[1] - oz); n.rotation.y = Math.atan2(y, x);
      n.userData = { geschoss: modell.raeume[l.raum] }; const k = new T.LineSegments(new T.EdgesGeometry(g), new T.LineBasicMaterial({ transparent: true })); k.renderOrder = 4; n.add(k); nur.add(n);
    }
  }
  // Höchstens 500 Kennungen: Die Verbindung zum Server begrenzt die Größe einer Nachricht
  const ergebnis = () => ({ verknuepft: zimmer.children.map(n => n.userData.id), fehlt: abgleich.fehlt.slice(0, 500).map(f => f.kennung), fehltAnzahl: abgleich.fehlt.length, verglichen: abgleich.verglichen });

  function raeumeBauen() {
    leeren(zimmer); if (!modell) return;
    const [ox, oy, oz] = modell.ursprung;
    for (const r of raeume) {
      if (!(r.kennung in modell.raeume)) continue; // gehört zu einem anderen Modell
      const g = new T.ExtrudeGeometry(new T.Shape(r.punkte.map(p => new T.Vector2(p.x * M, p.y * M))), { depth: r.hoehe * M, bevelEnabled: false }); g.rotateX(-Math.PI / 2);
      const n = new T.Mesh(g, new T.MeshLambertMaterial({ transparent: true, depthWrite: false })); n.position.set(r.x * M - ox, r.z * M - oy, -r.y * M - oz); n.renderOrder = 1;
      n.userData = { id: r.id, geschoss: modell.raeume[r.kennung] }; n.add(new T.LineSegments(new T.EdgesGeometry(g), new T.LineBasicMaterial({ transparent: true }))); zimmer.add(n);
    }
    nurBauen(); stoffe();
  }

  function sichtbares() { const b = new T.Box3(); for (const g of [bau, zimmer]) for (const n of g.children) if (geschoss === null || n.userData.geschoss === geschoss) b.expandByObject(n); return b; }
  function blick(kiste, polar, azimut) {
    if (kiste.isEmpty()) return;
    const r = Math.max(kiste.getSize(new T.Vector3()).length() / 2, 0.5), v = T.MathUtils.degToRad(kamera.fov / 2), h = Math.atan(Math.tan(v) * kamera.aspect);
    kiste.getCenter(steuerung.target); kamera.position.setFromSphericalCoords(r / Math.sin(Math.min(v, h)), polar, azimut).add(steuerung.target);
    steuerung.minDistance = 0.5; steuerung.maxDistance = radius * 8; steuerung.update(); planen();
  }
  // Der Ausschnitt richtet sich nach den Räumen, sonst bestimmt ihn oft das Gelände. Sind nur wenige verknüpft, zählt alles Sichtbare.
  function ausschnitt() {
    const alle = zimmer.children.filter(n => geschoss === null || n.userData.geschoss === geschoss), imModell = Object.values(modell?.raeume ?? {}).filter(g => geschoss === null || g === geschoss).length;
    if (!alle.length || alle.length * 2 < imModell) return sichtbares();
    const b = new T.Box3(); for (const n of alle) b.expandByObject(n); return b.expandByScalar(2);
  }
  const zuruecksetzen = () => blick(ausschnitt(), 0.95, 0.55);
  function bewegen(tun) {
    const s = new T.Spherical().setFromVector3(kamera.position.clone().sub(steuerung.target)); tun(s);
    s.radius = T.MathUtils.clamp(s.radius, steuerung.minDistance, steuerung.maxDistance); kamera.position.setFromSpherical(s).add(steuerung.target); steuerung.update(); planen();
  }

  // Anklicken; Ziehen dreht nur
  let gedrueckt = null; const strahl = new T.Raycaster();
  const druecken = e => { gedrueckt = [e.clientX, e.clientY]; };
  const loslassen = e => {
    if (!gedrueckt || Math.hypot(e.clientX - gedrueckt[0], e.clientY - gedrueckt[1]) > 5) return;
    const k = maler.domElement.getBoundingClientRect(); strahl.setFromCamera(new T.Vector2((e.clientX - k.left) / k.width * 2 - 1, 1 - (e.clientY - k.top) / k.height * 2), kamera);
    const raum = strahl.intersectObjects(zimmer.children.filter(n => n.visible), false)[0];
    // Durch deckende Bauteile hindurch wird nichts gewählt
    const davor = raum && art === 'deckend' && strahl.intersectObjects(bau.children.filter(n => n.visible && n.userData.deckung === 1), false)[0];
    gewaehlt = raum && !(davor?.distance < raum.distance - 0.01) ? raum.object.userData.id : null; stoffe(); seite.invokeMethodAsync('Gewaehlt', gewaehlt);
  };
  maler.domElement.addEventListener('pointerdown', druecken); maler.domElement.addEventListener('pointerup', loslassen);

  function anpassen() { const { clientWidth: b, clientHeight: h } = ziel; if (!b || !h) return; maler.setSize(b, h, false); kamera.aspect = b / h; planen(); kamera.updateProjectionMatrix(); }
  const groesse = new ResizeObserver(anpassen), darstellung = new MutationObserver(stoffe);
  steuerung.addEventListener('change', planen); anpassen(); groesse.observe(ziel); darstellung.observe(document.documentElement, { attributeFilter: ['data-theme'] }); kontrast.addEventListener('change', stoffe);

  const arbeiter = new Worker(leser, { type: 'module' });
  const gescheitert = (fehlt, text) => { arbeiter.terminate(); if (text) console.warn(text); if (!beendet) seite.invokeMethodAsync('Gescheitert', fehlt); };
  arbeiter.onerror = e => gescheitert(false, e.message);
  arbeiter.onmessage = ({ data: d }) => {
    if (d.fehlt || d.fehler) { gescheitert(!!d.fehlt, d.fehler); return; }
    arbeiter.terminate(); if (beendet) return; modell = d;
    for (const n of d.netze) {
      const g = new T.BufferGeometry(); g.setAttribute('position', new T.BufferAttribute(n.orte, 3)); g.setIndex(new T.BufferAttribute(n.ecken, 1));
      const [rot, gruen, blau, deckung] = n.farbe, netz = new T.Mesh(g, new T.MeshLambertMaterial({ color: new T.Color(rot, gruen, blau), flatShading: true, side: T.DoubleSide }));
      netz.userData = { geschoss: n.geschoss, deckung }; bau.add(netz);
    }
    modell.netze = null; raeumeBauen(); radius = Math.max(sichtbares().getSize(new T.Vector3()).length() / 2, 1); zuruecksetzen();
    seite.invokeMethodAsync('Geladen', { geschosse: d.geschosse.map(g => ({ id: g.id, name: g.name })), raeume: Object.keys(d.raeume).length, vergleich: ergebnis() });
  };
  arbeiter.postMessage(new URL(adresse, document.baseURI).href);

  return {
    raeume(neu, neueOeffnungen) { raeume = neu; oeffnungen = neueOeffnungen; raeumeBauen(); return ergebnis(); },
    geschoss(id) { geschoss = id; stoffe(); zuruecksetzen(); },
    bauteile(wie) { art = wie; stoffe(); },
    raeumeZeigen(an) { mitRaeumen = an; stoffe(); },
    nurRaumbuchZeigen(an) { mitNur = an; stoffe(); },
    waehlen(id) {
      gewaehlt = id; const n = zimmer.children.find(x => x.userData.id === id);
      if (n && geschoss !== null && n.userData.geschoss !== geschoss) geschoss = null; // sonst bliebe der Raum unsichtbar
      stoffe(); if (n) { const s = new T.Spherical().setFromVector3(kamera.position.clone().sub(steuerung.target)); blick(new T.Box3().setFromObject(n).expandByScalar(4), s.phi, s.theta); }
      return geschoss;
    },
    drehen(grad) { bewegen(s => s.theta += T.MathUtils.degToRad(grad)); },
    zoomen(faktor) { bewegen(s => s.radius /= faktor); },
    oben() { blick(ausschnitt(), 0.0001, 0); },
    zuruecksetzen,
    beenden() {
      beendet = true; arbeiter.terminate(); cancelAnimationFrame(geplant); groesse.disconnect(); darstellung.disconnect(); kontrast.removeEventListener('change', stoffe);
      steuerung.dispose(); leeren(bau); leeren(zimmer); leeren(nur); maler.dispose(); maler.forceContextLoss(); maler.domElement.remove();
    }
  };
}
