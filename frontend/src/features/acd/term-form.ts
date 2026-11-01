import { fromVnInput } from '@/lib/format';
import { formText } from '@/lib/utils';

import type { TermBody } from './api/acd-api';
import type { TermStatus } from './types';

/** Đọc form kỳ (TermFields) thành body: ô trống = không gửi (PATCH: không đổi). */
export function readTerm(form: HTMLFormElement): TermBody {
  const f = new FormData(form);
  const get = (k: string) => formText(f, k) || undefined;
  return {
    code: get('code'),
    name: get('name'),
    startDate: get('startDate'),
    endDate: get('endDate'),
    baselineDeadline: fromVnInput(get('baselineDeadline') ?? ''),
    clearBaselineDeadline: f.get('clearBaselineDeadline') === 'on' || undefined,
    status: get('status') as TermStatus | undefined,
  };
}
