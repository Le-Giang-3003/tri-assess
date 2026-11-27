import { Link, useParams, useSearchParams } from 'react-router';

import { Note, StatusTag } from '@/components/common/DataList';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { AiPanel } from '@/features/ai/components/AiPanel';
import { useSubmission } from '@/features/evd/api/evd-api';
import { useTeamAccess } from '@/features/reg/api/reg-api';
import { useTriangulationMatrix } from '@/features/tri/api/tri-api';
import { DecisionTab } from '@/features/tri/components/DecisionTab';
import { MatrixTab } from '@/features/tri/components/MatrixTab';
import { ScoresTab } from '@/features/tri/components/ScoresTab';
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
  { key: 'matrix', label: 'Ma trận' },
  { key: 'scores', label: 'Điểm' },
  { key: 'ai', label: 'AI tư vấn' },
  { key: 'decision', label: 'Quyết định' },
] as const;

/**
 * SCR-42 — phiên hội đồng (FR-OBS-04…07, 10, 11). Điều khiển mở · khoá · đóng nằm ở đầu trang; vai Chair
 * do server kiểm (`FORBIDDEN_ASSIGNMENT` hiện nguyên văn). Ma trận, điểm và quyết định (FR-TRI-03…08, 13) nằm ở ba tab cuối, dựng từ `features/tri`.
 */
export function SessionPage() {
  const sessionId = Number(useParams().sessionId);
  const [params, setParams] = useSearchParams();
  const outcomeMode = useTriangulationMatrix(sessionId).data?.outcomeMode;
  // Tab Điểm chỉ có ở mốc ScoreMatrix; chưa biết mode thì ẩn, tránh gọi endpoint trả 409.
  const visibleTabs = TABS.filter((t) => t.key !== 'scores' || outcomeMode === 'ScoreMatrix');
  const tab = visibleTabs.find((t) => t.key === params.get('tab'))?.key ?? 'attendance';
  const state = useExternalJudgments(sessionId);
  const action = useSessionAction(sessionId);
  const submission = useSubmission(state.data?.roundId, state.data?.teamId);
  const status = state.data?.sessionStatus;
  const locked = !!state.data?.judgmentLockedAt;
  // FR-REG-09: phản biện của nhóm sửa được demo workflow đã chốt — lối vào nằm ở đây vì họ không có khu GVHD.
  const isReviewer = useTeamAccess(state.data?.teamId ?? 0).isReviewer;

  return (
    <Page
      title="Phiên hội đồng"
      back={{ to: ROUTES.cncSessions, label: 'Buổi hội đồng của tôi' }}
      description={
        status ? (
          // Cùng nhãn trạng thái với màn lịch hội đồng: trạng thái phiên quyết định hành động nào
          // mở, nên nó phải đọc được ngay chứ không chìm vào chữ phụ.
          <span className="flex flex-wrap items-center gap-x-2 gap-y-1">
            <StatusTag
              tone={status === 'Cancelled' ? 'alert' : status === 'Completed' ? 'neutral' : 'strong'}
            >
              {SESSION_STATUS_LABEL[status]}
            </StatusTag>
            {locked && <>Khoá đánh giá {formatShortDateTime(state.data!.judgmentLockedAt!)}</>}
          </span>
        ) : undefined
      }
      actions={
        <div className="flex flex-wrap gap-2">
          <Link to={ROUTES.cncDossier(sessionId)} className="self-center text-sm underline">
            Hồ sơ minh chứng
          </Link>
          {isReviewer && state.data && (
            <Link
              to={ROUTES.supDeclarations(state.data.teamId)}
              className="self-center text-sm underline"
            >
              Demo workflow
            </Link>
          )}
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
        {status === 'Cancelled' && <Note dismissible>Phiên đã huỷ.</Note>}
        {/* Chín tab không vừa bề ngang điện thoại: cho cuộn ngang thay vì để nhãn vỡ dòng giữa chữ.
            overflow-y phải khai tường minh — đặt overflow-x khiến CSS tự nâng trục kia lên `auto`, và
            `-mb-px` của nút cao hơn nav 1px nên sinh ra một thanh cuộn dọc. */}
        <nav
          className="border-border flex gap-4 overflow-x-auto overflow-y-hidden border-b"
          aria-label="Các phần của phiên"
        >
          {visibleTabs.map((t) => (
            <button
              key={t.key}
              type="button"
              aria-current={t.key === tab ? 'page' : undefined}
              className={`-mb-px shrink-0 border-b-2 py-2 text-sm whitespace-nowrap ${t.key === tab ? 'border-foreground font-medium' : 'text-muted-foreground border-transparent'}`}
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
        {tab === 'matrix' && <MatrixTab sessionId={sessionId} />}
        {tab === 'scores' && <ScoresTab sessionId={sessionId} />}
        {tab === 'ai' && submission.data && <AiPanel submissionId={submission.data.id} resultsVisible={locked} />}
        {tab === 'decision' && outcomeMode && <DecisionTab sessionId={sessionId} outcomeMode={outcomeMode} />}
      </div>
    </Page>
  );
}
