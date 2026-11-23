// Nhãn hiển thị và mã lỗi RPT — docs/api/rpt.md.

import type { NotificationType, ReportStatus } from './types';

export const REPORT_STATUS_LABEL: Record<ReportStatus, string> = {
  Queued: 'Đang chờ',
  Running: 'Đang xuất',
  Succeeded: 'Sẵn sàng',
  Failed: 'Thất bại',
};

export const NOTIFICATION_TYPE_LABEL: Record<NotificationType, string> = {
  RegistrationOpened: 'Mở đăng ký',
  SchedulePublished: 'Công bố lịch',
  LockAtApproaching: 'Sắp tới hạn nộp',
  SubmissionSealed: 'Đã niêm phong',
  DecisionPublished: 'Công bố quyết định',
  ActionItemDue: 'Mục cần xử lý sắp hạn',
  RevisionFollowUp: 'Theo dõi chỉnh sửa',
  SessionCancelled: 'Huỷ buổi',
  SessionRescheduled: 'Đổi lịch buổi',
  CouncilMemberReplaced: 'Đổi thành viên hội đồng',
  CarriedOverToCouncil2: 'Chuyển sang Council 2',
  EarlyWarning: 'Cảnh báo sớm',
};

export const CLAIM_VERDICT_LABEL = {
  Met: 'Đạt',
  NeedsRevision: 'Cần chỉnh sửa',
  NotMet: 'Chưa đạt',
} as const;

export const RPT_MESSAGES: Record<string, string> = {
  REPORT_NOT_READY: 'File chưa xuất xong — đang chờ.',
  REPORT_FAILED: 'Lần xuất này thất bại. Xuất lại để thử lần nữa.',
};
