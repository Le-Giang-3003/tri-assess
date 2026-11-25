import { Calendar, ExternalLink, MapPin, Users } from 'lucide-react';
import { useMemo, useState } from 'react';
import { Link } from 'react-router';

import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Checkbox } from '@/components/common/Field';
import { Loaded, Page } from '@/components/common/Page';
import { Section } from '@/components/common/Section';
import { ROUTES } from '@/constants/routes';
import { formatClock, formatCount, formatDate, formatDateTime } from '@/lib/format';

import { useMySchedule } from '../api/sch-api';
import { COUNCIL_ROLE_LABEL, REVIEW_SESSION_STATUS_LABEL, SCHEDULE_ROLE_LABEL } from '../labels';
import type { MyScheduleItem } from '../types';

export default function MySchedulePage() {
  const [includeCancelled, setIncludeCancelled] = useState(false);
  const schedule = useMySchedule({ includeCancelled });

  const items = useMemo(() => schedule.data ?? [], [schedule.data]);

  // Nhóm theo ngày đánh giá
  const groupedItems = useMemo(() => {
    const map = new Map<string, MyScheduleItem[]>();
    for (const item of items) {
      const dateKey = formatDate(item.startAt);
      const list = map.get(dateKey) ?? [];
      list.push(item);
      map.set(dateKey, list);
    }
    return Array.from(map.entries());
  }, [items]);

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
          <span className="figures text-muted-foreground text-xs">
            Tổng cộng: {formatCount(items.length)} buổi
          </span>
        </div>

        <Loaded query={schedule} rows={6}>
          {(list) =>
            list.length === 0 ? (
              <Note>Bạn chưa có buổi hội đồng hay lịch bảo vệ nào được xếp trong hệ thống.</Note>
            ) : (
              <div className="space-y-6">
                {groupedItems.map(([dateKey, dayItems]) => (
                  <Section
                    key={dateKey}
                    id={`date-${dateKey.replace(/\//g, '-')}`}
                    title={`Ngày ${dateKey}`}
                    aside={`${dayItems.length} buổi`}
                  >
                    <div className="space-y-4">
                      {dayItems.map((item) => (
                        <div
                          key={`${item.reviewSessionId}-${item.role}`}
                          className={`space-y-4 rounded-lg border p-5 transition-colors ${
                            item.status === 'Cancelled'
                              ? 'border-border/60 bg-muted/20 opacity-70'
                              : 'border-border bg-card'
                          }`}
                        >
                          <div className="border-border flex flex-wrap items-center justify-between gap-3 border-b pb-3">
                            <div className="flex flex-wrap items-center gap-2.5">
                              <span className="text-base font-semibold">{item.roundName}</span>
                              <StatusTag tone="strong">{SCHEDULE_ROLE_LABEL[item.role]}</StatusTag>
                              <StatusTag
                                tone={
                                  item.status === 'Cancelled'
                                    ? 'alert'
                                    : item.status === 'Completed'
                                      ? 'neutral'
                                      : 'strong'
                                }
                              >
                                {REVIEW_SESSION_STATUS_LABEL[item.status]}
                              </StatusTag>
                            </div>

                            {item.role !== 'TeamLeader' && item.role !== 'TeamMember' && item.status !== 'Cancelled' && (
                              <Link to={ROUTES.cncSession(item.reviewSessionId)} className="text-sm underline">
                                Vào phiên
                              </Link>
                            )}
                            <span className="figures text-muted-foreground text-xs">
                              Hội đồng{' '}
                              <span className="text-foreground font-medium">
                                {item.councilCode}
                              </span>
                            </span>
                          </div>

                          <div className="grid grid-cols-1 gap-4 text-sm sm:grid-cols-2 lg:grid-cols-3">
                            <div className="space-y-1">
                              <span className="text-muted-foreground flex items-center gap-1.5 text-xs">
                                <Calendar className="size-3.5" aria-hidden="true" />
                                Thời gian
                              </span>
                              <p className="figures font-medium">
                                {formatDateTime(item.startAt)} – {formatClock(item.endAt)}
                              </p>
                            </div>

                            <div className="space-y-1">
                              <span className="text-muted-foreground flex items-center gap-1.5 text-xs">
                                <MapPin className="size-3.5" aria-hidden="true" />
                                Địa điểm / Phòng
                              </span>
                              <p className="figures font-medium">
                                {item.roomCode ? (
                                  <>
                                    {item.roomCode}
                                    {item.building ? ` (${item.building})` : ''}
                                  </>
                                ) : (
                                  <Missing>Chưa gán phòng</Missing>
                                )}
                              </p>
                              {item.meetingUrl && (
                                <a
                                  href={item.meetingUrl}
                                  target="_blank"
                                  rel="noopener noreferrer"
                                  className="text-primary inline-flex items-center gap-1 text-xs hover:underline"
                                >
                                  Tham gia trực tuyến
                                  <ExternalLink className="size-3" aria-hidden="true" />
                                </a>
                              )}
                            </div>

                            <div className="space-y-1">
                              <span className="text-muted-foreground block text-xs">
                                Đề tài / Nhóm
                              </span>
                              <p className="figures font-medium">Nhóm {item.projectCode}</p>
                            </div>
                          </div>

                          {item.councilMembers.length > 0 && (
                            <div className="border-border space-y-2 border-t pt-3">
                              <span className="text-muted-foreground flex items-center gap-1.5 text-xs">
                                <Users className="size-3.5" aria-hidden="true" />
                                Thành phần hội đồng
                              </span>
                              <div className="flex flex-wrap gap-2">
                                {item.councilMembers.map((m) => (
                                  <div
                                    key={m.lecturerId}
                                    className="border-border flex items-center gap-1.5 rounded border px-2.5 py-1 text-xs"
                                  >
                                    <span className="font-medium">{m.fullName}</span>
                                    <span className="figures text-muted-foreground">
                                      ({m.lecturerCode})
                                    </span>
                                    <span className="text-muted-foreground">·</span>
                                    <span className="text-muted-foreground">
                                      {COUNCIL_ROLE_LABEL[m.councilRole]}
                                    </span>
                                  </div>
                                ))}
                              </div>
                            </div>
                          )}
                        </div>
                      ))}
                    </div>
                  </Section>
                ))}
              </div>
            )
          }
        </Loaded>
      </div>
    </Page>
  );
}
