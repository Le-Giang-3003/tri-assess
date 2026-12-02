import { Link } from 'react-router';

import { Missing } from '@/components/common/DataList';
import { Loaded } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { ROUTES } from '@/constants/routes';

import { useFrameworks } from '../api/fwk-api';
import { FRAMEWORK_MILESTONE_TYPE_LABEL, FRAMEWORK_MILESTONE_TYPES, FWK_MESSAGES } from '../labels';
import type { FrameworkListItem } from '../types';

/** Bản Published mới nhất và bản nháp (tối đa một) của mỗi loại mốc. */
function byMilestoneType(list: FrameworkListItem[]) {
  return FRAMEWORK_MILESTONE_TYPES.map((type) => {
    const ofType = list.filter((f) => f.milestoneType === type);
    const published = ofType
      .filter((f) => f.status === 'Published')
      .sort((a, b) => b.version - a.version || a.code.localeCompare(b.code))[0];
    const drafts = ofType.filter((f) => f.status === 'Draft');
    return { type, published, drafts };
  });
}

/**
 * Panel của dashboard Program Manager — FR-FWK-01, 04. Mỗi loại mốc đã có khung Published để gán
 * cho mốc chưa; mốc không gán được khung thì không rời trạng thái Nháp được.
 */
export function FrameworkReadinessPanel() {
  // Mọi phiên bản của mọi mã: một chương trình có vài khung, 200 là dư.
  const frameworks = useFrameworks({ page: 1, pageSize: 200 });
  return (
    <Loaded query={frameworks} rows={4} messages={FWK_MESSAGES}>
      {({ items }) => (
        <div className="space-y-4">
          <p className="text-muted-foreground max-w-[60ch] text-sm">
            Mỗi loại mốc cần một khung đã công bố trước khi thêm mốc loại đó.
          </p>
          <ul
            className="record-scroll divide-border border-border divide-y border-y"
            aria-label="Khung theo loại mốc"
            tabIndex={0}
          >
            {byMilestoneType(items).map(({ type, published, drafts }) => (
              <li
                key={type}
                className="grid gap-x-4 gap-y-1 py-2.5 text-sm sm:grid-cols-[11rem_minmax(0,1fr)]"
              >
                <span className="text-muted-foreground">
                  {FRAMEWORK_MILESTONE_TYPE_LABEL[type]}
                </span>
                <span className="min-w-0">
                  {published ? (
                    <Link
                      to={ROUTES.pmFramework(published.id)}
                      className="figures font-medium underline-offset-2 hover:underline"
                    >
                      {published.code} v{published.version}
                    </Link>
                  ) : (
                    <Missing>Chưa có khung đã công bố</Missing>
                  )}
                  {drafts.map((d) => (
                    <span key={d.id} className="text-muted-foreground block text-xs">
                      Nháp:{' '}
                      <Link
                        to={ROUTES.pmFramework(d.id)}
                        className="figures text-foreground underline underline-offset-2 hover:no-underline"
                      >
                        {d.code} v{d.version}
                      </Link>{' '}
                      · <span className="figures">{d.claimCount}</span> nhận định
                    </span>
                  ))}
                </span>
              </li>
            ))}
          </ul>
          <PanelLink to={ROUTES.pmFrameworks}>Mở Khung đánh giá</PanelLink>
        </div>
      )}
    </Loaded>
  );
}
