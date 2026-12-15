// Home, in its three upgrades: the studio above the noodle shop, the brick loft and the penthouse.
// All three share the camera and the layout so the computer and the bed stay where the player
// expects them: the trading desk on the left (monitors are drawn live by the game, one set per rig
// level), the bed on the right, and a window onto the city.
include("../lib.px.js")
include("../cat.px.js")

cam(240, 92, 300)
var ZB = 4.6

var LEVELS = [
  { id: "home0", x0: -3.1, x1: 3.1, yc: -1.3 },
  { id: "home1", x0: -3.6, x1: 3.6, yc: -1.3 },
  { id: "home2", x0: -3.6, x1: 3.6, yc: -1.3 },
]

// ---------------------------------------------------------------- furniture shared by all levels

/** Planks running into the room, with staggered joints. */
function floorPlanks(R, n, cols, seam) {
  return (c) => {
    const r = c.rng(5)
    for (let i = 0; i < n; i++) {
      const Xa = R.x0 + (R.x1 - R.x0) * i / n, Xb = R.x0 + (R.x1 - R.x0) * (i + 1) / n
      let z = R.zb
      while (z > R.zf) {
        const z2 = Math.max(R.zf, z - (0.7 + r() * 1.1))
        c.poly(pts(P(Xa, 1, z), P(Xb, 1, z), P(Xb, 1, z2), P(Xa, 1, z2)), cols[Math.floor(r() * cols.length)])
        const j = P(Xa, 1, z2), k = P(Xb, 1, z2)
        c.line(j[0], j[1], k[0], k[1], seam)
        z = z2
      }
      const a = P(Xa, 1, R.zb), b = P(Xa, 1, R.zf)
      c.line(a[0], a[1], b[0], b[1], seam)
    }
  }
}

/** Big square tiles (penthouse marble). */
function floorSlabs(R, n, step, c1, c2, seam) {
  return (c) => {
    floorTiles(R, n, step, c1, c2)(c)
    for (let i = -2; i <= n + 2; i++) {
      const X = R.x0 + (R.x1 - R.x0) * i / n, a = P(X, 1, R.zb), b = P(X, 1, R.zf)
      c.line(a[0], a[1], b[0], b[1], seam)
    }
    for (let z = R.zb; z > R.zf; z -= step) c.hline(0, PY(1, z), W, seam)
  }
}

/** Rug on the floor: a perspective quad with a border and a simple pattern. */
function rug3(X0, X1, Z0, Z1, cols) {
  return (c) => {
    c.poly(pts(P(X0, 1, Z1), P(X1, 1, Z1), P(X1, 1, Z0), P(X0, 1, Z0)), cols[0])
    const b = 0.1
    c.poly(pts(P(X0 + b, 1, Z1 - b), P(X1 - b, 1, Z1 - b), P(X1 - b, 1, Z0 + b), P(X0 + b, 1, Z0 + b)), cols[1])
    const m = 0.2
    c.poly(pts(P(X0 + m, 1, Z1 - m), P(X1 - m, 1, Z1 - m), P(X1 - m, 1, Z0 + m), P(X0 + m, 1, Z0 + m)), cols[2])
    const cx = (X0 + X1) / 2, cz = (Z0 + Z1) / 2, rx = (X1 - X0) * 0.18, rz = (Z1 - Z0) * 0.18
    c.poly(pts(P(cx, 1, cz + rz), P(cx + rx, 1, cz), P(cx, 1, cz - rz), P(cx - rx, 1, cz)), cols[1])
  }
}

var DESK = { X0: -2.7, X1: -0.2, z0: 3.9, yt: 0.42 }

