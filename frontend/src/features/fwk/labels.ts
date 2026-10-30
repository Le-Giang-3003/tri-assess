// Nhãn hiển thị của enum FWK và thông điệp lỗi theo `code` — docs/api/fwk.md.

import type {
  CeilingOutcome,
  ClaimCategory,
  ClaimComparator,
  ClaimConsequenceScope,
  ClaimScope,
  ClaimSourceOrigin,
  ClaimSourcePillar,
  ClaimValueType,
  FrameworkStatus,
  MilestoneTypeWithFramework,
  ScoreComponentScope,
} from './types';

export const FRAMEWORK_STATUS_LABEL: Record<FrameworkStatus, string> = {
  Draft: 'Nháp',
  Published: 'Đã publish',
  Archived: 'Đã lưu trữ',
};

/** Bốn loại mốc có khung riêng — Bảo vệ lần 2 kế thừa tiêu chí của mốc nguồn. */
export const FRAMEWORK_MILESTONE_TYPE_LABEL: Record<MilestoneTypeWithFramework, string> = {
  ScopeReview: 'Review phạm vi',
  DesignReview: 'Review thiết kế',
  EligibilityCommittee: 'Hội đồng xét điều kiện',
  DefenseCommittee: 'Hội đồng bảo vệ',
};

export const FRAMEWORK_MILESTONE_TYPES = Object.keys(
  FRAMEWORK_MILESTONE_TYPE_LABEL,
) as MilestoneTypeWithFramework[];

export const CLAIM_CATEGORY_LABEL: Record<ClaimCategory, string> = {
  Condition: 'Điều kiện',
  Criterion: 'Tiêu chí',
};

export const VALUE_TYPE_LABEL: Record<ClaimValueType, string> = {
  Level: 'Mức (Đạt / Cần sửa / Không đạt)',
  YesNo: 'Có / Không',
  Number: 'Số',
};

/** Nhận định được ĐÁNH GIÁ ở cấp nào. */
export const SCOPE_LABEL: Record<ClaimScope, string> = {
  Team: 'Nhóm',
  Individual: 'Từng sinh viên',
};

/** Mức trần ÁP LÊN AI — cố ý đặt chữ khác hẳn `SCOPE_LABEL` để không đọc nhầm. */
export const CONSEQUENCE_LABEL: Record<ClaimConsequenceScope, string> = {
  Team: 'Cả nhóm',
  Student: 'Riêng sinh viên',
};

export const COMPARATOR_LABEL: Record<ClaimComparator, string> = {
  Gte: '≥',
  Lte: '≤',
};

/** Thứ tự từ tốt xuống xấu — giữ đúng thứ tự này khi dựng ô chọn. */
export const CEILING_LABEL: Record<CeilingOutcome, string> = {
  Pass: 'Đạt',
  PassWithRevisions: 'Đạt kèm sửa',
  RetakeDefense2: 'Bảo vệ lần 2',
  Redo: 'Làm lại',
};

export const ORIGIN_LABEL: Record<ClaimSourceOrigin, string> = {
  Manual: 'Ghi tay',
  Derived: 'Dẫn xuất',
};

export const PILLARS: ClaimSourcePillar[] = ['Internal', 'External', 'Industry'];

/** Ai cung cấp giá trị của mỗi trụ — ghi chú dưới tên trụ. */
export const PILLAR_NOTE: Record<ClaimSourcePillar, string> = {
  Internal: 'GVHD',
  External: 'hội đồng',
  Industry: 'dữ liệu & công cụ',
};

export const SCORE_SCOPE_LABEL: Record<ScoreComponentScope, string> = {
  Team: 'Nhóm',
  Individual: 'Từng sinh viên',
};

/**
 * Trạng thái mốc trong `FrameworkUsage.rounds` — API trả chuỗi. Chép chữ của ACD (không import chéo
 * module); giá trị lạ thì nơi gọi hiện nguyên chuỗi.
 */
export const ROUND_STATUS_LABEL: Record<string, string> = {
  Draft: 'Nháp',
  SlotRegistration: 'Đăng ký slot',
  Scheduling: 'Xếp lịch',
  Submission: 'Nộp minh chứng',
  Reviewing: 'Đang đánh giá',
  Closed: 'Đã đóng',
};

