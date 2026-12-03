// Heroine 01 — v2 ("line-first anime" construction)
// Changes vs v1: hair built from tapered clumps that flow from a parting,
// asymmetric side-swept bangs, 3/4 face with a head tilt, anime cut-in
// shadows + per-clump zigzag shine, line breaks at clump roots, bigger eyes.
import { Scene } from '../../core/scene.mjs';
import { spline, ellipse } from '../../core/geom.mjs';
import { clump } from '../../core/clump.mjs';

export const W = 200, H = 260;
export const FACE_CROP = [46, 4, 110, 160];

const P = {
  line: '#5c2c22', soft: '#a0574a',
  hairLine: '#5c2c22', hairIn: '#c48a62',
  hair: ['#a86a4c', '#d9a072', '#f3d7a0', '#fff4d6'],
  skin: ['#d98a7e', '#f5bfae', '#fff0e6', '#ffffff'],
  sclera: ['#c9bfd3', '#e4dbe8', '#fffbfd', '#ffffff'],
  iris: ['#232350', '#3d4f9a', '#6f93d8', '#bcd6f5'],
  pupil: Array(4).fill('#17163a'),
  lash: Array(4).fill('#2f1717'),
  white: Array(4).fill('#ffffff'),
  blazer: ['#3d2620', '#5a382c', '#7a5242', '#9a705c'], blazerLine: '#2c1712', blazerIn: '#3d2620',
  vest: ['#7d6450', '#a08570', '#bea58c', '#d6c0a6'], vestLine: '#4a3328',
  shirt: ['#9b93ad', '#cfc9da', '#f6f3f7', '#ffffff'], shirtLine: '#4f3b45',
  ribbon: ['#5e1820', '#9b2630', '#cc3b3f', '#ef7b70'], ribbonLine: '#3a0f14',
  mouth: '#9c4448', mouthIn: ['#6e2230', '#8a2f3a', '#e07a7a', '#f0a0a0'],
  blush: '#ffd2c8', blushLine: '#ee8d86', sweat: '#6fa6de',
};

export const EXPRESSIONS = {
  neutral: { eyes: 'open', mouth: 'small', brows: 'neutral', blush: 0 },
  smile: { eyes: 'smile', mouth: 'open', brows: 'happy', blush: 1 },
  flustered: { eyes: 'wide', mouth: 'wavy', brows: 'worried', blush: 2, sweat: true },
};

// head tilt: everything above the neck is authored upright, then rotated
const PIV = [100, 160], ANG = (6 * Math.PI) / 180;
const rot = ([x, y, f]) => {
  const dx = x - PIV[0], dy = y - PIV[1], c = Math.cos(ANG), s = Math.sin(ANG);
  return [PIV[0] + dx * c - dy * s, PIV[1] + dx * s + dy * c, f];
};
const T = pts => pts.map(rot);

