import { BRANCH_W } from './branch';
import {
  clamp,
  type Ctx,
  disc,
  line,
  type Point,
  radial,
  random,
  settle,
  sheet,
  TAU,
} from './paint';
import type { Scene, Stage } from './stage';

type LanternKind = 'star' | 'red' | 'gold';
interface Hung {
  x: number;
  y: number;
  size: number;
  cord: number;
  kind: LanternKind;
  phase: number;
  /** Đèn không được thò xuống dưới mức này. */
  floor: number;
}

const MOON_R = 100;
/** Đèn treo trên cành: vị trí theo toạ độ tờ vẽ cành, cỡ, độ dài dây, kiểu, lệch nhịp. */
const ON_BRANCH: readonly (readonly [number, number, number, number, LanternKind, number])[] = [
  [124, 154, 34, 30, 'star', 0],
  [262, 82, 31, 64, 'red', 1.4],
  [384, 178, 25, 20, 'gold', 2.6],
];
const CRATERS: readonly (readonly [number, number, number])[] = [
  [-0.35, -0.25, 0.3],
  [0.12, -0.42, 0.2],
  [0.3, 0.05, 0.34],
  [-0.18, 0.34, 0.26],
  [0.45, -0.38, 0.12],
  [-0.62, 0.22, 0.14],
  [0.2, 0.58, 0.17],
  [-0.05, 0.02, 0.15],
];

function paintMoon(): HTMLCanvasElement {
  const R = MOON_R;
  const [canvas, g] = sheet(R * 2 + 4, R * 2 + 4);
  g.translate(R + 2, R + 2);
  g.fillStyle = radial(
    g,
    [-R * 0.3, -R * 0.35, R * 0.1, 0, 0, R],
    [0, '#fffdf2'],
    [0.6, '#fdf0c4'],
    [1, '#efcf86'],
  );
  g.beginPath();
  g.arc(0, 0, R, 0, TAU);
  g.fill();
  g.clip();
  for (const [x, y, r] of CRATERS) {
    const shade = radial(
      g,
      [x * R, y * R, 0, x * R, y * R, r * R],
      [0, 'rgba(196,158,86,.42)'],
      [0.7, 'rgba(206,170,100,.26)'],
      [1, 'rgba(206,170,100,0)'],
    );
    disc(g, x * R, y * R, r * R, r * R, shade);
  }
  return settle(canvas);
}

function tassel(g: Ctx, x: number, y: number, length: number, color: string) {
  disc(g, x, y, 0.07, 0.07, '#ffd166');
  g.lineWidth = 0.024;
  for (let i = -3; i <= 3; i++) {
    g.strokeStyle = i % 2 ? color : '#ffd166';
    g.beginPath();
    g.moveTo(x, y + 0.05);
    g.quadraticCurveTo(x + i * 0.018, y + length * 0.5, x + i * 0.032, y + length);
    g.stroke();
  }
}

/** Đèn ông sao năm cánh trong vòng tròn viền tua giấy. */
function paintStar(g: Ctx) {
  const points = Array.from({ length: 10 }, (_, i): Point => {
    const reach = i % 2 ? 0.43 : 1;
    const a = -Math.PI / 2 + (i * Math.PI) / 5;
    return [Math.cos(a) * reach, Math.sin(a) * reach];
  });
  for (let i = 0; i < 56; i++) {
    g.save();
    g.rotate((i / 56) * TAU);
    g.fillStyle = ['#ff6b9a', '#ffd166', '#5fd3a6'][i % 3]!;
    g.fill(new Path2D('M-.05-1.12L0-1.27L.05-1.12Z'));
    g.restore();
  }
  g.strokeStyle = '#e9b44c';
  g.lineWidth = 0.06;
  g.beginPath();
  g.arc(0, 0, 1.12, 0, TAU);
  g.stroke();
  const star = new Path2D();
  points.forEach(([x, y], i) => {
    const facet = new Path2D();
    facet.moveTo(0, 0);
    facet.lineTo(x, y);
    facet.lineTo(...points[(i + 1) % 10]!);
    g.fillStyle = i % 2 ? '#c81d2e' : '#ff4d3d';
    g.fill(facet);
    star.lineTo(x, y);
  });
  star.closePath();
  g.fillStyle = radial(
    g,
    [0, 0, 0, 0, 0, 0.95],
    [0, 'rgba(255,246,170,.98)'],
    [0.35, 'rgba(255,196,70,.62)'],
    [1, 'rgba(255,120,40,0)'],
  );
  g.fill(star);
  g.strokeStyle = '#ffe08a';
  g.lineJoin = 'round';
  g.lineWidth = 0.045;
  g.stroke(star);
  g.lineWidth = 0.02;
  for (const [x, y] of points) line(g, 0, 0, x, y);
  tassel(g, 0, 1.14, 0.95, '#ff5d6c');
  tassel(g, -0.72, 0.9, 0.6, '#5fd3a6');
  tassel(g, 0.72, 0.9, 0.6, '#ff6b9a');
}

