/** Đồ nghề vẽ dùng chung: số ngẫu nhiên có hạt giống, tờ vẽ, cánh hoa và lá. */
export type Ctx = CanvasRenderingContext2D;
export type Point = readonly [number, number];
/** Ba sắc của một cánh hay lá, sắc thứ tư là màu gân. */
export type Shades = readonly [string, string, string, string?];
type Stop = readonly [number, string];

export const TAU = Math.PI * 2;
export const clamp = (v: number, min: number, max: number) => Math.min(Math.max(v, min), max);
export const lerp = (a: number, b: number, t: number) => a + (b - a) * t;
export const smooth = (from: number, to: number, x: number) => {
  const t = clamp((x - from) / (to - from), 0, 1);
  return t * t * (3 - 2 * t);
};

/** Cùng hạt giống thì cành luôn mọc giống nhau, không đổi hình sau mỗi lần tải trang. */
export function random(seed: number) {
  let s = seed;
  const next = () => {
    s = (s + 0x6d2b79f5) | 0;
    let t = Math.imul(s ^ (s >>> 15), 1 | s);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
  return {
    next,
    range: (min: number, max: number) => min + (max - min) * next(),
    pick: <T>(items: readonly T[]) => items[Math.floor(next() * items.length)]!,
  };
}
export type Random = ReturnType<typeof random>;

/**
 * Tờ vẽ nháp. `willReadFrequently` giữ nó trên CPU: nét có bóng đổ vẽ hàng nghìn lần thì CPU nhanh hơn
 * GPU nhiều. Vẽ xong gọi `settle` để chép một lần sang canvas thường.
 */
export function sheet(width: number, height: number, scale = 2): [HTMLCanvasElement, Ctx] {
  const canvas = document.createElement('canvas');
  canvas.width = Math.ceil(width * scale);
  canvas.height = Math.ceil(height * scale);
  const g = canvas.getContext('2d', { willReadFrequently: true })!;
  g.scale(scale, scale);
  return [canvas, g];
}

export function settle(source: HTMLCanvasElement): HTMLCanvasElement {
  const canvas = document.createElement('canvas');
  canvas.width = source.width;
  canvas.height = source.height;
  canvas.getContext('2d')!.drawImage(source, 0, 0);
  return canvas;
}

function withStops(gradient: CanvasGradient, stops: readonly Stop[]) {
  for (const [offset, color] of stops) gradient.addColorStop(offset, color);
  return gradient;
}
export const radial = (
  g: Ctx,
  [x0, y0, r0, x1, y1, r1]: readonly [number, number, number, number, number, number],
  ...stops: Stop[]
) => withStops(g.createRadialGradient(x0, y0, r0, x1, y1, r1), stops);
export const linear = (
  g: Ctx,
  [x0, y0, x1, y1]: readonly [number, number, number, number],
  ...stops: Stop[]
) => withStops(g.createLinearGradient(x0, y0, x1, y1), stops);

export function line(g: Ctx, ...xy: number[]) {
  g.beginPath();
  for (let i = 0; i < xy.length; i += 2) g.lineTo(xy[i]!, xy[i + 1]!);
  g.stroke();
}

export function disc(
  g: Ctx,
  x: number,
  y: number,
  rx: number,
  ry: number,
  fill: string | CanvasGradient,
  turn = 0,
) {
  g.fillStyle = fill;
  g.beginPath();
  g.ellipse(x, y, rx, ry, turn, 0, TAU);
  g.fill();
}

/** Bóng đổ không theo phép co giãn của canvas nên phải tự nhân đôi cho khớp tờ vẽ 2x. */
export function dropShadow(g: Ctx, alpha: number, blur: number, y: number) {
  g.shadowColor = `rgba(20,12,30,${alpha})`;
  g.shadowBlur = blur * 2;
  g.shadowOffsetY = y * 2;
}

// ── Cánh hoa và lá: vẽ quanh gốc (0,0), cao 1 đơn vị, hướng lên ─────────────────
interface PetalShape {
  path: string;
  glow: readonly [number, number, number, number, number, number];
  middle: number;
  /** Gân: số gân mỗi bên, độ đậm, nét, điểm đầu, rồi điểm uốn và điểm cuối (x nhân theo số gân). */
  veins: {
    side: number;
    alpha: number;
    width: number;
    from: number;
    bend: Point;
    to: Point;
    color?: string;
  };
  shine: { alpha: number; color: string; at: readonly [number, number, number, number, number] };
}
const petal =
  ({ path, glow, middle, veins, shine }: PetalShape) =>
  (g: Ctx, shades: Shades) => {
    const outline = new Path2D(path);
    g.fillStyle = radial(g, glow, [0, shades[0]], [middle, shades[1]], [1, shades[2]]);
    g.fill(outline);
    g.save();
    g.clip(outline);
    g.strokeStyle = shades[3] ?? veins.color ?? shades[0];
    g.globalAlpha = veins.alpha;
    g.lineWidth = veins.width;
    for (let i = -veins.side; i <= veins.side; i++) {
      g.beginPath();
      g.moveTo(0, veins.from);
      g.quadraticCurveTo(i * veins.bend[0], veins.bend[1], i * veins.to[0], veins.to[1]);
      g.stroke();
    }
    g.globalAlpha = shine.alpha;
    const [x, y, rx, ry, turn] = shine.at;
    disc(g, x, y, rx, ry, shine.color, turn);
    g.restore();
  };

export const peachPetal = petal({
  path: 'M0 0C-.30-.10-.60-.55-.42-.86C-.34-1-.12-1.04 0-.90C.12-1.04.34-1 .42-.86C.60-.55.30-.10 0 0Z',
  glow: [0, -0.05, 0.02, 0, -0.35, 0.85],
  middle: 0.38,
  veins: { side: 3, alpha: 0.22, width: 0.014, from: 0, bend: [0.11, -0.4], to: [0.13, -0.9] },
  shine: { alpha: 0.18, color: '#fff', at: [-0.16, -0.68, 0.14, 0.22, 0.4] },
});
export const apricotPetal = petal({
  path: 'M0 0C-.10-.22-.47-.40-.46-.72C-.45-.92-.30-1.0-.17-.97C-.08-1.03.06-1.03.15-.97C.31-1.0.46-.90.46-.71C.47-.40.10-.22 0 0Z',
  glow: [0, -0.02, 0.02, 0, -0.4, 0.72],
  middle: 0.42,
  veins: { side: 3, alpha: 0.3, width: 0.014, from: -0.05, bend: [0.1, -0.45], to: [0.14, -0.98] },
  shine: { alpha: 0.16, color: '#fffbe0', at: [-0.17, -0.72, 0.13, 0.19, 0.4] },
});
export const flamePetal = petal({
  path: 'M-.03 0C-.035-.22-.05-.34-.17-.46C-.30-.56-.41-.62-.40-.74C-.42-.82-.34-.86-.33-.92C-.26-.93-.24-1-.15-.98C-.08-1.05-.03-.99 .03-1.02C.10-1.05.13-.97 .20-.98C.27-.97.28-.90 .35-.88C.36-.80.43-.76 .39-.68C.36-.58.27-.54 .16-.45C.05-.34.035-.22 .03 0Z',
  glow: [0, -0.3, 0.02, 0, -0.6, 0.6],
  middle: 0.5,
  veins: {
    side: 4,
    alpha: 0.28,
    width: 0.016,
    from: -0.25,
    bend: [0.08, -0.6],
    to: [0.13, -1],
    color: '#7c0a02',
  },
  shine: { alpha: 0.1, color: '#fff', at: [-0.14, -0.76, 0.14, 0.18, 0.5] },
});

const MAPLE_HALF: readonly Point[] = [
  [0, -1],
  [0.1, -0.76],
  [0.23, -0.83],
  [0.21, -0.46],
  [0.4, -0.63],
  [0.45, -0.51],
  [0.76, -0.57],
  [0.66, -0.38],
  [0.8, -0.27],
  [0.45, -0.03],
  [0.5, 0.1],
  [0.07, 0.05],
];
const MAPLE_VEINS: readonly Point[] = [
  [0, -0.95],
  [0.36, -0.55],
  [-0.36, -0.55],
  [0.68, -0.3],
  [-0.68, -0.3],
  [0.42, 0.04],
  [-0.42, 0.04],
];
export function mapleLeaf(g: Ctx, [base, middle, tip, vein = base]: Shades) {
  const mirrored = MAPLE_HALF.slice(1)
    .reverse()
    .map(([x, y]): Point => [-x, y]);
  const edge = [...MAPLE_HALF, ...mirrored];
  const outline = new Path2D();
  outline.moveTo(...edge[0]!);
  edge.forEach(([ax, ay], i) => {
    const [bx, by] = edge[(i + 1) % edge.length]!;
    outline.quadraticCurveTo(((ax + bx) / 2) * 0.94, ((ay + by) / 2) * 0.94 - 0.01, bx, by);
  });
  g.strokeStyle = vein;
  g.lineWidth = 0.035;
  g.lineCap = 'round';
  g.beginPath();
  g.moveTo(0, 0);
  g.quadraticCurveTo(0.02, 0.25, -0.05, 0.48);
  g.stroke();
  g.fillStyle = radial(g, [0, 0, 0.05, 0, -0.25, 0.95], [0, base], [0.5, middle], [1, tip]);
  g.fill(outline);
  g.save();
  g.clip(outline);
  g.globalAlpha = 0.55;
  for (const [x, y] of MAPLE_VEINS) {
    g.lineWidth = 0.018;
    line(g, 0, 0.02, x, y);
    g.lineWidth = 0.01;
    for (const t of [0.45, 0.7]) {
      for (const side of [-1, 1]) {
        const a = Math.atan2(y, x) + side * 0.6;
        line(g, x * t, y * t, x * t + Math.cos(a) * 0.17, y * t + Math.sin(a) * 0.17);
      }
    }
  }
  g.globalAlpha = 0.16;
  g.fillStyle = '#fff';
  g.fillRect(-1, -1.1, 1, 1.4);
  g.restore();
}

export function leaf(g: Ctx, [base, middle, tip, vein = base]: Shades) {
  const outline = new Path2D('M0 .05C-.34-.12-.40-.60 0-1C.40-.60.34-.12 0 .05Z');
  g.strokeStyle = vein;
  g.lineCap = 'round';
  g.lineWidth = 0.04;
  line(g, 0, 0, 0.03, 0.3);
  g.fillStyle = linear(g, [-0.3, 0, 0.35, -1], [0, base], [0.55, middle], [1, tip]);
  g.fill(outline);
  g.save();
  g.clip(outline);
  g.globalAlpha = 0.5;
  g.lineWidth = 0.022;
  line(g, 0, 0.05, 0, -0.97);
  g.lineWidth = 0.011;
  for (let i = 0; i < 6; i++) {
    for (const side of [-1, 1]) line(g, 0, -0.08 - i * 0.14, side * 0.32, -0.27 - i * 0.14);
  }
  g.globalAlpha = 0.16;
  g.fillStyle = '#fff';
  g.fillRect(-1, -1, 1, 1.2);
  g.restore();
}

export function snowflake(g: Ctx) {
  g.strokeStyle = '#fff';
  g.lineCap = 'round';
  for (let i = 0; i < 6; i++) {
    g.save();
    g.rotate((i * TAU) / 6);
    g.lineWidth = 0.085;
    line(g, 0, 0, 0, -0.95);
    g.lineWidth = 0.06;
    for (const [y, l] of [
      [-0.38, 0.24],
      [-0.62, 0.2],
      [-0.82, 0.1],
    ] as const) {
      for (const side of [-1, 1]) line(g, 0, y, side * l, y - l * 0.75);
    }
    g.restore();
  }
}

export const PEACH: readonly Shades[] = [
  ['#c2185b', '#f77fae', '#ffd9e7'],
  ['#b3134f', '#f2669a', '#ffc4d8'],
  ['#cc3370', '#fba3c4', '#fff0f6'],
];
export const APRICOT: readonly Shades[] = [
  ['#e07b00', '#ffc61a', '#ffe45c'],
  ['#d97200', '#ffbb0d', '#ffdb45'],
  ['#e88a00', '#ffd02e', '#fff08a'],
];
export const FLAME: readonly Shades[] = [
  ['#ffb03a', '#ff4a1c', '#d81f0a'],
  ['#ff9a2e', '#f43a12', '#b91606'],
  ['#ffc04d', '#ff6430', '#e42a10'],
];
export const AUTUMN: readonly Shades[] = [
  ['#ffd257', '#f59a1f', '#d9480f', '#7a2e08'],
  ['#ffb347', '#e8590c', '#a61e0a', '#5f1405'],
  ['#ffe27a', '#fbb324', '#e07b0c', '#7d4306'],
  ['#f98a3c', '#c92a12', '#84120c', '#4a0a06'],
  ['#e9d36a', '#c9a227', '#8a7a1c', '#55490f'],
];
