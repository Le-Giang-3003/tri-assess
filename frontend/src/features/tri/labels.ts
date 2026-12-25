// Nhãn hiển thị và mã lỗi TRI — docs/api/tri.md.

import type { ClaimResultStatus, ClaimVerdict, DecisionStatus, MilestoneOutcome } from './types';

/** Thứ tự TỐT → XẤU: phép so sánh của BR-28 và BR-35 dựa vào chỉ số trong mảng này. */
export const OUTCOME_ORDER: MilestoneOutcome[] = [
  'Pass',
  'PassWithRevisions',
  'RetakeDefense2',
  'Redo',
];

export const OUTCOME_LABEL: Record<MilestoneOutcome, string> = {
  Pass: 'Đạt',
  PassWithRevisions: 'Đạt, cần chỉnh sửa',
  RetakeDefense2: 'Bảo vệ lại (Council 2)',
  Redo: 'Làm lại',
};

export const CLAIM_STATUS_LABEL: Record<ClaimResultStatus, string> = {
  Pending: 'Chờ nguồn',
  SingleSource: 'Một nguồn',
  Consistent: 'Đồng thuận',
  Conflict: 'Xung đột',
  Resolved: 'Đã chốt',
};

/** Phán định của MỘT nhận định sau tam giác hoá — khác với kết luận của cả mốc (`OUTCOME_LABEL`). */
export const CLAIM_VERDICT_LABEL: Record<ClaimVerdict, string> = {
  Met: 'Đạt',
  NeedsRevision: 'Cần sửa',
  NotMet: 'Không đạt',
};

export const DECISION_STATUS_LABEL: Record<DecisionStatus, string> = {
  Draft: 'Bản nháp',
  PendingApproval: 'Chờ ký duyệt',
  Approved: 'Đã duyệt',
  Published: 'Đã công bố',
};

