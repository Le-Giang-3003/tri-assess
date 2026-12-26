import { Check, ChevronsRight, DoorClosed, Plus, TriangleAlert, X } from 'lucide-react';
import { type FormEvent, useState } from 'react';
import { Link } from 'react-router';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Missing, Note, Row, StatusTag } from '@/components/common/DataList';
import { Field } from '@/components/common/Field';
import { Hint } from '@/components/common/Hint';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded, Page, Skeleton } from '@/components/common/Page';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import { useTeams } from '@/features/acd/api/acd-api';
import { ROUND_STATUS_LABEL } from '@/features/acd/labels';
import { PermissionConflictList } from '@/features/usr/components/PermissionConflictList';
import { formatCount, formatDate, formatDateTime } from '@/lib/format';
import { cn } from '@/lib/utils';

import {
  useApplyScheduleRun,
  useGenerateTimeSlots,
  usePublishSchedule,
  useRoundCouncils,
  useRoundTimeSlots,
  useScheduleRun,
  useScheduleRuns,
  useStartRoomAssignmentRun,
  useStartScheduleRun,
} from '../api/sch-api';
import { BlockerList } from '../components/BlockerList';
import { BoardCalendar, CouncilCard } from '../components/BoardCalendar';
import { Drawer } from '../components/Drawer';
import { useScheduleRound } from '../hooks/useScheduleRound';
import {
  SCH_MESSAGES,
  SCHEDULE_ALGORITHM_LABEL,
  SCHEDULE_RUN_STATUS_LABEL,
  SCHEDULE_RUN_TYPE_LABEL,
} from '../labels';
import { rangeDays, viDate } from '../review-dates';
import type { ScheduleRun, StartScheduleRunRequest } from '../types';
import { RoomsManager } from './RoomsPage';

// Không chép mặc định của server vào đây (NFR-21): ô để trống thì field không được gửi và server tự dùng mặc định.
// `help` bám đúng cách Objective.cs tính điểm phạt.
const WEIGHTS: {
  key: keyof StartScheduleRunRequest;
  label: string;
  help: string;
  phase2?: boolean;
}[] = [
  {
    key: 'workloadBalanceWeight',
    label: 'Chia đều việc cho giảng viên',
    help: 'Tránh người chấm 9 lượt, người chỉ chấm 2.',
  },
  {
    key: 'slotFillWeight',
    label: 'Xếp kín mỗi slot',
    help: 'Hội đồng đã ngồi thì nhận đủ nhóm, ít chỗ trống.',
  },
  {
    key: 'consecutiveSlotWeight',
    label: 'Các slot liền nhau',
    help: 'Tránh hội đồng ngồi slot 1 rồi phải chờ tới slot 4.',
  },
  {
    key: 'reviewDaySpreadWeight',
    label: 'Gom vào ít ngày',
    help: 'Mỗi giảng viên đi chấm càng ít ngày càng tốt.',
  },
  {
    key: 'roomChangeWeight',
    label: 'Hạn chế đổi phòng',
    help: 'Hội đồng ngồi yên một phòng giữa các slot liền nhau.',
    phase2: true,
  },
  {
    key: 'sameBuildingWeight',
    label: 'Ở cùng toà nhà',
    help: 'Nếu phải đổi phòng thì không phải sang toà khác.',
    phase2: true,
  },
];

const PHASES = [
  {
    phase2: false,
    title: 'Pha 1 · Xếp nhóm',
    text: 'Lập hội đồng đủ vai và đặt mỗi nhóm vào một slot. Chạy ra một phương án để xem, chưa thành lịch thật cho tới khi bấm "Áp dụng phương án" ở mục Các lần chạy.',
    button: 'Chạy pha 1 — xếp nhóm',
  },
  {
    phase2: true,
    title: 'Pha 2 · Gán phòng',
    text: 'Chia phòng cho các hội đồng. Chạy sau khi đã áp dụng pha 1 và đã có phòng trong "Quản lý phòng".',
    button: 'Chạy pha 2 — gán phòng',
  },
];

