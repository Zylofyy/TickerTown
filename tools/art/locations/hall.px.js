// The Grand Hall: a plum-and-gold ballroom. A stage under a red proscenium (Nina plays here),
// crystal chandeliers, banquet tables dressed in white, a parquet dance floor and, after dark,
// spotlights sweeping the stage. Event banners (the mixer, the gala) are drawn live above the stage.
include("../lib.px.js")

cam(240, 118, 480)
var RM = Room({ x0: -3.6, x1: 3.6, zb: 11, yc: -3.0 })
var BANNER = [150, 26, 180, 20]
var STAGE = { X0: -2.5, X1: 2.5, z0: 9.5, top: 0.6 }

// ---------------------------------------------------------------- props

/** Banquet table: white cloth to the floor, gold candelabra, flowers, gold chairs behind. */
function banquet(X, Z, r) {
  return (c) => {
    // chairs on the far side
    for (const dx of [-0.42, 0, 0.42]) {
      const a = P(X + dx - 0.12, 0.32, Z + r + 0.1), b = P(X + dx + 0.12, 0.66, Z + r + 0.1)
      c.rect(a[0], a[1], b[0] - a[0], b[1] - a[1], "C"); c.rect(a[0] + 1, a[1] + 1, b[0] - a[0] - 2, 3, "a")
      for (let x = a[0] + 2; x < b[0] - 1; x += 3) c.vline(x, a[1] + 4, b[1] - a[1] - 4, "a")
    }
    // the cloth: a hem that flares a little at the floor, the drape, then the top, all projected
    const top = P(X, 0.5, Z), rx = Math.round(CAM.f * r / Z), fl = r * 1.05
    c.poly(discPts(X, 0.98, Z, fl), "v")
    const L = P(X - r, 0.5, Z), Rr = P(X + r, 0.5, Z), L2 = P(X - fl, 0.98, Z), R2 = P(X + fl, 0.98, Z)
    c.poly(pts(L, Rr, R2, L2), "w")
    const sh = P(X + r * 0.35, 0.5, Z), sh2 = P(X + fl * 0.35, 0.98, Z - fl * 0.94)
    c.poly(pts(sh, Rr, R2, P(X + fl * 0.6, 0.98, Z - fl * 0.8), sh2), "v")
    const hemY = PY(0.98, Z - fl)
    for (let k = -0.8; k <= 0.81; k += 0.2) {
      const a = P(X + k * r, 0.52, Z - r * Math.sqrt(1 - k * k)), b = P(X + k * fl, 0.98, Z - fl * Math.sqrt(1 - k * k))
      c.line(a[0], a[1] + 1, b[0], b[1] - 1, k > 0.3 ? "y" : "v")
    }
    c.poly(discPts(X, 0.52, Z, r), "v")
    c.poly(discPts(X, 0.5, Z, r), "w")
    const ry = Math.max(1, PY(0.5, Z - r) - top[1])
    c.rect(top[0] - 2, top[1] - ry, 4, ry * 2, "R")                    // runner
    // place settings, flowers and a candelabra
    for (const k of [-0.6, -0.2, 0.2, 0.6]) { c.px(top[0] + Math.round(k * rx), top[1] + 1, "y"); c.px(top[0] + Math.round(k * rx) + 1, top[1] + 1, "a") }
    c.ellipse(top[0], top[1] - 2, 5, 2, "G"); c.circ(top[0] - 3, top[1] - 3, 1, "m"); c.circ(top[0] + 3, top[1] - 3, 1, "r"); c.circ(top[0], top[1] - 4, 1, "p")
    c.vline(top[0], top[1] - 12, 8, "a"); c.hline(top[0] - 5, top[1] - 8, 11, "a")
    for (const dx of [-5, 0, 5]) { c.rect(top[0] + dx, top[1] - (dx ? 11 : 15), 1, 3, "i") }
  }
}

