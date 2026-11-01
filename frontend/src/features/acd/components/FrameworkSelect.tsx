import { Link } from 'react-router';

import { Field, Select } from '@/components/common/Field';
import { ROUTES } from '@/constants/routes';
import type { MilestoneType } from '@/types/auth';

import { usePublishedFrameworks } from '../api/acd-api';
import type { FrameworkOption } from '../types';

/**
 * Ô chọn khung đánh giá của một mốc: chỉ khung Published cùng loại mốc (FR-ACD-04). Khung mốc đang
 * dùng luôn có trong danh sách — kể cả khi nó không còn là bản mới nhất — để lưu form không vô
 * tình đổi khung.
 */
export function FrameworkSelect({
  milestoneType,
  current,
  required,
}: {
  milestoneType: MilestoneType;
  current?: FrameworkOption | null;
  required?: boolean;
}) {
  const frameworks = usePublishedFrameworks(milestoneType);
  const list = frameworks.data ?? [];
  const options = current && !list.some((f) => f.id === current.id) ? [current, ...list] : list;
  const none = frameworks.data !== undefined && options.length === 0;

  return (
    <Field
      label="Khung đánh giá"
      error={frameworks.error ? 'Không tải được danh sách khung đánh giá.' : undefined}
      hint={
        none ? (
          <>
            Chưa có khung Published nào cho loại mốc này.{' '}
            <Link
              to={ROUTES.pmFrameworks}
              className="text-foreground underline underline-offset-2 hover:no-underline"
            >
              Mở Khung đánh giá
            </Link>
          </>
        ) : (
          'Chỉ khung Published cùng loại mốc'
        )
      }
    >
      {(a) => (
        <Select {...a} name="frameworkId" required={required} defaultValue={current?.id ?? ''}>
          <option value="">{frameworks.isPending ? 'Đang tải…' : 'Chọn khung'}</option>
          {options.map((f) => (
            <option key={f.id} value={f.id}>
              {f.code} v{f.version} — {f.name}
            </option>
          ))}
        </Select>
      )}
    </Field>
  );
}
