import { NamePlate } from '@/components/common/NamePlate';
import { Pager } from '@/components/common/Pager';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { formatDateTime, formatShortDateTime } from '@/lib/format';

import { type AuditQuery, useAuditChanges, useAuditLogs } from '../api/usr-api';
import { ACTION_LABEL, AUDIT_ENTITY_LABEL, AUDIT_FIELD_LABEL } from '../labels';
import type { AuditLogItem } from '../types';

// Chỉ cần nhận ra chuỗi bắt đầu bằng ngày-giờ ISO; `Date.parse` lo phần còn lại.
const ISO_DATE_TIME = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}/;

/** Giá trị bất kỳ thành chuỗi nguyên gốc; trống là `null`. */
function asText(value: unknown): string | null {
  if (value === null || value === undefined) return null;
  return typeof value === 'string' ? value : JSON.stringify(value);
}

/** Giá trị cũ / mới thành chữ đọc được: thời điểm theo giờ Việt Nam, còn lại cắt ở `max` ký tự. */
function short(value: unknown, max: number, field = ''): string {
  if (typeof value === 'string' && ISO_DATE_TIME.test(value) && !Number.isNaN(Date.parse(value))) {
    return formatDateTime(value);
  }
  // Khoá ngoại âm là id tạm của EF bị ghi trước khi lưu (lỗi phía backend) — không trỏ tới đâu.
  if (field.endsWith('Id') && typeof value === 'number' && value < 0) return '(chưa có id)';
  const text = asText(value) ?? '(trống)';
  return text.length > max ? `${text.slice(0, max - 1)}…` : text;
}

/** Giá trị nguyên gốc cho tooltip — audit là bằng chứng, bản đã định dạng không thay được nó. */
const raw = (value: unknown) => asText(value) ?? '';

