// Ma trận điểm của khung Hội đồng bảo vệ — luật của `PUT /frameworks/{id}/score-components`
// (docs/api/fwk.md). Kiểm trước ở client để nút Lưu nói được vì sao chưa lưu được.

import { parseDecimal } from './claim-form';
import type { ScoreComponent, ScoreComponentRequest, ScoreComponentScope } from './types';

/** Tổng trọng số bắt buộc của cả bộ — luật của API, không phải ngưỡng cấu hình (NFR-21). */
export const WEIGHT_TOTAL = 100;

export interface ComponentDraft {
  /** Khoá React của dòng; không gửi lên server. */
  key: string;
  code: string;
  name: string;
  description: string;
  maxScore: string;
  weightPercent: string;
  scoreScope: ScoreComponentScope;
  passFloor: string;
}

let nextKey = 0;
export const newComponentKey = () => `new-${++nextKey}`;

export function componentDrafts(list: ScoreComponent[]): ComponentDraft[] {
  return [...list]
    .sort((a, b) => a.displayOrder - b.displayOrder)
    .map((c) => ({
      key: String(c.id),
      code: c.code,
      name: c.name,
      description: c.description ?? '',
      maxScore: String(c.maxScore),
      weightPercent: String(c.weightPercent),
      scoreScope: c.scoreScope,
      passFloor: c.passFloor === null ? '' : String(c.passFloor),
    }));
}

/** Làm tròn hai chữ số để 33.33 + 33.33 + 33.34 ra đúng 100, không phải 100.00000000000001. */
export function weightSum(rows: Pick<ComponentDraft, 'weightPercent'>[]): number {
  const sum = rows.reduce((total, r) => total + (parseDecimal(r.weightPercent) ?? 0), 0);
  return Math.round(sum * 100) / 100;
}

/** Lý do một dòng chưa hợp lệ, bằng chữ; rỗng là hợp lệ. */
export function rowProblems(row: ComponentDraft): string[] {
  const problems: string[] = [];
  const max = parseDecimal(row.maxScore);
  const weight = parseDecimal(row.weightPercent);
  const floor = parseDecimal(row.passFloor);
  if (!row.code.trim()) problems.push('thiếu mã');
  if (!row.name.trim()) problems.push('thiếu tên');
  if (max === null || max <= 0) problems.push('điểm tối đa phải > 0');
  if (weight === null || weight <= 0 || weight > WEIGHT_TOTAL)
    problems.push('trọng số phải trong (0, 100]');
  if (floor !== null && (floor < 0 || (max !== null && floor > max)))
    problems.push('điểm sàn phải trong [0, điểm tối đa]');
  return problems;
}

/** Mã trùng trong bộ (không phân biệt hoa thường). */
export function duplicateCodes(rows: ComponentDraft[]): string[] {
  const seen = new Set<string>();
  const dup = new Set<string>();
  for (const r of rows) {
    const code = r.code.trim().toUpperCase();
    if (!code) continue;
    if (seen.has(code)) dup.add(code);
    seen.add(code);
  }
  return [...dup];
}

/** Bộ rỗng lưu được (xoá hết để khai lại); bộ có dòng thì mọi dòng hợp lệ và tổng đúng 100. */
export function canSaveComponents(rows: ComponentDraft[]): boolean {
  if (rows.length === 0) return true;
  return (
    weightSum(rows) === WEIGHT_TOTAL &&
    duplicateCodes(rows).length === 0 &&
    rows.every((r) => rowProblems(r).length === 0)
  );
}

export function toComponentRequests(rows: ComponentDraft[]): ScoreComponentRequest[] {
  return rows.map((r, i) => ({
    code: r.code.trim(),
    name: r.name.trim(),
    description: r.description.trim() || null,
    maxScore: parseDecimal(r.maxScore) ?? 0,
    weightPercent: parseDecimal(r.weightPercent) ?? 0,
    scoreScope: r.scoreScope,
    passFloor: parseDecimal(r.passFloor),
    displayOrder: i + 1,
  }));
}
