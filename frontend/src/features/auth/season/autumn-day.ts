import {
  AUTUMN,
  clamp,
  type Ctx,
  disc,
  leaf,
  lerp,
  linear,
  mapleLeaf,
  radial,
  type Random,
  random,
  settle,
  sheet,
  smooth,
  TAU,
} from './paint';
import { type Scene, spaceBelowCard, type Stage } from './stage';

/** Ba lớp tán: khuất nắng, giữa, đón nắng. */
type Crown = readonly [readonly string[], readonly string[], readonly string[]];
const CROWNS: readonly Crown[] = [
  [
    ['#a8480f', '#8f3a0d', '#b9560f'],
    ['#e07b1a', '#d96a12', '#ea8f25'],
    ['#ffc04a', '#ffb032', '#ffd473'],
  ],
  [
    ['#b0720c', '#9a620a', '#c08416'],
    ['#eeb02a', '#e3a01c', '#f5bf3c'],
    ['#ffe07a', '#ffd65a', '#ffeca6'],
  ],
  [
    ['#8c2410', '#7a1c0e', '#a03014'],
    ['#cf4a1c', '#c23c14', '#db5e28'],
    ['#ff9a52', '#f7843a', '#ffb277'],
  ],
];

function paintTree(g: Ctx, rnd: Random, x: number, y: number, h: number, crown: Crown) {
  // Bóng cây đổ dài sang trái vì nắng chiếu từ trên bên phải.
  g.save();
  g.translate(x, y);
  g.transform(1, 0, 2.2, 1, 0, 0);
  g.scale(1, 0.16);
  const shade = radial(
    g,
    [0, h * 0.5, 0, 0, h * 0.5, h * 0.42],
    [0, 'rgba(92,58,20,.34)'],
    [1, 'rgba(92,58,20,0)'],
  );
  disc(g, 0, h * 0.5, h * 0.42, h * 0.42, shade);
  g.restore();

  const w = h * 0.05;
  g.fillStyle = linear(g, [x - w, 0, x + w, 0], [0, '#4a3022'], [0.6, '#7d573c'], [1, '#a37a54']);
  g.beginPath();
  g.moveTo(x - w * 1.3, y);
  g.quadraticCurveTo(x - w * 0.6, y - h * 0.2, x - w * 0.4, y - h * 0.6);
  g.lineTo(x + w * 0.4, y - h * 0.6);
  g.quadraticCurveTo(x + w * 0.6, y - h * 0.2, x + w * 1.4, y);
  g.fill();
  g.strokeStyle = '#5b3d2a';
  g.lineCap = 'round';
  for (const [dx, dy, at] of [
    [-0.2, 0.62, 0.34],
    [0.22, 0.66, 0.38],
    [-0.1, 0.82, 0.5],
    [0.12, 0.8, 0.48],
  ] as const) {
    g.lineWidth = Math.max(0.7, w * 0.5);
    g.beginPath();
    g.moveTo(x, y - h * at);
    g.quadraticCurveTo(x + dx * h * 0.3, y - h * (at + 0.12), x + dx * h, y - h * dy);
    g.stroke();
  }

  const puffs = Array.from({ length: 13 }, () => {
    const a = rnd.range(0, TAU);
    const d = Math.sqrt(rnd.next());
    return [
      x + Math.cos(a) * d * h * 0.25,
      y - h * 0.68 + Math.sin(a) * d * h * 0.21,
      h * rnd.range(0.1, 0.16),
    ] as const;
  }).sort((a, b) => a[1] - b[1]);
  const dab = clamp(h * 0.017, 1.3, 5.2);
  crown.forEach((colors, tone) => {
    for (const [px, py, r] of puffs) {
      const count = Math.round(clamp(h * 0.42, 16, 110));
      for (let i = 0; i < count; i++) {
        const a = rnd.range(0, TAU);
        const d = Math.sqrt(rnd.next()) * r * [1.08, 0.92, 0.66][tone]!;
        // Lớp đón nắng lệch lên trên bên phải.
        const cx = px + Math.cos(a) * d + [-0.12, 0, 0.3][tone]! * r;
        const cy = py + Math.sin(a) * d + [0.16, 0, -0.34][tone]! * r;
        g.globalAlpha = rnd.range(0.65, 1);
        const s = dab * rnd.range(0.7, 1.3);
        disc(g, cx, cy, s, s * 0.62, rnd.pick(colors), rnd.range(0, Math.PI));
      }
    }
  });
  g.globalAlpha = 1;
}

