import { Field, Label } from "@headlessui/react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { useWorkflowAccess, workflowApi } from "@/shared/api/workflowApi";
import type { WorkflowRules } from "@/services/api";
import {
  ErrorBanner,
  LoadingBlock,
  SuccessStrip,
} from "@/shared/components/AsyncState";
import { Button, Select } from "@/shared/components/FormControls";

const roleLabels = {
  registrar: "Registrar",
  admission_officer: "Admission officer",
  scholarship_officer: "Scholarship officer",
};

export default function WorkflowConfigurationPanel() {
  const client = useQueryClient();
  const access = useWorkflowAccess();
  const [draft, setDraft] = useState<WorkflowRules | null>(null);
  const [message, setMessage] = useState("");
  const config = useQuery({
    queryKey: ["workflow-configuration"],
    queryFn: ({ signal }) => workflowApi.configuration(signal),
    enabled: access.data?.canManage === true,
  });
  const permissionUpdate = useMutation({
    mutationFn: workflowApi.updatePermission,
    onMutate: () => setMessage(""),
    onSuccess: async (result) => {
      client.setQueryData(["workflow-configuration"], result);
      await client.invalidateQueries({ queryKey: ["workflow-access"] });
      setMessage("Role permission saved.");
    },
  });
  const rulesUpdate = useMutation({
    mutationFn: workflowApi.updateRules,
    onMutate: () => setMessage(""),
    onSuccess: async () => {
      await Promise.all([
        client.invalidateQueries({ queryKey: ["workflow-access"] }),
        client.invalidateQueries({ queryKey: ["workflow-configuration"] }),
      ]);
      setDraft(null);
      setMessage("Approval rules saved.");
    },
  });
  if (access.isSuccess && !access.data.canManage) return null;

  const rules = draft ?? config.data?.rules;
  const pending = permissionUpdate.isPending || rulesUpdate.isPending;
  const error =
    access.error ?? config.error ?? permissionUpdate.error ?? rulesUpdate.error;
  return (
    <section
      className="panel mb-5 space-y-4 p-5"
      aria-label="Workflow configuration"
    >
      <h2 className="text-lg font-semibold">Workflow access and approvals</h2>
      {error && (
        <ErrorBanner
          title="Workflow configuration could not be loaded or saved."
          message={error.message}
          onRetry={() => {
            void access.refetch();
            if (access.data?.canManage) void config.refetch();
            permissionUpdate.reset();
            rulesUpdate.reset();
          }}
        />
      )}
      {message && <SuccessStrip>{message}</SuccessStrip>}
      {(access.isLoading || config.isLoading) && <LoadingBlock />}
      {config.data && rules && (
        <div className="grid gap-6 lg:grid-cols-2">
          <form
            className="space-y-3"
            onSubmit={(event) => {
              event.preventDefault();
              rulesUpdate.mutate(rules);
            }}
          >
            <h3 className="text-sm font-semibold">Approval rules</h3>
            <Field className="form-label">
              <Label>Final admission acceptance</Label>
              <Select
                value={String(rules.requireAdmissionRecommendation)}
                disabled={pending}
                onChange={(event) =>
                  setDraft({
                    ...rules,
                    requireAdmissionRecommendation:
                      event.target.value === "true",
                  })
                }
              >
                <option value="false">Direct decision</option>
                <option value="true">
                  Recommendation and independent decision
                </option>
              </Select>
            </Field>
            <Field className="form-label">
              <Label>Enrollment confirmation</Label>
              <Select
                value={String(rules.requireIndependentEnrollmentConfirmation)}
                disabled={pending}
                onChange={(event) =>
                  setDraft({
                    ...rules,
                    requireIndependentEnrollmentConfirmation:
                      event.target.value === "true",
                  })
                }
              >
                <option value="false">Any authorized confirmer</option>
                <option value="true">Independent confirmer</option>
              </Select>
            </Field>
            <p className="text-sm text-slate-600 dark:text-slate-300">
              Independent review requires two authorized staff accounts within
              the record’s campus and department scope.
            </p>
            <Button
              className="button primary"
              type="submit"
              disabled={!draft || pending}
            >
              Save approval rules
            </Button>
          </form>
          <div className="space-y-3">
            <h3 className="text-sm font-semibold">Staff role permissions</h3>
            <p className="text-sm text-slate-600 dark:text-slate-300">
              Administrators retain access within their assigned scope.
            </p>
            <ul className="divide-y divide-slate-200 dark:divide-slate-700">
              {config.data.permissions.map((permission) => (
                <li
                  key={`${permission.operation}-${permission.role}`}
                  className="flex flex-wrap items-center justify-between gap-2 py-2"
                >
                  <div className="text-sm">
                    <strong>{permission.label}</strong>
                    <p>
                      {roleLabels[permission.role]} ·{" "}
                      {permission.allowed ? "Allowed" : "Restricted"}
                    </p>
                  </div>
                  <Button
                    className="button secondary"
                    disabled={pending}
                    aria-label={`${permission.allowed ? "Restrict" : "Allow"} ${permission.label} for ${roleLabels[permission.role]}`}
                    onClick={() =>
                      permissionUpdate.mutate({
                        ...permission,
                        allowed: !permission.allowed,
                      })
                    }
                  >
                    {permission.allowed ? "Restrict" : "Allow"}
                  </Button>
                </li>
              ))}
            </ul>
          </div>
        </div>
      )}
    </section>
  );
}
