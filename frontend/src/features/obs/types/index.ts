// Hợp đồng của docs/api/obs.md (TypeScript).

import type { TraceabilityMatrix } from '@/features/reg/types';

export type ClaimValueType = 'Level' | 'YesNo' | 'Number';
export type ClaimLevel = 'Pass' | 'NeedsRevision' | 'Fail';
export type ClaimScope = 'Team' | 'Individual';
export type ObservationStatus = 'Declared' | 'Confirmed' | 'Recorded' | 'Unavailable';
export type ReviewSessionStatus = 'Scheduled' | 'InProgress' | 'Completed' | 'Cancelled';
export type DemoResult = 'NotDemoed' | 'Passed' | 'Failed';
export type DemoIssueSeverity = 'Minor' | 'LogicError' | 'ShowStopper';
export type CouncilRole = 'Chair' | 'Reviewer' | 'Secretary';

export type EligibilityReasonCode =
  | 'oga_part_below_floor'
  | 'oga_average_below_threshold'
  | 'meeting_attendance_below_threshold'
  | 'insufficient_data';

export interface ClaimObservationSlot {
  claimDefinitionId: number;
  claimCode: string;
  title: string;
  category: string;
  valueType: ClaimValueType;
  scope: ClaimScope;
  comparator: string | null;
  threshold: number | null;
  inputHint: string | null;
  /** Tiêu chuẩn mà nhận định neo vào (FR-FWK-03). Tuỳ chọn vì frontend có thể lên trước backend. */
  standardRefs?: { id: number; standard: string; reference: string; note: string | null }[];
  studentId: number | null;
  studentName: string | null;
  status: ObservationStatus | null;
  value: number | null;
  level: ClaimLevel | null;
  yesNo: boolean | null;
  number: number | null;
  note: string | null;
  evidenceRefs: string | null;
  recordedAt: string | null;
  recordedByUserId: number | null;
  confirmedAt: string | null;
  initialValue: number | null;
  rowVersion: number;
}

/** Gửi lên khi ghi một ô (FR-OBS-01, FR-OBS-04). */
export interface ManualJudgmentInput {
  claimDefinitionId: number;
  studentId?: number | null;
  level?: ClaimLevel | null;
  yesNo?: boolean | null;
  number?: number | null;
  unavailable: boolean;
  note?: string | null;
  evidenceRefs?: string | null;
}

export interface InternalJudgmentSet {
  roundId: number;
  teamId: number;
  isReadOnly: boolean;
  sealedAt: string | null;
  claims: ClaimObservationSlot[];
}

export interface IndustryObservation {
  claimDefinitionId: number;
  claimCode: string;
  studentId: number | null;
  status: ObservationStatus;
  value: number | null;
  level: ClaimLevel | null;
  evidenceRefs: string | null;
  recordedAt: string;
}

export interface ExternalJudgmentSet {
  reviewSessionId: number;
  roundId: number;
  teamId: number;
  sessionStatus: ReviewSessionStatus;
  judgmentLockedAt: string | null;
  isIndustryVisible: boolean;
  claims: ClaimObservationSlot[];
  /** null = chưa tới lúc được xem (BR-31); [] = công cụ chưa tìm thấy gì. */
  industryEvidence: IndustryObservation[] | null;
}

export interface ContributionRow {
  studentId: number;
  studentName: string;
  studentCode: string | null;
  roleTitle: string;
  developmentWork: string | null;
  documentationWork: string | null;
  ownedPaths: string[];
  manHours: number;
  sharePercent: number;
  note: string | null;
}

export interface ContributionSet {
  roundId: number;
  teamId: number;
  totalSharePercent: number;
  isConfirmed: boolean;
  supervisorConfirmedAt: string | null;
  rows: ContributionRow[];
}

export interface ContributionInput {
  studentId: number;
  roleTitle: string;
  developmentWork?: string | null;
  documentationWork?: string | null;
  ownedPaths?: string | null;
  manHours: number;
  sharePercent: number;
  note?: string | null;
}

export interface OgaScoreSet {
  teamId: number;
  components: {
    reportNo: number;
    name: string;
    weightPercent: number;
    minPartScore: number;
  }[];
  students: {
    studentId: number;
    studentName: string;
    studentCode: string | null;
    parts: { reportNo: number; score: number | null; isBelowMinimum: boolean; isLocked: boolean }[];
    currentOga: number | null;
    partsBelowMinimum: number[];
  }[];
  lock: {
    eligibilityCommitteeStartedAt: string | null;
    defenseCommitteeStartedAt: string | null;
    lockedReportNumbers: number[];
  };
}

