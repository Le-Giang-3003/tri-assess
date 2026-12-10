import type { ReactNode } from 'react';
import { Link } from 'react-router';

import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded, Skeleton } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { ROUTES } from '@/constants/routes';
import { formatCount, formatDate, formatDateTime } from '@/lib/format';
import { statusTone } from '@/lib/status-tone';
import { cn } from '@/lib/utils';

import { useImports, usePreflight, useRounds, useTeams, useTerms } from '../api/acd-api';
import {
  MILESTONE_TYPE_LABEL,
  ROUND_STATUS_LABEL,
  ROUND_STATUSES,
  TERM_STATUS_LABEL,
} from '../labels';
import type { Round, RoundStatus, Term } from '../types';

// Panel của dashboard Program Manager (SCR-03). Mọi panel nói về CÙNG một kỳ: kỳ đang diễn ra,
// không có thì kỳ mới nhất — đúng mặc định của ô chọn kỳ ở các màn PM (`useSelectedTerm`).

function useWorkingTerm() {
  const terms = useTerms();
  const list = terms.data ?? [];
  const term = list.find((t) => t.status === 'Active') ?? list[0];
  return { terms, term };
}

const withTerm = (path: string, term: Term) => `${path}?term=${term.id}`;

/** Ba trạng thái chung của panel theo kỳ: lỗi / đang tải, chưa có kỳ nào, có kỳ. */
function ForWorkingTerm({ children }: { children: (term: Term) => ReactNode }) {
  const { terms, term } = useWorkingTerm();
  return (
    <Loaded query={terms} rows={4}>
      {() =>
        term ? (
          children(term)
        ) : (
          <div className="space-y-4">
            <Note>Chưa có kỳ nào. Tạo kỳ đầu tiên rồi import giảng viên và nhóm.</Note>
            <PanelLink to={ROUTES.pmTerms}>Mở Kỳ học & OGA</PanelLink>
          </div>
        )
      }
    </Loaded>
  );
}

// ---- Việc tiếp theo ----

/** Một việc của PM: chữ của việc là link tới màn làm nó, kèm một dòng vì sao. */
function NextItem({ to, text, why }: { to: string; text: ReactNode; why?: ReactNode }) {
  return (
    <li className="space-y-0.5 py-2.5 text-sm">
      <Link to={to} className="font-medium underline underline-offset-2 hover:no-underline">
        {text}
      </Link>
      {why && <div className="text-muted-foreground max-w-[64ch] text-xs">{why}</div>}
    </li>
  );
}

/** Dòng đang tải / dòng lỗi của danh sách việc — đều giữ danh sách không rỗng (xem PmNextStepsPanel). */
function PendingItem({
  query,
  what,
}: {
  query: { error: unknown; refetch: () => unknown };
  what: string;
}) {
  if (query.error) {
    return (
      <li className="py-2.5">
        <ProblemNotice
          error={query.error}
          action={<RetryButton what={what} onRetry={() => void query.refetch()} />}
        />
      </li>
    );
  }
  return (
    <li className="py-2.5">
      <Skeleton rows={1} />
    </li>
  );
}

/**
 * `detail` của preflight viết cho người làm hệ thống (tên field trong backtick, mã BR/FR). Câu nào
 * mang mã thì bỏ — `description` đã đủ nghĩa với PM; chi tiết đầy đủ nằm ở màn cấu hình mốc.
 */
