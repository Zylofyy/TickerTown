// The Ticker Town Stock Exchange: a tall marble trading hall. Sun falls through the high windows
// onto the floor, the giant board scrolls live prices (drawn by the game), traders crowd the posts
// and ticker slips drift down. Theo works the broker desk on the right; the IPO desk is on the left.
include("../lib.px.js")

cam(240, 118, 480)
var RM = Room({ x0: -3.6, x1: 3.6, zb: 11, yc: -3.2 })
var BOARD = [100, 53, 280, 32]

// ---------------------------------------------------------------- props

function post(X, Z, seed) {
  return (c) => {
    // counter ring
    box3(X - 0.5, X + 0.5, Z, Z + 0.6, 0.38, 1, { top: "D", front: "d", side: "D" })(c)
    const a = P(X - 0.5, 0.38, Z), b = P(X + 0.5, 1, Z)
    c.hline(a[0], a[1], b[0] - a[0], "t"); c.rect(a[0], b[1] - 3, b[0] - a[0], 3, "u")
    for (let x = a[0] + 4; x < b[0] - 4; x += 10) c.vline(x, a[1] + 4, b[1] - a[1] - 8, "D")
    // pole and the canopy of screens
    const p0 = P(X, -0.3, Z + 0.3), p1 = P(X, 0.38, Z + 0.3)
    c.rect(p0[0] - 2, p0[1], 4, p1[1] - p0[1], "y"); c.vline(p0[0] - 2, p0[1], p1[1] - p0[1], "v")
    box3(X - 0.68, X + 0.68, Z - 0.05, Z + 0.65, -0.62, -0.3, { top: "s", front: "n", side: "k" })(c)
    const s0 = P(X - 0.68, -0.62, Z - 0.05), s1 = P(X + 0.68, -0.3, Z - 0.05)
    c.hline(s0[0], s0[1], s1[0] - s0[0], "y")
    const n = 3, sw = Math.floor((s1[0] - s0[0] - 4) / n)
    for (let i = 0; i < n; i++) c.rect(s0[0] + 2 + i * sw + 1, s0[1] + 2, sw - 2, s1[1] - s0[1] - 4, "T")
    // papers and a phone on the counter
    c.rect(a[0] + 6, a[1] - 2, 8, 2, "w"); c.rect(b[0] - 14, a[1] - 3, 6, 3, "k")
  }
}

sprite("ex_post_l", { w: W, h: H }, post(-1.65, 8.3, 1))
sprite("ex_post_r", { w: W, h: H }, post(1.75, 8.7, 2))

function frontDesk(X0, X1, Z, label, plate) {
  return (c) => {
    box3(X0, X1, Z, Z + 0.55, 0.38, 1, { top: "D", front: "u", side: "k" })(c)
    const a = P(X0, 0.38, Z), b = P(X1, 1, Z)
    c.hline(a[0], a[1], b[0] - a[0], "d")
    c.rect(a[0] + 4, a[1] + 6, b[0] - a[0] - 8, b[1] - a[1] - 12, "D"); c.box(a[0] + 4, a[1] + 6, b[0] - a[0] - 8, b[1] - a[1] - 12, "k")
    const mx = Math.round((a[0] + b[0]) / 2)
    c.rect(mx - 24, a[1] + 10, 48, 9, plate); c.box(mx - 24, a[1] + 10, 48, 9, "C")
    c.text(mx, a[1] + 12, label, "u", { align: "c" })
    // a terminal and a desk phone
    c.rect(a[0] + 8, a[1] - 13, 18, 12, "k"); c.rect(a[0] + 9, a[1] - 12, 16, 9, "T"); c.rect(a[0] + 15, a[1] - 1, 4, 1, "y")
    c.rect(b[0] - 18, a[1] - 3, 9, 3, "k"); c.rect(b[0] - 17, a[1] - 5, 7, 2, "s")
  }
}

sprite("ex_desk_theo", { w: W, h: H }, frontDesk(1.45, 2.75, 6.3, "GRANT & CO", "a"))
sprite("ex_desk_ipo", { w: W, h: H }, frontDesk(-2.75, -1.5, 6.5, "IPO DESK", "i"))

