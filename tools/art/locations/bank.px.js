// Harbor Bank: an old-money banking hall. Teller windows behind brass grilles, a great round vault
// door set into the left wall, a clock that keeps the game's time, chandeliers, a velvet-rope queue
// and Sam's loan desk at the front right.
include("../lib.px.js")

cam(240, 118, 480)
var RM = Room({ x0: -3.4, x1: 3.4, zb: 10, yc: -2.5 })

// ---------------------------------------------------------------- props

var WINDOWS = [[100, 172], [205, 277], [310, 382]]

sprite("bk_counter", { w: W, h: H }, (c) => {
  box3(-3.0, 3.0, 8.6, 9.3, 0.28, 1, { top: "D", front: "d", side: "D" })(c)
  const a = P(-3.0, 0.28, 8.6), b = P(3.0, 1, 8.6)
  c.rect(a[0], a[1], b[0] - a[0], 3, "u"); c.hline(a[0], a[1], b[0] - a[0], "t")
  for (let x = a[0] + 6; x < b[0] - 20; x += 30) { c.rect(x, a[1] + 8, 24, b[1] - a[1] - 16, "D"); c.box(x, a[1] + 8, 24, b[1] - a[1] - 16, "u"); c.rect(x + 3, a[1] + 11, 18, 2, "t") }
  c.rect(a[0], b[1] - 4, b[0] - a[0], 4, "u")
  // brass grilles in front of the tellers
  for (const [x0, x1] of WINDOWS) {
    c.rect(x0 - 3, 74, x1 - x0 + 6, 4, "C"); c.hline(x0 - 3, 74, x1 - x0 + 6, "a")
    for (let x = x0; x <= x1; x += 6) c.vline(x, 78, a[1] - 78, "a")
    c.hline(x0, 100, x1 - x0, "C")
    c.rect(x0 + 20, a[1] - 7, x1 - x0 - 40, 7, "k")                    // the slot
    c.rect(x0 + 22, a[1] - 5, x1 - x0 - 44, 3, "D")
  }
  // pens on chains, a bell and slips
  c.rect(150, a[1] - 3, 9, 2, "w"); c.line(158, a[1] - 3, 162, a[1] - 1, "y")
  c.ellipse(236, a[1] - 1, 3, 1, "a"); c.circ(236, a[1] - 3, 2, "a")
  c.rect(346, a[1] - 2, 10, 2, "w"); c.rect(348, a[1] - 3, 10, 1, "i")
})

sprite("bk_loans", { w: W, h: H }, (c) => {
  box3(1.55, 2.85, 6.3, 6.85, 0.48, 1, { top: "D", front: "u", side: "k" })(c)
  const a = P(1.55, 0.48, 6.3), b = P(2.85, 1, 6.3)
  c.hline(a[0], a[1], b[0] - a[0], "d")
  c.rect(a[0] + 4, a[1] + 5, b[0] - a[0] - 8, b[1] - a[1] - 10, "D"); c.box(a[0] + 4, a[1] + 5, b[0] - a[0] - 8, b[1] - a[1] - 10, "k")
  const mx = Math.round((a[0] + b[0]) / 2)
  c.rect(mx - 18, a[1] + 8, 36, 9, "a"); c.box(mx - 18, a[1] + 8, 36, 9, "C"); c.text(mx, a[1] + 10, "LOANS", "u", { align: "c" })
  // green banker's lamp, ledger, nameplate
  c.rect(a[0] + 10, a[1] - 2, 8, 2, "a"); c.vline(a[0] + 13, a[1] - 8, 6, "a")
  c.poly([a[0] + 6, a[1] - 8, a[0] + 9, a[1] - 12, a[0] + 19, a[1] - 12, a[0] + 22, a[1] - 8], "G")
  c.rect(b[0] - 26, a[1] - 3, 14, 3, "R"); c.hline(b[0] - 26, a[1] - 3, 14, "m")
  c.rect(mx - 4, a[1] - 3, 10, 3, "a"); c.hline(mx - 4, a[1] - 3, 10, "Y")
})

sprite("bk_queue", { w: W, h: H }, (c) => {
  const posts = [-1.3, -0.45, 0.4, 1.25].map((X) => [X, 7.2])
  const tops = posts.map(([X, Z]) => P(X, 0.45, Z))
  for (let i = 0; i + 1 < tops.length; i++) c.wire(tops[i][0], tops[i][1] + 1, tops[i + 1][0], tops[i + 1][1] + 1, 7, "R")
  for (const [X, Z] of posts) {
    const t = P(X, 0.45, Z), f = P(X, 1, Z)
    c.rect(t[0] - 1, t[1], 3, f[1] - t[1], "a"); c.vline(t[0] - 1, t[1], f[1] - t[1], "Y")
    c.circ(t[0], t[1], 2, "a"); c.ellipse(f[0], f[1], 5, 1, "C")
  }
})

