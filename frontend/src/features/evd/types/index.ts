// Hợp đồng TypeScript của module EVD — docs/api/evd.md (phần TypeScript).

// ── Enum ────────────────────────────────────────────────────────────────────────
export type SubmissionStatus = 'Draft' | 'Finalized' | 'Sealed';
export type RepositoryProvider = 'GitHub';

/** Sáu loại file mà NFR-07 cho phép. */
export const ALLOWED_ARTIFACT_EXTENSIONS = [
  '.pdf',
  '.docx',
  '.pptx',
  '.xlsx',
  '.md',
  '.zip',
] as const;

/** Trần dung lượng một file: 50 MB (NFR-07). */
export const MAX_ARTIFACT_BYTES = 50 * 1024 * 1024;

// ── Object ──────────────────────────────────────────────────────────────────────
export interface ArtifactType {
  code: string;
  name: string;
  sortOrder: number;
  isActive: boolean;
}

export interface SubmissionArtifact {
  id: number;
  artifactTypeCode: string;
  artifactTypeName: string;
  version: number;
  fileName: string | null;
  downloadFileName: string;
  externalUrl: string | null;
  contentType: string | null;
  sizeBytes: number | null;
  sha256: string | null;
  changeNote: string | null;
  uploadedByStudentId: number;
  uploadedByFullName: string;
  createdAt: string;
  isLatestOfTag: boolean;
  isFinal: boolean;
  hasFile: boolean;
}

export interface Submission {
  id: number;
  teamId: number;
  projectCode: string;
  roundId: number;
  roundName: string;
  milestoneType: string;
  status: SubmissionStatus;
  lockAt: string | null;
  canUpload: boolean;
  finalizedAt: string | null;
  finalizedByStudentId: number | null;
  sealedAt: string | null;
  isAutoFinalized: boolean;
  isIncomplete: boolean;
  commitSha: string | null;
  note: string | null;
  rowVersion: number;
  requiredTags: string[];
  missingRequiredTags: string[];
  artifacts: SubmissionArtifact[];
}

export interface TeamRepository {
  id: number;
  teamId: number;
  provider: RepositoryProvider;
  owner: string;
  name: string;
  fullName: string;
  defaultBranch: string;
  isActive: boolean;
  lastSyncedAt: string | null;
  registeredByStudentId: number;
  createdAt: string;
}

// ── Request ─────────────────────────────────────────────────────────────────────
export interface CreateArtifactTypeRequest {
  code: string;
  name: string;
  sortOrder?: number;
}

export interface UpdateArtifactTypeRequest {
  name?: string;
  sortOrder?: number;
  isActive?: boolean;
}

/** `POST …/submission/artifacts` là `multipart/form-data`, không phải JSON. */
export interface UploadArtifactForm {
  artifactTypeCode: string;
  file?: File;
  externalUrl?: string;
  changeNote?: string;
}

export interface RegisterTeamRepositoryRequest {
  repository: string;
  defaultBranch?: string;
}
