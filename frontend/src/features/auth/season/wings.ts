import { clamp, type Ctx, disc, line, linear, type Point, radial } from './paint';
import { type Scene, spaceBelowCard, type Stage } from './stage';

/** Điểm trên quỹ đạo tại thời điểm `t` và hướng đang bay. */
function heading(path: (t: number) => Point, t: number) {
  const [x, y] = path(t);
  const [nx, ny] = path(t + 0.03);
  return { x, y, angle: Math.atan2(ny - y, nx - x) };
}

/** Chim én nhìn ngang, mỏ hướng về +x, sải cánh khoảng 60; `flap` từ -1 (cụp) tới 1 (giương). */
function drawSwallow(g: Ctx, flap: number) {
  const wing = (rootX: number, reach: number, top: string, bottom: string) => {
    const tip = -reach * flap;
    g.fillStyle = linear(g, [0, 0, 0, tip || 1], [0, bottom], [1, top]);
    g.beginPath();
    g.moveTo(rootX + 7, -2);
    g.quadraticCurveTo(rootX + 5, tip * 0.62, rootX - 15, tip);
    g.quadraticCurveTo(rootX - 6, tip * 0.42, rootX - 8, 1);
    g.fill();
  };
  wing(5, 27, '#3a4a78', '#50639a');
  // Đuôi chẻ hai nhánh.
  g.fillStyle = '#1d2a52';
  g.fill(new Path2D('M-12-2Q-24-5-38-9Q-27-2-19 0Q-27 3-36 6Q-22 5-11 3Z'));
  g.fillStyle = linear(
    g,
    [0, -7, 0, 7],
    [0, '#2b3f7c'],
    [0.5, '#1f2d5c'],
    [0.56, '#fff'],
    [1, '#e8ecf5'],
  );
  g.fill(new Path2D('M-15-1C-8-7 8-8 15-6C20-5 22-2 21-0.5C17 4 4 8-5 6C-11 5-15 2-15-1Z'));
  disc(g, 17, 0.4, 3.6, 2.4, '#d9583a', 0.3);
  g.fillStyle = '#1a2038';
  g.fill(new Path2D('M20.5-3L26-1L20.5 0.2Z'));
  disc(g, 16.4, -3, 1.1, 1.1, '#fff');
  disc(g, 16.7, -3, 0.7, 0.7, '#10131f');
  wing(3, 32, '#16224a', '#33498c');
}

/** Ba con én lượn vòng số tám trên khoảng trời giữa cột chữ và cành đào. */
export function createSwallows(stage: Stage): NonNullable<Scene['sky']> {
  return (g, t) => {
    if (!stage.wide) return;
    const { height, textRight, card, scale } = stage;
    const z = clamp(scale, 0.7, 1.3);
    // Lượn từ sát cột chữ tới giữa thẻ, có lúc khuất sau cành đào.
    const from = textRight + 115 * z;
    const to = card.x + card.w * 0.6;
    for (const [phase, size, lift] of [
      [0, 1.25, 0],
      [0.55, 1, 0.03],
      [2.7, 0.85, -0.03],
    ] as const) {
      const path = (time: number): Point => {
        const a = time * 0.52 + phase;
        return [
          (from + to) / 2 + (Math.sin(a) * (to - from)) / 2,
          height * (0.215 + lift) + Math.sin(a * 2) * height * 0.075 + Math.sin(time * 1.7) * 5,
        ];
      };
      const { x, y, angle } = heading(path, t);
      // Vỗ vài nhịp rồi dang cánh lượn.
      const glide = clamp(Math.sin(t * 0.9 + phase * 3) * 1.6, 0, 1);
      const flap = Math.sin(t * 13 + phase * 5) * (1 - glide) + 0.62 * glide;
      g.save();
      g.globalAlpha = stage.fade(x, y);
      g.translate(x, y);
      g.rotate(angle);
      // Lúc quay đầu chim nghiêng mình, không lật ngửa.
      const roll = Math.cos(angle);
      g.scale(z * size, z * size * (Math.abs(roll) < 0.25 ? 0.25 * (roll < 0 ? -1 : 1) : roll));
      drawSwallow(g, flap);
      g.restore();
    }
  };
}

