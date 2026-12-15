// Riverside Park: the city skyline across a slow river, a promenade with lampposts and benches,
// Hugo's food truck, Abe's stone chess table and a flower cart. Ducks paddle, a sailboat drifts,
// joggers pass along the river and the lamps come on at dusk.
include("../lib.px.js")

cam(240, 118, 480)

// ground bands by depth (floor Y = 1)
var FAR_BANK = [44, 36], RIVER = [36, 11.7], WALL = 11.4, PROM = [11.2, 8.4]

var WATER = { night: ["n", "B"], morning: ["p", "m"], day: ["B", "b"], evening: ["P", "p"] }
var GRASS = { night: ["T", "F"], morning: ["F", "G"], day: ["G", "L"], evening: ["F", "G"] }

// ---------------------------------------------------------------- props

sprite("_truck_inside", { w: W, h: H }, (c) => {
  const a = P(2.05, -0.55, 8.5), b = P(3.65, 0.85, 8.5)
  c.rect(a[0] + 8, a[1] + 18, b[0] - a[0] - 16, 30, "u")
  c.rect(a[0] + 10, a[1] + 20, 20, 8, "y"); c.rect(a[0] + 12, a[1] + 22, 16, 4, "k")   // grill hood
  for (let k = 0; k < 4; k++) c.rect(b[0] - 30 + k * 6, a[1] + 22, 4, 6, ["r", "a", "G", "w"][k]) // sauce bottles
})

sprite("pk_truck", { w: W, h: H }, (c) => {
  const X0 = 2.05, X1 = 3.65, z0 = 8.5, z1 = 9.9
  box3(X0, X1, z0, z1, -0.55, 0.85, { top: "v", front: "w", side: "v" })(c)
  const a = P(X0, -0.55, z0), b = P(X1, 0.85, z0)
  // the serving window (a hole so whoever's inside shows through), awning and counter
  c.rect(a[0] + 8, a[1] + 18, b[0] - a[0] - 16, 30, "_")
  c.box(a[0] + 7, a[1] + 17, b[0] - a[0] - 14, 32, "y")
  c.rect(a[0] + 4, a[1] + 47, b[0] - a[0] - 8, 4, "y"); c.hline(a[0] + 4, a[1] + 47, b[0] - a[0] - 8, "v")
  for (let x = a[0] + 2, k = 0; x < b[0] - 2; x += 8, k++) c.poly([x, a[1] + 9, x + 8, a[1] + 9, x + 8, a[1] + 16, x + 4, a[1] + 18, x, a[1] + 16], k % 2 ? "w" : "r")
  c.rect(a[0], a[1] + 7, b[0] - a[0], 2, "R")
  // sign on the roof
  c.rect(a[0] + 10, a[1] - 11, b[0] - a[0] - 20, 11, "a"); c.box(a[0] + 10, a[1] - 11, b[0] - a[0] - 20, 11, "C")
  c.text(Math.round((a[0] + b[0]) / 2), a[1] - 8, "HUGO'S TACOS", "R", { align: "c" })
  // body stripe, menu, wheels
  c.rect(a[0], b[1] - 16, b[0] - a[0], 4, "b"); c.rect(a[0], b[1] - 12, b[0] - a[0], 2, "B")
  c.rect(b[0] + 3, a[1] + 26, 14, 18, "k"); for (let k = 0; k < 4; k++) c.hline(b[0] + 5, a[1] + 29 + k * 4, 10, "v")
  c.vline(b[0] + 9, a[1] + 44, P(X1, 1, z0)[1] - a[1] - 44, "D")
  for (const X of [X0 + 0.32, X1 - 0.32]) { const w = P(X, 0.88, z0 - 0.02); c.circ(w[0], w[1], 7, "k"); c.circ(w[0], w[1], 3, "y"); c.px(w[0], w[1], "v") }
  c.rect(a[0], b[1] - 2, b[0] - a[0], 3, "e")
})

