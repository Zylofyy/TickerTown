// Dividend, Uncle Walt's orange tabby. Every pose is drawn from shaded volumes at four sizes, so
// the game can pick the one that matches how far back in the room the cat is:
//   cat_<pose>_<size>   pose: walk, sit, groom, eat, sleep, leap   size: 0 (far) .. 3 (near)
// All poses face right; the game mirrors them. Feet (or belly) sit on the bottom row.

var CAT_LENGTHS = [18, 23, 29, 36]
var CAT_POSES = { walk: [6, 10], sit: [10, 5], groom: [6, 6], eat: [4, 4], sleep: [4, 2], leap: [2, 6] }
var CAT = { deep: "D", shade: "x", base: "o", light: "a", hi: "Y", white: "w", whiteShade: "v", nose: "p", eye: "k", iris: "L" }

function catShaded(c, cx, cy, rx, ry) {
  // a lit volume: dark underside, body colour, warm highlight up and to the left
  c.ellipse(Math.round(cx), Math.round(cy + ry * 0.18), Math.round(rx), Math.round(ry), CAT.shade)
  c.ellipse(Math.round(cx - rx * 0.06), Math.round(cy - ry * 0.12), Math.max(1, Math.round(rx * 0.94)), Math.max(1, Math.round(ry * 0.84)), CAT.base)
  if (rx > 2.5) c.ellipse(Math.round(cx - rx * 0.32), Math.round(cy - ry * 0.48), Math.max(1, Math.round(rx * 0.45)), Math.max(1, Math.round(ry * 0.3)), CAT.light)
}

function catLeg(c, x0, y0, x1, y1, k, near) {
  c.line(Math.round(x0), Math.round(y0), Math.round(x1), Math.round(y1), near ? CAT.base : CAT.shade, Math.max(1, Math.round(1.7 * k)))
  c.ellipse(Math.round(x1 + 0.4 * k), Math.round(y1), Math.max(1, Math.round(1.1 * k)), Math.max(1, Math.round(0.7 * k)), near ? CAT.white : CAT.whiteShade)
}

function catEars(c, hx, hy, k, ry) {
  c.poly([Math.round(hx - 3.6 * k), Math.round(hy - 1.6 * k), Math.round(hx - 2.6 * k), Math.round(hy - ry - 2.6 * k), Math.round(hx - 0.6 * k), Math.round(hy - ry + 0.2 * k)], CAT.base)
  c.poly([Math.round(hx + 0.4 * k), Math.round(hy - ry + 0.1 * k), Math.round(hx + 2.8 * k), Math.round(hy - ry - 2.5 * k), Math.round(hx + 3.6 * k), Math.round(hy - 1.6 * k)], CAT.base)
  if (k >= 1) { c.px(Math.round(hx - 2.4 * k), Math.round(hy - ry - 0.9 * k), CAT.nose); c.px(Math.round(hx + 2.4 * k), Math.round(hy - ry - 0.9 * k), CAT.nose) }
}

/** Side-on head (walking): muzzle forward, one eye. */
function catHeadSide(c, hx, hy, k, blink) {
  catShaded(c, hx, hy, 4.3 * k, 3.9 * k)
  catEars(c, hx - 0.4 * k, hy, k, 3.9 * k)
  c.ellipse(Math.round(hx + 3.4 * k), Math.round(hy + 1.2 * k), Math.max(1, Math.round(1.9 * k)), Math.max(1, Math.round(1.5 * k)), CAT.white)
  c.px(Math.round(hx + 5.2 * k), Math.round(hy + 0.4 * k), CAT.nose)
  const ex = Math.round(hx + 1.5 * k), ey = Math.round(hy - 0.6 * k)
  if (blink) c.px(ex, ey + 1, CAT.eye)
  else { c.px(ex, ey, CAT.iris); if (k >= 1.2) c.px(ex, ey + 1, CAT.eye) }
  for (let i = 0; i < 2; i++) c.px(Math.round(hx - 2 * k + i * 1.4 * k), Math.round(hy - 3.2 * k), CAT.shade)   // forehead stripes
}

