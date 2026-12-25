import { clamp, type Ctx, disc, lerp, line, linear, radial } from './paint';
import type { Scene, Stage } from './stage';

/** Mỗi lượt bay qua màn hết `FLIGHT` giây, `CYCLE` giây có một lượt. */
const FLIGHT = 12;
const CYCLE = 19;
/** Vị trí bốn con tuần lộc so với xe; con đầu đàn mũi đỏ. */
const TEAM = [62, 104, 146, 188] as const;

/** Tuần lộc đang phi, quay mặt sang phải, cao khoảng 50 đơn vị, gốc ở giữa bụng. */
function drawReindeer(g: Ctx, t: number, phase: number, leader: boolean) {
  const stride = t * 9 + phase;
  g.lineCap = 'round';
  g.lineJoin = 'round';
  const leg = (x: number, shift: number, color: string) => {
    const swing = Math.sin(stride + shift);
    const kx = x + swing * 7;
    const ky = 11;
    const ex = kx + (x > 0 ? 2 : -3) + Math.cos(stride + shift) * 6;
    g.strokeStyle = color;
    g.lineWidth = 3;
    line(g, x, 3, kx, ky);
    g.lineWidth = 2.1;
    line(g, kx, ky, ex, 20 - Math.max(0, swing) * 4);
  };
  leg(-10, 2.4, '#6f4526');
  leg(9, 0.6, '#6f4526');
  // Thân, ức và mông.
  g.fillStyle = linear(g, [0, -10, 0, 9], [0, '#c08a58'], [1, '#8a5a34']);
  g.fill(new Path2D('M-15-5C-10-10 6-9 12-10C17-9 17 2 11 6C2 9-8 8-13 6C-19 3-19-2-15-5Z'));
  disc(g, -17.5, -4, 3.6, 2.4, '#fff3e0', -0.6);
  leg(-13, 0, '#8a5a34');
  leg(12, 3.4, '#8a5a34');
  // Cổ và đầu.
  g.strokeStyle = '#a87446';
  g.lineWidth = 7;
  line(g, 11, -6, 18, -18);
  g.strokeStyle = '#d6352f';
  g.lineWidth = 3;
  line(g, 11.5, -12, 18.5, -9);
  disc(g, 16.2, -8.2, 1.9, 1.9, '#ffd43b');
  disc(g, 21, -21, 6.4, 4.4, '#b07b4b', 0.35);
  disc(g, 14.8, -24, 3.4, 1.6, '#a87446', -0.7);
  disc(g, 20.6, -22.2, 1, 1.1, '#20130b');
  if (leader) {
    disc(
      g,
      27,
      -18.4,
      7,
      7,
      radial(g, [27, -18.4, 0, 27, -18.4, 7], [0, 'rgba(255,90,70,.8)'], [1, 'rgba(255,60,50,0)']),
    );
    disc(g, 27, -18.4, 2.1, 2.1, '#ff3b30');
  } else {
    disc(g, 26.8, -18.6, 1.5, 1.4, '#2b1a10');
  }
  g.strokeStyle = '#ecd3a4';
  g.lineWidth = 1.5;
  for (const [dx, dy] of [
    [0, 0],
    [-3.4, 0.6],
  ] as const) {
    g.beginPath();
    g.moveTo(17.5 + dx, -25 + dy);
    g.quadraticCurveTo(12 + dx, -32 + dy, 15.5 + dx, -40 + dy);
    g.moveTo(14 + dx, -31 + dy);
    g.lineTo(8.6 + dx, -36 + dy);
    g.moveTo(14 + dx, -35 + dy);
    g.lineTo(19.5 + dx, -38.6 + dy);
    g.stroke();
  }
}

