// The Bull & Bear: a dark, warm after-hours bar. Back bar of glowing bottles under a neon sign,
// Rosa behind the long counter, a red leather banquette by the street window, a jukebox in the
// corner and a TV that's always on the business channel.
include("../lib.px.js")

cam(240, 118, 480)
var RM = Room({ x0: -3.34, x1: 3.34, zb: 10, yc: -2.04 })
var BAR_LIT = { night: true, evening: true, day: true, morning: false } // open 4pm - 2am

// ---------------------------------------------------------------- props

sprite("bar_counter", { w: W, h: H }, (c) => {
  box3(-0.8, 3.34, 7.9, 8.6, 0.28, 1, { top: "D", front: "D", side: "u" })(c)
  const a = P(-0.8, 0.28, 7.9), b = P(3.34, 1, 7.9)
  // padded leather arm rest, panels and a brass foot rail
  c.rect(a[0], a[1], b[0] - a[0], 5, "u"); c.hline(a[0], a[1], b[0] - a[0], "d"); c.hline(a[0], a[1] + 1, b[0] - a[0], "D")
  for (let x = a[0] + 4; x < b[0] - 10; x += 24) { c.rect(x, a[1] + 9, 18, b[1] - a[1] - 20, "u"); c.box(x, a[1] + 9, 18, b[1] - a[1] - 20, "k") }
  const rail = PY(0.88, 7.9)
  c.rect(a[0], rail, b[0] - a[0], 2, "C"); c.hline(a[0], rail, b[0] - a[0], "a")
  for (let x = a[0] + 10; x < b[0]; x += 36) c.rect(x, rail + 2, 2, b[1] - rail - 2, "C")
  c.rect(a[0], b[1] - 3, b[0] - a[0], 3, "k")
  // on the counter: beer taps, glasses, a shaker and a bowl of nuts
  const top = PY(0.28, 8.2)
  for (let i = 0; i < 4; i++) {
    const x = 246 + i * 9
    c.rect(x, top - 10, 2, 10, "v"); c.rect(x - 1, top - 16, 4, 6, ["R", "G", "a", "b"][i]); c.px(x, top - 16, "w")
  }
  c.rect(242, top - 2, 40, 2, "a")
  for (const [x, f] of [[300, "a"], [352, "C"], [404, "Y"]]) {
    c.rect(x, top - 7, 5, 7, "v"); c.rect(x + 1, top - 5, 3, 4, f); c.hline(x + 1, top - 5, 3, "w")
  }
  c.rect(318, top - 9, 5, 9, "v"); c.rect(319, top - 11, 3, 2, "y"); c.vline(318, top - 8, 7, "w")
  c.ellipse(386, top - 2, 6, 2, "D"); c.ellipse(386, top - 3, 5, 1, "t")
})

sprite("bar_stools", { w: W, h: H }, (c) => {
  for (const X of [-0.2, 0.5, 1.2, 1.9, 2.6]) stool3(X, 7.35, { seat: "R", edge: "u", leg: "k" })(c)
})

sprite("bar_tables", { w: W, h: H }, (c) => {
  for (const Z of [6.6, 8.3]) {
    roundTable(-2.3, Z, 0.3, 0.46, { top: "D", side: "u", edge: "k", leg: "k", hi: "d" })(c)
    const t = P(-2.3, 0.46, Z)
    c.rect(t[0] - 2, t[1] - 4, 4, 4, "i"); c.hline(t[0] - 2, t[1] - 4, 4, "w")        // candle jar
    c.rect(t[0] + 5, t[1] - 6, 3, 6, "v"); c.rect(t[0] + 6, t[1] - 4, 1, 3, "a")       // a glass
  }
})

var PROPS = ["bar_counter", "bar_stools", "bar_tables"]

// ---------------------------------------------------------------- the room

var TV = [96, 58, 56, 34]
var JUKE = { x: 148, y: 110, w: 28 }

