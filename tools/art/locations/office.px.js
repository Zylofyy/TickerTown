// The player's company office, in two sizes: a scrappy first office with three desks and a rocket
// poster, and later a whole floor with a glass meeting room (its TV shows the market live). The
// company's name plate is drawn by the game, so it always shows the real name.
include("../lib.px.js")

cam(240, 118, 480)

// ---------------------------------------------------------------- shared pieces

/** Desk against the back wall with a monitor (the screen itself is an animation). */
function workDesk(X0, X1, z0, z1, cols) {
  return (c) => {
    box3(X0, X1, z0, z1, 0.45, 1, { top: cols.top, front: cols.front, side: cols.side })(c)
    const a = P(X0, 0.45, z0), b = P(X1, 1, z0)
    c.hline(a[0], a[1], b[0] - a[0], cols.edge)
    c.rect(b[0] - 18, a[1] + 4, 14, b[1] - a[1] - 8, cols.side); c.rect(b[0] - 13, a[1] + 8, 4, 2, "a")
    const m = P((X0 + X1) / 2, 0.45, (z0 + z1) / 2)
    c.rect(m[0] - 13, m[1] - 18, 26, 16, "k"); c.rect(m[0] - 1, m[1] - 2, 3, 2, "e"); c.rect(m[0] - 5, m[1] - 1, 11, 1, "e")
    // keyboard, mug, papers
    c.rect(m[0] - 9, a[1] - 1, 16, 2, "y"); c.hline(m[0] - 9, a[1] - 1, 16, "v")
    c.rect(a[0] + 4, a[1] - 4, 4, 4, cols.mug || "w"); c.rect(b[0] - 14, a[1] - 1, 9, 1, "w")
  }
}
function screenPos(X0, X1, z0, z1) { const m = P((X0 + X1) / 2, 0.45, (z0 + z1) / 2); return [m[0] - 11, m[1] - 17] }

/** Office chair seen from behind, pulled up to a desk. */
function deskChair(X, Z, col, dark) {
  return (c) => {
    const s = P(X, 0.66, Z), base = P(X, 1, Z), half = Math.round(480 * 0.2 / Z)
    c.line(base[0] - half, base[1] - 1, base[0] + half, base[1] - 1, "k", 2)
    c.rect(s[0] - 1, s[1], 2, base[1] - s[1] - 2, "y")
    c.ellipse(s[0], s[1], half, 2, dark)
    const b0 = P(X - 0.19, 0.36, Z + 0.1), b1 = P(X + 0.19, 0.62, Z + 0.1)
    c.rect(s[0] - 1, b1[1], 2, s[1] - b1[1], "k")
    c.rect(b0[0], b0[1], b1[0] - b0[0], b1[1] - b0[1], dark)
    c.rect(b0[0] + 1, b0[1] + 1, b1[0] - b0[0] - 2, b1[1] - b0[1] - 3, col)
  }
}

function waterCooler(X, Z) {
  return (c) => {
    const t = P(X, -0.15, Z), b = P(X, 1, Z), w = Math.round(480 * 0.14 / Z)
    c.rect(t[0] - w, t[1] + 18, w * 2, b[1] - t[1] - 18, "v"); c.vline(t[0] + w - 1, t[1] + 18, b[1] - t[1] - 18, "y")
    c.ellipse(t[0], t[1] + 9, w - 1, 9, "b"); c.ellipse(t[0] - 2, t[1] + 6, 2, 4, "c"); c.rect(t[0] - 2, t[1] - 1, 4, 2, "B")
    c.rect(t[0] - 3, t[1] + 26, 2, 3, "r"); c.rect(t[0] + 2, t[1] + 26, 2, 3, "b")
  }
}

function beanbag(X, Z, col, dark) {
  return (c) => {
    const p = P(X, 1, Z), r = Math.round(480 * 0.32 / Z)
    c.ellipse(p[0], p[1] - Math.round(r * 0.45), r, Math.round(r * 0.55), dark)
    c.ellipse(p[0] - 1, p[1] - Math.round(r * 0.55), r - 2, Math.round(r * 0.45), col)
    c.ellipse(p[0] - 3, p[1] - Math.round(r * 0.75), Math.round(r * 0.45), Math.round(r * 0.18), dark)
  }
}

function rocketPoster(x, y) {
  return (c) => {
    c.rect(x - 2, y - 2, 52, 50, "k"); c.rect(x, y, 48, 46, "n")
    for (let k = 0; k < 12; k++) c.px(x + 3 + (k * 13) % 42, y + 3 + (k * 7) % 30, "w")
    c.poly([x + 24, y + 6, x + 29, y + 14, x + 29, y + 28, x + 19, y + 28, x + 19, y + 14], "v")
    c.circ(x + 24, y + 17, 2, "b"); c.poly([x + 19, y + 22, x + 15, y + 30, x + 19, y + 28], "r"); c.poly([x + 29, y + 22, x + 33, y + 30, x + 29, y + 28], "r")
    c.poly([x + 21, y + 28, x + 27, y + 28, x + 24, y + 35], "o"); c.px(x + 24, y + 33, "Y")
    c.text(x + 24, y + 38, "TO THE MOON", "a", { align: "c" })
  }
}