/** Một lần chạy: tự poll tới khi rời `Running`; Áp dụng chỉ khi pha 1 `Succeeded`. */
function RunCard({ run: initial }: { run: ScheduleRun }) {
  const polled = useScheduleRun(initial.status === 'Running' ? initial.id : null);
  const run = polled.data ?? initial;
  const apply = useApplyScheduleRun(run.id);
  const canApply = run.runType === 'TeamScheduling' && run.status === 'Succeeded' && !run.isApplied;
  return (
    <li className="border-border space-y-2 rounded-md border p-4 text-sm">
      <div className="flex flex-wrap items-center gap-2">
        <span className="figures font-medium">#{run.id}</span>
        <span>{SCHEDULE_RUN_TYPE_LABEL[run.runType]}</span>
        <StatusTag
          tone={
            run.status === 'Succeeded' ? 'success' : run.status === 'Running' ? 'info' : 'alert'
          }
        >
          {SCHEDULE_RUN_STATUS_LABEL[run.status]}
        </StatusTag>
        {run.isApplied && <StatusTag tone="success">Đã áp dụng</StatusTag>}
        <span className="text-muted-foreground figures text-xs">
          {formatDateTime(run.startedAt)}
        </span>
      </div>
      <dl className="border-t">
        <Row label="Thuật toán">{SCHEDULE_ALGORITHM_LABEL[run.algorithm]}</Row>
        <Row label="Kết quả">
          {run.councilCount} hội đồng · {run.sessionCount} lượt · {run.unscheduledTeams ?? 0} nhóm
          chưa xếp
          {run.roomChanges !== null && ` · ${run.roomChanges} lần đổi phòng`}
        </Row>
        <Row label="Điểm phạt (nhỏ hơn là tốt hơn)">
          {run.objectiveValue === null ? (
            <Missing />
          ) : (
            <span className="figures">{run.objectiveValue}</span>
          )}
        </Row>
      </dl>
      {run.log && (
        <pre className="bg-muted/40 max-h-48 overflow-auto rounded p-2 text-xs whitespace-pre-wrap">
          {run.log}
        </pre>
      )}
      {canApply && (
        <InlineConfirm
          label="Áp dụng phương án"
          confirmLabel="Áp dụng"
          variant="default"
          consequence="Tạo hội đồng, lượt review và tính hạn nộp cho mọi nhóm được xếp. Mỗi pha chỉ áp dụng được một lần; mốc chưa chuyển trạng thái cho tới khi công bố."
          pending={apply.isPending}
          onConfirm={() => apply.mutateAsync()}
        />
      )}
      {apply.error && (
        <ProblemNotice
          flash
          error={apply.error}
          messages={SCH_MESSAGES}
          action={<BlockerList error={apply.error} />}
        />
      )}
    </li>
  );
}