sprite("pk_chess", { w: W, h: H }, (c) => {
  const X = -2.2, Z = 6.2, top = P(X, 0.5, Z), base = P(X, 1, Z)
  c.rect(top[0] - 5, top[1], 10, base[1] - top[1], "y"); c.vline(top[0] - 5, top[1], base[1] - top[1], "v")
  c.ellipse(base[0], base[1], 10, 2, "e")
  // the board: a projected square slab with an 8x8 grid on top
  const h = 0.32, rim = pts(P(X - h, 0.56, Z - h), P(X + h, 0.56, Z - h), P(X + h, 0.56, Z + h), P(X - h, 0.56, Z + h))
  c.poly(rim, "y")
  c.poly(pts(P(X - h, 0.5, Z - h), P(X + h, 0.5, Z - h), P(X + h, 0.5, Z + h), P(X - h, 0.5, Z + h)), "v")
  for (let i = 0; i < 8; i++) for (let j = 0; j < 8; j++) if ((i + j) % 2) {
    const x0 = X - 0.26 + i * 0.065, z0 = Z - 0.26 + j * 0.065
    c.poly(pts(P(x0, 0.5, z0), P(x0 + 0.065, 0.5, z0), P(x0 + 0.065, 0.5, z0 + 0.065), P(x0, 0.5, z0 + 0.065)), "k")
  }
  for (const [dx, col] of [[-12, "w"], [-6, "w"], [5, "k"], [12, "k"], [0, "w"]]) { c.rect(top[0] + dx, top[1] - 5, 2, 4, col); c.px(top[0] + dx, top[1] - 6, col) }
  // stools
  for (const dx of [-1.35, 1.35]) { const s = P(X + dx * 0.45, 0.66, Z), f = P(X + dx * 0.45, 1, Z); c.rect(s[0] - 3, s[1], 6, f[1] - s[1], "y"); c.ellipse(s[0], s[1], 7, 2, "v") }
})

sprite("pk_cart", { w: W, h: H }, (c) => {
  // flower cart with a striped umbrella
  const X0 = -3.05, X1 = -2.05, Z = 9.6
  box3(X0, X1, Z, Z + 0.5, 0.45, 0.85, { top: "d", front: "D", side: "u" })(c)
  const a = P(X0, 0.45, Z), b = P(X1, 0.85, Z)
  for (let x = a[0] + 2; x < b[0] - 1; x += 5) c.vline(x, a[1] + 2, b[1] - a[1] - 3, "d")
  const r = c.rng(6)
  for (let k = 0; k < 26; k++) { const x = a[0] + 2 + Math.floor(r() * (b[0] - a[0] - 4)), y = a[1] - 2 - Math.floor(r() * 6); c.px(x, y + 2, "G"); c.rect(x, y, 2, 2, ["r", "Y", "p", "m", "w", "M"][Math.floor(r() * 6)]) }
  for (const X of [X0 + 0.1, X1 - 0.1]) { const w = P(X, 0.88, Z); c.circ(w[0], w[1], 4, "k"); c.px(w[0], w[1], "y") }
  const pole = P((X0 + X1) / 2, -0.4, Z + 0.25), pb = P((X0 + X1) / 2, 0.45, Z + 0.25)
  c.vline(pole[0], pole[1], pb[1] - pole[1], "y")
  for (let k = -4; k < 4; k++) c.poly([pole[0], pole[1] - 4, pole[0] + k * 6, pole[1] + 4, pole[0] + k * 6 + 6, pole[1] + 4], k % 2 ? "w" : "x")
  c.hline(pole[0] - 24, pole[1] + 4, 48, "R")
  c.rect(a[0] + 4, b[1] - 9, 26, 7, "i"); c.text(a[0] + 17, b[1] - 8, "FLOWERS", "x", { align: "c" })
})

sprite("pk_bench", { w: W, h: H }, (c) => {
  // bench on the promenade facing the river (its back to us)
  const X0 = -1.0, X1 = 0.3, Z = 9.9
  for (const X of [X0 + 0.06, X1 - 0.08]) { const t = P(X, 0.25, Z + 0.15), f = P(X, 1, Z + 0.15); c.rect(t[0], t[1], 2, f[1] - t[1], "k") }
  for (const Y of [0.3, 0.45, 0.62]) { const a = P(X0, Y, Z), b = P(X1, Y, Z); c.rect(a[0], a[1], b[0] - a[0], 3, "d"); c.hline(a[0], a[1], b[0] - a[0], "t") }
})

