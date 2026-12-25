import { Trash2 } from 'lucide-react';
import { type FormEvent, type ReactNode, useEffect, useRef, useState } from 'react';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Note } from '@/components/common/DataList';
import { Checkbox, Field, Select, Textarea } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ApiError } from '@/lib/problem-details';

import {
  useCreateClaim,
  useDeleteClaim,
  useReplaceClaimSources,
  useUpdateClaim,
} from '../api/fwk-api';
import {
  categoryFor,
  checkKeySuggestions,
  type ClaimDraft,
  claimDraft,
  fieldError,
  knownCheckKeysOf,
  sourceDrafts,
  toClaimRequest,
  toSourceRequests,
} from '../claim-form';
import {
  CEILING_LABEL,
  CLAIM_CATEGORY_LABEL,
  COMPARATOR_LABEL,
  CONSEQUENCE_LABEL,
  FWK_MESSAGES,
  SCOPE_LABEL,
  VALUE_TYPE_LABEL,
} from '../labels';
import type {
  CeilingOutcome,
  Claim,
  ClaimCategory,
  ClaimComparator,
  ClaimConsequenceScope,
  ClaimScope,
  ClaimValueType,
  Framework,
} from '../types';
import { SourcesEditor } from './SourcesEditor';
import { StandardRefsEditor } from './StandardRefsEditor';

const VALUE_TYPES = Object.keys(VALUE_TYPE_LABEL) as ClaimValueType[];
const CATEGORIES = Object.keys(CLAIM_CATEGORY_LABEL) as ClaimCategory[];
const SCOPES = Object.keys(SCOPE_LABEL) as ClaimScope[];
const CONSEQUENCES = Object.keys(CONSEQUENCE_LABEL) as ClaimConsequenceScope[];
const COMPARATORS = Object.keys(COMPARATOR_LABEL) as ClaimComparator[];
const CEILINGS = Object.keys(CEILING_LABEL) as CeilingOutcome[];

function Block({ title, children }: { title: string; children: ReactNode }) {
  return (
    // Kẻ tóc ngăn các khối của một nhận định; khối đầu tiên của mỗi nhóm anh em không cần kẻ.
    <div className="border-border space-y-4 border-t pt-6 first:border-t-0 first:pt-0">
      <h3 className="text-base font-semibold tracking-tight">{title}</h3>
      {children}
    </div>
  );
}

function CeilingSelect({
  label,
  value,
  onChange,
}: {
  label: string;
  value: CeilingOutcome | '';
  onChange: (value: CeilingOutcome | '') => void;
}) {
  return (
    <Field label={label} hint="Kết luận tốt nhất còn được phép">
      {(a) => (
        <Select
          {...a}
          value={value}
          onChange={(e) => onChange(e.target.value as CeilingOutcome | '')}
        >
          <option value="">Không đặt</option>
          {CEILINGS.map((c) => (
            <option key={c} value={c}>
              {CEILING_LABEL[c]}
            </option>
          ))}
        </Select>
      )}
    </Field>
  );
}

/** "Chưa lưu" / "Đã lưu." cạnh nút lưu của một khối. */
function SaveState({ dirty, saved }: { dirty: boolean; saved: boolean }) {
  if (!dirty) return saved ? <ActionSuccess>Đã lưu.</ActionSuccess> : null;
  return (
    <span role="status" className="text-muted-foreground text-xs">
      Chưa lưu
    </span>
  );
}

const same = (a: unknown, b: unknown) => JSON.stringify(a) === JSON.stringify(b);

/**
 * Thêm / sửa một nhận định — FR-FWK-01, 02, 03. Định nghĩa, nguồn và neo tiêu chuẩn là ba lần
 * lưu riêng vì API tách ba endpoint: sửa một ngưỡng không được vô tình xoá cả tập nguồn. Chỉ khi
 * tạo mới thì nguồn đi cùng định nghĩa. `onDirtyChange` báo lên trang còn thay đổi chưa lưu để
 * trang chặn việc rời đi.
 */
