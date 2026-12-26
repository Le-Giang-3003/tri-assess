import { Plus, Trash2 } from 'lucide-react';

import { Select } from '@/components/common/Field';
import { FileField } from '@/components/common/FileField';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { MAX_UPLOAD_MB } from '@/constants/limits';
import { cn } from '@/lib/utils';

import type { FeatureInput } from '../api/reg-api';
import { CHANGE_TYPE_LABEL, PRIORITY_LABEL } from '../labels';
import type { FeaturePriority, RegistrationChangeType } from '../types';
import { changeMissingReason, type ChangeRow, emptyChange, emptyFeature } from '../version-rows';

function RemoveButton({ label, onClick }: { label: string; onClick: () => void }) {
  return (
    <Button
      type="button"
      variant="ghost"
      size="icon"
      title={label}
      onClick={onClick}
      className="text-destructive hover:text-destructive/80 hover:bg-transparent dark:hover:bg-transparent"
    >
      <Trash2 aria-hidden="true" />
      <span className="sr-only">{label}</span>
    </Button>
  );
}

function AddButton({ label, onClick }: { label: string; onClick: () => void }) {
  return (
    <Button type="button" variant="create" size="icon" title={label} onClick={onClick}>
      <Plus aria-hidden="true" />
      <span className="sr-only">{label}</span>
    </Button>
  );
}

