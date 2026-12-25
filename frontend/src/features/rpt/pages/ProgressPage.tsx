import { ChevronsRight } from 'lucide-react';
import { type CSSProperties, useState } from 'react';
import { Link } from 'react-router';

import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded, Page } from '@/components/common/Page';
import { Section } from '@/components/common/Section';
import { ROUTES } from '@/constants/routes';
import { OUTCOME_LABEL } from '@/features/tri/labels';
import { useRoundPicker } from '@/hooks/useRoundPicker';
import { formatCount, formatDateTime } from '@/lib/format';
import { statusTone } from '@/lib/status-tone';
import { cn } from '@/lib/utils';

import { useRoundProgress } from '../api/rpt-api';
import { ExportPanel } from '../components/ExportPanel';
import { RPT_MESSAGES } from '../labels';
import type { RoundProgress } from '../types';

type Tone = 'success' | 'info' | 'warning' | 'alert' | 'neutral';

const BAR: Record<Tone, string> = {
  success: 'bg-status-success',
  info: 'bg-primary',
  warning: 'bg-status-warning',
  alert: 'bg-status-error',
  neutral: 'bg-border',
};

interface Stage {
  title: string;
  value: number;
  max: number;
  unit: string;
  tone: Tone;
  state: string;
  stats: [string, number][];
}

/** Một giai đoạn đứng ở đâu: lỗi trước, rồi xong, rồi còn việc kẹt, rồi đang chạy. */
function toStage(
  title: string,
  value: number,
  max: number,
  unit: string,
  stats: [string, number][],
  { conflict = false, stuck = false } = {},
): Stage {
  const [tone, state]: [Tone, string] = conflict
    ? ['alert', 'Có xung đột']
    : max > 0 && value >= max
      ? ['success', 'Xong']
      : stuck
        ? ['warning', 'Còn việc']
        : value > 0
          ? ['info', 'Đang chạy']
          : ['neutral', 'Chưa bắt đầu'];
  return { title, value, max, unit, tone, state, stats };
}

function stagesOf(p: RoundProgress): Stage[] {
  const { slots: s, submissions: b, observations: o, conflicts: c, decisions: d } = p;
  const sessions = s.sessionsScheduled + s.sessionsInProgress + s.sessionsCompleted;
  return [
    toStage(
      'Xếp lịch',
      s.teamsScheduled,
      p.totalTeams,
      'nhóm đã xếp',
      [
        ['Nhóm chưa xếp lượt', s.teamsUnscheduled],
        ['Nhóm đã xếp', s.teamsScheduled],
        ['Slot hội đồng', s.councilSlots],
        ['Lượt đã lên lịch', s.sessionsScheduled],
        ['Đang diễn ra', s.sessionsInProgress],
        ['Đã xong', s.sessionsCompleted],
        ['Đã huỷ', s.sessionsCancelled],
      ],
      { stuck: s.teamsScheduled > 0 && s.teamsUnscheduled > 0 },
    ),
    toStage(
      'Minh chứng',
      b.finalized + b.sealed,
      p.totalTeams,
      'nhóm đã nộp',
      [
        ['Chưa có bộ nào', b.missing],
        ['Nháp', b.draft],
        ['Đã chốt', b.finalized],
        ['Đã niêm phong', b.sealed],
      ],
      { stuck: b.draft > 0 || (b.finalized + b.sealed > 0 && b.missing > 0) },
    ),
    toStage(
      'Đánh giá',
      s.sessionsCompleted,
      sessions,
      'lượt đã xong',
      [
        ['Quan sát Internal', o.internal],
        ['Quan sát External', o.external],
        ['Quan sát Industry', o.industry],
        ['Nhận định xung đột', c.conflict],
        ['Chờ nguồn', c.pending],
        ['Một nguồn', c.singleSource],
        ['Đồng thuận', c.consistent],
        ['Đã chốt', c.resolved],
        ['Thiếu bằng chứng', c.insufficientEvidence],
      ],
      { conflict: c.conflict > 0 },
    ),
    toStage(
      'Công bố',
      d.published,
      p.totalTeams,
      'quyết định đã công bố',
      [
        ['Chưa soạn', d.missing],
        ['Nháp', d.draft],
        ['Chờ ký', d.pendingApproval],
        ['Đã duyệt', d.approved],
        ['Đã công bố', d.published],
        ['Công bố trễ', d.publishedLate],
        ['Mục bắt buộc còn mở', d.openMandatoryActionItems],
      ],
      { stuck: d.pendingApproval > 0 || d.approved > 0 },
    ),
  ];
}

