import { paintTrunk, TRUNK_W } from './branch';
import {
  clamp,
  type Ctx,
  disc,
  FLAME,
  flamePetal,
  lerp,
  line,
  linear,
  type Point,
  random,
  settle,
  sheet,
  smooth,
  TAU,
} from './paint';
import { type Scene, spaceBelowCard, type Stage } from './stage';

const GRASS_H = 90;
const SKIN = '#f8cda8';
const SKIN_SHADE = '#eebc93';
const SKIN_FAR = '#e8b48c';
const OUTLINE = '#93a6c8';

/** Góc của đoạn trên và đoạn dưới; 0 là buông thẳng xuống. */
type Joint = Point;
interface Pose {
  time: number;
  lean: number;
  hop: number;
  head: number;
  happy: boolean;
  /** Nhìn thẳng ra trước thay vì nhìn ngang. */
  facing?: boolean;
  /** Bên gần trước, bên xa sau. */
  legs: readonly [Joint, Joint];
  arms: readonly [Joint, Joint];
}
interface Look {
  girl?: boolean;
  hair: string;
  shoes: string;
  bag?: string;
}

/** Học sinh áo trắng khăn quàng đỏ, có khớp tay chân; cao 100 đơn vị, gốc toạ độ ở chân. */
function drawPupil(g: Ctx, x: number, y: number, size: number, flip: 1 | -1, p: Pose, look: Look) {
  g.save();
  g.translate(x, y);
  g.scale(size * flip, size);
  disc(g, 1, 0, 18 - p.hop * 0.35, 3.4, `rgba(40,60,30,${0.24 - p.hop * 0.006})`);
  g.translate(0, -p.hop);
  g.lineCap = 'round';
  g.lineJoin = 'round';
  const hipY = -41;
  const neckX = Math.sin(p.lean) * 27;
  const neckY = hipY - Math.cos(p.lean) * 27;

  const leg = ([upper, lower]: Joint, far: boolean) => {
    const kx = Math.sin(upper) * 20;
    const ky = hipY + Math.cos(upper) * 20;
    const ex = kx + Math.sin(lower) * 19;
    const ey = ky + Math.cos(lower) * 19;
    if (look.girl) {
      g.strokeStyle = far ? SKIN_FAR : SKIN;
      g.lineWidth = 5.6;
      line(g, 0, hipY, kx, ky, ex, ey);
      g.strokeStyle = '#fff';
      g.lineWidth = 5.8;
      line(g, lerp(kx, ex, 0.66), lerp(ky, ey, 0.66), ex, ey);
    } else {
      g.strokeStyle = far ? '#223762' : '#2f4c8a';
      g.lineWidth = 8.8;
      line(g, 0, hipY, kx, ky, ex, ey);
    }
    g.save();
    g.translate(ex, ey);
    g.rotate(-lower * 0.8);
    disc(g, 3, 1.6, 6.8, 3.3, look.shoes);
    g.fillStyle = '#fff';
    g.fillRect(-3.4, 3.2, 12.6, 1.5);
    g.restore();
  };
  const arm = ([upper, lower]: Joint, far: boolean, shoulder: number) => {
    const x0 = neckX + shoulder;
    const y0 = neckY + 3;
    const kx = x0 + Math.sin(upper) * 13;
    const ky = y0 + Math.cos(upper) * 13;
    const ex = kx + Math.sin(lower) * 13;
    const ey = ky + Math.cos(lower) * 13;
    const skin = far ? SKIN_FAR : SKIN;
    g.strokeStyle = skin;
    g.lineWidth = 4.9;
    line(g, kx, ky, ex, ey);
    disc(g, ex, ey, 3.1, 3.1, skin);
    for (const [color, width] of [
      [OUTLINE, 8.6],
      [far ? '#e3eaf6' : '#fff', 7],
    ] as const) {
      g.strokeStyle = color;
      g.lineWidth = width;
      line(g, x0, y0, lerp(x0, kx, 0.92), lerp(y0, ky, 0.92));
    }
  };

  arm(p.arms[1], true, p.facing ? -7.5 : -3);
  leg(p.legs[1], true);
  if (look.bag) {
    g.save();
    g.translate(neckX / 2 - 10, (hipY + neckY) / 2 + 1);
    g.rotate(p.lean);
    g.fillStyle = look.bag;
    g.beginPath();
    g.roundRect(-7, -13, 13, 25, 5);
    g.fill();
    g.fillStyle = 'rgba(255,255,255,.28)';
    g.beginPath();
    g.roundRect(-5.6, 0, 8, 8.5, 2.4);
    g.fill();
    g.restore();
  }
  leg(p.legs[0], false);

  if (look.girl) {
    const sway = Math.sin(p.time * 7) * 1.6 + p.hop * 0.25;
    const hem = hipY + 15 - p.hop * 0.3;
    g.fillStyle = '#2b4680';
    g.beginPath();
    g.moveTo(-6.6, hipY - 3);
    g.lineTo(6.6, hipY - 3);
    g.lineTo(13 + sway, hem);
    g.quadraticCurveTo(0, hipY + 19, -13 - sway, hem);
    g.closePath();
    g.fill();
    g.strokeStyle = 'rgba(255,255,255,.25)';
    g.lineWidth = 0.9;
    for (const q of [-5, 0, 5]) line(g, q * 0.7, hipY - 1, q * 1.6, hipY + 15);
  }

  // Áo trắng, quai cặp, cổ và khăn quàng đỏ.
  const midY = (neckY + hipY) / 2;
  g.fillStyle = linear(g, [-9, 0, 10, 0], [0, '#d5dff0'], [0.5, '#fff'], [1, '#fff']);
  g.strokeStyle = OUTLINE;
  g.lineWidth = 0.95;
  g.beginPath();
  g.moveTo(neckX - 8.6, neckY + 1);
  g.quadraticCurveTo(neckX, neckY - 3.4, neckX + 8.6, neckY + 1);
  g.quadraticCurveTo(neckX + 8.4, midY, 7.4, hipY + 3);
  g.lineTo(-7.4, hipY + 3);
  g.quadraticCurveTo(neckX - 8.8, midY, neckX - 8.6, neckY + 1);
  g.closePath();
  g.fill();
  g.stroke();
  if (look.bag) {
    g.strokeStyle = look.bag;
    g.lineWidth = 2.4;
    g.beginPath();
    g.moveTo(neckX - 5, neckY);
    g.quadraticCurveTo(neckX + 1, neckY + 8, neckX - 6, neckY + 17);
    g.stroke();
  }
  g.strokeStyle = SKIN_SHADE;
  g.lineWidth = 5.4;
  line(g, neckX, neckY + 1, neckX + Math.sin(p.lean) * 5, neckY - 6);
  const flap = Math.sin(p.time * 6) * 2.2;
  g.save();
  g.translate(neckX, neckY);
  g.fillStyle = '#e03131';
  g.beginPath();
  for (const [sx, sy] of [
    [-6.4, -1.6],
    [7, -1.6],
    [3, 4.4],
    [7.4 + flap * 0.5, 13],
    [3.2, 11.6],
    [1.4, 6],
    [-1.2 - flap * 0.4, 13.4],
    [-2.6, 4],
  ] as const) {
    g.lineTo(sx, sy);
  }
  g.closePath();
  g.fill();
  g.restore();

  drawHead(g, neckX + Math.sin(p.lean) * 13 + (p.facing ? 0 : 1.4), neckY - 16.5, p, look);
  arm(p.arms[0], false, p.facing ? 7.5 : 1);
  g.restore();
}

