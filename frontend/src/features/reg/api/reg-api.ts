import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { useMe } from '@/features/auth/api/auth-api';
import { pickMyTeam, useMyTeam } from '@/hooks/useMyTeam';
import { type OnUploadProgress } from '@/hooks/useUploadProgress';
import { apiDownload, apiRequest } from '@/lib/api-client';

export { pickMyTeam, useMyTeam };

import type {
  DemoWorkflow,
  DemoWorkflowSet,
  FeaturePriority,
  RegistrationChangeType,
  RegistrationVersion,
  RegistrationVersionDetail,
  TraceabilityMatrix,
  UseCase,
  UseCaseTeamStatus,
} from '../types';

// Mọi ghi của REG làm mới cả nhánh ['reg'] — danh sách nhỏ, giới hạn trong một nhóm (docs/api/reg.md).
const REG = ['reg'] as const;

function useRegMutation<TVars, TData>(fn: (vars: TVars) => Promise<TData>) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: fn,
    onSettled: () => queryClient.invalidateQueries({ queryKey: REG }),
  });
}

// ---- Phiên bản phiếu — FR-REG-01…05 ----

export function useRegistrationVersions(teamId: number) {
  return useQuery({
    queryKey: [...REG, teamId, 'versions'],
    queryFn: () =>
      apiRequest<RegistrationVersion[]>({
        method: 'GET',
        url: `/teams/${teamId}/registration-versions`,
      }),
  });
}

export function useRegistrationVersion(id: number | null) {
  return useQuery({
    queryKey: [...REG, 'version', id],
    queryFn: () =>
      apiRequest<RegistrationVersionDetail>({ method: 'GET', url: `/registration-versions/${id}` }),
    enabled: id !== null,
  });
}

/** File phiếu của một phiên bản — endpoint không dùng envelope. */
export const useDownloadRegistrationForm = () =>
  useMutation({
    mutationFn: (v: { id: number; fileName: string }) =>
      apiDownload(`/registration-versions/${v.id}/file`, v.fileName),
  });

export interface FeatureInput {
  code: string;
  title: string;
  actorName: string;
  priority: FeaturePriority;
  isOutOfScope: boolean;
}

export interface ChangeInput {
  changeType: RegistrationChangeType;
  description: string;
  reasonActionItemId?: number;
  reference?: string;
}

/** FR-REG-01 · Nạp phiếu v1.0: file và tính năng trong cùng một lần gọi, cú pháp form `features[n].code`. */
export const useUploadInitialVersion = (teamId: number) =>
  useRegMutation(
    ({
      file,
      features,
      onUploadProgress,
    }: {
      file: File;
      features: FeatureInput[];
      onUploadProgress: OnUploadProgress;
    }) => {
      const form = new FormData();
      form.append('file', file);
      features.forEach((f, i) => {
        form.append(`features[${i}].code`, f.code);
        form.append(`features[${i}].title`, f.title);
        form.append(`features[${i}].actorName`, f.actorName);
        form.append(`features[${i}].priority`, f.priority);
        form.append(`features[${i}].isOutOfScope`, String(f.isOutOfScope));
      });
      return apiRequest<RegistrationVersionDetail>({
        method: 'POST',
        url: `/teams/${teamId}/registration-versions/v1`,
        data: form,
        onUploadProgress,
      });
    },
  );

export const useCreateVersion = (teamId: number) =>
  useRegMutation(() =>
    apiRequest<RegistrationVersionDetail>({
      method: 'POST',
      url: `/teams/${teamId}/registration-versions`,
    }),
  );

export const usePatchVersion = (id: number) =>
  useRegMutation((body: { features?: FeatureInput[]; changes?: ChangeInput[] }) =>
    apiRequest<RegistrationVersionDetail>({
      method: 'PATCH',
      url: `/registration-versions/${id}`,
      data: body,
    }),
  );

export const useSubmitVersion = (id: number) =>
  useRegMutation(
    ({ file, onUploadProgress }: { file: File; onUploadProgress: OnUploadProgress }) => {
      const form = new FormData();
      form.append('file', file);
      return apiRequest<RegistrationVersion>({
        method: 'POST',
        url: `/registration-versions/${id}/submit`,
        data: form,
        onUploadProgress,
      });
    },
  );

/** FR-REG-04, 05 · Việc của GVHD trên một phiên bản. */
export const useReviewVersion = (id: number) =>
  useRegMutation(
    ({ action, comment }: { action: 'approve' | 'return' | 'baseline'; comment?: string }) =>
      apiRequest<RegistrationVersion>({
        method: 'POST',
        url: `/registration-versions/${id}/${action}`,
        data: action === 'return' ? { comment } : undefined,
      }),
  );

// ---- Sổ use case — FR-REG-06, 07 ----

export function useUseCases(teamId: number, includeDropped: boolean) {
  return useQuery({
    queryKey: [...REG, teamId, 'use-cases', includeDropped],
    queryFn: () =>
      apiRequest<UseCase[]>({
        method: 'GET',
        url: `/teams/${teamId}/use-cases`,
        params: { includeDropped },
      }),
  });
}