function signPlate(x, y, w, h, plate, rim) {
  return (c) => { c.rect(x - 2, y - 2, w + 4, h + 4, rim); c.rect(x, y, w, h, plate); c.hline(x, y, w, "s") }
}

// ================================================================ office 1: the first office

var R1 = Room({ x0: -3.2, x1: 3.2, zb: 9, yc: -2.2 })
var D1 = [[-2.9, -1.45], [-0.72, 0.72], [1.45, 2.9]], DZ1 = [8.35, 9.0]
var SIGN1 = [186, 12, 108, 18]
var DESK1 = { top: "d", front: "D", side: "u", edge: "t" }

sprite("of1_desks", { w: W, h: H }, (c) => { for (const [a, b] of D1) workDesk(a, b, DZ1[0], DZ1[1], DESK1)(c) })
sprite("of1_chairs", { w: W, h: H }, (c) => { for (const [a, b] of D1) deskChair((a + b) / 2, 7.75, "s", "k")(c) })
sprite("of1_front", { w: W, h: H }, (c) => { beanbag(-2.2, 5.4, "r", "R")(c); waterCooler(2.55, 6.2)(c) })
sprite("of1_plant", { w: W, h: H }, fig(PX(-3.0, 7.6), PY(1, 7.6), 74, "x"))

for (const tod of TODS) {
  const lit = tod === "evening" || tod === "night"
  scene("office1_" + tod, { w: W, h: H },
    (c) => { c.poly(R1.ceil, "y"); c.poly(R1.left, "y"); c.poly(R1.right, "y") },
    rect(R1.back[0], R1.back[1], R1.back[2], R1.back[3], "v"),
    (c) => {
      c.rect(R1.bl[0], R1.bl[1] - 5, R1.back[2], 5, "e")
      for (const side of ["L", "R"]) c.poly(pts(P(side === "L" ? R1.x0 : R1.x1, 0.94, 9), P(side === "L" ? R1.x0 : R1.x1, 0.94, 2.4), P(side === "L" ? R1.x0 : R1.x1, 1, 2.4), P(side === "L" ? R1.x0 : R1.x1, 1, 9)), "e")
      // whiteboard on the right wall with the growth plan
      c.poly(sideQuad(R1, "R", 7.9, 5.3, -1.35, -0.15), "e")
      c.poly(sideQuad(R1, "R", 7.8, 5.4, -1.27, -0.23), "w")
      const g = [[7.5, -0.4], [7.0, -0.55], [6.5, -0.5], [6.0, -0.85], [5.6, -1.1]].map(([z, Y]) => P(R1.x1, Y, z))
      for (let i = 0; i + 1 < g.length; i++) c.line(g[i][0], g[i][1], g[i + 1][0], g[i + 1][1], "G")
      const t = P(R1.x1, -1.15, 7.4); c.text(t[0] - 4, t[1], "Q3!", "r")
      for (const [z, Y, col] of [[6.9, -1.1, "Y"], [6.4, -1.1, "m"], [5.9, -0.4, "c"]]) { const p = P(R1.x1, Y, z); c.rect(p[0], p[1], 4, 4, col) }
    },
    windowHole(84, 26, 92, 72, { frame: "e", cols: 2, rows: 2, sill: "y", sillHi: "v" }),
    windowHole(304, 26, 92, 72, { frame: "e", cols: 2, rows: 2, sill: "y", sillHi: "v" }),
    signPlate(...SIGN1, "n", "a"),
    rocketPoster(216, 42),
    (c) => c.poly(R1.floor, "y"),
    floorTiles(R1, 10, 0.9, "y", "#7d8ca6"),
    (c) => { const q = pts(P(-1.2, 1, 7.4), P(1.2, 1, 7.4), P(1.2, 1, 5.0), P(-1.2, 1, 5.0)); c.poly(q, "B"); const q2 = pts(P(-1.0, 1, 7.2), P(1.0, 1, 7.2), P(1.0, 1, 5.2), P(-1.0, 1, 5.2)); c.poly(q2, "b") },
    stamp("of1_plant", 0, 0), stamp("of1_desks", 0, 0), stamp("of1_chairs", 0, 0), stamp("of1_front", 0, 0),
    ...items(
      lit ? [140, 340].map((x) => lamp(x, 6, { r: 170, color: "#e8f0ff", power: 0.75 })) : null,
      !lit ? lamp(240, 50, { r: 260, color: tod === "morning" ? "#ffe0c0" : "#ffffff", power: 0.7 }) : null),
    indoor(tod, { emit: "", amb: { night: 0.4, evening: 0.58, day: 0.9, morning: 0.78 } }))
}

