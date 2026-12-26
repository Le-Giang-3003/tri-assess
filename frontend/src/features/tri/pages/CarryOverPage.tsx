import { ChevronsRight } from 'lucide-react';
import { useState } from 'react';

import { Note, StatusTag } from '@/components/common/DataList';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { SelectAllCheckbox } from '@/components/common/SelectAllCheckbox';
import { Button } from '@/components/ui/button';
import { useRoundPicker } from '@/hooks/useRoundPicker';
import { formatCount } from '@/lib/format';
import { statusTone } from '@/lib/status-tone';
import { cn } from '@/lib/utils';

import { useCarryOverCandidates, useCarryOvers, useCreateCarryOvers } from '../api/tri-api';
import { CARRY_REASON_LABEL, CARRY_STATUS_LABEL, TRI_MESSAGES } from '../labels';
import type { CarryOver, CarryOverCandidate, CarryOverInput } from '../types';

const keyOf = (c: CarryOverCandidate) => `${c.sourceDecisionId}|${c.studentId ?? ''}|${c.itemCode}`;

function toInput(c: CarryOverCandidate): CarryOverInput {
  return {
    sourceDecisionId: c.sourceDecisionId,
    studentId: c.studentId,
    itemKind: c.itemKind,
    itemCode: c.itemCode,
    reason: c.reason,
  };
}

/** Ba chặng một hạng mục đi qua (FR-TRI-14): chờ chuyển → ở Council 2 → có kết quả. */
function Flow({ waiting, rows }: { waiting: number; rows: CarryOver[] }) {
  const count = (...statuses: CarryOver['status'][]) =>
    rows.filter((r) => statuses.includes(r.status)).length;
  const steps = [
    { title: 'Chờ chuyển', value: waiting, note: 'hạng mục chưa đạt' },
    {
      title: 'Ở Council 2',
      value: count('Pending', 'Scheduled'),
      note: `${count('Scheduled')} đã có lượt`,
    },
    {
      title: 'Có kết quả',
      value: count('Resolved', 'Failed'),
      note: `${count('Failed')} không đạt`,
    },
  ];
  return (
    <ol className="stagger grid grid-cols-1 gap-3 sm:grid-cols-3 sm:gap-8">
      {steps.map((x, i) => (
        <li key={x.title} className="border-border relative rounded-xl border p-4">
          {i < steps.length - 1 && (
            <ChevronsRight
              aria-hidden="true"
              className={cn(
                'absolute top-1/2 -right-6.5 hidden size-5 -translate-y-1/2 sm:block',
                x.value > 0 ? 'flow-next text-primary' : 'text-border',
              )}
            />
          )}
          <p className="text-sm font-semibold">
            {i + 1}. {x.title}
          </p>
          <p className="figures text-2xl font-semibold">{formatCount(x.value)}</p>
          <p className="text-muted-foreground text-sm">{x.note}</p>
        </li>
      ))}
    </ol>
  );
}

