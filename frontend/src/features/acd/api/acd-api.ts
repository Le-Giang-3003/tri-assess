import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { type OnUploadProgress } from '@/hooks/useUploadProgress';
import { apiPaged, apiRequest } from '@/lib/api-client';
import type { CouncilRole, MilestoneType } from '@/types/auth';

import type {
  ClonePreview,
  CloneResult,
  FrameworkOption,
  FrameworkStrategy,
  ImportBatch,
  OgaComponentSet,
  Round,
  RoundRequiredArtifactTypes,
  RoundStatus,
  TeamDetail,
  TeamListItem,
  TeamStatus,
  Term,
  TermStatus,
  TransitionPreflight,
  TransitionResult,
} from '../types';

// Mọi thao tác ghi của ACD làm mới cả nhánh ['acd'] — dữ liệu nhỏ, đúng hơn là tinh chỉnh từng khoá.
const ACD = ['acd'] as const;

function useAcdMutation<TVars, TData>(fn: (vars: TVars) => Promise<TData>) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: fn,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ACD }),
  });
}

// ---- Kỳ học — FR-ACD-01, FR-ACD-07 ----

/** Mọi kỳ, mới nhất trước — đủ cho ô chọn kỳ (một chương trình có vài kỳ mỗi năm). */
export function useTerms() {
  return useQuery({
    queryKey: [...ACD, 'terms'],
    queryFn: async () => (await apiPaged<Term>('/terms', { page: 1, pageSize: 200 })).items,
  });
}

export function useTerm(id: number) {
  return useQuery({
    queryKey: [...ACD, 'term', id],
    queryFn: () => apiRequest<Term>({ method: 'GET', url: `/terms/${id}` }),
  });
}

export interface TermBody {
  code?: string;
  name?: string;
  startDate?: string;
  endDate?: string;
  baselineDeadline?: string;
  clearBaselineDeadline?: boolean;
  status?: TermStatus;
}

export const useCreateTerm = () =>
  useAcdMutation((body: TermBody) =>
    apiRequest<Term>({ method: 'POST', url: '/terms', data: body }),
  );

export const useUpdateTerm = (id: number) =>
  useAcdMutation((body: TermBody) =>
    apiRequest<Term>({ method: 'PATCH', url: `/terms/${id}`, data: body }),
  );

export const useDeleteTerm = () =>
  useAcdMutation((id: number) => apiRequest<void>({ method: 'DELETE', url: `/terms/${id}` }));

export function useOgaComponents(termId: number | undefined) {
  return useQuery({
    queryKey: [...ACD, 'oga', termId],
    queryFn: () =>
      apiRequest<OgaComponentSet>({ method: 'GET', url: `/terms/${termId}/oga-components` }),
    enabled: !!termId,
  });
}

export const useSaveOgaComponents = (termId: number) =>
  useAcdMutation(
    (
      components: Array<{
        reportNo: number;
        name: string;
        weightPercent: number;
        minPartScore: number;
      }>,
    ) =>
      apiRequest<OgaComponentSet>({
        method: 'PUT',
        url: `/terms/${termId}/oga-components`,
        data: { components },
      }),
  );

// ---- Import — FR-ACD-02, FR-ACD-06 (chạy nền, README §1.7) ----

export function useImports(termId: number | undefined) {
  return useQuery({
    queryKey: [...ACD, 'imports', termId],
    queryFn: () => apiRequest<ImportBatch[]>({ method: 'GET', url: `/terms/${termId}/imports` }),
    enabled: !!termId,
  });
}

const POLL_MS = 1500;

/** Một lần import; poll tới khi rời `Processing`. */
export function useImportBatch(id: number | null) {
  const queryClient = useQueryClient();
  return useQuery({
    queryKey: [...ACD, 'import-batch', id],
    queryFn: async () => {
      const batch = await apiRequest<ImportBatch>({ method: 'GET', url: `/import-batches/${id}` });
      // Xong rồi thì lịch sử import và danh sách nhóm của kỳ cũng đã đổi.
      if (batch.status !== 'Processing') {
        void queryClient.invalidateQueries({ queryKey: [...ACD, 'imports'] });
        void queryClient.invalidateQueries({ queryKey: [...ACD, 'teams'] });
      }
      return batch;
    },
    enabled: id !== null,
    refetchInterval: (query) => (query.state.data?.status === 'Processing' ? POLL_MS : false),
  });
}

export const useStartImport = (termId: number) =>
  useAcdMutation(
    ({
      kind,
      file,
      onUploadProgress,
    }: {
      kind: 'lecturers' | 'teams';
      file: File;
      onUploadProgress: OnUploadProgress;
    }) => {
      const form = new FormData();
      form.append('file', file);
      return apiRequest<ImportBatch>({
        method: 'POST',
        url: `/terms/${termId}/imports/${kind}`,
        data: form,
        onUploadProgress,
      });
    },
  );

// ---- Nhóm — FR-ACD-03, FR-ACD-05 ----

export interface TeamQuery {
  q?: string;
  status?: TeamStatus;
  missingLeader?: boolean;
  missingSupervisor?: boolean;
  sort?: string;
  page?: number;
  pageSize?: number;
}

export function useTeams(termId: number | undefined, params: TeamQuery) {
  return useQuery({
    queryKey: [...ACD, 'teams', termId, params],
    queryFn: () => apiPaged<TeamListItem>(`/terms/${termId}/teams`, params),
    enabled: !!termId,
    placeholderData: (previous) => previous,
  });
}

export function useTeam(id: number | undefined) {
  return useQuery({
    queryKey: [...ACD, 'team', id],
    queryFn: () => apiRequest<TeamDetail>({ method: 'GET', url: `/teams/${id}` }),
    enabled: !!id,
  });
}

