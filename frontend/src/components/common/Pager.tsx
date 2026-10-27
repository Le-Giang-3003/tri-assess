import { ChevronLeft, ChevronRight } from 'lucide-react';

import { Button } from '@/components/ui/button';
import { formatCount } from '@/lib/format';
import type { Pagination } from '@/types/api';

/** Trang trước / sau của danh sách có phân trang (README §1.5), kèm vị trí bằng chữ. */
export function Pager({
  pagination,
  onPage,
}: {
  pagination: Pagination;
  onPage: (page: number) => void;
}) {
  const { page, pageSize, totalItems, totalPages } = pagination;
  const first = totalItems === 0 ? 0 : (page - 1) * pageSize + 1;
  const last = Math.min(page * pageSize, totalItems);
  return (
    <nav
      aria-label="Phân trang"
      className="flex flex-wrap items-center justify-between gap-3 pt-4 text-sm"
    >
      <p className="figures text-muted-foreground">
        {formatCount(first)}–{formatCount(last)} / {formatCount(totalItems)}
      </p>
      <div className="flex gap-2">
        <Button
          type="button"
          variant="outline"
          disabled={page <= 1}
          onClick={() => onPage(page - 1)}
          className="h-9 px-3"
        >
          <ChevronLeft aria-hidden="true" />
          Trang trước
        </Button>
        <Button
          type="button"
          variant="outline"
          disabled={page >= totalPages}
          onClick={() => onPage(page + 1)}
          className="h-9 px-3"
        >
          Trang sau
          <ChevronRight aria-hidden="true" />
        </Button>
      </div>
    </nav>
  );
}
