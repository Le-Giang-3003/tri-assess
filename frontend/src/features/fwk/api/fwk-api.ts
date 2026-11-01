import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { apiPaged, apiRequest } from '@/lib/api-client';

import type {
  Claim,
  ClaimRequest,
  ClaimSourceRequest,
  CreateFrameworkBody,
  Framework,
  FrameworkDiff,
  FrameworkHistory,
  FrameworkListItem,
  FrameworkQuery,
  FrameworkUsage,
  FrameworkVersionCreated,
  PublishPreflight,
  ScoreComponentRequest,
  ScoreComponentSet,
  StandardRefRequest,
  UpdateFrameworkBody,
} from '../types';

// Mọi thao tác ghi của FWK làm mới cả nhánh ['fwk'] — kể cả preflight, để danh sách việc còn
// thiếu trên màn soạn luôn khớp với lần ghi vừa xong (FR-FWK-04).
const FWK = ['fwk'] as const;

function useFwkMutation<TVars, TData>(fn: (vars: TVars) => Promise<TData>) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: fn,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: FWK }),
  });
}

// ---- Khung — FR-FWK-01 ----

export function useFrameworks(params: FrameworkQuery) {
  return useQuery({
    queryKey: [...FWK, 'list', params],
    queryFn: () => apiPaged<FrameworkListItem>('/frameworks', params),
  });
}

export function useFramework(id: number | undefined) {
  return useQuery({
    queryKey: [...FWK, 'framework', id],
    queryFn: () => apiRequest<Framework>({ method: 'GET', url: `/frameworks/${id}` }),
    enabled: !!id,
  });
}

export const useCreateFramework = () =>
  useFwkMutation((body: CreateFrameworkBody) =>
    apiRequest<Framework>({ method: 'POST', url: '/frameworks', data: body }),
  );

export const useUpdateFramework = (id: number) =>
  useFwkMutation((body: UpdateFrameworkBody) =>
    apiRequest<Framework>({ method: 'PATCH', url: `/frameworks/${id}`, data: body }),
  );

// ---- Nhận định — FR-FWK-01, 02, 03 ----

/** Bộ nhận định không phân trang. Màn soạn đọc `claims` của khung; hook này cho nơi chỉ cần nhận định. */
export function useClaims(frameworkId: number | undefined) {
  return useQuery({
    queryKey: [...FWK, 'claims', frameworkId],
    queryFn: () => apiRequest<Claim[]>({ method: 'GET', url: `/frameworks/${frameworkId}/claims` }),
    enabled: !!frameworkId,
  });
}

export const useCreateClaim = (frameworkId: number) =>
  useFwkMutation((body: ClaimRequest) =>
    apiRequest<Claim>({ method: 'POST', url: `/frameworks/${frameworkId}/claims`, data: body }),
  );

export const useUpdateClaim = (claimId: number) =>
  useFwkMutation((body: ClaimRequest) =>
    apiRequest<Claim>({ method: 'PUT', url: `/claims/${claimId}`, data: body }),
  );

export const useDeleteClaim = () =>
  useFwkMutation((claimId: number) =>
    apiRequest<void>({ method: 'DELETE', url: `/claims/${claimId}` }),
  );

export const useReplaceClaimSources = (claimId: number) =>
  useFwkMutation((sources: ClaimSourceRequest[]) =>
    apiRequest<Claim>({ method: 'PUT', url: `/claims/${claimId}/sources`, data: { sources } }),
  );

export const useReplaceStandardRefs = (claimId: number) =>
  useFwkMutation((standardRefs: StandardRefRequest[]) =>
    apiRequest<Claim>({
      method: 'PUT',
      url: `/claims/${claimId}/standard-refs`,
      data: { standardRefs },
    }),
  );

// ---- Ma trận điểm — FR-FWK-01 [v1.1] ----

export function useScoreComponents(frameworkId: number | undefined) {
  return useQuery({
    queryKey: [...FWK, 'score-components', frameworkId],
    queryFn: () =>
      apiRequest<ScoreComponentSet>({
        method: 'GET',
        url: `/frameworks/${frameworkId}/score-components`,
      }),
    enabled: !!frameworkId,
  });
}

export const useReplaceScoreComponents = (frameworkId: number) =>
  useFwkMutation((components: ScoreComponentRequest[]) =>
    apiRequest<ScoreComponentSet>({
      method: 'PUT',
      url: `/frameworks/${frameworkId}/score-components`,
      data: { components },
    }),
  );

// ---- Publish và phiên bản — FR-FWK-04, 05 ----

export function usePublishPreflight(frameworkId: number | undefined, enabled = true) {
  return useQuery({
    queryKey: [...FWK, 'preflight', frameworkId],
    queryFn: () =>
      apiRequest<PublishPreflight>({
        method: 'GET',
        url: `/frameworks/${frameworkId}/publish/preflight`,
      }),
    enabled: !!frameworkId && enabled,
  });
}

export const usePublishFramework = (frameworkId: number) =>
  useFwkMutation(() =>
    apiRequest<Framework>({ method: 'POST', url: `/frameworks/${frameworkId}/publish` }),
  );

export const useCreateFrameworkVersion = (frameworkId: number) =>
  useFwkMutation((body: { name?: string; sourceDocument?: string }) =>
    apiRequest<FrameworkVersionCreated>({
      method: 'POST',
      url: `/frameworks/${frameworkId}/versions`,
      data: body,
    }),
  );

// ---- Lịch sử tiêu chí — FR-FWK-07 (chỉ đọc) ----

export function useFrameworkHistory(code: string | undefined) {
  return useQuery({
    queryKey: [...FWK, 'history', code],
    queryFn: () =>
      apiRequest<FrameworkHistory>({
        method: 'GET',
        url: `/framework-codes/${encodeURIComponent(code ?? '')}/history`,
      }),
    enabled: !!code,
  });
}

export function useFrameworkDiff(id: number | undefined, against: number | undefined) {
  return useQuery({
    queryKey: [...FWK, 'diff', id, against],
    queryFn: () =>
      apiRequest<FrameworkDiff>({
        method: 'GET',
        url: `/frameworks/${id}/diff`,
        params: { against },
      }),
    enabled: !!id && !!against && id !== against,
  });
}

export function useFrameworkUsages(id: number | undefined) {
  return useQuery({
    queryKey: [...FWK, 'usages', id],
    queryFn: () => apiRequest<FrameworkUsage>({ method: 'GET', url: `/frameworks/${id}/usages` }),
    enabled: !!id,
  });
}
