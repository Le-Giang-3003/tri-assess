import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { apiPaged, apiRequest } from '@/lib/api-client';
import { useSession } from '@/stores/session';
import type { AccountRole } from '@/types/auth';

import type {
  AuditLogItem,
  CurrentPrivacyNotice,
  PrivacyNoticeAcknowledgement,
  PrivacyNoticeAcknowledgementList,
  PrivacyNoticeVersionSummary,
  UserListItem,
} from '../types';

export const usrKeys = {
  accountCounts: ['usr', 'account-counts'] as const,
  auditRecent: (fromAt: string) => ['usr', 'audit', fromAt] as const,
  noticeVersions: ['usr', 'privacy-notice', 'versions'] as const,
  noticeAcks: ['usr', 'privacy-notice', 'acks'] as const,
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

/** Hoạt động gần đây — FR-USR-03. API bắt buộc khoảng thời gian (tối đa 31 ngày). */
export function useRecentAudit(fromAt: string, toAt: string, pageSize = 12) {
  return useQuery({
    queryKey: usrKeys.auditRecent(fromAt),
    queryFn: () => apiPaged<AuditLogItem>('/audit-logs', { fromAt, toAt, page: 1, pageSize }),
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

/** Số người đã / chưa xác nhận phiên bản hiện hành (chưa xác nhận = đang bị chặn, BR-38). */
export function usePrivacyNoticeAcknowledgements() {
  return useQuery({
    queryKey: usrKeys.noticeAcks,
    queryFn: () =>
      apiRequest<PrivacyNoticeAcknowledgementList>({
        method: 'GET',
        url: '/privacy-notice/acknowledgements',
        params: { page: 1, pageSize: 5 },
      }),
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
