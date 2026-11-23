import { CheckCircle2, Clock, Lock, ShieldAlert } from 'lucide-react';
import { useMemo, useState } from 'react';
import { useParams } from 'react-router';

import { Missing, Note, Row, StatusTag } from '@/components/common/DataList';
import { Loaded, Page, Skeleton } from '@/components/common/Page';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';
import { useMyTeam } from '@/hooks/useMyTeam';
import { formatClock, formatCount, formatDate, formatDateTime } from '@/lib/format';

import { useReplaceTeamAvailability, useTeamAvailability } from '../api/sch-api';
import { SCH_MESSAGES } from '../labels';
import type { SlotAvailability } from '../types';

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
    if (!isOpen || !isLeader) return;
    setSaveSuccess(false);
    const next = new Set(selectedIds);
    if (next.has(slotId)) next.delete(slotId);
    else next.add(slotId);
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
      description="Đăng ký các slot thời gian nhóm có thể tham gia bảo vệ. Quy định của mốc: nhóm phải chọn đúng số lượng slot được yêu cầu."
      back={{ to: ROUTES.home, label: 'Trang chủ' }}
    >
      <Loaded query={availability} rows={8}>
        {(data) => (
          <div className="space-y-6">
            <Section id="info" title="Thông tin quy định & tiến độ chọn slot">
              <dl className="border-border border-t">
                <Row label="Trạng thái">
                  <StatusTag tone={data.isOpen ? 'strong' : 'neutral'}>
                    {data.isOpen ? 'Đang mở đăng ký' : 'Đã đóng'}
                  </StatusTag>
                </Row>
                <Row label="Slot đã chọn">
                  <span className="flex flex-wrap items-center gap-2">
                    <span className="figures">
                      {formatCount(selectedCount)}/{formatCount(requiredCount)}
                    </span>
                    {/* Chưa đủ số là việc còn phải làm, không phải lỗi — nên không dùng tông đỏ. */}
                    <StatusTag tone={isExactCount ? 'strong' : 'neutral'}>
                      {isExactCount ? 'Đủ slot' : 'Cần đúng số slot mốc yêu cầu'}
                    </StatusTag>
                  </span>
                </Row>
                <Row label="Hạn chót đăng ký">
                  {data.deadline ? (
                    <span className="figures">{formatDateTime(data.deadline)}</span>
                  ) : (
                    <Missing>Chưa đặt hạn</Missing>
                  )}
                </Row>
                <Row label="Lần khai gần nhất">
                  {data.registeredAt ? (
                    <span className="figures">{formatDateTime(data.registeredAt)}</span>
                  ) : (
                    <Missing>Chưa khai lần nào</Missing>
                  )}
                </Row>
              </dl>
            </Section>

            {!isLeader && (
              <Note icon={ShieldAlert}>
                Bạn đang xem với tư cách thành viên nhóm (Member). Chỉ Trưởng nhóm (Leader) mới có
                quyền lưu lịch rảnh của nhóm.
              </Note>
            )}

            {!data.isOpen && (
              <Note icon={Lock}>
                Cửa sổ đăng ký lịch rảnh hiện đã đóng hoặc quá hạn của mốc. Giao diện đang ở chế độ
                chỉ đọc.
              </Note>
            )}

            {saveSuccess && (
              <Note icon={CheckCircle2}>
                Đã lưu lịch rảnh của nhóm thành công ({formatCount(requiredCount)} slot).
              </Note>
            )}

            {replace.error && <ProblemNotice error={replace.error} messages={SCH_MESSAGES} />}

            <Section
              id="slots"
              title="Danh sách slot theo ngày"
              aside={
                <span className="figures text-muted-foreground text-xs">
                  Yêu cầu đúng: {formatCount(requiredCount)} slot
                </span>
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
                          const canCheck = isOpen && isLeader;
                          return (
                            <label
                              key={slot.timeSlotId}
                              className={`flex items-start gap-2.5 rounded-md border p-3 text-sm transition-colors ${
                                !canCheck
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
                                disabled={!canCheck || replace.isPending}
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

            {isLeader && isOpen && (
              <div className="border-border flex flex-wrap items-center gap-4 border-t pt-4">
                <Button
                  type="button"
                  onClick={handleSave}
                  disabled={!isExactCount || replace.isPending || !isDirty}
                  className="h-10 px-6 font-medium"
                >
                  {replace.isPending ? 'Đang lưu…' : 'Lưu lịch rảnh nhóm'}
                </Button>
                {!isExactCount ? (
                  <span className="text-destructive text-sm font-medium">
                    Phải chọn đúng {formatCount(requiredCount)} slot (hiện đang chọn{' '}
                    {formatCount(selectedCount)} slot).
                  </span>
                ) : isDirty ? (
                  <span className="text-muted-foreground text-xs">Có thay đổi chưa lưu</span>
                ) : null}
              </div>
            )}
          </div>
        )}
      </Loaded>
    </Page>
  );
}
