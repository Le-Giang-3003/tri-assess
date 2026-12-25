import { Search } from 'lucide-react';
import { type FormEvent, useState } from 'react';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { ClientPaged } from '@/components/common/ClientPaged';
import { Note, StatusTag } from '@/components/common/DataList';
import { Checkbox, Field } from '@/components/common/Field';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Switch } from '@/components/common/Switch';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import {
  useArtifactTypes,
  useCreateArtifactType,
  useUpdateArtifactType,
} from '@/features/evd/api/evd-api';
import { EVD_MESSAGES } from '@/features/evd/labels';
import type { ArtifactType } from '@/features/evd/types';
import { formText } from '@/lib/utils';

import { useReplaceSlotTemplates, useSlotTemplates } from '../api/sch-api';
import { SCH_MESSAGES } from '../labels';
import type { SlotTemplate } from '../types';

/** FR-SCH-01 — Admin thay cả tập khuôn slot (1–5); khuôn không gửi lên bị tắt. */
function SlotTemplates({
  templates,
  replace,
}: {
  templates: SlotTemplate[];
  replace: ReturnType<typeof useReplaceSlotTemplates>;
}) {
  const [draft, setDraft] = useState<SlotTemplate[] | null>(null);
  const rows = draft ?? templates;
  const set = (i: number, patch: Partial<SlotTemplate>) =>
    setDraft(rows.map((r, j) => (j === i ? { ...r, ...patch } : r)));
  return (
    <>
      <div className="divide-border divide-y border-y">
        {rows.map((t, i) => (
          <div key={t.slotNumber} className="py-4 first:pt-0 last:pb-0">
            <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
              <span className="figures text-sm font-semibold">Slot {t.slotNumber}</span>
              <Checkbox
                label="Đang dùng"
                checked={t.isActive}
                onChange={(e) => set(i, { isActive: e.target.checked })}
              />
            </div>
            <div className="grid gap-3 min-[420px]:grid-cols-2">
              <Field label="Bắt đầu">
                {(a) => (
                  <Input
                    {...a}
                    type="time"
                    value={t.startTime}
                    onChange={(e) => set(i, { startTime: e.target.value })}
                  />
                )}
              </Field>
              <Field label="Kết thúc">
                {(a) => (
                  <Input
                    {...a}
                    type="time"
                    value={t.endTime}
                    onChange={(e) => set(i, { endTime: e.target.value })}
                  />
                )}
              </Field>
            </div>
          </div>
        ))}
      </div>
      <p className="text-muted-foreground mt-5 text-sm">
        Sửa khuôn không đổi slot đã sinh cho các mốc.
      </p>
      {replace.isSuccess && (
        <ActionSuccess className="mt-4" onClose={replace.reset}>
          Đã lưu khuôn slot.
        </ActionSuccess>
      )}
      <Button
        type="button"
        disabled={!draft || replace.isPending}
        className="mt-4"
        onClick={() => replace.mutate({ slots: rows }, { onSuccess: () => setDraft(null) })}
      >
        Lưu khuôn slot
      </Button>
      {replace.error && (
        <ProblemNotice flash error={replace.error} messages={SCH_MESSAGES} className="mt-3" />
      )}
    </>
  );
}

function ArtifactTypeRow({ type }: { type: ArtifactType }) {
  const update = useUpdateArtifactType(type.code);
  const [editing, setEditing] = useState(false);
  const [name, setName] = useState(type.name);
  const [sortOrder, setSortOrder] = useState(String(type.sortOrder));

  const saveEdit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const parsedOrder = Number(sortOrder);
    if (!name.trim() || Number.isNaN(parsedOrder) || parsedOrder < 0) return;
    void update.mutateAsync({ name: name.trim(), sortOrder: parsedOrder }).then(
      () => setEditing(false),
      () => undefined,
    );
  };

  return (
    <li className="border-border border-b py-4 text-sm first:pt-0 last:border-b-0">
      <div className="grid gap-3 @min-[34rem]:grid-cols-[minmax(0,1fr)_auto] @min-[34rem]:items-center">
        <div className="min-w-0">
          <div className="flex flex-wrap items-center gap-x-3 gap-y-1.5">
            <span className="figures font-semibold">{type.code}</span>
            <StatusTag tone={type.isActive ? 'success' : 'alert'}>
              {type.isActive ? 'Đang dùng' : 'Đã vô hiệu hoá'}
            </StatusTag>
            <span className="figures text-muted-foreground text-xs">Thứ tự {type.sortOrder}</span>
          </div>
          <p className="mt-1.5 break-words">{type.name}</p>
        </div>
        <div className="flex flex-wrap items-center gap-x-4 gap-y-2 @min-[34rem]:justify-end">
          {!editing && (
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => {
                setName(type.name);
                setSortOrder(String(type.sortOrder));
                setEditing(true);
              }}
            >
              Sửa
            </Button>
          )}
          <Switch
            label={
              <>
                Cho dùng<span className="sr-only"> tag {type.code}</span>
              </>
            }
            checked={type.isActive}
            pending={update.isPending}
            onChange={(isActive) => update.mutate({ isActive })}
          />
        </div>
      </div>

      {editing && (
        <form
          onSubmit={saveEdit}
          className="bg-muted/30 mt-4 flex flex-wrap items-end gap-3 rounded-lg p-4"
        >
          <Field label="Tên hiển thị" className="min-w-[14rem] flex-1">
            {(a) => (
              <Input
                {...a}
                value={name}
                onChange={(e) => setName(e.target.value)}
                maxLength={100}
                required
              />
            )}
          </Field>
          <Field label="Thứ tự" className="w-28">
            {(a) => (
              <Input
                {...a}
                type="number"
                min={0}
                value={sortOrder}
                onChange={(e) => setSortOrder(e.target.value)}
                required
                className="figures"
              />
            )}
          </Field>
          <Button type="submit" size="sm" disabled={update.isPending}>
            {update.isPending ? 'Đang lưu…' : 'Lưu'}
          </Button>
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={() => setEditing(false)}
            disabled={update.isPending}
          >
            Huỷ
          </Button>
        </form>
      )}

      {update.error && (
        <ProblemNotice flash error={update.error} messages={EVD_MESSAGES} className="mt-3 w-full" />
      )}
    </li>
  );
}

