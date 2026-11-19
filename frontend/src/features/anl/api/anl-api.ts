import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { apiRequest } from '@/lib/api-client';

import type {
  AnalyticsSnapshot,
  EarlyWarningSet,
  MetricDefinition,
  RepositorySyncResult,
  TeamAnalytics,
} from '../types';

const ANL = ['anl'] as const;

/** FR-ANL-03 — `roundId` để đọc bảng đóng góp đã khai; bỏ trống thì không có cột khai báo. */
export function useTeamAnalytics(teamId: number | undefined, roundId?: number) {
  return useQuery({
    queryKey: [...ANL, 'analytics', teamId, roundId],
    queryFn: () =>
      apiRequest<TeamAnalytics>({
        method: 'GET',
        url: `/teams/${teamId}/analytics`,
        params: { roundId },
      }),
    enabled: !!teamId,
  });
}

/** FR-ANL-04 — cần `roundId`: ngưỡng tra từ khung của chính mốc. */
export function useEarlyWarnings(teamId: number | undefined, roundId: number | undefined) {
  return useQuery({
    queryKey: [...ANL, 'warnings', teamId, roundId],
    queryFn: () =>
      apiRequest<EarlyWarningSet>({
        method: 'GET',
        url: `/teams/${teamId}/early-warnings`,
        params: { roundId },
      }),
    enabled: !!teamId && !!roundId,
  });
}

/** FR-ANL-01 — PM hoặc GVHD của nhóm; 429 `REPOSITORY_SYNC_TOO_SOON` không phải lỗi thật. */
export function useSyncRepository(teamId: number) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: () =>
      apiRequest<RepositorySyncResult>({ method: 'POST', url: `/teams/${teamId}/repository/sync` }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ANL }),
  });
}

/** FR-ANL-03 — danh mục cố định, đổi không bao giờ trong một phiên làm việc. */
export function useMetricDefinitions() {
  return useQuery({
    queryKey: [...ANL, 'metric-definitions'],
    queryFn: () => apiRequest<MetricDefinition[]>({ method: 'GET', url: '/metric-definitions' }),
    staleTime: Infinity,
  });
}

/** FR-ANL-02 — snapshot chụp lúc niêm phong; hội đồng chỉ đọc được sau khi khoá (BR-31). */
export function useAnalyticsSnapshot(submissionId: number | undefined) {
  return useQuery({
    queryKey: [...ANL, 'snapshot', submissionId],
    queryFn: () =>
      apiRequest<AnalyticsSnapshot>({
        method: 'GET',
        url: `/submissions/${submissionId}/analytics-snapshot`,
      }),
    enabled: !!submissionId,
    retry: false,
  });
}
