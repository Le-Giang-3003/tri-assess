import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { apiDownload, apiRequest } from '@/lib/api-client';

import type {
  ActionItem,
  ActionItemInput,
  CarryOver,
  CarryOverCandidate,
  CarryOverInput,
  ClaimResult,
  Decision,
  DecisionDocument,
  DecisionEditInput,
  DefenseScoreAggregate,
  DefenseScoreInput,
  DefenseScoreMatrix,
  ResolveInput,
  SuggestedOutcome,
  TriangulationMatrix,
} from '../types';

const TRI = ['tri'] as const;
const session = (id: number) => `/review-sessions/${id}`;

/** Mọi đường ghi nạp lại cả module: chốt một xung đột đổi gợi ý, ma trận và nút gửi duyệt cùng lúc. */
function useTriMutation<TVars, TData>(fn: (vars: TVars) => Promise<TData>) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: fn,
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: TRI }),
        // Màn "Kết quả của tôi" (RPT) đọc lại quyết định và mục cần xử lý dưới key của RPT.
        queryClient.invalidateQueries({ queryKey: ['rpt', 'my-results'] }),
      ]),
  });
}

/** FR-TRI-03. Người khác cũng ghi đánh giá của lượt này, nên màn tự làm mới theo chu kỳ. */
export function useTriangulationMatrix(sessionId: number) {
  return useQuery({
    queryKey: [...TRI, 'matrix', sessionId],
    queryFn: () =>
      apiRequest<TriangulationMatrix>({
        method: 'GET',
        url: `${session(sessionId)}/triangulation-matrix`,
      }),
    refetchInterval: 60_000,
  });
}

/** FR-TRI-04: hội đồng chốt một nhận định xung đột (BR-41). */
export function useResolveClaim() {
  return useTriMutation(({ id, ...data }: ResolveInput & { id: number }) =>
    apiRequest<ClaimResult>({ method: 'POST', url: `/claim-results/${id}/resolve`, data }),
  );
}

/** FR-TRI-05. Chỉ gọi khi mốc dùng ClaimCeiling — mốc khác trả 409. */
export function useSuggestedOutcome(sessionId: number, enabled: boolean) {
  return useQuery({
    queryKey: [...TRI, 'suggested', sessionId],
    queryFn: () =>
      apiRequest<SuggestedOutcome>({
        method: 'GET',
        url: `${session(sessionId)}/suggested-outcome`,
      }),
    enabled,
  });
}

/** FR-TRI-02: rẻ hơn ma trận — nút gửi duyệt chỉ cần biết còn bao nhiêu xung đột. */
export function useClaimResults(sessionId: number, status?: ClaimResult['status'], enabled = true) {
  return useQuery({
    queryKey: [...TRI, 'claim-results', sessionId, status],
    queryFn: () =>
      apiRequest<ClaimResult[]>({
        method: 'GET',
        url: `${session(sessionId)}/claim-results`,
        params: status ? { status } : undefined,
      }),
    enabled,
  });
}

/** 404 = chưa có nháp, không phải lỗi: chỗ gọi hiện nút "Soạn quyết định". */
export function useDecision(sessionId: number) {
  return useQuery({
    queryKey: [...TRI, 'decision', sessionId],
    queryFn: () => apiRequest<Decision>({ method: 'GET', url: `${session(sessionId)}/decision` }),
    retry: false,
  });
}

export function useCreateDecision(sessionId: number) {
  return useTriMutation(() =>
    apiRequest<Decision>({ method: 'POST', url: `${session(sessionId)}/decision` }),
  );
}

export function useEditDecision(id: number) {
  return useTriMutation((data: DecisionEditInput) =>
    apiRequest<Decision>({ method: 'PATCH', url: `/decisions/${id}`, data }),
  );
}

export type DecisionStep = 'submit-for-approval' | 'approve' | 'publish';

export function useDecisionStep(id: number) {
  return useTriMutation((step: DecisionStep) =>
    apiRequest<Decision>({ method: 'POST', url: `/decisions/${id}/${step}` }),
  );
}

export function useRejectDecision(id: number) {
  return useTriMutation((comment: string) =>
    apiRequest<Decision>({ method: 'POST', url: `/decisions/${id}/reject`, data: { comment } }),
  );
}

export function useAddActionItem(decisionId: number) {
  return useTriMutation((data: ActionItemInput) =>
    apiRequest<ActionItem>({ method: 'POST', url: `/decisions/${decisionId}/action-items`, data }),
  );
}

/** FR-TRI-07: sửa mục khi quyết định còn nháp. Cùng body với POST. */
export function useUpdateActionItem() {
  return useTriMutation(({ id, ...data }: ActionItemInput & { id: number }) =>
    apiRequest<ActionItem>({ method: 'PATCH', url: `/action-items/${id}`, data }),
  );
}

export function useDeleteActionItem() {
  return useTriMutation((id: number) =>
    apiRequest<void>({ method: 'DELETE', url: `/action-items/${id}` }),
  );
}

