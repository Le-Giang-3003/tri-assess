import { useId } from 'react';

import { Checkbox, Field } from '@/components/common/Field';
import { PillarLabel } from '@/components/common/PillarLabel';
import { Input } from '@/components/ui/input';

import { isAiCheckKey, type SourceDraft, type SourceDrafts } from '../claim-form';
import { ORIGIN_LABEL, PILLAR_NOTE, PILLARS } from '../labels';
import type { ClaimScope, ClaimSourceOrigin, ClaimValueType } from '../types';

const ORIGINS = Object.keys(ORIGIN_LABEL) as ClaimSourceOrigin[];

/**
 * Nguồn bằng chứng của một nhận định — FR-FWK-02. Ba dòng cố định, mỗi trụ tối đa một lần; dòng
 * không dùng thì gập lại. `suggestions` là gợi ý `checkKey` đã lọc theo `scope` (BR-22).
 */
export function SourcesEditor({
  drafts,
  onChange,
  valueType,
  scope,
  suggestions,
}: {
  drafts: SourceDrafts;
  onChange: (drafts: SourceDrafts) => void;
  valueType: ClaimValueType;
  scope: ClaimScope;
  suggestions: string[];
}) {
  const listId = useId();
  const set = (pillar: keyof SourceDrafts, patch: Partial<SourceDraft>) =>
    onChange({ ...drafts, [pillar]: { ...drafts[pillar], ...patch } });

  return (
    <div className="space-y-4">
      <datalist id={listId}>
        {suggestions.map((k) => (
          <option key={k} value={k} />
        ))}
      </datalist>
      <ul className="grid grid-cols-1 gap-x-6 gap-y-5 lg:grid-cols-3">
        {PILLARS.map((pillar) => {
          const d = drafts[pillar];
          const derived = d.origin === 'Derived';
          const aiOnIndividual = derived && scope === 'Individual' && isAiCheckKey(d.checkKey);
          return (
            <li key={pillar} className="min-w-0 space-y-3">
              <PillarLabel pillar={pillar} note={PILLAR_NOTE[pillar]} />
              <Checkbox
                label="Dùng nguồn này"
                checked={d.used}
                onChange={(e) => set(pillar, { used: e.target.checked })}
              />
              {d.used && (
                <div className="flex flex-col gap-3">
                  <Checkbox
                    label="Bắt buộc"
                    checked={d.isRequired}
                    onChange={(e) => set(pillar, { isRequired: e.target.checked })}
                  />
                  <p className="text-muted-foreground -mt-2 pl-6.5 text-xs">
                    Bỏ chọn = nhận định vẫn tính được khi nguồn này chưa có giá trị.
                  </p>
                  <fieldset className="space-y-1.5">
                    <legend className="text-sm font-medium">Cách lấy giá trị</legend>
                    <div className="flex flex-wrap gap-x-4 gap-y-1">
                      {ORIGINS.map((o) => (
                        <label key={o} className="flex items-center gap-1.5 text-sm">
                          <input
                            type="radio"
                            name={`${listId}-${pillar}-origin`}
                            checked={d.origin === o}
                            onChange={() => set(pillar, { origin: o })}
                            className="accent-foreground size-4"
                          />
                          {ORIGIN_LABEL[o]}
                        </label>
                      ))}
                    </div>
                  </fieldset>
                  {derived && (
                    <Field
                      label="Khoá đo"
                      hint={
                        scope === 'Individual'
                          ? 'Bắt buộc với nguồn dẫn xuất. Nhận định chấm từng sinh viên không dùng khoá AI (ai.*) — metric vẫn được.'
                          : 'Bắt buộc với nguồn dẫn xuất — quy tắc, metric hoặc kiểm tra AI mà hệ thống biết tính.'
                      }
                      error={
                        aiOnIndividual
                          ? 'Khoá AI không dùng được cho nhận định chấm từng sinh viên.'
                          : undefined
                      }
                    >
                      {(a) => (
                        <Input
                          {...a}
                          list={listId}
                          required
                          maxLength={50}
                          spellCheck={false}
                          value={d.checkKey}
                          onChange={(e) => set(pillar, { checkKey: e.target.value })}
                          className="figures h-9"
                        />
                      )}
                    </Field>
                  )}
                  {derived && valueType === 'Level' && (
                    <div className="grid grid-cols-2 gap-3">
                      <Field label="Từ mức này là Đạt">
                        {(a) => (
                          <Input
                            {...a}
                            type="number"
                            step="any"
                            inputMode="decimal"
                            value={d.passThreshold}
                            onChange={(e) => set(pillar, { passThreshold: e.target.value })}
                            className="figures h-9"
                          />
                        )}
                      </Field>
                      <Field label="Từ mức này là Không đạt">
                        {(a) => (
                          <Input
                            {...a}
                            type="number"
                            step="any"
                            inputMode="decimal"
                            value={d.failThreshold}
                            onChange={(e) => set(pillar, { failThreshold: e.target.value })}
                            className="figures h-9"
                          />
                        )}
                      </Field>
                    </div>
                  )}
                  <Field label="Gợi ý cho người ghi" hint="Hiện trên màn hình ghi nhận">
                    {(a) => (
                      <Input
                        {...a}
                        maxLength={300}
                        value={d.inputHint}
                        onChange={(e) => set(pillar, { inputHint: e.target.value })}
                        className="h-9"
                      />
                    )}
                  </Field>
                </div>
              )}
            </li>
          );
        })}
      </ul>
    </div>
  );
}