/**
 * Sáng mùa thu: trời xanh có mây, đồi xa trong sương, con đường đất uốn giữa hai hàng cây lá vàng.
 * Cảnh vẽ sẵn một lần; mỗi khung chỉ vẽ mây trôi và sương tan dần.
 */
export function createAutumnDay(stage: Stage): Scene {
  let land: HTMLCanvasElement | null = null;
  let horizon = 0;

  const paintLand = () => {
    const { width, height, textRight, card, scale } = stage;
    const rnd = random(19);
    const [canvas, g] = sheet(width, height, Math.min(devicePixelRatio, 1.5));
    const depth = height - horizon;
    const middle = (textRight + card.x) / 2;
    const z = clamp(scale, 0.7, 1.3);

    const hill = (
      base: number,
      swell: number,
      wave: number,
      phase: number,
      top: string,
      bottom: string,
    ) => {
      g.fillStyle = linear(g, [0, horizon - base - swell, 0, horizon + 12], [0, top], [1, bottom]);
      g.beginPath();
      g.moveTo(0, horizon + 14);
      for (let x = 0; x <= width + 8; x += 8) {
        g.lineTo(
          x,
          horizon -
            base -
            swell * Math.sin(x * wave + phase) -
            swell * 0.4 * Math.sin(x * wave * 2.3 + phase),
        );
      }
      g.lineTo(width, horizon + 14);
      g.fill();
    };
    hill(58 * z, 24 * z, 0.0052, 0.6, '#a9c6e6', '#e3ebee');
    hill(34 * z, 15 * z, 0.0081, 2.4, '#b7c9b4', '#f0e2b4');

    // Rặng cây xa ở chân trời.
    for (let x = textRight - 120; x < width + 20; x += rnd.range(7, 15)) {
      const r = rnd.range(7, 16) * z;
      g.globalAlpha = 0.85;
      disc(
        g,
        x,
        horizon - r * 0.45,
        r,
        r * 0.9,
        rnd.pick(['#d9a13a', '#c98a2c', '#e4b558', '#b98d3c', '#cf7a34']),
      );
      g.globalAlpha = 0.5;
      disc(g, x + r * 0.25, horizon - r * 0.8, r * 0.55, r * 0.45, '#ffe09a');
    }
    g.globalAlpha = 1;

    g.fillStyle = linear(
      g,
      [0, horizon, 0, height],
      [0, '#f3dd97'],
      [0.35, '#dcbf62'],
      [1, '#b9a04a'],
    );
    g.fillRect(0, horizon, width, depth);
    for (let i = 0; i < width * 1.3; i++) {
      const s = rnd.next() ** 0.7;
      const x = rnd.range(0, width);
      const y = horizon + depth * s;
      g.globalAlpha = rnd.range(0.2, 0.6);
      g.strokeStyle = rnd.pick(['#a08a34', '#fbe9a6', '#8d9440', '#e9cd74', '#c08a2c']);
      g.lineWidth = 0.6 + s;
      g.beginPath();
      g.moveTo(x, y);
      g.lineTo(x + rnd.range(-2, 3) * (0.4 + s), y - (2 + 9 * s));
      g.stroke();
    }
    g.globalAlpha = 1;

    /** Đường nhìn theo phối cảnh: `s` = 0 ở chân trời, 1 ở mép dưới màn. */
    const road = (s: number) => ({
      x: middle + (250 * s ** 1.5 - 62 * Math.sin(Math.PI * s ** 0.8)) * z,
      y: horizon + depth * s,
      half: (2 + 150 * s ** 1.35) * z,
    });
    const strip = (from: number, to: number) => {
      const path = new Path2D();
      for (let i = 0; i <= 40; i++) {
        const r = road(i / 40);
        path.lineTo(r.x + r.half * from, r.y);
      }
      for (let i = 40; i >= 0; i--) {
        const r = road(i / 40);
        path.lineTo(r.x + r.half * to, r.y);
      }
      path.closePath();
      return path;
    };
    g.fillStyle = 'rgba(140,100,40,.35)';
    g.fill(strip(-1.12, 1.12));
    g.fillStyle = linear(
      g,
      [0, horizon, 0, height],
      [0, '#fff0cc'],
      [0.4, '#f0d6a4'],
      [1, '#d9b680'],
    );
    g.fill(strip(-1, 1));
    g.fillStyle = 'rgba(150,105,55,.2)';
    g.fill(strip(-0.58, -0.36));
    g.fill(strip(0.3, 0.52));

    g.save();
    g.clip(strip(-1, 1));
    // Bóng cây loang lổ và vệt nắng nằm ngang mặt đường.
    for (let i = 0; i < 46; i++) {
      const s = rnd.next() ** 0.6;
      const r = road(s);
      const color = i % 3 ? 'rgba(112,72,38,.2)' : 'rgba(255,244,196,.5)';
      disc(
        g,
        r.x + rnd.range(-1, 1) * r.half,
        r.y,
        r.half * rnd.range(0.16, 0.5),
        2 + 8 * s * rnd.next(),
        color,
      );
    }
    g.restore();

    // Cây hai bên đường, vẽ từ xa tới gần: [độ sâu, bên trái hay phải, chiều cao, sắc lá].
    for (const [s, side, h, tone] of [
      [0.03, -1, 62, 1],
      [0.03, 1, 58, 0],
      [0.09, 1, 92, 1],
      [0.1, -1, 104, 2],
      [0.22, 1, 150, 0],
      [0.26, -1, 178, 1],
      [0.5, 1, 212, 2],
      [0.56, -1, 318, 0],
    ] as const) {
      const r = road(s);
      paintTree(
        g,
        rnd,
        r.x + side * (r.half * 1.12 + (6 + 26 * s) * z),
        r.y + 2,
        h * z,
        CROWNS[tone]!,
      );
    }
    const margin = width - card.x - card.w;
    if (margin > 60)
      paintTree(g, rnd, width - margin * 0.3, horizon + depth * 0.62, 330 * z, CROWNS[1]!);
    paintTree(g, rnd, card.x + card.w * 0.74, horizon + depth * 0.2, 96 * z, CROWNS[0]!);
    paintTree(g, rnd, card.x + card.w * 0.93, horizon + depth * 0.1, 74 * z, CROWNS[2]!);

    // Lá rụng: dày hai bên vệ đường, thưa ở giữa.
    for (let i = 0; i < 230; i++) {
      const s = rnd.next() ** 0.55;
      const r = road(s);
      const across =
        (rnd.next() < 0.5 ? -1 : 1) * rnd.range(0.55, 2.1) * (rnd.next() < 0.2 ? 0.4 : 1);
      const size = (2 + 10 * s) * z * rnd.range(0.7, 1.2);
      g.save();
      g.translate(r.x + r.half * across, r.y);
      g.scale(1, 0.5);
      g.rotate(rnd.range(0, TAU));
      g.scale(size, size);
      (rnd.next() < 0.7 ? mapleLeaf : leaf)(g, rnd.pick(AUTUMN));
      g.restore();
    }

    // Cảnh tan dần vào sương trước khi chạm cột chữ bên trái.
    g.globalCompositeOperation = 'destination-in';
    g.fillStyle = linear(
      g,
      [textRight - 70, 0, textRight + 170 * z, 0],
      [0, 'rgba(0,0,0,0)'],
      [0.25, 'rgba(0,0,0,.12)'],
      [0.55, 'rgba(0,0,0,.62)'],
      [0.8, 'rgba(0,0,0,.94)'],
      [1, '#000'],
    );
    g.fillRect(0, 0, width, height);
    return settle(canvas);
  };

  const cloud = (g: Ctx, x: number, y: number, size: number, alpha: number) => {
    for (const [dx, dy, r] of [
      [-1.1, 0.16, 0.62],
      [-0.4, -0.12, 0.86],
      [0.42, -0.22, 0.98],
      [1.15, 0.1, 0.7],
      [0.1, 0.22, 1.1],
    ] as const) {
      const [cx, cy, R] = [x + dx * size, y + dy * size, r * size];
      g.save();
      g.translate(cx, cy);
      g.scale(1.25, 0.62);
      disc(
        g,
        0,
        0,
        R,
        R,
        radial(
          g,
          [0, 0, 0, 0, 0, R],
          [0, `rgba(255,255,255,${alpha})`],
          [0.45, `rgba(255,255,255,${alpha * 0.75})`],
          [1, 'rgba(255,255,255,0)'],
        ),
      );
      g.restore();
    }
  };

  return {
    layout() {
      const { height, wide } = stage;
      horizon = height - clamp(spaceBelowCard(stage) * 0.8, 96, 260);
      land = wide ? paintLand() : null;
    },
    sky(g, t) {
      const { width, height, wide, scale } = stage;
      const z = clamp(scale, 0.7, 1.3);
      const end = wide ? horizon : height * 0.6;
      g.fillStyle = linear(
        g,
        [0, 0, 0, end],
        [0, 'rgba(126,190,244,.72)'],
        [0.45, 'rgba(176,216,248,.6)'],
        [0.82, 'rgba(255,240,206,.62)'],
        [1, wide ? 'rgba(255,232,180,.7)' : 'rgba(255,240,206,0)'],
      );
      g.fillRect(0, 0, width, end);
      if (wide) {
        // Dưới chân trời, phần bên trái chỉ còn sương ấm nhạt dần.
        g.fillStyle = linear(
          g,
          [0, horizon, 0, height],
          [0, 'rgba(255,232,180,.7)'],
          [1, 'rgba(255,240,206,.15)'],
        );
        g.fillRect(0, horizon, width, height - horizon);
      }
      const span = width + 420 * z;
      for (const [at, y, size, speed] of [
        [0.08, 0.13, 44, 5],
        [0.36, 0.3, 34, 3.4],
        [0.52, 0.12, 58, 4.2],
        [0.78, 0.4, 40, 3],
      ] as const) {
        cloud(g, ((at * span + t * speed) % span) - 210 * z, end * y, size * z, 0.85);
      }
    },
    ground(g, t) {
      if (!land) return;
      const { width, height, textRight, scale } = stage;
      const z = clamp(scale, 0.7, 1.3);
      g.drawImage(land, 0, 0, width, height);
      // Sương sớm: các dải mỏng trôi ngang, dày lên rồi tan đi.
      for (let i = 0; i < 6; i++) {
        const life = 0.5 + 0.5 * Math.sin(t * 0.22 + i * 1.9);
        const x = lerp(textRight + 40, width, (i * 0.23 + t * 0.006) % 1.1);
        const y = horizon + (i % 3) * 24 * z - 10;
        g.save();
        g.translate(x, y);
        g.scale(260 * z, (20 + 8 * (i % 2)) * z);
        const edge = smooth(textRight - 60, textRight + 260, x);
        disc(
          g,
          0,
          0,
          1,
          1,
          radial(
            g,
            [0, 0, 0, 0, 0, 1],
            [0, `rgba(255,253,244,${0.62 * life * edge})`],
            [0.6, `rgba(255,253,244,${0.28 * life * edge})`],
            [1, 'rgba(255,253,244,0)'],
          ),
        );
        g.restore();
      }
    },
  };
}
