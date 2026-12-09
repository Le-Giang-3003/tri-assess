import { useState } from 'react';

import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { useRoundPicker } from '@/hooks/useRoundPicker';

import { useCarryOverCandidates, useCarryOvers, useCreateCarryOvers } from '../api/tri-api';
import { CARRY_REASON_LABEL, CARRY_STATUS_LABEL, TRI_MESSAGES } from '../labels';
import type { CarryOverCandidate, CarryOverInput } from '../types';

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

function Candidates({ roundId }: { roundId: number }) {
  const query = useCarryOverCandidates(roundId);
  const create = useCreateCarryOvers(roundId);
  const [chosen, setChosen] = useState<Set<string>>(new Set());
  const toggle = (k: string) =>
    setChosen((s) => {
      const next = new Set(s);
      if (!next.delete(k)) next.add(k);
      return next;
    });

  return (
    <Loaded query={query} messages={TRI_MESSAGES}>
      {(rows) => (
        <div className="space-y-3">
          {rows.length === 0 && <Note>Không có nhóm nào cần chuyển sang Council 2.</Note>}
          <ul
            className="record-scroll divide-border divide-y"
            aria-label="Hạng mục cần chuyển"
            tabIndex={0}
          >
            {rows.map((c) => (
              <li key={keyOf(c)} className="py-2.5">
                <label className="flex items-start gap-3 text-sm">
                  <input
                    type="checkbox"
                    className="accent-foreground mt-0.5 size-4"
                    disabled={c.alreadyTransferred}
                    checked={chosen.has(keyOf(c))}
                    onChange={() => toggle(keyOf(c))}
                  />
                  <span>
                    <b>{c.teamCode}</b>
                    {c.studentName && ` · ${c.studentName}`} — {c.itemCode}
                    <span className="text-muted-foreground block">
                      {CARRY_REASON_LABEL[c.reason]} · từ {c.sourceRoundName}
                      {c.alreadyTransferred && ' · đã chuyển'}
                    </span>
                  </span>
                </label>
              </li>
            ))}
          </ul>
          <Button
            disabled={chosen.size === 0 || create.isPending}
            onClick={() =>
              create.mutate(rows.filter((c) => chosen.has(keyOf(c))).map(toInput), {
                onSuccess: () => setChosen(new Set()),
              })
            }
          >
            Chuyển {chosen.size || ''} hạng mục sang Council 2
          </Button>
          {create.error && <ProblemNotice error={create.error} messages={TRI_MESSAGES} />}
        </div>
      )}
    </Loaded>
  );
}

function Transferred({ roundId }: { roundId: number }) {
  const query = useCarryOvers(roundId);
  return (
    <Loaded query={query} messages={TRI_MESSAGES}>
      {(rows) =>
        rows.length === 0 ? null : (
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
                  <StatusTag>{CARRY_STATUS_LABEL[c.status]}</StatusTag>
                </li>
              ))}
            </ul>
          </section>
        )
      }
    </Loaded>
  );
}

/**
 * SCR-29 — chuyển hạng mục chưa đạt sang Council 2 (FR-TRI-14). Chỉ mốc Council 2 nhận; mốc khác
 * server trả ROUND_NOT_SECOND_DEFENSE và màn nói rõ điều đó. Dòng đã chuyển bị khoá, không tick được.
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
      {roundId ? (
        <div className="space-y-6">
          <Candidates roundId={roundId} />
          <Transferred roundId={roundId} />
        </div>
      ) : (
        <Note>Chưa có mốc nào.</Note>
      )}
    </Page>
  );
}
