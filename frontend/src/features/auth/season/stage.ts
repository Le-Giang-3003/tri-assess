import type { Ctx } from './paint';

export interface Box {
  x: number;
  y: number;
  w: number;
  h: number;
}

/** Số đo hiện tại của màn đăng nhập. Engine cập nhật tại chỗ, các cảnh chỉ đọc. */
export interface Stage {
  width: number;
  height: number;
  /** Tỉ lệ chung theo bề rộng màn. */
  scale: number;
  /** Tỉ lệ của cành trên cùng — nhỏ dần khi thẻ đăng nhập cao lên. */
  branchScale: number;
  card: Box;
  /** Màn đủ rộng để đặt cảnh lớn cạnh thẻ đăng nhập. */
  wide: boolean;
  /** Mép phải của cột chữ bên trái, và đáy của khối chữ thấp nhất. */
  textRight: number;
  textBottom: number;
  wind: number;
  dark: boolean;
  /** 1 ở chỗ trống, giảm còn 0,2 khi đè lên chữ. */
  fade: (x: number, y: number) => number;
}

/** Cảnh riêng của một mùa. Mỗi hàm vẽ ở một lớp, từ xa tới gần. */
export interface Scene {
  layout?: () => void;
  sky?: (g: Ctx, t: number, dt: number) => void;
  ground?: (g: Ctx, t: number) => void;
  hanging?: (g: Ctx, t: number) => void;
}

/** Khoảng trống từ đáy thẻ đăng nhập tới đáy màn. */
export const spaceBelowCard = (s: Stage) => s.height - s.card.y - s.card.h;
