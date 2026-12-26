/** Cành cây theo mùa ở góc trên bên phải (và cành mai ở góc dưới), thân cây phượng. */
import {
  APRICOT,
  apricotPetal,
  AUTUMN,
  type Ctx,
  disc,
  dropShadow,
  FLAME,
  flamePetal,
  leaf,
  line,
  linear,
  mapleLeaf,
  PEACH,
  peachPetal,
  type Point,
  radial,
  type Random,
  random,
  settle,
  type Shades,
  sheet,
  TAU,
} from './paint';
import type { Season } from './season';

export const BRANCH_W = 680;
export const BRANCH_H = 360;
export const TRUNK_W = 330;

/** Mỗi nhánh: các điểm đi qua, độ dày ở gốc và ở ngọn. Nhánh đầu là cành chính. */
const LIMBS: readonly (readonly [readonly Point[], number, number])[] = [
  [
    [
      [700, 4],
      [600, 52],
      [520, 58],
      [438, 98],
      [352, 102],
      [276, 140],
      [196, 150],
    ],
    11,
    3.4,
  ],
  [
    [
      [520, 58],
      [474, 34],
      [416, 28],
      [360, 14],
    ],
    4,
    1.6,
  ],
  [
    [
      [438, 98],
      [420, 142],
      [384, 178],
      [372, 224],
    ],
    4.6,
    1.6,
  ],
  [
    [
      [600, 52],
      [588, 108],
      [552, 150],
      [546, 206],
    ],
    5.6,
    1.8,
  ],
  [
    [
      [352, 102],
      [312, 84],
      [262, 82],
      [222, 62],
    ],
    3.6,
    1.4,
  ],
  [
    [
      [276, 140],
      [250, 182],
      [212, 204],
    ],
    3,
    1.2,
  ],
  [
    [
      [196, 150],
      [160, 142],
      [124, 154],
    ],
    3.2,
    1,
  ],
];
const BARK = {
  spring: ['#3f2623', '#64403a', '#94665c'],
  summer: ['#4a3728', '#6d523c', '#97775a'],
  autumn: ['#3d2a20', '#5f4231', '#8c6548'],
  winter: ['#3b2a22', '#5d4335', '#8a6a55'],
} as const satisfies Record<Season, Shades>;
const YOUNG_LEAF: Shades = ['#5c940d', '#94d82d', '#d8f5a2', '#3f6b0a'];
const BRONZE_LEAF: Shades = ['#8a5a14', '#b5903a', '#cfd98a', '#6b4410'];

/** Đường cong Catmull-Rom đi qua mọi điểm. */
function curve(points: readonly Point[], steps = 14): Point[] {
  const out: Point[] = [];
  for (let i = 0; i < points.length - 1; i++) {
    const p1 = points[i]!;
    const p2 = points[i + 1]!;
    const p0 = points[i - 1] ?? p1;
    const p3 = points[i + 2] ?? p2;
    for (let j = 0; j < steps; j++) {
      const t = j / steps;
      const along = (k: 0 | 1) =>
        0.5 *
        (2 * p1[k] +
          (p2[k] - p0[k]) * t +
          (2 * p0[k] - 5 * p1[k] + 4 * p2[k] - p3[k]) * t ** 2 +
          (3 * p1[k] - p0[k] - 3 * p2[k] + p3[k]) * t ** 3);
      out.push([along(0), along(1)]);
    }
  }
  out.push(points.at(-1)!);
  return out;
}

function paintLimb(
  g: Ctx,
  rnd: Random,
  path: readonly Point[],
  thick: number,
  thin: number,
  bark: Shades,
) {
  const width = (i: number) => thick + ((thin - thick) * i) / path.length;
  const pass = (dx: number, dy: number, scale: number, color: string, alpha: number) => {
    g.strokeStyle = color;
    g.globalAlpha = alpha;
    g.lineCap = 'round';
    for (let i = 1; i < path.length; i++) {
      const [ax, ay] = path[i - 1]!;
      const [bx, by] = path[i]!;
      g.lineWidth = Math.max(width(i) * scale, 0.5);
      line(g, ax + dx, ay + dy, bx + dx, by + dy);
    }
    g.globalAlpha = 1;
  };
  g.save();
  dropShadow(g, 0.22, 4, 3);
  pass(0, 0, 1, bark[0], 1);
  g.restore();
  pass(-0.3, -thick * 0.12, 0.62, bark[1], 1);
  pass(-0.5, -thick * 0.24, 0.22, bark[2], 0.75);
  g.strokeStyle = bark[0];
  g.globalAlpha = 0.5;
  for (let i = 0; i < path.length; i += 3) {
    const w = width(i);
    if (w < 2.4) continue;
    const [x, y] = path[i]!;
    g.lineWidth = 0.7;
    line(g, x, y - w * 0.35, x + rnd.range(-2, 2), y + w * 0.3);
  }
  g.globalAlpha = 1;
}