// ================================================================ office 2: the whole floor

var R2 = Room({ x0: -3.8, x1: 3.8, zb: 11, yc: -2.6 })
var D2 = [[-3.5, -2.4], [-2.2, -1.1], [-0.6, 0.6]], DZ2 = [10.35, 11]
var SIGN2 = [190, 101, 100, 16]
var MEET = { X0: 1.3, X1: 3.8, z0: 8.0 }
var TV2 = [PX(1.95, 11), PY(-1.0, 11), PX(3.35, 11) - PX(1.95, 11), PY(-0.3, 11) - PY(-1.0, 11)]
var DESK2 = { top: "w", front: "v", side: "y", edge: "w", mug: "a" }

sprite("of2_desks", { w: W, h: H }, (c) => { for (const [a, b] of D2) workDesk(a, b, DZ2[0], DZ2[1], DESK2)(c) })
sprite("of2_chairs", { w: W, h: H }, (c) => { for (const [a, b] of D2) deskChair((a + b) / 2, 9.8, "B", "n")(c) })
sprite("of2_lounge", { w: W, h: H }, (c) => {
  armchair(-3.1, -2.3, 5.9, { body: "T", dark: "k", hi: "G", cushion: "F", leg: "k", pillow: "a" })(c)
  box3(-2.15, -1.55, 5.6, 6.1, 0.82, 1, { top: "d", front: "D", side: "u" })(c)
  const t = P(-1.85, 0.82, 5.8); c.rect(t[0] - 4, t[1] - 3, 5, 3, "w"); c.rect(t[0] + 2, t[1] - 2, 6, 2, "r")
})
sprite("of2_plants", { w: W, h: H }, (c) => { fig(PX(-3.55, 9.3), PY(1, 9.3), 70, "s")(c); snakePlant(PX(1.05, 7.8), PY(1, 7.8), 44, "s")(c) })

for (const tod of TODS) {
  const lit = tod === "evening" || tod === "night"
  scene("office2_" + tod, { w: W, h: H },
    (c) => { c.poly(R2.ceil, "s"); c.poly(R2.left, "v"); c.poly(R2.right, "v") },
    rect(R2.back[0], R2.back[1], R2.back[2], R2.back[3], "w"),
    (c) => {
      // exposed ceiling ducts
      c.rect(R2.tl[0], R2.tl[1], R2.back[2], 3, "e")
      for (let x = R2.tl[0] + 20; x < R2.tr[0]; x += 70) c.rect(x, R2.tl[1] + 3, 3, 3, "e")
      c.rect(R2.bl[0], R2.bl[1] - 4, R2.back[2], 4, "y")
      for (const side of ["L", "R"]) c.poly(pts(P(side === "L" ? R2.x0 : R2.x1, 0.94, 11), P(side === "L" ? R2.x0 : R2.x1, 0.94, 2.4), P(side === "L" ? R2.x0 : R2.x1, 1, 2.4), P(side === "L" ? R2.x0 : R2.x1, 1, 11)), "y")
      // wood-slat feature wall on the left
      for (let z = 10.8; z > 3; z -= 0.22) { const a = P(R2.x0, -2.6, z), b = P(R2.x0, 0.94, z); c.line(a[0], a[1], b[0], b[1], "d") }
    },
    windowHole(80, 8, 320, 86, { frame: "s", cols: 6, rows: 2, t: 2, sill: "y", sillHi: "v" }),
    signPlate(...SIGN2, "n", "a"),
    (c) => c.poly(R2.floor, "y"),
    floorTiles(R2, 8, 1.4, "y", "#97a6bf"),
    stamp("of2_desks", 0, 0), stamp("of2_chairs", 0, 0),
    (c) => {
      // the glass meeting room: a table, chairs and a TV inside, then tinted glass in front
      const { X0, X1, z0 } = MEET, zb = 11
      const [tx, ty, tw, th] = TV2
      c.rect(tx - 2, ty - 2, tw + 4, th + 4, "k")
      box3(X0 + 0.5, X1 - 0.3, 9.0, 10.2, 0.5, 1, { top: "D", front: "u", side: "k" })(c)
      for (const X of [X0 + 0.7, X0 + 1.3, X0 + 1.9]) deskChair(X, 8.75, "s", "k")(c)
      const front = pts(P(X0, -2.6, z0), P(X1 + 0.5, -2.6, z0), P(X1 + 0.5, 1, z0), P(X0, 1, z0))
      const side = pts(P(X0, -2.6, zb), P(X0, -2.6, z0), P(X0, 1, z0), P(X0, 1, zb))
      blendPoly(c, front, "#a8d8ff", 0.22); blendPoly(c, side, "#a8d8ff", 0.3)
      const e = (Y, z) => P(X0, Y, z)
      for (const [p, q] of [[e(-2.6, zb), e(1, zb)], [e(-2.6, z0), e(1, z0)], [e(1, zb), e(1, z0)], [e(-0.2, zb), e(-0.2, z0)]]) c.line(p[0], p[1], q[0], q[1], "e")
      const f0 = P(X0, 1, z0), f1 = P(X0, -0.2, z0); c.hline(f0[0], f0[1], W - f0[0], "e"); c.hline(f1[0], f1[1], W - f1[0], "e")
      for (let k = 0; k < 3; k++) { const p = P(X0 + 0.4 + k * 0.6, 0.3, z0); c.line(p[0], p[1], p[0] + 10, p[1] - 22, "w") }
      const lbl = P(X0 + 0.25, -0.45, z0); c.text(lbl[0], lbl[1], "BOARDROOM", "s")
    },
    stamp("of2_lounge", 0, 0), stamp("of2_plants", 0, 0),
    ...items(
      lit ? [120, 240, 360].map((x) => lamp(x, 8, { r: 170, color: "#e8f0ff", power: 0.75 })) : null,
      !lit ? lamp(240, 40, { r: 300, color: tod === "morning" ? "#ffe0c0" : "#ffffff", power: 0.8 }) : null),
    indoor(tod, { emit: "", amb: { night: 0.42, evening: 0.6, day: 0.92, morning: 0.8 } }))
}

