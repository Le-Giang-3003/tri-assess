// Luật hình dạng của form nhận định và nguồn — hàm thuần để test được (docs/api/fwk.md,
// `POST /frameworks/{id}/claims`, `PUT /claims/{id}/sources`).

import { ApiError } from '@/lib/problem-details';

import type {
  CeilingOutcome,
  Claim,
  ClaimCategory,
  ClaimComparator,
  ClaimConsequenceScope,
  ClaimRequest,
  ClaimScope,
  ClaimSource,
  ClaimSourceOrigin,
  ClaimSourcePillar,
  ClaimSourceRequest,
  ClaimValueType,
} from './types';

/** Ô số để dạng chữ: ô trống phải gửi `null`, không phải `0`. */
export function parseDecimal(value: string): number | null {
  const text = value.trim().replace(',', '.');
  if (!text) return null;
  const n = Number(text);
  return Number.isFinite(n) ? n : null;
}

const text = (value: number | null | undefined) =>
  value === null || value === undefined ? '' : String(value);
const orNull = (value: string) => value.trim() || null;

/** Level là tiêu chí chấm theo mức; YesNo / Number là điều kiện so ngưỡng. Chỉ là mặc định — PM đổi được. */
export const categoryFor = (valueType: ClaimValueType): ClaimCategory =>
  valueType === 'Level' ? 'Criterion' : 'Condition';

export interface ClaimDraft {
  code: string;
  category: ClaimCategory;
  title: string;
  description: string;
  guidanceForTeams: string;
  valueType: ClaimValueType;
  scope: ClaimScope;
  comparator: ClaimComparator | '';
  threshold: string;
  tolerance: string;
  isCritical: boolean;
  consequenceScope: ClaimConsequenceScope;
  ceilingOnNotMet: CeilingOutcome | '';
  ceilingOnNeedsRevision: CeilingOutcome | '';
  ceilingOnFail: CeilingOutcome | '';
  sortOrder: string;
}

export function claimDraft(claim?: Claim): ClaimDraft {
  return {
    code: claim?.code ?? '',
    category: claim?.category ?? 'Condition',
    title: claim?.title ?? '',
    description: claim?.description ?? '',
    guidanceForTeams: claim?.guidanceForTeams ?? '',
    valueType: claim?.valueType ?? 'YesNo',
    scope: claim?.scope ?? 'Team',
    comparator: claim?.comparator ?? 'Gte',
    threshold: text(claim?.threshold),
    tolerance: text(claim?.tolerance ?? 0),
    isCritical: claim?.isCritical ?? false,
    consequenceScope: claim?.consequenceScope ?? 'Team',
    ceilingOnNotMet: claim?.ceilingOnNotMet ?? '',
    ceilingOnNeedsRevision: claim?.ceilingOnNeedsRevision ?? '',
    ceilingOnFail: claim?.ceilingOnFail ?? '',
    sortOrder: text(claim?.sortOrder),
  };
}

/**
 * Form → body. Ô không còn áp dụng được gửi `null` dù người dùng đã từng điền, vì server từ chối
 * chúng: Level không có toán tử / ngưỡng / `ceilingOnNotMet`; YesNo / Number không có hai trần
 * theo mức; khung không phải Hội đồng xét điều kiện không có mức trần nào.
 */
export function toClaimRequest(draft: ClaimDraft, allowsCeilings: boolean): ClaimRequest {
  const level = draft.valueType === 'Level';
  const ceiling = (value: CeilingOutcome | '', applies: boolean) =>
    allowsCeilings && applies && value ? value : null;
  const sortOrder = parseDecimal(draft.sortOrder);
  return {
    code: draft.code.trim(),
    category: draft.category,
    title: draft.title.trim(),
    description: orNull(draft.description),
    guidanceForTeams: orNull(draft.guidanceForTeams),
    valueType: draft.valueType,
    scope: draft.scope,
    comparator: level ? null : draft.comparator || null,
    threshold: level ? null : parseDecimal(draft.threshold),
    tolerance: parseDecimal(draft.tolerance) ?? 0,
    isCritical: draft.isCritical,
    consequenceScope: draft.consequenceScope,
    ceilingOnNotMet: ceiling(draft.ceilingOnNotMet, !level),
    ceilingOnNeedsRevision: ceiling(draft.ceilingOnNeedsRevision, level),
    ceilingOnFail: ceiling(draft.ceilingOnFail, level),
    sortOrder: sortOrder === null ? undefined : Math.trunc(sortOrder),
  };
}

