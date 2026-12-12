import { Clock, Tag } from 'lucide-react';
import { Link } from 'react-router';

import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Skeleton } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { ROUTES } from '@/constants/routes';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';
import { useMyTeam } from '@/hooks/useMyTeam';
import { useSlotTemplatesSummary } from '@/hooks/useSlotTemplates';
import { formatCount, formatDateTime } from '@/lib/format';

import { useArtifactTypes, useSubmission, useTeamRepository } from '../api/evd-api';
import { EVD_MESSAGES, SUBMISSION_STATUS_LABEL } from '../labels';

// ---- Admin: Tag tài liệu & khuôn slot (FR-EVD-06, FR-SCH-01) ----

export function AdminCatalogsPanel() {
  const artifactTypes = useArtifactTypes(true);
  const slotTemplates = useSlotTemplatesSummary();

  const failed = artifactTypes.error ?? slotTemplates.error;
  if (failed) {
    return (
      <ProblemNotice
        error={failed}
        action={
          <RetryButton
            what="danh mục tag và khuôn slot"
            onRetry={() => {
              void artifactTypes.refetch();
              void slotTemplates.refetch();
            }}
          />
        }
      />
    );
  }

  if (!artifactTypes.data || !slotTemplates.data) {
    return <Skeleton rows={4} />;
  }

  const tags = artifactTypes.data;
  const activeTags = tags.filter((t) => t.isActive);
  const slots = slotTemplates.data;
  const activeSlots = slots.filter((s) => s.isActive);

  return (
    <div className="space-y-6">
      <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
        <div className="space-y-2">
          <div className="flex items-center justify-between">
            <h4 className="flex items-center gap-2 text-sm font-medium">
              <Tag className="text-muted-foreground size-4" aria-hidden="true" />
              Tag tài liệu minh chứng
            </h4>
            <span className="figures text-muted-foreground text-xs">
              {formatCount(activeTags.length)}/{formatCount(tags.length)} đang dùng
            </span>
          </div>
          <div className="flex flex-wrap gap-1.5 pt-1">
            {tags.slice(0, 10).map((t) => (
              <StatusTag key={t.code} tone={t.isActive ? 'neutral' : 'alert'}>
                {t.code}
              </StatusTag>
            ))}
            {tags.length > 10 && (
              <span className="figures text-muted-foreground self-center text-xs">
                +{tags.length - 10} tag khác
              </span>
            )}
          </div>
        </div>

        <div className="space-y-2">
          <div className="flex items-center justify-between">
            <h4 className="flex items-center gap-2 text-sm font-medium">
              <Clock className="text-muted-foreground size-4" aria-hidden="true" />
              Khuôn giờ slot hội đồng
            </h4>
            <span className="figures text-muted-foreground text-xs">
              {formatCount(activeSlots.length)}/{formatCount(slots.length)} đang bật
            </span>
          </div>
          <dl className="divide-border divide-y text-xs">
            {slots.map((s) => (
              <div key={s.slotNumber} className="flex items-center justify-between py-1">
                <span className="figures font-medium">Slot {s.slotNumber}</span>
                <span className="figures text-muted-foreground">
                  {s.startTime} – {s.endTime}
                </span>
                <StatusTag tone={s.isActive ? 'success' : 'alert'}>
                  {s.isActive ? 'Bật' : 'Tắt'}
                </StatusTag>
              </div>
            ))}
          </dl>
        </div>
      </div>

      <div className="pt-2">
        <PanelLink to="/admin/catalogs">Quản lý tag tài liệu & khuôn slot</PanelLink>
      </div>
    </div>
  );
}

// ---- Sinh viên: Minh chứng (FR-EVD-01, FR-EVD-04, FR-EVD-07) ----

