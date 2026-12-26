import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { apiDownload, apiPaged, apiRequest, apiWithPagination } from '@/lib/api-client';
import { useSession } from '@/stores/session';
import type { AccountRole } from '@/types/auth';

import { isRoutine } from '../audit-routine';
import type {
  AuditLogItem,
  CreateUserBody,
  CurrentPrivacyNotice,
  PermissionConflict,
  PermissionConflictQuery,
  PermissionReportExport,
  PrivacyNoticeAcknowledgement,
  PrivacyNoticeAcknowledgementList,
  PrivacyNoticeVersionDetail,
  PrivacyNoticeVersionSummary,
  StartPermissionReportRequest,
  SystemSetting,
  UpdateUserBody,
  UserActivation,
  UserDetail,
  UserListItem,
  UserPasswordReset,
  UserRoles,
} from '../types';

export interface UserQuery {
  q?: string;
  role?: AccountRole;
  isActive?: boolean;
  gitHubUsername?: string;
  sort?: string;
  page?: number;
  pageSize?: number;
}

export interface AuditQuery {
  fromAt: string;
  toAt: string;
  userId?: number;
  entityType?: string;
  entityId?: string;
  action?: string;
  page?: number;
  pageSize?: number;
}

export interface AckQuery {
  version?: number;
  acknowledged?: boolean;
  role?: AccountRole;
  q?: string;
  page?: number;
  pageSize?: number;
}

export const usrKeys = {
  accountCounts: ['usr', 'account-counts'] as const,
  users: (params: UserQuery) => ['usr', 'users', params] as const,
  user: (id: number) => ['usr', 'users', id] as const,
  audit: (params: AuditQuery) => ['usr', 'audit', params] as const,
  noticeVersions: ['usr', 'privacy-notice', 'versions'] as const,
  noticeVersion: (version: number) => ['usr', 'privacy-notice', 'versions', version] as const,
  noticeAcks: (params: AckQuery) => ['usr', 'privacy-notice', 'acks', params] as const,
  noticeCurrent: ['usr', 'privacy-notice', 'current'] as const,
};

export const ACCOUNT_ROLES: AccountRole[] = ['Admin', 'ProgramManager', 'Lecturer', 'Student'];

/** Đếm số tài khoản khớp một bộ lọc của `GET /users` — đọc `totalItems`, không tải danh sách. */
async function countUsers(filter: { role?: AccountRole; isActive?: boolean }): Promise<number> {
  const page = await apiPaged<UserListItem>('/users', { ...filter, page: 1, pageSize: 1 });
  return page.pagination.totalItems;
}

// shortcut: API không lọc được "chưa đăng nhập", nên đếm null trên trang đầu khi sắp theo
// lastLoginAt (SQL Server xếp null trước) — trần 200; thêm bộ lọc ở backend khi cần số chính xác.
const NEVER_SIGNED_IN_SCAN = 200;

export interface AccountCounts {
  total: number;
  inactive: number;
  byRole: Record<AccountRole, { total: number; inactive: number }>;
  neverSignedIn: { count: number; capped: boolean };
}

/** Số liệu tài khoản của Admin dashboard — FR-USR-01. */
export function useAccountCounts() {
  return useQuery({
    queryKey: usrKeys.accountCounts,
    queryFn: async (): Promise<AccountCounts> => {
      const [total, inactive, roleTotals, roleInactive, oldest] = await Promise.all([
        countUsers({}),
        countUsers({ isActive: false }),
        Promise.all(ACCOUNT_ROLES.map((role) => countUsers({ role }))),
        Promise.all(ACCOUNT_ROLES.map((role) => countUsers({ role, isActive: false }))),
        apiPaged<UserListItem>('/users', {
          sort: 'lastLoginAt',
          isActive: true,
          page: 1,
          pageSize: NEVER_SIGNED_IN_SCAN,
        }),
      ]);
      const neverSignedIn = oldest.items.filter((u) => u.lastLoginAt === null).length;
      return {
        total,
        inactive,
        byRole: Object.fromEntries(
          ACCOUNT_ROLES.map((role, i) => [
            role,
            { total: roleTotals[i] ?? 0, inactive: roleInactive[i] ?? 0 },
          ]),
        ) as AccountCounts['byRole'],
        neverSignedIn: {
          count: neverSignedIn,
          capped:
            neverSignedIn === NEVER_SIGNED_IN_SCAN && oldest.pagination.totalItems > neverSignedIn,
        },
      };
    },
  });
}

