import { paintTrunk, TRUNK_W } from './branch';
import { GRASS_H, type Meadow, paintGrass } from './grass';
import {
  clamp,
  disc,
  FLAME,
  flamePetal,
  lerp,
  line,
  linear,
  radial,
  random,
  settle,
  sheet,
  smooth,
  TAU,
} from './paint';
import { type Scene, spaceBelowCard, type Stage } from './stage';
import { createStars } from './stars';

const NIGHT_MEADOW: Meadow = {
  layers: [
    ['#24433a', '#1b332e', 0.6],
    ['#2c5140', '#16292a', 0.95],
  ],
  blades: ['#3b6b4a', '#2f5a42', '#4a7d52', '#27493a'],
  petal: flamePetal,
  petals: FLAME,
};
interface Firefly {
  /** Tâm vùng bay và biên độ. */
  x: number;
  y: number;
  roam: number;
  speed: number;
  phase: number;
  blink: number;
  size: number;
}

/** Dải Ngân Hà: hàng nghìn sao li ti trên một vệt sáng mờ, vẽ sẵn một lần. */
function paintMilkyWay(width: number, height: number): HTMLCanvasElement {
  const rnd = random(41);
  const [canvas, g] = sheet(width, height, 1);
  const at = (k: number) =>
    [lerp(width * 0.3, width * 0.92, k), lerp(-20, height * 0.86, k)] as const;
  for (let i = 0; i < 26; i++) {
    const [x, y] = at(i / 25);
    const r = height * rnd.range(0.1, 0.17);
    const color = rnd.pick(['120,140,255', '150,120,230', '90,150,230']);
    disc(
      g,
      x + rnd.range(-30, 30),
      y,
      r,
      r,
      radial(g, [x, y, 0, x, y, r], [0, `rgba(${color},.07)`], [1, `rgba(${color},0)`]),
    );
  }
  for (let i = 0; i < width * 0.9; i++) {
    const [x, y] = at(rnd.next());
    const off = (rnd.next() + rnd.next() + rnd.next() - 1.5) * height * 0.2;
    const r = rnd.range(0.3, 0.9);
    g.globalAlpha = rnd.range(0.15, 0.7);
    disc(g, x + off * 0.8, y - off * 0.6, r, r, rnd.pick(['#ffffff', '#cfd8ff', '#ffe9c4']));
  }
  return settle(canvas);
}

/** Đêm hè: trời sao, dải Ngân Hà, sao băng và đom đóm bay quanh gốc phượng. */
export function createSummerNight(stage: Stage): Scene {
  const stars = createStars(stage, 5200, '#eef1ff');
  let galaxy: HTMLCanvasElement;
  let trunk: HTMLCanvasElement | null = null;
  let grass: HTMLCanvasElement | null = null;
  let flies: Firefly[] = [];
  let meteor = { age: 0, x: 0.42, y: 0.1 };

  return {
    layout() {
      stars.layout();
      const { width, height, wide, scale, textRight } = stage;
      galaxy = paintMilkyWay(width, height);
      trunk = wide ? paintTrunk(height, clamp(scale, 0.7, 1.3)) : null;
      const top = clamp(spaceBelowCard(stage) * 0.16, 14, 38);
      const rise = (x: number) =>
        top * smooth(textRight - 170, textRight + 150, x) * (1 + 0.1 * Math.sin(x * 0.012));
      grass = wide ? paintGrass(stage, rise, NIGHT_MEADOW) : null;
      const rnd = random(27);
      flies = Array.from({ length: Math.round(clamp(width / 42, 14, 40)) }, (_, i) => ({
        // Hai phần ba bay sát cỏ, còn lại lên cao tới tán cây.
        x: wide ? rnd.range(textRight + 20, width - 20) : rnd.range(10, width - 10),
        y: height * (i % 3 ? rnd.range(0.66, 0.95) : rnd.range(0.2, 0.66)),
        roam: rnd.range(26, 70),
        speed: rnd.range(0.16, 0.42),
        phase: rnd.range(0, TAU),
        blink: rnd.range(0.7, 1.7),
        size: rnd.range(1.5, 2.6),
      }));
    },

    sky(g, t, dt) {
      g.globalAlpha = 0.9;
      g.drawImage(galaxy, 0, 0, stage.width, stage.height);
      g.globalAlpha = 1;
      stars.sky(g, t, dt);

      // Sao băng: mỗi 7 giây một vệt, dài chưa tới một giây.
      meteor.age += dt;
      if (meteor.age > 7) {
        meteor = { age: 0, x: 0.38 + Math.random() * 0.2, y: 0.08 + Math.random() * 0.14 };
      }
      const k = (meteor.age - 1.4) / 0.9;
      if (k > 0 && k < 1) {
        const x = stage.width * meteor.x + k * 230;
        const y = stage.height * meteor.y + k * 96;
        const alpha = Math.sin(k * Math.PI) * stage.fade(x, y);
        g.strokeStyle = linear(
          g,
          [x, y, x - 120, y - 50],
          [0, `rgba(255,255,255,${alpha})`],
          [1, 'rgba(180,200,255,0)'],
        );
        g.lineWidth = 1.8;
        g.lineCap = 'round';
        line(g, x, y, x - 120, y - 50);
      }
    },

    ground(g, t) {
      const { width, height } = stage;
      if (grass) g.drawImage(grass, 0, height - GRASS_H, width, GRASS_H);
      if (trunk) g.drawImage(trunk, width - TRUNK_W, 0, TRUNK_W, height);
      g.save();
      g.globalCompositeOperation = 'lighter';
      for (const f of flies) {
        const a = t * f.speed + f.phase;
        const x = f.x + Math.sin(a * 1.3) * f.roam + Math.sin(a * 2.9 + 1) * f.roam * 0.35;
        const y = f.y + Math.cos(a) * f.roam * 0.55 + Math.sin(a * 2.3) * f.roam * 0.2;
        // Loé lên rồi tắt dần, có lúc tối hẳn như đom đóm thật.
        const light = Math.max(0, Math.sin(t * f.blink + f.phase * 3)) ** 1.6 * stage.fade(x, y);
        if (light < 0.02) continue;
        const r = f.size * 9;
        disc(
          g,
          x,
          y,
          r,
          r,
          radial(
            g,
            [x, y, 0, x, y, r],
            [0, `rgba(226,255,120,${0.75 * light})`],
            [0.25, `rgba(190,240,80,${0.3 * light})`],
            [1, 'rgba(160,220,60,0)'],
          ),
        );
        disc(g, x, y, f.size, f.size, `rgba(255,255,205,${light})`);
      }
      g.restore();
    },
  };
}