/** The trading desk: top, drawers on the right, open knee space, a lamp and a few things. */
function desk(o) {
  return (c) => {
    const { X0, X1, z0, yt } = DESK
    box3(X0, X1, z0, ZB, yt, 1, { top: o.top, front: o.front, side: o.side })(c)
    const tl = P(X0, yt, z0), br = P(X1, 1, z0)
    c.hline(tl[0], tl[1], br[0] - tl[0], o.edge)
    // knee space
    const k0 = P(X0 + 0.25, yt + 0.08, z0), k1 = P(X1 - 0.95, 1, z0)
    c.rect(k0[0], k0[1], k1[0] - k0[0], k1[1] - k0[1], o.dark)
    c.rect(k0[0], k0[1], k1[0] - k0[0], 2, o.side)
    // drawers
    const d0 = P(X1 - 0.85, yt + 0.06, z0), d1 = P(X1 - 0.08, 1, z0)
    const dh = Math.floor((d1[1] - d0[1] - 4) / 3)
    for (let i = 0; i < 3; i++) {
      const y = d0[1] + 2 + i * dh
      c.box(d0[0], y, d1[0] - d0[0], dh - 2, o.dark)
      c.rect(Math.round((d0[0] + d1[0]) / 2) - 3, y + Math.floor(dh / 2) - 2, 6, 2, o.knob)
    }
    // keyboard, mouse, mug, papers
    const kb = P(-1.55, yt, z0 + 0.12)
    c.rect(kb[0] - 16, kb[1] - 2, 32, 3, "s"); c.hline(kb[0] - 16, kb[1] - 2, 32, "y")
    for (let x = kb[0] - 14; x < kb[0] + 14; x += 3) c.px(x, kb[1] - 1, "e")
    c.rect(kb[0] + 21, kb[1] - 1, 4, 2, "y"); c.px(kb[0] + 22, kb[1] - 1, "v")
    const mug = P(-0.55, yt, z0 + 0.15)
    c.rect(mug[0] - 3, mug[1] - 7, 6, 7, o.mug); c.vline(mug[0] + 3, mug[1] - 6, 3, o.mug); c.hline(mug[0] - 3, mug[1] - 7, 6, "w")
    const pp = P(-2.35, yt, z0 + 0.2)
    c.poly([pp[0] - 6, pp[1] - 2, pp[0] + 10, pp[1] - 3, pp[0] + 12, pp[1], pp[0] - 4, pp[1] + 1], "w")
    c.hline(pp[0] - 2, pp[1] - 1, 9, "v")
    // desk lamp on the left end
    const lb = P(-2.5, yt, z0 + 0.3)
    c.rect(lb[0] - 4, lb[1] - 2, 9, 2, "k")
    c.line(lb[0], lb[1] - 2, lb[0] + 4, lb[1] - 16, "k"); c.line(lb[0] + 4, lb[1] - 16, lb[0] + 12, lb[1] - 20, "k")
    c.poly([lb[0] + 8, lb[1] - 24, lb[0] + 16, lb[1] - 20, lb[0] + 14, lb[1] - 15, lb[0] + 6, lb[1] - 19], o.lamp)
  }
}

var BED = { X0: 1.2, X1: 3.1, z0: 3.0 }

/** Bed with its headboard against the back wall. o = { frame, sheet, blanket, stripe, pillow } */
function bed(o) {
  return (c) => {
    const { X0, X1, z0 } = BED
    const fd = o.frameDark || o.frame
    // headboard
    const h0 = P(X0, o.headTop || 0.12, ZB), h1 = P(X1, 0.62, ZB)
    c.rect(h0[0], h0[1], h1[0] - h0[0], h1[1] - h0[1], o.frame)
    c.rect(h0[0] + 3, h0[1] + 3, h1[0] - h0[0] - 6, h1[1] - h0[1] - 6, o.frameHi || o.frame)
    c.hline(h0[0], h0[1], h1[0] - h0[0], o.frameHi || o.frame)
    // frame, legs and mattress
    box3(X0, X1, z0, ZB, 0.8, 0.95, { top: o.frame, front: o.frame, side: fd })(c)
    for (const [X, Z] of [[X0 + 0.05, z0 + 0.05], [X1 - 0.1, z0 + 0.05], [X0 + 0.05, ZB - 0.1]]) {
      const l = P(X, 0.95, Z), f = P(X, 1, Z); c.rect(l[0], l[1], 3, f[1] - l[1] + 1, fd)
    }
    const fr0 = P(X0, 0.8, z0), fr1 = P(X1, 0.8, z0)
    c.hline(fr0[0], fr0[1], fr1[0] - fr0[0], o.frameHi || o.frame)
    box3(X0 + 0.03, X1 - 0.03, z0 + 0.03, ZB, 0.62, 0.8, { top: o.sheet, front: o.sheet, side: o.sheetDark })(c)
    const m0 = P(X0 + 0.03, 0.76, z0 + 0.03), m1 = P(X1 - 0.03, 0.76, z0 + 0.03)
    c.hline(m0[0], m0[1], m1[0] - m0[0], o.sheetDark)
    // pillows: two plump shapes against the headboard
    for (const [Xa, Xb] of [[X0 + 0.12, X0 + 0.9], [X0 + 0.98, X1 - 0.12]]) {
      const a = P(Xa, 0.6, ZB - 0.28), b = P(Xb, 0.6, ZB - 0.28)
      const cx = Math.round((a[0] + b[0]) / 2), rx = Math.round((b[0] - a[0]) / 2)
      c.ellipse(cx, a[1] + 1, rx, 4, o.sheetDark)
      c.ellipse(cx, a[1] - 1, rx, 4, o.pillow)
      c.hline(cx - rx + 4, a[1] - 4, rx * 2 - 8, "w")
    }
    // blanket over the front two thirds, with a folded-back sheet edge
    const bz = ZB - 0.6, yb = 0.6, dz = z0 - 0.03
    const top = pts(P(X0 - 0.03, yb, bz), P(X1 + 0.03, yb, bz), P(X1 + 0.03, yb, dz), P(X0 - 0.03, yb, dz))
    c.poly(top, o.blanket)
    // quilt lines in perspective
    for (let k = 1; k < 4; k++) {
      const z = bz - (bz - dz) * k / 4, a = P(X0, yb, z), b = P(X1, yb, z)
      c.line(a[0], a[1], b[0], b[1], o.stripe)
    }
    for (let k = 1; k < 5; k++) {
      const X = X0 + (X1 - X0) * k / 5, a = P(X, yb, bz), b = P(X, yb, dz)
      c.line(a[0], a[1], b[0], b[1], o.stripe)
    }
    const e0 = P(X0 - 0.03, yb, bz), e1 = P(X1 + 0.03, yb, bz)
    c.rect(e0[0], e0[1] - 2, e1[0] - e0[0], 3, o.sheet); c.hline(e0[0], e0[1] - 2, e1[0] - e0[0], "w")
    // drape over the front and the near side
    const f0 = P(X0 - 0.03, yb, dz), f1 = P(X1 + 0.03, 0.72, dz)
    c.rect(f0[0], f0[1], f1[0] - f0[0], f1[1] - f0[1], o.blanketDark)
    c.hline(f0[0], f0[1], f1[0] - f0[0], o.blanketHi)
    for (let x = f0[0] + 2; x < Math.min(W, f1[0]); x += 7) c.px(x, f1[1] - 1, o.blanket)
    c.poly(pts(P(X0 - 0.03, yb, bz), P(X0 - 0.03, yb, dz), P(X0 - 0.03, 0.72, dz), P(X0 - 0.03, 0.7, bz)), o.blanketDark)
    const s0 = P(X0 - 0.03, yb, bz), s1 = P(X0 - 0.03, yb, dz)
    c.line(s0[0], s0[1], s1[0], s1[1], o.blanketHi)
  }
}

