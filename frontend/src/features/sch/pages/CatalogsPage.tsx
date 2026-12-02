import { Search } from 'lucide-react';
import { type FormEvent, useState } from 'react';

import { ClientPaged } from '@/components/common/ClientPaged';
import { Note, StatusTag } from '@/components/common/DataList';
import { Checkbox, Field } from '@/components/common/Field';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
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
function SlotTemplates({ templates }: { templates: SlotTemplate[] }) {
  const replace = useReplaceSlotTemplates();
  const [draft, setDraft] = useState<SlotTemplate[] | null>(null);
  const rows = draft ?? templates;
  const set = (i: number, patch: Partial<SlotTemplate>) =>
    setDraft(rows.map((r, j) => (j === i ? { ...r, ...patch } : r)));
  return (
    <>
      <div className="space-y-2">
        {rows.map((t, i) => (
          <div key={t.slotNumber} className="flex flex-wrap items-end gap-3">
            <span className="figures w-16 pb-2 text-sm font-medium">Slot {t.slotNumber}</span>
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
            <Checkbox
              label="Đang dùng"
              checked={t.isActive}
              onChange={(e) => set(i, { isActive: e.target.checked })}
              className="pb-2"
            />
          </div>
        ))}
      </div>
      <p className="text-muted-foreground mt-3 text-xs">
        Sửa khuôn không đổi slot đã sinh cho các mốc.
      </p>
      <Button
        type="button"
        disabled={!draft || replace.isPending}
        className="mt-3 h-9 px-3"
        onClick={() => replace.mutate({ slots: rows }, { onSuccess: () => setDraft(null) })}
      >
        Lưu khuôn slot
      </Button>
      {replace.error && (
        <ProblemNotice error={replace.error} messages={SCH_MESSAGES} className="mt-3" />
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
    <li className="border-border space-y-3 border-b py-2.5 text-sm">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex min-w-0 flex-wrap items-center gap-3">
          <span className="figures text-muted-foreground text-xs">#{type.sortOrder}</span>
          <span className="figures font-medium">{type.code}</span>
          <span className="min-w-0 break-words">{type.name}</span>
          <StatusTag tone={type.isActive ? 'neutral' : 'alert'}>
            {type.isActive ? 'Đang dùng' : 'Đã vô hiệu hoá'}
          </StatusTag>
        </div>
        <div className="flex flex-wrap items-center gap-2">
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
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={update.isPending}
            onClick={() => update.mutate({ isActive: !type.isActive })}
          >
            {type.isActive ? 'Vô hiệu hoá' : 'Bật lại'}
          </Button>
        </div>
      </div>

      {editing && (
        <form onSubmit={saveEdit} className="flex flex-wrap items-end gap-3 pt-1">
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
        <ProblemNotice error={update.error} messages={EVD_MESSAGES} className="w-full" />
      )}
    </li>
  );
}

/** SCR-16 — FR-SCH-01 (khuôn slot) và FR-EVD-06 (tag tài liệu), cả hai là việc của Admin. */
export default function CatalogsPage() {
  const templates = useSlotTemplates();
  const types = useArtifactTypes(true);
  const create = useCreateArtifactType();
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
      {/* Khuôn slot tối đa 5 dòng hai ô giờ — hẹp vĩnh viễn, nên đứng cạnh tag chứ không chiếm cả dòng. */}
      <div className="grid grid-cols-1 items-stretch gap-6 xl:grid-cols-12">
        <Section
          id="slot-templates"
          title="Khuôn slot trong ngày"
          hint="Tối đa 5 khuôn, không chồng giờ"
          className="xl:col-span-5"
        >
          <Loaded query={templates} rows={3}>
            {(list) =>
              list.length === 0 ? (
                <Note>Chưa có khuôn slot nào.</Note>
              ) : (
                <SlotTemplates key={JSON.stringify(list)} templates={list} />
              )
            }
          </Loaded>
        </Section>

        <Section
          id="artifact-types"
          title="Tag tài liệu"
          hint="Vô hiệu hoá, không xoá — bộ nộp cũ vẫn cần đọc được tag"
          className="xl:col-span-7"
        >
          <div className="mb-4 flex flex-wrap items-end justify-between gap-3">
            <form onSubmit={submit} className="flex flex-wrap items-end gap-3">
              <Field label="Mã tag" className="w-36">
                {(a) => <Input {...a} name="code" maxLength={20} required />}
              </Field>
              <Field label="Tên hiển thị" className="w-56">
                {(a) => <Input {...a} name="name" maxLength={100} required />}
              </Field>
              <Field label="Thứ tự" className="w-24">
                {(a) => (
                  <Input {...a} name="sortOrder" type="number" min={0} placeholder="Tự động" />
                )}
              </Field>
              <Button type="submit" disabled={create.isPending}>
                Thêm tag
              </Button>
            </form>

            <Field label="Tìm tag" className="w-56">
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
          {create.error && (
            <ProblemNotice error={create.error} messages={EVD_MESSAGES} className="mb-3" />
          )}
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
                    <ul>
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
