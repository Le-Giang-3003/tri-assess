// Object dùng chung của AUTH, cũng được USR dùng lại — docs/api/auth.md (TypeScript).

export type AccountRole = 'Admin' | 'ProgramManager' | 'Lecturer' | 'Student';
export type MilestoneType =
  'ScopeReview' | 'DesignReview' | 'EligibilityCommittee' | 'DefenseCommittee' | 'SecondDefense';
export type OutcomeMode = 'None' | 'ClaimCeiling' | 'ScoreMatrix';
export type CouncilRole = 'Chair' | 'Reviewer' | 'Secretary';
export type SessionStatus = 'Scheduled' | 'InProgress' | 'Completed' | 'Cancelled';

export interface PrivacyNoticeState {
  currentVersion: number;
  acknowledgedVersion: number | null;
  acknowledgementRequired: boolean;
  researchConsent: boolean;
  upcoming: { version: number; effectiveAt: string; acknowledged: boolean } | null;
}

export interface UserSummary {
  id: number;
  email: string;
  fullName: string;
  roles: AccountRole[];
  isFirstSignIn: boolean;
}

export interface AuthSession {
  accessToken: string;
  tokenType: 'Bearer';
  expiresIn: number;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
  user: UserSummary;
  privacyNotice: PrivacyNoticeState;
}

export interface Assignments {
  teams: Array<{ teamId: number; projectCode: string; termId: number; isLeader: boolean }>;
  supervisedTeams: Array<{
    teamId: number;
    projectCode: string;
    termId: number;
    isPrimary: boolean;
  }>;
  councilMemberships: Array<{
    councilId: number;
    roundId: number;
    roundName: string;
    milestoneType: MilestoneType;
    outcomeMode: OutcomeMode;
    councilRole: CouncilRole;
    sessions: Array<{
      sessionId: number;
      teamId: number;
      projectCode: string;
      status: SessionStatus;
      judgmentLockedAt: string | null;
    }>;
  }>;
}

export interface Me {
  user: {
    id: number;
    email: string;
    fullName: string;
    isActive: boolean;
    lastLoginAt: string | null;
    hasPassword: boolean;
    googleLinked: boolean;
  };
  roles: AccountRole[];
  student: {
    studentCode: string;
    gitHubUsername: string | null;
    major: string | null;
    cohort: string | null;
  } | null;
  lecturer: { lecturerCode: string; department: string | null } | null;
  assignments: Assignments;
  privacyNotice: PrivacyNoticeState;
}
