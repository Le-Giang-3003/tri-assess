import { type Ctx, disc, lerp, line, linear, type Point, TAU } from './paint';

const SKIN = '#f8cda8';
const SKIN_SHADE = '#eebc93';
const SKIN_FAR = '#e8b48c';
const OUTLINE = '#93a6c8';

/** Góc của đoạn trên và đoạn dưới; 0 là buông thẳng xuống. */
export type Joint = Point;
export interface Pose {
  time: number;
  lean: number;
  hop: number;
  head: number;
  happy: boolean;
  /** Nhìn thẳng ra trước thay vì nhìn ngang. */
  facing?: boolean;
  /** Bên gần trước, bên xa sau. */
  legs: readonly [Joint, Joint];
  arms: readonly [Joint, Joint];
}
export interface Look {
  girl?: boolean;
  hair: string;
  shoes: string;
  bag?: string;
  /** Mặc áo dài Tết: màu áo, màu tối của nếp áo và khăn đội đầu. */
  aoDai?: readonly [string, string];
}

/** Bạn nhỏ mặc đồng phục khăn quàng đỏ hoặc áo dài Tết, có khớp tay chân; cao 100 đơn vị, gốc toạ độ ở chân. */
export function drawPupil(
  g: Ctx,
  x: number,
  y: number,
  size: number,
  flip: 1 | -1,
  p: Pose,
  look: Look,
) {
  g.save();
  g.translate(x, y);
  g.scale(size * flip, size);
  disc(g, 1, 0, 18 - p.hop * 0.35, 3.4, `rgba(40,60,30,${0.24 - p.hop * 0.006})`);
  g.translate(0, -p.hop);
  g.lineCap = 'round';
  g.lineJoin = 'round';
  const hipY = -41;
  const neckX = Math.sin(p.lean) * 27;
  const neckY = hipY - Math.cos(p.lean) * 27;

  const leg = ([upper, lower]: Joint, far: boolean) => {
    const kx = Math.sin(upper) * 20;
    const ky = hipY + Math.cos(upper) * 20;
    const ex = kx + Math.sin(lower) * 19;
    const ey = ky + Math.cos(lower) * 19;
    if (look.aoDai) {
      for (const [color, width] of [
        [OUTLINE, 9.6],
        [far ? '#dfe5f2' : '#fff', 8],
      ] as const) {
        g.strokeStyle = color;
        g.lineWidth = width;
        line(g, 0, hipY, kx, ky, ex, ey);
      }
    } else if (look.girl) {
      g.strokeStyle = far ? SKIN_FAR : SKIN;
      g.lineWidth = 5.6;
      line(g, 0, hipY, kx, ky, ex, ey);
      g.strokeStyle = '#fff';
      g.lineWidth = 5.8;
      line(g, lerp(kx, ex, 0.66), lerp(ky, ey, 0.66), ex, ey);
    } else {
      g.strokeStyle = far ? '#223762' : '#2f4c8a';
      g.lineWidth = 8.8;
      line(g, 0, hipY, kx, ky, ex, ey);
    }
    g.save();
    g.translate(ex, ey);
    g.rotate(-lower * 0.8);
    disc(g, 3, 1.6, 6.8, 3.3, look.shoes);
    g.fillStyle = '#fff';
    g.fillRect(-3.4, 3.2, 12.6, 1.5);
    g.restore();
  };
  const arm = ([upper, lower]: Joint, far: boolean, shoulder: number) => {
    const x0 = neckX + shoulder;
    const y0 = neckY + 3;
    const kx = x0 + Math.sin(upper) * 13;
    const ky = y0 + Math.cos(upper) * 13;
    const ex = kx + Math.sin(lower) * 13;
    const ey = ky + Math.cos(lower) * 13;
    const skin = far ? SKIN_FAR : SKIN;
    g.strokeStyle = skin;
    g.lineWidth = 4.9;
    line(g, kx, ky, ex, ey);
    disc(g, ex, ey, 3.1, 3.1, skin);
    if (look.aoDai) {
      // Tay áo dài che gần hết cánh tay.
      g.strokeStyle = far ? look.aoDai[1] : look.aoDai[0];
      g.lineWidth = 7.4;
      line(g, x0, y0, kx, ky, lerp(kx, ex, 0.72), lerp(ky, ey, 0.72));
      return;
    }
    for (const [color, width] of [
      [OUTLINE, 8.6],
      [far ? '#e3eaf6' : '#fff', 7],
    ] as const) {
      g.strokeStyle = color;
      g.lineWidth = width;
      line(g, x0, y0, lerp(x0, kx, 0.92), lerp(y0, ky, 0.92));
    }
  };

  arm(p.arms[1], true, p.facing ? -7.5 : -3);
  leg(p.legs[1], true);
  if (look.bag) {
    g.save();
    g.translate(neckX / 2 - 10, (hipY + neckY) / 2 + 1);
    g.rotate(p.lean);
    g.fillStyle = look.bag;
    g.beginPath();
    g.roundRect(-7, -13, 13, 25, 5);
    g.fill();
    g.fillStyle = 'rgba(255,255,255,.28)';
    g.beginPath();
    g.roundRect(-5.6, 0, 8, 8.5, 2.4);
    g.fill();
    g.restore();
  }
  leg(p.legs[0], false);

  if (look.aoDai) drawAoDaiSkirt(g, p, look.aoDai, hipY);
  else if (look.girl) {
    const sway = Math.sin(p.time * 7) * 1.6 + p.hop * 0.25;
    const hem = hipY + 15 - p.hop * 0.3;
    g.fillStyle = '#2b4680';
    g.beginPath();
    g.moveTo(-6.6, hipY - 3);
    g.lineTo(6.6, hipY - 3);
    g.lineTo(13 + sway, hem);
    g.quadraticCurveTo(0, hipY + 19, -13 - sway, hem);
    g.closePath();
    g.fill();
    g.strokeStyle = 'rgba(255,255,255,.25)';
    g.lineWidth = 0.9;
    for (const q of [-5, 0, 5]) line(g, q * 0.7, hipY - 1, q * 1.6, hipY + 15);
  }

  // Áo trắng, quai cặp, cổ và khăn quàng đỏ.
  const midY = (neckY + hipY) / 2;
  const [cloth, fold] = look.aoDai ?? ['#fff', '#d5dff0'];
  g.fillStyle = linear(g, [-9, 0, 10, 0], [0, fold], [0.5, cloth], [1, cloth]);
  g.strokeStyle = look.aoDai ? fold : OUTLINE;
  g.lineWidth = 0.95;
  g.beginPath();
  g.moveTo(neckX - 8.6, neckY + 1);
  g.quadraticCurveTo(neckX, neckY - 3.4, neckX + 8.6, neckY + 1);
  g.quadraticCurveTo(neckX + 8.4, midY, 7.4, hipY + 3);
  g.lineTo(-7.4, hipY + 3);
  g.quadraticCurveTo(neckX - 8.8, midY, neckX - 8.6, neckY + 1);
  g.closePath();
  g.fill();
  g.stroke();
  if (look.bag) {
    g.strokeStyle = look.bag;
    g.lineWidth = 2.4;
    g.beginPath();
    g.moveTo(neckX - 5, neckY);
    g.quadraticCurveTo(neckX + 1, neckY + 8, neckX - 6, neckY + 17);
    g.stroke();
  }
  g.strokeStyle = SKIN_SHADE;
  g.lineWidth = 5.4;
  line(g, neckX, neckY + 1, neckX + Math.sin(p.lean) * 5, neckY - 6);
  if (look.aoDai) {
    // Cổ đứng và hoa văn tròn màu vàng trên ngực.
    g.strokeStyle = look.aoDai[1];
    g.lineWidth = 6.4;
    line(g, neckX, neckY + 0.5, neckX + Math.sin(p.lean) * 2, neckY - 3);
    g.strokeStyle = '#ffd43b';
    g.lineWidth = 1.1;
    g.beginPath();
    g.arc(neckX * 0.8 + (p.facing ? 0 : 2), midY, 4.2, 0, TAU);
    g.stroke();
    disc(g, neckX * 0.8 + (p.facing ? 0 : 2), midY, 1.7, 1.7, '#ffd43b');
  } else {
    const flap = Math.sin(p.time * 6) * 2.2;
    g.save();
    g.translate(neckX, neckY);
    g.fillStyle = '#e03131';
    g.beginPath();
    for (const [sx, sy] of [
      [-6.4, -1.6],
      [7, -1.6],
      [3, 4.4],
      [7.4 + flap * 0.5, 13],
      [3.2, 11.6],
      [1.4, 6],
      [-1.2 - flap * 0.4, 13.4],
      [-2.6, 4],
    ] as const) {
      g.lineTo(sx, sy);
    }
    g.closePath();
    g.fill();
    g.restore();
  }

  drawHead(g, neckX + Math.sin(p.lean) * 13 + (p.facing ? 0 : 1.4), neckY - 16.5, p, look);
  arm(p.arms[0], false, p.facing ? 7.5 : 1);
  g.restore();
}

