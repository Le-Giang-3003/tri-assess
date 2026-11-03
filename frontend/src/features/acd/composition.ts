import type { CompositionRow } from './components/CompositionEditor';

/** Dòng hợp lệ để gửi: có `id` số dương. */
export const validRows = (rows: CompositionRow[]) =>
  rows.filter((r) => Number(r.userId) > 0).map((r) => ({ id: Number(r.userId), flag: r.flag }));