function eye(sc, face, cx, cy, side, kx, e) {
  const tag = side > 0 ? 'N' : 'F';
  const L = pts => T(pts.map(([x, y, f]) => [cx + x * side * kx, cy + y, f]));
  if (e.eyes === 'smile') {
    const lash = sc.obj('lash' + tag, { ramp: P.lash });
    lash.fill(spline(L([[-10, 3, 1], [-5, -3.5], [2, -5.2], [8, -3.2], [12.5, 1, 1], [8, -0.8], [2, -2.6], [-5, -1.4]])));
    lash.fill(L([[10, -1], [14, 0.5], [11, 1]]));
    return;
  }
  const wide = e.eyes === 'wide';
  const sy = wide ? 1.1 : 1;
  const sclera = sc.obj('sclera' + tag, { ramp: P.sclera });
  sclera.fill(spline(L([[-10, 1, 1], [-7, -6 * sy], [0, -9 * sy], [8, -8 * sy], [11.5, -4, 1], [10.5, 4], [5, 9.5 * sy], [-3, 9 * sy]])));
  sclera.shadeIf((x, y) => (y < cy - 4.5 ? 1 : undefined));

  const ik = wide ? 0.72 : 1;
  const [icx, icy] = T([[cx + 0.5 * side * kx, cy + 2]])[0];
  const irx = 6.6 * kx * ik, iry = 9.6 * ik;
  const iris = sc.obj('iris' + tag, { ramp: P.iris });
  iris.fill(ellipse(icx, icy, irx, iry, ANG)).clipTo(sclera);
  iris.shadeIf((x, y) => {
    const v = (y - icy) / iry;
    return v < -0.3 ? 0 : v < 0.12 ? 1 : v < 0.55 ? 2 : 3;
  });
  iris.rim(1, 0, 0); iris.rim(-1, 0, 0);
  const pupil = sc.obj('pupil' + tag, { ramp: P.pupil });
  pupil.fill(ellipse(icx + 0.3 * side, icy + 0.8, 2.8 * kx * ik, 4.4 * ik, ANG)).clipTo(sclera);

  const hl = sc.obj('hl' + tag, { ramp: P.white });
  hl.fill(ellipse(icx - 2.4 * side * kx, icy - 4.4 * ik, 2 * kx, 2.6));
  hl.fill(ellipse(icx + 3.2 * side * kx, icy + 5 * ik, 1.1, 1.1));
  hl.clipTo(sclera);

  const lash = sc.obj('lash' + tag, { ramp: P.lash });
  lash.fill(spline(L([[-11, 1.5, 1], [-8, -6.5 * sy], [-1, -10.5 * sy], [7, -10 * sy], [12.5, -7], [16, -9.5, 1], [14, -4.5], [12, -2, 1], [10, -5.5], [6, -7.8 * sy], [-1, -8.2 * sy], [-7, -5 * sy], [-9.6, 1.5, 1]])));
  lash.fill(L([[11, -3], [14.5, 0.5], [10.4, -1]]));
  face.stroke(spline(L([[-5, -13.5 * sy], [1, -14.7 * sy], [8, -13.2 * sy]]), false), P.skin[0]);
  face.stroke(spline(L([[2, 9.8 * sy], [6.5, 8], [9.5, 5.5]]), false), P.soft);
}

