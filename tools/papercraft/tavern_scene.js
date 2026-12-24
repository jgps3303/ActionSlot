// Bard title screen: a tavern at night, seen from a customer's seat at the bar (a paper pop-up interior).
/* PAPER SPEC
BRIEF    title screen of a card / board game; a cosy timber tavern at night; the player sits at the bar; the barkeeper's
         hands later set a board game on the counter; rendered in layers for Unity (back / counter / board / hands);
         the counter middle stays clear (class standees + the board go there)
SUBJECT  a warm tavern lit by a hearth and lanterns; the bard's lute over the mantel; the eye goes to the counter middle
STOCK    cardstock; kraft backs; plaster and wood with quiet fibre
PALETTE  floor #6a4630 / #58382a, plaster #d6c29a, timber #4a2e1c, counter #8c5a36 / top #a8724a, stone #9a8e7e,
         brass #c8984a, glass green #4f7f5a / amber #c07a2a / wine #7a2a3a, rug red #9a3a2c, cream #f2e4c6, ink #2a1a10,
         shadow tint #4a1a08
LIGHT    warm key #ffb47a from upper left (az ~-55, el ~45), fill 0.25 warm brown, lamp pools: hearth, 3 lanterns, 2 candles
LENS     fov 26, pitch 22, focus on the counter middle; bottom edge: blurred stools and a table corner
LAYOUT   counter across the frame (x -24..24); back bar: shelves of bottles in the middle, hearth left, barrels + quest
         board right; rug and stools in front
*/
import * as THREE from 'three';
import * as P2 from 'papercraft/lib/paperkit-2d.js';
import { makeCard } from 'papercraft/lib/paperkit-3d.js';
import * as EX from 'papercraft/examples/countryside.js';
import { createHarness } from '../popup-3d/harness.js';

const Q = new URLSearchParams(location.search);
// all (preview) | back | counter | board | shadow | hands | lift | up | empty   (+ bg=000000|ffffff for the alpha mattes)
const LAYER = Q.get('layer') || 'all';
const BG = Q.get('bg') || '000000';

const C = {
  floor: '#6a4630', floorB: '#5a3a28', floorC: '#7a5236', plaster: '#d6c29a', plasterB: '#c8b088', timber: '#4a2e1c', timberB: '#5a3a24',
  counter: '#8c5a36', counterB: '#74482a', top: '#a8724a', stone: '#9a8e7e', stoneB: '#857a6c', soot: '#2a1a12',
  brass: '#c8984a', green: '#4f7f5a', amber: '#c07a2a', wine: '#7a2a3a', blue: '#4a6a8a', rug: '#9a3a2c', rugB: '#c08a3a',
  cream: '#f2e4c6', ink: '#2a1a10', fur: '#8c6a50', furL: '#c8a888', furD: '#5a4030', pad: '#c4868a', claw: '#3a2a22', shirt: '#efe2c4', fire: '#ffb040', fire2: '#ffe08a', fire3: '#e8602a',
};
const TOP = 2.8, CF = -1.0, CB = -6.4;             // counter top height, front and back faces (z)
const CX0 = -9, CX1 = 44;                          // the counter's left end (a corner the camera sees) and its far right end
const SHX = 11;                                    // the middle of the back-bar shelves
const BOARD = { x: 0.6, z: -3.5, ry: -0.12, w: 7.8, d: 4.1, t: 0.3 };   // the board at rest on the counter (turned a little toward the camera)
const LIFT_Y = 2.7;                                // the lift pose: board raised behind the far edge
const YAW = -34;

const H = createHarness({
  ground: C.floor, bounds: { x0: -64, x1: 64, z0: -40, z1: 40 },
  view: { yaw: YAW, pitch: 25, dist: 36, target: [1.0, 3.4, -3.2], fov: 26 },
  focus: [0.6, TOP + 0.4, -3.5],
  mood: 'tavern',
  moods: {
    tavern: {
      key: '#ffb47a', ki: 1.5, dir: [-0.72, 0.85, 0.55], fill: '#8a5a44', fi: 0.36, sky: '#6a4a3a', skyG: '#1e100a', si: 0.36,
      leak: '#3a1608', wrap: 0.3, glow: 2.0, lamp: 8.0,
      post: { exposure: 1.02, tint: [1.03, 0.97, 0.9], saturation: 0.9, greenDesat: 0.05, contrast: 1.16, haze: '#2a1408',
        hazeStart: 80, hazeEnd: 160, hazeAmount: 0.12, vignette: 0.42, vignetteColor: '#0c0503', shadowTint: '#241008' },
    },
  },
  light: { target: new THREE.Vector3(8, 0, -5), shadowExtent: 50, distance: 110, mapSize: 4096 },
  lens: { focusBand: 0.36, maxBlur: 11 },
});

// ---- roles and layers --------------------------------------------------------------------------------------------
const G = {}; for (const r of ['back', 'counter', 'board', 'hands', 'lift', 'up']) { G[r] = new THREE.Group(); H.scene.add(G[r]); }
const BUILD = {
  all: ['back', 'counter', 'board', 'hands'], back: ['back', 'counter'], counter: ['counter'], board: ['board', 'counter'],
  shadow: ['board'], hands: ['hands', 'counter', 'board'], lift: ['lift', 'counter'], up: ['up', 'counter'], empty: [],
}[LAYER] || ['back', 'counter', 'board', 'hands'];
const built = (role) => BUILD.includes(role);
let seedN = 1;
function put(role, pts, paint, { x = 0, y = 0, z = 0, rx = 0, ry = 0, rz = 0, res = 1, sharp = 1, glow = false, back = 'kraft', edge = 0.06, holes = null, scale = 1 } = {}) {
  if (!built(role)) return null;
  const m = makeCard(pts, { paint, paper: H.paper, seed: seedN++, thickness: 0.08, edgeWidth: edge, pxPerUnit: 40 * res, effects: sharp, back, holes });
  m.position.set(x, y, z); m.rotation.set(rx, ry, rz, 'YXZ'); m.scale.setScalar(scale);
  G[role].add(m);
  if (glow) H.glowing(m);
  return m;
}
const flat = (role, pts, paint, o = {}) => put(role, pts, paint, { ...o, rx: -Math.PI / 2 });   // lying on a surface, print top = far

let rnd = P2.rng(11);
const between = (a, b) => a + rnd() * (b - a);
const pick = (arr) => arr[Math.floor(rnd() * arr.length)];
const draw2 = P2.draw2;
const shapeOf = (fn, w, h) => P2.shape.fromDrawing(fn, { w, h });
const rect = P2.shape.rect;
const mugShape = () => shapeOf((g) => { draw2.rect(g, -0.55, 0, 0.84, 1.05, 0.1); g.lineWidth = 0.17; g.beginPath(); g.arc(0.3, 0.55, 0.24, -1.65, 1.65); g.stroke(); }, 1.3, 1.1);

