import { cn } from '@/lib/utils';

type Pillar = 'internal' | 'external' | 'industry';

interface Station {
  pillar: Pillar;
  name: string;
  note: string;
  x: number;
  y: number;
  /** Vị trí nhãn so với trạm. */
  label: { x: number; y: number; anchor: 'start' | 'middle' | 'end' };
}

// Bố trí theo đúng dấu logo: teal trái, tím phải, cam đáy.
const STATIONS: Station[] = [
  {
    pillar: 'internal',
    name: 'INTERNAL',
    note: 'Nhóm khai, GVHD xác nhận',
    x: 118,
    y: 128,
    label: { x: 118, y: 84, anchor: 'start' },
  },
  {
    pillar: 'external',
    name: 'EXTERNAL',
    note: 'Hội đồng quan sát trực tiếp',
    x: 522,
    y: 128,
    label: { x: 522, y: 84, anchor: 'end' },
  },
  {
    pillar: 'industry',
    name: 'INDUSTRY',
    note: 'Analytics, quy tắc, AI',
    x: 320,
    y: 478,
    label: { x: 352, y: 486, anchor: 'start' },
  },
];

const CLAIM = { x: 320, y: 262 };

const STROKE: Record<Pillar, string> = {
  internal: 'stroke-internal',
  external: 'stroke-external',
  industry: 'stroke-industry',
};
const FILL: Record<Pillar, string> = {
  internal: 'fill-internal',
  external: 'fill-external',
  industry: 'fill-industry',
};

/** Mốc trig △ có chấm tâm — ký hiệu trạm đo trên tờ bản đồ, cũng là hình của dấu logo. */
function TrigMark({ x, y, pillar }: { x: number; y: number; pillar: Pillar }) {
  return (
    <g transform={`translate(${x} ${y})`}>
      <path
        d="M0 -13 L11.3 6.5 L-11.3 6.5 Z"
        className={cn('fill-background', STROKE[pillar])}
        strokeWidth={1.75}
      />
      <circle r={2.4} className={FILL[pillar]} />
    </g>
  );
}

/**
 * Sơ đồ lưới tam giác của màn đăng nhập: ba trụ là ba trạm cùng ngắm vào một nhận định.
 * Khi tải, ba tia ngắm vẽ vào và hội tụ. `misclosed` (đăng nhập lỗi) cho thấy sai số khép:
 * ba tia không còn gặp nhau ở một điểm, ellipse sai số nở ra.
 */
