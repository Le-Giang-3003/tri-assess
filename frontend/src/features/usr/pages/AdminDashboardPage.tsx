import { useQueryClient } from '@tanstack/react-query';
import { RefreshCw } from 'lucide-react';
import { useState } from 'react';

import { Section } from '@/components/common/Section';
import { formatDateTime, formatShortDateTime } from '@/lib/format';
import { cn } from '@/lib/utils';

import { AccountLedger } from '../components/AccountLedger';
import { AuditLedger } from '../components/AuditLedger';
import { NoticeStation } from '../components/NoticeStation';

const AUDIT_WINDOW_MS = 7 * 24 * 60 * 60 * 1000;

function auditWindow() {
  const to = Date.now();
  return { fromAt: new Date(to - AUDIT_WINDOW_MS).toISOString(), toAt: new Date(to).toISOString() };
}

/**
 * SCR-03 · Bảng vận hành cho role Admin — FR-USR-01 (tài khoản), FR-USR-05 (thông báo xử lý
 * dữ liệu), FR-USR-03 (audit log). Chỉ đọc; thao tác nằm ở các màn của khu Admin.
 */
export default function AdminDashboardPage() {
  const queryClient = useQueryClient();
  const [range, setRange] = useState(auditWindow);
  const [refreshing, setRefreshing] = useState(false);

  const refresh = async () => {
    setRefreshing(true);
    setRange(auditWindow());
    await queryClient.invalidateQueries({ queryKey: ['usr'] });
    setRefreshing(false);
  };

  return (
    <div className="mx-auto max-w-[1400px] px-4 pt-8 pb-16 sm:px-8 lg:px-10">
      <div className="flex flex-wrap items-end justify-between gap-x-8 gap-y-4">
        <div>
          <h1 className="text-3xl font-semibold tracking-tight">Bảng vận hành</h1>
          <p className="text-muted-foreground mt-1.5 max-w-[60ch] text-sm">
            Tình trạng tài khoản, thông báo xử lý dữ liệu và thay đổi gần đây của nền tảng.
          </p>
        </div>
        <div className="flex items-center gap-3">
          <p className="figures text-muted-foreground text-sm">
            Cập nhật lúc {formatDateTime(range.toAt)}
          </p>
          <button
            type="button"
            onClick={() => void refresh()}
            disabled={refreshing}
            className="border-border hover:bg-accent inline-flex h-9 items-center gap-2 rounded-md border px-3 text-sm disabled:opacity-60"
          >
            <RefreshCw className={cn('size-4', refreshing && 'animate-spin')} aria-hidden="true" />
            Tải lại
          </button>
        </div>
      </div>

      <div className="mt-10 grid grid-cols-1 gap-x-10 gap-y-12 xl:grid-cols-12">
        <Section id="accounts" title="Tài khoản" aside="theo role" className="xl:col-span-7">
          <AccountLedger />
        </Section>
        <Section
          id="notice"
          title="Thông báo xử lý dữ liệu"
          aside="chưa xác nhận thì bị chặn"
          className="xl:col-span-5"
        >
          <NoticeStation />
        </Section>
        <Section
          id="audit"
          title="Hoạt động 7 ngày gần nhất"
          aside={`${formatShortDateTime(range.fromAt)} – ${formatShortDateTime(range.toAt)}`}
          className="xl:col-span-12"
        >
          <AuditLedger
            params={{ ...range, page: 1, pageSize: 12 }}
            caption="Thay đổi dữ liệu trong 7 ngày gần nhất"
            empty="Không có thay đổi nào trong 7 ngày qua. Mọi thao tác ghi dữ liệu — import, cấp role, vô hiệu hoá — sẽ hiện ở đây kèm giá trị cũ và mới."
          />
        </Section>
      </div>
    </div>
  );
}
