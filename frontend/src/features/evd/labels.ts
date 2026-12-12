// Nhãn hiển thị của enum và mã lỗi EVD — docs/api/evd.md.

import { MAX_UPLOAD_MB } from '@/constants/limits';

import type { RepositoryProvider, SubmissionStatus } from './types';

export const SUBMISSION_STATUS_LABEL: Record<SubmissionStatus, string> = {
  Draft: 'Nháp',
  Finalized: 'Đã chốt',
  Sealed: 'Đã niêm phong',
};

export const REPOSITORY_PROVIDER_LABEL: Record<RepositoryProvider, string> = {
  GitHub: 'GitHub',
};

export const EVD_MESSAGES: Record<string, string> = {
  NOT_FOUND: 'Nhóm chưa có bộ minh chứng cho mốc này — chờ Program Manager công bố lịch review.',
  ARTIFACT_TYPE_CODE_TAKEN: 'Mã tag tài liệu này đã tồn tại trong hệ thống.',
  ARTIFACT_CONTENT_REQUIRED: 'Vui lòng chọn file tải lên hoặc dán liên kết tài liệu.',
  ARTIFACT_TYPE_INACTIVE_FOR_UPLOAD: 'Tag tài liệu này đang bị vô hiệu hoá, không thể tải lên.',
  SUBMISSION_NOT_DRAFT: 'Bộ minh chứng đã được chốt (Finalized). Cần huỷ chốt nếu muốn tải thêm.',
  SUBMISSION_WINDOW_NOT_OPEN:
    'Cửa sổ nộp minh chứng chưa mở — chờ Program Manager công bố lịch review.',
  PAYLOAD_TOO_LARGE: `Dung lượng file vượt quá giới hạn cho phép (tối đa ${MAX_UPLOAD_MB} MB).`,
  UNSUPPORTED_MEDIA_TYPE:
    'Định dạng file không được hỗ trợ. Chỉ chấp nhận .pdf, .docx, .pptx, .xlsx, .md, .zip.',
  ARTIFACT_SIGNATURE_MISMATCH:
    'Nội dung file không khớp với phần mở rộng — vui lòng kiểm tra lại file.',
  SUBMISSION_LOCK_PASSED: 'Đã quá hạn nộp tài liệu.',
  SUBMISSION_SEALED: 'Bộ minh chứng đã được niêm phong — không thể thay đổi tài liệu.',
  ARTIFACT_HAS_NO_FILE: 'Tài liệu này là liên kết ngoài, không có file để tải xuống.',
  ARTIFACT_CHECKSUM_MISMATCH:
    'File không khớp mã băm toàn vẹn (SHA-256). Vui lòng báo quản trị viên.',
  SUBMISSION_EMPTY: 'Chưa có tài liệu nào được tải lên. Cần ít nhất một tài liệu trước khi chốt.',
  SUBMISSION_STATE_CONFLICT: 'Trạng thái bộ minh chứng đã thay đổi. Vui lòng tải lại trang.',
  REPOSITORY_URL_INVALID:
    'Đường dẫn repository GitHub không hợp lệ (cần định dạng owner/repo hoặc URL GitHub).',
  REPOSITORY_NOT_ACCESSIBLE:
    'Hệ thống không thể truy cập repository này. Vui lòng kiểm tra quyền hoặc cấp quyền cho ứng dụng.',
  REPOSITORY_TAKEN_BY_ANOTHER_TEAM:
    'Repository này đã được đăng ký bởi một nhóm khác — liên hệ Program Manager.',
  DEPENDENCY_UNAVAILABLE: 'Dịch vụ GitHub đang bận hoặc gặp lỗi tạm thời. Vui lòng thử lại sau.',
};
