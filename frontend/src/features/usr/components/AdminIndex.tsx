import { ArrowRight } from 'lucide-react';
import { Link } from 'react-router';

import { StatusBadge } from '@/components/common/StatusBadge';
import { ADMIN_SHEETS, SHEET_STATUS_LABEL } from '@/constants/admin-sheets';

/**
 * Lối vào các màn của khu Admin — mỗi mục mở bằng vạch mảnh như một dòng trên biển chỉ dẫn.
 * Màn chưa dựng không bấm được và ghi rõ vì sao bằng nhãn chữ.
 */
export function AdminIndex() {
  return (
    <ul className="grid gap-x-10 sm:grid-cols-2 xl:grid-cols-3">
      {ADMIN_SHEETS.map(({ screen, title, description, path, status, icon: Icon }) => {
        const ready = status === 'ready';
        const body = (
          <>
            <span className="flex items-center gap-2.5">
              <Icon className="size-4 shrink-0" aria-hidden="true" />
              <span className="font-semibold">{title}</span>
              {ready && <ArrowRight className="ml-auto size-4 shrink-0" aria-hidden="true" />}
            </span>
            <span className="text-muted-foreground mt-1.5 block text-sm leading-relaxed">
              {description}
            </span>
            {!ready && <StatusBadge className="mt-3">{SHEET_STATUS_LABEL[status]}</StatusBadge>}
          </>
        );
        return (
          <li key={screen} className="border-border border-t">
            {ready ? (
              <Link to={path} className="hover:bg-accent -mx-2 block rounded-md px-2 py-4">
                {body}
              </Link>
            ) : (
              <div aria-disabled="true" className="py-4">
                {body}
              </div>
            )}
          </li>
        );
      })}
    </ul>
  );
}
