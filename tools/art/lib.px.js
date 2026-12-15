// Shared helpers for Ticker Town's 2.5D locations (included by every file in locations/).
//
// Every room is drawn with a one-point perspective camera: world X right, Y down (the floor is
// Y = 1), Z into the screen. P(X, Y, Z) projects to screen pixels. Rooms are 480x252 (the game
// area under the HUD). Windows are left transparent so the engine can show the animated sky and
// skyline behind them.
//
// A location file sets globalThis.LAYOUT = { rooms: [...], layers: [...] } (see export.mjs).

use("endesga32")
pal({
  k: "#181425", n: "#262b44", s: "#3a4466", e: "#5a6988", y: "#8b9bb4", v: "#c0cbdc", w: "#ffffff",
  R: "#a22633", r: "#e43b44", o: "#f77622", a: "#feae34", Y: "#fee761",
  L: "#63c74d", G: "#3e8948", F: "#265c42", T: "#193c3e",
  B: "#124e89", b: "#0099db", c: "#2ce8f5",
  i: "#ead4aa", t: "#e4a672", d: "#b86f50", D: "#733e39", u: "#3e2731", C: "#d77643", x: "#be4a2f",
  f: "#e8b796", h: "#c28569", P: "#68386c", p: "#b55088", m: "#f6757a", M: "#ff0044",
})
ramps("knseyvw", "uDdti", "uxCoaY", "uRrm", "TFGL", "nBbc", "kPpm", "hf")

var W = 480, H = 252
var TODS = ["night", "morning", "day", "evening"]
var LIT = { night: true, morning: false, day: false, evening: true } // indoor lamps switched on

// ------------------------------------------------------------------ camera

var CAM = { vx: 240, vy: 118, f: 480 }
function cam(vx, vy, f) { CAM = { vx: vx, vy: vy, f: f } }
function P(X, Y, Z) { return [Math.round(CAM.vx + CAM.f * X / Z), Math.round(CAM.vy + CAM.f * Y / Z)] }
function PX(X, Z) { return Math.round(CAM.vx + CAM.f * X / Z) }
function PY(Y, Z) { return Math.round(CAM.vy + CAM.f * Y / Z) }
/** Flatten a list of [x, y] points into a poly() vertex list. */
function pts() { var o = []; for (var i = 0; i < arguments.length; i++) o.push(arguments[i][0], arguments[i][1]); return o }
/** Depth of the floor at a screen y (inverse of PY with Y = 1). */
function floorZ(sy) { return CAM.f / (sy - CAM.vy) }

// ------------------------------------------------------------------ room shell

/**
 * Room box: back wall at Z = zb spanning X in [x0, x1], floor at Y = 1, ceiling at Y = yc.
 * Returns the screen-space corners of the back wall and draw helpers.
 */
function Room(o) {
  var R = { x0: o.x0, x1: o.x1, zb: o.zb, yc: o.yc, zf: o.zf || 2.4 }
  R.bl = P(R.x0, 1, R.zb); R.br = P(R.x1, 1, R.zb); R.tl = P(R.x0, R.yc, R.zb); R.tr = P(R.x1, R.yc, R.zb)
  R.back = [R.tl[0], R.tl[1], R.br[0] - R.tl[0], R.br[1] - R.tl[1]]
  R.floor = pts(R.bl, R.br, P(R.x1, 1, R.zf), P(R.x0, 1, R.zf))
  R.left = pts(R.tl, R.bl, P(R.x0, 1, R.zf), P(R.x0, R.yc, R.zf))
  R.right = pts(R.tr, R.br, P(R.x1, 1, R.zf), P(R.x1, R.yc, R.zf))
  R.ceil = pts(R.tl, R.tr, P(R.x1, R.yc, R.zf), P(R.x0, R.yc, R.zf))
  return R
}

/** Floor boards / tiles in perspective: lines toward the vanishing point plus depth rows. */
function floorLines(R, o) {
  return (c) => {
    var cols = o.cols || 14, rows = o.rows || [], col = o.col
    for (var i = 0; i <= cols; i++) {
      var X = R.x0 + (R.x1 - R.x0) * i / cols
      var a = P(X, 1, R.zb), b = P(X, 1, R.zf)
      c.line(a[0], a[1], b[0], b[1], col)
    }
    if (o.wide) for (var X2 = R.x0 - o.wide; X2 < R.x0; X2 += (R.x1 - R.x0) / cols) { var a2 = P(X2, 1, R.zb), b2 = P(X2, 1, R.zf); c.line(a2[0], a2[1], b2[0], b2[1], col) }
    if (o.wide) for (var X3 = R.x1 + (R.x1 - R.x0) / cols; X3 <= R.x1 + o.wide; X3 += (R.x1 - R.x0) / cols) { var a3 = P(X3, 1, R.zb), b3 = P(X3, 1, R.zf); c.line(a3[0], a3[1], b3[0], b3[1], col) }
    for (var z = R.zb - (o.step || 1); z > R.zf; z -= (o.step || 1)) { var y = PY(1, z); c.hline(0, y, W, o.rowCol || col) }
  }
}

