import { Clock, MapPin } from 'lucide-react';

import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Skeleton } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { ROUTES } from '@/constants/routes';
import { useDashboardClock } from '@/hooks/useDashboardClock';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';
import { useMyTeam } from '@/hooks/useMyTeam';
import { formatClock, formatCount, formatDateTime } from '@/lib/format';

import {
  useMyAvailability,
  useMySchedule,
  useScheduleRuns,
  useTeamAvailability,
} from '../api/sch-api';
import {
  SCHEDULE_ALGORITHM_LABEL,
  SCHEDULE_ROLE_LABEL,
  SCHEDULE_RUN_STATUS_LABEL,
} from '../labels';

// ---- Program Manager: Xếp lịch hội đồng (FR-SCH-05, FR-SCH-06, FR-SCH-10) ----

function PmScheduleContent({ roundId, roundName }: { roundId: number; roundName: string }) {
  const runs = useScheduleRuns(roundId);

  if (runs.error) {
    return (
      <ProblemNotice
        error={runs.error}
        action={<RetryButton what="lần chạy xếp lịch" onRetry={() => void runs.refetch()} />}
      />
    );
  }

  if (runs.isLoading) return <Skeleton rows={4} />;

  const runList = runs.data ?? [];
  const latestRun = runList[0];

  return (
    <div className="space-y-4">
      <div className="border-border flex flex-wrap items-center justify-between gap-2 border-b pb-2.5">
        <div className="flex items-center gap-2">
          <span className="text-sm font-medium">{roundName}</span>
          <StatusTag tone={latestRun?.isApplied ? 'strong' : 'neutral'}>
            {latestRun?.isApplied ? 'Đã áp dụng lịch' : 'Chưa áp dụng'}
          </StatusTag>
        </div>
        <span className="figures text-muted-foreground text-xs">
          {formatCount(runList.length)} lần chạy
        </span>
      </div>

      {!latestRun ? (
        <div className="space-y-3">
          <Note>Mốc chưa có lần chạy xếp lịch nào. Hãy chạy pha 1 để giải bài toán xếp nhóm.</Note>
          <PanelLink to={ROUTES.pmSchedule(roundId)}>Mở màn xếp lịch</PanelLink>
        </div>
      ) : (
        <div className="space-y-3">
          <dl className="divide-border divide-y text-sm">
            <div className="flex items-center justify-between py-2">
              <dt className="text-muted-foreground">Lần chạy gần nhất</dt>
              <dd className="flex items-center gap-2">
                <StatusTag
                  tone={
                    latestRun.status === 'Succeeded'
                      ? 'strong'
                      : latestRun.status === 'Infeasible' || latestRun.status === 'Failed'
                        ? 'alert'
                        : 'neutral'
                  }
                >
                  {SCHEDULE_RUN_STATUS_LABEL[latestRun.status]}
                </StatusTag>
                <span className="figures text-muted-foreground text-xs">
                  {SCHEDULE_ALGORITHM_LABEL[latestRun.algorithm]}
                </span>
              </dd>
            </div>

            <div className="flex items-center justify-between py-2">
              <dt className="text-muted-foreground">Quy mô phương án</dt>
              <dd className="figures">
                {formatCount(latestRun.councilCount)} hội đồng ·{' '}
                {formatCount(latestRun.sessionCount)} lượt
              </dd>
            </div>

            {latestRun.objectiveValue !== null && (
              <div className="flex items-center justify-between py-2">
                <dt className="text-muted-foreground">Hàm mục tiêu</dt>
                <dd className="figures">{latestRun.objectiveValue.toFixed(2)}</dd>
              </div>
            )}

            {latestRun.unscheduledTeams !== null && latestRun.unscheduledTeams > 0 && (
              <div className="text-destructive flex items-center justify-between py-2">
                <dt>Nhóm chưa xếp được</dt>
                <dd className="figures font-medium">{formatCount(latestRun.unscheduledTeams)}</dd>
              </div>
            )}
          </dl>

          <div className="pt-1">
            <PanelLink to={ROUTES.pmSchedule(roundId)}>
              So sánh các lần chạy & áp dụng
            </PanelLink>
          </div>
        </div>
      )}
    </div>
  );
}

export function PmSchedulePanel() {
  const { matchedRound, roundList, isLoading, error, refetch } = useWorkingRound([
    'Scheduling',
    'SlotRegistration',
  ]);

  if (isLoading) return <Skeleton rows={4} />;
  if (error) {
    return (
      <ProblemNotice error={error} action={<RetryButton what="mốc xếp lịch" onRetry={refetch} />} />
    );
  }

  const targetRound = matchedRound ?? roundList.find((r) => r.status !== 'Closed') ?? roundList[0];

  if (!targetRound) {
    return (
      <div className="space-y-4">
        <Note>Chưa có mốc nào đang mở đăng ký slot hoặc xếp lịch.</Note>
        <PanelLink to={ROUTES.pmMilestones}>Xem danh sách mốc</PanelLink>
      </div>
    );
  }

  return <PmScheduleContent roundId={targetRound.id} roundName={targetRound.name} />;
}