/** Head turned to the viewer (sitting poses): two eyes, a pink nose, a white muzzle. */
function catHeadFront(c, hx, hy, k, blink, tilt) {
  catShaded(c, hx, hy, 4.6 * k, 4.0 * k)
  catEars(c, hx, hy, k, 4.0 * k)
  c.ellipse(Math.round(hx + 0.5 * k), Math.round(hy + 1.9 * k), Math.max(1, Math.round(2.1 * k)), Math.max(1, Math.round(1.3 * k)), CAT.white)
  c.px(Math.round(hx + 0.5 * k), Math.round(hy + 1.1 * k), CAT.nose)
  const ey = Math.round(hy - 0.3 * k + (tilt || 0))
  for (const ex of [Math.round(hx - 1.7 * k), Math.round(hx + 2.4 * k)]) {
    if (blink) { c.px(ex, ey + 1, CAT.eye); c.px(ex + 1, ey + 1, CAT.eye) }
    else { c.px(ex, ey, CAT.iris); c.px(ex, ey + 1, CAT.eye); if (k >= 1.2) c.px(ex + 1, ey, CAT.iris) }
  }
  for (let i = -1; i <= 1; i++) c.px(Math.round(hx + i * 1.2 * k), Math.round(hy - 3.1 * k), CAT.shade)          // the tabby "M"
  if (k >= 1.2) { c.line(Math.round(hx + 2.8 * k), Math.round(hy + 2 * k), Math.round(hx + 5.6 * k), Math.round(hy + 1.6 * k), CAT.whiteShade); c.line(Math.round(hx - 1.8 * k), Math.round(hy + 2 * k), Math.round(hx - 4.6 * k), Math.round(hy + 1.6 * k), CAT.whiteShade) }
}

function catStripes(c, x0, x1, y, k, depth) {
  for (let x = x0; x < x1; x += 2.6 * k) c.line(Math.round(x), Math.round(y), Math.round(x - 0.6 * k), Math.round(y + depth * k), CAT.shade)
}

function catWalk(c, k, f, frames, leap) {
  const H = c.h, gy = H - 1, a = f / frames * Math.PI * 2
  const bob = leap ? -1.5 * k : Math.abs(Math.sin(a)) * 0.6 * k
  const by = gy - 9.6 * k - bob
  // tail, raised and swaying
  const sway = Math.sin(a) * 1.4 * k
  c.line(Math.round(6 * k), Math.round(by - 1 * k), Math.round(2.6 * k + sway * 0.5), Math.round(by - 5.5 * k), CAT.shade, Math.max(1, Math.round(1.8 * k)))
  c.line(Math.round(2.6 * k + sway * 0.5), Math.round(by - 5.5 * k), Math.round(2.2 * k + sway), Math.round(by - 9.4 * k), CAT.base, Math.max(1, Math.round(1.6 * k)))
  c.px(Math.round(2.2 * k + sway), Math.round(by - 9.6 * k), CAT.shade)
  // legs on the far side
  const legs = leap ? [[19, 26, 1.5, 0], [8, 1.5, 3.5, 0]] : [[19.6, 0, 0, Math.PI], [8.2, 0, 0, 0]]
  const foot = (hipX, ph) => [hipX + Math.sin(a + ph) * 2.2 * k, gy - Math.max(0, Math.cos(a + ph)) * 1.4 * k]
  if (leap) { catLeg(c, 19 * k, by + 2 * k, 26 * k, gy - 3 * k, k, false); catLeg(c, 8 * k, by + 2 * k, 2 * k, gy - 2 * k, k, false) }
  else for (const [hx, , , ph] of legs) { const [fx, fy] = foot(hx * k, ph); catLeg(c, hx * k, by + 2 * k, fx, fy, k, false) }
  // body: haunch, barrel, shoulder; white chest; stripes
  catShaded(c, 9.4 * k, by + 0.2 * k, 4.6 * k, 4.8 * k)
  catShaded(c, 15 * k, by, 8.4 * k, 4.5 * k)
  catShaded(c, 21 * k, by - 0.6 * k, 4.2 * k, 4.8 * k)
  c.ellipse(Math.round(23.6 * k), Math.round(by + 1.4 * k), Math.max(1, Math.round(1.7 * k)), Math.max(1, Math.round(2.6 * k)), CAT.white)
  catStripes(c, 9 * k, 21 * k, by - 4.2 * k, k, 2.4)
  // near legs
  if (leap) { catLeg(c, 21 * k, by + 2.4 * k, 28 * k, gy - 1.5 * k, k, true); catLeg(c, 10 * k, by + 2.4 * k, 3 * k, gy - 0.5 * k, k, true) }
  else for (const [hx, ph] of [[21.2, 0], [9.8, Math.PI]]) { const [fx, fy] = foot(hx * k, ph); catLeg(c, hx * k, by + 2.4 * k, fx, fy, k, true) }
  catHeadSide(c, 26.6 * k, by - 4.4 * k, k, false)
}

