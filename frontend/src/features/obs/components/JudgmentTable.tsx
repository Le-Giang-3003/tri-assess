import { AlertTriangle, Check, ChevronDown, ChevronUp, Save } from 'lucide-react';
import { useState } from 'react';

import { StatusTag } from '@/components/common/DataList';
import { Select } from '@/components/common/Field';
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
const draftKey = (s: ClaimObservationSlot) => `${slotKey(s)}-${s.rowVersion}`;

const initDraft = (slot: ClaimObservationSlot): RowDraft => ({
  unavailable: slot.status === 'Unavailable',
  level: slot.level ?? '',
  yesNo: slot.yesNo === null ? '' : String(slot.yesNo),
  number: slot.number === null ? '' : String(slot.number),
  note: slot.note ?? '',
  evidenceRefs: slot.evidenceRefs ?? '',
});

function isRowDirty(slot: ClaimObservationSlot, draft: RowDraft): boolean {
  const initial = initDraft(slot);
  return (
    draft.unavailable !== initial.unavailable ||
    draft.level !== initial.level ||
    draft.yesNo !== initial.yesNo ||
    draft.number !== initial.number ||
    draft.note !== initial.note ||
    draft.evidenceRefs !== initial.evidenceRefs
  );
}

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
    yesNo: !draft.unavailable && slot.valueType === 'YesNo' && draft.yesNo ? draft.yesNo === 'true' : null,
    number: !draft.unavailable && slot.valueType === 'Number' && draft.number !== '' ? Number(draft.number) : null,
    note: draft.note || null,
    evidenceRefs: draft.evidenceRefs || null,
  };
}

