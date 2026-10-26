import { cn } from '@/lib/utils';

type Pillar = 'internal' | 'external' | 'industry';

// Bố trí theo đúng dấu logo: teal trái, tím phải, cam đáy. Nhãn đặt ngoài tam giác để không đè tia.
const STATIONS: {
  pillar: Pillar;
  name: string;
  x: number;
  y: number;
  label: { x: number; y: number; anchor: 'middle' | 'start' };
}[] = [
  { pillar: 'internal', name: 'Internal', x: 40, y: 70, label: { x: 40, y: 40, anchor: 'middle' } },
  {
    pillar: 'external',
    name: 'External',
    x: 320,
    y: 70,
    label: { x: 320, y: 40, anchor: 'middle' },
  },
  {
    pillar: 'industry',
    name: 'Industry',
    x: 180,
    y: 290,
    label: { x: 198, y: 296, anchor: 'start' },
  },
];

const CLAIM = { x: 180, y: 150 };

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

/**
 * Tam giác hội tụ của màn trước đăng nhập: ba trụ là ba đỉnh, ba tia màu trụ cùng chụm về một
 * nhận định. Khi tải, ba tia vẽ vào theo đúng nhịp vạch tuyến của danh sách trụ bên cạnh.
 */
export function EvidenceTriangle({ className }: { className?: string }) {
  return (
    <svg
      viewBox="0 0 360 330"
      className={cn('h-auto w-full overflow-visible', className)}
      role="img"
      aria-labelledby="evidence-triangle-title"
    >
      <title id="evidence-triangle-title">
        Ba trụ bằng chứng Internal, External và Industry cùng chụm về một nhận định
      </title>

      {/* Cạnh tam giác nối ba trụ — nét đứt, chỉ làm khung cho ba tia. */}
      <path
        d={`M${STATIONS[0]!.x} ${STATIONS[0]!.y} L${STATIONS[1]!.x} ${STATIONS[1]!.y} L${STATIONS[2]!.x} ${STATIONS[2]!.y} Z`}
        className="stroke-subtle"
        strokeWidth={1}
        strokeDasharray="2 5"
        fill="none"
      />

      <g fill="none" strokeWidth={2} strokeLinecap="round">
        {STATIONS.map((s, i) => (
          <line
            key={s.pillar}
            x1={s.x}
            y1={s.y}
            x2={CLAIM.x}
            y2={CLAIM.y}
            pathLength={1}
            className={cn(STROKE[s.pillar], 'survey-ray')}
            style={{ animationDelay: `${i * 120}ms` }}
          />
        ))}
      </g>

      {/* Điểm nhận định, chú thích kéo ra ngoài cạnh phải. */}
      <g className="stroke-foreground" strokeWidth={1.75}>
        <line x1={CLAIM.x - 7} y1={CLAIM.y} x2={CLAIM.x + 7} y2={CLAIM.y} />
        <line x1={CLAIM.x} y1={CLAIM.y - 7} x2={CLAIM.x} y2={CLAIM.y + 7} />
      </g>
      <line
        x1={CLAIM.x + 10}
        y1={CLAIM.y + 8}
        x2={CLAIM.x + 66}
        y2={CLAIM.y + 44}
        className="stroke-foreground"
        strokeWidth={1}
      />
      <text x={CLAIM.x + 70} y={CLAIM.y + 54} className="fill-foreground text-[18px] font-semibold">
        Nhận định
      </text>

      {/* Đỉnh: mốc △ có chấm tâm — cùng hình với dấu logo. */}
      {STATIONS.map((s) => (
        <g key={s.pillar}>
          <g transform={`translate(${s.x} ${s.y})`}>
            <path
              d="M0 -11 L9.5 5.5 L-9.5 5.5 Z"
              className={cn('fill-background', STROKE[s.pillar])}
              strokeWidth={2}
              strokeLinejoin="round"
            />
            <circle r={2.2} className={FILL[s.pillar]} />
          </g>
          <text
            x={s.label.x}
            y={s.label.y}
            textAnchor={s.label.anchor}
            className="fill-foreground text-[18px] font-semibold"
          >
            {s.name}
          </text>
        </g>
      ))}
    </svg>
  );
}
