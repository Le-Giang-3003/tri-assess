import { Lock, TriangleAlert } from 'lucide-react';
import { type FormEvent, useState } from 'react';
import { Link, useParams } from 'react-router';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Checkbox, Field, Select, Textarea } from '@/components/common/Field';
import { Hint } from '@/components/common/Hint';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { SelectAllCheckbox } from '@/components/common/SelectAllCheckbox';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { COUNCIL_ROLE_LABEL } from '@/constants/roles';
import { ROUTES } from '@/constants/routes';
import { fromVnInput, toVnInput } from '@/lib/format';
import { ApiError } from '@/lib/problem-details';
import { statusTone } from '@/lib/status-tone';
import { cn, formText } from '@/lib/utils';
import type { CouncilRole, OutcomeMode } from '@/types/auth';

import {
  usePreflight,
  useRequiredArtifactTypes,
  useRound,
  useRounds,
  useSetCouncilRoles,
  useSetRequiredArtifactTypes,
  useTransitionRound,
  useUpdateRound,
} from '../api/acd-api';
import { FrameworkSelect } from '../components/FrameworkSelect';
import {
  CHECK_STATUS_LABEL,
  MILESTONE_TYPE_LABEL,
  OUTCOME_MODE_LABEL,
  REVIEWER_POLICY_LABEL,
  ROUND_MESSAGES,
  ROUND_STATUS_LABEL,
  ROUND_STATUSES,
} from '../labels';
import type { ReviewerPolicy, Round, TransitionCheck } from '../types';

const COUNCIL_ROLES: CouncilRole[] = ['Chair', 'Reviewer', 'Secretary'];

/** Thang vòng đời: vạch mực chạy tới bước hiện tại — "bạn đang ở đây" của biển chỉ dẫn. */
function Lifecycle({ round }: { round: Round }) {
  const at = ROUND_STATUSES.indexOf(round.status);
  return (
    <ol
      aria-label="Vòng đời mốc"
      className="grid grid-cols-2 gap-x-3 gap-y-4 sm:grid-cols-3 lg:grid-cols-6"
    >
      {ROUND_STATUSES.map((s, i) => (
        <li key={s} aria-current={i === at ? 'step' : undefined} className="min-w-0">
          <span
            aria-hidden="true"
            className={cn('block h-0.5', i <= at ? 'bg-foreground' : 'bg-border')}
          />
          <span
            className={cn(
              'block pt-2 text-sm',
              i === at ? 'font-semibold' : i < at ? 'text-muted-foreground' : 'text-subtle',
            )}
          >
            {ROUND_STATUS_LABEL[s]}
          </span>
          <span className="text-muted-foreground block text-xs">
            {i === at ? 'đang ở đây' : i < at ? 'đã qua' : 'chưa tới'}
          </span>
        </li>
      ))}
    </ol>
  );
}

function CheckList({ checks, roundId }: { checks: TransitionCheck[]; roundId: number }) {
  return (
    <ul
      className="record-scroll divide-border border-border divide-y border-y"
      aria-label="Điều kiện chuyển trạng thái"
      tabIndex={0}
    >
      {checks.map((c) => (
        <li
          key={c.key}
          className="grid gap-x-4 gap-y-1 py-2 text-sm sm:grid-cols-[7.5rem_minmax(0,1fr)]"
        >
          <span>
            {/* Warning không chặn nút chuyển nhưng vẫn là việc còn thiếu — không vẽ như Passed. */}
            <StatusTag
              tone={c.status === 'Failed' ? 'alert' : c.status === 'Warning' ? 'warning' : c.status === 'Passed' ? 'success' : 'neutral'}
            >
              {CHECK_STATUS_LABEL[c.status]}
            </StatusTag>
          </span>
          <span className="min-w-0">
            <span className="block">{c.description}</span>
            {(c.detail || c.pendingFunction) && (
              <span className="text-muted-foreground block text-xs">
                {c.detail}
                {c.status === 'Warning' && ' · Không chặn bước chuyển.'}
                {c.key === 'timeSlots.generated' && c.status === 'Failed' && (
                  <>
                    {' '}
                    <Link
                      to={ROUTES.pmSchedule(roundId)}
                      className="text-foreground font-medium underline underline-offset-2"
                    >
                      Sinh slot ở màn Xếp lịch
                    </Link>
                  </>
                )}
                {c.pendingFunction && (
                  <>
                    {' '}
                    · chờ <span className="figures">{c.pendingFunction}</span>, không chặn bước
                    chuyển
                  </>
                )}
              </span>
            )}
          </span>
        </li>
      ))}
    </ul>
  );
}

