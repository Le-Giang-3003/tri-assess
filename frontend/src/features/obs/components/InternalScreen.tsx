import { AlertTriangle, Clock, Lock, Save } from 'lucide-react';
import { Tabs } from 'radix-ui';
import { useEffect, useState } from 'react';
import { Link } from 'react-router';

import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded, Skeleton } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import { useSubmission } from '@/features/evd/api/evd-api';
import { useTeamAccess } from '@/features/reg/api/reg-api';
import { formatDateTime, formatShortDateTime } from '@/lib/format';
import { ApiError } from '@/lib/problem-details';

import {
  useIndividualEligibility,
  useInternalJudgments,
  useOgaScores,
  useSaveInternalJudgments,
  useSaveOgaScores,
} from '../api/obs-api';
import { useTeamRound } from '../hooks/useTeamRound';
import { OBS_MESSAGES } from '../labels';
import type { OgaScoreSet } from '../types';
import { EligibilityTable } from './EligibilityTable';
import { JudgmentTable } from './JudgmentTable';
import { RoundPicker } from './RoundPicker';
import { SourceBadge } from './SourceBadge';

function shortReportTitle(name: string, reportNo: number): string {
  return name.replace(new RegExp(`\\s*\\(Report\\s*${reportNo}\\)\\s*$`, 'i'), '').trim() || name;
}

