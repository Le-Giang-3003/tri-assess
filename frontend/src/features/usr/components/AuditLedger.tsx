import { NamePlate } from '@/components/common/NamePlate';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { formatShortDateTime } from '@/lib/format';

import { useRecentAudit } from '../api/usr-api';
import type { AuditLogItem } from '../types';
import { RetryButton } from './AccountLedger';

// docs/api/usr.md — `action` gồm 6 giá trị lọc được và 3 giá trị chỉ xuất hiện trong kết quả.
const ACTION_LABEL: Record<string, string> = {
  Create: 'Tạo',
  Update: 'Sửa',
  Delete: 'Xoá',
  Login: 'Đăng nhập',
  Logout: 'Đăng xuất',
  Export: 'Xuất file',
  GitHubUsernameReleased: 'Gỡ GitHub username',
  RoundTransitioned: 'Chuyển trạng thái mốc',
  TermRoundsCloned: 'Clone chuỗi mốc',
};

const SHOWN_FIELDS = 2;

function short(value: unknown): string {
  const text =
    value === null || value === undefined
      ? '∅'
      : typeof value === 'string'
        ? value
        : JSON.stringify(value);
  return text.length > 28 ? `${text.slice(0, 27)}…` : text;
}

const hasChanges = (item: AuditLogItem) =>
  Object.keys({ ...item.oldValues, ...item.newValues }).length > 0;

/** Tóm tắt thay đổi: tối đa 2 trường "Tên: cũ → mới", phần còn lại đếm. */
function ChangeSummary({ item }: { item: AuditLogItem }) {
  const fields = Object.keys({ ...item.oldValues, ...item.newValues });
  if (fields.length === 0) return <span className="text-muted-foreground">—</span>;
  return (
    <span className="block space-y-0.5">
      {fields.slice(0, SHOWN_FIELDS).map((field) => (
        <span key={field} className="block truncate">
          <span className="text-muted-foreground">{field}:</span>{' '}
          {item.oldValues && <span className="figures">{short(item.oldValues[field])} → </span>}
          <span className="figures">{short(item.newValues?.[field])}</span>
        </span>
      ))}
      {fields.length > SHOWN_FIELDS && (
        <span className="text-muted-foreground block text-xs">
          +{fields.length - SHOWN_FIELDS} trường khác
        </span>
      )}
    </span>
  );
}

/** Nhật ký thay đổi gần đây — FR-USR-03, mới nhất trước. */
export function AuditLedger({ fromAt, toAt }: { fromAt: string; toAt: string }) {
  const audit = useRecentAudit(fromAt, toAt);

  if (audit.error) {
    return (
      <ProblemNotice
        error={audit.error}
        action={<RetryButton onRetry={() => void audit.refetch()} />}
      />
    );
  }

  return (
    <>
      {/* Dưới sm: mỗi thay đổi một dòng sổ hai tầng — bảng năm cột không vừa 360px (NFR-16). */}
      <ol
        aria-label="Thay đổi dữ liệu trong 7 ngày gần nhất"
        className="divide-border border-border divide-y border-t sm:hidden"
      >
        {!audit.data &&
          Array.from({ length: 4 }, (_, i) => (
            <li key={i} className="py-3">
              <span className="bg-muted block h-3 w-full animate-pulse rounded" />
            </li>
          ))}
        {audit.data?.items.map((item) => (
          <li key={item.id} className="space-y-1 py-2.5 text-sm">
            <p className="flex flex-wrap gap-x-2">
              <span className="figures text-muted-foreground">
                {formatShortDateTime(item.createdAt)}
              </span>
              <span className="font-medium">{ACTION_LABEL[item.action] ?? item.action}</span>
              <span className="figures">
                {item.entityType} <span className="text-muted-foreground">#{item.entityId}</span>
              </span>
            </p>
            <NamePlate person={item.user} meta={item.ipAddress ?? undefined} />
            {/* Không có trường nào đổi thì bỏ hẳn dòng này — một dấu "—" trơ trọi đọc như nét kẻ. */}
            {hasChanges(item) && (
              <div className="text-[13px]">
                <span className="text-muted-foreground text-xs">Thay đổi</span>
                <ChangeSummary item={item} />
              </div>
            )}
          </li>
        ))}
      </ol>
      <div className="-mx-4 hidden overflow-x-auto px-4 sm:block">
        <table className="w-full min-w-[640px] text-sm">
          <caption className="sr-only">
            Thay đổi dữ liệu trong 7 ngày gần nhất, mới nhất trước
          </caption>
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
            {!audit.data &&
              Array.from({ length: 5 }, (_, i) => (
                <tr key={i} className="border-border border-b">
                  <td colSpan={5} className="py-3">
                    <span className="bg-muted block h-3 w-full animate-pulse rounded" />
                  </td>
                </tr>
              ))}
            {audit.data?.items.map((item) => (
              <tr key={item.id} className="border-border border-b align-top">
                <td className="figures py-2.5 pr-3 whitespace-nowrap">
                  {formatShortDateTime(item.createdAt)}
                </td>
                <td className="max-w-0 px-3 py-2.5">
                  <NamePlate person={item.user} meta={item.ipAddress ?? undefined} />
                </td>
                <td className="px-3 py-2.5 whitespace-nowrap">
                  {ACTION_LABEL[item.action] ?? item.action}
                </td>
                <td className="figures px-3 py-2.5 whitespace-nowrap">
                  {item.entityType} <span className="text-muted-foreground">#{item.entityId}</span>
                </td>
                <td className="max-w-0 py-2.5 pl-3 text-[13px]">
                  <ChangeSummary item={item} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {audit.data?.items.length === 0 && (
        <p className="text-muted-foreground py-6 text-sm">
          Không có thay đổi nào trong 7 ngày qua. Mọi thao tác ghi dữ liệu — import, cấp role, vô
          hiệu hoá — sẽ hiện ở đây kèm giá trị cũ và mới.
        </p>
      )}
    </>
  );
}
