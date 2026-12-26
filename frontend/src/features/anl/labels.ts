// Nhãn hiển thị và mã lỗi ANL — docs/api/anl.md.

import type { EarlyWarningKey, MetricKey } from './types';

export const METRIC_LABEL: Record<MetricKey, string> = {
  commit_share: 'Tỉ lệ commit',
  owned_path_commit_share: 'Commit trong đường dẫn phụ trách',
  commit_week_concentration: 'Commit dồn vào các tuần cuối',
  active_weeks: 'Số tuần có commit',
  pr_review_ratio: 'PR có review',
  line_coverage: 'Độ phủ dòng lệnh',
};

export const WARNING_LABEL: Record<EarlyWarningKey, string> = {
  commits_concentrated_on_one_person: 'Commit dồn vào một người',
  commits_concentrated_in_last_weeks: 'Commit dồn vào các tuần cuối',
  not_enough_medium_use_cases: 'Chưa đủ use case mức Medium',
  declared_share_gap: 'Tỉ lệ đóng góp khai báo lệch với commit',
};

/** Đơn vị của `value` và `threshold`: ba cảnh báo tính theo phần trăm, một cảnh báo đếm use case. */
export const WARNING_UNIT: Record<EarlyWarningKey, string> = {
  commits_concentrated_on_one_person: '%',
  commits_concentrated_in_last_weeks: '%',
  not_enough_medium_use_cases: ' use case',
  declared_share_gap: ' điểm %',
};

export const ANL_MESSAGES: Record<string, string> = {
  REPOSITORY_NOT_REGISTERED:
    'Nhóm chưa khai repository đang hoạt động — nhóm trưởng khai ở màn Repository GitHub.',
  REPOSITORY_SYNC_TOO_SOON: 'Vừa đồng bộ cách đây ít phút — số liệu hiện tại vẫn còn mới.',
  ANALYTICS_SNAPSHOT_NOT_AVAILABLE:
    'Snapshot chỉ có sau khi bộ minh chứng được niêm phong và hệ thống chụp xong (vài phút).',
  FORBIDDEN_BEFORE_JUDGMENT_LOCK:
    'Số liệu mở cho hội đồng sau khi khoá đánh giá — để đánh giá của hội đồng độc lập với dữ liệu Industry.',
  // Phải dịch: câu mặc định của backend kết thúc bằng "(NFR-10)".
  ANALYTICS_PROVIDER_UNAVAILABLE:
    'GitHub hiện không phản hồi nên lần đồng bộ này không chạy. Số liệu đã đồng bộ trước đó vẫn dùng được, và hệ thống sẽ tự thử lại.',
};
