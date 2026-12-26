import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { type OnUploadProgress } from '@/hooks/useUploadProgress';
import { apiDownload, apiRequest } from '@/lib/api-client';

import type {
  ArtifactType,
  CreateArtifactTypeRequest,
  RegisterTeamRepositoryRequest,
  Submission,
  SubmissionArtifact,
  TeamRepository,
  UpdateArtifactTypeRequest,
  UploadArtifactForm,
} from '../types';

// Gốc query key của module EVD — docs/api/evd.md
const EVD = ['evd'] as const;

function useEvdMutation<TVars, TData>(fn: (vars: TVars) => Promise<TData>) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: fn,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: EVD }),
  });
}

// ---- Danh mục tag tài liệu — FR-EVD-06 ----

export function useArtifactTypes(includeInactive = false) {
  return useQuery({
    queryKey: [...EVD, 'artifact-types', includeInactive],
    queryFn: () =>
      apiRequest<ArtifactType[]>({
        method: 'GET',
        url: '/artifact-types',
        params: includeInactive ? { includeInactive: true } : undefined,
      }),
  });
}

export const useCreateArtifactType = () =>
  useEvdMutation((body: CreateArtifactTypeRequest) =>
    apiRequest<ArtifactType>({
      method: 'POST',
      url: '/artifact-types',
      data: body,
    }),
  );

export const useUpdateArtifactType = (code: string) =>
  useEvdMutation((body: UpdateArtifactTypeRequest) =>
    apiRequest<ArtifactType>({
      method: 'PATCH',
      url: `/artifact-types/${encodeURIComponent(code)}`,
      data: body,
    }),
  );

// ---- Bộ minh chứng & tài liệu — FR-EVD-01, FR-EVD-02, FR-EVD-03, FR-EVD-04, FR-EVD-08 ----

export function useSubmission(roundId: number | undefined, teamId: number | undefined) {
  return useQuery({
    queryKey: [...EVD, 'submission', roundId, teamId],
    queryFn: () =>
      apiRequest<Submission>({
        method: 'GET',
        url: `/rounds/${roundId}/teams/${teamId}/submission`,
      }),
    enabled: !!roundId && !!teamId,
  });
}

export const useUploadArtifact = (roundId: number, teamId: number) =>
  useEvdMutation((form: UploadArtifactForm & { onUploadProgress: OnUploadProgress }) => {
    const formData = new FormData();
    formData.append('artifactTypeCode', form.artifactTypeCode);
    if (form.file) formData.append('file', form.file);
    if (form.externalUrl) formData.append('externalUrl', form.externalUrl);
    if (form.changeNote) formData.append('changeNote', form.changeNote);

    return apiRequest<SubmissionArtifact>({
      method: 'POST',
      url: `/rounds/${roundId}/teams/${teamId}/submission/artifacts`,
      data: formData,
      onUploadProgress: form.onUploadProgress,
    });
  });

export function useSubmissionArtifacts(
  submissionId: number | undefined,
  artifactTypeCode?: string,
) {
  return useQuery({
    queryKey: [...EVD, 'submission-artifacts', submissionId, artifactTypeCode],
    queryFn: () =>
      apiRequest<SubmissionArtifact[]>({
        method: 'GET',
        url: `/submissions/${submissionId}/artifacts`,
        params: artifactTypeCode ? { artifactTypeCode } : undefined,
      }),
    enabled: !!submissionId,
  });
}

/** Tải file tài liệu do hệ thống lưu (FR-EVD-03) */
export async function downloadArtifactFile(artifactId: number, fallbackName = 'artifact-file') {
  await apiDownload(`/artifacts/${artifactId}/file`, fallbackName);
}

export const useFinalizeSubmission = (submissionId: number) =>
  useEvdMutation(() =>
    apiRequest<Submission>({
      method: 'POST',
      url: `/submissions/${submissionId}/finalize`,
    }),
  );

export const useUnfinalizeSubmission = (submissionId: number) =>
  useEvdMutation(() =>
    apiRequest<Submission>({
      method: 'POST',
      url: `/submissions/${submissionId}/unfinalize`,
    }),
  );

// ---- Đăng ký repository GitHub — FR-EVD-07 ----

export function useTeamRepository(teamId: number | undefined) {
  return useQuery({
    queryKey: [...EVD, 'repository', teamId],
    queryFn: () =>
      apiRequest<TeamRepository | null>({
        method: 'GET',
        url: `/teams/${teamId}/repository`,
      }),
    enabled: !!teamId,
  });
}

export const useRegisterTeamRepository = (teamId: number) =>
  useEvdMutation((body: RegisterTeamRepositoryRequest) =>
    apiRequest<TeamRepository>({
      method: 'POST',
      url: `/teams/${teamId}/repository`,
      data: body,
    }),
  );