/** Tà áo dài buông từ hông xuống dưới gối, lay nhẹ theo nhịp nhún. */
function drawAoDaiSkirt(g: Ctx, p: Pose, [cloth, fold]: readonly [string, string], hipY: number) {
  const sway = Math.sin(p.time * 3.2) * 1.8 + p.hop * 0.3;
  const hem = hipY + 29 - p.hop * 0.25;
  g.fillStyle = linear(g, [-11, 0, 11, 0], [0, fold], [0.45, cloth], [1, cloth]);
  g.beginPath();
  g.moveTo(-7.4, hipY - 1);
  g.lineTo(7.4, hipY - 1);
  g.quadraticCurveTo(9, hipY + 14, 10.5 + sway, hem);
  g.quadraticCurveTo(0, hem + 3, -10.5 + sway, hem);
  g.quadraticCurveTo(-9, hipY + 14, -7.4, hipY - 1);
  g.fill();
  g.strokeStyle = '#ffd43b';
  g.lineWidth = 1.3;
  g.beginPath();
  g.moveTo(10.2 + sway, hem - 2.4);
  g.quadraticCurveTo(0, hem + 0.6, -10.2 + sway, hem - 2.4);
  g.stroke();
}

function drawHead(g: Ctx, x: number, y: number, p: Pose, look: Look) {
  g.save();
  g.translate(x, y);
  g.rotate(p.lean * 0.7 + p.head);
  if (look.girl) {
    for (const side of p.facing ? [-1, 1] : [-1]) {
      g.save();
      g.translate(side * 11, 1);
      g.rotate(side * (-0.35 - p.hop * 0.05) + Math.sin(p.time * 8) * 0.12);
      g.fillStyle = look.hair;
      g.beginPath();
      g.moveTo(0, -4);
      g.bezierCurveTo(side * 11, -3, side * 10, 14, side * 3, 19);
      g.bezierCurveTo(side * 3, 11, -side, 7, 0, -4);
      g.fill();
      disc(g, side * 1.5, -2, 2.4, 2.4, '#ff6b9a');
      g.restore();
    }
  }
  disc(g, 0, 0, 12.6, 12.4, SKIN);
  if (!p.facing) disc(g, -5.4, 2.4, 2.3, 2.9, SKIN_SHADE);
  g.fillStyle = look.hair;
  g.beginPath();
  g.arc(0, -0.4, 13.5, Math.PI * (p.facing ? 0.98 : 0.86), Math.PI * (p.facing ? 2.02 : 1.97));
  if (look.girl) {
    g.quadraticCurveTo(10, -6, 3, -7.6);
    g.quadraticCurveTo(-3, -4, -9, -3.6);
    g.quadraticCurveTo(-11, 0, p.facing ? -12.6 : -10, p.facing ? 1 : 6);
  } else {
    g.quadraticCurveTo(10, -3.6, 8.4, -6.2);
    g.quadraticCurveTo(5.6, -2.6, 3.2, -6);
    g.quadraticCurveTo(0, -1.8, -3, -5);
    g.quadraticCurveTo(-5.6, -1, -7.4, -2);
    g.quadraticCurveTo(-7.6, 4, -11.4, 6);
  }
  g.closePath();
  g.fill();

  if (look.aoDai) {
    // Khăn đóng của bạn nam, mấn của bạn nữ: vành khăn ôm nửa trên của đầu.
    g.lineCap = 'round';
    for (const [color, width, r] of [
      [look.aoDai[1], look.girl ? 7 : 5.4, 13.6],
      [look.aoDai[0], look.girl ? 4.4 : 3, 14],
      ['#ffd43b', 0.9, look.girl ? 16.6 : 15.8],
    ] as const) {
      g.strokeStyle = color;
      g.lineWidth = width;
      g.beginPath();
      g.arc(0, -1, r, Math.PI * 1.1, Math.PI * (p.facing ? 1.9 : 1.86));
      g.stroke();
    }
  }

  const [left, right] = p.facing ? ([-4.6, 4.6] as const) : ([2.6, 8.8] as const);
  const mouth = p.facing ? 0 : 5.8;
  for (const ex of [left, right]) {
    if (p.happy) {
      g.strokeStyle = '#33251d';
      g.lineWidth = 1.5;
      g.beginPath();
      g.arc(ex, 2.2, 2, Math.PI * 1.1, Math.PI * 1.9);
      g.stroke();
    } else {
      disc(g, ex, 1.6, 1.45, 2.15, '#2b1f1a');
      disc(g, ex + 0.5, 0.8, 0.5, 0.6, '#fff');
    }
  }
  disc(g, left - 1.6, 5.6, 2.2, 1.4, 'rgba(255,120,120,.42)');
  disc(g, right + 1.6, 5.6, 2.2, 1.4, 'rgba(255,120,120,.42)');
  g.fillStyle = '#a8322d';
  g.beginPath();
  g.arc(mouth, 5.6, 3.1, 0.08, Math.PI - 0.08);
  g.closePath();
  g.fill();
  disc(g, mouth, 7.7, 1.5, 0.8, '#ff8f8a');
  g.restore();
}
