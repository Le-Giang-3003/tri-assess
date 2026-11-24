import { useState } from 'react';
import { Link } from 'react-router';

import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded, Page } from '@/components/common/Page';
import { Pager } from '@/components/common/Pager';
import { Button } from '@/components/ui/button';
import { formatShortDateTime } from '@/lib/format';
import { DEFAULT_PAGE_SIZE } from '@/lib/pagination';

import { useMarkRead, useNotifications } from '../api/rpt-api';
import { NOTIFICATION_TYPE_LABEL, RPT_MESSAGES } from '../labels';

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
        <div className="flex gap-2">
          <Button
            variant="outline"
            aria-pressed={unreadOnly}
            onClick={() => {
              setUnreadOnly(!unreadOnly);
              setPage(1);
            }}
          >
            Chỉ chưa đọc
          </Button>
          <Button variant="outline" disabled={all.isPending} onClick={() => all.mutate()}>
            Đánh dấu đã đọc hết
          </Button>
        </div>
      }
    >
      <Loaded query={query} messages={RPT_MESSAGES}>
        {({ items, pagination }) => (
          <>
            {items.length === 0 && <Note>{unreadOnly ? 'Không còn thông báo chưa đọc.' : 'Chưa có thông báo nào.'}</Note>}
            <ul className="divide-border divide-y">
              {items.map((n) => (
                <li key={n.id} className="space-y-1 py-3 text-sm">
                  <div className="flex flex-wrap items-center gap-2">
                    <StatusTag tone={n.isRead ? 'neutral' : 'strong'}>{NOTIFICATION_TYPE_LABEL[n.type]}</StatusTag>
                    <span className="text-muted-foreground">{formatShortDateTime(n.createdAt)}</span>
                    {!n.isRead && (
                      <Button variant="outline" className="ml-auto h-8 px-2" onClick={() => one.mutate(n.id)}>
                        Đã đọc
                      </Button>
                    )}
                  </div>
                  <div className={n.isRead ? '' : 'font-medium'}>{n.title}</div>
                  {n.body && <p className="text-muted-foreground">{n.body}</p>}
                  {n.linkUrl && (
                    <Link to={n.linkUrl} className="underline" onClick={() => !n.isRead && one.mutate(n.id)}>
                      Mở
                    </Link>
                  )}
                </li>
              ))}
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
