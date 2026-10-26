import { ArrowUpRight } from 'lucide-react';
import { Link } from 'react-router';

import { ADMIN_SHEETS, SHEET_STATUS_LABEL } from '@/constants/admin-sheets';
import { cn } from '@/lib/utils';

/**
 * Chỉ mục các tờ của khu Admin — như sơ đồ phân mảnh ở lề tờ bản đồ: các ô liền nhau,
 * ô chưa "khảo sát" (chưa có màn / chưa có API) gạch chéo, không bấm được.
 */
export function AdminIndex() {
  return (
    <ul className="border-rule grid border-t border-l sm:grid-cols-2 xl:grid-cols-3">
      {ADMIN_SHEETS.map((sheet) => {
        const ready = sheet.status === 'ready';
        const body = (
          <>
            <span className="flex items-start justify-between gap-3">
              <span className="font-semibold">{sheet.title}</span>
              {ready && <ArrowUpRight className="size-4 shrink-0" aria-hidden="true" />}
            </span>
            <span className="text-muted-foreground mt-1 block text-sm">{sheet.description}</span>
            {!ready && (
              <span className="text-muted-foreground mt-3 flex items-center gap-2 text-xs">
                <span
                  aria-hidden="true"
                  className={cn(
                    'border-rule text-subtle h-2.5 w-4 border',
                    sheet.status === 'planned' ? 'hatch-dense' : 'hatch',
                  )}
                />
                {SHEET_STATUS_LABEL[sheet.status]}
              </span>
            )}
          </>
        );
        return (
          <li key={sheet.screen} className="border-rule border-r border-b">
            {ready ? (
              <Link to={sheet.path} className="hover:bg-accent block h-full p-4">
                {body}
              </Link>
            ) : (
              <div aria-disabled="true" className="h-full p-4">
                {body}
              </div>
            )}
          </li>
        );
      })}
    </ul>
  );
}
