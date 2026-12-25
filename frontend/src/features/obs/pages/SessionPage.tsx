import { ChevronsLeftRight, Clock, Lock } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Link, useParams, useSearchParams } from 'react-router';

import { Note, StatusTag } from '@/components/common/DataList';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Page } from '@/components/common/Page';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { useRound } from '@/features/acd/api/acd-api';
import { AiPanel } from '@/features/ai/components/AiPanel';
import { useSubmission } from '@/features/evd/api/evd-api';
import { useTeamAccess } from '@/features/reg/api/reg-api';
import { useMySchedule } from '@/features/sch/api/sch-api';
import { useTriangulationMatrix } from '@/features/tri/api/tri-api';
import { DecisionTab } from '@/features/tri/components/DecisionTab';
import { MatrixTab } from '@/features/tri/components/MatrixTab';
import { ScoresTab } from '@/features/tri/components/ScoresTab';
import { formatClock, formatShortDateTime } from '@/lib/format';
import { ApiError } from '@/lib/problem-details';

import {
  useAttendance,
  useDemoIssues,
  useExternalJudgments,
  useMinutes,
  useSessionAction,
} from '../api/obs-api';
import {
  AttendanceTab,
  DemoTab,
  JudgmentsTab,
  MetricsTab,
  MinutesTab,
} from '../components/SessionTabs';
import { OBS_MESSAGES, SESSION_STATUS_LABEL } from '../labels';
import type { ReviewSessionStatus } from '../types';

const TABS = [
  { key: 'attendance', label: 'Điểm danh' },
  { key: 'demo', label: 'Demo' },
  { key: 'judgments', label: 'Nhận định' },
  { key: 'metrics', label: 'Số đo' },
  { key: 'minutes', label: 'Biên bản' },
  { key: 'matrix', label: 'Ma trận' },
  { key: 'scores', label: 'Điểm' },
  { key: 'ai', label: 'AI tư vấn' },
  { key: 'decision', label: 'Quyết định' },
] as const;

function formatDuration(ms: number): string {
  const totalSec = Math.max(0, Math.floor(ms / 1000));
  const h = Math.floor(totalSec / 3600);
  const m = Math.floor((totalSec % 3600) / 60);
  const s = totalSec % 60;
  const pad = (n: number) => String(n).padStart(2, '0');
  return h > 0 ? `${h}:${pad(m)}:${pad(s)}` : `${pad(m)}:${pad(s)}`;
}

function SlotCountdown({
  startAt,
  endAt,
  status,
}: {
  startAt: string;
  endAt: string;
  status: ReviewSessionStatus | undefined;
}) {
  const [now, setNow] = useState(() => Date.now());
  const active = status === 'InProgress' || status === 'Scheduled';

  useEffect(() => {
    if (!active) return;
    const id = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(id);
  }, [active]);

  if (!active) return null;

  const targetMs = Date.parse(status === 'Scheduled' ? startAt : endAt);
  if (Number.isNaN(targetMs)) return null;
  const diff = targetMs - now;

  if (status === 'Scheduled') {
    return (
      <span className="figures text-muted-foreground inline-flex items-center gap-1 text-xs">
        <Clock className="size-3.5" aria-hidden="true" />
        {diff > 0 ? `Bắt đầu sau ${formatDuration(diff)}` : `Giờ lịch ${formatClock(startAt)}`}
      </span>
    );
  }

  const overdue = diff < 0;
  return (
    <span
      className={`figures inline-flex items-center gap-1 rounded border px-2 py-0.5 text-xs font-medium ${
        overdue
          ? 'border-status-warning/60 bg-status-warning-bg text-status-warning'
          : 'border-border bg-surface-subtle text-foreground'
      }`}
    >
      <Clock className="size-3.5" aria-hidden="true" />
      {overdue ? `Quá giờ ${formatDuration(-diff)}` : `Còn ${formatDuration(diff)}`}
    </span>
  );
}

/**
 * SCR-42 — không gian chấm hội đồng trên một trang (FR-OBS-04…07, 10, 11; NFR-16).
 * Sticky bar giữ trạng thái phiên, đồng hồ slot, thao tác vòng đời (mở · khoá · đóng) và 9 tab
 * luôn truy cập được khi cuộn.
 */