var COLS = { mid: "v", hi: "w", dark: "y", line: "#a9b5c8" }
sprite("ex_columns_back", { w: W, h: H }, (c) => { column3(-3.25, 10.3, 0.22, -3.2, COLS)(c); column3(3.25, 10.3, 0.22, -3.2, COLS)(c) })
sprite("ex_column_l", { w: W, h: H }, column3(-3.25, 7.3, 0.22, -3.2, COLS))
sprite("ex_column_r", { w: W, h: H }, column3(3.25, 7.3, 0.22, -3.2, COLS))

var PROPS = ["ex_columns_back", "ex_post_l", "ex_post_r", "ex_desk_ipo", "ex_desk_theo", "ex_column_l", "ex_column_r"]

// ---------------------------------------------------------------- the hall

function crowd(c) {
  // traders packed around the posts at the back of the floor
  const r = c.rng(9), suits = ["n", "s", "B", "k", "e", "D"], skin = ["f", "h", "t", "d", "C"]
  for (let i = 0; i < 16; i++) {
    const Z = 9.4 + r() * 1.2, X = -2.8 + i * 0.37 + (r() - 0.5) * 0.2
    const p = P(X, 1, Z), hgt = Math.round(480 * 0.95 / Z)
    const body = suits[Math.floor(r() * suits.length)]
    c.rect(p[0] - 3, p[1] - hgt + 7, 7, hgt - 13, body)
    c.rect(p[0] - 3, p[1] - 6, 3, 6, "k"); c.rect(p[0] + 1, p[1] - 6, 3, 6, "k")
    c.circ(p[0], p[1] - hgt + 4, 3, skin[Math.floor(r() * skin.length)])
    if (r() < 0.4) c.rect(p[0] - 2, p[1] - hgt + 9, 1, 8, "w")          // shirt
    if (r() < 0.35) { const s = r() < 0.5 ? -1 : 1; c.line(p[0] + s * 3, p[1] - hgt + 9, p[0] + s * 6, p[1] - hgt - 2, body, 2); c.rect(p[0] + s * 6 - 1, p[1] - hgt - 5, 3, 3, "w") }
  }
}

