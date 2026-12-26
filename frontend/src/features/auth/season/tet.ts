import { BRANCH_W } from './branch';
import { GRASS_H, type Meadow, paintGrass } from './grass';
import {
  clamp,
  type Ctx,
  disc,
  line,
  linear,
  PEACH,
  peachPetal,
  radial,
  settle,
  sheet,
  smooth,
  TAU,
} from './paint';
import { type Scene, spaceBelowCard, type Stage } from './stage';
import { createButterflies, createSwallows } from './wings';

const MEADOW: Meadow = {
  layers: [
    ['#e3f0bf', '#cbe39a', 0.6],
    ['#cfe79a', '#a5d06b', 0.95],
  ],
  blades: ['#8fc254', '#a7d46c', '#7db048', '#bfe38a'],
  petal: peachPetal,
  petals: PEACH,
};
const STRING_W = 126;
const STRING_H = 336;
/** Từng quả trong dây pháo, từ trên xuống: tâm x, tâm y, góc nghiêng (độ). */
const CRACKERS: readonly (readonly [number, number, number])[] = [
  [-19, 24, 44],
  [31, 29, -39],
  [-9, 52, 27],
  [18, 57, -13],
  [-37, 84, 33],
  [1, 98, 2],
  [-23, 127, 9],
  [24, 124, -16],
  [-6, 157, 28],
  [19, 178, -17],
  [2, 195, -1],
  [-23, 221, 20],
  [21, 235, -29],
  [-18, 259, 33],
  [9, 256, -17],
  [-10, 303, 7],
];
/** Bao lì xì treo ở đầu các nhánh đào: vị trí theo toạ độ tờ vẽ cành, độ dài dây, lệch nhịp. */
const ENVELOPES: readonly (readonly [number, number, number, number])[] = [
  [124, 154, 20, 0],
  [212, 204, 10, 1.7],
  [372, 224, 6, 3.1],
];

/** Dây pháo đỏ: các quả xếp so le quanh một sợi ngòi. */
function paintCrackers(): HTMLCanvasElement {
  const [canvas, g] = sheet(STRING_W, STRING_H, 3);
  g.translate(STRING_W / 2, 0);
  g.lineCap = 'round';
  g.strokeStyle = '#b9791f';
  g.lineWidth = 1.6;
  line(g, 0, 0, 2, 100, 0, 200, -8, 282);
  for (const [x, y, angle] of CRACKERS) {
    g.save();
    g.translate(x, y);
    g.rotate((angle * Math.PI) / 180);
    g.save();
    g.shadowColor = 'rgba(110,10,16,.35)';
    g.shadowBlur = 9;
    g.shadowOffsetY = 5;
    g.fillStyle = linear(
      g,
      [-10, 0, 10, 0],
      [0, '#c4121c'],
      [0.35, '#f5333a'],
      [0.6, '#e8202a'],
      [1, '#ad0f19'],
    );
    g.beginPath();
    g.roundRect(-10, -26, 20, 52, 4);
    g.fill();
    g.restore();
    disc(g, 0, -21.5, 7.6, 2.8, '#ff8a3d');
    disc(g, 0, -21.5, 4.6, 1.3, '#ffc078');
    g.fillStyle = '#ffd766';
    g.fillRect(-10, 16, 20, 2);
    g.restore();
  }
  return settle(canvas);
}

/** Đầu ngòi đang cháy: hoa lửa toé quanh và xác pháo đỏ rơi lả tả. */
function drawBurningEnd(g: Ctx, t: number) {
  for (let i = 0; i < 11; i++) {
    const k = (t * 0.42 + i / 11) % 1;
    const side = Math.sin(i * 2.4);
    g.save();
    g.globalAlpha = 1 - k ** 3;
    g.translate(side * (8 + 34 * k) + Math.sin(t * 2.6 + i) * 4, 8 - 16 * k + 118 * k * k);
    g.rotate(t * (2 + (i % 3)) + i);
    g.scale(1, Math.cos(t * 5 + i * 1.7));
    g.fillStyle = i % 4 ? '#e8202a' : '#ffc23d';
    g.fillRect(-3, -2, 6, 4);
    g.restore();
  }
  const glow = 0.75 + 0.25 * Math.sin(t * 23);
  disc(
    g,
    0,
    0,
    20,
    20,
    radial(
      g,
      [0, 0, 0, 0, 0, 20],
      [0, `rgba(255,196,70,${0.85 * glow})`],
      [1, 'rgba(255,140,30,0)'],
    ),
  );
  g.lineCap = 'round';
  for (let i = 0; i < 9; i++) {
    const a = (i * TAU) / 9 + Math.sin(t * 17 + i * 4) * 0.35;
    const r = 8 + 9 * Math.abs(Math.sin(t * 19 + i * 2.3));
    g.strokeStyle = i % 2 ? '#ff9f1c' : '#ffcf3f';
    g.lineWidth = 1.5;
    line(g, Math.cos(a) * 3, Math.sin(a) * 3, Math.cos(a) * r, Math.sin(a) * r);
  }
  disc(g, 0, 0, 3, 3, '#fff6cf');
}

