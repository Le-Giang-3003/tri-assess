import { formatCount, formatDate, formatDecimal } from '@/lib/format';
import { cn } from '@/lib/utils';
import { fillWeeks, type WeekCount, weekEnd } from '@/lib/weeks';

/** `2–8/6`, hoặc `30/6–6/7` khi tuần bắc qua hai tháng. */
function weekRange(weekStart: string) {
  const [d1, m1] = formatDate(weekStart).split('/').map(Number);
  const [d2, m2] = formatDate(weekEnd(weekStart)).split('/').map(Number);
  return m1 === m2 ? `${d1}–${d2}/${m2}` : `${d1}/${m1}–${d2}/${m2}`;
}

/**
 * Đường số commit theo tuần: màn Phân tích (FR-ANL-03) và hồ sơ minh chứng (FR-OBS-08). `weeks` có ít
 * nhất một tuần. Điểm, số và nhãn là HTML đặt theo phần trăm nên giữ nguyên cỡ chữ khi khung co giãn;
 * SVG chỉ vẽ đường nối.
 */
export function WeeklyCommitChart({ weeks }: { weeks: WeekCount[] }) {
  const list = fillWeeks(weeks);
  const counts = list.map((w) => w.commitCount);
  const total = counts.reduce((sum, n) => sum + n, 0);
  const max = Math.max(...counts);
  const average = total / list.length;
  const emptyWeeks = counts.filter((n) => n === 0).length;
  const busiest = counts.flatMap((n, i) => (n === max ? [i + 1] : []));
  const busiestStart = list[counts.indexOf(max)]?.weekStart;

  const height = (n: number) => (n / max) * 100;
  // Khung 100 × 100 được kéo giãn theo chỗ thật; mỗi điểm nằm giữa cột của tuần, đường đổi hướng ở mép cột.
  const x = (i: number) => (i / list.length) * 100;
  const line = counts
    .map((n, i) => {
      const point = `${x(i + 0.5)},${100 - height(n)}`;
      return i === 0
        ? `M${point}`
        : `C${x(i)},${100 - height(counts[i - 1]!)} ${x(i)},${100 - height(n)} ${point}`;
    })
    .join('');

  return (
    <div className="space-y-4">
      <div className="space-y-1 text-sm">
        <p>
          Nhiều nhất là {formatCount(max)} commit{' '}
          {busiest.length > 1
            ? `một tuần (tuần ${busiest.join(', ')}), mỗi tuần`
            : `ở tuần ${busiest[0]}${busiestStart ? ` (${weekRange(busiestStart)})` : ''},`}{' '}
          bằng {formatDecimal((max / total) * 100)}% tổng số {formatCount(total)} commit.
          {emptyWeeks > 0 && ` Có ${emptyWeeks} tuần không có commit nào.`}
        </p>
        <p className="text-muted-foreground">
          Đường càng cao, tuần đó nhóm lưu code càng nhiều. 1 commit là 1 lần lưu code, không tính
          lần gộp nhánh.
          {list[0]?.weekStart && ` Tuần 1 bắt đầu ngày ${formatDate(list[0].weekStart)}.`}
        </p>
      </div>
      <div className="figures flex text-xs">
        <div
          className="min-w-0 flex-1 overflow-x-auto"
          role="region"
          aria-label="Số commit theo tuần, cuộn ngang để xem đủ"
          tabIndex={0}
        >
          <div
            className="relative pt-8 pr-3 pl-4"
            // Cột hẹp nhất 2.125rem: cả kỳ 16 tuần vừa một màn laptop, không phải cuộn. 1.75rem là lề hai
            // bên: chỗ cho nhãn ngày của tuần đầu và tuần cuối, rộng hơn cột của nó.
            style={{ minWidth: `${list.length * 2.125 + 1.75}rem` }}
          >
            <div className="absolute top-8 right-3 left-4 h-36">
              <div className="bg-border absolute inset-x-0 top-full h-px" />
              <svg
                viewBox="0 0 100 100"
                preserveAspectRatio="none"
                className="relative size-full overflow-visible"
                aria-hidden="true"
              >
                <path d={`${line}V100H${x(0.5)}Z`} className="fill-primary/10" />
                <path
                  d={line}
                  className="stroke-primary fill-none"
                  strokeWidth={2.5}
                  vectorEffect="non-scaling-stroke"
                />
              </svg>
              <div
                className="border-muted-foreground absolute inset-x-0 border-t border-dashed"
                style={{ bottom: `${height(average)}%` }}
              />
            </div>
            <ul className="relative flex">
              {list.map((w, i) => (
                <li
                  key={w.weekStart ?? w.isoWeek}
                  className="@container min-w-0 flex-1 text-center"
                >
                  <span className="relative block h-36">
                    <span
                      className={cn(
                        'bg-primary ring-card absolute left-1/2 -translate-x-1/2 translate-y-1/2 rounded-full ring-2',
                        w.commitCount > average ? 'size-3.5' : 'size-2.5',
                      )}
                      style={{ bottom: `${height(w.commitCount)}%` }}
                    >
                      {/* Nền của số che đường trung bình chạy ngang phía sau. */}
                      <span className="bg-card absolute bottom-full left-1/2 mb-1 -translate-x-1/2 px-0.5 text-sm leading-5 font-semibold whitespace-nowrap">
                        {formatCount(w.commitCount)}
                        <span className="sr-only"> commit, </span>
                      </span>
                    </span>
                  </span>
                  <span
                    className={cn(
                      'flex flex-col items-center pt-2',
                      // Cột không đủ chỗ cho nhãn ngày thì chỉ ghi nhãn cách một tuần.
                      i % 2 === 1 ? '@max-[3.625rem]:sr-only' : '@max-[3.625rem]:whitespace-nowrap',
                    )}
                  >
                    <span>
                      Tuần {i + 1}
                      <span className="sr-only">, </span>
                    </span>
                    {w.weekStart && (
                      <span className="text-muted-foreground">{weekRange(w.weekStart)}</span>
                    )}
                  </span>
                </li>
              ))}
            </ul>
          </div>
        </div>
        {/* Ngoài khung cuộn, để trên điện thoại vẫn luôn thấy đường gạch là gì. */}
        <div className="relative mt-8 h-36 w-16 shrink-0">
          <p
            className="text-muted-foreground absolute -translate-y-1/2 pl-1.5 whitespace-nowrap"
            style={{ top: `${100 - height(average)}%` }}
          >
            Trung bình
            <br />
            {formatDecimal(average)}/tuần
          </p>
        </div>
      </div>
    </div>
  );
}
