// Bard map backdrop: a sunny meadow at the forest's edge, seen from above at the board's angle.
// The board (a diamond ring of tiles) is drawn on top in Unity: its screen band is kept clear of anything tall.
/* PAPER SPEC
BRIEF    backdrop for a monopoly-style board map; act 1 = forest; board ring covers the middle of the frame
SUBJECT  open grassland, scattered trees (not dense), a forest edge in the far corners, flowers, a small pond
PALETTE  greens like the battle forest (#4f8f3e #6aa23e #3e8452), meadow #a9c47e, cream #f1e6c8, ink #2e2a1a
LENS     pitch 40, fov 26 (close to the board's isometric look)
*/
import * as P2 from 'papercraft/lib/paperkit-2d.js';
import { layeredCard, clusterLayout } from 'papercraft/lib/paperkit-3d.js';
import * as EX from 'papercraft/examples/countryside.js';
import { createHarness } from '../popup-3d/harness.js';

const C = {
  ground: '#9cbf7c', wash: '#8db46e', washWarm: '#a9c486', washCool: '#80ad74',
  leafA: '#4f8f3e', leafB: '#6aa23e', leafC: '#3e8452', pine: '#2f6e42', pineB: '#4a8a3c', bush: '#3f8a52', bushB: '#7fa64a',
  stone: '#a9a48e', trunk: '#6b4a2e', ink: '#2e2a1a', red: '#c8452d', violet: '#9b7fb8', cream: '#f1e6c8', yellow: '#e8c34a',
  water: '#7fb3c4', waterDeep: '#5f97ad',
};
const Q = new URLSearchParams(location.search);
// the board ring on screen (NDC, -1..1; y up): centre, half extents, inner hollow (as a fraction of the outer diamond)
const RING = { cx: Number(Q.get('cx') ?? -0.04), cy: Number(Q.get('cy') ?? 0.06), hx: Number(Q.get('hx') ?? 0.92), hy: Number(Q.get('hy') ?? 0.76), inner: 0.68 };

const H = createHarness({ ground: C.ground, view: { pitch: 40, dist: 66, target: [0, 0, 0] }, lens: { greenDesat: 0.12, saturation: 1.0, maxBlur: 10, focusBand: 0.45 },
  bounds: { x0: -70, x1: 70, z0: -60, z1: 50 }, focus: [0, 0, 0] });
const V = new H.THREE.Vector3();
const ndc = (x, z, y = 0) => { H.camera.updateMatrixWorld(); V.set(x, y, z).project(H.camera); return [V.x, V.y]; };
const dRing = (x, z, y = 0) => { const [u, v] = ndc(x, z, y); return Math.abs(u - RING.cx) / RING.hx + Math.abs(v - RING.cy) / RING.hy; };
// outside: well clear of the ring (base and the top of a piece of height h) / hollow: well inside the inner edge
const outside = (x, z, h = 0) => dRing(x, z) > 1.12 && (h === 0 || dRing(x, z, h) > 1.06);
const hollow = (x, z, h = 0, k = 0.5) => dRing(x, z) < RING.inner * k && dRing(x, z, h) < RING.inner * k;
const onScreen = (x, z, m = 0.15) => { const [u, v] = ndc(x, z); return Math.abs(u) < 1 + m && v > -1 - m && v < 1 + m; };