// ---- paints --------------------------------------------------------------------------------------------------------
const plaster = (c) => (P) => {
  const { box, g, r } = P;
  P.gradient(P2.shade(c, 0.06), P2.shade(c, -0.08), 0.5); P.felt(0.9);
  P.draw(() => { for (let k = 0; k < 26; k++) { const x = box.x0 + r() * box.w, y = box.y0 + r() * box.h, rr = (0.6 + r() * 1.8);
    const gr = g.createRadialGradient(x, y, 0, x, y, rr); gr.addColorStop(0, P2.rgba(P2.shade(c, -0.18), 0.22)); gr.addColorStop(1, P2.rgba(c, 0)); g.fillStyle = gr; g.fillRect(x - rr, y - rr, rr * 2, rr * 2); } });
  P.marks('dot', { color: P2.shade(c, -0.3), alpha: 0.25, size: 0.012, density: 0.4 });
  P.innerShade(P2.shade(c, -0.6), { alpha: 0.25, blurPx: 14 });
};
const wood = (c, o = {}) => EX.paintWood({ wood: c }, o);
const panelWood = (c, { panels = 6 } = {}) => (P) => {
  const { box } = P;
  P.gradient(P2.shade(c, 0.08), P2.shade(c, -0.12), 0.4); P.felt(1);
  const pw = box.w / panels, m = Math.min(pw, box.h) * 0.14;
  for (let i = 0; i < panels; i++) {
    const x0 = box.x0 + i * pw + m, x1 = box.x0 + (i + 1) * pw - m, y0 = box.y0 + box.h * 0.2, y1 = box.y1 - box.h * 0.14;
    P.layer((g) => g.fillRect(x0, y0, x1 - x0, y1 - y0), P2.shade(c, -0.14), { lip: 0.8, depth: 0.8 });
    P.layer((g) => g.fillRect(x0 + m * 0.6, y0 + m * 0.6, x1 - x0 - m * 1.2, y1 - y0 - m * 1.2), P2.shade(c, 0.04), { lip: 0.9, depth: 0.7 });
  }
  P.layer((g) => g.fillRect(box.x0 - 1, box.y0 - 1, box.w + 2, box.h * 0.12), P2.shade(c, -0.25), { lip: 0.6 });   // kick plate
  P.marks('tick', { color: P2.shade(c, -0.4), alpha: 0.18, size: 0.05, density: 0.4 });
  P.innerShade(P2.shade(c, -0.6), { alpha: 0.3, blurPx: 10 });
};
const stones = (c) => (P) => {
  const { box, r } = P;
  P.gradient(P2.shade(c, 0.05), P2.shade(c, -0.12), 0.5); P.felt(0.8);
  const rows = Math.round(box.h / 1.15);
  for (let i = 0; i < rows; i++) {
    const y0 = box.y0 + i * box.h / rows, y1 = y0 + box.h / rows; let x = box.x0 - r() * 1.2;
    while (x < box.x1) { const w = 1.3 + r() * 1.5, col = P2.shade(c, (r() - 0.5) * 0.18);
      P.layer((g) => { g.beginPath(); g.roundRect(x + 0.07, y0 + 0.07, w - 0.14, y1 - y0 - 0.14, 0.28); g.fill(); }, col, { lip: 0.8, depth: 0.7 }); x += w; }
  }
  P.marks('dot', { color: P2.shade(c, -0.35), alpha: 0.3, size: 0.01, density: 0.5 });
  P.innerShade(P2.shade(c, -0.6), { alpha: 0.3, blurPx: 10 });
};
const bottle = (glass, label, cap) => (P) => {
  const { box } = P;
  P.gradient(P2.shade(glass, 0.18), P2.shade(glass, -0.2), 0.2); P.felt(0.5);
  P.layer((g) => g.fillRect(box.x0 + box.w * 0.18, box.y0 + box.h * 0.12, box.w * 0.12, box.h * 0.5), P2.mix(glass, '#fff6dc', 0.45), { lip: 0.3, shadow: 0.2 });   // the shine strip
  P.layer((g) => g.fillRect(box.x0 - 1, box.y0 + box.h * 0.22, box.w + 2, box.h * 0.24), label, { lip: 0.9 });
  P.layer((g) => g.fillRect(box.x0 + box.w * 0.25, box.y0 + box.h * 0.28, box.w * 0.5, box.h * 0.04), P2.shade(label, -0.35), { lip: 0.4 });
  P.layer((g) => g.fillRect(box.x0 - 1, box.y1 - box.h * 0.1, box.w + 2, box.h * 0.12), cap, { lip: 0.7 });
  P.innerShade(P2.shade(glass, -0.6), { alpha: 0.35, blurPx: 5 });
};
const mugPaint = (c, band) => (P) => {
  const { box } = P;
  P.gradient(P2.shade(c, 0.1), P2.shade(c, -0.14), 0.4); P.felt(0.9);
  for (const f of [0.18, 0.72]) P.layer((g) => g.fillRect(box.x0 - 1, box.y0 + box.h * f, box.w + 2, box.h * 0.1), band, { lip: 0.8 });
  P.layer((g) => g.fillRect(box.x0 - 1, box.y1 - box.h * 0.12, box.w * 0.8, box.h * 0.13), C.cream, { lip: 0.9 });     // foam
  P.innerShade(P2.shade(c, -0.6), { alpha: 0.3, blurPx: 5 });
};
const barrelFace = (c) => (P) => {
  const { box, g, U } = P, cx = (box.x0 + box.x1) / 2, cy = (box.y0 + box.y1) / 2, R = Math.min(box.w, box.h) / 2;
  P.gradient(P2.shade(c, 0.1), P2.shade(c, -0.15), 0.6); P.felt(1);
  for (let i = -3; i <= 3; i++) P.layer((gg) => gg.fillRect(cx + i * R * 0.27 - R * 0.125, box.y0 - 1, R * 0.25, box.h + 2), P2.shade(c, (i % 2) * 0.06), { lip: 0.5, depth: 0.5 });
  for (const rr of [0.96, 0.62]) P.layer((gg) => { gg.lineWidth = R * 0.09; gg.beginPath(); gg.arc(cx, cy, R * rr, 0, 7); gg.stroke(); }, '#3a2a20', { lip: 0.7 });
  P.layer((gg) => { gg.beginPath(); gg.arc(cx, cy - R * 0.45, R * 0.12, 0, 7); gg.fill(); gg.fillRect(cx - R * 0.05, cy - R * 0.62, R * 0.1, R * 0.2); }, C.brass, { lip: 0.9 });
  P.draw(() => { g.fillStyle = P2.rgba('#2a1608', 0.5); for (let a = 0; a < 6.28; a += 0.52) { g.beginPath(); g.arc(cx + Math.cos(a) * R * 0.96, cy + Math.sin(a) * R * 0.96, U * 0.02, 0, 7); g.fill(); } });
  P.innerShade(P2.shade(c, -0.6), { alpha: 0.4, blurPx: 10 });
};
const flame = () => (P) => {
  const { box } = P, cx = (box.x0 + box.x1) / 2;
  P.fill(C.fire3); P.felt(0.3);
  const tongue = (k, col) => P.layer((g) => { g.beginPath(); g.moveTo(box.x0 + box.w * (0.5 - 0.42 * k), box.y0); g.quadraticCurveTo(box.x0 + box.w * (0.5 - 0.5 * k), box.y0 + box.h * 0.55 * k, cx, box.y0 + box.h * (0.98 * k + 0.02));
    g.quadraticCurveTo(box.x0 + box.w * (0.5 + 0.5 * k), box.y0 + box.h * 0.55 * k, box.x0 + box.w * (0.5 + 0.42 * k), box.y0); g.closePath(); g.fill(); }, col, { lip: 0.6, shadow: 0.3 });
  tongue(0.8, C.fire); tongue(0.5, C.fire2);
  P.glow((g) => { g.globalAlpha = 0.28; g.fillRect(box.x0 - 1, box.y0 - 1, box.w + 2, box.h + 2); g.globalAlpha = 0.7; g.beginPath(); g.ellipse(cx, box.y0 + box.h * 0.28, box.w * 0.26, box.h * 0.26, 0, 0, 7); g.fill(); });
};
const lanternPaint = () => (P) => {
  const { box } = P, cx = (box.x0 + box.x1) / 2;
  P.fill('#3a2a1e'); P.felt(0.6);
  P.layer((g) => g.fillRect(box.x0 + box.w * 0.14, box.y0 + box.h * 0.2, box.w * 0.72, box.h * 0.5), '#ffcf7a', { lip: 0.4, shadow: 0.2 });
  P.layer((g) => g.fillRect(cx - box.w * 0.04, box.y0 + box.h * 0.2, box.w * 0.08, box.h * 0.5), '#3a2a1e', { lip: 0.4 });
  P.layer((g) => { g.fillRect(box.x0 - 1, box.y0 + box.h * 0.66, box.w + 2, box.h * 0.1); g.fillRect(box.x0 - 1, box.y0 + box.h * 0.12, box.w + 2, box.h * 0.1); }, C.brass, { lip: 0.8 });
  P.glow((g) => g.fillRect(box.x0 + box.w * 0.14, box.y0 + box.h * 0.2, box.w * 0.72, box.h * 0.5));
};
const candlePaint = () => (P) => {
  const { box } = P, cx = (box.x0 + box.x1) / 2, fy = box.y1 - box.h * 0.28;
  P.fill(C.cream); P.felt(0.5);
  P.layer((g) => g.fillRect(box.x0 - 1, box.y0 - 1, box.w + 2, box.h * 0.14), C.brass, { lip: 0.8 });
  P.layer((g) => { g.beginPath(); g.ellipse(cx, fy + box.h * 0.12, box.w * 0.28, box.h * 0.16, 0, 0, 7); g.fill(); }, C.fire, { lip: 0.4, shadow: 0.2 });
  P.layer((g) => { g.beginPath(); g.ellipse(cx, fy + box.h * 0.1, box.w * 0.14, box.h * 0.09, 0, 0, 7); g.fill(); }, C.fire2, { lip: 0.3, shadow: 0.1 });
  P.glow((g) => { g.beginPath(); g.ellipse(cx, fy + box.h * 0.12, box.w * 0.3, box.h * 0.17, 0, 0, 7); g.fill(); });
};
const notePaint = (c, lines = 5) => (P) => {
  const { box, g, U } = P;
  P.gradient(P2.shade(c, 0.05), P2.shade(c, -0.08), 0.3); P.felt(0.6);
  P.draw(() => { g.strokeStyle = P2.rgba(C.ink, 0.45); g.lineWidth = U * 0.035; for (let i = 0; i < lines; i++) { const y = box.y1 - box.h * (0.25 + i * 0.13); g.beginPath(); g.moveTo(box.x0 + box.w * 0.15, y); g.lineTo(box.x0 + box.w * (0.55 + (i * 37 % 30) / 100), y); g.stroke(); } });
  P.layer((g) => { g.beginPath(); g.arc((box.x0 + box.x1) / 2, box.y1 - box.h * 0.08, U * 0.07, 0, 7); g.fill(); }, '#b8402a', { lip: 0.8 });
  P.innerShade(P2.shade(c, -0.5), { alpha: 0.2, blurPx: 4 });
};
const lutePaint = () => (P) => {
  const { box, g, U } = P, cx = (box.x0 + box.x1) / 2, by = box.y0 + box.h * 0.27;
  P.fill('#b87a3e'); P.felt(0.8);
  P.layer((gg) => gg.fillRect(cx - box.w * 0.09, box.y0 + box.h * 0.45, box.w * 0.18, box.h * 0.5), '#6a3e20', { lip: 0.8 });   // neck
  P.layer((gg) => { gg.beginPath(); gg.ellipse(cx, by, box.w * 0.44, box.h * 0.25, 0, 0, 7); gg.fill(); }, '#c8884a', { lip: 1 });
  for (let i = -2; i <= 2; i++) P.layer((gg) => gg.fillRect(cx + i * box.w * 0.15 - box.w * 0.035, box.y0, box.w * 0.07, box.h * 0.5), P2.shade('#c8884a', (i % 2) * 0.08 - 0.04), { lip: 0.3, shadow: 0.3, depth: 0.4 });
  P.layer((gg) => { gg.beginPath(); gg.arc(cx, by + box.h * 0.07, box.w * 0.12, 0, 7); gg.fill(); }, '#3a2010', { lip: 0.6 });
  P.layer((gg) => { gg.lineWidth = box.w * 0.035; gg.beginPath(); gg.arc(cx, by + box.h * 0.07, box.w * 0.15, 0, 7); gg.stroke(); }, C.cream, { lip: 0.5 });
  P.layer((gg) => gg.fillRect(cx - box.w * 0.16, box.y1 - box.h * 0.1, box.w * 0.32, box.h * 0.1), '#5a3218', { lip: 0.8 });   // peg box
  P.draw(() => { g.strokeStyle = P2.rgba('#fff2d0', 0.7); g.lineWidth = U * 0.012; for (let i = -2; i <= 2; i++) { g.beginPath(); g.moveTo(cx + i * box.w * 0.025, box.y0 + box.h * 0.12); g.lineTo(cx + i * box.w * 0.02, box.y1 - box.h * 0.08); g.stroke(); } });
  P.innerShade('#3a1a08', { alpha: 0.35, blurPx: 8 });
};
const catPaint = () => (P) => {
  const { box, g, U } = P;
  P.gradient('#7a6a5e', '#5a4a40', 0.5); P.felt(1);
  for (let i = 0; i < 4; i++) P.layer((gg) => { gg.beginPath(); gg.ellipse(box.x0 + box.w * (0.25 + i * 0.12), box.y0 + box.h * 0.5, box.w * 0.035, box.h * 0.3, 0.3, 0, 7); gg.fill(); }, '#4a3a32', { lip: 0.4, shadow: 0.3 });
  P.draw(() => { g.strokeStyle = P2.rgba(C.ink, 0.8); g.lineWidth = U * 0.04; g.beginPath(); g.arc(box.x1 - box.w * 0.2, box.y0 + box.h * 0.62, U * 0.06, 0.2, 2.9); g.stroke(); g.beginPath(); g.arc(box.x1 - box.w * 0.1, box.y0 + box.h * 0.62, U * 0.06, 0.2, 2.9); g.stroke(); });
  P.innerShade('#2a1a10', { alpha: 0.35, blurPx: 6 });
};
// the board game print, seen from above (print top = far edge): a meadow with the ring of tiles, as on the map
const TILE = { start: '#E8E8E8', monster: '#A84444', elite: '#E0A030', treasure: '#3FA7D6', event: '#8E6CC0', shop: '#4CAF50', rest: '#26A69A' };
const RING = ['start', 'monster', 'event', 'monster', 'elite', 'event', 'monster', 'rest', 'monster', 'treasure', 'monster', 'event', 'monster', 'shop', 'monster', 'rest', 'monster', 'treasure', 'event', 'monster', 'elite', 'event', 'monster', 'rest'];
const boardTop = () => (P) => {
  const { box, g, r, U } = P, cx = (box.x0 + box.x1) / 2, cy = (box.y0 + box.y1) / 2;
  P.gradient('#9cba72', '#86a862', 0.6); P.felt(0.9);
  P.draw(() => { for (let k = 0; k < 40; k++) { const x = box.x0 + r() * box.w, y = box.y0 + r() * box.h, rr = 0.2 + r() * 0.6, gr = g.createRadialGradient(x, y, 0, x, y, rr); gr.addColorStop(0, P2.rgba('#6f9050', 0.35)); gr.addColorStop(1, P2.rgba('#6f9050', 0)); g.fillStyle = gr; g.fillRect(x - rr, y - rr, rr * 2, rr * 2); } });
  P.layer((gg) => { gg.beginPath(); gg.ellipse(cx + box.w * 0.12, cy - box.h * 0.12, box.w * 0.09, box.h * 0.1, 0.2, 0, 7); gg.fill(); }, '#7ab0c0', { lip: 0.8 });    // pond
  // the ring: a diamond touching the middle of each edge
  const pts = [[cx, box.y0 + box.h * 0.06], [box.x1 - box.w * 0.05, cy], [cx, box.y1 - box.h * 0.06], [box.x0 + box.w * 0.05, cy]];
  const n = RING.length, per = n / 4, tw = Math.hypot(box.w * 0.45, box.h * 0.44) / per;
  for (let i = 0; i < n; i++) {
    const s = Math.floor(i / per), t = (i % per + 0.5) / per, [ax, ay] = pts[s], [bx, by] = pts[(s + 1) % 4];
    const x = ax + (bx - ax) * t, y = ay + (by - ay) * t, ang = Math.atan2(by - ay, bx - ax);
    P.layer((gg) => { gg.save(); gg.translate(x, y); gg.rotate(ang); gg.beginPath(); gg.roundRect(-tw * 0.46, -tw * 0.36, tw * 0.92, tw * 0.72, tw * 0.08); gg.fill(); gg.restore(); }, TILE[RING[i]], { lip: 0.9, depth: 0.6 });
  }
  P.layer((gg) => { gg.lineWidth = box.w * 0.035; gg.strokeRect(box.x0 + box.w * 0.0175, box.y0 + box.w * 0.0175, box.w * 0.965, box.h - box.w * 0.035); }, '#6a4428', { lip: 0.9 });   // the wooden frame
  P.layer((gg) => { gg.beginPath(); gg.arc(cx, box.y0 + box.h * 0.12, U * 0.06, 0, 7); gg.fill(); }, '#ffd54f', { lip: 1 });   // the pawn on the start
  P.innerShade('#2a3a10', { alpha: 0.25, blurPx: 8 });
};
// the furry barkeeper's paw (shape units: palm 0..1.1, round digits above with short claws, fur tufts on the sides)
const PAW = { fx: [-0.54, -0.18, 0.18, 0.54], fw: 0.38, flen: (i, open) => (open ? 0.78 : 0.62) - Math.abs(i - 1.5) * 0.1, base: 0.92 };
const furStrokes = (P, { y0, y1, x0 = -0.8, x1 = 0.8, n = 90, len = 0.16 }) => P.draw((g) => {
  g.lineCap = 'round';
  for (let k = 0; k < n; k++) { const x = x0 + P.r() * (x1 - x0), y = y0 + P.r() * (y1 - y0), a = (P.r() - 0.5) * 0.5, l = len * (0.6 + P.r() * 0.7);
    g.strokeStyle = P2.rgba(P.r() < 0.55 ? C.furD : C.furL, 0.35 + P.r() * 0.3); g.lineWidth = 0.025 + P.r() * 0.02;
    g.beginPath(); g.moveTo(x, y); g.quadraticCurveTo(x + Math.sin(a) * l * 0.5 + 0.02, y + l * 0.5, x + Math.sin(a) * l, y + l * Math.cos(a)); g.stroke(); }
});
const handPaint = (open = false) => (P) => {
  P.gradient(P2.shade(C.fur, 0.1), P2.shade(C.fur, -0.12), 0.3); P.felt(1);
  furStrokes(P, { y0: -0.1, y1: 1.6, n: 120 });
  PAW.fx.forEach((x, i) => {
    const top = PAW.base + PAW.flen(i, open);
    P.layer((g) => { g.beginPath(); g.moveTo(x - 0.09, top - 0.05); g.quadraticCurveTo(x + 0.02, top + 0.06, x + 0.02, top + 0.2); g.quadraticCurveTo(x + 0.1, top + 0.04, x + 0.09, top - 0.05); g.closePath(); g.fill(); }, C.claw, { lip: 0.6, depth: 0.4 });   // claw
    if (open) P.layer((g) => { g.beginPath(); g.ellipse(x, top - 0.22, 0.15, 0.18, 0, 0, 7); g.fill(); }, C.pad, { lip: 0.7, depth: 0.6 });   // toe bean
  });
  if (open) P.layer((g) => { for (const [cx, cy, r] of [[-0.26, 0.32, 0.2], [0, 0.27, 0.21], [0.26, 0.32, 0.2], [0, 0.56, 0.3]]) { g.beginPath(); g.arc(cx, cy, r, 0, 7); g.fill(); } }, C.pad, { lip: 0.8, depth: 0.7 });   // palm pad
  else P.draw((g) => { g.strokeStyle = P2.rgba(C.furD, 0.6); g.lineWidth = 0.04; for (let i = 0; i < 3; i++) { const x = (PAW.fx[i] + PAW.fx[i + 1]) / 2; g.beginPath(); g.moveTo(x, PAW.base + 0.05); g.lineTo(x, PAW.base + 0.5); g.stroke(); } });
  P.innerShade(P2.shade(C.furD, -0.4), { alpha: 0.45, blurPx: 7 });
};