function Attention({ p }: { p: RoundProgress }) {
  const items = [
    {
      count: p.slots.teamsUnscheduled,
      text: 'nhóm chưa xếp lượt',
      to: ROUTES.pmScheduleBoard(p.roundId),
    },
    { count: p.submissions.missing, text: 'nhóm chưa có bộ minh chứng' },
    { count: p.conflicts.conflict, text: 'nhận định đang xung đột' },
    { count: p.decisions.pendingApproval, text: 'quyết định chờ ký' },
    { count: p.decisions.openMandatoryActionItems, text: 'mục bắt buộc còn mở' },
  ].filter((i) => i.count > 0);

  return (
    <section aria-labelledby="progress-attention" className="space-y-2">
      <h2 id="progress-attention" className="text-lg font-semibold">
        Cần xử lý
      </h2>
      {items.length === 0 ? (
        <p className="text-muted-foreground text-sm">Không có việc tồn đọng.</p>
      ) : (
        <ul className="space-y-1.5 text-sm">
          {items.map((i) => (
            <li key={i.text} className="flex flex-wrap items-center gap-2">
              <StatusTag tone="warning">
                <span className="figures">{formatCount(i.count)}</span>
              </StatusTag>
              {i.text}
              {i.to && (
                <Link to={i.to} className="text-link font-medium underline underline-offset-2">
                  Mở bảng lịch
                </Link>
              )}
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}

function Outcomes({ outcomes }: { outcomes: RoundProgress['outcomes'] }) {
  const published = outcomes.filter((x) => x.teams > 0);
  if (published.length === 0) return null;
  return (
    <section aria-labelledby="progress-outcomes" className="space-y-2">
      <h2 id="progress-outcomes" className="text-lg font-semibold">
        Kết luận đã công bố
      </h2>
      <div aria-hidden="true" className="line-draw flex h-2 gap-0.5 overflow-hidden rounded-full">
        {published.map((x) => (
          <span
            key={x.outcome}
            className={BAR[statusTone(x.outcome)]}
            style={{ flexGrow: x.teams }}
          />
        ))}
      </div>
      <ul className="flex flex-wrap gap-2 text-sm">
        {published.map((x) => (
          <li key={x.outcome}>
            <StatusTag tone={statusTone(x.outcome)}>
              {OUTCOME_LABEL[x.outcome]}: {formatCount(x.teams)} nhóm
            </StatusTag>
          </li>
        ))}
      </ul>
    </section>
  );
}

function Body({ p }: { p: RoundProgress }) {
  const stages = stagesOf(p);
  const [picked, setPicked] = useState<number | null>(null);
  // Mặc định mở giai đoạn đầu tiên chưa xong — chỗ người xem cần nhìn.
  const firstOpen = stages.findIndex((x) => x.tone !== 'success');
  const at = picked ?? (firstOpen < 0 ? stages.length - 1 : firstOpen);
  const current = stages[at]!;
  const stats = current.stats.filter(([, value]) => value > 0);

  return (
    <div className="space-y-6">
      <p className="text-muted-foreground text-sm">
        {p.roundName} · {formatCount(p.totalTeams)} nhóm · cập nhật {formatDateTime(p.generatedAt)}
      </p>

      <ol className="stagger grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-4 xl:gap-8">
        {stages.map((x, i) => (
          <li key={x.title} className="relative">
            {i < stages.length - 1 && (
              <ChevronsRight
                aria-hidden="true"
                className={cn(
                  'absolute top-1/2 -right-6.5 hidden size-5 -translate-y-1/2 xl:block',
                  x.tone === 'success' ? 'flow-next text-status-success' : 'text-border',
                )}
              />
            )}
            <button
              type="button"
              aria-pressed={i === at}
              onClick={() => setPicked(i)}
              className={cn(
                'lift border-border hover:border-primary flex h-full w-full cursor-pointer flex-col gap-2 rounded-xl border p-4 text-left',
                i === at && 'border-primary ring-primary ring-1',
              )}
            >
              <span className="flex flex-wrap items-center justify-between gap-2">
                <span className="text-sm font-semibold">
                  {i + 1}. {x.title}
                </span>
                <StatusTag tone={x.tone}>{x.state}</StatusTag>
              </span>
              <span className="text-muted-foreground text-sm">
                <span className="figures text-foreground text-2xl font-semibold">
                  <span
                    aria-hidden="true"
                    className="count-up"
                    style={{ '--to': x.value } as CSSProperties}
                  />
                  <span className="sr-only">{formatCount(x.value)}</span>/{formatCount(x.max)}
                </span>{' '}
                {x.unit}
              </span>
              <span
                aria-hidden="true"
                className="bg-muted block h-1.5 overflow-hidden rounded-full"
              >
                <span
                  className={cn('line-draw block h-full', BAR[x.tone])}
                  style={{ width: `${x.max ? Math.min(100, (x.value / x.max) * 100) : 0}%` }}
                />
              </span>
            </button>
          </li>
        ))}
      </ol>

      <Attention p={p} />

      <Section id="stage" title={`Chi tiết: ${current.title}`}>
        {stats.length === 0 ? (
          <p className="text-muted-foreground text-sm">Chưa có số liệu ở giai đoạn này.</p>
        ) : (
          <dl className="grid grid-cols-2 gap-x-6 sm:grid-cols-3 lg:grid-cols-4">
            {stats.map(([label, value]) => (
              <div key={label} className="border-border border-b py-2">
                <dt className="text-muted-foreground text-sm">{label}</dt>
                <dd className="figures text-lg font-semibold">{formatCount(value)}</dd>
              </div>
            ))}
          </dl>
        )}
      </Section>

      <Outcomes outcomes={p.outcomes} />
    </div>
  );
}

/** SCR-27 — tiến độ của một mốc (FR-RPT-01) và xuất tổng hợp mốc (FR-RPT-02). */
export function ProgressPage() {
  const { roundId, picker } = useRoundPicker(['Reviewing', 'Scheduling']);
  const progress = useRoundProgress(roundId);
  return (
    <Page title="Tiến độ mốc" actions={picker}>
      {roundId ? (
        <div className="space-y-6">
          <details className="border-border rounded-lg border px-4 py-3">
            <summary className="cursor-pointer text-sm font-semibold">Xuất tổng hợp mốc</summary>
            <div className="mt-3 space-y-3">
              <p className="text-muted-foreground text-sm">
                Chỉ gồm quyết định đã công bố; nhóm chưa công bố không có dòng.
              </p>
              <ExportPanel key={roundId} type="RoundSummary" scope={{ roundId }} />
            </div>
          </details>
          <Loaded query={progress} messages={RPT_MESSAGES}>
            {(p) => <Body key={p.roundId} p={p} />}
          </Loaded>
        </div>
      ) : (
        <Note>Chưa có mốc nào.</Note>
      )}
    </Page>
  );
}
