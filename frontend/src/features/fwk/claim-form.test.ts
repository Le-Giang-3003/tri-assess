import { describe, expect, it } from 'vitest';

import { ApiError } from '@/lib/problem-details';
import type { ApiProblem } from '@/types/api';

import {
  checkKeySuggestions,
  claimDraft,
  fieldError,
  knownCheckKeysOf,
  sourceDrafts,
  toClaimRequest,
  toSourceRequests,
} from './claim-form';

function problem(overrides: Partial<ApiProblem>): ApiError {
  return new ApiError({
    type: 'about:blank',
    title: 'x',
    status: 400,
    detail: null,
    instance: '',
    code: 'VALIDATION_FAILED',
    source: 'Validation',
    traceId: '',
    errors: null,
    ...overrides,
  });
}

describe('toClaimRequest', () => {
  it('nhận định Level không gửi toán tử, ngưỡng, trần "không đạt"', () => {
    const draft = {
      ...claimDraft(),
      valueType: 'Level' as const,
      comparator: 'Gte' as const,
      threshold: '0.75',
      ceilingOnNotMet: 'Redo' as const,
      ceilingOnNeedsRevision: 'PassWithRevisions' as const,
      ceilingOnFail: 'Redo' as const,
    };
    const body = toClaimRequest(draft, true);
    expect(body.comparator).toBeNull();
    expect(body.threshold).toBeNull();
    expect(body.ceilingOnNotMet).toBeNull();
    expect(body.ceilingOnNeedsRevision).toBe('PassWithRevisions');
    expect(body.ceilingOnFail).toBe('Redo');
  });

  it('YesNo / Number không gửi hai trần theo mức', () => {
    const draft = {
      ...claimDraft(),
      valueType: 'Number' as const,
      threshold: '0.8',
      ceilingOnNotMet: 'RetakeDefense2' as const,
      ceilingOnNeedsRevision: 'Pass' as const,
      ceilingOnFail: 'Redo' as const,
    };
    const body = toClaimRequest(draft, true);
    expect(body.threshold).toBe(0.8);
    expect(body.comparator).toBe('Gte');
    expect(body.ceilingOnNotMet).toBe('RetakeDefense2');
    expect(body.ceilingOnNeedsRevision).toBeNull();
    expect(body.ceilingOnFail).toBeNull();
  });

  it('khung không cho mức trần thì mọi trần là null', () => {
    const draft = { ...claimDraft(), ceilingOnNotMet: 'Redo' as const };
    expect(toClaimRequest(draft, false).ceilingOnNotMet).toBeNull();
  });

  it('ô ngưỡng trống là "chưa chốt" (null), không phải 0', () => {
    expect(toClaimRequest({ ...claimDraft(), threshold: '' }, false).threshold).toBeNull();
  });
});

describe('toSourceRequests', () => {
  it('chỉ gửi trụ đang dùng; checkKey chỉ đi với nguồn dẫn xuất, ngưỡng quy đổi chỉ với Level', () => {
    const drafts = sourceDrafts();
    drafts.Internal = { ...drafts.Internal, used: true, checkKey: 'stale' };
    drafts.Industry = {
      ...drafts.Industry,
      used: true,
      origin: 'Derived',
      checkKey: ' commit_share ',
      passThreshold: '0.2',
    };
    const yesNo = toSourceRequests(drafts, 'YesNo');
    expect(yesNo.map((s) => s.source)).toEqual(['Internal', 'Industry']);
    expect(yesNo[0]?.checkKey).toBeNull();
    expect(yesNo[1]?.checkKey).toBe('commit_share');
    expect(yesNo[1]?.passThreshold).toBeNull();
    expect(toSourceRequests(drafts, 'Level')[1]?.passThreshold).toBe(0.2);
  });
});

describe('checkKeySuggestions', () => {
  it('bỏ key AI khi nhận định chấm từng sinh viên (BR-22), giữ metric', () => {
    const keys = ['ai.srs_product_match', 'commit_share', 'commit_share', ''];
    expect(checkKeySuggestions(keys, 'Individual')).toEqual(['commit_share']);
    expect(checkKeySuggestions(keys, 'Team')).toEqual(['ai.srs_product_match', 'commit_share']);
  });

  it('đọc knownCheckKeys từ lỗi CLAIM_SOURCE_CHECK_KEY_UNKNOWN', () => {
    const error = problem({
      code: 'CLAIM_SOURCE_CHECK_KEY_UNKNOWN',
      knownCheckKeys: ['active_weeks', 'ai.usecase_code_found'],
    });
    expect(knownCheckKeysOf(error)).toEqual(['active_weeks', 'ai.usecase_code_found']);
    expect(knownCheckKeysOf(problem({ code: 'CLAIM_CODE_TAKEN' }))).toBeNull();
  });
});

describe('fieldError', () => {
  it('khớp cả tên field trần lẫn tên có tiền tố của validator', () => {
    const error = problem({
      errors: { 'Claim.Code': ['Mã nhận định là bắt buộc.'], title: ['Thiếu nội dung.'] },
    });
    expect(fieldError(error, 'code')).toBe('Mã nhận định là bắt buộc.');
    expect(fieldError(error, 'title')).toBe('Thiếu nội dung.');
    expect(fieldError(error, 'threshold')).toBeUndefined();
    expect(fieldError(new Error('x'), 'code')).toBeUndefined();
  });
});