/** Tính năng của phiếu — gộp theo `code`: đổi mã là bỏ tính năng cũ, use case đang gắn sẽ mất liên kết. */
export function FeatureEditor({
  rows,
  onChange,
}: {
  rows: FeatureInput[];
  onChange: (rows: FeatureInput[]) => void;
}) {
  const set = (i: number, patch: Partial<FeatureInput>) =>
    onChange(rows.map((r, j) => (j === i ? { ...r, ...patch } : r)));
  return (
    <div className="space-y-2">
      <div className="flex justify-end">
        <AddButton label="Thêm tính năng" onClick={() => onChange([...rows, emptyFeature()])} />
      </div>
      <div
        className="usr-table-scroll record-scroll"
        role="region"
        aria-label="Bảng tính năng, cuộn ngang để xem đầy đủ"
        tabIndex={0}
      >
        <table className="ledger min-w-[45rem]">
          <caption className="sr-only">Tính năng của phiếu đăng ký</caption>
          <thead>
            <tr className="border-border text-muted-foreground border-b text-left text-xs">
              <th scope="col" className="w-24">
                Mã
              </th>
              <th scope="col" className="min-w-52">
                Tính năng (theo hành vi của actor)
              </th>
              <th scope="col" className="w-28">
                Actor
              </th>
              <th scope="col" className="w-32">
                Ưu tiên
              </th>
              <th scope="col" className="w-24">
                Ngoài phạm vi
              </th>
              <th scope="col" className="w-10">
                <span className="sr-only">Bỏ</span>
              </th>
            </tr>
          </thead>
          <tbody>
            {rows.map((r, i) => (
              <tr key={i} className="border-border border-b">
                <td>
                  <Input
                    aria-label={`Mã tính năng dòng ${i + 1}`}
                    value={r.code}
                    maxLength={20}
                    required
                    onChange={(e) => set(i, { code: e.target.value })}
                    className="figures h-8 uppercase"
                  />
                </td>
                <td>
                  <Input
                    aria-label={`Tính năng dòng ${i + 1}`}
                    value={r.title}
                    maxLength={300}
                    required
                    onChange={(e) => set(i, { title: e.target.value })}
                    className="h-8"
                  />
                </td>
                <td>
                  <Input
                    aria-label={`Actor dòng ${i + 1}`}
                    value={r.actorName}
                    maxLength={100}
                    required
                    onChange={(e) => set(i, { actorName: e.target.value })}
                    className="h-8"
                  />
                </td>
                <td>
                  <Select
                    aria-label={`Ưu tiên dòng ${i + 1}`}
                    value={r.priority}
                    onChange={(e) => set(i, { priority: e.target.value as FeaturePriority })}
                    className="h-8"
                  >
                    {(Object.keys(PRIORITY_LABEL) as FeaturePriority[]).map((p) => (
                      <option key={p} value={p}>
                        {PRIORITY_LABEL[p]}
                      </option>
                    ))}
                  </Select>
                </td>
                <td className="text-center">
                  <input
                    type="checkbox"
                    aria-label={`Dòng ${i + 1} ngoài phạm vi`}
                    checked={r.isOutOfScope}
                    onChange={(e) => set(i, { isOutOfScope: e.target.checked })}
                    className="accent-foreground size-4"
                  />
                </td>
                <td>
                  <RemoveButton
                    label={`Bỏ tính năng dòng ${i + 1}`}
                    onClick={() => onChange(rows.filter((_, j) => j !== i))}
                  />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

/** Record of Changes — mỗi dòng một thay đổi phạm vi có căn cứ. `badRow` = dòng server báo lỗi. */
export function ChangeEditor({
  rows,
  onChange,
  badRow,
}: {
  rows: ChangeRow[];
  onChange: (rows: ChangeRow[]) => void;
  badRow?: number;
}) {
  const set = (i: number, patch: Partial<ChangeRow>) =>
    onChange(rows.map((r, j) => (j === i ? { ...r, ...patch } : r)));
  return (
    <div className="space-y-2">
      <div className="flex items-center justify-end gap-2">
        {rows.length === 0 && (
          <p className="text-muted-foreground mr-auto text-sm">Chưa có dòng nào.</p>
        )}
        <AddButton label="Thêm dòng" onClick={() => onChange([...rows, emptyChange()])} />
      </div>
      <ol className="record-scroll space-y-3" aria-label="Các dòng thay đổi" tabIndex={0}>
        {rows.map((r, i) => {
          const missing = changeMissingReason(r) || badRow === i + 1;
          return (
            <li
              key={i}
              className={cn(
                'border-border grid gap-2 rounded-md border p-3 sm:grid-cols-[7rem_minmax(0,1fr)_auto]',
                missing && 'border-destructive/60',
              )}
            >
              <Select
                aria-label={`Loại thay đổi dòng ${i + 1}`}
                value={r.changeType}
                onChange={(e) => set(i, { changeType: e.target.value as RegistrationChangeType })}
                className="h-8"
              >
                {(Object.keys(CHANGE_TYPE_LABEL) as RegistrationChangeType[]).map((t) => (
                  <option key={t} value={t}>
                    {CHANGE_TYPE_LABEL[t]}
                  </option>
                ))}
              </Select>
              <Input
                aria-label={`Mô tả thay đổi dòng ${i + 1}`}
                placeholder="Thay đổi phạm vi, ví dụ: thu hẹp FR-01 chỉ còn nộp theo tag bắt buộc"
                value={r.description}
                maxLength={1000}
                required
                onChange={(e) => set(i, { description: e.target.value })}
                className="h-8"
              />
              <RemoveButton
                label={`Bỏ dòng ${i + 1}`}
                onClick={() => onChange(rows.filter((_, j) => j !== i))}
              />
              <div className="grid gap-2 sm:col-span-3 sm:grid-cols-[10rem_minmax(0,1fr)]">
                <Input
                  aria-label={`Mã mục cần xử lý dòng ${i + 1}`}
                  type="number"
                  min={1}
                  placeholder="Mã mục cần xử lý"
                  value={r.reasonActionItemId}
                  onChange={(e) => set(i, { reasonActionItemId: e.target.value })}
                  className="figures h-8"
                />
                <Input
                  aria-label={`Căn cứ dòng ${i + 1}`}
                  placeholder="hoặc căn cứ, ví dụ: Biên bản Review 1, mục 3"
                  value={r.reference}
                  maxLength={200}
                  onChange={(e) => set(i, { reference: e.target.value })}
                  className="h-8"
                />
              </div>
              {missing && (
                <p className="text-destructive text-xs sm:col-span-3">
                  Cần mã mục cần xử lý của Review 1, hoặc một căn cứ dạng chữ.
                </p>
              )}
            </li>
          );
        })}
      </ol>
    </div>
  );
}

/** File phiếu: .docx hoặc .pdf, ≤ MAX_UPLOAD_MB. */
export function RegistrationFileInput({
  id,
  onChange,
}: {
  id: string;
  onChange: (file: File | null) => void;
}) {
  return (
    <FileField
      id={id}
      hint={`.docx hoặc .pdf, tối đa ${MAX_UPLOAD_MB} MB`}
      accept=".docx,.pdf,application/pdf,application/vnd.openxmlformats-officedocument.wordprocessingml.document"
      onChange={(e) => onChange(e.target.files?.[0] ?? null)}
      className="max-w-md"
    />
  );
}
