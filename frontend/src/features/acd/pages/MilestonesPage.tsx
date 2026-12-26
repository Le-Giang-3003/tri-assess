import {
  ChartNoAxesColumn,
  Check,
  CopyPlus,
  CornerDownRight,
  Plus,
  Trash2,
  TriangleAlert,
  Waypoints,
} from 'lucide-react';
import { type FormEvent, useState } from 'react';
import { Link, useNavigate } from 'react-router';

import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Field, Select } from '@/components/common/Field';
import { Hint } from '@/components/common/Hint';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { SelectAllCheckbox } from '@/components/common/SelectAllCheckbox';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import { useCarryOverCandidates } from '@/features/tri/api/tri-api';
import { cn, formText } from '@/lib/utils';
import type { MilestoneType } from '@/types/auth';

import {
  useClonePreview,
  useCloneRounds,
  useCreateRound,
  useDeleteRounds,
  useRounds,
} from '../api/acd-api';
import { FrameworkSelect } from '../components/FrameworkSelect';
import { TermPicker } from '../components/TermPicker';
import { useSelectedTerm } from '../hooks/useSelectedTerm';
import {
  MILESTONE_TYPE_LABEL,
  OUTCOME_MODE_LABEL,
  ROUND_MESSAGES,
  ROUND_STATUS_LABEL,
  ROUND_STATUSES,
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
          <FrameworkSelect key={type} milestoneType={type} required />
        )}
      </div>
      {create.error && <ProblemNotice flash error={create.error} messages={ROUND_MESSAGES} />}
      <div className="flex gap-2">
        <Button variant="create" type="submit" disabled={create.isPending}>
          Thêm mốc
        </Button>
        <Button type="button" variant="outline" onClick={onCancel}>
          Huỷ
        </Button>
      </div>
    </form>
  );
}

/** FR-ACD-09 · Clone chuỗi mốc từ một kỳ khác sang kỳ đang trống mốc. */
/**
 * Chuỗi mốc dạng dây chuyền (SCR-22): mỗi mốc là một nút trên đường dọc, nút nói mốc đang ở đâu
 * (nháp = vòng rỗng nét đứt, đang chạy = vòng đậm, đã đóng = chấm đặc). Mốc nhận kết quả từ mốc
 * nguồn (Council 2) có thêm dòng "nhận kết quả từ …" để thấy mối nối giữa hai mốc.
 */
