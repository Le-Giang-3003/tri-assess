import { create } from 'zustand';
import { persist } from 'zustand/middleware';

import { type Season, seasonOfMonth } from './season';

/** `auto` đổi theo tháng, `off` không có hiệu ứng. */
export type SeasonChoice = 'auto' | Season | 'off';

/** Thứ tự năm lựa chọn đầu trùng thứ tự ô trong `season-light.webp` và `season-dark.webp`. */
export const SEASON_OPTIONS: Array<{ value: SeasonChoice; label: string }> = [
  { value: 'auto', label: 'Theo lịch' },
  { value: 'spring', label: 'Xuân' },
  { value: 'summer', label: 'Hè' },
  { value: 'autumn', label: 'Thu' },
  { value: 'winter', label: 'Đông' },
  { value: 'off', label: 'Tắt' },
];

export const SEASON_NAME: Record<Season | 'off', string> = {
  spring: 'Mùa xuân',
  summer: 'Mùa hè',
  autumn: 'Mùa thu',
  winter: 'Mùa đông',
  off: 'Không hiệu ứng',
};

interface SeasonState {
  choice: SeasonChoice;
  setChoice: (choice: SeasonChoice) => void;
}

/** Nhớ trên trình duyệt, dùng chung cho màn đăng nhập và các màn bên trong. */
export const useSeasonChoice = create<SeasonState>()(
  persist((set) => ({ choice: 'auto', setChoice: (choice) => set({ choice }) }), {
    name: 'triassess.season',
  }),
);

/** Mùa đang hiện, `off` khi người dùng tắt hiệu ứng. */
export function useSeason(): Season | 'off' {
  const choice = useSeasonChoice((s) => s.choice);
  return choice === 'auto' ? seasonOfMonth(new Date().getMonth() + 1) : choice;
}