/** FR-ACD-08 · Chuyển trạng thái: preflight vẽ nút và điều kiện; quay lui về Nháp bắt buộc lý do. */
function Transitions({ round }: { round: Round }) {
  const preflight = usePreflight(round.id);
  const transition = useTransitionRound(round.id);
  const [reason, setReason] = useState('');
  const blockers =
    transition.error instanceof ApiError && Array.isArray(transition.error.problem.blockers)
      ? (transition.error.problem.blockers as TransitionCheck[])
      : null;

  return (
    <div className="space-y-6">
      <Lifecycle round={round} />
      <Loaded query={preflight} rows={4}>
        {(p) =>
          p.isReadOnly ? (
            <Note icon={Lock}>Mốc đã đóng — chỉ đọc. Đây là trạng thái cuối.</Note>
          ) : (
            <div className="space-y-6">
              {p.targets.map((t) => (
                <div key={t.to} className="space-y-3">
                  <p className="text-sm font-medium">
                    {t.isRollback ? 'Quay lui về' : 'Chuyển sang'} {ROUND_STATUS_LABEL[t.to]}
                    {!t.canTransition && (
                      <span className="text-muted-foreground font-normal">
                        {' '}
                        — còn điều kiện chưa đạt
                      </span>
                    )}
                  </p>
                  <CheckList checks={t.checks} roundId={round.id} />
                  <InlineConfirm
                    variant={t.isRollback ? 'outline' : 'default'}
                    label={`${t.isRollback ? 'Quay lui về' : 'Chuyển sang'} ${ROUND_STATUS_LABEL[t.to]}`}
                    confirmLabel="Xác nhận chuyển"
                    disabled={!t.canTransition}
                    canConfirm={!t.isRollback || reason.trim().length > 0}
                    consequence={
                      t.isRollback
                        ? 'Mốc về Nháp để sửa cấu hình. Lý do được ghi vào audit log.'
                        : `Mốc sang ${ROUND_STATUS_LABEL[t.to]}. Mỗi lần chỉ đi một bước; mục "còn thiếu" được ghi vào audit log, không chặn.`
                    }
                    pending={transition.isPending}
                    onConfirm={async () => {
                      await transition.mutateAsync({
                        to: t.to,
                        reason: t.isRollback ? reason.trim() : undefined,
                      });
                      setReason('');
                    }}
                  >
                    {t.isRollback && (
                      <Field label="Lý do quay lui" hint="Tối đa 500 ký tự">
                        {(a) => (
                          <Textarea
                            {...a}
                            value={reason}
                            maxLength={500}
                            onChange={(e) => setReason(e.target.value)}
                          />
                        )}
                      </Field>
                    )}
                  </InlineConfirm>
                </div>
              ))}
            </div>
          )
        }
      </Loaded>
      {transition.error && (
        <div className="space-y-3">
          <ProblemNotice
            flash
            error={transition.error}
            messages={{
              TRANSITION_PRECONDITIONS_NOT_MET: 'Còn điều kiện chưa đạt — xem danh sách dưới.',
              TRANSITION_NOT_ALLOWED:
                'Bước chuyển này không còn hợp lệ — trang đã tải lại điều kiện.',
              ROUND_CLOSED: 'Mốc đã đóng.',
            }}
          />
          {blockers && <CheckList checks={blockers} roundId={round.id} />}
        </div>
      )}
      {transition.data && (
        <ActionSuccess>
          Đã chuyển từ {ROUND_STATUS_LABEL[transition.data.from]} sang{' '}
          {ROUND_STATUS_LABEL[transition.data.to]}.
        </ActionSuccess>
      )}
      {/* Việc còn thiếu không tự tắt theo khung xanh: người chuyển mốc còn phải làm theo nó. */}
      {transition.data && transition.data.warningChecks.length > 0 && (
        <Note dismissible icon={TriangleAlert}>
          <ul className="space-y-1">
            {transition.data.warningChecks.map((c) => (
              <li key={c.key}>
                Còn thiếu lúc chuyển — {c.description}
                {c.detail && <span className="text-muted-foreground">: {c.detail}</span>}
              </li>
            ))}
          </ul>
        </Note>
      )}
    </div>
  );
}

