import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { apiRequest } from '@/lib/api-client';

import type {
  AttendanceInput,
  AttendanceSet,
  ContributionInput,
  ContributionSet,
  DemoIssueSet,
  DemoIssueSeverity,
  DemoResult,
  DemoResultSet,
  EvidenceDossier,
  ExternalJudgmentSet,
  IndividualEligibility,
  InternalJudgmentSet,
  ManualJudgmentInput,
  MinuteSet,
  OgaScoreInput,
  OgaScoreSet,
  ReviewSessionState,
} from '../types';

const OBS = ['obs'] as const;
const team = (roundId: number, teamId: number) => `/rounds/${roundId}/teams/${teamId}`;
const session = (id: number) => `/review-sessions/${id}`;

/** Mọi đường ghi nạp lại cả module: một cú ghi đổi nhiều bảng (điều kiện cá nhân, trạng thái buổi). */
function useObsMutation<TVars, TData>(fn: (vars: TVars) => Promise<TData>) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: fn,
    onSuccess: () => {
      // Backend tính lại kết quả nhận định trong cùng lần ghi (NFR-03), nên ma trận nạp lại là đúng ngay.
      void queryClient.invalidateQueries({ queryKey: ['tri'] });
      return queryClient.invalidateQueries({ queryKey: OBS });
    },
  });
}

// ── Trụ Internal, đóng góp, OGA, điều kiện cá nhân (GVHD, nhóm) ─────────────────────────────────

export function useInternalJudgments(roundId: number | undefined, teamId: number) {
  return useQuery({
    queryKey: [...OBS, 'internal', roundId, teamId],
    queryFn: () =>
      apiRequest<InternalJudgmentSet>({
        method: 'GET',
        url: `${team(roundId!, teamId)}/internal-judgments`,
      }),
    enabled: !!roundId,
  });
}

export function useSaveInternalJudgments(roundId: number, teamId: number) {
  return useObsMutation((claims: ManualJudgmentInput[]) =>
    apiRequest<InternalJudgmentSet>({
      method: 'PUT',
      url: `${team(roundId, teamId)}/internal-judgments`,
      data: { claims },
    }),
  );
}

export function useContributions(roundId: number | undefined, teamId: number) {
  return useQuery({
    queryKey: [...OBS, 'contributions', roundId, teamId],
    queryFn: () =>
      apiRequest<ContributionSet>({
        method: 'GET',
        url: `${team(roundId!, teamId)}/contributions`,
      }),
    enabled: !!roundId,
  });
}

export function useSaveContributions(roundId: number, teamId: number) {
  return useObsMutation((rows: ContributionInput[]) =>
    apiRequest<ContributionSet>({
      method: 'PUT',
      url: `${team(roundId, teamId)}/contributions`,
      data: { rows },
    }),
  );
}

export function useConfirmContributions(roundId: number, teamId: number) {
  return useObsMutation(() =>
    apiRequest<ContributionSet>({
      method: 'POST',
      url: `${team(roundId, teamId)}/contributions/confirm`,
    }),
  );
}

export function useOgaScores(teamId: number) {
  return useQuery({
    queryKey: [...OBS, 'oga', teamId],
    queryFn: () => apiRequest<OgaScoreSet>({ method: 'GET', url: `/teams/${teamId}/oga-scores` }),
  });
}

export function useSaveOgaScores(teamId: number) {
  return useObsMutation((scores: OgaScoreInput[]) =>
    apiRequest<OgaScoreSet>({
      method: 'PUT',
      url: `/teams/${teamId}/oga-scores`,
      data: { scores },
    }),
  );
}

export function useIndividualEligibility(roundId: number | undefined, teamId: number) {
  return useQuery({
    queryKey: [...OBS, 'eligibility', roundId, teamId],
    queryFn: () =>
      apiRequest<IndividualEligibility[]>({
        method: 'GET',
        url: `${team(roundId!, teamId)}/individual-eligibility`,
      }),
    enabled: !!roundId,
  });
}

export function useDossier(submissionId: number | undefined) {
  return useQuery({
    queryKey: [...OBS, 'dossier', submissionId],
    queryFn: () =>
      apiRequest<EvidenceDossier>({ method: 'GET', url: `/submissions/${submissionId}/dossier` }),
    enabled: !!submissionId,
  });
}

// ── Buổi review (hội đồng) ──────────────────────────────────────────────────────────────────────

export function useExternalJudgments(sessionId: number) {
  return useQuery({
    queryKey: [...OBS, 'external', sessionId],
    queryFn: () =>
      apiRequest<ExternalJudgmentSet>({
        method: 'GET',
        url: `${session(sessionId)}/external-judgments`,
      }),
  });
}

export function useSaveExternalJudgments(sessionId: number) {
  return useObsMutation((claims: ManualJudgmentInput[]) =>
    apiRequest<ExternalJudgmentSet>({
      method: 'PUT',
      url: `${session(sessionId)}/external-judgments`,
      data: { claims },
    }),
  );
}

