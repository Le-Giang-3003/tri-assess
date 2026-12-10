import { StatusTag } from '@/components/common/DataList';

import { FRAMEWORK_STATUS_LABEL } from '../labels';
import type { FrameworkStatus } from '../types';

/** Published là trạng thái người xem cần biết ngay (chỉ đọc, gán được cho mốc) nên dùng mực đặc. */
export function FrameworkStatusTag({ status }: { status: FrameworkStatus }) {
  return (
    <StatusTag tone={status === 'Published' ? 'success' : status === 'Draft' ? 'warning' : 'neutral'}>
      {FRAMEWORK_STATUS_LABEL[status]}
    </StatusTag>
  );
}