for (const tod of TODS) {
  const lit = tod === "evening" || tod === "night"
  scene("exchange_" + tod, { w: W, h: H },
    (c) => { c.poly(RM.left, "i"); c.poly(RM.right, "i") },
    rect(RM.back[0], 0, RM.back[2], RM.bl[1], "i"),
    (c) => {
      // marble walls: veins and big panels
      const r = c.rng(4)
      for (let k = 0; k < 40; k++) { const x = RM.bl[0] + Math.floor(r() * RM.back[2]), y = Math.floor(r() * 150); c.line(x, y, x + 6 + Math.floor(r() * 8), y + 3 + Math.floor(r() * 5), "#d8c6a4") }
      for (const s of [-1, 1]) for (let z = 10.5; z > 3; z -= 1.6) {
        c.poly(sideQuad(RM, s < 0 ? "L" : "R", z, z - 1.2, -2.6, 0.3), "#dcc8a2")
        c.poly(sideQuad(RM, s < 0 ? "L" : "R", z - 0.08, z - 1.12, -2.5, 0.22), "i")
      }
      // dark wood wainscot
      const wy = PY(0.5, 11)
      c.rect(RM.bl[0], wy, RM.back[2], RM.bl[1] - wy, "D")
      for (let x = RM.bl[0] + 4; x < RM.br[0] - 10; x += 26) c.box(x, wy + 3, 20, RM.bl[1] - wy - 6, "u")
      c.hline(RM.bl[0], wy, RM.back[2], "d")
      c.poly(pts(P(RM.x0, 0.5, 11), P(RM.x0, 0.5, 2.4), P(RM.x0, 1, 2.4), P(RM.x0, 1, 11)), "D")
      c.poly(pts(P(RM.x1, 0.5, 11), P(RM.x1, 0.5, 2.4), P(RM.x1, 1, 2.4), P(RM.x1, 1, 11)), "D")
      // cornices
      c.rect(RM.bl[0], 34, RM.back[2], 3, "a"); c.hline(RM.bl[0], 37, RM.back[2], "C")
      // lettering
      c.text(240, 41, "TICKER TOWN STOCK EXCHANGE", "u", { align: "c", shadow: "a" })
    },
    windowHole(108, 0, 64, 28, { frame: "a", cols: 3, rows: 2, t: 2 }),
    windowHole(208, 0, 64, 28, { frame: "a", cols: 3, rows: 2, t: 2 }),
    windowHole(308, 0, 64, 28, { frame: "a", cols: 3, rows: 2, t: 2 }),
    (c) => {
      // the board's frame (the game scrolls prices inside it)
      const [x, y, w, h] = BOARD
      c.rect(x - 5, y - 5, w + 10, h + 10, "a"); c.rect(x - 3, y - 3, w + 6, h + 6, "C"); c.rect(x, y, w, h, "k")
      c.hline(x - 5, y - 5, w + 10, "Y")
      // the bell on its balcony
      c.rect(196, 112, 88, 6, "D"); c.hline(196, 112, 88, "d"); c.rect(196, 118, 88, 3, "u")
      for (let x2 = 198; x2 < 284; x2 += 6) c.vline(x2, 102, 10, "a")
      c.hline(196, 102, 88, "a")
      c.rect(238, 84, 4, 6, "k"); c.circ(240, 95, 8, "a"); c.rect(232, 95, 17, 6, "a"); c.rect(230, 100, 21, 2, "C"); c.circ(240, 103, 2, "C")
      c.px(236, 91, "Y"); c.px(237, 90, "Y")
      for (const x2 of [204, 276]) { c.vline(x2, 93, 9, "y"); c.px(x2, 92, "a") }
      c.rect(205, 93, 10, 6, "B"); c.rect(266, 93, 10, 6, "R"); c.rect(205, 93, 4, 3, "w"); c.hline(266, 95, 10, "w"); c.hline(266, 97, 10, "w")
      // clock face between the high windows (hands are drawn live)
      c.circ(190, 15, 11, "a"); c.circ(190, 15, 9, "w"); for (let k = 0; k < 12; k++) { const an = k * Math.PI / 6; c.px(190 + Math.round(Math.cos(an) * 7), 15 + Math.round(Math.sin(an) * 7), "y") }
      c.circ(290, 15, 11, "a"); c.circ(290, 15, 9, "B"); c.text(290, 13, "TT", "a", { align: "c" })
    },
    (c) => crowd(c),
    // polished floor
    (c) => c.poly(RM.floor, "y"),
    floorTiles(RM, 10, 1.0, "v", "#aab6c9"),
    (c) => {
      // ticker slips on the floor
      const r = c.rng(12)
      for (let k = 0; k < 40; k++) { const Z = 3 + r() * 7.5, X = -3.4 + r() * 6.8, p = P(X, 1, Z); c.rect(p[0], p[1], 2 + Math.floor(r() * 2), 1, "w") }
    },
    ...PROPS.map((n) => stamp(n, 0, 0)),
    ...items(
      lit ? [150, 330].map((x) => lamp(x, 30, { r: 200, color: "#ffe0b0", power: 0.85 })) : null,
      lit ? lamp(240, 70, { r: 90, color: "#ffd070", power: 0.5 }) : null,
      !lit ? [140, 240, 340].map((x) => lamp(x, 20, { r: 210, color: tod === "morning" ? "#ffd8b0" : "#fffaf0", power: 0.75 })) : null),
    indoor(tod, { emit: "", amb: { night: 0.36, evening: 0.55, day: 0.86, morning: 0.74 } }),
    ...items(lit ? glow("Y", { r: 5, strength: 0.4, where: [90, 40, 300, 60] }) : null))
}

// ---------------------------------------------------------------- animation

anim("screens3", { w: 70, h: 10, frames: 8, fps: 4 }, (c) => {
  // three small quote screens: scrolling bars and blinking prices
  for (let i = 0; i < 3; i++) {
    const x0 = i * 24 + 2
    for (let k = 0; k < 6; k++) {
      const h = 2 + ((k * 7 + c.frame * 3 + i * 5) % 5)
      c.rect(x0 + 2 + k * 3, 8 - h, 2, h, (k + c.frame + i) % 3 ? "L" : "r")
    }
    if ((c.frame + i) % 4 < 2) c.rect(x0 + 1, 1, 6, 1, "c")
  }
})

