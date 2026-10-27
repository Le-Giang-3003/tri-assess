import axios, { type AxiosRequestConfig, type InternalAxiosRequestConfig } from 'axios';

import { env } from '@/config/env';
import { ApiError, toApiError } from '@/lib/problem-details';
import { useSession } from '@/stores/session';
import type { ApiResponse, Paged } from '@/types/api';
import type { AuthSession } from '@/types/auth';

/** Refresh trước khi access token hết hạn bao lâu (docs/api/auth.md — `accessTokenExpiresAt`). */
const REFRESH_LEAD_MS = 60_000;

const http = axios.create({ baseURL: env.apiBaseUrl });

// Instance riêng cho /auth/refresh: đi vòng qua interceptor, nếu không refresh sẽ tự gọi refresh.
const bare = axios.create({ baseURL: env.apiBaseUrl });

let refreshing: Promise<void> | null = null;

/**
 * Xin access token mới — đúng MỘT lần dù bao nhiêu request cùng cần (FR-AUTH-02).
 * Refresh token xoay vòng: gửi lại token cũ là backend thu hồi cả chuỗi và đẩy người dùng ra.
 * Vì vậy request trong tab này xếp hàng sau một promise, và các tab khác xếp hàng sau Web Lock.
 */
function refreshSession(): Promise<void> {
  refreshing ??= withCrossTabLock(async () => {
    // Tab khác có thể vừa refresh xong và ghi token mới vào localStorage.
    await useSession.persist.rehydrate();
    const current = useSession.getState().session;
    if (!current) throw new ApiError(unauthenticated());
    if (!isNearExpiry(current)) return;

    try {
      const { data } = await bare.post<ApiResponse<AuthSession>>('/auth/refresh', {
        refreshToken: current.refreshToken,
      });
      useSession.getState().setSession(data.data);
    } catch (error) {
      const apiError = toApiError(error);
      // Lỗi mạng thì giữ phiên để thử lại; token bị từ chối thì phiên đã chết.
      if (apiError.problem.status === 401) {
        useSession
          .getState()
          .clearSession(
            apiError.code === 'REFRESH_TOKEN_REUSED'
              ? 'Phiên đã bị thu hồi vì lý do an toàn. Hãy đăng nhập lại.'
              : 'Phiên đăng nhập đã hết hạn. Hãy đăng nhập lại.',
          );
      }
      throw apiError;
    }
  }).finally(() => {
    refreshing = null;
  });
  return refreshing;
}

async function withCrossTabLock(task: () => Promise<void>): Promise<void> {
  if ('locks' in navigator) await navigator.locks.request('triassess.refresh', task);
  else await task();
}

function isNearExpiry(session: AuthSession): boolean {
  return Date.parse(session.accessTokenExpiresAt) - Date.now() < REFRESH_LEAD_MS;
}

function unauthenticated() {
  return {
    type: 'about:blank',
    title: 'Chưa đăng nhập',
    status: 401,
    detail: null,
    instance: '',
    code: 'UNAUTHENTICATED',
    source: 'Authentication' as const,
    traceId: '',
    errors: null,
  };
}

http.interceptors.request.use(async (config) => {
  let session = useSession.getState().session;
  if (session && isNearExpiry(session)) {
    await refreshSession();
    session = useSession.getState().session;
  }
  if (session) config.headers.Authorization = `Bearer ${session.accessToken}`;
  return config;
});

http.interceptors.response.use(undefined, async (error: unknown) => {
  const apiError = toApiError(error);
  const config = axios.isAxiosError(error)
    ? (error.config as (InternalAxiosRequestConfig & { _retried?: boolean }) | undefined)
    : undefined;
  const { clearSession } = useSession.getState();

  switch (apiError.code) {
    case 'TOKEN_EXPIRED':
      if (config && !config._retried) {
        config._retried = true;
        await refreshSession();
        return http(config);
      }
      clearSession('Phiên đăng nhập đã hết hạn. Hãy đăng nhập lại.');
      break;
    case 'UNAUTHENTICATED':
      clearSession();
      break;
    case 'ACCOUNT_INACTIVE':
      clearSession('Tài khoản đã bị vô hiệu hoá.');
      break;
    case 'PRIVACY_NOTICE_REQUIRED': {
      // Route guard đọc cờ này và đưa người dùng về màn chặn SCR-02 (BR-38).
      const session = useSession.getState().session;
      if (session) {
        useSession.getState().setSession({
          ...session,
          privacyNotice: { ...session.privacyNotice, acknowledgementRequired: true },
        });
      }
      break;
    }
  }
  throw apiError;
});

// Tab khác đăng xuất hoặc refresh: nạp lại phiên để tab này không giữ token đã bị thu hồi.
window.addEventListener('storage', (event) => {
  if (event.key === useSession.persist.getOptions().name) void useSession.persist.rehydrate();
});

/** Gọi endpoint trả một object; bóc `data` khỏi envelope `{ success, data, meta }`. */
export async function apiRequest<T>(config: AxiosRequestConfig): Promise<T> {
  const response = await http.request<ApiResponse<T>>(config);
  return response.data?.data;
}

/** Gọi endpoint danh sách có phân trang; phần đếm nằm ở `meta.pagination` (README §1.5). */
export async function apiPaged<T>(url: string, params?: object): Promise<Paged<T>> {
  const { data, pagination } = await apiWithPagination<T[]>(url, params);
  return { items: data, pagination };
}

/** Như `apiPaged` nhưng `data` là object — ví dụ `GET /privacy-notice/acknowledgements`. */
export async function apiWithPagination<T>(url: string, params?: object) {
  const response = await http.get<ApiResponse<T>>(url, { params });
  const { data, meta } = response.data;
  if (!meta.pagination) throw new Error(`${url} không trả meta.pagination`);
  return { data, pagination: meta.pagination };
}

/**
 * Tải file (không có envelope) rồi cho trình duyệt lưu, tên lấy từ `Content-Disposition`.
 * shortcut: lỗi trả về dạng Blob nên mất `code` của Problem Details; đọc Blob thành JSON khi cần mã lỗi riêng.
 */
export async function apiDownload(url: string, fallbackName: string): Promise<void> {
  const response = await http.get<Blob>(url, { responseType: 'blob' });
  const disposition = String(response.headers['content-disposition'] ?? '');
  const name = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)?.[1];
  const href = URL.createObjectURL(response.data);
  const link = Object.assign(document.createElement('a'), {
    href,
    download: name ? decodeURIComponent(name) : fallbackName,
  });
  link.click();
  URL.revokeObjectURL(href);
}

/** Endpoint công khai (đăng nhập, quên mật khẩu): không gắn token, không tự refresh. */
export async function publicRequest<T>(config: AxiosRequestConfig): Promise<T> {
  try {
    const response = await bare.request<ApiResponse<T>>(config);
    return response.data?.data;
  } catch (error) {
    throw toApiError(error);
  }
}
