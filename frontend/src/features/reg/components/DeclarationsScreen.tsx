import { type FormEvent } from 'react';

import { Missing } from '@/components/common/DataList';
import { Field, Textarea } from '@/components/common/Field';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { useTeam, useUpdateTeamDescription } from '@/features/acd/api/acd-api';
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
      {update.error && <ProblemNotice error={update.error} messages={REG_MESSAGES} />}
      <Button
        type="submit"
        variant="outline"
        disabled={update.isPending || !team.data}
        className="h-9 px-3"
      >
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
  return (
    <div className="space-y-12">
      <Section id="description" title="Đề tài">
        <TeamDescription teamId={teamId} canWrite={access.isLeader} />
      </Section>
      <Section
        id="use-cases"
        title="Sổ use case"
        aside="ba nguồn độc lập — nhóm khai · hội đồng demo · đọc code"
      >
        <UseCaseLedger
          teamId={teamId}
          canWrite={access.isLeader}
          canConfirm={access.isSupervisor}
        />
      </Section>
      <Section id="workflows" title="Demo workflow">
        <WorkflowList
          teamId={teamId}
          isLeader={access.isLeader}
          isSupervisor={access.isSupervisor}
        />
      </Section>
    </div>
  );
}