// ---- the printed floor: dark planks running toward the viewer, a red rug before the counter ------------------------
const SHEET = H.printGround(({ g, ppu, X, Z, rnd: r }) => {
  const pw = 1.6;
  for (let x = -64; x < 64; x += pw) {
    let z = -40;
    while (z < 40) {
      const L = 6 + r() * 10, col = P2.shade(pick([C.floor, C.floorB, C.floorC]), (r() - 0.5) * 0.08);
      g.fillStyle = col; g.fillRect(X(x) + 0.04 * ppu, Z(z) + 0.04 * ppu, pw * ppu - 0.08 * ppu, L * ppu - 0.08 * ppu);
      g.strokeStyle = P2.rgba('#2a160c', 0.25); g.lineWidth = 0.05 * ppu;
      for (let k = 0; k < 3; k++) { const gx = X(x + 0.2 + r() * (pw - 0.4)); g.beginPath(); g.moveTo(gx, Z(z + 0.3)); g.bezierCurveTo(gx + 0.2 * ppu, Z(z + L * 0.3), gx - 0.2 * ppu, Z(z + L * 0.6), gx, Z(z + L - 0.3)); g.stroke(); }
      g.fillStyle = P2.rgba('#1e0e06', 0.6); for (const e of [0.35, L - 0.35]) for (const s of [0.3, pw - 0.3]) { g.beginPath(); g.arc(X(x + s), Z(z + e), 0.07 * ppu, 0, 7); g.fill(); }
      if (r() < 0.25) { g.fillStyle = P2.rgba('#3a2214', 0.5); g.beginPath(); g.ellipse(X(x + pw / 2), Z(z + r() * L), 0.18 * ppu, 0.3 * ppu, 0, 0, 7); g.fill(); }
      z += L;
    }
  }
}, { ppu: 18 });