function Row({
  slot,
  draft,
  readOnly,
  requireNote,
  saving,
  onChange,
  onSave,
}: {
  slot: ClaimObservationSlot;
  draft: RowDraft;
  readOnly: boolean;
  /** Sau khi khoá, mỗi lần đổi giá trị phải kèm ghi chú (FR-OBS-04) — ô ghi chú hiện sẵn, không đợi lỗi. */
  requireNote: boolean;
  saving: boolean;
  onChange: (patch: Partial<RowDraft>) => void;
  onSave: () => void;
}) {
  const [showRefs, setShowRefs] = useState(Boolean(slot.evidenceRefs));
  const dirty = isRowDirty(slot, draft);
  const valueChanged = isValueChanged(slot, draft);
  const needsNote = requireNote && valueChanged && !draft.note.trim();

  const statusTone =
    slot.status === 'Unavailable'
      ? 'neutral'
      : slot.status !== null
        ? 'strong'
        : 'neutral';

  return (
    <li className="border-border space-y-2.5 border-t py-3.5">
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div className="min-w-0 space-y-0.5">
          <p className="text-sm font-medium">
            <span className="figures text-muted-foreground">{slot.claimCode}</span> · {slot.title}
            {slot.studentName && <span className="text-muted-foreground"> — {slot.studentName}</span>}
          </p>
          <div className="text-muted-foreground flex flex-wrap items-center gap-x-2 gap-y-1 text-xs">
            <StatusTag tone={statusTone}>
              {slot.status !== null && <Check className="size-3" aria-hidden="true" />}
              {slot.status ? OBSERVATION_STATUS_LABEL[slot.status] : 'Chưa ghi'}
            </StatusTag>
            {dirty && !readOnly && (
              <StatusTag tone="strong">Chưa lưu</StatusTag>
            )}
            {slot.recordedAt && (
              <span>Ghi lúc {formatShortDateTime(slot.recordedAt)}</span>
            )}
            {slot.confirmedAt && (
              <span>· Xác nhận {formatShortDateTime(slot.confirmedAt)}</span>
            )}
          </div>
        </div>
        {slot.threshold !== null && (
          <span className="figures bg-surface-subtle text-muted-foreground shrink-0 rounded px-2 py-0.5 text-xs font-medium">
            Ngưỡng {slot.comparator && (COMPARATOR_LABEL[slot.comparator] ?? slot.comparator)} {slot.threshold}
          </span>
        )}
      </div>

      {slot.inputHint && <Hint label="Cách nhập">{slot.inputHint}</Hint>}

      <div className="flex flex-wrap items-center gap-2">
        {slot.valueType === 'Level' && (
          <Select
            aria-label="Mức"
            className="min-w-36 sm:max-w-48"
            disabled={readOnly || draft.unavailable}
            value={draft.level}
            onChange={(e) => onChange({ level: e.target.value as ClaimLevel | '' })}
          >
            <option value="">Chưa chọn</option>
            {(Object.keys(LEVEL_LABEL) as ClaimLevel[]).map((l) => (
              <option key={l} value={l}>
                {LEVEL_LABEL[l]}
              </option>
            ))}
          </Select>
        )}
        {slot.valueType === 'YesNo' && (
          <Select
            aria-label="Có hoặc không"
            className="min-w-32 sm:max-w-48"
            disabled={readOnly || draft.unavailable}
            value={draft.yesNo}
            onChange={(e) => onChange({ yesNo: e.target.value })}
          >
            <option value="">Chưa chọn</option>
            <option value="true">Có</option>
            <option value="false">Không</option>
          </Select>
        )}
        {slot.valueType === 'Number' && (
          <Input
            aria-label="Giá trị"
            type="number"
            className="figures w-28 sm:max-w-32"
            disabled={readOnly || draft.unavailable}
            value={draft.number}
            onChange={(e) => onChange({ number: e.target.value })}
          />
        )}
        <label className="flex min-h-9 items-center gap-1.5 px-1 text-sm">
          <input
            type="checkbox"
            className="accent-foreground size-4"
            disabled={readOnly}
            checked={draft.unavailable}
            onChange={(e) => onChange({ unavailable: e.target.checked })}
          />
          Không có số liệu
        </label>
        <Input
          aria-label={requireNote ? 'Ghi chú (bắt buộc khi đổi)' : 'Ghi chú'}
          aria-invalid={needsNote || undefined}
          placeholder={requireNote ? 'Ghi chú — bắt buộc khi đổi giá trị' : 'Ghi chú'}
          className="min-w-48 flex-1"
          disabled={readOnly}
          value={draft.note}
          onChange={(e) => onChange({ note: e.target.value })}
        />
        {!readOnly && (
          <Button
            type="button"
            variant="ghost"
            size="sm"
            aria-expanded={showRefs}
            onClick={() => setShowRefs((v) => !v)}
            className="text-muted-foreground"
          >
            Minh chứng
            {showRefs ? <ChevronUp className="size-3.5" aria-hidden="true" /> : <ChevronDown className="size-3.5" aria-hidden="true" />}
          </Button>
        )}
        {!readOnly && (
          <Button variant={dirty ? 'default' : 'outline'} disabled={saving || needsNote} onClick={onSave}>
            Lưu
          </Button>
        )}
      </div>

      {needsNote && (
        <p className="text-status-warning flex items-center gap-1.5 text-xs">
          <AlertTriangle className="size-3.5 shrink-0" aria-hidden="true" />
          Đã khoá đánh giá: nhập ghi chú lý do trước khi lưu thay đổi giá trị.
        </p>
      )}

      {(showRefs || (readOnly && draft.evidenceRefs)) && (
        <div className="pt-1">
          <Input
            aria-label={`Tham chiếu minh chứng ${slot.claimCode}`}
            placeholder="Tham chiếu minh chứng (file, dòng, mục tài liệu, commit SHA)"
            className="font-mono text-xs"
            disabled={readOnly}
            value={draft.evidenceRefs}
            onChange={(e) => onChange({ evidenceRefs: e.target.value })}
          />
        </div>
      )}

      {slot.initialValue !== null && (
        <p className="figures text-muted-foreground text-xs">Giá trị ban đầu lúc khoá: {slot.initialValue}</p>
      )}
    </li>
  );
}