sprite("hl_tables_back", { w: W, h: H }, (c) => { banquet(-2.55, 8.2, 0.36)(c); banquet(2.55, 8.2, 0.36)(c) })
sprite("hl_table_l", { w: W, h: H }, banquet(-2.2, 6.4, 0.34))
sprite("hl_table_r", { w: W, h: H }, banquet(2.2, 6.4, 0.34))

var PROPS = ["hl_tables_back", "hl_table_l", "hl_table_r"]

// ---------------------------------------------------------------- the hall

function curtains(c) {
  // proscenium: heavy red drapes with folds, a swagged valance with gold fringe
  const L = [RM.bl[0], 0, 44], Rr = [RM.br[0] - 44, 0, 44]
  for (const [x, y, w] of [L, Rr]) {
    c.rect(x, y, w, RM.bl[1] - 14, "R")
    for (let k = 3; k < w; k += 7) { c.vline(x + k, y, RM.bl[1] - 14, "r"); c.vline(x + k + 3, y, RM.bl[1] - 14, "#7a1c28") }
    c.rect(x + (x < 240 ? w - 6 : 0), 76, 6, 4, "a")                 // tie-backs
  }
  c.rect(RM.bl[0], 0, RM.back[2], 16, "R")
  for (let x = RM.bl[0]; x < RM.br[0]; x += 32) c.ellipse(x + 16, 15, 16, 6, "R")
  for (let x = RM.bl[0]; x < RM.br[0]; x += 32) { c.ellipse(x + 16, 15, 16, 6, "r", true); for (let k = 2; k < 30; k += 3) c.px(x + k, 20 + Math.round(Math.sin(k / 30 * Math.PI) * 1), "a") }
  c.rect(RM.bl[0], 0, RM.back[2], 3, "a")
}

function stage(c) {
  const { X0, X1, z0, top } = STAGE
  // backdrop: deep blue with painted stars
  c.rect(RM.bl[0] + 44, 20, RM.back[2] - 88, RM.bl[1] - 30, "n")
  const r = c.rng(5)
  for (let k = 0; k < 40; k++) c.px(RM.bl[0] + 50 + Math.floor(r() * (RM.back[2] - 100)), 26 + Math.floor(r() * 100), r() < 0.3 ? "a" : "s")
  c.circ(240, 74, 22, "B"); c.circ(240, 74, 20, "n"); c.text(240, 66, "GRAND", "a", { align: "c" }); c.text(240, 74, "HALL", "a", { align: "c" })
  // the platform
  box3(X0, X1, z0, RM.zb, top, 1, { top: "d", front: "D", side: "u" })(c)
  const a = P(X0, top, z0), b = P(X1, 1, z0)
  c.hline(a[0], a[1], b[0] - a[0], "a"); c.rect(a[0], a[1] + 1, b[0] - a[0], 2, "C")
  for (let x = a[0] + 6; x < b[0] - 6; x += 20) c.rect(x, a[1] + 6, 12, b[1] - a[1] - 9, "u")
  // footlights
  for (let x = a[0] + 10; x < b[0] - 6; x += 16) c.rect(x, a[1] - 2, 3, 2, "Y")
  // grand piano (left) and a music stand + microphone (right)
  const pz = 10.3, pl = P(-1.9, top, pz)
  c.rect(pl[0] - 2, pl[1] - 16, 34, 7, "k"); c.poly([pl[0] + 30, pl[1] - 16, pl[0] + 42, pl[1] - 12, pl[0] + 32, pl[1] - 9], "k")
  c.line(pl[0] + 2, pl[1] - 16, pl[0] + 22, pl[1] - 30, "k", 2); c.hline(pl[0] + 1, pl[1] - 17, 30, "s")
  c.rect(pl[0], pl[1] - 9, 18, 2, "w"); for (let x = pl[0] + 1; x < pl[0] + 18; x += 2) c.px(x, pl[1] - 9, "k")
  for (const dx of [2, 28]) c.rect(pl[0] + dx, pl[1] - 7, 2, 7, "k")
  c.rect(pl[0] + 6, pl[1] - 5, 10, 2, "k"); c.rect(pl[0] + 7, pl[1] - 3, 2, 3, "k")
  const ms = P(1.35, top, 10.2)
  c.vline(ms[0], ms[1] - 22, 22, "y"); c.poly([ms[0] - 6, ms[1] - 28, ms[0] + 6, ms[1] - 28, ms[0] + 5, ms[1] - 21, ms[0] - 5, ms[1] - 21], "k")
  c.rect(ms[0] - 4, ms[1] - 27, 8, 5, "w")
  const mic = P(0.1, top, 10.1); c.vline(mic[0], mic[1] - 26, 26, "y"); c.rect(mic[0] - 1, mic[1] - 29, 3, 4, "k"); c.ellipse(mic[0], mic[1], 4, 1, "k")
}

