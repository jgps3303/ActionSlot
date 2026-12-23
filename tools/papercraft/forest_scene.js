// Bard battle background test: a forest clearing (paper pop-up). No hero: the battle UI stands in the clearing.
/* PAPER SPEC
BRIEF    battle backdrop for a card game; UI units stand in the middle band; day; calm mossy forest; must leave the middle open
SUBJECT  a mossy clearing in a pine/broadleaf wood, a worn path crossing it; eye goes to the clearing
PALETTE  ground #b9bf98 / wash #a3ad84 / clearing #d6c9a0, lead greens #5e8a4e #47795e #3d6a4a, accents mushroom red #c8452d, violet #9b7fb8, cream #f1e6c8, ink #2e2a1a
LIGHT    harness default day key; LENS pitch 47, fov 26; bottom edge: big blurred trees/bushes
LAYOUT   clearing ellipse at (0,-6) rx 19 rz 8.5; dense woods above, sides and below; path bottom-left -> top-right
LIFE     falling leaves, butterflies, birds (static capture: barely visible)
*/
import * as P2 from 'papercraft/lib/paperkit-2d.js';
import { layeredCard, clusterLayout, imageCard } from 'papercraft/lib/paperkit-3d.js';
import * as EX from 'papercraft/examples/countryside.js';
import { createLife } from 'papercraft/lib/paper-life.js';
import { createHarness } from '../popup-3d/harness.js';

const C = {
  ground: '#aebf8a', wash: '#97b073', washWarm: '#bcc78f', clear: '#d6c9a0', clearDark: '#c1b285', path: '#e8dcba',
  leafA: '#4f8f3e', leafB: '#6aa23e', leafC: '#3e8452', pine: '#2f6e42', pineB: '#4a8a3c', bush: '#3f8a52', bushB: '#7fa64a', leafLite: '#a8cc62', leafMid: '#86b850',
  hill: '#6f8a66', stone: '#a9a48e', trunk: '#6b4a2e', ink: '#2e2a1a', red: '#c8452d', violet: '#9b7fb8', cream: '#f1e6c8',
};
// eye-level battle view: units stand on the clearing around z ~ 0; the forest wall behind fills the sky
const CL = { x: 0, z: 1, rx: 30, rz: 11 };
const inClear = (x, z, k = 1) => ((x - CL.x) / (CL.rx * k)) ** 2 + ((z - CL.z) / (CL.rz * k)) ** 2 < 1;
const pathX = (z) => -3 + z * 0.25 + Math.sin(z * 0.14 + 0.6) * 2.2 + Math.sin(z * 0.23 + 2) * 1.4;
// ?path=fr|fl|sr|sl: where the path leads (board side in the map): fr/fl = away to the right/left front,
// sr/sl = out sideways to the right/left; none = the original diagonal path (pathX)
const PATH = new URLSearchParams(location.search).get('path');
const PATH_CTRL = (() => {
  const near = [[-1.5, 44], [-0.8, 30], [0.4, 18], [0.6, 8], [0, 1]];
  const ways = {
    fr: [[2.5, -6], [9, -13], [18, -21], [30, -32], [46, -46], [64, -62]],
    sr: [[5, -2.5], [13, -4.5], [24, -5.5], [40, -6.5], [70, -8]],
  };
  const key = PATH ? PATH[0] + 'r' : null, w = key && ways[key];
  if (!w) return null;
  const pts = [...near, ...w];
  return PATH[1] === 'l' ? pts.map(([x, z]) => [-x, z]) : pts;
})();
const PATH_PTS = PATH_CTRL ? P2.pathLine(PATH_CTRL, { step: 0.4 }).pts : null;
const Q = new URLSearchParams(location.search);
const LAYER = Q.get('layer') || 'all';          // all | back | front | empty (empty: nothing, for the alpha matte)
const BG = Q.get('bg');                          // front/empty layers: a flat background colour (000000 / ffffff)
const FRONT_Z = 22;                              // pieces nearer than this belong to the front layer
const inLayer = (z) => LAYER === 'all' || (LAYER === 'back' ? z < FRONT_Z : LAYER === 'front' ? z >= FRONT_Z : false);
const CHAR = Q.get('char');                     // ?char=dragon_cut.png: a paper standee of that cutout in the clearing

