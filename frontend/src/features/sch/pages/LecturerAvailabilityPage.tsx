import { CheckCircle2, Clock, Lock } from 'lucide-react';
import { useMemo, useState } from 'react';
import { useParams } from 'react-router';

import { Missing, Note, Row, StatusTag } from '@/components/common/DataList';
import { Loaded, Page, Skeleton } from '@/components/common/Page';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';
import { formatClock, formatCount, formatDate, formatDateTime } from '@/lib/format';

import { useMyAvailability, useReplaceMyAvailability } from '../api/sch-api';
import { SCH_MESSAGES } from '../labels';
import type { SlotAvailability } from '../types';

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

  // Gom nhóm slot theo ngày đánh giá
  const groupedSlots = useMemo(() => {
    const map = new Map<string, SlotAvailability[]>();
    for (const slot of slots) {
      const dateKey = formatDate(slot.startAt);
      const list = map.get(dateKey) ?? [];
      list.push(slot);
      map.set(dateKey, list);
    }
    return Array.from(map.entries());
  }, [slots]);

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
        title="Đăng ký lịch rảnh"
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
        title="Đăng ký lịch rảnh"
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
      title={
        availability.data
          ? `Đăng ký lịch rảnh · ${availability.data.roundName}`
          : 'Đăng ký lịch rảnh'
      }
      description="Chọn các slot thời gian bạn có thể tham gia chấm hội đồng. Không giới hạn số slot — bạn có thể chọn toàn bộ slot rảnh hoặc để trống nếu bận cả kỳ."
      back={{ to: ROUTES.home, label: 'Trang chủ' }}
    >
      <Loaded query={availability} rows={8}>
        {(data) => (
          <div className="space-y-6">
            <Section id="info" title="Thông tin mốc & thời hạn">
              <dl className="border-border border-t">
                <Row label="Trạng thái">
                  <StatusTag tone={data.isOpen ? 'strong' : 'neutral'}>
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
              <Note icon={Lock}>
                Cửa sổ đăng ký lịch rảnh hiện đã đóng hoặc quá hạn chung của mốc. Giao diện đang ở
                chế độ chỉ đọc.
              </Note>
            )}

            {saveSuccess && (
              <Note icon={CheckCircle2}>
                Đã lưu lịch rảnh thành công. Hệ thống sẽ sử dụng các slot này trong thuật toán xếp
                lịch.
              </Note>
            )}

            {replace.error && <ProblemNotice error={replace.error} messages={SCH_MESSAGES} />}

            <Section
              id="slots"
              title="Danh sách slot theo ngày"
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
              {groupedSlots.length === 0 ? (
                <p className="text-muted-foreground border-border border-t py-6 text-sm">
                  Mốc này chưa được sinh slot thời gian nào.
                </p>
              ) : (
                <div className="space-y-6">
                  {groupedSlots.map(([dateKey, daySlots]) => (
                    <div key={dateKey} className="border-border space-y-3 rounded-md border p-4">
                      <div className="border-border flex items-center justify-between border-b pb-2">
                        <span className="flex items-center gap-2 text-sm font-medium">
                          <Clock className="text-muted-foreground size-4" aria-hidden="true" />
                          Ngày <span className="figures">{dateKey}</span>
                        </span>
                        <span className="figures text-muted-foreground text-xs">
                          {formatCount(
                            daySlots.filter((s) => selectedIds.has(s.timeSlotId)).length,
                          )}
                          /{formatCount(daySlots.length)} slot đã chọn
                        </span>
                      </div>

                      <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-5">
                        {daySlots.map((slot) => {
                          const isChecked = selectedIds.has(slot.timeSlotId);
                          return (
                            <label
                              key={slot.timeSlotId}
                              className={`flex items-start gap-2.5 rounded-md border p-3 text-sm transition-colors ${
                                !isOpen
                                  ? 'cursor-not-allowed opacity-75'
                                  : 'hover:bg-muted/50 cursor-pointer'
                              } ${
                                isChecked
                                  ? 'border-primary/50 bg-primary/5'
                                  : 'border-border bg-background'
                              }`}
                            >
                              <input
                                type="checkbox"
                                checked={isChecked}
                                disabled={!isOpen || replace.isPending}
                                onChange={() => handleToggle(slot.timeSlotId)}
                                className="accent-foreground mt-0.5 size-4 shrink-0"
                              />
                              <div className="min-w-0 space-y-0.5">
                                <span className="figures block font-medium">
                                  Slot {slot.slotNumber}
                                </span>
                                <span className="figures text-muted-foreground block text-xs">
                                  {formatClock(slot.startAt)} – {formatClock(slot.endAt)}
                                </span>
                              </div>
                            </label>
                          );
                        })}
                      </div>
                    </div>
                  ))}
                </div>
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