// ---- the back wall: plaster between timbers, wainscot below -------------------------------------------------------
function buildBack() {
  const WZ = -14.2;
  for (const [x0, x1] of [[-44, -14], [-14, 22], [22, 56]]) put('back', rect(x1 - x0, 24), plaster(C.plaster), { x: (x0 + x1) / 2, y: 0, z: WZ, res: 0.5, sharp: 0 });
  put('back', rect(100, 3.6), wood(C.timberB, { planks: 4 }), { x: 6, z: WZ + 0.12, res: 0.6, sharp: 0 });   // wainscot
  for (const x of [-27, -18.2, 23.2, 41]) put('back', rect(1.4, 24), wood(C.timber, { planks: 1, vertical: true }), { x, z: WZ + 0.3, res: 0.6, sharp: 0 });
  put('back', rect(100, 1.3), wood(C.timber, { planks: 1 }), { x: 6, y: 14.2, z: WZ + 0.35, res: 0.6, sharp: 0 });
  for (const x of [-32, -6, 28, 46]) put('back', rect(1.2, 10), wood(C.timber, { planks: 1, vertical: true }), { x, y: 14, z: WZ + 0.3, rz: 0.55, res: 0.6, sharp: 0 });   // braces

  // the hearth on the left
  const HX = -11.5;
  const arch = (w, h) => { const p = [[-w / 2, 0], [w / 2, 0]]; for (let i = 0; i <= 16; i++) { const a = i / 16 * Math.PI; p.push([Math.cos(a) * w / 2, h - w / 2 + Math.sin(a) * w / 2]); } return p; };
  put('back', rect(11, 24), stones(C.stone), { x: HX, z: WZ + 1.0, res: 0.6, sharp: 0, holes: [arch(6.2, 5.4).map(([x, y]) => [x, y + 0.01])] });
  put('back', rect(6.4, 5.6), (P) => { P.gradient('#1a0e08', '#3a2014', 1.2); P.felt(0.5); P.glow((g) => { g.globalAlpha = 0.25; g.fillRect(P.box.x0, P.box.y0, P.box.w, P.box.h * 0.5); }); }, { x: HX, z: WZ + 0.3, res: 0.5, glow: true });
  for (const [dx, dz, s] of [[-1.2, 0, 1], [1.3, 0.1, 0.9], [0, 0.25, 1.15]]) put('back', shapeOf((g) => { g.beginPath(); g.moveTo(0, 2.05); g.bezierCurveTo(0.3, 1.45, 0.92, 1.0, 0.8, 0.45); g.quadraticCurveTo(0.62, 0, 0, 0); g.quadraticCurveTo(-0.62, 0, -0.8, 0.45); g.bezierCurveTo(-0.92, 1.0, -0.3, 1.45, 0, 2.05); g.fill(); }, 1.9, 2.1), flame(), { x: HX + dx, z: WZ + 0.55 + dz, res: 0.8, glow: true, scale: s * 1.25 });
  for (const [dx, rz] of [[-0.9, 0.25], [0.8, -0.2]]) put('back', rect(3.2, 0.55), wood('#5a3018', { planks: 1 }), { x: HX + dx, y: 0.05, z: WZ + 0.85, rz, res: 0.8 });
  put('back', rect(12.5, 0.6), wood(C.timber, { planks: 1 }), { x: HX, y: 6.6, z: WZ + 1.75, res: 0.7 });     // mantel front
  flat('back', rect(12.5, 1.4), wood(C.timberB, { planks: 2 }), { x: HX, y: 7.2, z: WZ + 1.75, res: 0.6 });   // mantel top
  put('back', shapeOf((g) => { draw2.ell(g, 0, 1.1, 1.05, 1.1); draw2.rect(g, -0.28, 1.6, 0.56, 3.4); draw2.rect(g, -0.4, 4.7, 0.8, 0.7, 0.1); }, 2.3, 5.5), lutePaint(), { x: HX - 1.0, y: 8.3, z: WZ + 1.3, rz: 0.32, res: 1 });
  put('back', shapeOf((g) => draw2.ell(g, 0, 1.0, 1.0, 1.0), 2.1, 2.1), (P) => { P.gradient('#e8d8b0', '#cdb88e', 0.5); P.felt(0.6); const { box, g, U } = P, cx = (box.x0 + box.x1) / 2, cy = (box.y0 + box.y1) / 2; P.layer((gg) => { gg.lineWidth = U * 0.08; gg.beginPath(); gg.arc(cx, cy, box.w * 0.42, 0, 7); gg.stroke(); }, C.brass, { lip: 0.8 }); P.draw(() => { g.strokeStyle = C.ink; g.lineWidth = U * 0.05; g.beginPath(); g.moveTo(cx, cy); g.lineTo(cx, cy + box.h * 0.3); g.moveTo(cx, cy); g.lineTo(cx + box.w * 0.22, cy); g.stroke(); }); }, { x: HX + 3.2, y: 7.4, z: WZ + 1.6, res: 1 });   // clock
  for (const dx of [-5, 4.8]) put('back', rect(0.5, 1.4), candlePaint(), { x: HX + dx, y: 7.3, z: WZ + 1.8, res: 1.2, glow: true });
  H.lamp(HX, 2.0, WZ + 2.6, 3.6, 30);
  // log pile beside the hearth
  for (let i = 0; i < 6; i++) put('back', shapeOf((g) => draw2.ell(g, 0, 0.55, 0.55, 0.55), 1.15, 1.15), (P) => { const { box } = P, cx = (box.x0 + box.x1) / 2, cy = (box.y0 + box.y1) / 2; P.fill('#8a5a34'); P.felt(0.8); for (const rr of [0.36, 0.22]) P.layer((g) => { g.lineWidth = box.w * 0.05; g.beginPath(); g.arc(cx, cy, box.w * rr, 0, 7); g.stroke(); }, '#c8945a', { lip: 0.5 }); P.innerShade('#3a1a08', { alpha: 0.4, blurPx: 5 }); },
    { x: HX - 8.6 + (i % 3) * 1.05 + (i >= 3 ? 0.5 : 0), y: i >= 3 ? 0.95 : 0, z: WZ + 2.6, res: 1 });

  // the back bar: cabinet + three shelves of bottles in the middle
  put('back', rect(26, 3.4), panelWood(C.counterB, { panels: 5 }), { x: SHX, z: -11.4, res: 0.7 });
  flat('back', rect(26.6, 2.2), wood(C.timberB, { planks: 2 }), { x: SHX, y: 3.4, z: -11.4, res: 0.6 });
  const SH = [5.6, 8.2, 10.8], glassCols = [C.green, C.amber, C.wine, C.blue, '#6a8a3a', '#a85a2a'];
  rnd = P2.rng(31);
  for (const y of SH) {
    flat('back', rect(25, 1.5), wood(C.timberB, { planks: 1 }), { x: SHX, y, z: -13.3, res: 0.6 });
    put('back', rect(25, 0.32), wood(C.timber, { planks: 1 }), { x: SHX, y: y - 0.32, z: -12.55, res: 0.6 });
    for (const bx of [SHX - 11.5, SHX + 11.5]) put('back', shapeOf((g) => draw2.poly(g, [[-0.3, 0], [0.3, 0], [0.3, 0.9]]), 0.7, 0.95), wood(C.timber, { planks: 1 }), { x: bx, y: y - 1.2, z: -13.8, res: 0.8 });
    let x = SHX - 11.6;
    while (x < SHX + 11.2) {
      const kind = pick(['wine', 'wine', 'flask', 'jar', 'mug', 'squat']), col = pick(glassCols), lab = pick([C.cream, '#e8d090', '#d8c0a0']);
      let w = 0.9, pts;
      if (kind === 'wine') { const h = between(1.9, 2.3); w = 0.7; pts = shapeOf((g) => { draw2.rect(g, -0.34, 0, 0.68, h * 0.62, 0.12); draw2.ell(g, 0, h * 0.62, 0.34, 0.16); draw2.rect(g, -0.11, h * 0.6, 0.22, h * 0.4, 0.05); }, 0.8, h + 0.05); }
      else if (kind === 'flask') { const h = between(1.5, 1.8); w = 1.0; pts = shapeOf((g) => { draw2.ell(g, 0, h * 0.34, 0.5, h * 0.34); draw2.rect(g, -0.13, h * 0.5, 0.26, h * 0.5, 0.05); }, 1.1, h + 0.05); }
      else if (kind === 'jar') { const h = between(1.2, 1.5); w = 1.0; pts = shapeOf((g) => { draw2.rect(g, -0.48, 0, 0.96, h * 0.86, 0.18); draw2.rect(g, -0.4, h * 0.82, 0.8, h * 0.18, 0.06); }, 1.05, h + 0.05); }
      else if (kind === 'mug') { w = 1.3; pts = mugShape(); }
      else { const h = between(1.1, 1.3); w = 1.1; pts = shapeOf((g) => { draw2.ell(g, 0, h * 0.4, 0.55, h * 0.4); draw2.rect(g, -0.18, h * 0.6, 0.36, h * 0.4, 0.06); }, 1.2, h + 0.05); }
      const paint = kind === 'mug' ? mugPaint('#9a7a52', C.brass) : kind === 'jar' ? mugPaint(P2.mix(col, '#e8e0c0', 0.5), C.brass) : bottle(col, lab, kind === 'wine' ? C.wine : '#8a6a3a');
      put('back', pts, paint, { x: x + w / 2, y, z: -13.2 + (rnd() - 0.5) * 0.4, ry: (rnd() - 0.5) * 0.3, res: 1.1 });
      x += w + between(0.05, 0.35);
    }
  }
  // the tavern sign above the shelves: a wooden plaque with a mug
  put('back', shapeOf((g) => draw2.rect(g, -3.6, 0, 7.2, 2.2, 0.5), 7.3, 2.3), (P) => { const { box } = P, cx = (box.x0 + box.x1) / 2; P.gradient('#9a6a3e', '#7a4e2c', 0.3); P.felt(1); P.layer((g) => { g.beginPath(); g.roundRect(box.x0 + 0.25, box.y0 + 0.25, box.w - 0.5, box.h - 0.5, 0.35); g.fill(); }, '#6a3e22', { lip: 0.9 }); P.layer((g) => { g.beginPath(); g.roundRect(cx - 0.55, box.y0 + 0.5, 1.1, 1.2, 0.15); g.fill(); g.lineWidth = 0.18; g.beginPath(); g.arc(cx + 0.62, box.y0 + 1.1, 0.32, -1.5, 1.5); g.stroke(); }, C.brass, { lip: 0.9 }); P.layer((g) => g.fillRect(cx - 0.6, box.y0 + 1.5, 1.2, 0.28), C.cream, { lip: 0.7 }); for (const s of [-1, 1]) P.layer((g) => { g.beginPath(); g.arc(cx + s * 2.1, box.y0 + 1.1, 0.42, 0, 7); g.fill(); }, s < 0 ? '#c8484a' : '#3f7fb8', { lip: 0.8 }); P.innerShade('#2a1408', { alpha: 0.35, blurPx: 8 }); },
    { x: SHX, y: 12.3, z: -13.6, res: 1 });

  // barrels on a rack on the right, the quest board beyond them
  for (const [bx, by, r] of [[27.3, 0.4, 2.4], [32.2, 0.4, 2.4], [29.75, 4.95, 2.2]]) {
    put('back', shapeOf((g) => draw2.ell(g, 0, r, r, r), r * 2 + 0.1, r * 2 + 0.1), barrelFace('#9a6238'), { x: bx, y: by, z: -11.8, res: 0.9 });
  }
  put('back', rect(11, 0.6), wood(C.timber, { planks: 1 }), { x: 29.75, y: 0, z: -11.2, res: 0.8 });
  put('back', rect(8.5, 6.6), (P) => { const { box } = P; P.gradient('#b8865a', '#a0744a', 0.3); P.felt(1); P.marks('dot', { color: '#6a4428', alpha: 0.4, size: 0.012, density: 1.2 }); P.layer((g) => { g.lineWidth = 0.45; g.strokeRect(box.x0 + 0.22, box.y0 + 0.22, box.w - 0.44, box.h - 0.44); }, C.timber, { lip: 0.9 }); P.innerShade('#3a1a08', { alpha: 0.35, blurPx: 10 }); }, { x: 41, y: 5.2, z: -13.6, res: 0.7 });
  rnd = P2.rng(57);
  for (const [nx, ny, w, h, c] of [[38.6, 8.5, 2.0, 2.4, C.cream], [41.2, 8.9, 1.8, 2.0, '#efe0a8'], [43.3, 8.3, 1.7, 2.2, C.cream], [39.5, 5.8, 2.2, 1.9, '#e8d0b0'], [42.4, 5.7, 2.3, 2.2, C.cream]])
    put('back', rect(w, h), notePaint(c, Math.round(h * 2)), { x: nx, y: ny - h / 2, z: -13.2, rz: (rnd() - 0.5) * 0.18, res: 1 });
  // hanging lanterns (chains from above the frame)
  for (const [lx, ly, lz] of [[-6, 11.2, -7.5], [7, 11.6, -8.5], [21, 11.2, -9.5]]) {
    put('back', rect(0.14, 14), (P) => { P.fill('#2a1e16'); }, { x: lx, y: ly + 1.9, z: lz, res: 0.5, edge: 0 });
    put('back', shapeOf((g) => { draw2.rect(g, -0.62, 0.15, 1.24, 1.5, 0.1); draw2.poly(g, [[-0.75, 1.6], [0.75, 1.6], [0, 2.3]]); draw2.rect(g, -0.45, 0, 0.9, 0.2); }, 1.6, 2.4), lanternPaint(), { x: lx, y: ly, z: lz, res: 1, glow: true });
    H.lamp(lx, ly + 1, lz + 0.8, 1.7, 18);
  }
}