const H = createHarness({ ground: C.ground, view: { pitch: 9, dist: 60, target: [0, 3, -2] }, lens: { greenDesat: 0.05, saturation: 1.06 }, light: { fillIntensity: LAYER === 'char' ? 1.5 : 0.8 }, bounds: { x0: -90, x1: 90, z0: -80, z1: 40 }, focus: [0, 1.5, 2] });
let RES = 1;
const popup = (pts, paint, o = {}) => inLayer(o.z ?? 0) ? H.popup(pts, paint, { res: RES, ...o }) : { group: new H.THREE.Group() };

const clearPts = (k) => Array.from({ length: 48 }, (_, i) => { const a = i / 48 * Math.PI * 2, w = 1 + 0.06 * Math.sin(a * 3 + 1) + 0.05 * Math.sin(a * 7 + 2); return [CL.x + Math.cos(a) * CL.rx * k * w, CL.z + Math.sin(a) * CL.rz * k * w]; });
const SHEET = H.printGround(({ g, ppu, X, Z, rnd, washes, torn, band, ribbon, bandOf, line, drifts }) => {
  washes([C.wash, C.wash, C.wash, C.washWarm]);
  torn(clearPts(1.05), P2.rgba(C.clearDark, 0.8));
  torn(clearPts(0.97), C.clear, 'rgba(250,240,220,0.3)');
  torn(clearPts(0.55), P2.rgba('#e2d6b0', 0.55), 'rgba(0,0,0,0)');
  if (PATH_PTS) {
    torn(bandOf(PATH_PTS, (t) => 1.3 + Math.sin(t * 40) * 0.12), C.path);
    line(PATH_PTS, 0.7, P2.rgba('#f6ecd0', 0.45));
    for (const sd of [-1, 1]) line(bandOf(PATH_PTS, 1.5).slice(...(sd < 0 ? [0, PATH_PTS.length] : [PATH_PTS.length])), 0.36, P2.rgba(P2.shade(C.bush, -0.15), 0.25));
  } else {
  torn(band(pathX, (z) => 1.3 + Math.sin(z * 0.5) * 0.12), C.path);
  ribbon(pathX, 0.7, P2.rgba('#f6ecd0', 0.45), undefined, undefined, 0.2);
  for (const sd of [-1, 1]) ribbon((z) => pathX(z) + sd * (1.5 + Math.sin(z * 0.5) * 0.12), 0.36, P2.rgba(P2.shade(C.bush, -0.15), 0.25), undefined, undefined, 0.15);
  }
  // leaf litter and grit in the clearing
  for (let k = 0; k < 900; k++) {
    const a = rnd() * 6.283, r = Math.sqrt(rnd()), x = CL.x + Math.cos(a) * CL.rx * r, z = CL.z + Math.sin(a) * CL.rz * r, s = (0.12 + rnd() * 0.16) * ppu;
    const pick = rnd();
    g.fillStyle = pick < 0.45 ? P2.rgba(P2.shade(C.clear, -0.28), 0.5) : pick < 0.75 ? P2.rgba('#fbf3dc', 0.6) : P2.rgba(rnd() < 0.5 ? C.leafB : '#b8873e', 0.55);
    g.beginPath(); g.ellipse(X(x), Z(z), s * (pick > 0.75 ? 1.8 : 0.7), s * 0.7, rnd() * 3, 0, 7); g.fill();
  }
  drifts((x, y) => {
    if (rnd() < 0.8) { g.strokeStyle = P2.rgba(rnd() < 0.5 ? '#5b7444' : '#82955a', 0.75); g.lineWidth = 1.5; g.beginPath(); g.moveTo(x, y); g.lineTo(x + (rnd() - 0.5) * 3, y - 5 - rnd() * 5); g.stroke(); }
    else { g.fillStyle = rnd() < 0.5 ? C.cream : C.violet; for (let q = 0; q < 5; q++) { const t = q / 5 * 6.283; g.beginPath(); g.arc(x + Math.cos(t) * 2.2, y + Math.sin(t) * 2.2, 1.6, 0, 7); g.fill(); } }
  });
});

