import { Search, X } from 'lucide-react';
import type { FormEvent } from 'react';
import { useSearchParams } from 'react-router';

import { Field, Select } from '@/components/common/Field';
import { Page } from '@/components/common/Page';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { AUDIT_MAX_RANGE_DAYS } from '@/constants/limits';
import { formatDate } from '@/lib/format';
import { parsePageSize } from '@/lib/pagination';

import type { AuditQuery } from '../api/usr-api';
import { AuditLedger } from '../components/AuditLedger';
import { UserPicker } from '../components/UserPicker';
import { ACTION_LABEL, AUDIT_ENTITY_LABEL } from '../labels';

const DAY_MS = 86_400_000;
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
const validDay = (day: string) => {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(day)) return false;
  const timestamp = Date.parse(`${day}T00:00:00Z`);
  return Number.isFinite(timestamp) && new Date(timestamp).toISOString().slice(0, 10) === day;
};

/** SCR-13 · Audit log — FR-USR-03. Mỗi lần tra tối đa 31 ngày; mới nhất trước. */
export default function AuditPage() {
  const [params, setParams] = useSearchParams();
  const from = params.get('from') ?? vnDay(-6);
  const to = params.get('to') ?? vnDay();
  const days = (Date.parse(to) - Date.parse(from)) / DAY_MS + 1;
  const validDates = validDay(from) && validDay(to);
  const rangeError = !validDates
    ? 'Ngày không hợp lệ. Hãy chọn lại ngày bắt đầu và kết thúc.'
    : days < 1
      ? 'Ngày kết thúc phải sau ngày bắt đầu.'
      : days > AUDIT_MAX_RANGE_DAYS
        ? `Mỗi lần tra tối đa ${AUDIT_MAX_RANGE_DAYS} ngày — đang chọn ${days} ngày.`
        : undefined;
  const entityType = params.get('entityType') || undefined;
  const entityId = entityType ? params.get('entityId') || undefined : undefined;

  const query: AuditQuery = {
    fromAt: startOf(validDates ? from : vnDay(-6)),
    toAt: endOf(validDates ? to : vnDay()),
    action: params.get('action') || undefined,
    entityType,
    entityId,
    userId: Number(params.get('userId')) || undefined,
    page: Number(params.get('page')) || 1,
    pageSize: parsePageSize(params.get('pageSize')),
  };

  const apply = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const next = new URLSearchParams();
    for (const [key, value] of new FormData(e.currentTarget)) {
      if (typeof value === 'string' && value.trim()) next.set(key, value.trim());
    }
    // Id đối tượng chỉ có nghĩa với đúng loại đã bấm; đổi loại mà giữ id là lọc sang một đối tượng khác.
    if (next.get('entityType') !== (entityType ?? null)) next.delete('entityId');
    const size = params.get('pageSize');
    if (size) next.set('pageSize', size);
    setParams(next);
  };
  /** Đổi một vài khoá của bộ lọc, giữ phần còn lại; mọi thay đổi bộ lọc quay về trang 1. */
  const patch = (changes: Record<string, string | undefined>) => {
    const next = new URLSearchParams(params);
    for (const [key, value] of Object.entries(changes)) {
      if (value) next.set(key, value);
      else next.delete(key);
    }
    if (!('page' in changes)) next.delete('page');
    setParams(next);
  };
  const goPage = (page: number) => patch({ page: String(page) });
  const goPageSize = (pageSize: number) => patch({ pageSize: String(pageSize) });

  return (
    <Page
      className="usr-workspace"
      title="Audit log"
      description="Mọi thay đổi dữ liệu — ai, lúc nào, từ IP nào, giá trị cũ và mới. Không sửa hay xoá được."
    >
      <form
        key={params.toString()}
        onSubmit={apply}
        role="search"
        aria-label="Lọc audit log"
        className="usr-filter-panel"
      >
        <div className="grid grid-cols-1 items-start gap-4 sm:grid-cols-2 xl:grid-cols-4">
          <Field label="Từ ngày" error={rangeError}>
            {(a) => (
              <Input {...a} type="date" name="from" defaultValue={from} className="h-9" required />
            )}
          </Field>
          <Field label="Đến ngày">
            {(a) => (
              <Input {...a} type="date" name="to" defaultValue={to} className="h-9" required />
            )}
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
            label="Người thực hiện"
            hint="Hoặc bấm vào tên một người trong bảng."
            className="xl:col-span-2"
          >
            {(a) => <UserPicker {...a} name="userId" defaultUserId={query.userId} />}
          </Field>
        </div>
        <div className="usr-filter-actions">
          <Button type="submit" variant="outline" className="h-10 px-4">
            <Search aria-hidden="true" />
            Lọc
          </Button>
        </div>
        {entityId && <input type="hidden" name="entityId" value={entityId} />}
      </form>
      {entityId && entityType ? (
        <p className="pop-in mt-3 flex flex-wrap items-center gap-2 text-sm">
          <span className="text-muted-foreground">Chỉ xem lịch sử của</span>
          <span className="border-border inline-flex items-center gap-1 rounded-md border py-0.5 pr-1 pl-2">
            {AUDIT_ENTITY_LABEL[entityType] ?? entityType}{' '}
            <span className="figures text-muted-foreground">#{entityId}</span>
            <button
              type="button"
              onClick={() => patch({ entityId: undefined })}
              aria-label="Bỏ lọc theo đối tượng này"
              className="text-muted-foreground hover:text-foreground rounded p-0.5"
            >
              <X className="size-3.5" aria-hidden="true" />
            </button>
          </span>
        </p>
      ) : (
        <p className="text-muted-foreground mt-3 text-xs">
          Muốn xem lịch sử của một đối tượng cụ thể thì bấm vào nó trong bảng.
        </p>
      )}

      <Section
        id="audit-results"
        title="Thay đổi"
        aside={validDates ? `${formatDate(query.fromAt)} – ${formatDate(query.toAt)}` : undefined}
        className="mt-6"
      >
        {rangeError ? (
          <p className="text-muted-foreground text-sm">Chỉnh lại khoảng ngày để xem kết quả.</p>
        ) : (
          <AuditLedger
            params={query}
            caption="Thay đổi dữ liệu khớp bộ lọc"
            empty="Không có thay đổi nào khớp bộ lọc trong khoảng này."
            onPage={goPage}
            onPageSize={goPageSize}
            onPickEntity={(item) => patch({ entityType: item.entityType, entityId: item.entityId })}
            onPickUser={(user) => patch({ userId: String(user.id) })}
          />
        )}
      </Section>
    </Page>
  );
}
