import type { ReactNode } from 'react';
import { NavLink } from 'react-router';

import { ROUTES } from '@/constants/routes';
import { useMe } from '@/features/auth/api/auth-api';
import { useRoundsTimeSlots } from '@/features/sch/api/sch-api';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';
import { formatDate } from '@/lib/format';
import { cn } from '@/lib/utils';

import { ROUND_STATUS_LABEL } from '../labels';
import type { Round, RoundStatus } from '../types';

/**
 * Các mốc ngày của một mốc, mỗi dòng ghi rõ nguồn: hạn đăng ký slot (PM nhập ở form mốc) và khoảng
 * ngày review (từ slot đầu đến slot cuối, sinh ở màn Xếp lịch). Hạn đăng ký thường đứng trước các
 * ngày review nên hiện trước. Không có cái nào thì nói là chưa có lịch.
 */
function dateLines(round: Round, slots: Array<{ startAt: string; endAt: string }> | undefined) {
  const lines: string[] = [];
  if (round.slotRegistrationDeadline)
    lines.push(`Hạn đăng ký ${formatDate(round.slotRegistrationDeadline)}`);
  if (slots && slots.length > 0) {
    // ISO UTC cùng định dạng nên so chuỗi là so thời gian.
    const from = formatDate(slots.map((s) => s.startAt).reduce((a, b) => (b < a ? b : a)));
    const to = formatDate(slots.map((s) => s.endAt).reduce((a, b) => (b > a ? b : a)));
    lines.push(from === to ? `Review ${from}` : `Review ${from} – ${to}`);
  }
  return lines.length > 0 ? lines : ['Chưa có lịch'];
}

/** Mốc đang diễn ra. Backend không cho mốc sau tiến khi mốc trước chưa đóng, nên nhiều nhất một đèn nháy. */
const isRunning = (status: RoundStatus) => status !== 'Draft' && status !== 'Closed';

/**
 * Dải mốc thời gian của kỳ đang hoạt động ở thanh bên: các milestone nối nhau bằng một đường dọc,
 * mỗi mốc ghi trạng thái và khoảng ngày (từ – đến). Mọi vai đọc được — hai endpoint nguồn chỉ cần đăng nhập.
 */
export function MilestoneTimeline({
  action,
  onNavigate,
}: {
  action?: ReactNode;
  /** Gọi khi người dùng bấm một mốc — ngăn kéo Menu dùng để tự đóng. */
  onNavigate?: () => void;
}) {
  const { activeTerm, roundList, isLoading, error } = useWorkingRound([]);
  const isPm = useMe().data?.roles.includes('ProgramManager') ?? false;
  const slots = useRoundsTimeSlots(roundList.map((r) => r.id));

  // Chưa biết kỳ nào thì chưa có gì để nói; còn lại luôn hiện một dòng, để "không thấy timeline"
  // không bao giờ là một sự im lặng không giải thích được.
  if (isLoading) return null;

  const note = error
    ? 'Không tải được các mốc của kỳ.'
    : !activeTerm
      ? 'Chưa có kỳ nào.'
      : roundList.length === 0
        ? `Kỳ ${activeTerm.code}: chưa dựng mốc.`
        : null;

  return (
    <section aria-label="Mốc thời gian của kỳ">
      <div className="flex items-center justify-between gap-2 pb-3">
        <p className="text-foreground truncate text-sm font-semibold">
          Mốc thời gian{activeTerm ? ` · ${activeTerm.code}` : ''}
        </p>
        {action}
      </div>
      {note && <p className="text-subtle text-xs">{note}</p>}
      <ol className="relative ml-1 space-y-4">
        {/* Đường nối các mốc: nằm sau chấm, dừng ở chấm cuối. */}
        <span aria-hidden="true" className="bg-border absolute top-2 bottom-2 left-[5px] w-px" />
        {roundList.map((round, i) => {
          const body = (
            <>
              <p className="text-foreground truncate text-sm leading-tight font-medium">
                {round.name}
              </p>
              {dateLines(round, slots[i]?.data).map((line) => (
                <p key={line} className="text-muted-foreground figures text-xs">
                  {line}
                </p>
              ))}
              <p className="text-subtle text-xs">{ROUND_STATUS_LABEL[round.status]}</p>
            </>
          );
          return (
            <li
              key={round.id}
              aria-current={isRunning(round.status) ? 'step' : undefined}
              className="relative pl-6"
            >
              <span
                aria-hidden="true"
                className={cn(
                  'bg-background absolute top-1 left-0 size-[11px] rounded-full border-2',
                  round.status === 'Draft' ? 'border-border' : 'border-primary',
                  round.status === 'Closed' && 'bg-primary',
                  isRunning(round.status) && 'signal-light ring-primary/25 ring-4',
                )}
              />
              {isPm ? (
                // Chỉ PM có màn cấu hình mốc (/pm/milestones/:id); vai khác chưa có màn chi tiết mốc nào để mở.
                <NavLink
                  to={ROUTES.pmMilestone(round.id)}
                  onClick={onNavigate}
                  className={({ isActive }) =>
                    cn(
                      'hover:bg-accent/60 -mx-2 -my-1 block rounded-md px-2 py-1 transition-colors',
                      isActive && 'bg-accent',
                    )
                  }
                >
                  {body}
                  <span className="sr-only"> — mở cấu hình mốc</span>
                </NavLink>
              ) : (
                body
              )}
            </li>
          );
        })}
      </ol>
    </section>
  );
}
