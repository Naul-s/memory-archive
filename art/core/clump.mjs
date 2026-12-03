// Anime hair clump: a tapered shape built around a spine curve.
// Local coordinates: t in [0,1] runs root -> tip along the spine,
// u in [-1,1] runs across the clump (u=+1 is the right-hand side when walking root -> tip).
import { spline } from './geom.mjs';

function resample(pts, n) {
  const cum = [0];
  for (let i = 1; i < pts.length; i++) cum.push(cum[i - 1] + Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]));
  const L = cum[cum.length - 1];
  const out = [];
  let j = 0;
  for (let k = 0; k <= n; k++) {
    const d = (k / n) * L;
    while (j < cum.length - 2 && cum[j + 1] < d) j++;
    const seg = cum[j + 1] - cum[j] || 1, f = (d - cum[j]) / seg;
    out.push([pts[j][0] + (pts[j + 1][0] - pts[j][0]) * f, pts[j][1] + (pts[j + 1][1] - pts[j][1]) * f]);
  }
  return out;
}

// default width profile: slightly narrow root, full at ~25%, pointed tip
export const PROFILE = {
  pointed: (t, k = 0.9) => (t < 0.25 ? 0.8 + 0.8 * t : Math.pow((1 - t) / 0.75, k)),
  blunt: t => (t < 0.2 ? 0.85 + 0.75 * t : 1 - 0.45 * Math.pow((t - 0.2) / 0.8, 2)),
};

export function clump(spinePts, width, opt = {}) {
  const N = 96;
  const sp = resample(spline(spinePts, false), N);
  const prof = opt.profile ?? (t => PROFILE.pointed(t, opt.taper ?? 0.9));
  const nrm = sp.map((p, i) => {
    const a = sp[Math.max(0, i - 1)], b = sp[Math.min(N, i + 1)];
    const dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1;
    return [dy / l, -dx / l];
  });
  const at = (t, u) => {
    const f = Math.max(0, Math.min(1, t)) * N, i = Math.min(N - 1, Math.floor(f)), r = f - i;
    const p = [sp[i][0] + (sp[i + 1][0] - sp[i][0]) * r, sp[i][1] + (sp[i + 1][1] - sp[i][1]) * r];
    const n = [nrm[i][0] + (nrm[i + 1][0] - nrm[i][0]) * r, nrm[i][1] + (nrm[i + 1][1] - nrm[i][1]) * r];
    const w = (width * prof(Math.max(0, Math.min(1, t)))) / 2;
    return [p[0] - n[0] * u * w, p[1] - n[1] * u * w];
  };
  const local = list => list.map(([t, u]) => at(t, u));
  const band = (t0, t1, u0, u1, steps = 24) => {
    const out = [];
    for (let k = 0; k <= steps; k++) out.push(at(t0 + ((t1 - t0) * k) / steps, u0));
    for (let k = steps; k >= 0; k--) out.push(at(t0 + ((t1 - t0) * k) / steps, u1));
    return out;
  };
  const poly = () => band(0, 1, -1, 1, N);
  // cut-in shadow wedge along one side (side=+1 / -1), starting at t0
  const wedge = (t0, side = 1, depth = 0.9) => {
    const out = [];
    for (let k = 0; k <= 24; k++) { const t = t0 + ((1 - t0) * k) / 24; out.push(at(t, side * 1.1)); }
    for (let k = 24; k >= 0; k--) {
      const t = t0 + ((1 - t0) * k) / 24, s = Math.sin((k / 24) * Math.PI * 0.5);
      out.push(at(t, side * (1.1 - depth * 2 * s)));
    }
    return out;
  };
  // short zigzag highlight across the clump at t, following its surface
  const shine = (t, len = 0.09, from = -0.65, to = 0.45, teeth = 2) => {
    const out = [at(t, from), at(t, to)];
    const k = teeth * 2;
    for (let i = 0; i <= k; i++) {
      const u = to - ((to - from) * i) / k;
      out.push(at(t + (i % 2 ? len * 0.45 : len), u));
    }
    return out;
  };
  return { sp, at, local, band, poly, wedge, shine };
}