// ---- Giảng viên: Lịch rảnh (FR-SCH-03) ----

function LecturerAvailabilityContent({
  roundId,
  roundName,
}: {
  roundId: number;
  roundName: string;
}) {
  const avail = useMyAvailability(roundId);

  if (avail.error) {
    return (
      <ProblemNotice
        error={avail.error}
        action={<RetryButton what="lịch rảnh của bạn" onRetry={() => void avail.refetch()} />}
      />
    );
  }

  if (avail.isLoading) return <Skeleton rows={3} />;

  const data = avail.data;
  if (!data) return <Skeleton rows={3} />;

  return (
    <div className="space-y-4">
      <div className="border-border flex flex-wrap items-center justify-between gap-2 border-b pb-2.5">
        <span className="text-sm font-medium">{roundName}</span>
        <StatusTag tone={data.isOpen ? 'strong' : 'neutral'}>
          {data.isOpen ? 'Đang mở đăng ký' : 'Đã đóng'}
        </StatusTag>
      </div>

      <dl className="divide-border divide-y text-sm">
        <div className="flex items-center justify-between py-2">
          <dt className="text-muted-foreground">Số slot đã khai rảnh</dt>
          <dd className="figures font-medium">{formatCount(data.selectedCount)} slot</dd>
        </div>

        <div className="flex items-center justify-between py-2">
          <dt className="text-muted-foreground">Hạn chót</dt>
          <dd>
            {data.deadline ? (
              <span className="figures">{formatDateTime(data.deadline)}</span>
            ) : (
              <Missing>Chưa đặt hạn</Missing>
            )}
          </dd>
        </div>
      </dl>

      <div className="pt-1">
        <PanelLink to={ROUTES.meAvailability(roundId)}>
          {data.isOpen ? 'Khai lịch rảnh của bạn' : 'Xem lịch rảnh đã khai'}
        </PanelLink>
      </div>
    </div>
  );
}

export function LecturerAvailabilityPanel() {
  const { matchedRound, isLoading, error, refetch } = useWorkingRound(['SlotRegistration']);

  if (isLoading) return <Skeleton rows={3} />;
  if (error) {
    return (
      <ProblemNotice
        error={error}
        action={<RetryButton what="mốc đăng ký lịch" onRetry={refetch} />}
      />
    );
  }

  if (!matchedRound) {
    return <Note>Hiện không có mốc nào mở đăng ký lịch rảnh cho giảng viên.</Note>;
  }

  return <LecturerAvailabilityContent roundId={matchedRound.id} roundName={matchedRound.name} />;
}

// ---- Giảng viên: Lịch của tôi (FR-SCH-11) ----

export function LecturerSchedulePanel() {
  const schedule = useMySchedule();

  if (schedule.error) {
    return (
      <ProblemNotice
        error={schedule.error}
        action={<RetryButton what="lịch hội đồng" onRetry={() => void schedule.refetch()} />}
      />
    );
  }

  if (schedule.isLoading) return <Skeleton rows={4} />;

  const items = (schedule.data ?? []).filter((s) => s.status !== 'Cancelled');
  const active = items
    .filter((s) => s.status === 'InProgress' || s.status === 'Scheduled')
    .sort((a, b) => {
      if (a.status !== b.status) return a.status === 'InProgress' ? -1 : 1;
      return Date.parse(a.startAt) - Date.parse(b.startAt);
    });
  const recent = items
    .filter((s) => s.status === 'Completed')
    .sort((a, b) => Date.parse(b.startAt) - Date.parse(a.startAt));
  const shown = active.length > 0 ? active : recent;

  if (shown.length === 0) {
    return (
      <div className="space-y-4">
        <Note>Bạn chưa có buổi hội đồng nào được xếp.</Note>
        <PanelLink to={ROUTES.meSchedule}>Xem trang lịch cá nhân</PanelLink>
      </div>
    );
  }

  return (
    <div className="space-y-4">
      {active.length === 0 && (
        <p className="text-muted-foreground text-xs">Không còn buổi sắp tới — các buổi gần nhất:</p>
      )}
      <ul className="divide-border divide-y text-sm">
        {shown.slice(0, 3).map((item) => (
          <li key={`${item.reviewSessionId}-${item.role}`} className="space-y-1 py-2.5">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <span className="figures font-medium">
                {formatDateTime(item.startAt)} – {formatClock(item.endAt)}
              </span>
              <div className="flex items-center gap-1.5">
                {item.status === 'InProgress' && <StatusTag tone="strong">Đang diễn ra</StatusTag>}
                <StatusTag tone="strong">{SCHEDULE_ROLE_LABEL[item.role]}</StatusTag>
              </div>
            </div>
            <div className="text-muted-foreground flex flex-wrap items-center justify-between gap-2 text-xs">
              <span>
                Nhóm <span className="figures text-foreground font-medium">{item.projectCode}</span>{' '}
                · {item.councilCode}
              </span>
              <span>
                {item.roomCode ? (
                  <span className="figures text-foreground">
                    {item.roomCode}
                    {item.building ? ` (${item.building})` : ''}
                  </span>
                ) : (
                  <Missing>Chưa gán phòng</Missing>
                )}
              </span>
            </div>
          </li>
        ))}
      </ul>

      {shown.length > 3 && (
        <p className="figures text-muted-foreground text-xs">
          Và {formatCount(shown.length - 3)} buổi hội đồng khác
        </p>
      )}

      <div className="pt-1">
        <PanelLink to={ROUTES.meSchedule}>Xem chi tiết toàn bộ lịch</PanelLink>
      </div>
    </div>
  );
}

