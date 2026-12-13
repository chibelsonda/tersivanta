import { useQuery } from "@tanstack/react-query";
import type {
  WorkflowAccess,
  WorkflowConfiguration,
  WorkflowPermission,
  WorkflowRules,
} from "@/services/api";
import { getAuthenticatedUser, request } from "@/shared/api/client";

export const workflowApi = {
  access: (signal: AbortSignal) =>
    request<WorkflowAccess>("/workflow/access", { signal }),
  configuration: (signal: AbortSignal) =>
    request<WorkflowConfiguration>("/workflow/configuration", { signal }),
  updateRules: (rules: WorkflowRules) =>
    request<WorkflowRules>("/workflow/rules", {
      method: "PUT",
      body: JSON.stringify(rules),
    }),
  updatePermission: ({
    operation,
    role,
    allowed,
  }: Pick<WorkflowPermission, "operation" | "role" | "allowed">) =>
    request<WorkflowConfiguration>("/workflow/permissions", {
      method: "PUT",
      body: JSON.stringify({ operation, role, allowed }),
    }),
};

export function useWorkflowAccess() {
  const user = getAuthenticatedUser();
  return useQuery({
    queryKey: ["workflow-access", user?.email, user?.role],
    queryFn: ({ signal }) => workflowApi.access(signal),
  });
}
