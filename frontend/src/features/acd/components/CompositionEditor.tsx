import { Plus, X } from 'lucide-react';
import { useId } from 'react';

import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';

export interface CompositionRow {
  /** `id` người dùng, dạng chữ để ô nhập giữ được giá trị đang gõ. */
  userId: string;
  flag: boolean;
  /** Tên đã biết (người đang trong nhóm); người mới thêm chỉ có ID. */
  label?: string;
}

/**
 * Danh sách người của nhóm (thành viên hoặc GVHD) kèm đúng một người được đánh dấu (leader / GVHD
 * chính). shortcut: nhập bằng `id` người dùng vì PM không có endpoint tra người dùng (`GET /users`
 * chỉ Admin) — đổi thành ô tìm khi backend có tra cứu cho PM.
 */
export function CompositionEditor({
  legend,
  flagLabel,
  rows,
  onChange,
  max,
  disabled,
}: {
  legend: string;
  flagLabel: string;
  rows: CompositionRow[];
  onChange: (rows: CompositionRow[]) => void;
  max?: number;
  disabled?: boolean;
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
        Dùng ID tài khoản đã import. Chọn đúng một {flagLabel.toLowerCase()} trong danh sách.
      </p>
      {rows.length === 0 && <p className="text-muted-foreground text-sm">Chưa có ai.</p>}
      <ul className="space-y-2">
        {rows.map((r, i) => (
          <li key={i} className="flex flex-wrap items-center gap-x-3 gap-y-1.5">
            {r.label ? (
              <span className="min-w-0 flex-1 text-sm wrap-anywhere">
                {r.label} <span className="figures text-muted-foreground">#{r.userId}</span>
              </span>
            ) : (
              <Input
                aria-label={`ID người dùng, dòng ${i + 1}`}
                type="number"
                min={1}
                placeholder="ID người dùng"
                value={r.userId}
                onChange={(e) => set(i, { userId: e.target.value })}
                className="figures h-10 w-40"
              />
            )}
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
            <Button
              type="button"
              variant="ghost"
              title={`Bỏ dòng ${i + 1}`}
              onClick={() => onChange(rows.filter((_, j) => j !== i))}
              className="h-8 px-2"
            >
              <X aria-hidden="true" />
              <span className="sr-only">Bỏ dòng {i + 1}</span>
            </Button>
          </li>
        ))}
      </ul>
      {(max === undefined || rows.length < max) && (
        <Button
          type="button"
          variant="outline"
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