/** Checkerboard / alternating tiles on the floor (each tile a perspective quad). */
function floorTiles(R, n, step, c1, c2) {
  return (c) => {
    var j = 0
    for (var z = R.zb; z > R.zf + 0.01; z -= step, j++) {
      var z2 = Math.max(R.zf, z - step)
      for (var i = -4; i < n + 4; i++) {
        var X0 = R.x0 + (R.x1 - R.x0) * i / n, X1 = R.x0 + (R.x1 - R.x0) * (i + 1) / n
        c.poly(pts(P(X0, 1, z), P(X1, 1, z), P(X1, 1, z2), P(X0, 1, z2)), (i + j) % 2 ? c1 : c2)
      }
    }
  }
}

/** A rectangle on the back wall (screen coords) is just rect(); on a side wall use sideQuad. */
function sideQuad(R, side, z0, z1, y0, y1) {
  var X = side === "L" ? R.x0 : R.x1
  return pts(P(X, y0, z0), P(X, y0, z1), P(X, y1, z1), P(X, y1, z0))
}

// ------------------------------------------------------------------ furniture in 3/4

/**
 * Axis-aligned box in world space, drawn with its visible faces: front (Z = z0), top (Y = yt) and
 * the side that faces the centre of the room. cols = { top, front, side, edge? }.
 */
function box3(X0, X1, z0, z1, yt, yb, cols) {
  return (c) => {
    if (X1 < 0) c.poly(pts(P(X1, yt, z0), P(X1, yt, z1), P(X1, yb, z1), P(X1, yb, z0)), cols.side)
    else if (X0 > 0) c.poly(pts(P(X0, yt, z0), P(X0, yt, z1), P(X0, yb, z1), P(X0, yb, z0)), cols.side)
    if (yt > 0 || true) c.poly(pts(P(X0, yt, z0), P(X1, yt, z0), P(X1, yt, z1), P(X0, yt, z1)), cols.top)
    var a = P(X0, yt, z0), b = P(X1, yb, z0)
    c.rect(a[0], a[1], b[0] - a[0], b[1] - a[1], cols.front)
    if (cols.edge) { c.hline(a[0], a[1], b[0] - a[0], cols.edge) }
  }
}

/** Table: a thin top slab on legs. */
function table3(X0, X1, z0, z1, yt, cols) {
  return (c) => {
    var leg = (X, Z) => { var a = P(X, yt + 0.06, Z), b = P(X, 1, Z); c.line(a[0], a[1], b[0], b[1], cols.leg, 2) }
    leg(X0 + 0.08, z1 - 0.08); leg(X1 - 0.08, z1 - 0.08); leg(X0 + 0.08, z0 + 0.08); leg(X1 - 0.08, z0 + 0.08)
    box3(X0, X1, z0, z1, yt, yt + 0.08, cols)(c)
  }
}

/** A horizontal circle (radius r, height Y, centred on X, Z) projected by the camera: polygon points. */
function discPts(X, Y, Z, r, n) {
  n = n || 32
  var o = []
  for (var k = 0; k < n; k++) { var a = k / n * Math.PI * 2, p = P(X + Math.cos(a) * r, Y, Z + Math.sin(a) * r); o.push(p[0], p[1]) }
  return o
}

/**
 * Round café table on a single pedestal. The top is the real projection of a disc, so it is as
 * foreshortened as the floor tiles around it (seen from eye height a table top is a thin oval).
 */
function roundTable(X, Z, r, yt, cols) {
  return (c) => {
    var top = P(X, yt, Z), base = P(X, 1, Z)
    c.poly(discPts(X, 1, Z, r * 0.42), cols.leg)                       // foot on the floor
    c.line(top[0], top[1] + 2, base[0], base[1], cols.leg, 2)         // pedestal
    c.poly(discPts(X, yt + 0.05, Z, r), cols.edge || cols.side)        // the rim gives the top thickness
    c.poly(discPts(X, yt, Z, r), cols.top)
    var l = P(X - r * 0.8, yt, Z - r * 0.6), q = P(X + r * 0.2, yt, Z - r * 0.98)
    c.line(l[0], l[1], q[0], q[1], cols.hi || cols.top)                // light on the near edge
  }
}

/**
 * Bentwood café chair at floor point (X, Z): thin legs, seat, and an open back (posts and rails)
 * so people behind it still show through. facing "away" puts the back behind the seat (someone
 * sitting would face the camera); "toward" puts it nearest the camera.
 */
