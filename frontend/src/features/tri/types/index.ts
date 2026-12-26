// Kiểu của module TRI — docs/api/tri.md (mục TypeScript). Giữ nguyên tên field.

export type ClaimResultStatus = 'Pending' | 'SingleSource' | 'Consistent' | 'Conflict' | 'Resolved';
export type ClaimVerdict = 'Met' | 'NeedsRevision' | 'NotMet';
/** Từ TỐT xuống XẤU — mọi phép so sánh của BR-28/BR-30/BR-35 dựa vào thứ tự này. */
export type MilestoneOutcome = 'Pass' | 'PassWithRevisions' | 'RetakeDefense2' | 'Redo';
export type ClaimSource = 'Internal' | 'External' | 'Industry';
export type FinalValueSource = ClaimSource | 'Council';
export type DecisionStatus = 'Draft' | 'PendingApproval' | 'Approved' | 'Published';
export type ActionItemPriority = 'Mandatory' | 'Recommended';
export type ActionItemStatus = 'Open' | 'Submitted' | 'Verified' | 'Rejected';
export type CarryOverStatus = 'Pending' | 'Scheduled' | 'Resolved' | 'Failed';
export type OutcomeMode = 'None' | 'ClaimCeiling' | 'ScoreMatrix';

export interface CellProvenance {
  recordedByName: string | null;
  checkKey: string | null;
  aiRationale: string | null;
  aiEvidenceLocations: string[];
  commitSha: string | null;
}

export interface TriangulationCell {
  source: ClaimSource;
  origin: 'Manual' | 'Derived' | null;
  status: 'Declared' | 'Confirmed' | 'Recorded' | 'Unavailable' | null;
  value: number | null;
  level: 'Pass' | 'NeedsRevision' | 'Fail' | null;
  yesNo: boolean | null;
  number: number | null;
  /** CHỈ trụ External: giá trị tại lúc khoá đánh giá. */
  initialValue: number | null;
  note: string | null;
  evidenceRefs: string | null;
  recordedByUserId: number | null;
  recordedAt: string | null;
  aiRunId: number | null;
  snapshotId: number | null;
  /** Ai hoặc cái gì sinh ra giá trị (NFR-14); null khi ô bị che hoặc chưa ai ghi. */
  provenance: CellProvenance | null;
  /** true = ô bị che theo BR-31; mọi field giá trị là null. */
  masked: boolean;
}

export interface ClaimResult {
  id: number;
  claimDefinitionId: number;
  claimCode: string;
  studentId: number | null;
  status: ClaimResultStatus;
  sourceCount: number;
  spread: number | null;
  finalValue: number | null;
  finalValueSource: FinalValueSource | null;
  verdict: ClaimVerdict | null;
  ceiling: MilestoneOutcome | null;
  /** Nhãn "thiếu bằng chứng" của BR-34 — khác với "chưa ai ghi". */
  insufficientEvidence: boolean;
  resolutionNote: string | null;
  resolvedByLecturerId: number | null;
  resolvedAt: string | null;
  algorithmVersion: string;
  computedAt: string;
  rowVersion: number;
}

export interface TriangulationRow {
  claimDefinitionId: number;
  claimCode: string;
  title: string;
  category: 'Condition' | 'Criterion';
  valueType: 'Level' | 'YesNo' | 'Number';
  scope: 'Team' | 'Individual';
  /** Mức trần áp lên NHÓM hay lên SINH VIÊN (BR-35) — khác với `scope`. */
  consequenceScope: 'Team' | 'Student';
  comparator: 'Gte' | 'Lte' | null;
  threshold: number | null;
  tolerance: number;
  isCritical: boolean;
  requiredSources: ClaimSource[];
  studentId: number | null;
  studentName: string | null;
  result: ClaimResult | null;
  cells: TriangulationCell[];
}