/** Bao lì xì đỏ có nắp và đồng tiền vàng, cao 44, gốc toạ độ ở giữa mép trên. */
function drawEnvelope(g: Ctx) {
  g.save();
  g.shadowColor = 'rgba(120,20,20,.3)';
  g.shadowBlur = 8;
  g.shadowOffsetY = 4;
  g.fillStyle = linear(g, [-15, 0, 15, 44], [0, '#f03e3e'], [1, '#c2182b']);
  g.beginPath();
  g.roundRect(-15, 0, 30, 44, 3.5);
  g.fill();
  g.restore();
  g.fillStyle = 'rgba(120,8,20,.35)';
  g.fill(new Path2D('M-15 3.5Q-15 0-11.5 0L11.5 0Q15 0 15 3.5L0 14Z'));
  g.strokeStyle = '#ffd766';
  g.lineWidth = 1;
  line(g, -14.5, 3.5, 0, 14, 14.5, 3.5);
  disc(g, 0, 25, 8, 8, '#ffd766');
  disc(g, 0, 25, 6.2, 6.2, '#e0262f');
  g.fillStyle = '#ffd766';
  g.save();
  g.translate(0, 25);
  g.rotate(Math.PI / 4);
  g.fillRect(-2.6, -2.6, 5.2, 5.2);
  g.restore();
}

/**
 * Đồ treo ngày Tết, dùng cho cả nền sáng và nền tối: bao lì xì trên cành đào, dây pháo cạnh thẻ.
 * `drawMore` vẽ thêm trong cùng vùng đã chừa thẻ đăng nhập ra.
 */
export function createTetHangings(stage: Stage, drawMore?: (g: Ctx, t: number) => void) {
  const crackers = paintCrackers();

  return (g: Ctx, t: number) => {
    const { card, scale, branchScale: k, width, height, wide } = stage;
    const z = clamp(scale, 0.7, 1.3);
    g.save();
    g.beginPath();
    g.rect(0, 0, width, height);
    g.roundRect(card.x, card.y, card.w, card.h, 18);
    g.clip('evenodd');
    for (const [ex, ey, cord, phase] of ENVELOPES) {
      const x = width + 4 - (BRANCH_W - ex) * k;
      const y = (ey - 6) * k;
      const drop = cord * k;
      const size = Math.min(0.95 * z, (card.y - 14 - y - drop) / 46);
      if (size < 0.4) continue;
      g.save();
      g.translate(x, y);
      g.rotate(Math.sin(t * 1.3 + phase) * 0.11 + stage.wind * 0.003);
      g.strokeStyle = '#d99a2b';
      g.lineWidth = 1.1;
      line(g, 0, 0, 0, drop);
      g.translate(0, drop);
      g.scale(size, size);
      drawEnvelope(g);
      g.restore();
    }
    const margin = width - card.x - card.w;
    if (wide && margin > 78) {
      const s = Math.min(z, (margin - 10) / STRING_W);
      const top = Math.max(card.y - 26, 150 * k);
      g.save();
      g.translate(width - margin / 2, 0);
      g.rotate(Math.sin(t * 0.8) * 0.014 + stage.wind * 0.0005);
      g.strokeStyle = '#d99a2b';
      g.lineWidth = 1.3;
      line(g, 0, 40 * k, 0, top + 4);
      g.translate(0, top);
      g.scale(s, s);
      g.drawImage(crackers, -STRING_W / 2, 0, STRING_W, STRING_H);
      g.translate(-13, STRING_H - 6);
      drawBurningEnd(g, t);
      g.restore();
    }
    drawMore?.(g, t);
    g.restore();
  };
}

/** Sáng mùng Một: chim én lượn, bướm bay trên bãi cỏ, dây pháo đỏ và bao lì xì treo trên cành. */
export function createTet(stage: Stage): Scene {
  let grass: HTMLCanvasElement | null = null;
  let rise = (_x: number) => 0;

  return {
    layout() {
      const { textRight, wide, card, width } = stage;
      const top = clamp(spaceBelowCard(stage) * 0.16, 14, 38);
      // Cỏ thoải dần về hai phía, nhường góc phải cho cành mai.
      rise = (x) =>
        top *
        smooth(textRight - 170, textRight + 150, x) *
        (1 - 0.75 * smooth(card.x + 40, width, x)) *
        (1 + 0.1 * Math.sin(x * 0.012));
      grass = wide ? paintGrass(stage, rise, MEADOW) : null;
    },
    sky: createSwallows(stage),
    ground(g) {
      const { width, height } = stage;
      if (grass) g.drawImage(grass, 0, height - GRASS_H, width, GRASS_H);
    },
    hanging: createTetHangings(stage, createButterflies(stage)),
  };
}