/** FR-SCH-02 — chọn ngày review và sinh slot. */
function SlotsPanel({ roundId }: { roundId: number }) {
  const slots = useRoundTimeSlots(roundId);
  const generate = useGenerateTimeSlots(roundId);
  const [dates, setDates] = useState<string[]>([]);
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');

  const pickDays = () => {
    setDates([...new Set([...dates, ...rangeDays(from, to)])].sort());
    setFrom('');
    setTo('');
  };

  const addDates = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    // Enter trong ô ngày cũng gửi form: chỉ coi là Thêm khi chưa có ngày nào trong danh sách.
    if (dates.length === 0) {
      if (from) pickDays();
      return;
    }
    void generate.mutateAsync({ reviewDates: dates }).then(
      () => setDates([]),
      () => undefined,
    );
  };

  const slotsByDay = new Map<string, number>();
  for (const s of slots.data ?? []) {
    const d = formatDate(s.startAt);
    slotsByDay.set(d, (slotsByDay.get(d) ?? 0) + 1);
  }

  return (
    <>
      <Section
        id="slots"
        title="Slot của mốc"
        aside={slots.data ? `${formatCount(slots.data.length)} slot` : undefined}
      >
        <form onSubmit={addDates} className="mb-4 space-y-3">
          <div className="flex flex-wrap items-end gap-3">
            <Field label="Từ ngày">
              {(a) => (
                <Input {...a} type="date" value={from} onChange={(e) => setFrom(e.target.value)} />
              )}
            </Field>
            <Field
              label={
                <>
                  Đến ngày <span className="text-muted-foreground font-normal">(tuỳ chọn)</span>
                </>
              }
            >
              {(a) => (
                <Input
                  {...a}
                  type="date"
                  min={from || undefined}
                  value={to}
                  onChange={(e) => setTo(e.target.value)}
                />
              )}
            </Field>
            <Button type="button" variant="create" disabled={!from} onClick={pickDays}>
              <Plus aria-hidden="true" />
              Thêm vào danh sách
            </Button>
          </div>
          <Hint label="Cách sinh slot">
            Chọn những ngày sẽ chấm. Mỗi ngày tạo đủ các khung giờ đang dùng; ngày đã có slot được
            bỏ qua.
          </Hint>
          {dates.length > 0 && (
            <div className="flex flex-wrap items-center gap-2">
              <ul className="flex flex-wrap gap-2">
                {dates.map((d) => (
                  <li key={d}>
                    <button
                      type="button"
                      onClick={() => setDates(dates.filter((x) => x !== d))}
                      aria-label={`Bỏ ngày ${viDate(d)}`}
                      className="figures border-border bg-background hover:bg-muted hover:border-destructive/50 inline-flex h-8 items-center gap-1.5 rounded-md border px-2.5 text-sm"
                    >
                      {viDate(d)}
                      <X className="text-muted-foreground size-3.5" aria-hidden="true" />
                    </button>
                  </li>
                ))}
              </ul>
              <Button variant="create" type="submit" disabled={generate.isPending}>
                Sinh slot cho {formatCount(dates.length)} ngày
              </Button>
            </div>
          )}
        </form>
        {generate.error && (
          <ProblemNotice flash error={generate.error} messages={SCH_MESSAGES} className="mb-3" />
        )}
        <Loaded query={slots} rows={2}>
          {() =>
            slotsByDay.size === 0 ? (
              <Note>
                Mốc chưa có slot nào. Chọn ngày review, thêm vào danh sách rồi bấm Sinh slot.
              </Note>
            ) : (
              <ul className="figures flex flex-wrap gap-2 text-sm">
                {[...slotsByDay].map(([d, n]) => (
                  <li key={d} className="tag">
                    {d} · {n} slot
                  </li>
                ))}
              </ul>
            )
          }
        </Loaded>
      </Section>
    </>
  );
}

/** FR-SCH-05, 06, 09 — một pha: ưu tiên (không bắt buộc), chạy, và các lần chạy của pha đó. */
function PhasePanel({
  roundId,
  phase2,
  blocked,
}: {
  roundId: number;
  phase2: boolean;
  /** Vì sao chưa chạy được — server sẽ từ chối, nên khoá nút và nói trước. */
  blocked?: string;
}) {
  const runs = useScheduleRuns(roundId);
  const start1 = useStartScheduleRun(roundId);
  const start2 = useStartRoomAssignmentRun(roundId);
  const run = phase2 ? start2 : start1;
  const p = PHASES[phase2 ? 1 : 0]!;
  const [weights, setWeights] = useState<StartScheduleRunRequest>({});
  const body = Object.fromEntries(
    Object.entries(weights).filter(([, v]) => v !== undefined && !Number.isNaN(v)),
  ) as StartScheduleRunRequest;

  return (
    <>
      <div className="space-y-3">
        <div className="flex flex-wrap items-center gap-4">
          <Hint label="Pha này làm gì?">{p.text}</Hint>
          <Hint label="Máy xếp lịch thế nào?">
            Máy luôn giữ các luật bắt buộc: mỗi nhóm một lượt, giảng viên rảnh và không trùng giờ,
            không chấm nhóm mình hướng dẫn. Các ô số chỉ chọn điều gì được ưu tiên hơn: số càng lớn
            càng ưu tiên, 0 là bỏ qua. Để trống hết cũng chạy được.
          </Hint>
        </div>
        <details className="border-border rounded-lg border p-3">
          <summary className="cursor-pointer text-sm font-medium">
            Tuỳ chỉnh ưu tiên (không bắt buộc)
          </summary>
          <div className="mt-3 grid grid-cols-1 gap-3 sm:grid-cols-2">
            {WEIGHTS.filter((w) => !!w.phase2 === phase2).map((w) => (
              <Field key={w.key} label={w.label} hint={w.help}>
                {(a) => (
                  <Input
                    {...a}
                    type="number"
                    min={0}
                    step={0.1}
                    placeholder="Mặc định"
                    onChange={(e) =>
                      setWeights({
                        ...weights,
                        [w.key]: e.target.value === '' ? undefined : Number(e.target.value),
                      })
                    }
                  />
                )}
              </Field>
            ))}
          </div>
        </details>
        <Button
          type="button"
          disabled={!!blocked || run.isPending}
          onClick={() => run.mutate(body)}
        >
          {p.button}
        </Button>
        {blocked && <p className="text-status-warning text-sm">{blocked}</p>}
        {run.error && <ProblemNotice flash error={run.error} messages={SCH_MESSAGES} />}
      </div>

      <Section id="runs" title="Các lần chạy" hint="Điểm phạt càng nhỏ thì phương án càng tốt.">
        <Loaded query={runs} rows={3}>
          {(list) => {
            const mine = list.filter((r) => (r.runType === 'TeamScheduling') !== phase2);
            return mine.length === 0 ? (
              <Note>Chưa chạy lần nào.</Note>
            ) : (
              <ul className="record-scroll space-y-3" aria-label="Lịch sử sinh lịch" tabIndex={0}>
                {mine.map((r) => (
                  <RunCard key={r.id} run={r} />
                ))}
              </ul>
            );
          }}
        </Loaded>
      </Section>
    </>
  );
}

