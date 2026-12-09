import { useState } from 'react';
import { Link } from 'react-router';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Field, Select, Textarea } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded, Page, Skeleton } from '@/components/common/Page';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import { type PersonOption, PersonPicker } from '@/features/acd/components/PersonPicker';
import { formatClock, formatShortDateTime } from '@/lib/format';

import {
  useAssignCouncilSlotRoom,
  useCancelReviewSession,
  useDeleteCouncil,
  useMoveReviewSession,
  usePublishSchedule,
  useReplaceCouncilMember,
  useRooms,
  useRoundCouncils,
  useRoundTimeSlots,
} from '../api/sch-api';
import { BlockerList } from '../components/BlockerList';
import { ScheduleGrid } from '../components/ScheduleGrid';
import { useScheduleRound } from '../hooks/useScheduleRound';
import { COUNCIL_ROLE_LABEL, REVIEW_SESSION_STATUS_LABEL, SCH_MESSAGES } from '../labels';
import type { Council, CouncilSlot, ReviewSession, TimeSlot } from '../types';

/** FR-SCH-12 — chuyển lượt sang council slot khác (kèm cảnh báo bản đã niêm phong) hoặc huỷ có lý do. */
function SessionRow({ session, councils }: { session: ReviewSession; councils: Council[] }) {
  const move = useMoveReviewSession(session.id);
  const cancel = useCancelReviewSession(session.id);
  const [target, setTarget] = useState('');
  const [reason, setReason] = useState('');
  const closed = session.status === 'Completed' || session.status === 'Cancelled';
  const options = councils.flatMap((c) =>
    c.slots
      .filter((s) => s.id !== session.councilSlotId)
      .map((s) => ({
        key: `${c.id}:${s.timeSlotId}`,
        label: `${c.code} · ${formatShortDateTime(s.startAt)}`,
      })),
  );
  return (
    <li className="border-border space-y-2 border-t py-2 text-sm">
      <div className="flex flex-wrap items-center gap-2">
        <span className="figures font-medium">{session.projectCode}</span>
        <StatusTag tone={session.status === 'Cancelled' ? 'alert' : 'neutral'}>
          {REVIEW_SESSION_STATUS_LABEL[session.status]}
        </StatusTag>
        {session.cancellationReason && (
          <span className="text-muted-foreground text-xs">{session.cancellationReason}</span>
        )}
      </div>
      {!closed && (
        <div className="flex flex-wrap items-start gap-2">
          <Select
            aria-label={`Chuyển ${session.projectCode} tới`}
            value={target}
            onChange={(e) => setTarget(e.target.value)}
            className="w-full sm:w-auto sm:min-w-[12rem]"
          >
            <option value="">Chuyển tới…</option>
            {options.map((o) => (
              <option key={o.key} value={o.key}>
                {o.label}
              </option>
            ))}
          </Select>
          <Button
            type="button"
            variant="outline"
            disabled={!target || move.isPending}
            onClick={() => {
              const [councilId, timeSlotId] = target.split(':').map(Number) as [number, number];
              move.mutate({ councilId, timeSlotId }, { onSuccess: () => setTarget('') });
            }}
          >
            Chuyển
          </Button>
          <InlineConfirm
            variant="destructive"
            label="Huỷ lượt"
            confirmLabel="Huỷ lượt review"
            consequence="Nhóm và hội đồng liên quan được thông báo. Lý do là bắt buộc."
            canConfirm={reason.trim().length > 0}
            pending={cancel.isPending}
            onConfirm={() => cancel.mutateAsync({ reason: reason.trim() })}
          >
            <Textarea
              aria-label="Lý do huỷ"
              maxLength={500}
              value={reason}
              onChange={(e) => setReason(e.target.value)}
            />
          </InlineConfirm>
        </div>
      )}
      {move.data?.submissionKeptSealed && (
        <Note dismissible>
          Bộ minh chứng của nhóm đã niêm phong nên hạn nộp không đổi — nhóm vẫn được chấm trên bản
          đã niêm phong dù buổi review đã lùi lại.
        </Note>
      )}
      {move.isSuccess && <ActionSuccess>Đã chuyển lượt review.</ActionSuccess>}
      {cancel.isSuccess && <ActionSuccess>Đã huỷ lượt review.</ActionSuccess>}
      {(move.error || cancel.error) && (
        <ProblemNotice
          error={move.error ?? cancel.error}
          messages={SCH_MESSAGES}
          action={<BlockerList error={move.error ?? cancel.error} />}
        />
      )}
    </li>
  );
}

