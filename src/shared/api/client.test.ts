import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  authTokenKey,
  clearAuthSession,
  refreshTokenKey,
  request,
  requestBlob,
} from "@/shared/api/client";

function createStorage(): Storage {
  const values = new Map<string, string>();
  return {
    clear: () => values.clear(),
    getItem: (key) => values.get(key) ?? null,
    key: (index) => [...values.keys()][index] ?? null,
    length: values.size,
    removeItem: (key) => values.delete(key),
    setItem: (key, value) => values.set(key, value),
  } as Storage;
}

describe("api client", () => {
  beforeEach(() => {
    vi.stubGlobal("sessionStorage", createStorage());
    vi.stubGlobal("fetch", vi.fn());
  });

  afterEach(() => {
    clearAuthSession();
    vi.unstubAllGlobals();
  });

  it("unwraps the standard API envelope and attaches the access token", async () => {
    sessionStorage.setItem(authTokenKey, "access-token");
    const fetchMock = vi.mocked(fetch);
    fetchMock.mockResolvedValue(
      new Response(
        JSON.stringify({ success: true, data: { id: "student-1" } }),
        {
          status: 200,
          headers: { "Content-Type": "application/json" },
        },
      ),
    );

    await expect(
      request<{ id: string }>("/students/student-1"),
    ).resolves.toEqual({ id: "student-1" });
    expect(fetchMock).toHaveBeenCalledWith(
      "/api/v1/students/student-1",
      expect.objectContaining({
        headers: expect.objectContaining({
          Authorization: "Bearer access-token",
        }),
      }),
    );
  });

  it("returns binary responses through the same authenticated request path", async () => {
    const fetchMock = vi.mocked(fetch);
    fetchMock.mockResolvedValue(
      new Response("student,units\nAda,18", {
        status: 200,
        headers: { "Content-Type": "text/csv" },
      }),
    );

    const blob = await requestBlob("/reports/enrollment.csv", {
      headers: { Accept: "text/csv" },
    });

    await expect(blob.text()).resolves.toBe("student,units\nAda,18");
    expect(fetchMock).toHaveBeenCalledWith(
      "/api/v1/reports/enrollment.csv",
      expect.objectContaining({
        headers: expect.objectContaining({ Accept: "text/csv" }),
      }),
    );
  });
  it("leaves multipart content-type boundaries to the browser", async () => {
    const body = new FormData();
    body.set("file", new Blob(["sample"]), "preview.csv");
    vi.mocked(fetch).mockResolvedValue(
      new Response(JSON.stringify({ success: true, data: {} })),
    );

    await request("/imports/students/preview", { method: "POST", body });

    const headers = new Headers(vi.mocked(fetch).mock.calls[0]?.[1]?.headers);
    expect(headers.has("Content-Type")).toBe(false);
  });

  it("rotates a refresh session once for simultaneous unauthorized requests", async () => {
    sessionStorage.setItem(authTokenKey, "old");
    sessionStorage.setItem(refreshTokenKey, "refresh-old");
    const fetchMock = vi.mocked(fetch);
    fetchMock.mockImplementation(async (url, init) => {
      if (String(url).endsWith("/auth/refresh")) {
        return new Response(
          JSON.stringify({
            data: {
              accessToken: "new",
              refreshToken: "refresh-new",
              user: { displayName: "Test", role: "student" },
            },
          }),
        );
      }
      const token = new Headers(init?.headers).get("Authorization");
      return token === "Bearer new"
        ? new Response(JSON.stringify({ success: true, data: "ok" }))
        : new Response("", { status: 401 });
    });

    await expect(
      Promise.all([request("/students"), request("/portals/student")]),
    ).resolves.toEqual(["ok", "ok"]);
    expect(
      fetchMock.mock.calls.filter(([url]) =>
        String(url).endsWith("/auth/refresh"),
      ),
    ).toHaveLength(1);
  });
});
