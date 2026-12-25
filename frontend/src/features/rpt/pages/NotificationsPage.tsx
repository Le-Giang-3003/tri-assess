import { Bell, CalendarCheck, CircleAlert, Clock } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded, Page } from '@/components/common/Page';
import { Pager } from '@/components/common/Pager';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Switch } from '@/components/common/Switch';
import { Button } from '@/components/ui/button';
import { formatShortDateTime } from '@/lib/format';
import { DEFAULT_PAGE_SIZE } from '@/lib/pagination';
import { cn } from '@/lib/utils';

import { useMarkRead, useNotifications } from '../api/rpt-api';
import { NOTIFICATION_TYPE_LABEL, RPT_MESSAGES } from '../labels';
import type { NotificationType } from '../types';

function eventStyle(type: NotificationType) {
  switch (type) {
    case 'SessionCancelled':
      return { Icon: CircleAlert, color: 'bg-destructive/10 text-destructive' };
    case 'EarlyWarning':
    case 'ActionItemDue':
    case 'LockAtApproaching':
      return { Icon: Clock, color: 'bg-status-warning-bg text-status-warning' };
    case 'SchedulePublished':
    case 'SessionRescheduled':
      return { Icon: CalendarCheck, color: 'bg-sky-500/10 text-sky-800 dark:text-sky-300' };
    default:
      return { Icon: Bell, color: 'bg-muted text-foreground' };
  }
}

/** SCR-05 — thông báo của chính mình (FR-RPT-04). Nhóm theo `type`, không theo `title`. */
export function NotificationsPage() {
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(DEFAULT_PAGE_SIZE);
  const query = useNotifications(unreadOnly, page, pageSize);
  const { one, all } = useMarkRead();

  return (
    <Page
      title="Thông báo"
      actions={
        <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
          <Switch
            label="Chỉ chưa đọc"
            checked={unreadOnly}
            onChange={(checked) => {
              setUnreadOnly(checked);
              setPage(1);
            }}
          />
          <Button variant="outline" disabled={all.isPending} onClick={() => all.mutate()}>
            Đánh dấu đã đọc hết
          </Button>
        </div>
      }
    >
      {(all.error || one.error) && (
        <ProblemNotice
          flash
          error={all.error ?? one.error}
          messages={RPT_MESSAGES}
          className="mb-3"
        />
      )}
      {all.isSuccess && (
        <div className="mb-3">
          <ActionSuccess>Đã đánh dấu {all.data.markedRead} thông báo là đã đọc.</ActionSuccess>
        </div>
      )}
      <Loaded query={query} messages={RPT_MESSAGES}>
        {({ items, pagination }) => (
          <>
            {items.length === 0 && (
              <Note>{unreadOnly ? 'Không còn thông báo chưa đọc.' : 'Chưa có thông báo nào.'}</Note>
            )}
            <ul className="record-scroll space-y-2" aria-label="Danh sách thông báo" tabIndex={0}>
              {items.map((n) => {
                const { Icon, color } = eventStyle(n.type);
                return (
                  <li
                    key={n.id}
                    className={cn(
                      'border-border flex items-start gap-3 rounded-lg border p-4 text-sm',
                      !n.isRead && 'bg-accent/35',
                    )}
                  >
                    <span className={cn('rounded-md p-2', color)}>
                      <Icon className="size-4" aria-hidden="true" />
                    </span>
                    <div className="min-w-0 flex-1 space-y-1">
                      <div className="flex flex-wrap items-center gap-2">
                        <StatusTag tone={n.isRead ? 'neutral' : 'info'}>
                          {NOTIFICATION_TYPE_LABEL[n.type]}
                        </StatusTag>
                        <span className="text-muted-foreground">
                          {formatShortDateTime(n.createdAt)}
                        </span>
                        {!n.isRead && <span className="text-xs font-semibold">Chưa đọc</span>}
                        {!n.isRead && (
                          <Button
                            variant="outline"
                            className="ml-auto h-8 px-2"
                            onClick={() => one.mutate(n.id)}
                          >
                            Đã đọc
                          </Button>
                        )}
                      </div>
                      <div className={n.isRead ? '' : 'font-medium'}>{n.title}</div>
                      {n.body && <p className="text-muted-foreground">{n.body}</p>}
                      {n.linkUrl && (
                        <Link
                          to={n.linkUrl}
                          className="underline"
                          onClick={() => !n.isRead && one.mutate(n.id)}
                        >
                          Mở
                        </Link>
                      )}
                    </div>
                  </li>
                );
              })}
            </ul>
            <Pager
              pagination={pagination}
              onPage={setPage}
              onPageSize={(size) => {
                setPageSize(size);
                setPage(1);
              }}
            />
          </>
        )}
      </Loaded>
    </Page>
  );
}
