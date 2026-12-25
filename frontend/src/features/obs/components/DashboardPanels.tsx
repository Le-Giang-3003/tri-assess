// Panel OBS của dashboard Giảng viên và Sinh viên (SCR-03).
//
// `CouncilSessionsPanel` đọc thẳng `assignments.councilMemberships` của `/auth/me` — cùng nguồn
// backend dùng để chặn (NFR-05) — nên nó không gọi thêm endpoint nào và không bao giờ hiện một
// lượt mà người dùng mở không được.
//
// Hai panel còn lại phải hỏi THEO TỪNG NHÓM: không có endpoint tổng hợp cho "mọi nhóm tôi hướng
// dẫn". Mỗi nhóm là một component con tự gọi query của mình, giống panel của REG — một query lỗi
// chỉ làm xấu một dòng, không nuốt cả panel thành câu "không còn việc nào".

import { AlertTriangle, Lock } from 'lucide-react';
import { Link } from 'react-router';

import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded, Skeleton } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { ROUTES } from '@/constants/routes';
import { useRounds } from '@/features/acd/api/acd-api';
import { useMe } from '@/features/auth/api/auth-api';
import { COUNCIL_ROLE_LABEL } from '@/features/sch/labels';
import { useMyTeam, useSupervisedTeams } from '@/hooks/useMyTeam';
import { formatCount, formatShortDateTime } from '@/lib/format';

import {
  useContributions,
  useIndividualEligibility,
  useInternalJudgments,
  useOgaScores,
} from '../api/obs-api';
import { OBS_MESSAGES, SESSION_STATUS_LABEL } from '../labels';
import { ConditionCell } from './EligibilityTable';

/**
 * Mốc mà panel hỏi dữ liệu: mốc chưa đóng đầu tiên của kỳ — cùng luật `useTeamRound` dùng cho các
 * màn, nên panel và màn nó dẫn tới luôn nói về cùng một mốc.
 */
function useOpenRoundId(termId: number | undefined) {
  const rounds = useRounds(termId);
  const list = [...(rounds.data ?? [])].sort((a, b) => a.sequence - b.sequence);
  const round = list.find((r) => r.status !== 'Closed') ?? list[0];
  return { roundId: round?.id, roundName: round?.name, rounds };
}

// ---- Giảng viên ----