function chair3(X, Z, cols, facing) {
  return (c) => {
    var s = 0.17, seat = 0.69, top = 0.4
    var wood = cols.back || cols.seat, hi = cols.hi || "d", leg = cols.leg || wood
    var bz = facing === "away" ? Z - s : Z + s
    var post = (dx, z, y0) => { var a = P(X + dx, y0, z), b = P(X + dx, 1, z); c.line(a[0], a[1], b[0], b[1], leg) }
    var back = () => {
      var a = P(X - s, top, bz), b = P(X + s, top, bz), m = P(X - s, seat, bz)
      c.line(a[0], a[1], m[0], m[1], wood); c.line(b[0], b[1], b[0], m[1], wood)
      c.rect(a[0], a[1], b[0] - a[0] + 1, 2, wood); c.hline(a[0] + 1, a[1], b[0] - a[0] - 1, hi)
      var mid = PY((top + seat) / 2 - 0.04, bz); c.hline(a[0], mid, b[0] - a[0] + 1, wood)
    }
    if (facing === "away") back()
    post(-s, Z - s, seat); post(s, Z - s, seat)
    // seat: top face plus a 1px front edge
    var q = pts(P(X - s, seat, Z - s), P(X + s, seat, Z - s), P(X + s, seat, Z + s), P(X - s, seat, Z + s))
    c.poly(q, cols.seat)
    var f0 = P(X - s, seat, Z + s), f1 = P(X + s, seat, Z + s)
    c.rect(f0[0], f0[1], f1[0] - f0[0] + 1, 2, wood); c.hline(f0[0], f0[1], f1[0] - f0[0] + 1, hi)
    post(-s, Z + s, seat); post(s, Z + s, seat)
    if (facing !== "away") back()
  }
}

/** Stool: round seat on a single post with a foot ring. */
function stool3(X, Z, cols) {
  return (c) => {
    var seat = P(X, 0.62, Z), base = P(X, 1, Z), r = Math.round(CAM.f * 0.17 / Z)
    c.line(seat[0], seat[1], base[0], base[1], cols.leg, 2)
    c.ellipse(base[0], base[1], Math.round(r * 0.7), 1, cols.leg)
    var ring = PY(0.84, Z); c.hline(seat[0] - Math.round(r * 0.6), ring, Math.round(r * 1.2) + 1, cols.leg)
    c.ellipse(seat[0], seat[1] + 2, r, 2, cols.edge || cols.leg)
    c.ellipse(seat[0], seat[1], r, 2, cols.seat)
  }
}

// ------------------------------------------------------------------ seating

/**
 * Upholstered armchair facing the camera at X0..X1, front at z0. o = { body, dark, hi, cushion, leg }
 */
function armchair(X0, X1, z0, o) {
  return (c) => {
    const z1 = z0 + 0.55, arm = (X1 - X0) * 0.2
    // back
    const b0 = P(X0, 0.3, z1 - 0.08), b1 = P(X1, 0.7, z1 - 0.08)
    c.rect(b0[0] + 1, b0[1] - 1, b1[0] - b0[0] - 2, 2, o.body)
    c.rect(b0[0], b0[1], b1[0] - b0[0], b1[1] - b0[1], o.body)
    c.rect(b0[0] + 2, b0[1] + 2, b1[0] - b0[0] - 4, b1[1] - b0[1] - 2, o.cushion)
    c.hline(b0[0] + 2, b0[1], b1[0] - b0[0] - 4, o.hi)
    // seat
    box3(X0 + arm, X1 - arm, z0 + 0.05, z1, 0.66, 0.78, { top: o.cushion, front: o.body, side: o.dark })(c)
    const s0 = P(X0 + arm, 0.66, z0 + 0.05), s1 = P(X1 - arm, 0.66, z0 + 0.05)
    c.hline(s0[0], s0[1], s1[0] - s0[0], o.hi)
    // arms with rounded tops
    for (const [a0, a1] of [[X0, X0 + arm], [X1 - arm, X1]]) {
      box3(a0, a1, z0, z1, 0.52, 0.86, { top: o.body, front: o.body, side: o.dark })(c)
      const t0 = P(a0, 0.52, z0), t1 = P(a1, 0.52, z0)
      c.rect(t0[0], t0[1] - 1, t1[0] - t0[0], 2, o.hi); c.px(t0[0], t0[1] - 1, o.body); c.px(t1[0] - 1, t0[1] - 1, o.body)
      c.vline(t1[0] - 1, t0[1] + 1, PY(0.86, z0) - t0[1] - 1, o.dark)
    }
    // short legs
    for (const X of [X0 + 0.04, X1 - 0.08]) { const l = P(X, 0.86, z0), f = P(X, 1, z0); c.rect(l[0], l[1], 2, f[1] - l[1], o.leg) }
    // a throw cushion
    const m = P((X0 + X1) / 2, 0.55, z0 + 0.3)
    c.rect(m[0] - 5, m[1] - 6, 10, 8, o.pillow || "a"); c.hline(m[0] - 4, m[1] - 6, 8, "w")
  }
}