/** Nightstand with a lamp. */
function nightstand(o, lit) {
  return (c) => {
    box3(0.62, 1.08, 4.05, 4.55, 0.55, 1, { top: o.top, front: o.front, side: o.side })(c)
    const a = P(0.62, 0.55, 4.05), b = P(1.08, 1, 4.05)
    c.hline(a[0] + 2, a[1] + Math.round((b[1] - a[1]) / 2), b[0] - a[0] - 4, o.side)
    c.rect(Math.round((a[0] + b[0]) / 2) - 2, a[1] + 6, 4, 2, o.knob || "a")
    const m = Math.round((a[0] + b[0]) / 2) - 4
    c.rect(m - 1, a[1] - 3, 7, 3, "k"); c.vline(m + 2, a[1] - 9, 6, "k")
    c.poly([m - 4, a[1] - 9, m - 1, a[1] - 17, m + 6, a[1] - 17, m + 9, a[1] - 9], o.shade)
    c.hline(m - 3, a[1] - 9, 12, lit ? "Y" : o.shadeDark || o.shade)
    // a book and an alarm clock
    c.rect(m + 10, a[1] - 3, 9, 3, o.book || "r"); c.hline(m + 10, a[1] - 3, 9, "w")
  }
}

/** Office chair seen from behind (it faces the desk). */
function officeChair(col, dark, hi) {
  return (c) => {
    const X = -1.45, Z = 3.4
    const s = P(X, 0.64, Z), base = P(X, 1, Z), half = Math.round(300 * 0.24 / Z)
    // five-star base on casters
    c.line(base[0] - half, base[1] - 1, base[0] + half, base[1] - 1, "k", 2)
    c.line(base[0] - half + 7, base[1] - 4, base[0] + half - 7, base[1] - 4, "k")
    for (const dx of [-half, half]) c.rect(base[0] + dx - 1, base[1], 3, 2, "s")
    c.rect(s[0] - 1, s[1] + 2, 3, base[1] - s[1] - 4, "y"); c.vline(s[0] - 1, s[1] + 2, base[1] - s[1] - 4, "v")
    // seat and arm rests
    c.ellipse(s[0], s[1] + 1, half + 1, 4, dark)
    c.ellipse(s[0], s[1], half, 3, col)
    for (const dx of [-half - 1, half - 1]) { c.rect(s[0] + dx, s[1] - 9, 3, 9, "k"); c.rect(s[0] + dx - 1, s[1] - 10, 5, 2, "s") }
    // rounded back rest on a spine
    const b0 = P(X - 0.22, 0.3, Z + 0.12), b1 = P(X + 0.22, 0.58, Z + 0.12)
    const bw = b1[0] - b0[0], bh = b1[1] - b0[1]
    c.rect(s[0] - 1, b1[1] - 2, 3, s[1] - b1[1], "k")
    c.ellipse(b0[0] + bw / 2, b0[1] + bh / 2, Math.round(bw / 2), Math.round(bh / 2), dark)
    c.ellipse(b0[0] + bw / 2, b0[1] + bh / 2 - 1, Math.round(bw / 2) - 2, Math.round(bh / 2) - 2, col)
    for (let k = -2; k <= 2; k++) c.vline(Math.round(b0[0] + bw / 2 + k * bw / 7), b0[1] + 4, bh - 9, dark)
    c.hline(Math.round(b0[0] + bw / 2) - 8, b0[1] + 2, 16, hi)
  }
}

