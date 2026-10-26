// Đường dẫn route — SRS §3.1.1 (screen flow). `/auth/*` phải khớp cấu hình backend
// (`Google:AllowedRedirectUris`, `PasswordResetLinkTemplate`).
export const ROUTES = {
  login: '/login',
  googleCallback: '/auth/callback',
  resetPassword: '/auth/reset-password',
  privacyNotice: '/privacy-notice',
  account: '/account',
  home: '/',
} as const;