export interface SourceDraft {
  used: boolean;
  isRequired: boolean;
  origin: ClaimSourceOrigin;
  checkKey: string;
  passThreshold: string;
  failThreshold: string;
  inputHint: string;
}

export type SourceDrafts = Record<ClaimSourcePillar, SourceDraft>;

const PILLARS: ClaimSourcePillar[] = ['Internal', 'External', 'Industry'];

export function sourceDrafts(sources: ClaimSource[] = []): SourceDrafts {
  const entries = PILLARS.map((pillar) => {
    const s = sources.find((x) => x.source === pillar);
    const draft: SourceDraft = {
      used: !!s,
      isRequired: s?.isRequired ?? false,
      origin: s?.origin ?? 'Manual',
      checkKey: s?.checkKey ?? '',
      passThreshold: text(s?.passThreshold),
      failThreshold: text(s?.failThreshold),
      inputHint: s?.inputHint ?? '',
    };
    return [pillar, draft] as const;
  });
  return Object.fromEntries(entries) as SourceDrafts;
}

/**
 * Ba trụ cố định → tập nguồn (mỗi trụ tối đa một lần). `checkKey` chỉ đi với nguồn dẫn xuất;
 * ngưỡng quy đổi chỉ đi với nguồn dẫn xuất của nhận định Level.
 */
export function toSourceRequests(
  drafts: SourceDrafts,
  valueType: ClaimValueType,
): ClaimSourceRequest[] {
  return PILLARS.filter((p) => drafts[p].used).map((pillar) => {
    const d = drafts[pillar];
    const derived = d.origin === 'Derived';
    const converts = derived && valueType === 'Level';
    return {
      source: pillar,
      isRequired: d.isRequired,
      origin: d.origin,
      checkKey: derived ? orNull(d.checkKey) : null,
      passThreshold: converts ? parseDecimal(d.passThreshold) : null,
      failThreshold: converts ? parseDecimal(d.failThreshold) : null,
      inputHint: orNull(d.inputHint),
    };
  });
}

export const isAiCheckKey = (key: string) => key.startsWith('ai.');

/**
 * Gợi ý `checkKey`. Không có endpoint danh mục, nên gợi ý là hợp của key đang dùng trong khung và
 * `knownCheckKeys` server trả kèm lỗi `CLAIM_SOURCE_CHECK_KEY_UNKNOWN`. Nhận định chấm từng sinh
 * viên bỏ key AI (BR-22) — metric vẫn dùng được.
 */
export function checkKeySuggestions(keys: Iterable<string>, scope: ClaimScope): string[] {
  const unique = new Set<string>();
  for (const key of keys) {
    const k = key.trim();
    if (k && !(scope === 'Individual' && isAiCheckKey(k))) unique.add(k);
  }
  return [...unique].sort((a, b) => a.localeCompare(b));
}

/** `knownCheckKeys` kèm theo lỗi `CLAIM_SOURCE_CHECK_KEY_UNKNOWN`, nếu có. */
export function knownCheckKeysOf(error: unknown): string[] | null {
  if (!(error instanceof ApiError) || error.code !== 'CLAIM_SOURCE_CHECK_KEY_UNKNOWN') return null;
  const keys = error.problem.knownCheckKeys;
  return Array.isArray(keys) ? keys.filter((k): k is string => typeof k === 'string') : null;
}

/**
 * Thông điệp `VALIDATION_FAILED` của một ô. Tên field trong `errors` là camelCase nhưng có thể
 * mang tiền tố của validator (`claim.code`, `components[0].weightPercent`), nên khớp cả đuôi.
 */
export function fieldError(error: unknown, name: string): string | undefined {
  if (!(error instanceof ApiError) || !error.problem.errors) return undefined;
  const want = name.toLowerCase();
  for (const [key, messages] of Object.entries(error.problem.errors)) {
    const k = key.toLowerCase();
    if (k === want || k.endsWith(`.${want}`)) return messages[0];
  }
  return undefined;
}
