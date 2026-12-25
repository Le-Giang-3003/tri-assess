// Nhãn hiển thị và mã lỗi OBS — docs/api/obs.md.

import type {
  ClaimLevel,
  DemoIssueSeverity,
  DemoResult,
  EligibilityReasonCode,
  ObservationStatus,
  ReviewSessionStatus,
} from './types';

export const LEVEL_LABEL: Record<ClaimLevel, string> = {
  Pass: 'Đạt',
  NeedsRevision: 'Cần chỉnh sửa',
  Fail: 'Không đạt',
};

export const OBSERVATION_STATUS_LABEL: Record<ObservationStatus, string> = {
  Declared: 'Nhóm khai',
  Confirmed: 'GVHD xác nhận',
  Recorded: 'Đã ghi',
  Unavailable: 'Chưa có số liệu',
};

export const SOURCE_LABEL: Record<'Internal' | 'External' | 'Industry', string> = {
  Internal: 'Nguồn: Internal',
  External: 'Nguồn: External',
  Industry: 'Nguồn: Industry',
};

export const DEMO_RESULT_LABEL: Record<DemoResult, string> = {
  NotDemoed: 'Chưa demo',
  Passed: 'Đạt',
  Failed: 'Không đạt',
};

export const SEVERITY_LABEL: Record<DemoIssueSeverity, string> = {
  Minor: 'Nhẹ',
  LogicError: 'Lỗi logic',
  ShowStopper: 'Chặn demo',
};

export const SESSION_STATUS_LABEL: Record<ReviewSessionStatus, string> = {
  Scheduled: 'Chưa mở',
  InProgress: 'Đang diễn ra',
  Completed: 'Đã đóng',
  Cancelled: 'Đã huỷ',
};

/** Toán tử ngưỡng hiện bằng ký hiệu toán học, không phải tên enum của backend. */
export const COMPARATOR_LABEL: Record<string, string> = { Gte: '≥', Lte: '≤' };

export const REASON_LABEL: Record<EligibilityReasonCode, string> = {
  oga_part_below_floor: 'Có phần OGA dưới mức sàn',
  oga_average_below_threshold: 'Điểm OGA trung bình dưới ngưỡng',
  meeting_attendance_below_threshold: 'Dự họp với GVHD dưới ngưỡng',
  insufficient_data: 'Chưa đủ dữ liệu',
};

export const OBS_MESSAGES: Record<string, string> = {
  OBSERVATION_SEALED:
    'Bộ minh chứng đã niêm phong nên đánh giá Internal chỉ đọc: không ai được sửa trụ của mình sau khi thấy trụ khác.',
  CLAIM_NOT_IN_ROUND_FRAMEWORK:
    'Nhận định không thuộc khung của mốc — tải lại trang, khung có thể vừa đổi.',
  CLAIM_SOURCE_NOT_MANUAL: 'Trụ này của nhận định lấy từ công cụ, không nhập tay.',
  CLAIM_VALUE_INVALID: 'Giá trị không đúng kiểu của nhận định.',
  CLAIM_STUDENT_SCOPE_MISMATCH: 'Sinh viên không khớp phạm vi của nhận định.',
  CONTRIBUTION_SHARE_SUM_INVALID: 'Tổng tỉ lệ đóng góp phải bằng 100%.',
  CONTRIBUTION_MEMBERS_MISMATCH:
    'Bảng phải có đúng mọi thành viên của nhóm — không thiếu, không thừa.',
  OGA_SCORES_LOCKED: 'Buổi hội đồng của nhóm đã bắt đầu — các phần OGA này đã khoá.',
  OGA_COMPONENTS_NOT_CONFIGURED:
    'Kỳ chưa khai bảy phần OGA — Program Manager cấu hình ở màn cấu hình kỳ.',
  OGA_COMPONENT_NOT_IN_TERM: 'Phần OGA không có trong cấu hình kỳ — tải lại trang.',
  ATTENDANCE_STUDENT_NOT_IN_TEAM: 'Sinh viên không thuộc nhóm của buổi này.',
  REVIEW_SESSION_NOT_IN_PROGRESS: 'Buổi review chưa mở hoặc đã đóng — mở buổi trước khi ghi.',
  JUDGMENT_NOTE_REQUIRED:
    'Sửa sau khi khoá phải kèm ghi chú: bằng chứng nào làm hội đồng đổi phán định.',
  DEMO_TARGET_NOT_IN_TEAM: 'Use case hoặc workflow không thuộc nhóm của buổi — tải lại danh sách.',
  SUBMISSION_NOT_SEALED:
    'Bộ minh chứng chưa niêm phong: hội đồng, công cụ và nhóm phải nhìn cùng một bộ tài liệu.',
  REVIEW_SESSION_NOT_OPENABLE: 'Buổi đã đóng hoặc đã huỷ nên không mở được nữa.',
  JUDGMENTS_ALREADY_LOCKED: 'Đánh giá đã được khoá — tải lại để thấy trạng thái mới.',
  JUDGMENTS_NOT_LOCKED: 'Phải khoá đánh giá trước khi đóng buổi.',
  ATTENDANCE_INCOMPLETE: 'Chưa điểm danh đủ — hoàn tất tab Điểm danh trước khi đóng buổi.',
  MINUTE_ENTRY_CONFLICT:
    'Dòng biên bản vừa bị người khác sửa — tải lại để thấy nội dung hiện hành.',
  MINUTES_READ_ONLY: 'Biên bản chỉ đọc — buổi đã đóng hoặc quyết định của mốc đã được duyệt.',
  MINUTES_LOCKED_BY_DECISION: 'Quyết định của mốc đã được duyệt — biên bản đã khoá theo nó.',
  DOSSIER_NOT_AVAILABLE: 'Hồ sơ chỉ được sinh sau niêm phong để mọi người đọc cùng một bản.',
};
