import { CircleCheck, Lock, Pencil, Plus, TriangleAlert } from 'lucide-react';
import { type FormEvent, useState } from 'react';

import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Checkbox, Field, Select, Textarea } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { SelectAllCheckbox } from '@/components/common/SelectAllCheckbox';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { useTeam } from '@/features/acd/api/acd-api';
import { formatDateTime } from '@/lib/format';
import { ApiError } from '@/lib/problem-details';
import { formText } from '@/lib/utils';

import {
  useCreateWorkflow,
  useDeleteWorkflow,
  useDemoWorkflows,
  useFreezeWorkflows,
  usePatchWorkflow,
  useUseCases,
  type WorkflowBody,
} from '../api/reg-api';
import { DEMO_RESULT_LABEL, REG_MESSAGES } from '../labels';
import type { DemoWorkflow } from '../types';

/** Thêm / sửa một workflow. Sau khi chốt chỉ GVHD hoặc phản biện của nhóm sửa, và bắt buộc ghi chú thay đổi. */
function WorkflowForm({
  teamId,
  workflow,
  frozen,
  onDone,
}: {
  teamId: number;
  workflow?: DemoWorkflow;
  frozen: boolean;
  onDone: () => void;
}) {
  const create = useCreateWorkflow(teamId);
  const patch = usePatchWorkflow();
  const useCases = useUseCases(teamId, false);
  const team = useTeam(teamId);
  const [picked, setPicked] = useState<Set<number>>(new Set(workflow?.useCases.map((u) => u.id)));
  const mutation = workflow ? patch : create;

  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    const text = (k: string) => formText(f, k);
    const presenter = Number(f.get('presenterStudentId')) || undefined;
    const body: WorkflowBody = {
      title: text('title'),
      actors: text('actors'),
      preconditions: text('preconditions') || undefined,
      expectedResult: text('expectedResult'),
      hasExceptionBranch: f.get('hasExceptionBranch') === 'on',
      durationMinutes: Number(f.get('durationMinutes')),
      presenterStudentId: presenter,
      clearPresenter:
        workflow && !presenter && workflow.presenterStudentId !== null ? true : undefined,
      sortOrder: Number(f.get('sortOrder')) || undefined,
      useCaseIds: [...picked],
      changeNote: frozen ? text('changeNote') : undefined,
    };
    const run = workflow
      ? patch.mutateAsync({ id: workflow.id, ...body })
      : create.mutateAsync({ ...body, code: text('code') });
    void run.then(onDone, () => undefined);
  };

  return (
    <form onSubmit={submit} className="border-border flex flex-col gap-4 rounded-md border p-4">
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-4">
        {workflow ? (
          <p className="text-sm">
            <span className="text-muted-foreground block text-xs">Mã</span>
            <span className="figures font-medium">{workflow.code}</span>
          </p>
        ) : (
          <Field label="Mã" hint="Ví dụ WF01">
            {(a) => (
              <Input {...a} name="code" required maxLength={10} className="figures h-9 uppercase" />
            )}
          </Field>
        )}
        <Field label="Tên workflow" className="lg:col-span-3">
          {(a) => (
            <Input
              {...a}
              name="title"
              required
              maxLength={200}
              defaultValue={workflow?.title}
              className="h-9"
            />
          )}
        </Field>
        <Field label="Actor" hint="Cách nhau bằng dấu phẩy" className="lg:col-span-2">
          {(a) => (
            <Input
              {...a}
              name="actors"
              required
              maxLength={300}
              defaultValue={workflow?.actors}
              className="h-9"
            />
          )}
        </Field>
        <Field label="Thời lượng (phút)">
          {(a) => (
            <Input
              {...a}
              name="durationMinutes"
              type="number"
              min={1}
              max={60}
              required
              defaultValue={workflow?.durationMinutes ?? 5}
              className="figures h-9"
            />
          )}
        </Field>
        <Field label="Thứ tự demo" hint="Trống = cuối danh sách">
          {(a) => (
            <Input
              {...a}
              name="sortOrder"
              type="number"
              min={1}
              defaultValue={workflow?.sortOrder}
              className="figures h-9"
            />
          )}
        </Field>
        <Field
          label="Điều kiện trước"
          hint="Tài khoản và dữ liệu mẫu đã chuẩn bị"
          className="sm:col-span-2"
        >
          {(a) => (
            <Textarea
              {...a}
              name="preconditions"
              maxLength={1000}
              rows={2}
              defaultValue={workflow?.preconditions ?? ''}
            />
          )}
        </Field>
        <Field label="Kết quả quan sát được" className="sm:col-span-2">
          {(a) => (
            <Textarea
              {...a}
              name="expectedResult"
              required
              maxLength={1000}
              rows={2}
              defaultValue={workflow?.expectedResult}
            />
          )}
        </Field>
        <Field label="Người demo">
          {(a) => (
            <Select
              {...a}
              name="presenterStudentId"
              defaultValue={workflow?.presenterStudentId ?? ''}
            >
              <option value="">Chưa chọn</option>
              {team.data?.members.map((m) => (
                <option key={m.studentId} value={m.studentId}>
                  {m.fullName}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Checkbox
          name="hasExceptionBranch"
          defaultChecked={workflow?.hasExceptionBranch}
          label="Có nhánh ngoại lệ"
          className="self-end pb-2 lg:col-span-3"
        />
      </div>
      <fieldset className="space-y-2">
        <legend className="text-sm font-medium">Use case được bao phủ (ít nhất một)</legend>
        <SelectAllCheckbox
          total={useCases.data?.length ?? 0}
          selected={useCases.data?.filter((uc) => picked.has(uc.id)).length ?? 0}
          onSelectAll={() => setPicked(new Set(useCases.data?.map((uc) => uc.id)))}
          onClear={() => setPicked(new Set())}
        />
        <div className="grid grid-cols-1 gap-1.5 sm:grid-cols-2">
          {useCases.data?.map((uc) => (
            <Checkbox
              key={uc.id}
              checked={picked.has(uc.id)}
              onChange={(e) => {
                const next = new Set(picked);
                if (e.target.checked) next.add(uc.id);
                else next.delete(uc.id);
                setPicked(next);
              }}
              label={
                <>
                  <span className="figures font-medium">{uc.code}</span> {uc.name}
                </>
              }
            />
          ))}
        </div>
        {useCases.data?.length === 0 && (
          <p className="text-muted-foreground text-sm">
            Chưa có use case nào để gắn — khai use case trước.
          </p>
        )}
      </fieldset>
      {frozen && (
        <Field label="Ghi chú thay đổi (bắt buộc sau khi chốt)">
          {(a) => <Textarea {...a} name="changeNote" required maxLength={1000} rows={2} />}
        </Field>
      )}
      {mutation.error && <ProblemNotice flash error={mutation.error} messages={REG_MESSAGES} />}
      <div className="flex gap-2">
        <Button variant={workflow ? 'default' : 'create'} type="submit" disabled={mutation.isPending || picked.size === 0}>
          {workflow ? 'Lưu workflow' : 'Thêm workflow'}
        </Button>
        <Button type="button" variant="outline" onClick={onDone}>
          Huỷ
        </Button>
      </div>
    </form>
  );
}

/**
 * Demo workflow — FR-REG-08 (leader đăng ký), FR-REG-09 (GVHD chốt). Trước khi chốt là nháp của nhóm;
 * sau khi chốt là hợp đồng demo: nhóm chỉ đọc, GVHD hoặc phản biện sửa kèm ghi chú, không ai xoá được.
 */
export function WorkflowList({
  teamId,
  isLeader,
  isSupervisor,
  isReviewer,
}: {
  teamId: number;
  isLeader: boolean;
  isSupervisor: boolean;
  isReviewer: boolean;
}) {
  const set = useDemoWorkflows(teamId);
  const freeze = useFreezeWorkflows(teamId);
  const remove = useDeleteWorkflow();
  const [editing, setEditing] = useState<number | 'new' | null>(null);

  return (
    <Loaded query={set} rows={6}>
      {(s) => {
        const frozen = s.frozenAt !== null;
        const canEdit = frozen ? isSupervisor || isReviewer : isLeader;
        const blockers =
          freeze.error instanceof ApiError ? freeze.error.problem.blockers : undefined;
        const freezeErrors = Array.isArray(blockers) ? blockers.map(String) : [];
        return (
          <div className="space-y-5">
            {frozen ? (
              <Note dismissible icon={Lock}>
                Đã chốt lúc <span className="figures">{formatDateTime(s.frozenAt!)}</span> — đây là
                tập hạng mục hội đồng sẽ đối chiếu.
                {isLeader && ' Nhóm chỉ đọc; cần sửa thì nhờ GVHD hoặc phản biện.'}
              </Note>
            ) : (
              <div className="space-y-2">
                <p className="text-sm font-medium">
                  Điều kiện chốt{' '}
                  <span className="text-muted-foreground font-normal">
                    · {s.minWorkflows}–{s.maxWorkflows} workflow, ít nhất một có nhánh ngoại lệ, mỗi
                    workflow phủ ít nhất một use case
                  </span>
                </p>
                {s.freezeBlockers.length === 0 ? (
                  <p className="flex gap-2 text-sm">
                    <CircleCheck className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
                    Đủ điều kiện — GVHD chốt được ngay.
                  </p>
                ) : (
                  <ul className="space-y-1 text-sm">
                    {s.freezeBlockers.map((b) => (
                      <li key={b} className="flex gap-2">
                        <span aria-hidden="true" className="text-muted-foreground">
                          —
                        </span>
                        {b}
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            )}
            {s.uncoveredActors.length > 0 && (
              <p className="text-muted-foreground flex gap-2 text-sm">
                <TriangleAlert className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
                Actor chưa có workflow nào: {s.uncoveredActors.join(', ')}. Chỉ là cảnh báo, không
                chặn việc chốt.
              </p>
            )}

            <div className="flex flex-wrap gap-2">
              {isLeader && !frozen && editing === null && s.workflows.length < s.maxWorkflows && (
                <Button type="button" variant="create" onClick={() => setEditing('new')}>
                  <Plus aria-hidden="true" />
                  Thêm workflow
                </Button>
              )}
              {isSupervisor && !frozen && (
                <InlineConfirm
                  variant="default"
                  label="Chốt danh sách"
                  confirmLabel="Chốt danh sách workflow"
                  disabled={s.freezeBlockers.length > 0}
                  consequence="Sau khi chốt, nhóm không thêm, sửa hay xoá workflow được nữa. GVHD và phản biện của nhóm vẫn sửa được (kèm ghi chú) nhưng không ai xoá được."
                  pending={freeze.isPending}
                  onConfirm={() => freeze.mutateAsync()}
                />
              )}
            </div>
            {freeze.error && <ProblemNotice flash error={freeze.error} messages={REG_MESSAGES} />}
            {freezeErrors.length > 0 && (
              <ul className="list-disc pl-5 text-sm">
                {freezeErrors.map((b) => (
                  <li key={b}>{b}</li>
                ))}
              </ul>
            )}
            {remove.error && <ProblemNotice flash error={remove.error} messages={REG_MESSAGES} />}
            {editing === 'new' && (
              <WorkflowForm teamId={teamId} frozen={false} onDone={() => setEditing(null)} />
            )}

            {s.workflows.length === 0 ? (
              <p className="text-muted-foreground border-border border-t py-6 text-sm">
                Chưa có workflow nào.
              </p>
            ) : (
              <ol
                className="record-scroll divide-border border-border divide-y border-y"
                aria-label="Danh sách workflow"
                tabIndex={0}
              >
                {s.workflows.map((w) =>
                  editing === w.id ? (
                    <li key={w.id} className="py-3">
                      <WorkflowForm
                        teamId={teamId}
                        workflow={w}
                        frozen={frozen}
                        onDone={() => setEditing(null)}
                      />
                    </li>
                  ) : (
                    <li
                      key={w.id}
                      className="grid gap-x-6 gap-y-2 py-3 text-sm md:grid-cols-[4rem_minmax(0,1fr)_auto]"
                    >
                      <span className="figures font-semibold">{w.code}</span>
                      <div className="min-w-0 space-y-1">
                        <p className="font-medium">{w.title}</p>
                        <p className="text-muted-foreground text-xs">
                          {w.actors} · <span className="figures">{w.durationMinutes} phút</span>
                          {w.hasExceptionBranch && ' · có nhánh ngoại lệ'}
                        </p>
                        <p className="text-xs">
                          <span className="text-muted-foreground">Kết quả mong đợi:</span>{' '}
                          {w.expectedResult}
                        </p>
                        <p className="text-xs">
                          <span className="text-muted-foreground">Phủ:</span>{' '}
                          {w.useCases.length ? (
                            w.useCases.map((u) => u.code).join(', ')
                          ) : (
                            <Missing>chưa phủ use case nào</Missing>
                          )}
                        </p>
                        {w.demoNote && (
                          <p className="text-xs">
                            <span className="text-muted-foreground">Ghi chú hội đồng:</span>{' '}
                            {w.demoNote}
                          </p>
                        )}
                      </div>
                      <div className="flex flex-wrap items-start gap-2">
                        <StatusTag
                          tone={w.demoResult === 'Failed' ? 'alert' : w.demoResult === 'Passed' ? 'success' : 'neutral'}
                        >
                          Demo: {DEMO_RESULT_LABEL[w.demoResult]}
                        </StatusTag>
                        {canEdit && editing === null && (
                          <Button
                            type="button"
                            variant="outline"
                            onClick={() => setEditing(w.id)}
                            className="h-8 px-2.5"
                          >
                            <Pencil aria-hidden="true" />
                            Sửa
                          </Button>
                        )}
                        {isLeader && !frozen && (
                          <InlineConfirm
                            variant="destructive"
                            label="Xoá"
                            confirmLabel={`Xoá ${w.code}`}
                            consequence={`Xoá workflow ${w.code}. Chỉ xoá được trước khi chốt.`}
                            pending={remove.isPending}
                            onConfirm={() => remove.mutateAsync(w.id)}
                            className="h-8 px-2.5"
                          />
                        )}
                      </div>
                    </li>
                  ),
                )}
              </ol>
            )}
          </div>
        );
      }}
    </Loaded>
  );
}