function catSit(c, k, f, frames, pose) {
  const gy = c.h - 1
  const twitch = Math.sin(f / frames * Math.PI * 2) * 1.2 * k
  // tail wrapped round the front paws, tip twitching
  c.line(Math.round(5 * k), Math.round(gy - 1.5 * k), Math.round(15 * k), Math.round(gy - 0.8 * k), CAT.shade, Math.max(1, Math.round(1.8 * k)))
  c.line(Math.round(15 * k), Math.round(gy - 0.8 * k), Math.round(18.6 * k + twitch * 0.4), Math.round(gy - 2.2 * k - Math.abs(twitch)), CAT.base, Math.max(1, Math.round(1.6 * k)))
  // haunch and chest
  catShaded(c, 9.4 * k, gy - 5.8 * k, 6 * k, 5.8 * k)
  catStripes(c, 6 * k, 13 * k, gy - 11 * k, k, 2.6)
  catShaded(c, 13 * k, gy - 9.8 * k, 4.6 * k, 6.8 * k)
  c.ellipse(Math.round(14.2 * k), Math.round(gy - 8.6 * k), Math.max(1, Math.round(2.3 * k)), Math.max(1, Math.round(4 * k)), CAT.white)
  // front legs (the near one raised to the mouth while grooming)
  const groomUp = pose === "groom" && f % 2 === 0
  catLeg(c, 12 * k, gy - 7 * k, 11.8 * k, gy - 0.6 * k, k, false)
  if (groomUp) catLeg(c, 15.4 * k, gy - 8 * k, 16.6 * k, gy - 14.2 * k, k, true)
  else catLeg(c, 15.2 * k, gy - 7 * k, 15.6 * k, gy - 0.6 * k, k, true)
  // head: upright, tilted to lick, or down in the bowl
  const blink = pose === "sit" && (f === 6 || f === 7)
  if (pose === "eat") catHeadFront(c, 17.4 * k, gy - 8.6 * k + (f % 2) * 0.8 * k, k, true, 1)
  else if (pose === "groom") { catHeadFront(c, 14.4 * k, gy - 16.2 * k + (groomUp ? 0.8 * k : 0), k, true, 0); if (groomUp) c.px(Math.round(16 * k), Math.round(gy - 14.6 * k), CAT.nose) }
  else catHeadFront(c, 14.2 * k, gy - 17 * k, k, blink, 0)
}

