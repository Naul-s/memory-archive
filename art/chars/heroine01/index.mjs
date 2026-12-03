// Heroine 01 (art test). Bust sprite 200x260, front view.
// Every part is a function of the expression parameters.
import { Scene } from '../../core/scene.mjs';
import { spline, ellipse, mirrorPts } from '../../core/geom.mjs';

export const W = 200, H = 260;

const P = {
  line: '#40201f',
  hairLine: '#5a3222', hairIn: '#8f5d3a',
  hair: ['#a8784e', '#d2a874', '#ecd3a0', '#fbf0d2'],
  skin: ['#d4877a', '#f2b9a8', '#fde8dc', '#fff7f1'],
  sclera: ['#bfb8d0', '#d9d4e6', '#fbfaff', '#ffffff'],
  iris: ['#1f1d45', '#38458a', '#5f7fc8', '#9fc0ee'],
  pupil: ['#15142e', '#15142e', '#15142e', '#15142e'],
  lash: ['#2e1a1d', '#2e1a1d', '#2e1a1d', '#2e1a1d'],
  white: ['#ffffff', '#ffffff', '#ffffff', '#ffffff'],
  blazer: ['#3a2219', '#563326', '#734b39', '#8f6650'], blazerLine: '#26140f', blazerIn: '#3a2219',
  vest: ['#7d6450', '#a08570', '#bea58c', '#d6c0a6'], vestLine: '#4a3328',
  shirt: ['#8f8aa6', '#c6c2d4', '#f2f0f4', '#ffffff'], shirtLine: '#4a3a46',
  ribbon: ['#5e1820', '#9b2630', '#cc3b3f', '#ef7b70'], ribbonLine: '#3a0f14',
  mouth: '#9c4448', mouthIn: ['#6e2230', '#8a2f3a', '#e07a7a', '#f0a0a0'],
  blush: '#f2928a', sweat: '#7fb6e8',
};

export const EXPRESSIONS = {
  neutral: { eyes: 'open', mouth: 'small', brows: 'neutral', blush: 0 },
  smile: { eyes: 'smile', mouth: 'open', brows: 'happy', blush: 1 },
  flustered: { eyes: 'wide', mouth: 'wavy', brows: 'worried', blush: 2, sweat: true },
};

const R = (cx, cy, side, pts, k = 1) => pts.map(p => [cx + p[0] * side * k, cy + p[1] * k, p[2]]);
const EK = 1.15; // eye scale