// ---- the counter: front panel, a corner at its left end, top, foot rail; things on it; stools in front ---------------
function buildCounter() {
  const L = CX1 - CX0, MX = (CX0 + CX1) / 2, D = CF - CB;
  put('counter', rect(L, TOP - 0.25), panelWood(C.counter, { panels: 11 }), { x: MX, z: CF, res: 0.75 });
  put('counter', rect(D, TOP - 0.25), panelWood(C.counterB, { panels: 1 }), { x: CX0, z: (CF + CB) / 2, ry: -Math.PI / 2, res: 0.9 });   // the end face
  flat('counter', rect(L + 0.8, D + 0.6), (P) => {   // the top: planks along x, a few mug rings
    const { box, g, r, U } = P; P.gradient(P2.shade(C.top, 0.05), P2.shade(C.top, -0.1), 0); P.felt(1);
    P.layer((gg) => { for (let i = 0; i < 4; i++) { gg.fillStyle = i % 2 ? P2.shade(C.top, -0.05) : P2.shade(C.top, 0.04); gg.fillRect(box.x0 - 1, box.y0 + box.h * i / 4 + 0.03, box.w + 2, box.h / 4 - 0.06); } }, C.top, { lip: 0.6, depth: 0.6 });
    P.draw(() => { g.strokeStyle = P2.rgba('#4a2a14', 0.3); g.lineWidth = U * 0.012; for (let k = 0; k < 70; k++) { const y = box.y0 + r() * box.h, x = box.x0 + r() * box.w; g.beginPath(); g.moveTo(x, y); g.bezierCurveTo(x + 1, y + 0.05, x + 2, y - 0.05, x + 3, y); g.stroke(); }
      g.strokeStyle = P2.rgba('#4a2410', 0.22); g.lineWidth = U * 0.02; for (const [x, y] of [[-22, 1.2], [-16, 3.6], [-9, 2.6], [4, 1.6], [12, 3.0]]) { g.beginPath(); g.arc(x, box.y0 + y, 0.45, 0, 6.28); g.stroke(); } });
    P.innerShade('#3a1a08', { alpha: 0.2, blurPx: 10 });
  }, { x: MX, y: TOP, z: CF + 0.6, res: 0.9 });
  put('counter', rect(L + 0.8, 0.3), wood(C.counterB, { planks: 1 }), { x: MX, y: TOP - 0.3, z: CF + 0.6, res: 0.8 });   // the top's front lip
  put('counter', rect(D + 0.6, 0.3), wood(C.counterB, { planks: 1 }), { x: CX0 - 0.4, y: TOP - 0.3, z: (CF + 0.6 + CB) / 2, ry: -Math.PI / 2, res: 0.9 });
  put('counter', rect(L - 1, 0.22), (P) => { P.gradient('#e0b060', '#a87a30', 1.4); P.felt(0.3); }, { x: MX + 0.5, y: 0.55, z: CF + 0.55, res: 0.6 });  // brass foot rail
  for (let x = CX0 + 3; x < CX1; x += 9) put('counter', rect(0.25, 0.6), (P) => P.fill('#8a6428'), { x, y: 0, z: CF + 0.45, res: 0.6 });
  rnd = P2.rng(91);
  const onTop = (pts, paint, x, z, o = {}) => put('counter', pts, paint, { x, y: TOP, z, ry: YAW * Math.PI / 180, res: 1.3, ...o });
  // left of the board: a candle at the corner, a mug
  onTop(rect(0.55, 1.6), candlePaint(), -7.6, -5.2, { glow: true }); H.lamp(-7.6, TOP + 1.8, -4.6, 0.8, 9);
  onTop(mugShape(), mugPaint('#9a7a52', C.brass), -6.9, -2.2);
  // right: candle, dice cup and dice, coins, ledger, mugs, apples, the sleeping cat
  onTop(rect(0.55, 1.6), candlePaint(), 8.6, -5.0, { glow: true }); H.lamp(8.6, TOP + 1.8, -4.4, 0.8, 9);
  onTop(shapeOf((g) => draw2.rect(g, -0.55, 0, 1.1, 1.3, 0.12), 1.15, 1.35), (P) => { P.gradient('#6a3a22', '#4a2414', 0.4); P.felt(1); P.layer((g) => g.fillRect(P.box.x0 - 1, P.box.y1 - 0.3, P.box.w + 2, 0.18), C.brass, { lip: 0.8 }); P.innerShade('#1a0a04', { alpha: 0.4, blurPx: 5 }); }, 9.4, -2.6);
  for (const [dx, dz, f] of [[10.8, -1.7, 5], [11.5, -2.3, 2]]) flat('counter', rect(0.55, 0.55), (P) => { const { box, g } = P; P.fill(C.cream); P.felt(0.4); g.fillStyle = C.ink; for (let i = 0; i < f; i++) { g.beginPath(); g.arc(box.x0 + box.w * (0.25 + (i % 3) * 0.25), box.y0 + box.h * (0.3 + Math.floor(i / 3) * 0.4), box.w * 0.08, 0, 7); g.fill(); } P.innerShade('#3a2a1a', { alpha: 0.3, blurPx: 3 }); }, { x: dx, y: TOP + 0.02, z: dz, ry: (rnd() - 0.5) * 1.2, res: 1.2 });
  for (let i = 0; i < 4; i++) flat('counter', shapeOf((g) => draw2.ell(g, 0, 0.3, 0.3, 0.3), 0.62, 0.62), (P) => { P.gradient('#f0c860', '#c89a38', 0.3); P.felt(0.3); P.layer((g) => { g.lineWidth = 0.05; g.beginPath(); g.arc(0, 0.3, 0.2, 0, 7); g.stroke(); }, '#b08030', { lip: 0.6 }); }, { x: 12.6 + (i % 2) * 0.5, y: TOP + 0.02 + i * 0.01, z: -2.0 - (i > 1 ? 0.5 : 0), res: 1.2 });
  flat('counter', rect(2.6, 1.8), (P) => { const { box, g, U } = P; P.fill('#efe2c2'); P.felt(0.5); P.layer((gg) => gg.fillRect((box.x0 + box.x1) / 2 - 0.04, box.y0 - 1, 0.08, box.h + 2), '#b8a07a', { lip: 0.3 }); g.strokeStyle = P2.rgba(C.ink, 0.4); g.lineWidth = U * 0.03; for (let i = 0; i < 6; i++) for (const s of [-1, 1]) { const y = box.y1 - 0.3 - i * 0.22; g.beginPath(); g.moveTo((box.x0 + box.x1) / 2 + s * 0.2, y); g.lineTo((box.x0 + box.x1) / 2 + s * 1.1, y); g.stroke(); } }, { x: 15.6, y: TOP + 0.03, z: -3.4, ry: -0.25, res: 1 });
  onTop(mugShape(), mugPaint('#9a7a52', C.brass), 18.6, -2.4); onTop(mugShape(), mugPaint('#8a6a48', C.brass), 19.8, -3.6);
  onTop(shapeOf((g) => { draw2.ell(g, 0, 0.3, 1.0, 0.32); draw2.ell(g, -0.4, 0.7, 0.36, 0.34); draw2.ell(g, 0.3, 0.72, 0.36, 0.34); draw2.ell(g, -0.05, 0.98, 0.34, 0.32); }, 2.1, 1.35), (P) => { const { box } = P; P.fill('#b8402e'); P.felt(0.7); P.layer((g) => { g.beginPath(); g.ellipse((box.x0 + box.x1) / 2, box.y0 + 0.3, 1.0, 0.32, 0, 0, 7); g.fill(); }, '#8a6a4a', { lip: 0.9 }); P.layer((g) => { g.beginPath(); g.arc(box.x0 + 0.9, box.y0 + 0.85, 0.08, 0, 7); g.fill(); }, '#f2e0c0', { lip: 0.3 }); P.innerShade('#3a1208', { alpha: 0.35, blurPx: 5 }); }, 23.5, -3.0);
  onTop(shapeOf((g) => { draw2.ell(g, 0, 0.55, 1.4, 0.55); draw2.ell(g, 1.25, 0.8, 0.45, 0.42); draw2.poly(g, [[0.95, 1.0], [1.05, 1.42], [1.3, 1.12]]); draw2.poly(g, [[1.3, 1.12], [1.55, 1.42], [1.62, 1.0]]); draw2.ell(g, -1.45, 0.3, 0.55, 0.18, 0.4); }, 3.9, 1.5), catPaint(), 28.5, -3.8);
  // bar stools in front of the counter: a round seat (top + rim), a post, a foot ring and a base
  const stoolWood = '#7a4a2a';
  for (const [sx, sz] of [[-3.6, 2.4], [4.6, 2.2], [12.8, 2.3], [21, 2.2], [29.2, 2.3]]) {
    const ry = YAW * Math.PI / 180, SY = 2.15, R = 1.05;
    flat('counter', shapeOf((g) => draw2.ell(g, 0, R, R, R), R * 2 + 0.05, R * 2 + 0.05), (P) => { const { box } = P, cx = (box.x0 + box.x1) / 2, cy = (box.y0 + box.y1) / 2; P.gradient('#a8603a', '#8a4a2a', 0.8); P.felt(1); P.layer((g) => { g.beginPath(); g.arc(cx, cy, R * 0.8, 0, 7); g.fill(); }, '#9a3a2c', { lip: 0.9, depth: 0.7 }); P.marks('dot', { color: '#5a1c14', alpha: 0.35, size: 0.02, density: 0.6, region: box }); P.innerShade('#2a0e06', { alpha: 0.35, blurPx: 8 }); },
      { x: sx, y: SY, z: sz + R, res: 1.2 });
    // the seat's side and the foot ring as seen from the camera: bands under the front half of an ellipse (card through the post, facing the camera)
    // the seat's side and the foot ring as the camera sees them: the front half of an ellipse, on a card through the post
    const tp = Math.tan(25 * Math.PI / 180), n = 24, xs = Array.from({ length: n + 1 }, (_, i) => -1 + 2 * i / n);
    const sideP = [...xs.map((u) => [u * R, tp * R * (1 - Math.sqrt(1 - u * u))]), [R, 0.3 + tp * R], [-R, 0.3 + tp * R]];   // bottom curve, then the hidden top line
    put('counter', sideP, wood(stoolWood, { planks: 1 }), { x: sx, y: SY - 0.3 - tp * R, z: sz, ry, res: 1.2 });
    const r2 = 0.75, ring = [...xs.map((u) => [u * r2, tp * r2 * (1 - Math.sqrt(1 - u * u))]), ...xs.slice().reverse().map((u) => [u * r2, tp * r2 * (1 - Math.sqrt(1 - u * u)) + 0.13])];
    put('counter', rect(0.32, SY - 0.32), (P) => { P.gradient('#5a3a24', '#3a2416', 1.4); P.felt(0.5); }, { x: sx, y: 0, z: sz, ry, res: 1.2 });
    put('counter', ring, (P) => { P.gradient('#e0b060', '#a87a30', 1.4); P.felt(0.3); }, { x: sx, y: 0.8 - tp * r2, z: sz, ry, res: 1.4 });
    flat('counter', shapeOf((g) => draw2.ell(g, 0, 0.62, 0.62, 0.62), 1.3, 1.3), (P) => { P.gradient('#5a3a24', '#3a2416', 0.4); P.felt(0.5); }, { x: sx, y: 0.03, z: sz + 0.62, res: 1 });
  }
}