// ------------------------------------------------------------------ plants

/**
 * One leaf from (x, y) pointing at angle `ang` (radians, 0 = right, -PI/2 = up), `len` long and
 * `wid` wide at its widest. Lit from the upper left: the far half is shaded, a vein runs down the
 * middle and the near edge catches a highlight.
 */
function leaf(c, x, y, ang, len, wid, cols) {
  cols = cols || {}
  var fill = cols.fill || "G", shade = cols.shade || "F", hi = cols.hi || "L"
  var dx = Math.cos(ang), dy = Math.sin(ang), nx = -dy, ny = dx
  var left = [], right = [], N = 10
  for (var i = 0; i <= N; i++) {
    var t = i / N, w = wid * Math.pow(Math.sin(Math.PI * Math.min(1, t * 1.08)), 0.9) / 2
    var cx = x + dx * len * t, cy = y + dy * len * t
    left.push([cx + nx * w, cy + ny * w]); right.push([cx - nx * w, cy - ny * w])
  }
  var mid = []
  for (var j = 0; j <= N; j++) mid.push([x + dx * len * j / N, y + dy * len * j / N])
  var rnd = (p) => [Math.round(p[0]), Math.round(p[1])]
  var lit = ny < 0 ? left : right, dark = ny < 0 ? right : left
  c.poly(pts.apply(null, lit.concat(mid.slice().reverse()).map(rnd)), fill)
  c.poly(pts.apply(null, dark.concat(mid.slice().reverse()).map(rnd)), shade)
  for (var k = 1; k < N; k++) { var a = rnd(mid[k]), b = rnd(mid[k + 1]); c.line(a[0], a[1], b[0], b[1], shade) }
  for (var m = 2; m < N - 2; m += 2) { var p2 = rnd(lit[m]); c.px(p2[0], p2[1], hi) }
}

/** Fiddle-leaf fig in a pot: pot base at screen (x, y), about `h` pixels tall. */
function fig(x, y, h, pot) {
  return (c) => {
    var r = c.rng(x * 7 + y)
    var trunkTop = y - h * 0.82
    c.line(x, y - 10, x - 1, trunkTop, "D", 2)
    c.line(x - 1, y - h * 0.5, x - 8, y - h * 0.68, "D")
    c.line(x, y - h * 0.62, x + 7, y - h * 0.8, "D")
    var n = Math.round(h / 3.2)
    for (var k = 0; k < n; k++) {
      var t = k / n, side = k % 2 ? 1 : -1
      var sy = y - h * (0.38 + 0.6 * t) + r() * 4, sx = x + side * (2 + r() * 4) * (1 - t * 0.5)
      var ang = -Math.PI / 2 + side * (0.5 + r() * 0.7) * (1.1 - t * 0.6)
      var len = h * (0.2 + r() * 0.08) * (1 - t * 0.35), wid = len * 0.62
      leaf(c, sx, sy, ang, len, wid, { fill: r() < 0.5 ? "G" : "G", shade: "F", hi: "L" })
    }
    potShape(c, x, y, 9, 12, pot)
  }
}

/** Snake plant / sansevieria: upright blades. */
function snakePlant(x, y, h, pot) {
  return (c) => {
    var r = c.rng(x + y * 3)
    for (var k = 0; k < 9; k++) {
      var bx = x - 6 + k * 1.5 + r() * 1.5, lean = (k - 4) * 0.12 + (r() - 0.5) * 0.15
      leaf(c, bx, y - 9, -Math.PI / 2 + lean, h * (0.55 + r() * 0.45), 4 + r() * 2, { fill: k % 2 ? "G" : "F", shade: "F", hi: "L" })
    }
    potShape(c, x, y, 8, 10, pot)
  }
}

/** Tapered pot with a rim, base centred at (x, y). */
function potShape(c, x, y, rw, ph, pot) {
  pot = pot || "x"
  c.poly([x - rw, y - ph, x + rw, y - ph, x + rw - 2, y, x - rw + 2, y], pot)
  c.rect(x - rw - 1, y - ph - 2, rw * 2 + 3, 3, pot === "x" ? "C" : "v")
  c.hline(x - rw - 1, y - ph - 2, rw * 2 + 3, pot === "x" ? "o" : "w")
  c.poly([x + 2, y - ph + 1, x + rw, y - ph + 1, x + rw - 2, y, x + 2, y], pot === "x" ? "D" : "e")
  c.hline(x - rw + 2, y, rw * 2 - 3, "u")
}

