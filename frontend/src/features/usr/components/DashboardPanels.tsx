import type { ReactNode } from 'react';
import { Link } from 'react-router';

import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded, Skeleton } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { ROUTES } from '@/constants/routes';
import { useTermAiSettings } from '@/features/ai/api/ai-api';
import { useDashboardClock } from '@/hooks/useDashboardClock';
import { useWorkingRound } from '@/hooks/useMilestoneRounds';
import { formatCount, formatDateTime } from '@/lib/format';

import {
  useAccountCounts,
  usePermissionConflicts,
  usePrivacyNoticeAcknowledgements,
  useSystemSettings,
} from '../api/usr-api';
import { CONFLICT_TYPE_LABEL } from '../labels';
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
      why="Họ không mở được trang nào khác cho tới khi xác nhận. Danh sách tên ở màn Thông báo xử lý dữ liệu."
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
      <ul
        className="record-scroll divide-border border-border peer divide-y border-y empty:hidden"
        aria-label="Việc cần chú ý"
        tabIndex={0}
      >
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

/** Công tắc AI của kỳ đang hoạt động — tách ra vì nó hỏi một endpoint khác, lỗi của nó không được
 *  làm mất phần danh mục cấu hình. */
function AiSwitch() {
  const working = useWorkingRound(['Reviewing', 'Scheduling']);
  const settings = useTermAiSettings(working.activeTerm?.id);
  const failed = working.error ?? settings.error;
  if (failed)
    return (
      <ProblemNotice
        error={failed}
        action={
          <RetryButton
            what="công tắc AI"
            onRetry={() => {
              working.refetch();
              void settings.refetch();
            }}
          />
        }
      />
    );
  if (working.isLoading) return <Skeleton rows={1} />;
  // Chưa có kỳ thì `useTermAiSettings` bị tắt và `isPending` đứng mãi — câu này phải đứng trước.
  if (!working.activeTerm) return <Note>Chưa có kỳ nào đang hoạt động.</Note>;
  if (!settings.data) return <Skeleton rows={1} />;
  const s = settings.data;
  return (
    <p className="flex flex-wrap items-center gap-2 text-sm">
      <span className="figures font-medium">{s.termCode}</span>
      <StatusTag tone={s.aiEnabled ? 'success' : 'neutral'}>
        {s.aiEnabled ? 'AI đang bật' : 'AI đang tắt'}
      </StatusTag>
      {/* Bật mà chưa khai khoá nhà cung cấp thì mọi lần chạy trả lỗi — nói ở đây, không để hội
          đồng phát hiện giữa buổi chấm. */}
      {s.aiEnabled && !s.providerConfigured && (
        <StatusTag tone="alert">chưa khai khoá nhà cung cấp</StatusTag>
      )}
      <span className="text-muted-foreground">
        ngân sách {formatCount(s.roundTokenBudget)} token mỗi mốc
      </span>
    </p>
  );
}

/** FR-USR-02, FR-AI-05 — danh mục khoá cấu hình và công tắc đánh giá bằng AI của kỳ. */
export function SystemSettingsPanel() {
  const settings = useSystemSettings();
  return (
    <div className="space-y-4">
      <Loaded query={settings} rows={3}>
        {(keys) => {
          // `isStored = false` nghĩa là đang chạy bằng mặc định. Với khoá bắt buộc, đó là việc
          // của Admin, không phải trạng thái bình thường.
          const missing = keys.filter((k) => k.isRequired && !k.isStored);
          return (
            <div className="space-y-2">
              <dl className="grid grid-cols-2 gap-4">
                <div>
                  <dt className="text-muted-foreground text-sm">Khoá trong danh mục</dt>
                  <dd className="figures text-xl">{formatCount(keys.length)}</dd>
                </div>
                <div>
                  <dt className="text-muted-foreground text-sm">Bắt buộc, chưa khai</dt>
                  <dd className={`figures text-xl ${missing.length > 0 ? 'font-semibold' : ''}`}>
                    {formatCount(missing.length)}
                  </dd>
                </div>
              </dl>
              {missing.length > 0 && (
                <ul className="figures text-sm">
                  {missing.map((k) => (
                    <li key={k.key}>{k.key}</li>
                  ))}
                </ul>
              )}
            </div>
          );
        }}
      </Loaded>
      <AiSwitch />
      <PanelLink to={ROUTES.adminSettings}>Mở Cấu hình hệ thống</PanelLink>
    </div>
  );
}

/** FR-USR-06 — xung đột phân quyền đang có, ví dụ GVHD ngồi hội đồng của chính nhóm mình. */
export function PermissionConflictsPanel() {
  const working = useWorkingRound(['Reviewing', 'Scheduling']);
  // `usePermissionConflicts` BẮT BUỘC có ít nhất một bộ lọc; gọi với `{}` thì query không chạy và
  // panel đứng im mãi mãi, trông y như "đang tải". Phạm vi của bảng Admin là kỳ đang hoạt động.
  const query = usePermissionConflicts({ termId: working.activeTerm?.id });

  if (working.error)
    return (
      <ProblemNotice
        error={working.error}
        action={<RetryButton what="kỳ hiện tại" onRetry={working.refetch} />}
      />
    );
  if (working.isLoading) return <Skeleton rows={3} />;
  if (!working.activeTerm) return <Note>Chưa có kỳ nào đang hoạt động để kiểm xung đột.</Note>;

  return (
    <Loaded query={query} rows={3}>
      {(conflicts) => (
        <div className="space-y-3">
          {conflicts.length === 0 ? (
            <Note>Không có xung đột phân quyền nào. Bốn mục kiểm tra đều sạch.</Note>
          ) : (
            <ul
              className="record-scroll divide-border border-border divide-y border-y text-sm"
              aria-label="Xung đột phân quyền"
              tabIndex={0}
            >
              {conflicts.map((c, i) => (
                <li key={i} className="space-y-0.5 py-2">
                  <p className="flex flex-wrap items-center gap-2">
                    <StatusTag tone="alert">
                      {CONFLICT_TYPE_LABEL[c.type] ?? 'Xung đột phân quyền'}
                    </StatusTag>
                    {c.projectCode && <span className="figures">{c.projectCode}</span>}
                    {c.fullName && <span>{c.fullName}</span>}
                  </p>
                  <p className="text-muted-foreground">{c.detail}</p>
                </li>
              ))}
            </ul>
          )}
          <PanelLink to={ROUTES.adminPermissionReport}>Mở Báo cáo phân quyền</PanelLink>
        </div>
      )}
    </Loaded>
  );
}