function drawHead(g: Ctx, x: number, y: number, p: Pose, look: Look) {
  g.save();
  g.translate(x, y);
  g.rotate(p.lean * 0.7 + p.head);
  if (look.girl) {
    for (const side of p.facing ? [-1, 1] : [-1]) {
      g.save();
      g.translate(side * 11, 1);
      g.rotate(side * (-0.35 - p.hop * 0.05) + Math.sin(p.time * 8) * 0.12);
      g.fillStyle = look.hair;
      g.beginPath();
      g.moveTo(0, -4);
      g.bezierCurveTo(side * 11, -3, side * 10, 14, side * 3, 19);
      g.bezierCurveTo(side * 3, 11, -side, 7, 0, -4);
      g.fill();
      disc(g, side * 1.5, -2, 2.4, 2.4, '#ff6b9a');
      g.restore();
    }
  }
  disc(g, 0, 0, 12.6, 12.4, SKIN);
  if (!p.facing) disc(g, -5.4, 2.4, 2.3, 2.9, SKIN_SHADE);
  g.fillStyle = look.hair;
  g.beginPath();
  g.arc(0, -0.4, 13.5, Math.PI * (p.facing ? 0.98 : 0.86), Math.PI * (p.facing ? 2.02 : 1.97));
  if (look.girl) {
    g.quadraticCurveTo(10, -6, 3, -7.6);
    g.quadraticCurveTo(-3, -4, -9, -3.6);
    g.quadraticCurveTo(-11, 0, p.facing ? -12.6 : -10, p.facing ? 1 : 6);
  } else {
    g.quadraticCurveTo(10, -3.6, 8.4, -6.2);
    g.quadraticCurveTo(5.6, -2.6, 3.2, -6);
    g.quadraticCurveTo(0, -1.8, -3, -5);
    g.quadraticCurveTo(-5.6, -1, -7.4, -2);
    g.quadraticCurveTo(-7.6, 4, -11.4, 6);
  }
  g.closePath();
  g.fill();

  const [left, right] = p.facing ? ([-4.6, 4.6] as const) : ([2.6, 8.8] as const);
  const mouth = p.facing ? 0 : 5.8;
  for (const ex of [left, right]) {
    if (p.happy) {
      g.strokeStyle = '#33251d';
      g.lineWidth = 1.5;
      g.beginPath();
      g.arc(ex, 2.2, 2, Math.PI * 1.1, Math.PI * 1.9);
      g.stroke();
    } else {
      disc(g, ex, 1.6, 1.45, 2.15, '#2b1f1a');
      disc(g, ex + 0.5, 0.8, 0.5, 0.6, '#fff');
    }
  }
  disc(g, left - 1.6, 5.6, 2.2, 1.4, 'rgba(255,120,120,.42)');
  disc(g, right + 1.6, 5.6, 2.2, 1.4, 'rgba(255,120,120,.42)');
  g.fillStyle = '#a8322d';
  g.beginPath();
  g.arc(mouth, 5.6, 3.1, 0.08, Math.PI - 0.08);
  g.closePath();
  g.fill();
  disc(g, mouth, 7.7, 1.5, 0.8, '#ff8f8a');
  g.restore();
}

