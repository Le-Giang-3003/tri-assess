// Nhãn hiển thị và mã lỗi TRI — docs/api/tri.md.

import type { ClaimResultStatus, DecisionStatus, MilestoneOutcome } from './types';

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

export const DECISION_STATUS_LABEL: Record<DecisionStatus, string> = {
  Draft: 'Bản nháp',
  PendingApproval: 'Chờ ký duyệt',
  Approved: 'Đã duyệt',
  Published: 'Đã công bố',
};

export const TRI_MESSAGES: Record<string, string> = {
  CLAIM_RESULT_NOT_IN_CONFLICT: 'Nhận định này không còn xung đột — tải lại ma trận.',
  RESOLUTION_VALUE_OUT_OF_RANGE:
    'Giá trị chốt phải nằm giữa các giá trị mà các trụ đã ghi: hội đồng chọn giữa các bằng chứng, không thêm giá trị mới (BR-41).',
  OUTCOME_BETTER_THAN_SUGGESTED:
    'Kết luận không được tốt hơn gợi ý của hệ thống (BR-28). Chọn bằng hoặc xấu hơn.',
  OUTCOME_NOTE_REQUIRED: 'Chọn kết luận xấu hơn gợi ý phải ghi lý do.',
  STUDENT_OUTCOME_BETTER_THAN_TEAM:
    'Kết luận của sinh viên không được tốt hơn kết luận của nhóm (BR-35).',
  REVISION_PLAN_REQUIRED: 'Đạt-cần-chỉnh-sửa cần hạn sửa và ít nhất một mục bắt buộc.',
  MANDATORY_CLAIMS_UNSETTLED: 'Còn nhận định điều kiện chưa chốt (BR-32) — xử lý ở tab Ma trận.',
  DEFENSE_SCORES_INCOMPLETE: 'Bảng điểm còn ô thiếu — hoàn tất ở tab Điểm.',
  PASS_THRESHOLD_NOT_CONFIGURED:
    'Khung chưa khai ngưỡng đạt — việc của Program Manager, chưa phải của hội đồng.',
  DEFENSE_SCORE_OUT_OF_RANGE: 'Điểm vượt mức tối đa của thành phần.',
  ACTION_ITEM_NOT_OPEN_FOR_RESPONSE: 'Mục này đang chờ xác minh hoặc đã xác minh nên không trả lời được.',
  ACTION_ITEM_PAST_DUE: 'Đã quá hạn trả lời mục này.',
  ACTION_ITEM_NOT_SUBMITTED: 'Mục này chưa có phản hồi để xác minh.',
  VERIFICATION_NOTE_REQUIRED: 'Từ chối phải kèm nhận xét.',
  DECISION_NOT_EDITABLE: 'Quyết định không còn là bản nháp, không sửa được.',
  ROUND_NOT_SECOND_DEFENSE: 'Chỉ mốc Council 2 mới nhận hạng mục chuyển tiếp.',
  SOURCE_DECISION_NOT_PUBLISHED: 'Quyết định nguồn chưa công bố nên chưa chuyển được.',
  CARRY_OVER_ALREADY_EXISTS: 'Có hạng mục đã được chuyển trước đó — tải lại danh sách.',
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