function backBar(c, lit) {
  // mirror behind the bottles
  c.rect(192, 52, 208, 80, "s")
  for (let k = 0; k < 6; k++) c.line(200 + k * 36, 130, 228 + k * 36, 54, "e")
  c.rect(188, 48, 216, 4, "D"); c.hline(188, 48, 216, "d")
  for (const [y, seed] of [[74, 3], [98, 7], [122, 11]]) {
    bottles(c, 198, y, 198, seed)
    c.rect(192, y, 208, 3, "D"); c.hline(192, y, 208, "d")
    c.hline(192, y + 3, 208, lit ? "a" : "u")             // strip light under each shelf
  }
  // low cabinet against the wall
  box3(-1.0, 3.34, 9.55, 10, 0.55, 1, { top: "D", front: "u", side: "k" })(c)
  const a = P(-1.0, 0.55, 9.55), b = P(3.34, 1, 9.55)
  for (let x = a[0] + 3; x < b[0] - 8; x += 20) c.box(x, a[1] + 3, 16, b[1] - a[1] - 6, "k")
}

function jukebox(c, lit) {
  const { x, y, w } = JUKE
  c.rect(x, y + 10, w, 46, "R"); c.ellipse(x + w / 2, y + 10, w / 2, 10, "R")
  c.rect(x + 3, y + 10, w - 6, 44, "D"); c.ellipse(x + w / 2, y + 10, w / 2 - 3, 8, "D")
  c.rect(x + 5, y + 18, w - 10, 12, lit ? "i" : "y")                     // the record window
  for (let k = 0; k < 4; k++) c.hline(x + 6, y + 20 + k * 3, w - 12, "t")
  c.rect(x + 5, y + 34, w - 10, 14, "u")
  for (let k = 0; k < 5; k++) c.vline(x + 7 + k * 3, y + 35, 12, "C")
  c.rect(x, y + 54, w, 3, "k")
}

function tv(c) {
  const [x, y, w, h] = TV
  c.rect(x - 3, y - 3, w + 6, h + 6, "k"); c.box(x - 3, y - 3, w + 6, h + 6, "s")
  c.rect(x, y, w, h, "n")
  c.rect(x + w / 2 - 2, y + h + 3, 4, 6, "k")
}