function stamens(
  g: Ctx,
  rnd: Random,
  count: number,
  [near, far]: Point,
  thread: string,
  tips: readonly string[],
  tipSize: number,
) {
  for (let i = 0; i < count; i++) {
    const a = rnd.range(0, TAU);
    const l = rnd.range(near, far);
    g.strokeStyle = thread;
    g.lineWidth = 0.022;
    line(g, 0, 0, Math.cos(a) * l, Math.sin(a) * l);
    disc(g, Math.cos(a) * l, Math.sin(a) * l, tipSize, tipSize, rnd.pick(tips));
  }
}

function peachBlossom(g: Ctx, rnd: Random, x: number, y: number, size: number, shades: Shades) {
  g.save();
  g.translate(x, y);
  g.rotate(rnd.range(0, TAU));
  g.scale(size, size * rnd.range(0.72, 1));
  g.save();
  dropShadow(g, 0.3, 4, 2);
  const turn = rnd.range(-0.08, 0.08);
  for (let i = 0; i < 5; i++) {
    g.save();
    g.rotate((i * TAU) / 5 + rnd.range(-0.07, 0.07) + turn);
    g.translate(0, -0.05);
    const z = rnd.range(0.93, 1.04);
    g.scale(z * 1.12, z);
    peachPetal(g, shades);
    g.restore();
  }
  g.restore();
  const heart = radial(
    g,
    [0, 0, 0, 0, 0, 0.34],
    [0, 'rgba(150,10,62,.85)'],
    [1, 'rgba(190,24,93,0)'],
  );
  disc(g, 0, 0, 0.34, 0.34, heart);
  stamens(g, rnd, 17, [0.24, 0.52], '#ffe3ec', ['#ffd43b', '#fab005', '#fff3bf'], 0.043);
  g.restore();
}

function apricotBlossom(g: Ctx, rnd: Random, x: number, y: number, size: number, shades: Shades) {
  g.save();
  g.translate(x, y);
  g.rotate(rnd.range(0, TAU));
  g.scale(size, size * rnd.range(0.74, 1));
  g.save();
  dropShadow(g, 0.28, 4, 2);
  const petals = rnd.next() < 0.2 ? 6 : 5;
  for (let i = 0; i < petals; i++) {
    g.save();
    g.rotate((i * TAU) / petals + rnd.range(-0.07, 0.07));
    const z = rnd.range(0.94, 1.05);
    g.scale(z * (petals === 6 ? 0.92 : 1.06), z);
    apricotPetal(g, shades);
    g.restore();
  }
  g.restore();
  disc(g, 0, 0, 0.11, 0.11, '#b45309');
  stamens(g, rnd, 20, [0.16, 0.4], '#f08c00', ['#c2410c', '#9a3412', '#e8590c'], 0.042);
  g.restore();
}

function apricotBud(g: Ctx, rnd: Random, x: number, y: number, size: number) {
  g.save();
  g.translate(x, y);
  g.rotate(rnd.range(-1, 1));
  g.scale(size, size);
  dropShadow(g, 0.22, 2, 1);
  g.fillStyle = linear(g, [0, -1, 0, 0], [0, '#ffd43b'], [0.5, '#c0ca33'], [1, '#5c940d']);
  g.fill(new Path2D('M0-1.05C.5-.7.42 0 0 .05C-.42 0-.5-.7 0-1.05Z'));
  g.restore();
}

function peachBud(g: Ctx, rnd: Random, x: number, y: number, size: number) {
  g.save();
  g.translate(x, y);
  g.rotate(rnd.range(-1, 1));
  g.scale(size, size);
  dropShadow(g, 0.25, 2, 1);
  const skin = radial(g, [-0.15, -0.65, 0.05, 0, -0.5, 0.6], [0, '#ffc2d7'], [1, '#d6336c']);
  disc(g, 0, -0.5, 0.36, 0.5, skin);
  disc(g, 0, -0.08, 0.24, 0.17, '#6b2136');
  g.restore();
}