/** Frame for Walt's photo (the game paints the portrait into the 20x20 hole) plus a name plate. */
function photoFrame(x, y, fr, mat) {
  return (c) => {
    c.rect(x - 4, y - 4, 28, 32, fr); c.rect(x - 2, y - 2, 24, 28, mat)
    c.rect(x, y, 20, 20, "k")
    c.text(x + 10, y + 21, "WALT", "u", { align: "c" })
    c.px(x + 10, y - 7, "k"); c.line(x - 3, y - 4, x + 10, y - 7, "k"); c.line(x + 23, y - 4, x + 10, y - 7, "k")
  }
}

function shelf(x, y, w, wood, kinds, seed) {
  return (c) => {
    shelfItems(x + 3, y, w - 6, kinds, seed)(c)
    c.rect(x, y, w, 3, wood); c.hline(x, y, w, "t")
    c.rect(x + 4, y + 3, 2, 4, wood); c.rect(x + w - 6, y + 3, 2, 4, wood)
  }
}

function radiator(x, y, w, h, col, dark) {
  return (c) => {
    c.rect(x, y, w, h, dark)
    for (let k = x + 1; k < x + w - 1; k += 4) { c.rect(k, y + 1, 3, h - 2, col); c.vline(k, y + 2, h - 4, "v") }
    c.rect(x + 2, y + h, 3, 3, dark); c.rect(x + w - 5, y + h, 3, 3, dark)
  }
}

function curtains(x, y, w, h, col, dark) {
  return (c) => {
    c.rect(x - 6, y - 4, w + 12, 2, "k")
    for (const [cx, dir] of [[x - 6, 1], [x + w - 8, -1]]) {
      c.rect(cx, y - 2, 14, h + 6, col)
      for (let k = 2; k < 14; k += 4) c.vline(cx + k, y - 2, h + 6, dark)
      c.rect(cx, y + h + 4, 14, 2, dark)
    }
  }
}

// ---------------------------------------------------------------- the noodle shop's neon (studio)

var NEON = { x: 398, y: 26 }
function neonSign(on) {
  return (c) => {
    c.rect(NEON.x - 1, NEON.y - 4, 14, 52, "k")
    c.rect(NEON.x, NEON.y - 3, 12, 50, "n")
    c.rect(NEON.x + 5, NEON.y - 10, 2, 7, "s")
    "NOODL".split("").forEach((ch, i) => c.text(NEON.x + 4, NEON.y + i * 9 + 1, ch, on ? "M" : "R"))
  }
}
anim("neon_noodl", { w: 12, h: 46, frames: 12, fps: 6 }, (c) => {
  // mostly steady, with the second O sputtering now and then
  "NOODL".split("").forEach((ch, i) => {
    const off = (i === 2 && (c.frame === 7 || c.frame === 9)) || (i === 4 && c.frame === 8)
    c.text(4, i * 9 + 4, ch, off ? "R" : (c.frame % 6 === 0 ? "m" : "M"))
  })
})

// ---------------------------------------------------------------- props

var PROPS = ["home_chair"]
sprite("home_chair_0", { w: W, h: H }, officeChair("s", "k", "e"))
sprite("home_chair_1", { w: W, h: H }, officeChair("D", "u", "d"))
sprite("home_chair_2", { w: W, h: H }, officeChair("v", "e", "w"))

// ---------------------------------------------------------------- the rooms

function shell(R, wallCol, sideCol, ceilCol) {
  return (c) => {
    c.poly(R.ceil, ceilCol); c.poly(R.left, sideCol); c.poly(R.right, sideCol)
    c.rect(R.back[0], R.back[1], R.back[2], R.back[3], wallCol)
  }
}

