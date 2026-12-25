import { Plus, Trash2 } from 'lucide-react';
import { useState } from 'react';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Field } from '@/components/common/Field';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';

import { useReplaceStandardRefs } from '../api/fwk-api';
import { FWK_MESSAGES } from '../labels';
import type { Claim } from '../types';

interface RefRow {
  key: string;
  standard: string;
  reference: string;
  note: string;
}

let nextKey = 0;

const pairOf = (r: RefRow) =>
  `${r.standard.trim().toLowerCase()}|${r.reference.trim().toLowerCase()}`;

/**
 * Neo nhận định vào tiêu chuẩn hoặc văn bản chính thức — FR-FWK-03. Thay cả tập mỗi lần lưu, gộp
 * theo cặp (chuẩn, điều khoản), nên cặp trùng bị chặn ngay ở đây.
 */
export function StandardRefsEditor({ claim, editable }: { claim: Claim; editable: boolean }) {
  const save = useReplaceStandardRefs(claim.id);
  const [rows, setRows] = useState<RefRow[]>(() =>
    claim.standardRefs.map((r) => ({
      key: String(r.id),
      standard: r.standard,
      reference: r.reference,
      note: r.note ?? '',
    })),
  );
  const set = (i: number, patch: Partial<RefRow>) =>
    setRows(rows.map((r, j) => (j === i ? { ...r, ...patch } : r)));

  const filled = rows.filter((r) => r.standard.trim() && r.reference.trim());
  const pairs = filled.map(pairOf);
  const duplicated = pairs.length !== new Set(pairs).size;
  const incomplete = filled.length !== rows.length;

  if (!editable && rows.length === 0) {
    return <p className="text-muted-foreground text-sm">Chưa neo vào tiêu chuẩn nào.</p>;
  }

  return (
    <div className="space-y-3">
      {rows.length === 0 && (
        <p className="text-muted-foreground text-sm">
          Chưa neo vào tiêu chuẩn nào. Ví dụ: ISO/IEC 25010:2023 · 5.1 Functional suitability.
        </p>
      )}
      <ul className="record-scroll space-y-3" aria-label="Tiêu chuẩn tham chiếu" tabIndex={0}>
        {rows.map((r, i) => (
          <li
            key={r.key}
            className="grid grid-cols-1 gap-3 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)_minmax(0,1.5fr)_auto] sm:items-end"
          >
            <Field label="Tiêu chuẩn">
              {(a) => (
                <Input
                  {...a}
                  required
                  maxLength={50}
                  value={r.standard}
                  onChange={(e) => set(i, { standard: e.target.value })}
                  placeholder="ISO/IEC 25010:2023"
                  className="h-9"
                />
              )}
            </Field>
            <Field label="Điều khoản / mục">
              {(a) => (
                <Input
                  {...a}
                  required
                  maxLength={100}
                  value={r.reference}
                  onChange={(e) => set(i, { reference: e.target.value })}
                  className="h-9"
                />
              )}
            </Field>
            <Field label="Ghi chú">
              {(a) => (
                <Input
                  {...a}
                  maxLength={500}
                  value={r.note}
                  onChange={(e) => set(i, { note: e.target.value })}
                  className="h-9"
                />
              )}
            </Field>
            {editable && (
              <Button
                type="button"
                variant="ghost"
                size="icon-lg"
                title={`Bỏ neo dòng ${i + 1}`}
                onClick={() => setRows(rows.filter((_, j) => j !== i))}
                className="text-destructive hover:text-destructive/80 hover:bg-transparent dark:hover:bg-transparent"
              >
                <Trash2 aria-hidden="true" />
                <span className="sr-only">Bỏ neo dòng {i + 1}</span>
              </Button>
            )}
          </li>
        ))}
      </ul>
      {duplicated && (
        <p className="text-destructive text-xs">
          Mỗi cặp tiêu chuẩn + điều khoản chỉ được neo một lần.
        </p>
      )}
      {save.error && <ProblemNotice flash error={save.error} messages={FWK_MESSAGES} />}
      {editable && (
        <div className="flex flex-wrap gap-2">
          <Button
            type="button"
            variant="create"
            onClick={() =>
              setRows([...rows, { key: `new-${++nextKey}`, standard: '', reference: '', note: '' }])
            }
          >
            <Plus aria-hidden="true" />
            Thêm neo
          </Button>
          <Button
            type="button"
            variant="default"
            disabled={duplicated || incomplete || save.isPending}
            onClick={() =>
              void save
                .mutateAsync(
                  rows.map((r) => ({
                    standard: r.standard.trim(),
                    reference: r.reference.trim(),
                    note: r.note.trim() || null,
                  })),
                )
                .catch(() => undefined)
            }
          >
            Lưu neo tiêu chuẩn
          </Button>
          {save.isSuccess && !save.isPending && <ActionSuccess>Đã lưu.</ActionSuccess>}
        </div>
      )}
    </div>
  );
}
