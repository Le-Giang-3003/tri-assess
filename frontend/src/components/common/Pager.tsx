import { ChevronLeft, ChevronRight } from 'lucide-react';
import { useId, useLayoutEffect, useRef } from 'react';

import { Select } from '@/components/common/Field';
import { Button } from '@/components/ui/button';
import { formatCount } from '@/lib/format';
import { PAGE_SIZE_OPTIONS } from '@/lib/pagination';
import type { Pagination } from '@/types/api';

/**
 * Trang trước / sau của danh sách có phân trang (README §1.5), kèm vị trí bằng chữ. Có `onPageSize`
 * thì hiện ô chọn số dòng; chỗ gọi đưa trang về 1 khi số dòng đổi.
 */
export function Pager({
  pagination,
  onPage,
  onPageSize,
  summary = 'range',
}: {
  pagination: Pagination;
  onPage: (page: number) => void;
  onPageSize?: (pageSize: number) => void;
  summary?: 'range' | 'total';
}) {
  const sizeId = useId();
  const navRef = useRef<HTMLElement>(null);
  const { page, pageSize, totalItems, totalPages } = pagination;
  // Khung cuộn được giữ nguyên khi đổi trang nên trình duyệt giữ luôn vị trí cuộn cũ. `pagination` đi
  // cùng dữ liệu đang hiện, nên chỉ về đầu khi trang mới đã tới, không giật lúc còn dòng của trang cũ.
  useLayoutEffect(() => {
    navRef.current?.parentElement
      ?.querySelectorAll(':scope > .record-scroll')
      .forEach((list) => (list.scrollTop = 0));
  }, [page, pageSize]);
  // Danh sách rỗng đã có câu "không có ai khớp bộ lọc"; thêm "0–0 / 0" với hai nút chết chỉ là
  // nhiễu, và ô chọn số dòng không có gì để phân trang.
  if (totalItems === 0) return null;
  const first = (page - 1) * pageSize + 1;
  const last = Math.min(page * pageSize, totalItems);
  return (
    <nav
      ref={navRef}
      aria-label="Phân trang"
      className="flex flex-wrap items-center justify-between gap-3 pt-4 text-sm"
    >
      <div className="flex flex-wrap items-center gap-3">
        <p className="figures text-muted-foreground">
          {summary === 'total'
            ? `Tổng: ${formatCount(totalItems)}`
            : `${formatCount(first)}–${formatCount(last)} / ${formatCount(totalItems)}`}
        </p>
        {onPageSize && (
          <span className="flex items-center gap-2">
            <label htmlFor={sizeId} className="text-muted-foreground">
              Số dòng
            </label>
            <Select
              id={sizeId}
              // w-auto: trình duyệt co ô theo option rộng nhất ("100"), nên không đổi bề ngang khi
              // chọn số khác. pr-8 của Select là để chữ dài không chui xuống mũi tên ở ô rộng hết
              // dòng; ô hai chữ số thì nó thành khoảng trống giữa số và mũi tên.
              className="h-8 w-auto pr-7"
              value={pageSize}
              onChange={(e) => onPageSize(Number(e.target.value))}
            >
              {PAGE_SIZE_OPTIONS.map((n) => (
                <option key={n} value={n}>
                  {n}
                </option>
              ))}
            </Select>
          </span>
        )}
      </div>
      <div className="flex items-center gap-1">
        <Button
          type="button"
          variant="ghost"
          size="icon"
          title="Trang trước"
          aria-label="Trang trước"
          disabled={page <= 1}
          onClick={() => onPage(page - 1)}
        >
          <ChevronLeft aria-hidden="true" />
        </Button>
        <Button
          type="button"
          variant="ghost"
          size="icon"
          title="Trang sau"
          aria-label="Trang sau"
          disabled={page >= totalPages}
          onClick={() => onPage(page + 1)}
        >
          <ChevronRight aria-hidden="true" />
        </Button>
      </div>
    </nav>
  );
}
