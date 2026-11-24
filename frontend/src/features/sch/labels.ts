// Nhãn hiển thị của enum và ràng buộc cứng SCH — docs/api/sch.md.

import type {
  CouncilRole,
  HardConstraint,
  ReviewSessionStatus,
  ScheduleAlgorithm,
  ScheduleRole,
  ScheduleRunStatus,
  ScheduleRunType,
} from './types';

export const SCHEDULE_RUN_TYPE_LABEL: Record<ScheduleRunType, string> = {
  TeamScheduling: 'Xếp nhóm (Pha 1)',
  RoomAssignment: 'Gán phòng (Pha 2)',
};

export const SCHEDULE_ALGORITHM_LABEL: Record<ScheduleAlgorithm, string> = {
  Greedy: 'Tham lam (Greedy)',
  ILP: 'Quy hoạch tuyến tính số nguyên (ILP)',
  GA: 'Thuật toán di truyền (GA)',
  Hybrid: 'Thuật toán lai (Hybrid)',
};

export const SCHEDULE_RUN_STATUS_LABEL: Record<ScheduleRunStatus, string> = {
  Running: 'Đang chạy',
  Succeeded: 'Thành công',
  Infeasible: 'Vô nghiệm',
  Failed: 'Thất bại',
};

export const COUNCIL_ROLE_LABEL: Record<CouncilRole, string> = {
  Chair: 'Chủ tịch',
  Reviewer: 'Phản biện',
  Secretary: 'Thư ký',
};

export const REVIEW_SESSION_STATUS_LABEL: Record<ReviewSessionStatus, string> = {
  Scheduled: 'Đã xếp',
  InProgress: 'Đang diễn ra',
  Completed: 'Đã hoàn thành',
  Cancelled: 'Đã huỷ',
};

export const SCHEDULE_ROLE_LABEL: Record<ScheduleRole, string> = {
  Chair: 'Chủ tịch',
  Reviewer: 'Phản biện',
  Secretary: 'Thư ký',
  TeamLeader: 'Trưởng nhóm',
  TeamMember: 'Thành viên',
};

export const HARD_CONSTRAINT_LABEL: Record<HardConstraint, string> = {
  H1: 'Một nhóm chỉ một lượt review trong một mốc',
  H2: 'Nhóm phải đăng ký rảnh ở slot được xếp',
  H3: 'Mọi thành viên hội đồng phải rảnh ở slot đó',
  H4: 'Một giảng viên không ngồi hai hội đồng cùng một slot',
  H5: 'Một hội đồng chấm tối đa số nhóm mà mốc cho phép trong một slot',
  H6: 'Giảng viên hướng dẫn không ngồi hội đồng của nhóm mình',
  H7: 'Thành phần phản biện phải thoả chính sách liên tục của mốc',
  H8: 'Vượt trần số lượt review của một giảng viên',
  H9: 'Số thành viên mỗi vai phải khớp thành phần hội đồng của mốc',
};

export const SCH_MESSAGES: Record<string, string> = {
  SLOT_TEMPLATE_OVERLAP: 'Hai khuôn giờ đang hoạt động chồng giờ nhau.',
  NO_ACTIVE_SLOT_TEMPLATE: 'Không có khuôn slot nào đang hoạt động. Cần bật ít nhất một khuôn giờ.',
  TIME_SLOTS_LOCKED: 'Mốc đã qua bước đăng ký slot, không thể sinh lại slot.',
  SLOT_REGISTRATION_DEADLINE_PASSED:
    'Đã quá hạn đăng ký lịch rảnh chung của mốc — liên hệ Program Manager.',
  TIME_SLOT_NOT_IN_ROUND: 'Có slot không thuộc mốc này. Vui lòng tải lại trang.',
  SLOT_REGISTRATION_CLOSED: 'Cửa sổ đăng ký lịch rảnh chưa mở hoặc đã đóng.',
  TEAM_SLOT_COUNT_INVALID: 'Số slot đăng ký chưa đúng với yêu cầu của mốc.',
  ROUND_NOT_SCHEDULING: 'Mốc không ở trạng thái Xếp lịch (Scheduling).',
  SCHEDULE_PHASE1_NOT_APPLIED: 'Mốc chưa áp dụng kết quả xếp lịch pha 1.',
  ROUND_CLOSED: 'Mốc đánh giá đã đóng — không thể thao tác.',
  SCHEDULE_CONSTRAINT_VIOLATED: 'Phương án vi phạm ràng buộc xếp lịch cứng.',
  SCHEDULE_RUN_NOT_SUCCEEDED: 'Lần chạy chưa thành công nên không thể áp dụng.',
  SCHEDULE_RUN_ALREADY_APPLIED: 'Lần chạy này đã được áp dụng trước đó.',
  SCHEDULE_PHASE_ALREADY_APPLIED: 'Pha này đã có một lần chạy khác được áp dụng.',
  COUNCIL_CODE_TAKEN: 'Mã hội đồng này đã tồn tại trong mốc.',
  COUNCIL_HAS_SESSIONS:
    'Hội đồng đã có lượt review — không thể thay đổi toàn bộ thành viên hoặc xoá.',
  COUNCIL_NOT_REPLACEABLE: 'Hội đồng có lượt review không còn ở trạng thái Đã xếp (Scheduled).',
  ROOM_INACTIVE: 'Phòng đang bị vô hiệu hoá.',
  ROOM_OCCUPIED: 'Phòng đã có hội đồng khác sử dụng ở slot này.',
  SESSION_ALREADY_COMPLETED: 'Lượt review đã hoàn thành.',
  SESSION_ALREADY_CANCELLED: 'Lượt review đã bị huỷ trước đó.',
  SESSION_DECISION_ALREADY_APPROVED:
    'Nhóm đã có quyết định được duyệt hoặc công bố ở mốc này — mở lại quyết định trước rồi mới huỷ lượt.',
  COUNCIL_SLOT_CAPACITY_REACHED: 'Slot của hội đồng đã đủ số lượng nhóm tối đa.',
  SCHEDULE_NOT_READY_TO_PUBLISH: 'Lịch chưa đủ điều kiện công bố.',
  ROOM_CODE_TAKEN: 'Mã phòng đã tồn tại trong hệ thống.',
};
