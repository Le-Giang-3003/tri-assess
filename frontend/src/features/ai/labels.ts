// Nhãn và mã lỗi AI — docs/api/ai.md.
import type {
  AiCodeEvidence,
  AiDroppedReason,
  AiFindingSeverity,
  AiFindingStatus,
  AiFindingType,
  AiRunStatus,
  ClaimLevel,
} from './types';

export const RUN_STATUS_LABEL: Record<AiRunStatus, string> = {
  Queued: 'Đang chờ',
  Running: 'Đang chạy',
  Succeeded: 'Xong',
  Failed: 'Thiếu bằng chứng',
};

export const FINDING_TYPE_LABEL: Record<AiFindingType, string> = {
  DocCodeInconsistency: 'Lệch tài liệu – code',
  Risk: 'Rủi ro',
  Recommendation: 'Gợi ý',
};

export const SEVERITY_LABEL: Record<AiFindingSeverity, string> = {
  Low: 'Thấp',
  Medium: 'Vừa',
  High: 'Cao',
};

export const FINDING_STATUS_LABEL: Record<AiFindingStatus, string> = {
  Open: 'Chưa xét',
  Confirmed: 'Đã xác nhận',
  Dismissed: 'Đã bỏ qua',
};

export const LEVEL_LABEL: Record<ClaimLevel, string> = {
  Pass: 'Đạt',
  NeedsRevision: 'Cần chỉnh sửa',
  Fail: 'Không đạt',
};

/** Vì sao một kiểm KHÔNG được hỏi AI — đều là thiếu dữ liệu đầu vào, không phải lỗi của nhóm (BR-34). */
export const DROPPED_REASON_LABEL: Record<AiDroppedReason, string> = {
  NO_CODE_INVENTORY: 'chưa khai hoặc chưa đồng bộ repository',
  NO_USE_CASES: 'chưa đăng ký use case',
  NO_DOCUMENT_TEXT: 'chưa có tài liệu nào đọc được nội dung',
};

export const CODE_EVIDENCE_LABEL: Record<AiCodeEvidence, string> = {
  Found: 'Có code',
  NotFound: 'Không thấy code',
  Unknown: 'Chưa đủ căn cứ',
};

/** Mã khoá nút chạy: các mã này không phải lỗi của nhóm (docs/api/ai.md). */
export const AI_MESSAGES: Record<string, string> = {
  AI_DISABLED_FOR_TERM:
    'Admin đã tắt AI cho kỳ này. Quan sát Industry sẽ là "thiếu bằng chứng" — đây không phải lỗi của nhóm.',
  AI_PROVIDER_NOT_CONFIGURED: 'Hệ thống chưa khai khoá nhà cung cấp AI — việc của người vận hành.',
  AI_SUBMISSION_NOT_SEALED: 'Bộ minh chứng chưa niêm phong nên chưa chạy AI được.',
  AI_RUN_IN_PROGRESS: 'Đã có một lần chạy đang dở — theo dõi lần đó.',
  AI_BUDGET_EXCEEDED: 'Mốc này đã hết hạn mức token AI.',
  AI_NO_CHECKS_IN_FRAMEWORK: 'Khung của mốc này không có nhận định nào do AI kiểm.',
  AI_FINDING_ALREADY_REVIEWED: 'Nhận xét này đã được xét — tải lại danh sách.',
  FORBIDDEN_BEFORE_JUDGMENT_LOCK: 'Kết quả AI mở sau khi khoá đánh giá.',
};