let rnd = P2.rng(77);
const between = (a, b) => a + rnd() * (b - a);
const tuft = (w, h, n) => P2.shape.mound(rnd, { w, h, lobes: n, depth: 0.42 });
const mound = (w, h, lobes = 7, depth = 0.18) => P2.shape.mound(rnd, { w, h, lobes, depth });
const peak = (w, h, lean = 0.15) => { const p = [[w / 2, 0]]; for (let i = 1; i < 28; i++) { const t = i / 28, x = w / 2 - t * w, k = Math.min(1, Math.abs(x / (w / 2) - lean)); p.push([x, h * (1 - Math.pow(k, 1.7)) * (0.95 + 0.05 * Math.sin(t * 11))]); } p.push([-w / 2, 0]); return p; };
const K = {
  tree: () => { const h = between(8, 10.5), w = h * between(0.72, 0.84); return [P2.roughen(EX.shape.tree(rnd, { w, h, lobes: 7 + Math.floor(rnd() * 3), canopy: 0.74, trunk: 0.28 }), rnd), EX.paintTree({ leaf: [C.leafA, C.leafB, C.leafC][Math.floor(rnd() * 3)], trunk: C.trunk, ink: C.ink, accents: [C.leafLite, C.leafMid] }, { trunkTop: 0.26, berries: 0 })]; },
  pine: () => { const h = between(9, 12.5); return [P2.roughen(EX.shape.pine(rnd, { w: h * 0.55, h }), rnd), EX.paintPine({ leaf: rnd() < 0.6 ? C.pine : C.pineB, trunk: C.trunk, ink: C.ink })]; },
  shrub: () => { const w = between(4, 5); return [P2.roughen(mound(w, w * 0.62, 9, 0.12), rnd), EX.paintBush({ leaf: C.leafC }, { bands: 2 })]; },
  flowers: () => [P2.roughen(mound(5, 1.8, 11, 0.25), rnd), EX.paintBush({ leaf: '#5f7f52' }, { bands: 0, flowers: true, motifs: false })],
  tuft: () => [tuft(3.2, 2.4, 7), EX.paintBush({ leaf: '#7f9358' }, { bands: 2, flowers: false, motifs: false })],
  fern: () => [tuft(3.6, 3.0, 9), EX.paintBush({ leaf: '#4f7a4e' }, { bands: 1, flowers: false, motifs: false })],
  rock: () => { const w = between(3.4, 5); return [P2.roughen(mound(w, w * 0.55, 4, 0.1), rnd), EX.paintRock({ stone: C.stone, ink: C.ink }, { moss: true })]; },
  mushroom: () => [EX.props.mushroom(between(2.0, 2.6)), EX.paintMushroom()],
  stump: () => [P2.roughen(mound(2.2, 1.4, 3, 0.05), rnd), EX.paintWood({ wood: '#8a5634' }, { planks: 1 })],
  fox: () => EX.critter.fox(2.2),
  sign: () => [EX.props.signpost(3.2), EX.paintWood({ wood: '#9c7047' }, { planks: 1 })],
};
function bushStack(x, z, { yaw = 0, scale = 1 } = {}) {
  const w = between(5.5, 7.5), col = rnd() < 0.55 ? C.bush : C.bushB, inner = P2.mix(col, '#efdcae', 0.5);
  const node = layeredCard([
    { pts: P2.roughen(mound(w, w * 0.42, 6, 0.2), rnd), paint: EX.paintBush({ leaf: P2.shade(col, -0.1) }, { bands: 0, motifs: false, grass: false }) },
    { pts: P2.roughen(mound(w * 0.74, w * 0.3, 5, 0.14), rnd), paint: EX.paintBush({ leaf: inner, stem: P2.shade(col, -0.35) }, { bands: 0 }), z: 0.4 },
  ], H.cardOpts(x, z, scale, null, RES));
  return popup(null, null, { node, height: w * 0.42, x, z, yaw, scale, sway: 0.6 });
}
function hillock(x, z, { w = 5, h = 5.5, n = 4, col = C.hill, yaw = 0 } = {}) {
  const layers = Array.from({ length: n }, (_, k) => ({ pts: P2.roughen(peak(w * (1 - k * 0.1), h * (1 - k * 0.18), 0.2 + (k % 2 ? 0.08 : -0.04)), rnd).map(([px, py]) => [px + (k - 1) * w * 0.12, py]),
    paint: EX.paintHill({ ground: P2.shade(col, -0.2 + k * 0.12), accent: C.cream, ink: C.ink }), z: k * 0.5 }));
  return popup(null, null, { node: layeredCard(layers, H.cardOpts(x, z, 1, null, RES)), height: h, x, z, yaw });
}
const pathDist = PATH_PTS ? (x, z) => { let d = 1e9; for (const [px, pz] of PATH_PTS) d = Math.min(d, Math.hypot(x - px, z - pz)); return d; }
  : (x, z) => { let d = 1e9; for (let s = -5; s <= 5; s += 0.25) d = Math.min(d, Math.hypot(x - pathX(z + s), s)); return d; };