// ------------------------------------------------------------------ windows (transparent panes)

/**
 * Screen boxes of every window drawn so far ([x0, y0, x1, y1]). pxl colors with alpha replace
 * pixels rather than blend, so translucency is only allowed on glass; the exporter warns about
 * see-through pixels anywhere else. Use blendPoly() for tints and reflections on solid surfaces.
 */
var GLASS = []

function insidePoly(p, x, y) {
  var c = false
  for (var i = 0, j = p.length / 2 - 1; i < p.length / 2; j = i++) {
    var xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1]
    if (((yi > y) !== (yj > y)) && (x < (xj - xi) * (y - yi) / (yj - yi) + xi)) c = !c
  }
  return c
}

/** Mix `hex` ("#rrggbb") into the opaque pixels inside polygon `poly` at strength a (0..1). */
function blendPoly(c, poly, hex, a) {
  var R = parseInt(hex.slice(1, 3), 16), G = parseInt(hex.slice(3, 5), 16), B = parseInt(hex.slice(5, 7), 16)
  var x0 = Infinity, y0 = Infinity, x1 = -Infinity, y1 = -Infinity
  for (var i = 0; i < poly.length; i += 2) { x0 = Math.min(x0, poly[i]); x1 = Math.max(x1, poly[i]); y0 = Math.min(y0, poly[i + 1]); y1 = Math.max(y1, poly[i + 1]) }
  var h2 = (v) => (v < 16 ? "0" : "") + v.toString(16)
  for (var y = Math.max(0, Math.floor(y0)); y < Math.min(c.h, Math.ceil(y1)); y++)
    for (var x = Math.max(0, Math.floor(x0)); x < Math.min(c.w, Math.ceil(x1)); x++) {
      if (!insidePoly(poly, x + 0.5, y + 0.5)) continue
      var col = c.get(x, y)
      if ((col & 255) !== 255) continue
      var r = col >>> 24, g = (col >>> 16) & 255, b = (col >>> 8) & 255
      c.px(x, y, "#" + h2(Math.round(r + (R - r) * a)) + h2(Math.round(g + (G - g) * a)) + h2(Math.round(b + (B - b) * a)))
    }
}

/**
 * Window on the back wall at screen rect (x, y, w, h). The panes are erased so the engine's sky
 * and skyline show through; a faint glass tint and reflection streaks keep it reading as glass.
 */
function windowHole(x, y, w, h, o) {
  o = o || {}
  var fr = o.frame || "u", cols = o.cols || 2, rows = o.rows || 2, t = o.t || 3
  return (c) => {
    GLASS.push([x, y, x + w, y + h])
    c.rect(x - t, y - t, w + 2 * t, h + 2 * t, fr)
    c.rect(x, y, w, h, "_")
    c.rect(x, y, w, h, o.tint || "#a8d8ff1c")
    // reflection streaks, kept inside the pane
    for (var k = 0; k < 3; k++) {
      var sx = x + 6 + k * Math.round(w / 3)
      for (var j = 0; j < h - 2; j++) { var px = Math.round(sx + j * 0.45); if (px + 1 < x + w) c.rect(px, y + h - 2 - j, 2, 1, "#ffffff22") }
    }
    for (var i = 1; i < cols; i++) c.rect(x + Math.round(w * i / cols) - 1, y, 2, h, fr)
    for (var j = 1; j < rows; j++) c.rect(x, y + Math.round(h * j / rows) - 1, w, 2, fr)
    if (o.sill) { c.rect(x - t - 3, y + h + t, w + 2 * t + 6, 3, o.sill); c.hline(x - t - 3, y + h + t, w + 2 * t + 6, o.sillHi || "t") }
  }
}

/** Window on a side wall (perspective quad), also transparent. */
function sideWindow(R, side, z0, z1, y0, y1, fr) {
  return (c) => {
    var X = side === "L" ? R.x0 : R.x1
    var g = 0.12, q = sideQuad(R, side, z0, z1, y0, y1)
    GLASS.push([Math.min(q[0], q[2], q[4], q[6]), Math.min(q[1], q[3], q[5], q[7]), Math.max(q[0], q[2], q[4], q[6]), Math.max(q[1], q[3], q[5], q[7])])
    c.poly(sideQuad(R, side, z0 + g, z1 - g, y0 - g, y1 + g), fr)
    c.poly(sideQuad(R, side, z0, z1, y0, y1), "_")
    c.poly(sideQuad(R, side, z0, z1, y0, y1), "#a8d8ff1c")
    var zm = (z0 + z1) / 2
    var a = P(X, y0, zm), b = P(X, y1, zm)
    c.line(a[0], a[1], b[0], b[1], fr, 2)
  }
}