function catSleep(c, k, f) {
  const gy = c.h - 1, breathe = (f === 1 || f === 2) ? 0.5 * k : 0
  // curled up: a round body, the head tucked in on the right, the tail around the front
  catShaded(c, 11.6 * k, gy - 4.6 * k - breathe * 0.5, 10 * k, 4.6 * k + breathe)
  catStripes(c, 5 * k, 18 * k, gy - 9 * k - breathe, k, 2.2)
  c.line(Math.round(3.5 * k), Math.round(gy - 1.2 * k), Math.round(18 * k), Math.round(gy - 0.6 * k), CAT.shade, Math.max(1, Math.round(1.8 * k)))
  c.line(Math.round(18 * k), Math.round(gy - 0.6 * k), Math.round(21 * k), Math.round(gy - 2.4 * k), CAT.base, Math.max(1, Math.round(1.6 * k)))
  const hx = 18.6 * k, hy = gy - 5.2 * k
  catShaded(c, hx, hy, 3.8 * k, 3.2 * k)
  catEars(c, hx, hy, k * 0.85, 3.2 * k)
  c.line(Math.round(hx - 1.6 * k), Math.round(hy + 0.2 * k), Math.round(hx - 0.4 * k), Math.round(hy + 0.6 * k), CAT.eye)
  c.line(Math.round(hx + 1.2 * k), Math.round(hy + 0.2 * k), Math.round(hx + 2.4 * k), Math.round(hy + 0.6 * k), CAT.eye)
  c.ellipse(Math.round(hx + 0.6 * k), Math.round(hy + 1.8 * k), Math.max(1, Math.round(1.6 * k)), Math.max(1, Math.round(0.9 * k)), CAT.white)
  c.ellipse(Math.round(14.5 * k), Math.round(gy - 1.4 * k), Math.max(1, Math.round(1.2 * k)), Math.max(1, Math.round(0.8 * k)), CAT.white)   // a paw
}

CAT_LENGTHS.forEach((L, i) => {
  const k = L / 24
  const walkSize = { w: Math.ceil(33 * k) + 2, h: Math.ceil(21 * k) + 2 }
  const sitSize = { w: Math.ceil(22 * k) + 2, h: Math.ceil(23 * k) + 2 }
  const sleepSize = { w: Math.ceil(24 * k) + 2, h: Math.ceil(12 * k) + 2 }
  anim("cat_walk_" + i, { ...walkSize, frames: CAT_POSES.walk[0], fps: CAT_POSES.walk[1], outline: "u" }, (c) => catWalk(c, k, c.frame, c.frames, false))
  anim("cat_leap_" + i, { ...walkSize, frames: CAT_POSES.leap[0], fps: CAT_POSES.leap[1], outline: "u" }, (c) => catWalk(c, k, c.frame, c.frames, true))
  for (const pose of ["sit", "groom", "eat"])
    anim("cat_" + pose + "_" + i, { ...sitSize, frames: CAT_POSES[pose][0], fps: CAT_POSES[pose][1], outline: "u" }, (c) => catSit(c, k, c.frame, c.frames, pose))
  anim("cat_sleep_" + i, { ...sleepSize, frames: CAT_POSES.sleep[0], fps: CAT_POSES.sleep[1], outline: "u" }, (c) => catSleep(c, k, c.frame))
})

/** Every cat animation name, for the exporter. */
var CAT_ANIMS = []
CAT_LENGTHS.forEach((L, i) => Object.keys(CAT_POSES).forEach((p) => CAT_ANIMS.push("cat_" + p + "_" + i)))

/** A food and a water bowl on the floor (screen position of the pair's centre). */
function catBowls(x, y, k) {
  return (c) => {
    for (const [dx, fill] of [[-Math.round(6 * k), "C"], [Math.round(6 * k), "b"]]) {
      c.ellipse(x + dx, y, Math.round(4 * k), Math.max(1, Math.round(1.4 * k)), "r")
      c.ellipse(x + dx, y - 1, Math.round(3.4 * k), Math.max(1, Math.round(1.0 * k)), fill)
      c.hline(x + dx - Math.round(4 * k), y + 1, Math.round(8 * k) + 1, "R")
    }
  }
}