sprite("pk_lamps", { w: W, h: H }, (c) => {
  for (const X of [-2.3, 1.45]) {
    const top = P(X, -1.1, 10.9), base = P(X, 1, 10.9)
    c.rect(top[0] - 1, top[1], 2, base[1] - top[1], "k"); c.rect(top[0] - 3, base[1] - 3, 6, 3, "k")
    c.rect(top[0] - 3, top[1] - 6, 7, 6, "k"); c.rect(top[0] - 2, top[1] - 5, 5, 4, "i"); c.rect(top[0] - 4, top[1] - 7, 9, 2, "k")
  }
})

sprite("pk_tree_front", { w: W, h: H }, tree(10, 236, 160, 4))
sprite("pk_tree_l", { w: W, h: H }, tree(PX(-3.3, 11.6), PY(1, 11.6), 96, 7))
sprite("pk_tree_r", { w: W, h: H }, tree(PX(4.2, 11.8), PY(1, 11.8), 100, 9))

var PROPS = ["pk_tree_l", "pk_tree_r", "pk_lamps", "pk_bench", "pk_cart", "pk_truck", "pk_chess", "pk_tree_front"]

// ---------------------------------------------------------------- the scene

function band(Z0, Z1) { return [PY(1, Z0), PY(1, Z1)] }

for (const tod of TODS) {
  const dark = tod === "evening" || tod === "night"
  const [w0, w1] = WATER[tod], [g0, g1] = GRASS[tod]
  scene("park_" + tod, { w: W, h: H },
    // nothing is drawn above the far bank: the engine's sky, clouds and skyline show there
    (c) => {
      // far bank: a strip of embankment and trees under the skyline
      const [fy0, fy1] = band(FAR_BANK[0], FAR_BANK[1])
      c.rect(0, fy0 - 2, W, fy1 - fy0 + 3, tod === "night" ? "k" : "s")
      const r = c.rng(3)
      for (let x = 0; x < W; x += 6 + Math.floor(r() * 6)) c.ellipse(x, fy0 - 2, 4 + Math.floor(r() * 4), 3, tod === "night" ? "T" : "F")
      // the river
      const [ry0, ry1] = band(RIVER[0], RIVER[1])
      c.rect(0, ry0, W, ry1 - ry0, w0)
      for (let k = 0; k < 7; k++) { const y = ry0 + 1 + Math.round((ry1 - ry0 - 2) * k / 7); c.dither(0, y, W, 1, w0, w1, 0.25 + k * 0.06) }
      c.dither(0, ry0, W, 2, w0, tod === "night" ? "s" : "y", 0.5)
      // reflections of the skyline
      for (let x = 0; x < W; x += 9 + Math.floor(r() * 12)) c.rect(x, ry0 + 1, 2 + Math.floor(r() * 4), 2 + Math.floor(r() * 4), dark ? "a" : w1)
      // the embankment wall and railing
      const wy = PY(1, WALL)
      c.rect(0, ry1, W, wy - ry1 + 2, "y"); c.hline(0, ry1, W, "v")
      for (let x = 0; x < W; x += 12) c.vline(x, ry1 + 1, wy - ry1, "e")
      // promenade paving
      const [py0, py1] = band(PROM[0], PROM[1])
      c.rect(0, py0, W, py1 - py0, "t")
      for (let z = PROM[0]; z > PROM[1]; z -= 0.6) c.hline(0, PY(1, z), W, "d")
      for (let X = -8; X < 8; X += 0.5) { const p = P(X, 1, PROM[0]), q = P(X, 1, PROM[1]); c.line(p[0], p[1], q[0], q[1], "d") }
      c.rect(0, py1, W, 2, "D")
    },
    (c) => {
      // railing along the river
      const top = PY(0.76, WALL + 0.2), base = PY(1, WALL + 0.2)
      c.hline(0, top, W, "k"); c.hline(0, top - 1, W, "e")
      for (let x = 4; x < W; x += 20) c.vline(x, top, base - top, "k")
    },
    (c) => {
      // the lawn, with a winding path down to the promenade
      const y0 = PY(1, PROM[1]) + 2
      c.rect(0, y0, W, H - y0, g0)
      c.noise(0, y0, W, H - y0, g1, 0.18, 4)
      const path = []
      for (let Z = PROM[1]; Z >= 3.2; Z -= 0.25) { const X = 0.35 * Math.sin((Z - 3) * 0.9) - 0.1; path.push(P(X - 0.45, 1, Z)) }
      for (let Z = 3.2; Z <= PROM[1]; Z += 0.25) { const X = 0.35 * Math.sin((Z - 3) * 0.9) - 0.1; path.push(P(X + 0.45, 1, Z)) }
      c.poly(pts.apply(null, path), "t")
      c.noise(0, y0, W, H - y0, "d", 0.12, 7, "t")
      // flower beds
      const r = c.rng(8)
      for (let k = 0; k < 70; k++) { const X = -3 + r() * 6, Z = 4 + r() * 5, p = P(X, 1, Z); if (c.is(p[0], p[1], g0) || c.is(p[0], p[1], g1)) c.px(p[0], p[1], ["Y", "w", "p", "m"][k % 4]) }
    },
    stamp("_truck_inside", 0, 0),
    ...PROPS.map((n) => stamp(n, 0, 0)),
    ...items(
      dark ? [-2.3, 1.45].map((X) => lamp(PX(X, 10.9), PY(-1.1, 10.9) - 3, { r: 90, color: "#ffd890", power: 0.9 })) : null,
      dark ? lamp(PX(2.85, 8.5), PY(-0.2, 8.5), { r: 70, color: "#ffe0a0", power: 0.7 }) : null),
    outdoor(tod, { emit: dark ? "i" : "" }),
    ...items(dark ? glow("i", { r: 6, strength: 0.5, where: [0, 60, W, 60] }) : null))
}

