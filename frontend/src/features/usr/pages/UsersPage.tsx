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
import type { AccountRole } from '@/types/auth';

import { ACCOUNT_ROLES, type UserQuery, useUsers } from '../api/usr-api';
import type { UserListItem } from '../types';

const PAGE_SIZE = 25;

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
  return {
    q: params.get('q') || undefined,
    role: (params.get('role') as AccountRole | null) || undefined,
    isActive: active === null ? undefined : active === 'true',
    gitHubUsername: params.get('gitHubUsername') || undefined,
    sort: params.get('sort') || undefined,
    page: Number(params.get('page')) || 1,
    pageSize: PAGE_SIZE,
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
    setParams(next);
  };
  const goPage = (page: number) => {
    const next = new URLSearchParams(params);
    next.set('page', String(page));
    setParams(next);
  };

  return (
    <Page
      title="Người dùng & role"
      description="Tài khoản đến từ import, không tự đăng ký. Mở một người để cấp Admin / Program Manager, vô hiệu hoá, hoặc gỡ GitHub username bị chiếm."
    >
      <form
        key={params.toString()}
        onSubmit={apply}
        role="search"
        aria-label="Lọc người dùng"
        className="grid grid-cols-1 gap-3 sm:grid-cols-3 xl:grid-cols-[minmax(0,2fr)_repeat(2,minmax(0,1fr))_minmax(0,1.5fr)_auto] xl:items-end"
      >
        <Field label="Tìm" className="sm:col-span-3 xl:col-span-1">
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
        <Button type="submit" variant="outline" className="h-9 px-3 sm:col-span-3 sm:justify-self-start xl:col-span-1">
          <Search aria-hidden="true" />
          Lọc
        </Button>
        <Field
          label="Ai đang giữ GitHub username"
          hint="Khớp chính xác — dùng khi sinh viên báo username của mình bị chiếm"
          className="sm:col-span-3 xl:col-span-2"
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
      </form>

      <div className="mt-8">
        <Loaded query={users} rows={8}>
          {({ items, pagination }) =>
            items.length === 0 ? (
              <p className="text-muted-foreground border-border border-t py-6 text-sm">
                Không có tài khoản nào khớp bộ lọc.
              </p>
            ) : (
              <>
                {/* Dưới sm: danh sách hai tầng — bảng sáu cột không vừa 360px (NFR-16). */}
                <ul className="divide-border border-border divide-y border-y sm:hidden">
                  {items.map((u) => (
                    <li key={u.id} className="space-y-1 py-2.5 text-sm">
                      <Link
                        to={ROUTES.adminUser(u.id)}
                        className="block font-medium underline-offset-2 hover:underline"
                      >
                        {u.fullName}
                      </Link>
                      <p className="text-muted-foreground truncate text-xs">{u.email}</p>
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
                <div className="-mx-4 hidden overflow-x-auto px-4 sm:block">
                  <table className="w-full min-w-[760px] text-sm">
                    <caption className="sr-only">Người dùng khớp bộ lọc</caption>
                    <thead>
                      <tr className="border-border text-muted-foreground border-b text-left text-xs">
                        <th scope="col" className="w-[30%] py-2 pr-3 font-medium">
                          Người dùng
                        </th>
                        <th scope="col" className="px-3 py-2 font-medium">
                          Role
                        </th>
                        <th scope="col" className="px-3 py-2 font-medium">
                          Mã
                        </th>
                        <th scope="col" className="px-3 py-2 font-medium">
                          GitHub
                        </th>
                        <th scope="col" className="px-3 py-2 font-medium">
                          Trạng thái
                        </th>
                        <th scope="col" className="py-2 pl-3 font-medium">
                          Đăng nhập gần nhất
                        </th>
                      </tr>
                    </thead>
                    <tbody>
                      {items.map((u) => (
                        <tr
                          key={u.id}
                          className="border-border hover:bg-accent/60 border-b align-top"
                        >
                          <td className="max-w-0 py-2.5 pr-3">
                            <Link
                              to={ROUTES.adminUser(u.id)}
                              className="block truncate font-medium underline-offset-2 hover:underline"
                            >
                              {u.fullName}
                            </Link>
                            <span className="text-muted-foreground block truncate text-xs">
                              {u.email}
                            </span>
                          </td>
                          <td className="px-3 py-2.5">
                            {u.roles.map((r) => ROLE_LABEL[r]).join(', ') || (
                              <Missing>Chưa có</Missing>
                            )}
                          </td>
                          <td className="figures px-3 py-2.5 whitespace-nowrap">
                            {codes(u) ?? <Missing>—</Missing>}
                          </td>
                          <td className="figures max-w-[12rem] truncate px-3 py-2.5">
                            {u.gitHubUsername ?? <Missing>—</Missing>}
                          </td>
                          <td className="px-3 py-2.5">
                            {u.isActive ? 'Hoạt động' : <StatusTag>Vô hiệu hoá</StatusTag>}
                          </td>
                          <td className="py-2.5 pl-3 whitespace-nowrap">
                            <LastLogin value={u.lastLoginAt} />
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                <Pager pagination={pagination} onPage={goPage} />
              </>
            )
          }
        </Loaded>
      </div>
    </Page>
  );
}
