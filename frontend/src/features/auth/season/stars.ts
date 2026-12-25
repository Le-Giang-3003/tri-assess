import { disc, random, TAU } from './paint';
import type { Scene, Stage } from './stage';

/** Sao nhấp nháy trên nền trời đêm; `spread` là số px vuông cho mỗi ngôi sao, càng nhỏ càng dày. */
export function createStars(
  stage: Stage,
  spread: number,
  color: string,
): Required<Pick<Scene, 'layout' | 'sky'>> {
  let stars: { x: number; y: number; r: number; speed: number; phase: number }[] = [];
  return {
    layout() {
      const rnd = random(15);
      stars = Array.from({ length: Math.round((stage.width * stage.height) / spread) }, () => ({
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
        disc(g, s.x, s.y, s.r, s.r, color);
      }
      g.globalAlpha = 1;
    },
  };
}