export function build(exprName = 'neutral') {
  const e = EXPRESSIONS[exprName];
  const sc = new Scene(W, H);
  const hairOpt = { ramp: P.hair, line: P.hairLine, inner: P.hairIn, group: 'hair', groupLineMinY: -1 };

  // ---------- clump helper
  const C = (name, spine, width, o = {}) => {
    const c = clump(T(spine), width, o);
    const ob = sc.obj(name, hairOpt);
    ob.fill(c.poly());
    ob.breakLines(c.band(0, o.rootBreak ?? 0.16, -1.3, 1.3));
    if (o.shadow !== false) ob.shade(c.wedge(o.wedgeAt ?? 0.4, o.side ?? -1, o.depth ?? 0.75), 1);
    if (o.cut) ob.shade(c.wedge(o.cut, -(o.side ?? -1), 0.35), 1);
    if (o.shine !== undefined) ob.shade(c.shine(o.shine, o.shineLen ?? 0.05), 3);
    if (o.dark) ob.shadeIf(() => 1);
    ob.c = c;
    return ob;
  };

  // ---------- back hair: a dark "tent" behind the head, ending in clumps
  const back = sc.obj('backHair', hairOpt);
  back.fill(spline(T([[104, 20], [124, 22], [140, 32], [150, 50], [155, 74], [156, 100], [150, 124], [50, 124], [45, 100], [47, 74], [52, 50], [62, 34], [80, 23]])));
  back.shadeIf(() => 1);
  // long hair falls BEHIND the shoulders: clumps converge inward and disappear behind the blazer
  const backClumps = [
    C('backL2', [[62, 60], [47, 100], [44, 140], [50, 180], [58, 210]], 24, { shadow: false, dark: true, profile: t => (t < 0.3 ? 1 : 1 - 0.3 * t) }),
    C('backL', [[70, 36], [54, 76], [50, 118], [54, 158], [62, 205]], 34, { shadow: false, dark: true, profile: t => (t < 0.3 ? 1 : 1 - 0.3 * t) }),
    C('backR2', [[138, 60], [153, 100], [156, 140], [150, 180], [142, 210]], 24, { shadow: false, dark: true, profile: t => (t < 0.3 ? 1 : 1 - 0.3 * t) }),
    C('backR', [[130, 36], [146, 76], [150, 118], [146, 158], [138, 205]], 34, { shadow: false, dark: true, profile: t => (t < 0.3 ? 1 : 1 - 0.3 * t) }),
  ];

  // ---------- body (not tilted)
  const neck = sc.obj('neck', { ramp: P.skin, line: P.line });
  neck.fill([[91, 134], [110, 134], [111, 170], [89, 170]]);
  const blazer = sc.obj('blazer', { ramp: P.blazer, line: P.blazerLine, inner: P.blazerIn, group: 'blazer' });
  blazer.fill(spline([[89, 164], [74, 169], [58, 177], [47, 190], [42, 212], [40, 240], [39, 264, 1], [161, 264, 1], [160, 240], [158, 212], [153, 190], [142, 177], [126, 169], [111, 164]]));
  blazer.rim(12, 0, 1);
  blazer.shadeIf((x, y) => (x < 96 && !blazer.has(x, y - 2) ? 3 : undefined));
  blazer.stroke(spline([[50, 196], [53, 228], [53, 262]], false), P.blazerIn);
  blazer.stroke(spline([[150, 196], [147, 228], [147, 262]], false), P.blazerLine);
  blazer.stroke(spline([[60, 236], [66, 246], [64, 258]], false), P.blazerIn);
  const vest = sc.obj('vest', { ramp: P.vest, line: P.vestLine });
  vest.fill([[84, 162], [116, 162], [118, 196], [100, 240, 1], [82, 196]]);
  vest.rim(4, 0, 1);
  for (let y = 214; y < 240; y += 3) vest.stroke([[90, y], [110, y]], P.vest[1]);
  const shirt = sc.obj('shirt', { ramp: P.shirt, line: P.shirtLine });
  shirt.fill([[87, 160], [113, 160], [112, 182], [100, 208, 1], [88, 182]]);
  for (const side of [-1, 1]) {
    const R = pts => pts.map(([x, y, f]) => [100 + x * side, y, f]);
    const lapel = sc.obj('lapel' + side, { ramp: P.blazer, line: P.blazerLine, inner: P.blazerIn, group: 'blazer', groupLineMinY: 0 });
    lapel.fill(R([[4, 166], [16, 171], [20, 182], [0, 232, 1], [6, 196], [6, 180]]));
    if (side > 0) lapel.shadeIf(() => 1);
    const collar = sc.obj('collar' + side, { ramp: P.shirt, line: P.shirtLine });
    collar.fill(R([[1, 166, 1], [10, 160], [14, 166], [11, 181, 1], [2, 176]]));
    collar.rim(0, -2, 1);
  }
  sc.cast(neck, [sc.get('collar-1'), sc.get('collar1')], 0, 2, 1);
  const ribbon = sc.obj('ribbon', { ramp: P.ribbon, line: P.ribbonLine });
  ribbon.fill(spline([[100, 175, 1], [92, 169], [88, 175], [91, 182], [100, 178, 1], [109, 182], [112, 175], [108, 169]]));
  ribbon.fill([[98, 177], [93, 196, 1], [97, 194], [99.5, 182]]);
  ribbon.fill([[102, 177], [107, 196, 1], [103, 194], [100.5, 182]]);
  ribbon.rim(0, 2, 1);
  sc.obj('knot', { ramp: P.ribbon, line: P.ribbonLine }).fill(ellipse(100, 176, 2.6, 3));

  // ---------- face (3/4, turned slightly to the viewer's left)
  const face = sc.obj('face', { ramp: P.skin, line: P.line });
  face.fill(spline(T([[98, 52], [122, 56], [133, 72], [135, 96], [133, 116], [127, 132], [115, 145], [97, 153, 1], [86, 147], [77, 137], [71, 124], [70, 114], [69, 100], [70, 80], [76, 62]])));
  sc.cast(neck, [face], 0, 6, 1);

  if (e.blush) {
    for (const [bx, kx] of [[81, 0.8], [115, 1]]) {
      face.paint(ellipse(...T([[bx, 126]])[0].slice(0, 2), 7.5 * kx, 3, ANG), P.blush);
      for (let k = -2; k <= 2; k++) {
        const x = bx + k * 2.6 * kx;
        face.stroke(T([[x - 1, 128], [x + 1.2, 124]]), P.blushLine);
      }
    }
  }
  eye(sc, face, 81, 114, -1, 0.8, e);
  eye(sc, face, 114, 114, 1, 1, e);

  // brows (on the face only; bangs hide most of them)
  const brow = { neutral: [[-7, -18], [0, -19.5], [8, -18.5]], happy: [[-7, -19], [0, -21.5], [8, -20]], worried: [[-7, -21.5], [0, -19.5], [8, -16.5]] }[e.brows];
  face.stroke(spline(T(brow.map(([x, y]) => [114 + x, 114 + y])), false), P.hairIn);
  face.stroke(spline(T(brow.map(([x, y]) => [81 - x * 0.8, 114 + y])), false), P.hairIn);

  face.dot(...T([[93, 127]])[0].slice(0, 2), P.skin[0]);
  face.dot(...T([[94, 126]])[0].slice(0, 2), P.skin[1]);
  if (e.mouth === 'small') face.stroke(spline(T([[90.5, 138.5], [94, 139.6], [97.5, 138.6]]), false), P.mouth);
  if (e.mouth === 'wavy') face.stroke(T([[89, 139.5], [91, 137.8], [93, 139.5], [95, 137.8], [97, 139.5], [99, 137.8]]), P.mouth);
  if (e.mouth === 'open') {
    const m = sc.obj('mouth', { ramp: P.mouthIn, line: P.mouth });
    m.fill(spline(T([[88.5, 135.8, 1], [94, 136.8], [100, 135.8, 1], [97, 141.2], [94, 142.6], [91, 141.2]])));
    m.shadeIf((x, y) => (y >= T([[94, 140]])[0][1] ? 2 : 1));
  }

  // ---------- front hair: tapered clumps flowing from a parting at (110,30)
  const sides = [
    C('sideL2', [[60, 60], [52, 96], [50, 130], [54, 168], [52, 214]], 11, { side: -1, rootBreak: 0.3 }),
    C('sideL', [[67, 50], [61, 80], [60, 112], [63, 145], [68, 180], [66, 214], [70, 236]], 18, { side: -1, rootBreak: 0.25 }),
    C('sideR2', [[142, 60], [150, 96], [152, 132], [150, 170], [152, 216]], 12, { side: 1, rootBreak: 0.3 }),
    C('sideR', [[135, 50], [141, 82], [142, 114], [139, 146], [135, 180], [137, 214], [132, 240]], 20, { side: 1, rootBreak: 0.25 }),
  ];
  const volume = [
    C('volL', [[112, 27], [88, 23], [68, 33], [57, 56], [54, 84]], 26, { side: -1, shadow: false }),
    C('volR', [[106, 27], [130, 27], [146, 41], [151, 64], [150, 90]], 26, { side: 1, shadow: false }),
  ];
  const bangs = [
    C('b6', [[118, 33], [133, 42], [141, 62], [142, 86]], 13, { side: 1, shine: 0.22 }),
    C('b1', [[106, 31], [90, 43], [78, 65], [72, 91], [71, 112], [74, 119]], 19, { side: -1, shine: 0.2, cut: 0.6 }),
    C('b2', [[108, 33], [98, 51], [90, 75], [87, 97], [90, 110]], 14, { side: -1, shine: 0.2 }),
    C('b5', [[116, 33], [126, 49], [131, 73], [130, 97], [125, 114]], 16, { side: 1, shine: 0.2, cut: 0.65 }),
    C('b3', [[110, 35], [106, 57], [101, 79], [97, 100]], 12, { side: -1, shine: 0.22 }),
    C('b4', [[113, 35], [115, 59], [114, 83], [110, 107], [107.5, 119]], 10, { side: -1, shine: 0.2 }),
  ];
  const ahoge = C('ahoge', [[110, 29], [106, 17], [111, 7], [121, 8]], 5, { shadow: false, taper: 1.1, rootBreak: 0.35 });

  const front = [...sides, ...volume, ...bangs, ahoge];
  // each clump shades what lies under it; the bangs throw a "tent" shadow on the face
  front.forEach((o, k) => sc.cast(o, front.slice(k + 1), 1, 2, 1));
  sc.cast(face, [...bangs, ...sides], 1, 3, 1);
  sc.cast(blazer, [...sides, neck], 3, 3, 1);
  sc.cast(back, [face, neck, blazer, ...sides], 2, 2, 0);
  for (const b of backClumps) sc.cast(b, [face, neck, blazer, ...sides], 2, 2, 0);

  if (e.sweat) {
    for (const [sx, sy] of T([[138, 84], [144, 92], [137, 99]])) {
      sc.fillTop([[sx - 2.5, sy - 2], [sx + 2.5, sy - 2], [sx, sy + 2.5]], '#ffffff');
      sc.stroke([[sx - 3, sy - 2.5], [sx, sy + 2.5], [sx + 3, sy - 2.5]], P.sweat);
    }
  }
  return sc;
}