function flameBlossom(g: Ctx, rnd: Random, x: number, y: number, size: number) {
  g.save();
  g.translate(x, y);
  g.rotate(rnd.range(-0.7, 0.7));
  g.scale(size, size * rnd.range(0.78, 1));
  g.save();
  dropShadow(g, 0.32, 4, 2);
  const shades = rnd.pick(FLAME);
  for (let i = 0; i < 5; i++) {
    g.save();
    g.rotate((i * TAU) / 5 + rnd.range(-0.12, 0.12));
    const z = rnd.range(0.92, 1.1);
    g.scale(z * 1.06, z);
    // Hoa phượng thật có một cánh nhạt màu hơn bốn cánh kia.
    flamePetal(g, i === 0 ? ['#fff3bf', '#ffd8a8', '#ff8a5c', '#c92a2a'] : shades);
    g.restore();
  }
  g.restore();
  disc(g, 0, 0, 0.09, 0.09, '#8c1007');
  for (let i = 0; i < 9; i++) {
    const a = Math.PI / 2 + rnd.range(-0.75, 0.75);
    const l = rnd.range(0.55, 0.92);
    const [cx, cy] = [Math.cos(a) * l, Math.sin(a) * l];
    g.strokeStyle = '#c21807';
    g.lineWidth = 0.026;
    g.beginPath();
    g.moveTo(0, 0);
    g.quadraticCurveTo(cx * 0.6, cy * 0.35, cx, cy);
    g.stroke();
    disc(g, cx, cy, 0.055, 0.032, '#5c1a0b', a);
  }
  g.restore();
}

function flameBud(g: Ctx, rnd: Random, x: number, y: number, size: number) {
  g.save();
  g.translate(x, y);
  dropShadow(g, 0.22, 2, 1);
  const skin = radial(
    g,
    [-size * 0.3, -size * 0.4, 0.5, 0, 0, size * 1.1],
    [0, '#ffa06b'],
    [0.6, '#e03e1a'],
    [1, '#7c9a2b'],
  );
  disc(g, 0, 0, size * 0.82, size, skin, rnd.range(-0.5, 0.5));
  g.restore();
}

/** Lá phượng kép lông chim: cuống dài, mỗi bên một hàng lá con li ti. */
function flameFrond(g: Ctx, rnd: Random, x: number, y: number, turn: number, length: number) {
  g.save();
  g.translate(x, y);
  g.rotate(turn);
  const pairs = Math.round(length / 8.6);
  const droop = (t: number) => t * t * length * 0.16;
  g.strokeStyle = '#4d7c0f';
  g.lineWidth = 1.3;
  g.beginPath();
  for (let i = 0; i <= 20; i++) g.lineTo((i / 20) * length, droop(i / 20));
  g.stroke();
  for (let i = 2; i <= pairs; i++) {
    const t = i / pairs;
    const reach = length * 0.25 * Math.sin(Math.PI * (t * 0.82 + 0.14));
    for (const side of [-1, 1]) {
      g.save();
      g.translate(t * length, droop(t));
      g.rotate(side * (1.12 - t * 0.35));
      g.strokeStyle = '#5c940d';
      g.lineWidth = 0.6;
      line(g, 0, 0, reach, 0);
      for (let q = 2; q < reach; q += 2.3) {
        for (const half of [-1, 1]) {
          const color = rnd.pick(['#69b01a', '#8fd12c', '#5a9e18', '#a3dd4a']);
          const taper = 1 - (0.45 * q) / reach;
          disc(g, q, half * 1.35 * taper, 0.82, 1.45 * taper, color, half * 0.35);
        }
      }
      g.restore();
    }
  }
  g.restore();
}

export interface Lamp {
  x: number;
  y: number;
  color: string;
  phase: number;
}
export interface Branch {
  /** Hai lớp đung đưa lệch nhịp nhau nên cành trông có chiều sâu. */
  layers: readonly [HTMLCanvasElement, HTMLCanvasElement];
  lamps: Lamp[];
}