function eye(sc, face, cx, cy, side, e) {
  const tag = side > 0 ? 'R' : 'L';
  if (e.eyes === 'smile') {
    const lash = sc.obj('lash' + tag, { ramp: P.lash });
    lash.fill(spline(R(cx, cy, side, [[-9, 2, 1], [-4, -3.5], [3, -4], [8, -1], [10, 2, 1], [8, 0.5], [3, -2.2], [-4, -1.8]], EK)));
    return;
  }
  const wide = e.eyes === 'wide';
  const s = wide ? 1.08 : 1;
  const sclera = sc.obj('sclera' + tag, { ramp: P.sclera });
  sclera.fill(spline(R(cx, cy, side, [[-9, -1, 1], [-4, -6 * s], [3, -7 * s], [9, -4, 1], [8.5, 3], [3, 8 * s], [-4, 7 * s]], EK)));
  sclera.shadeIf((x, y) => (y < cy - 3.5 * EK ? 1 : undefined));

  const iris = sc.obj('iris' + tag, { ramp: P.iris });
  const irx = (wide ? 4.6 : 6) * EK, iry = (wide ? 6.6 : 8.6) * EK;
  const icx = cx + 0.5 * side, icy = cy + 1.5 * EK;
  iris.fill(ellipse(icx, icy, irx, iry)).clipTo(sclera);
  iris.shadeIf((x, y) => {
    if (y < icy - iry * 0.35) return 0;
    if (y > icy + iry * 0.45) return 3;
    return y > icy ? 2 : 1;
  });
  iris.rim(1, 0, 0); iris.rim(-1, 0, 0);

  const pupil = sc.obj('pupil' + tag, { ramp: P.pupil });
  pupil.fill(ellipse(icx, icy + 0.5, wide ? 1.6 : 2.6, wide ? 2.6 : 4)).clipTo(sclera);

  const hl = sc.obj('hl' + tag, { ramp: P.white });
  const hx = icx - 3 * side, hy = icy - 4;
  hl.fill([[hx - 1.5, hy - 1.5], [hx + 1.5, hy - 1.5], [hx + 1.5, hy + 1.5], [hx - 1.5, hy + 1.5]]);
  hl.fill([[icx + 2.5 * side - 0.6, icy + 4], [icx + 2.5 * side + 0.6, icy + 4], [icx + 2.5 * side + 0.6, icy + 5.2], [icx + 2.5 * side - 0.6, icy + 5.2]]);
  hl.clipTo(sclera);

  const lash = sc.obj('lash' + tag, { ramp: P.lash });
  lash.fill(spline(R(cx, cy, side, [[-10, -0.5, 1], [-5, -7.5 * s], [3, -8.8 * s], [9, -6], [12.5, -7.5, 1], [10, -3, 1], [4, -6 * s], [-3, -5.6 * s], [-8.5, -0.5, 1]], EK)));
  face.stroke(R(cx, cy, side, [[1, 8.2 * s], [5, 6.5], [7.5, 4]], EK), P.hairLine);
}

