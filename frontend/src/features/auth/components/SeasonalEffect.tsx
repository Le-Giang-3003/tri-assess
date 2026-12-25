import { useEffect, useRef, useState } from 'react';

import type { startSeason } from '../season/engine';
import { seasonOfMonth } from '../season/season';

/** Hiệu ứng theo mùa quanh màn đăng nhập. Chỉ trang trí: trình đọc màn hình và chuột đều bỏ qua. */
export function SeasonalEffect() {
  const [season] = useState(() => seasonOfMonth(new Date().getMonth() + 1));
  const back = useRef<HTMLCanvasElement>(null);
  const front = useRef<HTMLCanvasElement>(null);
  const rays = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const shell = back.current?.closest<HTMLElement>('.login-shell');
    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    const themeObserver = new MutationObserver(() => restart());
    let start: typeof startSeason | undefined;
    let stop: (() => void) | undefined;
    let left = false;

    function restart() {
      stop?.();
      if (!start || !shell || !back.current || !front.current) return;
      stop = start({
        shell,
        back: back.current,
        front: front.current,
        rays: rays.current,
        season,
        dark: document.documentElement.classList.contains('dark'),
        still: reducedMotion.matches,
      });
    }
    // Nạp sau để form đăng nhập hiện trước; chờ font vì hiệu ứng né theo vị trí chữ.
    const load = async () => {
      const engine = await import('../season/engine');
      await document.fonts.ready;
      if (left) return;
      start = engine.startSeason;
      restart();
      themeObserver.observe(document.documentElement, { attributeFilter: ['class'] });
      reducedMotion.addEventListener('change', restart);
    };
    // Mất hiệu ứng thì vẫn đăng nhập được, nên không báo lỗi cho người dùng.
    load().catch((error: unknown) => console.warn('Không nạp được hiệu ứng theo mùa', error));

    return () => {
      left = true;
      stop?.();
      themeObserver.disconnect();
      reducedMotion.removeEventListener('change', restart);
    };
  }, [season]);

  return (
    <>
      <div className="login-season" data-season={season} aria-hidden="true">
        {season === 'summer' && <div className="login-season-rays" ref={rays} />}
        <canvas ref={back} />
      </div>
      <canvas className="login-season-front" ref={front} aria-hidden="true" />
    </>
  );
}