/** FR-SCH-09 — gán phòng và link họp cho một council slot. */
function SlotBlock({ slot, councils }: { slot: CouncilSlot; councils: Council[] }) {
  const rooms = useRooms();
  const assign = useAssignCouncilSlotRoom(slot.id);
  const [roomId, setRoomId] = useState(slot.roomId ? String(slot.roomId) : '');
  const [url, setUrl] = useState(slot.meetingUrl ?? '');
  return (
    <div className="space-y-2 py-3">
      <div className="flex flex-wrap items-center gap-3 text-sm">
        <span className="figures font-medium">
          {formatShortDateTime(slot.startAt)}–{formatClock(slot.endAt)}
        </span>
        <span>
          {slot.roomCode ? (
            `${slot.roomCode}${slot.building ? ` (${slot.building})` : ''}`
          ) : (
            <Missing>Chưa gán phòng</Missing>
          )}
        </span>
      </div>
      <div className="flex flex-wrap items-end gap-2">
        <Select
          aria-label="Phòng"
          value={roomId}
          onChange={(e) => setRoomId(e.target.value)}
          className="w-full sm:w-auto sm:min-w-[10rem]"
        >
          <option value="">Không phòng</option>
          {(rooms.data ?? []).map((r) => (
            <option key={r.id} value={r.id}>
              {r.code}
              {r.building ? ` · ${r.building}` : ''}
            </option>
          ))}
        </Select>
        <Input
          aria-label="Link họp"
          placeholder="Link họp (tuỳ chọn)"
          maxLength={500}
          value={url}
          onChange={(e) => setUrl(e.target.value)}
          className="w-full sm:w-auto sm:min-w-[16rem]"
        />
        <Button
          type="button"
          variant="outline"
          disabled={assign.isPending}
          onClick={() =>
            assign.mutate({
              roomId: roomId ? Number(roomId) : undefined,
              clearRoom: !roomId,
              meetingUrl: url || undefined,
              clearMeetingUrl: !url,
            })
          }
        >
          Lưu phòng
        </Button>
      </div>
      {assign.isSuccess && <ActionSuccess>Đã lưu thông tin phòng.</ActionSuccess>}
      {assign.error && <ProblemNotice error={assign.error} messages={SCH_MESSAGES} />}
      <ul className="record-scroll" aria-label="Các phiên trong slot" tabIndex={0}>
        {slot.sessions.map((s) => (
          <SessionRow key={s.id} session={s} councils={councils} />
        ))}
      </ul>
    </div>
  );
}

/** FR-SCH-13 — thay một thành viên, người mới giữ vai; lý do bắt buộc. */
function ReplaceMember({ council, lecturerId }: { council: Council; lecturerId: number }) {
  const replace = useReplaceCouncilMember(council.id);
  const [person, setPerson] = useState<PersonOption | null>(null);
  const [reason, setReason] = useState('');
  return (
    <>
      <InlineConfirm
        label="Thay"
        confirmLabel="Thay thành viên"
        consequence="Người cũ, người mới và các nhóm liên quan được thông báo. Chỉ thay được khi mọi lượt còn ở trạng thái Đã xếp."
        canConfirm={!!person && reason.trim().length > 0}
        pending={replace.isPending}
        onConfirm={() =>
          replace.mutateAsync({
            lecturerId,
            body: { newLecturerId: person!.id, reason: reason.trim() },
          })
        }
      >
        <div className="grid gap-3 sm:grid-cols-2">
          <div className="min-w-0 space-y-2">
            <p className="text-sm font-medium">Giảng viên mới</p>
            {person ? (
              <>
                <p className="text-sm">
                  {person.fullName} · {person.code}
                </p>
                <Button type="button" variant="outline" onClick={() => setPerson(null)}>
                  Chọn người khác
                </Button>
              </>
            ) : (
              <PersonPicker
                kind="Lecturer"
                label="Giảng viên mới"
                onPick={setPerson}
                excludeIds={council.members.map((m) => m.lecturerId)}
              />
            )}
          </div>
          <Field label="Lý do">
            {(a) => (
              <Textarea
                {...a}
                maxLength={500}
                value={reason}
                onChange={(e) => setReason(e.target.value)}
              />
            )}
          </Field>
        </div>
      </InlineConfirm>
      {replace.isSuccess && <ActionSuccess>Đã thay thành viên hội đồng.</ActionSuccess>}
      {replace.error && (
        <ProblemNotice
          error={replace.error}
          messages={SCH_MESSAGES}
          action={<BlockerList error={replace.error} />}
        />
      )}
    </>
  );
}

