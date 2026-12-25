import { TAU } from '@/features/auth/season/paint';
import type { Season } from '@/features/auth/season/season';
import { paintSprites } from '@/features/auth/season/sprites';
import type { SeasonLook } from '@/features/auth/season/useSeasonEffect';

import { type Block, type Content, readContent } from './content';
import { paintRidge, RIDGE_BASE, RIDGE_HEIGHT } from './ridge';

/** Vật bay: số lượng ở màn 1920x940, cỡ xa nhất và gần nhất, tốc độ rơi. */
const DRIFT: Record<Season, { count: number; size: readonly [number, number]; speed: number }> = {
  spring: { count: 66, size: [11, 19], speed: 28 },
  summer: { count: 60, size: [12, 20], speed: 28 },
  autumn: { count: 50, size: [15, 25], speed: 28 },
  winter: { count: 138, size: [5, 13], speed: 24 },
};
/** Trang đổi liên tục (đồng hồ đếm ngược, bảng đang nạp) thì cũng chỉ dò lại sau chừng này mili giây. */
const RESCAN_MS = 150;

interface Flake {
  x: number;
  y: number;
  /** 0 là xa, 1 là gần. */
  depth: number;
  size: number;
  speed: number;
  sway: number;
  angle: number;
  spin: number;
  image: HTMLCanvasElement;
}
interface Ridge {
  seed: number;
  width: number;
  image?: HTMLCanvasElement;
}
type PlacedBlock = Block & { rect: DOMRect };

/**
 * Hiệu ứng theo mùa sau nội dung các màn bên trong: vật bay qua chỗ trống và một lớp mỏng đọng trên
 * mép phiếu. Chỉ trang trí. Trả về hàm dừng và dọn dẹp.
 */