export function OgaTable({
  data,
  canEdit,
  isPm,
  teamId,
}: {
  data: OgaScoreSet;
  canEdit: boolean;
  isPm: boolean;
  teamId: number;
}) {
  const save = useSaveOgaScores(teamId);
  const [draft, setDraft] = useState<Record<string, string>>({});

  const key = (studentId: number, reportNo: number) => `${studentId}-${reportNo}`;
  const entries = Object.entries(draft).filter(([, v]) => v !== '');

  const isComponentsMissing =
    save.error instanceof ApiError && save.error.code === 'OGA_COMPONENTS_NOT_CONFIGURED';
  const studentsBelowMinCount = data.students.filter((s) => s.partsBelowMinimum.length > 0).length;

  return (
    <div className="space-y-3">
      {studentsBelowMinCount > 0 && (
        <div
          role="status"
          className="border-status-warning/40 bg-status-warning-bg text-status-warning flex items-center gap-2 rounded-md border px-3 py-2 text-sm"
        >
          <AlertTriangle className="size-4 shrink-0" aria-hidden="true" />
          <span>
            <strong className="figures">{studentsBelowMinCount}</strong> sinh viên đang có phần điểm
            dưới ngưỡng sàn.
          </span>
        </div>
      )}
      {data.lock.lockedReportNumbers.length > 0 && (
        <Note icon={Lock}>
          Các phần {data.lock.lockedReportNumbers.join(', ')} đã khoá vì buổi hội đồng của nhóm đã
          bắt đầu. Gửi điểm của phần đã khoá sẽ bị từ chối cả request.
        </Note>
      )}

      <div
        className="usr-table-scroll record-scroll"
        role="region"
        aria-label="Bảng điểm OGA"
        tabIndex={0}
      >
        <table className="ledger">
          <caption className="sr-only">
            Điểm OGA từng sinh viên theo phần báo cáo.{' '}
            {data.components
              .map((c) => `${c.name}: trọng số ${c.weightPercent}%, sàn ${c.minPartScore}`)
              .join('; ')}
          </caption>
          <thead>
            <tr>
              <th
                scope="col"
                className="bg-surface-subtle border-border sticky left-0 z-10 min-w-44 border-r"
              >
                Sinh viên
              </th>
              {data.components.map((c) => (
                <th key={c.reportNo} scope="col" className="num">
                  <div className="text-foreground">
                    <span className="sr-only">{c.name} — </span>R{c.reportNo}
                  </div>
                  <div className="figures text-muted-foreground text-xs font-normal">
                    {c.weightPercent}% · ≥ {c.minPartScore}
                  </div>
                </th>
              ))}
              <th scope="col" className="num">
                OGA hiện tại
              </th>
            </tr>
          </thead>
          <tbody>
            {data.students.map((s) => (
              <tr key={s.studentId} className="align-middle">
                <td className="bg-surface border-border sticky left-0 z-10 min-w-44 border-r whitespace-nowrap">
                  <div className="font-medium whitespace-nowrap">{s.studentName}</div>
                  {s.studentCode && (
                    <div className="figures text-muted-foreground text-xs whitespace-nowrap">
                      {s.studentCode}
                    </div>
                  )}
                </td>
                {s.parts.map((p) => {
                  const comp = data.components.find((c) => c.reportNo === p.reportNo);
                  const minScore = comp?.minPartScore ?? 0;
                  const draftVal = draft[key(s.studentId, p.reportNo)];
                  const hasDraft = draftVal !== undefined && draftVal !== '';
                  const effectiveScore = hasDraft ? Number(draftVal) : p.score;
                  const belowMin =
                    effectiveScore !== null &&
                    !Number.isNaN(effectiveScore) &&
                    effectiveScore < minScore;

                  return (
                    <td key={p.reportNo} className="num whitespace-nowrap">
                      {canEdit && !p.isLocked ? (
                        <div className="flex flex-col items-end gap-1">
                          <Input
                            aria-label={`Điểm phần ${p.reportNo} của ${s.studentName}`}
                            type="number"
                            min={0}
                            max={10}
                            step="0.1"
                            className={`figures ml-auto w-16 text-right ${
                              hasDraft ? 'border-primary' : ''
                            }`}
                            placeholder={p.score === null ? '—' : String(p.score)}
                            value={draftVal ?? ''}
                            onChange={(e) =>
                              setDraft((d) => ({
                                ...d,
                                [key(s.studentId, p.reportNo)]: e.target.value,
                              }))
                            }
                          />
                          {belowMin && (
                            <span className="text-status-warning inline-flex items-center gap-0.5 text-xs">
                              <AlertTriangle className="size-3" aria-hidden="true" />
                              Dưới sàn
                            </span>
                          )}
                        </div>
                      ) : (
                        <div className="inline-flex items-center justify-end gap-1">
                          {p.isLocked && (
                            <Lock
                              className="text-muted-foreground size-3 shrink-0"
                              aria-label="Đã khoá"
                            />
                          )}
                          <span
                            className={`figures ${
                              p.isBelowMinimum ? 'text-status-error font-medium' : ''
                            }`}
                          >
                            {p.score ?? '—'}
                          </span>
                          {p.isBelowMinimum && (
                            <AlertTriangle
                              className="text-status-error size-3.5 shrink-0"
                              aria-label="Dưới điểm sàn"
                            />
                          )}
                        </div>
                      )}
                    </td>
                  );
                })}
                <td className="num font-semibold whitespace-nowrap">{s.currentOga ?? '—'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {data.components.length > 0 && (
        <details className="text-muted-foreground text-xs">
          <summary className="hover:text-foreground w-fit cursor-pointer select-none">
            Tên đầy đủ các báo cáo (R1–R{data.components.length})
          </summary>
          <ul className="mt-2 grid gap-1 sm:grid-cols-2 lg:grid-cols-3">
            {data.components.map((c) => (
              <li key={c.reportNo} className="figures">
                <span className="text-foreground font-medium">R{c.reportNo}</span>:{' '}
                {shortReportTitle(c.name, c.reportNo)} ({c.weightPercent}%, sàn ≥ {c.minPartScore})
              </li>
            ))}
          </ul>
        </details>
      )}
      {canEdit && (
        <div className="flex flex-wrap items-center gap-3">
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
            <Save className="size-4" aria-hidden="true" />
            Lưu điểm OGA{entries.length > 0 ? ` (${entries.length})` : ''}
          </Button>
          {entries.length > 0 && (
            <Button
              type="button"
              variant="ghost"
              size="sm"
              disabled={save.isPending}
              onClick={() => setDraft({})}
            >
              Huỷ thay đổi
            </Button>
          )}
        </div>
      )}
      {save.error && (
        <ProblemNotice
          error={save.error}
          messages={OBS_MESSAGES}
          action={
            isComponentsMissing && isPm ? (
              <Link to={ROUTES.pmTerms} className="text-sm underline">
                Mở màn cấu hình kỳ
              </Link>
            ) : undefined
          }
        />
      )}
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
  const submission = useSubmission(round.roundId, teamId);
  const [now, setNow] = useState(() => Date.now());
  const lockAt = submission.data?.lockAt;
  const isSealed = Boolean(internal.data?.sealedAt);

  useEffect(() => {
    if (!lockAt || isSealed) return;
    const id = window.setInterval(() => setNow(Date.now()), 60_000);
    return () => window.clearInterval(id);
  }, [lockAt, isSealed]);

  if (round.isPending) return <Skeleton rows={6} />;
  if (!round.roundId) return <Note>Kỳ của nhóm chưa có mốc nào.</Note>;

  const isOverdueLock = lockAt ? Date.parse(lockAt) < now : false;
  const pending = internal.data?.claims.filter((c) => c.status === null).length ?? 0;
  const warned = eligibility.data?.filter((e) => !e.isEligible).length ?? 0;

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <RoundPicker round={round} />
        <div className="flex flex-wrap items-center gap-2">
          <SourceBadge source="Internal" note="GVHD" />
          {internal.data?.sealedAt ? (
            <StatusTag tone="success">
              <Lock className="size-3" aria-hidden="true" />
              Niêm phong {formatShortDateTime(internal.data.sealedAt)}
            </StatusTag>
          ) : (
            lockAt && (
              <StatusTag tone={isOverdueLock ? 'alert' : 'warning'}>
                <Clock className="size-3" aria-hidden="true" />
                Hạn niêm phong: {formatDateTime(lockAt)}
              </StatusTag>
            )
          )}
        </div>
      </div>

      <Tabs.Root defaultValue="judgments" className="space-y-4">
        <Tabs.List aria-label="Phần đánh giá Internal" className="flex flex-wrap gap-1.5">
          {(
            [
              ['judgments', 'Nhận định', pending ? `${pending} chưa ghi` : ''],
              ['oga', 'Điểm OGA', ''],
              ['eligibility', 'Điều kiện cá nhân', warned ? `${warned} cảnh báo` : ''],
            ] as const
          ).map(([value, label, badge]) => (
            <Tabs.Trigger
              key={value}
              value={value}
              className="border-border text-muted-foreground hover:text-foreground data-[state=active]:border-primary data-[state=active]:bg-primary/10 data-[state=active]:text-foreground rounded-lg border px-3 py-2 text-sm font-medium"
            >
              {label}
              {badge && <span className="text-status-warning ml-2 text-xs">{badge}</span>}
            </Tabs.Trigger>
          ))}
        </Tabs.List>

        {/* forceMount: chuyển tab không được làm mất điểm OGA đang gõ dở. */}
        <Tabs.Content value="judgments" forceMount className="data-[state=inactive]:hidden">
          <Section
            id="judgments"
            title="Nhận định Internal"
            aside={
              internal.data?.sealedAt
                ? `Niêm phong ${formatDateTime(internal.data.sealedAt)}`
                : undefined
            }
          >
            <Loaded query={internal} rows={6} messages={OBS_MESSAGES}>
              {(data) => (
                <div className="space-y-3">
                  {data.isReadOnly && <Note icon={Lock}>{OBS_MESSAGES.OBSERVATION_SEALED}</Note>}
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
        </Tabs.Content>

        <Tabs.Content value="oga" forceMount className="data-[state=inactive]:hidden">
          <Section
            id="oga"
            title="Điểm OGA"
            hint="Báo cáo 1–6 khoá khi Hội đồng 1.1 bắt đầu; Báo cáo 7 khoá khi Hội đồng 1.2 bắt đầu"
          >
            <Loaded query={oga} rows={5} messages={OBS_MESSAGES}>
              {(data) => (
                <OgaTable
                  data={data}
                  canEdit={access.isSupervisor}
                  isPm={access.isPm}
                  teamId={teamId}
                />
              )}
            </Loaded>
          </Section>
        </Tabs.Content>

        <Tabs.Content value="eligibility" forceMount className="data-[state=inactive]:hidden">
          <Section
            id="eligibility"
            title="Điều kiện cá nhân"
            hint="Tính lại mỗi lần đọc từ điểm OGA và tỉ lệ dự họp; sinh viên chưa đạt vẫn dự Hội đồng 1.1 để xét chính thức (BR-39)"
          >
            <Loaded query={eligibility} rows={4} messages={OBS_MESSAGES}>
              {(list) => <EligibilityTable list={list} />}
            </Loaded>
          </Section>
        </Tabs.Content>
      </Tabs.Root>
    </div>
  );
}
