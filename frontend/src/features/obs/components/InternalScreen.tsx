import { useState } from 'react';

import { Note } from '@/components/common/DataList';
import { Loaded, Skeleton } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { useTeamAccess } from '@/features/reg/api/reg-api';
import { formatDateTime } from '@/lib/format';

import {
  useIndividualEligibility,
  useInternalJudgments,
  useOgaScores,
  useSaveInternalJudgments,
  useSaveOgaScores,
} from '../api/obs-api';
import { useTeamRound } from '../hooks/useTeamRound';
import { OBS_MESSAGES, REASON_LABEL } from '../labels';
import type { OgaScoreSet } from '../types';
import { JudgmentTable } from './JudgmentTable';
import { RoundPicker } from './RoundPicker';

function OgaTable({ data, canEdit, teamId }: { data: OgaScoreSet; canEdit: boolean; teamId: number }) {
  const save = useSaveOgaScores(teamId);
  const [draft, setDraft] = useState<Record<string, string>>({});
  const key = (studentId: number, reportNo: number) => `${studentId}-${reportNo}`;
  const entries = Object.entries(draft).filter(([, v]) => v !== '');

  return (
    <div className="space-y-3">
      {data.lock.lockedReportNumbers.length > 0 && (
        <Note dismissible>
          Các phần {data.lock.lockedReportNumbers.join(', ')} đã khoá vì buổi hội đồng của nhóm đã bắt
          đầu. Gửi điểm của phần đã khoá sẽ bị từ chối cả request.
        </Note>
      )}
      <div className="overflow-x-auto">
        <table className="w-full text-left text-sm">
          <caption className="sr-only">
            Điểm OGA từng sinh viên theo phần báo cáo.{' '}
            {data.components
              .map((c) => `${c.name}: trọng số ${c.weightPercent}%, sàn ${c.minPartScore}`)
              .join('; ')}
          </caption>
          <thead className="text-muted-foreground">
            <tr>
              <th scope="col" className="py-2 pr-4 font-normal">
                Sinh viên
              </th>
              {data.components.map((c) => (
                <th
                  key={c.reportNo}
                  scope="col"
                  className="py-2 pr-3 text-right font-normal"
                  title={`Trọng số ${c.weightPercent}%, sàn ${c.minPartScore}`}
                >
                  {c.name}
                </th>
              ))}
              <th scope="col" className="py-2 text-right font-normal">
                OGA
              </th>
            </tr>
          </thead>
          <tbody>
            {data.students.map((s) => (
              <tr key={s.studentId} className="border-border border-t">
                <td className="py-2 pr-4">{s.studentName}</td>
                {s.parts.map((p) => (
                  <td key={p.reportNo} className="py-2 pr-3 text-right">
                    {canEdit && !p.isLocked ? (
                      <Input
                        aria-label={`Điểm phần ${p.reportNo} của ${s.studentName}`}
                        type="number"
                        min={0}
                        max={10}
                        step="0.1"
                        className="ml-auto w-20"
                        placeholder={p.score === null ? '' : String(p.score)}
                        value={draft[key(s.studentId, p.reportNo)] ?? ''}
                        onChange={(e) => setDraft((d) => ({ ...d, [key(s.studentId, p.reportNo)]: e.target.value }))}
                      />
                    ) : (
                      <span className={p.isBelowMinimum ? 'text-destructive' : undefined}>{p.score ?? '—'}</span>
                    )}
                  </td>
                ))}
                <td className="py-2 text-right tabular-nums">{s.currentOga ?? '—'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {canEdit && (
        <Button
          disabled={save.isPending || entries.length === 0}
          onClick={() =>
            save.mutate(
              entries.map(([k, v]) => {
                const [studentId = 0, reportNo = 0] = k.split('-').map(Number);
                return { studentId, reportNo, score: Number(v) };
              }),
              { onSuccess: () => setDraft({}) },
            )
          }
        >
          Lưu điểm OGA
        </Button>
      )}
      {save.error && <ProblemNotice error={save.error} messages={OBS_MESSAGES} />}
    </div>
  );
}

/**
 * SCR-35 — trụ Internal của GVHD: nhận định ghi tay, điểm OGA và điều kiện cá nhân
 * (FR-OBS-01, 03, 09). GVHD ghi; PM chỉ đọc. Sau niêm phong (BR-40) phần nhận định chỉ đọc.
 */
export function InternalScreen({ teamId }: { teamId: number }) {
  const round = useTeamRound(teamId);
  const access = useTeamAccess(teamId);
  const internal = useInternalJudgments(round.roundId, teamId);
  const save = useSaveInternalJudgments(round.roundId ?? 0, teamId);
  const oga = useOgaScores(teamId);
  const eligibility = useIndividualEligibility(round.roundId, teamId);

  if (round.isPending) return <Skeleton rows={6} />;
  if (!round.roundId) return <Note>Kỳ của nhóm chưa có mốc nào.</Note>;

  return (
    <div className="space-y-10">
      <RoundPicker round={round} />

      <Section
        id="judgments"
        title="Nhận định Internal"
        aside={internal.data?.sealedAt ? `Niêm phong ${formatDateTime(internal.data.sealedAt)}` : undefined}
      >
        <Loaded query={internal} rows={6} messages={OBS_MESSAGES}>
          {(data) => (
            <div className="space-y-3">
              {data.isReadOnly && <Note dismissible>{OBS_MESSAGES.OBSERVATION_SEALED}</Note>}
              <JudgmentTable
                slots={data.claims}
                readOnly={data.isReadOnly || !access.isSupervisor}
                saving={save.isPending}
                error={save.error}
                onSave={(input) => save.mutate([input])}
              />
            </div>
          )}
        </Loaded>
      </Section>

      <Section id="oga" title="Điểm OGA">
        <Loaded query={oga} rows={5} messages={OBS_MESSAGES}>
          {(data) => <OgaTable data={data} canEdit={access.isSupervisor} teamId={teamId} />}
        </Loaded>
      </Section>

      <Section id="eligibility" title="Điều kiện cá nhân" hint="Tính lại mỗi lần đọc từ điểm OGA và tỉ lệ dự họp">
        <Loaded query={eligibility} rows={4} messages={OBS_MESSAGES}>
          {(list) => (
            <ul className="divide-border divide-y text-sm">
              {list.map((s) => (
                <li key={s.studentId} className="py-2">
                  <strong>{s.studentName}</strong> — {s.isEligible ? 'Đủ điều kiện' : 'Chưa đủ điều kiện'}
                  {s.reasonCodes.length > 0 && (
                    <span className="text-muted-foreground"> ({s.reasonCodes.map((c) => REASON_LABEL[c]).join('; ')})</span>
                  )}
                </li>
              ))}
            </ul>
          )}
        </Loaded>
      </Section>
    </div>
  );
}
