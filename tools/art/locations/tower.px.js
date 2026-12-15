// Corporate Tower: a glass-and-steel lobby. The whole back wall is glass onto the skyline, the
// elevators run up the right wall (their floor numbers are drawn live), a directory lists the
// tenants, and a bronze bull charges across the polished floor.
include("../lib.px.js")

cam(240, 118, 480)
var RM = Room({ x0: -3.4, x1: 3.4, zb: 10, yc: -2.6 })

// ---------------------------------------------------------------- props

// the charging bull, head down and tail up
sprite("_bull", { w: 50, h: 30, outline: "k" }, (c) => {
  c.ellipse(27, 13, 15, 7, "C")                    // barrel
  c.ellipse(17, 10, 9, 8, "C")                     // shoulders
  c.ellipse(37, 12, 7, 6, "C")                     // rump
  c.poly([14, 7, 6, 11, 2, 17, 3, 21, 9, 21, 15, 16], "C")   // lowered head
  c.ellipse(5, 20, 3, 2, "x")                      // muzzle
  c.line(9, 9, 4, 3, "i", 2); c.line(4, 3, 2, 4, "i")        // horns
  c.line(12, 8, 15, 2, "i", 2); c.line(15, 2, 17, 2, "i")
  c.line(12, 17, 7, 28, "C", 3); c.line(18, 18, 18, 28, "C", 3)        // forelegs, braced
  c.line(33, 17, 37, 28, "C", 3); c.line(39, 16, 45, 26, "C", 3)       // hind legs, pushing off
  c.line(43, 9, 47, 4, "C", 2); c.line(47, 4, 46, 1, "C")             // tail up
  // bronze shading: dark belly, polished highlights
  c.ellipse(27, 18, 13, 2, "D"); c.ellipse(16, 16, 6, 2, "D")
  c.line(10, 6, 30, 7, "o"); c.line(30, 7, 40, 8, "o"); c.px(18, 4, "a"); c.px(19, 4, "a")
  c.px(7, 15, "k")                                  // eye
  for (const [x, y] of [[7, 28], [18, 28], [37, 28], [45, 26]]) c.rect(x - 1, y, 3, 1, "u")
})

sprite("tw_bull", { w: W, h: H }, (c) => {
  box3(-3.0, -1.75, 6.6, 7.4, 0.7, 1, { top: "e", front: "s", side: "n" })(c)
  const a = P(-3.0, 0.7, 6.6), b = P(-1.75, 0.7, 6.6)
  c.hline(a[0], a[1], b[0] - a[0], "y")
  c.text(Math.round((a[0] + b[0]) / 2), a[1] + 6, "BULLISH", "y", { align: "c" })
  c.stamp("_bull", Math.round((a[0] + b[0]) / 2) - 26, a[1] - 28)
})

sprite("tw_desk", { w: W, h: H }, (c) => {
  // curved-looking reception desk: white top, blue band, name in steel letters
  box3(-1.05, 1.05, 7.7, 8.3, 0.32, 1, { top: "w", front: "w", side: "v" })(c)
  const a = P(-1.05, 0.32, 7.7), b = P(1.05, 1, 7.7)
  c.hline(a[0], a[1], b[0] - a[0], "v"); c.rect(a[0], a[1] + 2, b[0] - a[0], 2, "v")
  c.rect(a[0], a[1] + 14, b[0] - a[0], 6, "B"); c.hline(a[0], a[1] + 14, b[0] - a[0], "b")
  c.text(240, a[1] + 24, "CORPORATE TOWER", "s", { align: "c" })
  c.rect(a[0], b[1] - 3, b[0] - a[0], 3, "y")
  // monitor, a bell and an orchid
  c.rect(208, a[1] - 13, 20, 12, "k"); c.rect(209, a[1] - 12, 18, 9, "B"); c.rect(216, a[1] - 1, 4, 1, "y")
  c.ellipse(262, a[1] - 1, 3, 1, "a"); c.circ(262, a[1] - 3, 2, "a")
  c.rect(276, a[1] - 4, 6, 4, "w"); c.line(279, a[1] - 4, 281, a[1] - 14, "F"); c.circ(282, a[1] - 14, 2, "p"); c.circ(279, a[1] - 11, 1, "p")
})

