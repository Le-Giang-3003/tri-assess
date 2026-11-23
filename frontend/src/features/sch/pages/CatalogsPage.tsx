import { type FormEvent, useState } from 'react';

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
  return (
    <li className="border-border flex flex-wrap items-center justify-between gap-3 border-b py-2.5 text-sm">
      <div className="flex flex-wrap items-center gap-3">
        <span className="figures font-medium">{type.code}</span>
        <span>{type.name}</span>
        <StatusTag tone={type.isActive ? 'neutral' : 'alert'}>
          {type.isActive ? 'Đang dùng' : 'Đã vô hiệu hoá'}
        </StatusTag>
      </div>
      <Button
        type="button"
        variant="outline"
        disabled={update.isPending}
        onClick={() => update.mutate({ isActive: !type.isActive })}
      >
        {type.isActive ? 'Vô hiệu hoá' : 'Bật lại'}
      </Button>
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

  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const form = e.currentTarget;
    const f = new FormData(form);
    void create.mutateAsync({ code: formText(f, 'code'), name: formText(f, 'name') }).then(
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
      <Section
        id="slot-templates"
        title="Khuôn slot trong ngày"
        aside="Tối đa 5 khuôn, không chồng giờ"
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
        aside="Vô hiệu hoá, không xoá — bộ nộp cũ vẫn cần đọc được tag"
      >
        <form onSubmit={submit} className="mb-4 flex flex-wrap items-end gap-3">
          <Field label="Mã tag">{(a) => <Input {...a} name="code" required />}</Field>
          <Field label="Tên hiển thị">{(a) => <Input {...a} name="name" required />}</Field>
          <Button type="submit" disabled={create.isPending}>
            Thêm tag
          </Button>
        </form>
        {create.error && (
          <ProblemNotice error={create.error} messages={EVD_MESSAGES} className="mb-3" />
        )}
        <Loaded query={types} rows={3}>
          {(list) => (
            <ul>
              {list.map((t) => (
                <ArtifactTypeRow key={t.code} type={t} />
              ))}
            </ul>
          )}
        </Loaded>
      </Section>
    </Page>
  );
}
