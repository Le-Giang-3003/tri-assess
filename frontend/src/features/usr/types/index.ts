// Type của module USR — docs/api/usr.md (TypeScript).

import type { AccountRole, Assignments } from '@/types/auth';

export interface UserReference {
  id: number;
  email: string;
  fullName: string;
}

export interface UserListItem {
  id: number;
  email: string;
  fullName: string;
  roles: AccountRole[];
  isActive: boolean;
  lastLoginAt: string | null;
  studentCode: string | null;
  lecturerCode: string | null;
  gitHubUsername: string | null;
}

export interface UserRole {
  name: AccountRole;
  assignedAt: string;
  managedBy: 'Import' | 'Admin';
}

/**
 * Body của `POST /users`. Chỉ hai role vận hành — `Lecturer` và `Student` vẫn chỉ đến từ import
 * (BR-06). Để trống `password` thì tài khoản đăng nhập bằng Google.
 */
export interface CreateUserBody {
  email: string;
  fullName: string;
  password?: string;
  role?: 'Admin' | 'ProgramManager';
  lecturerCode?: string;
  department?: string;
}

/** Body của `PUT /users/{id}` — thay toàn bộ, `null` là xoá giá trị cũ. */
export interface UpdateUserBody {
  email: string;
  fullName: string;
  studentCode: string | null;
  major: string | null;
  cohort: string | null;
  gitHubUsername: string | null;
  lecturerCode: string | null;
  department: string | null;
}

export interface UserDetail {
  id: number;
  email: string;
  fullName: string;
  isActive: boolean;
  lastLoginAt: string | null;
  roles: UserRole[];
  student: {
    studentCode: string;
    major: string | null;
    cohort: string | null;
    gitHubUsername: string | null;
  } | null;
  lecturer: { lecturerCode: string; department: string | null } | null;
  hasPassword: boolean;
  googleLinked: boolean;
  lockoutEndAt: string | null;
  privacyNotice: { acknowledgedVersion: number | null; acknowledgedAt: string | null };
  assignments: Assignments;
  createdAt: string;
}

export interface UserRoles {
  userId: number;
  roles: UserRole[];
}

export interface UserActivation {
  userId: number;
  isActive: boolean;
  revokedSessionCount: number;
  activeAssignments: Assignments;
}

/** `temporaryPassword` là bản rõ, máy chủ chỉ trả đúng một lần. */
export interface UserPasswordReset {
  userId: number;
  temporaryPassword: string;
  revokedSessionCount: number;
}

export interface AuditLogItem {
  id: number;
  createdAt: string;
  action: string;
  entityType: string;
  entityId: string;
  user: UserReference | null;
  ipAddress: string | null;
  oldValues: Record<string, unknown> | null;
  newValues: Record<string, unknown> | null;
}

export interface CurrentPrivacyNotice {
  version: number;
  effectiveAt: string;
  contentMarkdown: string;
  acknowledgedVersion: number | null;
  acknowledgementRequired: boolean;
  researchConsent: boolean;
  upcoming: {
    version: number;
    effectiveAt: string;
    contentMarkdown: string;
    acknowledged: boolean;
  } | null;
}

export interface PrivacyNoticeAcknowledgement {
  version: number;
  acknowledgedAt: string;
  researchConsent: boolean;
}

export type PrivacyNoticeStatus = 'Current' | 'Pending' | 'Superseded' | 'Withdrawn';

export interface PrivacyNoticeVersionSummary {
  version: number;
  status: PrivacyNoticeStatus;
  effectiveAt: string;
  publishedAt: string;
  publishedBy: UserReference | null;
  withdrawnAt: string | null;
  acknowledgedCount: number;
}

export interface PrivacyNoticeVersionDetail extends PrivacyNoticeVersionSummary {
  dataCollected: string;
  purposes: string;
  retention: string;
  llmDisclosure: string;
  contact: string;
  contentMarkdown: string;
}

export interface PrivacyNoticeAcknowledgementList {
  version: number;
  acknowledgedCount: number;
  notAcknowledgedCount: number;
  items: Array<{ user: UserReference & { roles: AccountRole[] }; acknowledgedAt: string | null }>;
}

// ---- Báo cáo phân quyền — FR-USR-06 ----

export type GeneratedReportStatus = 'Queued' | 'Running' | 'Succeeded' | 'Failed';
export type PermissionReportFormat = 'Xlsx' | 'Csv';

export interface StartPermissionReportRequest {
  format: PermissionReportFormat;
  termId?: number | null;
  roundId?: number | null;
  teamId?: number | null;
  role?: AccountRole | null;
}

export interface PermissionReportExport {
  id: number;
  status: GeneratedReportStatus;
  format: PermissionReportFormat;
  termId: number | null;
  roundId: number | null;
  teamId: number | null;
  role: AccountRole | null;
  fileName: string | null;
  errorMessage: string | null;
  generatedByUserId: number | null;
  generatedByEmail: string | null;
  createdAt: string;
  completedAt: string | null;
}

export type PermissionConflictType =
  | 'SupervisorOnOwnCouncil'
  | 'CouncilRoleCountMismatch'
  | 'TeamLeaderCountInvalid'
  | 'InactiveUserWithAssignment';

export interface PermissionConflict {
  type: PermissionConflictType;
  detail: string;
  userId: number | null;
  email: string | null;
  fullName: string | null;
  teamId: number | null;
  projectCode: string | null;
  roundId: number | null;
  roundName: string | null;
  councilId: number | null;
  councilCode: string | null;
  councilRole: string | null;
  expectedCount: number | null;
  actualCount: number | null;
}

export interface PermissionConflictQuery {
  termId?: number;
  roundId?: number;
  teamId?: number;
}

/** FR-USR-02 — một khoá của danh mục ĐÓNG (docs/api/usr.md 1.2.0). Không khoá nào là secret. */
export interface SystemSetting {
  key: string;
  /** Giá trị đang có hiệu lực — đã lưu, hoặc mặc định của danh mục. */
  value: string;
  valueType: 'Boolean' | 'Integer' | 'String';
  description: string;
  isRequired: boolean;
  /** false = chưa ai sửa, đang dùng giá trị mặc định. */
  isStored: boolean;
  updatedByUserId: number | null;
  updatedAt: string | null;
}