function ChainTimeline({
  rounds,
  selecting,
  selectedIds,
  onToggle,
}: {
  rounds: Round[];
  selecting: boolean;
  selectedIds: number[];
  onToggle: (id: number) => void;
}) {
  const nameOf = new Map(rounds.map((r) => [r.id, r.name]));
  return (
    <ol className="stagger relative" aria-label="Chuỗi mốc của kỳ">
      {rounds.map((r, i) => {
        const at = ROUND_STATUSES.indexOf(r.status);
        const last = i === rounds.length - 1;
        const draft = r.status === 'Draft';
        const closed = r.status === 'Closed';
        const firstOpenBefore = rounds.slice(0, i).find((previous) => previous.status !== 'Closed');
        return (
          <li key={r.id} className="relative grid grid-cols-[2.5rem_minmax(0,1fr)] gap-x-4">
            <div className="relative flex justify-center">
              {!last && (
                <span
                  aria-hidden="true"
                  className={cn(
                    'flow-line absolute top-11 bottom-0',
                    closed ? 'done' : draft ? 'todo' : 'live',
                  )}
                />
              )}
              <span
                aria-hidden="true"
                className={cn(
                  'figures z-10 mt-1 grid size-9 shrink-0 place-items-center rounded-full border-2 text-sm font-semibold',
                  draft && 'border-border text-muted-foreground bg-surface border-dashed',
                  !draft && !closed && 'border-primary text-primary bg-surface flow-pulse',
                  closed && 'border-foreground bg-foreground text-surface',
                )}
              >
                {closed ? <Check className="size-4" /> : r.sequence}
              </span>
            </div>
            <div className={cn('min-w-0 pb-6', last && 'pb-0')}>
              <div className="border-border bg-surface rounded-xl border p-4">
                <div className="flex flex-wrap items-start justify-between gap-x-4 gap-y-2">
                  <div className="min-w-0">
                    <Link
                      to={ROUTES.pmMilestone(r.id)}
                      className="text-base font-semibold underline-offset-2 hover:underline"
                    >
                      {r.name}
                    </Link>
                    <p className="text-muted-foreground mt-0.5 text-xs">
                      {MILESTONE_TYPE_LABEL[r.milestoneType]} · {OUTCOME_MODE_LABEL[r.outcomeMode]}
                    </p>
                  </div>
                  <div className="flex flex-wrap items-center gap-2">
                    {selecting && draft && (
                      <label className="flex items-center gap-1.5 text-xs">
                        <input
                          type="checkbox"
                          checked={selectedIds.includes(r.id)}
                          onChange={() => onToggle(r.id)}
                          aria-label={`Chọn xóa mốc ${r.name}`}
                          className="accent-destructive size-4"
                        />
                        Chọn
                      </label>
                    )}
                    <StatusTag tone={draft ? 'neutral' : closed ? 'success' : 'info'}>
                      {ROUND_STATUS_LABEL[r.status]}
                    </StatusTag>
                    {firstOpenBefore && (
                      <Hint
                        icon={TriangleAlert}
                        tone={draft ? 'neutral' : 'warning'}
                        ariaLabel={
                          draft
                            ? `Chờ mốc ${firstOpenBefore.sequence} đóng trước khi mở`
                            : `Lệch thứ tự: mốc ${firstOpenBefore.sequence} chưa đóng`
                        }
                      >
                        {draft
                          ? `Chờ mốc ${firstOpenBefore.sequence} · ${firstOpenBefore.name} đóng trước khi mở.`
                          : `Lệch thứ tự: mốc ${firstOpenBefore.sequence} · ${firstOpenBefore.name} chưa đóng. Hãy đóng các mốc trước theo thứ tự; trạng thái đã lưu không tự thay đổi.`}
                      </Hint>
                    )}
                    {r.milestoneType === 'SecondDefense' && <CarryOverLink roundId={r.id} />}
                    {/* Mốc Nháp chưa có gì để theo dõi. */}
                    {!draft && (
                      <Button asChild size="sm" variant="outline">
                        <Link to={`${ROUTES.pmProgress}?round=${r.id}`}>
                          <ChartNoAxesColumn aria-hidden="true" />
                          Xem tiến độ
                          <span className="sr-only"> của {r.name}</span>
                        </Link>
                      </Button>
                    )}
                  </div>
                </div>

                <div className="mt-3 flex flex-wrap items-center justify-between gap-x-6 gap-y-2 text-xs">
                  <span className="figures min-w-0">
                    {r.framework ? (
                      <>
                        <span className="text-muted-foreground">Khung </span>
                        {r.framework.code} v{r.framework.version}
                      </>
                    ) : (
                      <Missing>dùng kết quả của mốc nguồn</Missing>
                    )}
                  </span>
                  <span
                    className="flex w-44 gap-0.5"
                    role="img"
                    aria-label={`Bậc ${at + 1}/${ROUND_STATUSES.length}: ${ROUND_STATUS_LABEL[r.status]}`}
                  >
                    {ROUND_STATUSES.map((st, k) => (
                      <span
                        key={st}
                        aria-hidden="true"
                        className={cn(
                          'line-draw h-1 flex-1 rounded-full',
                          k <= at ? 'bg-foreground' : 'bg-border',
                        )}
                      />
                    ))}
                  </span>
                </div>

                {r.sourceRoundId != null && (
                  <p className="text-muted-foreground border-border mt-3 flex items-center gap-1.5 border-t pt-3 text-xs">
                    <CornerDownRight className="size-3.5 shrink-0" aria-hidden="true" />
                    Nhận kết quả từ{' '}
                    <span className="text-foreground font-medium">
                      {nameOf.get(r.sourceRoundId) ?? `mốc #${r.sourceRoundId}`}
                    </span>
                  </p>
                )}
              </div>
            </div>
          </li>
        );
      })}
    </ol>
  );
}

