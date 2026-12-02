import { Search } from 'lucide-react';
import { type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router';

import { Missing, StatusTag } from '@/components/common/DataList';
import { Field, Select } from '@/components/common/Field';
import { Loaded, Page } from '@/components/common/Page';
import { Pager } from '@/components/common/Pager';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROLE_LABEL } from '@/constants/roles';
import { ROUTES } from '@/constants/routes';
import { formatShortDateTime } from '@/lib/format';
import { parsePageSize } from '@/lib/pagination';

import { ACCOUNT_ROLES, type UserQuery, useUsers } from '../api/usr-api';
import type { UserListItem } from '../types';

const SORTS: Array<[string, string]> = [
  ['email', 'Email A → Z'],
  ['fullName', 'Họ tên A → Z'],
  ['-lastLoginAt', 'Đăng nhập gần nhất'],
  ['lastLoginAt', 'Chưa đăng nhập trước'],
  ['-createdAt', 'Mới import trước'],
];

/** Bộ lọc sống trên URL: quay lại từ SCR-11 vẫn giữ đúng chỗ đang tra. */
function readQuery(params: URLSearchParams): UserQuery {
  const active = params.get('isActive');
  const role = ACCOUNT_ROLES.find((value) => value === params.get('role'));
  const sort = SORTS.find(([value]) => value === params.get('sort'))?.[0];
  const page = Number(params.get('page'));
  return {
    q: params.get('q') || undefined,
    role,
    isActive: active === 'true' ? true : active === 'false' ? false : undefined,
    gitHubUsername: params.get('gitHubUsername') || undefined,
    sort,
    page: Number.isSafeInteger(page) && page > 0 ? page : 1,
    pageSize: parsePageSize(params.get('pageSize')),
  };
}

function codes(user: UserListItem) {
  const list = [user.studentCode, user.lecturerCode].filter(Boolean);
  return list.length ? list.join(' · ') : null;
}

function LastLogin({ value }: { value: string | null }) {
  return value ? (
    <span className="figures">{formatShortDateTime(value)}</span>
  ) : (
    <Missing>Chưa đăng nhập</Missing>
  );
}