/** 403 FORBIDDEN_BEFORE_JUDGMENT_LOCK trước khoá — ProblemNotice hiện như "chưa tới lúc". */
export function useDefenseScores(sessionId: number, enabled: boolean) {
  return useQuery({
    queryKey: [...TRI, 'scores', sessionId],
    queryFn: () =>
      apiRequest<DefenseScoreMatrix>({
        method: 'GET',
        url: `${session(sessionId)}/defense-scores`,
      }),
    enabled,
    retry: false,
  });
}

export function useSaveDefenseScores(sessionId: number) {
  return useTriMutation((scores: DefenseScoreInput[]) =>
    apiRequest<DefenseScoreMatrix>({
      method: 'PUT',
      url: `${session(sessionId)}/defense-scores`,
      data: { scores },
    }),
  );
}

/** Chỉ Chủ tịch và PM đọc được; chỗ gọi chỉ bật cho họ. */
export function useScoreAggregate(sessionId: number, enabled: boolean) {
  return useQuery({
    queryKey: [...TRI, 'aggregate', sessionId],
    queryFn: () =>
      apiRequest<DefenseScoreAggregate>({
        method: 'GET',
        url: `${session(sessionId)}/defense-scores/aggregate`,
      }),
    enabled,
    retry: false,
  });
}

/** FR-TRI-09: biên bản và bảng yêu cầu sửa của quyết định. */
export function useDecisionDocument(decisionId: number, enabled: boolean) {
  return useQuery({
    queryKey: [...TRI, 'document', decisionId],
    queryFn: () =>
      apiRequest<DecisionDocument>({
        method: 'GET',
        url: `/decisions/${decisionId}/minutes-document`,
      }),
    enabled,
    retry: false,
  });
}

/** FR-TRI-13: bảng điểm đã chụp lúc công bố — không tính lại, nên khớp với con số sinh viên nhận. */
export function useScoreSheet(decisionId: number, enabled: boolean) {
  return useQuery({
    queryKey: [...TRI, 'score-sheet', decisionId],
    queryFn: () =>
      apiRequest<DefenseScoreAggregate>({
        method: 'GET',
        url: `/decisions/${decisionId}/score-sheet`,
      }),
    enabled,
    retry: false,
  });
}

/** Tệp của quyết định — endpoint trả tệp, không dùng envelope. */
export const useDownloadDecisionFile = (decisionId: number, kind: 'minutes' | 'scores') =>
  useMutation({
    mutationFn: () =>
      kind === 'minutes'
        ? apiDownload(`/decisions/${decisionId}/minutes-document/file`, `bien-ban-${decisionId}.docx`)
        : apiDownload(`/decisions/${decisionId}/score-sheet/file`, `phieu-diem-${decisionId}.xlsx`),
  });

/** FR-TRI-11: leader trả lời một mục cần xử lý của quyết định đã công bố. */
export function useRespondActionItem() {
  return useTriMutation(
    ({ id, ...data }: { id: number; response: string; responseArtifactId: number | null }) =>
      apiRequest<ActionItem>({ method: 'POST', url: `/action-items/${id}/responses`, data }),
  );
}

/** Minh chứng nhóm đính kèm khi trả lời — trả tệp, không dùng envelope. */
export const useDownloadResponseArtifact = () =>
  useMutation({
    mutationFn: (itemId: number) =>
      apiDownload(`/action-items/${itemId}/response-artifact/file`, `minh-chung-${itemId}`),
  });

/** FR-TRI-12: xác minh hoặc từ chối; `note` bắt buộc khi từ chối. */
export function useReviewActionItem() {
  return useTriMutation(
    ({ id, verdict, note }: { id: number; verdict: 'verify' | 'reject'; note: string | null }) =>
      apiRequest<ActionItem>({
        method: 'POST',
        url: `/action-items/${id}/${verdict}`,
        data: { note },
      }),
  );
}

/** FR-TRI-14: chỉ PM; chỉ mốc Council 2 (409 ROUND_NOT_SECOND_DEFENSE ở mốc khác). */
export function useCarryOverCandidates(roundId: number) {
  return useQuery({
    queryKey: [...TRI, 'candidates', roundId],
    queryFn: () =>
      apiRequest<CarryOverCandidate[]>({
        method: 'GET',
        url: `/rounds/${roundId}/carry-over-candidates`,
      }),
    retry: false,
  });
}

export function useCarryOvers(roundId: number) {
  return useQuery({
    queryKey: [...TRI, 'carry-overs', roundId],
    queryFn: () =>
      apiRequest<CarryOver[]>({ method: 'GET', url: `/rounds/${roundId}/carry-overs` }),
    retry: false,
  });
}

export function useCreateCarryOvers(roundId: number) {
  return useTriMutation((items: CarryOverInput[]) =>
    apiRequest<CarryOver[]>({
      method: 'POST',
      url: `/rounds/${roundId}/carry-overs`,
      data: { items },
    }),
  );
}