// ---- the board, its shadow catcher, and the barkeeper's hands in three poses ----------------------------------------
// everything below lives in a frame at the board's resting place: origin on the counter top, turned with the board
function boardFrame(role) {
  const f = new THREE.Group(); f.position.set(BOARD.x, TOP, BOARD.z); f.rotation.y = BOARD.ry; G[role].add(f);
  return f;
}
function into(frame, mesh) { if (mesh) { frame.attach(mesh); } return mesh; }
function boardMesh(role, frame, y0, z0) {
  const { w, d, t } = BOARD, at = (m) => into(frame, m);
  // built at the world origin, then moved into the frame (local coordinates: x along the board, z toward the camera)
  const local = (m, x, y, z) => { if (!m) return; m.position.set(x, y, z); G[role].remove(m); frame.add(m); };
  local(flat(role, rect(w, d), boardTop(), { res: 1.7 }), 0, y0 + t, z0 + d / 2);
  local(put(role, rect(w, t), wood('#6a4428', { planks: 1 }), { res: 1.3, edge: 0.03 }), 0, y0, z0 + d / 2);
  for (const s of [-1, 1]) local(put(role, rect(d, t), wood('#5a3820', { planks: 1 }), { ry: s * Math.PI / 2, res: 1.1, edge: 0.03 }), s * w / 2, y0, z0);
  const tree = (k) => [P2.roughen(EX.shape.tree(P2.rng(5 + k), { w: 0.9, h: 1.2, lobes: 6, canopy: 0.72, trunk: 0.28 }), P2.rng(9 + k)), EX.paintTree({ leaf: ['#4f8f3e', '#6aa23e', '#3e8452'][k % 3], trunk: '#6b4a2e', ink: C.ink, accents: ['#a8cc62', '#86b850'] }, { trunkTop: 0.26, berries: 0 })];
  for (const [dx, dz, k] of [[-0.9, -0.4, 0], [0.7, -0.9, 1], [-0.1, 0.5, 2]]) { const [pts, paint] = tree(k); local(put(role, pts, paint, { ry: YAW * Math.PI / 180 - BOARD.ry, res: 2.4, edge: 0.03 }), dx, y0 + t, z0 + dz); }
}
const handOutline = (open) => shapeOf((g) => {
  draw2.rect(g, -0.76, 0, 1.52, 1.1, 0.45);                          // round palm
  PAW.fx.forEach((x, i) => { const top = PAW.base + PAW.flen(i, open); draw2.rect(g, x - PAW.fw / 2, PAW.base - 0.15, PAW.fw, top - PAW.base + 0.15, 0.19); draw2.poly(g, [[x - 0.09, top - 0.05], [x + 0.09, top - 0.05], [x + 0.02, top + 0.2]]); });
  g.save(); g.translate(0.62, 0.4); g.rotate(open ? -1.0 : -0.7); draw2.rect(g, -0.17, 0, 0.36, 0.62, 0.17); g.restore();   // thumb
  for (const sd of [-1, 1]) draw2.poly(g, [[sd * 0.7, 0.1], [sd * 0.7, 0.32], [sd * 0.86, 0.12]]);   // a fur tuft at the wrist
}, 2.6, 2.1);
const armOutline = (len) => shapeOf((g) => { draw2.rect(g, -0.52, 0, 1.04, len, 0.16); }, 1.1, len + 0.05);
function hand(role, frame, s, { x, y, z, rx = 0, open = false, flat: lying = false, scale = 1 }) {
  // one hand: s = -1 left, +1 right (mirrored outline); lying = palm down on the board, fingers toward the camera
  const pts0 = handOutline(open), pts = s < 0 ? pts0.map(([px, py]) => [-px, py]).reverse() : pts0;
  const m = lying ? put(role, pts, handPaint(open), { rx: -Math.PI / 2, ry: Math.PI, res: 1.8, back: 'mirror' }) : put(role, pts, handPaint(open), { rx, res: 1.8, back: 'mirror' });
  if (m) { m.position.set(x, y, z); m.scale.setScalar(scale); G[role].remove(m); frame.add(m); }
}
function arm(role, frame, { x, y, z, rx, len }) {
  // a forearm in a rolled-up shirt sleeve, from (x, y, z) up along the card, tipped toward the camera by rx
  const m = put(role, armOutline(len), (P) => { const { box } = P; P.gradient(P2.shade(C.fur, 0.06), P2.shade(C.fur, -0.16), 0); P.felt(1);
    furStrokes(P, { y0: box.y0, y1: box.y1, x0: -0.6, x1: 0.6, n: 140 });
    const sl = box.y0 + Math.min(1.6, box.h * 0.35);   // the rolled-up shirt sleeve near the elbow
    P.layer((g) => g.fillRect(box.x0 - 1, box.y0 - 1, box.w + 2, sl - box.y0 + 1), C.shirt, { lip: 0.9 });
    P.layer((g) => g.fillRect(box.x0 - 1, sl - 0.32, box.w + 2, 0.32), P2.shade(C.shirt, -0.12), { lip: 0.8 });
    P.innerShade(P2.shade(C.furD, -0.4), { alpha: 0.4, blurPx: 6 }); }, { rx, res: 1.6, back: 'mirror' });
  if (m) { m.position.set(x, y, z); G[role].remove(m); frame.add(m); }
}
function buildBoardAndHands() {
  const { w, d, t } = BOARD, back = CB - BOARD.z;   // the counter's back edge in the frame (about -2.9)
  if (built('board')) boardMesh('board', boardFrame('board'), 0, 0);
  if (LAYER === 'shadow') {   // only the board's shadow on the counter top
    const catcher = new THREE.Mesh(new THREE.PlaneGeometry(30, 8), new THREE.ShadowMaterial({ color: '#2a1006', opacity: 0.55 }));
    catcher.rotation.x = -Math.PI / 2; catcher.position.set(BOARD.x, TOP + 0.005, BOARD.z); catcher.receiveShadow = true; H.scene.add(catcher);
  }
  // final pose: palms flat on the far corners, forearms going back over the counter's far edge and down behind it
  if (built('hands')) { const f = boardFrame('hands'); for (const s of [-1, 1]) {
    const hx = s * (w / 2 - 0.95), wz = -d / 2 + 0.15;
    hand('hands', f, s, { x: hx, y: t + 0.03, z: wz - 0.15, flat: true, scale: 1.05 });
    const a = 0.42, len = 3.2;   // 24 deg below level, going back
    arm('hands', f, { x: hx, y: t + 0.06 - Math.sin(a) * len, z: wz - Math.cos(a) * len, rx: Math.PI / 2 - a, len });
  } }
  // lift pose: board held up behind the far edge, hands on its sides, forearms straight down behind the counter
  if (built('lift')) { const f = boardFrame('lift'), bz = back - d / 2 + 0.2; boardMesh('lift', f, LIFT_Y, bz); for (const s of [-1, 1]) {
    hand('lift', f, s, { x: s * (w / 2 + 0.2), y: LIFT_Y - 1.0, z: bz + 0.4 });
    arm('lift', f, { x: s * (w / 2 + 0.2), y: LIFT_Y - 5.2, z: bz + 0.3, rx: 0.06, len: 4.6 });
  } }
  // release pose: empty open hands raised behind the board
  if (built('up')) { const f = boardFrame('up'); for (const s of [-1, 1]) {
    hand('up', f, s, { x: s * (w / 2 - 1.3), y: 0.7, z: back - 0.3, open: true });
    arm('up', f, { x: s * (w / 2 - 1.3), y: -3.7, z: back - 0.35, rx: 0.04, len: 4.6 });
  } }
}

