import { Lock } from 'lucide-react';
import { useMemo, useState } from 'react';
import { useParams } from 'react-router';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Missing, Note, Row, StatusTag } from '@/components/common/DataList';
import { Loaded, Page, Skeleton } from '@/components/common/Page';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';
import { formatCount, formatDateTime } from '@/lib/format';

import { useMyAvailability, useReplaceMyAvailability } from '../api/sch-api';
import { PersonalScheduleNav } from '../components/PersonalScheduleNav';
import { ScheduleGrid } from '../components/ScheduleGrid';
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
  const availability = useMyAvailability(roundId);
  const replace = useReplaceMyAvailability(roundId);

  // Bản nháp chỉ tồn tại khi người dùng đã bấm chọn; chưa có thì hiện đúng dữ liệu server. Lưu xong
  // thì bỏ bản nháp và dữ liệu server (đã làm mới) tự là nguồn — không cần effect để đồng bộ.
  const [draft, setDraft] = useState<Set<number> | null>(null);
  const [saveSuccess, setSaveSuccess] = useState(false);

  const slots = useMemo(() => availability.data?.slots ?? [], [availability.data]);
  const serverIds = useMemo(
    () => new Set(slots.filter((s) => s.isAvailable).map((s) => s.timeSlotId)),
    [slots],
  );
  const selectedIds = draft ?? serverIds;
  const isDirty = draft !== null;
  const isOpen = availability.data?.isOpen ?? false;

  const handleToggle = (slotId: number) => {
    if (!isOpen) return;
    setSaveSuccess(false);
    const next = new Set(selectedIds);
    if (next.has(slotId)) next.delete(slotId);
    else next.add(slotId);
    setDraft(next);
  };

  const handleSelectAll = () => {
    if (!isOpen) return;
    setSaveSuccess(false);
    setDraft(new Set(slots.map((s) => s.timeSlotId)));
  };

  const handleClearAll = () => {
    if (!isOpen) return;
    setSaveSuccess(false);
    setDraft(new Set());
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
        <PersonalScheduleNav />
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
        <PersonalScheduleNav />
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
      title={
        availability.data
          ? `Đăng ký lịch rảnh · ${availability.data.roundName}`
          : 'Đăng ký lịch rảnh'
      }
      description="Chọn slot bạn có thể chấm hội đồng. Không giới hạn số slot."
      back={{ to: ROUTES.home, label: 'Trang chủ' }}
    >
      <PersonalScheduleNav />
      <Loaded query={availability} rows={8}>
        {(data) => (
          <div className="space-y-6">
            <Section id="info" title="Thông tin mốc & thời hạn">
              <dl className="border-border border-t">
                <Row label="Trạng thái">
                  <StatusTag tone={data.isOpen ? 'success' : 'neutral'}>
                    {data.isOpen ? 'Đang mở đăng ký' : 'Đã đóng'}
                  </StatusTag>
                </Row>
                <Row label="Hạn chót đăng ký">
                  {data.deadline ? (
                    <span className="figures">{formatDateTime(data.deadline)}</span>
                  ) : (
                    <Missing>Chưa đặt hạn</Missing>
                  )}
                </Row>
                <Row label="Slot đã chọn">
                  <span className="figures">
                    {formatCount(selectedIds.size)}/{formatCount(slots.length)}
                  </span>
                  <span className="text-muted-foreground block text-xs">
                    Không giới hạn số slot; chọn rỗng là hợp lệ.
                  </span>
                </Row>
              </dl>
            </Section>

            {!data.isOpen && (
              <Note dismissible icon={Lock}>
                Cửa sổ đăng ký lịch rảnh hiện đã đóng hoặc quá hạn chung của mốc. Giao diện đang ở
                chế độ chỉ đọc.
              </Note>
            )}

            {saveSuccess && (
              <ActionSuccess>
                Đã lưu lịch rảnh thành công. Hệ thống sẽ sử dụng các slot này trong thuật toán xếp
                lịch.
              </ActionSuccess>
            )}

            {replace.error && <ProblemNotice error={replace.error} messages={SCH_MESSAGES} />}

            <Section
              id="slots"
              title="Chọn khung giờ rảnh"
              aside={
                isOpen ? (
                  <div className="flex items-center gap-2">
                    <Button type="button" variant="outline" size="sm" onClick={handleSelectAll}>
                      Chọn tất cả
                    </Button>
                    <Button type="button" variant="outline" size="sm" onClick={handleClearAll}>
                      Bỏ chọn tất cả
                    </Button>
                  </div>
                ) : undefined
              }
            >
              {slots.length === 0 ? (
                <Note>Mốc này chưa có khung giờ đăng ký.</Note>
              ) : (
                <ScheduleGrid
                  items={slots}
                  label="Lịch rảnh theo ngày và giờ"
                  render={(slot) => {
                    const selected = selectedIds.has(slot.timeSlotId);
                    return (
                      <label
                        key={slot.timeSlotId}
                        className={`flex cursor-pointer items-center gap-2 rounded-md border p-2 text-sm ${selected ? 'border-primary/40 bg-primary/10' : 'border-border'}`}
                      >
                        <input
                          type="checkbox"
                          checked={selected}
                          disabled={!isOpen || replace.isPending}
                          onChange={() => handleToggle(slot.timeSlotId)}
                          aria-label={`Slot ${slot.slotNumber}, ${formatDateTime(slot.startAt)}`}
                          className="accent-foreground size-4 shrink-0"
                        />
                        <span>{selected ? 'Đã chọn' : isOpen ? 'Đăng ký' : 'Chưa chọn'}</span>
                      </label>
                    );
                  }}
                />
              )}
            </Section>

            {isOpen && (
              <div className="border-border flex flex-wrap items-center gap-3 border-t pt-4">
                <Button
                  type="button"
                  onClick={handleSave}
                  disabled={replace.isPending || !isDirty}
                  className="h-10 px-6 font-medium"
                >
                  {replace.isPending ? 'Đang lưu…' : 'Lưu lịch rảnh'}
                </Button>
                {isDirty && (
                  <span className="text-muted-foreground text-xs">Có thay đổi chưa lưu</span>
                )}
              </div>
            )}
          </div>
        )}
      </Loaded>
    </Page>
  );
}
