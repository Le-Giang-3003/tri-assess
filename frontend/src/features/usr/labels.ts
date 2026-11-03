import { ROLE_LABEL } from '@/constants/roles';

// docs/api/usr.md — `action` gồm 6 giá trị lọc được và 3 giá trị chỉ xuất hiện trong kết quả.
export const ACTION_LABEL: Record<string, string> = {
  Create: 'Tạo',
  Update: 'Sửa',
  Delete: 'Xoá',
  Login: 'Đăng nhập',
  Logout: 'Đăng xuất',
  Export: 'Xuất file',
  GitHubUsernameReleased: 'Gỡ GitHub username',
  RoundTransitioned: 'Chuyển trạng thái mốc',
  TermRoundsCloned: 'Clone chuỗi mốc',
};

/**
 * Tên đọc được của field trong audit log. Không có trong bảng thì hiện nguyên tên field — audit là
 * bằng chứng, một field lạ phải vẫn thấy được chứ không bị giấu.
 */
export const AUDIT_FIELD_LABEL: Record<string, string> = {
  Email: 'Email',
  FullName: 'Họ tên',
  IsActive: 'Đang hoạt động',
  LastLoginAt: 'Đăng nhập gần nhất',
  UpdatedAt: 'Cập nhật lúc',
  CreatedAt: 'Tạo lúc',
  GoogleSubjectId: 'Liên kết Google',
  PasswordSetAt: 'Đặt mật khẩu lúc',
  FailedLoginCount: 'Số lần đăng nhập sai',
  LockoutEndAt: 'Khoá tới',
  GitHubUsername: 'GitHub username',
  RoleId: 'Role',
  UserId: 'Người dùng',
  NoticeVersion: 'Phiên bản thông báo',
  ResearchConsent: 'Đồng ý nghiên cứu',
  Status: 'Trạng thái',
  Name: 'Tên',
  Code: 'Mã',
  FileName: 'Tên file',
  // Audit ghi tay (tải báo cáo, chuyển mốc, chốt workflow, nhân bản kỳ, gỡ GitHub username)
  // và cột text chứa JSON như `Parameters`.
  ReportType: 'Loại báo cáo',
  Parameters: 'Tham số',
  Format: 'Định dạng',
  Role: 'Role',
  TermId: 'Kỳ',
  RoundId: 'Mốc',
  TeamId: 'Nhóm',
  SourceTermId: 'Kỳ nguồn',
  TargetTermId: 'Kỳ đích',
  FrameworkStrategy: 'Cách lấy khung',
  CreatedRoundCount: 'Số mốc đã tạo',
  Reason: 'Lý do',
  MilestoneType: 'Loại mốc',
  Sequence: 'Thứ tự',
  DeferredChecks: 'Điều kiện chưa kiểm được',
  Key: 'Điều kiện',
  PendingFunction: 'Chờ function',
  FrozenAt: 'Chốt lúc',
  WorkflowCount: 'Số workflow',
  Workflows: 'Workflow',
  HasExceptionBranch: 'Có nhánh ngoại lệ',
  UseCaseCount: 'Số use case',
  ChangeNote: 'Ghi chú thay đổi',
  StorageKey: 'Khoá lưu trữ',
  ErrorMessage: 'Lỗi',
  CompletedAt: 'Xong lúc',
  GeneratedByUserId: 'Người xuất',
};

/** Nhãn của giá trị enum theo field (khoá PascalCase như `AUDIT_FIELD_LABEL`); không có thì hiện nguyên. */
export const AUDIT_VALUE_LABEL: Record<string, Record<string, string>> = {
  ReportType: { PermissionReport: 'Báo cáo phân quyền' },
  Format: { Xlsx: 'Excel', Csv: 'CSV' },
  Role: ROLE_LABEL,
};

/** Tên đọc được của loại đối tượng trong audit log; không có thì hiện nguyên tên. */
export const AUDIT_ENTITY_LABEL: Record<string, string> = {
  User: 'Người dùng',
  UserRole: 'Role',
  ImportBatch: 'Lần import',
  Term: 'Kỳ',
  Team: 'Nhóm',
  AssessmentRound: 'Mốc',
  AssessmentFramework: 'Khung đánh giá',
  ClaimDefinition: 'Nhận định',
  ClaimSource: 'Nguồn nhận định',
  RegistrationVersion: 'Phiếu đăng ký',
  UseCase: 'Use case',
  DemoWorkflow: 'Demo workflow',
  DemoWorkflowUseCase: 'Workflow ↔ use case',
  RegistrationFeature: 'Tính năng của phiếu',
  RegistrationFormChange: 'Dòng Record of Changes',
  PrivacyNoticeAcknowledgement: 'Xác nhận thông báo',
  PrivacyNoticeVersion: 'Phiên bản thông báo',
  GeneratedReport: 'Báo cáo đã xuất',
};

/** FR-USR-06 · Tên ngắn của bốn mục kiểm tra xung đột. */
export const CONFLICT_TYPE_LABEL: Record<string, string> = {
  SupervisorOnOwnCouncil: 'GVHD ngồi hội đồng nhóm mình',
  CouncilRoleCountMismatch: 'Hội đồng lệch số vai',
  TeamLeaderCountInvalid: 'Nhóm không đúng một leader',
  InactiveUserWithAssignment: 'Tài khoản khoá còn phân công',
};

export const REPORT_STATUS_LABEL: Record<string, string> = {
  Queued: 'Đang chờ',
  Running: 'Đang dựng',
  Succeeded: 'Sẵn sàng',
  Failed: 'Lỗi',
};
