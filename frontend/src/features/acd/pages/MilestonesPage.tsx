import { CopyPlus, Plus, TriangleAlert } from 'lucide-react';
import { type FormEvent, useState } from 'react';
import { Link, useNavigate } from 'react-router';

import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Field, Select } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import { formText } from '@/lib/utils';
import type { MilestoneType } from '@/types/auth';

import { useClonePreview, useCloneRounds, useCreateRound, useRounds } from '../api/acd-api';
import { TermPicker } from '../components/TermPicker';
import { useSelectedTerm } from '../hooks/useSelectedTerm';
import {
  MILESTONE_TYPE_LABEL,
  OUTCOME_MODE_LABEL,
  ROUND_MESSAGES,
  ROUND_STATUS_LABEL,
} from '../labels';
import type { FrameworkStrategy, Round, Term } from '../types';

const TYPES = Object.keys(MILESTONE_TYPE_LABEL) as MilestoneType[];

function AddRound({
  termId,
  rounds,
  onCancel,
}: {
  termId: number;
  rounds: Round[];
  onCancel: () => void;
}) {
  const create = useCreateRound(termId);
  const navigate = useNavigate();
  const [type, setType] = useState<MilestoneType>('ScopeReview');
  const second = type === 'SecondDefense';
  const sources = rounds.filter((r) => r.outcomeMode !== 'None');
  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    void create
      .mutateAsync({
        milestoneType: type,
        name: formText(f, 'name'),
        sequence: Number(f.get('sequence')),
        frameworkId: second ? undefined : Number(f.get('frameworkId')) || undefined,
        sourceRoundId: second ? Number(f.get('sourceRoundId')) || undefined : undefined,
      })
      .then(
        (r) => navigate(ROUTES.pmMilestone(r.id)),
        () => undefined,
      );
  };
  return (
    <form
      onSubmit={submit}
      className="border-border mb-10 max-w-3xl space-y-4 rounded-md border p-4"
    >
      <p className="text-sm font-medium">
        Mốc mới — các tham số khác nhận mặc định của loại mốc, sửa sau ở màn cấu hình.
      </p>
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <Field label="Loại mốc" hint="Không đổi được sau khi tạo">
          {(a) => (
            <Select {...a} value={type} onChange={(e) => setType(e.target.value as MilestoneType)}>
              {TYPES.map((t) => (
                <option key={t} value={t}>
                  {MILESTONE_TYPE_LABEL[t]}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Tên mốc" hint='Ví dụ "Review 1"'>
          {(a) => <Input {...a} name="name" required maxLength={100} className="h-9" />}
        </Field>
        <Field label="Thứ tự trong chuỗi">
          {(a) => (
            <Input
              {...a}
              name="sequence"
              type="number"
              min={1}
              required
              defaultValue={Math.max(0, ...rounds.map((r) => r.sequence)) + 1}
              className="figures h-9"
            />
          )}
        </Field>
        {second ? (
          <Field
            label="Mốc nguồn"
            hint="Mốc cùng kỳ có ra kết quả; hạng mục chưa đạt chuyển sang lần 2"
          >
            {(a) => (
              <Select {...a} name="sourceRoundId" required>
                <option value="">Chọn mốc nguồn</option>
                {sources.map((r) => (
                  <option key={r.id} value={r.id}>
                    {r.sequence} · {r.name}
                  </option>
                ))}
              </Select>
            )}
          </Field>
        ) : (
          <Field
            label="ID khung đánh giá"
            hint="Khung Published cùng loại mốc. Màn Khung đánh giá (FWK) chưa có — hỏi người quản trị khung để lấy ID."
          >
            {(a) => (
              <Input
                {...a}
                name="frameworkId"
                type="number"
                min={1}
                required
                className="figures h-9"
              />
            )}
          </Field>
        )}
      </div>
      {create.error && <ProblemNotice error={create.error} messages={ROUND_MESSAGES} />}
      <div className="flex gap-2">
        <Button type="submit" disabled={create.isPending} className="h-9 px-3">
          Thêm mốc
        </Button>
        <Button type="button" variant="outline" onClick={onCancel} className="h-9 px-3">
          Huỷ
        </Button>
      </div>
    </form>
  );
}

/** FR-ACD-09 · Clone chuỗi mốc từ một kỳ khác sang kỳ đang trống mốc. */
function CloneChain({ target, terms }: { target: Term; terms: Term[] }) {
  const sources = terms.filter((t) => t.id !== target.id && t.roundCount > 0);
  const [sourceId, setSourceId] = useState<number | null>(sources[0]?.id ?? null);
  const [strategy, setStrategy] = useState<FrameworkStrategy>('KeepVersion');
  const preview = useClonePreview(target.id, sourceId, strategy);
  const clone = useCloneRounds(target.id);

  if (sources.length === 0) {
    return (
      <p className="text-muted-foreground text-sm">
        Chưa có kỳ nào khác có chuỗi mốc để clone. Thêm mốc bằng tay.
      </p>
    );
  }
  return (
    <div className="space-y-4">
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <Field label="Clone từ kỳ">
          {(a) => (
            <Select
              {...a}
              value={sourceId ?? ''}
              onChange={(e) => setSourceId(Number(e.target.value))}
            >
              {sources.map((t) => (
                <option key={t.id} value={t.id}>
                  {t.code} · {t.name} · {t.roundCount} mốc
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Phiên bản khung đánh giá">
          {(a) => (
            <Select
              {...a}
              value={strategy}
              onChange={(e) => setStrategy(e.target.value as FrameworkStrategy)}
            >
              <option value="KeepVersion">Giữ đúng phiên bản kỳ nguồn đang dùng</option>
              <option value="LatestPublished">Dùng phiên bản Published mới nhất</option>
            </Select>
          )}
        </Field>
      </div>
      <Loaded query={preview} rows={4}>
        {(p) => (
          <div className="space-y-4">
            {p.blockers.length > 0 && (
              <ul className="space-y-1 text-sm">
                {p.blockers.map((b) => (
                  <li key={b} className="text-destructive flex gap-2">
                    <TriangleAlert className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
                    {b}
                  </li>
                ))}
              </ul>
            )}
            <ol className="divide-border border-border divide-y border-y">
              {p.rounds.map((r) => (
                <li
                  key={r.sourceRoundId}
                  className="grid gap-x-4 py-2 text-sm sm:grid-cols-[2.5rem_minmax(0,1fr)_auto]"
                >
                  <span className="figures text-muted-foreground">{r.sequence}</span>
                  <span className="min-w-0">
                    <span className="font-medium">{r.name}</span>
                    <span className="text-muted-foreground">
                      {' '}
                      · {MILESTONE_TYPE_LABEL[r.milestoneType]} ·{' '}
                      {OUTCOME_MODE_LABEL[r.outcomeMode]}
                    </span>
                    {r.mappedSourceRoundSequence !== null && (
                      <span className="text-muted-foreground">
                        {' '}
                        · nguồn: mốc {r.mappedSourceRoundSequence}
                      </span>
                    )}
                  </span>
                  <span className="figures text-xs">
                    {r.framework ? (
                      <>
                        {r.framework.code} v{r.framework.version}{' '}
                        {r.framework.changedFromSource && (
                          <StatusTag tone="strong">khác kỳ nguồn</StatusTag>
                        )}
                      </>
                    ) : (
                      <Missing>không dùng khung</Missing>
                    )}
                  </span>
                </li>
              ))}
            </ol>
            {clone.error && (
              <ProblemNotice
                error={clone.error}
                messages={{
                  TARGET_TERM_HAS_ROUNDS: 'Kỳ đích đã có mốc.',
                  SOURCE_TERM_HAS_NO_ROUNDS: 'Kỳ nguồn không có mốc nào.',
                  FRAMEWORK_NO_PUBLISHED_VERSION: 'Một khung không có phiên bản Published nào.',
                }}
              />
            )}
            <InlineConfirm
              variant="default"
              label={
                <>
                  <CopyPlus aria-hidden="true" />
                  Clone {p.rounds.length} mốc sang {target.code}
                </>
              }
              confirmLabel="Clone chuỗi mốc"
              disabled={!p.canClone}
              consequence={
                <>
                  Mọi mốc mới ở trạng thái Nháp.{' '}
                  <span className="font-medium">Không được clone:</span>
                  <ul className="mt-1 list-disc space-y-0.5 pl-5">
                    {p.notCloned.map((n) => (
                      <li key={n}>{n}</li>
                    ))}
                  </ul>
                </>
              }
              pending={clone.isPending}
              onConfirm={() =>
                clone.mutateAsync({ sourceTermId: p.sourceTermId, frameworkStrategy: strategy })
              }
            />
          </div>
        )}
      </Loaded>
    </div>
  );
}

/** SCR-22 · Chuỗi mốc của kỳ — FR-ACD-04, FR-ACD-09. Mở một mốc để cấu hình và chuyển trạng thái (SCR-23). */
export default function MilestonesPage() {
  const { terms, term, setTerm } = useSelectedTerm();
  const rounds = useRounds(term?.id);
  const [adding, setAdding] = useState(false);

  return (
    <Page
      title="Chuỗi mốc"
      description="Các mốc đánh giá của kỳ theo thứ tự. Mỗi mốc gắn một khung đánh giá và đi qua vòng đời Nháp → Đăng ký slot → Xếp lịch → Nộp minh chứng → Đang đánh giá → Đã đóng."
      actions={
        <>
          {terms.data && <TermPicker terms={terms.data} term={term} onChange={setTerm} />}
          {term && (
            <Button
              type="button"
              variant="outline"
              aria-expanded={adding}
              onClick={() => setAdding(!adding)}
              className="h-9 px-3"
            >
              <Plus aria-hidden="true" />
              Thêm mốc
            </Button>
          )}
        </>
      }
    >
      {!term ? (
        <Loaded query={terms}>
          {() => <p className="text-muted-foreground text-sm">Chưa có kỳ nào.</p>}
        </Loaded>
      ) : (
        <Loaded query={rounds} rows={5}>
          {(list) => (
            <>
              {adding && (
                <AddRound termId={term.id} rounds={list} onCancel={() => setAdding(false)} />
              )}
              <div className="grid grid-cols-1 gap-x-10 gap-y-12 xl:grid-cols-12">
                <Section
                  id="chain"
                  title={`Chuỗi mốc ${term.code}`}
                  aside={`${list.length} mốc`}
                  className={list.length ? 'xl:col-span-12' : 'xl:col-span-6'}
                >
                  {list.length === 0 ? (
                    <Note>
                      Kỳ này chưa có mốc nào. Clone chuỗi mốc của một kỳ trước, hoặc thêm từng mốc.
                    </Note>
                  ) : (
                    <ol className="divide-border border-border divide-y border-y">
                      {list.map((r) => (
                        <li
                          key={r.id}
                          className="grid gap-x-6 gap-y-1 py-3 text-sm md:grid-cols-[2.5rem_minmax(0,1.2fr)_minmax(0,1fr)_auto] md:items-center"
                        >
                          <span className="figures text-muted-foreground text-base font-semibold">
                            {r.sequence}
                          </span>
                          <span className="min-w-0">
                            <Link
                              to={ROUTES.pmMilestone(r.id)}
                              className="font-medium underline-offset-2 hover:underline"
                            >
                              {r.name}
                            </Link>
                            <span className="text-muted-foreground block text-xs">
                              {MILESTONE_TYPE_LABEL[r.milestoneType]} ·{' '}
                              {OUTCOME_MODE_LABEL[r.outcomeMode]}
                            </span>
                          </span>
                          <span className="figures min-w-0 truncate text-xs">
                            {r.framework ? (
                              `${r.framework.code} v${r.framework.version}`
                            ) : (
                              <Missing>dùng kết quả của mốc nguồn</Missing>
                            )}
                          </span>
                          <StatusTag
                            tone={
                              r.status === 'Draft' || r.status === 'Closed' ? 'neutral' : 'strong'
                            }
                          >
                            {ROUND_STATUS_LABEL[r.status]}
                          </StatusTag>
                        </li>
                      ))}
                    </ol>
                  )}
                </Section>
                {list.length === 0 && terms.data && (
                  <Section id="clone" title="Clone từ kỳ trước" className="xl:col-span-6">
                    <CloneChain target={term} terms={terms.data} />
                  </Section>
                )}
              </div>
            </>
          )}
        </Loaded>
      )}
    </Page>
  );
}
