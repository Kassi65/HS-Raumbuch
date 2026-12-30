// 3D-Ansicht eines Raums. Die Form berechnet der Dienst (Raumform.cs), hier wird sie nur gezeichnet.
// Raumform: mm, x nach Osten, y nach Norden, Wände im Uhrzeigersinn. Zeichnung: m, x nach Osten, y nach oben, z nach Süden.
import * as T from './lib/three/three.module.js';
import { OrbitControls } from './lib/three/OrbitControls.js';

const M = 0.001, kontrast = matchMedia('(forced-colors: active)');

/** Farben der gewählten Darstellung; bei erzwungenem Kontrast die Systemfarben. */
function farben() {
  const probe = document.createElement('span'); document.body.append(probe);
  const lesen = w => { probe.style.color = w; return getComputedStyle(probe).color; };
  const f = kontrast.matches
    ? { text: 'CanvasText', grund: 'Canvas', linie: 'CanvasText', wand: 'Canvas', boden: 'Canvas', glas: 'Highlight', tuer: 'GrayText', heizung: 'CanvasText' }
    : { text: 'var(--text)', grund: 'var(--card)', linie: 'var(--subtle)', wand: '#e9e7e1', boden: '#b9b4aa', glas: '#8fc4e8', tuer: '#a9825a', heizung: '#f4f4f2' };
  for (const k in f) f[k] = lesen(f[k]);
  probe.remove(); return f;
}

/** Wand als Abwicklung: Abschnitte mit Anfangslänge, Richtung und Blickrichtung ins Rauminnere. */
function abwickeln(wand, mitte) {
  const p = wand.punkte.map(q => new T.Vector3((q.x - mitte.x) * M, 0, -(q.y - mitte.y) * M)), l = [];
  let s = 0;
  for (let i = 1; i < p.length; i++) {
    const weg = p[i].clone().sub(p[i - 1]), laenge = weg.length();
    if (laenge < 1e-6) continue;
    const lauf = weg.divideScalar(laenge);
    l.push({ von: s, bis: s + laenge, start: p[i - 1], lauf, innen: new T.Vector3(-lauf.z, 0, lauf.x) }); s += laenge;
  }
  return { abschnitte: l, laenge: s };
}
const ort = (a, s, hoch, vor = 0) => a.start.clone().addScaledVector(a.lauf, s - a.von).addScaledVector(a.innen, vor).setY(hoch);

/** Fläche(n) auf der Wand, an den Knicken geteilt. Sichtbar nur vom Raum aus: So sieht man von außen immer hinein. */
function flaeche(ziel, w, s0, s1, h0, h1, vor) {
  for (const a of w.abschnitte) {
    const x0 = Math.max(s0, a.von), x1 = Math.min(s1, a.bis);
    if (x1 - x0 < 1e-6 || h1 - h0 < 1e-6) continue;
    const [p, q, r, t] = [ort(a, x0, h0, vor), ort(a, x1, h0, vor), ort(a, x1, h1, vor), ort(a, x0, h1, vor)];
    for (const v of [p, q, r, p, r, t]) { ziel.orte.push(v.x, v.y, v.z); ziel.normalen.push(a.innen.x, 0, a.innen.z); }
  }
}
const sammeln = () => ({ orte: [], normalen: [] });
function netz(s, material) {
  const g = new T.BufferGeometry();
  g.setAttribute('position', new T.Float32BufferAttribute(s.orte, 3)); g.setAttribute('normal', new T.Float32BufferAttribute(s.normalen, 3));
  return new T.Mesh(g, material);
}

