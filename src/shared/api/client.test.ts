import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  authTokenKey,
  clearAuthSession,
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
});
