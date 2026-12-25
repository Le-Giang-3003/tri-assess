import { useCallback, useRef } from 'react';

import { type SeasonLook, useSeasonEffect } from '@/features/auth/season/useSeasonEffect';

/**
 * Hiệu ứng theo mùa SAU nội dung mọi màn bên trong. Chỉ trang trí: trình đọc màn hình và chuột đều bỏ
 * qua. Canvas nằm trong dòng cuộn của trang nên lớp đọng không rời mép phiếu khi cuộn nhanh.
 */
export function SeasonalBackdrop() {
  const canvas = useRef<HTMLCanvasElement>(null);
  const load = useCallback(async () => {
    const { startBackdrop } = await import('./season/backdrop');
    return (look: SeasonLook) =>
      startBackdrop(canvas.current!, canvas.current!.closest<HTMLElement>('.app-shell')!, look);
  }, []);
  const season = useSeasonEffect(load);
  if (season === 'off') return null;

  return (
    <div
      aria-hidden="true"
      data-season={season}
      className="pointer-events-none absolute inset-0 -z-10 overflow-hidden print:hidden"
    >
      <canvas ref={canvas} className="absolute left-0" />
    </div>
  );
}