/** Nhật ký thay đổi — FR-USR-03. API bắt buộc khoảng thời gian (tối đa 31 ngày), mới nhất trước. */
export function useAuditLogs(params: AuditQuery, enabled = true) {
  return useQuery({
    queryKey: usrKeys.audit(params),
    queryFn: () => apiPaged<AuditLogItem>('/audit-logs', params),
    placeholderData: (previous) => previous,
    enabled,
  });
}

const CHANGE_SCAN_PAGE = 100;
const CHANGE_SCAN_MAX_PAGES = 5;

/**
 * `limit` thay đổi dữ liệu gần nhất, bỏ đăng nhập và cập nhật đi kèm (`isRoutine`). Lọc ở trình
 * duyệt vì API chưa lọc ngược theo action, nên quét thêm trang tới khi đủ — tối đa 500 bản ghi;
 * `complete = false` nghĩa là còn bản ghi cũ hơn chưa quét, câu rỗng phải nói đúng phạm vi đó.
 */
export function useAuditChanges(params: AuditQuery, limit: number, enabled = true) {
  return useQuery({
    queryKey: [...usrKeys.audit(params), 'changes', limit],
    queryFn: async () => {
      const kept: AuditLogItem[] = [];
      let scanned = 0;
      let page = 1;
      let totalPages: number;
      // Tuần tự có chủ ý: trang sau chỉ cần khi trang trước chưa đủ dòng — gọi song song là phí.
      do {
        const r = await apiPaged<AuditLogItem>('/audit-logs', {
          ...params,
          page,
          pageSize: CHANGE_SCAN_PAGE,
        });
        scanned += r.items.length;
        totalPages = r.pagination.totalPages;
        kept.push(...r.items.filter((i) => !isRoutine(i)));
        page += 1;
      } while (kept.length < limit && page <= totalPages && page <= CHANGE_SCAN_MAX_PAGES);
      return {
        items: kept.slice(0, limit),
        scanned,
        hidden: scanned - kept.length,
        complete: page > totalPages,
      };
    },
    enabled,
  });
}

/** Các phiên bản thông báo xử lý dữ liệu — FR-USR-05 phía Admin. */
export function usePrivacyNoticeVersions() {
  return useQuery({
    queryKey: usrKeys.noticeVersions,
    queryFn: () =>
      apiRequest<PrivacyNoticeVersionSummary[]>({ method: 'GET', url: '/privacy-notice/versions' }),
  });
}

/** Ai đã / chưa xác nhận một phiên bản (mặc định: chưa xác nhận bản hiện hành = đang bị chặn, BR-38). */
const FIRST_ACK_PAGE: AckQuery = { page: 1, pageSize: 5 };

export function usePrivacyNoticeAcknowledgements(params: AckQuery = FIRST_ACK_PAGE) {
  return useQuery({
    queryKey: usrKeys.noticeAcks(params),
    queryFn: () =>
      apiWithPagination<PrivacyNoticeAcknowledgementList>(
        '/privacy-notice/acknowledgements',
        params,
      ),
    placeholderData: (previous) => previous,
  });
}

/** SCR-02: thông báo hiện hành của chính người dùng. */
export function useCurrentPrivacyNotice() {
  return useQuery({
    queryKey: usrKeys.noticeCurrent,
    queryFn: () =>
      apiRequest<CurrentPrivacyNotice>({ method: 'GET', url: '/privacy-notice/current' }),
  });
}

/** SCR-02: xác nhận một phiên bản; xác nhận bản hiện hành thì bỏ màn chặn ngay trên phiên. */
export function useAcknowledgePrivacyNotice() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: { version: number; researchConsent: boolean }) =>
      apiRequest<PrivacyNoticeAcknowledgement>({
        method: 'POST',
        url: '/privacy-notice/acknowledge',
        data: body,
      }),
    onSuccess: async () => {
      const notice = await queryClient.fetchQuery({
        queryKey: usrKeys.noticeCurrent,
        queryFn: () =>
          apiRequest<CurrentPrivacyNotice>({ method: 'GET', url: '/privacy-notice/current' }),
        // The POST changed server state; a fresh cached pre-acknowledgement notice
        // must not keep the session behind the privacy gate.
        staleTime: 0,
      });
      const session = useSession.getState().session;
      if (session) {
        useSession.getState().setSession({
          ...session,
          privacyNotice: {
            currentVersion: notice.version,
            acknowledgedVersion: notice.acknowledgedVersion,
            acknowledgementRequired: notice.acknowledgementRequired,
            researchConsent: notice.researchConsent,
            upcoming: notice.upcoming && {
              version: notice.upcoming.version,
              effectiveAt: notice.upcoming.effectiveAt,
              acknowledged: notice.upcoming.acknowledged,
            },
          },
        });
      }
      await queryClient.invalidateQueries({ queryKey: ['auth'] });
    },
  });
}

