import { AlertTriangle } from 'lucide-react';

import { formatCount, formatDecimal } from '@/lib/format';
import { cn } from '@/lib/utils';
import { fillWeeks } from '@/lib/weeks';

import type { StudentContribution, TeamAnalytics } from '../types';

const pct = (v: number | null) => (v === null ? '—' : `${formatDecimal(v)}%`);

/** `deltaPercent` của API là khai − làm. Chỉ nói chênh bao nhiêu, không nói nhiều hay ít là xấu (BR-08). */
function gapText(deltaPercent: number) {
  const points = formatDecimal(Math.abs(deltaPercent));
  if (points === '0') return 'bằng phần đã khai';
  return `${deltaPercent < 0 ? 'nhiều' : 'ít'} hơn phần đã khai ${points} điểm %`;
}

function StudentRow({
  student: s,
  weeks,
  peak,
}: {
  student: StudentContribution;
  weeks: TeamAnalytics['weeklyCommits'];
  /** Tuần cao nhất trong cả nhóm: mọi sinh viên chung một thang nên so được cột của người này với người kia. */
  peak: number;
}) {
  const counts = weeks.map(
    (w) =>
      s.weeklyCommits.find((x) => x.isoWeek === w.isoWeek && x.weekStart === w.weekStart)
        ?.commitCount ?? 0,
  );
  const declared = s.declaredSharePercent;

  return (
    <li className="grid gap-x-8 gap-y-3 py-4 md:grid-cols-[minmax(0,1fr)_minmax(0,2.5fr)_10rem] md:items-center">
      <div className="text-sm">
        <p className="font-medium">{s.studentName}</p>
        <p className="text-muted-foreground">
          {[s.studentCode, s.gitHubUsername].filter(Boolean).join(' · ')}
        </p>
      </div>
      {s.gitHubUsername === null ? (
        <div className="text-sm md:col-span-2">
          <p className="text-status-warning flex items-start gap-2">
            <AlertTriangle className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
            Chưa khai GitHub username nên chưa tính được
          </p>
          {declared !== null && (
            <p className="text-muted-foreground">Nhóm khai bạn này làm {pct(declared)}</p>
          )}
        </div>
      ) : (
        <>
          <div className="text-sm">
            {s.commitSharePercent !== null && (
              <div
                className="bg-muted ring-border relative mb-2 h-4 rounded ring-1 ring-inset"
                aria-hidden="true"
              >
                <div
                  className="bg-primary h-full rounded"
                  style={{ width: `${s.commitSharePercent}%` }}
                />
                {declared !== null && (
                  <div
                    className="bg-foreground ring-card absolute -inset-y-1 w-0.5 -translate-x-1/2 ring-1"
                    style={{ left: `${declared}%` }}
                  />
                )}
              </div>
            )}
            <p>
              {s.commitSharePercent === null
                ? 'Nhóm chưa có commit nào để tính'
                : `Làm ${pct(s.commitSharePercent)} (${formatCount(s.commitCount)} commit)`}
              {declared !== null && `, khai ${pct(declared)}`}
            </p>
            {s.deltaPercent !== null && (
              <p className="text-muted-foreground">{gapText(s.deltaPercent)}</p>
            )}
          </div>
          {s.commitCount > 0 && (
            <div>
              <div
                role="img"
                aria-label={`Số commit từng tuần của ${s.studentName}: ${counts.join(', ')}`}
                className="border-border flex h-10 items-end gap-px border-b"
                // Chặn bề rộng ở cả khung, không ở từng cột: đường kẻ dài hơn cột cuối trông như còn tuần trống.
                style={{ maxWidth: `${counts.length * 1.5}rem` }}
              >
                {counts.map((n, i) => (
                  <span
                    key={i}
                    className={cn('bg-primary flex-1 rounded-t-xs', n > 0 && 'min-h-0.5')}
                    style={{ height: `${(n / peak) * 100}%` }}
                  />
                ))}
              </div>
              <p className="text-muted-foreground mt-1 text-xs">
                theo tuần, nhiều nhất {formatCount(Math.max(...counts))}
              </p>
            </div>
          )}
        </>
      )}
    </li>
  );
}

