import { Lock, ShieldAlert } from 'lucide-react';
import { useMemo, useState } from 'react';
import { useParams } from 'react-router';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Loaded, Page, Skeleton } from '@/components/common/Page';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';
import { useMyTeam } from '@/hooks/useMyTeam';
import { formatCount, formatDateTime } from '@/lib/format';

import { useReplaceTeamAvailability, useTeamAvailability } from '../api/sch-api';
import { describeAvailability, timeLeft } from '../availability-summary';
import { AvailabilityBoard } from '../components/AvailabilityBoard';
import { SCH_MESSAGES } from '../labels';

export default function TeamAvailabilityPage() {
  const params = useParams();
  const working = useWorkingRound(['SlotRegistration']);
  const roundId = Number(params.roundId) || working.targetRound?.id || 0;
  const { me, team } = useMyTeam();
  return (
    <TeamAvailability key={`${roundId}:${team?.teamId}`} context={{ working, roundId, me, team }} />
  );
}

function TeamAvailability({
  context,
}: {
  context: {
    working: ReturnType<typeof useWorkingRound>;
    roundId: number;
  } & ReturnType<typeof useMyTeam>;
}) {
  const { working, roundId, me, team } = context;

  const availability = useTeamAvailability(roundId, team?.teamId);
  const replace = useReplaceTeamAvailability(roundId, team?.teamId ?? 0);

  // Bản nháp chỉ có khi người dùng đã bấm chọn; chưa có thì hiện đúng dữ liệu server. Lưu xong thì
  // bỏ bản nháp và dữ liệu server (đã làm mới) tự là nguồn — không cần effect để đồng bộ.
  const [draft, setDraft] = useState<Set<number> | null>(null);
  const [saveSuccess, setSaveSuccess] = useState(false);
  const [now] = useState(() => Date.now());

  const isLeader = team?.isLeader ?? false;

  const slots = useMemo(() => availability.data?.slots ?? [], [availability.data]);
  const serverIds = useMemo(
    () => new Set(slots.filter((s) => s.isAvailable).map((s) => s.timeSlotId)),
    [slots],
  );
  const selectedIds = draft ?? serverIds;
  const isDirty = draft !== null;
  const isOpen = availability.data?.isOpen ?? false;
  const requiredCount = availability.data?.requiredSlotCount ?? 0;
  const selectedCount = selectedIds.size;
  const isExactCount = selectedCount === requiredCount;

  const choose = (next: Set<number>) => {
    if (!isOpen || !isLeader) return;
    setSaveSuccess(false);
    setDraft(next);
  };

  const handleSave = () => {
    if (!isExactCount || !isOpen || !isLeader) return;
    setSaveSuccess(false);
    replace.mutate(
      { timeSlotIds: Array.from(selectedIds) },
      {
        onSuccess: () => {
          setDraft(null);
          setSaveSuccess(true);
        },
      },
    );
  };

  if (me.isLoading) {
    return (
      <Page
        className="sch-workspace"
        title="Đăng ký lịch rảnh nhóm"
        back={{ to: ROUTES.home, label: 'Trang chủ' }}
      >
        <Skeleton rows={6} />
      </Page>
    );
  }

  if (!team) {
    return (
      <Page
        className="sch-workspace"
        title="Đăng ký lịch rảnh nhóm"
        back={{ to: ROUTES.home, label: 'Trang chủ' }}
      >
        {me.error ? (
          <ProblemNotice
            error={me.error}
            action={<RetryButton what="thông tin nhóm" onRetry={() => void me.refetch()} />}
          />
        ) : (
          <Note>Bạn chưa thuộc nhóm nào trong kỳ hiện tại.</Note>
        )}
      </Page>
    );
  }

  if (!roundId) {
    return (
      <Page
        className="sch-workspace"
        title="Đăng ký lịch rảnh nhóm"
        back={{ to: ROUTES.home, label: 'Trang chủ' }}
      >
        {working.isLoading ? (
          <Skeleton rows={6} />
        ) : working.error ? (
          <ProblemNotice
            error={working.error}
            action={<RetryButton what="mốc đánh giá" onRetry={working.refetch} />}
          />
        ) : (
          <Note>Kỳ hiện tại chưa có mốc nào. Program Manager tạo chuỗi mốc ở màn Chuỗi mốc.</Note>
        )}
      </Page>
    );
  }

  return (
    <Page
      className="sch-workspace"
      title={
        availability.data
          ? `Lịch rảnh nhóm · ${availability.data.projectCode} · ${availability.data.roundName}`
          : 'Lịch rảnh nhóm'
      }
      description="Bấm hoặc kéo chuột qua các ô nhóm bảo vệ được; ô xám nằm ngoài khoảng đăng ký, không chọn được. Mốc quy định số slot phải chọn."
      back={{ to: ROUTES.home, label: 'Trang chủ' }}
    >
      <Loaded query={availability} rows={8}>
        {(data) => (
          <div className="grid grid-cols-1 items-start gap-5 lg:grid-cols-[minmax(0,1fr)_18rem]">
            <div className="min-w-0 space-y-3">
              {!isLeader && (
                <Note dismissible icon={ShieldAlert}>
                  Bạn đang xem với tư cách thành viên nhóm (Member). Chỉ Trưởng nhóm (Leader) mới có
                  quyền lưu lịch rảnh của nhóm.
                </Note>
              )}

              {!data.isOpen && (
                <Note dismissible icon={Lock}>
                  Cửa sổ đăng ký lịch rảnh hiện đã đóng hoặc quá hạn của mốc. Giao diện đang ở chế
                  độ chỉ đọc.
                </Note>
              )}

              {replace.error && (
                <ProblemNotice flash error={replace.error} messages={SCH_MESSAGES} />
              )}

              {slots.length === 0 ? (
                <Note>Mốc này chưa được sinh slot thời gian nào.</Note>
              ) : (
                <AvailabilityBoard
                  slots={slots}
                  selected={selectedIds}
                  disabled={!isOpen || !isLeader || replace.isPending}
                  saved={saveSuccess}
                  onChange={choose}
                />
              )}
            </div>

            <aside
              aria-label="Lựa chọn của nhóm"
              className="border-border bg-surface-raised space-y-4 rounded-xl border p-4 shadow-sm lg:sticky lg:top-4 dark:shadow-none"
            >
              <div className="space-y-1 text-sm">
                <StatusTag tone={data.isOpen ? 'success' : 'neutral'}>
                  {data.isOpen ? 'Đang mở đăng ký' : 'Đã đóng'}
                </StatusTag>
                {data.deadline ? (
                  <p className="text-muted-foreground">
                    <strong className="text-foreground">{timeLeft(data.deadline, now)}</strong> ·
                    hạn <span className="figures">{formatDateTime(data.deadline)}</span>
                  </p>
                ) : (
                  <p>
                    <Missing>Chưa đặt hạn</Missing>
                  </p>
                )}
              </div>

              <div className="border-border border-t pt-3">
                <p>
                  <strong className="figures text-2xl">
                    {formatCount(selectedCount)}/{formatCount(requiredCount)}
                  </strong>{' '}
                  <span className="text-muted-foreground text-sm">slot cần chọn</span>
                </p>
                <div className="bg-surface-subtle mt-1.5 h-2 overflow-hidden rounded-full">
                  <div
                    className="bg-primary h-full rounded-full transition-[width] duration-300"
                    style={{
                      width: `${requiredCount ? Math.min(100, (selectedCount / requiredCount) * 100) : 0}%`,
                    }}
                  />
                </div>
                <ul aria-live="polite" className="mt-2 space-y-1 text-sm">
                  {selectedCount ? (
                    describeAvailability(slots, selectedIds).map((line) => (
                      <li key={line} className="first-letter:uppercase">
                        {line}
                      </li>
                    ))
                  ) : (
                    <li className="text-muted-foreground">Nhóm chưa chọn giờ nào.</li>
                  )}
                </ul>
                <p className="text-muted-foreground mt-2 text-xs">
                  {data.registeredAt
                    ? `Khai gần nhất ${formatDateTime(data.registeredAt)}`
                    : 'Chưa khai lần nào'}
                </p>
              </div>

              {isLeader && isOpen && (
                <div className="border-border space-y-2 border-t pt-3">
                  {!isExactCount ? (
                    <p className="text-status-warning text-sm">
                      Phải chọn đúng {formatCount(requiredCount)} slot (hiện đang chọn{' '}
                      {formatCount(selectedCount)} slot).
                    </p>
                  ) : (
                    isDirty && <p className="text-status-warning text-sm">Có thay đổi chưa lưu</p>
                  )}
                  {selectedCount > 0 && (
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      onClick={() => choose(new Set())}
                      className="w-full"
                    >
                      Bỏ chọn tất cả
                    </Button>
                  )}
                  <Button
                    type="button"
                    onClick={handleSave}
                    disabled={!isExactCount || replace.isPending || !isDirty}
                    className="h-10 w-full font-medium"
                  >
                    {replace.isPending ? 'Đang lưu…' : 'Lưu lịch rảnh nhóm'}
                  </Button>
                </div>
              )}

              {saveSuccess && (
                <ActionSuccess>
                  Đã lưu lịch rảnh của nhóm thành công ({formatCount(requiredCount)} slot).
                </ActionSuccess>
              )}
            </aside>
          </div>
        )}
      </Loaded>
    </Page>
  );
}