export function starten(ziel, form, beschriftung) {
  const maler = new T.WebGLRenderer({ antialias: true, alpha: true }); // wirft ohne WebGL
  maler.setPixelRatio(Math.min(devicePixelRatio, 2)); maler.domElement.setAttribute('aria-hidden', 'true'); ziel.append(maler.domElement);
  const szene = new T.Scene(), kamera = new T.PerspectiveCamera(40, 1, 0.05, 1000), steuerung = new OrbitControls(kamera, maler.domElement);
  steuerung.maxPolarAngle = Math.PI / 2 - 0.02; steuerung.enableDamping = false;
  const oben = new T.HemisphereLight(0xffffff, 0xb8b8b8, 2.7), sonne = new T.DirectionalLight(0xffffff, 1.2); sonne.position.set(3, 8, 5); szene.add(oben, sonne);
  let modell = null, schilder = [], radius = 1, geplant = 0, beendet = false;

  const zeichnen = () => {
    geplant = 0; if (beendet) return;
    // Schilder verdeckter Wände stören nur
    for (const s of schilder) s.bild.visible = beschriftung && (!s.innen || kamera.position.clone().sub(s.bild.position).dot(s.innen) > 0);
    maler.render(szene, kamera);
  };
  const planen = () => { if (!geplant && !beendet) geplant = requestAnimationFrame(zeichnen); };

  function leeren() {
    modell?.traverse(o => { o.geometry?.dispose(); o.material?.map?.dispose(); o.material?.dispose(); });
    modell?.removeFromParent(); modell = null; schilder = [];
  }

  function schild(text, f, stelle, innen) {
    const c = document.createElement('canvas'), k = c.getContext('2d'), schrift = '600 40px "Segoe UI", system-ui, sans-serif';
    k.font = schrift; c.width = Math.ceil(k.measureText(text).width) + 36; c.height = 60;
    k.font = schrift; k.textAlign = 'center'; k.textBaseline = 'middle';
    k.fillStyle = f.grund; k.strokeStyle = f.linie; k.lineWidth = 2; k.beginPath(); k.roundRect(1, 1, c.width - 2, 58, 12); k.fill(); k.stroke();
    k.fillStyle = f.text; k.fillText(text, c.width / 2, 31);
    const bild = new T.Sprite(new T.SpriteMaterial({ map: new T.CanvasTexture(c), depthTest: false, sizeAttenuation: false })); bild.material.map.colorSpace = T.SRGBColorSpace;
    bild.scale.set(0.034 * c.width / 60, 0.034, 1); bild.position.copy(stelle); bild.renderOrder = 10;
    modell.add(bild); schilder.push({ bild, innen });
  }

  function bauen() {
    leeren(); modell = new T.Group(); szene.add(modell);
    const f = farben(), x = form.waende.flatMap(w => w.punkte.map(p => p.x)), y = form.waende.flatMap(w => w.punkte.map(p => p.y));
    const mitte = { x: (Math.min(...x) + Math.max(...x)) / 2, y: (Math.min(...y) + Math.max(...y)) / 2 };
    const breite = (Math.max(...x) - Math.min(...x)) * M, tiefe = (Math.max(...y) - Math.min(...y)) * M;
    radius = Math.hypot(breite, tiefe, form.hoehe * M) / 2;
    // Im hohen Kontrast zählen nur die Systemfarben, sonst die eingetragenen Farbtöne
    const ton = (eigen, sonst) => new T.Color(kontrast.matches ? sonst : eigen ?? sonst);
    const stoff = (farbe, mehr) => kontrast.matches ? new T.MeshBasicMaterial({ color: farbe, ...mehr }) : new T.MeshLambertMaterial({ color: farbe, ...mehr });
    const linien = [], rahmen = [], strecke = (l, a, b) => l.push(a.x, a.y, a.z, b.x, b.y, b.z);

    const umriss = new T.Shape(form.waende.flatMap(w => w.punkte.slice(0, -1).map(p => new T.Vector2((p.x - mitte.x) * M, (p.y - mitte.y) * M))));
    const boden = new T.Mesh(new T.ShapeGeometry(umriss), stoff(ton(form.bodenfarbe, f.boden), { side: T.DoubleSide, polygonOffset: true, polygonOffsetFactor: 1, polygonOffsetUnits: 1 }));
    boden.rotation.x = -Math.PI / 2; modell.add(boden);

    for (const wand of form.waende) {
      const w = abwickeln(wand, mitte), h = wand.hoehe * M; if (!w.abschnitte.length) continue;
      const teile = wand.teile.map(t => ({ ...t, s0: t.links * M, s1: (t.links + t.breite) * M, h0: t.unten * M, h1: (t.unten + t.hoehe) * M }));
      const loecher = teile.filter(t => t.art !== 'heizkoerper');
      // Wandfläche in Felder zwischen allen Kanten der Öffnungen zerlegen und die Öffnungen auslassen
      const stufen = (...z) => [...new Set(z)].sort((a, b) => a - b), xs = stufen(0, w.laenge, ...loecher.flatMap(t => [t.s0, t.s1])), hs = stufen(0, h, ...loecher.flatMap(t => [t.h0, t.h1])), putz = sammeln();
      for (let i = 1; i < xs.length; i++) for (let j = 1; j < hs.length; j++) {
        const s = (xs[i - 1] + xs[i]) / 2, z = (hs[j - 1] + hs[j]) / 2;
        if (!loecher.some(t => s > t.s0 && s < t.s1 && z > t.h0 && z < t.h1)) flaeche(putz, w, xs[i - 1], xs[i], hs[j - 1], hs[j], 0);
      }
      modell.add(netz(putz, stoff(ton(wand.farbe, f.wand), { polygonOffset: true, polygonOffsetFactor: 1, polygonOffsetUnits: 1 })));

      for (const t of teile) {
        const s = sammeln();
        if (t.art === 'heizkoerper') {
          const mitteS = (t.s0 + t.s1) / 2, a = w.abschnitte.find(a => mitteS <= a.bis) ?? w.abschnitte.at(-1), d = t.tiefe * M;
          const k = new T.Mesh(new T.BoxGeometry(t.s1 - t.s0, t.h1 - t.h0, d), stoff(ton(t.farbe, f.heizung)));
          k.position.copy(ort(a, mitteS, (t.h0 + t.h1) / 2, 0.03 + d / 2)); k.rotation.y = -Math.atan2(a.lauf.z, a.lauf.x); modell.add(k);
          const kanten = new T.LineSegments(new T.EdgesGeometry(k.geometry), new T.LineBasicMaterial({ color: f.linie })); k.add(kanten);
          continue;
        }
        const fenster = t.art === 'fenster';
        flaeche(s, w, t.s0, t.s1, t.h0, t.h1, -0.02);
        const blatt = ton(t.farbe, f.tuer); if (!fenster && !kontrast.matches && t.farbe === wand.farbe) blatt.multiplyScalar(0.72); // sonst nicht von der Wand zu unterscheiden
        modell.add(netz(s, stoff(fenster ? new T.Color(f.glas) : blatt, fenster ? { transparent: true, opacity: 0.45, depthWrite: false, side: T.DoubleSide } : {})));
        for (const a of w.abschnitte) {
          const x0 = Math.max(t.s0, a.von), x1 = Math.min(t.s1, a.bis); if (x1 - x0 < 1e-6) continue;
          strecke(rahmen, ort(a, x0, t.h0), ort(a, x1, t.h0)); strecke(rahmen, ort(a, x0, t.h1), ort(a, x1, t.h1));
          if (x0 === t.s0) strecke(rahmen, ort(a, x0, t.h0), ort(a, x0, t.h1)); if (x1 === t.s1) strecke(rahmen, ort(a, x1, t.h0), ort(a, x1, t.h1));
        }
      }
      for (const a of w.abschnitte) { strecke(linien, ort(a, a.von, 0), ort(a, a.bis, 0)); strecke(linien, ort(a, a.von, h), ort(a, a.bis, h)); }
      const erster = w.abschnitte[0]; strecke(linien, ort(erster, 0, 0), ort(erster, 0, h));

      const halb = w.laenge / 2, a = w.abschnitte.find(a => halb <= a.bis) ?? w.abschnitte.at(-1);
      schild(wand.nummer ? `${wand.nummer} · ${wand.mass}` : wand.mass, f, ort(a, halb, h), a.innen);
    }
    for (const [l, farbe] of [[linien, f.linie], [rahmen, f.text]]) {
      const g = new T.BufferGeometry(); g.setAttribute('position', new T.Float32BufferAttribute(l, 3)); modell.add(new T.LineSegments(g, new T.LineBasicMaterial({ color: farbe })));
    }
    planen();
  }

  // Abstand so, dass der Raum auch in schmalen Fenstern ganz zu sehen ist
  const abstand = () => { const v = T.MathUtils.degToRad(kamera.fov / 2), b = Math.atan(Math.tan(v) * kamera.aspect); return radius * 1.12 / Math.sin(Math.min(v, b)); };
  function blick(polar, azimut) {
    steuerung.minDistance = radius * 0.2; steuerung.maxDistance = abstand() * 4;
    steuerung.target.set(0, form.hoehe * M / 2, 0);
    kamera.position.setFromSphericalCoords(abstand(), polar, azimut).add(steuerung.target); steuerung.update(); planen();
  }
  const zuruecksetzen = () => blick(0.95, 0.55);
  function bewegen(tun) {
    const s = new T.Spherical().setFromVector3(kamera.position.clone().sub(steuerung.target)); tun(s);
    s.radius = T.MathUtils.clamp(s.radius, steuerung.minDistance, steuerung.maxDistance);
    kamera.position.setFromSpherical(s).add(steuerung.target); steuerung.update(); planen();
  }
  function anpassen() {
    const { clientWidth: b, clientHeight: h } = ziel; if (!b || !h) return;
    maler.setSize(b, h, false); kamera.aspect = b / h; kamera.updateProjectionMatrix(); planen();
  }

  const groesse = new ResizeObserver(anpassen), darstellung = new MutationObserver(bauen);
  steuerung.addEventListener('change', planen);
  anpassen(); bauen(); zuruecksetzen();
  groesse.observe(ziel); darstellung.observe(document.documentElement, { attributeFilter: ['data-theme'] }); kontrast.addEventListener('change', bauen);

  return {
    zeigen(neu) { form = neu; bauen(); },
    drehen(grad) { bewegen(s => s.theta += T.MathUtils.degToRad(grad)); },
    zoomen(faktor) { bewegen(s => s.radius /= faktor); },
    oben() { blick(0.0001, 0); },
    zuruecksetzen,
    beschriften(an) { beschriftung = an; planen(); },
    beenden() {
      beendet = true; cancelAnimationFrame(geplant); groesse.disconnect(); darstellung.disconnect(); kontrast.removeEventListener('change', bauen);
      steuerung.dispose(); leeren(); maler.dispose(); maler.forceContextLoss(); maler.domElement.remove();
    }
  };
}