export interface TriangulationMatrix {
  reviewSessionId: number;
  teamId: number;
  teamCode: string;
  roundId: number;
  roundName: string;
  outcomeMode: OutcomeMode;
  judgmentLockedAt: string | null;
  industryMasked: boolean;
  /** PM không phụ trách nhóm: cột Internal bị che (SCR-35). */
  internalMasked: boolean;
  algorithmVersion: string;
  conflictCount: number;
  pendingCount: number;
  rows: TriangulationRow[];
}

export interface StudentSuggestedOutcome {
  studentId: number;
  fullName: string;
  studentCode: string | null;
  outcome: MilestoneOutcome | null;
  reasonClaimCodes: string[];
}

export interface SuggestedOutcome {
  reviewSessionId: number;
  teamId: number;
  roundId: number;
  teamOutcome: MilestoneOutcome | null;
  teamReasonClaimCodes: string[];
  students: StudentSuggestedOutcome[];
  unsettledMandatoryClaimCodes: string[];
  /** true = CHẶN gửi duyệt (BR-32); false ở Review 1/2 = chỉ cảnh báo. */
  unsettledBlocksApproval: boolean;
}

export interface ActionItem {
  id: number;
  decisionId: number;
  code: string;
  priority: ActionItemPriority;
  claimDefinitionId: number | null;
  claimCode: string | null;
  title: string;
  description: string | null;
  /** Hạn THỰC TẾ: hạn riêng của mục, nếu không thì hạn sửa của quyết định. */
  dueAt: string | null;
  status: ActionItemStatus;
  response: string | null;
  responseArtifactId: number | null;
  respondedByUserId: number | null;
  respondedAt: string | null;
  verifiedByLecturerId: number | null;
  verifiedAt: string | null;
  verificationNote: string | null;
  sortOrder: number;
}

export interface DecisionStudentOutcome {
  studentId: number;
  fullName: string;
  studentCode: string | null;
  suggestedOutcome: MilestoneOutcome | null;
  finalOutcome: MilestoneOutcome | null;
  effectiveOutcome: MilestoneOutcome | null;
  outcomeNote: string | null;
  reasonClaimCodes: string[];
  totalScore: number | null;
  scoreFormulaVersion: string | null;
}

export interface DecisionApproval {
  lecturerId: number;
  fullName: string;
  councilRole: 'Chair' | 'Reviewer' | 'Secretary';
  decision: 'Approved' | 'Rejected';
  comment: string | null;
  signedAt: string;
}

export interface Decision {
  id: number;
  teamId: number;
  roundId: number;
  frameworkId: number;
  frameworkVersion: number;
  status: DecisionStatus;
  minutes: string | null;
  /** Hệ thống tính — người KHÔNG sửa được; mốc so của BR-28. */
  suggestedOutcome: MilestoneOutcome | null;
  suggestedOutcomeClaimCodes: string[];
  finalOutcome: MilestoneOutcome | null;
  /** Kết luận đang CÓ HIỆU LỰC; job FR-TRI-10 hạ nó xuống Redo khi quá hạn sửa (BR-30). */
  effectiveOutcome: MilestoneOutcome | null;
  outcomeNote: string | null;
  revisionDueAt: string | null;
  followUpResult: 'Completed' | 'Failed' | null;
  followUpAt: string | null;
  preparedByLecturerId: number;
  submittedForApprovalAt: string | null;
  approvedAt: string | null;
  publishedByLecturerId: number | null;
  publishedAt: string | null;
  publishedLate: boolean;
  rowVersion: number;
  studentOutcomes: DecisionStudentOutcome[];
  approvals: DecisionApproval[];
  actionItems: ActionItem[];
  /** Mẫu số của BR-09 — dùng cái này, không dùng approvals.length. */
  councilMemberCount: number;
}

export interface DefenseScoreCell {
  id: number;
  scoredByUserId: number;
  scoredByName: string;
  studentId: number | null;
  scoreComponentId: number;
  score: number;
  note: string | null;
  scoredAt: string;
  rowVersion: number;
}

