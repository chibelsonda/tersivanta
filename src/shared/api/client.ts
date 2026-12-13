import type { ApiError, AuthSession, AuthenticatedUser } from "@/services/api";

export const apiBase = import.meta.env.VITE_API_BASE_URL ?? "/api/v1";
export const authTokenKey = "tersivanta_access_token";
export const refreshTokenKey = "tersivanta_refresh_token";
export const authUserKey = "tersivanta_authenticated_user";

export function getAuthenticatedUser(): AuthenticatedUser | null {
  const storedUser = sessionStorage.getItem(authUserKey);
  if (!storedUser) return null;
  try {
    return JSON.parse(storedUser) as AuthenticatedUser;
  } catch {
    sessionStorage.removeItem(authUserKey);
    return null;
  }
}

export function storeAuthSession(session: AuthSession) {
  sessionStorage.setItem(authTokenKey, session.accessToken);
  sessionStorage.setItem(refreshTokenKey, session.refreshToken);
  sessionStorage.setItem(authUserKey, JSON.stringify(session.user));
}

let refreshing: { token: string; task: Promise<boolean> } | null = null;

function refreshSession(): Promise<boolean> {
  const token = sessionStorage.getItem(refreshTokenKey);
  if (!token) return Promise.resolve(false);
  if (refreshing?.token === token) return refreshing.task;
  const task = rotateSession(token).finally(() => {
    if (refreshing?.task === task) refreshing = null;
  });
  refreshing = { token, task };
  return task;
}

async function rotateSession(refreshToken: string): Promise<boolean> {
  const response = await fetch(`${apiBase}/auth/refresh`, {
    method: "POST",
    headers: { Accept: "application/json", "Content-Type": "application/json" },
    body: JSON.stringify({ refreshToken }),
  }).catch(() => null);
  if (sessionStorage.getItem(refreshTokenKey) !== refreshToken) return false;
  if (!response?.ok) {
    clearAuthSession();
    return false;
  }

  const payload = (await response.json().catch(() => ({}))) as
    { data?: AuthSession } | AuthSession;
  const session = ("data" in payload ? payload.data : payload) as
    AuthSession | undefined;
  if (!session?.accessToken || !session.refreshToken) {
    clearAuthSession();
    return false;
  }

  if (sessionStorage.getItem(refreshTokenKey) !== refreshToken) return false;
  storeAuthSession(session);
  return true;
}

function requestHeaders(init?: RequestInit): HeadersInit {
  const accessToken = sessionStorage.getItem(authTokenKey);
  return {
    Accept: "application/json",
    ...(init?.body instanceof FormData
      ? {}
      : { "Content-Type": "application/json" }),
    ...(accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
    ...(init?.headers ?? {}),
  };
}

async function fetchWithAuth(
  path: string,
  init?: RequestInit,
  allowRefresh = true,
): Promise<Response> {
  const sentToken = sessionStorage.getItem(authTokenKey);
  const response = await fetch(`${apiBase}${path}`, {
    ...init,
    headers: requestHeaders(init),
  });
  if (response.status === 401 && allowRefresh && !path.startsWith("/auth/")) {
    const currentToken = sessionStorage.getItem(authTokenKey);
    if (
      (currentToken && currentToken !== sentToken) ||
      (await refreshSession())
    )
      return fetchWithAuth(path, init, false);
    if (typeof window !== "undefined") window.location.assign("/auth/login");
  }
  return response;
}

async function throwForError(response: Response): Promise<void> {
  if (response.ok) return;
  const problem = (await response.json().catch(() => ({}))) as ApiError;
  throw Object.assign(
    new Error(
      problem.detail ??
        problem.message ??
        problem.title ??
        `Request failed (${response.status})`,
    ),
    problem,
  );
}

export function clearAuthSession() {
  sessionStorage.removeItem(authTokenKey);
  sessionStorage.removeItem(refreshTokenKey);
  sessionStorage.removeItem(authUserKey);
}

export async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetchWithAuth(path, init);
  await throwForError(response);
  const payload = await response.json();
  return payload && typeof payload === "object" && "success" in payload
    ? (payload.data as T)
    : (payload as T);
}

export async function requestBlob(
  path: string,
  init?: RequestInit,
): Promise<Blob> {
  const response = await fetchWithAuth(path, init);
  await throwForError(response);
  return response.blob();
}