export interface TeamBody {
  projectCode?: string;
  nameEn?: string;
  nameVi?: string | null;
  description?: string;
  status?: TeamStatus;
  members?: Array<{ studentId: number; isLeader: boolean }>;
  supervisors?: Array<{ lecturerId: number; isPrimary: boolean }>;
}

export const useCreateTeam = (termId: number) =>
  useAcdMutation((body: TeamBody) =>
    apiRequest<TeamDetail>({ method: 'POST', url: `/terms/${termId}/teams`, data: body }),
  );

export const useUpdateTeam = (id: number) =>
  useAcdMutation((body: TeamBody) =>
    apiRequest<TeamDetail>({ method: 'PATCH', url: `/teams/${id}`, data: body }),
  );

/** FR-ACD-05 · Leader sửa mô tả đề tài; rỗng = gỡ. */
export const useUpdateTeamDescription = (id: number) =>
  useAcdMutation((description: string) =>
    apiRequest<TeamDetail>({
      method: 'PATCH',
      url: `/teams/${id}/description`,
      data: { description: description.trim() || null },
    }),
  );

// ---- Chuỗi mốc — FR-ACD-04, 08, 09 ----

export function useRounds(termId: number | undefined) {
  return useQuery({
    queryKey: [...ACD, 'rounds', termId],
    queryFn: () => apiRequest<Round[]>({ method: 'GET', url: `/terms/${termId}/rounds` }),
    enabled: !!termId,
  });
}

export function useRound(id: number) {
  return useQuery({
    queryKey: [...ACD, 'round', id],
    queryFn: () => apiRequest<Round>({ method: 'GET', url: `/rounds/${id}` }),
    enabled: id > 0,
  });
}

export type RoundBody = Partial<
  Omit<
    Round,
    'id' | 'termId' | 'framework' | 'status' | 'councilRoles' | 'isConfigurable' | 'createdAt'
  >
> & {
  frameworkId?: number;
  clearSlotRegistrationDeadline?: boolean;
  clearMaxSessionsPerLecturer?: boolean;
};

/**
 * Khung Published cùng loại mốc — ô chọn khung của mốc (FR-ACD-04). Mốc Bảo vệ lần 2 không có khung
 * riêng nên không gọi. Một loại mốc có vài phiên bản, 200 là dư.
 */
export function usePublishedFrameworks(milestoneType: MilestoneType | undefined) {
  return useQuery({
    queryKey: [...ACD, 'frameworks', milestoneType],
    queryFn: async () =>
      (
        await apiPaged<FrameworkOption>('/frameworks', {
          status: 'Published',
          milestoneType,
          page: 1,
          pageSize: 200,
        })
      ).items,
    enabled: !!milestoneType && milestoneType !== 'SecondDefense',
  });
}

export const useCreateRound = (termId: number) =>
  useAcdMutation((body: RoundBody) =>
    apiRequest<Round>({ method: 'POST', url: `/terms/${termId}/rounds`, data: body }),
  );

export const useDeleteRounds = (termId: number) =>
  useAcdMutation((roundIds: number[]) =>
    apiRequest<void>({ method: 'POST', url: `/terms/${termId}/rounds/delete`, data: { roundIds } }),
  );

export const useUpdateRound = (id: number) =>
  useAcdMutation((body: RoundBody) =>
    apiRequest<Round>({ method: 'PATCH', url: `/rounds/${id}`, data: body }),
  );

export const useSetCouncilRoles = (id: number) =>
  useAcdMutation((roles: Array<{ councilRole: CouncilRole; memberCount: number }>) =>
    apiRequest<Round>({ method: 'PUT', url: `/rounds/${id}/council-roles`, data: { roles } }),
  );

export function useRequiredArtifactTypes(id: number) {
  return useQuery({
    queryKey: [...ACD, 'round', id, 'artifact-types'],
    queryFn: () =>
      apiRequest<RoundRequiredArtifactTypes>({
        method: 'GET',
        url: `/rounds/${id}/required-artifact-types`,
      }),
  });
}

export const useSetRequiredArtifactTypes = (id: number) =>
  useAcdMutation((artifactTypeCodes: string[]) =>
    apiRequest<Round>({
      method: 'PUT',
      url: `/rounds/${id}/required-artifact-types`,
      data: { artifactTypeCodes },
    }),
  );

export function usePreflight(id: number) {
  return useQuery({
    queryKey: [...ACD, 'round', id, 'preflight'],
    queryFn: () =>
      apiRequest<TransitionPreflight>({
        method: 'GET',
        url: `/rounds/${id}/transitions/preflight`,
      }),
  });
}

export const useTransitionRound = (id: number) =>
  useAcdMutation((body: { to: RoundStatus; reason?: string }) =>
    apiRequest<TransitionResult>({ method: 'POST', url: `/rounds/${id}/transitions`, data: body }),
  );

export function useClonePreview(
  targetTermId: number | undefined,
  sourceTermId: number | null,
  frameworkStrategy: FrameworkStrategy,
) {
  return useQuery({
    queryKey: [...ACD, 'clone-preview', targetTermId, sourceTermId, frameworkStrategy],
    queryFn: () =>
      apiRequest<ClonePreview>({
        method: 'GET',
        url: `/terms/${targetTermId}/rounds/clone-preview`,
        params: { sourceTermId, frameworkStrategy },
      }),
    enabled: !!targetTermId && sourceTermId !== null,
  });
}

export const useCloneRounds = (targetTermId: number) =>
  useAcdMutation((body: { sourceTermId: number; frameworkStrategy: FrameworkStrategy }) =>
    apiRequest<CloneResult>({
      method: 'POST',
      url: `/terms/${targetTermId}/rounds/clone`,
      data: body,
    }),
  );
