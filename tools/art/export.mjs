// Ticker Town art export: renders the pxl location files into game assets.
//
//   node tools/art/export.mjs [--only cafe,park] [--preview]
//
// Every art file in tools/art/locations/ sets `globalThis.LAYOUT` (see lib.px.js for the shape).
// For each room it renders one lit scene per time of day, cuts out the props that characters can
// stand behind (so the engine can depth-sort them), exports animation strips and the shared sky /
// backdrop layers, and writes everything plus a JSON manifest to Assets/TickerTown/Resources/TTArt.
// Files are PNG bytes with a .bytes extension so Unity treats them as TextAssets.
import { readFileSync, writeFileSync, mkdirSync, readdirSync, rmSync, existsSync } from "node:fs";
import { dirname, resolve, isAbsolute, join } from "node:path";
import { fileURLToPath } from "node:url";
import * as vm from "node:vm";
import { deflateSync, crc32 } from "node:zlib";
import { Project } from "../pxl/src/core/project.ts";

const HERE = dirname(fileURLToPath(import.meta.url));
const ROOT = resolve(HERE, "../..");
const OUT = join(ROOT, "Assets/TickerTown/Resources/TTArt");
const PREVIEW = join(HERE, "out");
const TODS = ["night", "morning", "day", "evening"];

const args = process.argv.slice(2);
const only = args.includes("--only") ? args[args.indexOf("--only") + 1].split(",") : null;
const wantPreview = args.includes("--preview");

// ------------------------------------------------------------------ loading

/** Like pxl's loadProject, but keeps the sandbox so we can read LAYOUT. */
function load(file) {
  const p = new Project();
  const ctx = vm.createContext({ ...p.env(), console });
  const stack = [];
  const run = (path) => {
    const abs = resolve(path);
    p.addFile(abs);
    stack.push(abs);
    try { vm.runInContext(readFileSync(abs, "utf8"), ctx, { filename: abs }); }
    finally { stack.pop(); }
  };
  p.includeHook = (path) => run(isAbsolute(path) ? path : resolve(dirname(stack[stack.length - 1]), path));
  run(file);
  return { p, ctx };
}

// ------------------------------------------------------------------ PNG (adaptive filters)

function encodePng(w, h, data /* Uint32Array 0xRRGGBBAA */) {
  const colors = new Map();
  for (let i = 0; i < data.length && colors.size <= 256; i++) if (!colors.has(data[i])) colors.set(data[i], colors.size);
  const indexed = colors.size <= 256;
  const bpp = indexed ? 1 : 4;
  const stride = w * bpp;
  const rows = [];
  let prev = Buffer.alloc(stride);
  for (let y = 0; y < h; y++) {
    const cur = Buffer.alloc(stride);
    for (let x = 0; x < w; x++) {
      const c = data[y * w + x];
      if (indexed) cur[x] = colors.get(c);
      else { const o = x * 4; cur[o] = c >>> 24; cur[o + 1] = (c >>> 16) & 255; cur[o + 2] = (c >>> 8) & 255; cur[o + 3] = c & 255; }
    }
    // pick the filter with the smallest sum of absolute values (standard heuristic)
    let best = null, bestScore = Infinity;
    for (let f = 0; f < (indexed ? 1 : 5); f++) {
      const out = Buffer.alloc(stride + 1);
      out[0] = f;
      let score = 0;
      for (let i = 0; i < stride; i++) {
        const a = i >= bpp ? cur[i - bpp] : 0, b = prev[i], c2 = i >= bpp ? prev[i - bpp] : 0;
        let v;
        if (f === 0) v = cur[i];
        else if (f === 1) v = cur[i] - a;
        else if (f === 2) v = cur[i] - b;
        else if (f === 3) v = cur[i] - ((a + b) >> 1);
        else { const p0 = a + b - c2, pa = Math.abs(p0 - a), pb = Math.abs(p0 - b), pc = Math.abs(p0 - c2); v = cur[i] - (pa <= pb && pa <= pc ? a : pb <= pc ? b : c2); }
        v &= 255;
        out[i + 1] = v;
        score += v < 128 ? v : 256 - v;
      }
      if (score < bestScore) { bestScore = score; best = out; }
    }
    rows.push(best);
    prev = cur;
  }
  const chunk = (type, body) => {
    const head = Buffer.alloc(8); head.writeUInt32BE(body.length, 0); head.write(type, 4, "ascii");
    const crc = Buffer.alloc(4); crc.writeUInt32BE(crc32(Buffer.concat([head.subarray(4), body])) >>> 0, 0);
    return Buffer.concat([head, body, crc]);
  };
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = indexed ? 3 : 6;
  const parts = [Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk("IHDR", ihdr)];
  if (indexed) {
    const keys = [...colors.keys()];
    const plte = Buffer.alloc(keys.length * 3), trns = Buffer.alloc(keys.length);
    let last = -1;
    keys.forEach((c, i) => { plte[i * 3] = c >>> 24; plte[i * 3 + 1] = (c >>> 16) & 255; plte[i * 3 + 2] = (c >>> 8) & 255; trns[i] = c & 255; if (trns[i] !== 255) last = i; });
    parts.push(chunk("PLTE", plte));
    if (last >= 0) parts.push(chunk("tRNS", trns.subarray(0, last + 1)));
  }
  parts.push(chunk("IDAT", deflateSync(Buffer.concat(rows), { level: 9 })), chunk("IEND", Buffer.alloc(0)));
  return Buffer.concat(parts);
}