export const TRI_MESSAGES: Record<string, string> = {
  CLAIM_RESULT_NOT_IN_CONFLICT: 'Nhận định này không còn xung đột — tải lại ma trận.',
  RESOLUTION_VALUE_OUT_OF_RANGE:
    'Giá trị chốt phải nằm giữa các giá trị mà các trụ đã ghi: hội đồng chọn giữa các bằng chứng, không thêm giá trị mới.',
  OUTCOME_BETTER_THAN_SUGGESTED:
    'Kết luận không được tốt hơn gợi ý của hệ thống — chọn bằng hoặc xấu hơn.',
  OUTCOME_NOTE_REQUIRED: 'Chọn kết luận xấu hơn gợi ý phải ghi lý do.',
  STUDENT_OUTCOME_BETTER_THAN_TEAM: 'Kết luận của sinh viên không được tốt hơn kết luận của nhóm.',
  REVISION_PLAN_REQUIRED: 'Đạt-cần-chỉnh-sửa cần hạn sửa và ít nhất một mục bắt buộc.',
  MANDATORY_CLAIMS_UNSETTLED: 'Còn nhận định điều kiện chưa chốt — xử lý ở tab Ma trận.',
  DEFENSE_SCORES_INCOMPLETE: 'Bảng điểm còn ô thiếu — hoàn tất ở tab Điểm.',
  PASS_THRESHOLD_NOT_CONFIGURED:
    'Khung chưa khai ngưỡng đạt — việc của Program Manager, chưa phải của hội đồng.',
  ROUND_CRITERIA_NOT_CONFIGURED:
    'Mốc này chưa có tiêu chí để chấm nên chưa gửi duyệt hay công bố kết luận được.',
  DEFENSE_SCORE_OUT_OF_RANGE: 'Điểm vượt mức tối đa của thành phần.',
  ACTION_ITEM_NOT_OPEN_FOR_RESPONSE:
    'Mục này đang chờ xác minh hoặc đã xác minh nên không trả lời được.',
  ACTION_ITEM_PAST_DUE: 'Đã quá hạn trả lời mục này.',
  ACTION_ITEM_NOT_SUBMITTED: 'Mục này chưa có phản hồi để xác minh.',
  VERIFICATION_NOTE_REQUIRED: 'Từ chối phải kèm nhận xét.',
  DECISION_NOT_EDITABLE: 'Quyết định không còn là bản nháp, không sửa được.',
  ROUND_NOT_SECOND_DEFENSE: 'Chỉ mốc Council 2 mới nhận hạng mục chuyển tiếp.',
  SOURCE_DECISION_NOT_PUBLISHED: 'Quyết định nguồn chưa công bố nên chưa chuyển được.',
  CARRY_OVER_ALREADY_EXISTS: 'Có hạng mục đã được chuyển trước đó — tải lại danh sách.',
  // Mười mã dưới đây BẮT BUỘC có bản dịch, không phải để câu chữ đẹp hơn: câu mặc định của
  // backend nêu mã FR và tên trạng thái trong enum — thứ chỉ có nghĩa với người đọc tài liệu API.
  // `ProblemNotice` lấy map này TRƯỚC `detail`, nên thiếu một dòng ở đây là một lần hội đồng
  // đọc được "(FR-TRI-08)" hay "RetakeDefense2" ngay trên màn hình.
  DECISION_ALREADY_EXISTS:
    'Nhóm đã có quyết định ở mốc này — mở bản nháp đang có để sửa, đừng tạo mới.',
  DECISION_ALREADY_SIGNED:
    'Bạn đã ký quyết định này. Muốn đổi ý thì bấm Từ chối — việc đó xoá mọi chữ ký và trả quyết định về bản nháp.',
  DECISION_STATUS_INVALID:
    'Quyết định đang ở trạng thái khác nên thao tác này chưa làm được — tải lại để xem trạng thái hiện tại.',
  REJECTION_COMMENT_REQUIRED:
    'Từ chối phải kèm nhận xét: nó xoá chữ ký của mọi thành viên, nên nhận xét là thứ duy nhất nói cho hội đồng biết phải sửa gì.',
  STUDENT_OUTCOMES_INCOMPLETE:
    'Còn thành viên chưa có kết luận. Mốc ra kết luận phải có kết luận cho mọi thành viên trước khi gửi duyệt.',
  OUTCOME_MODE_NOT_CLAIM_CEILING:
    'Mốc này không ra kết luận bằng mức trần nhận định: Review 1 và Review 2 chỉ có biên bản và mục cần xử lý, còn mốc bảo vệ đọc kết quả ở tab Điểm.',
  OUTCOME_MODE_NOT_SCORE_MATRIX:
    'Mốc này không dùng ma trận điểm nên không nhập điểm bảo vệ được — kết quả của mốc đọc ở tab Quyết định.',
  SCORE_COMPONENT_NOT_IN_FRAMEWORK:
    'Bảng điểm có thành phần không thuộc khung của mốc này — tải lại tab Điểm rồi nhập lại.',
  SCORE_COMPONENT_SCOPE_MISMATCH:
    'Có thành phần chấm cho từng sinh viên bị nhập như chấm cả nhóm, hoặc ngược lại — tải lại tab Điểm rồi nhập lại.',
  NO_CARRY_OVER_CANDIDATES:
    'Quyết định nguồn không có hạng mục nào cần làm lại ở Council 2 — chỉ quyết định phải bảo vệ lại mới chuyển được.',
};

export const PRIORITY_LABEL = { Mandatory: 'Bắt buộc', Recommended: 'Khuyến nghị' } as const;

export const ACTION_STATUS_LABEL = {
  Open: 'Chưa trả lời',
  Submitted: 'Đã gửi, chờ xác minh',
  Verified: 'Đã xác minh',
  Rejected: 'Bị từ chối — cần trả lời lại',
} as const;

export const CARRY_REASON_LABEL = {
  EligibilityRetake: 'Làm lại sau Council 1.1',
  DefenseRetake: 'Bảo vệ lại sau Council 1.2',
  FailedRevisionFollowUp: 'Không hoàn tất chỉnh sửa đúng hạn',
} as const;

export const CARRY_STATUS_LABEL = {
  Pending: 'Chờ xếp lượt',
  Scheduled: 'Đã có lượt',
  Resolved: 'Đã giải quyết',
  Failed: 'Không đạt',
} as const;