/** Lối vào SCR-29 (FR-TRI-14), kèm số hạng mục đang chờ chuyển. */
function CarryOverLink({ roundId }: { roundId: number }) {
  const waiting = useCarryOverCandidates(roundId).data?.filter((c) => !c.alreadyTransferred).length;
  return (
    <Button asChild size="sm" variant={waiting ? 'default' : 'outline'}>
      <Link to={`${ROUTES.pmCarryOver}?round=${roundId}`}>
        <Waypoints aria-hidden="true" />
        Chuyển hạng mục{waiting ? ` (${waiting})` : ''}
      </Link>
    </Button>
  );
}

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
                          <StatusTag tone="warning">khác kỳ nguồn</StatusTag>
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
                flash
                error={clone.error}
                messages={{
                  TARGET_TERM_HAS_ROUNDS: 'Kỳ đích đã có mốc.',
                  SOURCE_TERM_HAS_NO_ROUNDS: 'Kỳ nguồn không có mốc nào.',
                  FRAMEWORK_NO_PUBLISHED_VERSION: 'Một khung không có phiên bản Published nào.',
                }}
              />
            )}
            <div className="flex flex-wrap items-center gap-2">
              <InlineConfirm
                variant="create"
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
              {p.blockers.length > 0 && (
                <Hint
                  icon={TriangleAlert}
                  tone="error"
                  ariaLabel={`${p.blockers.length} điều kiện chưa đạt để sao chép chuỗi mốc`}
                >
                  <ul className="list-inside list-disc space-y-1">
                    {p.blockers.map((blocker) => (
                      <li key={blocker}>{blocker}</li>
                    ))}
                  </ul>
                </Hint>
              )}
            </div>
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
  const [selecting, setSelecting] = useState(false);
  const [selectedIds, setSelectedIds] = useState<number[]>([]);
  const remove = useDeleteRounds(term?.id ?? 0);
  const changeTerm = (id: number) => {
    setTerm(id);
    setSelecting(false);
    setSelectedIds([]);
  };
  const toggleSelected = (id: number) =>
    setSelectedIds((current) =>
      current.includes(id) ? current.filter((selected) => selected !== id) : [...current, id],
    );

  return (
    <Page
      className="acd-workspace"
      title="Chuỗi mốc"
      description="Mốc sau chỉ mở khi mọi mốc trước trong cùng kỳ đã đóng. Các kỳ có thể diễn ra song song."
      actions={
        <>
          {terms.data && <TermPicker terms={terms.data} term={term} onChange={changeTerm} />}
          {term && !!rounds.data?.length && (
            <Button
              type="button"
              variant="outline"
              aria-pressed={selecting}
              onClick={() => {
                setSelecting((value) => !value);
                setSelectedIds([]);
                remove.reset();
              }}
            >
              <Trash2 aria-hidden="true" />
              {selecting ? 'Hủy chọn' : 'Xóa mốc'}
            </Button>
          )}
          {term && (
            <Button
              type="button"
              variant={adding ? 'outline' : 'create'}
              aria-expanded={adding}
              onClick={() => setAdding(!adding)}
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
                <AddRound
                  key={term.id}
                  termId={term.id}
                  rounds={list}
                  onCancel={() => setAdding(false)}
                />
              )}
              <div className="grid grid-cols-1 items-stretch gap-6 xl:grid-cols-12">
                <Section
                  id="chain"
                  title={`Chuỗi mốc ${term.code}`}
                  aside={`${list.length} mốc`}
                  className={list.length ? 'xl:col-span-12' : 'xl:col-span-6'}
                >
                  {selecting && (
                    <div className="mb-4 flex flex-wrap items-center gap-3">
                      <p className="text-muted-foreground text-xs">
                        {list.some((round) => round.status === 'Draft')
                          ? `Chọn mốc Nháp cần xóa (${selectedIds.length} đã chọn). Mốc đã mở hoặc đóng không thể xóa.`
                          : 'Kỳ này không còn mốc Nháp để xóa. Backend chỉ cho xóa mốc chưa mở.'}
                      </p>
                      <SelectAllCheckbox
                        total={list.filter((round) => round.status === 'Draft').length}
                        selected={selectedIds.length}
                        onSelectAll={() =>
                          setSelectedIds(
                            list
                              .filter((round) => round.status === 'Draft')
                              .map((round) => round.id),
                          )
                        }
                        onClear={() => setSelectedIds([])}
                      />
                      <InlineConfirm
                        variant="destructive"
                        label={`Xóa ${selectedIds.length} mốc`}
                        hold
                        confirmLabel="Giữ để xóa mốc đã chọn"
                        disabled={selectedIds.length === 0}
                        canConfirm={selectedIds.length > 0}
                        consequence={
                          <>
                            Xóa vĩnh viễn {selectedIds.length} mốc khỏi kỳ {term.code}:{' '}
                            {list
                              .filter((round) => selectedIds.includes(round.id))
                              .map((round) => round.name)
                              .join(', ')}
                            .
                          </>
                        }
                        pending={remove.isPending}
                        onConfirm={() =>
                          remove.mutateAsync(selectedIds).then(() => {
                            setSelectedIds([]);
                            setSelecting(false);
                          })
                        }
                      />
                      {remove.error && <ProblemNotice flash error={remove.error} />}
                    </div>
                  )}
                  {list.length === 0 ? (
                    <Note>
                      Kỳ này chưa có mốc nào. Clone chuỗi mốc của một kỳ trước, hoặc thêm từng mốc.
                    </Note>
                  ) : (
                    <ChainTimeline
                      rounds={list}
                      selecting={selecting}
                      selectedIds={selectedIds}
                      onToggle={toggleSelected}
                    />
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
