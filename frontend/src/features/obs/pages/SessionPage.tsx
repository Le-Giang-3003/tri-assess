import { Link, useParams, useSearchParams } from 'react-router';

import { Note } from '@/components/common/DataList';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { useSubmission } from '@/features/evd/api/evd-api';
import { formatShortDateTime } from '@/lib/format';

import { useExternalJudgments, useSessionAction } from '../api/obs-api';
import { AttendanceTab, DemoTab, JudgmentsTab, MetricsTab, MinutesTab } from '../components/SessionTabs';
import { OBS_MESSAGES, SESSION_STATUS_LABEL } from '../labels';

const TABS = [
  { key: 'attendance', label: 'Điểm danh' },
  { key: 'demo', label: 'Demo' },
  { key: 'judgments', label: 'Nhận định' },
  { key: 'metrics', label: 'Số đo' },
  { key: 'minutes', label: 'Biên bản' },
] as const;

/**
 * SCR-42 — phiên hội đồng (FR-OBS-04…07, 10, 11). Điều khiển mở · khoá · đóng nằm ở đầu trang; vai Chair
 * do server kiểm (`FORBIDDEN_ASSIGNMENT` hiện nguyên văn). Ma trận tam giác, điểm và quyết định cần TRI/AI nên chưa có tab.
 */
export function SessionPage() {
  const sessionId = Number(useParams().sessionId);
  const [params, setParams] = useSearchParams();
  const tab = TABS.find((t) => t.key === params.get('tab'))?.key ?? 'attendance';
  const state = useExternalJudgments(sessionId);
  const action = useSessionAction(sessionId);
  const submission = useSubmission(state.data?.roundId, state.data?.teamId);
  const status = state.data?.sessionStatus;
  const locked = !!state.data?.judgmentLockedAt;

  return (
    <Page
      title="Phiên hội đồng"
      back={{ to: ROUTES.cncSessions, label: 'Buổi hội đồng của tôi' }}
      description={
        status
          ? `${SESSION_STATUS_LABEL[status]}${locked ? ` · khoá đánh giá ${formatShortDateTime(state.data!.judgmentLockedAt!)}` : ''}`
          : undefined
      }
      actions={
        <div className="flex flex-wrap gap-2">
          <Link to={ROUTES.cncDossier(sessionId)} className="self-center text-sm underline">
            Hồ sơ minh chứng
          </Link>
          {status === 'Scheduled' && (
            <Button disabled={action.isPending} onClick={() => action.mutate('open')}>
              Mở phiên
            </Button>
          )}
          {status === 'InProgress' && !locked && (
            <InlineConfirm
              label="Khoá đánh giá"
              confirmLabel="Khoá"
              consequence="Khoá một chiều: bằng chứng Industry được mở, và mọi sửa nhận định sau đó phải kèm ghi chú."
              pending={action.isPending}
              onConfirm={() => action.mutateAsync('lock-judgments')}
            />
          )}
          {status === 'InProgress' && locked && (
            <InlineConfirm
              label="Đóng phiên"
              confirmLabel="Đóng"
              consequence="Đóng phiên: biên bản thành chỉ đọc. Cần điểm danh đủ mọi thành viên."
              pending={action.isPending}
              onConfirm={() => action.mutateAsync('close')}
            />
          )}
        </div>
      }
    >
      <div className="space-y-6">
        {action.error && <ProblemNotice error={action.error} messages={OBS_MESSAGES} />}
        {status === 'Cancelled' && <Note>Phiên đã huỷ.</Note>}
        <nav className="border-border flex gap-4 border-b" aria-label="Các phần của phiên">
          {TABS.map((t) => (
            <button
              key={t.key}
              type="button"
              aria-current={t.key === tab ? 'page' : undefined}
              className={`-mb-px border-b-2 py-2 text-sm ${t.key === tab ? 'border-foreground font-medium' : 'text-muted-foreground border-transparent'}`}
              onClick={() => setParams({ tab: t.key })}
            >
              {t.label}
            </button>
          ))}
        </nav>
        {tab === 'attendance' && <AttendanceTab sessionId={sessionId} />}
        {tab === 'demo' && <DemoTab sessionId={sessionId} />}
        {tab === 'judgments' && <JudgmentsTab sessionId={sessionId} />}
        {tab === 'metrics' && <MetricsTab submissionId={submission.data?.id} />}
        {tab === 'minutes' && <MinutesTab sessionId={sessionId} />}
      </div>
    </Page>
  );
}