export interface OgaScoreInput {
  studentId: number;
  reportNo: number;
  score: number;
}

export interface IndividualEligibility {
  studentId: number;
  studentName: string;
  studentCode: string | null;
  meetsOgaPartFloor: boolean | null;
  currentOga: number | null;
  meetsOgaAverage: boolean | null;
  supervisorMeetingRate: number | null;
  meetsMeetingAttendance: boolean | null;
  isEligible: boolean;
  reasonCodes: EligibilityReasonCode[];
}

export interface DemoResultSet {
  reviewSessionId: number;
  teamId: number;
  demoBuildSha: string | null;
  sealedCommitSha: string | null;
  /** null = chưa so được (thiếu một trong hai SHA) — khác false. */
  isCommitMismatch: boolean | null;
  transactionCheckUseCaseIds: number[];
  workflows: {
    workflowId: number;
    code: string;
    title: string;
    demoResult: DemoResult;
    demoNote: string | null;
  }[];
  useCases: {
    useCaseId: number;
    code: string;
    name: string;
    teamStatus: string;
    demoResult: DemoResult;
    demoTransactionsVerified: boolean | null;
    transactionCount: number;
    isSelectedForTransactionCheck: boolean;
    isCompleted: boolean;
    isContradictedByDemo: boolean;
  }[];
}

export interface DemoIssueSet {
  reviewSessionId: number;
  minorCount: number;
  logicErrorCount: number;
  showStopperCount: number;
  items: {
    id: number;
    sequence: number;
    severity: DemoIssueSeverity;
    title: string;
    stepsToReproduce: string | null;
    screenshotStorageKey: string | null;
    workflowId: number | null;
    recordedByLecturerId: number;
    recordedByName: string;
    createdAt: string;
    updatedAt: string;
  }[];
}

export interface AttendanceSet {
  reviewSessionId: number;
  teamId: number;
  isComplete: boolean;
  rows: {
    studentId: number;
    studentName: string;
    studentCode: string | null;
    isPresent: boolean | null;
    absenceReason: string | null;
    recordedAt: string | null;
  }[];
}

export interface AttendanceInput {
  studentId: number;
  isPresent: boolean;
  absenceReason?: string | null;
}

export interface ReviewSessionState {
  reviewSessionId: number;
  roundId: number;
  teamId: number;
  status: ReviewSessionStatus;
  judgmentLockedAt: string | null;
  actedByCouncilRole: CouncilRole;
  snapshotCount: number;
  isIndustryVisible: boolean;
}

export interface MinuteEntry {
  id: number;
  sequence: number;
  authorUserId: number;
  authorName: string;
  content: string;
  createdAt: string;
  updatedAt: string;
  lastEditedByUserId: number | null;
  lastEditedByName: string | null;
  rowVersion: number;
  canEdit: boolean;
}

export interface MinuteSet {
  reviewSessionId: number;
  isReadOnly: boolean;
  myCouncilRole: CouncilRole;
  entries: MinuteEntry[];
}

export interface DossierObservation {
  claimCode: string;
  title: string;
  source: 'Internal' | 'External' | 'Industry';
  origin: string;
  status: ObservationStatus;
  studentId: number | null;
  value: number | null;
  level: ClaimLevel | null;
  note: string | null;
}

export interface DossierIndustry {
  observations: DossierObservation[];
  /** `weekStart` là thứ Hai đầu tuần. Backend trước obs 1.2.0 không trả. */
  commitTimeline: { isoWeek: number; weekStart?: string; commitCount: number }[] | null;
  commitShares:
    | {
        studentId: number;
        declaredSharePercent: number;
        commitSharePercent: number | null;
        deltaPercent: number | null;
      }[]
    | null;
  /** Lần chạy AI Succeeded gần nhất; `[]` = đã chạy, không nêu gì; `null` = chưa chạy được. */
  aiFindings: { checkKey: string; severity: string; summary: string }[] | null;
  unavailableReason: string | null;
}

export interface EvidenceDossier {
  submissionId: number;
  roundId: number;
  teamId: number;
  projectCode: string;
  milestoneType: string;
  sealedAt: string;
  commitSha: string | null;
  isIncomplete: boolean;
  generatedAt: string;
  traceability: TraceabilityMatrix | null;
  useCases: {
    registeredCount: number;
    completedCount: number;
    completionRate: number | null;
    mediumCompletedCount: number;
    claimedButNotVerifiedCount: number;
  };
  contributions: ContributionRow[];
  observations: DossierObservation[];
  individualEligibility: IndividualEligibility[];
  isIndustryMasked: boolean;
  /** null khi bị che (BR-31). */
  industry: DossierIndustry | null;
}