function Candidates({ roundId, rows }: { roundId: number; rows: CarryOverCandidate[] }) {
  const create = useCreateCarryOvers(roundId);
  const [chosen, setChosen] = useState<Set<string>>(new Set());
  const [reason, setReason] = useState<CarryOverCandidate['reason'] | null>(null);
  const setMany = (keys: string[], on: boolean) =>
    setChosen((s) => {
      const next = new Set(s);
      for (const k of keys) {
        if (on) next.add(k);
        else next.delete(k);
      }
      return next;
    });

  const waiting = rows.filter((c) => !c.alreadyTransferred);
  if (waiting.length === 0) {
    return (
      <Note>
        Không có hạng mục nào chờ chuyển. Hạng mục xuất hiện ở đây khi một quyết định của Council
        1.1 hoặc 1.2 được công bố với kết luận "Bảo vệ lại (Council 2)".
      </Note>
    );
  }
  const reasons = [...new Set(waiting.map((c) => c.reason))];
  const shown = waiting.filter((c) => !reason || c.reason === reason);
  const teams = [...new Set(shown.map((c) => c.teamId))].map((id) =>
    shown.filter((c) => c.teamId === id),
  );
  // Chỉ gửi những dòng đang thấy: dòng bị bộ lọc ẩn không được chuyển lặng lẽ.
  const selected = shown.filter((c) => chosen.has(keyOf(c)));

  return (
    <div className="space-y-4">
      {reasons.length > 1 && (
        <div role="group" aria-label="Lọc theo lý do" className="flex flex-wrap gap-2">
          {[null, ...reasons].map((k) => (
            <Button
              key={k ?? 'all'}
              type="button"
              size="sm"
              variant={reason === k ? 'default' : 'outline'}
              aria-pressed={reason === k}
              onClick={() => setReason(k)}
            >
              {k ? CARRY_REASON_LABEL[k] : 'Tất cả'}
            </Button>
          ))}
        </div>
      )}
      <SelectAllCheckbox
        total={shown.length}
        selected={selected.length}
        onSelectAll={() => setMany(shown.map(keyOf), true)}
        onClear={() => setMany(shown.map(keyOf), false)}
      />
      <ul
        aria-label="Hạng mục cần chuyển"
        className="stagger grid grid-cols-[repeat(auto-fill,minmax(min(24rem,100%),1fr))] items-start gap-4"
      >
        {teams.map((items) => {
          const keys = items.map(keyOf);
          const all = keys.every((k) => chosen.has(k));
          const code = items[0]!.teamCode;
          return (
            <li key={code} className="border-border space-y-2 rounded-xl border p-4">
              <div className="flex items-center justify-between gap-3">
                <p className="font-semibold">
                  {code}{' '}
                  <span className="text-muted-foreground text-sm font-normal">
                    · {items.length} hạng mục
                  </span>
                </p>
                <Button
                  type="button"
                  size="sm"
                  variant="outline"
                  onClick={() => setMany(keys, !all)}
                >
                  {all ? 'Bỏ chọn nhóm' : 'Chọn cả nhóm'}
                </Button>
              </div>
              <ul className="record-scroll divide-border divide-y">
                {items.map((c) => (
                  <li key={keyOf(c)}>
                    <label className="flex cursor-pointer items-start gap-3 py-2.5 text-sm">
                      <input
                        type="checkbox"
                        className="accent-primary mt-0.5 size-4"
                        checked={chosen.has(keyOf(c))}
                        onChange={(e) => setMany([keyOf(c)], e.target.checked)}
                      />
                      <span className="min-w-0">
                        <b>{c.itemCode}</b> · {c.studentName ?? 'cả nhóm'}
                        <span className="text-muted-foreground block">
                          {CARRY_REASON_LABEL[c.reason]} · từ {c.sourceRoundName}
                        </span>
                      </span>
                    </label>
                  </li>
                ))}
              </ul>
            </li>
          );
        })}
      </ul>
      <div className="border-border bg-surface-raised sticky bottom-3 z-10 flex flex-wrap items-center gap-3 rounded-xl border p-3 shadow-lg dark:shadow-none">
        <p className="text-sm">
          Đã chọn {formatCount(selected.length)} hạng mục của{' '}
          {formatCount(new Set(selected.map((c) => c.teamId)).size)} nhóm
        </p>
        <InlineConfirm
          variant="default"
          label="Chuyển sang Council 2"
          confirmLabel="Xác nhận chuyển"
          disabled={selected.length === 0}
          pending={create.isPending}
          consequence="Nhóm và GVHD nhận thông báo. Council 2 chỉ chấm lại đúng các hạng mục này."
          onConfirm={() =>
            create.mutateAsync(selected.map(toInput)).then(() => setChosen(new Set()))
          }
        />
        {create.error && <ProblemNotice flash error={create.error} messages={TRI_MESSAGES} />}
      </div>
    </div>
  );
}

function Transferred({ rows }: { rows: CarryOver[] }) {
  if (rows.length === 0) return null;
  return (
    <section className="space-y-2">
      <h2 className="text-sm font-medium">Đã chuyển ({rows.length})</h2>
      <ul
        className="record-scroll divide-border divide-y text-sm"
        aria-label="Hạng mục đã chuyển"
        tabIndex={0}
      >
        {rows.map((c) => (
          <li key={c.id} className="flex flex-wrap items-center gap-2 py-2">
            <b>{c.teamCode}</b>
            {c.studentName && <span>{c.studentName}</span>}
            <span>{c.itemCode}</span>
            <StatusTag tone={statusTone(c.status)}>{CARRY_STATUS_LABEL[c.status]}</StatusTag>
          </li>
        ))}
      </ul>
    </section>
  );
}

function Body({ roundId }: { roundId: number }) {
  const candidates = useCarryOverCandidates(roundId);
  const transferred = useCarryOvers(roundId);
  return (
    <Loaded query={candidates} messages={TRI_MESSAGES}>
      {(rows) => (
        <Loaded query={transferred} messages={TRI_MESSAGES}>
          {(done) => (
            <div className="space-y-6">
              <Flow waiting={rows.filter((c) => !c.alreadyTransferred).length} rows={done} />
              <Candidates key={roundId} roundId={roundId} rows={rows} />
              <Transferred rows={done} />
            </div>
          )}
        </Loaded>
      )}
    </Loaded>
  );
}

/**
 * SCR-29 — chuyển hạng mục chưa đạt sang Council 2 (FR-TRI-14). Chỉ mốc Council 2 nhận; mốc khác
 * server trả ROUND_NOT_SECOND_DEFENSE và màn nói rõ điều đó. Dòng đã chuyển nằm ở danh sách "Đã chuyển".
 */
export function CarryOverPage() {
  const { roundId, picker } = useRoundPicker(
    ['Scheduling', 'SlotRegistration'],
    (r) => r.milestoneType === 'SecondDefense',
  );
  return (
    <Page
      title="Chuyển sang Council 2"
      description="Nhóm và sinh viên có hạng mục chưa đạt, lọc theo lý do; chuyển kèm chuỗi bằng chứng."
      actions={picker}
    >
      {roundId ? <Body roundId={roundId} /> : <Note>Chưa có mốc nào.</Note>}
    </Page>
  );
}
