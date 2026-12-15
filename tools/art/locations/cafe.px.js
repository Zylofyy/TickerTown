// The Daily Grind: a warm corner café. Counter on the right (Luca works behind it), tables on
// the left, a big side window onto the street and the sky.
include("../lib.px.js")

cam(240, 118, 480)
var RM = Room({ x0: -3.34, x1: 3.34, zb: 10, yc: -2.04 })

// ---------------------------------------------------------------- parts
sprite("_espresso", { outline: "k" }, `
  ..vvvvvvvvvvvvvvv..
  .vwwwwwwwwwwwwwwwy.
  .vvvvvvvvvvvvvvvvy.
  .eyyyyyyyyyyyyyyye.
  .ey.kk..rr..kk.ye..
  .ey.kk..rr..kk.ye..
  .eyyyyyyyyyyyyyyye.
  .eyy.k.......k.yye.
  .eyy.k.......k.yye.
  .eyy.v.......v.yye.
  .eyyyyyyyyyyyyyyye.
  .eeeeeeeeeeeeeeeee.`)
sprite("_register", { outline: "k" }, `
  ..nnnnnnn.
  ..ncccccn.
  ..nnnnnnn.
  .sssssssss
  .seyeyeyes
  .sssssssss
  sssssssssss`)
sprite("_cups", `
  w.w.w..w.w
  w.w.w..w.w
  y.y.y..y.y`)
sprite("_pastry_case", { outline: "k", w: 44, h: 28 }, (c) => {
  c.rect(0, 0, 44, 22, "i"); c.rect(0, 0, 44, 3, "v"); c.rect(0, 11, 44, 1, "t")
  c.rect(0, 0, 44, 1, "w")
  c.rect(2, 8, 40, 1, "v")
  for (let i = 0; i < 6; i++) { c.ellipse(5 + i * 7, 6, 2, 2, i % 2 ? "C" : "t"); c.px(5 + i * 7, 5, "i") }
  for (let i = 0; i < 5; i++) { c.rect(4 + i * 8, 14, 6, 4, i % 2 ? "D" : "m"); c.hline(4 + i * 8, 14, 6, i % 2 ? "d" : "w") }
  c.rect(0, 21, 44, 1, "e")
  for (let k = 0; k < 3; k++) c.line(6 + k * 14, 20, 12 + k * 14, 4, "w")
}, (c) => { c.rect(0, 22, 44, 6, "D"); c.hline(0, 22, 44, "d") })
sprite("_mug_shelf", { w: 112, h: 14 }, (c) => {
  c.rect(0, 11, 112, 3, "D"); c.hline(0, 11, 112, "d")
  const cols = ["w", "c", "m", "a", "w", "L", "p", "w"]
  for (let i = 0; i < 14; i++) { const x = 3 + i * 8; c.rect(x, 5, 5, 6, cols[i % cols.length]); c.vline(x + 5, 6, 3, cols[i % cols.length]); c.hline(x, 5, 5, "v") }
})

// ---------------------------------------------------------------- props (full-size masks)
sprite("cafe_counter", { w: W, h: H }, (c) => {
  // the counter runs along the right side, Luca stands behind it
  box3(0.35, 3.4, 8.1, 9.0, 0.32, 1, { top: "u", front: "D", side: "u" })(c)
  const a = P(0.35, 0.32, 8.1), b = P(3.4, 1, 8.1)
  for (let x = a[0] + 6; x < b[0] - 4; x += 14) c.rect(x, a[1] + 7, 10, b[1] - a[1] - 12, "d")
  c.hline(a[0], a[1], b[0] - a[0], "t"); c.hline(a[0], a[1] + 2, b[0] - a[0], "u")
  c.rect(a[0], b[1] - 3, b[0] - a[0], 3, "u")
  // things on the counter
  const top = P(1.9, 0.32, 8.6)
  c.stamp("_espresso", top[0] + 6, top[1] - 13)
  c.stamp("_register", P(0.75, 0.32, 8.5)[0] - 4, P(0.75, 0.32, 8.5)[1] - 8)
  c.stamp("_cups", top[0] - 22, top[1] - 3)
  const pc = P(2.7, 0.32, 8.3)
  c.stamp("_pastry_case", pc[0] - 4, pc[1] - 28)
})

var CHAIR = { seat: "d", leg: "D", back: "D", hi: "t" }

// both tables sit on the centre of a floor tile (12 tiles across, rows every 0.7)
var TL = [-1.95, 6.85], TR = [1.95, 6.15]
var TABLE = { top: "t", side: "d", edge: "D", leg: "u", hi: "i" }

