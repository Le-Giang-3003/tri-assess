import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { apiDownload, apiPaged, apiRequest } from '@/lib/api-client';
import { useSession } from '@/stores/session';

import type {
  AppNotification,
  MarkAllNotificationsReadResult,
  MyResult,
  ReportFormat,
  ReportJob,
  ReportType,
  RoundProgress,
  UnreadNotificationCount,
} from '../types';

const RPT = ['rpt'] as const;

/** FR-RPT-01 — sáu nhóm số trong một response; làm mới theo phút vì job nền vẫn chạy. */
export function useRoundProgress(roundId: number) {
  return useQuery({
    queryKey: [...RPT, 'progress', roundId],
    queryFn: () => apiRequest<RoundProgress>({ method: 'GET', url: `/rounds/${roundId}/progress` }),
    enabled: roundId > 0,
    refetchInterval: 60_000,
  });
}

const path = (type: ReportType) =>
  type === 'RoundSummary' ? '/reports/round-summary' : '/reports/research-dataset';

export function useReportJobs(type: ReportType, page: number, pageSize: number) {
  return useQuery({
    queryKey: [...RPT, 'jobs', type, page, pageSize],
    queryFn: () => apiPaged<ReportJob>(path(type), { page, pageSize }),
    placeholderData: (previous) => previous,
    // Còn lần xuất đang chạy thì poll; xong hết thì dừng.
    refetchInterval: (q) =>
      q.state.data?.items.some((j) => j.status === 'Queued' || j.status === 'Running')
        ? 3000
        : false,
  });
}

export interface RequestReportInput {
  roundId?: number;
  termId?: number;
  format: ReportFormat;
}

export function useRequestReport(type: ReportType) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: RequestReportInput) =>
      apiRequest<ReportJob>({ method: 'POST', url: path(type), data }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: [...RPT, 'jobs', type] }),
  });
}

export function downloadReport(type: ReportType, job: ReportJob) {
  return apiDownload(`${path(type)}/${job.id}/file`, job.fileName ?? `report-${job.id}`);
}

/** FR-RPT-03 — mảng rỗng là câu trả lời hợp lệ (BR-23), không phải lỗi. */
export function useMyResults() {
  return useQuery({
    queryKey: [...RPT, 'my-results'],
    queryFn: () => apiRequest<MyResult[]>({ method: 'GET', url: '/me/results' }),
  });
}

/** Con số trên chuông: endpoint riêng, rẻ; chỉ gọi khi đã đăng nhập. */
export function useUnreadCount() {
  const signedIn = !!useSession((s) => s.session);
  return useQuery({
    queryKey: [...RPT, 'unread'],
    queryFn: () =>
      apiRequest<UnreadNotificationCount>({ method: 'GET', url: '/me/notifications/unread-count' }),
    enabled: signedIn,
    refetchInterval: 60_000,
  });
}

export function useNotifications(unreadOnly: boolean, page: number, pageSize: number) {
  return useQuery({
    queryKey: [...RPT, 'notifications', unreadOnly, page, pageSize],
    queryFn: () => apiPaged<AppNotification>('/me/notifications', { unreadOnly, page, pageSize }),
  });
}

/** `read` idempotent: bấm đôi không phải lỗi. Cả hai đường làm mới danh sách lẫn chuông. */
export function useMarkRead() {
  const queryClient = useQueryClient();
  const refresh = () => queryClient.invalidateQueries({ queryKey: RPT });
  const one = useMutation({
    mutationFn: (id: number) =>
      apiRequest<AppNotification>({ method: 'POST', url: `/me/notifications/${id}/read` }),
    onSuccess: refresh,
  });
  const all = useMutation({
    mutationFn: () =>
      apiRequest<MarkAllNotificationsReadResult>({
        method: 'POST',
        url: '/me/notifications/read-all',
      }),
    onSuccess: refresh,
  });
  return { one, all };
}
