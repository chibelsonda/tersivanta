import type { SchedulingOptions } from "@/services/api";
import type { ScheduledOffering, SchedulingOverview } from "@/services/api";
import { request } from "@/shared/api/client";

export const schedulingApi = {
  options: (signal: AbortSignal) =>
    request<SchedulingOptions>("/scheduling/options", { signal }),
  createRoom: (data: {
    campusPublicId: string;
    code: string;
    capacity: number;
    isLaboratory: boolean;
  }) =>
    request("/scheduling/rooms", {
      method: "POST",
      body: JSON.stringify(data),
    }),
  createOffering: (data: {
    campusPublicId: string;
    subjectPublicId: string;
    section: string;
    capacity: number;
    requiresLaboratory: boolean;
  }) =>
    request("/scheduling/offerings", {
      method: "POST",
      body: JSON.stringify(data),
    }),
  schedulingOfferings: () =>
    request<SchedulingOverview>("/scheduling/offerings"),
  updateOfferingSchedule: (
    publicId: string,
    schedule: {
      meetingDays: string;
      startTime: string;
      endTime: string;
      roomCode: string;
      instructorName: string;
    },
  ) =>
    request<ScheduledOffering>(`/scheduling/offerings/${publicId}/schedule`, {
      method: "POST",
      body: JSON.stringify(schedule),
    }),
};
