// Đường dẫn route — SRS §3.1.1 (screen flow). `/auth/*` phải khớp cấu hình backend
// (`Google:AllowedRedirectUris`, `PasswordResetLinkTemplate`).
export const ROUTES = {
  login: '/login',
  googleCallback: '/auth/callback',
  resetPassword: '/auth/reset-password',
  privacyNotice: '/privacy-notice',
  account: '/account',
  home: '/',
  adminUsers: '/admin/users',
  adminUser: (id: number) => `/admin/users/${id}`,
  adminAudit: '/admin/audit',
  adminSettings: '/admin/settings',
  pmTerms: '/pm/terms',
  pmTerm: (id: number) => `/pm/terms/${id}`,
  pmImports: '/pm/imports',
  pmTeams: '/pm/teams',
  pmTeam: (id: number) => `/pm/teams/${id}`,
  pmMilestones: '/pm/milestones',
  pmMilestone: (id: number) => `/pm/milestones/${id}`,
  pmFrameworks: '/pm/frameworks',
  pmFramework: (id: number) => `/pm/frameworks/${id}`,
  // SCR-19 dùng chung PM, GVHD, hội đồng (chỉ đọc) nên không nằm dưới /pm.
  frameworkHistory: (id: number) => `/frameworks/${id}/history`,
  supTeams: '/sup/teams',
  supRegistration: (teamId: number) => `/sup/teams/${teamId}/registration`,
  supDeclarations: (teamId: number) => `/sup/teams/${teamId}/declarations`,
  // Không có trong sitemap SRS: GVHD xem SCR-55 (👁) của nhóm mình theo id nhóm.
  supTraceability: (teamId: number) => `/sup/teams/${teamId}/traceability`,
  teamRegistration: '/team/registration',
  teamDeclarations: '/team/declarations',
  teamTraceability: '/team/traceability',
} as const;
