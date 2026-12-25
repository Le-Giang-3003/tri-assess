import { Plus, Trash2 } from 'lucide-react';
import { useState } from 'react';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Missing } from '@/components/common/DataList';
import { Field, Select, Textarea } from '@/components/common/Field';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { formatCount } from '@/lib/format';
import { cn } from '@/lib/utils';

import { useReplaceScoreComponents } from '../api/fwk-api';
import { fieldError } from '../claim-form';
import { FWK_MESSAGES, SCORE_SCOPE_LABEL } from '../labels';
import {
  canSaveComponents,
  type ComponentDraft,
  componentDrafts,
  duplicateCodes,
  newComponentKey,
  rowProblems,
  toComponentRequests,
  WEIGHT_TOTAL,
  weightSum,
} from '../score-components';
import type { ScoreComponentScope, ScoreComponentSet } from '../types';

const SCOPES = Object.keys(SCORE_SCOPE_LABEL) as ScoreComponentScope[];

/**
 * Ma trận điểm của khung Hội đồng bảo vệ — FR-FWK-01 [v1.1]. Thay cả bộ mỗi lần lưu; dòng Tổng
 * cập nhật khi gõ để PM thấy ngay vì sao chưa lưu được (tổng trọng số phải đúng 100).
 */
export function ScoreComponentsEditor({ set }: { set: ScoreComponentSet }) {
  const save = useReplaceScoreComponents(set.frameworkId);
  const [rows, setRows] = useState<ComponentDraft[]>(() => componentDrafts(set.components));
  const editable = set.isEditable;
  const update = (i: number, patch: Partial<ComponentDraft>) =>
    setRows(rows.map((r, j) => (j === i ? { ...r, ...patch } : r)));

  const sum = weightSum(rows);
  const dup = duplicateCodes(rows);
  const sumWrong = rows.length > 0 && sum !== WEIGHT_TOTAL;
  const err = (i: number, name: string) => fieldError(save.error, `components[${i}].${name}`);

  return (
    <div className="flex flex-col gap-4">
      {rows.length === 0 && (
        <p className="text-muted-foreground text-sm">
          Chưa có thành phần điểm nào. Khung Hội đồng bảo vệ cần ít nhất một thành phần, tổng trọng
          số 100, mới publish được.
        </p>
      )}
      <fieldset disabled={!editable} className="min-w-0">
        <ol
          className="record-scroll divide-border border-border divide-y border-y empty:hidden"
          aria-label="Thành phần điểm"
          tabIndex={0}
        >
          {rows.map((r, i) => {
            const problems = rowProblems(r);
            return (
              <li key={r.key} className="space-y-3 py-3">
                <div className="fwk-score-fields grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
                  <Field label="Mã" error={err(i, 'code')}>
                    {(a) => (
                      <Input
                        {...a}
                        required
                        maxLength={20}
                        spellCheck={false}
                        value={r.code}
                        onChange={(e) => update(i, { code: e.target.value })}
                        className="figures h-9"
                      />
                    )}
                  </Field>
                  <Field label="Tên" error={err(i, 'name')}>
                    {(a) => (
                      <Input
                        {...a}
                        required
                        maxLength={200}
                        value={r.name}
                        onChange={(e) => update(i, { name: e.target.value })}
                        className="h-9"
                      />
                    )}
                  </Field>
                  <Field label="Điểm tối đa" error={err(i, 'maxScore')}>
                    {(a) => (
                      <Input
                        {...a}
                        type="number"
                        step="any"
                        min={0}
                        inputMode="decimal"
                        required
                        value={r.maxScore}
                        onChange={(e) => update(i, { maxScore: e.target.value })}
                        className="figures h-9 text-right"
                      />
                    )}
                  </Field>
                  <Field label="Trọng số %" error={err(i, 'weightPercent')}>
                    {(a) => (
                      <Input
                        {...a}
                        type="number"
                        step="any"
                        min={0}
                        max={WEIGHT_TOTAL}
                        inputMode="decimal"
                        required
                        value={r.weightPercent}
                        onChange={(e) => update(i, { weightPercent: e.target.value })}
                        className="figures h-9 text-right"
                      />
                    )}
                  </Field>
                  <Field label="Phạm vi chấm">
                    {(a) => (
                      <Select
                        {...a}
                        value={r.scoreScope}
                        onChange={(e) =>
                          update(i, { scoreScope: e.target.value as ScoreComponentScope })
                        }
                      >
                        {SCOPES.map((s) => (
                          <option key={s} value={s}>
                            {SCORE_SCOPE_LABEL[s]}
                          </option>
                        ))}
                      </Select>
                    )}
                  </Field>
                  <Field label="Điểm sàn" error={err(i, 'passFloor')}>
                    {(a) => (
                      <Input
                        {...a}
                        type="number"
                        step="any"
                        min={0}
                        max={r.maxScore || undefined}
                        inputMode="decimal"
                        value={r.passFloor}
                        onChange={(e) => update(i, { passFloor: e.target.value })}
                        className="figures h-9 text-right"
                      />
                    )}
                  </Field>
                  {editable && (
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon-lg"
                      title={`Bỏ thành phần dòng ${i + 1}`}
                      onClick={() => setRows(rows.filter((_, j) => j !== i))}
                      className="text-destructive hover:text-destructive/80 justify-self-start hover:bg-transparent dark:hover:bg-transparent"
                    >
                      <Trash2 aria-hidden="true" />
                      <span className="sr-only">Bỏ thành phần dòng {i + 1}</span>
                    </Button>
                  )}
                </div>
                <Field label="Hướng dẫn chấm" hint="Tuỳ chọn, tối đa 1000 ký tự">
                  {(a) => (
                    <Textarea
                      {...a}
                      rows={2}
                      maxLength={1000}
                      value={r.description}
                      onChange={(e) => update(i, { description: e.target.value })}
                    />
                  )}
                </Field>
                {problems.length > 0 && editable && (
                  <p className="text-muted-foreground text-xs">
                    Chưa hợp lệ: {problems.join('; ')}.
                  </p>
                )}
              </li>
            );
          })}
        </ol>
      </fieldset>

      <dl className="flex flex-wrap items-baseline justify-between gap-x-6 gap-y-1 text-sm">
        <div className="flex items-baseline gap-2">
          <dt className="text-muted-foreground">Tổng trọng số</dt>
          <dd className={cn('figures font-semibold', sumWrong && 'text-destructive')}>
            {formatCount(sum)} / {WEIGHT_TOTAL}
          </dd>
        </div>
        <div className="flex items-baseline gap-2">
          <dt className="text-muted-foreground">Ngưỡng điểm tổng để Đạt</dt>
          <dd className="figures">
            {set.passScoreThreshold ?? <Missing>Chưa đặt — sửa ở Thông tin khung</Missing>}
          </dd>
        </div>
      </dl>
      {sumWrong && (
        <p className="text-destructive text-xs">Tổng phải bằng {WEIGHT_TOTAL} mới lưu được.</p>
      )}
      {dup.length > 0 && <p className="text-destructive text-xs">Mã bị trùng: {dup.join(', ')}.</p>}
      {save.error && <ProblemNotice flash error={save.error} messages={FWK_MESSAGES} />}

      {editable && (
        <div className="flex flex-wrap items-center gap-2">
          <Button
            type="button"
            variant="create"
            onClick={() =>
              setRows([
                ...rows,
                {
                  key: newComponentKey(),
                  code: '',
                  name: '',
                  description: '',
                  maxScore: '',
                  weightPercent: '',
                  scoreScope: 'Team',
                  passFloor: '',
                },
              ])
            }
          >
            <Plus aria-hidden="true" />
            Thêm thành phần
          </Button>
          <Button
            type="button"
            variant="default"
            disabled={!canSaveComponents(rows) || save.isPending}
            onClick={() => void save.mutateAsync(toComponentRequests(rows)).catch(() => undefined)}
          >
            Lưu ma trận điểm
          </Button>
          {save.isSuccess && !save.isPending && <ActionSuccess>Đã lưu.</ActionSuccess>}
        </div>
      )}
    </div>
  );
}
