// Type của module REG — docs/api/reg.md (TypeScript).

export type RegistrationVersionStatus = 'Draft' | 'Submitted' | 'Approved' | 'Baseline';
export type RegistrationChangeType = 'Added' | 'Modified' | 'Deleted';
export type FeaturePriority = 'Must' | 'Should' | 'Nice';
export type UseCaseTeamStatus = 'NotStarted' | 'InProgress' | 'Completed' | 'Dropped';
export type DemoResult = 'NotDemoed' | 'Passed' | 'Failed';
export type AiCodeEvidence = 'Unknown' | 'Found' | 'NotFound';

export interface RegistrationVersion {
  id: number;
  teamId: number;
  versionLabel: string;
  sequence: number;
  status: RegistrationVersionStatus;
  fileName: string | null;
  sha256: string | null;
  submittedAt: string | null;
  approvedByLecturerId: number | null;
  approvedAt: string | null;
  returnComment: string | null;
  baselineAt: string | null;
  featureCount: number;
  changeCount: number;
  isEditable: boolean;
  createdAt: string;
}

export interface RegisteredFeature {
  id: number;
  code: string;
  title: string;
  actorName: string;
  priority: FeaturePriority;
  isOutOfScope: boolean;
}

export interface RegistrationFormChange {
  id: number;
  sequence: number;
  changeType: RegistrationChangeType;
  description: string;
  reasonActionItemId: number | null;
  reference: string | null;
}

export interface RegistrationVersionDetail {
  version: RegistrationVersion;
  features: RegisteredFeature[];
  changes: RegistrationFormChange[];
}

export interface UseCase {
  id: number;
  teamId: number;
  code: string;
  name: string;
  featureId: number | null;
  featureCode: string | null;
  registeredInReport3: boolean;
  transactionCount: number;
  teamStatus: UseCaseTeamStatus;
  changeNote: string | null;
  supervisorConfirmedAt: string | null;
  demoResult: DemoResult;
  demoTransactionsVerified: boolean | null;
  aiCodeEvidence: AiCodeEvidence;
  isCompleted: boolean;
  isClaimedButNotVerified: boolean;
  isContradictedByDemo: boolean;
  workflowCount: number;
}

export interface DemoWorkflow {
  id: number;
  teamId: number;
  code: string;
  title: string;
  actors: string;
  preconditions: string | null;
  expectedResult: string;
  hasExceptionBranch: boolean;
  durationMinutes: number;
  presenterStudentId: number | null;
  sortOrder: number;
  frozenAt: string | null;
  demoResult: DemoResult;
  demoNote: string | null;
  useCases: Array<{ id: number; code: string; name: string }>;
}

export interface DemoWorkflowSet {
  teamId: number;
  workflows: DemoWorkflow[];
  frozenAt: string | null;
  minWorkflows: number;
  maxWorkflows: number;
  freezeBlockers: string[];
  uncoveredActors: string[];
}

export interface TraceabilityUseCase {
  useCaseId: number;
  code: string;
  name: string;
  teamStatus: UseCaseTeamStatus;
  demoResult: DemoResult;
  aiCodeEvidence: AiCodeEvidence;
  isCompleted: boolean;
  isClaimedButNotVerified: boolean;
  isContradictedByDemo: boolean;
  supervisorConfirmedAt: string | null;
  workflows: Array<{
    workflowId: number;
    code: string;
    title: string;
    demoResult: DemoResult;
    frozenAt: string | null;
  }>;
}

export interface TraceabilityFeature {
  featureId: number;
  code: string;
  title: string;
  actorName: string;
  priority: FeaturePriority;
  isOutOfScope: boolean;
  useCases: TraceabilityUseCase[];
  hasCompletedUseCase: boolean;
}

export interface TraceabilitySummary {
  featureCount: number;
  inScopeFeatureCount: number;
  featuresWithoutUseCase: number;
  featuresWithoutCompletedUseCase: number;
  useCaseCount: number;
  completedUseCaseCount: number;
  claimedButNotVerifiedCount: number;
  workflowCount: number;
  frozenWorkflowCount: number;
}

export interface TraceabilityMatrix {
  teamId: number;
  projectCode: string;
  baselineVersionLabel: string | null;
  sourceVersionLabel: string | null;
  generatedAt: string;
  features: TraceabilityFeature[];
  unlinkedUseCases: TraceabilityUseCase[];
  summary: TraceabilitySummary;
}
