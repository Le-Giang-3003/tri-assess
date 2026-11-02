import { type FormEvent, useState } from 'react';
import { Link } from 'react-router';

import { Missing, Note, Row, StatusTag } from '@/components/common/DataList';
import { Field } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded, Page, Skeleton } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import { formatCount, formatDate, formatDateTime } from '@/lib/format';

import {
  useApplyScheduleRun,
  useGenerateTimeSlots,
  useRoundTimeSlots,
  useScheduleRun,
  useScheduleRuns,
  useStartRoomAssignmentRun,
  useStartScheduleRun,
} from '../api/sch-api';
import { BlockerList } from '../components/BlockerList';
import { useScheduleRound } from '../hooks/useScheduleRound';
import {
  SCH_MESSAGES,
  SCHEDULE_ALGORITHM_LABEL,
  SCHEDULE_RUN_STATUS_LABEL,
  SCHEDULE_RUN_TYPE_LABEL,
} from '../labels';
import type { ScheduleRun, StartScheduleRunRequest } from '../types';

const WEIGHTS: {
  key: keyof StartScheduleRunRequest;
  label: string;
  def: number;
  phase2?: boolean;
}[] = [
  { key: 'workloadBalanceWeight', label: 'Cân bằng khối lượng', def: 1.0 },
  { key: 'slotFillWeight', label: 'Lấp đầy slot', def: 0.5 },
  { key: 'consecutiveSlotWeight', label: 'Slot liên tiếp', def: 0.3 },
  { key: 'reviewDaySpreadWeight', label: 'Dồn ngày review', def: 0.8 },
  { key: 'roomChangeWeight', label: 'Hạn chế đổi phòng', def: 1.0, phase2: true },
  { key: 'sameBuildingWeight', label: 'Cùng toà nhà', def: 0.4, phase2: true },
];

/** Một lần chạy: tự poll tới khi rời `Running`; Áp dụng chỉ khi pha 1 `Succeeded`. */
function RunCard({ run: initial }: { run: ScheduleRun }) {
  const polled = useScheduleRun(initial.status === 'Running' ? initial.id : null);
  const run = polled.data ?? initial;
  const apply = useApplyScheduleRun(run.id);
  const canApply =
    run.runType === 'TeamScheduling' && run.status === 'Succeeded' && !run.isApplied;
  return (
    <li className="border-border space-y-2 rounded-md border p-4 text-sm">
      <div className="flex flex-wrap items-center gap-2">
        <span className="figures font-medium">#{run.id}</span>
        <span>{SCHEDULE_RUN_TYPE_LABEL[run.runType]}</span>
        <StatusTag
          tone={run.status === 'Succeeded' ? 'strong' : run.status === 'Running' ? 'neutral' : 'alert'}
        >
          {SCHEDULE_RUN_STATUS_LABEL[run.status]}
        </StatusTag>
        {run.isApplied && <StatusTag tone="strong">Đã áp dụng</StatusTag>}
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
        <Row label="Giá trị mục tiêu">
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
          consequence="Tạo hội đồng, lượt review và tính LockAt cho mọi nhóm được xếp. Mỗi pha chỉ áp dụng được một lần; mốc chưa chuyển trạng thái cho tới khi công bố."
          pending={apply.isPending}
          onConfirm={() => apply.mutateAsync()}
        />
      )}
      {apply.error && (
        <ProblemNotice
          error={apply.error}
          messages={SCH_MESSAGES}
          action={<BlockerList error={apply.error} />}
        />
      )}
    </li>
  );
}

