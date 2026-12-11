import { Plus, Trash2 } from 'lucide-react';
import { useId } from 'react';

import { Button } from '@/components/ui/button';

import { PersonPicker } from './PersonPicker';

export interface CompositionRow {
  /** `id` người dùng, dạng chữ để ô nhập giữ được giá trị đang gõ. */
  userId: string;
  flag: boolean;
  /** Tên đã biết (người đang trong nhóm); người mới thêm chỉ có ID. */
  label?: string;
}

/**
 * Danh sách người của nhóm (thành viên hoặc GVHD) kèm đúng một người được đánh dấu (leader / GVHD
 * chính). Tra cứu qua danh mục tối giản của PM, không gọi API quản trị người dùng.
 */
export function CompositionEditor({
  legend,
  flagLabel,
  rows,
  onChange,
  max,
  disabled,
  kind,
  fixedFlag,
}: {
  legend: string;
  flagLabel: string;
  rows: CompositionRow[];
  onChange: (rows: CompositionRow[]) => void;
  max?: number;
  disabled?: boolean;
  kind: 'Student' | 'Lecturer';
  /** Người đang được đánh dấu chỉ để xem: không chuyển được cho ai khác, không bỏ khỏi danh sách. */
  fixedFlag?: boolean;
}) {
  const group = useId();
  const set = (i: number, patch: Partial<CompositionRow>) =>
    onChange(
      rows.map((r, j) => (j === i ? { ...r, ...patch } : patch.flag ? { ...r, flag: false } : r)),
    );

  return (
    <fieldset disabled={disabled} className="min-w-0 space-y-2">
      <legend className="text-sm font-medium">{legend}</legend>
      <p className="text-muted-foreground text-xs">
        Tìm tài khoản đã import theo tên, email hoặc mã.{' '}
        {fixedFlag
          ? `${flagLabel} chỉ để xem, không đổi được ở đây.`
          : `Chọn đúng một ${flagLabel.toLowerCase()}.`}
      </p>
      {rows.length === 0 && <p className="text-muted-foreground text-sm">Chưa có ai.</p>}
      <ul className="record-scroll space-y-2" aria-label={legend} tabIndex={0}>
        {rows.map((r, i) => (
          <li key={i} className="flex flex-wrap items-center gap-x-3 gap-y-1.5">
            {r.label ? (
              <span className="min-w-0 flex-1 text-sm wrap-anywhere">{r.label}</span>
            ) : (
              <PersonPicker
                kind={kind}
                label={`${legend}, dòng ${i + 1}`}
                excludeIds={rows.map((row) => Number(row.userId))}
                onPick={(p) => set(i, { userId: String(p.id), label: `${p.fullName} · ${p.code}` })}
              />
            )}
            {fixedFlag ? (
              r.flag && <span className="text-sm font-medium">{flagLabel}</span>
            ) : (
              <label className="flex items-center gap-1.5 text-sm">
                <input
                  type="radio"
                  name={group}
                  checked={r.flag}
                  onChange={() => set(i, { flag: true })}
                  className="accent-foreground size-4"
                />
                {flagLabel}
              </label>
            )}
            {!(fixedFlag && r.flag) && (
              <Button
                type="button"
                variant="ghost"
                size="icon"
                title={`Bỏ dòng ${i + 1}`}
                onClick={() => onChange(rows.filter((_, j) => j !== i))}
                className="text-destructive hover:text-destructive/80 hover:bg-transparent dark:hover:bg-transparent"
              >
                <Trash2 aria-hidden="true" />
                <span className="sr-only">Bỏ dòng {i + 1}</span>
              </Button>
            )}
          </li>
        ))}
      </ul>
      {(max === undefined || rows.length < max) && (
        <Button
          type="button"
          variant="create"
          onClick={() => onChange([...rows, { userId: '', flag: rows.length === 0 }])}
          className="h-8 px-2.5"
        >
          <Plus aria-hidden="true" />
          Thêm người
        </Button>
      )}
    </fieldset>
  );
}
