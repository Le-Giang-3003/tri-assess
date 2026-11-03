import { NamePlate } from '@/components/common/NamePlate';
import { Pager } from '@/components/common/Pager';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { formatShortDateTime } from '@/lib/format';

import { type AuditQuery, useAuditChanges, useAuditLogs } from '../api/usr-api';
import { ACTION_LABEL } from '../labels';
import { AuditChangeDetail, AuditEntity } from './AuditChangeDetail';

/**
 * Nhật ký thay đổi — FR-USR-03, mới nhất trước. Dashboard dùng một trang ngắn; SCR-13 truyền
 * `onPage` để phân trang. Giá trị cũ / mới nằm trong ngăn "Chi tiết" của từng dòng.
 */
export function AuditLedger({
  params,
  caption,
  empty,
  onPage,
  hideRoutine = false,
  limit,
}: {
  params: AuditQuery;
  caption: string;
  empty: string;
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
                <AuditEntity item={item} />
              </span>
            </p>
            <NamePlate person={item.user} meta={item.ipAddress ?? 'không có IP'} />
            <div className="text-[13px]">
              <span className="text-muted-foreground block text-xs">Thay đổi</span>
              <AuditChangeDetail item={item} />
            </div>
          </li>
        ))}
      </ol>
      <div className="relative -mx-4 hidden overflow-x-auto px-4 sm:block">
        <table className="ledger min-w-[640px]">
          <caption className="sr-only">{caption}, mới nhất trước</caption>
          <thead>
            <tr className="border-border text-muted-foreground border-b text-left text-xs">
              <th scope="col" className="w-28">
                Thời điểm
              </th>
              <th scope="col" className="w-[26%]">
                Người thực hiện
              </th>
              <th scope="col">Hành động</th>
              <th scope="col">Đối tượng</th>
              <th scope="col" className="w-[32%]">
                Thay đổi
              </th>
            </tr>
          </thead>
          <tbody>
            {!loaded &&
              Array.from({ length: 5 }, (_, i) => (
                <tr key={i} className="border-border border-b">
                  <td colSpan={5}>
                    <span className="bg-muted block h-3 w-full animate-pulse rounded" />
                  </td>
                </tr>
              ))}
            {items?.map((item) => (
              <tr key={item.id} className="border-border border-b align-top">
                <td className="figures whitespace-nowrap">{formatShortDateTime(item.createdAt)}</td>
                <td className="max-w-0">
                  <NamePlate person={item.user} meta={item.ipAddress ?? 'không có IP'} />
                </td>
                <td className="whitespace-nowrap">{ACTION_LABEL[item.action] ?? item.action}</td>
                <td className="figures whitespace-nowrap">
                  <AuditEntity item={item} />
                </td>
                <td className="max-w-0 text-[13px]">
                  <AuditChangeDetail item={item} />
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