let bytesWritten = 0, filesWritten = 0;
function write(name, w, h, data) {
  const png = encodePng(w, h, data);
  writeFileSync(join(OUT, name + ".bytes"), png);
  bytesWritten += png.length; filesWritten++;
  return png;
}

// ------------------------------------------------------------------ image helpers

function crop(img, x, y, w, h) {
  const out = new Uint32Array(w * h);
  for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) {
    const sx = x + i, sy = y + j;
    if (sx >= 0 && sy >= 0 && sx < img.w && sy < img.h) out[j * w + i] = img.data[sy * img.w + sx];
  }
  return out;
}

/** Opaque bounds of an image: { x, y, w, h } (null if empty). */
function bounds(img) {
  let x0 = img.w, y0 = img.h, x1 = -1, y1 = -1;
  for (let y = 0; y < img.h; y++) for (let x = 0; x < img.w; x++)
    if ((img.data[y * img.w + x] & 255) !== 0) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return x1 < 0 ? null : { x: x0, y: y0, w: x1 - x0 + 1, h: y1 - y0 + 1 };
}

/** The lit pixels of `room` where the prop (a full-room-size mask) is opaque, cropped to bounds b. */
function cutout(room, mask, b) {
  const out = new Uint32Array(b.w * b.h);
  for (let j = 0; j < b.h; j++) for (let i = 0; i < b.w; i++) {
    const sx = b.x + i, sy = b.y + j;
    if ((mask.data[sy * mask.w + sx] & 255) === 0) continue;
    out[j * b.w + i] = room.data[sy * room.w + sx];
  }
  return out;
}

function strip(frames) {
  const w = frames[0].img.w, h = frames[0].img.h;
  const data = new Uint32Array(w * frames.length * h);
  frames.forEach((f, k) => { for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) data[y * w * frames.length + k * w + x] = f.img.data[y * w + x]; });
  return { w: w * frames.length, h, fw: w, data };
}

/**
 * Polygon edges can leave single-pixel cracks (a tile poly and its seam line rasterise a hair
 * apart). In a room those would let stale framebuffer pixels through, so fill any transparent
 * pixel boxed in by opaque ones (left and right, or above and below) from its neighbour. Windows
 * are big transparent areas and are left alone.
 */
function repairCracks(img) {
  const { w, h, data } = img;
  const opaque = (x, y) => x >= 0 && y >= 0 && x < w && y < h && (data[y * w + x] & 255) === 255;
  let n = 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = y * w + x;
    if ((data[i] & 255) === 255) continue;
    if (opaque(x - 1, y) && opaque(x + 1, y)) { data[i] = data[i - 1]; n++; }
    else if (opaque(x, y - 1) && opaque(x, y + 1)) { data[i] = data[i - w]; n++; }
  }
  return n;
}

/** Warn about see-through pixels that aren't on a window (they'd show the sky through a wall). */
function checkGlass(name, img, glass) {
  let n = 0, x0 = img.w, y0 = img.h, x1 = -1, y1 = -1;
  for (let y = 0; y < img.h; y++) for (let x = 0; x < img.w; x++) {
    if ((img.data[y * img.w + x] & 255) === 255) continue;
    if (glass.some((g) => x >= g[0] - 1 && y >= g[1] - 1 && x <= g[2] + 1 && y <= g[3] + 1)) continue;
    n++; x0 = Math.min(x0, x); y0 = Math.min(y0, y); x1 = Math.max(x1, x); y1 = Math.max(y1, y);
  }
  if (n) console.warn(`  WARNING ${name}: ${n} see-through pixels off the glass in [${x0},${y0} .. ${x1},${y1}]`);
}

// ------------------------------------------------------------------ export

