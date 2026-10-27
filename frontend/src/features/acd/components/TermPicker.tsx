import { Select } from '@/components/common/Field';

import { TERM_STATUS_LABEL } from '../labels';
import type { Term } from '../types';

export function TermPicker({
  terms,
  term,
  onChange,
}: {
  terms: Term[];
  term: Term | undefined;
  onChange: (id: number) => void;
}) {
  return (
    <label className="flex items-center gap-2 text-sm">
      <span className="text-muted-foreground">Kỳ</span>
      <Select
        value={term?.id ?? ''}
        onChange={(e) => onChange(Number(e.target.value))}
        className="w-auto min-w-[12rem]"
        disabled={terms.length === 0}
      >
        {terms.length === 0 && <option value="">Chưa có kỳ nào</option>}
        {terms.map((t) => (
          <option key={t.id} value={t.id}>
            {t.code} · {t.name} · {TERM_STATUS_LABEL[t.status]}
          </option>
        ))}
      </Select>
    </label>
  );
}