/** Xe trượt đỏ chở túi quà và ông già Noel đang vẫy tay; gốc ở giữa đáy xe. */
function drawSleigh(g: Ctx, t: number) {
  g.lineCap = 'round';
  g.lineJoin = 'round';
  // Càng trượt.
  g.strokeStyle = '#ffd27a';
  g.lineWidth = 2.6;
  g.stroke(new Path2D('M-34 13L24 13Q38 13 37 1'));
  g.lineWidth = 2;
  line(g, -20, 13, -18, 4);
  line(g, 12, 13, 11, 4);

  // Túi quà.
  g.fillStyle = radial(g, [-24, -30, 2, -20, -20, 24], [0, '#b98652'], [1, '#6d4526']);
  g.fill(new Path2D('M-38-6C-44-26-32-40-20-38C-6-38 0-24-4-6Z'));
  for (const [x, y, w, color, turn] of [
    [-30, -40, 11, '#4f7cff', -0.3],
    [-17, -42, 10, '#37b24d', 0.2],
  ] as const) {
    g.save();
    g.translate(x, y);
    g.rotate(turn);
    g.fillStyle = color;
    g.fillRect(-w / 2, -w / 2, w, w);
    g.fillStyle = '#ffe08a';
    g.fillRect(-1.1, -w / 2, 2.2, w);
    g.fillRect(-w / 2, -1.1, w, 2.2);
    g.restore();
  }

  // Ông già Noel: thân, dây cương, tay vẫy, đầu, râu, mũ.
  g.fillStyle = linear(g, [-6, 0, 20, 0], [0, '#a5141d'], [0.6, '#e5303a'], [1, '#f2525a']);
  g.fill(new Path2D('M-5 0C-8-16-2-28 7-28C17-28 21-14 19 0Z'));
  g.fillStyle = '#fff';
  g.fillRect(5.4, -27, 3.6, 27);
  g.fillStyle = '#23262f';
  g.fillRect(-5.5, -9, 25, 4);
  g.fillStyle = '#ffd43b';
  g.fillRect(4.6, -9.6, 5.4, 5.2);
  g.strokeStyle = '#e5303a';
  g.lineWidth = 6.4;
  line(g, 14, -21, 22, -13, 28, -15);
  disc(g, 29.5, -15.4, 3.2, 3, '#fff');
  const wave = Math.sin(t * 6) * 0.3;
  g.save();
  g.translate(1, -22);
  g.rotate(-0.5 + wave);
  g.strokeStyle = '#d2242e';
  g.lineWidth = 6.4;
  line(g, 0, 0, -4, -15);
  disc(g, -4.4, -17.5, 3.9, 2, '#fff');
  disc(g, -5, -21.4, 3.3, 3.3, '#2f9e44');
  g.restore();
  disc(g, 9, -35, 8, 8, '#f6c8a4');
  g.fillStyle = '#fff';
  g.fill(new Path2D('M2-36C0-26 6-20 12-20C19-21 20-29 17.4-34C14-31 9-31 7-35C5-33 3-34 2-36Z'));
  disc(g, 14.6, -34.4, 2.2, 1.9, '#f0907a');
  disc(g, 12.4, -37.2, 1, 1.2, '#2b1a10');
  g.fillStyle = '#e5303a';
  const flap = Math.sin(t * 7) * 2.5;
  g.beginPath();
  g.moveTo(1, -39);
  g.quadraticCurveTo(4, -53, 13, -49);
  g.quadraticCurveTo(18, -46, 17.4, -39.6);
  g.closePath();
  g.fill();
  g.beginPath();
  g.moveTo(3, -44);
  g.quadraticCurveTo(-3, -53, -13, -47 + flap);
  g.quadraticCurveTo(-4, -47, 7, -46);
  g.fill();
  disc(g, -14, -46.4 + flap, 3.2, 3.2, '#fff');
  g.strokeStyle = '#fff';
  g.lineWidth = 4.4;
  line(g, 1.4, -40.4, 17, -40.8);

  // Thân xe che phần chân.
  g.fillStyle = linear(g, [0, -16, 0, 9], [0, '#f04350'], [0.6, '#c31826'], [1, '#8c0f1b']);
  const body = new Path2D(
    'M-42-18C-38-16-37-9-30-7C-18-4 8-3 20-8C27-11 31-17 37-15C42-12 37 5 24 7L-26 7C-40 6-44-6-42-18Z',
  );
  g.fill(body);
  g.strokeStyle = '#ffd27a';
  g.lineWidth = 1.7;
  g.stroke(body);
  g.lineWidth = 1.2;
  g.stroke(new Path2D('M-32 0Q-16 4 0 1T26-2'));
}

