// Object của module FWK — docs/api/fwk.md (TypeScript). Request body ở cuối file.

export type MilestoneTypeWithFramework =
  'ScopeReview' | 'DesignReview' | 'EligibilityCommittee' | 'DefenseCommittee';
export type FrameworkStatus = 'Draft' | 'Published' | 'Archived';
export type ClaimCategory = 'Condition' | 'Criterion';
export type ClaimValueType = 'Level' | 'YesNo' | 'Number';
export type ClaimScope = 'Team' | 'Individual';
export type ClaimConsequenceScope = 'Team' | 'Student';
export type ClaimComparator = 'Gte' | 'Lte';
export type CeilingOutcome = 'Pass' | 'PassWithRevisions' | 'RetakeDefense2' | 'Redo';
export type ClaimSourcePillar = 'Internal' | 'External' | 'Industry';
export type ClaimSourceOrigin = 'Manual' | 'Derived';
export type ScoreComponentScope = 'Team' | 'Individual';

export interface FrameworkListItem {
  id: number;
  code: string;
  version: number;
  milestoneType: MilestoneTypeWithFramework;
  name: string;
  status: FrameworkStatus;
  supersedesFrameworkId: number | null;
  claimCount: number;
  scoreComponentCount: number;
  usedByRoundCount: number;
  publishedAt: string | null;
  isEditable: boolean;
  createdAt: string;
}

export interface Framework {
  id: number;
  code: string;
  version: number;
  milestoneType: MilestoneTypeWithFramework;
  name: string;
  sourceDocument: string | null;
  supersedesFrameworkId: number | null;
  passScoreThreshold: number | null;
  status: FrameworkStatus;
  publishedAt: string | null;
  publishedByUserId: number | null;
  publishedByName: string | null;
  createdByUserId: number;
  createdAt: string;
  isEditable: boolean;
  allowsClaimCeilings: boolean;
  allowsScoreComponents: boolean;
  claims: Claim[];
  scoreComponents: ScoreComponent[];
  usedByRoundCount: number;
}

export interface Claim {
  id: number;
  code: string;
  category: ClaimCategory;
  title: string;
  description: string | null;
  guidanceForTeams: string | null;
  valueType: ClaimValueType;
  /** Nhận định được ĐÁNH GIÁ ở cấp nào. */
  scope: ClaimScope;
  comparator: ClaimComparator | null;
  threshold: number | null;
  tolerance: number;
  isCritical: boolean;
  /** Mức trần ÁP LÊN AI — khác `scope`. */
  consequenceScope: ClaimConsequenceScope;
  ceilingOnNotMet: CeilingOutcome | null;
  ceilingOnNeedsRevision: CeilingOutcome | null;
  ceilingOnFail: CeilingOutcome | null;
  sortOrder: number;
  sources: ClaimSource[];
  standardRefs: ClaimStandardRef[];
}

export interface ClaimSource {
  source: ClaimSourcePillar;
  isRequired: boolean;
  origin: ClaimSourceOrigin;
  checkKey: string | null;
  passThreshold: number | null;
  failThreshold: number | null;
  inputHint: string | null;
}

export interface ClaimStandardRef {
  id: number;
  standard: string;
  reference: string;
  note: string | null;
}

export interface ScoreComponent {
  id: number;
  code: string;
  name: string;
  description: string | null;
  maxScore: number;
  weightPercent: number;
  scoreScope: ScoreComponentScope;
  passFloor: number | null;
  displayOrder: number;
}

export interface ScoreComponentSet {
  frameworkId: number;
  components: ScoreComponent[];
  totalWeightPercent: number;
  passScoreThreshold: number | null;
  isEditable: boolean;
}

export type BlockerKey =
  | 'CLAIMS_REQUIRED'
  | 'CLAIM_WITHOUT_SOURCE'
  | 'CLAIM_MISSING_COMPARATOR'
  | 'CLAIM_MISSING_THRESHOLD'
  | 'CLAIM_CEILING_NOT_ALLOWED'
  | 'CLAIM_INDIVIDUAL_WITH_AI_SOURCE'
  | 'SOURCE_CHECK_KEY_REQUIRED'
  | 'SOURCE_CHECK_KEY_UNKNOWN'
  | 'SCORE_COMPONENTS_REQUIRED'
  | 'SCORE_COMPONENTS_NOT_ALLOWED'
  | 'SCORE_COMPONENT_WEIGHT_SUM_INVALID';

export interface Blocker {
  key: BlockerKey;
  claimCode: string | null;
  message: string;
}

