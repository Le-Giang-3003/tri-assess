import { type Branch, BRANCH_H, BRANCH_W, paintBranch } from './branch';
import { createFireworks } from './fireworks';
import { createMidAutumn } from './lanterns';
import {
  APRICOT,
  apricotPetal,
  AUTUMN,
  clamp,
  type Ctx,
  disc,
  FLAME,
  flamePetal,
  leaf,
  linear,
  mapleLeaf,
  PEACH,
  peachPetal,
  radial,
  random,
  settle,
  sheet,
  snowflake,
  TAU,
} from './paint';
import { createSchoolyard } from './schoolyard';
import type { Season } from './season';
import { createSnowfield } from './snowfield';
import { type Box, type Scene, spaceBelowCard, type Stage } from './stage';

export interface SeasonOptions {
  shell: HTMLElement;
  /** Lớp sau nội dung trang và lớp trước nội dung trang. */
  back: HTMLCanvasElement;
  front: HTMLCanvasElement;
  rays: HTMLElement | null;
  season: Season;
  dark: boolean;
  /** Người dùng bật "giảm chuyển động": vẽ đúng một khung tĩnh. */
  still: boolean;
}

/** Vật rơi: số lượng ở màn 1366px, cỡ nhỏ và lớn nhất, tốc độ rơi, sức gió, tỉ lệ đọng lại trên thẻ. */
const FALL = {
  spring: { count: 72, size: [9, 22], speed: 30, wind: 16, lands: 0.62 },
  summer: { count: 44, size: [11, 25], speed: 38, wind: 12, lands: 0.62 },
  autumn: { count: 46, size: [15, 38], speed: 42, wind: 26, lands: 0.62 },
  winter: { count: 150, size: [3.2, 11], speed: 34, wind: 9, lands: 0.9 },
} as const;
/** Cánh hoa có sẵn trên nóc thẻ lúc mở trang; mùa đông dùng lớp tuyết thay thế. */
const SETTLED = {
  spring: { count: 9, size: 15 },
  summer: { count: 6, size: 18 },
  autumn: { count: 6, size: 25 },
} as const;
const SNOW_STEP = 3;

interface Flake {
  x: number;
  y: number;
  /** 0 là xa, 1 là gần. */
  depth: number;
  size: number;
  kind: number;
  speed: number;
  sway: number;
  angle: number;
  flip: number;
  spin: number;
  flipSpeed: number;
  dx: number;
  dy: number;
  lands: boolean;
}
interface Settled {
  x: number;
  kind: number;
  size: number;
  angle: number;
  /** 0 là đang nằm yên; lớn hơn 0 là đang bị thổi bay, tới 1 thì mất. */
  leaving: number;
}

/** Mỗi loại vật rơi có bản nét và bản hơi mờ cho vật ở rất xa hoặc rất gần. */
function paintSprites(season: Season, dark: boolean) {
  const S = 64;
  const winter = season === 'winter';
  const shapes: ((g: Ctx) => void)[] = {
    spring: () => [
      ...PEACH.map((m) => (g: Ctx) => peachPetal(g, m)),
      ...APRICOT.map((m) => (g: Ctx) => apricotPetal(g, m)),
    ],
    summer: () => FLAME.map((m) => (g: Ctx) => flamePetal(g, m)),
    autumn: () =>
      AUTUMN.flatMap((m) => [
        (g: Ctx) => mapleLeaf(g, m),
        (g: Ctx) => mapleLeaf(g, m),
        (g: Ctx) => leaf(g, m),
      ]),
    // Bông tuyết sáu cánh chỉ chiếm một phần ba, còn lại là hạt tròn.
    winter: () => [snowflake, snowflake, snowDot, snowDot, snowDot, snowDot],
  }[season]();
  const tint = dark ? '#f1f6ff' : '#8fb0dc';

  function snowDot(g: Ctx) {
    const clear = dark ? 'rgba(241,246,255,0)' : 'rgba(143,176,220,0)';
    const r = 0.68;
    disc(g, 0, 0, r, r, radial(g, [0, 0, 0, 0, 0, r], [0, tint], [0.55, tint], [1, clear]));
  }
  return shapes.map((shape) =>
    [0, 1.3].map((blur) => {
      const [canvas, g] = sheet(S * 1.5, S * 1.5, 1.5);
      if (blur) g.filter = `blur(${blur * 1.5}px)`;
      g.translate(S * 0.75, S * 0.75);
      if (winter) {
        g.scale(S * 0.5, S * 0.5);
        shape(g);
        if (!dark && shape === snowflake) {
          g.globalCompositeOperation = 'source-in';
          g.fillStyle = tint;
          g.fillRect(-2, -2, 4, 4);
        }
      } else {
        g.scale(S * 0.62, S * 0.62);
        g.translate(0, 0.5);
        shape(g);
      }
      return settle(canvas);
    }),
  );
}