function tableTop(X, Z) { return P(X, 0.49, Z) }

sprite("cafe_table_l", { w: W, h: H }, (c) => {
  const [X, Z] = TL
  chair3(X - 0.55, Z + 0.32, CHAIR, "away")(c)
  chair3(X + 0.55, Z + 0.32, CHAIR, "away")(c)
  roundTable(X, Z, 0.36, 0.49, TABLE)(c)
  const t = tableTop(X - 0.08, Z)
  c.rect(t[0] - 3, t[1] - 4, 4, 4, "w"); c.px(t[0] + 1, t[1] - 3, "w"); c.rect(t[0] - 2, t[1] - 3, 2, 1, "D")
  c.rect(t[0] + 6, t[1] - 2, 7, 2, "i"); c.hline(t[0] + 6, t[1] - 2, 7, "w")
  chair3(X, Z - 0.5, CHAIR, "toward")(c)
})

sprite("cafe_table_r", { w: W, h: H }, (c) => {
  const [X, Z] = TR
  chair3(X + 0.55, Z + 0.32, CHAIR, "away")(c)
  roundTable(X, Z, 0.34, 0.49, TABLE)(c)
  const t = tableTop(X, Z)
  c.rect(t[0] - 2, t[1] - 4, 4, 4, "w"); c.rect(t[0] - 1, t[1] - 3, 2, 1, "D")
  c.rect(t[0] + 5, t[1] - 1, 6, 2, "a")
  chair3(X - 0.55, Z - 0.35, CHAIR, "toward")(c)
})

sprite("cafe_plant", { w: W, h: H }, (c) => {
  // a fiddle-leaf fig by the window, and a snake plant at the end of the counter
  fig(PX(-3.0, 8.4), PY(1, 8.4), 66, "x")(c)
  snakePlant(PX(3.15, 7.6), PY(1, 7.6), 34, "v")(c)
})

var PROPS = ["cafe_counter", "cafe_table_l", "cafe_table_r", "cafe_plant"]

// ---------------------------------------------------------------- the room, per time of day
for (const tod of TODS) {
  scene("cafe_" + tod, { w: W, h: H },
    // shell
    (c) => { c.poly(RM.ceil, "u"); c.poly(RM.left, "i"); c.poly(RM.right, "i") },
    rect(RM.back[0], RM.back[1], RM.back[2], RM.back[3], "i"),
    (c) => {
      // ceiling beams
      for (let z = 9; z > 2.5; z -= 1.5) c.poly(pts(P(RM.x0 - 1, RM.yc, z), P(RM.x1 + 1, RM.yc, z), P(RM.x1 + 1, RM.yc, z - 0.35), P(RM.x0 - 1, RM.yc, z - 0.35)), "D")
      c.rect(RM.tl[0], RM.tl[1], RM.back[2], 4, "D")
      // wainscot: wood panelling on the lower walls
      const wy = PY(0.35, 10)
      c.rect(RM.bl[0], wy, RM.back[2], RM.bl[1] - wy, "d")
      for (let x = RM.bl[0] + 4; x < RM.br[0] - 8; x += 22) c.rect(x, wy + 4, 16, RM.bl[1] - wy - 8, "D")
      c.hline(RM.bl[0], wy, RM.back[2], "D"); c.hline(RM.bl[0], wy - 1, RM.back[2], "t")
      c.poly(pts(P(RM.x0, 0.35, 10), P(RM.x0, 0.35, 2.4), P(RM.x0, 1, 2.4), P(RM.x0, 1, 10)), "d")
      c.poly(pts(P(RM.x1, 0.35, 10), P(RM.x1, 0.35, 2.4), P(RM.x1, 1, 2.4), P(RM.x1, 1, 10)), "d")
      for (let z = 9.5; z > 3; z -= 0.9) { const a = P(RM.x1, 0.42, z), b = P(RM.x1, 0.94, z); c.line(a[0], a[1], b[0], b[1], "D") }
      // wallpaper stripes on the back wall
      for (let x = RM.tl[0] + 10; x < RM.tr[0]; x += 20) c.rect(x, RM.tl[1] + 4, 6, wy - RM.tl[1] - 5, "#e4c99a")
    },
    // floor: warm checker tiles in perspective
    floorTiles(RM, 12, 0.7, "t", "d"),
    (c) => { c.hline(0, RM.bl[1], W, "u") },
    // big window on the left wall and a smaller one on the back wall: the sky shows through
    sideWindow(RM, "L", 4.2, 8.6, -1.3, 0.25, "u"),
    windowHole(RM.bl[0] + 16, 52, 70, 50, { frame: "u", cols: 2, rows: 1, sill: "D" }),
    // back wall: sign, chalkboard menu, shelves, clock
    (c) => {
      c.rect(250, 26, 132, 18, "u"); c.rect(252, 28, 128, 14, "D")
      c.text(316, 32, "THE DAILY GRIND", "a", { align: "c", shadow: "u" })
      c.rect(176, 48, 62, 66, "D"); c.rect(178, 50, 58, 62, "#22302a")
      c.text(207, 54, "MENU", "w", { align: "c" })
      const menu = ["LATTE   4.50", "MOCHA   5.00", "BULL    3.75", "BEAR    3.25", "MUFFIN  3.00"]
      menu.forEach((m, i) => c.text(181, 64 + i * 8, m, "v"))
      c.line(182, 105, 230, 105, "y")
      c.stamp("_mug_shelf", 262, 54)
      c.stamp("_mug_shelf", 262, 80)
      c.circ(150, 40, 10, "D"); c.circ(150, 40, 8, "i"); c.px(150, 40, "k")
    },
    shelfItems(266, 106, 100, ["D", "u", "a", "C"], 4),
    (c) => c.rect(262, 106, 112, 3, "D"),
    // props (lit with the room, then cut out by the exporter for depth sorting)
    ...PROPS.map((n) => stamp(n, 0, 0)),
    // pendant lamps over the counter
    pendant(286, 20, 66, "F", LIT[tod]), pendant(340, 20, 70, "F", LIT[tod]), pendant(120, 20, 60, "F", LIT[tod]),
    ...items(
      lampOn(tod, 286, 74, 70), lampOn(tod, 340, 78, 70), lampOn(tod, 120, 68, 64),
      tod === "morning" || tod === "day" ? lamp(30, 120, { r: 120, color: tod === "morning" ? "#ffd2a0" : "#fff6e0", power: 0.55 }) : null),
    indoor(tod, { emit: LIT[tod] ? "Y" : "" }),
    glow("Y", { r: 6, strength: 0.35 }))
}

