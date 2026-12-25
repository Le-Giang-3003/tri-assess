import { AlertTriangle, Eye, Lock } from 'lucide-react';
import { useSearchParams } from 'react-router';

import { Note } from '@/components/common/DataList';
import { Field, Select } from '@/components/common/Field';
import { Loaded, Skeleton } from '@/components/common/Page';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { useRounds, useTeam } from '@/features/acd/api/acd-api';
import { AiPanel } from '@/features/ai/components/AiPanel';
import { formatDateTime } from '@/lib/format';
import { useSession } from '@/stores/session';

import { useSubmission } from '../api/evd-api';
import { EVD_MESSAGES } from '../labels';
import { SubmissionArtifactsSection, SubmissionStatusList } from './SubmissionDetails';

/**
 * SCR-53 (👁) của GVHD và PM — FR-EVD-02, FR-EVD-03. Chỉ đọc: mọi đường ghi là của Leader (BR-05).
 * GVHD thấy cả bản nháp để hướng dẫn; hội đồng chỉ thấy sau niêm phong (BR-24) và xem ở màn khác.
 */
export function TeamEvidenceScreen({ teamId }: { teamId: number }) {
  const [params, setParams] = useSearchParams();
  const team = useTeam(teamId);
  const rounds = useRounds(team.data?.termId);
  const roundList = [...(rounds.data ?? [])].sort((a, b) => a.sequence - b.sequence);
  // Mặc định: mốc đang nhận minh chứng, không có thì mốc chưa đóng đầu tiên.
  const fallback =
    roundList.find((r) => r.status === 'Submission') ??
    roundList.find((r) => r.status !== 'Closed') ??
    roundList[0];
  const roundId = Number(params.get('round')) || fallback?.id;
  const submission = useSubmission(roundId, teamId);
  // AI chỉ cho GVHD (+supervisor): PM xem màn này nhưng không có quyền gọi AI.
  const isLecturer = useSession((s) => s.session?.user.roles.includes('Lecturer') ?? false);

  const failed = team.error ?? rounds.error;
  if (failed) {
    return (
      <ProblemNotice
        error={failed}
        action={
          <RetryButton
            what="chuỗi mốc"
            onRetry={() => void (team.error ? team.refetch() : rounds.refetch())}
          />
        }
      />
    );
  }
  if (!rounds.data) return <Skeleton rows={6} />;
  if (!roundId) {
    return (
      <Note>Kỳ của nhóm chưa có mốc nào — Program Manager tạo chuỗi mốc ở màn Chuỗi mốc.</Note>
    );
  }

  return (
    <div className="@container space-y-8">
      <Field label="Mốc" className="max-w-sm">
        {(a) => (
          <Select
            {...a}
            value={roundId}
            onChange={(e) => setParams({ round: e.target.value }, { replace: true })}
          >
            {roundList.map((r) => (
              <option key={r.id} value={r.id}>
                {r.name}
              </option>
            ))}
          </Select>
        )}
      </Field>

      <Loaded query={submission} rows={8} messages={EVD_MESSAGES} waiting={['NOT_FOUND']}>
        {(data) => (
          <div className="grid grid-cols-1 items-start gap-6 @min-[52rem]:grid-cols-12">
            {/* Màn đủ cao để chứa trọn khối này thì nó đứng yên khi cuộn, để kết quả AI dài không bỏ trống cột trái. */}
            <div className="top-4 min-w-0 @min-[52rem]:col-span-5 [@media(min-height:56rem)]:sticky">
              <Section id="overview" title="Tình trạng bộ minh chứng">
                <SubmissionStatusList data={data} columns={2} />
                <div className="mt-4 space-y-3">
                  {data.status === 'Sealed' ? (
                    <Note dismissible icon={Lock}>
                      Đã niêm phong lúc{' '}
                      <span className="figures">
                        {data.sealedAt ? formatDateTime(data.sealedAt) : ''}
                      </span>
                      {data.isAutoFinalized && ' — nhóm không tự chốt, hệ thống chốt tại hạn nộp'}.
                      Hội đồng chấm trên đúng bộ này.
                    </Note>
                  ) : (
                    <Note dismissible icon={Eye}>
                      Chưa niêm phong — chỉ nhóm và GVHD thấy. Hội đồng chỉ xem được sau khi bộ được
                      niêm phong tại hạn nộp.
                    </Note>
                  )}
                  {data.missingRequiredTags.length > 0 && (
                    <Note dismissible icon={AlertTriangle}>
                      Còn thiếu tag bắt buộc:{' '}
                      <span className="font-medium">{data.missingRequiredTags.join(', ')}</span>.
                      {data.status !== 'Sealed' &&
                        ' Nếu không bổ sung trước hạn, bộ sẽ bị niêm phong với cờ "Thiếu tài liệu bắt buộc".'}
                    </Note>
                  )}
                </div>
              </Section>
            </div>
            <div className="min-w-0 space-y-6 @min-[52rem]:col-span-7">
              <SubmissionArtifactsSection data={data} />
              {isLecturer && data.status === 'Sealed' && (
                <Section id="ai" title="AI tư vấn">
                  <AiPanel submissionId={data.id} resultsVisible />
                </Section>
              )}
            </div>
          </div>
        )}
      </Loaded>
    </div>
  );
}
