import { UserRoundX } from 'lucide-react';

import { ProblemNotice } from '@/components/common/ProblemNotice';
import { ROLE_LABEL } from '@/constants/roles';
import { formatCount } from '@/lib/format';

import { ACCOUNT_ROLES, useAccountCounts } from '../api/usr-api';

function Bar({ active, inactive, max }: { active: number; inactive: number; max: number }) {
  const total = active + inactive;
  const width = max > 0 ? (total / max) * 100 : 0;
  return (
    <div className="h-2 w-full" aria-hidden="true">
      <div className="flex h-full" style={{ width: `${width}%` }}>
        <div className="bg-foreground/75 h-full" style={{ flexGrow: active }} />
        <div
          className="hatch border-rule text-foreground h-full border-y border-r"
          style={{ flexGrow: inactive }}
        />
      </div>
    </div>
  );
}

/** Sổ tài khoản theo role — FR-USR-01. Đọc `totalItems` của `GET /users` theo từng bộ lọc. */
export function AccountLedger() {
  const counts = useAccountCounts();

  if (counts.error) {
    return (
      <ProblemNotice
        error={counts.error}
        action={<RetryButton onRetry={() => void counts.refetch()} />}
      />
    );
  }

  const data = counts.data;
  const max = data ? Math.max(...ACCOUNT_ROLES.map((r) => data.byRole[r].total), 1) : 1;

  return (
    <div className="space-y-4">
      <table className="figures w-full text-sm">
        <caption className="sr-only">Số tài khoản theo role và trạng thái</caption>
        <thead>
          <tr className="border-foreground/70 text-muted-foreground border-b text-left text-xs">
            <th scope="col" className="py-2 pr-3 font-medium">
              Role
            </th>
            <th scope="col" className="px-3 py-2 text-right font-medium">
              Tài khoản
            </th>
            <th scope="col" className="px-3 py-2 text-right font-medium">
              Hoạt động
            </th>
            <th scope="col" className="px-3 py-2 text-right font-medium">
              Vô hiệu hoá
            </th>
            <th scope="col" className="hidden w-[34%] py-2 pl-3 sm:table-cell">
              <span className="sr-only">Tỉ lệ</span>
            </th>
          </tr>
        </thead>
        <tbody>
          {ACCOUNT_ROLES.map((role) => {
            const row = data?.byRole[role];
            return (
              <tr key={role} className="border-rule border-b">
                <th scope="row" className="py-2.5 pr-3 text-left font-medium">
                  {ROLE_LABEL[role]}
                </th>
                {row ? (
                  <>
                    <td className="px-3 py-2.5 text-right">{formatCount(row.total)}</td>
                    <td className="px-3 py-2.5 text-right">
                      {formatCount(row.total - row.inactive)}
                    </td>
                    <td className="text-muted-foreground px-3 py-2.5 text-right">
                      {formatCount(row.inactive)}
                    </td>
                    <td className="hidden py-2.5 pl-3 sm:table-cell">
                      <Bar active={row.total - row.inactive} inactive={row.inactive} max={max} />
                    </td>
                  </>
                ) : (
                  <td colSpan={4} className="py-2.5 pl-3">
                    <span className="bg-muted block h-3 w-full animate-pulse" />
                  </td>
                )}
              </tr>
            );
          })}
        </tbody>
        <tfoot>
          <tr className="font-semibold">
            <th scope="row" className="py-2.5 pr-3 text-left">
              Tổng tài khoản
            </th>
            <td className="px-3 py-2.5 text-right">{data ? formatCount(data.total) : '—'}</td>
            <td className="px-3 py-2.5 text-right">
              {data ? formatCount(data.total - data.inactive) : '—'}
            </td>
            <td className="text-muted-foreground px-3 py-2.5 text-right">
              {data ? formatCount(data.inactive) : '—'}
            </td>
            <td className="hidden sm:table-cell" />
          </tr>
        </tfoot>
      </table>

      <div className="border-rule text-muted-foreground flex flex-col gap-3 border-t pt-3 text-xs sm:flex-row sm:items-start sm:justify-between">
        <p className="max-w-[52ch]">
          Một người giữ được nhiều role, nên cộng các dòng sẽ lớn hơn tổng tài khoản. Role Giảng
          viên và Sinh viên chỉ đến từ import.
        </p>
        <p className="flex shrink-0 items-center gap-2">
          <span
            aria-hidden="true"
            className="hatch border-rule text-foreground inline-block h-2.5 w-4 border"
          />
          Vô hiệu hoá
        </p>
      </div>

      {data && data.neverSignedIn.count > 0 && (
        <p className="flex gap-2 text-sm">
          <UserRoundX className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
          <span>
            <span className="figures font-semibold">
              {data.neverSignedIn.capped ? '≥ ' : ''}
              {formatCount(data.neverSignedIn.count)}
            </span>{' '}
            tài khoản đang hoạt động <span className="font-semibold">chưa đăng nhập lần nào</span> —
            thường là tài khoản vừa import.
          </span>
        </p>
      )}
    </div>
  );
}

export function RetryButton({ onRetry }: { onRetry: () => void }) {
  return (
    <button type="button" onClick={onRetry} className="text-sm underline hover:no-underline">
      Thử lại
    </button>
  );
}