// ---------------------------------------------------------------- animation

// ---------------------------------------------------------------- layout
var espresso = P(1.9, 0.32, 8.6)
globalThis.LAYOUT = {
  rooms: [{
    id: "cafe",
    props: PROPS.map((n) => ({ name: n })),
    backdrop: [{ layer: "sky" }, { layer: "clouds", y: 18 }, { layer: "city", y: 66 }],
    anims: [
      { name: "steam", x: espresso[0] + 10, y: espresso[1] - 26, z: "sort", base: 186 },
      { name: "steam", x: espresso[0] - 14, y: espresso[1] - 14, z: "sort", base: 186, phase: 0.4 },
    ],
    lights: [
      { x: 286, y: 104, rx: 34, ry: 22, color: "#ffc070", a: 0.22, flicker: 0.15, rate: 0.7, tods: ["evening", "night"] },
      { x: 340, y: 108, rx: 34, ry: 22, color: "#ffc070", a: 0.22, flicker: 0.15, rate: 0.6, tods: ["evening", "night"] },
      { x: 120, y: 100, rx: 30, ry: 20, color: "#ffc070", a: 0.2, flicker: 0.15, rate: 0.8, tods: ["evening", "night"] },
      { x: 286, y: 68, r: 8, color: "#fff0b0", a: 0.35, flicker: 0.1, tods: ["evening", "night"] },
      { x: 340, y: 72, r: 8, color: "#fff0b0", a: 0.35, flicker: 0.1, tods: ["evening", "night"] },
      { x: 120, y: 62, r: 8, color: "#fff0b0", a: 0.35, flicker: 0.1, tods: ["evening", "night"] },
      { x: 60, y: 100, rx: 70, ry: 40, color: "#7fa0ff", a: 0.08, flicker: 0.4, rate: 0.2, tods: ["night"] },
    ],
    beams: [
      { pts: [16, 66, 64, 82, 160, 236, 70, 252], color: "#fff0c0", top: 0.16, bottom: 0.03, tods: ["morning"], motes: 14 },
      { pts: [16, 66, 64, 82, 120, 210, 40, 230], color: "#fff8e0", top: 0.1, bottom: 0.02, tods: ["day"], motes: 10 },
    ],
    spots: [
      { x: 318, y: 167, who: ["luca"] },
      [140, 182], [206, 188], [268, 186], [150, 204], [318, 206, -1], [440, 200], [236, 216],
    ],
    anchors: { clock: [150, 40, 7] },
  }],
}
