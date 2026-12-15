import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { apiRequest, publicRequest } from '@/lib/api-client';
import { useSession } from '@/stores/session';
import type { AuthSession, Me } from '@/types/auth';

import type { GoogleStart, PasswordPolicy } from '../types';

/** Route callback phía frontend — phải trùng `Google:AllowedRedirectUris` của backend. */
export const googleRedirectUri = () => `${window.location.origin}/auth/callback`;
const GOOGLE_STATE_KEY = 'triassess.google-state';

export const authKeys = { me: ['auth', 'me'] as const };

/** FR-AUTH-01 bước 1: lấy URL Google, lưu `state`, rồi chuyển cả trang sang Google. */
export async function startGoogleSignIn(): Promise<void> {
  const redirectUri = googleRedirectUri();
  const start = await publicRequest<GoogleStart>({
    method: 'GET',
    url: '/auth/google/start',
    params: { redirectUri },
  });
  sessionStorage.setItem(GOOGLE_STATE_KEY, start.state);
  window.location.assign(start.authorizationUrl);
}

/**
 * FR-AUTH-01 bước 2: so `state` trên query với giá trị đã lưu rồi đổi `code` lấy phiên.
 * Trả `null` khi `state` không khớp — có thể là CSRF hoặc tab cũ, cho người dùng bắt đầu lại.
 */
export async function completeGoogleSignIn(
  code: string,
  state: string,
): Promise<AuthSession | null> {
  const saved = sessionStorage.getItem(GOOGLE_STATE_KEY);
  sessionStorage.removeItem(GOOGLE_STATE_KEY);
  if (!saved || saved !== state) return null;
  return publicRequest<AuthSession>({
    method: 'POST',
    url: '/auth/google/callback',
    data: { code, state, redirectUri: googleRedirectUri() },
  });
}

/** FR-AUTH-04: đăng nhập bằng mật khẩu dự phòng. */
export function usePasswordSignIn() {
  const setSession = useSession((s) => s.setSession);
  return useMutation({
    mutationFn: (body: { email: string; password: string }) =>
      publicRequest<AuthSession>({ method: 'POST', url: '/auth/login', data: body }),
    onSuccess: setSession,
  });
}

/** NFR-06: ngưỡng mật khẩu đang hiệu lực — công khai (trang đặt lại chạy khi chưa có phiên), đổi hiếm nên giữ cả phiên. */
export function usePasswordPolicy() {
  return useQuery({
    queryKey: ['auth', 'password-policy'],
    queryFn: () => publicRequest<PasswordPolicy>({ method: 'GET', url: '/auth/password-policy' }),
    staleTime: Infinity,
  });
}

/** FR-AUTH-05: xin link đặt lại — luôn 202, trả đúng `message` của server. */
export function useForgotPassword() {
  return useMutation({
    mutationFn: (email: string) =>
      publicRequest<{ message: string }>({
        method: 'POST',
        url: '/auth/password/forgot',
        data: { email },
      }),
  });
}

/** FR-AUTH-05: đặt mật khẩu mới bằng token trong email. Mọi phiên cũ bị thu hồi. */
export function useResetPassword() {
  return useMutation({
    mutationFn: (body: { token: string; newPassword: string }) =>
      publicRequest<void>({ method: 'POST', url: '/auth/password/reset', data: body }),
  });
}

/** FR-AUTH-01: ai đang đăng nhập — dựng menu từ `roles` và `assignments`. */
export function useMe() {
  const signedIn = useSession((s) => s.session !== null);
  return useQuery({
    queryKey: authKeys.me,
    queryFn: () => apiRequest<Me>({ method: 'GET', url: '/auth/me' }),
    enabled: signedIn,
  });
}

/** FR-AUTH-03: đặt / đổi mật khẩu dự phòng. Các phiên khác bị đăng xuất, phiên này giữ nguyên. */
export function useChangePassword() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: { currentPassword?: string; newPassword: string }) =>
      apiRequest<void>({ method: 'POST', url: '/auth/password', data: body }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: authKeys.me }),
  });
}

// Hai endpoint dưới thuộc USR (docs/api/usr.md) nhưng chỉ SCR-04 dùng, nên sống cạnh `useMe`.

/** FR-USR-04: sinh viên khai GitHub username — server lưu chữ thường. */
export function useSetGitHubUsername() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (gitHubUsername: string) =>
      apiRequest<{ gitHubUsername: string }>({
        method: 'PUT',
        url: '/me/github-username',
        data: { gitHubUsername },
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: authKeys.me }),
  });
}

/** FR-USR-05: đổi ý đồng ý cho dùng dữ liệu nghiên cứu — không ảnh hưởng màn chặn. */
export function useSetResearchConsent() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (researchConsent: boolean) =>
      apiRequest<{ version: number; researchConsent: boolean }>({
        method: 'PUT',
        url: '/me/research-consent',
        data: { researchConsent },
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: authKeys.me }),
  });
}

/** FR-AUTH-06: thu hồi refresh token rồi xoá phiên — xoá phiên kể cả khi gọi API lỗi. */
export function useSignOut() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async () => {
      const session = useSession.getState().session;
      if (session) {
        await apiRequest<void>({
          method: 'POST',
          url: '/auth/logout',
          data: { refreshToken: session.refreshToken },
        }).catch(() => undefined);
      }
    },
    onSettled: () => {
      useSession.getState().clearSession();
      queryClient.clear();
    },
  });
}
