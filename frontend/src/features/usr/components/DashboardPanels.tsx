import type { ReactNode } from 'react';
import { Link } from 'react-router';

import { Skeleton } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { ROUTES } from '@/constants/routes';
import { useDashboardClock } from '@/hooks/useDashboardClock';
import { formatDateTime } from '@/lib/format';

import { useAccountCounts, usePrivacyNoticeAcknowledgements } from '../api/usr-api';
import { AccountLedger } from './AccountLedger';
import { AuditLedger } from './AuditLedger';
import { NoticeStation } from './NoticeStation';

const AUDIT_WINDOW_MS = 7 * 24 * 60 * 60 * 1000;

// Panel của dashboard Admin (SCR-03). Chỉ đọc; thao tác nằm ở các màn của khu Admin.

/** Một dòng "cần để ý": chữ là link tới danh sách đã lọc sẵn, kèm một dòng vì sao. */
function AttentionItem({ to, text, why }: { to: string; text: ReactNode; why: string }) {
  return (
    <li className="space-y-0.5 py-2.5 text-sm">
      <Link to={to} className="font-medium underline underline-offset-2 hover:no-underline">
        {text}
      </Link>
      <p className="text-muted-foreground max-w-[60ch] text-xs">{why}</p>
    </li>
  );
}

/** Dòng đang tải / lỗi — giữ danh sách không rỗng để câu "không có gì" chỉ hiện khi đã biết chắc. */
function AttentionPending({
  query,
  what,
}: {
  query: { error: unknown; refetch: () => unknown };
  what: string;
}) {
  return (
    <li className="py-2.5">
      {query.error ? (
        <ProblemNotice
          error={query.error}
          action={<RetryButton what={what} onRetry={() => void query.refetch()} />}
        />
      ) : (
        <Skeleton rows={1} />
      )}
    </li>
  );
}

function BlockedByNotice() {
  const acks = usePrivacyNoticeAcknowledgements();
  if (!acks.data) return <AttentionPending query={acks} what="danh sách chưa xác nhận" />;
  const { version, notAcknowledgedCount: n } = acks.data.data;
  if (n === 0) return null;
  return (
    <AttentionItem
      to={ROUTES.adminSettings}
      text={`${n} người đang bị chặn vì chưa xác nhận thông báo v${version}`}
      why="Họ không mở được trang nào khác cho tới khi xác nhận (BR-38). Danh sách tên ở màn Thông báo xử lý dữ liệu."
    />
  );
}

function NeverSignedIn() {
  const counts = useAccountCounts();
  if (!counts.data) return <AttentionPending query={counts} what="số tài khoản" />;
  const { count, capped } = counts.data.neverSignedIn;
  if (count === 0) return null;
  return (
    <AttentionItem
      to={`${ROUTES.adminUsers}?isActive=true&sort=lastLoginAt`}
      text={`${count}${capped ? '+' : ''} tài khoản đang hoạt động chưa đăng nhập lần nào`}
      why="Thường là tài khoản vừa import. Nếu đã qua buổi hướng dẫn mà vẫn chưa đăng nhập, nhắc họ dùng tài khoản Google của trường."
    />
  );
}

/** FR-USR-01, 05 · Việc Admin nên để ý — mỗi dòng dẫn thẳng tới danh sách người cần xử lý. */
export function AdminAttentionPanel() {
  return (
    <div>
      <ul className="divide-border border-border peer divide-y border-y empty:hidden">
        <BlockedByNotice />
        <NeverSignedIn />
      </ul>
      <p className="text-muted-foreground hidden text-sm peer-empty:block">
        Không có gì cần để ý: mọi tài khoản đang hoạt động đã đăng nhập và đã xác nhận thông báo
        hiện hành.
      </p>
    </div>
  );
}

/** FR-USR-01 · Tài khoản theo role. */
export function AccountsPanel() {
  return (
    <div className="space-y-4">
      <AccountLedger />
      <PanelLink to={ROUTES.adminUsers}>Mở Người dùng & role</PanelLink>
    </div>
  );
}

/** FR-USR-05 · Phiên bản thông báo hiện hành và ai còn bị chặn vì chưa xác nhận. */
export function PrivacyNoticePanel() {
  return (
    <div className="space-y-4">
      <NoticeStation />
      <PanelLink to={ROUTES.adminSettings}>Mở Thông báo xử lý dữ liệu</PanelLink>
    </div>
  );
}

/** FR-USR-03 · Sáu thay đổi dữ liệu gần nhất trong 7 ngày, bỏ đăng nhập — đủ để thấy import, cấp role, vô hiệu hoá. */
export function RecentActivityPanel() {
  const toAt = useDashboardClock();
  const fromAt = toAt - AUDIT_WINDOW_MS;
  return (
    <div className="space-y-4">
      <p className="figures text-muted-foreground text-xs">
        {formatDateTime(fromAt)} – {formatDateTime(toAt)}
      </p>
      <AuditLedger
        params={{
          fromAt: new Date(fromAt).toISOString(),
          toAt: new Date(toAt).toISOString(),
        }}
        hideRoutine
        limit={6}
        caption="Thay đổi dữ liệu trong 7 ngày gần nhất"
        empty="Không có thay đổi nào ngoài đăng nhập trong 7 ngày qua. Import, cấp role, vô hiệu hoá sẽ hiện ở đây kèm giá trị cũ và mới."
      />
      <PanelLink to={ROUTES.adminAudit}>Mở Audit log</PanelLink>
    </div>
  );
}
