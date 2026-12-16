import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { apiRequest } from '@/lib/api-client';

import type {
  AiClaimResult,
  AiFinding,
  AiFindingStatus,
  AiRun,
  AiRunProcess,
  TermAiSettings,
  TriggerAiRunRequest,
} from '../types';

const AI = ['ai'] as const;
const active = (s?: string) => s === 'Queued' || s === 'Running';

/** FR-AI-01. Poll 3 giây khi có lần chạy đang dở; dừng khi Succeeded/Failed. */
export function useAiRuns(submissionId: number | undefined) {
  return useQuery({
    queryKey: [...AI, 'runs', submissionId],
    enabled: submissionId !== undefined,
    queryFn: () =>
      apiRequest<AiRun[]>({ method: 'GET', url: `/submissions/${submissionId}/ai-runs` }),
    refetchInterval: (q) => (q.state.data?.some((r) => active(r.status)) ? 3000 : false),
  });
}

export function useTriggerAiRun(submissionId: number) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: TriggerAiRunRequest) =>
      apiRequest<AiRun>({ method: 'POST', url: `/submissions/${submissionId}/ai-runs`, data }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: AI }),
  });
}

/** FR-AI-02. Hội đồng chưa khoá đánh giá nhận 403 FORBIDDEN_BEFORE_JUDGMENT_LOCK (BR-31). */
export function useAiClaimResults(runId: number, enabled: boolean) {
  return useQuery({
    queryKey: [...AI, 'claims', runId],
    enabled,
    retry: false,
    queryFn: () =>
      apiRequest<AiClaimResult[]>({ method: 'GET', url: `/ai-runs/${runId}/claim-results` }),
  });
}

/** FR-AI-05. Bị BR-31 che như kết quả nhận định: hội đồng chưa khoá đánh giá nhận 403. */
export function useAiRunProcess(runId: number, enabled: boolean) {
  return useQuery({
    queryKey: [...AI, 'process', runId],
    enabled,
    retry: false,
    queryFn: () => apiRequest<AiRunProcess>({ method: 'GET', url: `/ai-runs/${runId}/process` }),
  });
}

export function useAiFindings(runId: number, enabled: boolean, status?: AiFindingStatus) {
  return useQuery({
    queryKey: [...AI, 'findings', runId, status ?? 'all'],
    enabled,
    retry: false,
    queryFn: () =>
      apiRequest<AiFinding[]>({
        method: 'GET',
        url: `/ai-runs/${runId}/findings`,
        params: status ? { status } : undefined,
      }),
  });
}

/** FR-AI-04. Một lần đã xét thì không xét lại (409 AI_FINDING_ALREADY_REVIEWED). */
export function useReviewAiFinding() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({
      id,
      action,
      note,
    }: {
      id: number;
      action: 'confirm' | 'dismiss';
      note?: string;
    }) =>
      apiRequest<AiFinding>({
        method: 'POST',
        url: `/ai-findings/${id}/${action}`,
        data: { note: note?.trim() || null },
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: AI }),
  });
}

/** FR-AI-05 — Admin. */
export function useTermAiSettings(termId: number | undefined) {
  return useQuery({
    queryKey: [...AI, 'settings', termId],
    enabled: termId !== undefined,
    queryFn: () =>
      apiRequest<TermAiSettings>({ method: 'GET', url: `/terms/${termId}/ai-settings` }),
  });
}

export function useUpdateTermAiSettings(termId: number) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (aiEnabled: boolean) =>
      apiRequest<TermAiSettings>({
        method: 'PUT',
        url: `/terms/${termId}/ai-settings`,
        data: { aiEnabled },
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: [...AI, 'settings', termId] }),
  });
}
