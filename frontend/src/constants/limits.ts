// Giới hạn là HẰNG SỐ của backend, không phải cấu hình (NFR-21 không áp), nên không có API để đọc.
// Gom về một chỗ để khi backend đổi chỉ phải sửa một dòng — và ghi rõ nguồn để biết sửa theo đâu.

/** Trần một file upload (NFR-07): minh chứng, phiếu đăng ký, file import. `ArtifactFileRules.MaxFileBytes`. */
export const MAX_UPLOAD_MB = 50;
export const MAX_UPLOAD_BYTES = MAX_UPLOAD_MB * 1024 * 1024;

/** Số GVHD tối đa của một nhóm. `MilestoneLifecycle.MaxSupervisorsPerTeam` (Domain). */
export const MAX_SUPERVISORS_PER_TEAM = 2;

/** Khoảng tra audit log dài nhất mỗi lần (FR-USR-03, docs/api/usr.md). */
export const AUDIT_MAX_RANGE_DAYS = 31;