export function paintBranch(kind: Season | 'apricot'): Branch {
  const apricot = kind === 'apricot';
  const rnd = random(apricot ? 29 : 11);
  const [canvasA, g] = sheet(BRANCH_W, BRANCH_H);
  const [canvasB, h] = sheet(BRANCH_W, BRANCH_H);
  // Cành mai mọc từ góc dưới lên nên lật ngược lại.
  const paths = LIMBS.map(([points]) =>
    curve(apricot ? points.map(([x, y]): Point => [x, BRANCH_H - y]) : points),
  );
  /** Rải điểm ngẫu nhiên dọc các nhánh; cành chính dày hơn. */
  const spots = (perLimb: number) =>
    paths.flatMap((path, i) =>
      Array.from(
        { length: Math.round(perLimb * (i ? 1 : 1.6)) },
        () => path[Math.floor(rnd.range(i ? 0.12 : 0.18, 1) * (path.length - 1))]!,
      ),
    );

  if (kind === 'summer') {
    const [fronds, f] = sheet(BRANCH_W, BRANCH_H);
    paths.forEach((path, i) => {
      const count = i ? 2 : 5;
      for (let k = 0; k < count; k++) {
        const t = i
          ? 0.35 + (0.6 * (k + rnd.next() * 0.6)) / count
          : 0.2 + (0.8 * (k + rnd.next() * 0.5)) / count;
        const [x, y] = path[Math.floor(t * (path.length - 1))]!;
        flameFrond(f, rnd, x, y, rnd.range(0.75, 2.5), rnd.range(88, 128));
      }
    });
    g.save();
    dropShadow(g, 0.2, 3, 2);
    g.drawImage(fronds, 0, 0, BRANCH_W, BRANCH_H);
    g.restore();
  }

  paths.forEach((path, i) => {
    const [, thick, thin] = LIMBS[i]!;
    paintLimb(g, rnd, path, thick, thin, BARK[apricot ? 'spring' : kind]);
  });

  const smallLeaves = (count: number, w: number, l: number, shades: readonly Shades[]) => {
    for (const [x, y] of spots(count)) {
      g.save();
      g.translate(x, y);
      g.rotate(rnd.range(-2, 2));
      g.scale(w, l);
      leaf(g, shades.length > 1 ? rnd.pick(shades) : shades[0]!);
      g.restore();
    }
  };
  let lamps: Lamp[] = [];
  switch (kind) {
    case 'spring':
      smallLeaves(3, 15, 15, [YOUNG_LEAF]);
      for (const [x, y] of spots(6)) {
        const to = rnd.next() < 0.5 ? g : h;
        peachBud(to, rnd, x + rnd.range(-9, 9), y + rnd.range(-9, 9), rnd.range(8, 12));
      }
      spots(9).forEach(([x, y], i) =>
        peachBlossom(
          i % 5 < 2 ? h : g,
          rnd,
          x + rnd.range(-14, 14),
          y + rnd.range(-13, 13),
          rnd.range(13, 23),
          rnd.pick(PEACH),
        ),
      );
      break;
    case 'apricot':
      smallLeaves(3.4, 14, 17, [YOUNG_LEAF, BRONZE_LEAF]);
      for (const [x, y] of spots(6)) {
        const to = rnd.next() < 0.5 ? g : h;
        apricotBud(to, rnd, x + rnd.range(-10, 10), y + rnd.range(-10, 8), rnd.range(8, 13));
      }
      spots(7).forEach(([x, y], i) =>
        apricotBlossom(
          i % 5 < 2 ? h : g,
          rnd,
          x + rnd.range(-14, 14),
          y + rnd.range(-13, 13),
          rnd.range(14, 23),
          rnd.pick(APRICOT),
        ),
      );
      break;
    case 'summer':
      for (const path of [...paths.slice(1), paths[0]!]) {
        const [x, y] = path.at(-1)!;
        for (let k = 0; k < 5; k++) {
          flameBud(g, rnd, x + rnd.range(-34, 34), y + rnd.range(-20, 34), rnd.range(4.5, 7));
        }
        for (let k = 0; k < 5; k++) {
          const a = k * 1.26 + 0.5;
          flameBlossom(
            k % 2 ? h : g,
            rnd,
            x + Math.cos(a) * rnd.range(14, 27),
            y + Math.sin(a) * rnd.range(10, 22),
            rnd.range(22, 31),
          );
        }
      }
      for (const [x, y] of spots(1.2)) {
        flameBlossom(g, rnd, x + rnd.range(-10, 10), y + rnd.range(-8, 10), rnd.range(18, 25));
      }
      break;
    case 'autumn':
      spots(12).forEach(([x, y], i) => {
        const to = i % 3 ? g : h;
        to.save();
        to.translate(x, y);
        to.rotate(rnd.range(1.7, 4.6));
        dropShadow(to, 0.26, 4, 3);
        const size = rnd.range(17, 33);
        to.scale(size * rnd.range(0.7, 1), size);
        to.translate(0, -0.45);
        const shape = rnd.next() < 0.74 ? mapleLeaf : leaf;
        shape(to, rnd.pick(AUTUMN));
        to.restore();
      });
      break;
    case 'winter':
      paintPine(g, rnd, paths);
      lamps = paths.flatMap((path, i) =>
        path
          .filter((_, j) => j > (i ? 4 : 16) && j % 13 === 6)
          .map(([x, y]) => ({
            x: x + rnd.range(-6, 6),
            y: y + rnd.range(8, 16),
            color: rnd.pick(['255,190,92', '255,214,140', '255,168,76']),
            phase: rnd.range(0, TAU),
          })),
      );
      break;
  }
  return { layers: [settle(canvasA), settle(canvasB)], lamps };
}

