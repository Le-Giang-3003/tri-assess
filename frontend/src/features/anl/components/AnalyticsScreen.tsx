import { RefreshCw } from 'lucide-react';
import { Link, useSearchParams } from 'react-router';

import { Note } from '@/components/common/DataList';
import { Field, Select } from '@/components/common/Field';
import { Loaded } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { useRounds, useTeam } from '@/features/acd/api/acd-api';
import { useTeamAccess } from '@/features/reg/api/reg-api';
import { formatDateTime } from '@/lib/format';
import { ApiError } from '@/lib/problem-details';

import { useEarlyWarnings, useSyncRepository, useTeamAnalytics } from '../api/anl-api';
import { ANL_MESSAGES, WARNING_LABEL } from '../labels';
import type { WeeklyCommit } from '../types';

const pct = (v: number | null) => (v === null ? '—' : `${v.toFixed(1)}%`);

function WeeklyBars({ weeks }: { weeks: WeeklyCommit[] }) {
  const max = Math.max(1, ...weeks.map((w) => w.commitCount));
  return (
    <ul className="flex h-16 items-end gap-1" aria-label="Commit theo tuần ISO">
      {weeks.map((w) => (
        <li key={w.isoWeek} className="flex h-full flex-1 flex-col items-center gap-1">
          {/* Khung riêng cho cột: chiều cao % tính trên phần còn lại sau nhãn tuần, nên cột không bị ép lùn. */}
          <span className="flex w-full flex-1 items-end">
            <span
              className="bg-foreground block w-full"
              style={{ height: `${(w.commitCount / max) * 100}%` }}
              title={`Tuần ${w.isoWeek}: ${w.commitCount} commit`}
            />
          </span>
          <span className="text-muted-foreground text-[10px]">{w.isoWeek}</span>
        </li>
      ))}
    </ul>
  );
}

/**
 * SCR-36 (GVHD, PM) và SCR-56 (nhóm) — FR-ANL-03, FR-ANL-04. Chỉ đọc; nút đồng bộ (FR-ANL-01)
 * chỉ hiện cho PM và GVHD của nhóm. Thành viên hội đồng nhận 403 trước khi khoá đánh giá (BR-31):
 * `ProblemNotice` hiện lý do thay vì lỗi.
 */
