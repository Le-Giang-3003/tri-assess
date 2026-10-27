import { type LucideIcon, Monitor, Moon, Sun } from 'lucide-react';

import type { ThemePreference } from '@/stores/theme';

/** Ba lựa chọn giao diện — dùng chung cho ThemeMenu và menu người dùng. */
export const THEME_OPTIONS: Array<{ value: ThemePreference; label: string; Icon: LucideIcon }> = [
  { value: 'system', label: 'Theo hệ thống', Icon: Monitor },
  { value: 'light', label: 'Sáng', Icon: Sun },
  { value: 'dark', label: 'Tối', Icon: Moon },
];
