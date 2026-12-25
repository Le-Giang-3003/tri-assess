import { paintTrunk, TRUNK_W } from './branch';
import { GRASS_H, type Meadow, paintGrass } from './grass';
import { clamp, type Ctx, disc, FLAME, flamePetal, lerp, type Point, smooth, TAU } from './paint';
import { drawPupil, type Pose } from './pupil';
import { type Scene, spaceBelowCard, type Stage } from './stage';

const MEADOW: Meadow = {
  layers: [
    ['#d3e8a4', '#b4d67c', 0.55],
    ['#b9dc7d', '#86bb4c', 0.95],
  ],
  blades: ['#7ab33f', '#94c957', '#69a336', '#a9d86e'],
  petal: flamePetal,
  petals: FLAME,
};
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

/** Ngày hè: thân phượng ở mép phải, bãi cỏ và học sinh đá cầu, nhảy dây. */
export function createSchoolyard(stage: Stage): Scene {
  let trunk: HTMLCanvasElement | null = null;
  let grass: HTMLCanvasElement | null = null;
  let rise = (_x: number) => 0;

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
      const { textRight, wide, height, scale } = stage;
      trunk = wide ? paintTrunk(height, clamp(scale, 0.7, 1.3)) : null;
      const top = clamp(spaceBelowCard(stage) * 0.16, 14, 38);
      rise = (x) =>
        top * smooth(textRight - 170, textRight + 150, x) * (1 + 0.1 * Math.sin(x * 0.012));
      grass = wide ? paintGrass(stage, rise, MEADOW) : null;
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
