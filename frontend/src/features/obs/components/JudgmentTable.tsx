import { useState } from 'react';

import { Select } from '@/components/common/Field';
import { Hint } from '@/components/common/Hint';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';

import { COMPARATOR_LABEL, LEVEL_LABEL, OBS_MESSAGES } from '../labels';
import type { ClaimLevel, ClaimObservationSlot, ManualJudgmentInput } from '../types';

function Row({
  slot,
  readOnly,
  requireNote,
  saving,
  onSave,
}: {
  slot: ClaimObservationSlot;
  readOnly: boolean;
  /** Sau khi khoá, mỗi lần đổi giá trị phải kèm ghi chú (FR-OBS-04) — ô ghi chú hiện sẵn, không đợi lỗi. */
  requireNote: boolean;
  saving: boolean;
  onSave: (input: ManualJudgmentInput) => void;
}) {
  const [unavailable, setUnavailable] = useState(slot.status === 'Unavailable');
  const [level, setLevel] = useState<ClaimLevel | ''>(slot.level ?? '');
  const [yesNo, setYesNo] = useState(slot.yesNo === null ? '' : String(slot.yesNo));
  const [number, setNumber] = useState(slot.number === null ? '' : String(slot.number));
  const [note, setNote] = useState(slot.note ?? '');

  const submit = () =>
    onSave({
      claimDefinitionId: slot.claimDefinitionId,
      studentId: slot.studentId,
      unavailable,
      level: !unavailable && slot.valueType === 'Level' ? level || null : null,
      yesNo: !unavailable && slot.valueType === 'YesNo' && yesNo ? yesNo === 'true' : null,
      number: !unavailable && slot.valueType === 'Number' && number ? Number(number) : null,
      note: note || null,
    });

  return (
    <li className="border-border space-y-2 border-t py-3">
      <div className="flex flex-wrap items-baseline justify-between gap-2">
        <p className="text-sm font-medium">
          <span className="text-muted-foreground">{slot.claimCode}</span> · {slot.title}
          {slot.studentName && <span className="text-muted-foreground"> — {slot.studentName}</span>}
        </p>
        {slot.threshold !== null && (
          <span className="text-muted-foreground text-xs">
            Ngưỡng {slot.comparator && (COMPARATOR_LABEL[slot.comparator] ?? slot.comparator)} {slot.threshold}
          </span>
        )}
      </div>
      {slot.inputHint && <Hint label="Cách nhập">{slot.inputHint}</Hint>}
      <div className="flex flex-wrap items-center gap-2">
        {slot.valueType === 'Level' && (
          <Select
            aria-label="Mức"
            className="max-w-48"
            disabled={readOnly || unavailable}
            value={level}
            onChange={(e) => setLevel(e.target.value as ClaimLevel | '')}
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
            className="max-w-48"
            disabled={readOnly || unavailable}
            value={yesNo}
            onChange={(e) => setYesNo(e.target.value)}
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
            className="max-w-32"
            disabled={readOnly || unavailable}
            value={number}
            onChange={(e) => setNumber(e.target.value)}
          />
        )}
        <label className="flex items-center gap-1.5 text-sm">
          <input
            type="checkbox"
            className="accent-foreground size-4"
            disabled={readOnly}
            checked={unavailable}
            onChange={(e) => setUnavailable(e.target.checked)}
          />
          Không có số liệu
        </label>
        <Input
          aria-label={requireNote ? 'Ghi chú (bắt buộc khi đổi)' : 'Ghi chú'}
          placeholder={requireNote ? 'Ghi chú — bắt buộc khi đổi giá trị' : 'Ghi chú'}
          className="min-w-48 flex-1"
          disabled={readOnly}
          value={note}
          onChange={(e) => setNote(e.target.value)}
        />
        {!readOnly && (
          <Button variant="outline" disabled={saving} onClick={submit}>
            Lưu
          </Button>
        )}
      </div>
      {slot.initialValue !== null && (
        <p className="text-muted-foreground text-xs">Giá trị ban đầu lúc khoá: {slot.initialValue}</p>
      )}
    </li>
  );
}

/**
 * Bảng nhận định ghi tay — dùng cho trụ Internal (SCR-35) và External (SCR-42). Mỗi dòng lưu riêng:
 * API chỉ ghi ô được gửi, ô không gửi không bị xoá (FR-OBS-01).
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
  if (slots.length === 0) {
    return <p className="text-muted-foreground text-sm">Khung của mốc chưa có nhận định nhập tay.</p>;
  }
  return (
    <>
      {!!error && <ProblemNotice error={error} messages={OBS_MESSAGES} className="mb-3" />}
      <ul>
      {slots.map((s) => (
        <Row
          // rowVersion trong key: sau khi lưu, dòng khởi tạo lại từ giá trị server đã chốt.
          key={`${s.claimDefinitionId}-${s.studentId}-${s.rowVersion}`}
          slot={s}
          readOnly={readOnly}
          requireNote={requireNote}
          saving={saving}
          onSave={onSave}
        />
      ))}
      </ul>
    </>
  );
}
