import type { AuthSession, IdentityActionResponse } from "@/shared/api/types";
import {
  apiBase,
  authTokenKey,
  clearAuthSession,
  refreshTokenKey,
  request,
} from "@/shared/api/client";

export const authApi = {
  login: (email: string, password: string, mfaCode?: string) =>
    request<AuthSession>("/auth/login", {
      method: "POST",
      body: JSON.stringify({ email, password, mfaCode: mfaCode || undefined }),
    }),
  requestPasswordReset: (email: string) =>
    request<IdentityActionResponse>("/auth/password-reset/request", {
      method: "POST",
      body: JSON.stringify({ email }),
    }),
  resetPassword: (token: string, newPassword: string) =>
    request<IdentityActionResponse>("/auth/password-reset/confirm", {
      method: "POST",
      body: JSON.stringify({ token, newPassword }),
    }),
  mfaStatus: () => request<{ enabled: boolean }>("/auth/mfa/status"),
  setupMfa: () =>
    request<{ secret: string; otpauthUri: string; enabled: boolean }>(
      "/auth/mfa/setup",
      { method: "POST" },
    ),
  enableMfa: (code: string) =>
    request<IdentityActionResponse>("/auth/mfa/enable", {
      method: "POST",
      body: JSON.stringify({ code }),
    }),
  disableMfa: (code: string) =>
    request<IdentityActionResponse>("/auth/mfa/disable", {
      method: "POST",
      body: JSON.stringify({ code }),
    }),
  resendEmailVerification: (email: string) =>
    request<IdentityActionResponse>("/auth/email-verification/resend", {
      method: "POST",
      body: JSON.stringify({ email }),
    }),
  verifyEmail: (token: string) =>
    request<IdentityActionResponse>("/auth/email-verification/confirm", {
      method: "POST",
      body: JSON.stringify({ token }),
    }),
  revokeRefreshSession: async () => {
    const refreshToken = sessionStorage.getItem(refreshTokenKey);
    if (refreshToken) {
      await fetch(`${apiBase}/auth/revoke`, {
        method: "POST",
        headers: {
          Accept: "application/json",
          "Content-Type": "application/json",
        },
        body: JSON.stringify({ refreshToken }),
      }).catch(() => undefined);
    }
    clearAuthSession();
  },
};

export { authTokenKey };
