import { type Ctx, linear, random, settle, type Shades, sheet, smooth, TAU } from './paint';
import type { Stage } from './stage';

export const GRASS_H = 90;

export interface Meadow {
  /** Hai lớp cỏ sau và trước: màu trên, màu dưới, độ đậm. */
  layers: readonly [readonly [string, string, number], readonly [string, string, number]];
  blades: readonly string[];
  petal: (g: Ctx, shades: Shades) => void;
  petals: readonly Shades[];
}

/** Bãi cỏ thấp dưới đáy màn, thoải dần về 0 trước khi chạm cột chữ bên trái. */
export function paintGrass(
  { width, textRight }: Stage,
  rise: (x: number) => number,
  { layers, blades, petal, petals }: Meadow,
): HTMLCanvasElement {
  const rnd = random(8);
  const [canvas, g] = sheet(width, GRASS_H, Math.min(devicePixelRatio, 2));
  layers.forEach(([top, bottom, alpha], i) => {
    const lift = i ? 0 : 10;
    g.globalAlpha = alpha;
    g.fillStyle = linear(g, [0, GRASS_H - 44, 0, GRASS_H], [0, top], [1, bottom]);
    g.beginPath();
    g.moveTo(0, GRASS_H);
    for (let x = 0; x <= width; x += 6) {
      g.lineTo(x, GRASS_H - rise(x) - lift * smooth(textRight - 170, textRight + 90, x));
    }
    g.lineTo(width, GRASS_H);
    g.fill();
  });
  g.globalAlpha = 1;
  for (let i = 0; i < width / 4.2; i++) {
    const x = rnd.range(textRight + 10, width);
    const y = GRASS_H - rise(x) * rnd.range(0.55, 1.02);
    const blade = rnd.range(4, 10);
    g.strokeStyle = rnd.pick(blades);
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
    petal(g, rnd.pick(petals));
    g.restore();
  }
  return settle(canvas);
}
