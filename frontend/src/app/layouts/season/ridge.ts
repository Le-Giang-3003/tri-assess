import { type Ctx, linear, random, settle, sheet, TAU } from '@/features/auth/season/paint';
import type { Season } from '@/features/auth/season/season';

/** Chiều cao tờ vẽ một lớp đọng; mép phiếu nằm ở `RIDGE_BASE`. */
export const RIDGE_HEIGHT = 30;
export const RIDGE_BASE = 28;

interface Carpet {
  /** Khoảng cách và chiều cao của cánh hoa hay lá, rồi độ bẹp vì nằm nghiêng. */
  step: number;
  size: number;
  flat: number;
  /** Độ dày của lớp so với chuẩn. */
  thickness: number;
  /** Màu lót dưới lớp cánh, từ đỉnh xuống mép phiếu: nền sáng rồi nền tối. */
  base: Record<'light' | 'dark', readonly [string, string]>;
}
const PEACH_CARPET: Carpet = {
  step: 3.6,
  size: 5.4,
  flat: 0.62,
  thickness: 1,
  base: { light: ['#ffd0de', '#ee9db8'], dark: ['#f29bb8', '#8d3d5c'] },
};
const APRICOT_CARPET: Carpet = {
  ...PEACH_CARPET,
  base: { light: ['#ffe08a', '#e2b23a'], dark: ['#e9b93b', '#8a6414'] },
};
const FLAME_CARPET: Carpet = {
  step: 4.2,
  size: 5.8,
  flat: 0.6,
  thickness: 1,
  base: { light: ['#ff9b78', '#e2532f'], dark: ['#e2532f', '#7d2413'] },
};
const MAPLE_CARPET: Carpet = {
  step: 7.4,
  size: 7.4,
  flat: 0.58,
  thickness: 0.56,
  base: {
    light: ['rgba(240,178,102,.5)', 'rgba(199,122,43,.6)'],
    dark: ['rgba(181,101,29,.55)', 'rgba(92,48,16,.7)'],
  },
};
const SNOW = { light: ['#e6effb', '#9fbbe2'], dark: ['#f4f8ff', '#a9bddb'] } as const;

interface RidgeOptions {
  season: Season;
  dark: boolean;
  width: number;
  /** Bo góc của phiếu: tuyết không đọng ra ngoài góc bo. */
  radius: number;
  /** Mỗi phiếu một hạt giống để các mép không giống nhau. */
  seed: number;
  petals: HTMLCanvasElement[];
}

/** Lớp tuyết, cánh hoa hay lá đọng trên một mép phiếu. Vẽ một lần rồi dùng lại mỗi khung. */
export function paintRidge(options: RidgeOptions): HTMLCanvasElement {
  const [canvas, g] = sheet(options.width, RIDGE_HEIGHT);
  g.imageSmoothingQuality = 'high';
  g.translate(0, RIDGE_BASE);
  if (options.season === 'winter') paintSnow(g, options);
  else paintCarpet(g, options);
  return settle(canvas);
}

function paintSnow(g: Ctx, { dark, width, radius, seed }: RidgeOptions) {
  const inset = radius * 0.45;
  g.beginPath();
  g.moveTo(inset, 0.5);
  for (let x = inset; x <= width - inset; x += 6) {
    const edge = Math.max(0, Math.min(1, x / 26, (width - x) / 26)) ** 0.6;
    g.lineTo(x, -edge * (4.6 + 2.4 * Math.sin(x / 67 + seed) + 1.6 * Math.sin(x / 29 + seed * 2)));
  }
  g.lineTo(width - inset, 0.5);
  g.closePath();
  const [top, bottom] = SNOW[dark ? 'dark' : 'light'];
  g.fillStyle = linear(g, [0, -9, 0, 0], [0, top], [1, bottom]);
  g.fill();
  if (dark) return;
  // Nền sáng gần trùng màu tuyết nên cần thêm nét viền.
  g.strokeStyle = '#8fb0dc';
  g.lineWidth = 0.8;
  g.stroke();
}

function paintCarpet(g: Ctx, { season, dark, width, seed, petals }: RidgeOptions) {
  const rnd = random(seed);
  let carpet = season === 'summer' ? FLAME_CARPET : MAPLE_CARPET;
  let mix = petals;
  if (season === 'spring') {
    // `petals` của mùa xuân: ba cánh đào rồi ba cánh mai. Mỗi phiếu một màu chủ đạo, lẫn vài cánh kia.
    const peach = petals.slice(0, 3);
    const apricot = petals.slice(3);
    const yellow = seed % 2 === 0;
    carpet = yellow ? APRICOT_CARPET : PEACH_CARPET;
    mix = yellow ? [...apricot, ...apricot, peach[0]!] : [...peach, ...peach, apricot[0]!];
  }
  const { step, size, flat, thickness, base } = carpet;
  /** Độ dày của lớp: chỗ nhô chỗ hở, thấp dần về hai góc phiếu. */
  const depth = (x: number) => {
    const edge = Math.min(1, x / 30, (width - x) / 30);
    if (edge <= 0) return 0;
    const waves =
      3.1 +
      3.6 * Math.sin(x / 83 + seed) +
      1.9 * Math.sin(x / 37 + seed * 2) +
      0.7 * Math.sin(x / 12 + seed * 3);
    return edge ** 0.6 * Math.max(0, waves);
  };

  g.beginPath();
  g.moveTo(6, 0);
  for (let x = 6; x <= width - 6; x += 4) g.lineTo(x, -depth(x) * 0.72 * thickness ** 2);
  g.lineTo(width - 6, 0);
  g.closePath();
  const [top, bottom] = base[dark ? 'dark' : 'light'];
  g.fillStyle = linear(g, [0, -9, 0, 0], [0, top], [1, bottom]);
  g.fill();

  g.globalAlpha = 0.9;
  for (let x = 10; x < width - 10; x += step * rnd.range(0.55, 1.45)) {
    const height = depth(x) * thickness;
    // Khoảng hở chỉ rải lác đác vài cánh.
    if (height < (thickness < 1 ? 1.53 : 0.9) && rnd.next() < 0.72) continue;
    const layers = Math.max(1, Math.round(height / 3.1));
    const s = size * rnd.range(0.75, 1.25);
    for (let j = 0; j < layers; j++) {
      const level = layers === 1 ? 0.2 : j / (layers - 1);
      const y = -s * 0.3 - height * 0.8 * level * rnd.range(0.7, 1);
      g.save();
      g.translate(x + rnd.range(-0.7, 0.7) * step, Math.min(y, -s * 0.34));
      g.rotate(rnd.range(-0.65, 0.65));
      g.scale(1, flat);
      g.rotate(rnd.next() * TAU);
      // Ảnh cánh hoa rộng gấp 2,42 lần cánh vì chừa lề cho cánh xoay.
      const r = s * 1.21;
      g.drawImage(rnd.pick(mix), -r, -r, r * 2, r * 2);
      g.restore();
    }
  }
}