/** FR-OBS-04, FR-OBS-10 — lượt review bạn ngồi hội đồng, ưu tiên buổi đang mở/chưa khoá đánh giá. */
export function CouncilSessionsPanel() {
  const me = useMe();
  return (
    <Loaded query={me} rows={4}>
      {(m) => {
        const councils = m.assignments.councilMemberships.filter((c) => c.sessions.length > 0);
        if (councils.length === 0)
          return (
            <Note>
              Bạn chưa được phân công ngồi hội đồng nào. Program Manager xếp hội đồng khi công bố
              lịch của mốc.
            </Note>
          );

        const isPendingSession = (status: string) =>
          status === 'InProgress' || status === 'Scheduled';
        const sortPending = <T extends { status: string; judgmentLockedAt: string | null }>(
          list: T[],
        ) =>
          [...list].sort((a, b) => {
            if (a.status !== b.status) return a.status === 'InProgress' ? -1 : 1;
            return Number(!!a.judgmentLockedAt) - Number(!!b.judgmentLockedAt);
          });

        const activeCouncils = councils
          .map((c) => ({
            ...c,
            sessions: sortPending(c.sessions.filter((s) => isPendingSession(s.status))),
          }))
          .filter((c) => c.sessions.length > 0);
        const archivedCouncils = councils
          .map((c) => ({ ...c, sessions: c.sessions.filter((s) => !isPendingSession(s.status)) }))
          .filter((c) => c.sessions.length > 0);
        const archivedCount = archivedCouncils.reduce((sum, c) => sum + c.sessions.length, 0);

        const renderSessionRow = (
          s: (typeof councils)[number]['sessions'][number],
          showAction: boolean,
        ) => (
          <li
            key={s.sessionId}
            className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2 py-2.5"
          >
            <div className="flex flex-wrap items-center gap-2">
              <Link
                to={ROUTES.cncSession(s.sessionId)}
                className="figures font-semibold underline-offset-2 hover:underline"
              >
                {s.projectCode}
                <span className="sr-only"> — mở phiên hội đồng</span>
              </Link>
              <StatusTag
                tone={s.status === 'Cancelled' ? 'alert' : s.status === 'Completed' ? 'success' : 'info'}
              >
                {SESSION_STATUS_LABEL[s.status]}
              </StatusTag>
              {s.status !== 'Cancelled' &&
                (s.judgmentLockedAt ? (
                  <span className="text-muted-foreground inline-flex items-center gap-1">
                    <Lock className="size-3" aria-hidden="true" />
                    khoá đánh giá {formatShortDateTime(s.judgmentLockedAt)}
                  </span>
                ) : (
                  // Chưa khoá là VIỆC, không phải thông tin phụ: bằng chứng Industry vẫn
                  // đang che, và chỉ sau khi khoá hội đồng mới đọc được trụ thứ ba.
                  <StatusTag tone="warning">chưa khoá đánh giá</StatusTag>
                ))}
            </div>
            {showAction && (
              <Link
                to={ROUTES.cncSession(s.sessionId)}
                className="text-muted-foreground hover:text-foreground text-xs font-medium underline-offset-2 hover:underline"
              >
                Mở phiên →
              </Link>
            )}
          </li>
        );

        return (
          <div className="space-y-4">
            {activeCouncils.length === 0 ? (
              <Note>Không còn lượt chấm nào đang diễn ra hoặc chờ mở.</Note>
            ) : (
              activeCouncils.map((c) => (
                <section key={c.councilId} className="space-y-1.5">
                  <p className="flex flex-wrap items-center gap-2 text-sm">
                    <span className="font-medium">{c.roundName}</span>
                    <StatusTag>{COUNCIL_ROLE_LABEL[c.councilRole]}</StatusTag>
                  </p>
                  <ul
                    className="record-scroll divide-border border-border divide-y border-y text-sm"
                    aria-label="Phiên hội đồng sắp tới"
                    tabIndex={0}
                  >
                    {c.sessions.map((s) => renderSessionRow(s, true))}
                  </ul>
                </section>
              ))
            )}

            {archivedCouncils.length > 0 && (
              <details className="space-y-3">
                <summary className="text-muted-foreground hover:text-foreground w-fit cursor-pointer text-xs select-none">
                  Các lượt đã đóng / đã huỷ ({formatCount(archivedCount)} lượt)
                </summary>
                <div className="mt-3 space-y-4">
                  {archivedCouncils.map((c) => (
                    <section key={c.councilId} className="space-y-1.5">
                      <p className="flex flex-wrap items-center gap-2 text-sm">
                        <span className="font-medium">{c.roundName}</span>
                        <StatusTag>{COUNCIL_ROLE_LABEL[c.councilRole]}</StatusTag>
                      </p>
                      <ul
                        className="record-scroll divide-border border-border divide-y border-y text-sm"
                        aria-label="Phiên hội đồng đã qua"
                        tabIndex={0}
                      >
                        {c.sessions.map((s) => renderSessionRow(s, false))}
                      </ul>
                    </section>
                  ))}
                </div>
              </details>
            )}

            <PanelLink to={ROUTES.cncSessions}>Mở Buổi hội đồng của tôi</PanelLink>
          </div>
        );
      }}
    </Loaded>
  );
}

/** Một nhóm hướng dẫn: còn bao nhiêu ô Internal chưa ghi, và điểm OGA đã đủ chưa. */
function InternalLine({
  teamId,
  projectCode,
  roundId,
}: {
  teamId: number;
  projectCode: string;
  roundId: number | undefined;
}) {
  const judgments = useInternalJudgments(roundId, teamId);
  const oga = useOgaScores(teamId);

  const failed = judgments.error ?? oga.error;
  if (failed)
    return (
      <ProblemNotice
        error={failed}
        messages={OBS_MESSAGES}
        action={
          <RetryButton
            what={`đánh giá Internal của ${projectCode}`}
            onRetry={() => [judgments, oga].forEach((q) => void q.refetch())}
          />
        }
      />
    );
  if (!judgments.data || !oga.data) return <Skeleton rows={1} />;

  const missing = judgments.data.claims.filter((c) => c.status === null).length;
  const ogaMissing = oga.data.students.filter((s) => s.parts.some((p) => p.score === null)).length;
  const sealed = judgments.data.sealedAt !== null;

  return (
    <div className="flex flex-wrap items-center justify-between gap-2 py-0.5 text-sm">
      <div className="flex flex-wrap items-center gap-x-2 gap-y-1">
        <Link
          to={ROUTES.supInternal(teamId)}
          className="figures font-semibold underline-offset-2 hover:underline"
        >
          {projectCode}
          <span className="sr-only"> — mở đánh giá Internal</span>
        </Link>
        {missing > 0 ? (
          <StatusTag tone={sealed ? 'neutral' : 'warning'}>
            {formatCount(missing)} ô chưa ghi
          </StatusTag>
        ) : (
          <StatusTag tone="success">Đã ghi đủ</StatusTag>
        )}
        {ogaMissing > 0 && (
          <StatusTag tone="warning">{formatCount(ogaMissing)} sinh viên thiếu điểm OGA</StatusTag>
        )}
        {/* Niêm phong rồi thì ô trống không còn là việc — nói ra để GVHD khỏi đi tìm nút sửa. */}
        {sealed && (
          <span className="text-muted-foreground inline-flex items-center gap-1">
            <Lock className="size-3" aria-hidden="true" />
            bộ minh chứng đã niêm phong
          </span>
        )}
      </div>
      <Link
        to={ROUTES.supInternal(teamId)}
        className="text-muted-foreground hover:text-foreground text-xs font-medium underline-offset-2 hover:underline"
      >
        {sealed ? 'Xem →' : 'Ghi đánh giá →'}
      </Link>
    </div>
  );
}