for (const lv of LEVELS) {
  const R = Room({ x0: lv.x0, x1: lv.x1, zb: ZB, yc: lv.yc, zf: 1.6 })
  const L = lv.id === "home0" ? 0 : lv.id === "home1" ? 1 : 2
  for (const tod of TODS) {
    const lit = LIT[tod]
    const it = []
    if (L === 0) {
      // ---- the studio: tired wallpaper, a bare bulb, creaky boards, a view of the noodle sign
      it.push(
        shell(R, "s", "#434d70", "n"),
        (c) => {
          for (let x = R.back[0] + 6; x < R.back[0] + R.back[2]; x += 14) c.rect(x, R.back[1], 5, R.back[3], "#434d70")
          c.poly([R.tl[0], R.tl[1], R.tl[0] + 22, R.tl[1], R.tl[0], R.tl[1] + 30], "e") // peeling corner
          c.line(R.tl[0], R.tl[1] + 30, R.tl[0] + 22, R.tl[1], "y")
          c.line(224, 40, 230, 58, "n"); c.line(230, 58, 227, 70, "n")
          c.ellipse(310, 4, 30, 5, "#2f3552"); c.ellipse(306, 3, 18, 3, "#353b5c")       // water stain
          c.rect(R.bl[0], R.bl[1] - 5, R.br[0] - R.bl[0], 5, "u")
          c.poly(pts(P(R.x0, 0.92, ZB), P(R.x0, 0.92, 1.6), P(R.x0, 1, 1.6), P(R.x0, 1, ZB)), "u")
          c.poly(pts(P(R.x1, 0.92, ZB), P(R.x1, 0.92, 1.6), P(R.x1, 1, 1.6), P(R.x1, 1, ZB)), "u")
          // poster on the left wall and a taped-up chart over the desk
          c.poly(sideQuad(R, "L", 4.3, 3.2, -0.55, 0.05), "i")
          c.poly(sideQuad(R, "L", 4.2, 3.3, -0.48, -0.02), "r")
          const a = P(R.x0, -0.4, 4.0), b = P(R.x0, -0.15, 3.5); c.line(a[0], a[1], b[0], b[1], "Y", 2)
          c.rect(92, 22, 34, 24, "i"); c.box(92, 22, 34, 24, "t")
          c.line(95, 40, 104, 32, "G"); c.line(104, 32, 111, 36, "G"); c.line(111, 36, 122, 26, "G")
          c.rect(91, 21, 5, 2, "v"); c.rect(122, 21, 5, 2, "v")
        },
        poly(R.floor, "u"),
        floorPlanks(R, 11, ["D", "D", "#6a3a37", "#7d4540"], "u"),
        windowHole(300, 22, 116, 60, { frame: "D", cols: 2, rows: 1, sill: "D", sillHi: "d" }),
        neonSign(false),
        curtains(300, 22, 116, 60, "P", "#562d5a"),
        photoFrame(240, 46, "D", "i"),
        shelf(232, 84, 52, "D", ["r", "b", "a", "i", "G"], 3),
        radiator(236, 128, 44, 22, "y", "e"),
        rug3(-0.75, 0.95, 2.25, 3.35, ["R", "x", "R"]),
        desk({ top: "d", front: "D", side: "u", edge: "t", dark: "u", knob: "a", mug: "w", lamp: "b" }),
        nightstand({ top: "d", front: "D", side: "u", shade: "a", shadeDark: "C" }, lit),
        bed({ frame: "D", frameHi: "d", frameDark: "u", sheet: "v", sheetDark: "y", pillow: "v", blanket: "B", blanketDark: "n", blanketHi: "b", stripe: "b" }),
        (c) => {
          // a stack of finance books by the desk
          const bk = P(-0.35, 1, 3.9)
          const books = ["r", "B", "a", "G", "v"]
          books.forEach((b, i) => { c.rect(bk[0] - 8 + (i % 2), bk[1] - 4 - i * 4, 16, 4, b); c.hline(bk[0] - 8 + (i % 2), bk[1] - 4 - i * 4, 16, "w") })
          // bare bulb on a cord
          c.vline(170, 0, 22, "k"); c.rect(168, 22, 5, 3, "e")
          c.circ(170, 28, 3, lit ? "Y" : "v"); if (lit) c.px(170, 28, "w")
        },
        catBowls(262, 172, 1),
        stamp("home_chair_0", 0, 0),
        ...items(
          lampOn(tod, 170, 30, 110, "#ffd88a", 0.9),
          lampOn(tod, 304, 120, 70, "#ffc070", 0.9),
          lampOn(tod, 64, 100, 70, "#c8f0ff", 0.8),
          lit ? lamp(404, 50, { r: 90, color: "#ff3060", power: 0.7 }) : null,
          tod === "morning" || tod === "day" ? lamp(358, 60, { r: 150, color: tod === "morning" ? "#ffd2a0" : "#fff6e0", power: 0.6 }) : null),
        indoor(tod, { emit: lit ? "Y" : "" }),
        glow("Y", { r: 6, strength: 0.4 }),
      )
    } else if (L === 1) {
      // ---- the loft: brick, steel windows, timber beams, a proper sofa
      it.push(
        shell(R, "x", "D", "u"),
        (c) => {
          const r = c.rng(3)
          for (let y = R.back[1]; y < R.bl[1]; y += 5) {
            const off = (Math.floor(y / 5) % 2) * 6
            for (let x = R.back[0] - off; x < R.br[0]; x += 12) {
              const col = r() < 0.15 ? "C" : r() < 0.3 ? "#a8432a" : "x"
              c.rect(x + 1, y + 1, 10, 3, col)
            }
          }
          for (let x = R.back[0]; x < R.br[0]; x += 12) c.px(x, R.back[1], "D")
          c.rect(R.bl[0], R.bl[1] - 5, R.br[0] - R.bl[0], 5, "u")
          // timber beams and a pipe
          for (let z = ZB; z > 1.8; z -= 0.9) c.poly(pts(P(R.x0, lv.yc, z), P(R.x1, lv.yc, z), P(R.x1, lv.yc, z - 0.22), P(R.x0, lv.yc, z - 0.22)), "D")
          c.rect(R.tl[0], R.tl[1], R.back[2], 5, "D"); c.hline(R.tl[0], R.tl[1] + 5, R.back[2], "u")
          c.rect(R.tl[0], R.tl[1] + 10, R.back[2], 3, "e"); c.hline(R.tl[0], R.tl[1] + 10, R.back[2], "v")
          for (let x = 30; x < W; x += 90) c.rect(x, R.tl[1] + 8, 3, 7, "s")
          c.poly(pts(P(R.x0, 0.92, ZB), P(R.x0, 0.92, 1.6), P(R.x0, 1, 1.6), P(R.x0, 1, ZB)), "u")
        },
        floorPlanks(R, 13, ["d", "#a86448", "d", "C"], "D"),
        windowHole(232, 12, 100, 106, { frame: "k", cols: 4, rows: 4, t: 3, sill: "s", sillHi: "e" }),
        photoFrame(380, 44, "D", "i"),
        frame(412, 40, 22, 30, "k", "T"),
        (c) => { c.rect(414, 54, 18, 14, "F"); c.circ(426, 50, 4, "a"); c.poly([414, 68, 422, 58, 432, 68], "G") },
        shelf(16, 30, 54, "D", ["r", "B", "a", "i", "G", "P"], 9),
        shelf(16, 56, 54, "D", ["a", "v", "d", "B", "m"], 12),
        rug3(-0.6, 1.0, 2.3, 3.45, ["T", "F", "G"]),
        desk({ top: "D", front: "u", side: "k", edge: "d", dark: "k", knob: "a", mug: "m", lamp: "G" }),
        armchair(-0.08, 0.56, 3.7, { body: "D", dark: "u", hi: "d", cushion: "d", leg: "k", pillow: "a" }),
        (c) => {
          // record player on a crate under the window
          box3(0.62, 1.1, 4.1, 4.5, 0.6, 1, { top: "d", front: "C", side: "D" })(c)
          const a = P(0.62, 0.6, 4.1), b = P(1.1, 1, 4.1)
          for (let x = a[0] + 2; x < b[0] - 1; x += 3) c.vline(x, a[1] + 2, b[1] - a[1] - 3, "D")
          c.rect(a[0] + 3, a[1] - 3, b[0] - a[0] - 6, 3, "k"); c.ellipse(a[0] + 12, a[1] - 3, 6, 1, "s")
        },
        fig(18, 214, 74, "x"),
        bed({ frame: "D", frameHi: "d", frameDark: "u", sheet: "w", sheetDark: "v", pillow: "w", blanket: "G", blanketDark: "F", blanketHi: "L", stripe: "F" }),
        (c) => {
          // edison bulbs on long cords
          for (const [x, h] of [[226, 26], [352, 34], [446, 28]]) {
            c.vline(x, R.tl[1] + 13, h, "k"); c.rect(x - 1, R.tl[1] + 13 + h, 3, 2, "C")
            c.ellipse(x, R.tl[1] + 18 + h, 2, 3, lit ? "Y" : "i")
          }
        },
        catBowls(300, 179, 1),
        stamp("home_chair_1", 0, 0),
        ...items(
          lampOn(tod, 226, 46, 90, "#ffcf8a", 0.9),
          lampOn(tod, 352, 54, 90, "#ffcf8a", 0.8),
          lampOn(tod, 446, 48, 80, "#ffcf8a", 0.7),
          lampOn(tod, 64, 100, 70, "#d0ffd0", 0.7),
          tod === "morning" || tod === "day" ? lamp(282, 60, { r: 170, color: tod === "morning" ? "#ffd2a0" : "#fff6e0", power: 0.6 }) : null),
        indoor(tod, { emit: lit ? "Y" : "", amb: { night: 0.36, evening: 0.62 } }),
        glow("Y", { r: 6, strength: 0.4 }),
      )
    } else {
      // ---- the penthouse: a wall of glass over the city, marble, gold
      it.push(
        shell(R, "w", "v", "v"),
        (c) => {
          c.rect(R.tl[0], R.tl[1], R.back[2], 4, "y")
          for (let x = 26; x < 150; x += 30) c.vline(x, R.tl[1] + 4, R.bl[1] - R.tl[1] - 8, "#e6ecf4")
          c.rect(R.bl[0], R.bl[1] - 4, R.br[0] - R.bl[0], 4, "k")
          // recessed ceiling lights
          for (const X of [-2, 0, 2]) for (const Z of [2.4, 3.6]) { const p = P(X, lv.yc, Z); c.ellipse(p[0], p[1], 6, 2, lit ? "Y" : "w") }
        },
        floorSlabs(R, 7, 0.9, "w", "v", "#dfe5ee"),
        (c) => {
          // the reflection of the window on the polished floor
          const a = P(-0.4, 1, ZB), b = P(R.x1, 1, ZB), d = P(R.x1, 1, 2.6), e = P(-0.4, 1, 2.6)
          blendPoly(c, pts(a, b, d, e), "#a8d8ff", 0.16)
        },
        windowHole(170, 6, 300, 138, { frame: "k", cols: 6, rows: 1, t: 2, tint: "#a8d8ff14" }),
        (c) => c.rect(167, 144, 306, 4, "k"),
        photoFrame(30, 38, "a", "w"),
        frame(258, 150, 0, 0, "k"),
        rug3(-0.75, 1.2, 2.3, 3.5, ["v", "w", "i"]),
        desk({ top: "w", front: "k", side: "n", edge: "w", dark: "n", knob: "a", mug: "a", lamp: "a" }),
        armchair(-0.08, 0.56, 3.75, { body: "v", dark: "y", hi: "w", cushion: "w", leg: "a", pillow: "P" }),
        snakePlant(20, 212, 56, "a"),
        nightstand({ top: "w", front: "v", side: "y", shade: "w", shadeDark: "v", book: "P", knob: "a" }, lit),
        bed({ frame: "k", frameHi: "n", frameDark: "k", sheet: "w", sheetDark: "v", pillow: "w", blanket: "P", blanketDark: "#4a2650", blanketHi: "p", stripe: "#4a2650", headTop: 0.18 }),
        (c) => {
          // gold floor lamp
          const p = P(-0.05, 1, 3.15)
          c.ellipse(p[0], p[1], 6, 2, "a"); c.vline(p[0], p[1] - 70, 70, "a")
          c.poly([p[0] - 9, p[1] - 70, p[0] - 5, p[1] - 80, p[0] + 5, p[1] - 80, p[0] + 9, p[1] - 70], "w")
          c.hline(p[0] - 8, p[1] - 70, 17, lit ? "Y" : "v")
        },
        catBowls(300, 179, 1),
        stamp("home_chair_2", 0, 0),
        ...items(
          lampOn(tod, PX(-0.05, 3.15), PY(1, 3.15) - 72, 110, "#ffe0a0", 0.9),
          lampOn(tod, 304, 120, 60, "#ffc070", 0.8),
          lampOn(tod, 64, 100, 70, "#ffe8b0", 0.8),
          lampOn(tod, 240, 10, 120, "#fff0d0", 0.5),
          tod === "morning" || tod === "day" ? lamp(320, 50, { r: 220, color: tod === "morning" ? "#ffd2a0" : "#ffffff", power: 0.7 }) : null),
        indoor(tod, { emit: lit ? "Y" : "", amb: { night: 0.4, evening: 0.66, day: 0.97, morning: 0.84 } }),
        glow("Y", { r: 6, strength: 0.35 }),
      )
    }
    if (L === 0 && lit) it.push(neonSign(true), glow("M", { r: 10, strength: 0.6, where: [NEON.x - 12, NEON.y - 12, 40, 72] }))
    scene(lv.id + "_" + tod, { w: W, h: H }, ...it)
  }
}

