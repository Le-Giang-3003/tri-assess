import { AlertTriangle, RefreshCw } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router';

import { Note } from '@/components/common/DataList';
import { Field, Select } from '@/components/common/Field';
import { Loaded, Skeleton } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { WeeklyCommitChart } from '@/components/common/WeeklyCommitChart';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { useTeamRound } from '@/features/obs/hooks/useTeamRound';
import { useTeamAccess } from '@/features/reg/api/reg-api';
import { formatCount, formatDate, formatDateTime, formatDecimal } from '@/lib/format';
import { ApiError } from '@/lib/problem-details';
import { weekEnd, weekSpan } from '@/lib/weeks';

import { useEarlyWarnings, useSyncRepository, useTeamAnalytics } from '../api/anl-api';
import { ANL_MESSAGES, WARNING_LABEL, WARNING_UNIT } from '../labels';
import type { TeamAnalytics } from '../types';
import { StudentContributions } from './StudentContributions';
import { SyncProgress } from './SyncProgress';

/** Commit không khớp GitHub username nào của nhóm: lý do mọi bạn cùng 0% dù nhóm có commit. */
function UnmatchedNotice({ data, isInTeam }: { data: TeamAnalytics; isInTeam: boolean }) {
  const unmatched =
    data.contributingCommitCount - data.students.reduce((sum, s) => sum + s.commitCount, 0);
  if (unmatched <= 0) return null;
  const undeclared = data.students.filter((s) => s.gitHubUsername === null).length;

  return (
    <div className="border-status-warning/60 bg-status-warning-bg flex items-start gap-2 rounded-md border px-3 py-2 text-sm">
      <AlertTriangle className="text-status-warning mt-0.5 size-4 shrink-0" aria-hidden="true" />
      <div>
        <p className="font-semibold">Chưa biết {formatCount(unmatched)} commit là của ai</p>
        {undeclared > 0 ? (
          <p>
            {undeclared}/{data.students.length} sinh viên chưa khai GitHub username. Mỗi bạn vào{' '}
            {isInTeam ? (
              <Link to={ROUTES.account} className="underline">
                Tài khoản
              </Link>
            ) : (
              'Tài khoản'
            )}{' '}
            để khai, sau đó bảng dưới sẽ có số.
          </p>
        ) : (
          <p>
            Cả nhóm đã khai GitHub username, nhưng các commit này mang tên tài khoản khác, hoặc
            email ghi trong commit chưa gắn với tài khoản GitHub nào.
          </p>
        )}
      </div>
    </div>
  );
}

function Tiles({ data }: { data: TeamAnalytics }) {
  const weeks = data.weeklyCommits;
  const from = weeks[0]?.weekStart;
  const to = weeks.at(-1)?.weekStart;
  const reviewRatio = data.pullRequestReviewRatioPercent;
  const tiles = [
    {
      label: 'Số commit',
      value: formatCount(data.contributingCommitCount),
      note:
        data.mergeCommitCount > 0 &&
        `không tính ${formatCount(data.mergeCommitCount)} lần gộp nhánh`,
    },
    {
      label: 'Tuần có commit',
      value: weeks.length ? `${weeks.length}/${weekSpan(weeks)}` : '0',
      note: from && to && `${formatDate(from)} – ${formatDate(weekEnd(to))}`,
    },
    {
      label: 'Pull request',
      value: formatCount(data.pullRequestCount),
      note: 'lần xin gộp code',
    },
    {
      label: 'Được review',
      // API trả tỉ lệ; quy lại ra số pull request cho dễ hình dung.
      value:
        reviewRatio === null
          ? '—'
          : `${Math.round((reviewRatio * data.pullRequestCount) / 100)}/${data.pullRequestCount}`,
      note: reviewRatio === null ? 'chưa có pull request nào' : 'pull request có người xem',
    },
  ];
  return (
    <ul aria-label="Số liệu chung của nhóm" className="grid grid-cols-2 gap-4 lg:grid-cols-4">
      {tiles.map((t) => (
        <li key={t.label} className="bg-card border-border rounded-xl border p-4">
          <p className="text-sm font-medium">{t.label}</p>
          <p className="figures text-2xl font-semibold">{t.value}</p>
          {t.note && <p className="text-muted-foreground text-sm">{t.note}</p>}
        </li>
      ))}
    </ul>
  );
}

/**
 * SCR-36 (GVHD, PM) và SCR-56 (nhóm) — FR-ANL-03, FR-ANL-04. Chỉ đọc; nút đồng bộ (FR-ANL-01)
 * chỉ hiện cho PM, GVHD và leader của nhóm. Thành viên hội đồng nhận 403 trước khi khoá đánh
 * giá (BR-31): `ProblemNotice` hiện lý do thay vì lỗi.
 */
