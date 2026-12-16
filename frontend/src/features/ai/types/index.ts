// Kiểu của module AI — docs/api/ai.md (mục TypeScript). Giữ nguyên tên field.

export type AiRunStatus = 'Queued' | 'Running' | 'Succeeded' | 'Failed';
export type AiFindingType = 'DocCodeInconsistency' | 'Risk' | 'Recommendation';
export type AiFindingSeverity = 'Low' | 'Medium' | 'High';
export type AiFindingStatus = 'Open' | 'Confirmed' | 'Dismissed';
export type ClaimValueType = 'Level' | 'YesNo' | 'Number';
export type ClaimLevel = 'Pass' | 'NeedsRevision' | 'Fail';

export interface AiRun {
  id: number;
  submissionId: number;
  teamId: number;
  roundId: number;
  commitSha: string | null;
  model: string;
  promptVersion: string;
  status: AiRunStatus;
  triggeredByUserId: number;
  startedAt: string;
  completedAt: string | null;
  promptTokens: number | null;
  completionTokens: number | null;
  estimatedCostUsd: number | null;
  /** Lý do `Failed` — hiện như nhãn "thiếu bằng chứng" (BR-34), không như lỗi. */
  error: string | null;
  /** `true` khi request được đáp bằng một lần chạy đã có. */
  reused: boolean;
  claimResultCount: number;
  findingCount: number;
}

export interface AiClaimResult {
  id: number;
  runId: number;
  claimDefinitionId: number;
  claimCode: string;
  claimTitle: string;
  valueType: ClaimValueType;
  value: number | null;
  level: ClaimLevel | null;
  yesNo: boolean | null;
  number: number | null;
  /** 0–1. Chỉ để sắp thứ tự soi, KHÔNG phải trọng số của kết quả. */
  confidence: number | null;
  rationale: string | null;
  /** Luôn có ít nhất một phần tử (FR-AI-02). */
  evidenceLocations: string[];
  /** Luôn true — nhãn bắt buộc của NFR-15. */
  isAiGenerated: boolean;
}

export interface AiFinding {
  id: number;
  runId: number;
  sequence: number;
  claimDefinitionId: number | null;
  claimCode: string | null;
  findingType: AiFindingType;
  severity: AiFindingSeverity;
  title: string;
  detail: string;
  evidenceLocations: string[];
  status: AiFindingStatus;
  reviewedByUserId: number | null;
  reviewedAt: string | null;
  reviewNote: string | null;
  isAiGenerated: boolean;
}

export interface TermAiSettings {
  termId: number;
  termCode: string;
  aiEnabled: boolean;
  model: string | null;
  promptVersion: string;
  roundTokenBudget: number;
  providerConfigured: boolean;
  dataSentToProvider: string[];
  dataNeverSent: string[];
}

export interface TriggerAiRunRequest {
  forceRerun?: boolean;
}

export interface ReviewAiFindingRequest {
  note?: string | null;
}

export interface UpdateTermAiSettingsRequest {
  aiEnabled: boolean;
}

/** FR-AI-05 — `GET /ai-runs/{id}/process`. Chỉ mã và cờ, không có nội dung tài liệu hay đường dẫn code. */
export type AiDroppedReason = 'NO_CODE_INVENTORY' | 'NO_USE_CASES' | 'NO_DOCUMENT_TEXT';
export type AiCodeEvidence = 'Found' | 'NotFound' | 'Unknown';

export interface AiRunProcess {
  runId: number;
  status: AiRunStatus;
  promptVersion: string;
  codeFileCount: number;
  useCaseCount: number;
  documents: { type: string; contentRead: boolean }[];
  askedChecks: { claimCode: string; skipped: boolean }[];
  droppedChecks: { claimCode: string; reason: AiDroppedReason }[];
  useCases: {
    code: string;
    name: string;
    codeEvidence: AiCodeEvidence;
    judgedByThisRun: boolean;
  }[];
}