sprite("tw_gates", { w: W, h: H }, (c) => {
  for (const X of [1.55, 2.15, 2.75]) {
    box3(X - 0.08, X + 0.08, 6.9, 7.5, 0.55, 1, { top: "v", front: "y", side: "e" })(c)
    const g = P(X + 0.08, 0.5, 7.0), g2 = P(X + 0.42, 0.75, 7.0)
    if (X < 2.7) { c.rect(g[0], g[1], g2[0] - g[0], g2[1] - g[1], "#b8dce8"); c.hline(g[0], g[1], g2[0] - g[0], "w") }
    const l = P(X, 0.6, 6.9); c.rect(l[0] - 1, l[1], 3, 2, "L")
  }
})

sprite("tw_directory", { w: W, h: H }, (c) => {
  const a = P(-2.95, -0.75, 8.4), b = P(-1.85, 1, 8.4)
  c.rect(a[0], a[1], b[0] - a[0], b[1] - a[1], "k")
  c.rect(a[0] + 2, a[1] + 2, b[0] - a[0] - 4, b[1] - a[1] - 14, "n")
  c.rect(a[0] - 2, b[1] - 6, b[0] - a[0] + 4, 6, "s")
  c.text(Math.round((a[0] + b[0]) / 2), a[1] + 5, "DIRECTORY", "a", { align: "c" })
  c.hline(a[0] + 4, a[1] + 12, b[0] - a[0] - 8, "a")
  const dir = ["NIMBUS   32", "PETROLUX 28", "SUMMIT   24", "OKAFOR   21", "HARBOR   18", "HELIXGEN 12", "PIXELPOP  9", "VALE CAP  7"]
  dir.forEach((d, i) => c.text(a[0] + 5, a[1] + 16 + i * 7, d, i % 2 ? "y" : "v"))
})

sprite("tw_plants", { w: W, h: H }, (c) => {
  snakePlant(24, PY(1, 5.0), 62, "s")(c)
  snakePlant(458, PY(1, 5.2), 58, "s")(c)
})

var PROPS = ["tw_directory", "tw_desk", "tw_gates", "tw_bull", "tw_plants"]

// ---------------------------------------------------------------- the lobby

var LIFTS = [[9.4, 8.4], [7.8, 6.8]]

function elevators(c) {
  for (const [z0, z1] of LIFTS) {
    c.poly(sideQuad(RM, "R", z0 + 0.12, z1 - 0.12, -0.95, 1), "s")
    c.poly(sideQuad(RM, "R", z0, z1, -0.8, 1), "y")
    const zm = (z0 + z1) / 2, a = P(RM.x1, -0.8, zm), b = P(RM.x1, 1, zm)
    c.line(a[0], a[1], b[0], b[1], "e")
    c.poly(sideQuad(RM, "R", z0, zm - 0.03, -0.8, 1), "v")
    // floor indicator panel and call button
    c.poly(sideQuad(RM, "R", zm + 0.22, zm - 0.22, -1.25, -1.0), "k")
    const btn = P(RM.x1, 0.0, z1 - 0.18); c.rect(btn[0] - 1, btn[1], 3, 5, "k"); c.px(btn[0], btn[1] + 1, "a"); c.px(btn[0], btn[1] + 3, "a")
  }
}

