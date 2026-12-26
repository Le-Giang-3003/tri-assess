import { AlertTriangle, Check, Pencil, X } from 'lucide-react';
import { Dialog } from 'radix-ui';
import { useState } from 'react';

import { StatusTag } from '@/components/common/DataList';
import { Field, Select } from '@/components/common/Field';
import { Hint } from '@/components/common/Hint';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { formatShortDateTime } from '@/lib/format';

import { COMPARATOR_LABEL, LEVEL_LABEL, OBS_MESSAGES, OBSERVATION_STATUS_LABEL } from '../labels';
import type { ClaimLevel, ClaimObservationSlot, ManualJudgmentInput } from '../types';

interface RowDraft {
  unavailable: boolean;
  level: ClaimLevel | '';
  yesNo: string;
  number: string;
  note: string;
  evidenceRefs: string;
}

const slotKey = (s: ClaimObservationSlot) => `${s.claimDefinitionId}-${s.studentId ?? 'team'}`;

const initDraft = (slot: ClaimObservationSlot): RowDraft => ({
  unavailable: slot.status === 'Unavailable',
  level: slot.level ?? '',
  yesNo: slot.yesNo === null ? '' : String(slot.yesNo),
  number: slot.number === null ? '' : String(slot.number),
  note: slot.note ?? '',
  evidenceRefs: slot.evidenceRefs ?? '',
});

function isValueChanged(slot: ClaimObservationSlot, draft: RowDraft): boolean {
  const initial = initDraft(slot);
  return (
    draft.unavailable !== initial.unavailable ||
    draft.level !== initial.level ||
    draft.yesNo !== initial.yesNo ||
    draft.number !== initial.number
  );
}

function toInput(slot: ClaimObservationSlot, draft: RowDraft): ManualJudgmentInput {
  return {
    claimDefinitionId: slot.claimDefinitionId,
    studentId: slot.studentId,
    unavailable: draft.unavailable,
    level: !draft.unavailable && slot.valueType === 'Level' ? draft.level || null : null,
    yesNo:
      !draft.unavailable && slot.valueType === 'YesNo' && draft.yesNo
        ? draft.yesNo === 'true'
        : null,
    number:
      !draft.unavailable && slot.valueType === 'Number' && draft.number !== ''
        ? Number(draft.number)
        : null,
    note: draft.note || null,
    evidenceRefs: draft.evidenceRefs || null,
  };
}

function formatSlotDisplay(slot: ClaimObservationSlot): { label: string; hasValue: boolean } {
  if (slot.status === 'Unavailable') {
    return { label: OBSERVATION_STATUS_LABEL.Unavailable, hasValue: false };
  }
  if (slot.valueType === 'Level' && slot.level) {
    return { label: LEVEL_LABEL[slot.level], hasValue: true };
  }
  if (slot.valueType === 'YesNo' && slot.yesNo !== null) {
    return { label: slot.yesNo ? 'Có' : 'Không', hasValue: true };
  }
  if (slot.valueType === 'Number' && slot.number !== null) {
    return { label: String(slot.number), hasValue: true };
  }
  return { label: 'Chưa ghi', hasValue: false };
}