var COLS = { mid: "i", hi: "w", dark: "t", line: "#d8c6a4" }
sprite("bk_column_l", { w: W, h: H }, column3(-3.0, 6.6, 0.22, -2.5, COLS))
sprite("bk_column_r", { w: W, h: H }, column3(3.0, 6.6, 0.22, -2.5, COLS))
sprite("bk_palms", { w: W, h: H }, (c) => { fig(28, PY(1, 5.2), 70, "D")(c) })

var PROPS = ["bk_counter", "bk_queue", "bk_loans", "bk_column_l", "bk_column_r", "bk_palms"]

// ---------------------------------------------------------------- the hall

/** The vault door: a circle in the plane of the left wall, projected. */
function vault(c) {
  const Zc = 7.9, Yc = -0.1, X = RM.x0 + 0.01
  const ring = (r, col) => {
    const p = []
    for (let k = 0; k < 40; k++) { const a = k / 40 * Math.PI * 2; p.push(...P(X, Yc + Math.sin(a) * r, Zc + Math.cos(a) * r)) }
    c.poly(p, col)
  }
  ring(1.05, "e"); ring(0.97, "y"); ring(0.78, "v"); ring(0.7, "y")
  for (let k = 0; k < 12; k++) {
    const a = k / 12 * Math.PI * 2, p = P(X, Yc + Math.sin(a) * 0.88, Zc + Math.cos(a) * 0.88)
    c.rect(p[0] - 1, p[1] - 1, 2, 2, "s")
  }
  for (let k = 0; k < 6; k++) {
    const a = k / 6 * Math.PI * 2, e = P(X, Yc + Math.sin(a) * 0.45, Zc + Math.cos(a) * 0.45), m = P(X, Yc, Zc)
    c.line(m[0], m[1], e[0], e[1], "e", 2); c.rect(e[0] - 1, e[1] - 1, 3, 3, "a")
  }
  const m = P(X, Yc, Zc); c.circ(m[0], m[1], 3, "a"); c.px(m[0] - 1, m[1] - 1, "Y")
  // hinge
  const h0 = P(X, Yc - 0.5, Zc + 1.12), h1 = P(X, Yc + 0.5, Zc + 1.12); c.line(h0[0], h0[1], h1[0], h1[1], "s", 3)
}

function chandelier(c, x, y, lit) {
  c.vline(x, 0, y - 6, "C")
  c.rect(x - 14, y, 29, 3, "a"); c.rect(x - 10, y + 3, 21, 3, "C"); c.rect(x - 4, y + 6, 9, 3, "a")
  for (let k = -2; k <= 2; k++) { c.vline(x + k * 6, y - 4, 4, "a"); c.circ(x + k * 6, y - 5, 1, lit ? "Y" : "i") }
  for (let k = -3; k <= 3; k++) c.px(x + k * 4, y + 10 + Math.abs(k) % 2, "w")
}

