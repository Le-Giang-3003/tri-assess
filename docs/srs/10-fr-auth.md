# SRS §3.2 — AUTH · Authentication (6 FR)

*Nguồn: trích nguyên văn từ `Report3_Software_Requirement_Specification.docx`, Record of Changes 29/10/2026 (tài liệu không ghi số phiên bản bên trong). Không dịch, không diễn giải. Nếu lệch so với SRS thì SRS đúng.*

#### 3.2 Authentication Feature (AUTH)

The university uses Google accounts, so Google sign-in is the primary way to sign in (BR-15); the password is only a fallback and belongs to the extensions.

| ID | Function | Actor | Priority | Requirement and Acceptance Criteria |
|---|---|---|---|---|
| FR-AUTH-01 | Sign in with Google | All | Must | Sign in with Google OAuth (OIDC) for an account that has been provisioned.<br>• An unknown email is refused with "Account has not been granted access" (BR-20).<br>• The Google subject identifier is stored at the first sign-in; later sign-ins match on it, not on the email.<br>• An inactive account is refused. |
| FR-AUTH-02 | Issue and rotate tokens | SYS | Must | Short-lived access token and rotating refresh token.<br>• Access token 15 minutes; refresh token 7 days.<br>• Reuse of a revoked refresh token revokes the whole token chain. |
| FR-AUTH-03 | Set and change fallback password | All | Should | Set or change a fallback password after signing in.<br>• Password policy of NFR-06; changing the password revokes the other sessions. |
| FR-AUTH-04 | Sign in with password | All | Should | Sign in with email and password.<br>• Five failed attempts lock the account for 15 minutes.<br>• The error message never reveals whether the email exists. |
| FR-AUTH-05 | Reset password by email | All | Should | Reset the password through a link sent by email.<br>• The link is valid for 30 minutes, single use, and only for an account that already has a password.<br>• A user who cannot receive the email asks the Administrator, who creates a random password. It is shown once, unlocks the account and revokes its sessions; the Administrator cannot do this for the own account (pending supervisor confirmation). |
| FR-AUTH-06 | Sign out | All | Must | Sign out.<br>• The current refresh token is revoked. |