/** Đêm Noel: ông già Noel cưỡi xe tuần lộc bay ngang trời, kéo theo vệt bụi sao vàng. */
export function createSleigh(stage: Stage): Required<Pick<Scene, 'sky'>> {
  let clock = 0;
  let dust: { x: number; y: number; vy: number; age: number; life: number; r: number }[] = [];
  let owed = 0;

  /** Đường bay từ trái sang phải: lượn nhẹ trong dải trời giữa thanh trên cùng và cột chữ. */
  const path = (k: number, z: number) => ({
    x: lerp(-250 * z, stage.width + 120 * z, k),
    y:
      stage.height * 0.158 -
      Math.sin(k * Math.PI) * stage.height * 0.014 -
      k * stage.height * 0.012,
  });

  return {
    sky(g, _t, dt) {
      // Màn hẹp chỉ có chữ và thẻ, không còn khoảng trời cho xe bay.
      if (!stage.wide) return;
      clock += dt;
      const z = 1.12 * clamp(stage.scale, 0.7, 1.3);
      const k = (clock % CYCLE) / FLIGHT;
      const flying = k < 1;
      const at = path(k, z);
      const next = path(k + 0.01, z);

      owed = flying ? owed + dt * 70 : 0;
      for (; owed > 1; owed--) {
        dust.push({
          x: at.x - (20 + Math.random() * 26) * z,
          y: at.y + (4 + Math.random() * 14) * z,
          vy: 8 + Math.random() * 20,
          age: 0,
          life: 1.1 + Math.random() * 1.6,
          r: 0.7 + Math.random() * 1.5,
        });
      }
      dust = dust.filter((p) => {
        p.age += dt;
        p.y += p.vy * dt;
        const left = 1 - p.age / p.life;
        if (left <= 0) return false;
        const alpha = left * (0.55 + 0.45 * Math.sin(p.age * 16 + p.x)) * stage.fade(p.x, p.y);
        disc(g, p.x, p.y, p.r, p.r, `rgba(255,224,140,${alpha})`);
        return true;
      });
      if (!flying) return;

      g.save();
      // Đi qua chữ thì mờ hẳn để chữ vẫn đọc được.
      const front = TEAM.at(-1)! * z;
      g.globalAlpha = Math.min(
        stage.fade(at.x, at.y),
        stage.fade(at.x + front / 2, at.y),
        stage.fade(at.x + front, at.y),
      );
      g.translate(at.x, at.y);
      g.rotate(Math.atan2(next.y - at.y, next.x - at.x));
      g.scale(z, z);
      g.save();
      g.translate(75, -8);
      g.scale(1, 0.4);
      disc(
        g,
        0,
        0,
        190,
        190,
        radial(g, [0, 0, 0, 0, 0, 190], [0, 'rgba(150,190,255,.26)'], [1, 'rgba(150,190,255,0)']),
      );
      g.restore();

      const bob = (i: number) => Math.sin(clock * 4.5 + i * 0.9) * 2.6;
      g.strokeStyle = '#d9a441';
      g.lineWidth = 1.2;
      g.beginPath();
      g.moveTo(30, -15);
      TEAM.forEach((x, i) => g.quadraticCurveTo(x - 22, -8 + bob(i), x + 11, -9 + bob(i)));
      g.stroke();
      TEAM.forEach((x, i) => {
        g.save();
        g.translate(x, bob(i));
        drawReindeer(g, clock, i * 1.3, i === TEAM.length - 1);
        g.restore();
      });
      g.translate(0, Math.sin(clock * 3.2) * 1.8);
      drawSleigh(g, clock);
      g.restore();
    },
  };
}
