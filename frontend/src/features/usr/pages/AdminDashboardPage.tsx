import { useQueryClient } from '@tanstack/react-query';
import { RefreshCw } from 'lucide-react';
import { useState } from 'react';

import { Inset } from '@/components/common/Inset';
import { SheetFrame } from '@/components/common/SheetFrame';
import { formatDateTime, formatShortDateTime } from '@/lib/format';
import { cn } from '@/lib/utils';

import { AccountLedger } from '../components/AccountLedger';
import { AdminIndex } from '../components/AdminIndex';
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
    <SheetFrame className="min-h-full" innerClassName="px-4 pt-6 pb-8 sm:px-7 sm:pt-8">
      <div className="border-foreground/70 flex flex-wrap items-end justify-between gap-x-6 gap-y-3 border-b pb-4">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight sm:text-[1.75rem]">Bảng vận hành</h1>
          <p className="text-muted-foreground mt-1 text-sm">
            Tình trạng tài khoản, thông báo xử lý dữ liệu và thay đổi gần đây của nền tảng.
          </p>
        </div>
        <div className="flex items-center gap-3">
          <p className="figures text-muted-foreground text-xs">
            Số liệu lúc {formatDateTime(range.toAt)}
          </p>
          <button
            type="button"
            onClick={() => void refresh()}
            disabled={refreshing}
            className="border-rule hover:bg-accent inline-flex h-8 items-center gap-1.5 border px-2.5 text-sm disabled:opacity-60"
          >
            <RefreshCw
              className={cn('size-3.5', refreshing && 'animate-spin')}
              aria-hidden="true"
            />
            Tải lại
          </button>
        </div>
      </div>

      <div className="mt-9 grid grid-cols-1 gap-x-6 gap-y-10 xl:grid-cols-12">
        <Inset id="accounts" title="Tài khoản" aside="theo role" className="xl:col-span-7">
          <AccountLedger />
        </Inset>
        <Inset
          id="notice"
          title="Thông báo xử lý dữ liệu"
          aside="chưa xác nhận thì bị chặn"
          className="xl:col-span-5"
        >
          <NoticeStation />
        </Inset>
        <Inset
          id="audit"
          title="Thay đổi 7 ngày gần nhất"
          aside={`${formatShortDateTime(range.fromAt)} → ${formatShortDateTime(range.toAt)}`}
          className="xl:col-span-12"
        >
          <AuditLedger fromAt={range.fromAt} toAt={range.toAt} />
        </Inset>
        <Inset
          id="admin-index"
          title="Khu Admin"
          aside="các tờ quản trị"
          className="xl:col-span-12"
        >
          <AdminIndex />
        </Inset>
      </div>
    </SheetFrame>
  );
}
