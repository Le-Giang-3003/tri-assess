import { BRANCH_W } from './branch';
import { createFireworks } from './fireworks';
import { GRASS_H, type Meadow, paintGrass } from './grass';
import {
  clamp,
  type Ctx,
  disc,
  line,
  linear,
  PEACH,
  peachPetal,
  type Point,
  radial,
  settle,
  sheet,
  smooth,
  TAU,
} from './paint';
import { drawPupil, type Pose } from './pupil';
import { type Scene, spaceBelowCard, type Stage } from './stage';

const MEADOW: Meadow = {
  layers: [
    ['#e3f0bf', '#cbe39a', 0.6],
    ['#cfe79a', '#a5d06b', 0.95],
  ],
  blades: ['#8fc254', '#a7d46c', '#7db048', '#bfe38a'],
  petal: peachPetal,
  petals: PEACH,
};
const WISH = 'Chúc Mừng Năm Mới';
const SCROLL_W = 74;
const SCROLL_H = 316;
/** Bao lì xì treo ở đầu các nhánh đào: vị trí theo toạ độ tờ vẽ cành, độ dài dây, lệch nhịp. */
const ENVELOPES: readonly (readonly [number, number, number, number])[] = [
  [124, 154, 20, 0],
  [212, 204, 10, 1.7],
  [372, 224, 6, 3.1],
];

