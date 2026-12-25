import {
  APRICOT,
  apricotPetal,
  AUTUMN,
  type Ctx,
  disc,
  FLAME,
  flamePetal,
  leaf,
  mapleLeaf,
  PEACH,
  peachPetal,
  radial,
  settle,
  sheet,
  snowflake,
} from './paint';
import type { Season } from './season';

/** Mỗi loại vật rơi có bản nét và bản hơi mờ cho vật ở rất xa hoặc rất gần. */
export function paintSprites(season: Season, dark: boolean) {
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