for (const tod of TODS) {
  const lit = tod === "evening" || tod === "night"
  scene("tower_" + tod, { w: W, h: H },
    (c) => { c.poly(RM.left, "e"); c.poly(RM.right, "e") },
    (c) => {
      // stone side walls in big panels
      for (const side of ["L", "R"]) for (let z = 10; z > 2.4; z -= 0.8) {
        c.poly(sideQuad(RM, side, z, z - 0.8, -2.6, 1), "e")
        c.poly(sideQuad(RM, side, z - 0.03, z - 0.77, -2.6, 1), "#64729a")
      }
    },
    (c) => elevators(c),
    // the glass curtain wall
    rect(RM.bl[0], 0, RM.back[2], RM.bl[1], "k"),
    windowHole(RM.bl[0] + 3, 0, RM.back[2] - 6, 136, { frame: "k", cols: 8, rows: 3, t: 3, tint: "#a8d8ff16" }),
    (c) => {
      c.rect(RM.bl[0], 136, RM.back[2], RM.bl[1] - 136, "n"); c.hline(RM.bl[0], 136, RM.back[2], "e")
      for (let x = RM.bl[0] + 8; x < RM.br[0]; x += 40) c.vline(x, 137, RM.bl[1] - 137, "k")
      // a logo plaque on the glass
      c.rect(212, 102, 56, 14, "k"); c.box(212, 102, 56, 14, "a"); c.text(240, 107, "TOWER ONE", "a", { align: "c" })
    },
    // polished stone floor with the window's reflection
    (c) => c.poly(RM.floor, "n"),
    floorTiles(RM, 8, 1.2, "n", "#232a46"),
    (c) => {
      blendPoly(c, pts(P(RM.x0 + 0.1, 1, 10), P(RM.x1 - 0.1, 1, 10), P(RM.x1 - 0.3, 1, 6.5), P(RM.x0 + 0.3, 1, 6.5)), tod === "night" ? "#5a6988" : "#a8d8ff", tod === "night" ? 0.12 : 0.22)
      for (let k = 0; k < 9; k++) { const X = -3 + k * 0.75, a = P(X, 1, 9.8), b = P(X + 0.05, 1, 6.8); c.line(a[0], a[1], b[0], b[1], tod === "night" ? "s" : "e") }
    },
    ...PROPS.map((n) => stamp(n, 0, 0)),
    ...items(
      lit ? [120, 240, 360].map((x) => lamp(x, 6, { r: 150, color: "#ffe8c8", power: 0.7 })) : null,
      !lit ? lamp(240, 40, { r: 300, color: tod === "morning" ? "#ffd8b0" : "#ffffff", power: 0.8 }) : null,
      lamp(456, 70, { r: 70, color: "#fff0d0", power: 0.5 })),
    indoor(tod, { emit: "", amb: { night: 0.3, evening: 0.5, day: 0.9, morning: 0.74 } }))
}

// ---------------------------------------------------------------- layout

var liftPos = LIFTS.map(([z0, z1], i) => { const p = P(RM.x1, -1.2, (z0 + z1) / 2); return [p[0] - 3, p[1], i * 13] })
globalThis.LAYOUT = {
  rooms: [{
    id: "tower",
    props: PROPS.map((n) => ({ name: n })),
    gloss: 0.22,
    backdrop: [{ layer: "sky" }, { layer: "clouds", y: 4 }, { layer: "city", y: 22 }],
    movers: [
      { name: "birds", y: 40, speed: 12, every: 60, tods: ["morning", "day"] },
      { name: "plane", y: 20, speed: 7, every: 90, phase: 20, tods: ["evening", "night"] },
    ],
    lights: [
      { x: 456, y: 76, rx: 24, ry: 40, color: "#fff0d0", a: 0.06, flicker: 0.1, rate: 0.4 },
      { x: 240, y: 150, rx: 90, ry: 12, color: "#8fd0ff", a: 0.05, flicker: 0.2, rate: 0.3, tods: ["day", "morning"] },
    ],
    beams: [
      { pts: [80, 4, 400, 4, 470, 236, 10, 236], color: "#fff0d0", top: 0.05, bottom: 0.015, tods: ["morning"], motes: 16 },
    ],
    spots: [
      [150, 184], [246, 196, 1], [330, 186, -1], [118, 204], [196, 214], [298, 210], [392, 200, -1], [450, 214, -1],
    ],
    anchors: Object.fromEntries(liftPos.map((p, i) => ["lift" + (i + 1), p])),
  }],
}