const userFacing = (detail: string | null) => !!detail && !/`|\b(BR|FR|NFR)-\d/.test(detail);

/** Mốc kế tiếp chưa đóng: chuyển được sang bước sau chưa, còn thiếu gì (FR-ACD-08 preflight). */
function NextRoundItem({ round }: { round: Round }) {
  const preflight = usePreflight(round.id);
  if (!preflight.data)
    return <PendingItem query={preflight} what={`điều kiện của ${round.name}`} />;
  const forward = preflight.data.targets.find((t) => !t.isRollback);
  if (!forward) return null;
  const failed = forward.checks.filter((c) => c.status === 'Failed');
  const to = ROUND_STATUS_LABEL[forward.to];
  return (
    <NextItem
      to={ROUTES.pmMilestone(round.id)}
      text={
        forward.canTransition
          ? `${round.name}: đủ điều kiện chuyển sang ${to}`
          : `${round.name}: còn ${formatCount(failed.length)} điều kiện trước khi chuyển sang ${to}`
      }
      why={
        failed.length > 0 ? (
          <ul className="list-disc space-y-0.5 pl-4" aria-label="Điều kiện chưa đạt">
            {/* `description` là câu điều kiện ("Đã đặt hạn…"), nên phải nói rõ là CHƯA đạt. */}
            {failed.slice(0, 3).map((c) => (
              <li key={c.key}>
                Chưa đạt: {c.description}
                {userFacing(c.detail) && ` — ${c.detail}`}
              </li>
            ))}
            {failed.length > 3 && <li>và {formatCount(failed.length - 3)} điều kiện khác</li>}
          </ul>
        ) : (
          `Mốc đang ở ${ROUND_STATUS_LABEL[round.status]}.`
        )
      }
    />
  );
}

function NextRound({ term }: { term: Term }) {
  const rounds = useRounds(term.id);
  if (!rounds.data) return <PendingItem query={rounds} what="chuỗi mốc" />;
  const next = [...rounds.data]
    .sort((a, b) => a.sequence - b.sequence)
    .find((r) => r.status !== 'Closed');
  if (rounds.data.length === 0) {
    return (
      <NextItem
        to={withTerm(ROUTES.pmMilestones, term)}
        text={`Kỳ ${term.code} chưa có mốc nào — dựng chuỗi mốc`}
        why="Clone chuỗi mốc của kỳ trước, hoặc thêm từng mốc."
      />
    );
  }
  return next ? <NextRoundItem round={next} /> : null;
}

function TeamGapItem({ term }: { term: Term }) {
  const noLeader = useTeams(term.id, { missingLeader: true, page: 1, pageSize: 1 });
  const noSupervisor = useTeams(term.id, { missingSupervisor: true, page: 1, pageSize: 1 });
  if (!noLeader.data) return <PendingItem query={noLeader} what="nhóm thiếu leader" />;
  if (!noSupervisor.data) return <PendingItem query={noSupervisor} what="nhóm thiếu GVHD" />;
  const leader = noLeader.data.pagination.totalItems;
  const supervisor = noSupervisor.data.pagination.totalItems;
  if (leader + supervisor === 0) return null;
  const parts = [
    leader > 0 && `${formatCount(leader)} nhóm chưa có leader`,
    supervisor > 0 && `${formatCount(supervisor)} nhóm chưa có GVHD`,
  ].filter(Boolean);
  return (
    <NextItem
      to={withTerm(ROUTES.pmTeams, term)}
      text={`Bổ sung người cho nhóm: ${parts.join(', ')}`}
      why="Thành phần nhóm bị khoá khi mốc đầu tiên rời trạng thái Nháp."
    />
  );
}

function FailedImportItem({ term }: { term: Term }) {
  const imports = useImports(term.id);
  if (!imports.data) return <PendingItem query={imports} what="lịch sử import" />;
  const latest = [...imports.data].sort(
    (a, b) => Date.parse(b.createdAt) - Date.parse(a.createdAt),
  )[0];
  if (latest?.status !== 'Failed') return null;
  return (
    <NextItem
      to={withTerm(ROUTES.pmImports, term)}
      text={`Lần import gần nhất không xử lý được: ${latest.fileName}`}
      why="Xem lý do ở dòng lỗi của lần import đó rồi nạp lại file."
    />
  );
}

/**
 * Kỳ đang làm việc gói trong một dòng meta — dữ liệu tham chiếu, không phải việc; chi tiết ở SCR-15.
 * Trạng thái kỳ là chữ thường: "Đang diễn ra" không đòi hành động nên không xứng nền mực đặc.
 */
function TermMeta({ term: t }: { term: Term }) {
  return (
    <p className="text-muted-foreground mb-4 flex flex-wrap items-baseline gap-x-1.5 gap-y-1 text-sm">
      <span className="text-foreground">
        <span className="figures font-semibold">{t.code}</span> · {t.name}
      </span>
      <StatusTag tone={statusTone(t.status)}>{TERM_STATUS_LABEL[t.status]}</StatusTag>
      <span className="figures">
        · {formatDate(t.startDate)} – {formatDate(t.endDate)}
      </span>
      <span>
        · hạn baseline{' '}
        {t.baselineDeadline ? (
          <span className="figures">{formatDateTime(t.baselineDeadline)}</span>
        ) : (
          'chưa đặt'
        )}
      </span>
      <span className="figures">· {formatCount(t.teamCount)} nhóm ·</span>
      <Link
        to={ROUTES.pmTerm(t.id)}
        className="text-foreground underline underline-offset-2 hover:no-underline"
      >
        Kỳ học & OGA
      </Link>
    </p>
  );
}

/**
 * FR-ACD-01, 03, 04, 08 · Việc tiếp theo của PM ở kỳ đang làm việc, chỗ chặn lớn nhất trước. Mỗi
 * dòng tự tải; dòng đang tải hay lỗi vẫn giữ danh sách không rỗng, nên câu "không có việc nào"
 * chỉ hiện khi mọi nguồn đã trả lời.
 */
export function PmNextStepsPanel() {
  return (
    <ForWorkingTerm>
      {(t) => (
        <div>
          <TermMeta term={t} />
          <ul
            className="record-scroll divide-border border-border peer divide-y border-y empty:hidden"
            aria-label="Mốc cần chú ý"
            tabIndex={0}
          >
            <NextRound term={t} />
            <TeamGapItem term={t} />
            <FailedImportItem term={t} />
            {!t.baselineDeadline && (
              <NextItem
                to={ROUTES.pmTerm(t.id)}
                text="Đặt hạn chốt baseline của kỳ"
                why="Nhóm cần biết hạn chốt phạm vi trước khi GVHD chốt baseline."
              />
            )}
          </ul>
          <p className="text-muted-foreground hidden text-sm peer-empty:block">
            Không có việc nào đang chặn kỳ {t.code}.
          </p>
        </div>
      )}
    </ForWorkingTerm>
  );
}

/**
 * Thang vòng đời thu nhỏ của một mốc: sáu bậc, vạch mực tới bậc hiện tại, bậc chưa tới là kẻ tóc —
 * "bạn đang ở đây" của biển chỉ dẫn, cùng ngôn ngữ với thang ở màn cấu hình mốc (SCR-23).
 */
function RoundLadder({ status }: { status: RoundStatus }) {
  const at = ROUND_STATUSES.indexOf(status);
  return (
    <span
      className="block w-28 shrink-0"
      aria-label={`Bậc ${at + 1}/${ROUND_STATUSES.length}: ${ROUND_STATUS_LABEL[status]}`}
      role="img"
    >
      <span aria-hidden="true" className="flex gap-0.5">
        {ROUND_STATUSES.map((s, i) => (
          <span
            key={s}
            className={cn('block h-0.5 flex-1', i <= at ? 'bg-foreground' : 'bg-border')}
          />
        ))}
      </span>
      <span aria-hidden="true" className="mt-1.5 block text-right text-xs">
        {ROUND_STATUS_LABEL[status]}
      </span>
    </span>
  );
}

function ChainOfTerm({ term }: { term: Term }) {
  const rounds = useRounds(term.id);
  return (
    <Loaded query={rounds} rows={5}>
      {(list) => (
        <div className="space-y-4">
          {list.length === 0 ? (
            <Note>
              Kỳ {term.code} chưa có mốc nào. Clone chuỗi mốc của kỳ trước, hoặc thêm từng mốc.
            </Note>
          ) : (
            <ol
              className="record-scroll divide-border border-border divide-y border-y"
              aria-label="Các mốc của kỳ"
              tabIndex={0}
            >
              {list.map((r) => (
                <li
                  key={r.id}
                  className="grid grid-cols-[2rem_minmax(0,1fr)_auto] items-center gap-x-3 py-2.5 text-sm"
                >
                  <span className="figures text-muted-foreground font-semibold">{r.sequence}</span>
                  <span className="min-w-0">
                    <Link
                      to={ROUTES.pmMilestone(r.id)}
                      className="font-medium underline-offset-2 hover:underline"
                    >
                      {r.name}
                    </Link>
                    <span className="text-muted-foreground block truncate text-xs">
                      {MILESTONE_TYPE_LABEL[r.milestoneType]}
                      {r.framework && (
                        <span className="figures">
                          {' '}
                          · {r.framework.code} v{r.framework.version}
                        </span>
                      )}
                    </span>
                  </span>
                  <RoundLadder status={r.status} />
                </li>
              ))}
            </ol>
          )}
          <PanelLink to={withTerm(ROUTES.pmMilestones, term)}>Mở Chuỗi mốc</PanelLink>
        </div>
      )}
    </Loaded>
  );
}

/** FR-ACD-04, 08 · Chuỗi mốc của kỳ và mốc nào đang ở bước nào của vòng đời. */
export function MilestoneChainPanel() {
  return <ForWorkingTerm>{(t) => <ChainOfTerm term={t} />}</ForWorkingTerm>;
}
