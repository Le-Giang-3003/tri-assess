import type { ReactNode } from 'react';

import { NamePlate } from '@/components/common/NamePlate';
import { Pager } from '@/components/common/Pager';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { formatShortDateTime } from '@/lib/format';

import { type AuditQuery, useAuditChanges, useAuditLogs } from '../api/usr-api';
import { ACTION_LABEL } from '../labels';
import type { AuditLogItem, UserReference } from '../types';
import { AuditChangeDetail, AuditEntity } from './AuditChangeDetail';

const pickable =
  'hover:text-primary cursor-pointer text-left underline-offset-2 hover:underline focus-visible:underline';

/** Ô bấm được để lọc theo chính giá trị đó; không có `onPick` thì chỉ là chữ. */
function Pick({
  label,
  onPick,
  children,
}: {
  label: string;
  onPick?: () => void;
  children: ReactNode;
}) {
  if (!onPick) return <>{children}</>;
  return (
    <button type="button" onClick={onPick} title={label} aria-label={label} className={pickable}>
      {children}
    </button>
  );
}

/**
 * Nhật ký thay đổi — FR-USR-03, mới nhất trước. Dashboard dùng một trang ngắn; SCR-13 truyền
 * `onPage` để phân trang. Giá trị cũ / mới nằm trong ngăn "Chi tiết" của từng dòng.
 */
export function AuditLedger({
  params,
  caption,
  empty,
  onPage,
  onPageSize,
  hideRoutine = false,
  limit,
  onPickEntity,
  onPickUser,
}: {
  params: AuditQuery;
  caption: string;
  empty: string;
  onPage?: (page: number) => void;
  onPageSize?: (pageSize: number) => void;
  /** Ẩn đăng nhập và cập nhật tự động đi kèm — cho dashboard; SCR-13 luôn thấy đủ. */
  hideRoutine?: boolean;
  /** Số dòng tối đa sau khi lọc. */
  limit?: number;
  /** Có thì bấm vào đối tượng / người thực hiện để lọc theo nó (SCR-13). */
  onPickEntity?: (item: AuditLogItem) => void;
  onPickUser?: (user: UserReference) => void;
}) {
  const entityOf = (item: AuditLogItem) => (
    <Pick
      label="Chỉ xem lịch sử của đối tượng này"
      onPick={onPickEntity && !item.entityId.startsWith('-') ? () => onPickEntity(item) : undefined}
    >
      <AuditEntity item={item} />
    </Pick>
  );
  const personOf = ({ user, ipAddress }: AuditLogItem) => (
    <Pick
      label="Chỉ xem việc người này đã làm"
      onPick={onPickUser && user ? () => onPickUser(user) : undefined}
    >
      <NamePlate person={user} meta={ipAddress ?? 'không có IP'} />
    </Pick>
  );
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
      <ol
        aria-label={caption}
        tabIndex={0}
        className="record-scroll divide-border border-border divide-y border-t sm:hidden"
      >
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
              <span className="figures">{entityOf(item)}</span>
            </p>
            {personOf(item)}
            <div className="text-[13px]">
              <span className="text-muted-foreground block text-xs">Thay đổi</span>
              <AuditChangeDetail item={item} />
            </div>
          </li>
        ))}
      </ol>
      <div
        className="record-scroll relative -mx-4 hidden px-4 sm:block"
        role="region"
        aria-label={`${caption}, cuộn để xem đầy đủ`}
        tabIndex={0}
      >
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
                <td className="max-w-0">{personOf(item)}</td>
                <td className="whitespace-nowrap">{ACTION_LABEL[item.action] ?? item.action}</td>
                <td className="figures whitespace-nowrap">{entityOf(item)}</td>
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
        <Pager pagination={audit.data.pagination} onPage={onPage} onPageSize={onPageSize} />
      )}
    </>
  );
}
