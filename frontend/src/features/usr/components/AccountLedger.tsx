import { UserRoundX } from 'lucide-react';

import { ProblemNotice } from '@/components/common/ProblemNotice';
import { ROLE_LABEL } from '@/constants/roles';
import { formatCount } from '@/lib/format';

import { ACCOUNT_ROLES, useAccountCounts } from '../api/usr-api';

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

  return (
    <div className="space-y-4">
      <table className="figures w-full text-sm">
        <caption className="sr-only">Số tài khoản theo role và trạng thái</caption>
        <thead>
          <tr className="border-border text-muted-foreground border-b text-left text-xs">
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
          </tr>
        </thead>
        <tbody>
          {ACCOUNT_ROLES.map((role) => {
            const row = data?.byRole[role];
            return (
              <tr key={role} className="border-border border-b">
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
                  </>
                ) : (
                  <td colSpan={3} className="py-2.5 pl-3">
                    <span className="bg-muted block h-3 w-full animate-pulse rounded" />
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
            {data ? (
              <>
                <td className="px-3 py-2.5 text-right">{formatCount(data.total)}</td>
                <td className="px-3 py-2.5 text-right">
                  {formatCount(data.total - data.inactive)}
                </td>
                <td className="text-muted-foreground px-3 py-2.5 text-right">
                  {formatCount(data.inactive)}
                </td>
              </>
            ) : (
              <td colSpan={3} className="py-2.5 pl-3">
                <span className="bg-muted block h-3 w-full animate-pulse rounded" />
              </td>
            )}
          </tr>
        </tfoot>
      </table>

      <p className="text-muted-foreground max-w-[60ch] text-xs">
        Một người giữ được nhiều role, nên cộng các dòng sẽ lớn hơn tổng tài khoản. Role Giảng viên
        và Sinh viên chỉ đến từ import.
      </p>

      {data && (
        <p className="bg-muted flex gap-2.5 rounded-md px-3 py-2.5 text-sm">
          <UserRoundX className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
          {data.neverSignedIn.count > 0 ? (
            <span>
              <span className="figures font-semibold">
                {data.neverSignedIn.capped ? '≥ ' : ''}
                {formatCount(data.neverSignedIn.count)}
              </span>{' '}
              tài khoản đang hoạt động <span className="font-semibold">chưa đăng nhập lần nào</span>{' '}
              — thường là tài khoản vừa import.
            </span>
          ) : (
            <span>
              Không có tài khoản đang hoạt động nào{' '}
              <span className="font-semibold">chưa đăng nhập lần nào</span>.
            </span>
          )}
        </p>
      )}
    </div>
  );
}

export function RetryButton({ onRetry }: { onRetry: () => void }) {
  return (
    <button
      type="button"
      onClick={onRetry}
      className="text-sm underline underline-offset-2 hover:no-underline"
    >
      Thử lại
    </button>
  );
}