/** Đèn lồng tròn có nan dọc và hai vành kim loại. */
function paintGlobe(g: Ctx, kind: 'red' | 'gold') {
  const [core, warm, edge, rib] =
    kind === 'red'
      ? (['#fff0a8', '#ff7a3c', '#c4161c', '#7d0b12'] as const)
      : (['#fff7c2', '#ffc145', '#e8830c', '#8f4a05'] as const);
  const skin = radial(g, [0, 0.08, 0.03, 0, 0, 1.02], [0, core], [0.42, warm], [1, edge]);
  disc(g, 0, 0, 1, 0.8, skin);
  g.strokeStyle = rib;
  g.globalAlpha = 0.42;
  g.lineWidth = 0.022;
  for (const rx of [0.26, 0.52, 0.76, 0.93]) {
    g.beginPath();
    g.ellipse(0, 0, rx, 0.8, 0, 0, TAU);
    g.stroke();
  }
  line(g, 0, -0.8, 0, 0.8);
  g.globalAlpha = 0.9;
  g.strokeStyle = '#ffd980';
  g.lineWidth = 0.035;
  for (let i = 0; i < 4; i++) {
    g.save();
    g.translate(0, 0.02);
    g.rotate((i * Math.PI) / 2);
    g.beginPath();
    g.ellipse(0, -0.17, 0.1, 0.17, 0, 0, TAU);
    g.stroke();
    g.restore();
  }
  g.globalAlpha = 1;
  for (const y of [-0.84, 0.84]) {
    g.fillStyle = '#d99a2b';
    g.beginPath();
    g.roundRect(-0.4, y - 0.075, 0.8, 0.15, 0.05);
    g.fill();
    g.fillStyle = '#ffe08a';
    g.fillRect(-0.36, y - 0.05, 0.72, 0.035);
  }
  tassel(g, 0, 0.98, 1, kind === 'red' ? '#e63946' : '#f59f00');
}

function paintLantern(kind: LanternKind): HTMLCanvasElement {
  const R = 52;
  const [canvas, g] = sheet(R * 3, R * 4.2);
  g.translate(R * 1.5, R * 1.62);
  g.scale(R, R);
  if (kind === 'star') paintStar(g);
  else paintGlobe(g, kind);
  g.strokeStyle = '#e9b44c';
  g.lineWidth = 0.04;
  line(g, 0, kind === 'star' ? -1.12 : -0.9, 0, -1.5);
  return settle(canvas);
}

