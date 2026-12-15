// Type riêng của module AUTH — docs/api/auth.md. Object dùng chung ở `@/types/auth`.

export interface GoogleStart {
  authorizationUrl: string;
  state: string;
  expiresAt: string;
}

/** `GET /auth/password-policy` (NFR-06). */
export interface PasswordPolicy {
  minLength: number;
}

export type AuthErrorCode =
  | 'REDIRECT_URI_NOT_ALLOWED'
  | 'INVALID_STATE'
  | 'GOOGLE_EXCHANGE_FAILED'
  | 'ACCOUNT_NOT_PROVISIONED'
  | 'REFRESH_TOKEN_INVALID'
  | 'REFRESH_TOKEN_REUSED'
  | 'INVALID_CREDENTIALS'
  | 'ACCOUNT_LOCKED'
  | 'CURRENT_PASSWORD_REQUIRED'
  | 'RESET_TOKEN_INVALID';