// ------------------------------------------------------------------ small props (screen space)

sprite("_plant_s", { outline: "k" }, `
  ..L.L..
  .LGLGL.
  LGGLGGL
  .GFGFG.
  ..FGF..
  ..xCx..
  ..xxx..
  ...x...`)

/** Potted plant of a given height at a floor point (screen coords of the pot base). */
function plant(x, y, hgt, pot) {
  return (c) => {
    var leaves = ["F", "G", "L"]
    for (var k = 0; k < hgt * 2; k++) {
      var a = (k * 137.5) * Math.PI / 180, r = 2 + (k % 5) * 1.6 + hgt * 0.18
      var lx = x + Math.round(Math.cos(a) * r * 1.2), ly = y - 10 - Math.round(hgt * (0.4 + (k % 7) / 10)) + Math.round(Math.sin(a) * r * 0.6)
      c.ellipse(lx, ly, 3 + (k % 2), 2, leaves[k % 3])
    }
    c.rect(x - 6, y - 10, 13, 10, pot || "x")
    c.hline(x - 7, y - 10, 15, "C")
    c.rect(x - 5, y - 1, 11, 1, "u")
  }
}

/** Hanging pendant lamp from the ceiling at (x, top) down to y. */
function pendant(x, top, y, shade, lit) {
  return (c) => {
    c.vline(x, top, y - top, "k")
    c.poly([x - 7, y + 6, x - 3, y, x + 4, y, x + 8, y + 6], shade)
    c.hline(x - 6, y + 6, 14, lit ? "Y" : "y")
    if (lit) c.rect(x - 2, y + 6, 5, 2, "Y")
  }
}

/** Framed picture on a wall. */
function frame(x, y, w, h, fr, art) {
  return (c) => { c.rect(x - 2, y - 2, w + 4, h + 4, fr); c.rect(x, y, w, h, art || "i") }
}

/** A row of small things on a shelf (bottles, mugs, books). */
function shelfItems(x, y, w, kinds, seed) {
  return (c) => {
    var r = c.rng(seed || 1), px = x
    while (px < x + w - 4) {
      var k = kinds[Math.floor(r() * kinds.length)], hh = 4 + Math.floor(r() * 7), ww = 2 + Math.floor(r() * 3)
      c.rect(px, y - hh, ww, hh, k)
      c.px(px, y - hh, "w")
      px += ww + 1 + Math.floor(r() * 2)
    }
  }
}

/** A person-shaped silhouette (background crowd), feet at (x, y). */
function figure(x, y, body, skin, hgt) {
  return (c) => {
    var h2 = hgt || 30
    c.rect(x - 3, y - h2 + 7, 7, h2 - 13, body)
    c.rect(x - 3, y - 6, 3, 6, "k"); c.rect(x + 1, y - 6, 3, 6, "k")
    c.circ(x, y - h2 + 4, 3, skin)
  }
}

// ------------------------------------------------------------------ lighting presets

/** Lighting for an interior at a time of day. Lamps placed earlier light the room when it's dark. */
function indoor(tod, o) {
  o = o || {}
  var amb = { night: 0.34, morning: 0.78, day: 0.92, evening: 0.6 }[tod]
  var col = { night: "#8090c8", morning: "#ffd9b8", day: "#ffffff", evening: "#ffc8a0" }[tod]
  return lighting({ cell: 2, smooth: true, ambient: (o.amb && o.amb[tod]) || amb, ambientColor: col, emit: o.emit || "", block: 0.5 })
}

/** Lamp only when it's dark (evening/night). */
function lampOn(tod, x, y, r, color, power) {
  return LIT[tod] ? lamp(x, y, { r: r, color: color || "#ffcf8a", power: power || 1 }) : null
}

/** Remove nulls from item lists so conditional items can be written inline. */
function items() { var o = []; for (var i = 0; i < arguments.length; i++) { var a = arguments[i]; if (Array.isArray(a)) o.push.apply(o, a.filter(Boolean)); else if (a) o.push(a) } return o }

// ------------------------------------------------------------------ shared animations
// Defined in every project; the exporter only writes the ones a room uses.

/** A small flock crossing the sky (mover). */
anim("birds", { w: 28, h: 12, frames: 4, fps: 6 }, (c) => {
  const flock = [[3, 6], [11, 3], [17, 8], [24, 5]]
  flock.forEach(([x, y], i) => {
    const up = (c.frame + i) % 4 < 2
    c.px(x, y, "k"); c.px(x + 1, y, "k")
    if (up) { c.px(x - 1, y - 1, "k"); c.px(x + 2, y - 1, "k") } else { c.px(x - 1, y + 1, "k"); c.px(x + 2, y + 1, "k") }
  })
})

