// Nhãn hiển thị của enum ACD — docs/api/acd.md (Giá trị enum), SRS §5.5.1–5.5.3.

import { MAX_SUPERVISORS_PER_TEAM } from '@/constants/limits';
import type { MilestoneType, OutcomeMode } from '@/types/auth';

import type {
  CheckStatus,
  ImportStatus,
  ReviewerPolicy,
  RoundStatus,
  TeamStatus,
  TermStatus,
} from './types';

export const TERM_STATUS_LABEL: Record<TermStatus, string> = {
  Upcoming: 'Sắp tới',
  Active: 'Đang diễn ra',
  Closed: 'Đã đóng',
};

export const TEAM_STATUS_LABEL: Record<TeamStatus, string> = {
  Active: 'Đang hoạt động',
  Suspended: 'Tạm dừng',
  Completed: 'Đã hoàn thành',
};

export const MILESTONE_TYPE_LABEL: Record<MilestoneType, string> = {
  ScopeReview: 'Review phạm vi',
  DesignReview: 'Review thiết kế',
  EligibilityCommittee: 'Hội đồng xét điều kiện',
  DefenseCommittee: 'Hội đồng bảo vệ',
  SecondDefense: 'Bảo vệ lần 2',
};

export const OUTCOME_MODE_LABEL: Record<OutcomeMode, string> = {
  None: 'Không ra kết quả',
  ClaimCeiling: 'Trần nhận định',
  ScoreMatrix: 'Ma trận điểm',
};

export const REVIEWER_POLICY_LABEL: Record<ReviewerPolicy, string> = {
  Free: 'Tự do',
  KeepAtLeastOne: 'Giữ ít nhất một phản biện cũ',
  AllNew: 'Toàn bộ phản biện mới',
};

/** Thứ tự vòng đời — dùng để vẽ thang trạng thái. */
export const ROUND_STATUSES: RoundStatus[] = [
  'Draft',
  'SlotRegistration',
  'Scheduling',
  'Submission',
  'Reviewing',
  'Closed',
];

export const ROUND_STATUS_LABEL: Record<RoundStatus, string> = {
  Draft: 'Nháp',
  SlotRegistration: 'Đăng ký slot',
  Scheduling: 'Xếp lịch',
  Submission: 'Nộp minh chứng',
  Reviewing: 'Đang đánh giá',
  Closed: 'Đã đóng',
};

export const CHECK_STATUS_LABEL: Record<CheckStatus, string> = {
  Passed: 'Đạt',
  Failed: 'Chưa đạt',
  Warning: 'Còn thiếu',
  Deferred: 'Chưa kiểm được',
};

export const IMPORT_STATUS_LABEL: Record<ImportStatus, string> = {
  Processing: 'Đang xử lý',
  Completed: 'Xong',
  Failed: 'Không xử lý được',
};

export const TERM_MESSAGES = {
  TERM_CODE_TAKEN: 'Mã kỳ này đã có.',
  BASELINE_DEADLINE_OUTSIDE_TERM: 'Hạn chốt baseline phải nằm trong khoảng ngày của kỳ.',
  TERM_HAS_TEAMS: 'Kỳ đã có nhóm nên không xoá được — đặt trạng thái "Đã đóng" thay vì xoá.',
};

export const TEAM_MESSAGES = {
  TEAM_PROJECT_CODE_TAKEN: 'Mã đề tài này đã có trong kỳ.',
  TEAM_LEADER_REQUIRED: 'Nhóm phải có đúng một leader.',
  TEAM_TOO_MANY_SUPERVISORS: `Một nhóm có tối đa ${MAX_SUPERVISORS_PER_TEAM} GVHD.`,
  TEAM_PRIMARY_SUPERVISOR_REQUIRED: 'Có GVHD thì phải chọn đúng một GVHD chính.',
  STUDENT_ALREADY_IN_TEAM: 'Một sinh viên đã thuộc nhóm khác của kỳ này.',
  TEAM_COMPOSITION_LOCKED: 'Một mốc của kỳ đã rời trạng thái Nháp — thành phần nhóm bị khoá.',
  NOT_FOUND: 'Có ID không phải sinh viên / giảng viên đã import.',
};

export const ROUND_MESSAGES = {
  ROUND_SEQUENCE_TAKEN: 'Kỳ đã có mốc ở thứ tự này.',
  FRAMEWORK_NOT_PUBLISHED: 'Khung đánh giá chưa Published.',
  FRAMEWORK_MILESTONE_TYPE_MISMATCH: 'Khung thuộc loại mốc khác.',
  FRAMEWORK_NOT_ALLOWED_FOR_SECOND_DEFENSE:
    'Mốc bảo vệ lần 2 không dùng khung riêng — chọn mốc nguồn.',
  SOURCE_ROUND_REQUIRED: 'Mốc bảo vệ lần 2 cần một mốc nguồn.',
  SOURCE_ROUND_NOT_ALLOWED: 'Chỉ mốc bảo vệ lần 2 có mốc nguồn.',
  SOURCE_ROUND_NOT_IN_SAME_TERM: 'Mốc nguồn phải cùng kỳ.',
  SOURCE_ROUND_NOT_BINDING: 'Mốc nguồn phải là mốc ra kết quả (không phải Review).',
  ARTIFACT_TYPE_INACTIVE: 'Có tag tài liệu đang bị vô hiệu hoá.',
  ROUND_NOT_CONFIGURABLE: 'Mốc đã qua giai đoạn đăng ký slot — cấu hình bị khoá.',
  ROUND_CLOSED: 'Mốc đã đóng, chỉ đọc.',
  NOT_FOUND: 'Không tìm thấy khung, mốc nguồn hoặc tag tài liệu theo mã đã nhập.',
};