/** Đêm trung thu: sao, trăng tròn có mây mỏng trôi qua, đèn ông sao và đèn lồng treo trên cành. */
export function createMidAutumn(stage: Stage): Scene {
  const moon = paintMoon();
  const lanterns = {
    star: paintLantern('star'),
    red: paintLantern('red'),
    gold: paintLantern('gold'),
  };
  let stars: { x: number; y: number; r: number; speed: number; phase: number }[] = [];

  return {
    layout() {
      const rnd = random(15);
      stars = Array.from({ length: Math.round((stage.width * stage.height) / 22000) }, () => ({
        x: rnd.range(0, stage.width),
        y: rnd.range(0, stage.height * 0.75),
        r: rnd.range(0.5, 1.5),
        speed: rnd.range(0.4, 1.5),
        phase: rnd.range(0, TAU),
      }));
    },

    sky(g, t) {
      for (const s of stars) {
        g.globalAlpha =
          stage.fade(s.x, s.y) * (0.3 + 0.55 * Math.abs(Math.sin(t * s.speed + s.phase)));
        disc(g, s.x, s.y, s.r, s.r, '#fff3d6');
      }
      g.globalAlpha = 1;

      const { card, scale, wide } = stage;
      const R = wide ? clamp(scale, 0.7, 1.3) * 76 : 27;
      const x = wide
        ? (stage.textRight + card.x) / 2 + 18 * clamp(scale, 0.7, 1.3)
        : stage.width * 0.63;
      const y = wide ? Math.max(R + 100 * clamp(scale, 0.8, 1.2), card.y * 0.62) : card.y * 0.46;
      g.fillStyle = radial(
        g,
        [x, y, R * 0.8, x, y, R * 4.6],
        [0, 'rgba(255,226,150,.38)'],
        [0.25, 'rgba(255,205,120,.14)'],
        [1, 'rgba(255,190,100,0)'],
      );
      g.fillRect(x - R * 5, y - R * 5, R * 10, R * 10);
      g.drawImage(moon, x - R - 2, y - R - 2, R * 2 + 4, R * 2 + 4);
      g.save();
      g.beginPath();
      g.arc(x, y, R, 0, TAU);
      g.clip();
      for (let i = 0; i < 3; i++) {
        g.save();
        g.translate(
          x + Math.sin(t * 0.05 + i * 2.1) * R * 0.7 + (i - 1) * R * 0.5,
          y + R * (0.34 + 0.24 * i),
        );
        g.scale(R * (1.1 - 0.1 * i), R * 0.2);
        const mist = radial(
          g,
          [0, 0, 0, 0, 0, 1],
          [0, 'rgba(72,58,52,.34)'],
          [0.5, 'rgba(72,58,52,.18)'],
          [1, 'rgba(72,58,52,0)'],
        );
        disc(g, 0, 0, 1, 1, mist);
        g.restore();
      }
      g.restore();
    },

    hanging(g, t) {
      const { card, scale, branchScale: k, width, height } = stage;
      const hung = ON_BRANCH.map(([x, y, size, cord, kind, phase]): Hung => ({
        x: width + 4 - (BRANCH_W - x) * k,
        y: (y - 6) * k,
        size: size * clamp(scale, 0.7, 1.3),
        cord: cord * k,
        kind,
        phase,
        floor: card.y - 14,
      }));
      // Thêm một đèn ông sao lớn ở lề phải nếu lề đủ rộng để không chạm thẻ đăng nhập.
      const margin = width - card.x - card.w;
      if (stage.wide && margin > 70) {
        const x = width - margin / 2 + 3;
        hung.push({
          x,
          y: Math.max(6, (52 - (BRANCH_W - (width + 4 - x) / k - 600) * 0.3) * k),
          size: Math.min(46 * clamp(scale, 0.8, 1.3), (margin / 2 - 13) / 1.27),
          cord: card.y * 0.92,
          kind: 'star',
          phase: 4,
          floor: height,
        });
      }
      g.save();
      g.beginPath();
      g.rect(0, 0, width, height);
      g.roundRect(card.x, card.y, card.w, card.h, 18);
      g.clip('evenodd');
      for (const { x, y, size, cord, kind, phase, floor } of hung) {
        const room = floor - y;
        if (room < 62) continue;
        const R = Math.min(size, (room - 10) / 3.5);
        const drop = Math.min(cord, room - R * 3.45);
        const calm = Math.min(1, 70 / (drop + R * 1.5));
        const flicker =
          0.82 + 0.1 * Math.sin(t * 5.3 + phase * 3) + 0.08 * Math.sin(t * 8.9 + phase);
        g.save();
        g.translate(x, y);
        g.rotate((Math.sin(t * 1.05 + phase) * 0.085 + stage.wind * 0.002) * calm);
        g.strokeStyle = 'rgba(233,190,110,.85)';
        g.lineWidth = 1.1;
        line(g, 0, 0, 0, drop);
        g.translate(0, drop + R * 1.5);
        const glow = kind === 'gold' ? '255,186,80' : '255,120,60';
        g.globalCompositeOperation = 'lighter';
        g.fillStyle = radial(
          g,
          [0, 0, 0, 0, 0, R * 2.9],
          [0, `rgba(${glow},${0.5 * flicker})`],
          [0.35, `rgba(${glow},${0.2 * flicker})`],
          [1, `rgba(${glow},0)`],
        );
        g.fillRect(-R * 3, -R * 3, R * 6, R * 6);
        g.globalCompositeOperation = 'source-over';
        g.drawImage(lanterns[kind], -R * 1.5, -R * 1.62, R * 3, R * 4.2);
        g.restore();
      }
      g.restore();
    },
  };
}