export interface PublishPreflight {
  frameworkId: number;
  code: string;
  version: number;
  milestoneType: MilestoneTypeWithFramework;
  status: FrameworkStatus;
  canPublish: boolean;
  blockers: Blocker[];
}

export interface HistoryVersion {
  id: number;
  version: number;
  milestoneType: MilestoneTypeWithFramework;
  name: string;
  status: FrameworkStatus;
  supersedesFrameworkId: number | null;
  publishedAt: string | null;
  publishedByUserId: number | null;
  publishedByName: string | null;
  claimCount: number;
  usedByRoundCount: number;
  createdAt: string;
}

export interface FrameworkHistory {
  code: string;
  versions: HistoryVersion[];
}

export interface FieldChange {
  field: string;
  from: string | null;
  to: string | null;
}

export interface DiffSide {
  id: number;
  version: number;
  status: FrameworkStatus;
  publishedAt: string | null;
}

export interface ClaimSummary {
  code: string;
  title: string;
  valueType: ClaimValueType;
  scope: ClaimScope;
}

export interface FrameworkDiff {
  code: string;
  from: DiffSide;
  to: DiffSide;
  addedClaims: ClaimSummary[];
  removedClaims: ClaimSummary[];
  changedClaims: { code: string; title: string; changes: FieldChange[] }[];
  frameworkChanges: FieldChange[];
}

export interface UsageDecision {
  decisionId: number;
  roundId: number;
  teamId: number;
  teamProjectCode: string;
  /** Phiên bản chép lúc soạn quyết định (FR-TRI-06), không đọc lại từ mốc. */
  frameworkVersion: number;
  publishedAt: string;
}

export interface FrameworkUsage {
  frameworkId: number;
  code: string;
  version: number;
  rounds: {
    roundId: number;
    termId: number;
    termCode: string;
    name: string;
    milestoneType: string;
    sequence: number;
    status: string;
  }[];
  /** Quyết định đã `Published` dựa trên phiên bản này, mới nhất trước (docs/api/fwk.md 1.1.0). */
  decisions: UsageDecision[];
  /** Luôn `false` từ fwk.md 1.1.0 — giữ để khớp hợp đồng. */
  decisionsNotAvailableYet: boolean;
}

export interface FrameworkVersionCreated {
  framework: Framework;
  sourceFrameworkId: number;
  copiedClaimCount: number;
  copiedSourceCount: number;
  copiedStandardRefCount: number;
  copiedScoreComponentCount: number;
}

// ---- Request body ----

export interface FrameworkQuery {
  q?: string;
  milestoneType?: MilestoneTypeWithFramework;
  status?: FrameworkStatus;
  sort?: string;
  page: number;
  pageSize: number;
}

export interface CreateFrameworkBody {
  code: string;
  milestoneType: MilestoneTypeWithFramework;
  name: string;
  sourceDocument?: string;
  passScoreThreshold?: number;
}

/** `PATCH /frameworks/{id}` — field `undefined` = không đổi; gỡ bằng cờ `clear*`. */
export interface UpdateFrameworkBody {
  name?: string;
  sourceDocument?: string;
  clearSourceDocument?: boolean;
  passScoreThreshold?: number;
  clearPassScoreThreshold?: boolean;
}

export interface ClaimSourceRequest {
  source: ClaimSourcePillar;
  isRequired: boolean;
  origin: ClaimSourceOrigin;
  checkKey: string | null;
  passThreshold: number | null;
  failThreshold: number | null;
  inputHint: string | null;
}

export interface ClaimRequest {
  code: string;
  category: ClaimCategory;
  title: string;
  description: string | null;
  guidanceForTeams: string | null;
  valueType: ClaimValueType;
  scope: ClaimScope;
  comparator: ClaimComparator | null;
  threshold: number | null;
  tolerance: number;
  isCritical: boolean;
  consequenceScope: ClaimConsequenceScope;
  ceilingOnNotMet: CeilingOutcome | null;
  ceilingOnNeedsRevision: CeilingOutcome | null;
  ceilingOnFail: CeilingOutcome | null;
  sortOrder?: number;
  /** Chỉ `POST` đọc field này; `PUT /claims/{id}` bỏ qua nó. */
  sources?: ClaimSourceRequest[];
}

export interface StandardRefRequest {
  standard: string;
  reference: string;
  note: string | null;
}

export interface ScoreComponentRequest {
  code: string;
  name: string;
  description: string | null;
  maxScore: number;
  weightPercent: number;
  scoreScope: ScoreComponentScope;
  passFloor: number | null;
  displayOrder?: number;
}
