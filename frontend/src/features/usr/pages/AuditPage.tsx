import { Search } from 'lucide-react';
import type { FormEvent } from 'react';
import { useSearchParams } from 'react-router';

import { Field, Select } from '@/components/common/Field';
import { Page } from '@/components/common/Page';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { formatDate } from '@/lib/format';

import type { AuditQuery } from '../api/usr-api';
import { AuditLedger } from '../components/AuditLedger';
import { ACTION_LABEL, AUDIT_ENTITY_LABEL } from '../labels';

const DAY_MS = 86_400_000;
const MAX_DAYS = 31;
// docs/api/usr.md — chỉ 6 giá trị này lọc được; 3 giá trị còn lại chỉ xuất hiện trong kết quả.
const FILTERABLE_ACTIONS = [
  'Create',
  'Update',
  'Delete',
  'Login',
  'Export',
  'GitHubUsernameReleased',
];

/** Ngày lịch theo giờ Việt Nam (`YYYY-MM-DD`) — ô `date` không có múi giờ. */
function vnDay(offsetDays = 0) {
  return new Date(Date.now() + 7 * 3_600_000 + offsetDays * DAY_MS).toISOString().slice(0, 10);
}
const startOf = (day: string) => new Date(`${day}T00:00:00+07:00`).toISOString();
const endOf = (day: string) => new Date(`${day}T23:59:59.999+07:00`).toISOString();

/** SCR-13 · Audit log — FR-USR-03. Mỗi lần tra tối đa 31 ngày; mới nhất trước. */
export default function AuditPage() {
  const [params, setParams] = useSearchParams();
  const from = params.get('from') ?? vnDay(-6);
  const to = params.get('to') ?? vnDay();
  const days = (Date.parse(to) - Date.parse(from)) / DAY_MS + 1;
  const rangeError =
    days < 1
      ? 'Ngày kết thúc phải sau ngày bắt đầu.'
      : days > MAX_DAYS
        ? `Mỗi lần tra tối đa ${MAX_DAYS} ngày — đang chọn ${days} ngày.`
        : undefined;
  const entityType = params.get('entityType') || undefined;

  const query: AuditQuery = {
    fromAt: startOf(from),
    toAt: endOf(to),
    action: params.get('action') || undefined,
    entityType,
    entityId: entityType ? params.get('entityId') || undefined : undefined,
    userId: Number(params.get('userId')) || undefined,
    page: Number(params.get('page')) || 1,
    pageSize: 30,
  };

  const apply = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const next = new URLSearchParams();
    for (const [key, value] of new FormData(e.currentTarget)) {
      if (typeof value === 'string' && value.trim()) next.set(key, value.trim());
    }
    setParams(next);
  };
  const goPage = (page: number) => {
    const next = new URLSearchParams(params);
    next.set('page', String(page));
    setParams(next);
  };

  return (
    <Page
      title="Audit log"
      description="Mọi thay đổi dữ liệu — ai, lúc nào, từ IP nào, giá trị cũ và mới. Không sửa hay xoá được."
    >
      <form
        key={params.toString()}
        onSubmit={apply}
        role="search"
        aria-label="Lọc audit log"
        className="grid grid-cols-1 gap-3 sm:grid-cols-3 xl:grid-cols-6 xl:items-start"
      >
        <Field label="Từ ngày" error={rangeError}>
          {(a) => (
            <Input {...a} type="date" name="from" defaultValue={from} className="h-9" required />
          )}
        </Field>
        <Field label="Đến ngày">
          {(a) => <Input {...a} type="date" name="to" defaultValue={to} className="h-9" required />}
        </Field>
        <Field label="Hành động">
          {(a) => (
            <Select {...a} name="action" defaultValue={query.action ?? ''}>
              <option value="">Mọi hành động</option>
              {FILTERABLE_ACTIONS.map((action) => (
                <option key={action} value={action}>
                  {ACTION_LABEL[action]}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Loại đối tượng">
          {(a) => (
            <Select {...a} name="entityType" defaultValue={entityType ?? ''}>
              <option value="">Mọi loại</option>
              {/* Link cũ có thể mang loại chưa có tên đọc được; giữ nó để bộ lọc không âm thầm đổi nghĩa. */}
              {entityType && !(entityType in AUDIT_ENTITY_LABEL) && (
                <option value={entityType}>{entityType}</option>
              )}
              {Object.entries(AUDIT_ENTITY_LABEL).map(([type, label]) => (
                <option key={type} value={type}>
                  {label}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field
          label="Số đối tượng"
          hint="Số sau dấu # trong bảng, ví dụ 17. Cần chọn loại đối tượng. Khoá kép viết 17|2."
        >
          {(a) => (
            <Input
              {...a}
              name="entityId"
              defaultValue={query.entityId}
              spellCheck={false}
              className="h-9"
            />
          )}
        </Field>
        <Field
          label="Người thực hiện"
          hint="Số cuối trong địa chỉ trang người đó, ví dụ /admin/users/17 thì nhập 17."
        >
          {(a) => (
            <Input
              {...a}
              type="number"
              min={1}
              name="userId"
              defaultValue={query.userId}
              className="figures h-9"
            />
          )}
        </Field>
        <Button type="submit" variant="outline" className="h-9 justify-self-start px-3">
          <Search aria-hidden="true" />
          Lọc
        </Button>
      </form>

      <Section
        id="audit-results"
        title="Thay đổi"
        aside={`${formatDate(query.fromAt)} – ${formatDate(query.toAt)}`}
        className="mt-10"
      >
        {rangeError ? (
          <p className="text-muted-foreground text-sm">Chỉnh lại khoảng ngày để xem kết quả.</p>
        ) : (
          <AuditLedger
            params={query}
            caption="Thay đổi dữ liệu khớp bộ lọc"
            empty="Không có thay đổi nào khớp bộ lọc trong khoảng này."
            fieldLimit={20}
            onPage={goPage}
          />
        )}
      </Section>
    </Page>
  );
}