/** SCR-16 — FR-SCH-01 (khuôn slot) và FR-EVD-06 (tag tài liệu), cả hai là việc của Admin. */
export default function CatalogsPage() {
  const templates = useSlotTemplates();
  const types = useArtifactTypes(true);
  const create = useCreateArtifactType();
  // Lưu xong form gắn lại theo `key`: giữ mutation ở đây để báo "đã lưu" không mất theo.
  const replace = useReplaceSlotTemplates();
  const [search, setSearch] = useState('');

  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const form = e.currentTarget;
    const f = new FormData(form);
    const rawOrder = formText(f, 'sortOrder');
    const sortOrder = rawOrder ? Number(rawOrder) : undefined;
    void create
      .mutateAsync({ code: formText(f, 'code'), name: formText(f, 'name'), sortOrder })
      .then(
        () => form.reset(),
        () => undefined,
      );
  };

  return (
    <Page
      className="sch-workspace"
      title="Tag tài liệu & khuôn slot"
      description="Hai danh mục dùng chung cho mọi mốc: khuôn giờ của slot hội đồng và các tag tài liệu minh chứng."
      back={{ to: ROUTES.home, label: 'Trang chủ' }}
    >
      <div className="grid grid-cols-1 items-stretch gap-6 xl:grid-cols-12">
        <Section
          id="slot-templates"
          title="Khuôn slot trong ngày"
          hint="Tối đa 5 khuôn, không chồng giờ"
          className="min-w-0 xl:col-span-5"
        >
          <Loaded query={templates} rows={3}>
            {(list) =>
              list.length === 0 ? (
                <Note>Chưa có khuôn slot nào.</Note>
              ) : (
                <SlotTemplates key={JSON.stringify(list)} templates={list} replace={replace} />
              )
            }
          </Loaded>
        </Section>

        <Section
          id="artifact-types"
          title="Tag tài liệu"
          hint="Vô hiệu hoá, không xoá — bộ nộp cũ vẫn cần đọc được tag"
          className="@container min-w-0 xl:col-span-7"
        >
          <form onSubmit={submit} className="border-border bg-muted/30 rounded-lg border p-4">
            <h3 className="mb-4 text-sm font-semibold">Tạo tag mới</h3>
            <div className="grid gap-3 @min-[30rem]:grid-cols-[minmax(0,1fr)_minmax(0,1.5fr)]">
              <Field label="Mã tag">
                {(a) => <Input {...a} name="code" maxLength={20} required />}
              </Field>
              <Field label="Tên hiển thị">
                {(a) => <Input {...a} name="name" maxLength={100} required />}
              </Field>
            </div>
            <div className="mt-3 flex flex-wrap items-end gap-3">
              <Field label="Thứ tự" className="w-32">
                {(a) => (
                  <Input {...a} name="sortOrder" type="number" min={0} placeholder="Tự động" />
                )}
              </Field>
              <Button variant="create" type="submit" disabled={create.isPending}>
                {create.isPending ? 'Đang thêm…' : 'Thêm tag'}
              </Button>
            </div>
          </form>
          {create.error && (
            <ProblemNotice flash error={create.error} messages={EVD_MESSAGES} className="mt-3" />
          )}
          <div className="mt-6 mb-4 flex flex-wrap items-end justify-between gap-3">
            <h3 className="pb-1 text-sm font-semibold">Danh sách tag</h3>
            <Field label="Tìm tag" className="w-full @min-[34rem]:w-64">
              {(a) => (
                <div className="relative">
                  <Search
                    className="text-muted-foreground pointer-events-none absolute top-1/2 left-2.5 size-4 -translate-y-1/2"
                    aria-hidden="true"
                  />
                  <Input
                    {...a}
                    type="search"
                    value={search}
                    onChange={(e) => setSearch(e.target.value)}
                    placeholder="Mã hoặc tên…"
                    className="pl-8"
                  />
                </div>
              )}
            </Field>
          </div>
          <Loaded query={types} rows={3}>
            {(list) => {
              const q = search.trim().toLowerCase();
              const filtered = q
                ? list.filter(
                    (t) => t.code.toLowerCase().includes(q) || t.name.toLowerCase().includes(q),
                  )
                : list;

              return list.length === 0 ? (
                <Note>Chưa có tag tài liệu nào.</Note>
              ) : filtered.length === 0 ? (
                <Note>Không tìm thấy tag nào khớp &quot;{search.trim()}&quot;.</Note>
              ) : (
                <ClientPaged items={filtered} initialPageSize={5} summary="total">
                  {(rows) => (
                    <ul className="record-scroll" aria-label="Danh sách tag tài liệu" tabIndex={0}>
                      {rows.map((t) => (
                        <ArtifactTypeRow key={t.code} type={t} />
                      ))}
                    </ul>
                  )}
                </ClientPaged>
              );
            }}
          </Loaded>
        </Section>
      </div>
    </Page>
  );
}