const FEATHERS = ['#ff6b9a', '#ffd43b', '#51cf66', '#4dabf7', '#ff922b', '#cc5de8', '#ffd43b'];
function drawShuttlecock(g: Ctx, x: number, y: number, size: number, turn: number) {
  g.save();
  g.translate(x, y);
  g.rotate(turn);
  g.scale(size, size);
  FEATHERS.forEach((color, i) => {
    g.save();
    g.rotate((i - 3) * 0.17);
    disc(g, 0, -9, 1.8, 7, color);
    g.restore();
  });
  disc(g, 0, 0, 4.2, 2, '#e03131');
  disc(g, 0, 1.4, 4.4, 1.7, '#a61e1e');
  g.restore();
}

/** Mùa hè: thân phượng ở mép phải; nền sáng thêm bãi cỏ và học sinh đá cầu, nhảy dây. */
export function createSchoolyard(stage: Stage): Scene {
  let trunk: HTMLCanvasElement | null = null;
  let grass: HTMLCanvasElement | null = null;
  let rise = (_x: number) => 0;

  const paintGrass = () => {
    const { width, textRight } = stage;
    const rnd = random(8);
    const [canvas, g] = sheet(width, GRASS_H, Math.min(devicePixelRatio, 2));
    for (const [lift, top, bottom, alpha] of [
      [10, '#d3e8a4', '#b4d67c', 0.55],
      [0, '#b9dc7d', '#86bb4c', 0.95],
    ] as const) {
      g.globalAlpha = alpha;
      g.fillStyle = linear(g, [0, GRASS_H - 44, 0, GRASS_H], [0, top], [1, bottom]);
      g.beginPath();
      g.moveTo(0, GRASS_H);
      for (let x = 0; x <= width; x += 6) {
        g.lineTo(x, GRASS_H - rise(x) - lift * smooth(textRight - 170, textRight + 90, x));
      }
      g.lineTo(width, GRASS_H);
      g.fill();
    }
    g.globalAlpha = 1;
    for (let i = 0; i < width / 4.2; i++) {
      const x = rnd.range(textRight + 10, width);
      const y = GRASS_H - rise(x) * rnd.range(0.55, 1.02);
      const blade = rnd.range(4, 10);
      g.strokeStyle = rnd.pick(['#7ab33f', '#94c957', '#69a336', '#a9d86e']);
      g.lineWidth = rnd.range(0.9, 1.6);
      g.lineCap = 'round';
      for (const q of [-0.5, 0, 0.45]) {
        g.beginPath();
        g.moveTo(x, y + 2);
        g.quadraticCurveTo(x + q * blade * 0.3, y - blade * 0.6, x + q * blade, y - blade);
        g.stroke();
      }
    }
    for (let i = 0; i < width / 46; i++) {
      const x = rnd.range(textRight + 30, width);
      const y = GRASS_H - rise(x) * rnd.range(0.2, 0.85);
      const size = rnd.range(7, 11);
      g.save();
      g.translate(x, y);
      g.scale(1, 0.5);
      g.rotate(rnd.range(0, TAU));
      g.scale(size, size);
      g.translate(0, 0.6);
      flamePetal(g, rnd.pick(FLAME));
      g.restore();
    }
    return settle(canvas);
  };

  /** Hai bạn đá cầu qua lại; mỗi lượt đi về hết `PERIOD` giây. */
  const drawKickers = (g: Ctx, t: number, size: number) => {
    const { card, height, textRight } = stage;
    const from = textRight + 22;
    const to = card.x - 6;
    if (to - from <= 150) return;
    const PERIOD = 2.5;
    const xa = from + 24 * size;
    const xb = to - 26 * size;
    const phase = (t / PERIOD) % 1;
    const kick = (at: number) => {
      const d = Math.abs(phase - at);
      return Math.exp(-(Math.min(d, 1 - d) ** 2) / 0.0042);
    };
    const pose = (k: number, shift: number): Pose => ({
      time: t + shift,
      lean: -0.04 - k * 0.17,
      hop: Math.abs(Math.sin(t * 4.4 + shift)) * 1.6 * (1 - k),
      head: -0.1 + 0.1 * Math.sin(t * 2.5 + shift),
      happy: k > 0.25,
      legs: [
        [0.1 + k * 1.02, 0.02 + k * 0.5],
        [-0.14 - k * 0.04, -0.22],
      ],
      arms: [
        [0.95 + 0.16 * Math.sin(t * 4 + shift) + k * 0.4, 1.75 + k * 0.5],
        [-0.8 - k * 0.45, -1.25 - k * 0.6],
      ],
    });
    const ya = height - rise(xa) + 3;
    const yb = height - rise(xb) + 3;
    drawPupil(g, xa, ya, size, 1, pose(kick(0), 0), {
      hair: '#2b1d16',
      shoes: '#e8590c',
      bag: '#f08c00',
    });
    drawPupil(g, xb, yb, size, -1, pose(kick(0.5), 2), { hair: '#1f1712', shoes: '#4f46e5' });

    const outbound = phase < 0.5;
    const k = (outbound ? phase : phase - 0.5) * 2;
    const footA: Point = [xa + 27 * size, ya - 21 * size];
    const footB: Point = [xb - 27 * size, yb - 21 * size];
    const [a, b] = outbound ? [footA, footB] : [footB, footA];
    const arc = Math.min(118 * size, height * 0.3);
    drawShuttlecock(
      g,
      lerp(a[0], b[0], k),
      lerp(a[1], b[1], k) - 4 * arc * k * (1 - k),
      size * 0.92,
      (outbound ? 1 : -1) * (k - 0.5) * 1.5,
    );
  };

  /** Bạn nữ nhảy dây dưới thẻ đăng nhập; thiếu chỗ thì ẩn thay vì thu nhỏ quá mức. */
  const drawSkipper = (g: Ctx, t: number, full: number) => {
    const { card, height } = stage;
    const x = card.x + card.w * 0.4;
    const y = height - rise(x) + 3;
    const size = Math.min(full, (spaceBelowCard(stage) - (height - y) - 16) / 132);
    if (size <= full * 0.55) return;
    const spin = (t * TAU) / 0.78;
    const c = Math.cos(spin);
    const hop = 11 * Math.max(0, c) ** 0.7;
    const rope = () => {
      const hands = -54 - hop;
      const reach = (c > 0 ? 53 + hop : 66) * 1.33 * c;
      g.save();
      g.translate(x, y);
      g.scale(size, size);
      g.strokeStyle = '#e8590c';
      g.lineWidth = 1.9;
      g.lineCap = 'round';
      g.beginPath();
      g.moveTo(-26, hands);
      g.bezierCurveTo(-42, hands + reach, 42, hands + reach, 26, hands);
      g.stroke();
      g.restore();
    };
    const inFront = Math.sin(spin) < 0;
    if (!inFront) rope();
    drawPupil(
      g,
      x,
      y,
      size,
      1,
      {
        time: t,
        lean: 0,
        hop,
        head: 0.05 * Math.sin(t * 4),
        happy: hop > 3,
        facing: true,
        legs: [
          [0.1, 0.03],
          [-0.1, -0.03],
        ],
        arms: [
          [0.5, 1.12],
          [-0.5, -1.12],
        ],
      },
      { girl: true, hair: '#3a241a', shoes: '#e64980' },
    );
    if (inFront) rope();
  };

  return {
    layout() {
      const { textRight, wide, dark, height, scale } = stage;
      trunk = wide ? paintTrunk(height, clamp(scale, 0.7, 1.3)) : null;
      const top = clamp(spaceBelowCard(stage) * 0.16, 14, 38);
      rise = (x) =>
        top * smooth(textRight - 170, textRight + 150, x) * (1 + 0.1 * Math.sin(x * 0.012));
      grass = wide && !dark ? paintGrass() : null;
    },
    ground(g, t) {
      const { width, height } = stage;
      if (grass) g.drawImage(grass, 0, height - GRASS_H, width, GRASS_H);
      if (trunk) g.drawImage(trunk, width - TRUNK_W, 0, TRUNK_W, height);
      if (!grass) return;
      const size = 1.34 * clamp(stage.scale, 0.72, 1.35);
      drawKickers(g, t, size);
      drawSkipper(g, t, size);
    },
  };
}