/** FR-SCH-10 — kiểm xung đột rồi công bố. */
function PublishPanel({ roundId, empty }: { roundId: number; empty: boolean }) {
  const publish = usePublishSchedule(roundId);
  return (
    <>
      <Section id="conflicts" title="Xung đột phân quyền" hint="Kiểm trước khi công bố lịch">
        <PermissionConflictList params={{ roundId }} />
      </Section>
      <InlineConfirm
        label="Công bố lịch"
        hold
        confirmLabel="Giữ để công bố"
        variant="default"
        consequence="Thông báo mọi thành viên hội đồng và nhóm, chốt hạn nộp cho mọi nhóm, rồi chuyển mốc từ “Xếp lịch” sang “Nộp minh chứng” — cửa sổ nộp minh chứng mở ra."
        pending={publish.isPending}
        disabled={empty}
        onConfirm={() => publish.mutateAsync()}
      />
      {empty && (
        <p className="text-muted-foreground text-sm">
          Chưa có hội đồng nào để công bố — chạy xếp nhóm và áp dụng một lần chạy trước.
        </p>
      )}
      {publish.error && (
        <ProblemNotice
          flash
          error={publish.error}
          messages={SCH_MESSAGES}
          action={<BlockerList error={publish.error} />}
        />
      )}
      {publish.data && (
        <ActionSuccess>
          Đã công bố {publish.data.sessionCount} lượt; thông báo{' '}
          {publish.data.notifiedLecturerCount} giảng viên và {publish.data.notifiedStudentCount}{' '}
          sinh viên.
        </ActionSuccess>
      )}
      {publish.data && publish.data.councilSlotsWithoutRoom > 0 && (
        <Note dismissible icon={TriangleAlert}>
          Còn {publish.data.councilSlotsWithoutRoom} slot chưa có phòng.
        </Note>
      )}
    </>
  );
}

type PanelKey = 'slot' | 'teams' | 'rooms' | 'publish' | 'catalog';

const PANEL_TITLE: Record<PanelKey, string> = {
  slot: 'Slot của mốc',
  teams: 'Xếp nhóm (pha 1) và hội đồng',
  rooms: 'Gán phòng (pha 2)',
  publish: 'Công bố lịch',
  catalog: 'Danh mục phòng',
};

/** SCR-25, SCR-26 — một màn: tiến trình 4 bước, việc tiếp theo, lưới lịch; mỗi bước mở ngăn kéo. */
export default function SchedulePage() {
  const context = useScheduleRound(ROUTES.pmSchedule);
  return <ScheduleWorkspace key={context.roundId} context={context} />;
}