// ---------------------------------------------------------------- animation

anim("water", { w: 160, h: 16, frames: 8, fps: 4 }, (c) => {
  for (let k = 0; k < 14; k++) {
    const y = 1 + (k * 5) % 15, x = ((k * 37 + c.frame * (2 + k % 3)) % 170) - 5
    c.rect(x, y, 3 + (k % 3), 1, k % 2 ? "#ffffff50" : "#c0f0ff40")
  }
})

anim("ducks", { w: 30, h: 8, frames: 4, fps: 3 }, (c) => {
  for (const [x, y] of [[2, 3], [13, 4], [22, 3]]) {
    const bob = (c.frame + x) % 4 < 2 ? 0 : 1
    c.ellipse(x + 3, y + 3 + bob, 3, 2, "i"); c.rect(x + 5, y + bob, 2, 3, "i"); c.px(x + 7, y + 1 + bob, "o"); c.px(x + 5, y + bob, "G")
    c.hline(x, y + 5, 7, "#ffffff60")
  }
})

anim("sailboat", { w: 24, h: 22, frames: 4, fps: 2 }, (c) => {
  const bob = c.frame % 2
  c.poly([2, 17 + bob, 22, 17 + bob, 19, 21 + bob, 5, 21 + bob], "w"); c.hline(2, 17 + bob, 20, "r")
  c.vline(12, 1 + bob, 16, "k")
  c.poly([13, 2 + bob, 13, 16 + bob, 21, 16 + bob], "w"); c.poly([11, 4 + bob, 11, 16 + bob, 5, 16 + bob], "i")
  c.hline(0, 21, 24, "#ffffff40")
})

anim("jogger", { w: 14, h: 40, frames: 4, fps: 8 }, (c) => {
  const f = c.frame, s = [0, 1, 0, -1][f]
  c.circ(7, 4, 3, "h"); c.rect(5, 1, 5, 2, "u")
  c.rect(5, 8, 5, 12, "r"); c.hline(5, 8, 5, "m")
  c.line(6, 10, 6 - 3 * s, 17, "h", 2); c.line(9, 10, 9 + 3 * s, 16, "h", 2)
  c.rect(5, 20, 5, 4, "k")
  const l1 = [[3, 38], [7, 38], [11, 37], [7, 38]][f], l2 = [[11, 37], [7, 38], [3, 38], [7, 38]][f]
  c.line(6, 23, l1[0], l1[1], "h", 2); c.line(8, 23, l2[0], l2[1], "h", 2)
  c.rect(l1[0] - 1, l1[1], 4, 2, "w"); c.rect(l2[0] - 1, l2[1], 4, 2, "w")
})