/** A plane's blinking lights at night (mover). */
anim("plane", { w: 7, h: 3, frames: 6, fps: 3 }, (c) => {
  c.hline(1, 1, 5, "s")
  if (c.frame % 3 === 0) c.px(0, 1, "r")
  if (c.frame % 2 === 0) c.px(6, 1, "w")
  if (c.frame === 3) c.px(3, 0, "M")
})

// ------------------------------------------------------------------ bar / shop fittings

/** A row of bottles standing on a shelf at (x, y) (y = shelf top), `w` wide. */
function bottles(c, x, y, w, seed) {
  var r = c.rng(seed || 3), px = x
  var glass = ["G", "F", "C", "a", "R", "B", "v", "T", "d", "P"]
  while (px < x + w - 5) {
    var col = glass[Math.floor(r() * glass.length)], kind = r()
    if (kind < 0.45) {        // wine / whisky: shoulder and neck
      var hh = 12 + Math.floor(r() * 4)
      c.rect(px, y - hh + 5, 4, hh - 5, col); c.rect(px + 1, y - hh, 2, 5, col); c.px(px + 1, y - hh, "k")
      c.vline(px, y - hh + 6, hh - 8, "w"); if (r() < 0.6) c.rect(px, y - 6, 4, 3, "i")
      px += 5
    } else if (kind < 0.75) { // squat liqueur
      c.rect(px, y - 8, 5, 8, col); c.rect(px + 1, y - 10, 3, 2, col); c.px(px + 2, y - 11, "k")
      c.vline(px, y - 7, 5, "w"); c.rect(px + 1, y - 5, 3, 2, "i")
      px += 6
    } else {                  // tall clear spirit
      var h2 = 14 + Math.floor(r() * 3)
      c.rect(px, y - h2 + 4, 3, h2 - 4, "v"); c.rect(px + 1, y - h2, 1, 4, "v"); c.px(px + 1, y - h2, "r")
      c.vline(px, y - h2 + 5, h2 - 7, "w")
      px += 4
    }
    px += Math.floor(r() * 2)
  }
}

/** Neon-tube lettering: a dark tube shadow under coloured tubes (draw after lighting, then glow). */
function neonText(c, x, y, str, col, scale, align) {
  var o = { scale: scale || 1, align: align || "l" }
  c.text(x + 1, y + 1, str, "k", o)
  c.text(x, y, str, col, o)
}

/** Round column standing on the floor at (X, Z): shaded shaft, fluting, base and capital. */
function column3(X, Z, r, yTop, cols) {
  return (c) => {
    var a = P(X - r, yTop, Z), b = P(X + r, 1, Z), w = b[0] - a[0]
    var base = P(X - r * 1.35, 0.86, Z), baseR = P(X + r * 1.35, 1, Z)
    c.rect(a[0], a[1], w, b[1] - a[1], cols.mid)
    c.rect(a[0], a[1], Math.max(1, Math.round(w * 0.22)), b[1] - a[1], cols.hi)
    c.rect(a[0] + Math.round(w * 0.7), a[1], w - Math.round(w * 0.7), b[1] - a[1], cols.dark)
    for (var k = 1; k < 5; k++) c.vline(a[0] + Math.round(w * k / 5), a[1], b[1] - a[1], cols.line || cols.dark)
    c.rect(base[0], base[1], baseR[0] - base[0], baseR[1] - base[1], cols.mid)
    c.hline(base[0], base[1], baseR[0] - base[0], cols.hi)
    c.rect(base[0], baseR[1] - 2, baseR[0] - base[0], 2, cols.dark)
    if (cols.capital !== false) {
      var cap = P(X - r * 1.3, yTop, Z), capR = P(X + r * 1.3, yTop + 0.1, Z)
      c.rect(cap[0], cap[1], capR[0] - cap[0], capR[1] - cap[1], cols.mid); c.hline(cap[0], capR[1] - 1, capR[0] - cap[0], cols.dark)
    }
  }
}

anim("candle", { w: 3, h: 5, frames: 6, fps: 7 }, (c) => {
  const sway = [0, 0, 1, 0, -1, 0][c.frame]
  c.px(1 + sway, 0, c.frame % 3 === 0 ? "w" : "Y"); c.px(1, 1, "Y"); c.px(1, 2, "o"); c.px(0, 2, c.frame % 2 ? "a" : "."); c.px(1, 3, "a")
})

anim("sparkle", { w: 30, h: 14, frames: 10, fps: 5 }, (c) => {
  const pts2 = [[2, 9], [8, 12], [14, 10], [20, 12], [27, 9], [11, 4], [19, 5]]
  pts2.forEach(([x, y], i) => {
    if ((i * 3 + c.frame) % 5 === 0) { c.px(x, y, "w"); c.px(x - 1, y, "#ffffffa0"); c.px(x + 1, y, "#ffffffa0"); c.px(x, y - 1, "#ffffffa0"); c.px(x, y + 1, "#ffffffa0") }
  })
})