export function startBackdrop(
  canvas: HTMLCanvasElement,
  shell: HTMLElement,
  { season, dark, still }: SeasonLook,
) {
  const g = canvas.getContext('2d');
  const mask = document.createElement('canvas');
  const gm = mask.getContext('2d');
  if (!g || !gm) return () => undefined;

  const { count, size, speed } = DRIFT[season];
  const sprites = paintSprites(season, dark)
    .map(([sharp]) => sharp!)
    // Mùa thu chỉ dùng lá phong: ảnh đầu trong mỗi bộ ba.
    .filter((_, i) => season !== 'autumn' || i % 3 === 0);
  const ridges = new WeakMap<Element, Ridge>();
  let seeds = 0;
  let width = 0;
  let height = 0;
  let ratio = 1;
  let flakes: Flake[] = [];
  let content: Content = { blocks: [], texts: [] };
  let dirty = true;
  let scannedAt = -Infinity;
  /** Vị trí mọi vùng phải né ở khung trước; khác đi mới phải vẽ lại mặt nạ. */
  let layoutKey = '';
  let time = 0;

  const spawn = (anywhere: boolean): Flake => {
    const depth = Math.random() ** 1.3;
    return {
      x: Math.random() * (width + 120),
      y: anywhere ? Math.random() * height : -24,
      depth,
      size: size[0] + (size[1] - size[0]) * depth,
      speed: speed * (0.55 + 0.8 * depth),
      sway: Math.random() * TAU,
      angle: Math.random() * TAU,
      spin: (Math.random() - 0.5) * 1.3,
      image: sprites[Math.floor(Math.random() * sprites.length)]!,
    };
  };

  const resize = () => {
    width = innerWidth;
    height = innerHeight;
    ratio = Math.min(devicePixelRatio, 2);
    for (const c of [canvas, mask]) {
      c.width = Math.round(width * ratio);
      c.height = Math.round(height * ratio);
    }
    canvas.style.width = `${width}px`;
    canvas.style.height = `${height}px`;
    const total = Math.round((count * width * height) / (1920 * 940));
    while (flakes.length < total) flakes.push(spawn(true));
    flakes.length = total;
    layoutKey = '';
    dirty = true;
  };

  const onScreen = (r: DOMRect) =>
    r.width > 1 && r.height > 1 && r.bottom > 0 && r.top < height + RIDGE_BASE && r.right > 0;

  const drawMask = (texts: DOMRect[], blocks: PlacedBlock[]) => {
    gm.setTransform(1, 0, 0, 1, 0, 0);
    gm.clearRect(0, 0, mask.width, mask.height);
    gm.setTransform(ratio, 0, 0, ratio, 0, 0);
    gm.shadowColor = '#000';
    gm.shadowBlur = 9 * ratio;
    // Quanh chữ mờ dần chứ không cắt thẳng; tô ba lần cho phần giữa thật sạch.
    gm.beginPath();
    for (const t of texts) gm.roundRect(t.x - 9, t.y - 4, t.width + 18, t.height + 8, 9);
    for (let i = 0; i < 3; i++) gm.fill();
    gm.shadowColor = 'transparent';
    gm.beginPath();
    for (const { rect: r, radius } of blocks) {
      gm.roundRect(r.x - 0.5, r.y - 0.5, r.width + 1, r.height + 1, radius);
    }
    gm.fill();
  };

  const drawRidge = ({ element, rect: r, radius }: PlacedBlock) => {
    if (r.width < 190 || r.height < 70 || r.top < 16) return;
    let ridge = ridges.get(element);
    if (!ridge) ridges.set(element, (ridge = { seed: ++seeds, width: r.width }));
    // Phiếu đang co giãn (đóng mở thanh bên) thì kéo ảnh cũ theo, đứng yên rồi mới vẽ lại.
    if (ridge.width !== r.width) {
      ridge.width = r.width;
      layoutKey = '';
    } else if (!ridge.image || Math.abs(ridge.image.width - r.width * 2) > 2) {
      const { seed } = ridge;
      ridge.image = paintRidge({ season, dark, width: r.width, radius, seed, petals: sprites });
    }
    if (ridge.image) g.drawImage(ridge.image, r.left, r.top - RIDGE_BASE, r.width, RIDGE_HEIGHT);
  };

  const drawFlake = (p: Flake) => {
    g.save();
    g.translate(p.x, p.y);
    g.rotate(p.angle);
    g.globalAlpha = (dark ? 0.5 : 0.6) + 0.4 * p.depth;
    if (season !== 'winter') g.scale(1, Math.abs(Math.cos(p.sway)) * 0.75 + 0.25);
    g.drawImage(p.image, -p.size, -p.size, p.size * 2, p.size * 2);
    g.restore();
  };

  const moveFlake = (p: Flake, dt: number): Flake => {
    const wind = 11 * Math.sin(time * 0.35);
    p.sway += dt * 1.1;
    p.angle += p.spin * dt;
    p.x += (wind * (0.4 + p.depth) - 8 + Math.sin(p.sway) * 14 * (0.5 + p.depth)) * dt;
    p.y += p.speed * dt;
    return p.y > height + 24 ? spawn(false) : p;
  };

  const render = (now: number) => {
    if (width !== innerWidth || height !== innerHeight) resize();
    if (dirty && now - scannedAt > RESCAN_MS) {
      content = readContent(shell);
      scannedAt = now;
      dirty = false;
    }
    // Đo lại mỗi khung: cuộn trang, thanh dính và phiếu đang mở ra đều đổi vị trí mà DOM không đổi.
    const blocks: PlacedBlock[] = content.blocks
      .map((b) => ({ ...b, rect: b.element.getBoundingClientRect() }))
      .filter((b) => onScreen(b.rect));
    const texts = content.texts.flatMap((t) => [...t.getClientRects()]).filter(onScreen);
    const key = [...blocks.map((b) => b.rect), ...texts]
      .map((r) => `${r.x},${r.y},${r.width},${r.height}`)
      .join();
    const dt = still || !time ? 0 : Math.min(now / 1000 - time, 0.05);
    time = now / 1000;
    const moved = key !== layoutKey;
    if (still && !moved) return;

    if (moved) {
      drawMask(texts, blocks);
      layoutKey = key;
    }
    canvas.style.top = `${-shell.getBoundingClientRect().top}px`;

    g.setTransform(ratio, 0, 0, ratio, 0, 0);
    g.clearRect(0, 0, width, height);
    flakes = flakes.map((p) => moveFlake(p, dt));
    flakes.forEach(drawFlake);
    for (const b of blocks) if (b.card) drawRidge(b);
    g.setTransform(1, 0, 0, 1, 0, 0);
    g.globalCompositeOperation = 'destination-out';
    g.drawImage(mask, 0, 0);
    g.globalCompositeOperation = 'source-over';
  };

  const observer = new MutationObserver(() => (dirty = true));
  observer.observe(shell, {
    subtree: true,
    childList: true,
    characterData: true,
    attributeFilter: ['class', 'hidden', 'open', 'data-state'],
  });
  let frame = requestAnimationFrame(function tick(now) {
    render(now);
    frame = requestAnimationFrame(tick);
  });

  return () => {
    cancelAnimationFrame(frame);
    observer.disconnect();
  };
}
