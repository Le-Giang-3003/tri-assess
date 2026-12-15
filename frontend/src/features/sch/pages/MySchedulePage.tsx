import { useState } from 'react';
import { Link } from 'react-router';

import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Checkbox } from '@/components/common/Field';
import { Loaded, Page } from '@/components/common/Page';
import { StatStrip } from '@/components/common/StatStrip';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { formatCount } from '@/lib/format';
import { cn } from '@/lib/utils';
import { useSession } from '@/stores/session';

import { useMySchedule } from '../api/sch-api';
import { ScheduleGrid } from '../components/ScheduleGrid';
import { COUNCIL_ROLE_LABEL, REVIEW_SESSION_STATUS_LABEL, SCHEDULE_ROLE_LABEL } from '../labels';
import type { MyScheduleItem } from '../types';
import LecturerAvailabilityPage from './LecturerAvailabilityPage';

/** Giảng viên: một lưới duy nhất — đăng ký lịch rảnh khi mốc mở, hiện phiên được phân công khi tới đợt. */
export default function MySchedulePage() {
  const lecturer = useSession((state) => state.session?.user.roles.includes('Lecturer'));
  return lecturer ? <LecturerAvailabilityPage /> : <StudentSchedule />;
}

function StudentSchedule() {
  const [includeCancelled, setIncludeCancelled] = useState(false);
  const schedule = useMySchedule({ includeCancelled });

  const items = schedule.data ?? [];

  // Ô lọc ở đầu trang: tất cả, sắp tới / đã xong, và từng vai người này đang giữ.
  // Mặc định chỉ buổi còn phải tham gia: một danh sách lẫn cả các đợt đã xong làm người xem tưởng
  // vẫn còn đợt cần dự. Hết buổi sắp tới thì rơi về "tất cả" để trang không trống.
  const [picked, setFilter] = useState<string | null>(null);
  const hasOpen = items.some((x) => x.status === 'Scheduled' || x.status === 'InProgress');
  const filter = picked ?? (hasOpen ? 'open' : 'all');
  const matches = (item: MyScheduleItem, key: string) =>
    key === 'all' ||
    (key === 'open'
      ? item.status === 'Scheduled' || item.status === 'InProgress'
      : key === 'done'
        ? item.status === 'Completed'
        : item.role === key);
  const stats = [
    { key: 'all', label: 'tất cả buổi' },
    { key: 'open', label: 'chưa diễn ra' },
    { key: 'done', label: 'đã hoàn thành' },
    ...[...new Set(items.map((x) => x.role))].map((role) => ({
      key: role,
      label: SCHEDULE_ROLE_LABEL[role],
    })),
  ].map((x) => ({
    label: x.label,
    value: formatCount(items.filter((i) => matches(i, x.key)).length),
    active: filter === x.key,
    onClick: () => setFilter(x.key),
  }));

  return (
    <Page
      className="sch-workspace"
      title="Lịch của tôi"
      description="Các buổi hội đồng và bảo vệ của bạn, kèm vai trò, thời gian, phòng họp và thành phần hội đồng."
      back={{ to: ROUTES.home, label: 'Trang chủ' }}
    >
      <div className="space-y-6">
        <div className="border-border flex flex-wrap items-center justify-between gap-4 border-b pb-4">
          <Checkbox
            label="Hiện cả buổi đã huỷ"
            checked={includeCancelled}
            onChange={(e) => setIncludeCancelled(e.target.checked)}
          />
        </div>

        {items.length > 0 && <StatStrip label="Lọc buổi" items={stats} />}

        <Loaded query={schedule} rows={6}>
          {(list) =>
            list.length === 0 ? (
              <Note>Bạn chưa có buổi hội đồng hay lịch bảo vệ nào được xếp trong hệ thống.</Note>
            ) : !list.some((x) => matches(x, filter)) ? (
              <Note>Không có buổi nào thuộc mục này.</Note>
            ) : (
              <ScheduleGrid
                items={list.filter((x) => matches(x, filter))}
                label="Lịch đã phân công"
                render={(item) => {
                  const cancelled = item.status === 'Cancelled';
                  const done = item.status === 'Completed';
                  const canOpen =
                    item.role !== 'TeamLeader' && item.role !== 'TeamMember' && !cancelled;
                  return (
                    <div
                      key={`${item.reviewSessionId}-${item.role}`}
                      className={cn(
                        'border-border bg-card space-y-2 rounded-lg border p-3 text-sm',
                        cancelled && 'opacity-70',
                        // Buổi đã xong là lịch sử, không phải việc phải làm: xám đi để không tranh mắt với buổi sắp tới.
                        done && 'bg-muted/50 text-muted-foreground opacity-75',
                      )}
                    >
                      <p className="font-semibold">{item.roundName}</p>
                      <p className="figures">
                        Nhóm {item.projectCode} ·{' '}
                        {item.roomCode ? (
                          `${item.roomCode}${item.building ? ` (${item.building})` : ''}`
                        ) : (
                          <Missing>Chưa gán phòng</Missing>
                        )}
                      </p>
                      <div className="flex flex-wrap gap-1.5">
                        <StatusTag tone={done ? 'neutral' : 'info'}>
                          {SCHEDULE_ROLE_LABEL[item.role]}
                        </StatusTag>
                        <StatusTag tone={cancelled ? 'alert' : done ? 'neutral' : 'info'}>
                          {REVIEW_SESSION_STATUS_LABEL[item.status]}
                        </StatusTag>
                      </div>
                      {canOpen && (
                        <Button
                          asChild
                          size="sm"
                          variant={done ? 'outline' : 'default'}
                          className="w-full"
                        >
                          <Link to={ROUTES.cncSession(item.reviewSessionId)}>
                            {done ? 'Xem lại' : 'Vào phiên'}
                          </Link>
                        </Button>
                      )}
                      {item.meetingUrl && (
                        <a
                          href={item.meetingUrl}
                          target="_blank"
                          rel="noopener noreferrer"
                          className="text-primary block text-xs hover:underline"
                        >
                          Tham gia trực tuyến
                        </a>
                      )}
                      {item.councilMembers.length > 0 && (
                        <details>
                          <summary className="text-muted-foreground cursor-pointer text-xs">
                            Hội đồng {item.councilCode}
                          </summary>
                          <ul className="mt-1 space-y-0.5 text-xs">
                            {item.councilMembers.map((m) => (
                              <li key={m.lecturerId}>
                                {m.fullName} · {COUNCIL_ROLE_LABEL[m.councilRole]}
                              </li>
                            ))}
                          </ul>
                        </details>
                      )}
                    </div>
                  );
                }}
              />
            )
          }
        </Loaded>
      </div>
    </Page>
  );
}
