import { Check, Lock } from 'lucide-react';
import { useMemo, useState } from 'react';
import { useNavigate, useParams } from 'react-router';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Select } from '@/components/common/Field';
import { Loaded, Page, Skeleton } from '@/components/common/Page';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { ROUND_STATUS_LABEL } from '@/features/acd/labels';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';
import { formatCount, formatDateTime } from '@/lib/format';

import { useMyAvailability, useMySchedule, useReplaceMyAvailability } from '../api/sch-api';
import { describeAvailability, timeLeft } from '../availability-summary';
import { AvailabilityBoard } from '../components/AvailabilityBoard';
import { SCH_MESSAGES } from '../labels';

export default function LecturerAvailabilityPage() {
  const params = useParams();
  const working = useWorkingRound(['SlotRegistration']);
  const roundId = Number(params.roundId) || working.targetRound?.id || 0;
  return (
    <LecturerAvailability
      key={roundId}
      context={{ working, roundId, explicitRound: !!params.roundId }}
    />
  );
}

function LecturerAvailability({
  context,
}: {
  context: {
    working: ReturnType<typeof useWorkingRound>;
    roundId: number;
    explicitRound: boolean;
  };
}) {
  const { working, roundId, explicitRound } = context;
  const navigate = useNavigate();
  const availability = useMyAvailability(roundId);
  const replace = useReplaceMyAvailability(roundId);
  const mySessions = useMySchedule({ roundId });
  const sessions = useMemo(
    () =>
      new Map(
        (mySessions.data ?? [])
          .filter((x) => x.status !== 'Cancelled')
          .map((x) => [
            Date.parse(x.startAt),
            {
              id: x.reviewSessionId,
              label: `Nhóm ${x.projectCode}`,
              title: [x.roomCode ?? 'Chưa gán phòng', x.building, x.councilCode]
                .filter(Boolean)
                .join(' · '),
              done: x.status === 'Completed',
            },
          ]),
      ),
    [mySessions.data],
  );

  // Bản nháp chỉ tồn tại khi người dùng đã bấm chọn; chưa có thì hiện đúng dữ liệu server. Lưu xong
  // thì bỏ bản nháp và dữ liệu server (đã làm mới) tự là nguồn — không cần effect để đồng bộ.
  const [draft, setDraft] = useState<Set<number> | null>(null);
  const [saveSuccess, setSaveSuccess] = useState(false);
  const [now] = useState(() => Date.now());

  const slots = useMemo(() => availability.data?.slots ?? [], [availability.data]);
  const serverIds = useMemo(
    () => new Set(slots.filter((s) => s.isAvailable).map((s) => s.timeSlotId)),
    [slots],
  );
  const selectedIds = draft ?? serverIds;
  const isDirty = draft !== null;
  const isOpen = availability.data?.isOpen ?? false;

  const choose = (next: Set<number>) => {
    if (!isOpen) return;
    setSaveSuccess(false);
    setDraft(next);
  };

  const handleSave = () => {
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

  if (working.isLoading && !explicitRound) {
    return (
      <Page
        className="sch-workspace"
        title="Lịch của tôi"
        back={{ to: ROUTES.home, label: 'Trang chủ' }}
      >
        <Skeleton rows={6} />
      </Page>
    );
  }
  if (!roundId) {
    return (
      <Page
        className="sch-workspace"
        title="Lịch của tôi"
        back={{ to: ROUTES.home, label: 'Trang chủ' }}
      >
        {working.error ? (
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
      title={availability.data ? `Lịch của tôi · ${availability.data.roundName}` : 'Lịch của tôi'}
      description="Khi mốc đang mở đăng ký: bấm hoặc kéo chuột qua các ô bạn rảnh. Hết hạn thì ô xám là không chọn được, ô đặc có tên nhóm là phiên bạn tham gia."
      back={{ to: ROUTES.home, label: 'Trang chủ' }}
    >
      {working.roundList.length > 1 && (
        <label className="mb-4 flex items-center gap-2 text-sm">
          <span className="text-muted-foreground">Mốc</span>
          <Select
            aria-label="Mốc"
            value={roundId}
            onChange={(e) => void navigate(ROUTES.meAvailability(Number(e.target.value)))}
            className="w-full sm:w-auto sm:min-w-[14rem]"
          >
            {working.roundList.map((r) => (
              <option key={r.id} value={r.id}>
                {r.sequence}. {r.name} · {ROUND_STATUS_LABEL[r.status]}
              </option>
            ))}
          </Select>
        </label>
      )}
      <Loaded query={availability} rows={8}>
        {(data) => (
          <div className="grid grid-cols-1 items-start gap-5 lg:grid-cols-[minmax(0,1fr)_18rem]">
            {/* Trái chỉ để chọn; mọi thứ để đọc và lưu gom ở cột phải. */}
            <div className="min-w-0 space-y-3">
              {!data.isOpen && (
                <Note dismissible icon={Lock}>
                  Cửa sổ đăng ký lịch rảnh hiện đã đóng hoặc quá hạn chung của mốc. Giao diện đang ở
                  chế độ chỉ đọc.
                </Note>
              )}

              {replace.error && (
                <ProblemNotice flash error={replace.error} messages={SCH_MESSAGES} />
              )}

              {slots.length === 0 ? (
                <Note>Mốc này chưa có khung giờ đăng ký.</Note>
              ) : (
                <AvailabilityBoard
                  slots={slots}
                  selected={selectedIds}
                  disabled={!isOpen || replace.isPending}
                  saved={saveSuccess}
                  onChange={choose}
                  sessions={sessions}
                />
              )}
            </div>

            <aside
              aria-label="Lựa chọn của bạn"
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
                    {formatCount(selectedIds.size)}/{formatCount(slots.length)}
                  </strong>{' '}
                  <span className="text-muted-foreground text-sm">slot đã chọn</span>
                </p>
                <div className="bg-surface-subtle mt-1.5 h-2 overflow-hidden rounded-full">
                  <div
                    className="bg-primary h-full rounded-full transition-[width] duration-300"
                    style={{
                      width: `${slots.length ? (selectedIds.size / slots.length) * 100 : 0}%`,
                    }}
                  />
                </div>
                <ul aria-live="polite" className="mt-2 space-y-1 text-sm">
                  {selectedIds.size ? (
                    describeAvailability(slots, selectedIds).map((line) => (
                      <li key={line} className="first-letter:uppercase">
                        {line}
                      </li>
                    ))
                  ) : (
                    <li className="text-muted-foreground">Bạn chưa chọn giờ nào.</li>
                  )}
                </ul>
                <p className="text-muted-foreground mt-2 text-xs">Không giới hạn số slot.</p>
              </div>

              {isOpen && (
                <div className="border-border space-y-2 border-t pt-3">
                  {slots.length > 0 && (
                    <div className="grid grid-cols-2 gap-2">
                      <Button
                        type="button"
                        variant="outline"
                        size="sm"
                        onClick={() => choose(new Set(slots.map((x) => x.timeSlotId)))}
                      >
                        Chọn tất cả
                      </Button>
                      <Button
                        type="button"
                        variant="outline"
                        size="sm"
                        onClick={() => choose(new Set())}
                      >
                        Bỏ chọn tất cả
                      </Button>
                    </div>
                  )}
                  {isDirty && <p className="text-status-warning text-sm">Có thay đổi chưa lưu</p>}
                  <Button
                    type="button"
                    onClick={handleSave}
                    disabled={replace.isPending || !isDirty}
                    className="h-10 w-full font-medium"
                  >
                    {replace.isPending ? (
                      'Đang lưu…'
                    ) : saveSuccess && !isDirty ? (
                      <>
                        <Check className="animate-in zoom-in-50 size-4" aria-hidden="true" />
                        Đã lưu
                      </>
                    ) : (
                      'Lưu lịch rảnh'
                    )}
                  </Button>
                </div>
              )}

              {saveSuccess && (
                <ActionSuccess>
                  Đã lưu lịch rảnh thành công. Hệ thống sẽ sử dụng các slot này trong thuật toán xếp
                  lịch.
                </ActionSuccess>
              )}
            </aside>
          </div>
        )}
      </Loaded>
    </Page>
  );
}