for (const tod of TODS) {
  const lit = tod === "evening" || tod === "night"
  scene("bank_" + tod, { w: W, h: H },
    (c) => { c.poly(RM.left, "t"); c.poly(RM.right, "t"); c.poly(RM.ceil, "t") },
    rect(RM.back[0], 0, RM.back[2], RM.bl[1], "i"),
    (c) => {
      // panelled stone: pilasters on the back wall, a frieze, wood wainscot
      for (let x = RM.bl[0]; x < RM.br[0]; x += 40) { c.rect(x, 0, 8, RM.bl[1], "t"); c.vline(x, 0, RM.bl[1], "#f2e2c0") }
      c.rect(RM.bl[0], 22, RM.back[2], 3, "a"); c.hline(RM.bl[0], 25, RM.back[2], "C")
      c.text(240, 6, "HARBOR BANK", "u", { align: "c", scale: 2 })
      c.text(240, 5, "HARBOR BANK", "D", { align: "c", scale: 2 })
      c.text(240, 52, "EST. 1888", "d", { align: "c" })
      // the back office seen through the teller windows
      for (const [x0, x1] of WINDOWS) {
        c.rect(x0 - 2, 76, x1 - x0 + 4, 60, "D"); c.rect(x0, 78, x1 - x0, 58, "#c8b38a")
        c.rect(x0 + 6, 90, 18, 30, "t"); c.rect(x1 - 26, 86, 20, 34, "t")                 // filing cabinets
        for (let y = 94; y < 120; y += 8) { c.hline(x0 + 7, y, 16, "d"); c.hline(x1 - 25, y - 2, 18, "d") }
        c.rect(x0 - 2, 62, x1 - x0 + 4, 11, "D"); c.rect(x0, 64, x1 - x0, 7, "u")
        c.text((x0 + x1) / 2, 65, "TELLER " + (1 + WINDOWS.indexOf(WINDOWS.find((w) => w[0] === x0))), "a", { align: "c" })
      }
      // clock face (hands are drawn live)
      c.circ(240, 36, 13, "a"); c.circ(240, 36, 11, "w"); c.ring(240, 36, 12, "C")
      for (let k = 0; k < 12; k++) { const an = k * Math.PI / 6; c.px(240 + Math.round(Math.cos(an) * 9), 36 + Math.round(Math.sin(an) * 9), "s") }
      // side walls: stone blocks
      for (const side of ["L", "R"]) for (let z = 10; z > 2.4; z -= 0.9) {
        const a = P(side === "L" ? RM.x0 : RM.x1, -2.5, z), b = P(side === "L" ? RM.x0 : RM.x1, 1, z)
        c.line(a[0], a[1], b[0], b[1], "#d1a878")
      }
      const wy = PY(0.4, 10)
      c.rect(RM.bl[0], wy, RM.back[2], RM.bl[1] - wy, "D"); c.hline(RM.bl[0], wy, RM.back[2], "d")
      c.poly(pts(P(RM.x0, 0.4, 10), P(RM.x0, 0.4, 2.4), P(RM.x0, 1, 2.4), P(RM.x0, 1, 10)), "D")
      c.poly(pts(P(RM.x1, 0.4, 10), P(RM.x1, 0.4, 2.4), P(RM.x1, 1, 2.4), P(RM.x1, 1, 10)), "D")
      // portrait of the founder on the right wall
      c.poly(sideQuad(RM, "R", 8.6, 7.2, -1.5, -0.3), "a")
      c.poly(sideQuad(RM, "R", 8.5, 7.3, -1.42, -0.38), "F")
      const fh = P(RM.x1, -1.05, 7.9); c.circ(fh[0], fh[1], 4, "t"); c.rect(fh[0] - 5, fh[1] + 4, 11, 10, "k")
    },
    sideWindow(RM, "L", 9.6, 7.6, -2.35, -1.35, "D"),
    (c) => vault(c),
    (c) => c.poly(RM.floor, "t"),
    floorTiles(RM, 10, 0.8, "i", "#dcc39a"),
    (c) => {
      // brass medallion in the floor
      const p = []
      for (let k = 0; k < 32; k++) { const a = k / 32 * Math.PI * 2; p.push(...P(Math.cos(a) * 0.9, 1, 7.6 + Math.sin(a) * 0.9)) }
      c.poly(p, "C")
      const q = []
      for (let k = 0; k < 32; k++) { const a = k / 32 * Math.PI * 2; q.push(...P(Math.cos(a) * 0.75, 1, 7.6 + Math.sin(a) * 0.75)) }
      c.poly(q, "D")
      const star = []
      for (let k = 0; k < 8; k++) { const a = k / 8 * Math.PI * 2, r = k % 2 ? 0.25 : 0.7; star.push(...P(Math.cos(a) * r, 1, 7.6 + Math.sin(a) * r)) }
      c.poly(star, "a")
    },
    (c) => { chandelier(c, 150, 30, lit); chandelier(c, 330, 30, lit) },
    ...PROPS.map((n) => stamp(n, 0, 0)),
    ...items(
      lit ? [150, 330].map((x) => lamp(x, 30, { r: 170, color: "#ffe0a0", power: 0.85 })) : null,
      lit ? lamp(PX(1.7, 6.3) + 8, PY(0.48, 6.3) - 10, { r: 40, color: "#a0ffb0", power: 0.6 }) : null,
      !lit ? lamp(240, 30, { r: 300, color: tod === "morning" ? "#ffe0c0" : "#fffaf0", power: 0.8 }) : null),
    indoor(tod, { emit: lit ? "Y" : "", amb: { night: 0.32, evening: 0.52, day: 0.88, morning: 0.76 } }),
    glow("Y", { r: 6, strength: 0.4 }))
}

// ---------------------------------------------------------------- animation


// ---------------------------------------------------------------- layout

globalThis.LAYOUT = {
  rooms: [{
    id: "bank",
    props: PROPS.map((n) => ({ name: n })),
    gloss: 0.12,
    backdrop: [{ layer: "sky" }, { layer: "clouds", y: -6 }],
    anims: [
      { name: "sparkle", x: 135, y: 30 }, { name: "sparkle", x: 315, y: 30, phase: 0.7 },
    ],
    lights: [
      { x: 150, y: 44, rx: 40, ry: 24, color: "#ffe0a0", a: 0.12, flicker: 0.06, rate: 0.5, tods: ["evening", "night"] },
      { x: 330, y: 44, rx: 40, ry: 24, color: "#ffe0a0", a: 0.12, flicker: 0.06, rate: 0.6, tods: ["evening", "night"] },
      { x: PX(1.7, 6.3) + 8, y: PY(0.48, 6.3) - 8, rx: 22, ry: 12, color: "#a0ffb0", a: 0.12, flicker: 0.05 },
    ],
    beams: [
      { pts: [26, 8, 68, 4, 210, 236, 96, 236], color: "#fff0d0", top: 0.12, bottom: 0.02, tods: ["morning", "day"], motes: 14 },
    ],
    spots: [
      { x: PX(2.2, 7.2), y: PY(1, 7.2), who: ["sam"] },
      { x: 74, y: 184, who: ["ben"], face: 1 },
      [120, 186], [206, 196], [292, 190, 1], [150, 210], [250, 214], [336, 214, -1], [96, 204],
    ],
    anchors: { clock: [240, 36, 10] },
  }],
}
