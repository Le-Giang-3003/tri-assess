// Kiểu của module RPT — docs/api/rpt.md (mục TypeScript). Giữ nguyên tên field.

import type { ActionItemPriority, ActionItemStatus, MilestoneOutcome } from '@/features/tri/types';

export type ReportStatus = 'Queued' | 'Running' | 'Succeeded' | 'Failed';
export type ReportFormat = 'Xlsx' | 'Csv';
export type ReportType = 'RoundSummary' | 'ResearchDataset';

export type ClaimVerdict = 'Met' | 'NeedsRevision' | 'NotMet';
export type NotificationType =
  | 'RegistrationOpened'
  | 'SchedulePublished'
  | 'LockAtApproaching'
  | 'SubmissionSealed'
  | 'DecisionPublished'
  | 'ActionItemDue'
  | 'RevisionFollowUp'
  | 'SessionCancelled'
  | 'SessionRescheduled'
  | 'CouncilMemberReplaced'
  | 'CarriedOverToCouncil2'
  | 'EarlyWarning';

export interface ReportJob {
  id: number;
  reportType: ReportType;
  status: ReportStatus;
  format: ReportFormat;
  parameters: string | null;
  roundId: number | null;
  fileName: string | null;
  errorMessage: string | null;
  generatedByUserId: number | null;
  createdAt: string;
  completedAt: string | null;
}

export interface RoundSlotProgress {
  councilSlots: number;
  teamsScheduled: number;
  teamsUnscheduled: number;
  sessionsScheduled: number;
  sessionsInProgress: number;
  sessionsCompleted: number;
  sessionsCancelled: number;
}

export interface RoundSubmissionProgress {
  draft: number;
  finalized: number;
  sealed: number;
  missing: number;
}

export interface RoundObservationProgress {
  internal: number;
  industry: number;
  external: number;
  total: number;
}

export interface RoundConflictProgress {
  pending: number;
  singleSource: number;
  consistent: number;
  conflict: number;
  resolved: number;
  /** Chiều ĐỘC LẬP với trạng thái, không phải một trạng thái (BR-34). */
  insufficientEvidence: number;
}

export interface RoundDecisionProgress {
  draft: number;
  pendingApproval: number;
  approved: number;
  published: number;
  missing: number;
  publishedLate: number;
  openMandatoryActionItems: number;
}

export interface RoundProgress {
  roundId: number;
  roundName: string;
  roundStatus: string;
  outcomeMode: string;
  /** Mẫu số của mọi tỉ lệ: số nhóm không bị treo của kỳ. */
  totalTeams: number;
  slots: RoundSlotProgress;
  submissions: RoundSubmissionProgress;
  observations: RoundObservationProgress;
  conflicts: RoundConflictProgress;
  decisions: RoundDecisionProgress;
  /** Luôn đủ 4 mức, theo thứ tự mức trần (tốt → xấu). */
  outcomes: { outcome: MilestoneOutcome; teams: number }[];
  generatedAt: string;
}

export interface MyStudentOutcome {
  outcome: MilestoneOutcome | null;
  /** Thứ CÓ HIỆU LỰC — hiện field này, không hiện `outcome`. */
  effectiveOutcome: MilestoneOutcome | null;
  outcomeNote: string | null;
  reasonClaimCodes: string[];
}

export interface MyClaimResult {
  claimCode: string;
  claimName: string;
  verdict: ClaimVerdict | null;
  ceiling: MilestoneOutcome | null;
  insufficientEvidence: boolean;
  /** true = nhận định mức cá nhân của chính người gọi. */
  isPersonal: boolean;
}

export interface MyActionItem {
  id: number;
  code: string;
  priority: ActionItemPriority;
  title: string;
  description: string | null;
  /** Đã điền từ `revisionDueAt` khi mục không có hạn riêng. */
  dueAt: string | null;
  status: ActionItemStatus;
  verificationNote: string | null;
}

/**
 * Chỉ có `averageScore`. KHÔNG có minScore / maxScore / scorerCount: FR-RPT-03 cấm lộ điểm do từng
 * thành viên hội đồng cho, và với hội đồng hai người thì min + max chính là hai điểm đó.
 */
export interface MyScoreComponent {
  code: string;
  name: string;
  maxScore: number;
  weightPercent: number;
  averageScore: number;
  passFloor: number | null;
  belowFloor: boolean;
}

export interface MyResult {
  decisionId: number;
  roundId: number;
  roundName: string;
  milestoneType: string;
  outcomeMode: string;
  teamId: number;
  projectCode: string;
  frameworkCode: string;
  frameworkVersion: number;
  teamOutcome: MilestoneOutcome | null;
  teamOutcomeNote: string | null;
  myOutcome: MyStudentOutcome | null;
  revisionDueAt: string | null;
  followUpResult: 'Completed' | 'Failed' | null;
  publishedAt: string;
  claimResults: MyClaimResult[];
  actionItems: MyActionItem[];
  scoreComponents: MyScoreComponent[];
  myTotalScore: number | null;
  scoreFormulaVersion: string | null;
}

export interface AppNotification {
  id: number;
  /** Frontend chọn icon và nhóm theo field này. */
  type: NotificationType;
  title: string;
  body: string | null;
  /** Đường dẫn TƯƠNG ĐỐI của frontend, hoặc null. */
  linkUrl: string | null;
  isRead: boolean;
  createdAt: string;
  readAt: string | null;
}

export interface UnreadNotificationCount {
  unread: number;
}

export interface MarkAllNotificationsReadResult {
  markedRead: number;
}
