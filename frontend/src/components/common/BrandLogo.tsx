import { cn } from '@/lib/utils';

import { WORDMARK_GLYPHS } from './brand-glyphs';

/**
 * Dấu TriAssess: ba mảnh = ba trụ. Hình học lấy nguyên từ logo/triassess-mark-color.svg;
 * màu đi qua token trụ nên tự đổi sang bản dark của logo.
 */
function MarkPaths() {
  return (
    <>
      <path d="M22.24 4.33 L2.00 40.55 L22.24 28.48 Z" fill="var(--pillar-internal, #0f766e)" className="fill-internal" />
      <path d="M3.64 43.67 L44.36 43.67 L24.00 31.53 Z" fill="var(--pillar-industry, #a34a06)" className="fill-industry" />
      <path d="M46.00 40.55 L25.76 4.33 L25.76 28.48 Z" fill="var(--pillar-external, #6d3a95)" className="fill-external" />
    </>
  );
}

export function BrandMark({ className }: { className?: string }) {
  return (
    <svg viewBox="0 0 48 48" className={cn('size-6 shrink-0', className)} aria-hidden="true">
      <MarkPaths />
    </svg>
  );
}

/** Logo ngang (dấu + wordmark). Chữ ăn `currentColor` để theo mực của theme. */
export function BrandLogo({ className }: { className?: string }) {
  return (
    <svg
      viewBox="0 0 192.25 48"
      className={cn('text-foreground h-8 w-auto', className)}
      role="img"
      aria-label="TriAssess"
    >
      <MarkPaths />
      <g fill="currentColor" transform="translate(59 34.508)">
        {WORDMARK_GLYPHS.map((glyph, i) => (
          <path key={i} transform={`translate(${glyph.x} 0) scale(0.0284 -0.0284)`} d={glyph.d} />
        ))}
      </g>
    </svg>
  );
}
