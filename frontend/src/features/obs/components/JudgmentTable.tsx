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
          className="border-border bg-surface-raised fixed top-1/2 left-1/2 z-50 flex max-h-[90svh] w-[min(40rem,calc(100vw-2rem))] -translate-x-1/2 -translate-y-1/2 flex-col rounded-xl border shadow-xl"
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

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2 text-sm">
        <p className="figures text-muted-foreground">
          Đã ghi {recordedCount} / {slots.length} ô nhận định
        </p>
        {pendingCount > 0 && recordedCount > 0 && (
          <div className="border-border inline-flex rounded-md border p-0.5 text-xs">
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

      {!!error && <ProblemNotice error={error} messages={OBS_MESSAGES} className="mb-3" />}

      {visibleSlots.length === 0 ? (
        <p className="text-muted-foreground text-sm">Mọi nhận định đã được ghi.</p>
      ) : (
        <div className="usr-table-scroll">
          <table className="w-full min-w-[34rem] text-left text-sm">
            <caption className="sr-only">Danh sách nhận định đánh giá</caption>
            <thead className="bg-surface-subtle/70 text-muted-foreground border-border border-b">
              <tr>
                <th scope="col" className="px-4 py-2.5 font-medium">
                  Nhận định
                </th>
                <th scope="col" className="px-4 py-2.5 font-medium whitespace-nowrap">
                  Ngưỡng
                </th>
                <th scope="col" className="px-4 py-2.5 font-medium whitespace-nowrap">
                  Kết quả
                </th>
                {!readOnly && (
                  <th scope="col" className="px-4 py-2.5 text-right font-medium whitespace-nowrap">
                    Thao tác
                  </th>
                )}
              </tr>
            </thead>
            <tbody>
              {visibleSlots.map((s) => {
                const display = formatSlotDisplay(s);
                return (
                  <tr
                    key={`${slotKey(s)}-${s.rowVersion}`}
                    className="border-border border-t align-top"
                  >
                    <td className="px-4 py-3">
                      <p className="font-medium">
                        <span className="figures text-muted-foreground">{s.claimCode}</span> ·{' '}
                        {s.title}
                        {s.studentName && (
                          <span className="text-muted-foreground"> — {s.studentName}</span>
                        )}
                      </p>
                      {(s.note || s.evidenceRefs || s.initialValue !== null) && (
                        <div className="text-muted-foreground mt-1 space-y-0.5 text-xs">
                          {s.note && <p>Ghi chú: {s.note}</p>}
                          {s.evidenceRefs && (
                            <p className="font-mono break-all">{s.evidenceRefs}</p>
                          )}
                          {s.initialValue !== null && (
                            <p className="figures">Giá trị ban đầu lúc khoá: {s.initialValue}</p>
                          )}
                        </div>
                      )}
                    </td>
                    <td className="figures text-muted-foreground px-4 py-3 text-xs whitespace-nowrap">
                      {s.threshold !== null
                        ? `${s.comparator ? (COMPARATOR_LABEL[s.comparator] ?? s.comparator) : ''} ${s.threshold}`.trim()
                        : '—'}
                    </td>
                    <td className="px-4 py-3">
                      <StatusTag tone={display.hasValue ? 'strong' : 'neutral'}>
                        {display.hasValue && <Check className="size-3" aria-hidden="true" />}
                        {display.label}
                      </StatusTag>
                      {s.recordedAt && (
                        <p className="text-muted-foreground mt-1 text-xs">
                          {formatShortDateTime(s.recordedAt)}
                        </p>
                      )}
                    </td>
                    {!readOnly && (
                      <td className="px-4 py-3 text-right whitespace-nowrap">
                        <Button
                          type="button"
                          variant="outline"
                          size="sm"
                          aria-label={`Chỉnh sửa ${s.claimCode}${s.studentName ? ` — ${s.studentName}` : ''}`}
                          onClick={() => setEditingKey(slotKey(s))}
                        >
                          <Pencil className="size-3.5" aria-hidden="true" />
                          Chỉnh sửa
                        </Button>
                      </td>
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
