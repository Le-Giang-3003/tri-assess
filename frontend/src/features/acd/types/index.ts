// Type của module ACD — docs/api/acd.md (TypeScript).

import type { CouncilRole, MilestoneType, OutcomeMode } from '@/types/auth';

export type TermStatus = 'Upcoming' | 'Active' | 'Closed';
export type TeamStatus = 'Active' | 'Suspended' | 'Completed';
export type ReviewerPolicy = 'Free' | 'KeepAtLeastOne' | 'AllNew';
export type RoundStatus =
  'Draft' | 'SlotRegistration' | 'Scheduling' | 'Submission' | 'Reviewing' | 'Closed';
export type FrameworkStatus = 'Draft' | 'Published' | 'Archived';
export type ImportType = 'TeamList' | 'LecturerList';
export type ImportStatus = 'Processing' | 'Completed' | 'Failed';
export type FrameworkStrategy = 'KeepVersion' | 'LatestPublished';
/** `Warning` = chưa đạt nhưng KHÔNG chặn (docs/api/acd.md 1.1.0). `Deferred` hiện không mục nào dùng. */
export type CheckStatus = 'Passed' | 'Failed' | 'Warning' | 'Deferred';

export interface Term {
  id: number;
  code: string;
  name: string;
  /** Tuỳ chọn ở API; giao diện không nhập và không hiện (docs/api/acd.md 3.0.0). */
  startDate: string | null;
  endDate: string | null;
  baselineDeadline: string | null;
  aiEnabled: boolean;
  status: TermStatus;
  teamCount: number;
  roundCount: number;
  createdAt: string;
}

export interface OgaComponent {
  id: number;
  reportNo: number;
  name: string;
  weightPercent: number;
  minPartScore: number;
}

export interface OgaComponentSet {
  termId: number;
  components: OgaComponent[];
  totalWeightPercent: number;
  isLocked: boolean;
  ogaScoreCount: number;
}

export interface ImportRowError {
  rowNumber: number;
  code: string;
  message: string;
}

export interface ImportBatch {
  id: number;
  importType: ImportType;
  termId: number | null;
  fileName: string;
  status: ImportStatus;
  totalRows: number;
  succeededRows: number;
  failedRows: number;
  errors: ImportRowError[];
  createdAt: string;
  completedAt: string | null;
}

export interface TeamListItem {
  id: number;
  termId: number;
  projectCode: string;
  nameEn: string;
  nameVi: string | null;
  status: TeamStatus;
  memberCount: number;
  supervisorCount: number;
  leaderStudentCode: string | null;
}

// studentCode và email là null khi người gọi không có quan hệ với nhóm — backend che định danh
// cá nhân ở GET /teams/{id} (docs/api/acd.md 2.0.0, NFR-05 lớp 2).
export interface TeamMember {
  studentId: number;
  studentCode: string | null;
  fullName: string;
  email: string | null;
  major: string | null;
  cohort: string | null;
  isLeader: boolean;
}

export interface TeamSupervisor {
  lecturerId: number;
  lecturerCode: string | null;
  fullName: string;
  email: string | null;
  department: string | null;
  isPrimary: boolean;
}

export interface TeamDetail {
  id: number;
  termId: number;
  projectCode: string;
  nameEn: string;
  nameVi: string | null;
  description: string | null;
  status: TeamStatus;
  importBatchId: number | null;
  members: TeamMember[];
  supervisors: TeamSupervisor[];
  createdAt: string;
}

export interface Round {
  id: number;
  termId: number;
  milestoneType: MilestoneType;
  outcomeMode: OutcomeMode;
  name: string;
  sequence: number;
  framework: {
    id: number;
    code: string;
    version: number;
    name: string;
    status: FrameworkStatus;
  } | null;
  sourceRoundId: number | null;
  slotRegistrationDeadline: string | null;
  finalizeCutoffHours: number;
  requiredTeamSlots: number;
  teamsPerCouncilSlot: number;
  maxSessionsPerLecturer: number | null;
  reviewerPolicy: ReviewerPolicy;
  decisionPublishHours: number;
  status: RoundStatus;
  councilRoles: Array<{ councilRole: CouncilRole; memberCount: number }>;
  requiredArtifactTypes: string[];
  isConfigurable: boolean;
  createdAt: string;
}

export interface ArtifactTypeOption {
  code: string;
  name: string;
  sortOrder: number;
  isActive: boolean;
}

export interface RoundRequiredArtifactTypes {
  roundId: number;
  required: ArtifactTypeOption[];
  available: ArtifactTypeOption[];
  isConfigurable: boolean;
}

export interface TransitionCheck {
  key: string;
  description: string;
  status: CheckStatus;
  detail: string | null;
  pendingFunction: string | null;
}

export interface TransitionPreflight {
  roundId: number;
  currentStatus: RoundStatus;
  isReadOnly: boolean;
  targets: Array<{
    to: RoundStatus;
    isRollback: boolean;
    canTransition: boolean;
    checks: TransitionCheck[];
  }>;
}

export interface TransitionResult {
  roundId: number;
  from: RoundStatus;
  to: RoundStatus;
  transitionedAt: string;
  /** Nay luôn rỗng — giữ cho khớp hợp đồng. */
  deferredChecks: TransitionCheck[];
  /** Điều kiện chưa đạt nhưng không chặn, đã ghi vào AuditLogs. */
  warningChecks: TransitionCheck[];
  round: Round;
}

export interface ClonePreview {
  sourceTermId: number;
  targetTermId: number;
  frameworkStrategy: FrameworkStrategy;
  canClone: boolean;
  blockers: string[];
  notCloned: string[];
  rounds: Array<{
    sourceRoundId: number;
    sequence: number;
    milestoneType: MilestoneType;
    outcomeMode: OutcomeMode;
    name: string;
    councilRoleCount: number;
    requiredArtifactTypes: string[];
    framework: { id: number; code: string; version: number; changedFromSource: boolean } | null;
    mappedSourceRoundSequence: number | null;
  }>;
}

export interface CloneResult {
  id: number;
  sourceTermId: number;
  targetTermId: number;
  frameworkStrategy: FrameworkStrategy;
  clonedAt: string;
  createdRounds: Round[];
}

/** Một khung Published trong ô chọn khung của mốc — đủ để nhận ra nó (docs/api/fwk.md, `GET /frameworks`). */
export interface FrameworkOption {
  id: number;
  code: string;
  version: number;
  name: string;
}