for (const tod of TODS) {
  const lit = BAR_LIT[tod]
  scene("bar_" + tod, { w: W, h: H },
    (c) => { c.poly(RM.ceil, "k"); c.poly(RM.left, "u"); c.poly(RM.right, "u") },
    rect(RM.back[0], RM.back[1], RM.back[2], RM.back[3], "#4a2f36"),
    (c) => {
      // wallpaper stripes, wainscot, ceiling beams
      for (let x = RM.back[0] + 4; x < RM.br[0]; x += 16) c.rect(x, RM.back[1], 6, RM.back[3], "u")
      const wy = PY(0.3, 10)
      c.rect(RM.bl[0], wy, RM.back[2], RM.bl[1] - wy, "D")
      for (let x = RM.bl[0] + 3; x < RM.br[0] - 6; x += 18) c.box(x, wy + 4, 14, RM.bl[1] - wy - 8, "u")
      c.hline(RM.bl[0], wy, RM.back[2], "d")
      c.poly(pts(P(RM.x0, 0.3, 10), P(RM.x0, 0.3, 2.4), P(RM.x0, 1, 2.4), P(RM.x0, 1, 10)), "D")
      c.poly(pts(P(RM.x1, 0.3, 10), P(RM.x1, 0.3, 2.4), P(RM.x1, 1, 2.4), P(RM.x1, 1, 10)), "D")
      for (let z = 9.6; z > 3; z -= 1.3) c.poly(pts(P(RM.x0, RM.yc, z), P(RM.x1, RM.yc, z), P(RM.x1, RM.yc, z - 0.3), P(RM.x0, RM.yc, z - 0.3)), "u")
      c.rect(RM.tl[0], RM.tl[1], RM.back[2], 4, "u")
    },
    (c) => { c.poly(RM.floor, "#34202a") },
    floorLines(RM, { cols: 16, step: 1.1, col: "k", rowCol: "#2a1820" }),
    sideWindow(RM, "L", 6.9, 9.2, -1.45, -0.3, "D"),
    (c) => {
      // red leather banquette along the left wall
      const back = pts(P(RM.x0, -0.05, 6.2), P(RM.x0, -0.05, 9.2), P(RM.x0, 0.62, 9.2), P(RM.x0, 0.62, 6.2))
      c.poly(back, "R")
      for (let z = 6.5; z < 9.1; z += 0.5) for (const Y of [0.18, 0.42]) { const p = P(RM.x0, Y, z); c.px(p[0], p[1], "u") }
      for (let z = 6.25; z < 9.2; z += 1.0) { const a = P(RM.x0, -0.05, z), b = P(RM.x0, 0.62, z); c.line(a[0], a[1], b[0], b[1], "u") }
      const tp = P(RM.x0, -0.05, 6.2), tq = P(RM.x0, -0.05, 9.2); c.line(tp[0], tp[1], tq[0], tq[1], "m")
      box3(RM.x0, -2.75, 6.2, 9.2, 0.62, 1, { top: "r", front: "R", side: "R" })(c)
      const s0 = P(-2.75, 0.62, 6.2), s1 = P(-2.75, 0.62, 9.2); c.line(s0[0], s0[1], s1[0], s1[1], "m")
    },
    (c) => backBar(c, lit),
    tv,
    (c) => jukebox(c, lit),
    (c) => {
      // the brass bell, pendants and the fan's downrod
      c.vline(372, 20, 72, "k"); c.rect(370, 92, 5, 3, "C")
      c.poly([367, 95, 377, 95, 379, 101, 382, 108, 362, 108, 365, 101], "C")
      c.poly([368, 95, 372, 95, 370, 101, 366, 107, 364, 107, 366, 101], "a")
      c.rect(360, 108, 25, 2, "a"); c.hline(360, 110, 25, "C")
      c.circ(372, 113, 2, "D")
      c.line(380, 102, 392, 128, "i"); c.rect(390, 128, 4, 5, "R")
      c.vline(160, 20, 8, "k")
    },
    ...[236, 296, 336].map((x, i) => pendant(x, 20, 64 + (i % 2) * 6, "a", lit)),
    ...PROPS.map((n) => stamp(n, 0, 0)),
    ...items(
      lit ? [236, 296, 336].map((x, i) => lamp(x, 74 + (i % 2) * 6, { r: 80, color: "#ffc070", power: 0.9 })) : null,
      lit ? lamp(296, 104, { r: 130, color: "#ffb050", power: 0.55 }) : null,
      lit ? lamp(272, 36, { r: 90, color: "#ff3060", power: 0.5 }) : null,
      lit ? lamp(326, 36, { r: 90, color: "#2ce8f5", power: 0.45 }) : null,
      lit ? lamp(JUKE.x + 14, 140, { r: 60, color: "#ff60c0", power: 0.5 }) : null,
      lit ? lamp(124, 76, { r: 60, color: "#80d0ff", power: 0.45 }) : null,
      lit ? [6.6, 8.3].map((Z) => lamp(PX(-2.3, Z), PY(0.42, Z), { r: 34, color: "#ffb060", power: 0.7 })) : null,
      tod !== "night" ? lamp(20, 110, { r: 110, color: tod === "evening" ? "#ffb080" : "#fff0d8", power: 0.5 }) : null),
    indoor(tod, { emit: lit ? "aY" : "", amb: { night: 0.28, evening: 0.36, day: 0.48, morning: 0.62 } }),
    // neon is its own light: drawn after the lighting so it stays hot
    (c) => {
      const on = lit
      neonText(c, 254, 28, "BULL", on ? "M" : "R", 2)
      neonText(c, 294, 28, "&", on ? "Y" : "C", 2)
      neonText(c, 310, 28, "BEAR", on ? "c" : "B", 2)
      if (on) { c.rect(JUKE.x + 5, JUKE.y + 18, JUKE.w - 10, 12, "i"); for (let k = 0; k < 4; k++) c.hline(JUKE.x + 6, JUKE.y + 20 + k * 3, JUKE.w - 12, "a") }
    },
    ...items(lit ? glow("McY", { r: 9, strength: 0.55, where: [246, 20, 110, 32] }) : null),
    glow("a", { r: 4, strength: 0.3, where: [190, 70, 212, 60] }))
}

// ---------------------------------------------------------------- animation

anim("neon_amp", { w: 8, h: 12, frames: 16, fps: 8 }, (c) => {
  const dead = c.frame === 9 || c.frame === 11 || c.frame === 12
  c.text(1, 1, "&", "k", { scale: 2 }); c.text(0, 0, "&", dead ? "C" : "Y", { scale: 2 })
})