function chandelier(c, x, y, lit) {
  c.vline(x, 0, y - 10, "a")
  c.ellipse(x, y, 18, 4, "a"); c.ellipse(x, y - 1, 16, 3, "C")
  c.ellipse(x, y + 7, 11, 3, "a"); c.ellipse(x, y + 6, 9, 2, "C")
  c.vline(x, y - 10, 22, "a")
  for (let k = -3; k <= 3; k++) { c.vline(x + k * 5, y - 5, 4, "a"); c.rect(x + k * 5, y - 7, 1, 2, lit ? "Y" : "i") }
  for (let k = -4; k <= 4; k++) { c.vline(x + k * 4, y + 3, 2 + (k & 1) * 2, "v"); c.px(x + k * 4, y + 5 + (k & 1) * 2, "w") }
  for (let k = -2; k <= 2; k++) c.px(x + k * 4, y + 11 + Math.abs(k), "w")
}

for (const tod of TODS) {
  const lit = tod !== "morning" // open 10am - 11pm
  scene("hall_" + tod, { w: W, h: H },
    (c) => { c.poly(RM.left, "P"); c.poly(RM.right, "P") },
    rect(RM.back[0], 0, RM.back[2], RM.bl[1], "P"),
    (c) => {
      // gold pilasters and wainscot on the side walls
      for (const side of ["L", "R"]) {
        for (let z = 10.6; z > 2.6; z -= 1.4) { const a = P(side === "L" ? RM.x0 : RM.x1, -3, z), b = P(side === "L" ? RM.x0 : RM.x1, 1, z); c.line(a[0], a[1], b[0], b[1], "a", 2) }
        c.poly(pts(P(side === "L" ? RM.x0 : RM.x1, 0.45, 11), P(side === "L" ? RM.x0 : RM.x1, 0.45, 2.4), P(side === "L" ? RM.x0 : RM.x1, 1, 2.4), P(side === "L" ? RM.x0 : RM.x1, 1, 11)), "u")
      }
    },
    sideWindow(RM, "L", 8.8, 6.6, -2.4, -0.6, "a"),
    sideWindow(RM, "R", 8.8, 6.6, -2.4, -0.6, "a"),
    (c) => curtains(c),
    (c) => stage(c),
    // parquet with a polished dance floor in the middle
    (c) => c.poly(RM.floor, "d"),
    floorTiles(RM, 16, 0.55, "d", "C"),
    (c) => {
      const q = pts(P(-1.5, 1, 9.4), P(1.5, 1, 9.4), P(1.5, 1, 5.2), P(-1.5, 1, 5.2))
      c.poly(q, "t")
      blendPoly(c, q, "#ffe0b0", 0.25)
      for (let k = 0; k <= 6; k++) { const X = -1.5 + k * 0.5, a = P(X, 1, 9.4), b = P(X, 1, 5.2); c.line(a[0], a[1], b[0], b[1], "d") }
      for (let z = 9.4; z > 5.2; z -= 0.6) { const a = P(-1.5, 1, z), b = P(1.5, 1, z); c.line(a[0], a[1], b[0], b[1], "d") }
      const e = pts(P(-1.5, 1, 9.4), P(1.5, 1, 9.4), P(1.5, 1, 5.2), P(-1.5, 1, 5.2)); c.poly([e[0], e[1], e[2], e[3], e[2], e[3] + 1, e[0], e[1] + 1], "a")
    },
    (c) => { chandelier(c, 128, 30, lit); chandelier(c, 240, 36, lit); chandelier(c, 352, 30, lit) },
    ...PROPS.map((n) => stamp(n, 0, 0)),
    ...items(
      lit ? [128, 240, 352].map((x, i) => lamp(x, i === 1 ? 40 : 34, { r: 170, color: "#ffe0a0", power: 0.85 })) : null,
      lit ? lamp(240, 140, { r: 120, color: "#ffd890", power: 0.6 }) : null,
      !lit ? lamp(240, 60, { r: 300, color: "#ffe8d0", power: 0.6 }) : null),
    indoor(tod, { emit: lit ? "Y" : "", amb: { night: 0.32, evening: 0.42, day: 0.62, morning: 0.66 } }),
    glow("Y", { r: 6, strength: 0.45 }))
}

