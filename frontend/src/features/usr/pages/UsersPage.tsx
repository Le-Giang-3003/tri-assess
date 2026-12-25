import { Search, UserPlus } from 'lucide-react';
import { type FormEvent, useEffect, useRef, useState } from 'react';
import { Link, useBeforeUnload, useBlocker, useNavigate, useSearchParams } from 'react-router';

import { ActiveTag, Missing } from '@/components/common/DataList';
import { Field, Select } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded, Page } from '@/components/common/Page';
import { Pager } from '@/components/common/Pager';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROLE_LABEL } from '@/constants/roles';
import { ROUTES } from '@/constants/routes';
import { useMediaQuery } from '@/hooks/useMediaQuery';
import { formatShortDateTime } from '@/lib/format';
import { parsePageSize } from '@/lib/pagination';

import { ACCOUNT_ROLES, useCreateUser, type UserQuery, useUsers } from '../api/usr-api';
import type { CreateUserBody, UserListItem } from '../types';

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

const CREATE_MESSAGES = {
  USER_EMAIL_TAKEN:
    'Email này đã có tài khoản. Tra ở bảng dưới rồi cấp role cho tài khoản đó thay vì tạo mới.',
  LECTURER_CODE_TAKEN: 'Mã giảng viên này đã thuộc một tài khoản khác.',
  PROGRAM_MANAGER_REQUIRES_LECTURER:
    'Program Manager phải là giảng viên — khai mã giảng viên ở dưới để tạo kèm hồ sơ.',
};

/**
 * SCR-10 · Form tạo tay một tài khoản vận hành — FR-USR-01, ngoại lệ hẹp của BR-06.
 * Chỉ Admin và Program Manager; Giảng viên và Sinh viên vẫn chỉ đến từ import.
 *
 * Còn field đã gõ mà chưa lưu thì mọi đường ra đều phải xác nhận: điều hướng trong app do
 * `useBlocker` chặn, đóng hoặc tải lại tab do `useBeforeUnload`, và nút Huỷ do `InlineConfirm`.
 */
function CreateUser({ onClose }: { onClose: () => void }) {
  const create = useCreateUser();
  const navigate = useNavigate();
  // Ref là nguồn đúng cho blocker — nó phải đọc được giá trị NGAY tại lúc điều hướng, kể cả khi
  // lệnh điều hướng chạy cùng tick với lúc form vừa lưu xong. State chỉ để đổi hình nút Huỷ.
  const dirtyRef = useRef(false);
  const [dirty, setDirty] = useState(false);
  const markDirty = () => {
    dirtyRef.current = true;
    setDirty(true);
  };

  const blocker = useBlocker(() => dirtyRef.current);
  useBeforeUnload((e) => {
    if (dirtyRef.current) e.preventDefault();
  });
  const blockedRef = useRef<HTMLParagraphElement>(null);
  useEffect(() => {
    if (blocker.state === 'blocked') blockedRef.current?.focus();
  }, [blocker.state]);

  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const form = new FormData(e.currentTarget);
    const text = (name: string) => {
      const value = form.get(name);
      return typeof value === 'string' && value.trim() ? value.trim() : undefined;
    };

    void create
      .mutateAsync({
        email: text('email') ?? '',
        fullName: text('fullName') ?? '',
        password: text('password'),
        role: text('role') as CreateUserBody['role'],
        lecturerCode: text('lecturerCode'),
        department: text('department'),
      })
      .then(
        (user) => {
          // Đã lưu nên không còn gì để mất: hạ cờ TRƯỚC khi điều hướng, nếu không blocker sẽ
          // chặn chính cú chuyển sang trang chi tiết của tài khoản vừa tạo.
          dirtyRef.current = false;
          void navigate(ROUTES.adminUser(user.id));
        },
        () => undefined,
      );
  };

  return (
    <form
      onSubmit={submit}
      onChange={markDirty}
      aria-label="Tạo tài khoản"
      className="border-border space-y-4 rounded-md border p-4"
    >
      <p className="text-sm font-medium">Tài khoản mới</p>
      <p className="text-muted-foreground max-w-[70ch] text-sm">
        Chỉ dùng cho tài khoản vận hành. Giảng viên và sinh viên đến từ import danh sách của kỳ.
      </p>

      <div className="grid grid-cols-1 items-start gap-4 sm:grid-cols-2">
        <Field label="Email" hint="Email Google của trường, dùng để đăng nhập.">
          {(a) => (
            <Input {...a} name="email" type="email" required maxLength={256} className="h-9" />
          )}
        </Field>
        <Field label="Họ tên">
          {(a) => <Input {...a} name="fullName" required maxLength={150} className="h-9" />}
        </Field>
        <Field
          label="Role"
          hint="Để trống thì tài khoản chưa dùng được; cấp role sau ở trang chi tiết."
        >
          {(a) => (
            <Select {...a} name="role" defaultValue="">
              <option value="">Chưa cấp role</option>
              <option value="Admin">{ROLE_LABEL.Admin}</option>
              <option value="ProgramManager">{ROLE_LABEL.ProgramManager}</option>
            </Select>
          )}
        </Field>
        <Field
          label="Mật khẩu"
          hint="Để trống thì tài khoản chỉ đăng nhập bằng Google. Khai thì tối thiểu 10 ký tự, có cả chữ và số."
        >
          {(a) => (
            <Input
              {...a}
              name="password"
              type="password"
              autoComplete="new-password"
              className="h-9"
            />
          )}
        </Field>
        <Field
          label="Mã giảng viên"
          hint="Bắt buộc khi chọn Program Manager — nó tạo kèm hồ sơ giảng viên."
        >
          {(a) => <Input {...a} name="lecturerCode" maxLength={20} className="h-9" />}
        </Field>
        <Field label="Bộ môn">
          {(a) => <Input {...a} name="department" maxLength={100} className="h-9" />}
        </Field>
      </div>

      {create.error && <ProblemNotice flash error={create.error} messages={CREATE_MESSAGES} />}

      {blocker.state === 'blocked' && (
        <div
          role="group"
          aria-label="Thay đổi chưa lưu"
          className="border-border bg-muted/40 space-y-3 rounded-md border px-3 py-3"
        >
          <p ref={blockedRef} tabIndex={-1} className="max-w-[64ch] text-sm outline-none">
            Form tạo tài khoản còn dữ liệu chưa lưu. Đi tiếp sẽ bỏ những gì đã gõ.
          </p>
          <div className="flex flex-wrap gap-2">
            <Button type="button" variant="destructive" onClick={() => blocker.proceed()}>
              Bỏ và đi tiếp
            </Button>
            <Button type="button" variant="outline" onClick={() => blocker.reset()}>
              Ở lại form
            </Button>
          </div>
        </div>
      )}

      <div className="flex flex-wrap gap-2">
        <Button variant="create" type="submit" disabled={create.isPending}>
          Tạo tài khoản
        </Button>
        {dirty ? (
          <InlineConfirm
            variant="outline"
            label="Huỷ"
            confirmLabel="Bỏ và đóng form"
            consequence="Form còn dữ liệu chưa lưu. Đóng bây giờ sẽ bỏ những gì đã gõ."
            onConfirm={() => {
              dirtyRef.current = false;
              onClose();
            }}
          />
        ) : (
          <Button type="button" variant="outline" onClick={onClose}>
            Huỷ
          </Button>
        )}
      </div>
    </form>
  );
}

