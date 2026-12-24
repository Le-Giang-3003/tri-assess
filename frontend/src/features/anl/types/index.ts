// Hợp đồng của docs/api/anl.md (TypeScript).

export type MetricKey =
  | 'commit_share'
  | 'owned_path_commit_share'
  | 'commit_week_concentration'
  | 'active_weeks'
  | 'pr_review_ratio'
  | 'line_coverage';

export type EarlyWarningKey =
  | 'commits_concentrated_on_one_person'
  | 'commits_concentrated_in_last_weeks'
  | 'not_enough_medium_use_cases'
  | 'declared_share_gap';

export interface RepositorySyncResult {
  repositoryId: number;
  fullName: string;
  newCommitCount: number;
  newCommitFileCount: number;
  pullRequestCount: number;
  syncedAt: string | null;
  unavailableReason: string | null;
}

export interface WeeklyCommit {
  isoWeek: number;
  /** Thứ Hai đầu tuần, `2026-09-07`. Backend trước anl 1.1.0 không trả. */
  weekStart?: string;
  commitCount: number;
}

export interface StudentContribution {
  studentId: number;
  studentName: string;
  studentCode: string | null;
  gitHubUsername: string | null;
  declaredSharePercent: number | null;
  commitSharePercent: number | null;
  deltaPercent: number | null;
  ownedPathCommitSharePercent: number | null;
  commitCount: number;
  weeklyCommits: WeeklyCommit[];
}

export interface QualityTrendPoint {
  collectedAt: string;
  commitSha: string;
  metricKey: MetricKey;
  value: number;
  unit: string | null;
}

export interface TeamAnalytics {
  teamId: number;
  projectCode: string;
  repositoryFullName: string | null;
  lastSyncedAt: string | null;
  contributingCommitCount: number;
  mergeCommitCount: number;
  weeklyCommits: WeeklyCommit[];
  students: StudentContribution[];
  pullRequestReviewRatioPercent: number | null;
  pullRequestCount: number;
  qualityTrend: QualityTrendPoint[];
}

export interface EarlyWarning {
  key: EarlyWarningKey;
  value: number;
  threshold: number;
  studentId: number | null;
  studentName: string | null;
}

export interface EarlyWarningSet {
  teamId: number;
  roundId: number;
  milestoneType: string;
  evaluatedAgainstFrameworkCode: string | null;
  generatedAt: string;
  warnings: EarlyWarning[];
}

export type MetricProvider = 'GitHub' | 'SonarQube' | 'CiCoverage';
export type MetricScope = 'Team' | 'Individual';
export type AnalyticsSnapshotStatus = 'Running' | 'Succeeded' | 'Failed';

export interface MetricDefinition {
  key: MetricKey;
  name: string;
  unit: string | null;
  provider: MetricProvider;
  scope: MetricScope;
  higherIsBetter: boolean;
  description: string;
  feedsClaimCodes: string[];
}

export interface MetricValue {
  metricKey: MetricKey;
  studentId: number | null;
  studentName: string | null;
  value: number;
  unit: string | null;
}

export interface AnalyticsSnapshot {
  snapshotId: number;
  repositoryId: number;
  teamId: number;
  submissionId: number | null;
  commitSha: string;
  status: AnalyticsSnapshotStatus;
  collectedAt: string;
  toolVersions: Record<string, string> | null;
  errorMessage: string | null;
  values: MetricValue[];
}