anim("pigeons", { w: 24, h: 6, frames: 6, fps: 4 }, (c) => {
  for (const [x, ph] of [[3, 0], [12, 2], [19, 4]]) {
    const peck = (c.frame + ph) % 6 < 2
    c.ellipse(x, 3, 3, 2, "y"); c.rect(x - 4, 3, 2, 1, "e")
    if (peck) { c.px(x + 3, 4, "s"); c.px(x + 4, 5, "k") } else { c.px(x + 3, 1, "s"); c.px(x + 4, 1, "k") }
    c.px(x - 1, 5, "o"); c.px(x + 1, 5, "o")
  }
})

// ---------------------------------------------------------------- layout

var riverTop = PY(1, RIVER[0]), riverBot = PY(1, RIVER[1])
var promY = PY(1, 10.2)
globalThis.LAYOUT = {
  rooms: [{
    id: "park",
    outdoor: true,
    props: PROPS.map((n) => ({ name: n })),
    backdrop: [{ layer: "sky" }, { layer: "clouds", y: 4 }, { layer: "city", y: PY(1, FAR_BANK[0]) - 104 }],
    anims: [
      ...[0, 160, 320].map((x, i) => ({ name: "water", x: x, y: riverTop + 1, phase: i * 0.6 })),
      ...[-60, 100, 260, 420].map((x, i) => ({ name: "water", x: x, y: riverTop + 14, phase: 0.3 + i * 0.5 })),
      { name: "pigeons", x: 214, y: PY(1, 6.0) - 6, z: "sort", base: PY(1, 6.0) },
    ],
    movers: [
      { name: "birds", y: 30, speed: 14, every: 45, tods: ["morning", "day", "evening"] },
      { name: "plane", y: 16, speed: 6, every: 110, phase: 30, tods: ["night", "evening"] },
      { name: "ducks", y: riverBot - 9, speed: 4, every: 150, z: "back" },
      { name: "sailboat", y: riverTop - 8, speed: -3, every: 200, phase: 60, z: "back", tods: ["morning", "day", "evening"] },
      { name: "jogger", y: promY - 40, speed: 28, every: 32, z: "back", tods: ["morning", "day", "evening"] },
      { name: "jogger", y: promY - 38, speed: -24, every: 47, phase: 19, z: "back", tods: ["morning", "day"] },
    ],
    lights: [
      ...[-2.3, 1.45].map((X) => ({ x: PX(X, 10.9), y: PY(-1.1, 10.9) - 3, rx: 22, ry: 18, color: "#ffd890", a: 0.22, flicker: 0.12, rate: 1.2, tods: ["evening", "night"] })),
      ...[-2.3, 1.45].map((X) => ({ x: PX(X, 10.9), y: PY(1, 10.9), rx: 34, ry: 7, color: "#ffd890", a: 0.12, flicker: 0.12, rate: 1.2, tods: ["evening", "night"] })),
      { x: PX(2.85, 8.5), y: PY(0.1, 8.5), rx: 40, ry: 20, color: "#ffe0a0", a: 0.12, flicker: 0.1, tods: ["evening", "night"] },
    ],
    beams: [
      { pts: [0, 0, 120, 0, 300, 240, 120, 240], color: "#fff0c0", top: 0.08, bottom: 0.0, tods: ["morning"], motes: 10 },
      { pts: [0, 150, 480, 150, 480, 232, 0, 232], color: "#000000", top: 0, bottom: 0, tods: ["night", "evening"], motes: 22, moteColor: "#fee761" },
    ],
    spots: [
      { x: PX(2.85, 9.2), y: PY(1, 9.2), who: ["hugo"] },
      { x: PX(-2.0, 6.6), y: PY(1, 6.6), who: ["abe"], face: 1 },
      [196, 170], [300, 172, 1], [168, 196], [262, 190], [334, 202, -1], [236, 216], [404, 210, -1], [138, 214],
    ],
  }],
}