buildBack();
buildCounter();
buildBoardAndHands();

// ---- layer visibility: what is seen, what only casts a shadow, what only hides things behind it ---------------------
function mode(group, m) {
  group.traverse((o) => {
    if (!o.isMesh) return;
    const mats = Array.isArray(o.material) ? o.material : [o.material];
    if (m === 'shadow') { mats.forEach((mt) => { mt.colorWrite = false; mt.depthWrite = false; }); o.castShadow = true; }
    if (m === 'occlude') { mats.forEach((mt) => { mt.colorWrite = false; mt.depthWrite = true; }); o.castShadow = false; }
  });
}
if (LAYER === 'back') mode(G.counter, 'shadow');
if (['board', 'hands', 'lift', 'up'].includes(LAYER)) mode(G.counter, 'occlude');
if (LAYER === 'hands') mode(G.board, 'occlude');
if (LAYER === 'shadow') mode(G.board, 'shadow');
if (!['all', 'back'].includes(LAYER)) {
  SHEET.visible = false;
  H.scene.traverse((o) => { if (o.isMesh && o.geometry?.parameters?.width === 800) o.visible = false; });
  H.scene.background = new THREE.Color('#' + BG);
} else H.scene.background = new THREE.Color('#1a0e08');

// layout for Unity: where key points land in the frame (0..1, y down), read with __tavern after start
window.__tavern = () => {
  const cam = H.camera, v = new THREE.Vector3();
  const P = (x, y, z) => { v.set(x, y, z).project(cam); return [+(v.x * 0.5 + 0.5).toFixed(4), +(0.5 - v.y * 0.5).toFixed(4)]; };
  const unit = (x, y, z) => { const a = P(x, y, z), b = P(x, y + 1, z); return +Math.hypot(a[0] - b[0], a[1] - b[1]).toFixed(4); };   // one world unit up, in frame heights
  const lb = (x, z) => { const c = Math.cos(BOARD.ry), s = Math.sin(BOARD.ry); return [BOARD.x + x * c + z * s, BOARD.z - x * s + z * c]; };
  const pt = (x, y, z) => ({ p: P(x, y, z), u: unit(x, y, z) });
  const bc = lb(0, 0), lc = lb(0, (CB - BOARD.z) - BOARD.d / 2 + 0.2), HX = -11.5, WZ = -14.2;
  return {
    aspect: cam.aspect, yaw: YAW,
    board: pt(bc[0], TOP + BOARD.t, bc[1]), lift: pt(lc[0], TOP + LIFT_Y + BOARD.t, lc[1]),
    standL: pt(-2.6, TOP, -3.3), standR: pt(3.8, TOP, -3.6), focus: pt(0.6, TOP + 1.6, -3.4),
    hearth: pt(HX, 1.3, WZ + 0.6), mantelL: pt(HX - 5, 8.55, WZ + 1.8), mantelR: pt(HX + 4.8, 8.55, WZ + 1.8),
    candleL: pt(-7.6, TOP + 1.45, -5.2), candleR: pt(8.6, TOP + 1.45, -5.0),
    lantern0: pt(-6, 12.2, -7.5), lantern1: pt(7, 12.6, -8.5), lantern2: pt(21, 12.2, -9.5),
    farEdge: [P(CX0, TOP, CB), P(0, TOP, CB), P(12, TOP, CB)], corner: P(CX0, TOP, CF + 0.6),
  };
};
H.start();