anim("jukebox_lights", { w: 28, h: 14, frames: 8, fps: 6 }, (c) => {
  const cols = ["M", "a", "c", "L", "p", "Y", "b", "o"]
  for (let k = 0; k < 9; k++) {
    const ang = Math.PI * (1 - k / 8), col = cols[(k + c.frame) % cols.length]
    const x = 14 + Math.round(Math.cos(ang) * 12), y = 11 - Math.round(Math.sin(ang) * 9)
    c.px(x, y, col); c.px(x, y + 1, col)
  }
})

anim("ceiling_fan", { w: 46, h: 9, frames: 6, fps: 10 }, (c) => {
  c.rect(20, 0, 6, 4, "k"); c.ellipse(23, 4, 4, 2, "D")
  for (let b = 0; b < 3; b++) {
    const a = c.phase * Math.PI * 2 / 3 + b * Math.PI * 2 / 3
    const ex = 23 + Math.round(Math.cos(a) * 22), ey = 4 + Math.round(Math.sin(a) * 4)
    c.line(23, 4, ex, ey, "u", 2)
  }
  c.ellipse(23, 5, 2, 1, "a")
})


// ---------------------------------------------------------------- layout

var TZ = [6.6, 8.3]
var tbl = TZ.map((Z) => P(-2.3, 0.46, Z))
globalThis.LAYOUT = {
  rooms: [{
    id: "bar",
    props: PROPS.map((n) => ({ name: n })),
    backdrop: [{ layer: "sky" }, { layer: "clouds", y: 6 }, { layer: "city", y: 62 }],
    anims: [
      { name: "neon_amp", x: 294, y: 28, tods: ["night", "evening", "day"] },
      { name: "jukebox_lights", x: JUKE.x, y: JUKE.y + 2, tods: ["night", "evening", "day"] },
      { name: "ceiling_fan", x: 137, y: 27, tods: ["night", "evening", "day"] },
      ...tbl.map((t, i) => ({ name: "candle", x: t[0] - 1, y: t[1] - 9, z: "sort", base: PY(1, TZ[i]) + 1, tods: ["night", "evening", "day"], phase: i * 0.4 })),
    ],
    lights: [
      { x: 236, y: 92, rx: 34, ry: 22, color: "#ffc070", a: 0.18, flicker: 0.1, rate: 0.7, tods: ["evening", "night", "day"] },
      { x: 296, y: 98, rx: 34, ry: 22, color: "#ffc070", a: 0.18, flicker: 0.1, rate: 0.6, tods: ["evening", "night", "day"] },
      { x: 336, y: 92, rx: 34, ry: 22, color: "#ffc070", a: 0.18, flicker: 0.1, rate: 0.8, tods: ["evening", "night", "day"] },
      { x: 272, y: 37, rx: 40, ry: 16, color: "#ff3060", a: 0.22, flicker: 0.3, rate: 2.2, tods: ["evening", "night", "day"] },
      { x: 330, y: 37, rx: 40, ry: 16, color: "#2ce8f5", a: 0.18, flicker: 0.2, rate: 1.7, tods: ["evening", "night", "day"] },
      { x: JUKE.x + 14, y: 128, rx: 30, ry: 40, color: "#ff60c0", a: 0.12, flicker: 0.5, rate: 3, tods: ["evening", "night", "day"] },
      { x: 124, y: 76, rx: 44, ry: 30, color: "#80d0ff", a: 0.1, flicker: 0.6, rate: 4, tods: ["evening", "night", "day"] },
      ...tbl.map((t, i) => ({ x: t[0], y: t[1] - 6, rx: 16, ry: 10, color: "#ffb060", a: 0.25, flicker: 0.4, rate: 5 + i, tods: ["evening", "night", "day"] })),
      { x: 40, y: 90, rx: 50, ry: 50, color: "#7fa0ff", a: 0.08, flicker: 0.3, rate: 0.3, tods: ["night"] },
    ],
    beams: [
      { pts: [6, 52, 46, 70, 130, 230, 30, 250], color: "#ffe0c0", top: 0.1, bottom: 0.02, tods: ["day", "morning"], motes: 10 },
    ],
    spots: [
      { x: 330, y: 171, who: ["rosa"] },
      [218, 190], [290, 192, 1], [372, 190, -1], [140, 181], [96, 199], [196, 208], [304, 214], [424, 206],
    ],
    anchors: { tv: TV },
  }],
}