/**
 * Phần đóng góp của từng sinh viên (FR-ANL-03): thanh là tỉ lệ commit đo được, vạch đứng là tỉ lệ
 * nhóm tự khai ở mốc đang chọn. Bảng thu gọn bên dưới giữ nguyên mọi số API trả về.
 */
export function StudentContributions({ data }: { data: TeamAnalytics }) {
  const weeks = fillWeeks(data.weeklyCommits);
  const peak = Math.max(
    ...data.students.flatMap((s) => s.weeklyCommits.map((w) => w.commitCount)),
    1,
  );
  const hasDeclared = data.students.some((s) => s.declaredSharePercent !== null);
  const hasBars = data.students.some(
    (s) => s.gitHubUsername !== null && s.commitSharePercent !== null,
  );

  return (
    <>
      {hasBars && (
        <ul className="text-muted-foreground mb-4 flex flex-wrap gap-x-6 gap-y-1 text-sm">
          <li className="flex items-center gap-2">
            <span className="bg-primary h-3 w-4 shrink-0 rounded-xs" aria-hidden="true" />
            Phần làm thật, đếm từ GitHub
          </li>
          <li className="flex items-center gap-2">
            <span className="bg-foreground h-4 w-0.5 shrink-0" aria-hidden="true" />
            Phần nhóm tự khai{!hasDeclared && ' (mốc này chưa có)'}
          </li>
          <li className="flex items-center gap-2">
            <span
              className="bg-muted ring-border h-3 w-4 shrink-0 rounded-xs ring-1 ring-inset"
              aria-hidden="true"
            />
            Cả thanh là toàn bộ {formatCount(data.contributingCommitCount)} commit của nhóm
          </li>
        </ul>
      )}
      <ul className="divide-border border-border divide-y border-t">
        {data.students.map((s) => (
          <StudentRow key={s.studentId} student={s} weeks={weeks} peak={peak} />
        ))}
      </ul>

      <details className="border-border border-t pt-4 text-sm">
        <summary className="hover:text-primary cursor-pointer font-medium">
          Xem bảng số chi tiết
        </summary>
        <div
          className="usr-table-scroll record-scroll"
          role="region"
          aria-label="Bảng đóng góp, cuộn để xem đầy đủ"
          tabIndex={0}
        >
          <table className="ledger min-w-[36rem]">
            <caption className="sr-only">
              Tỉ lệ đóng góp từng sinh viên: khai báo so với commit thực tế
            </caption>
            <thead>
              <tr>
                <th scope="col">Sinh viên</th>
                <th scope="col">GitHub</th>
                <th scope="col" className="num">
                  Số commit
                </th>
                <th scope="col" className="num">
                  Làm thật
                </th>
                <th scope="col" className="num">
                  Đã khai
                </th>
                <th scope="col" className="num">
                  Khai trừ
                  <br />
                  làm thật
                </th>
                <th scope="col" className="num">
                  Tự làm phần
                  <br />
                  phụ trách
                </th>
              </tr>
            </thead>
            <tbody>
              {data.students.map((s) => (
                <tr key={s.studentId}>
                  <td>
                    {s.studentName}
                    {s.studentCode && (
                      <span className="text-muted-foreground"> · {s.studentCode}</span>
                    )}
                  </td>
                  <td className="whitespace-nowrap">
                    {s.gitHubUsername ?? <span className="text-muted-foreground">Chưa khai</span>}
                  </td>
                  <td className="num">{formatCount(s.commitCount)}</td>
                  <td className="num">{pct(s.commitSharePercent)}</td>
                  <td className="num">{pct(s.declaredSharePercent)}</td>
                  <td className="num">{pct(s.deltaPercent)}</td>
                  <td className="num">{pct(s.ownedPathCommitSharePercent)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <p className="text-muted-foreground mt-3">
          “Tự làm phần phụ trách” là trong các commit chạm vào phần code bạn đó nhận phụ trách, bao
          nhiêu phần trăm do chính bạn đó viết. Dấu — là chưa đo được, khác với 0%. Bạn nào chưa
          khai GitHub username thì đang được đếm là 0 commit.
        </p>
      </details>
    </>
  );
}
