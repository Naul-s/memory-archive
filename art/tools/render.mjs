// usage: node art/tools/render.mjs <charId> [tag]
// writes records/<charId>/<tag>/ : per-expression 1x PNGs, a 1x sheet, a 3x sheet, a 4x face crop sheet
import path from 'node:path';
import { pathToFileURL, fileURLToPath } from 'node:url';
import { writePNG } from '../core/png.mjs';
import { sheet, scale, crop, lint } from '../core/image.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const id = process.argv[2] ?? 'heroine01';
const tag = process.argv[3] ?? 'latest';
const mod = await import(pathToFileURL(path.join(root, 'art', 'chars', id, 'index.mjs')).href);
const out = path.join(root, 'records', id, tag);

const imgs = [];
for (const name of Object.keys(mod.EXPRESSIONS)) {
  const img = mod.build(name).render();
  writePNG(path.join(out, `${name}.png`), img);
  const l = lint(img);
  console.log(`${name.padEnd(10)} colors=${l.colors} orphans=${l.orphans}`);
  imgs.push(img);
}
writePNG(path.join(out, 'sheet_1x.png'), sheet(imgs, { bg: '#e9e4dc' }));
writePNG(path.join(out, 'sheet_3x.png'), scale(sheet(imgs, { bg: '#e9e4dc' }), 3));
const fc = mod.FACE_CROP ?? [50, 15, 100, 150];
writePNG(path.join(out, 'face_4x.png'), scale(sheet(imgs.map(i => crop(i, ...fc)), { bg: '#e9e4dc', gap: 4 }), 4));
console.log('->', out);
