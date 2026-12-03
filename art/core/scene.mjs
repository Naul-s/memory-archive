// Scene = ordered objects (z = creation order). Each object owns a mask, a
// per-pixel shade level (index into its 4-step ramp: 0 deep, 1 shadow,
// 2 base, 3 light) and optional strokes clipped to where it is visible.
// Outlines are derived from region boundaries: the FRONT object draws the
// line, so every boundary is exactly one pixel.
import { fillPoly, strokePixels } from './geom.mjs';

export const hex = s => {
  const v = parseInt(s.slice(1), 16);
  return [(v >> 16) & 255, (v >> 8) & 255, v & 255, 255];
};

class Obj {
  constructor(scene, name, o) {
    Object.assign(this, { scene, name, ramp: o.ramp, line: o.line ?? null, inner: o.inner ?? o.line ?? null,
      group: o.group ?? null, groupLineMinY: o.groupLineMinY ?? Infinity, lineVs: o.lineVs ?? null });
    const n = scene.w * scene.h;
    this.mask = new Uint8Array(n);
    this.lv = new Uint8Array(n).fill(2);
    this.strokes = [];
  }
  has(x, y) {
    const { w, h } = this.scene;
    return x >= 0 && y >= 0 && x < w && y < h && this.mask[y * w + x] === 1;
  }
  fill(poly) { const w = this.scene.w; fillPoly(poly, w, this.scene.h, (x, y) => { this.mask[y * w + x] = 1; }); return this; }
  cut(poly) { const w = this.scene.w; fillPoly(poly, w, this.scene.h, (x, y) => { this.mask[y * w + x] = 0; }); return this; }
  clipTo(other) { for (let i = 0; i < this.mask.length; i++) if (!other.mask[i]) this.mask[i] = 0; return this; }
  // set shade level inside polygon
  shade(poly, level) { const w = this.scene.w; fillPoly(poly, w, this.scene.h, (x, y) => { this.lv[y * w + x] = level; }); return this; }
  shadeIf(fn) {
    const { w, h } = this.scene;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const i = y * w + x;
      if (!this.mask[i]) continue;
      const r = fn(x, y, this.lv[i]);
      if (r !== undefined && r !== null) this.lv[i] = r;
    }
    return this;
  }
  // band along the edge facing (dx,dy): pixels whose shifted neighbour is outside
  rim(dx, dy, level, onlyFrom = null) {
    return this.shadeIf((x, y, cur) => (onlyFrom !== null && cur !== onlyFrom) ? undefined
      : (!this.has(x + dx, y + dy) ? level : undefined));
  }
  stroke(poly, color) { this.strokes.push({ px: strokePixels(poly), c: hex(color) }); return this; }
  // flat colour area clipped to where this object is visible (blush, reflections)
  paint(poly, color) {
    const px = [];
    fillPoly(poly, this.scene.w, this.scene.h, (x, y) => px.push([x, y]));
    this.strokes.push({ px, c: hex(color) });
    return this;
  }
  // no outline is drawn on these pixels (line breaks, e.g. clump roots)
  breakLines(poly) {
    const w = this.scene.w;
    this.noLine ??= new Uint8Array(this.mask.length);
    fillPoly(poly, w, this.scene.h, (x, y) => { this.noLine[y * w + x] = 1; });
    return this;
  }
  dot(x, y, color) { this.strokes.push({ px: [[Math.floor(x), Math.floor(y)]], c: hex(color) }); return this; }
}

export class Scene {
  constructor(w, h) { this.w = w; this.h = h; this.objs = []; this.top = []; }
  obj(name, o) { const ob = new Obj(this, name, o); this.objs.push(ob); return ob; }
  get(name) { return this.objs.find(o => o.name === name); }

  // shadow cast by `casters` (masks) onto `target`, offset by (dx,dy)
  cast(target, casters, dx, dy, level, minLevelOnly = true) {
    const { w, h } = this;
    target.shadeIf((x, y, cur) => {
      for (const c of casters) if (c.has(x - dx, y - dy)) return minLevelOnly ? Math.min(cur, level) : level;
      return undefined;
    });
  }
  // strokes drawn on top of everything (brows over hair, manga marks)
  stroke(poly, color) { this.top.push({ px: strokePixels(poly), c: hex(color) }); return this; }
  fillTop(poly, color) {
    const px = [];
    fillPoly(poly, this.w, this.h, (x, y) => px.push([x, y]));
    this.top.push({ px, c: hex(color) });
    return this;
  }
  dot(x, y, color) { this.top.push({ px: [[Math.floor(x), Math.floor(y)]], c: hex(color) }); return this; }

  idMap() {
    const id = new Int16Array(this.w * this.h).fill(-1);
    this.objs.forEach((o, k) => { for (let i = 0; i < id.length; i++) if (o.mask[i]) id[i] = k; });
    return id;
  }

  // remove lone shade pixels (speckle) inside each object
  despeckle() {
    const { w, h } = this;
    for (const o of this.objs) {
      for (let pass = 0; pass < 2; pass++) {
        const lv = o.lv.slice();
        for (let y = 1; y < h - 1; y++) for (let x = 1; x < w - 1; x++) {
          const i = y * w + x;
          if (!o.mask[i]) continue;
          const nb = [i - 1, i + 1, i - w, i + w].filter(j => o.mask[j]).map(j => lv[j]);
          if (nb.length >= 3 && nb.every(v => v === nb[0]) && nb[0] !== lv[i]) o.lv[i] = nb[0];
        }
      }
    }
  }

  render() {
    const { w, h } = this;
    this.despeckle();
    const id = this.idMap();
    const data = new Uint8ClampedArray(w * h * 4);
    const put = (i, c) => { data[i * 4] = c[0]; data[i * 4 + 1] = c[1]; data[i * 4 + 2] = c[2]; data[i * 4 + 3] = c[3]; };
    const ramps = this.objs.map(o => o.ramp.map(hex));
    for (let i = 0; i < id.length; i++) if (id[i] >= 0) put(i, ramps[id[i]][this.objs[id[i]].lv[i]]);
    // object-clipped strokes (only where that object is the visible one)
    this.objs.forEach((o, k) => {
      for (const s of o.strokes) for (const [x, y] of s.px) {
        if (x < 0 || y < 0 || x >= w || y >= h) continue;
        const i = y * w + x;
        if (id[i] === k) put(i, s.c);
      }
    });
    // outlines
    const lines = [];
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const i = y * w + x, k = id[i];
      if (k < 0) continue;
      const o = this.objs[k];
      if (!o.line) continue;
      if (o.noLine && o.noLine[i]) continue;
      let col = null;
      for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
        const nx = x + dx, ny = y + dy;
        const nk = (nx < 0 || ny < 0 || nx >= w || ny >= h) ? -1 : id[ny * w + nx];
        if (nk === -1) { col = o.line; break; }
        if (nk >= k) continue;
        const nobj = this.objs[nk];
        if (o.lineVs && !o.lineVs.includes(nobj.group ?? nobj.name)) continue;
        if (o.group && nobj.group === o.group && y < o.groupLineMinY) continue;
        col = col ?? o.inner;
      }
      if (col) lines.push([i, hex(col)]);
    }
    for (const [i, c] of lines) put(i, c);
    for (const s of this.top) for (const [x, y] of s.px) {
      if (x < 0 || y < 0 || x >= w || y >= h) continue;
      put(y * w + x, s.c);
    }
    return { w, h, data };
  }
}
