// Type của module USR — docs/api/usr.md (TypeScript). Chỉ phần màn hình đang dùng.

import type { AccountRole } from '@/types/auth';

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

export interface PrivacyNoticeAcknowledgementList {
  version: number;
  acknowledgedCount: number;
  notAcknowledgedCount: number;
  items: Array<{ user: UserReference & { roles: AccountRole[] }; acknowledgedAt: string | null }>;
}
