import { describe, expect, it } from "vitest";
import { money } from "@/shared/utils/format";

describe("money", () => {
  it("formats Philippine peso amounts for workspace summaries", () => {
    expect(money(12500.5)).toBe("₱12,500.50");
  });
});