const POND = { x: 6.5, z: 2.5, rx: 3.6, rz: 2.2 };
const pondPts = (k) => Array.from({ length: 40 }, (_, i) => { const a = i / 40 * Math.PI * 2, w = 1 + 0.08 * Math.sin(a * 3 + 1) + 0.05 * Math.sin(a * 5); return [POND.x + Math.cos(a) * POND.rx * k * w, POND.z + Math.sin(a) * POND.rz * k * w]; });
H.printGround(({ g, ppu, X, Z, rnd, washes, torn, drifts }) => {
  washes([C.wash, C.washWarm, C.wash, C.washCool]);
  // the pond inside the ring (off centre: the 3D dice land in the middle)
  torn(pondPts(1.12), P2.rgba('#6f8a52', 0.7));
  torn(pondPts(1.0), C.water, 'rgba(255,255,255,0.35)');
  torn(pondPts(0.6), P2.rgba(C.waterDeep, 0.6), 'rgba(0,0,0,0)');
  // mown stripes and clover patches
  for (let k = 0; k < 1400; k++) {
    const x = (rnd() - 0.5) * 120, z = (rnd() - 0.5) * 100, s = (0.15 + rnd() * 0.25) * ppu, pick = rnd();
    g.fillStyle = pick < 0.5 ? P2.rgba('#7da55a', 0.35) : pick < 0.8 ? P2.rgba('#c9d79a', 0.4) : P2.rgba(rnd() < 0.5 ? C.cream : C.yellow, 0.7);
    g.beginPath(); g.ellipse(X(x), Z(z), s * (pick < 0.8 ? 1.6 : 0.5), s * (pick < 0.8 ? 0.8 : 0.5), rnd() * 3, 0, 7); g.fill();
  }
  drifts((x, y) => {
    if (rnd() < 0.75) { g.strokeStyle = P2.rgba(rnd() < 0.5 ? '#5b8444' : '#8aa95a', 0.75); g.lineWidth = 1.5; g.beginPath(); g.moveTo(x, y); g.lineTo(x + (rnd() - 0.5) * 3, y - 5 - rnd() * 5); g.stroke(); }
    else { g.fillStyle = [C.cream, C.violet, C.yellow, '#e98f7a'][Math.floor(rnd() * 4)]; for (let q = 0; q < 5; q++) { const t = q / 5 * 6.283; g.beginPath(); g.arc(x + Math.cos(t) * 2.2, y + Math.sin(t) * 2.2, 1.6, 0, 7); g.fill(); } }
  });
});

let rnd = P2.rng(91);
const between = (a, b) => a + rnd() * (b - a);
const tuft = (w, h, n) => P2.shape.mound(rnd, { w, h, lobes: n, depth: 0.42 });
const mound = (w, h, lobes = 7, depth = 0.18) => P2.shape.mound(rnd, { w, h, lobes, depth });
const K = {
  tree: () => { const h = between(7, 9), w = h * between(0.74, 0.86); return [P2.roughen(EX.shape.tree(rnd, { w, h, lobes: 7 + Math.floor(rnd() * 3), canopy: 0.74, trunk: 0.28 }), rnd), EX.paintTree({ leaf: [C.leafA, C.leafB, C.leafC][Math.floor(rnd() * 3)], trunk: C.trunk, ink: C.ink }, { trunkTop: 0.26, berries: rnd() < 0.12 ? C.red : null })]; },
  pine: () => { const h = between(8, 11); return [P2.roughen(EX.shape.pine(rnd, { w: h * 0.55, h }), rnd), EX.paintPine({ leaf: rnd() < 0.6 ? C.pine : C.pineB, trunk: C.trunk, ink: C.ink })]; },
  shrub: () => { const w = between(3.5, 4.5); return [P2.roughen(mound(w, w * 0.6, 9, 0.12), rnd), EX.paintBush({ leaf: C.leafC }, { bands: 2 })]; },
  flowers: () => [P2.roughen(mound(4, 1.5, 11, 0.25), rnd), EX.paintBush({ leaf: '#6a9a52' }, { bands: 0, flowers: true, motifs: false })],
  tuft: () => [tuft(2.6, 1.9, 7), EX.paintBush({ leaf: '#86a85a' }, { bands: 2, flowers: false, motifs: false })],
  rock: () => { const w = between(2.4, 3.6); return [P2.roughen(mound(w, w * 0.55, 4, 0.1), rnd), EX.paintRock({ stone: C.stone, ink: C.ink }, { moss: true })]; },
  mushroom: () => [EX.props.mushroom(between(1.6, 2.0)), EX.paintMushroom()],
};
function bushStack(x, z, scale = 1) {
  const w = between(4.5, 6), col = rnd() < 0.55 ? C.bush : C.bushB, inner = P2.mix(col, '#efdcae', 0.5);
  const node = layeredCard([
    { pts: P2.roughen(mound(w, w * 0.42, 6, 0.2), rnd), paint: EX.paintBush({ leaf: P2.shade(col, -0.1) }, { bands: 0, motifs: false, grass: false }) },
    { pts: P2.roughen(mound(w * 0.74, w * 0.3, 5, 0.14), rnd), paint: EX.paintBush({ leaf: inner, stem: P2.shade(col, -0.35) }, { bands: 0 }), z: 0.4 },
  ], H.cardOpts(x, z, scale, null, 1));
  H.popup(null, null, { node, height: w * 0.42, x, z, scale, sway: 0.6 });
}
const placed = [];
const roomFor = (x, z, r) => placed.every(([px, pz, pr]) => Math.hypot(x - px, z - pz) > (r + pr) * 0.8);
function put(kind, x, z, scale, cross = false) {
  const r = (kind === 'tree' || kind === 'pine' ? 3 : 1.6) * scale;
  if (!roomFor(x, z, r)) return false;
  placed.push([x, z, r]);
  if (kind === 'bush') { bushStack(x, z, scale); return true; }
  H.popup(...K[kind](), { x, z, scale, cross, yaw: (rnd() - 0.5) * 0.5, sway: ['shrub', 'tuft', 'flowers'].includes(kind) ? 0.5 : 0 });
  return true;
}

