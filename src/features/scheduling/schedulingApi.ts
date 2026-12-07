import type { ScheduledOffering, SchedulingOverview } from "@/shared/api/types";
import { request } from "@/shared/api/client";

export const schedulingApi = {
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