const DIFF_COLUMN_LABEL: Record<string, string> = {
  code: 'Mã',
  title: 'Nội dung',
  description: 'Mô tả',
  guidanceForTeams: 'Hướng dẫn cho nhóm',
  category: 'Loại',
  valueType: 'Kiểu giá trị',
  scope: 'Đánh giá ở',
  consequenceScope: 'Trần áp lên',
  comparator: 'Toán tử',
  threshold: 'Ngưỡng',
  tolerance: 'Dung sai',
  isCritical: 'Trọng yếu',
  ceilingOnNotMet: 'Trần khi không đạt',
  ceilingOnNeedsRevision: 'Trần khi cần sửa',
  ceilingOnFail: 'Trần khi không đạt (mức)',
  sortOrder: 'Thứ tự',
  standardRefs: 'Neo tiêu chuẩn',
  isRequired: 'bắt buộc',
  origin: 'cách lấy',
  checkKey: 'checkKey',
  passThreshold: 'ngưỡng Đạt',
  failThreshold: 'ngưỡng Không đạt',
  inputHint: 'gợi ý cho người ghi',
  name: 'Tên',
  sourceDocument: 'Văn bản căn cứ',
  passScoreThreshold: 'Ngưỡng điểm tổng',
  maxScore: 'điểm tối đa',
  weightPercent: 'trọng số',
  scoreScope: 'phạm vi chấm',
  passFloor: 'điểm sàn',
  displayOrder: 'thứ tự',
};

/**
 * Tên `field` của diff (docs/api/fwk.md — `FieldChange`) thành chữ đọc được:
 * `threshold` → "Ngưỡng", `sources.Industry.checkKey` → "Nguồn Industry · checkKey",
 * `scoreComponents.PRESENT.weightPercent` → "Thành phần điểm PRESENT · trọng số".
 * Không nhận ra thì trả `null` để nơi gọi hiện nguyên tên field.
 */
export function diffFieldLabel(field: string): string | null {
  const [head, key, column] = field.split('.');
  if (head === 'sources' && key) {
    const part = column ? DIFF_COLUMN_LABEL[column] : undefined;
    if (column && !part) return null;
    return part ? `Nguồn ${key} · ${part}` : `Nguồn ${key}`;
  }
  if (head === 'scoreComponents' && key) {
    const part = column ? DIFF_COLUMN_LABEL[column] : undefined;
    if (column && !part) return null;
    return part ? `Thành phần điểm ${key} · ${part}` : `Thành phần điểm ${key}`;
  }
  return key === undefined ? (DIFF_COLUMN_LABEL[field] ?? null) : null;
}

export const FWK_MESSAGES: Record<string, string> = {
  FRAMEWORK_NOT_EDITABLE:
    'Khung đã publish nên chỉ đọc (BR-21). Muốn đổi tiêu chí, tạo phiên bản mới.',
  FRAMEWORK_CODE_VERSION_TAKEN: 'Mã khung này đã có. Mở khung đó và tạo phiên bản mới.',
  FRAMEWORK_PASS_SCORE_THRESHOLD_NOT_ALLOWED: 'Chỉ khung Hội đồng bảo vệ có ngưỡng điểm tổng.',
  CLAIM_CODE_TAKEN: 'Mã nhận định này đã có trong khung.',
  CLAIM_CEILING_NOT_ALLOWED: 'Chỉ khung Hội đồng xét điều kiện khai được mức trần.',
  CLAIM_SOURCE_CHECK_KEY_REQUIRED: 'Nguồn dẫn xuất phải có checkKey.',
  CLAIM_SOURCE_CHECK_KEY_UNKNOWN:
    'checkKey này không có trong danh mục của hệ thống — chọn một key trong danh sách gợi ý.',
  CLAIM_SOURCE_AI_NOT_ALLOWED_FOR_INDIVIDUAL:
    'Nhận định chấm từng sinh viên không được dùng nguồn AI (BR-22). Gỡ nguồn AI trước, hoặc dùng metric.',
  SCORE_COMPONENTS_NOT_ALLOWED: 'Chỉ khung Hội đồng bảo vệ có ma trận điểm.',
  SCORE_COMPONENT_WEIGHT_SUM_INVALID: 'Tổng trọng số phải bằng 100.',
  FRAMEWORK_NOT_READY_TO_PUBLISH: 'Khung còn việc chưa xong — xem danh sách bên dưới.',
  FRAMEWORK_ALREADY_PUBLISHED: 'Khung vừa được publish ở nơi khác — đã tải lại.',
  FRAMEWORK_DRAFT_VERSION_EXISTS: 'Mã này đã có một bản nháp — sửa bản đó thay vì tạo thêm.',
  FRAMEWORK_DIFF_SAME_VERSION: 'Chọn hai phiên bản khác nhau để so.',
  FRAMEWORK_DIFF_CODE_MISMATCH: 'Chỉ so được hai phiên bản của cùng một mã khung.',
  NOT_FOUND: 'Không có khung này.',
};
