import { type FormEvent, useState } from 'react';

import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Checkbox, Field } from '@/components/common/Field';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Switch } from '@/components/common/Switch';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import { formText } from '@/lib/utils';

import { useCreateRoom, useRooms, useUpdateRoom } from '../api/sch-api';
import { SCH_MESSAGES } from '../labels';
import type { Room } from '../types';

/** SCR-24 — FR-SCH-08: thêm phòng, đổi mã/toà nhà, vô hiệu hoá (không xoá). */
function RoomRow({ room }: { room: Room }) {
  const update = useUpdateRoom(room.id);
  const [editing, setEditing] = useState(false);
  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    const building = formText(f, 'building');
    void update
      .mutateAsync({
        code: formText(f, 'code'),
        building: building || undefined,
        clearBuilding: !building && !!room.building,
      })
      .then(
        () => setEditing(false),
        () => undefined,
      );
  };
  return (
    <li className="border-border space-y-2 border-b py-3">
      {editing ? (
        <form onSubmit={submit} className="flex flex-wrap items-end gap-3">
          <Field label="Mã phòng">
            {(a) => <Input {...a} name="code" defaultValue={room.code} maxLength={20} required />}
          </Field>
          <Field label="Toà nhà">
            {(a) => (
              <Input {...a} name="building" defaultValue={room.building ?? ''} maxLength={50} />
            )}
          </Field>
          <Button type="submit" disabled={update.isPending}>
            Lưu
          </Button>
          <Button type="button" variant="outline" onClick={() => setEditing(false)}>
            Huỷ
          </Button>
        </form>
      ) : (
        <div className="flex flex-wrap items-center justify-between gap-3 text-sm">
          <div className="flex flex-wrap items-center gap-3">
            <span className="figures font-medium">{room.code}</span>
            {room.building ? <span>{room.building}</span> : <Missing>Chưa có toà nhà</Missing>}
            <StatusTag tone={room.isActive ? 'success' : 'alert'}>
              {room.isActive ? 'Đang dùng' : 'Đã vô hiệu hoá'}
            </StatusTag>
          </div>
          <div className="flex items-center gap-4">
            <Button type="button" variant="outline" onClick={() => setEditing(true)}>
              Sửa
            </Button>
            <Switch
              label={
                <>
                  Cho dùng<span className="sr-only"> phòng {room.code}</span>
                </>
              }
              checked={room.isActive}
              pending={update.isPending}
              onChange={(isActive) => update.mutate({ isActive })}
            />
          </div>
        </div>
      )}
      {update.error && <ProblemNotice flash error={update.error} messages={SCH_MESSAGES} />}
    </li>
  );
}

export default function RoomsPage() {
  return (
    <Page
      className="sch-workspace"
      title="Phòng hội đồng"
      description="Danh mục phòng họp. Phòng chỉ vô hiệu hoá, không xoá — lịch cũ vẫn phải đọc được tên phòng."
      back={{ to: ROUTES.home, label: 'Trang chủ' }}
    >
      <RoomsManager />
    </Page>
  );
}

/** Thêm và sửa phòng — dùng ở trang SCR-24 và popup trong "Xếp lịch". */
export function RoomsManager() {
  const [showInactive, setShowInactive] = useState(true);
  const rooms = useRooms(showInactive);
  const create = useCreateRoom();

  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const form = e.currentTarget;
    const f = new FormData(form);
    void create
      .mutateAsync({ code: formText(f, 'code'), building: formText(f, 'building') || undefined })
      .then(
        () => form.reset(),
        () => undefined,
      );
  };

  // Form thêm chỉ có hai ô và một nút — hẹp vĩnh viễn, nên đứng cạnh danh sách.
  return (
    <div className="grid grid-cols-1 items-stretch gap-6 xl:grid-cols-12">
      <Section
        id="add-room"
        title="Thêm phòng"
        hint="Thêm được bất kỳ lúc nào, kể cả sau khi công bố lịch"
        className="xl:col-span-5"
      >
        <form onSubmit={submit} className="flex flex-wrap items-end gap-3">
          <Field label="Mã phòng">
            {(a) => <Input {...a} name="code" maxLength={20} required />}
          </Field>
          <Field
            label={
              <>
                Toà nhà <span className="text-muted-foreground font-normal">(không bắt buộc)</span>
              </>
            }
          >
            {(a) => <Input {...a} name="building" maxLength={50} />}
          </Field>
          <Button variant="create" type="submit" disabled={create.isPending}>
            Thêm phòng
          </Button>
        </form>
        {create.error && (
          <ProblemNotice flash error={create.error} messages={SCH_MESSAGES} className="mt-3" />
        )}
      </Section>

      <Section id="rooms" title="Danh sách phòng" className="xl:col-span-7">
        <Checkbox
          label="Hiện cả phòng đã vô hiệu hoá"
          checked={showInactive}
          onChange={(e) => setShowInactive(e.target.checked)}
          className="mb-3"
        />
        <Loaded query={rooms} rows={4}>
          {(list) =>
            list.length === 0 ? (
              <Note>Chưa có phòng nào. Thêm phòng ở trên để gán cho hội đồng.</Note>
            ) : (
              <ul className="record-scroll" aria-label="Danh sách phòng" tabIndex={0}>
                {list.map((r) => (
                  <RoomRow key={r.id} room={r} />
                ))}
              </ul>
            )
          }
        </Loaded>
      </Section>
    </div>
  );
}