function CouncilCard({ council }: { council: Council }) {
  const del = useDeleteCouncil();
  const sessionCount = council.slots.reduce((n, s) => n + s.sessions.length, 0);
  return (
    <Section
      id={`council-${council.id}`}
      title={`Hội đồng ${council.code}`}
      aside={`${sessionCount} lượt · ${council.slots.length} slot`}
    >
      <ul className="mb-3 space-y-1 text-sm">
        {council.members.map((m) => (
          <li key={m.lecturerId} className="flex flex-wrap items-center gap-2">
            <span className="font-medium">{m.fullName}</span>
            <span className="figures text-muted-foreground">({m.lecturerCode})</span>
            <StatusTag>{COUNCIL_ROLE_LABEL[m.councilRole]}</StatusTag>
            <ReplaceMember council={council} lecturerId={m.lecturerId} />
          </li>
        ))}
      </ul>
      {sessionCount === 0 && (
        <div className="mt-3">
          <InlineConfirm
            variant="destructive"
            label="Xoá hội đồng"
            confirmLabel="Xoá"
            consequence="Hội đồng chưa có lượt review nào nên xoá được; thao tác không hoàn tác."
            pending={del.isPending}
            onConfirm={() => del.mutateAsync(council.id)}
          />
          {del.error && (
            <ProblemNotice error={del.error} messages={SCH_MESSAGES} className="mt-2" />
          )}
        </div>
      )}
    </Section>
  );
}