// ---- Sinh viên: Lịch bảo vệ (FR-SCH-04, FR-SCH-11) ----

function StudentScheduleContent({
  teamId,
  roundId,
  roundName,
}: {
  teamId: number;
  roundId: number;
  roundName: string;
}) {
  const avail = useTeamAvailability(roundId, teamId);
  const mySchedule = useMySchedule();
  const now = useDashboardClock();

  const failed = avail.error ?? mySchedule.error;
  if (failed) {
    return (
      <ProblemNotice
        error={failed}
        action={
          <RetryButton
            what="lịch của nhóm"
            onRetry={() => {
              void avail.refetch();
              void mySchedule.refetch();
            }}
          />
        }
      />
    );
  }

  if (avail.isLoading || mySchedule.isLoading) return <Skeleton rows={3} />;

  const aData = avail.data;
  const sessions = mySchedule.data ?? [];
  // "Sắp tới" = buổi chưa kết thúc, sớm nhất trước — /me/schedule trả cả buổi đã qua.
  const teamSession = sessions
    .filter((s) => s.teamId === teamId && s.status !== 'Cancelled' && Date.parse(s.endAt) >= now)
    .sort((x, y) => Date.parse(x.startAt) - Date.parse(y.startAt))[0];

  return (
    <div className="space-y-4">
      {teamSession ? (
        <div className="border-border space-y-3 border-b pb-3">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <span className="text-sm font-medium">Buổi bảo vệ sắp tới</span>
            <StatusTag tone="strong">{teamSession.councilCode}</StatusTag>
          </div>
          <div className="space-y-1 text-xs">
            <div className="flex items-center gap-2">
              <Clock className="text-muted-foreground size-3.5" aria-hidden="true" />
              <span className="figures text-sm font-medium">
                {formatDateTime(teamSession.startAt)} – {formatClock(teamSession.endAt)}
              </span>
            </div>
            <div className="flex items-center gap-2">
              <MapPin className="text-muted-foreground size-3.5" aria-hidden="true" />
              <span>
                {teamSession.roomCode ? (
                  <span className="figures font-medium">
                    {teamSession.roomCode}
                    {teamSession.building ? ` (${teamSession.building})` : ''}
                  </span>
                ) : (
                  <Missing>Chưa gán phòng</Missing>
                )}
              </span>
            </div>
          </div>
        </div>
      ) : null}

      {aData ? (
        <dl className="divide-border divide-y text-sm">
          <div className="flex items-center justify-between py-2">
            <dt className="text-muted-foreground">Khai lịch rảnh mốc</dt>
            <dd className="text-xs font-medium">{roundName}</dd>
          </div>
          <div className="flex items-center justify-between py-2">
            <dt className="text-muted-foreground">Tiến độ chọn slot</dt>
            <dd className="figures font-medium">
              {formatCount(aData.selectedCount)}/{formatCount(aData.requiredSlotCount)} slot{' '}
              {aData.selectedCount === aData.requiredSlotCount ? (
                <StatusTag tone="strong" className="ml-2">
                  Đủ slot
                </StatusTag>
              ) : (
                <StatusTag tone="neutral" className="ml-2">
                  Chưa đủ
                </StatusTag>
              )}
            </dd>
          </div>
        </dl>
      ) : (
        <Note>Nhóm chưa có lịch bảo vệ cho mốc hiện tại.</Note>
      )}

      <div className="flex flex-wrap items-center justify-between gap-2 pt-1">
        {aData && aData.isOpen && (
          <PanelLink to={ROUTES.teamAvailability(roundId)}>Đăng ký lịch rảnh nhóm</PanelLink>
        )}
        <PanelLink to={ROUTES.meSchedule}>Xem lịch bảo vệ</PanelLink>
      </div>
    </div>
  );
}

export function StudentSchedulePanel() {
  const { me, team } = useMyTeam();
  const { matchedRound, isLoading, error, refetch } = useWorkingRound([
    'SlotRegistration',
    'Scheduling',
  ]);

  if (me.isLoading || isLoading) return <Skeleton rows={3} />;
  if (me.error) return <ProblemNotice error={me.error} />;
  if (error) {
    return (
      <ProblemNotice error={error} action={<RetryButton what="mốc đánh giá" onRetry={refetch} />} />
    );
  }

  if (!team) {
    return <Note>Bạn chưa thuộc nhóm nào.</Note>;
  }

  return (
    <StudentScheduleContent
      teamId={team.teamId}
      roundId={matchedRound?.id ?? 0}
      roundName={matchedRound?.name ?? 'Mốc hiện tại'}
    />
  );
}