/** Daylight for outdoor scenes: no lamps by day, lamps take over after dark. */
function outdoor(tod, o) {
  o = o || {}
  var amb = { night: 0.36, morning: 0.86, day: 1, evening: 0.7 }[tod]
  var col = { night: "#7080c0", morning: "#ffd9b8", day: "#ffffff", evening: "#ffb890" }[tod]
  return lighting({ cell: 2, smooth: true, ambient: (o.amb && o.amb[tod]) || amb, ambientColor: col, emit: o.emit || "", block: 0.5 })
}

/** A leafy tree: trunk base at (x, y), canopy roughly `h` tall. */
function tree(x, y, h, seed, cols) {
  cols = cols || {}
  return (c) => {
    var r = c.rng(seed || 1), trunk = cols.trunk || "D", g = cols.leaves || ["F", "G", "L"]
    var tw = Math.max(3, Math.round(h * 0.08))
    c.rect(x - Math.floor(tw / 2), y - h * 0.55, tw, h * 0.55, trunk)
    c.vline(x - Math.floor(tw / 2), y - h * 0.55, h * 0.55, "u")
    c.line(x, y - h * 0.45, x - h * 0.18, y - h * 0.68, trunk, 2); c.line(x, y - h * 0.5, x + h * 0.2, y - h * 0.72, trunk, 2)
    var cx = x, cy = y - h * 0.72, R = h * 0.36
    var blobs = []
    for (var k = 0; k < 16; k++) {
      var a = r() * Math.PI * 2, d = Math.sqrt(r()) * R
      blobs.push([cx + Math.cos(a) * d * 1.1, cy + Math.sin(a) * d * 0.8, R * (0.32 + r() * 0.25)])
    }
    blobs.sort(function (p, q) { return p[1] - q[1] })
    for (var i = 0; i < blobs.length; i++) { var b = blobs[i]; c.ellipse(Math.round(b[0]), Math.round(b[1] + 2), Math.round(b[2]), Math.round(b[2] * 0.85), g[0]) }
    for (var j = 0; j < blobs.length; j++) { var b2 = blobs[j]; c.ellipse(Math.round(b2[0] - 1), Math.round(b2[1]), Math.round(b2[2] * 0.85), Math.round(b2[2] * 0.7), g[1]) }
    for (var m = 0; m < blobs.length; m++) { var b3 = blobs[m]; if (b3[1] < cy + R * 0.2) c.ellipse(Math.round(b3[0] - b3[2] * 0.3), Math.round(b3[1] - b3[2] * 0.3), Math.round(b3[2] * 0.4), Math.round(b3[2] * 0.3), g[2]) }
    for (var n = 0; n < 30; n++) { var px = Math.round(cx + (r() - 0.5) * R * 2), py = Math.round(cy + (r() - 0.5) * R * 1.4); if (c.is(px, py, g[1])) c.px(px, py, g[2]) }
  }
}

anim("steam", { w: 9, h: 14, frames: 8, fps: 8 }, (c) => {
  const k = c.phase * Math.PI * 2
  for (let i = 0; i < 4; i++) {
    const y = 13 - ((c.frame * 2 + i * 4) % 14)
    const x = 4 + Math.round(Math.sin(k + i) * 2)
    c.px(x, y, i % 2 ? "#ffffffa0" : "#ffffff70"); if (i % 2) c.px(x + 1, y, "#ffffff60")
  }
})

/** A monitor full of scrolling code (office screens). */
anim("screen_code", { w: 22, h: 14, frames: 8, fps: 3 }, (c) => {
  c.rect(0, 0, 22, 14, "n")
  const cols = ["c", "L", "a", "v", "p", "c"]
  for (let k = 0; k < 6; k++) {
    const line = (k + c.frame) % 9, ind = (line * 3) % 7, len = 4 + (line * 5) % 11
    if (line % 4 !== 3) c.rect(2 + ind, 1 + k * 2, Math.min(len, 18 - ind), 1, cols[line % cols.length])
  }
  if (c.frame % 2) c.rect(2 + ((c.frame * 3) % 12), 12, 2, 1, "w")
})

/** A monitor with a live-looking chart (office screens). */
anim("screen_chart", { w: 22, h: 14, frames: 8, fps: 3 }, (c) => {
  c.rect(0, 0, 22, 14, "T")
  let y = 8
  for (let x = 1; x < 21; x++) {
    y += ((x * 7 + c.frame * 3) % 5) - 2
    y = Math.max(2, Math.min(12, y))
    c.px(x, y, x > 17 ? "Y" : "L")
  }
  c.rect(1, 1, 6, 1, "c")
})