export function AnalyticsScreen({ teamId }: { teamId: number }) {
  const round = useTeamRound(teamId);
  const access = useTeamAccess(teamId);
  // Biết mốc rồi mới hỏi số liệu, để không hỏi hai lần; đọc mốc hỏng thì vẫn hiện phần commit.
  const isRoundSettled = !!round.roundId || !round.isPending || !!round.error;
  const analytics = useTeamAnalytics(isRoundSettled ? teamId : undefined, round.roundId);
  const warnings = useEarlyWarnings(teamId, round.roundId);
  const sync = useSyncRepository(teamId);
  // Giữ vòng tròn ở 100% một nhịp để người bấm kịp thấy là đã xong.
  const [isSyncDone, setIsSyncDone] = useState(false);
  // Leader chưa khai repository thì đã có nút "Khai repository"; đồng bộ lúc đó chỉ báo lỗi.
  const canSync =
    access.isPm || access.isSupervisor || (access.isLeader && !!analytics.data?.repositoryFullName);
  const tooSoon =
    sync.error instanceof ApiError && sync.error.problem.code === 'REPOSITORY_SYNC_TOO_SOON';

  if (!isRoundSettled) return <Skeleton rows={8} />;

  const currentRoundId = round.list.find((r) => r.status !== 'Closed')?.id;
  const lastSyncedAt = analytics.data?.lastSyncedAt;

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end gap-4">
        {round.list.length > 0 && (
          <Field
            label="Mốc đang xem"
            hint="Đổi mốc thì phần nhóm tự khai và cảnh báo sớm đổi theo. Số commit luôn tính từ đầu tới nay."
            className="w-full sm:w-auto sm:max-w-sm"
          >
            {(a) => (
              <Select
                {...a}
                className="pointer-coarse:h-11"
                value={round.roundId ?? ''}
                onChange={(e) => round.setRound(e.target.value)}
              >
                {round.list.map((r) => (
                  <option key={r.id} value={r.id}>
                    {r.name}
                    {r.id === currentRoundId && ' (mốc hiện tại)'}
                  </option>
                ))}
              </Select>
            )}
          </Field>
        )}
        {/* Cao bằng ô chọn mốc nên luôn ngang hàng với nó; khung hẹp thì chữ xuống dòng, không phải nút. */}
        <div className="flex min-h-10 grow basis-68 items-center justify-end gap-4">
          {analytics.data?.repositoryFullName && (
            <p role="status" className="text-muted-foreground grow text-sm md:text-right">
              {sync.isPending
                ? 'Đang lấy dữ liệu từ GitHub…'
                : lastSyncedAt
                  ? `Cập nhật từ GitHub ${formatDateTime(lastSyncedAt)}`
                  : 'Chưa cập nhật từ GitHub lần nào'}
            </p>
          )}
          {(sync.isPending || isSyncDone) && <SyncProgress isDone={!sync.isPending} />}
          {canSync && (
            <Button
              variant="default"
              className="h-10"
              disabled={sync.isPending}
              onClick={() =>
                sync.mutate(undefined, {
                  onSuccess: () => {
                    setIsSyncDone(true);
                    setTimeout(() => setIsSyncDone(false), 800);
                  },
                })
              }
            >
              <RefreshCw
                aria-hidden="true"
                className={sync.isPending ? 'motion-safe:animate-spin' : undefined}
              />{' '}
              Đồng bộ lại
            </Button>
          )}
        </div>
      </div>
      {round.error && <ProblemNotice error={round.error} />}
      {tooSoon && <Note dismissible>{ANL_MESSAGES.REPOSITORY_SYNC_TOO_SOON}</Note>}
      {sync.error && !tooSoon && <ProblemNotice flash error={sync.error} messages={ANL_MESSAGES} />}

      <Loaded query={analytics} rows={8} messages={ANL_MESSAGES}>
        {(data) =>
          // Chưa có repository thì cả biểu đồ lẫn bảng chỉ toàn dấu gạch — nói lý do và chỉ đường.
          data.repositoryFullName === null ? (
            <Section id="contribution" title="Mỗi bạn đóng góp bao nhiêu?">
              <div className="space-y-3">
                <Note>Nhóm chưa khai repository — chưa có số liệu commit.</Note>
                {access.isLeader && (
                  <Button asChild variant="create">
                    <Link to={ROUTES.teamRepository}>Khai repository</Link>
                  </Button>
                )}
              </div>
            </Section>
          ) : (
            <>
              <UnmatchedNotice data={data} isInTeam={access.isLeader || access.isMember} />
              <Tiles data={data} />
              <Section
                id="weekly"
                title="Cả nhóm có làm đều theo tuần không?"
                aside={data.repositoryFullName}
              >
                {data.weeklyCommits.length > 0 ? (
                  <WeeklyCommitChart weeks={data.weeklyCommits} />
                ) : (
                  <Note>Chưa có commit nào lấy về từ GitHub nên chưa có gì để vẽ.</Note>
                )}
              </Section>
              <Section id="contribution" title="Mỗi bạn đóng góp bao nhiêu?">
                <StudentContributions data={data} />
              </Section>
            </>
          )
        }
      </Loaded>

      {round.roundId && (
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
                      {w.studentName && ` — ${w.studentName}`}: {formatDecimal(w.value)}
                      {WARNING_UNIT[w.key]}{' '}
                      {/* Ngưỡng in đúng như khung cấu hình: 0,05 mà làm tròn thành 0,1 là nói sai. */}
                      <span className="whitespace-nowrap">
                        (ngưỡng {formatCount(w.threshold)}
                        {WARNING_UNIT[w.key]})
                      </span>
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