export function SurveyNetwork({
  misclosed = false,
  className,
}: {
  misclosed?: boolean;
  className?: string;
}) {
  return (
    <svg
      viewBox="0 0 640 560"
      className={cn('h-auto w-full overflow-visible', className)}
      role="img"
      aria-labelledby="survey-network-title"
    >
      <title id="survey-network-title">
        Ba trụ bằng chứng Internal, External và Industry cùng xác minh một nhận định
      </title>

      {/* Lưới tam giác giữa các trạm — nét đứt như cạnh đo chưa khép. */}
      <g className="stroke-subtle" strokeWidth={1} strokeDasharray="2 6" fill="none">
        <path
          d={`M${STATIONS[0]!.x} ${STATIONS[0]!.y} L${STATIONS[1]!.x} ${STATIONS[1]!.y} L${STATIONS[2]!.x} ${STATIONS[2]!.y} Z`}
        />
      </g>

      {/* Cung góc tại điểm nhận định. */}
      <g className="stroke-subtle" strokeWidth={1} fill="none">
        <path d="M296 245 A30 30 0 0 1 344 245" />
        <path d="M349 270 A30 30 0 0 1 333 290" />
        <path d="M307 290 A30 30 0 0 1 291 270" />
      </g>

      {/* Tia ngắm: mỗi trụ một màu, vẽ vào khi tải (motion của thế giới này). */}
      <g fill="none" strokeWidth={1.75} strokeLinecap="round">
        {STATIONS.map((s, i) => (
          <line
            key={s.pillar}
            x1={s.x}
            y1={s.y}
            x2={CLAIM.x}
            y2={CLAIM.y}
            pathLength={1}
            className={cn(STROKE[s.pillar], 'survey-ray')}
            style={{ animationDelay: `${120 + i * 140}ms` }}
          />
        ))}
      </g>

      {/* Ellipse sai số + sai số khép khi đăng nhập lỗi. */}
      <g
        className={cn(
          'origin-center transition-[transform,opacity] duration-300 ease-out [transform-box:fill-box]',
          misclosed ? 'scale-[1.7]' : 'scale-100',
        )}
      >
        <ellipse
          cx={CLAIM.x}
          cy={CLAIM.y}
          rx={20}
          ry={11}
          transform={`rotate(-18 ${CLAIM.x} ${CLAIM.y})`}
          className={cn(
            'fill-none transition-colors',
            misclosed ? 'stroke-destructive' : 'stroke-foreground',
          )}
          strokeWidth={1}
          strokeDasharray="3 3"
        />
      </g>
      <path
        d={`M${CLAIM.x - 9} ${CLAIM.y - 6} L${CLAIM.x + 10} ${CLAIM.y - 3} L${CLAIM.x - 1} ${CLAIM.y + 9} Z`}
        className={cn(
          'fill-destructive/15 stroke-destructive transition-opacity duration-300',
          misclosed ? 'opacity-100' : 'opacity-0',
        )}
        strokeWidth={1.25}
      />

      {/* Điểm nhận định. */}
      <g className="stroke-foreground" strokeWidth={1.5}>
        <line x1={CLAIM.x - 7} y1={CLAIM.y} x2={CLAIM.x + 7} y2={CLAIM.y} />
        <line x1={CLAIM.x} y1={CLAIM.y - 7} x2={CLAIM.x} y2={CLAIM.y + 7} />
      </g>
      <g className="fill-foreground">
        <line
          x1={CLAIM.x + 14}
          y1={CLAIM.y + 12}
          x2={CLAIM.x + 70}
          y2={CLAIM.y + 46}
          className="stroke-foreground"
          strokeWidth={1}
        />
        <text
          x={CLAIM.x + 74}
          y={CLAIM.y + 52}
          className="text-[15px] font-semibold max-sm:text-[26px]"
        >
          Nhận định
        </text>
        <text
          x={CLAIM.x + 74}
          y={CLAIM.y + 70}
          className="fill-muted-foreground text-[12px] max-sm:hidden"
        >
          đạt / không đạt so với ngưỡng
        </text>
      </g>

      {/* Thước tỉ lệ — sơ đồ nguyên lý nên ghi thẳng là không theo tỉ lệ. */}
      <g className="max-sm:hidden" transform="translate(24 536)">
        {[0, 1, 2, 3].map((i) => (
          <rect
            key={i}
            x={i * 32}
            y={0}
            width={32}
            height={5}
            strokeWidth={1}
            className={cn('stroke-foreground', i % 2 ? 'fill-background' : 'fill-foreground')}
          />
        ))}
        <text x={136} y={6} className="fill-muted-foreground text-[11px]">
          Sơ đồ nguyên lý · không theo tỉ lệ
        </text>
      </g>

      {/* Trạm đo. */}
      {STATIONS.map((s) => (
        <g key={s.pillar}>
          <TrigMark x={s.x} y={s.y} pillar={s.pillar} />
          <text
            x={s.label.x}
            y={s.label.y}
            textAnchor={s.label.anchor}
            className={cn(
              FILL[s.pillar],
              'text-[13px] font-semibold tracking-[0.14em] max-sm:text-[24px]',
            )}
          >
            {s.name}
          </text>
          <text
            x={s.label.x}
            y={s.label.y + 18}
            textAnchor={s.label.anchor}
            className="fill-muted-foreground text-[12px] max-sm:hidden"
          >
            {s.note}
          </text>
        </g>
      ))}
    </svg>
  );
}
