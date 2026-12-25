import { useState } from 'react';
import { Link } from 'react-router';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Field, Select, Textarea } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { ProblemNotice } from '@/components/common/ProblemNotice';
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
  useReplaceCouncilMember,
  useRooms,
} from '../api/sch-api';
import { COUNCIL_ROLE_LABEL, REVIEW_SESSION_STATUS_LABEL, SCH_MESSAGES } from '../labels';
import type { Council, CouncilSlot, ReviewSession, TimeSlot } from '../types';
import { BlockerList } from './BlockerList';
import { Drawer } from './Drawer';
import { ScheduleGrid } from './ScheduleGrid';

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
        <StatusTag
          tone={
            session.status === 'Cancelled'
              ? 'alert'
              : session.status === 'Completed'
                ? 'success'
                : 'info'
          }
        >
          {REVIEW_SESSION_STATUS_LABEL[session.status]}
        </StatusTag>
        {session.status !== 'Cancelled' && (
          <Link to={ROUTES.pmSessionMatrix(session.id)} className="text-xs underline">
            Ma trận đối chiếu
          </Link>
        )}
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
            variant="default"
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
          flash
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
          variant="default"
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
      {assign.error && <ProblemNotice flash error={assign.error} messages={SCH_MESSAGES} />}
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
          flash
          error={replace.error}
          messages={SCH_MESSAGES}
          action={<BlockerList error={replace.error} />}
        />
      )}
    </>
  );
}

export function CouncilCard({ council }: { council: Council }) {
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
            <StatusTag tone="info">{COUNCIL_ROLE_LABEL[m.councilRole]}</StatusTag>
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
            <ProblemNotice flash error={del.error} messages={SCH_MESSAGES} className="mt-2" />
          )}
        </div>
      )}
    </Section>
  );
}

/** SCR-26 — FR-SCH-07, 12: lưới lịch; bấm một ô để chỉnh phòng và lượt review. */
export function BoardCalendar({
  councils,
  timeSlots,
}: {
  councils: Council[];
  timeSlots: TimeSlot[];
}) {
  const [councilId, setCouncilId] = useState('');
  const [room, setRoom] = useState('');
  const [slotId, setSlotId] = useState<number>();
  const allSlots = councils.flatMap((council) =>
    council.slots.map((slot) => ({ ...slot, council })),
  );
  const rooms = [
    ...new Set(allSlots.flatMap((slot) => (slot.roomCode ? [slot.roomCode] : []))),
  ].sort();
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
              className="border-primary/60 bg-primary/10 text-foreground hover:bg-primary/15 aria-pressed:border-primary aria-pressed:bg-primary/20 aria-pressed:ring-primary flex min-h-16 w-full flex-col items-center justify-center rounded-lg border px-2 py-1 text-center aria-pressed:ring-1 md:h-16"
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
      <Drawer
        open={!!active}
        title={active ? 'Chỉnh slot · Hội đồng ' + active.council.code : ''}
        onClose={() => setSlotId(undefined)}
      >
        {active && <SlotBlock key={active.id} slot={active} councils={councils} />}
      </Drawer>
    </div>
  );
}
