// Lưới panel của dashboard (SCR-03). Tách khỏi `RoleDashboard.tsx` vì file component chỉ được
// export component (react-refresh), và vì phép xếp hàng dưới đây cần test riêng.

import type { DashboardDef } from '@/types/dashboard';

export const PANEL_GRID = 'grid grid-cols-1 items-stretch gap-4 @min-[46rem]:grid-cols-12';
export const PANEL = 'dashboard-panel min-w-0 self-stretch';

/**
 * Panel lên khu "Ưu tiên hôm nay"; phần còn lại xuống "Theo dõi công việc", giữ thứ tự registry.
 *
 * Mỗi khu phải tự lấp đủ hàng 12 cột, nghĩa là span của các panel được chọn phải cộng tròn 12 —
 * `panel-grid.test.ts` ép điều đó. Chọn lệch thì `packRows` vẫn không để lỗ, nhưng nó lấp bằng cách
 * phình panel lẻ ra hết dòng, và một bảng toàn khối to hết dòng thì không còn phân biệt được cái
 * nào đáng nhìn trước.
 */
export const PRIORITY: Record<DashboardDef['role'], string[]> = {
  // `attention` đã tóm tắt cả FR-USR-05, nên bản chi tiết `notice` ở lại cạnh `accounts` (7+5).
  Admin: ['attention'],
  ProgramManager: ['next', 'progress'],
  Lecturer: ['my-schedule', 'availability'],
  // `todo` + `evidence` = 5+7; `schedule` xuống khu dưới để không panel nào phải phình.
  Student: ['todo', 'evidence'],
};

// Tailwind quét class theo chuỗi nguyên, nên bảng tra tường minh — `@min-[46rem]:col-span-${n}` ghép
// lúc chạy sẽ bị loại khỏi bundle. Dưới 46rem lưới một cột, panel tự chiếm trọn dòng.
export const COL_SPAN: Record<number, string> = {
  4: '@min-[46rem]:col-span-4',
  5: '@min-[46rem]:col-span-5',
  6: '@min-[46rem]:col-span-6',
  7: '@min-[46rem]:col-span-7',
  8: '@min-[46rem]:col-span-8',
  9: '@min-[46rem]:col-span-9',
  10: '@min-[46rem]:col-span-10',
  11: '@min-[46rem]:col-span-11',
  12: 'col-span-full',
};

/**
 * Xếp panel thành từng hàng 12 cột, rồi nới panel cuối của hàng nào chưa đủ 12 — để lưới không
 * còn lỗ.
 *
 * Registry đã xếp panel thành những hàng tròn 12 cột (`registry.test.ts` ép điều đó), nhưng
 * `PRIORITY` bốc vài panel lên khu "Ưu tiên hôm nay" nên cặp 7+5 bị tách đôi ở cả hai khu. Thay vì
 * bắt registry khai span riêng cho từng khu — một con số phải sửa lại mỗi lần đổi thứ tự ưu tiên —
 * khu nào thiếu thì nới ngay tại đây.
 */
export function packRows<T extends { span: number }>(panels: T[]): { panel: T; span: number }[] {
  const rows: { panel: T; span: number }[][] = [];
  let row: { panel: T; span: number }[] = [];
  let used = 0;
  const closeRow = () => {
    rows.push(row);
    row = [];
    used = 0;
  };
  for (const panel of panels) {
    // Panel này không lọt nốt hàng đang dở, nên hàng đó chốt ở đây.
    if (used + panel.span > 12) closeRow();
    row.push({ panel, span: panel.span });
    used += panel.span;
    if (used === 12) closeRow();
  }
  if (row.length > 0) closeRow();

  return rows.flatMap((cells) => {
    const short = 12 - cells.reduce((sum, cell) => sum + cell.span, 0);
    if (short <= 0) return cells;
    return cells.map((cell, i) =>
      i === cells.length - 1 ? { ...cell, span: cell.span + short } : cell,
    );
  });
}