const manifest = { version: 1, tods: TODS, rooms: {}, anims: {}, layers: {} };
const prevPath = join(OUT, "manifest.bytes");
if (only && existsSync(prevPath)) Object.assign(manifest, JSON.parse(readFileSync(prevPath, "utf8")));
mkdirSync(OUT, { recursive: true });
if (wantPreview) mkdirSync(PREVIEW, { recursive: true });
if (!only) for (const f of readdirSync(OUT)) if (f.endsWith(".bytes")) rmSync(join(OUT, f));

const files = readdirSync(join(HERE, "locations")).filter((f) => f.endsWith(".px.js")).sort();
for (const f of files) {
  const id = f.replace(/\.px\.js$/, "");
  if (only && !only.includes(id)) continue;
  const t0 = Date.now();
  const { p, ctx } = load(join(HERE, "locations", f));
  const L = ctx.LAYOUT;
  if (!L) throw new Error(f + " does not set LAYOUT");

  // shared backdrop layers (sky, clouds, skylines...): drawn behind rooms with windows
  for (const layer of L.layers ?? []) {
    for (const tod of layer.tods ?? TODS) {
      const name = layer.name + "_" + tod;
      const img = p.image(name);
      write(name, img.w, img.h, img.data);
    }
    manifest.layers[layer.name] = { tods: layer.tods ?? TODS, speed: layer.speed ?? 0, y: layer.y ?? 0, wrap: !!layer.wrap };
  }

  for (const room of L.rooms ?? []) {
    const R = { tods: TODS, props: [], anims: room.anims ?? [], lights: room.lights ?? [], beams: room.beams ?? [], movers: room.movers ?? [],
      spots: room.spots ?? [], hotspots: room.hotspots ?? {}, anchors: room.anchors ?? {}, backdrop: room.backdrop ?? [], monitors: room.monitors ?? null };
    // optional extras the engine understands: depth sizing of people, floor gloss, outdoor light, the house cat's routes
    for (const k of ["persp", "gloss", "outdoor", "pet"]) if (room[k] !== undefined) R[k] = room[k];
    for (const tod of TODS) {
      const scene = p.image(room.id + "_" + tod);
      const fixed = repairCracks(scene);
      if (fixed > 0 && tod === "day") console.log(`  ${room.id}: filled ${fixed} crack pixels`);
      if (!room.outdoor) checkGlass(room.id + "_" + tod, scene, ctx.GLASS ?? []);
      if (tod === "day") {
        // where the room is see-through (windows): the engine only draws the sky there
        let x0 = scene.w, y0 = scene.h, x1 = -1, y1 = -1;
        for (let y = 0; y < scene.h; y++) for (let x = 0; x < scene.w; x++)
          if ((scene.data[y * scene.w + x] & 255) !== 255) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        R.hole = x1 < 0 ? [0, 0, 0, 0] : [x0, y0, x1 - x0 + 1, y1 - y0 + 1];
      }
      write(room.id + "_" + tod, scene.w, scene.h, scene.data);
      if (wantPreview) writeFileSync(join(PREVIEW, room.id + "_" + tod + ".png"), encodePng(scene.w, scene.h, scene.data));
      for (const pr of room.props ?? []) {
        const mask = p.image(pr.name), b = bounds(mask);
        if (b) write(room.id + "_" + tod + "_" + pr.name, b.w, b.h, cutout(scene, mask, b));
      }
    }
    for (const pr of room.props ?? []) {
      const b = bounds(p.image(pr.name));
      if (!b) continue;
      R.props.push({ name: pr.name, x: b.x, y: b.y, w: b.w, h: b.h, base: pr.base ?? b.y + b.h });
    }
    manifest.rooms[room.id] = R;
  }

  // animation strips (every anim referenced by a room, plus explicit extras)
  const animNames = new Set(L.animAssets ?? []);
  for (const room of L.rooms ?? []) for (const a of [...(room.anims ?? []), ...(room.movers ?? [])]) animNames.add(a.name);
  for (const name of animNames) {
    const frames = p.frames(name);
    if (!frames.length) {
      const img = p.image(name);
      write("a_" + name, img.w, img.h, img.data);
      manifest.anims[name] = { w: img.w, h: img.h, frames: 1, ms: [1000] };
      continue;
    }
    const s = strip(frames);
    write("a_" + name, s.w, s.h, s.data);
    manifest.anims[name] = { w: s.fw, h: s.h, frames: frames.length, ms: frames.map((fr) => fr.ms) };
  }
  console.log(`${id}: ${(L.rooms ?? []).map((r) => r.id).join(", ") || "(layers)"} in ${Date.now() - t0}ms`);
}

writeFileSync(prevPath, JSON.stringify(manifest));
console.log(`wrote ${filesWritten} images, ${(bytesWritten / 1024).toFixed(0)} KB -> ${OUT}`);