function LastLogin({ value }: { value: string | null }) {
  return value ? (
    <span className="figures">{formatShortDateTime(value)}</span>
  ) : (
    <Missing>Chưa đăng nhập</Missing>
  );
}

/**
 * SCR-10 · Người dùng & role — FR-USR-01, FR-USR-04. Chỉ tra cứu; thao tác nằm ở SCR-11.
 * Không có `POST /users` (BR-06: không tự đăng ký), nên "Thêm người dùng" dẫn sang import (SCR-20).
 */
export default function UsersPage() {
  const [params, setParams] = useSearchParams();
  const wide = useMediaQuery('(min-width: 1280px)');
  const query = readQuery(params);
  const users = useUsers(query);
  const [creating, setCreating] = useState(false);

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
      actions={
        !creating && (
          <Button type="button" variant="create" onClick={() => setCreating(true)}>
            <UserPlus aria-hidden="true" />
            Thêm người dùng
          </Button>
        )
      }
    >
      {creating && (
        <div className="mb-10 max-w-3xl">
          <CreateUser onClose={() => setCreating(false)} />
        </div>
      )}
      <form
        key={params.toString()}
        onSubmit={apply}
        role="search"
        aria-label="Lọc người dùng"
        className="usr-filter-panel"
      >
        <div className="grid gap-3 xl:grid-cols-[minmax(0,2fr)_minmax(0,3fr)] xl:items-start xl:gap-4">
          <div className="grid grid-cols-[minmax(0,1fr)_auto] items-end gap-2">
            <Field label="Tìm">
              {(a) => (
                <Input
                  {...a}
                  name="q"
                  defaultValue={query.q}
                  maxLength={100}
                  placeholder="Email, tên hoặc mã"
                  className="h-9"
                />
              )}
            </Field>
            <Button type="submit" variant="outline" className="h-11 px-4 xl:h-10">
              <Search aria-hidden="true" />
              Lọc
            </Button>
          </div>
          <details
            open={wide || undefined}
            className="border-border min-w-0 border-t pt-2 xl:border-0 xl:pt-0"
          >
            <summary className="cursor-pointer py-3 text-sm font-medium xl:hidden">
              Bộ lọc mở rộng
              {(query.role ||
                query.isActive !== undefined ||
                query.gitHubUsername ||
                (query.sort && query.sort !== 'email')) && (
                <span className="text-muted-foreground ml-2 text-xs">Đang áp dụng</span>
              )}
            </summary>
            <div className="grid gap-3 pt-3 sm:grid-cols-3 xl:pt-0">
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
          </details>
        </div>
        {params.size > 0 && (
          <div className="usr-filter-actions">
            <Button type="button" variant="ghost" className="h-10" onClick={() => setParams({})}>
              Xóa bộ lọc và về trang đầu
            </Button>
          </div>
        )}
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
                        <ActiveTag active={u.isActive} />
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
                                  <span key={r} className="usr-role-chip" data-role={r}>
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
                          <td>
                            <ActiveTag active={u.isActive} />
                          </td>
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
