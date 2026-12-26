// Nhãn hiển thị của enum REG — docs/api/reg.md (Giá trị enum).

import type {
  AiCodeEvidence,
  DemoResult,
  FeaturePriority,
  RegistrationChangeType,
  RegistrationVersionStatus,
  UseCaseTeamStatus,
} from './types';

export const VERSION_STATUS_LABEL: Record<RegistrationVersionStatus, string> = {
  Draft: 'Nháp',
  Submitted: 'Đã gửi GVHD',
  Approved: 'Đã duyệt',
  Baseline: 'Baseline',
};

export const CHANGE_TYPE_LABEL: Record<RegistrationChangeType, string> = {
  Added: 'Đã thêm',
  Modified: 'Đã sửa',
  Deleted: 'Đã bỏ',
};

export const PRIORITY_LABEL: Record<FeaturePriority, string> = {
  Must: 'Must',
  Should: 'Should',
  Nice: 'Nice',
};

export const TEAM_STATUS_LABEL: Record<UseCaseTeamStatus, string> = {
  NotStarted: 'Chưa làm',
  InProgress: 'Đang làm',
  Completed: 'Đã xong',
  Dropped: 'Đã bỏ',
};

export const DEMO_RESULT_LABEL: Record<DemoResult, string> = {
  NotDemoed: 'Chưa demo',
  Passed: 'Đạt',
  Failed: 'Không đạt',
};

export const AI_EVIDENCE_LABEL: Record<AiCodeEvidence, string> = {
  Unknown: 'Chưa đọc',
  Found: 'Thấy trong code',
  NotFound: 'Không thấy',
};

export const REG_MESSAGES = {
  REGISTRATION_FILE_REQUIRED: 'Chọn file phiếu (.docx hoặc .pdf).',
  REGISTRATION_FEATURES_REQUIRED:
    'Phiên bản chưa có tính năng nào — khai ít nhất một tính năng trước khi gửi hoặc chốt baseline.',
  REGISTRATION_INITIAL_VERSION_EXISTS: 'Nhóm đã có phiếu gốc v1.0.',
  REGISTRATION_INITIAL_VERSION_MISSING:
    'Nhóm chưa có phiếu gốc v1.0 — Program Manager hoặc GVHD phải nạp trước.',
  REGISTRATION_INITIAL_VERSION_IMMUTABLE:
    'Phiếu v1.0 là bản đã đăng ký với Nhà trường — không bao giờ sửa được.',
  REGISTRATION_BASELINE_EXISTS:
    'Nhóm đã chốt baseline — phạm vi đã đóng, không tạo phiên bản mới được.',
  REGISTRATION_VERSION_PENDING: 'Đang có một phiên bản chưa chốt — mở bản đó thay vì tạo mới.',
  REGISTRATION_VERSION_NOT_DRAFT: 'Phiên bản không còn ở Nháp. Trang đã tải lại trạng thái mới.',
  REGISTRATION_VERSION_NOT_SUBMITTED: 'Phiên bản không còn ở trạng thái Đã gửi. Trang đã tải lại.',
  REGISTRATION_VERSION_NOT_APPROVED: 'Phải duyệt phiên bản trước khi chốt baseline.',
  REGISTRATION_CHANGE_REASON_REQUIRED:
    'Mỗi dòng Record of Changes phải chọn mục cần xử lý hoặc ghi căn cứ.',
  REGISTRATION_CHANGE_REASON_NOT_FOUND:
    'Mã mục cần xử lý không tồn tại hoặc không thuộc nhóm này — kiểm lại mã ở màn Kết quả.',
  REGISTRATION_RETURN_COMMENT_REQUIRED: 'Trả lại phải kèm nhận xét.',
  BASELINE_DEADLINE_NOT_SET: 'Kỳ chưa đặt hạn chốt baseline — Program Manager đặt ở màn Kỳ học.',
  BASELINE_DEADLINE_PASSED:
    'Đã quá hạn chốt baseline của kỳ — gia hạn là việc của Program Manager.',
  USE_CASE_CODE_TAKEN: 'Mã use case này đã có trong nhóm.',
  USE_CASE_FEATURE_NOT_IN_BASELINE: 'Tính năng không thuộc bản baseline của nhóm.',
  USE_CASE_CHANGE_NOTE_REQUIRED: 'Bỏ một use case phải kèm ghi chú lý do.',
  USE_CASES_LOCKED:
    'Bộ minh chứng của mốc Hội đồng 1.1 đã niêm phong — sổ use case đã bị khoá ở chế độ chỉ đọc.',
  DEMO_WORKFLOW_CODE_TAKEN: 'Mã workflow này đã có trong nhóm.',
  DEMO_WORKFLOW_LIMIT_REACHED:
    'Đã đủ số workflow tối đa. Sửa hoặc xoá một workflow có sẵn thay vì thêm mới.',
  DEMO_WORKFLOW_USE_CASE_NOT_IN_TEAM:
    'Có use case đã chọn không còn thuộc nhóm. Tải lại trang rồi chọn lại.',
  DEMO_WORKFLOW_CHANGE_NOTE_REQUIRED: 'Danh sách đã chốt: sửa phải kèm ghi chú.',
  DEMO_WORKFLOWS_FROZEN: 'Danh sách workflow đã chốt — chỉ đọc với nhóm.',
  DEMO_WORKFLOWS_ALREADY_FROZEN: 'Danh sách đã được chốt từ trước. Tải lại trang để xem bản chốt.',
  DEMO_WORKFLOWS_NOT_READY_TO_FREEZE: 'Chưa chốt được. Các điều kiện còn thiếu nằm ngay bên dưới.',
};

export type TeamScreen =
  'registration' | 'declarations' | 'traceability' | 'evidence' | 'analytics' | 'internal';

export const TEAM_SCREEN_TITLE: Record<TeamScreen, string> = {
  registration: 'Phiếu đăng ký',
  declarations: 'Use case & demo',
  traceability: 'Ma trận truy vết',
  evidence: 'Minh chứng',
  analytics: 'Phân tích',
  internal: 'Đánh giá Internal',
};