function createScene(season: Season, stage: Stage): Scene {
  if (season === 'summer') return createSchoolyard(stage);
  if (season === 'winter') return createSnowfield(stage);
  // Pháo hoa và trăng cần trời đêm nên chỉ có ở nền tối.
  if (!stage.dark) return {};
  return season === 'spring' ? createFireworks(stage) : createMidAutumn(stage);
}

/**
 * Hiệu ứng theo mùa của màn đăng nhập: canvas 2D thuần, chỉ trang trí, không đụng nội dung trang.
 * Trả về hàm dừng và dọn dẹp.
 */
export function startSeason({ shell, back, front, rays, season, dark, still }: SeasonOptions) {
  const gs = back.getContext('2d');
  const gt = front.getContext('2d');
  const card = shell.querySelector('.login-panel');
  if (!gs || !gt || !card) return () => undefined;

  const winter = season === 'winter';
  const fall = FALL[season];
  const branch = paintBranch(season);
  const lowBranch: Branch | null = season === 'spring' ? paintBranch('apricot') : null;
  const sprites = paintSprites(season, dark);

  const boxOf = (element: Element): Box => {
    const e = element.getBoundingClientRect();
    const s = shell.getBoundingClientRect();
    return { x: e.left - s.left, y: e.top - s.top, w: e.width, h: e.height };
  };
  let texts: Box[] = [];
  const stage: Stage = {
    width: 0,
    height: 0,
    scale: 1,
    branchScale: 0,
    card: boxOf(card),
    wide: true,
    textRight: 0,
    textBottom: 0,
    wind: 0,
    dark,
    fade(x, y) {
      let alpha = 1;
      for (const b of texts) {
        const ex = Math.max(b.x - x, x - b.x - b.w, 0);
        const ey = Math.max(b.y - y, y - b.y - b.h, 0);
        alpha = Math.min(alpha, 0.2 + 0.8 * Math.min(1, Math.hypot(ex, ey) / 46));
      }
      return alpha;
    },
  };
  const scene = createScene(season, stage);
  let pixelRatio = 1;
  let flakes: Flake[] = [];
  let settled: Settled[] = [];
  /** Độ dày lớp tuyết trên nóc thẻ, cứ `SNOW_STEP` px một điểm. */
  let snowCap: number[] = [];

  const spawn = (anywhere: boolean): Flake => {
    const depth = Math.random() ** 1.5;
    const [min, max] = fall.size;
    return {
      x: Math.random() * stage.width * 1.25 - stage.width * 0.05,
      y: anywhere ? Math.random() * stage.height : -40 - Math.random() * 60,
      depth,
      size: min + (max - min) * depth,
      kind: Math.floor(Math.random() * sprites.length),
      speed: fall.speed * (0.55 + depth * 0.9) * (0.85 + Math.random() * 0.3),
      sway: Math.random() * TAU,
      angle: Math.random() * TAU,
      flip: Math.random() * TAU,
      spin: (Math.random() - 0.5) * 1.6,
      flipSpeed: 0.8 + Math.random() * 1.7,
      dx: 0,
      dy: 0,
      lands: Math.random() < fall.lands,
    };
  };

  const layout = () => {
    const { width, height } = shell.getBoundingClientRect();
    pixelRatio = Math.min(devicePixelRatio, 2);
    for (const canvas of [back, front]) {
      canvas.width = width * pixelRatio;
      canvas.height = height * pixelRatio;
    }
    const scale = width < 900 ? Math.max(0.42, (width / 1366) * 0.95 + 0.12) : width / 1366;
    texts = [
      ...shell.querySelectorAll(
        '.login-intro-copy, .login-illustration, .login-highlights, .login-brand > *',
      ),
    ]
      .map(boxOf)
      .filter((b) => b.w > 0);
    const wide = width >= 1024;
    // Chữ ở nửa dưới màn quyết định cảnh dưới đất bắt đầu từ đâu.
    const low = texts.filter((b) => b.y > height * 0.45 && b.w < width * 0.9);
    Object.assign(stage, {
      width,
      height,
      wide,
      card: boxOf(card),
      scale: Math.min(
        width < 900 ? scale : clamp(scale, 0.72, 1.35),
        // Điện thoại: chừa chỗ cho logo.
        width < 480 ? (width - 165) / BRANCH_W : Infinity,
      ),
      textRight: wide ? Math.max(0, ...low.map((b) => b.x + b.w)) : 0,
      textBottom: Math.max(0, ...texts.map((b) => b.y + b.h)),
    } satisfies Partial<Stage>);

    const density = Math.min(width / 1366, 1.4) * (width < 900 ? 0.8 : 1);
    const count = Math.round(fall.count * density);
    while (flakes.length < count) flakes.push(spawn(true));
    flakes.length = count;

    const points = Math.ceil(stage.card.w / SNOW_STEP) + 1;
    if (snowCap.length !== points) {
      snowCap = Array.from({ length: points }, (_, i) => {
        const edge = Math.min(i, points - 1 - i) * SNOW_STEP;
        const bumps =
          2.8 * Math.sin(i * 0.075) + 1.8 * Math.sin(i * 0.21 + 2) + 0.7 * Math.sin(i * 0.6);
        return Math.min(1, edge / 26) * (8 + bumps);
      });
    }
    if (!settled.length && season !== 'winter') {
      const rnd = random(21);
      settled = Array.from({ length: SETTLED[season].count }, () => ({
        x: stage.card.x + rnd.range(18, stage.card.w - 18),
        kind: Math.floor(rnd.range(0, sprites.length)),
        size: SETTLED[season].size * rnd.range(0.8, 1.15),
        angle: rnd.range(-1.4, 1.4),
        leaving: 0,
      }));
    }
    scene.layout?.();
  };

  // ── Chuột tạo gió ───────────────────────────────────────────────────────────
  const mouse = { x: -1000, y: -1000, vx: 0, vy: 0 };
  const onPointerMove = (e: PointerEvent) => {
    const s = shell.getBoundingClientRect();
    const x = e.clientX - s.left;
    const y = e.clientY - s.top;
    if (mouse.x > -999) {
      mouse.vx += (x - mouse.x) * 0.5;
      mouse.vy += (y - mouse.y) * 0.5;
    }
    mouse.x = x;
    mouse.y = y;
  };

  /** Vật rơi chạm nóc thẻ: tuyết dày thêm, cánh hoa và lá nằm lại. */
  const land = (p: Flake) => {
    if (!winter) {
      settled.push({ x: p.x, kind: p.kind, size: p.size, angle: p.angle % TAU, leaving: 0 });
      const resting = settled.filter((s) => !s.leaving);
      if (resting.length > 16) resting[0]!.leaving = 0.001;
      return;
    }
    const centre = Math.round((p.x - stage.card.x) / SNOW_STEP);
    for (let j = -5; j <= 5; j++) {
      const i = centre + j;
      const depth = snowCap[i];
      if (depth === undefined) continue;
      const edge = Math.min(i, snowCap.length - 1 - i) * SNOW_STEP;
      const most = 16 * Math.min(1, edge / 30);
      snowCap[i] = Math.min(depth + p.size * 0.045 * Math.exp((-j * j) / 7), most);
    }
  };

  const moveFlake = (p: Flake, dt: number): Flake => {
    const { width, height } = stage;
    p.sway += dt * (1.1 + p.depth * 0.4);
    p.angle += p.spin * dt;
    p.flip += p.flipSpeed * dt;
    const near = Math.exp(-((p.x - mouse.x) ** 2 + (p.y - mouse.y) ** 2) / 9000);
    p.dx += (mouse.vx * near * 9 - p.dx * 1.5) * dt * 3;
    p.dy += (mouse.vy * near * 7 - p.dy * 1.5) * dt * 3;
    const before = p.y;
    const drift = Math.sin(p.sway) * (winter ? 13 : 26) * (0.5 + p.depth);
    p.x += (stage.wind * (0.4 + p.depth) + drift + p.dx) * dt;
    p.y += (p.speed * (winter ? 1 : 0.82 + 0.36 * Math.cos(p.sway * 2)) + p.dy) * dt;

    const c = stage.card;
    const at = clamp(Math.round((p.x - c.x) / SNOW_STEP), 0, snowCap.length - 1);
    const roof = c.y - (winter ? (snowCap[at] ?? 0) : 1);
    const overCard = p.x > c.x + 14 && p.x < c.x + c.w - 14;
    if (p.lands && overCard && before <= roof && p.y > roof) {
      land(p);
      return spawn(false);
    }
    return p.y > height + 50 || p.x < -90 || p.x > width * 1.25 ? spawn(false) : p;
  };

  const drawFlake = (g: Ctx, p: Flake) => {
    const blurred = p.depth > (winter ? 0.86 : 0.9) || (!winter && p.depth < 0.16);
    g.save();
    g.translate(p.x, p.y);
    g.globalAlpha =
      stage.fade(p.x, p.y) * (winter ? (dark ? 0.45 : 0.5) + 0.5 * p.depth : 0.55 + 0.45 * p.depth);
    g.rotate(p.angle);
    if (!winter) {
      // Lật cánh quanh trục dọc, không để mỏng tới mức biến mất.
      const c = Math.cos(p.flip);
      const across = Math.abs(c) < 0.14 ? 0.14 * Math.sign(c || 1) : c;
      g.transform(1, Math.sin(p.flip * 0.7) * 0.25, 0, across, 0, 0);
    }
    const s = p.size * 1.65;
    g.drawImage(sprites[p.kind]![blurred ? 1 : 0]!, -s, -s, s * 2, s * 2);
    g.restore();
  };

  const drawSnowCap = (g: Ctx) => {
    const n = snowCap.length;
    const { x, w } = stage.card;
    const y = stage.card.y + 1;
    g.save();
    g.beginPath();
    g.moveTo(x + 4, y + 3);
    for (let i = 1; i < n - 1; i++) g.lineTo(x + i * SNOW_STEP, y - snowCap[i]!);
    g.lineTo(x + w - 4, y + 3);
    for (let i = n - 6; i > 5; i -= 5) {
      const px = x + i * SNOW_STEP;
      g.quadraticCurveTo(px + 7, y + 3 + (i % 4) * 1.1, px, y + 1.5);
    }
    g.closePath();
    g.fillStyle = linear(
      g,
      [0, y - 16, 0, y + 5],
      [0, '#ffffff'],
      [1, dark ? '#b9cdec' : '#cfdef3'],
    );
    g.shadowColor = dark ? 'rgba(0,0,0,.4)' : 'rgba(60,90,150,.38)';
    g.shadowBlur = 5 * pixelRatio;
    g.shadowOffsetY = 1.5 * pixelRatio;
    g.fill();
    g.restore();
  };

  const drawSettled = (g: Ctx, dt: number) => {
    const { y } = stage.card;
    for (const s of settled) {
      const brushed =
        Math.abs(s.x - mouse.x) < 46 && Math.abs(y - mouse.y) < 40 && Math.abs(mouse.vx) > 7;
      if (brushed || s.leaving) s.leaving += dt * 1.4;
      const e = s.leaving;
      g.save();
      g.globalAlpha = Math.max(0, 1 - e);
      g.translate(s.x + e * 70, y - s.size * 0.1 - e * 34);
      g.rotate(Math.sin(s.angle) * 0.22 + e * 2);
      g.transform(
        1,
        0,
        Math.cos(s.angle) * 0.5,
        0.4 + 0.16 * Math.abs(Math.sin(s.angle * 2)),
        0,
        0,
      );
      g.rotate(s.angle);
      g.shadowColor = 'rgba(20,10,30,.30)';
      g.shadowBlur = 4 * pixelRatio;
      g.shadowOffsetY = 2 * pixelRatio;
      const r = s.size * 1.65;
      g.drawImage(sprites[s.kind]![0]!, -r, -r, r * 2, r * 2);
      g.restore();
    }
    settled = settled.filter((s) => s.leaving < 1);
  };

  const drawBranch = (g: Ctx, t: number) => {
    const { width, scale, branchScale: k } = stage;
    branch.layers.forEach((image, i) => {
      g.save();
      g.translate(width + 4, 0);
      g.rotate(Math.sin(t * 0.7 + i * 1.3) * (i ? 0.0125 : 0.0075) + stage.wind * 0.0002);
      g.drawImage(image, -BRANCH_W * k, -6 * k, BRANCH_W * k, BRANCH_H * k);
      for (const lamp of i ? [] : branch.lamps) {
        const glow = 0.55 + 0.45 * Math.sin(t * 1.7 + lamp.phase);
        const x = (lamp.x - BRANCH_W) * k;
        const y = (lamp.y - 6) * k;
        const r = 19 * scale;
        const halo = radial(
          g,
          [x, y, 0, x, y, r],
          [0, `rgba(${lamp.color},${0.35 + 0.4 * glow})`],
          [0.35, `rgba(${lamp.color},${0.12 + 0.16 * glow})`],
          [1, `rgba(${lamp.color},0)`],
        );
        g.globalCompositeOperation = dark ? 'lighter' : 'source-over';
        disc(g, x, y, r, r, halo);
        g.globalCompositeOperation = 'source-over';
        disc(g, x, y, 2.6 * scale, 3.5 * scale, glow > 0.5 ? '#fff6dc' : '#ffd48a');
      }
      g.restore();
    });
  };

  const drawLowBranch = (g: Ctx, t: number, { layers }: Branch) => {
    const room = spaceBelowCard(stage);
    if (!stage.wide || room <= 120) return;
    const k = Math.min(stage.scale, (room + 70) / 290);
    layers.forEach((image, i) => {
      g.save();
      g.translate(stage.width + 4, stage.height);
      g.rotate(-Math.sin(t * 0.62 + i * 1.2) * (i ? 0.0125 : 0.0075));
      g.drawImage(image, -BRANCH_W * k, -(BRANCH_H - 6) * k, BRANCH_W * k, BRANCH_H * k);
      g.restore();
    });
  };

  const render = (t: number, dt: number) => {
    // Thẻ dịch 6px lúc mới vào và cao lên khi mở phần mật khẩu nên phải đo lại mỗi khung.
    const box = boxOf(card);
    const resized = Math.abs(box.w - stage.card.w) > 2;
    stage.card = { ...box, w: stage.card.w };
    if (resized) layout();
    const target = Math.min(stage.scale, Math.max(0.24, stage.card.y / 330));
    const now = stage.branchScale;
    stage.branchScale = now && dt ? now + (target - now) * Math.min(1, dt * 7) : target;
    stage.wind = fall.wind * (-0.7 + 0.8 * Math.sin(t * 0.23) + 0.5 * Math.sin(t * 0.61 + 1));

    for (const g of [gs, gt]) {
      g.setTransform(pixelRatio, 0, 0, pixelRatio, 0, 0);
      g.clearRect(0, 0, stage.width, stage.height);
    }
    if (rays && !still) {
      const k = 0.5 - 0.5 * Math.cos((t * Math.PI) / 9);
      rays.style.transform = `rotate(${-4 + 9 * k}deg)`;
      rays.style.opacity = String(0.75 + 0.25 * k);
    }

    scene.sky?.(gs, t, dt);
    flakes = flakes.map((p) => {
      const next = moveFlake(p, dt);
      if (next === p) drawFlake(gs, p);
      return next;
    });
    scene.ground?.(gs, t);
    if (lowBranch) drawLowBranch(gs, t, lowBranch);
    mouse.vx *= Math.exp(-dt * 7);
    mouse.vy *= Math.exp(-dt * 7);

    drawBranch(gt, t);
    scene.hanging?.(gt, t);
    if (winter) drawSnowCap(gt);
    else drawSettled(gt, dt);
  };

  layout();
  let time = 0;
  let frame = 0;
  const observer = new ResizeObserver(() => {
    const { width, height } = shell.getBoundingClientRect();
    if (width === stage.width && height === stage.height) return;
    layout();
    render(time, 0);
  });
  observer.observe(shell);

  if (still) {
    // Cho cảnh chạy trước 3 giây để khung tĩnh có pháo hoa đang nở, cánh hoa rải đều.
    for (let i = 0; i < 60; i++) {
      time = i / 20;
      render(time, 1 / 20);
    }
  } else {
    addEventListener('pointermove', onPointerMove);
    const tick = (now: number) => {
      const dt = time ? Math.min(now / 1000 - time, 0.05) : 0;
      time = now / 1000;
      render(time, dt);
      frame = requestAnimationFrame(tick);
    };
    frame = requestAnimationFrame(tick);
  }

  return () => {
    cancelAnimationFrame(frame);
    observer.disconnect();
    removeEventListener('pointermove', onPointerMove);
  };
}