export function ClaimEditor({
  framework,
  claim,
  onClose,
  onCreated,
  onDirtyChange,
}: {
  framework: Framework;
  claim?: Claim;
  onClose: () => void;
  onCreated?: (code: string) => void;
  onDirtyChange?: (dirty: boolean) => void;
}) {
  const editable = framework.isEditable;
  const create = useCreateClaim(framework.id);
  const update = useUpdateClaim(claim?.id ?? 0);
  const saveSources = useReplaceClaimSources(claim?.id ?? 0);
  const remove = useDeleteClaim();
  const definition = claim ? update : create;

  const [draft, setDraft] = useState<ClaimDraft>(() => claimDraft(claim));
  const [sources, setSources] = useState(() => sourceDrafts(claim?.sources));
  const [knownKeys, setKnownKeys] = useState<string[]>([]);
  // Dạng hàm: hai thay đổi liên tiếp trong cùng một lượt vẽ (đổi kiểu giá trị kéo theo loại) không đè nhau.
  const set = (patch: Partial<ClaimDraft>) => setDraft((d) => ({ ...d, ...patch }));
  // Mã và nội dung chỉ toàn khoảng trắng qua được `required` nhưng bị trim thành rỗng: chặn tại chỗ
  // thay vì chờ server từ chối rồi mới báo.
  const [blank, setBlank] = useState<'code' | 'title' | null>(null);

  // So sau khi chuẩn hoá thành body gửi đi, nên ô bỏ trống / khoảng trắng thừa không tính là sửa.
  const ceilingsOn = framework.allowsClaimCeilings;
  const definitionDirty = !same(
    toClaimRequest(draft, ceilingsOn),
    toClaimRequest(claimDraft(claim), ceilingsOn),
  );
  const sourcesDirty = !same(
    toSourceRequests(sources, draft.valueType),
    toSourceRequests(sourceDrafts(claim?.sources), draft.valueType),
  );
  const dirty = editable && (definitionDirty || sourcesDirty);
  const unsaved = claim
    ? [definitionDirty && 'định nghĩa', sourcesDirty && 'nguồn'].filter(Boolean).join(' và ')
    : 'nhận định mới';

  // Giữ callback trong ref: trang truyền một hàm mới mỗi lần vẽ, đưa nó vào deps sẽ báo lại liên tục.
  const report = useRef(onDirtyChange);
  useEffect(() => {
    report.current = onDirtyChange;
  });
  useEffect(() => {
    report.current?.(dirty);
  }, [dirty]);
  useEffect(() => () => report.current?.(false), []);

  /** Rời editor có chủ đích (đã lưu, đã xoá, đã bỏ thay đổi) — trang không chặn nữa. */
  const leave = (then: () => void) => {
    report.current?.(false);
    then();
  };

  const level = draft.valueType === 'Level';
  const suggestions = checkKeySuggestions(
    [...framework.claims.flatMap((c) => c.sources.map((s) => s.checkKey ?? '')), ...knownKeys],
    draft.scope,
  );
  const rememberKnownKeys = (error: unknown) => {
    const keys = knownCheckKeysOf(error);
    if (keys) setKnownKeys(keys);
  };

  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    if (definition.isPending) return;
    const blankField = !draft.code.trim() ? 'code' : !draft.title.trim() ? 'title' : null;
    setBlank(blankField);
    if (blankField) return;
    const body = toClaimRequest(draft, framework.allowsClaimCeilings);
    if (claim) {
      void update.mutateAsync(body).catch(() => undefined);
      return;
    }
    void create
      .mutateAsync({ ...body, sources: toSourceRequests(sources, draft.valueType) })
      .then((c) => leave(() => onCreated?.(c.code)), rememberKnownKeys);
  };

  const err = (name: string) => fieldError(definition.error, name);
  const codeTaken =
    definition.error instanceof ApiError && definition.error.code === 'CLAIM_CODE_TAKEN'
      ? FWK_MESSAGES.CLAIM_CODE_TAKEN
      : undefined;

  return (
    <div className="border-border flex flex-col gap-6 rounded-md border p-4">
      <fieldset disabled={!editable} className="min-w-0 space-y-8">
        <form onSubmit={submit} className="space-y-4">
          <Block title={claim ? `Định nghĩa của ${claim.code}` : 'Nhận định mới'}>
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-4">
              <Field
                label="Mã"
                hint="Duy nhất trong khung, ví dụ TC3, R1-04"
                error={
                  codeTaken ?? err('code') ?? (blank === 'code' ? 'Nhập mã nhận định.' : undefined)
                }
              >
                {(a) => (
                  <Input
                    {...a}
                    required
                    maxLength={20}
                    pattern="[A-Za-z0-9][A-Za-z0-9.\-]*"
                    spellCheck={false}
                    value={draft.code}
                    onChange={(e) => set({ code: e.target.value })}
                    className="figures h-9"
                  />
                )}
              </Field>
              <Field
                label="Nội dung nhận định"
                error={err('title') ?? (blank === 'title' ? 'Nhập nội dung nhận định.' : undefined)}
                className="sm:col-span-1 lg:col-span-3"
              >
                {(a) => (
                  <Textarea
                    {...a}
                    rows={2}
                    required
                    maxLength={300}
                    value={draft.title}
                    onChange={(e) => set({ title: e.target.value })}
                  />
                )}
              </Field>
              <Field label="Kiểu giá trị">
                {(a) => (
                  <Select
                    {...a}
                    value={draft.valueType}
                    onChange={(e) => {
                      const valueType = e.target.value as ClaimValueType;
                      set({ valueType, category: categoryFor(valueType) });
                    }}
                  >
                    {VALUE_TYPES.map((v) => (
                      <option key={v} value={v}>
                        {VALUE_TYPE_LABEL[v]}
                      </option>
                    ))}
                  </Select>
                )}
              </Field>
              <Field label="Loại" hint="Mặc định theo kiểu giá trị">
                {(a) => (
                  <Select
                    {...a}
                    value={draft.category}
                    onChange={(e) => set({ category: e.target.value as ClaimCategory })}
                  >
                    {CATEGORIES.map((c) => (
                      <option key={c} value={c}>
                        {CLAIM_CATEGORY_LABEL[c]}
                      </option>
                    ))}
                  </Select>
                )}
              </Field>
              <Field label="Đánh giá ở" hint="Chấm cho cả nhóm hay cho từng sinh viên">
                {(a) => (
                  <Select
                    {...a}
                    value={draft.scope}
                    onChange={(e) => set({ scope: e.target.value as ClaimScope })}
                  >
                    {SCOPES.map((s) => (
                      <option key={s} value={s}>
                        {SCOPE_LABEL[s]}
                      </option>
                    ))}
                  </Select>
                )}
              </Field>
              <Field label="Trần áp lên" hint="Không đạt thì ai chịu hệ quả — khác với ô bên trái">
                {(a) => (
                  <Select
                    {...a}
                    value={draft.consequenceScope}
                    onChange={(e) =>
                      set({ consequenceScope: e.target.value as ClaimConsequenceScope })
                    }
                  >
                    {CONSEQUENCES.map((c) => (
                      <option key={c} value={c}>
                        {CONSEQUENCE_LABEL[c]}
                      </option>
                    ))}
                  </Select>
                )}
              </Field>
              {!level && (
                <>
                  <Field label="Toán tử" error={err('comparator')}>
                    {(a) => (
                      <Select
                        {...a}
                        value={draft.comparator}
                        onChange={(e) =>
                          set({ comparator: e.target.value as ClaimComparator | '' })
                        }
                      >
                        <option value="">Chưa chọn</option>
                        {COMPARATORS.map((c) => (
                          <option key={c} value={c}>
                            {COMPARATOR_LABEL[c]}
                          </option>
                        ))}
                      </Select>
                    )}
                  </Field>
                  <Field
                    label="Ngưỡng"
                    hint="Để trống = chưa chốt, khung chưa publish được"
                    error={err('threshold')}
                  >
                    {(a) => (
                      <Input
                        {...a}
                        type="number"
                        step="any"
                        inputMode="decimal"
                        value={draft.threshold}
                        onChange={(e) => set({ threshold: e.target.value })}
                        className="figures h-9"
                      />
                    )}
                  </Field>
                </>
              )}
              <Field
                label="Dung sai"
                hint="Chênh lệch tối đa giữa các nguồn vẫn tính là đồng thuận"
                error={err('tolerance')}
              >
                {(a) => (
                  <Input
                    {...a}
                    type="number"
                    step="any"
                    min={0}
                    inputMode="decimal"
                    value={draft.tolerance}
                    onChange={(e) => set({ tolerance: e.target.value })}
                    className="figures h-9"
                  />
                )}
              </Field>
              <Field
                label="Thứ tự hiển thị"
                hint="Để trống = xếp cuối khung"
                error={err('sortOrder')}
              >
                {(a) => (
                  <Input
                    {...a}
                    type="number"
                    min={0}
                    step={1}
                    value={draft.sortOrder}
                    onChange={(e) => set({ sortOrder: e.target.value })}
                    className="figures h-9"
                  />
                )}
              </Field>
              <Field
                label="Mô tả"
                hint="Giải thích thêm, kể cả cảnh báo ngưỡng chưa chốt"
                className="sm:col-span-2"
              >
                {(a) => (
                  <Textarea
                    {...a}
                    value={draft.description}
                    onChange={(e) => set({ description: e.target.value })}
                  />
                )}
              </Field>
              <Field
                label="Hướng dẫn cho nhóm"
                hint="Nhóm cần chuẩn bị gì — hiện trên màn hình ghi nhận"
                className="sm:col-span-2"
              >
                {(a) => (
                  <Textarea
                    {...a}
                    value={draft.guidanceForTeams}
                    onChange={(e) => set({ guidanceForTeams: e.target.value })}
                  />
                )}
              </Field>
            </div>
          </Block>

          {framework.allowsClaimCeilings && (
            <Block title="Mức trần">
              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-4">
                <Checkbox
                  label="Tiêu chí trọng yếu"
                  checked={draft.isCritical}
                  onChange={(e) => set({ isCritical: e.target.checked })}
                  className="sm:col-span-2 lg:col-span-4"
                />
                {level ? (
                  <>
                    <CeilingSelect
                      label="Khi Cần sửa"
                      value={draft.ceilingOnNeedsRevision}
                      onChange={(v) => set({ ceilingOnNeedsRevision: v })}
                    />
                    <CeilingSelect
                      label="Khi Không đạt"
                      value={draft.ceilingOnFail}
                      onChange={(v) => set({ ceilingOnFail: v })}
                    />
                  </>
                ) : (
                  <CeilingSelect
                    label="Khi không đạt ngưỡng"
                    value={draft.ceilingOnNotMet}
                    onChange={(v) => set({ ceilingOnNotMet: v })}
                  />
                )}
              </div>
            </Block>
          )}

          {!claim && (
            <Block title="Nguồn bằng chứng">
              <SourcesEditor
                drafts={sources}
                onChange={setSources}
                valueType={draft.valueType}
                scope={draft.scope}
                suggestions={suggestions}
              />
            </Block>
          )}

          {definition.error && !codeTaken && (
            <ProblemNotice flash error={definition.error} messages={FWK_MESSAGES} />
          )}
          {editable && (
            <div className="flex flex-wrap items-center gap-2">
              <Button
                type="submit"
                variant={claim ? 'default' : 'create'}
                disabled={definition.isPending || (!!claim && !definitionDirty)}
              >
                {claim ? 'Lưu định nghĩa' : 'Thêm nhận định'}
              </Button>
              {claim && (
                <SaveState dirty={definitionDirty} saved={update.isSuccess && !update.isPending} />
              )}
            </div>
          )}
        </form>

        {claim && (
          <Block title="Nguồn bằng chứng">
            <SourcesEditor
              drafts={sources}
              onChange={setSources}
              valueType={draft.valueType}
              scope={draft.scope}
              suggestions={suggestions}
            />
            {saveSources.error && (
              <ProblemNotice flash error={saveSources.error} messages={FWK_MESSAGES} />
            )}
            {editable && (
              <div className="flex flex-wrap items-center gap-2">
                <Button
                  type="button"
                  variant="default"
                  disabled={saveSources.isPending || !sourcesDirty}
                  onClick={() =>
                    void saveSources
                      .mutateAsync(toSourceRequests(sources, claim.valueType))
                      .catch(rememberKnownKeys)
                  }
                >
                  Lưu nguồn
                </Button>
                <SaveState
                  dirty={sourcesDirty}
                  saved={saveSources.isSuccess && !saveSources.isPending}
                />
              </div>
            )}
          </Block>
        )}

        {claim ? (
          <Block title="Neo tiêu chuẩn">
            <StandardRefsEditor claim={claim} editable={editable} />
          </Block>
        ) : (
          <Note>Lưu nhận định trước, rồi thêm neo tiêu chuẩn.</Note>
        )}
      </fieldset>

      <div className="border-border flex flex-wrap items-start gap-2 border-t pt-4">
        {dirty ? (
          <InlineConfirm
            variant="destructive"
            label="Đóng"
            confirmLabel="Bỏ thay đổi và đóng"
            consequence={`Còn ${unsaved} chưa lưu. Đóng bây giờ sẽ bỏ các thay đổi đó.`}
            onConfirm={() => leave(onClose)}
          />
        ) : (
          <Button type="button" variant="outline" onClick={onClose}>
            Đóng
          </Button>
        )}
        {claim && editable && (
          <InlineConfirm
            variant="destructive"
            label={
              <>
                <Trash2 aria-hidden="true" />
                Xoá nhận định
              </>
            }
            confirmLabel={`Xoá ${claim.code}`}
            consequence={`Xoá ${claim.code} cùng toàn bộ nguồn và neo tiêu chuẩn của nó. Chỉ làm được khi khung còn Nháp.`}
            pending={remove.isPending}
            disabled={update.isPending || saveSources.isPending}
            onConfirm={() => remove.mutateAsync(claim.id).then(() => leave(onClose))}
            className="ml-auto"
          />
        )}
      </div>
      {remove.error && <ProblemNotice flash error={remove.error} messages={FWK_MESSAGES} />}
    </div>
  );
}