/** SCR-10 · Tra cứu người dùng — FR-USR-01, FR-USR-04 (tìm ai giữ một GitHub username). */
export function useUsers(params: UserQuery, enabled = true) {
  return useQuery({
    queryKey: usrKeys.users(params),
    queryFn: () => apiPaged<UserListItem>('/users', params),
    placeholderData: (previous) => previous,
    enabled,
  });
}

/** SCR-11 · Chi tiết một người — FR-USR-01. */
export function useUser(id: number) {
  return useQuery({
    queryKey: usrKeys.user(id),
    queryFn: () => apiRequest<UserDetail>({ method: 'GET', url: `/users/${id}` }),
  });
}

/** Mọi thao tác Admin trên một người đổi cả chi tiết, danh sách, số liệu dashboard và audit. */
function useInvalidateUsers() {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: ['usr', 'users'] }),
      queryClient.invalidateQueries({ queryKey: usrKeys.accountCounts }),
      queryClient.invalidateQueries({ queryKey: ['usr', 'audit'] }),
    ]);
}

/**
 * SCR-10 · Tạo tay một tài khoản vận hành — FR-USR-01, ngoại lệ hẹp của BR-06 để database trống
 * thoát khỏi vòng lặp kỳ ⇄ Program Manager ⇄ hồ sơ giảng viên.
 */
export function useCreateUser() {
  const invalidate = useInvalidateUsers();
  return useMutation({
    mutationFn: (body: CreateUserBody) =>
      apiRequest<UserDetail>({ method: 'POST', url: '/users', data: body }),
    onSuccess: invalidate,
  });
}

/** SCR-11 · Sửa thông tin một tài khoản — FR-USR-01. */
export function useUpdateUser(userId: number) {
  const invalidate = useInvalidateUsers();
  return useMutation({
    mutationFn: (body: UpdateUserBody) =>
      apiRequest<UserDetail>({ method: 'PUT', url: `/users/${userId}`, data: body }),
    onSuccess: (user) => {
      // Sửa chính mình thì tên trên thanh đầu trang đọc từ phiên, phải đổi theo.
      const { session, setSession } = useSession.getState();
      if (session?.user.id === user.id) {
        setSession({
          ...session,
          user: { ...session.user, email: user.email, fullName: user.fullName },
        });
      }
      return invalidate();
    },
  });
}

/** Cấp / thu hồi một role Admin hoặc ProgramManager — Lecturer, Student chỉ đến từ import. */
export function useSetUserRole(userId: number) {
  const invalidate = useInvalidateUsers();
  return useMutation({
    mutationFn: ({ role, grant }: { role: AccountRole; grant: boolean }) =>
      apiRequest<UserRoles>({
        method: grant ? 'PUT' : 'DELETE',
        url: `/users/${userId}/roles/${role}`,
      }),
    onSuccess: invalidate,
  });
}

/** Vô hiệu hoá (đăng xuất mọi phiên) hoặc kích hoạt lại một tài khoản. */
export function useSetUserActive(userId: number) {
  const invalidate = useInvalidateUsers();
  return useMutation({
    mutationFn: (active: boolean) =>
      apiRequest<UserActivation>({
        method: 'POST',
        url: `/users/${userId}/${active ? 'activate' : 'deactivate'}`,
      }),
    onSuccess: invalidate,
  });
}

/** SCR-11 · Cấp lại mật khẩu cho người dùng quên mật khẩu — FR-USR-01. */
export function useResetUserPassword(userId: number) {
  const invalidate = useInvalidateUsers();
  return useMutation({
    mutationFn: () =>
      apiRequest<UserPasswordReset>({ method: 'POST', url: `/users/${userId}/password/reset` }),
    // Không giữ mật khẩu bản rõ trong bộ nhớ đệm sau khi rời trang.
    gcTime: 0,
    onSuccess: invalidate,
  });
}

/** FR-USR-04 · Gỡ GitHub username bị chiếm, bắt buộc lý do. */
export function useReleaseGitHubUsername(userId: number) {
  const invalidate = useInvalidateUsers();
  return useMutation({
    mutationFn: (reason: string) =>
      apiRequest<{ userId: number; releasedGitHubUsername: string }>({
        method: 'POST',
        url: `/users/${userId}/github-username/release`,
        data: { reason },
      }),
    onSuccess: invalidate,
  });
}