function BoardCalendar({ councils, timeSlots }: { councils: Council[]; timeSlots: TimeSlot[] }) {
  const [councilId, setCouncilId] = useState('');
  const [room, setRoom] = useState('');
  const [slotId, setSlotId] = useState<number>();
  const allSlots = councils.flatMap((council) =>
    council.slots.map((slot) => ({ ...slot, council })),
  );
  const rooms = [
    ...new Set(allSlots.flatMap((slot) => (slot.roomCode ? [slot.roomCode] : []))),
  ].sort();
  const visibleCouncils = councils.filter(
    (council) => !councilId || String(council.id) === councilId,
  );
  const slots = allSlots.filter(
    (slot) =>
      (!councilId || String(slot.council.id) === councilId) &&
      (!room || (room === 'missing' ? !slot.roomId : slot.roomCode === room)),
  );
  const active = slots.find((slot) => slot.id === slotId);
  return (
    <div className="space-y-5">
      <div className="border-border bg-muted/30 flex flex-wrap items-end gap-3 rounded-lg border p-4">
        <Field label="Hội đồng">
          {(props) => (
            <Select {...props} value={councilId} onChange={(e) => setCouncilId(e.target.value)}>
              <option value="">Tất cả hội đồng</option>
              {councils.map((council) => (
                <option key={council.id} value={council.id}>
                  {council.code}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Phòng">
          {(props) => (
            <Select {...props} value={room} onChange={(e) => setRoom(e.target.value)}>
              <option value="">Tất cả phòng</option>
              <option value="missing">Chưa gán phòng</option>
              {rooms.map((code) => (
                <option key={code}>{code}</option>
              ))}
            </Select>
          )}
        </Field>
        <p className="text-muted-foreground py-2 text-sm">
          {slots.length} slot · {slots.filter((slot) => !slot.roomId).length} thiếu phòng
        </p>
      </div>
      {slots.length || timeSlots.length ? (
        <ScheduleGrid
          items={slots}
          timeSlots={timeSlots}
          label="Bảng xếp lịch hội đồng"
          weekly
          render={(slot) => (
            <button
              key={slot.id}
              type="button"
              aria-pressed={active?.id === slot.id}
              aria-controls="slot-editor"
              onClick={() => setSlotId(slot.id)}
              className="border-primary/30 bg-primary/10 text-foreground hover:bg-primary/15 aria-pressed:border-primary aria-pressed:bg-primary/20 aria-pressed:ring-primary flex min-h-16 w-full flex-col items-center justify-center rounded-lg border px-2 py-1 text-center aria-pressed:ring-1 md:h-16"
            >
              <span className="block font-semibold">{slot.council.code}</span>
              <span className="text-muted-foreground block text-xs">
                {slot.sessions.length} lượt · {slot.roomCode ?? 'Chưa gán phòng'}
              </span>
              {!slot.roomId && <StatusTag tone="alert">Thiếu phòng</StatusTag>}
            </button>
          )}
        />
      ) : (
        <Note>Không có slot khớp bộ lọc.</Note>
      )}
      <Section
        id="slot-editor"
        title={active ? 'Chỉnh slot · Hội đồng ' + active.council.code : 'Chi tiết slot'}
      >
        {active ? (
          <SlotBlock key={active.id} slot={active} councils={councils} />
        ) : (
          <p className="text-muted-foreground text-sm">
            Chọn một ô trên lịch để xem và chỉnh lượt review.
          </p>
        )}
      </Section>
      <details className="border-border rounded-lg border p-4">
        <summary className="cursor-pointer font-semibold">Thành viên hội đồng</summary>
        <div className="mt-4 space-y-4">
          {visibleCouncils.map((council) => (
            <CouncilCard key={council.id} council={council} />
          ))}
        </div>
      </details>
    </div>
  );
}

/** SCR-26 — FR-SCH-07, 12, 13, 10: bảng lịch, chỉnh tay, thay người và công bố. */
export default function ScheduleBoardPage() {
  const context = useScheduleRound(ROUTES.pmScheduleBoard);
  return <ScheduleBoard key={context.roundId} context={context} />;
}

function ScheduleBoard({ context }: { context: ReturnType<typeof useScheduleRound> }) {
  const { working, roundId, picker } = context;
  const councils = useRoundCouncils(roundId);
  const timeSlots = useRoundTimeSlots(roundId);
  const publish = usePublishSchedule(roundId);

  if (working.isLoading) {
    return (
      <Page className="sch-workspace" title="Bảng xếp lịch">
        <Skeleton rows={6} />
      </Page>
    );
  }
  if (!roundId) {
    return (
      <Page
        className="sch-workspace"
        title="Bảng xếp lịch"
        back={{ to: ROUTES.home, label: 'Trang chủ' }}
      >
        {working.error ? (
          <ProblemNotice
            error={working.error}
            action={<RetryButton what="mốc đánh giá" onRetry={working.refetch} />}
          />
        ) : (
          <Note>Kỳ hiện tại chưa có mốc nào.</Note>
        )}
      </Page>
    );
  }

  return (
    <Page
      className="sch-workspace"
      title="Bảng xếp lịch"
      description="Xem lịch theo khung giờ, kiểm tra phòng và chỉnh các lượt review trước khi công bố."
      back={{ to: ROUTES.pmSchedule(roundId), label: 'Lượt xếp lịch' }}
      actions={
        <>
          {picker}
          <Button asChild variant="outline">
            <Link to={ROUTES.pmRooms}>Phòng</Link>
          </Button>
        </>
      }
    >
      <div className="border-border bg-muted/30 mb-5 space-y-3 rounded-lg border p-4">
        <InlineConfirm
          label="Công bố lịch"
          confirmLabel="Công bố"
          variant="default"
          consequence="Thông báo mọi thành viên hội đồng và nhóm, chốt hạn nộp cho mọi nhóm, rồi chuyển mốc từ “Xếp lịch” sang “Nộp minh chứng” — cửa sổ nộp minh chứng mở ra."
          pending={publish.isPending}
          disabled={!councils.data?.length}
          onConfirm={() => publish.mutateAsync()}
        />
        {councils.data?.length === 0 && (
          <p className="text-muted-foreground text-sm">
            Chưa có hội đồng nào để công bố — chạy xếp lịch và áp dụng một lần chạy trước.
          </p>
        )}
        {publish.error && (
          <ProblemNotice
            error={publish.error}
            messages={SCH_MESSAGES}
            action={<BlockerList error={publish.error} />}
          />
        )}
        {publish.data && (
          <ActionSuccess>
            Đã công bố {publish.data.sessionCount} lượt; thông báo{' '}
            {publish.data.notifiedLecturerCount} giảng viên và {publish.data.notifiedStudentCount}{' '}
            sinh viên.
            {publish.data.councilSlotsWithoutRoom > 0 &&
              ` Còn ${publish.data.councilSlotsWithoutRoom} slot chưa có phòng.`}
          </ActionSuccess>
        )}
      </div>

      <Loaded query={councils} rows={5}>
        {(list) => (
          <Loaded query={timeSlots} rows={5}>
            {(slots) => (
              <>
                {list.length === 0 && (
                  <Note>Mốc chưa có hội đồng nào. Chạy và áp dụng pha 1 ở màn Lượt xếp lịch.</Note>
                )}
                {(list.length > 0 || slots.length > 0) && (
                  <BoardCalendar councils={list} timeSlots={slots} />
                )}
              </>
            )}
          </Loaded>
        )}
      </Loaded>
    </Page>
  );
}