type Tint = readonly [inner: string, outer: string, rim: string, dots: string];
const TINTS: readonly Tint[] = [
  ['#ffe066', '#fab005', '#a65b00', '#fff9db'],
  ['#ffc078', '#f76707', '#5f2508', '#fff4e6'],
  ['#a5d8ff', '#4263eb', '#1b2a78', '#e7f5ff'],
  ['#fcc2d7', '#e64980', '#8a1a4a', '#fff0f6'],
];

/** Bướm nhìn từ trên, đầu hướng về +x; `open` là độ xoè cánh từ 0 tới 1. */
function drawButterfly(g: Ctx, open: number, [inner, outer, rim, dots]: Tint) {
  for (const side of [-1, 1]) {
    g.save();
    g.scale(1, side * open);
    g.lineWidth = 1.3;
    g.strokeStyle = rim;
    g.fillStyle = radial(g, [-2, 2, 1, -5, 8, 17], [0, inner], [1, outer]);
    const lower = new Path2D('M-1 1C-6 2-17 4-16 11C-15 18-6 16-3 9Z');
    g.fill(lower);
    g.stroke(lower);
    g.fillStyle = radial(g, [2, 2, 1, 6, 11, 20], [0, inner], [1, outer]);
    const upper = new Path2D('M3 1C6 5 12 12 13 19C13 24 2 22-2 14C-4 9-2 4 0 1Z');
    g.fill(upper);
    g.stroke(upper);
    disc(g, 9.6, 18.4, 1.5, 1.5, dots);
    disc(g, 5.4, 19, 1.1, 1.1, dots);
    disc(g, -12.4, 11.8, 1.4, 1.4, dots);
    g.restore();
  }
  disc(g, 0, 0, 7.5, 1.5, '#3b2417');
  disc(g, 7, 0, 1.9, 1.8, '#3b2417');
  g.strokeStyle = '#3b2417';
  g.lineWidth = 0.7;
  line(g, 8, -0.6, 13, -4.4);
  line(g, 8, 0.6, 13, 4.4);
}

/** Bướm bay la đà trên bãi cỏ và quanh cành mai; tránh đè lên chữ. */
export function createButterflies(stage: Stage): (g: Ctx, t: number) => void {
  return (g, t) => {
    if (!stage.wide) return;
    const { height, textRight, card, scale } = stage;
    const z = clamp(scale, 0.7, 1.3);
    const gap = card.x - textRight;
    const below = spaceBelowCard(stage);
    // Chỗ quen bay, biên độ, cỡ, màu.
    for (const [i, [x0, y0, rx, ry, size, tint]] of (
      [
        [textRight + gap * 0.42, height * 0.56, gap * 0.24, 54, 1.25, 0],
        [textRight + gap * 0.62, height - below * 0.42, gap * 0.26, 38, 1.1, 1],
        [textRight + gap * 0.2, height - below * 0.24, gap * 0.2, 20, 0.85, 2],
        [card.x + card.w * 0.22, height - below * 0.62, card.w * 0.13, 26, 1.1, 3],
        [card.x + card.w * 0.72, height - below * 0.66, card.w * 0.12, 24, 0.95, 2],
        [card.x + card.w * 0.5, height - below * 0.22, card.w * 0.15, 16, 0.8, 3],
      ] as const
    ).entries()) {
      const path = (time: number): Point => {
        const a = time * (0.42 + (i % 3) * 0.07) + i * 2.1;
        return [
          x0 + Math.sin(a) * rx + Math.sin(a * 2.7 + i) * rx * 0.3,
          y0 + Math.cos(a * 1.4) * ry * z + Math.sin(time * 5 + i) * 3.5,
        ];
      };
      const { x, y, angle } = heading(path, t);
      g.save();
      g.globalAlpha = stage.fade(x, y);
      g.translate(x, y);
      g.rotate(angle);
      g.scale(z * size, z * size);
      drawButterfly(g, 0.22 + 0.78 * Math.abs(Math.sin(t * (7 + (i % 3)) + i)), TINTS[tint]!);
      g.restore();
    }
  };
}