/** Lá kim bốn lớp từ đậm tới nhạt, rồi các mảng tuyết đọng ở chỗ cành nằm ngang. */
function paintPine(g: Ctx, rnd: Random, paths: readonly Point[][]) {
  const needle = (x: number, y: number, a: number, l: number, color: string) => {
    g.strokeStyle = color;
    g.lineWidth = rnd.range(0.8, 1.4);
    g.beginPath();
    g.moveTo(x, y);
    g.quadraticCurveTo(
      x + Math.cos(a) * l * 0.6,
      y + Math.sin(a) * l * 0.6,
      x + Math.cos(a + 0.12) * l,
      y + Math.sin(a + 0.12) * l,
    );
    g.stroke();
  };
  for (const [color, reach] of [
    ['#0b3b32', 1.15],
    ['#14594a', 1],
    ['#23806a', 0.86],
    ['#4aa98d', 0.62],
  ] as const) {
    paths.forEach((path, i) => {
      for (let j = i ? 3 : 14; j < path.length; j++) {
        const [x, y] = path[j]!;
        const [px, py] = path[j - 1]!;
        const along = Math.atan2(y - py, x - px);
        for (let n = 0; n < 7; n++) {
          for (const side of [-1, 1]) {
            needle(
              x + rnd.range(-3, 3),
              y + rnd.range(-2, 2),
              along + side * rnd.range(0.35, 1.15),
              rnd.range(13, 25) * reach,
              color,
            );
          }
        }
      }
    });
  }
  paths.forEach((path, i) => {
    const first = i ? 4 : 12;
    const drifts: (readonly [number, number, number])[] = [];
    for (let j = first; j < path.length; j++) {
      const [ox, oy] = path[Math.max(j - 3, 0)]!;
      const [x, y] = path[j]!;
      const slope = Math.abs(y - oy) / (Math.hypot(x - ox, y - oy) + 0.01);
      const depth =
        Math.max(0, 1 - slope * 1.15) *
        (0.55 + 0.45 * Math.sin(j * 0.55 + i * 2)) *
        Math.min(1, (path.length - j) / 5);
      if (depth > 0.16) {
        drifts.push([x + rnd.range(-1.5, 1.5), y - 5 - depth * 3.5, 3.2 + depth * 5.2]);
      }
    }
    g.save();
    g.shadowColor = 'rgba(30,60,110,.42)';
    g.shadowBlur = 6;
    g.shadowOffsetY = 5;
    for (const [x, y, w] of drifts) disc(g, x, y + 2.2, w * 1.25, w * 0.72, '#bfd2ec');
    g.restore();
    for (const [x, y, w] of drifts) disc(g, x, y + 0.4, w * 1.16, w * 0.62, '#e4edf9');
    for (const [x, y, w] of drifts) disc(g, x - 0.6, y - 1.1, w * 0.98, w * 0.46, '#fff');
    for (let j = first; j < path.length; j++) {
      const [x, y] = path[j]!;
      for (let n = 0; n < 3; n++) {
        const color = `rgba(240,247,255,${rnd.range(0.35, 0.9)})`;
        const [fx, fy] = [x + rnd.range(-19, 19), y + rnd.range(-11, 15)];
        const size = rnd.range(0.5, 1.5);
        disc(g, fx, fy, size, size, color);
      }
    }
  });
}