/** FR-OBS-01, FR-OBS-03 — nhóm hướng dẫn nào còn chưa ghi đánh giá Internal hoặc điểm OGA. */
export function InternalAssessmentPanel() {
  const { me, termId, teams } = useSupervisedTeams();
  const { roundId, roundName, rounds } = useOpenRoundId(termId);

  if (me.error)
    return (
      <ProblemNotice
        error={me.error}
        action={<RetryButton what="nhóm hướng dẫn" onRetry={() => void me.refetch()} />}
      />
    );
  if (!me.data) return <Skeleton rows={3} />;
  // Thứ tự quan trọng: không có nhóm thì `termId` là undefined, `useRounds` KHÔNG chạy, và một
  // query bị tắt đứng mãi ở `isPending`. Kiểm `rounds.isPending` trước câu này là panel quay vòng
  // vĩnh viễn thay vì nói ra sự thật.
  if (teams.length === 0) return <Note>Bạn chưa hướng dẫn nhóm nào trong kỳ này.</Note>;
  // Và lỗi đọc chuỗi mốc phải là LỖI: rơi xuống câu "kỳ chưa có mốc nào" là nói sai sự thật.
  if (rounds.error)
    return (
      <ProblemNotice
        error={rounds.error}
        action={<RetryButton what="chuỗi mốc" onRetry={() => void rounds.refetch()} />}
      />
    );
  if (rounds.isPending) return <Skeleton rows={3} />;
  if (!roundId) return <Note>Kỳ chưa có mốc nào để ghi đánh giá.</Note>;

  const onlyTeam = teams.length === 1 ? teams[0] : undefined;

  return (
    <div className="space-y-3">
      <p className="text-muted-foreground text-sm">{roundName}</p>
      <ul
        className="record-scroll divide-border border-border divide-y border-y"
        aria-label="Nhóm cần đánh giá"
        tabIndex={0}
      >
        {teams.map((t) => (
          <li key={t.teamId} className="py-1.5">
            <InternalLine teamId={t.teamId} projectCode={t.projectCode} roundId={roundId} />
          </li>
        ))}
      </ul>
      <PanelLink to={onlyTeam ? ROUTES.supInternal(onlyTeam.teamId) : ROUTES.supTeams}>
        {onlyTeam ? 'Mở Đánh giá Internal' : 'Mở Nhóm hướng dẫn'}
      </PanelLink>
    </div>
  );
}

// ---- Sinh viên ----

/**
 * FR-OBS-09, BR-39 — ba điều kiện cá nhân của CHÍNH sinh viên, xem được trước Hội đồng 1.1. Server chỉ
 * trả dòng của người đang đăng nhập; mốc lấy theo loại, vì các mốc khác không xét điều kiện này.
 */