function buildWorld() {
  const cellSeed = (gx, gz, salt) => (Math.imul(Math.round(gx * 10), 73856093) ^ Math.imul(Math.round(gz * 10), 19349663) ^ Math.imul(salt, 83492791)) >>> 0;
  // 1. outside the ring: a forest edge in the far corners, scattered trees nearer, low things in the near corners
  for (let gz = -60; gz <= 46; gz += 3.2) for (let gx = -72; gx <= 72; gx += 3.4) {
    rnd = P2.rng(cellSeed(gx, gz, 7));
    const x = gx + (rnd() - 0.5) * 2.6, z = gz + (rnd() - 0.5) * 2.4;
    if (!onScreen(x, z)) continue;
    const [, v] = ndc(x, z);
    const far = v > 0.25;                       // top half of the frame: trees may rise (they rise away from the ring)
    const h = far ? 8 : 0;
    if (!outside(x, z, h)) continue;
    const roll = rnd();
    if (far) {
      const edge = Math.min(1, (v - 0.25) / 0.6);   // denser toward the top corners: the forest edge
      if (roll < 0.18 + edge * 0.45) put(rnd() < 0.55 ? 'pine' : 'tree', x, z, 0.75 + rnd() * 0.3, true);
      else if (roll < 0.5) put(['bush', 'shrub', 'tuft', 'flowers', 'rock'][Math.floor(rnd() * 5)], x, z, 0.7 + rnd() * 0.3);
    } else {
      // near the lens: sparse, low (bushes, flowers, rocks); a lone tree only far out in the corners
      const [u] = ndc(x, z);
      if (Math.abs(u) > 0.8 && v < -0.55 && roll < 0.08) put('tree', x, z, 0.8, true);
      else if (roll < 0.32) put(['bush', 'shrub', 'tuft', 'flowers', 'flowers', 'rock', 'mushroom'][Math.floor(rnd() * 7)], x, z, 0.65 + rnd() * 0.3);
    }
  }
  // 2. the hollow inside the ring: a couple of small trees at the back, flowers round the pond, the middle kept low
  rnd = P2.rng(4242);
  for (let k = 0; k < 220; k++) {
    const x = (rnd() - 0.5) * 40, z = (rnd() - 0.5) * 30;
    const inPond = ((x - POND.x) / (POND.rx * 1.25)) ** 2 + ((z - POND.z) / (POND.rz * 1.3)) ** 2 < 1;
    if (inPond) continue;
    const [, v] = ndc(x, z);
    if (v > RING.cy + 0.12 && hollow(x, z, 4.5, 0.85) && rnd() < 0.12) { put('tree', x, z, 0.5, true); continue; }
    if (hollow(x, z, 1.5, 0.9) && rnd() < 0.22) put(['flowers', 'tuft', 'flowers', 'rock', 'shrub'][Math.floor(rnd() * 5)], x, z, 0.45 + rnd() * 0.2);
  }
}
buildWorld();
H.scene.background = new H.THREE.Color('#cfdca8');
H.start();