anim("slips", { w: 36, h: 120, frames: 24, fps: 8 }, (c) => {
  for (let i = 0; i < 5; i++) {
    const y = ((c.frame * 5 + i * 24) % 120)
    const x = 6 + i * 6 + Math.round(Math.sin(c.phase * Math.PI * 4 + i * 1.7) * 4)
    const flip = (c.frame + i) % 4
    if (flip === 0) c.rect(x, y, 3, 1, "w")
    else if (flip === 1) c.rect(x, y, 2, 2, "v")
    else if (flip === 2) c.rect(x, y, 1, 3, "w")
    else c.rect(x, y, 2, 1, "i")
  }
})

anim("crowd_arms", { w: 220, h: 20, frames: 6, fps: 3 }, (c) => {
  // hands shooting up in the crowd, holding order slips
  const spots = [8, 30, 51, 77, 96, 120, 141, 166, 188, 210]
  spots.forEach((x, i) => {
    if ((i * 5 + c.frame * 3) % 7 < 3) {
      c.line(x, 19, x + ((i % 2) ? 2 : -2), 8, ["n", "s", "B", "e"][i % 4], 2)
      c.rect(x + ((i % 2) ? 1 : -3), 4, 3, 4, (c.frame + i) % 2 ? "w" : "i")
    }
  })
})

// ---------------------------------------------------------------- layout

function canopy(X, Z) { const s = P(X - 0.68, -0.62, Z - 0.05); return [s[0] + 3, s[1] + 2] }
var cl = canopy(-1.65, 8.3), cr = canopy(1.75, 8.7)
globalThis.LAYOUT = {
  rooms: [{
    id: "exchange",
    props: PROPS.map((n) => ({ name: n })),
    gloss: 0.16,
    backdrop: [{ layer: "sky" }, { layer: "clouds", y: -14 }],
    anims: [
      { name: "crowd_arms", x: 130, y: PY(1, 9.9) - 66, z: "back" },
      { name: "screens3", x: cl[0], y: cl[1], z: "sort", base: PY(1, 8.3) + 2 },
      { name: "screens3", x: cr[0], y: cr[1], z: "sort", base: PY(1, 8.7) + 2, phase: 0.5 },
      { name: "slips", x: 150, y: 30, z: "front", tods: ["morning", "day", "evening"] },
      { name: "slips", x: 300, y: 50, z: "front", tods: ["morning", "day", "evening"], phase: 1.3 },
    ],
    movers: [{ name: "birds", y: 6, speed: 16, every: 50, tods: ["morning", "day"] }],
    lights: [
      { x: 240, y: 69, rx: 160, ry: 28, color: "#ffd070", a: 0.07, flicker: 0.15, rate: 0.5 },
      { x: 240, y: 95, rx: 18, ry: 14, color: "#ffe090", a: 0.15, flicker: 0.05, tods: ["evening", "night"] },
      { x: cl[0] + 33, y: cl[1] + 6, rx: 44, ry: 18, color: "#2ce8f5", a: 0.07, flicker: 0.4, rate: 3 },
      { x: cr[0] + 33, y: cr[1] + 6, rx: 44, ry: 18, color: "#2ce8f5", a: 0.07, flicker: 0.4, rate: 2.6 },
    ],
    beams: [
      { pts: [108, 2, 172, 2, 150, 236, 40, 236], color: "#ffe8c0", top: 0.1, bottom: 0.02, tods: ["morning"], motes: 12 },
      { pts: [208, 2, 272, 2, 250, 236, 140, 236], color: "#ffe8c0", top: 0.1, bottom: 0.02, tods: ["morning"], motes: 12 },
      { pts: [308, 2, 372, 2, 350, 236, 240, 236], color: "#ffe8c0", top: 0.1, bottom: 0.02, tods: ["morning"], motes: 12 },
      { pts: [108, 2, 172, 2, 196, 236, 120, 236], color: "#ffffff", top: 0.06, bottom: 0.015, tods: ["day"], motes: 8 },
      { pts: [208, 2, 272, 2, 296, 236, 220, 236], color: "#ffffff", top: 0.06, bottom: 0.015, tods: ["day"], motes: 8 },
      { pts: [308, 2, 372, 2, 396, 236, 320, 236], color: "#ffffff", top: 0.06, bottom: 0.015, tods: ["day"], motes: 8 },
    ],
    spots: [
      { x: 382, y: 185, who: ["theo"] },
      [150, 186], [258, 186, 1], [318, 192, -1], [96, 206], [208, 204], [282, 212], [176, 220], [440, 218, -1],
    ],
    anchors: { ticker: BOARD, clock: [190, 15, 8] },
  }],
}
