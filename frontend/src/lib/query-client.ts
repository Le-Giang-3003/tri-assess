import { QueryClient } from '@tanstack/react-query';

import { ApiError } from '@/lib/problem-details';

// Mọi lỗi đi qua api-client đều đã là ApiError — cho TanStack Query biết để `error.code` có kiểu.
declare module '@tanstack/react-query' {
  interface Register {
    defaultError: ApiError;
  }
}

export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      // Lỗi 4xx là câu trả lời của server, thử lại không đổi được gì.
      retry: (failureCount, error) =>
        !(error instanceof ApiError && error.problem.status >= 400 && error.problem.status < 500) &&
        failureCount < 2,
    },
  },
});