export function AnalyticsScreen({ teamId }: { teamId: number }) {
  const [params, setParams] = useSearchParams();
  const team = useTeam(teamId);
  const rounds = useRounds(team.data?.termId);
  const roundList = [...(rounds.data ?? [])].sort((a, b) => a.sequence - b.sequence);
  const roundId = Number(params.get('round')) || undefined;
  const access = useTeamAccess(teamId);
  const analytics = useTeamAnalytics(teamId, roundId);
  const warnings = useEarlyWarnings(teamId, roundId);
  const sync = useSyncRepository(teamId);
  const canSync = access.isPm || access.isSupervisor;
  const tooSoon =
    sync.error instanceof ApiError && sync.error.problem.code === 'REPOSITORY_SYNC_TOO_SOON';

  return (
    <div className="space-y-8">
      <div className="flex flex-wrap items-end gap-4">
        <Field
          label="Mốc"
          hint="Chọn mốc để xem cột khai báo và cảnh báo sớm."
          className="max-w-sm"
        >
          {(a) => (
            <Select
              {...a}
              className="pointer-coarse:h-11"
              value={roundId ?? ''}
              onChange={(e) =>
                setParams(e.target.value ? { round: e.target.value } : {}, { replace: true })
              }
            >
              <option value="">Không chọn</option>
              {roundList.map((r) => (
                <option key={r.id} value={r.id}>
                  {r.name}
                </option>
              ))}
            </Select>
          )}
        </Field>
        {canSync && (
          <Button
            variant="default"
            className="h-10"
            disabled={sync.isPending}
            onClick={() => sync.mutate()}
          >
            <RefreshCw aria-hidden="true" /> Đồng bộ repository
          </Button>
        )}
      </div>
      {tooSoon && <Note dismissible>{ANL_MESSAGES.REPOSITORY_SYNC_TOO_SOON}</Note>}
      {sync.error && !tooSoon && <ProblemNotice error={sync.error} messages={ANL_MESSAGES} />}

      <Loaded query={analytics} rows={8} messages={ANL_MESSAGES}>
        {(data) => (
          <Section
            id="contribution"
            title="Đóng góp theo commit"
            aside={data.lastSyncedAt ? `Đồng bộ ${formatDateTime(data.lastSyncedAt)}` : undefined}
          >
            {/* Chưa có repository thì cả biểu đồ lẫn bảng chỉ toàn dấu gạch — nói lý do và chỉ đường. */}
            {data.repositoryFullName === null ? (
              <div className="space-y-3">
                <Note>Nhóm chưa khai repository — chưa có số liệu commit.</Note>
                {access.isLeader && (
                  <Button asChild variant="create">
                    <Link to={ROUTES.teamRepository}>Khai repository</Link>
                  </Button>
                )}
              </div>
            ) : (
              <>
                <p className="text-muted-foreground mb-4 text-sm">
                  {data.repositoryFullName} · {data.contributingCommitCount} commit (bỏ{' '}
                  {data.mergeCommitCount} merge) · {data.pullRequestCount} PR,{' '}
                  {pct(data.pullRequestReviewRatioPercent)} có review
                </p>
                <WeeklyBars weeks={data.weeklyCommits} />
                <div
                  className="record-scroll tbl-wrap mt-6"
                  role="region"
                  aria-label="Bảng đóng góp, cuộn để xem đầy đủ"
                  tabIndex={0}
                >
                  <table className="ledger min-w-[44rem]">
                    <caption className="sr-only">
                      Tỉ lệ đóng góp từng sinh viên: khai báo so với commit thực tế
                    </caption>
                    <thead>
                      <tr>
                        <th scope="col">Sinh viên</th>
                        <th scope="col">GitHub</th>
                        <th scope="col" className="num">
                          Khai báo
                        </th>
                        <th scope="col" className="num">
                          Commit
                        </th>
                        <th scope="col" className="num">
                          Lệch
                        </th>
                        <th scope="col" className="num">
                          Đường dẫn phụ trách
                        </th>
                        <th scope="col" className="num">
                          Số commit
                        </th>
                      </tr>
                    </thead>
                    <tbody>
                      {data.students.map((s) => (
                        <tr key={s.studentId}>
                          <td>
                            {s.studentName}
                            {s.studentCode && (
                              <span className="text-muted-foreground"> · {s.studentCode}</span>
                            )}
                          </td>
                          <td>
                            {s.gitHubUsername ?? (
                              <span className="text-muted-foreground">Chưa khai</span>
                            )}
                          </td>
                          <td className="num">{pct(s.declaredSharePercent)}</td>
                          <td className="num">{pct(s.commitSharePercent)}</td>
                          <td className="num">{pct(s.deltaPercent)}</td>
                          <td className="num">{pct(s.ownedPathCommitSharePercent)}</td>
                          <td className="num">{s.commitCount}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </>
            )}
          </Section>
        )}
      </Loaded>

      {roundId && (
        <Section id="warnings" title="Cảnh báo sớm">
          <Loaded query={warnings} rows={3} messages={ANL_MESSAGES}>
            {(set) =>
              set.evaluatedAgainstFrameworkCode === null ? (
                <Note>
                  Mốc này chưa có khung đánh giá được công bố nên chưa có ngưỡng để cảnh báo.
                </Note>
              ) : set.warnings.length === 0 ? (
                <p className="text-sm">
                  Không có cảnh báo theo khung {set.evaluatedAgainstFrameworkCode}.
                </p>
              ) : (
                <ul className="record-scroll divide-border divide-y text-sm" tabIndex={0}>
                  {set.warnings.map((w, i) => (
                    <li key={i} className="py-2">
                      <strong>{WARNING_LABEL[w.key]}</strong>
                      {w.studentName && ` — ${w.studentName}`}: {w.value} (ngưỡng {w.threshold})
                    </li>
                  ))}
                </ul>
              )
            }
          </Loaded>
        </Section>
      )}
    </div>
  );
}