/** SCR-25 — FR-SCH-02, 05, 06, 09: sinh slot, chạy pha 1 / pha 2, so sánh và áp dụng. */
export default function SchedulePage() {
  const { working, roundId, round, picker } = useScheduleRound(ROUTES.pmSchedule);
  const slots = useRoundTimeSlots(roundId);
  const runs = useScheduleRuns(roundId);
  const generate = useGenerateTimeSlots(roundId);
  const phase1 = useStartScheduleRun(roundId);
  const phase2 = useStartRoomAssignmentRun(roundId);
  const [weights, setWeights] = useState<StartScheduleRunRequest>({});
  const [dates, setDates] = useState<string[]>([]);

  const body = Object.fromEntries(
    Object.entries(weights).filter(([, v]) => v !== undefined && !Number.isNaN(v)),
  ) as StartScheduleRunRequest;

  const addDates = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    void generate.mutateAsync({ reviewDates: dates }).then(
      () => setDates([]),
      () => undefined,
    );
  };

  if (working.isLoading) {
    return (
      <Page title="Lượt xếp lịch">
        <Skeleton rows={6} />
      </Page>
    );
  }
  if (!roundId) {
    return (
      <Page title="Lượt xếp lịch" back={{ to: ROUTES.home, label: 'Trang chủ' }}>
        <Note>Kỳ hiện tại chưa có mốc nào. Tạo chuỗi mốc ở màn Chuỗi mốc.</Note>
      </Page>
    );
  }

  const slotsByDay = new Map<string, number>();
  for (const s of slots.data ?? []) {
    const d = formatDate(s.startAt);
    slotsByDay.set(d, (slotsByDay.get(d) ?? 0) + 1);
  }

  return (
    <Page
      title="Lượt xếp lịch"
      description="Sinh slot theo ngày review, chạy thuật toán xếp nhóm (pha 1), áp dụng, rồi gán phòng (pha 2)."
      back={{ to: ROUTES.home, label: 'Trang chủ' }}
      actions={
        <>
          {picker}
          <Button asChild variant="outline" className="h-9 px-3">
            <Link to={ROUTES.pmScheduleBoard(roundId)}>Mở bảng lịch</Link>
          </Button>
        </>
      }
    >
      {round && round.status !== 'Scheduling' && round.status !== 'SlotRegistration' && (
        <Note className="mb-6">
          Mốc đang ở trạng thái {round.status}. Chạy xếp lịch cần mốc ở Scheduling; sinh slot chỉ
          được khi chưa qua SlotRegistration.
        </Note>
      )}

      <Section
        id="slots"
        title="Slot của mốc"
        aside={slots.data ? `${formatCount(slots.data.length)} slot` : undefined}
      >
        <form onSubmit={addDates} className="mb-4 flex flex-wrap items-end gap-3">
          <Field
            label="Thêm ngày review"
            hint="Mỗi ngày sinh đủ số khuôn đang hoạt động; ngày đã có được bỏ qua"
          >
            {(a) => (
              <Input
                {...a}
                type="date"
                value=""
                onChange={(e) =>
                  e.target.value &&
                  !dates.includes(e.target.value) &&
                  setDates([...dates, e.target.value])
                }
              />
            )}
          </Field>
          <div className="flex flex-wrap gap-2 text-sm">
            {dates.map((d) => (
              <button
                key={d}
                type="button"
                className="tag"
                onClick={() => setDates(dates.filter((x) => x !== d))}
                aria-label={`Bỏ ngày ${d}`}
              >
                {d} ✕
              </button>
            ))}
          </div>
          <Button
            type="submit"
            disabled={dates.length === 0 || generate.isPending}
            className="h-9 px-3"
          >
            Sinh slot
          </Button>
        </form>
        {generate.error && (
          <ProblemNotice error={generate.error} messages={SCH_MESSAGES} className="mb-3" />
        )}
        <Loaded query={slots} rows={2}>
          {() =>
            slotsByDay.size === 0 ? (
              <Note>Mốc chưa có slot nào. Chọn ngày review rồi bấm Sinh slot.</Note>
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

      <Section id="run" title="Chạy thuật toán" aside="Để trống = dùng trọng số mặc định">
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
          {WEIGHTS.map((w) => (
            <Field
              key={w.key}
              label={w.label}
              hint={`Mặc định ${w.def}${w.phase2 ? ' · chỉ pha 2' : ''}`}
            >
              {(a) => (
                <Input
                  {...a}
                  type="number"
                  min={0}
                  step={0.1}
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
        <div className="mt-4 flex flex-wrap gap-2">
          <Button
            type="button"
            disabled={phase1.isPending}
            onClick={() => phase1.mutate(body)}
            className="h-9 px-3"
          >
            Chạy pha 1 — xếp nhóm
          </Button>
          <Button
            type="button"
            variant="outline"
            disabled={phase2.isPending}
            onClick={() => phase2.mutate(body)}
            className="h-9 px-3"
          >
            Chạy pha 2 — gán phòng
          </Button>
        </div>
        {(phase1.error || phase2.error) && (
          <ProblemNotice
            error={phase1.error ?? phase2.error}
            messages={SCH_MESSAGES}
            className="mt-3"
          />
        )}
      </Section>

      <Section id="runs" title="Các lần chạy" aside="Mới nhất trước — so sánh rồi áp dụng một phương án">
        <Loaded query={runs} rows={3}>
          {(list) =>
            list.length === 0 ? (
              <Note>Chưa chạy lần nào.</Note>
            ) : (
              <ul className="space-y-3">
                {list.map((r) => (
                  <RunCard key={r.id} run={r} />
                ))}
              </ul>
            )
          }
        </Loaded>
      </Section>
    </Page>
  );
}