/**
 * Bảng nhận định ghi tay — dùng cho trụ Internal (SCR-35) và External (SCR-42). Hỗ trợ lưu từng
 * dòng hoặc lưu hàng loạt các dòng đã sửa (FR-OBS-01, FR-OBS-04).
 */
export function JudgmentTable({
  slots,
  readOnly,
  requireNote = false,
  saving,
  error,
  onSave,
  onSaveMany,
}: {
  slots: ClaimObservationSlot[];
  readOnly: boolean;
  requireNote?: boolean;
  saving: boolean;
  error: unknown;
  onSave: (input: ManualJudgmentInput) => void;
  onSaveMany?: (inputs: ManualJudgmentInput[]) => void;
}) {
  const [drafts, setDrafts] = useState<Record<string, RowDraft>>({});
  const [filter, setFilter] = useState<'all' | 'pending'>('all');

  if (slots.length === 0) {
    return <p className="text-muted-foreground text-sm">Khung của mốc chưa có nhận định nhập tay.</p>;
  }

  const getDraft = (s: ClaimObservationSlot) => drafts[draftKey(s)] ?? initDraft(s);
  const setDraft = (s: ClaimObservationSlot, patch: Partial<RowDraft>) =>
    setDrafts((prev) => ({
      ...prev,
      [draftKey(s)]: { ...getDraft(s), ...patch },
    }));

  const dirtySlots = slots.filter((s) => isRowDirty(s, getDraft(s)));
  const recordedCount = slots.filter((s) => s.status !== null).length;
  const pendingCount = slots.length - recordedCount;
  const visibleSlots =
    filter === 'pending' ? slots.filter((s) => s.status === null || isRowDirty(s, getDraft(s))) : slots;
  const anyMissingNote =
    requireNote &&
    dirtySlots.some((s) => {
      const d = getDraft(s);
      return isValueChanged(s, d) && !d.note.trim();
    });

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2 text-sm">
        <div className="flex flex-wrap items-center gap-3">
          <p className="figures text-muted-foreground">
            Đã ghi {recordedCount} / {slots.length} ô nhận định
            {dirtySlots.length > 0 && !readOnly && ` · ${dirtySlots.length} ô chưa lưu`}
          </p>
          {pendingCount > 0 && recordedCount > 0 && (
            <div className="border-border inline-flex rounded-md border p-0.5 text-xs">
              <button
                type="button"
                aria-pressed={filter === 'all'}
                onClick={() => setFilter('all')}
                className={`rounded px-2 py-1 ${
                  filter === 'all' ? 'bg-selected-bg text-selected-fg font-medium' : 'text-muted-foreground'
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
        {!readOnly && onSaveMany && dirtySlots.length > 0 && (
          <Button
            type="button"
            size="sm"
            disabled={saving || anyMissingNote}
            onClick={() => onSaveMany(dirtySlots.map((s) => toInput(s, getDraft(s))))}
          >
            <Save className="size-3.5" aria-hidden="true" />
            Lưu tất cả thay đổi ({dirtySlots.length})
          </Button>
        )}
      </div>

      {!!error && <ProblemNotice error={error} messages={OBS_MESSAGES} className="mb-3" />}

      {visibleSlots.length === 0 ? (
        <p className="text-muted-foreground text-sm">Mọi nhận định đã được ghi.</p>
      ) : (
        <ul>
          {visibleSlots.map((s) => {
            const d = getDraft(s);
            return (
              <Row
                key={draftKey(s)}
                slot={s}
                draft={d}
                readOnly={readOnly}
                requireNote={requireNote}
                saving={saving}
                onChange={(patch) => setDraft(s, patch)}
                onSave={() => onSave(toInput(s, d))}
              />
            );
          })}
        </ul>
      )}
    </div>
  );
}