// ---------------------------------------------------------------- layout

var stageY = PY(STAGE.top, 10.2)
globalThis.LAYOUT = {
  rooms: [{
    id: "hall",
    props: PROPS.map((n) => ({ name: n })),
    backdrop: [{ layer: "sky" }, { layer: "clouds", y: 0 }, { layer: "city", y: 40 }],
    anims: [
      { name: "sparkle", x: 113, y: 32 }, { name: "sparkle", x: 225, y: 38, phase: 0.5 }, { name: "sparkle", x: 337, y: 32, phase: 1.1 },
      ...[[-2.55, 8.2], [2.55, 8.2], [-2.2, 6.4], [2.2, 6.4]].map(([X, Z], i) => {
        const p = P(X, 0.5, Z)
        return { name: "candle", x: p[0] - 1, y: p[1] - 19, z: "sort", base: PY(1, Z - 0.16) + 1, phase: i * 0.3, tods: ["evening", "night", "day"] }
      }),
    ],
    lights: [
      { x: 128, y: 46, rx: 44, ry: 26, color: "#ffe0a0", a: 0.12, flicker: 0.08, rate: 0.5, tods: ["evening", "night", "day"] },
      { x: 240, y: 52, rx: 48, ry: 28, color: "#ffe0a0", a: 0.12, flicker: 0.08, rate: 0.6, tods: ["evening", "night", "day"] },
      { x: 352, y: 46, rx: 44, ry: 26, color: "#ffe0a0", a: 0.12, flicker: 0.08, rate: 0.7, tods: ["evening", "night", "day"] },
      { x: 240, y: 144, rx: 130, ry: 10, color: "#ffe070", a: 0.08, flicker: 0.1, rate: 0.4, tods: ["evening", "night"] },
    ],
    beams: [
      { pts: [96, 0, 104, 0, 262, 150, 214, 150], color: "#fff0c0", top: 0.05, bottom: 0.13, sweep: 36, rate: 0.55, tods: ["evening", "night"] },
      { pts: [376, 0, 384, 0, 266, 150, 218, 150], color: "#c0e0ff", top: 0.05, bottom: 0.12, sweep: 40, rate: 0.43, tods: ["evening", "night"] },
    ],
    spots: [
      { x: 286, y: stageY, who: ["nina"], face: -1 },
      [200, 178], [282, 180, -1], [150, 198], [334, 196, -1], [240, 210], [104, 214], [382, 214, -1],
    ],
    anchors: { banner: BANNER },
  }],
}