function StudentEvidenceContent({
  teamId,
  roundId,
  roundName,
}: {
  teamId: number;
  roundId: number;
  roundName: string;
}) {
  const submission = useSubmission(roundId, teamId);
  const repository = useTeamRepository(teamId);

  const failed = submission.error ?? repository.error;
  if (failed) {
    return (
      <ProblemNotice
        error={failed}
        // Bộ minh chứng chỉ có sau khi PM công bố lịch: NOT_FOUND của nó là "chưa mở", không phải lỗi.
        messages={submission.error ? EVD_MESSAGES : undefined}
        waiting={submission.error ? ['NOT_FOUND'] : undefined}
        action={
          <RetryButton
            what="minh chứng của nhóm"
            onRetry={() => {
              void submission.refetch();
              void repository.refetch();
            }}
          />
        }
      />
    );
  }

  if (submission.isLoading || repository.isLoading) {
    return <Skeleton rows={4} />;
  }

  const sub = submission.data;
  const repo = repository.data;

  if (!sub) {
    return (
      <div className="space-y-3">
        <Note>Nhóm chưa có bộ minh chứng cho mốc {roundName} (chờ lịch được công bố).</Note>
        <div className="flex items-center justify-between text-sm">
          <span>Repository GitHub:</span>
          {repo ? (
            <span className="figures font-medium">{repo.fullName}</span>
          ) : (
            <Missing>Chưa đăng ký</Missing>
          )}
        </div>
        <PanelLink to={ROUTES.teamRepository}>Đăng ký repository GitHub</PanelLink>
      </div>
    );
  }

  const missingCount = sub.missingRequiredTags.length;

  return (
    <div className="space-y-4">
      <div className="border-border flex flex-wrap items-center justify-between gap-2 border-b pb-2.5">
        <div className="flex items-center gap-2">
          <span className="text-sm font-medium">{roundName}</span>
          <StatusTag tone={sub.status === 'Draft' ? 'warning' : 'success'}>
            {SUBMISSION_STATUS_LABEL[sub.status]}
          </StatusTag>
          {sub.isIncomplete && <StatusTag tone="alert">Thiếu tài liệu bắt buộc</StatusTag>}
        </div>
        {sub.lockAt && (
          <span className="text-muted-foreground text-xs">
            Hạn: <span className="figures">{formatDateTime(sub.lockAt)}</span>
          </span>
        )}
      </div>

      <dl className="divide-border divide-y text-sm">
        <div className="flex items-center justify-between py-2">
          <dt className="text-muted-foreground">Tag bắt buộc</dt>
          <dd className="figures font-medium">
            {missingCount === 0 ? (
              <span className="text-foreground">
                Đã nộp đủ ({formatCount(sub.requiredTags.length)} tag)
              </span>
            ) : (
              <span
                className={sub.isIncomplete ? 'text-destructive' : 'text-[var(--status-warning)]'}
              >
                Còn thiếu {formatCount(missingCount)}/{formatCount(sub.requiredTags.length)} tag
              </span>
            )}
          </dd>
        </div>

        {missingCount > 0 && (
          <div className="flex flex-wrap items-center justify-between gap-2 py-2">
            <dt className="text-muted-foreground text-xs">Tag còn thiếu</dt>
            <dd className="flex flex-wrap gap-1">
              {sub.missingRequiredTags.map((tag) => (
                <StatusTag key={tag} tone="alert">
                  {tag}
                </StatusTag>
              ))}
            </dd>
          </div>
        )}

        <div className="flex items-center justify-between py-2">
          <dt className="text-muted-foreground">Số file đã tải lên</dt>
          <dd className="figures">{formatCount(sub.artifacts.length)}</dd>
        </div>

        <div className="flex items-center justify-between py-2">
          <dt className="text-muted-foreground">Repository GitHub</dt>
          <dd>
            {repo ? (
              <span className="figures font-medium">{repo.fullName}</span>
            ) : (
              <Missing>Chưa đăng ký</Missing>
            )}
          </dd>
        </div>
      </dl>

      <div className="flex flex-wrap items-center justify-between gap-3 pt-1">
        <PanelLink to={ROUTES.teamEvidence(roundId)}>Nộp & niêm phong minh chứng</PanelLink>
        <Link
          to={ROUTES.teamRepository}
          className="text-muted-foreground text-xs underline underline-offset-2 hover:no-underline"
        >
          Cấu hình repository
        </Link>
      </div>
    </div>
  );
}

export function StudentEvidencePanel() {
  const { me, team } = useMyTeam();
  // Tìm mốc đang ở Submission, nếu không có thì mốc Scheduling hoặc SlotRegistration
  const { matchedRound, roundList, isLoading, error, refetch } = useWorkingRound([
    'Submission',
    'Scheduling',
    'SlotRegistration',
  ]);

  if (me.isLoading || isLoading) return <Skeleton rows={4} />;
  if (me.error) return <ProblemNotice error={me.error} />;
  if (error) {
    return (
      <ProblemNotice error={error} action={<RetryButton what="mốc đánh giá" onRetry={refetch} />} />
    );
  }

  if (!team) {
    return (
      <Note>Bạn chưa thuộc nhóm nào. Program Manager sẽ xếp nhóm khi import danh sách kỳ.</Note>
    );
  }

  // Chọn mốc: mốc Submission đầu tiên, hoặc mốc đầu tiên chưa Closed
  const targetRound = matchedRound ?? roundList.find((r) => r.status !== 'Closed') ?? roundList[0];

  if (!targetRound) {
    return (
      <div className="space-y-4">
        <Note>Kỳ này chưa có mốc đánh giá nào mở cửa sổ nộp minh chứng.</Note>
        <PanelLink to={ROUTES.teamRepository}>Kiểm tra repository GitHub của nhóm</PanelLink>
      </div>
    );
  }

  return (
    <StudentEvidenceContent
      teamId={team.teamId}
      roundId={targetRound.id}
      roundName={targetRound.name}
    />
  );
}
