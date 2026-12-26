import { create } from 'zustand';
import { createJSONStorage, persist } from 'zustand/middleware';

import type { AuthSession } from '@/types/auth';

interface SessionState {
  session: AuthSession | null;
  /** Lý do phiên vừa bị xoá — trang đăng nhập hiện lại cho người dùng. */
  endedReason: string | null;
  /** Lúc người dùng tự bấm Đăng xuất; không có khi phiên hết hạn hay bị thu hồi. */
  signedOutAt?: number;
  setSession: (session: AuthSession) => void;
  clearSession: (reason?: string) => void;
  signOut: () => void;
  consumeEndedReason: () => string | null;
}

/**
 * Phiên đăng nhập (client state). Backend trả refresh token trong body chứ không đặt cookie,
 * nên frontend buộc phải tự giữ nó.
 *
 * shortcut: lưu ở localStorage để F5 không đăng xuất — đọc được nếu trang bị XSS;
 * chuyển sang cookie HttpOnly khi backend hỗ trợ.
 */
export const useSession = create<SessionState>()(
  persist(
    (set, get) => ({
      session: null,
      endedReason: null,
      setSession: (session) => set({ session, endedReason: null, signedOutAt: undefined }),
      clearSession: (reason) => set({ session: null, endedReason: reason ?? null }),
      signOut: () => set({ session: null, endedReason: null, signedOutAt: Date.now() }),
      consumeEndedReason: () => {
        const reason = get().endedReason;
        if (reason) set({ endedReason: null });
        return reason;
      },
    }),
    {
      name: 'triassess.session',
      storage: createJSONStorage(() => localStorage),
      partialize: (state) => ({ session: state.session }),
    },
  ),
);