// ---------------------------------------------------------------- layout

// Monitor rectangles for each rig level (0 = the old laptop .. 3 = six screens), screen coords.
var RIGS = [
  [[118, 94, 32, 21]],
  [[98, 84, 44, 32], [148, 84, 44, 32]],
  [[78, 86, 42, 30], [124, 82, 46, 34], [174, 86, 42, 30]],
  [[78, 86, 42, 30], [124, 82, 46, 34], [174, 86, 42, 30], [78, 52, 42, 30], [124, 44, 46, 34], [174, 52, 42, 30]],
]
var DESK_TOP = PY(0.42, ZB)

// Where Dividend the cat goes. Floor spots are walkable; "bed" and "desk" are reached by jumping
// from their `from` floor spot. Sizes for elevated spots are given (the floor sets the rest:
// the cat is 0.3 units long, so its length in pixels is 0.3 * (feet y - horizon)).
function petSpots(bowls, sun) {
  const floor = [[170, 198], [236, 188], [290, 202], [330, 216], [232, 226], [128, 214], [402, 214], [64, 208]]
  return {
    vy: CAM.vy, k: 0.3 * CAM.f / 300, lengths: CAT_LENGTHS,
    spots: [
      ...floor.map(([x, y]) => ({ x: x, y: y, kind: "floor" })),
      { x: bowls[0] - 13, y: bowls[1] + 4, kind: "bowl", face: 1 },
      { x: sun[0], y: sun[1], kind: "sun" },
      { x: 412, y: 147, kind: "bed", from: 6, size: 1, face: -1 },
      { x: 212, y: 123, kind: "desk", from: 1, size: 0, face: -1 },
    ],
  }
}