export interface DefenseScoreMatrix {
  reviewSessionId: number;
  teamId: number;
  roundId: number;
  judgmentLockedAt: string | null;
  councilRole: string;
  /** false = chỉ thấy điểm của chính mình (FR-TRI-13). */
  seesAllScorers: boolean;
  /** Cùng kiểu `ScoreComponent` với fwk.md. */
  components: {
    id: number;
    code: string;
    name: string;
    description: string | null;
    maxScore: number;
    weightPercent: number;
    scoreScope: 'Team' | 'Individual';
    passFloor: number | null;
    displayOrder: number;
  }[];
  students: { studentId: number; fullName: string; studentCode: string | null }[];
  cells: DefenseScoreCell[];
  councilMemberCount: number;
  /** > 0 = khoá nút gửi duyệt (MSG-TRI-05). */
  missingCellCount: number;
}

export interface DefenseScoreAggregate {
  reviewSessionId: number;
  teamId: number;
  passScoreThreshold: number | null;
  scoreFormulaVersion: string;
  councilMemberCount: number;
  missingCellCount: number;
  students: {
    studentId: number;
    fullName: string;
    studentCode: string | null;
    totalScore: number | null;
    finalResult: MilestoneOutcome | null;
    componentsBelowFloor: string[];
    components: {
      scoreComponentId: number;
      code: string;
      weightPercent: number;
      passFloor: number | null;
      averageScore: number | null;
      minScore: number | null;
      maxScore: number | null;
      scorerCount: number;
    }[];
  }[];
}

export interface CarryOver {
  id: number;
  targetRoundId: number;
  teamId: number;
  teamCode: string;
  studentId: number | null;
  studentName: string | null;
  itemKind: 'Claim' | 'ScoreComponent';
  itemCode: string;
  reason: string;
  status: CarryOverStatus;
  sourceDecisionId: number;
  sourceRoundId: number;
  /** Khung mà Council 2 đọc tiêu chí từ — của quyết định NGUỒN. */
  sourceFrameworkId: number;
  sourceFrameworkVersion: number;
  resolvedByDecisionId: number | null;
  createdByUserId: number;
  createdAt: string;
}

export interface CarryOverCandidate {
  teamId: number;
  teamCode: string;
  studentId: number | null;
  studentName: string | null;
  itemKind: 'Claim' | 'ScoreComponent';
  itemCode: string;
  reason: 'EligibilityRetake' | 'DefenseRetake' | 'FailedRevisionFollowUp';
  sourceDecisionId: number;
  sourceRoundId: number;
  sourceRoundName: string;
  alreadyTransferred: boolean;
}

export interface DecisionDocument {
  decisionId: number;
  teamCode: string;
  roundName: string;
  status: DecisionStatus;
  publishedAt: string | null;
  minutes: string | null;
  revisionSheet: string | null;
  finalOutcome: MilestoneOutcome | null;
  effectiveOutcome: MilestoneOutcome | null;
  revisionDueAt: string | null;
  frameworkVersion: number;
}

// Input của các đường ghi — docs/api/tri.md.
export interface DecisionEditInput {
  finalOutcome?: MilestoneOutcome | null;
  outcomeNote?: string | null;
  revisionDueAt?: string | null;
  studentOutcomes?: {
    studentId: number;
    finalOutcome: MilestoneOutcome | null;
    outcomeNote: string | null;
  }[];
}

export interface ActionItemInput {
  priority: ActionItemPriority;
  title: string;
  description?: string | null;
  claimDefinitionId?: number | null;
  dueAt?: string | null;
}

export interface ResolveInput {
  rowVersion: number;
  level?: 'Pass' | 'NeedsRevision' | 'Fail';
  yesNo?: boolean;
  number?: number;
  note: string;
}

export interface DefenseScoreInput {
  scoreComponentId: number;
  studentId: number | null;
  score: number;
  note: string | null;
}

export interface CarryOverInput {
  sourceDecisionId: number;
  studentId: number | null;
  itemKind: 'Claim' | 'ScoreComponent';
  itemCode: string;
  reason: CarryOverCandidate['reason'];
}
