import { type ReactNode, useState } from 'react';

import { Pager } from '@/components/common/Pager';
import { DEFAULT_PAGE_SIZE, PAGE_SIZE_OPTIONS } from '@/lib/pagination';

/**
 * Phân trang phía client cho danh sách BE trả nguyên mảng (`meta.pagination = null`), dùng chung
 * `Pager` với danh sách phân trang ở server. Danh sách ngắn hơn lựa chọn nhỏ nhất thì không vẽ Pager.
 */
export function ClientPaged<T>({
  items,
  initialPageSize = DEFAULT_PAGE_SIZE,
  summary = 'range',
  children,
}: {
  items: readonly T[];
  initialPageSize?: number;
  summary?: 'range' | 'total';
  children: (pageItems: T[]) => ReactNode;
}) {
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(initialPageSize);
  const totalItems = items.length;
  const totalPages = Math.max(1, Math.ceil(totalItems / pageSize));
  // Danh sách vừa ngắn đi (xoá, lọc) thì về trang cuối còn lại thay vì hiện trang rỗng.
  const current = Math.min(page, totalPages);
  return (
    <>
      {children(items.slice((current - 1) * pageSize, current * pageSize))}
      {totalItems > PAGE_SIZE_OPTIONS[0] && (
        <Pager
          pagination={{ page: current, pageSize, totalItems, totalPages }}
          summary={summary}
          onPage={setPage}
          onPageSize={(size) => {
            setPageSize(size);
            setPage(1);
          }}
        />
      )}
    </>
  );
}
