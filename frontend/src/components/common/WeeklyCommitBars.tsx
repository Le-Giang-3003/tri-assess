import { formatCount, formatDate } from '@/lib/format';

const weekEnd = (weekStart: string) => new Date(Date.parse(weekStart) + 6 * 86_400_000);

/** Số commit theo tuần: màn Phân tích (FR-ANL-03) và hồ sơ minh chứng (FR-OBS-08). */
export function WeeklyCommitBars({
  title,
  weeks,
}: {
  title: string;
  /** `weekStart` thiếu khi backend đang chạy là bản cũ; lúc đó cột ghi số tuần. */
  weeks: { isoWeek: number; weekStart?: string; commitCount: number }[];
}) {
  const max = Math.max(...weeks.map((w) => w.commitCount));
  const total = weeks.reduce((sum, w) => sum + w.commitCount, 0);
  const from = weeks[0]?.weekStart;
  const to = weeks.at(-1)?.weekStart;

  return (
    <div className="space-y-3">
      <div>
        <h3 className="text-sm font-medium">{title}</h3>
        <p className="text-muted-foreground text-xs">
          {formatCount(total)} commit không tính merge
          {from && to
            ? `, từ ${formatDate(from)} đến ${formatDate(weekEnd(to))}. Mỗi cột là một tuần, ngày bên dưới là thứ Hai đầu tuần.`
            : '. Mỗi cột là một tuần trong năm.'}
        </p>
      </div>
      <div
        className="overflow-x-auto"
        role="region"
        aria-label={`${title}, cuộn ngang để xem đủ`}
        tabIndex={0}
      >
        <ul className="flex h-32 text-xs">
          {weeks.map((w) => (
            <li
              key={w.weekStart ?? w.isoWeek}
              className="figures flex min-w-10 flex-1 flex-col items-center gap-1"
            >
              <span className="border-border flex w-full flex-1 flex-col items-center justify-end border-b">
                {formatCount(w.commitCount)}
                {/* 1rem là dòng số ở trên: không trừ ra thì cột cao nhất bị ép lùn. */}
                <span
                  className="bg-primary min-h-0.5 w-6 shrink-0 rounded-t-xs"
                  style={{ height: `calc((100% - 1rem) * ${w.commitCount / max})` }}
                />
              </span>
              <span className="text-muted-foreground">
                <span className="sr-only"> commit, </span>
                {w.weekStart ? formatDate(w.weekStart).slice(0, 5) : `Tuần ${w.isoWeek}`}
              </span>
            </li>
          ))}
        </ul>
      </div>
    </div>
  );
}
