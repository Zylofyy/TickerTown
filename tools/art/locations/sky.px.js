// Backdrop layers shared by every room with windows (and the park): the sky for each time of
// day, a wrapping cloud strip the engine scrolls, and a distant city skyline.
include("../lib.px.js")

var SKY = { night: "knnsB", morning: "BbbmtiY", day: "Bbbbcv", evening: "nPpmoa" }

for (const tod of TODS) {
  scene("sky_" + tod, { w: W, h: H },
    grad(0, 0, W, 190, SKY[tod], "v", 0.7),
    rect(0, 190, W, H - 190, SKY[tod].slice(-1)),
    (c) => {
      const r = c.rng(7)
      if (tod === "night") {
        for (let i = 0; i < 140; i++) c.px(Math.floor(r() * W), Math.floor(r() * 150), r() < 0.2 ? "w" : r() < 0.6 ? "v" : "y")
        c.circ(392, 34, 13, "v"); c.circ(396, 31, 12, "w"); c.circ(389, 38, 2, "v"); c.circ(399, 28, 1, "v")
      }
      if (tod === "evening") for (let i = 0; i < 18; i++) c.px(Math.floor(r() * W), Math.floor(r() * 40), "i")
      if (tod === "morning") { c.circ(96, 150, 16, "Y"); c.circ(96, 150, 12, "w") }
      if (tod === "evening") { c.circ(400, 152, 18, "o"); c.circ(400, 152, 13, "a") }
      if (tod === "day") { c.circ(80, 30, 9, "Y"); c.circ(80, 30, 6, "w") }
    },
    glow("Yaovw", { r: 12, strength: 0.3, where: { night: [394, 33, 15], morning: [96, 150, 18], day: [80, 30, 11], evening: [400, 152, 20] }[tod] }))

  // clouds: a 960 px strip that wraps
  const tone = {
    night: ["n", "s", "e"], morning: ["p", "m", "i"], day: ["y", "v", "w"], evening: ["P", "p", "m"],
  }[tod]
  scene("clouds_" + tod, { w: 960, h: 100 }, (c) => {
    const r = c.rng(11)
    for (let k = 0; k < 9; k++) {
      const cx = 40 + k * 106 + Math.floor(r() * 40), cy = 26 + Math.floor(r() * 50), s = 0.7 + r() * 0.8
      const puffs = []
      for (let j = 0; j < 7; j++) puffs.push([cx + Math.round((j - 3) * 9 * s + (r() - 0.5) * 6), cy - Math.round(Math.abs(j - 3) < 2 ? 7 * s : 2 * s), Math.round((7 + r() * 6) * s)])
      for (const [x, y, rr] of puffs) c.ellipse(x, y + 3, rr, Math.max(2, Math.round(rr * 0.55)), tone[0])
      for (const [x, y, rr] of puffs) c.ellipse(x, y, rr, Math.max(2, Math.round(rr * 0.5)), tone[1])
      for (const [x, y, rr] of puffs) c.ellipse(x - 2, y - 3, Math.round(rr * 0.6), Math.max(1, Math.round(rr * 0.3)), tone[2])
      c.rect(cx - Math.round(30 * s), cy + 4, Math.round(60 * s), 2, "_")
    }
  })

  // distant skyline: a 960 px strip, buildings with lit windows after dark
  const b = { night: ["k", "n"], morning: ["s", "e"], day: ["e", "y"], evening: ["P", "s"] }[tod]
  const lit = { night: 0.4, morning: 0.05, day: 0, evening: 0.25 }[tod]
  scene("city_" + tod, { w: 960, h: 140 }, (c) => {
    const r = c.rng(23)
    // far row
    for (let x = 0; x < 960;) {
      const w2 = 18 + Math.floor(r() * 30), h2 = 40 + Math.floor(r() * 70)
      c.rect(x, 140 - h2, w2, h2, b[1])
      x += w2 + Math.floor(r() * 4)
    }
    // near row with windows
    for (let x = -10; x < 960;) {
      const w2 = 24 + Math.floor(r() * 34), h2 = 26 + Math.floor(r() * 64)
      c.rect(x, 140 - h2, w2, h2, b[0])
      if (r() < 0.3) c.vline(x + Math.floor(w2 / 2), 140 - h2 - 8, 8, b[0])
      for (let wy = 140 - h2 + 4; wy < 136; wy += 5)
        for (let wx = x + 3; wx < x + w2 - 3; wx += 4)
          if (r() < lit) c.rect(wx, wy, 2, 2, r() < 0.7 ? "Y" : "a")
          else if (tod === "day" && r() < 0.5) c.rect(wx, wy, 2, 2, "v")
          else if (tod === "morning" && r() < 0.3) c.rect(wx, wy, 2, 2, "m")
      x += w2 + 2 + Math.floor(r() * 10)
    }
  })
}

globalThis.LAYOUT = {
  layers: [
    { name: "sky" },
    { name: "clouds", speed: 4, wrap: true },
    { name: "city", wrap: true },
  ],
}
