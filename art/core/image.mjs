// Image helpers: nearest-neighbour scale, flatten on background, contact sheets, lint.
import { hex } from './scene.mjs';

export function blank(w, h, color = null) {
  const data = new Uint8ClampedArray(w * h * 4);
  if (color) { const c = hex(color); for (let i = 0; i < w * h; i++) data.set(c, i * 4); }
  return { w, h, data };
}

export function scale(img, k) {
  const out = blank(img.w * k, img.h * k);
  for (let y = 0; y < out.h; y++) for (let x = 0; x < out.w; x++) {
    const s = ((y / k | 0) * img.w + (x / k | 0)) * 4, d = (y * out.w + x) * 4;
    out.data[d] = img.data[s]; out.data[d + 1] = img.data[s + 1]; out.data[d + 2] = img.data[s + 2]; out.data[d + 3] = img.data[s + 3];
  }
  return out;
}

export function blit(dst, src, ox, oy) {
  for (let y = 0; y < src.h; y++) for (let x = 0; x < src.w; x++) {
    const dx = x + ox, dy = y + oy;
    if (dx < 0 || dy < 0 || dx >= dst.w || dy >= dst.h) continue;
    const s = (y * src.w + x) * 4;
    if (src.data[s + 3] === 0) continue;
    dst.data.set(src.data.subarray(s, s + 4), (dy * dst.w + dx) * 4);
  }
  return dst;
}

export function sheet(imgs, { cols = imgs.length, gap = 8, bg = '#2a2633' } = {}) {
  const cw = Math.max(...imgs.map(i => i.w)), ch = Math.max(...imgs.map(i => i.h));
  const rows = Math.ceil(imgs.length / cols);
  const out = blank(cols * cw + (cols + 1) * gap, rows * ch + (rows + 1) * gap, bg);
  imgs.forEach((im, n) => blit(out, im, gap + (n % cols) * (cw + gap), gap + Math.floor(n / cols) * (ch + gap)));
  return out;
}

export function crop(img, x0, y0, w, h) {
  const out = blank(w, h);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const s = ((y + y0) * img.w + (x + x0)) * 4;
    out.data.set(img.data.subarray(s, s + 4), (y * w + x) * 4);
  }
  return out;
}

// lint: unique colours, isolated pixels (no 4-neighbour of same colour)
export function lint(img) {
  const { w, h, data } = img;
  const key = i => (data[i * 4 + 3] === 0 ? -1 : (data[i * 4] << 16) | (data[i * 4 + 1] << 8) | data[i * 4 + 2]);
  const colors = new Set();
  let orphans = 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const k = key(y * w + x);
    if (k < 0) continue;
    colors.add(k);
    let same = false;
    for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1], [1, 1], [-1, -1], [1, -1], [-1, 1]]) {
      const nx = x + dx, ny = y + dy;
      if (nx >= 0 && ny >= 0 && nx < w && ny < h && key(ny * w + nx) === k) { same = true; break; }
    }
    if (!same) orphans++;
  }
  return { colors: colors.size, orphans };
}
