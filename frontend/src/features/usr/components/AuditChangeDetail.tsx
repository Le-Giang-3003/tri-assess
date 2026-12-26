import { PanelRightOpen, X } from 'lucide-react';
import { Dialog } from 'radix-ui';

import { NamePlate } from '@/components/common/NamePlate';
import { formatDateTime } from '@/lib/format';
import { cn } from '@/lib/utils';

import { changedFields, fieldLabel, readable, unwrapJson } from '../audit-values';
import { ACTION_LABEL, AUDIT_ENTITY_LABEL } from '../labels';
import type { AuditLogItem } from '../types';

/** Loại đối tượng và id. Id âm là id tạm của EF bị ghi trước khi lưu — không trỏ được tới đâu. */
export function AuditEntity({ item }: { item: AuditLogItem }) {
  const temporary = item.entityId.startsWith('-');
  return (
    <span title={`${item.entityType} #${item.entityId}`}>
      {AUDIT_ENTITY_LABEL[item.entityType] ?? item.entityType}{' '}
      <span className="text-muted-foreground">
        {temporary ? '(chưa có id)' : `#${item.entityId}`}
      </span>
    </span>
  );
}

const isPlainObject = (v: unknown): v is Record<string, unknown> =>
  typeof v === 'object' && v !== null && !Array.isArray(v);

/** Một giá trị: object thành danh sách nhãn – giá trị, mảng object thành từng khối, còn lại là chữ. */
function Value({ value, field }: { value: unknown; field: string }) {
  const v = unwrapJson(value);
  if (isPlainObject(v)) {
    const entries = Object.entries(v).filter(([k, x]) => readable(x, k) !== null);
    if (entries.length === 0) return <span className="text-muted-foreground">(trống)</span>;
    return (
      <dl className="grid grid-cols-[auto_minmax(0,1fr)] gap-x-3 gap-y-1">
        {entries.map(([k, x]) => (
          <div key={k} className="contents">
            <dt className="text-muted-foreground">{fieldLabel(k)}</dt>
            <dd className="min-w-0 break-words">
              <Value value={x} field={k} />
            </dd>
          </div>
        ))}
      </dl>
    );
  }
  if (Array.isArray(v) && v.some(isPlainObject)) {
    return (
      <ol className="space-y-2">
        {(v as unknown[]).map((x, i) => (
          <li key={i} className="border-border rounded-md border p-2">
            <Value value={x} field={field} />
          </li>
        ))}
      </ol>
    );
  }
  const text = readable(v, field);
  return text === null ? (
    <span className="text-muted-foreground">(trống)</span>
  ) : (
    <span className="figures break-words">{text}</span>
  );
}

/**
 * FR-USR-03 · Nút "Chi tiết" của một dòng audit: mở ngăn bên phải với từng trường, giá trị trước và
 * sau. Radix Dialog lo bẫy focus, Esc để đóng và trả focus về nút.
 */
export function AuditChangeDetail({ item }: { item: AuditLogItem }) {
  const fields = changedFields(item);
  if (fields.length === 0) {
    return <span className="text-muted-foreground">Không có trường nào đổi</span>;
  }
  const hasOld = item.oldValues !== null;
  const names = fields.map(fieldLabel).join(', ');

  return (
    <Dialog.Root>
      <span className="flex min-w-0 items-center gap-2">
        <span className="text-muted-foreground min-w-0 truncate" title={names}>
          <span className="figures">{fields.length}</span> trường · {names}
        </span>
        <Dialog.Trigger
          title="Chi tiết"
          className="text-muted-foreground hover:bg-accent hover:text-foreground inline-flex size-7 shrink-0 items-center justify-center rounded-md transition-colors"
        >
          <PanelRightOpen className="size-4" aria-hidden="true" />
          <span className="sr-only">
            Chi tiết — {ACTION_LABEL[item.action] ?? item.action}{' '}
            {AUDIT_ENTITY_LABEL[item.entityType]} #{item.entityId}
          </span>
        </Dialog.Trigger>
      </span>

      <Dialog.Portal>
        <Dialog.Overlay className="bg-foreground/30 data-[state=closed]:animate-out data-[state=closed]:fade-out-0 data-[state=open]:animate-in data-[state=open]:fade-in-0 fixed inset-0 z-40 duration-200" />
        <Dialog.Content
          aria-describedby={undefined}
          className="border-border bg-surface-raised data-[state=closed]:animate-out data-[state=closed]:slide-out-to-right data-[state=open]:animate-in data-[state=open]:slide-in-from-right fixed inset-y-0 right-0 z-50 flex w-[min(36rem,100vw)] flex-col border-l shadow-xl duration-300 ease-[cubic-bezier(0.16,1,0.3,1)] dark:shadow-none"
        >
          <header className="border-border flex items-start justify-between gap-3 border-b px-5 py-4">
            <div className="min-w-0 space-y-1">
              <Dialog.Title className="text-base font-semibold">
                {ACTION_LABEL[item.action] ?? item.action} · <AuditEntity item={item} />
              </Dialog.Title>
              <p className="figures text-muted-foreground text-xs">
                {formatDateTime(item.createdAt)}
              </p>
            </div>
            <Dialog.Close className="border-border hover:bg-accent inline-flex h-8 shrink-0 items-center gap-1.5 rounded-md border px-2.5 text-sm transition-colors">
              <X className="size-4" aria-hidden="true" />
              Đóng
            </Dialog.Close>
          </header>

          <div className="flex-1 space-y-5 overflow-y-auto px-5 py-4">
            <NamePlate person={item.user} meta={item.ipAddress ?? 'không có IP'} />

            <table className="ledger text-[13px]">
              <caption className="sr-only">Các trường thay đổi</caption>
              <thead>
                <tr className="border-border text-muted-foreground border-b text-left text-xs">
                  <th scope="col" className="w-[28%]">
                    Trường
                  </th>
                  {hasOld && <th scope="col">Giá trị trước</th>}
                  <th scope="col">{hasOld ? 'Giá trị sau' : 'Giá trị'}</th>
                </tr>
              </thead>
              <tbody>
                {fields.map((field) => {
                  const before = item.oldValues?.[field];
                  const after = item.newValues?.[field];
                  const changed = hasOld && readable(before, field) !== readable(after, field);
                  return (
                    <tr key={field} className="border-border border-b align-top">
                      <th scope="row" className="text-muted-foreground font-normal" title={field}>
                        {fieldLabel(field)}
                      </th>
                      {hasOld && (
                        <td className={cn(changed && 'text-muted-foreground')}>
                          <Value value={before} field={field} />
                        </td>
                      )}
                      <td className={cn(changed && 'font-medium')}>
                        <Value value={after} field={field} />
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}