export function useDemoResults(sessionId: number) {
  return useQuery({
    queryKey: [...OBS, 'demo', sessionId],
    queryFn: () =>
      apiRequest<DemoResultSet>({ method: 'GET', url: `${session(sessionId)}/demo-results` }),
  });
}

export interface DemoResultsInput {
  demoBuildSha?: string | null;
  workflows: { workflowId: number; demoResult: DemoResult; demoNote?: string | null }[];
  useCases: {
    useCaseId: number;
    demoResult: DemoResult;
    demoTransactionsVerified?: boolean | null;
  }[];
}

export function useSaveDemoResults(sessionId: number) {
  return useObsMutation((body: DemoResultsInput) =>
    apiRequest<DemoResultSet>({
      method: 'PUT',
      url: `${session(sessionId)}/demo-results`,
      data: body,
    }),
  );
}

export function useDemoIssues(sessionId: number) {
  return useQuery({
    queryKey: [...OBS, 'issues', sessionId],
    queryFn: () =>
      apiRequest<DemoIssueSet>({ method: 'GET', url: `${session(sessionId)}/demo-issues` }),
  });
}

export interface DemoIssueInput {
  severity: DemoIssueSeverity;
  title: string;
  stepsToReproduce?: string | null;
  screenshotStorageKey?: string | null;
  workflowId?: number | null;
}

export function useCreateDemoIssue(sessionId: number) {
  return useObsMutation((body: DemoIssueInput) =>
    apiRequest<unknown>({ method: 'POST', url: `${session(sessionId)}/demo-issues`, data: body }),
  );
}

/** FR-OBS-06 — PATCH thay cả bản ghi (cùng body với POST); mọi thành viên hội đồng sửa được. */
export function useUpdateDemoIssue(sessionId: number) {
  return useObsMutation(({ id, ...body }: DemoIssueInput & { id: number }) =>
    apiRequest<unknown>({
      method: 'PATCH',
      url: `${session(sessionId)}/demo-issues/${id}`,
      data: body,
    }),
  );
}

export function useDeleteDemoIssue(sessionId: number) {
  return useObsMutation((issueId: number) =>
    apiRequest<unknown>({
      method: 'DELETE',
      url: `${session(sessionId)}/demo-issues/${issueId}`,
    }),
  );
}

export function useAttendance(sessionId: number) {
  return useQuery({
    queryKey: [...OBS, 'attendance', sessionId],
    queryFn: () =>
      apiRequest<AttendanceSet>({ method: 'GET', url: `${session(sessionId)}/attendance` }),
  });
}

export function useSaveAttendance(sessionId: number) {
  return useObsMutation((rows: AttendanceInput[]) =>
    apiRequest<AttendanceSet>({
      method: 'PUT',
      url: `${session(sessionId)}/attendance`,
      data: { rows },
    }),
  );
}

export type SessionAction = 'open' | 'lock-judgments' | 'close';

/** FR-OBS-10 — thứ tự mở → khoá → đóng. Sau khi khoá, nạp lại cả ANL: dashboard vừa được mở (BR-31). */
export function useSessionAction(sessionId: number) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (action: SessionAction) =>
      apiRequest<ReviewSessionState>({ method: 'POST', url: `${session(sessionId)}/${action}` }),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: OBS });
      void queryClient.invalidateQueries({ queryKey: ['anl'] });
      void queryClient.invalidateQueries({ queryKey: ['tri'] });
    },
  });
}

/** FR-OBS-11 — chưa có SignalR nên poll; dừng khi biên bản đã chỉ đọc. */
export function useMinutes(sessionId: number) {
  return useQuery({
    queryKey: [...OBS, 'minutes', sessionId],
    queryFn: () => apiRequest<MinuteSet>({ method: 'GET', url: `${session(sessionId)}/minutes` }),
    refetchInterval: (q) => (q.state.data?.isReadOnly ? false : 5000),
  });
}

export function useAddMinute(sessionId: number) {
  return useObsMutation((content: string) =>
    apiRequest<unknown>({
      method: 'POST',
      url: `${session(sessionId)}/minutes`,
      data: { content },
    }),
  );
}

/** `If-Match` bắt buộc: gửi đúng `rowVersion` của dòng đang nhìn (409 `MINUTE_ENTRY_CONFLICT` nếu đã lệch). */
export function useEditMinute() {
  return useObsMutation(
    ({ id, content, rowVersion }: { id: number; content: string; rowVersion: number }) =>
      apiRequest<unknown>({
        method: 'PATCH',
        url: `/minutes/${id}`,
        data: { content },
        headers: { 'If-Match': `"${rowVersion}"` },
      }),
  );
}

export function useDeleteMinute() {
  return useObsMutation(({ id, rowVersion }: { id: number; rowVersion: number }) =>
    apiRequest<unknown>({
      method: 'DELETE',
      url: `/minutes/${id}`,
      headers: { 'If-Match': `"${rowVersion}"` },
    }),
  );
}