function ScheduleWorkspace({ context }: { context: ReturnType<typeof useScheduleRound> }) {
  const { working, roundId, round, picker } = context;
  const slots = useRoundTimeSlots(roundId);
  const councils = useRoundCouncils(roundId);
  // shortcut: đọc trang đầu 100 nhóm; kỳ nhiều hơn thì cột "Chưa xếp" thiếu — cần API trả danh sách này.
  const teams = useTeams(round?.termId, { page: 1, pageSize: 100 });
  const [panel, setPanel] = useState<PanelKey | null>(null);

  if (working.isLoading) {
    return (
      <Page className="sch-workspace" title="Xếp lịch">
        <Skeleton rows={6} />
      </Page>
    );
  }
  if (!roundId) {
    return (
      <Page
        className="sch-workspace"
        title="Xếp lịch"
        back={{ to: ROUTES.home, label: 'Trang chủ' }}
      >
        {working.error ? (
          <ProblemNotice
            error={working.error}
            action={<RetryButton what="mốc đánh giá" onRetry={working.refetch} />}
          />
        ) : (
          <Note>Kỳ hiện tại chưa có mốc nào. Tạo chuỗi mốc ở màn Chuỗi mốc.</Note>
        )}
      </Page>
    );
  }

  const councilSlots = (councils.data ?? []).flatMap((x) => x.slots);
  const placed = new Set(
    councilSlots
      .flatMap((x) => x.sessions)
      .filter((x) => x.status !== 'Cancelled')
      .map((x) => x.teamId),
  );
  const eligible = (teams.data?.items ?? []).filter((t) => t.status !== 'Suspended');
  const waiting = eligible.filter((t) => !placed.has(t.id));
  const withRoom = councilSlots.filter((x) => x.roomId).length;
  const slotCount = slots.data?.length ?? 0;
  const beforePublish =
    !round || ['Draft', 'SlotRegistration', 'Scheduling'].includes(round.status);

  const steps = [
    {
      key: 'slot' as const,
      title: 'Slot',
      note: `${formatCount(slotCount)} slot`,
      done: slotCount > 0,
      next: 'Chọn ngày review và sinh slot',
      button: 'Sinh slot',
    },
    {
      key: 'teams' as const,
      title: 'Xếp nhóm',
      note: `${formatCount(eligible.length - waiting.length)}/${formatCount(eligible.length)} nhóm`,
      done: eligible.length > 0 && waiting.length === 0,
      next: `Xếp ${formatCount(waiting.length)} nhóm vào lịch`,
      button: 'Chạy xếp nhóm',
    },
    {
      key: 'rooms' as const,
      title: 'Gán phòng',
      note: `${formatCount(withRoom)}/${formatCount(councilSlots.length)} slot`,
      done: councilSlots.length > 0 && withRoom === councilSlots.length,
      next: 'Gán phòng cho hội đồng (có thể công bố trước, gán sau)',
      button: 'Gán phòng',
    },
    {
      key: 'publish' as const,
      title: 'Công bố',
      note: beforePublish ? 'chưa công bố' : 'đã công bố',
      done: !beforePublish,
      next: 'Kiểm xung đột rồi công bố lịch',
      button: 'Công bố lịch',
    },
  ];
  const current = beforePublish ? steps.find((x) => !x.done) : undefined;

  return (
    <Page
      className="sch-workspace"
      title="Xếp lịch"
      actions={
        <>
          {picker}
          <Button type="button" variant="outline" onClick={() => setPanel('catalog')}>
            <DoorClosed aria-hidden="true" />
            Quản lý phòng
          </Button>
        </>
      }
    >
      <ol
        aria-label="Các bước xếp lịch"
        className="stagger mb-4 grid grid-cols-2 gap-3 lg:grid-cols-4 lg:gap-8"
      >
        {steps.map((x, i) => (
          <li key={x.key} className="relative">
            {i < steps.length - 1 && (
              <ChevronsRight
                aria-hidden="true"
                className={cn(
                  'absolute top-1/2 -right-6.5 hidden size-5 -translate-y-1/2 lg:block',
                  x.done ? 'flow-next text-status-success' : 'text-border',
                )}
              />
            )}
            <button
              type="button"
              onClick={() => setPanel(x.key)}
              aria-current={current?.key === x.key ? 'step' : undefined}
              className={cn(
                'lift flex w-full items-center gap-3 rounded-xl border-2 p-3 text-left',
                current?.key === x.key
                  ? 'border-primary bg-primary/10'
                  : 'border-border hover:border-primary',
              )}
            >
              <span
                className={cn(
                  'grid size-8 shrink-0 place-items-center rounded-full border-2 text-sm font-semibold',
                  x.done
                    ? 'border-status-success bg-status-success-bg text-status-success'
                    : current?.key === x.key
                      ? 'border-primary text-primary flow-pulse'
                      : 'border-border text-muted-foreground',
                )}
              >
                {x.done ? <Check className="size-4" aria-label="Đã xong" /> : i + 1}
              </span>
              <span>
                <span className="block font-semibold">{x.title}</span>
                <span className="text-muted-foreground figures block text-xs">{x.note}</span>
              </span>
            </button>
          </li>
        ))}
      </ol>

      {round?.status === 'SlotRegistration' ? (
        <div className="border-border bg-muted/30 mb-4 flex flex-wrap items-center justify-between gap-3 rounded-lg border p-3">
          <p className="text-sm">
            Mốc đang mở đăng ký slot. Muốn chạy xếp lịch thì chuyển mốc sang “Xếp lịch” trước.
          </p>
          <Button asChild variant="outline">
            <Link to={`/pm/milestones/${roundId}`}>Mở cấu hình mốc</Link>
          </Button>
        </div>
      ) : current ? (
        <div className="border-primary/60 bg-primary/5 mb-4 flex flex-wrap items-center justify-between gap-3 rounded-lg border p-3">
          <p className="text-sm">
            <strong>Tiếp theo:</strong> {current.next}
          </p>
          <Button type="button" onClick={() => setPanel(current.key)}>
            {current.button}
          </Button>
        </div>
      ) : (
        round && (
          <Note className="mb-4">
            Mốc đang ở trạng thái “{ROUND_STATUS_LABEL[round.status]}”. Bấm một ô lịch để xem hoặc
            chỉnh.
          </Note>
        )
      )}

      <div
        className={cn(
          'grid grid-cols-1 items-start gap-4',
          waiting.length > 0 && 'xl:grid-cols-[minmax(0,1fr)_16rem]',
        )}
      >
        <Loaded query={councils} rows={5}>
          {(list) => (
            <Loaded query={slots} rows={5}>
              {(time) =>
                list.length || time.length ? (
                  <BoardCalendar councils={list} timeSlots={time} />
                ) : (
                  <Note>Lịch còn trống. Bắt đầu bằng bước 1: sinh slot.</Note>
                )
              }
            </Loaded>
          )}
        </Loaded>
        {waiting.length > 0 && (
          <aside aria-label="Nhóm chưa xếp" className="border-border rounded-xl border p-3">
            <h2 className="mb-2 text-sm font-semibold">Chưa xếp ({formatCount(waiting.length)})</h2>
            <ul className="record-scroll stagger space-y-2" tabIndex={0}>
              {waiting.map((t) => (
                <li key={t.id} className="border-border rounded-lg border border-dashed p-2">
                  <p className="figures text-sm font-semibold">{t.projectCode}</p>
                  <p className="text-muted-foreground truncate text-xs">{t.nameVi ?? t.nameEn}</p>
                </li>
              ))}
            </ul>
          </aside>
        )}
      </div>

      <Drawer open={!!panel} title={panel ? PANEL_TITLE[panel] : ''} onClose={() => setPanel(null)}>
        {panel === 'slot' && <SlotsPanel roundId={roundId} />}
        {panel === 'teams' && (
          <>
            <PhasePanel
              key="1"
              roundId={roundId}
              phase2={false}
              blocked={
                round && round.status !== 'Scheduling'
                  ? `Mốc đang ở “${ROUND_STATUS_LABEL[round.status]}” — chỉ chạy được khi mốc ở “Xếp lịch”.`
                  : undefined
              }
            />
            {councils.data?.map((x) => (
              <CouncilCard key={x.id} council={x} />
            ))}
          </>
        )}
        {panel === 'rooms' && <PhasePanel key="2" roundId={roundId} phase2 />}
        {panel === 'publish' && (
          <PublishPanel roundId={roundId} empty={councils.data?.length === 0} />
        )}
        {panel === 'catalog' && <RoomsManager />}
      </Drawer>
    </Page>
  );
}
