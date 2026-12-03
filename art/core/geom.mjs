// Geometry: splines through authored points, polygon fill at pixel centers,
// pixel-perfect 1px strokes. All coordinates are floats, 1 unit = 1 px.

// pts: [[x,y], [x,y,1] ...]  third value 1 = sharp corner (zero tangent)
export function spline(pts, closed = true, tension = 1) {
  const n = pts.length;
  if (n < 2) return pts.map(p => [p[0], p[1]]);
  const P = i => closed ? pts[(i + n) % n] : pts[Math.max(0, Math.min(n - 1, i))];
  const segs = closed ? n : n - 1;
  const out = [];
  for (let i = 0; i < segs; i++) {
    const p0 = P(i - 1), p1 = P(i), p2 = P(i + 1), p3 = P(i + 2);
    const k = 0.5 * tension;
    const m1 = p1[2] ? [0, 0] : [(p2[0] - p0[0]) * k, (p2[1] - p0[1]) * k];
    const m2 = p2[2] ? [0, 0] : [(p3[0] - p1[0]) * k, (p3[1] - p1[1]) * k];
    const len = Math.hypot(p2[0] - p1[0], p2[1] - p1[1]);
    const steps = Math.max(4, Math.ceil(len * 3));
    for (let s = 0; s < steps; s++) {
      const t = s / steps, t2 = t * t, t3 = t2 * t;
      const h00 = 2 * t3 - 3 * t2 + 1, h10 = t3 - 2 * t2 + t, h01 = -2 * t3 + 3 * t2, h11 = t3 - t2;
      out.push([
        h00 * p1[0] + h10 * m1[0] + h01 * p2[0] + h11 * m2[0],
        h00 * p1[1] + h10 * m1[1] + h01 * p2[1] + h11 * m2[1],
      ]);
    }
  }
  if (!closed) out.push([pts[n - 1][0], pts[n - 1][1]]);
  return out;
}

export function ellipse(cx, cy, rx, ry, rot = 0, n = 48) {
  const out = [];
  const c = Math.cos(rot), s = Math.sin(rot);
  for (let i = 0; i < n; i++) {
    const a = (i / n) * Math.PI * 2;
    const x = Math.cos(a) * rx, y = Math.sin(a) * ry;
    out.push([cx + x * c - y * s, cy + x * s + y * c]);
  }
  return out;
}

export function mirrorPts(pts, axis) {
  return pts.map(p => (p.length > 2 ? [2 * axis - p[0], p[1], p[2]] : [2 * axis - p[0], p[1]]));
}

// Even-odd polygon fill, sampling pixel centers. Calls set(x,y) for each pixel.
export function fillPoly(poly, w, h, set) {
  let minY = Infinity, maxY = -Infinity;
  for (const p of poly) { minY = Math.min(minY, p[1]); maxY = Math.max(maxY, p[1]); }
  const y0 = Math.max(0, Math.floor(minY)), y1 = Math.min(h - 1, Math.ceil(maxY));
  const n = poly.length;
  for (let y = y0; y <= y1; y++) {
    const yc = y + 0.5;
    const xs = [];
    for (let i = 0; i < n; i++) {
      const a = poly[i], b = poly[(i + 1) % n];
      if ((a[1] <= yc && b[1] > yc) || (b[1] <= yc && a[1] > yc)) {
        xs.push(a[0] + ((yc - a[1]) / (b[1] - a[1])) * (b[0] - a[0]));
      }
    }
    xs.sort((p, q) => p - q);
    for (let i = 0; i + 1 < xs.length; i += 2) {
      const xa = Math.max(0, Math.ceil(xs[i] - 0.5)), xb = Math.min(w - 1, Math.floor(xs[i + 1] - 0.5));
      for (let x = xa; x <= xb; x++) set(x, y);
    }
  }
}

// Polyline -> ordered pixel list with "pixel perfect" L-corner removal.
export function strokePixels(poly) {
  const raw = [];
  const push = (x, y) => {
    const px = Math.floor(x), py = Math.floor(y);
    const last = raw[raw.length - 1];
    if (!last || last[0] !== px || last[1] !== py) raw.push([px, py]);
  };
  for (let i = 0; i + 1 < poly.length; i++) {
    const a = poly[i], b = poly[i + 1];
    const len = Math.hypot(b[0] - a[0], b[1] - a[1]);
    const steps = Math.max(1, Math.ceil(len * 4));
    for (let s = 0; s < steps; s++) {
      const t = s / steps;
      push(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t);
    }
  }
  if (poly.length) push(poly[poly.length - 1][0], poly[poly.length - 1][1]);
  // remove L-corners: middle pixel whose neighbours are diagonal to each other
  const out = [];
  for (let i = 0; i < raw.length; i++) {
    const p = raw[i], a = out[out.length - 1], b = raw[i + 1];
    if (a && b && Math.abs(a[0] - b[0]) === 1 && Math.abs(a[1] - b[1]) === 1) continue;
    out.push(p);
  }
  return out;
}
