import { Pencil, Plus } from 'lucide-react';
import { type FormEvent, useState } from 'react';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { ClientPaged } from '@/components/common/ClientPaged';
import { Missing, StatusTag } from '@/components/common/DataList';
import { Checkbox, Field, Select, Textarea } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded } from '@/components/common/Page';
import { PillarLabel } from '@/components/common/PillarLabel';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { SelectAllCheckbox } from '@/components/common/SelectAllCheckbox';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { formatCount, formatShortDateTime } from '@/lib/format';
import { statusTone } from '@/lib/status-tone';
import { cn, formText } from '@/lib/utils';

import {
  type UseCaseBody,
  useConfirmUseCases,
  useCreateUseCase,
  usePatchUseCase,
  useTraceability,
  useUseCases,
} from '../api/reg-api';
import { AI_EVIDENCE_LABEL, DEMO_RESULT_LABEL, REG_MESSAGES, TEAM_STATUS_LABEL } from '../labels';
import type { UseCase, UseCaseTeamStatus } from '../types';

const STATUSES = Object.keys(TEAM_STATUS_LABEL) as UseCaseTeamStatus[];

/** Thêm / sửa một use case. `code` không sửa được sau khi tạo — nó đã in trong Report 3. */
function UseCaseForm({
  teamId,
  useCase,
  onDone,
}: {
  teamId: number;
  useCase?: UseCase;
  onDone: () => void;
}) {
  const create = useCreateUseCase(teamId);
  const patch = usePatchUseCase();
  const features = useTraceability(teamId);
  const [status, setStatus] = useState<UseCaseTeamStatus>(useCase?.teamStatus ?? 'NotStarted');
  const mutation = useCase ? patch : create;
  // Theo mã, không theo id: phiên bản phiếu mới chép tính năng thành dòng có id khác.
  const linkedId = features.data?.features.find(
    (ft) => ft.code === useCase?.featureCode,
  )?.featureId;

  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    const featureId = Number(f.get('featureId')) || undefined;
    const body: UseCaseBody = {
      name: formText(f, 'name'),
      featureId,
      // Danh sách tính năng chưa tải xong thì ô trống không có nghĩa là "gỡ".
      clearFeature:
        features.data && useCase && !featureId && useCase.featureId !== null ? true : undefined,
      registeredInReport3: f.get('registeredInReport3') === 'on',
      transactionCount: Number(f.get('transactionCount')) || 1,
      teamStatus: status,
      changeNote: formText(f, 'changeNote') || undefined,
    };
    const run = useCase
      ? patch.mutateAsync({ id: useCase.id, ...body })
      : create.mutateAsync({ ...body, code: formText(f, 'code') });
    void run.then(onDone, () => undefined);
  };

  return (
    <form onSubmit={submit} className="border-border space-y-3 rounded-md border p-4">
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-4">
        {useCase ? (
          <p className="text-sm lg:col-span-1">
            <span className="text-muted-foreground block text-xs">Mã</span>
            <span className="figures font-medium">{useCase.code}</span>
          </p>
        ) : (
          <Field label="Mã" hint="Ví dụ UC-12; không sửa được sau khi tạo">
            {(a) => (
              <Input {...a} name="code" required maxLength={20} className="figures h-9 uppercase" />
            )}
          </Field>
        )}
        <Field label="Tên use case" className="sm:col-span-1 lg:col-span-3">
          {(a) => (
            <Input
              {...a}
              name="name"
              required
              maxLength={300}
              defaultValue={useCase?.name}
              className="h-9"
            />
          )}
        </Field>
        <Field
          label="Tính năng của phiếu"
          hint="Use case chưa gắn tính năng là lỗ hổng truy vết"
          className="lg:col-span-2"
        >
          {(a) => (
            // key: defaultValue chỉ áp lúc mount, mà các option tới sau khi tải xong.
            <Select
              {...a}
              key={String(features.isSuccess)}
              name="featureId"
              defaultValue={linkedId ?? ''}
            >
              <option value="">Chưa gắn</option>
              {features.data?.features.map((ft) => (
                <option key={ft.featureId} value={ft.featureId}>
                  {ft.code} · {ft.title}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Số transaction">
          {(a) => (
            <Input
              {...a}
              name="transactionCount"
              type="number"
              min={1}
              defaultValue={useCase?.transactionCount ?? 1}
              className="figures h-9"
            />
          )}
        </Field>
        <Field label="Trạng thái nhóm khai">
          {(a) => (
            <Select
              {...a}
              value={status}
              onChange={(e) => setStatus(e.target.value as UseCaseTeamStatus)}
            >
              {STATUSES.map((s) => (
                <option key={s} value={s}>
                  {TEAM_STATUS_LABEL[s]}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Checkbox
          name="registeredInReport3"
          defaultChecked={useCase?.registeredInReport3 ?? true}
          label="Có trong Report 3"
          className="lg:col-span-4"
        />
        <Field
          label={status === 'Dropped' ? 'Lý do bỏ (bắt buộc)' : 'Ghi chú thay đổi'}
          hint="Use case không bao giờ bị xoá — bỏ là chuyển sang Đã bỏ kèm lý do"
          className="sm:col-span-2 lg:col-span-4"
        >
          {(a) => (
            <Textarea
              {...a}
              name="changeNote"
              required={status === 'Dropped'}
              maxLength={1000}
              defaultValue={useCase?.changeNote ?? ''}
              rows={2}
            />
          )}
        </Field>
      </div>
      {useCase && status !== useCase.teamStatus && useCase.supervisorConfirmedAt && (
        <p className="text-muted-foreground text-xs">
          Đổi trạng thái sẽ xoá xác nhận hiện có — GVHD phải xác nhận lại.
        </p>
      )}
      {mutation.error && <ProblemNotice flash error={mutation.error} messages={REG_MESSAGES} />}
      <div className="flex gap-2">
        <Button
          variant={useCase ? 'default' : 'create'}
          type="submit"
          disabled={mutation.isPending}
        >
          {useCase ? 'Lưu use case' : 'Thêm use case'}
        </Button>
        <Button type="button" variant="outline" onClick={onDone}>
          Huỷ
        </Button>
      </div>
    </form>
  );
}

/** Ba nguồn của một use case, mỗi nguồn một ô — đừng gộp (docs/api/reg.md). */
function Sources({ uc }: { uc: UseCase }) {
  return (
    <>
      <td>
        <StatusTag tone={statusTone(uc.teamStatus)}>{TEAM_STATUS_LABEL[uc.teamStatus]}</StatusTag>
        <span
          className="text-muted-foreground block text-xs"
          title={
            uc.supervisorConfirmedAt
              ? `GVHD xác nhận ${formatShortDateTime(uc.supervisorConfirmedAt)}`
              : undefined
          }
        >
          {uc.supervisorConfirmedAt ? '✓ GVHD xác nhận' : 'Chờ GVHD xác nhận'}
        </span>
      </td>
      <td className={cn('px-3 py-2.5', uc.isContradictedByDemo && 'text-destructive font-medium')}>
        <StatusTag tone={statusTone(uc.demoResult)}>{DEMO_RESULT_LABEL[uc.demoResult]}</StatusTag>
        {uc.demoTransactionsVerified && (
          <span className="text-muted-foreground block text-xs font-normal">✓ số transaction</span>
        )}
      </td>
      <td>{AI_EVIDENCE_LABEL[uc.aiCodeEvidence]}</td>
    </>
  );
}

/**
 * Sổ use case — FR-REG-06 (leader khai), FR-REG-07 (GVHD xác nhận). `isCompleted` là kết luận của
 * server (demo đạt), không phải lời nhóm khai; dòng mâu thuẫn với demo tô đỏ trước tiên.
 */
export function UseCaseLedger({
  teamId,
  canWrite,
  canConfirm,
}: {
  teamId: number;
  canWrite: boolean;
  canConfirm: boolean;
}) {
  const [includeDropped, setIncludeDropped] = useState(false);
  const useCases = useUseCases(teamId, includeDropped);
  const confirm = useConfirmUseCases(teamId);
  const [editing, setEditing] = useState<number | 'new' | null>(null);
  const [picked, setPicked] = useState<Set<number>>(new Set());
  // Use case đã bỏ không xác nhận được (checkbox của dòng bị khoá), nên "tất cả" chỉ tính phần còn lại.
  const selectable = (useCases.data ?? []).filter((uc) => uc.teamStatus !== 'Dropped');

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <Checkbox
          checked={includeDropped}
          onChange={(e) => setIncludeDropped(e.target.checked)}
          label="Hiện cả use case đã bỏ"
        />
        <div className="flex flex-wrap gap-2">
          {canWrite && editing === null && (
            <Button type="button" variant="create" onClick={() => setEditing('new')}>
              <Plus aria-hidden="true" />
              Thêm use case
            </Button>
          )}
          {canConfirm && (
            <>
              <Button
                type="button"
                variant="default"
                disabled={picked.size === 0 || confirm.isPending}
                onClick={() =>
                  void confirm.mutateAsync([...picked]).then(
                    () => setPicked(new Set()),
                    () => undefined,
                  )
                }
              >
                Xác nhận {picked.size > 0 ? `${picked.size} đã chọn` : 'đã chọn'}
              </Button>
              <InlineConfirm
                label="Xác nhận tất cả"
                confirmLabel="Xác nhận tất cả"
                consequence="Xác nhận trạng thái nhóm khai của mọi use case chưa bị bỏ. Use case đã bỏ được bỏ qua — với chúng, hãy đọc lý do bỏ."
                pending={confirm.isPending}
                onConfirm={() => confirm.mutateAsync([])}
              />
            </>
          )}
        </div>
      </div>
      {editing === 'new' && <UseCaseForm teamId={teamId} onDone={() => setEditing(null)} />}
      {confirm.error && <ProblemNotice flash error={confirm.error} messages={REG_MESSAGES} />}
      {confirm.data && (
        <ActionSuccess>Đã xác nhận {formatCount(confirm.data.length)} use case.</ActionSuccess>
      )}
      <Loaded query={useCases} rows={6}>
        {(list) =>
          list.length === 0 ? (
            <p className="text-muted-foreground border-border border-t py-6 text-sm">
              Chưa có use case nào.
              {canWrite && ' Thêm use case đầu tiên và gắn nó với một tính năng của phiếu.'}
            </p>
          ) : (
            <ClientPaged items={list}>
              {(rows) => (
                <div
                  className="usr-table-scroll record-scroll"
                  role="region"
                  aria-label="Bảng use case, cuộn ngang để xem đầy đủ"
                  tabIndex={0}
                >
                  <table className="ledger min-w-[720px]">
                    <caption className="sr-only">
                      Sổ use case của nhóm, ba nguồn mỗi use case
                    </caption>
                    <thead>
                      <tr className="border-border text-muted-foreground border-b text-left align-bottom text-xs">
                        {canConfirm && (
                          <th scope="col" className="w-8">
                            <SelectAllCheckbox
                              total={selectable.length}
                              selected={selectable.filter((uc) => picked.has(uc.id)).length}
                              onSelectAll={() => setPicked(new Set(selectable.map((uc) => uc.id)))}
                              onClear={() => setPicked(new Set())}
                            />
                          </th>
                        )}
                        <th scope="col" className="min-w-64">
                          Use case
                        </th>
                        <th scope="col" className="w-44">
                          <PillarLabel pillar="Internal" note="nhóm khai" />
                        </th>
                        <th scope="col" className="w-32">
                          <PillarLabel pillar="External" note="hội đồng demo" />
                        </th>
                        <th scope="col" className="w-36">
                          <PillarLabel pillar="Industry" note="đọc code" />
                        </th>
                        <th scope="col" className="w-36">
                          Kết luận
                        </th>
                        {canWrite && (
                          <th scope="col" className="w-12">
                            <span className="sr-only">Sửa</span>
                          </th>
                        )}
                      </tr>
                    </thead>
                    <tbody>
                      {rows.map((uc) =>
                        editing === uc.id ? (
                          <tr key={uc.id}>
                            <td colSpan={7}>
                              <UseCaseForm
                                teamId={teamId}
                                useCase={uc}
                                onDone={() => setEditing(null)}
                              />
                            </td>
                          </tr>
                        ) : (
                          <tr
                            key={uc.id}
                            className={cn(
                              'border-border border-b align-top',
                              uc.teamStatus === 'Dropped' && 'text-muted-foreground',
                            )}
                          >
                            {canConfirm && (
                              <td>
                                <input
                                  type="checkbox"
                                  aria-label={`Chọn ${uc.code}`}
                                  disabled={uc.teamStatus === 'Dropped'}
                                  checked={picked.has(uc.id)}
                                  onChange={(e) => {
                                    const next = new Set(picked);
                                    if (e.target.checked) next.add(uc.id);
                                    else next.delete(uc.id);
                                    setPicked(next);
                                  }}
                                  className="accent-foreground size-4"
                                />
                              </td>
                            )}
                            <td>
                              <span className="figures font-medium">{uc.code}</span> {uc.name}
                              <span className="text-muted-foreground figures block text-xs">
                                {uc.featureCode ?? (
                                  <span className="text-status-warning">Chưa gắn tính năng</span>
                                )}{' '}
                                · {formatCount(uc.transactionCount)} transaction ·{' '}
                                {formatCount(uc.workflowCount)} workflow
                              </span>
                              {uc.teamStatus === 'Dropped' && uc.changeNote && (
                                <span className="block text-xs">Lý do bỏ: {uc.changeNote}</span>
                              )}
                              {!uc.registeredInReport3 && (
                                <span className="text-muted-foreground block text-xs">
                                  không có trong Report 3
                                </span>
                              )}
                            </td>
                            <Sources uc={uc} />
                            <td>
                              {uc.isContradictedByDemo ? (
                                <StatusTag tone="alert">Demo mâu thuẫn</StatusTag>
                              ) : uc.isCompleted ? (
                                <StatusTag tone="success">Hoàn thành</StatusTag>
                              ) : uc.isClaimedButNotVerified ? (
                                <StatusTag tone="warning">Khai xong, chưa chứng minh</StatusTag>
                              ) : (
                                <Missing>Chưa hoàn thành</Missing>
                              )}
                            </td>
                            {canWrite && (
                              <td>
                                <Button
                                  type="button"
                                  variant="ghost"
                                  title={`Sửa ${uc.code}`}
                                  onClick={() => setEditing(uc.id)}
                                  className="h-8 px-2"
                                >
                                  <Pencil aria-hidden="true" />
                                  <span className="sr-only">Sửa {uc.code}</span>
                                </Button>
                              </td>
                            )}
                          </tr>
                        ),
                      )}
                    </tbody>
                  </table>
                </div>
              )}
            </ClientPaged>
          )
        }
      </Loaded>
    </div>
  );
}
