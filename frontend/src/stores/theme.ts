import { create } from 'zustand';
import { persist } from 'zustand/middleware';

export type ThemePreference = 'system' | 'light' | 'dark';

interface ThemeState {
  preference: ThemePreference;
  setPreference: (preference: ThemePreference) => void;
}

const media = window.matchMedia('(prefers-color-scheme: dark)');

function apply(preference: ThemePreference) {
  const dark = preference === 'dark' || (preference === 'system' && media.matches);
  document.documentElement.classList.toggle('dark', dark);
}

/** Sáng / tối, mặc định theo hệ điều hành (PRODUCT.md — Brand Commitments). */
export const useTheme = create<ThemeState>()(
  persist(
    (set) => ({
      preference: 'system',
      setPreference: (preference) => {
        apply(preference);
        set({ preference });
      },
    }),
    {
      name: 'triassess.theme',
      onRehydrateStorage: () => (state) => apply(state?.preference ?? 'system'),
    },
  ),
);

media.addEventListener('change', () => apply(useTheme.getState().preference));
