import { clamp, lerp, line, linear, type Point, radial, TAU } from './paint';
import type { Scene, Stage } from './stage';

interface Rocket {
  x0: number;
  x1: number;
  y1: number;
  age: number;
  colors: ColorPair;
  kind: number;
}
type ColorPair = readonly [string, string];
interface Spark {
  x: number;
  y: number;
  vx: number;
  vy: number;
  age: number;
  life: number;
  color: string;
  width: number;
  gravity: number;
  twinkles: boolean;
}

const COLORS: readonly ColorPair[] = [
  ['255,105,160', '255,214,230'],
  ['255,196,70', '255,244,205'],
  ['150,146,255', '226,225,255'],
  ['84,222,188', '214,255,240'],
  ['255,112,84', '255,216,190'],
];
/** Chỗ nổ theo tỉ lệ màn hình — chọn khoảng trời không bị cành, chữ hay thẻ che. */
const SKY_WIDE: readonly Point[] = [
  [0.49, 0.15],
  [0.515, 0.34],
  [0.955, 0.46],
  [0.5, 0.55],
  [0.535, 0.22],
];
const SKY_NARROW: readonly Point[] = [
  [0.5, 0.5],
  [0.8, 0.62],
  [0.25, 0.7],
];
const pick = <T>(items: readonly T[]) => items[Math.floor(Math.random() * items.length)]!;

/** Pháo hoa đêm xuân: tia bay lên, loé sáng, rồi nổ kiểu tròn, liễu rủ hoặc vòng kép. */
export function createFireworks(stage: Stage): Scene {
  let rockets: Rocket[] = [];
  let sparks: Spark[] = [];
  let flashes: { x: number; y: number; age: number; color: string; r: number }[] = [];
  let wait = 0.2;

  const launch = () => {
    const [x, y] = pick(stage.wide ? SKY_WIDE : SKY_NARROW);
    rockets.push({
      x0: stage.width * (x + (Math.random() - 0.5) * 0.05),
      x1: stage.width * (x + (Math.random() - 0.5) * 0.04),
      y1: stage.height * (y + (Math.random() - 0.5) * 0.08),
      age: 0,
      colors: pick(COLORS),
      kind: Math.random(),
    });
  };
  const burst = (x: number, y: number, { colors, kind }: Rocket) => {
    const size = (stage.wide ? 1.3 : 0.7) * clamp(stage.scale, 0.75, 1.25);
    const willow = kind >= 0.45 && kind < 0.75;
    const ring = kind >= 0.75;
    const count = ring ? 64 : willow ? 84 : 96;
    flashes.push({ x, y, age: 0, color: colors[0], r: 150 * size });
    for (let i = 0; i < count; i++) {
      const a = ring ? (i / count) * TAU : Math.random() * TAU;
      const speed =
        size *
        (ring
          ? i % 2
            ? 205
            : 150
          : (willow ? 70 : 60) + Math.sqrt(Math.random()) * (willow ? 120 : 190));
      sparks.push({
        x,
        y,
        vx: Math.cos(a) * speed,
        vy: Math.sin(a) * speed,
        age: 0,
        life: (willow ? 2.6 : 1.8) * (0.75 + Math.random() * 0.5),
        color: willow ? (i % 5 ? '255,190,90' : '255,240,200') : colors[i % 3 ? 0 : 1],
        width: willow ? 1.5 : 2,
        gravity: willow ? 62 : 34,
        twinkles: Math.random() < 0.3,
      });
    }
  };

  return {
    sky(g, _t, dt) {
      wait -= dt;
      if (wait <= 0) {
        wait = 0.45 + Math.random() * 0.8;
        launch();
      }
      g.save();
      g.globalCompositeOperation = 'lighter';
      g.lineCap = 'round';

      rockets = rockets.filter((p) => {
        p.age += dt / 1.05;
        const rise = 1 - (1 - Math.min(p.age, 1)) ** 2.2;
        const x = lerp(p.x0, p.x1, rise) + Math.sin(p.age * 14) * 1.5;
        const y = lerp(stage.height + 10, p.y1, rise);
        g.strokeStyle = linear(
          g,
          [x, y, x, y + 58],
          [0, `rgba(255,226,170,${0.95 * stage.fade(x, y)})`],
          [1, 'rgba(255,170,80,0)'],
        );
        g.lineWidth = 2.2;
        line(g, x, y, x + 1, y + 58 * (1 - rise * 0.6));
        if (p.age < 1) return true;
        burst(x, y, p);
        return false;
      });

      flashes = flashes.filter((f) => {
        f.age += dt / 0.55;
        const alpha = Math.max(0, 1 - f.age) ** 2 * 0.3 * stage.fade(f.x, f.y);
        g.fillStyle = radial(
          g,
          [f.x, f.y, 0, f.x, f.y, f.r],
          [0, `rgba(255,250,235,${alpha})`],
          [0.25, `rgba(${f.color},${alpha * 0.7})`],
          [1, `rgba(${f.color},0)`],
        );
        g.fillRect(f.x - f.r, f.y - f.r, f.r * 2, f.r * 2);
        return f.age < 1;
      });

      const drag = Math.exp(-dt * 1.6);
      sparks = sparks.filter((p) => {
        p.age += dt;
        p.vx *= drag;
        p.vy = p.vy * drag + p.gravity * dt;
        p.x += p.vx * dt;
        p.y += p.vy * dt;
        const left = 1 - p.age / p.life;
        if (left <= 0) return false;
        const twinkle =
          p.twinkles && left < 0.55 ? 0.35 + 0.65 * Math.abs(Math.sin(p.age * 22 + p.x)) : 1;
        const alpha = Math.min(1, left * 1.5) * stage.fade(p.x, p.y) * twinkle;
        g.strokeStyle = `rgba(${p.color},${alpha * 0.42})`;
        g.lineWidth = p.width * 2.1;
        line(g, p.x, p.y, p.x - p.vx * 0.1, p.y - p.vy * 0.1);
        g.strokeStyle = `rgba(${p.color},${alpha})`;
        g.lineWidth = p.width * (0.5 + 0.5 * left);
        line(g, p.x, p.y, p.x - p.vx * 0.06, p.y - p.vy * 0.06);
        return true;
      });
      g.restore();
    },
  };
}
