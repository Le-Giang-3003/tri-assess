// Hợp đồng chung của mọi endpoint — docs/api/README.md §1.3–1.5, §1.8.

export interface Pagination {
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
}

export interface ApiResponse<T> {
  success: true;
  data: T;
  meta: { traceId: string; timestamp: string; pagination: Pagination | null };
}

export interface ApiProblem {
  type: string;
  title: string;
  status: number;
  detail: string | null;
  instance: string;
  code: string;
  source:
    | 'Validation'
    | 'Authentication'
    | 'Authorization'
    | 'BusinessRule'
    | 'NotFound'
    | 'Conflict'
    | 'RateLimit'
    | 'ExternalService'
    | 'Unexpected';
  traceId: string;
  errors: Record<string, string[]> | null;
  [extra: string]: unknown;
}

export interface Paged<T> {
  items: T[];
  pagination: Pagination;
}