export interface UseCaseBody {
  code?: string;
  name?: string;
  featureId?: number;
  clearFeature?: boolean;
  registeredInReport3?: boolean;
  transactionCount?: number;
  teamStatus?: UseCaseTeamStatus;
  changeNote?: string;
}

export const useCreateUseCase = (teamId: number) =>
  useRegMutation((body: UseCaseBody) =>
    apiRequest<UseCase>({ method: 'POST', url: `/teams/${teamId}/use-cases`, data: body }),
  );

export const usePatchUseCase = () =>
  useRegMutation(({ id, ...body }: UseCaseBody & { id: number }) =>
    apiRequest<UseCase>({ method: 'PATCH', url: `/use-cases/${id}`, data: body }),
  );

/** Rỗng = xác nhận mọi use case chưa bị bỏ. */
export const useConfirmUseCases = (teamId: number) =>
  useRegMutation((useCaseIds: number[]) =>
    apiRequest<UseCase[]>({
      method: 'POST',
      url: `/teams/${teamId}/use-cases/confirm`,
      data: { useCaseIds },
    }),
  );

// ---- Demo workflow — FR-REG-08, 09 ----

export function useDemoWorkflows(teamId: number) {
  return useQuery({
    queryKey: [...REG, teamId, 'workflows'],
    queryFn: () =>
      apiRequest<DemoWorkflowSet>({ method: 'GET', url: `/teams/${teamId}/demo-workflows` }),
  });
}

export interface WorkflowBody {
  code?: string;
  title?: string;
  actors?: string;
  preconditions?: string;
  expectedResult?: string;
  hasExceptionBranch?: boolean;
  durationMinutes?: number;
  presenterStudentId?: number;
  clearPresenter?: boolean;
  sortOrder?: number;
  useCaseIds?: number[];
  changeNote?: string;
}

export const useCreateWorkflow = (teamId: number) =>
  useRegMutation((body: WorkflowBody) =>
    apiRequest<DemoWorkflow>({
      method: 'POST',
      url: `/teams/${teamId}/demo-workflows`,
      data: body,
    }),
  );

export const usePatchWorkflow = () =>
  useRegMutation(({ id, ...body }: WorkflowBody & { id: number }) =>
    apiRequest<DemoWorkflow>({ method: 'PATCH', url: `/demo-workflows/${id}`, data: body }),
  );

export const useDeleteWorkflow = () =>
  useRegMutation((id: number) =>
    apiRequest<void>({ method: 'DELETE', url: `/demo-workflows/${id}` }),
  );

export const useFreezeWorkflows = (teamId: number) =>
  useRegMutation(() =>
    apiRequest<DemoWorkflowSet>({ method: 'POST', url: `/teams/${teamId}/demo-workflows/freeze` }),
  );

// ---- Ma trận truy vết — FR-REG-10 ----

export function useTraceability(teamId: number) {
  return useQuery({
    queryKey: [...REG, teamId, 'traceability'],
    queryFn: () =>
      apiRequest<TraceabilityMatrix>({
        method: 'GET',
        url: `/teams/${teamId}/traceability-matrix`,
      }),
  });
}

/** `.xlsx` — endpoint không dùng envelope. */
export const useExportTraceability = (teamId: number) =>
  useMutation({
    mutationFn: () =>
      apiDownload(`/teams/${teamId}/traceability-matrix/export`, `traceability-${teamId}.xlsx`),
  });

/**
 * Người đang xem làm được gì với một nhóm — đọc `roles` + `assignments` của `/auth/me`. Chỉ để
 * ẩn/hiện nút (docs/api/README.md §1.6); server vẫn kiểm cả hai lớp ở mọi request.
 */
export function useTeamAccess(teamId: number) {
  const me = useMe();
  const roles = me.data?.roles ?? [];
  const a = me.data?.assignments;
  const membership = a?.teams.find((t) => t.teamId === teamId);
  const isStudent = roles.includes('Student');
  return {
    ready: !!me.data,
    isLeader: isStudent && !!membership?.isLeader,
    /** Sinh viên thuộc nhóm nhưng không phải Leader — chỉ đọc. */
    isMember: isStudent && !!membership && !membership.isLeader,
    isSupervisor:
      roles.includes('Lecturer') && !!a?.supervisedTeams.some((t) => t.teamId === teamId),
    /** Vai Reviewer ở một lượt chưa huỷ của nhóm — phạm vi NHÓM, không phải một buổi (FR-REG-09). */
    isReviewer:
      roles.includes('Lecturer') &&
      !!a?.councilMemberships.some(
        (c) =>
          c.councilRole === 'Reviewer' &&
          c.sessions.some((x) => x.teamId === teamId && x.status !== 'Cancelled'),
      ),
    isPm: roles.includes('ProgramManager'),
  };
}