function num(f: FormData, k: string) {
  const v = formText(f, k);
  return v === '' ? undefined : Number(v);
}

/** FR-ACD-04 · Tham số của mốc. Khoá khi `isConfigurable = false` (đã qua Đăng ký slot). */
function Config({ round, rounds }: { round: Round; rounds: Round[] }) {
  const update = useUpdateRound(round.id);
  const locked = !round.isConfigurable;
  const second = round.milestoneType === 'SecondDefense';

  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    const deadline = fromVnInput(formText(f, 'slotRegistrationDeadline'));
    const maxSessions = num(f, 'maxSessionsPerLecturer');
    update.mutate({
      name: formText(f, 'name') || undefined,
      sequence: num(f, 'sequence'),
      outcomeMode: f.get('outcomeMode') as OutcomeMode,
      reviewerPolicy: f.get('reviewerPolicy') as ReviewerPolicy,
      frameworkId: second ? undefined : num(f, 'frameworkId'),
      sourceRoundId: second ? num(f, 'sourceRoundId') : undefined,
      slotRegistrationDeadline: deadline,
      clearSlotRegistrationDeadline: !deadline && round.slotRegistrationDeadline ? true : undefined,
      finalizeCutoffHours: num(f, 'finalizeCutoffHours'),
      requiredTeamSlots: num(f, 'requiredTeamSlots'),
      teamsPerCouncilSlot: num(f, 'teamsPerCouncilSlot'),
      maxSessionsPerLecturer: maxSessions,
      clearMaxSessionsPerLecturer:
        maxSessions === undefined && round.maxSessionsPerLecturer !== null ? true : undefined,
      decisionPublishHours: num(f, 'decisionPublishHours'),
    });
  };

  return (
    <form
      key={round.id + round.createdAt + round.status}
      onSubmit={submit}
      className="flex flex-col items-start gap-4"
    >
      {locked && (
        <Note dismissible icon={Lock}>
          Mốc đã qua giai đoạn đăng ký slot — cấu hình chỉ đọc.
        </Note>
      )}
      <fieldset disabled={locked} className="grid w-full grid-cols-1 gap-3 sm:grid-cols-2">
        <Field label="Tên mốc">
          {(a) => (
            <Input
              {...a}
              name="name"
              required
              maxLength={100}
              defaultValue={round.name}
              className="h-9"
            />
          )}
        </Field>
        <Field label="Thứ tự">
          {(a) => (
            <Input
              {...a}
              name="sequence"
              type="number"
              min={1}
              defaultValue={round.sequence}
              className="figures h-9"
            />
          )}
        </Field>
        <Field label="Cách ra kết quả">
          {(a) => (
            <Select {...a} name="outcomeMode" defaultValue={round.outcomeMode}>
              {(Object.keys(OUTCOME_MODE_LABEL) as OutcomeMode[]).map((m) => (
                <option key={m} value={m}>
                  {OUTCOME_MODE_LABEL[m]}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Chính sách phản biện">
          {(a) => (
            <Select {...a} name="reviewerPolicy" defaultValue={round.reviewerPolicy}>
              {(Object.keys(REVIEWER_POLICY_LABEL) as ReviewerPolicy[]).map((p) => (
                <option key={p} value={p}>
                  {REVIEWER_POLICY_LABEL[p]}
                </option>
              ))}
            </Select>
          )}
        </Field>
        {second ? (
          <Field label="Mốc nguồn">
            {(a) => (
              <Select {...a} name="sourceRoundId" defaultValue={round.sourceRoundId ?? ''}>
                {rounds
                  .filter((r) => r.id !== round.id && r.outcomeMode !== 'None')
                  .map((r) => (
                    <option key={r.id} value={r.id}>
                      {r.sequence} · {r.name}
                    </option>
                  ))}
              </Select>
            )}
          </Field>
        ) : (
          <FrameworkSelect milestoneType={round.milestoneType} current={round.framework} />
        )}
        <Field label="Hạn đăng ký slot (giờ Việt Nam)" hint="Xoá trống để gỡ hạn">
          {(a) => (
            <Input
              {...a}
              name="slotRegistrationDeadline"
              type="datetime-local"
              defaultValue={toVnInput(round.slotRegistrationDeadline)}
              className="figures h-9"
            />
          )}
        </Field>
        <Field label="Số slot mỗi nhóm phải đăng ký">
          {(a) => (
            <Input
              {...a}
              name="requiredTeamSlots"
              type="number"
              min={1}
              defaultValue={round.requiredTeamSlots}
              className="figures h-9"
            />
          )}
        </Field>
        <Field label="Số nhóm mỗi slot hội đồng">
          {(a) => (
            <Input
              {...a}
              name="teamsPerCouncilSlot"
              type="number"
              min={1}
              defaultValue={round.teamsPerCouncilSlot}
              className="figures h-9"
            />
          )}
        </Field>
        <Field label="Tối đa buổi mỗi giảng viên" hint="Để trống = không giới hạn">
          {(a) => (
            <Input
              {...a}
              name="maxSessionsPerLecturer"
              type="number"
              min={1}
              defaultValue={round.maxSessionsPerLecturer ?? ''}
              className="figures h-9"
            />
          )}
        </Field>
        <Field label="Chốt minh chứng trước buổi (giờ)">
          {(a) => (
            <Input
              {...a}
              name="finalizeCutoffHours"
              type="number"
              min={0}
              defaultValue={round.finalizeCutoffHours}
              className="figures h-9"
            />
          )}
        </Field>
        <Field label="Công bố quyết định trong (giờ)">
          {(a) => (
            <Input
              {...a}
              name="decisionPublishHours"
              type="number"
              min={1}
              defaultValue={round.decisionPublishHours}
              className="figures h-9"
            />
          )}
        </Field>
      </fieldset>
      {update.error && <ProblemNotice flash error={update.error} messages={ROUND_MESSAGES} />}
      {update.isSuccess && (
        <ActionSuccess>
          Đã lưu cấu hình mốc.
        </ActionSuccess>
      )}
      {!locked && (
        <Button type="submit" disabled={update.isPending}>
          Lưu cấu hình
        </Button>
      )}
    </form>
  );
}

function CouncilRoles({ round }: { round: Round }) {
  const save = useSetCouncilRoles(round.id);
  const [counts, setCounts] = useState<Record<CouncilRole, string>>(
    () =>
      Object.fromEntries(
        COUNCIL_ROLES.map((r) => [
          r,
          String(round.councilRoles.find((c) => c.councilRole === r)?.memberCount ?? 0),
        ]),
      ) as Record<CouncilRole, string>,
  );
  const roles = COUNCIL_ROLES.filter((r) => Number(counts[r]) > 0).map((r) => ({
    councilRole: r,
    memberCount: Number(counts[r]),
  }));
  return (
    <div className="flex flex-col items-start gap-4">
      <fieldset
        disabled={!round.isConfigurable}
        className="grid w-full grid-cols-1 gap-4 sm:grid-cols-3"
      >
        {COUNCIL_ROLES.map((r) => (
          <Field key={r} label={COUNCIL_ROLE_LABEL[r]}>
            {(a) => (
              <Input
                {...a}
                type="number"
                min={0}
                value={counts[r]}
                onChange={(e) => setCounts({ ...counts, [r]: e.target.value })}
                className="figures h-9"
              />
            )}
          </Field>
        ))}
      </fieldset>
      <Hint label="Lưu ý">
        Để 0 nếu hội đồng của mốc không có vai đó. Thành phần đã chốt cho Fall 2026: Review 1 và
        Review 2 có 2 phản biện; Hội đồng 1.1 có 3 phản biện; Hội đồng 1.2 và Hội đồng 2 có 1 chủ
        tịch, 1 thư ký và 3 phản biện.
      </Hint>
      {save.error && <ProblemNotice flash error={save.error} messages={ROUND_MESSAGES} />}
      {save.isSuccess && (
        <ActionSuccess>
          Đã lưu thành phần hội đồng.
        </ActionSuccess>
      )}
      {round.isConfigurable && (
        <Button
          type="button"
          variant="default"
          disabled={roles.length === 0 || save.isPending}
          onClick={() => save.mutate(roles)}
        >
          Lưu thành phần hội đồng
        </Button>
      )}
    </div>
  );
}

function RequiredArtifacts({ roundId }: { roundId: number }) {
  const types = useRequiredArtifactTypes(roundId);
  const save = useSetRequiredArtifactTypes(roundId);
  const [picked, setPicked] = useState<Set<string> | null>(null);
  return (
    <Loaded query={types} rows={4}>
      {(t) => {
        const current = picked ?? new Set(t.required.map((r) => r.code));
        return (
          <div className="space-y-4">
            {t.available.length === 0 ? (
              <p className="text-muted-foreground text-sm">
                Chưa có tag tài liệu nào đang hoạt động. Màn quản lý danh mục tag chưa mở.
              </p>
            ) : (
              <fieldset
                disabled={!t.isConfigurable}
                className="grid grid-cols-1 gap-2 sm:grid-cols-2"
              >
                <legend className="sr-only">Tài liệu bắt buộc</legend>
                <SelectAllCheckbox
                  className="sm:col-span-2"
                  total={t.available.length}
                  selected={t.available.filter((a) => current.has(a.code)).length}
                  onSelectAll={() => setPicked(new Set(t.available.map((a) => a.code)))}
                  onClear={() => setPicked(new Set())}
                />
                {t.available.map((a) => (
                  <Checkbox
                    key={a.code}
                    checked={current.has(a.code)}
                    onChange={(e) => {
                      const next = new Set(current);
                      if (e.target.checked) next.add(a.code);
                      else next.delete(a.code);
                      setPicked(next);
                    }}
                    label={
                      <>
                        <span className="figures font-medium">{a.code}</span> · {a.name}
                      </>
                    }
                  />
                ))}
              </fieldset>
            )}
            {t.required.some((r) => !r.isActive) && (
              <p className="text-destructive text-xs">
                Có tag bắt buộc đang bị vô hiệu hoá:{' '}
                {t.required
                  .filter((r) => !r.isActive)
                  .map((r) => r.code)
                  .join(', ')}
                .
              </p>
            )}
            {save.error && <ProblemNotice flash error={save.error} messages={ROUND_MESSAGES} />}
            {save.isSuccess && (
              <ActionSuccess>
                Đã lưu tài liệu bắt buộc.
              </ActionSuccess>
            )}
            {t.isConfigurable && t.available.length > 0 && (
              <Button
                type="button"
                variant="default"
                disabled={!picked || save.isPending}
                onClick={() => save.mutate([...current])}
              >
                Lưu tài liệu bắt buộc
              </Button>
            )}
          </div>
        );
      }}
    </Loaded>
  );
}

/** SCR-23 · Cấu hình & vòng đời mốc — FR-ACD-04 (gồm tài liệu bắt buộc), FR-ACD-08. */
export default function MilestonePage() {
  const id = Number(useParams().id);
  const round = useRound(id);
  const rounds = useRounds(round.data?.termId);
  const r = round.data;

  return (
    <Page
      className="acd-workspace"
      back={{
        to: r ? `${ROUTES.pmMilestones}?term=${r.termId}` : ROUTES.pmMilestones,
        label: 'Chuỗi mốc',
      }}
      title={r ? r.name : 'Mốc'}
      description={
        r && (
          <>
            {MILESTONE_TYPE_LABEL[r.milestoneType]} · {OUTCOME_MODE_LABEL[r.outcomeMode]} · thứ tự{' '}
            <span className="figures">{r.sequence}</span> ·{' '}
            {r.framework ? (
              <Link
                to={ROUTES.frameworkHistory(r.framework.id)}
                title="Lịch sử tiêu chí của khung"
                className="figures underline-offset-2 hover:underline"
              >
                {r.framework.code} v{r.framework.version}
              </Link>
            ) : (
              <Missing>không dùng khung riêng</Missing>
            )}
          </>
        )
      }
    >
      <Loaded query={round} rows={8} messages={{ NOT_FOUND: 'Không có mốc này.' }}>
        {(r) => (
          <div className="grid grid-cols-1 items-stretch gap-6 xl:grid-cols-12">
            <Section
              id="lifecycle"
              title="Vòng đời"
              aside={<StatusTag tone={statusTone(r.status)}>{ROUND_STATUS_LABEL[r.status]}</StatusTag>}
              className="xl:col-span-12"
            >
              <Transitions round={r} />
            </Section>
            <Section id="config" title="Cấu hình" className="xl:col-span-7">
              <Config round={r} rounds={rounds.data ?? []} />
            </Section>
            <div className="space-y-6 xl:col-span-5">
              <Section id="council" title="Thành phần hội đồng">
                <CouncilRoles
                  key={r.councilRoles.map((c) => c.councilRole + c.memberCount).join()}
                  round={r}
                />
              </Section>
              <Section id="artifacts" title="Tài liệu bắt buộc" hint="tag minh chứng">
                <RequiredArtifacts roundId={r.id} />
              </Section>
            </div>
          </div>
        )}
      </Loaded>
    </Page>
  );
}
