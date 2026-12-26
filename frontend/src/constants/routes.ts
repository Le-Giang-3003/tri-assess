// Đường dẫn route — SRS §3.1.1 (screen flow). `/auth/*` phải khớp cấu hình backend
// (`Google:AllowedRedirectUris`, `PasswordResetLinkTemplate`).
export const ROUTES = {
  login: '/login',
  googleCallback: '/auth/callback',
  resetPassword: '/auth/reset-password',
  privacyNotice: '/privacy-notice',
  account: '/account',
  notifications: '/notifications',
  home: '/',
  adminUsers: '/admin/users',
  adminUser: (id: number) => `/admin/users/${id}`,
  adminAudit: '/admin/audit',
  adminPermissionReport: '/admin/permission-report',
  adminSettings: '/admin/settings',
  adminCatalogs: '/admin/catalogs',
  pmTerms: '/pm/terms',
  pmTerm: (id: number) => `/pm/terms/${id}`,
  pmImports: '/pm/imports',
  pmTeams: '/pm/teams',
  pmTeam: (id: number) => `/pm/teams/${id}`,
  pmMilestones: '/pm/milestones',
  pmMilestone: (id: number) => `/pm/milestones/${id}`,
  pmFrameworks: '/pm/frameworks',
  pmFramework: (id: number) => `/pm/frameworks/${id}`,
  pmRooms: '/pm/rooms',
  pmProgress: '/pm/progress',
  pmResearchExport: '/pm/research-export',
  pmCarryOver: '/pm/carry-over',
  pmSchedule: (roundId: number) => `/pm/schedule/${roundId}`,
  pmScheduleBoard: (roundId: number) => `/pm/schedule/${roundId}/board`,
  // SCR-42 của PM: chỉ đọc ma trận.
  pmSessionMatrix: (sessionId: number) => `/pm/sessions/${sessionId}/matrix`,
  // SCR-19 dùng chung PM, GVHD, hội đồng (chỉ đọc) nên không nằm dưới /pm.
  frameworkHistory: (id: number) => `/frameworks/${id}/history`,
  supTeams: '/sup/teams',
  supRegistration: (teamId: number) => `/sup/teams/${teamId}/registration`,
  supDeclarations: (teamId: number) => `/sup/teams/${teamId}/declarations`,
  // Không có trong sitemap SRS: GVHD xem SCR-55 (👁) của nhóm mình theo id nhóm.
  supTraceability: (teamId: number) => `/sup/teams/${teamId}/traceability`,
  // SCR-53 (👁) của GVHD: route `/team/evidence` là của sinh viên, nhóm lấy từ phiên đăng nhập.
  supEvidence: (teamId: number) => `/sup/teams/${teamId}/evidence`,
  // SCR-35: trụ Internal; mốc chọn bằng `?round=`.
  supInternal: (teamId: number) => `/sup/teams/${teamId}/internal`,
  // SCR-36: phân tích đóng góp của nhóm, cùng màn với SCR-56 của sinh viên.
  supAnalytics: (teamId: number) => `/sup/teams/${teamId}/analytics`,
  meAvailability: (roundId: number) => `/me/availability/${roundId}`,
  meSchedule: '/me/schedule',
  cncSessions: '/cnc/sessions',
  // SCR-42: phiên hội đồng; tab chọn bằng `?tab=`.
  cncSession: (sessionId: number) => `/cnc/sessions/${sessionId}`,
  // SCR-41: hồ sơ minh chứng của buổi.
  cncDossier: (sessionId: number) => `/cnc/sessions/${sessionId}/dossier`,
  teamRegistration: '/team/registration',
  teamDeclarations: '/team/declarations',
  teamTraceability: '/team/traceability',
  teamAvailability: (roundId: number) => `/team/availability/${roundId}`,
  teamEvidence: (roundId: number) => `/team/evidence/${roundId}`,
  teamRepository: '/team/repository',
  teamAnalytics: '/team/analytics',
  teamResults: '/team/results',
} as const;