function JudgmentEditDialog({
  open,
  slot,
  requireNote,
  saving,
  onClose,
  onSave,
}: {
  open: boolean;
  slot: ClaimObservationSlot;
  requireNote: boolean;
  saving: boolean;
  onClose: () => void;
  onSave: (input: ManualJudgmentInput) => void;
}) {
  const [local, setLocal] = useState<RowDraft>(() => initDraft(slot));
  const valueChanged = isValueChanged(slot, local);
  const needsNote = requireNote && valueChanged && !local.note.trim();

  const patch = (p: Partial<RowDraft>) => setLocal((prev) => ({ ...prev, ...p }));

  return (
    <Dialog.Root open={open} onOpenChange={(v) => !v && onClose()}>
      <Dialog.Portal>
        <Dialog.Overlay className="bg-foreground/40 data-[state=closed]:animate-out data-[state=closed]:fade-out-0 data-[state=open]:animate-in data-[state=open]:fade-in-0 fixed inset-0 z-40 duration-200" />
        <Dialog.Content
          aria-describedby={undefined}
          className="border-border bg-surface-raised fixed top-1/2 left-1/2 z-50 flex max-h-[90svh] w-[min(40rem,calc(100vw-2rem))] -translate-x-1/2 -translate-y-1/2 flex-col rounded-xl border shadow-xl dark:shadow-none"
        >
          <header className="border-border flex items-start justify-between gap-3 border-b px-5 py-4">
            <div className="min-w-0 space-y-1">
              <Dialog.Title className="text-base font-semibold">
                <span className="figures text-muted-foreground">{slot.claimCode}</span> ·{' '}
                {slot.title}
              </Dialog.Title>
              <div className="text-muted-foreground flex flex-wrap items-center gap-2 text-xs">
                {slot.studentName && <span>Sinh viên: {slot.studentName}</span>}
                {slot.threshold !== null && (
                  <span className="figures bg-surface-subtle rounded px-2 py-0.5 font-medium">
                    Ngưỡng{' '}
                    {slot.comparator && (COMPARATOR_LABEL[slot.comparator] ?? slot.comparator)}{' '}
                    {slot.threshold}
                  </span>
                )}
              </div>
            </div>
            <Dialog.Close
              aria-label="Đóng hộp thoại"
              className="text-muted-foreground hover:bg-accent hover:text-foreground inline-flex size-8 shrink-0 items-center justify-center rounded-md transition-colors"
            >
              <X className="size-4" aria-hidden="true" />
            </Dialog.Close>
          </header>

          <form
            className="flex flex-1 flex-col overflow-hidden"
            onSubmit={(e) => {
              e.preventDefault();
              if (needsNote) return;
              onSave(toInput(slot, local));
              onClose();
            }}
          >
            <div className="flex-1 space-y-4 overflow-y-auto px-5 py-4">
              {slot.inputHint && <Hint label="Cách nhập">{slot.inputHint}</Hint>}
              {!!slot.standardRefs?.length && (
                <ul className="text-muted-foreground space-y-1 text-xs" aria-label="Neo tiêu chuẩn">
                  {slot.standardRefs.map((r) => (
                    <li key={r.id}>
                      {r.standard} · {r.reference}
                      {r.note && ` — ${r.note}`}
                    </li>
                  ))}
                </ul>
              )}

              <div className="flex flex-wrap items-end gap-4">
                <div className="min-w-44 flex-1">
                  {slot.valueType === 'Level' && (
                    <Field label="Mức">
                      {(a) => (
                        <Select
                          {...a}
                          aria-label="Mức"
                          disabled={local.unavailable}
                          value={local.level}
                          onChange={(e) => patch({ level: e.target.value as ClaimLevel | '' })}
                        >
                          <option value="">Chưa chọn</option>
                          {(Object.keys(LEVEL_LABEL) as ClaimLevel[]).map((l) => (
                            <option key={l} value={l}>
                              {LEVEL_LABEL[l]}
                            </option>
                          ))}
                        </Select>
                      )}
                    </Field>
                  )}
                  {slot.valueType === 'YesNo' && (
                    <Field label="Có hoặc không">
                      {(a) => (
                        <Select
                          {...a}
                          aria-label="Có hoặc không"
                          disabled={local.unavailable}
                          value={local.yesNo}
                          onChange={(e) => patch({ yesNo: e.target.value })}
                        >
                          <option value="">Chưa chọn</option>
                          <option value="true">Có</option>
                          <option value="false">Không</option>
                        </Select>
                      )}
                    </Field>
                  )}
                  {slot.valueType === 'Number' && (
                    <Field label="Giá trị">
                      {(a) => (
                        <Input
                          {...a}
                          aria-label="Giá trị"
                          type="number"
                          className="figures"
                          disabled={local.unavailable}
                          value={local.number}
                          onChange={(e) => patch({ number: e.target.value })}
                        />
                      )}
                    </Field>
                  )}
                </div>

                <label className="flex min-h-10 items-center gap-2 text-sm">
                  <input
                    type="checkbox"
                    className="accent-foreground size-4"
                    checked={local.unavailable}
                    onChange={(e) => patch({ unavailable: e.target.checked })}
                  />
                  Không có số liệu
                </label>
              </div>

              <Field
                label={requireNote ? 'Ghi chú (bắt buộc khi đổi)' : 'Ghi chú'}
                hint={
                  requireNote
                    ? 'Đã khoá đánh giá: nêu bằng chứng/lý do khi đổi giá trị.'
                    : undefined
                }
              >
                {(a) => (
                  <Input
                    {...a}
                    aria-label={requireNote ? 'Ghi chú (bắt buộc khi đổi)' : 'Ghi chú'}
                    aria-invalid={needsNote || undefined}
                    placeholder={requireNote ? 'Ghi chú — bắt buộc khi đổi giá trị' : 'Ghi chú'}
                    value={local.note}
                    onChange={(e) => patch({ note: e.target.value })}
                  />
                )}
              </Field>

              {needsNote && (
                <p role="alert" className="text-status-warning flex items-center gap-1.5 text-xs">
                  <AlertTriangle className="size-3.5 shrink-0" aria-hidden="true" />
                  Đã khoá đánh giá: nhập ghi chú lý do trước khi lưu thay đổi giá trị.
                </p>
              )}

              <Field label="Tham chiếu minh chứng">
                {(a) => (
                  <Input
                    {...a}
                    aria-label={`Tham chiếu minh chứng ${slot.claimCode}`}
                    placeholder="File, dòng, mục tài liệu hoặc commit SHA (không bắt buộc)"
                    className="font-mono text-xs"
                    value={local.evidenceRefs}
                    onChange={(e) => patch({ evidenceRefs: e.target.value })}
                  />
                )}
              </Field>

              {slot.initialValue !== null && (
                <p className="figures text-muted-foreground text-xs">
                  Giá trị ban đầu lúc khoá: {slot.initialValue}
                </p>
              )}
            </div>

            <footer className="border-border flex flex-wrap items-center justify-end gap-2 border-t px-5 py-3">
              <Button type="button" variant="outline" onClick={onClose}>
                Huỷ
              </Button>
              <Button type="submit" disabled={saving || needsNote}>
                Lưu
              </Button>
            </footer>
          </form>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}

/**
 * Bảng nhận định ghi tay dạng gọn + popup chỉnh sửa — dùng cho trụ Internal (SCR-35) và External
 * (SCR-42). Mỗi ô lưu độc lập lên máy chủ (FR-OBS-01, FR-OBS-04).
 */
export function JudgmentTable({
  slots,
  readOnly,
  requireNote = false,
  saving,
  error,
  onSave,
}: {
  slots: ClaimObservationSlot[];
  readOnly: boolean;
  requireNote?: boolean;
  saving: boolean;
  error: unknown;
  onSave: (input: ManualJudgmentInput) => void;
}) {
  const [filter, setFilter] = useState<'all' | 'pending'>('all');
  const [editingKey, setEditingKey] = useState<string | null>(null);

  if (slots.length === 0) {
    return (
      <p className="text-muted-foreground text-sm">Khung của mốc chưa có nhận định nhập tay.</p>
    );
  }

  const recordedCount = slots.filter((s) => s.status !== null).length;
  const pendingCount = slots.length - recordedCount;
  const visibleSlots = filter === 'pending' ? slots.filter((s) => s.status === null) : slots;
  const editingSlot = editingKey ? slots.find((s) => slotKey(s) === editingKey) : undefined;

  // Bảng chéo: hàng là nhận định, cột là sinh viên — thêm người thì rộng ra chứ không dài thêm.
  const students = [
    ...new Map(
      slots.flatMap((s) => (s.studentId === null ? [] : [[s.studentId, s.studentName] as const])),
    ),
  ];

  // Cả ô là nút sửa: cây bút đứng riêng bắt người chấm nhắm vào một đích 28px, và ở bảng 3 cột nó
  // xuống dòng làm mỗi ô cao gấp đôi. Ô chưa ghi để chữ mờ, không đeo thẻ — 30 ô "Chưa ghi" cùng
  // viền thì cái đã ghi không còn nổi lên nữa.
  const cell = (s: ClaimObservationSlot) => {
    const display = formatSlotDisplay(s);
    const hasDetail = s.note || s.evidenceRefs || s.initialValue !== null || s.recordedAt;
    const value =
      s.status === null ? (
        <span className="text-muted-foreground text-sm">{display.label}</span>
      ) : (
        <StatusTag
          tone={
            !display.hasValue
              ? 'neutral'
              : s.level === 'Fail'
                ? 'alert'
                : s.level === 'NeedsRevision'
                  ? 'warning'
                  : 'success'
          }
        >
          {display.hasValue && s.level !== 'Fail' && s.level !== 'NeedsRevision' && (
            <Check className="size-3" aria-hidden="true" />
          )}
          {display.label}
        </StatusTag>
      );
    return (
      <div className="flex items-center gap-1">
        {readOnly ? (
          <span className="py-1">{value}</span>
        ) : (
          <button
            type="button"
            aria-label={`Chỉnh sửa ${s.claimCode}${s.studentName ? ` — ${s.studentName}` : ''}`}
            onClick={() => setEditingKey(slotKey(s))}
            className="group border-border hover:bg-surface-subtle hover:border-input focus-visible:ring-ring flex min-h-9 w-full items-center justify-between gap-2 rounded-md border border-dashed px-2 py-1 text-left transition-colors focus-visible:ring-2 focus-visible:outline-none"
          >
            {value}
            <Pencil
              className="text-muted-foreground/60 group-hover:text-foreground size-3.5 shrink-0 transition-colors"
              aria-hidden="true"
            />
          </button>
        )}
        {hasDetail && (
          <Hint>
            {s.note && <span className="block">Ghi chú: {s.note}</span>}
            {s.evidenceRefs && <span className="block font-mono break-all">{s.evidenceRefs}</span>}
            {s.initialValue !== null && (
              <span className="block">Giá trị ban đầu lúc khoá: {s.initialValue}</span>
            )}
            {s.recordedAt && <span className="block">{formatShortDateTime(s.recordedAt)}</span>}
          </Hint>
        )}
      </div>
    );
  };

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2 text-sm">
        <p className="figures text-muted-foreground">
          Đã ghi {recordedCount} / {slots.length} ô nhận định
        </p>
        {pendingCount > 0 && recordedCount > 0 && (
          <div className="pill-glide border-border before:bg-selected-bg inline-flex rounded-md border p-0.5 text-xs before:rounded">
            <button
              type="button"
              aria-pressed={filter === 'all'}
              onClick={() => setFilter('all')}
              className={`rounded px-2 py-1 ${
                filter === 'all'
                  ? 'bg-selected-bg text-selected-fg font-medium'
                  : 'text-muted-foreground'
              }`}
            >
              Tất cả ({slots.length})
            </button>
            <button
              type="button"
              aria-pressed={filter === 'pending'}
              onClick={() => setFilter('pending')}
              className={`rounded px-2 py-1 ${
                filter === 'pending'
                  ? 'bg-selected-bg text-selected-fg font-medium'
                  : 'text-muted-foreground'
              }`}
            >
              Chưa ghi ({pendingCount})
            </button>
          </div>
        )}
      </div>

      {!!error && <ProblemNotice flash error={error} messages={OBS_MESSAGES} className="mb-3" />}

      {visibleSlots.length === 0 ? (
        <p className="text-muted-foreground text-sm">Mọi nhận định đã được ghi.</p>
      ) : (
        <div
          className="usr-table-scroll"
          role="region"
          aria-label="Bảng nhận định đánh giá"
          tabIndex={0}
        >
          <table className="ledger obs-judgment min-w-[34rem]">
            <caption className="sr-only">Nhận định theo từng sinh viên</caption>
            <thead>
              <tr>
                <th scope="col">Nhận định</th>
                {students.length === 0 ? (
                  <th scope="col">Kết quả</th>
                ) : (
                  students.map(([id, name]) => (
                    <th key={id} scope="col" className="w-40">
                      {name}
                    </th>
                  ))
                )}
              </tr>
            </thead>
            <tbody>
              {[...new Set(visibleSlots.map((s) => s.claimDefinitionId))].map((claimId) => {
                const group = slots.filter((s) => s.claimDefinitionId === claimId);
                const claim = group[0]!;
                return (
                  <tr key={claimId} className="align-middle">
                    <th scope="row" className="text-left font-normal">
                      <span className="figures text-muted-foreground font-medium">
                        {claim.claimCode}
                      </span>{' '}
                      · {claim.title}
                      {students.length > 0 && claim.studentId === null && (
                        <span className="bg-surface-subtle text-muted-foreground ml-1.5 rounded px-1.5 py-0.5 text-xs whitespace-nowrap">
                          cả nhóm
                        </span>
                      )}
                      {claim.threshold !== null && (
                        <span className="figures text-muted-foreground block text-xs">
                          Ngưỡng{' '}
                          {claim.comparator
                            ? (COMPARATOR_LABEL[claim.comparator] ?? claim.comparator)
                            : ''}{' '}
                          {claim.threshold}
                        </span>
                      )}
                    </th>
                    {claim.studentId === null ? (
                      <td colSpan={students.length || 1}>{cell(claim)}</td>
                    ) : (
                      students.map(([id]) => {
                        const s = group.find((x) => x.studentId === id);
                        return <td key={`${id}-${s?.rowVersion}`}>{s ? cell(s) : '—'}</td>;
                      })
                    )}
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      {!readOnly && editingSlot && (
        <JudgmentEditDialog
          key={`${slotKey(editingSlot)}-${editingSlot.rowVersion}`}
          open={!!editingSlot}
          slot={editingSlot}
          requireNote={requireNote}
          saving={saving}
          onClose={() => setEditingKey(null)}
          onSave={onSave}
        />
      )}
    </div>
  );
}
