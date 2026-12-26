import { useEffect } from 'react';

import { useSeason } from './choice';
import type { Season } from './season';

export interface SeasonLook {
  season: Season;
  dark: boolean;
  /** Người dùng bật "giảm chuyển động". */
  still: boolean;
}
/** Bắt đầu vẽ và trả về hàm dừng. */
type StartSeason = (look: SeasonLook) => () => void;

/**
 * Chạy hiệu ứng của mùa đang chọn (`off` thì không chạy), vẽ lại khi đổi mùa, đổi nền sáng/tối hoặc đổi "giảm chuyển động".
 * `load` phải giữ nguyên giữa các lần render (hàm ở ngoài component hoặc `useCallback`).
 */
export function useSeasonEffect(load: () => Promise<StartSeason>): Season | 'off' {
  const season = useSeason();

  useEffect(() => {
    if (season === 'off') return;
    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    const themeObserver = new MutationObserver(() => restart());
    let start: StartSeason | undefined;
    let stop: (() => void) | undefined;
    let left = false;

    const restart = () => {
      stop?.();
      stop = start?.({
        season,
        dark: document.documentElement.classList.contains('dark'),
        still: reducedMotion.matches,
      });
    };
    // Nạp sau để nội dung trang hiện trước.
    const begin = async () => {
      const loaded = await load();
      if (left) return;
      start = loaded;
      restart();
      themeObserver.observe(document.documentElement, { attributeFilter: ['class'] });
      reducedMotion.addEventListener('change', restart);
    };
    // Mất hiệu ứng thì trang vẫn dùng được, nên không báo lỗi cho người dùng.
    begin().catch((error: unknown) => console.warn('Không nạp được hiệu ứng theo mùa', error));

    return () => {
      left = true;
      stop?.();
      themeObserver.disconnect();
      reducedMotion.removeEventListener('change', restart);
    };
  }, [season, load]);

  return season;
}