// ---------------------------------------------------------------- layout

function officeRoom(id, extra) {
  return Object.assign({
    id: id,
    movers: [
      { name: "birds", y: 40, speed: 12, every: 60, tods: ["morning", "day"] },
      { name: "plane", y: 22, speed: 6, every: 100, phase: 25, tods: ["evening", "night"] },
    ],
    lights: [],
    beams: [],
  }, extra)
}

globalThis.LAYOUT = {
  rooms: [
    officeRoom("office1", {
      props: [{ name: "of1_plant" }, { name: "of1_desks" }, { name: "of1_chairs" }, { name: "of1_front" }],
      backdrop: [{ layer: "sky" }, { layer: "clouds", y: 10 }, { layer: "city", y: 30 }],
      anims: D1.map(([a, b], i) => { const p = screenPos(a, b, DZ1[0], DZ1[1]); return { name: i === 1 ? "screen_chart" : "screen_code", x: p[0], y: p[1], phase: i * 0.4, z: "sort", base: PY(1, DZ1[0]) + 1 } }),
      lights: D1.map(([a, b], i) => { const p = screenPos(a, b, DZ1[0], DZ1[1]); return { x: p[0] + 11, y: p[1] + 8, rx: 22, ry: 14, color: "#2ce8f5", a: 0.1, flicker: 0.3, rate: 2 + i, tods: ["evening", "night"] } }),
      beams: [
        { pts: [86, 28, 174, 28, 210, 236, 60, 236], color: "#fff0d0", top: 0.08, bottom: 0.015, tods: ["morning"], motes: 8 },
        { pts: [306, 28, 394, 28, 430, 236, 280, 236], color: "#fff0d0", top: 0.08, bottom: 0.015, tods: ["morning"], motes: 8 },
      ],
      spots: [[178, 184], [302, 184, -1], [120, 204], [240, 200], [360, 204, -1], [180, 218], [300, 218, -1]],
      anchors: { sign: SIGN1 },
    }),
    officeRoom("office2", {
      props: [{ name: "of2_desks" }, { name: "of2_chairs" }, { name: "of2_lounge" }, { name: "of2_plants" }],
      backdrop: [{ layer: "sky" }, { layer: "clouds", y: 0 }, { layer: "city", y: 10 }],
      anims: D2.map(([a, b], i) => { const p = screenPos(a, b, DZ2[0], DZ2[1]); return { name: i === 2 ? "screen_chart" : "screen_code", x: p[0], y: p[1], phase: i * 0.4, z: "sort", base: PY(1, DZ2[0]) + 1 } }),
      lights: [
        { x: TV2[0] + TV2[2] / 2, y: TV2[1] + TV2[3] / 2, rx: 40, ry: 26, color: "#80d0ff", a: 0.08, flicker: 0.5, rate: 3 },
      ],
      spots: [[106, 176], [178, 178], [240, 180], [150, 198], [270, 196], [214, 214], [330, 214, -1], [104, 220]],
      anchors: { sign: SIGN2, tv: TV2 },
    }),
  ],
}