const keepOut = [], mark = (x, z, r) => keepOut.push([x, z, r]);
const free = (x, z, m = 0) => !inClear(x, z, 1.02) && pathDist(x, z) > (PATH_PTS ? 3.6 : 1.8) + m && keepOut.every(([hx, hz, r]) => Math.hypot(x - hx, z - hz) > r + m);
const LIFE = { flowers: [] };
const ORDER = ['bush', 'shrub', 'fern', 'rock', 'stump', 'flowers', 'tuft', 'mushroom', 'fox'];
function group(x, z, kinds, size = 1, ok = free) {
  const rank = (k) => { const i = ORDER.indexOf(k); return i < 0 ? ORDER.length : i; };
  kinds = kinds.slice().sort((a, b) => rank(a) - rank(b));
  clusterLayout(x, z, { n: kinds.length, size: size * 5.5, seed: Math.round(x * 13 + z * 7) & 1023 }).forEach((c, i) => {
    if (!ok(c.x, c.z, 0.2)) return;
    if (kinds[i] === 'bush') { bushStack(c.x, c.z, { yaw: c.yaw, scale: c.scale * size }); return; }
    popup(...K[kinds[i]](), { x: c.x, z: c.z, yaw: c.yaw, scale: c.scale * size, sway: ['shrub', 'tuft', 'fern', 'flowers'].includes(kinds[i]) ? 0.6 : 0 });
    if (kinds[i] === 'flowers') LIFE.flowers.push([c.x, c.z]);
  });
}