/** SCR-10 · Người dùng & role — FR-USR-01, FR-USR-04. Chỉ tra cứu; thao tác nằm ở SCR-11. */
export default function UsersPage() {
  const [params, setParams] = useSearchParams();
  const query = readQuery(params);
  const users = useUsers(query);

  const apply = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const next = new URLSearchParams();
    for (const [key, value] of new FormData(e.currentTarget)) {
      if (typeof value === 'string' && value.trim()) next.set(key, value.trim());
    }
    // Lọc lại thì về trang 1 nhưng giữ số dòng người dùng đã chọn.
    const size = params.get('pageSize');
    if (size) next.set('pageSize', size);
    setParams(next);
  };
  const goPage = (page: number) => {
    const next = new URLSearchParams(params);
    next.set('page', String(page));
    setParams(next);
  };
  const goPageSize = (pageSize: number) => {
    const next = new URLSearchParams(params);
    next.set('pageSize', String(pageSize));
    next.delete('page');
    setParams(next);
  };

  return (
    <Page
      className="usr-workspace"
      title="Người dùng & role"
      description="Tài khoản đến từ import, không tự đăng ký."
    >
      <form
        key={params.toString()}
        onSubmit={apply}
        role="search"
        aria-label="Lọc người dùng"
        className="usr-filter-panel"
      >
        <div className="grid grid-cols-1 items-start gap-4 sm:grid-cols-2 xl:grid-cols-5">
          <Field label="Tìm" className="sm:col-span-2">
            {(a) => (
              <Input
                {...a}
                name="q"
                defaultValue={query.q}
                maxLength={100}
                placeholder="Email, họ tên, mã SV hoặc mã GV"
                className="h-9"
              />
            )}
          </Field>
          <Field label="Role">
            {(a) => (
              <Select {...a} name="role" defaultValue={query.role ?? ''}>
                <option value="">Mọi role</option>
                {ACCOUNT_ROLES.map((r) => (
                  <option key={r} value={r}>
                    {ROLE_LABEL[r]}
                  </option>
                ))}
              </Select>
            )}
          </Field>
          <Field label="Trạng thái">
            {(a) => (
              <Select
                {...a}
                name="isActive"
                defaultValue={query.isActive === undefined ? '' : String(query.isActive)}
              >
                <option value="">Cả hai</option>
                <option value="true">Đang hoạt động</option>
                <option value="false">Đã vô hiệu hoá</option>
              </Select>
            )}
          </Field>
          <Field label="Sắp xếp">
            {(a) => (
              <Select {...a} name="sort" defaultValue={query.sort ?? 'email'}>
                {SORTS.map(([value, label]) => (
                  <option key={value} value={value}>
                    {label}
                  </option>
                ))}
              </Select>
            )}
          </Field>
        </div>
        <details className="usr-advanced" open={query.gitHubUsername ? true : undefined}>
          <summary>Tra cứu GitHub username</summary>
          <Field
            label="Ai đang giữ GitHub username"
            hint="Khớp chính xác — dùng khi sinh viên báo username của mình bị chiếm"
            className="mt-4 max-w-xl"
          >
            {(a) => (
              <Input
                {...a}
                name="gitHubUsername"
                defaultValue={query.gitHubUsername}
                spellCheck={false}
                className="h-9"
              />
            )}
          </Field>
        </details>
        <div className="usr-filter-actions">
          <Button type="submit" variant="outline" className="h-10 px-4">
            <Search aria-hidden="true" />
            Lọc
          </Button>
          {params.size > 0 && (
            <Button type="button" variant="ghost" className="h-10" onClick={() => setParams({})}>
              Xóa bộ lọc và về trang đầu
            </Button>
          )}
        </div>
      </form>

      <div className="usr-results mt-6">
        <Loaded query={users} rows={8}>
          {({ items, pagination }) =>
            items.length === 0 ? (
              <p className="text-muted-foreground border-border border-t py-6 text-sm">
                Không có tài khoản nào khớp bộ lọc.
              </p>
            ) : (
              <>
                <div className="usr-results-heading">
                  <h2>Danh sách tài khoản</h2>
                  <span className="figures">{pagination.totalItems} tài khoản khớp bộ lọc</span>
                </div>
                {/* Dưới sm: danh sách hai tầng — bảng sáu cột không vừa 360px (NFR-16). */}
                <ul
                  className="record-scroll divide-border border-border divide-y border-y sm:hidden"
                  aria-label="Danh sách tài khoản khớp bộ lọc"
                  tabIndex={0}
                >
                  {items.map((u) => (
                    <li key={u.id} className="space-y-1 py-2.5 text-sm">
                      <Link
                        to={ROUTES.adminUser(u.id)}
                        state={{ usersSearch: params.toString() }}
                        className="block font-medium underline-offset-2 hover:underline"
                      >
                        {u.fullName}
                      </Link>
                      <p className="text-muted-foreground text-xs wrap-anywhere">{u.email}</p>
                      <p className="flex flex-wrap items-center gap-2 text-xs">
                        {u.roles.map((r) => ROLE_LABEL[r]).join(', ') || (
                          <Missing>Chưa có role</Missing>
                        )}
                        {!u.isActive && <StatusTag>Vô hiệu hoá</StatusTag>}
                      </p>
                      <p className="text-xs">
                        <LastLogin value={u.lastLoginAt} />
                      </p>
                    </li>
                  ))}
                </ul>
                <div
                  className="record-scroll relative -mx-4 hidden px-4 sm:block"
                  role="region"
                  aria-label="Bảng tài khoản, cuộn để xem đầy đủ"
                  tabIndex={0}
                >
                  <table className="ledger min-w-[760px]">
                    <caption className="sr-only">Người dùng khớp bộ lọc</caption>
                    <thead>
                      <tr className="border-border text-muted-foreground border-b text-left text-xs">
                        <th scope="col" className="w-[36%]">
                          Người dùng
                        </th>
                        <th scope="col">Role</th>
                        <th scope="col">Mã</th>
                        <th scope="col">GitHub</th>
                        <th scope="col">Trạng thái</th>
                        <th scope="col">Đăng nhập gần nhất</th>
                      </tr>
                    </thead>
                    <tbody>
                      {items.map((u) => (
                        <tr
                          key={u.id}
                          className="border-border hover:bg-accent/60 border-b align-top"
                        >
                          <td className="max-w-0">
                            <Link
                              to={ROUTES.adminUser(u.id)}
                              state={{ usersSearch: params.toString() }}
                              className="usr-person-link font-medium underline-offset-2 hover:underline"
                            >
                              <span className="usr-person-mark" aria-hidden="true">
                                {u.fullName.trim().charAt(0) || '?'}
                              </span>
                              <span className="min-w-0 wrap-anywhere">{u.fullName}</span>
                            </Link>
                            <span className="text-muted-foreground mt-1 block pl-11 text-[13px] wrap-anywhere">
                              {u.email}
                            </span>
                          </td>
                          <td>
                            {u.roles.length > 0 ? (
                              <div className="flex flex-wrap gap-1.5">
                                {u.roles.map((r) => (
                                  <span key={r} className="usr-role-chip">
                                    {ROLE_LABEL[r]}
                                  </span>
                                ))}
                              </div>
                            ) : (
                              <Missing>Chưa có</Missing>
                            )}
                          </td>
                          <td className="figures whitespace-nowrap">
                            {codes(u) ?? <Missing>—</Missing>}
                          </td>
                          <td className="figures max-w-[12rem] wrap-anywhere">
                            {u.gitHubUsername ?? <Missing>—</Missing>}
                          </td>
                          <td>{u.isActive ? 'Hoạt động' : <StatusTag>Vô hiệu hoá</StatusTag>}</td>
                          <td className="whitespace-nowrap">
                            <LastLogin value={u.lastLoginAt} />
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                <Pager pagination={pagination} onPage={goPage} onPageSize={goPageSize} />
              </>
            )
          }
        </Loaded>
      </div>
    </Page>
  );
}
