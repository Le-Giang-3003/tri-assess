import { isAxiosError } from 'axios';

import type { ApiProblem } from '@/types/api';

import { language } from './i18n';

/**
 * Lỗi của API sau khi đã parse Problem Details (RFC 9457).
 * Bắt theo `code`, không theo `title` — `title` đổi theo `Accept-Language` (docs/api/README.md §1.4).
 */
export class ApiError extends Error {
  readonly problem: ApiProblem;

  constructor(problem: ApiProblem) {
    super(problem.title);
    this.name = 'ApiError';
    this.problem = problem;
  }

  get code(): string {
    return this.problem.code;
  }
}

function isProblem(value: unknown): value is ApiProblem {
  return typeof value === 'object' && value !== null && 'code' in value && 'status' in value;
}

/** Quy mọi lỗi (axios, mạng, khác) về `ApiError` để UI chỉ phải xử lý một kiểu. */
export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error;
  if (isAxiosError(error) && isProblem(error.response?.data)) {
    const problem = error.response.data;
    // shortcut: backend chỉ có thông điệp tiếng Việt nên bản tiếng Anh đọc từ `code`
    // (`TEAM_NOT_FOUND` → "Team not found") và mất chi tiết; bỏ khi backend đọc Accept-Language.
    if (language === 'en') {
      const words = problem.code.toLowerCase().replaceAll('_', ' ');
      const title = words.charAt(0).toUpperCase() + words.slice(1);
      return new ApiError({ ...problem, title, detail: null });
    }
    return new ApiError(problem);
  }
  const offline = isAxiosError(error) && !error.response;
  return new ApiError({
    type: 'about:blank',
    title: offline ? 'Không kết nối được máy chủ' : 'Đã có lỗi không lường trước',
    status: isAxiosError(error) ? (error.response?.status ?? 0) : 0,
    detail: offline ? 'Kiểm tra mạng, hoặc backend chưa chạy.' : null,
    instance: '',
    code: offline ? 'NETWORK_ERROR' : 'INTERNAL_ERROR',
    source: 'Unexpected',
    traceId: '',
    errors: null,
  });
}