function homeRoom(id, extra) {
  return Object.assign({
    id: id,
    props: [{ name: "home_chair_" + id.slice(-1), base: PY(1, 3.4) + 1 }],
    backdrop: [{ layer: "sky" }, { layer: "clouds", y: 0 }, { layer: "city", y: 40 }],
    monitors: RIGS,
    hotspots: { desk: [30, 40, 196, 140], bed: [316, 88, 164, 110] },
    anchors: { desktop: [DESK_TOP] },
    movers: [
      { name: "birds", y: 30, speed: 14, every: 70, tods: ["morning", "day"] },
      { name: "plane", y: 18, speed: 6, every: 120, phase: 40, tods: ["night", "evening"] },
    ],
    lights: [],
    beams: [],
  }, extra)
}

var WARM = "#ffc070"
globalThis.LAYOUT = {
  animAssets: CAT_ANIMS,
  rooms: [
    homeRoom("home0", {
      pet: petSpots([262, 172], [262, 214]),
      anchors: { desktop: [DESK_TOP], photo: [240, 46] },
      anims: [{ name: "neon_noodl", x: NEON.x, y: NEON.y - 3, tods: ["evening", "night"] }],
      lights: [
        { x: 404, y: 48, rx: 26, ry: 34, color: "#ff3060", a: 0.22, flicker: 0.45, rate: 1.6, tods: ["evening", "night"] },
        { x: 380, y: 140, rx: 70, ry: 40, color: "#ff3060", a: 0.07, flicker: 0.45, rate: 1.6, tods: ["evening", "night"] },
        { x: 170, y: 32, rx: 40, ry: 26, color: "#ffe090", a: 0.12, flicker: 0.05, tods: ["evening", "night"] },
        { x: 304, y: 122, rx: 30, ry: 18, color: WARM, a: 0.16, flicker: 0.08, tods: ["evening", "night"] },
      ],
      beams: [
        { pts: [302, 30, 414, 30, 330, 236, 170, 236], color: "#ffe0b0", top: 0.13, bottom: 0.02, tods: ["morning"], motes: 12 },
        { pts: [302, 26, 414, 26, 380, 220, 250, 220], color: "#fff6e0", top: 0.08, bottom: 0.01, tods: ["day"], motes: 8 },
      ],
    }),
    homeRoom("home1", {
      pet: petSpots([300, 179], [216, 212]),
      anchors: { desktop: [DESK_TOP], photo: [380, 44] },
      backdrop: [{ layer: "sky" }, { layer: "clouds", y: 0 }, { layer: "city", y: 46 }],
      lights: [
        { x: 226, y: 62, rx: 26, ry: 20, color: "#ffd080", a: 0.12, flicker: 0.12, rate: 0.9, tods: ["evening", "night"] },
        { x: 352, y: 70, rx: 26, ry: 20, color: "#ffd080", a: 0.12, flicker: 0.12, rate: 0.7, tods: ["evening", "night"] },
        { x: 446, y: 64, rx: 26, ry: 20, color: "#ffd080", a: 0.12, flicker: 0.12, rate: 0.8, tods: ["evening", "night"] },
        { x: 282, y: 70, rx: 70, ry: 60, color: "#7fa0ff", a: 0.06, flicker: 0.3, rate: 0.2, tods: ["night"] },
      ],
      beams: [
        { pts: [234, 16, 330, 16, 300, 240, 120, 240], color: "#ffe0b0", top: 0.14, bottom: 0.02, tods: ["morning"], motes: 14 },
        { pts: [234, 14, 330, 14, 340, 230, 200, 230], color: "#fff6e0", top: 0.08, bottom: 0.01, tods: ["day"], motes: 8 },
      ],
    }),
    homeRoom("home2", {
      pet: petSpots([300, 179], [300, 214]),
      anchors: { desktop: [DESK_TOP], photo: [30, 38] },
      backdrop: [{ layer: "sky" }, { layer: "clouds", y: 0 }, { layer: "city", y: 34 }],
      lights: [
        { x: PX(-0.05, 3.15), y: PY(1, 3.15) - 70, rx: 36, ry: 26, color: "#ffe0a0", a: 0.14, flicker: 0.05, tods: ["evening", "night"] },
        { x: 320, y: 120, rx: 150, ry: 60, color: "#7fa0ff", a: 0.06, flicker: 0.3, rate: 0.2, tods: ["night"] },
      ],
      beams: [
        { pts: [172, 8, 470, 8, 470, 240, 60, 240], color: "#ffe0b0", top: 0.1, bottom: 0.02, tods: ["morning"], motes: 16 },
        { pts: [172, 8, 470, 8, 470, 230, 150, 230], color: "#ffffff", top: 0.05, bottom: 0.01, tods: ["day"], motes: 6 },
      ],
    }),
  ],
}