export function SessionPage() {
  const sessionId = Number(useParams().sessionId);
  const [params, setParams] = useSearchParams();
  const matrix = useTriangulationMatrix(sessionId);
  const outcomeMode = matrix.data?.outcomeMode;
  // Tab Điểm chỉ có ở mốc ScoreMatrix; chưa biết mode thì ẩn, tránh gọi endpoint trả 409.
  const visibleTabs = TABS.filter((t) => t.key !== 'scores' || outcomeMode === 'ScoreMatrix');
  const tab = visibleTabs.find((t) => t.key === params.get('tab'))?.key ?? 'attendance';

  const state = useExternalJudgments(sessionId);
  const tabsRef = useRef<HTMLElement>(null);
  const [tabsOverflow, setTabsOverflow] = useState(false);
  const hasSessionError = !!state.error;

  useEffect(() => {
    const nav = tabsRef.current;
    const active = nav?.querySelector('[aria-current="page"]');
    if (!nav || !active) return;

    const fitActiveTab = () => {
      setTabsOverflow(nav.scrollWidth > nav.clientWidth);
      const viewport = nav.getBoundingClientRect();
      const selection = active.getBoundingClientRect();
      if (selection.left < viewport.left) nav.scrollLeft += selection.left - viewport.left - 4;
      if (selection.right > viewport.right) nav.scrollLeft += selection.right - viewport.right + 4;
    };
    fitActiveTab();

    if (typeof ResizeObserver === 'undefined') return;
    const observer = new ResizeObserver(fitActiveTab);
    observer.observe(nav);
    // Số đếm từ API có thể làm các tab đứng trước dài ra trong khi khung cuộn vẫn giữ nguyên.
    for (const button of nav.children) observer.observe(button);
    return () => observer.disconnect();
  }, [tab, hasSessionError, visibleTabs.length]);

  const action = useSessionAction(sessionId);
  const submission = useSubmission(state.data?.roundId, state.data?.teamId);
  const attendance = useAttendance(sessionId);
  const issues = useDemoIssues(sessionId);
  const minutes = useMinutes(sessionId);
  const mySchedule = useMySchedule();
  const slot = mySchedule.data?.find((s) => s.reviewSessionId === sessionId);

  const status = state.data?.sessionStatus;
  const locked = !!state.data?.judgmentLockedAt;
  const isReadOnly = status !== 'InProgress';
  // FR-REG-09: phản biện của nhóm sửa được demo workflow đã chốt — lối vào nằm ở đây vì họ không có khu GVHD.
  // FR-OBS-10: mốc nào khai vai Chair thì CHỈ Chair mở, khoá và đóng buổi — người khác bấm sẽ ăn 403.
  const round = useRound(state.data?.roundId ?? 0);
  const myRole = minutes.data?.myCouncilRole;
  const canRunSession =
    !!round.data &&
    !!myRole &&
    (myRole === 'Chair' || !round.data.councilRoles.some((r) => r.councilRole === 'Chair'));
  // Vai của CHÍNH phiên này: một giảng viên là Chair ở phiên này vẫn có thể là Reviewer của nhóm đó ở
  // hội đồng khác, và `isReviewer` (theo nhóm) khi ấy sẽ đưa Chair vào khu của GVHD.
  const isReviewer = useTeamAccess(state.data?.teamId ?? 0).isReviewer && myRole === 'Reviewer';

  const attendanceBadge = attendance.data
    ? `${attendance.data.rows.filter((r) => r.isPresent !== null).length}/${attendance.data.rows.length}`
    : undefined;
  const judgmentBadge = state.data
    ? `${state.data.claims.filter((c) => c.status !== null).length}/${state.data.claims.length}`
    : undefined;
  const issueBadge =
    issues.data && issues.data.items.length > 0 ? `${issues.data.items.length}` : undefined;
  const minuteBadge =
    minutes.data && minutes.data.entries.length > 0 ? `${minutes.data.entries.length}` : undefined;
  const conflictBadge =
    matrix.data && matrix.data.conflictCount > 0
      ? `${matrix.data.conflictCount} xung đột`
      : undefined;

  const tabCount: Partial<Record<(typeof TABS)[number]['key'], string>> = {
    attendance: attendanceBadge,
    demo: issueBadge ? `${issueBadge} lỗi` : undefined,
    judgments: judgmentBadge,
    minutes: minuteBadge,
    matrix: conflictBadge,
  };

  const isAttendanceIncomplete =
    action.error instanceof ApiError && action.error.code === 'ATTENDANCE_INCOMPLETE';

  return (
    <Page
      className="obs-workspace"
      title={slot ? `Phiên hội đồng · ${slot.projectCode}` : 'Phiên hội đồng'}
      back={{ to: ROUTES.cncSessions, label: 'Buổi hội đồng của tôi' }}
      description={
        slot
          ? `${slot.roundName} · ${formatClock(slot.startAt)}–${formatClock(slot.endAt)}${slot.roomCode ? ` · Phòng ${slot.roomCode}` : ''}`
          : undefined
      }
      actions={
        <div className="flex flex-wrap items-center gap-3 text-sm">
          <Link to={ROUTES.cncDossier(sessionId)} className="underline">
            Hồ sơ minh chứng
          </Link>
          {isReviewer && state.data && (
            <Link to={ROUTES.supDeclarations(state.data.teamId)} className="underline">
              Demo workflow
            </Link>
          )}
          {slot?.meetingUrl && (
            <a href={slot.meetingUrl} target="_blank" rel="noreferrer" className="underline">
              Link họp
            </a>
          )}
        </div>
      }
    >
      <div className="space-y-6">
        {state.error ? (
          <ProblemNotice
            error={state.error}
            messages={OBS_MESSAGES}
            action={<RetryButton what="phiên hội đồng" onRetry={() => void state.refetch()} />}
          />
        ) : (
          <>
            <div className="border-border bg-canvas/95 sticky top-14 z-20 -mx-4 space-y-3 border-b px-4 pt-2 pb-3 backdrop-blur-sm sm:-mx-8 sm:px-8 lg:top-0 lg:-mx-10 lg:px-10">
              <div className="flex flex-wrap items-center justify-between gap-3">
                <div className="flex flex-wrap items-center gap-2">
                  {status && (
                    <StatusTag
                      tone={
                        status === 'Cancelled'
                          ? 'alert'
                          : status === 'Completed'
                            ? 'success'
                            : 'info'
                      }
                    >
                      {SESSION_STATUS_LABEL[status]}
                    </StatusTag>
                  )}
                  {locked ? (
                    <StatusTag tone="success">
                      <Lock className="size-3" aria-hidden="true" />
                      Đã khoá {formatShortDateTime(state.data!.judgmentLockedAt!)}
                    </StatusTag>
                  ) : (
                    status === 'InProgress' && (
                      <StatusTag tone="warning">Chưa khoá đánh giá (Industry đang che)</StatusTag>
                    )
                  )}
                  {slot && (
                    <SlotCountdown startAt={slot.startAt} endAt={slot.endAt} status={status} />
                  )}
                </div>

                <div className="flex flex-wrap items-center gap-2">
                  {canRunSession && status === 'Scheduled' && (
                    <Button disabled={action.isPending} onClick={() => action.mutate('open')}>
                      Mở phiên
                    </Button>
                  )}
                  {canRunSession && status === 'InProgress' && !locked && (
                    <InlineConfirm
                      label="Khoá đánh giá"
                      hold
                      confirmLabel="Giữ để khoá"
                      consequence="Khoá một chiều: chụp giá trị ban đầu, mở bằng chứng Industry, và mọi sửa nhận định sau đó phải kèm ghi chú."
                      pending={action.isPending}
                      onConfirm={() => action.mutateAsync('lock-judgments')}
                    />
                  )}
                  {canRunSession && status === 'InProgress' && locked && (
                    <InlineConfirm
                      label="Đóng phiên"
                      hold
                      confirmLabel="Giữ để đóng phiên"
                      consequence="Đóng phiên: biên bản thành chỉ đọc và không mở lại được. Cần điểm danh đủ mọi thành viên."
                      pending={action.isPending}
                      onConfirm={() => action.mutateAsync('close')}
                    />
                  )}
                </div>
              </div>

              {/* Chín tab không vừa bề ngang điện thoại: cho cuộn ngang thay vì để nhãn vỡ dòng giữa chữ.
                  overflow-y phải khai tường minh — đặt overflow-x khiến CSS tự nâng trục kia lên `auto`. */}
              <nav
                ref={tabsRef}
                className="pill-glide border-border bg-surface-subtle/80 before:border-border before:bg-surface flex gap-1 overflow-x-auto overflow-y-hidden rounded-xl border p-1 before:rounded-lg before:border before:shadow-xs"
                aria-label="Các phần của phiên"
                aria-describedby={tabsOverflow ? 'session-tabs-overflow' : undefined}
              >
                {visibleTabs.map((t) => {
                  const badge = tabCount[t.key];
                  const active = t.key === tab;
                  return (
                    <button
                      key={t.key}
                      type="button"
                      aria-current={active ? 'page' : undefined}
                      className={`inline-flex shrink-0 items-center gap-1.5 rounded-lg px-3 py-1.5 text-sm whitespace-nowrap transition-colors ${
                        active
                          ? 'border-border bg-surface text-foreground border font-semibold shadow-xs'
                          : 'text-muted-foreground hover:bg-surface/60 hover:text-foreground border border-transparent'
                      }`}
                      onClick={() => setParams({ tab: t.key })}
                    >
                      <span>{t.label}</span>
                      {badge && (
                        <span
                          className={`figures rounded px-1.5 py-0.5 text-xs ${
                            active
                              ? 'bg-surface-subtle text-foreground'
                              : 'bg-surface/80 text-muted-foreground'
                          }`}
                        >
                          {badge}
                        </span>
                      )}
                    </button>
                  );
                })}
              </nav>
              {tabsOverflow && (
                <p
                  id="session-tabs-overflow"
                  className="text-muted-foreground flex items-center gap-1.5 text-xs"
                >
                  <ChevronsLeftRight className="size-3.5" aria-hidden="true" />
                  Cuộn ngang để xem các mục khác
                </p>
              )}
            </div>

            {action.error && (
              <ProblemNotice
                flash
                error={action.error}
                messages={OBS_MESSAGES}
                action={
                  isAttendanceIncomplete ? (
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      onClick={() => setParams({ tab: 'attendance' })}
                    >
                      Mở tab Điểm danh
                    </Button>
                  ) : undefined
                }
              />
            )}
            {status === 'Cancelled' && <Note dismissible>Phiên đã huỷ.</Note>}

            <div className="border-border bg-surface rounded-xl border p-4 sm:p-6">
              {tab === 'attendance' && (
                <AttendanceTab sessionId={sessionId} readOnly={isReadOnly} />
              )}
              {tab === 'demo' && <DemoTab sessionId={sessionId} readOnly={isReadOnly} />}
              {tab === 'judgments' && <JudgmentsTab sessionId={sessionId} />}
              {tab === 'metrics' &&
                (submission.error ? (
                  <ProblemNotice
                    error={submission.error}
                    messages={OBS_MESSAGES}
                    action={
                      <RetryButton what="bộ minh chứng" onRetry={() => void submission.refetch()} />
                    }
                  />
                ) : (
                  <MetricsTab submissionId={submission.data?.id} />
                ))}
              {tab === 'minutes' && <MinutesTab sessionId={sessionId} />}
              {tab === 'matrix' && <MatrixTab sessionId={sessionId} />}
              {tab === 'scores' && <ScoresTab sessionId={sessionId} />}
              {tab === 'ai' &&
                (submission.error ? (
                  <ProblemNotice
                    error={submission.error}
                    messages={OBS_MESSAGES}
                    action={
                      <RetryButton what="bộ minh chứng" onRetry={() => void submission.refetch()} />
                    }
                  />
                ) : (
                  submission.data && (
                    <AiPanel submissionId={submission.data.id} resultsVisible={locked} />
                  )
                ))}
              {tab === 'decision' && outcomeMode && (
                <DecisionTab sessionId={sessionId} outcomeMode={outcomeMode} />
              )}
            </div>
          </>
        )}
      </div>
    </Page>
  );
}
