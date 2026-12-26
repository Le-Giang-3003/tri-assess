import { type FormEvent } from 'react';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Missing } from '@/components/common/DataList';
import { Field, Textarea } from '@/components/common/Field';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { SubTabs } from '@/components/common/SubTabs';
import { Button } from '@/components/ui/button';
import { useTeam, useUpdateTeamDescription } from '@/features/acd/api/acd-api';
import { ContributionsSection } from '@/features/obs/components/ContributionsSection';
import { RoundPicker } from '@/features/obs/components/RoundPicker';
import { useTeamRound } from '@/features/obs/hooks/useTeamRound';
import { formText } from '@/lib/utils';

import { useTeamAccess } from '../api/reg-api';
import { REG_MESSAGES } from '../labels';
import { UseCaseLedger } from './UseCaseLedger';
import { WorkflowList } from './WorkflowList';

/** FR-ACD-05 · Mô tả đề tài: leader sửa, người khác đọc. */
function TeamDescription({ teamId, canWrite }: { teamId: number; canWrite: boolean }) {
  const team = useTeam(teamId);
  const update = useUpdateTeamDescription(teamId);
  const description = team.data?.description;

  if (!canWrite)
    return (
      <p className="max-w-[72ch] text-sm whitespace-pre-line">
        {description || <Missing>Nhóm chưa viết mô tả đề tài.</Missing>}
      </p>
    );

  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    update.mutate(formText(new FormData(e.currentTarget), 'description'));
  };
  return (
    <form onSubmit={submit} className="max-w-[72ch] space-y-3">
      <Field label="Mô tả đề tài" hint="Để trống rồi lưu là gỡ mô tả">
        {(a) => (
          <Textarea
            {...a}
            key={description ?? ''}
            name="description"
            maxLength={4000}
            rows={4}
            defaultValue={description ?? ''}
          />
        )}
      </Field>
      {update.error && <ProblemNotice flash error={update.error} messages={REG_MESSAGES} />}
      {update.isSuccess && <ActionSuccess>Đã lưu mô tả đề tài.</ActionSuccess>}
      <Button type="submit" variant="default" disabled={update.isPending || !team.data}>
        Lưu mô tả
      </Button>
    </form>
  );
}

/**
 * SCR-51 (leader khai) và SCR-34 (GVHD xác nhận, chốt) dùng chung một màn: mô tả đề tài, sổ use case,
 * demo workflow. Quyền của người xem quyết định nút nào hiện.
 */
export function DeclarationsScreen({ teamId }: { teamId: number }) {
  const access = useTeamAccess(teamId);
  const round = useTeamRound(teamId);
  const team = useTeam(teamId);
  return (
    <SubTabs
      label="Phần khai báo"
      tabs={[
        {
          value: 'use-cases',
          label: 'Sổ use case',
          content: (
            <Section
              id="use-cases"
              title="Sổ use case"
              hint="ba nguồn độc lập — nhóm khai · hội đồng demo · đọc code"
            >
              <UseCaseLedger
                teamId={teamId}
                canWrite={access.isLeader}
                canConfirm={access.isSupervisor}
              />
            </Section>
          ),
        },
        {
          value: 'workflows',
          label: 'Demo workflow',
          content: (
            <Section id="workflows" title="Demo workflow">
              <WorkflowList
                teamId={teamId}
                isLeader={access.isLeader}
                isSupervisor={access.isSupervisor}
                isReviewer={access.isReviewer}
              />
            </Section>
          ),
        },
        ...(round.roundId
          ? [
              {
                value: 'contributions',
                label: 'Bảng đóng góp',
                content: (
                  <Section
                    id="contributions"
                    title="Bảng đóng góp"
                    hint="Leader khai, GVHD xác nhận"
                  >
                    <div className="space-y-6">
                      <RoundPicker round={round} />
                      <ContributionsSection
                        key={round.roundId}
                        teamId={teamId}
                        roundId={round.roundId}
                        canEdit={access.isLeader}
                        canConfirm={access.isSupervisor}
                      />
                    </div>
                  </Section>
                ),
              },
            ]
          : []),
        // Chỉ đọc mà chưa ai viết thì không dựng cả một tab để nói là trống.
        ...(access.isLeader || team.data?.description
          ? [
              {
                value: 'description',
                label: 'Đề tài',
                badge: team.data && !team.data.description ? 'chưa có mô tả' : '',
                content: (
                  <Section id="description" title="Đề tài">
                    <TeamDescription teamId={teamId} canWrite={access.isLeader} />
                  </Section>
                ),
              },
            ]
          : []),
      ]}
    />
  );
}
