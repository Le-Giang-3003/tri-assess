import {
  clamp,
  type Ctx,
  disc,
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

const SHEET_H = 260;

function paintFir(g: Ctx, x: number, y: number, h: number) {
  g.fillStyle = '#5b4030';
  g.fillRect(x - h * 0.035, y - h * 0.12, h * 0.07, h * 0.14);
  for (let i = 0; i < 4; i++) {
    const w = h * (0.34 - 0.065 * i);
    const base = y - h * (0.08 + 0.21 * i);
    const top = base - h * 0.34;
    g.fillStyle = linear(g, [x - w, 0, x + w, 0], [0, '#2f8f74'], [1, '#14594a']);
    g.beginPath();
    g.moveTo(x, top);
    g.quadraticCurveTo(x + w * 0.35, base - h * 0.1, x + w, base);
    g.quadraticCurveTo(x, base + h * 0.055, x - w, base);
    g.quadraticCurveTo(x - w * 0.35, base - h * 0.1, x, top);
    g.fill();
    g.fillStyle = 'rgba(255,255,255,.93)';
    g.beginPath();
    g.moveTo(x, top - 1);
    g.quadraticCurveTo(x + w * 0.22, base - h * 0.17, x + w * 0.56, base - h * 0.085);
    g.quadraticCurveTo(x + w * 0.25, base - h * 0.09, x + w * 0.08, base - h * 0.115);
    g.quadraticCurveTo(x - w * 0.2, base - h * 0.06, x - w * 0.6, base - h * 0.075);
    g.quadraticCurveTo(x - w * 0.24, base - h * 0.16, x, top - 1);
    g.fill();
  }
}

/** Người tuyết đội mũ tốt nghiệp: gốc toạ độ ở chân, cao khoảng 170 đơn vị. */
function drawSnowman(
  g: Ctx,
  t: number,
  x: number,
  y: number,
  size: number,
  { dark, wind }: Pick<Stage, 'dark' | 'wind'>,
) {
  const ball = (cy: number, rx: number, ry: number, cx = 0) =>
    disc(
      g,
      cx,
      cy,
      rx,
      ry,
      radial(
        g,
        [cx - rx * 0.35, cy - ry * 0.42, rx * 0.08, cx, cy, rx * 1.06],
        [0, '#ffffff'],
        [0.55, '#eef4fd'],
        [1, dark ? '#9fb7dd' : '#afc6e8'],
      ),
    );
  const arm = (ax: number, ay: number, turn: number, side: -1 | 1) => {
    g.save();
    g.translate(ax, ay);
    g.rotate(turn);
    g.strokeStyle = '#6b4630';
    g.lineCap = 'round';
    g.lineWidth = 3.6;
    line(g, 0, 0, side * 40, 0);
    g.lineWidth = 2.5;
    line(g, side * 29, 0, side * 38, -9);
    line(g, side * 32, 0, side * 41, 8);
    g.restore();
  };

  g.save();
  g.translate(x, y);
  g.scale(size, size);
  disc(g, 4, 0, 50, 8, dark ? 'rgba(20,34,72,.42)' : 'rgba(70,100,160,.28)');
  g.rotate(Math.sin(t * 1.3) * 0.018);

  arm(-26, -94, 0.42 + Math.sin(t * 1.3) * 0.04, -1);
  ball(-37, 43, 39);
  // Tay phải thỉnh thoảng vẫy chào.
  arm(26, -96, -0.72 + Math.sin(t * 4.6) * 0.26 * (0.5 + 0.5 * Math.sin(t * 0.7)), 1);
  ball(-90, 31, 28);
  ball(-131, 23.5, 22);
  for (const by of [-98, -85, -72]) disc(g, 1, by, 2.8, 2.8, '#33415c');

  // Khăn quàng, đuôi khăn bay theo gió.
  const flap = Math.sin(t * 2.1) * 4 + wind * 0.12;
  g.strokeStyle = '#4f46e5';
  g.lineCap = 'round';
  g.lineWidth = 9.5;
  g.beginPath();
  g.moveTo(-21, -115);
  g.quadraticCurveTo(0, -105, 21, -115);
  g.stroke();
  g.lineWidth = 9;
  g.beginPath();
  g.moveTo(14, -111);
  g.quadraticCurveTo(21 + flap * 0.3, -98, 18 + flap, -82);
  g.stroke();
  g.strokeStyle = '#c7c9ff';
  g.lineWidth = 2;
  for (const sx of [-15, -6, 4, 13]) {
    const sag = (1 - Math.abs(sx) / 21) * 3;
    line(g, sx, -116.5 + sag, sx + 2.4, -107 + sag);
  }
  line(g, 14.6 + flap * 0.7, -90, 22 + flap * 0.7, -89);

  const blink = t % 4.3 < 0.13;
  for (const ex of [-7.5, 8.5]) {
    if (blink) {
      g.strokeStyle = '#1f2937';
      line(g, ex - 3, -135, ex + 3, -135);
    } else {
      disc(g, ex, -135, 2.9, 3.4, '#1f2937');
      disc(g, ex + 1, -136.3, 0.95, 1.1, '#fff');
    }
  }
  for (const cx of [-13, 14.5]) disc(g, cx, -127.5, 3.8, 2.3, 'rgba(255,130,140,.45)');
  g.fillStyle = linear(g, [0, -133, 19, -126], [0, '#ffa94d'], [1, '#e8590c']);
  g.fill(new Path2D('M0-133.5Q12-131 20-126.5Q9-125.5 0-126.5Z'));
  for (let i = -2; i <= 2; i++) {
    disc(g, 1 + i * 4.1, -119.6 - Math.abs(i) * 1.35, 1.3, 1.3, '#1f2937');
  }

  // Mũ tốt nghiệp, trên mũ có tuyết.
  g.save();
  g.translate(0, -150);
  g.rotate(-0.1);
  g.fillStyle = '#232a4d';
  g.fill(new Path2D('M-16-3L16-3L15 8Q0 13-15 8Z'));
  const board = new Path2D('M0-15L31-5L0 5L-31-5Z');
  g.fillStyle = '#2f3767';
  g.fill(board);
  g.strokeStyle = '#4a548f';
  g.lineWidth = 1;
  g.stroke(board);
  g.fillStyle = 'rgba(255,255,255,.95)';
  g.fill(new Path2D('M-3-14.6Q-18-14-26-6Q-14-5-8-8Q2-5 8-11Q4-15-3-14.6Z'));
  const swing = Math.sin(t * 2.4) * 2.4;
  g.strokeStyle = '#ffc53d';
  g.lineWidth = 1.8;
  g.beginPath();
  g.moveTo(0, -5);
  g.quadraticCurveTo(16, -3, 25, -1);
  g.quadraticCurveTo(26, 5, 25 + swing, 12);
  g.stroke();
  g.lineWidth = 1.2;
  for (let i = -2; i <= 2; i++) line(g, 25 + swing, 12, 25 + swing * 1.4 + i * 1.3, 20);
  g.restore();

  ball(1, 17, 8, -34);
  ball(1, 20, 9, 30);
  ball(0, 24, 7, 0);
  g.restore();
}

/** Mùa đông: nền tuyết dày, vài cây thông nhỏ và người tuyết. */
export function createSnowfield(stage: Stage): Scene {
  let field: HTMLCanvasElement;
  let depth = (_x: number) => 0;

  const paintField = () => {
    const { width, card, dark, wide, scale } = stage;
    const rnd = random(12);
    const [canvas, g] = sheet(width, SHEET_H, Math.min(devicePixelRatio, 2));
    const hill = (height: (x: number) => number, top: string, bottom: string, shade: number) => {
      g.fillStyle = linear(g, [0, SHEET_H - shade, 0, SHEET_H], [0, top], [1, bottom]);
      g.beginPath();
      g.moveTo(0, SHEET_H);
      for (let x = 0; x <= width + 6; x += 6) g.lineTo(x, SHEET_H - height(x));
      g.lineTo(width, SHEET_H);
      g.fill();
    };
    // Đồi sau chỉ nhô lên bên phải; màn hẹp thì không nhô để khỏi chạm chữ.
    const rise = (x: number) => (wide ? smooth(stage.textRight - 40, card.x + 30, x) : 0);
    const far = (x: number) => depth(x) + rise(x) * (16 + 9 * Math.sin(x * 0.008 + 1));
    if (dark) hill(far, '#7f97c2', '#5f76a3', 120);
    else hill(far, '#d3e1f5', '#bdd0ec', 120);

    if (wide) {
      const z = clamp(scale, 0.7, 1.3);
      const margin = width - card.x - card.w;
      for (const [x, h] of [
        [width - margin * 0.42, 118],
        [width - margin * 0.92, 84],
        [card.x + card.w * 0.1, 66],
      ] as const) {
        const besideCard = x > card.x + card.w + 30;
        if (besideCard || spaceBelowCard(stage) > h * z * 0.7 + 30) {
          paintFir(g, x, SHEET_H - depth(x) - 6, h * z);
        }
      }
    }

    g.save();
    g.shadowColor = dark ? 'rgba(10,20,50,.45)' : 'rgba(70,105,165,.38)';
    g.shadowBlur = 14;
    g.shadowOffsetY = -3;
    if (dark) hill(depth, '#d9e6f8', '#93abd3', 130);
    else hill(depth, '#ffffff', '#c3d6f0', 130);
    g.restore();
    g.fillStyle = '#fff';
    for (let i = 0; i < width / 7; i++) {
      const x = rnd.range(0, width);
      const y = SHEET_H - depth(x) * rnd.range(0.1, 0.95);
      g.globalAlpha = rnd.range(0.25, 0.9);
      g.beginPath();
      g.arc(x, y, rnd.range(0.5, 1.4), 0, TAU);
      g.fill();
    }
    return settle(canvas);
  };

  return {
    layout() {
      const { card, wide, textRight } = stage;
      const underText = clamp((stage.height - stage.textBottom - 12) * 0.86, 8, 84);
      const underCard = wide ? clamp(spaceBelowCard(stage) * 0.4, 24, 120) : underText;
      depth = (x) =>
        lerp(underText, underCard, smooth(textRight - 30, card.x + 60, x)) *
        (1 + 0.09 * Math.sin(x * 0.0105 + 0.6) + 0.05 * Math.sin(x * 0.027));
      field = paintField();
    },
    ground(g, t) {
      const { width, height, card, textRight } = stage;
      g.drawImage(field, 0, height - SHEET_H, width, SHEET_H);
      const gap = card.x - textRight;
      if (stage.wide && gap > 130) {
        const x = textRight + gap * 0.56;
        const size = Math.min(1.12 * clamp(stage.scale, 0.72, 1.35), gap / 150);
        drawSnowman(g, t, x, height - depth(x) + 9, size, stage);
      }
    },
  };
}