/** Liễn đỏ viết chữ thư pháp, mỗi từ một dòng, hai đầu có trục gỗ. */
function paintScroll(): HTMLCanvasElement {
  const [canvas, g] = sheet(SCROLL_W + 16, SCROLL_H + 60, 3);
  g.translate(8, 6);
  g.save();
  g.shadowColor = 'rgba(120,20,20,.35)';
  g.shadowBlur = 18;
  g.shadowOffsetY = 9;
  g.fillStyle = linear(g, [0, 0, SCROLL_W, 0], [0, '#b81420'], [0.5, '#e0262f'], [1, '#b81420']);
  g.fillRect(4, 6, SCROLL_W - 8, SCROLL_H - 12);
  g.restore();
  g.strokeStyle = '#ffd766';
  g.lineWidth = 1.4;
  g.strokeRect(9, 15, SCROLL_W - 18, SCROLL_H - 30);
  g.lineWidth = 0.7;
  g.strokeRect(12, 18, SCROLL_W - 24, SCROLL_H - 36);
  for (const y of [0, SCROLL_H - 9]) {
    g.fillStyle = linear(g, [0, y, 0, y + 9], [0, '#ffe08a'], [0.5, '#d99a2b'], [1, '#8f5a12']);
    g.beginPath();
    g.roundRect(-3, y, SCROLL_W + 6, 9, 4);
    g.fill();
  }
  // Hoa đào ở đầu và cuối liễn.
  for (const y of [36, SCROLL_H - 36]) {
    for (let i = 0; i < 5; i++) {
      g.save();
      g.translate(SCROLL_W / 2, y);
      g.rotate((i * TAU) / 5);
      g.scale(10, 10);
      peachPetal(g, ['#ffd766', '#ffe9a8', '#fff6d6', '#e0a020']);
      g.restore();
    }
  }
  const words = WISH.split(' ');
  g.fillStyle = '#ffe08a';
  g.textAlign = 'center';
  g.textBaseline = 'middle';
  g.shadowColor = 'rgba(90,0,0,.5)';
  g.shadowBlur = 3;
  g.shadowOffsetY = 2;
  const step = (SCROLL_H - 116) / words.length;
  words.forEach((word, i) => {
    g.font = `italic 700 ${word.length > 3 ? 18 : 22}px Cambria, 'Times New Roman', serif`;
    g.fillText(word, SCROLL_W / 2, 58 + step * (i + 0.5));
  });
  g.shadowColor = 'transparent';
  for (let i = -4; i <= 4; i++) {
    g.strokeStyle = i % 2 ? '#e0262f' : '#ffd766';
    g.lineWidth = 1.5;
    line(g, SCROLL_W / 2, SCROLL_H, SCROLL_W / 2 + i * 1.6, SCROLL_H + 40 - Math.abs(i) * 2);
  }
  disc(g, SCROLL_W / 2, SCROLL_H + 4, 5, 5, '#ffd766');
  return settle(canvas);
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

/** Sáng mùng Một: hai bạn nhỏ mặc áo dài đốt pháo hoa, liễn chúc Tết và bao lì xì treo trên cành. */
export function createTet(stage: Stage): Scene {
  const scroll = paintScroll();
  let grass: HTMLCanvasElement | null = null;
  let rise = (_x: number) => 0;

  /** Chỗ đặt giàn pháo và cỡ hai bạn; `null` khi khoảng giữa chữ và thẻ quá hẹp. */
  const spot = () => {
    const from = stage.textRight + 22;
    const to = stage.card.x - 6;
    if (!stage.wide || to - from <= 150) return null;
    const size = Math.min(1.3 * clamp(stage.scale, 0.72, 1.35), (to - from) / 178);
    const x = (from + to) / 2;
    return { x, y: stage.height - rise(x) + 3, size };
  };
  const fireworks = createFireworks(stage, () => {
    const s = spot();
    return s && ([s.x, s.y - 34 * s.size] as Point);
  });

  const drawLauncher = (g: Ctx, t: number, x: number, y: number, size: number) => {
    g.save();
    g.translate(x, y);
    g.scale(size, size);
    disc(g, 0, 0, 27, 4.5, 'rgba(50,60,30,.25)');
    // Khói mỏng bay lên từ miệng ống.
    for (let i = 0; i < 4; i++) {
      const k = (t * 0.35 + i / 4) % 1;
      const r = 5 + k * 17;
      const sx = Math.sin(k * 5 + i) * 7 * k;
      const sy = -36 - k * 62;
      disc(
        g,
        sx,
        sy,
        r,
        r,
        radial(
          g,
          [sx, sy, 0, sx, sy, r],
          [0, `rgba(170,160,175,${0.32 * (1 - k)})`],
          [1, 'rgba(170,160,175,0)'],
        ),
      );
    }
    for (const [bx, h, color] of [
      [-13, 27, '#f59f00'],
      [13, 27, '#4f46e5'],
      [0, 34, '#e03131'],
    ] as const) {
      g.fillStyle = linear(
        g,
        [bx - 6.5, 0, bx + 6.5, 0],
        [0, color],
        [0.4, '#ffd8c2'],
        [0.55, color],
        [1, color],
      );
      g.fillRect(bx - 6.5, -h, 13, h);
      disc(g, bx, -h, 6.5, 2, '#5b2333');
      g.fillStyle = '#ffd43b';
      g.fillRect(bx - 6.5, -h + 6, 13, 2.4);
      g.fillRect(bx - 6.5, -7, 13, 2.4);
    }
    g.restore();
  };

  /** Bạn nam cầm nén hương châm pháo, bạn nữ giơ bao lì xì reo mừng. */
  const drawChildren = (g: Ctx, t: number, x: number, size: number) => {
    const boy: Pose = {
      time: t,
      lean: 0.06 + 0.03 * Math.sin(t * 1.7),
      hop: 0,
      head: -0.16 + 0.1 * Math.sin(t * 1.1),
      happy: Math.sin(t * 0.9) > 0,
      legs: [
        [0.2, 0.06],
        [-0.2, -0.24],
      ],
      arms: [
        [1.05, 1.42 + 0.05 * Math.sin(t * 3)],
        [-0.35, 0.1],
      ],
    };
    const bx = x - 62 * size;
    const by = stage.height - rise(bx) + 3;
    drawPupil(g, bx, by, size, 1, boy, {
      hair: '#1f1712',
      shoes: '#3b2a4a',
      aoDai: ['#3b5bdb', '#27409f'],
    });
    // Nén hương nối từ bàn tay phải tới miệng ống.
    g.save();
    g.translate(bx, by);
    g.scale(size, size);
    g.strokeStyle = '#9c4a2f';
    g.lineWidth = 1.6;
    line(g, 25, -59, 43, -47);
    const glow = 0.7 + 0.3 * Math.sin(t * 9);
    disc(
      g,
      43,
      -47,
      7,
      7,
      radial(
        g,
        [43, -47, 0, 43, -47, 7],
        [0, `rgba(255,150,40,${glow})`],
        [1, 'rgba(255,120,30,0)'],
      ),
    );
    disc(g, 43, -47, 1.7, 1.7, '#ffef9f');
    g.restore();

    const gx = x + 62 * size;
    const gy = stage.height - rise(gx) + 3;
    const hop = 9 * Math.max(0, Math.sin(t * 4.6)) ** 1.2;
    const wave = 0.16 * Math.sin(t * 6);
    drawPupil(
      g,
      gx,
      gy,
      size,
      1,
      {
        time: t,
        lean: 0,
        hop,
        head: 0.07 * Math.sin(t * 2.3),
        happy: true,
        facing: true,
        legs: [
          [0.1, 0.03],
          [-0.1, -0.03],
        ],
        arms: [
          [2.1 + wave, 2.75 + wave],
          [-2.1 + wave, -2.75 + wave],
        ],
      },
      { girl: true, hair: '#3a241a', shoes: '#c2182b', aoDai: ['#e8323f', '#a8142a'] },
    );
    g.save();
    g.translate(gx, gy);
    g.scale(size, size);
    // Bao lì xì trong bàn tay đang vẫy.
    g.translate(
      -7.5 - Math.sin(2.1 - wave) * 13 - Math.sin(2.75 - wave) * 13,
      -65 - hop + Math.cos(2.1 - wave) * 13 + Math.cos(2.75 - wave) * 13,
    );
    g.rotate(wave - 0.3);
    g.scale(0.42, 0.42);
    g.translate(0, -34);
    drawEnvelope(g);
    g.restore();
  };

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
    sky: fireworks.sky,
    ground(g, t) {
      const { width, height } = stage;
      if (grass) g.drawImage(grass, 0, height - GRASS_H, width, GRASS_H);
      const s = spot();
      if (!s) return;
      drawLauncher(g, t, s.x, s.y, s.size);
      drawChildren(g, t, s.x, s.size);
    },
    hanging(g, t) {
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
        const s = Math.min(z, (margin - 22) / SCROLL_W);
        const top = Math.max(card.y - 26, 150 * k);
        g.save();
        g.translate(width - margin / 2, 0);
        g.rotate(Math.sin(t * 0.8) * 0.012 + stage.wind * 0.0004);
        g.strokeStyle = '#d99a2b';
        g.lineWidth = 1.3;
        line(g, 0, 40 * k, 0, top - 20 * s);
        line(g, -SCROLL_W * 0.44 * s, top + 3, 0, top - 20 * s, SCROLL_W * 0.44 * s, top + 3);
        g.translate(0, top);
        g.scale(s, s);
        g.drawImage(scroll, -SCROLL_W / 2 - 8, -6, SCROLL_W + 16, SCROLL_H + 60);
        g.restore();
      }
      g.restore();
    },
  };
}