/** Loại đối tượng và id. Id âm là id tạm của EF bị ghi trước khi lưu — không trỏ được tới đâu. */
function Entity({ item }: { item: AuditLogItem }) {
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

/** Tóm tắt thay đổi: tối đa `limit` trường "Tên: cũ → mới", phần còn lại đếm. */
function ChangeSummary({ item, limit }: { item: AuditLogItem; limit: number }) {
  const max = limit > 2 ? 80 : 28;
  // `Id` đã ở cột Đối tượng; nhắc lại trong cột thay đổi chỉ chiếm chỗ của field có nghĩa.
  const fields = Object.keys({ ...item.oldValues, ...item.newValues }).filter((f) => f !== 'Id');
  if (fields.length === 0) {
    return <span className="text-muted-foreground">Không có trường nào đổi</span>;
  }
  return (
    <span className="block space-y-0.5">
      {fields.slice(0, limit).map((field) => (
        <span key={field} className={limit > 2 ? 'block break-words' : 'block truncate'}>
          <span className="text-muted-foreground" title={field}>
            {AUDIT_FIELD_LABEL[field] ?? field}:
          </span>{' '}
          {item.oldValues && (
            <span className="figures" title={raw(item.oldValues[field])}>
              {short(item.oldValues[field], max, field)} →{' '}
            </span>
          )}
          <span className="figures" title={raw(item.newValues?.[field])}>
            {short(item.newValues?.[field], max, field)}
          </span>
        </span>
      ))}
      {fields.length > limit && (
        <span className="text-muted-foreground block text-xs">
          +{fields.length - limit} trường khác
        </span>
      )}
    </span>
  );
}

/**
 * Nhật ký thay đổi — FR-USR-03, mới nhất trước. Dashboard dùng một trang ngắn; SCR-13 truyền
 * `onPage` để phân trang và `fieldLimit` lớn để thấy đủ giá trị cũ / mới.
 */
export function AuditLedger({
  params,
  caption,
  empty,
  fieldLimit = 2,
  onPage,
  hideRoutine = false,
  limit,
}: {
  params: AuditQuery;
  caption: string;
  empty: string;
  fieldLimit?: number;
  onPage?: (page: number) => void;
  /** Ẩn đăng nhập và cập nhật tự động đi kèm — cho dashboard; SCR-13 luôn thấy đủ. */
  hideRoutine?: boolean;
  /** Số dòng tối đa sau khi lọc. */
  limit?: number;
}) {
  // Hai nguồn, bật đúng một: nhật ký nguyên trang (SCR-13), hoặc thay đổi đã bỏ dòng thường lệ —
  // lọc phải quét thêm trang tới khi đủ dòng, nếu không một tuần đông người đăng nhập sẽ "không có gì".
  const audit = useAuditLogs(params, !hideRoutine);
  const changes = useAuditChanges(params, limit ?? 6, hideRoutine);
  const source = hideRoutine ? changes : audit;
  const loaded = hideRoutine ? !!changes.data : !!audit.data;
  const items = hideRoutine ? changes.data?.items : audit.data?.items;
  const scan = changes.data;

  if (source.error) {
    return (
      <ProblemNotice
        error={source.error}
        action={<RetryButton what="nhật ký thay đổi" onRetry={() => void source.refetch()} />}
      />
    );
  }

  return (
    <>
      {/* Dưới sm: mỗi thay đổi một dòng sổ hai tầng — bảng năm cột không vừa 360px (NFR-16). */}
      <ol aria-label={caption} className="divide-border border-border divide-y border-t sm:hidden">
        {!loaded &&
          Array.from({ length: 4 }, (_, i) => (
            <li key={i} className="py-3">
              <span className="bg-muted block h-3 w-full animate-pulse rounded" />
            </li>
          ))}
        {items?.map((item) => (
          <li key={item.id} className="space-y-1 py-2.5 text-sm">
            <p className="flex flex-wrap gap-x-2">
              <span className="figures text-muted-foreground">
                {formatShortDateTime(item.createdAt)}
              </span>
              <span className="font-medium">{ACTION_LABEL[item.action] ?? item.action}</span>
              <span className="figures">
                <Entity item={item} />
              </span>
            </p>
            <NamePlate person={item.user} meta={item.ipAddress ?? 'không có IP'} />
            <div className="text-[13px]">
              <span className="text-muted-foreground block text-xs">Thay đổi</span>
              <ChangeSummary item={item} limit={fieldLimit} />
            </div>
          </li>
        ))}
      </ol>
      <div className="-mx-4 hidden overflow-x-auto px-4 sm:block">
        <table className="w-full min-w-[640px] text-sm">
          <caption className="sr-only">{caption}, mới nhất trước</caption>
          <thead>
            <tr className="border-border text-muted-foreground border-b text-left text-xs">
              <th scope="col" className="w-28 py-2 pr-3 font-medium">
                Thời điểm
              </th>
              <th scope="col" className="w-[26%] px-3 py-2 font-medium">
                Người thực hiện
              </th>
              <th scope="col" className="px-3 py-2 font-medium">
                Hành động
              </th>
              <th scope="col" className="px-3 py-2 font-medium">
                Đối tượng
              </th>
              <th scope="col" className="w-[32%] py-2 pl-3 font-medium">
                Thay đổi
              </th>
            </tr>
          </thead>
          <tbody>
            {!loaded &&
              Array.from({ length: 5 }, (_, i) => (
                <tr key={i} className="border-border border-b">
                  <td colSpan={5} className="py-3">
                    <span className="bg-muted block h-3 w-full animate-pulse rounded" />
                  </td>
                </tr>
              ))}
            {items?.map((item) => (
              <tr key={item.id} className="border-border border-b align-top">
                <td className="figures py-2.5 pr-3 whitespace-nowrap">
                  {formatShortDateTime(item.createdAt)}
                </td>
                <td className="max-w-0 px-3 py-2.5">
                  <NamePlate person={item.user} meta={item.ipAddress ?? 'không có IP'} />
                </td>
                <td className="px-3 py-2.5 whitespace-nowrap">
                  {ACTION_LABEL[item.action] ?? item.action}
                </td>
                <td className="figures px-3 py-2.5 whitespace-nowrap">
                  <Entity item={item} />
                </td>
                <td className="max-w-0 py-2.5 pl-3 text-[13px]">
                  <ChangeSummary item={item} limit={fieldLimit} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {items?.length === 0 && (
        <p className="text-muted-foreground py-6 text-sm">
          {scan && !scan.complete
            ? `Trong ${scan.scanned} bản ghi gần nhất chỉ có đăng nhập và cập nhật tự động đi kèm. Mở Audit log để xem xa hơn.`
            : empty}
        </p>
      )}
      {scan && scan.hidden > 0 && (
        <p className="text-muted-foreground pt-2 text-xs">
          Đã bỏ qua <span className="figures">{scan.hidden}</span> lần đăng nhập và cập nhật tự động
          đi kèm trong <span className="figures">{scan.scanned}</span> bản ghi gần nhất.
        </p>
      )}
      {onPage && audit.data && audit.data.pagination.totalItems > 0 && (
        <Pager pagination={audit.data.pagination} onPage={onPage} />
      )}
    </>
  );
}