function buildWorld() {
  const cellSeed = (gx, gz, salt) => (Math.imul(Math.round(gx * 10), 73856093) ^ Math.imul(Math.round(gz * 10), 19349663) ^ Math.imul(salt, 83492791)) >>> 0;
  const DRESS = ['bush', 'bush', 'shrub', 'fern', 'fern', 'rock', 'tuft', 'flowers', 'mushroom', 'stump'];
  const kindsFor = (n) => { const out = []; while (out.length < n) { const k = DRESS[Math.floor(rnd() * DRESS.length)]; if (!out.includes(k)) out.push(k); } return out; };
  const trees = [];
  const tree = (x, z, scale) => {
    if (trees.some(([tx, tz, r]) => Math.hypot(x - tx, z - tz) < (r + 3.2 * scale) * 0.75)) return;
    trees.push([x, z, 3.2 * scale]);
    if (rnd() < 0.6) popup(...K.pine(), { x, z, cross: true, scale, sway: 0.5 });
    else popup(...K.tree(), { x, z, cross: true, scale, sway: 0.8 });
  };
  // 1. the forest wall behind the clearing: rows getting taller with distance, so the crowns cover the sky
  for (let gz = -12; gz >= -66; gz -= 3.4) {
    const far = (-gz - 12) / 54, half = 26 + (-gz) * 0.5;
    for (let gx = -half; gx <= half; gx += 3.6 + far * 2) {
      rnd = P2.rng(cellSeed(gx, gz, 11));
      const x = gx + (rnd() - 0.5) * 3, z = gz + (rnd() - 0.5) * 2.4;
      if (!free(x, z, 0.5)) continue;
      if (rnd() < 0.78) tree(x, z, 1.05 + far * 1.6 + rnd() * 0.3);
      else if (gz > -24) group(x, z, kindsFor(3), 1.1);
    }
  }
  // 2. the sides: trees framing the clearing left and right
  for (let gz = -12; gz <= 16; gz += 3.2) for (const sd of [-1, 1]) for (let k = 0; k < 3; k++) {
    rnd = P2.rng(cellSeed(sd * 10 + k, gz, 13));
    const x = sd * (CL.rx * Math.sqrt(Math.max(0, 1 - ((gz - CL.z) / (CL.rz * 1.25)) ** 2)) + 3 + k * 4.5 + rnd() * 2), z = gz + (rnd() - 0.5) * 2;
    if (!free(x, z, 0.5)) continue;
    if (rnd() < 0.65) tree(x, z, 1.0 + rnd() * 0.3); else group(x, z, kindsFor(3), 1.0);
  }
  // 3. the clearing's back rim: low pieces only
  rnd = P2.rng(77);
  for (let a = Math.PI * 1.05; a < Math.PI * 1.95; a += 0.16) {
    const x = CL.x + Math.cos(a) * CL.rx * 1.06, z = CL.z + Math.sin(a) * CL.rz * 1.12;
    if (pathDist(x, z) > 2.2) group(x, z, kindsFor(3), 0.75, (px, pz) => !inClear(px, pz, 0.98) && pathDist(px, pz) > 1.8);
  }
  if (PATH_PTS) {   // the signpost where the path leaves the clearing, on its outer side
    const j = PATH_PTS.findIndex(([px, pz], i) => i > 0 && pz < CL.z + 0.5 && !inClear(px, pz, 0.9));
    if (j > 0) { const [px, pz] = PATH_PTS[j], [ax, az] = PATH_PTS[j - 1], tx = px - ax, tz = pz - az, n = Math.hypot(tx, tz) || 1, sd = PATH[1] === 'l' ? 1 : -1;
      popup(...K.sign(), { x: px + (-tz / n) * 2.6 * sd, z: pz + (tx / n) * 2.6 * sd, yaw: -0.2 }); }
  } else { const z = CL.z - CL.rz - 1.5, x = pathX(z) + 2.6; popup(...K.sign(), { x, z, yaw: -0.2 }); }
  rnd = P2.rng(505);
  for (let k = 0; k < 4; k++) { const h = (3.4 + rnd() * 2.6) * (k === 1 ? 1.3 : 1), w = h * 0.45; popup(peak(w, h, 0.32 + rnd() * 0.2), EX.paintRock({ stone: P2.shade(C.stone, (rnd() - 0.5) * 0.12), ink: C.ink }, { moss: true }), { x: -24 + k * w * 0.6, z: -9 + (k % 2) * 0.6, yaw: (rnd() - 0.5) * 0.5 }); }
  // 4. the front layer: grass, ferns, flowers and a few bushes right before the lens; the middle kept low
  for (let gz = 27; gz <= 38; gz += 1.6) for (let gx = -22; gx <= 22; gx += 1.9) {
    rnd = P2.rng(cellSeed(gx, gz, 69));
    const x = gx + (rnd() - 0.5) * 1.6, z = gz + (rnd() - 0.5) * 1.4, mid = Math.abs(x) < 8;
    if (!H.inFrame(x, z, 0.08, 1) || rnd() < (mid ? 0.8 : 0.25)) continue;
    const kinds = mid ? ['tuft', 'flowers', 'tuft'] : ['tuft', 'fern', 'fern', 'flowers', 'tuft', 'mushroom', 'bush'];
    const k = kinds[Math.floor(rnd() * kinds.length)], sc = ((mid ? 0.35 : 0.55) + rnd() * 0.25) * (k === 'mushroom' ? 0.6 : 1);
    if (k === 'bush') bushStack(x, z, { scale: sc * 0.8 });
    else popup(...K[k](), { x, z, yaw: (rnd() - 0.5) * 0.6, scale: sc, sway: 0.5 });
  }
}
buildWorld();
if (CHAR && (LAYER === 'all' || LAYER === 'char')) {
  const img = new Image(); img.src = CHAR; await img.decode();
  const node = imageCard(img, { height: 7, paper: H.paper, thickness: 0.09, rim: 0, maxPx: 2048 });
  H.popup(null, null, { node, height: 7, x: -9, z: 3, yaw: -0.18 });
}

if (LAYER === 'front' || LAYER === 'empty' || LAYER === 'char') {
  SHEET.visible = false;
  H.scene.traverse((o) => { if (o.isMesh && o.geometry?.parameters?.width === 800) o.visible = false; });
  H.scene.background = new H.THREE.Color('#' + (BG || '000000'));
} else H.scene.background = new H.THREE.Color('#e4dcbc');

H.start();
