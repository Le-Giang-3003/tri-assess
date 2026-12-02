import { NamePlate } from '@/components/common/NamePlate';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { ScrollRegion } from '@/components/common/ScrollRegion';
import { ROLE_LABEL } from '@/constants/roles';
import { formatCount, formatDate, formatDateTime } from '@/lib/format';

import { usePrivacyNoticeAcknowledgements, usePrivacyNoticeVersions } from '../api/usr-api';

/**
 * Trạm thông báo xử lý dữ liệu — FR-USR-05 phía Admin. Người chưa xác nhận phiên bản
 * hiện hành đang bị màn chặn SCR-02 (BR-38): đó là việc Admin cần thấy đầu tiên.
 */
export function NoticeStation() {
  const versions = usePrivacyNoticeVersions();
  const acks = usePrivacyNoticeAcknowledgements();

  const error = versions.error ?? acks.error;
  if (error) {
    return (
      <ProblemNotice
        error={error}
        action={
          <RetryButton
            onRetry={() => {
              void versions.refetch();
              void acks.refetch();
            }}
          />
        }
      />
    );
  }

  const current = versions.data?.find((v) => v.status === 'Current');
  const pending = versions.data?.find((v) => v.status === 'Pending');
  const ack = acks.data?.data;

  if (!versions.data || !ack) {
    return (
      <div className="space-y-3" aria-busy="true">
        <span className="bg-muted block h-5 w-2/3 animate-pulse rounded" />
        <span className="bg-muted block h-3 w-full animate-pulse rounded" />
        <span className="bg-muted block h-16 w-full animate-pulse rounded" />
      </div>
    );
  }

  const blocked = ack.notAcknowledgedCount;
  const totalActive = ack.acknowledgedCount + blocked;

  return (
    <div className="space-y-5">
      <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1.5 text-sm">
        <dt className="text-muted-foreground">Hiện hành</dt>
        <dd className="figures">
          {current ? (
            <>
              <span className="font-semibold">v{current.version}</span> · hiệu lực từ{' '}
              {formatDate(current.effectiveAt)}
            </>
          ) : (
            'Chưa có phiên bản nào'
          )}
        </dd>
        <dt className="text-muted-foreground">Chờ hiệu lực</dt>
        <dd className="figures">
          {pending ? (
            <>
              <span className="font-semibold">v{pending.version}</span> · từ{' '}
              {formatDateTime(pending.effectiveAt)}
            </>
          ) : (
            <span className="text-muted-foreground">Không có</span>
          )}
        </dd>
      </dl>

      <div className="space-y-2">
        <div className="flex items-baseline justify-between gap-3 text-sm">
          <p>
            <span className="figures text-xl font-semibold">{formatCount(blocked)}</span>{' '}
            {blocked > 0 ? `người chưa xác nhận v${ack.version}, đang bị chặn` : 'người bị chặn'}
          </p>
          <p className="figures text-muted-foreground shrink-0 text-xs">
            {formatCount(ack.acknowledgedCount)} / {formatCount(totalActive)} đã xác nhận
          </p>
        </div>
        <div className="bg-muted flex h-2 w-full overflow-hidden rounded-full" aria-hidden="true">
          <div className="bg-foreground h-full" style={{ flexGrow: ack.acknowledgedCount }} />
          <div className="bg-destructive h-full" style={{ flexGrow: blocked }} />
        </div>
      </div>

      {blocked > 0 ? (
        <div>
          <p className="text-muted-foreground pb-1.5 text-xs">
            {ack.items.length < blocked ? `${ack.items.length} người đầu theo email` : 'Danh sách'}
          </p>
          <ScrollRegion label="Người chưa xác nhận thông báo">
            <ul className="divide-border divide-y">
              {ack.items.map((item) => (
                <li key={item.user.id} className="py-2">
                  <NamePlate
                    person={item.user}
                    meta={item.user.roles.map((r) => ROLE_LABEL[r]).join(', ')}
                  />
                </li>
              ))}
            </ul>
          </ScrollRegion>
        </div>
      ) : (
        <p className="text-muted-foreground text-sm">
          Mọi tài khoản đang hoạt động đã xác nhận phiên bản hiện hành.
        </p>
      )}
    </div>
  );
}