export function MyEligibilityPanel() {
  const { me, team } = useMyTeam();
  const rounds = useRounds(team?.termId);
  const round = rounds.data?.find((r) => r.milestoneType === 'EligibilityCommittee');
  const eligibility = useIndividualEligibility(round?.id, team?.teamId ?? 0);

  if (me.error)
    return (
      <ProblemNotice
        error={me.error}
        action={<RetryButton what="nhóm của bạn" onRetry={() => void me.refetch()} />}
      />
    );
  if (!me.data) return <Skeleton rows={3} />;
  if (!team) return <Note>Bạn chưa thuộc nhóm nào.</Note>;
  if (rounds.error)
    return (
      <ProblemNotice
        error={rounds.error}
        action={<RetryButton what="chuỗi mốc" onRetry={() => void rounds.refetch()} />}
      />
    );
  if (rounds.isPending) return <Skeleton rows={3} />;
  if (!round) return <Note>Kỳ chưa có mốc xét điều kiện cá nhân.</Note>;

  return (
    <Loaded query={eligibility} rows={3} messages={OBS_MESSAGES}>
      {([mine]) =>
        !mine ? (
          <Note>Chưa có dữ liệu điều kiện cá nhân.</Note>
        ) : (
          <div className="space-y-4">
            <p className="text-muted-foreground text-sm">{round.name}</p>
            <dl className="grid gap-4 text-sm sm:grid-cols-3">
              <div className="space-y-1.5">
                <dt>Không phần OGA nào dưới mức sàn</dt>
                <dd>
                  <ConditionCell value={mine.meetsOgaPartFloor} />
                </dd>
              </div>
              <div className="space-y-1.5">
                <dt>Điểm OGA trung bình đạt ngưỡng</dt>
                <dd>
                  <ConditionCell
                    value={mine.meetsOgaAverage}
                    detail={mine.currentOga !== null ? `OGA: ${mine.currentOga}` : null}
                  />
                </dd>
              </div>
              <div className="space-y-1.5">
                <dt>Dự họp với GVHD đủ tỉ lệ</dt>
                <dd>
                  <ConditionCell
                    value={mine.meetsMeetingAttendance}
                    detail={
                      mine.supervisorMeetingRate !== null ? `${mine.supervisorMeetingRate}%` : null
                    }
                  />
                </dd>
              </div>
            </dl>
            {!mine.isEligible && (
              <p className="text-sm">
                Bạn có điều kiện chưa đạt. Bạn vẫn dự buổi này; điều kiện được xét chính thức tại
                buổi.
              </p>
            )}
            {mine.reasonCodes.includes('insufficient_data') && (
              <Note>
                Mục chưa đủ dữ liệu sẽ có kết quả khi GVHD nhập xong điểm và tỉ lệ dự họp.
              </Note>
            )}
          </div>
        )
      }
    </Loaded>
  );
}

/** FR-OBS-02 — bảng đóng góp của nhóm: ai phụ trách phần nào, GVHD đã xác nhận chưa. */
export function ContributionsPanel() {
  const { me, team } = useMyTeam();
  const { roundId, roundName, rounds } = useOpenRoundId(team?.termId);
  const contributions = useContributions(roundId, team?.teamId ?? 0);

  if (me.error)
    return (
      <ProblemNotice
        error={me.error}
        action={<RetryButton what="nhóm của bạn" onRetry={() => void me.refetch()} />}
      />
    );
  if (!me.data) return <Skeleton rows={3} />;
  // Cùng cái bẫy như panel Đánh giá Internal: chưa có nhóm thì `useRounds` bị tắt và `isPending`
  // không bao giờ hết. Câu "chưa thuộc nhóm nào" phải đứng trước.
  if (!team) return <Note>Bạn chưa thuộc nhóm nào.</Note>;
  if (rounds.error)
    return (
      <ProblemNotice
        error={rounds.error}
        action={<RetryButton what="chuỗi mốc" onRetry={() => void rounds.refetch()} />}
      />
    );
  if (rounds.isPending) return <Skeleton rows={3} />;
  if (!roundId) return <Note>Kỳ chưa có mốc nào để khai đóng góp.</Note>;

  return (
    <Loaded query={contributions} rows={4} messages={OBS_MESSAGES}>
      {(set) => (
        <div className="space-y-3">
          <p className="flex flex-wrap items-center gap-2 text-sm">
            <span className="text-muted-foreground">{roundName}</span>
            {set.isConfirmed ? (
              <StatusTag tone="success">
                GVHD đã xác nhận
                {set.supervisorConfirmedAt && ` ${formatShortDateTime(set.supervisorConfirmedAt)}`}
              </StatusTag>
            ) : (
              <StatusTag tone="warning">Chưa được xác nhận</StatusTag>
            )}
          </p>
          {set.rows.length === 0 ? (
            <Note>Nhóm chưa khai đóng góp. Khai trước khi mốc niêm phong minh chứng.</Note>
          ) : (
            <>
              <ul
                className="record-scroll divide-border border-border divide-y border-y text-sm"
                aria-label="Danh sách đóng góp"
                tabIndex={0}
              >
                {set.rows.map((r) => (
                  <li key={r.studentId} className="flex flex-wrap items-baseline gap-x-2 py-2">
                    <span className="font-medium">{r.studentName}</span>
                    <span className="text-muted-foreground">{r.roleTitle}</span>
                    <span className="figures ml-auto">{r.sharePercent}%</span>
                  </li>
                ))}
              </ul>
              {/* Tổng phải đúng 100%: lệch là nhóm chưa chốt xong, nói ngay thay vì để GVHD phát hiện. */}
              {set.totalSharePercent !== 100 && (
                <p className="text-status-warning flex items-center gap-1.5 text-sm font-medium">
                  <AlertTriangle className="size-3.5 shrink-0" aria-hidden="true" />
                  Tổng tỉ lệ đang là {set.totalSharePercent}%, cần đúng 100%.
                </p>
              )}
            </>
          )}
          <PanelLink to={ROUTES.teamDeclarations}>Mở Use case &amp; demo</PanelLink>
        </div>
      )}
    </Loaded>
  );
}
