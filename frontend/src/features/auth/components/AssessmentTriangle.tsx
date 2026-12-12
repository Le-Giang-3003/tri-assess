import { useId } from 'react';

/** Three equally weighted source regions; a brand illustration, never a score chart. */
export function AssessmentTriangle({ compact = false }: { compact?: boolean }) {
  const id = useId();
  const clipId = `${id}-triangle`;

  return (
    <div className="mx-auto w-full max-w-[420px] select-none">
      <svg
        viewBox={compact ? '40 28 320 280' : '0 0 400 350'}
        className="block h-auto w-full"
        fill="none"
        xmlns="http://www.w3.org/2000/svg"
        role="img"
        aria-labelledby={`${id}-title ${id}-description`}
      >
        <title id={`${id}-title`}>Internal, External, Industry</title>
        <desc id={`${id}-description`}>
          Ba nguồn được thể hiện bằng ba vùng tam giác cân bằng: Internal màu cam, External màu xanh
          lá, Industry màu xanh dương. Mũ tốt nghiệp ở tâm đại diện cho môi trường học thuật. Đây là
          hình nhận diện nguồn, không phải biểu đồ điểm số.
        </desc>
        <defs>
          <clipPath id={clipId}>
            <path d="M194.8 44 A6 6 0 0 1 205.2 44 L344.8 286 A6 6 0 0 1 339.6 295 H60.4 A6 6 0 0 1 55.2 286 Z" />
          </clipPath>
        </defs>

        <g clipPath={`url(#${clipId})`} aria-hidden="true">
          <path d="M200 35 L275 165 L200 208.333 L125 165 Z" fill="var(--source-internal)" />
          <path d="M125 165 L200 208.333 L200 295 L50 295 Z" fill="var(--source-external)" />
          <path d="M275 165 L350 295 L200 295 L200 208.333 Z" fill="var(--source-industry)" />
          <g stroke="var(--surface)" strokeWidth="6" strokeLinecap="round">
            <path d="M200 208.333 L125 165 M200 208.333 L275 165 M200 208.333 V295" />
          </g>
        </g>

        <g
          stroke="var(--on-source-solid)"
          strokeWidth="2.3"
          strokeLinecap="round"
          strokeLinejoin="round"
          aria-hidden="true"
        >
          {/* Internal: people. */}
          <g transform="translate(200 111)">
            <circle cy="-9" r="6" />
            <path d="M-10 10 V7 C-10-2 10-2 10 7 V10" />
            <path d="M-15-12 A5 5 0 0 0-15-2 M-17 2 Q-23 2-23 10 M15-12 A5 5 0 0 1 15-2 M17 2 Q23 2 23 10" />
          </g>
          {/* External: academic review. */}
          <g transform="translate(120 247)">
            <path d="M-17-10 L0-20 L17-10 Z M-18-6 H18 M-13-6 V11 M-4-6 V11 M4-6 V11 M13-6 V11 M-19 12 H19" />
          </g>
          {/* Industry: professional context. */}
          <g transform="translate(280 247)">
            <rect x="-17" y="-10" width="34" height="24" rx="4" />
            <path d="M-7-10 V-16 Q-7-19-4-19 H4 Q7-19 7-16 V-10 M-17 0 H-5 M5 0 H17" />
            <rect x="-5" y="-3" width="10" height="6" rx="1" />
          </g>
        </g>
        <g
          fill="var(--on-source-solid)"
          fontFamily="var(--font-sans), system-ui, sans-serif"
          fontSize="20"
          fontWeight="600"
          textAnchor="middle"
          aria-hidden="true"
        >
          <text x="200" y="148">
            Internal
          </text>
          <text x="120" y="284">
            External
          </text>
          <text x="280" y="284">
            Industry
          </text>
        </g>

        <g aria-hidden="true">
          <circle
            cx="200"
            cy="208.333"
            r="33"
            fill="var(--surface)"
            stroke="var(--border-subtle)"
          />
          <g
            transform="translate(200 208.333)"
            stroke="var(--text)"
            strokeWidth="2.3"
            strokeLinecap="round"
            strokeLinejoin="round"
          >
            <path d="M0-13 L20-4 L0 5 L-20-4 Z M-13 0 V9 Q0 22 13 9 V0 M15-1 V12" />
            <circle cx="15" cy="14" r="1.5" fill="var(--text)" />
          </g>
        </g>
      </svg>
    </div>
  );
}
