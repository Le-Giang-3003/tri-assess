// Lưới panel của dashboard (SCR-03). Tách khỏi `RoleDashboard.tsx` vì file component chỉ được
// export component (react-refresh), và vì phép xếp hàng dưới đây cần test riêng.

import type { DashboardDef, DashboardPanel } from '@/types/dashboard';

export const PANEL_GRID = 'grid grid-cols-1 items-stretch gap-4 @min-[46rem]:grid-cols-12';
export const PANEL = 'dashboard-panel min-w-0 self-stretch';

export interface DashboardZone {
  /** Dùng làm `aria-labelledby` của khu. */
  id: string;
  title: string;
  /** Câu ngắn dưới tiêu đề khu, nói khu này trả lời câu hỏi gì. */
  hint?: string;
  /** Sức nặng áp cho mọi panel trong khu — xem `Section`. */
  tone?: 'action' | 'quiet';
  /** id panel theo thứ tự. Khu CUỐI của mỗi role bỏ trống: nó nhận mọi panel chưa khu nào lấy. */
  panels?: string[];
}

/**
 * Một dashboard đọc từ trên xuống theo bốn nấc: ngữ cảnh (kỳ/mốc đang ở đâu) → việc đang chờ
 * người dùng → tiến độ để theo dõi → thông tin phụ. Trước đây chỉ có hai khu "Ưu tiên hôm nay" /
 * "Theo dõi công việc" và mọi panel trong một khu nặng ngang nhau, nên việc có hạn không nổi lên
 * trên tiến độ chỉ để xem.
 *
 * Span của các panel trong MỘT khu phải cộng tròn 12 — `panel-grid.test.ts` ép điều đó. Chọn lệch
 * thì `packRows` vẫn không để lỗ, nhưng nó lấp bằng cách phình panel lẻ ra hết dòng, và một bảng
 * toàn khối to hết dòng thì không còn phân biệt được cái nào đáng nhìn trước.
 */
export const ZONES: Record<DashboardDef['role'], DashboardZone[]> = {
  Admin: [
    // Tên khu khác tên panel bên trong: hai dòng chữ giống hệt nhau chồng lên nhau chỉ làm
    // người đọc tưởng mình nhìn nhầm.
    { id: 'attention', title: 'Ưu tiên hôm nay', tone: 'action', panels: ['attention'] },
    {
      id: 'operate',
      title: 'Tình trạng nền tảng',
      panels: ['accounts', 'notice', 'audit', 'permission-report', 'settings'],
    },
    { id: 'reference', title: 'Danh mục tham chiếu', tone: 'quiet' },
  ],

  ProgramManager: [
    {
      id: 'context',
      title: 'Kỳ đang làm việc',
      hint: 'Chuỗi mốc của kỳ tới đâu — đọc trước khi quyết việc gì làm tiếp.',
      panels: ['chain'],
    },
    {
      id: 'todo',
      title: 'Cần bạn xử lý',
      hint: 'Việc đang chặn bước kế tiếp của kỳ.',
      tone: 'action',
      panels: ['next', 'schedule', 'frameworks'],
    },
    {
      id: 'track',
      title: 'Tiến độ & theo dõi',
      panels: ['progress', 'early-warnings'],
    },
    { id: 'aside', title: 'Thông tin phụ', tone: 'quiet' },
  ],

  Lecturer: [
    {
      id: 'todo',
      title: 'Việc đang chờ bạn',
      tone: 'action',
      panels: ['supervised', 'internal-assessment', 'availability'],
    },
    { id: 'schedule', title: 'Lịch & lượt chấm', panels: ['councils', 'my-schedule'] },
    { id: 'track', title: 'Theo dõi', tone: 'quiet' },
  ],

  Student: [
    // Tên khu khác tên panel bên trong, để trang không in một tiêu đề hai lần.
    { id: 'todo', title: 'Cần làm ngay', tone: 'action', panels: ['todo', 'evidence'] },
    {
      id: 'team',
      title: 'Nhóm & hồ sơ',
      panels: ['overview', 'team', 'schedule'],
    },
    { id: 'result', title: 'Kết quả', panels: ['eligibility', 'decisions'] },
    { id: 'track', title: 'Theo dõi', tone: 'quiet' },
  ],
};

/**
 * Chia panel của một dashboard về đúng khu của nó, giữ thứ tự đã khai trong `ZONES`. Panel không
 * khu nào nhận rơi vào khu cuối — nên gắn thêm một panel vào registry không bao giờ làm nó biến
 * mất khỏi trang, chỉ là nó nằm ở khu phụ tới khi có người xếp chỗ cho nó.
 */
export function zonesOf(def: DashboardDef): { zone: DashboardZone; panels: DashboardPanel[] }[] {
  const zones = ZONES[def.role];
  const claimed = new Set(zones.flatMap((z) => z.panels ?? []));
  return zones
    .map((zone) => ({
      zone,
      panels: zone.panels
        ? zone.panels.flatMap((id) => def.panels.filter((p) => p.id === id))
        : def.panels.filter((p) => !claimed.has(p.id)),
    }))
    .filter(({ panels }) => panels.length > 0);
}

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
 * còn lỗ. Khu nào khai span cộng tròn 12 thì không panel nào bị nới; phép nới chỉ là lưới an toàn
 * cho panel mới chưa ai xếp chỗ.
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