export function build(exprName = 'neutral') {
  const e = EXPRESSIONS[exprName];
  const sc = new Scene(W, H);
  const cx = 100;

  // --- back hair (falls behind the shoulders)
  const backHair = sc.obj('backHair', { ramp: P.hair, line: P.hairLine, inner: P.hairIn, group: 'hair', groupLineMinY: 58 });
  backHair.fill(spline([[100, 20], [126, 25], [143, 40], [151, 64], [153, 100], [155, 140], [153, 180], [147, 205, 1], [53, 205, 1], [47, 180], [45, 140], [47, 100], [49, 64], [57, 40], [74, 25]]));
  backHair.shadeIf(() => 1);

  // --- neck & body
  const neck = sc.obj('neck', { ramp: P.skin, line: P.line });
  neck.fill([[90, 136], [110, 136], [111, 170], [89, 170]]);

  const blazer = sc.obj('blazer', { ramp: P.blazer, line: P.blazerLine, inner: P.blazerIn, group: 'blazer' });
  blazer.fill(spline([[89, 164], [74, 169], [58, 177], [47, 190], [42, 212], [40, 240], [39, 264, 1], [161, 264, 1], [160, 240], [158, 212], [153, 190], [142, 177], [126, 169], [111, 164]]));
  blazer.shadeIf((x, y) => (x < 96 && !blazer.has(x, y - 2) ? 3 : undefined));
  blazer.rim(12, 0, 1);
  blazer.stroke(spline([[50, 196], [53, 228], [53, 262]], false), P.blazerIn);
  blazer.stroke(spline([[150, 196], [147, 228], [147, 262]], false), P.blazerLine);

  const vest = sc.obj('vest', { ramp: P.vest, line: P.vestLine });
  vest.fill([[84, 162], [116, 162], [118, 196], [100, 240, 1], [82, 196]]);
  vest.rim(4, 0, 1);
  for (let y = 214; y < 240; y += 3) vest.stroke([[90, y], [110, y]], P.vest[1]);
  const shirt = sc.obj('shirt', { ramp: P.shirt, line: P.shirtLine });
  shirt.fill([[87, 160], [113, 160], [112, 182], [100, 208, 1], [88, 182]]);

  for (const side of [-1, 1]) {
    const lapel = sc.obj('lapel' + side, { ramp: P.blazer, line: P.blazerLine, inner: P.blazerIn, group: 'blazer', groupLineMinY: 0 });
    lapel.fill(R(cx, 0, side, [[4, 166], [16, 171], [20, 182], [0, 232, 1], [6, 196], [6, 180]]));
    if (side > 0) lapel.shadeIf(() => 1);
    const collar = sc.obj('collar' + side, { ramp: P.shirt, line: P.shirtLine });
    collar.fill(R(cx, 0, side, [[1, 166, 1], [10, 160], [14, 166], [11, 181, 1], [2, 176]]));
    collar.rim(0, -2, 1);
  }
  sc.cast(neck, [sc.get('collar-1'), sc.get('collar1')], 0, 2, 1);

  const ribbon = sc.obj('ribbon', { ramp: P.ribbon, line: P.ribbonLine });
  ribbon.fill(spline([[100, 175, 1], [92, 169], [88, 175], [91, 182], [100, 178, 1], [109, 182], [112, 175], [108, 169]]));
  ribbon.fill([[98, 177], [93, 196, 1], [97, 194], [99.5, 182]]);
  ribbon.fill([[102, 177], [107, 196, 1], [103, 194], [100.5, 182]]);
  ribbon.rim(0, 2, 1);
  const knot = sc.obj('knot', { ramp: P.ribbon, line: P.ribbonLine });
  knot.fill(ellipse(100, 176, 2.6, 3));

  // --- face
  const face = sc.obj('face', { ramp: P.skin, line: P.line });
  face.fill(spline([[100, 52], [122, 56], [132, 72], [133, 96], [131.5, 114], [127, 130], [116, 144], [100, 152, 1], [84, 144], [73, 130], [68.5, 114], [67, 96], [68, 72], [78, 56]]));
  sc.cast(neck, [face], 0, 5, 1);

  eye(sc, face, 84, 113, -1, e);
  eye(sc, face, 116, 113, 1, e);

  // nose, mouth, blush (clipped to face)
  face.dot(100, 128, P.skin[0]); face.dot(101, 127, P.skin[1]);
  if (e.mouth === 'small') face.stroke([[96.5, 138], [100, 139.3], [103.5, 138]], P.mouth);
  if (e.mouth === 'wavy') face.stroke([[94.5, 139.5], [96.5, 137.8], [98.5, 139.5], [100.5, 137.8], [102.5, 139.5], [104.5, 137.8]], P.mouth);
  if (e.mouth === 'open') {
    const m = sc.obj('mouth', { ramp: P.mouthIn, line: P.mouth });
    m.fill(spline([[94, 135.5, 1], [100, 136.5], [106, 135.5, 1], [103, 141], [100, 142.5], [97, 141]]));
    m.shadeIf((x, y) => (y >= 140 ? 2 : 1));
  }
  if (e.blush) {
    for (const side of [-1, 1]) for (let k = 0; k < (e.blush > 1 ? 5 : 4); k++) {
      const x = cx + side * 17 + (k - 2) * 2.5;
      face.stroke([[x - 1.2, 127.5], [x + 1.2, 123.5]], P.blush);
    }
  }

  // --- front hair: crown + bangs + side locks
  const hairOpt = { ramp: P.hair, line: P.hairLine, inner: P.hairIn, group: 'hair', groupLineMinY: 58 };
  const crown = sc.obj('crown', hairOpt);
  crown.fill(spline([[60, 64], [63, 42], [80, 28], [100, 23], [120, 28], [137, 42], [140, 64], [126, 52], [100, 48], [74, 52]]));

  // side locks first (bangs overlap them at the temples): S-curve, spreading on the shoulders
  const sides = [];
  for (const side of [-1, 1]) {
    const flick = sc.obj('flick' + side, hairOpt);
    flick.fill(spline(R(cx, 0, side, [[44, 168], [56, 180], [71, 196, 1], [58, 191], [47, 184]])));
    const inner = sc.obj('side' + side, hairOpt);
    inner.fill(spline(R(cx, 0, side, [[29, 56], [37, 60], [40, 86], [38.5, 112], [36, 136], [38, 160], [44, 184], [50, 204], [51, 226, 1], [43, 207], [35, 186], [29.5, 162], [28, 136], [27.5, 108], [27.5, 84]])));
    for (const o of [flick, inner]) o.rim(side > 0 ? 3 : -2, 0, 1);
    inner.stroke(spline(R(cx, 0, side, [[32, 92], [32.5, 136], [37, 172], [45, 210]]), false), P.hairIn);
    sides.push(flick, inner);
  }

  const locks = [
    [[63, 54], [74, 46], [77, 70], [76, 92], [72, 115, 1], [69, 92], [66, 72]],
    [[72, 48], [86, 42], [89, 62], [88, 84], [84, 106, 1], [80, 84], [76, 62]],
    [[86, 44], [93, 42], [96, 64], [96, 86], [94, 103, 1], [91, 82], [88, 62]],
    [[92, 42], [110, 42], [108, 60], [105, 80], [101, 98, 1], [98, 80], [95, 60]],
    [[106, 42], [120, 46], [119, 64], [116, 84], [112.5, 104, 1], [110, 82], [108, 62]],
    [[117, 46], [127, 50], [127, 68], [124, 88], [119, 102, 1], [119, 84], [118, 64]],
    [[122, 48], [138, 54], [135, 72], [131, 94], [128, 115, 1], [126, 94], [124, 70]],
    [[107, 46], [113, 46], [117, 74], [121, 100], [123, 121, 1], [117.5, 102], [111, 74]],
  ];
  const bangs = locks.map((pts, k) => {
    const o = sc.obj('lock' + k, hairOpt);
    o.fill(spline(pts));
    o.rim(2, 0, 1);
    return o;
  });
  const ahoge = sc.obj('ahoge', hairOpt);
  ahoge.fill(spline([[99, 25], [103, 12], [113, 6, 1], [106, 14], [102.5, 25]]));
  const hairFront = [crown, ahoge, ...sides, ...bangs];

  // highlight band: smooth top following the skull, jagged strand-like bottom
  const arcY = x => 45 + ((x - 100) / 40) ** 2 * 11;
  const spikes = [1, 4, 2, 5, 1, 3, 6, 2, 4, 1, 5, 3, 1, 4, 2, 5, 2, 3, 1, 4, 2];
  const band = [];
  for (let x = 62; x <= 138; x += 2) band.push([x, arcY(x) + 2]);
  spikes.forEach((s, k) => { const x = 138 - k * 3.8; band.push([x, arcY(x) + 4 + (k % 2 ? s : 0)]); });
  for (const o of [crown, ...bangs]) o.shade(band, 3);
  
  sc.cast(face, bangs, 1, 3, 1);
  sc.cast(face, sides, 0, 2, 1);
  sc.cast(blazer, [...sides, neck], 3, 3, 1);
  sc.cast(backHair, [face, neck, blazer, ...sides], 2, 2, 0);

  // brows: only where the forehead shows through the bangs
  const brow = {
    neutral: [[-8, -17], [-2, -18.5], [5, -17.5]],
    happy: [[-8, -18], [-2, -20.5], [5, -19]],
    worried: [[-8, -20], [-2, -18.5], [5, -16]],
  }[e.brows];
  for (const side of [-1, 1]) face.stroke(R(cx + side * 16, 113, side, brow.map(([x, y]) => [-x, y])), P.hairLine);

  if (e.sweat) {
    for (const [sx, sy] of [[137, 86], [143, 93], [136, 99]]) {
      sc.fillTop([[sx - 2.5, sy - 2], [sx + 2.5, sy - 2], [sx, sy + 2.5]], '#ffffff');
      sc.stroke([[sx - 3, sy - 2.5], [sx, sy + 2.5], [sx + 3, sy - 2.5]], P.sweat);
    }
  }
  return sc;
}
