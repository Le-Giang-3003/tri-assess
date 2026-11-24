/** Số dòng mỗi trang người dùng chọn được. BE nhận 1–200 (docs/api/README.md §1.5). */
export const PAGE_SIZE_OPTIONS = [5, 10, 20, 50, 100] as const;
/** Mặc định của BE khi không gửi `pageSize`. */
export const DEFAULT_PAGE_SIZE = 20;

/** Đọc `pageSize` từ URL; giá trị lạ thì về mặc định để không gửi số BE từ chối. */
export function parsePageSize(raw: string | null): number {
  const n = Number(raw);
  return (PAGE_SIZE_OPTIONS as readonly number[]).includes(n) ? n : DEFAULT_PAGE_SIZE;
}
