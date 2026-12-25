import { useCallback, useRef } from 'react';

import { type SeasonLook, useSeasonEffect } from '../season/useSeasonEffect';

/** Hiệu ứng theo mùa quanh màn đăng nhập. Chỉ trang trí: trình đọc màn hình và chuột đều bỏ qua. */
export function SeasonalEffect() {
  const back = useRef<HTMLCanvasElement>(null);
  const front = useRef<HTMLCanvasElement>(null);
  const rays = useRef<HTMLDivElement>(null);

  const load = useCallback(async () => {
    const { startSeason } = await import('../season/engine');
    // Vị trí chữ chỉ đo một lần lúc bắt đầu nên phải chờ font.
    await document.fonts.ready;
    return (look: SeasonLook) =>
      startSeason({
        ...look,
        shell: back.current!.closest<HTMLElement>('.login-shell')!,
        back: back.current!,
        front: front.current!,
        rays: rays.current,
      });
  }, []);
  const season = useSeasonEffect(load);
  if (season === 'off') return null;

  return (
    <>
      <div className="login-season" data-season={season} aria-hidden="true">
        {(season === 'summer' || season === 'autumn') && (
          <div className="login-season-rays" ref={rays} />
        )}
        <canvas ref={back} />
      </div>
      <canvas className="login-season-front" ref={front} aria-hidden="true" />
    </>
  );
}