/** SCR-14 · Nội dung đầy đủ của một phiên bản thông báo. */
export function usePrivacyNoticeVersion(version: number | null) {
  return useQuery({
    queryKey: usrKeys.noticeVersion(version ?? 0),
    queryFn: () =>
      apiRequest<PrivacyNoticeVersionDetail>({
        method: 'GET',
        url: `/privacy-notice/versions/${version}`,
      }),
    enabled: version !== null,
  });
}

export interface PublishNoticeBody {
  dataCollected: string;
  purposes: string;
  retention: string;
  llmDisclosure: string;
  contact: string;
  effectiveAt?: string;
}

/** Đăng phiên bản mới: hiệu lực ngay thì mọi người dùng bị chặn tới khi xác nhận lại (BR-38). */
export function usePublishPrivacyNotice() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: PublishNoticeBody) =>
      apiRequest<PrivacyNoticeVersionDetail>({
        method: 'POST',
        url: '/privacy-notice/versions',
        data: body,
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['usr', 'privacy-notice'] }),
  });
}

/** Rút một phiên bản còn chờ hiệu lực. */
export function useWithdrawPrivacyNotice() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (version: number) =>
      apiRequest<PrivacyNoticeVersionDetail>({
        method: 'POST',
        url: `/privacy-notice/versions/${version}/withdraw`,
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['usr', 'privacy-notice'] }),
  });
}

// ---- Báo cáo phân quyền — FR-USR-06 (xuất chạy nền, README §1.10) ----

const PERMISSION = ['usr', 'permission-report'] as const;
const POLL_MS = 1500;

/** Các lần xuất, mới nhất trước — lịch sử của SCR-12. */
export function usePermissionReportExports(page: number, pageSize: number) {
  return useQuery({
    queryKey: [...PERMISSION, 'exports', page, pageSize],
    queryFn: () => apiPaged<PermissionReportExport>('/reports/permission', { page, pageSize }),
    placeholderData: (previous) => previous,
  });
}

/** Một lần xuất; poll tới khi rời `Queued` / `Running`, rồi làm mới lịch sử. */
export function usePermissionReportExport(id: number | null) {
  const queryClient = useQueryClient();
  return useQuery({
    queryKey: [...PERMISSION, 'export', id],
    queryFn: async () => {
      const report = await apiRequest<PermissionReportExport>({
        method: 'GET',
        url: `/reports/permission/${id}`,
      });
      if (report.status === 'Succeeded' || report.status === 'Failed') {
        void queryClient.invalidateQueries({ queryKey: [...PERMISSION, 'exports'] });
      }
      return report;
    },
    enabled: id !== null,
    refetchInterval: (query) =>
      query.state.data?.status === 'Queued' || query.state.data?.status === 'Running'
        ? POLL_MS
        : false,
  });
}

export function useStartPermissionReport() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: StartPermissionReportRequest) =>
      apiRequest<PermissionReportExport>({
        method: 'POST',
        url: '/reports/permission',
        data: body,
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: [...PERMISSION, 'exports'] }),
  });
}

/** Tải file — mỗi lần tải là một dòng `Export` trong audit log. */
export function useDownloadPermissionReport() {
  return useMutation({
    mutationFn: (report: PermissionReportExport) =>
      apiDownload(
        `/reports/permission/${report.id}/file`,
        report.fileName ?? `permission-report-${report.id}.${report.format.toLowerCase()}`,
      ),
  });
}

/** Mục kiểm tra xung đột — Admin (SCR-12) và PM (màn xếp lịch). Cần ít nhất một bộ lọc. */
export function usePermissionConflicts(params: PermissionConflictQuery) {
  const hasScope = !!(params.termId || params.roundId || params.teamId);
  return useQuery({
    queryKey: [...PERMISSION, 'conflicts', params],
    queryFn: () =>
      apiRequest<PermissionConflict[]>({
        method: 'GET',
        url: '/reports/permission/conflicts',
        params,
      }),
    enabled: hasScope,
  });
}

/** FR-USR-02 · Danh mục khoá cấu hình — chỉ sửa giá trị, không tạo hay xoá khoá. */
export function useSystemSettings() {
  return useQuery({
    queryKey: ['usr', 'settings'],
    queryFn: () => apiRequest<SystemSetting[]>({ method: 'GET', url: '/settings' }),
  });
}

/** Server kiểm và chuẩn hoá theo `valueType` (`TRUE` → `"true"`). */
export function useUpdateSystemSetting() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ key, value }: { key: string; value: string }) =>
      apiRequest<SystemSetting>({
        method: 'PUT',
        url: `/settings/${encodeURIComponent(key)}`,
        data: { value },
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['usr', 'settings'] }),
  });
}