/** Thân phượng ở mép phải, có vỏ sần, địa y và cánh hoa rụng quanh gốc. */
export function paintTrunk(height: number, scale: number): HTMLCanvasElement {
  const rnd = random(3);
  const [canvas, g] = sheet(TRUNK_W, height);
  const path = curve(
    [
      [TRUNK_W - 52, height + 20],
      [TRUNK_W - 60, height * 0.82],
      [TRUNK_W - 40, height * 0.62],
      [TRUNK_W - 50, height * 0.4],
      [TRUNK_W - 26, height * 0.2],
      [TRUNK_W - 6, 46 * scale],
      [TRUNK_W + 40, 8],
    ],
    40,
  );
  const n = path.length;
  const width = (t: number) => (34 + 30 * (1 - t) ** 1.2 + 44 * Math.exp(-t * 22)) * scale;
  const side = (sign: number) =>
    path.map(([x, y], i): Point => [
      x + (sign * width(i / n)) / 2 + Math.sin(i * 0.21 + sign) * 1.6,
      y,
    ]);
  const outline = new Path2D();
  for (const [x, y] of [...side(-1), ...side(1).reverse()]) outline.lineTo(x, y);
  outline.closePath();

  g.save();
  g.shadowColor = 'rgba(60,30,10,.30)';
  g.shadowBlur = 26;
  g.shadowOffsetX = -8;
  g.fillStyle = linear(
    g,
    [TRUNK_W - 105, 0, TRUNK_W, 0],
    [0, '#5a4231'],
    [0.28, '#9a7a5c'],
    [0.6, '#6f543f'],
    [1, '#3c2a1e'],
  );
  g.fill(outline);
  g.restore();

  g.save();
  g.clip(outline);
  for (let i = 0; i < 190; i++) {
    const from = Math.floor(rnd.range(0, n - 14));
    const across = rnd.range(-0.5, 0.5);
    const length = Math.floor(rnd.range(6, 14));
    g.strokeStyle = rnd.next() < 0.55 ? '#3b291d' : '#b8987a';
    g.globalAlpha = rnd.range(0.1, 0.34);
    g.lineWidth = rnd.range(0.8, 2.6);
    g.beginPath();
    for (let q = 0; q < length; q++) {
      const [x, y] = path[Math.min(from + q, n - 1)]!;
      g.lineTo(x + across * width((from + q) / n) + rnd.range(-1.2, 1.2), y);
    }
    g.stroke();
  }
  g.globalAlpha = 0.16;
  for (let i = 0; i < 26; i++) {
    const j = Math.floor(rnd.range(0, n - 1));
    const color = rnd.pick(['#c9d8a0', '#d8c7ae']);
    const [x, y] = path[j]!;
    const cx = x + rnd.range(-0.45, 0.3) * width(j / n);
    disc(g, cx, y, rnd.range(4, 13), rnd.range(3, 8), color, rnd.range(0, 3));
  }
  g.restore();

  g.save();
  g.translate(TRUNK_W - 60, height);
  g.scale(1, 0.12);
  g.fillStyle = radial(g, [0, 0, 8, 0, 0, 262], [0, 'rgba(90,40,10,.26)'], [1, 'rgba(90,40,10,0)']);
  g.fillRect(-270, -270, 540, 540);
  g.restore();
  for (let i = 0; i < 44; i++) {
    const x = TRUNK_W - 24 - rnd.range(0, 1) * rnd.range(0.35, 1) * 280;
    const y = height - rnd.range(3, 26);
    const size = rnd.range(11, 18) * scale;
    g.save();
    g.translate(x, y);
    g.scale(1, 0.42);
    g.rotate(rnd.range(0, TAU));
    g.scale(size, size);
    g.translate(0, 0.6);
    dropShadow(g, 0.3, 2, 1);
    flamePetal(g, rnd.pick(FLAME));
    g.restore();
  }
  return settle(canvas);
}
