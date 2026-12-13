import {
  Disclosure,
  DisclosureButton,
  DisclosurePanel,
  Field,
  Label,
} from "@headlessui/react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ChevronDown } from "lucide-react";
import { useState } from "react";
import { financeApi } from "@/features/finance/financeApi";
import { useWorkflowAccess } from "@/shared/api/workflowApi";
import {
  ErrorBanner,
  LoadingBlock,
  SuccessStrip,
} from "@/shared/components/AsyncState";
import { Button, Input, Select } from "@/shared/components/FormControls";

const emptyMethod = { publicId: "", name: "", isActive: true };

function PaymentMethodSettings() {
  const client = useQueryClient();
  const [draft, setDraft] = useState(emptyMethod);
  const [saved, setSaved] = useState(false);
  const methods = useQuery({
    queryKey: ["finance-payment-methods", "configuration"],
    queryFn: ({ signal }) => financeApi.paymentMethodConfiguration(signal),
  });
  const save = useMutation({
    mutationFn: financeApi.savePaymentMethod,
    onMutate: () => setSaved(false),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["finance-payment-methods"] });
      setDraft(emptyMethod);
      setSaved(true);
    },
  });
  return (
    <div className="grid gap-5 p-4 pt-1 md:grid-cols-2">
      <div className="space-y-2">
        {methods.isLoading && <LoadingBlock />}
        {methods.error && (
          <ErrorBanner
            title="Payment methods are unavailable."
            message={methods.error.message}
            onRetry={() => void methods.refetch()}
          />
        )}
        {methods.data?.length === 0 && (
          <p className="text-sm text-slate-600 dark:text-slate-300">
            Add the payment methods your institution accepts for manual
            recording.
          </p>
        )}
        {(methods.data?.length ?? 0) > 0 && (
          <ul className="divide-y divide-slate-200 dark:divide-slate-700">
            {methods.data?.map((method) => (
              <li
                className="flex flex-wrap items-center justify-between gap-2 py-2"
                key={method.publicId}
              >
                <div>
                  <p className="font-medium">{method.name}</p>
                  <p className="text-sm text-slate-600 dark:text-slate-300">
                    {method.isActive ? "Active" : "Inactive"}
                  </p>
                </div>
                <Button
                  className="button secondary"
                  disabled={save.isPending}
                  aria-label={`Edit payment method ${method.name}`}
                  onClick={() => {
                    setDraft(method);
                    setSaved(false);
                    save.reset();
                  }}
                >
                  Edit
                </Button>
              </li>
            ))}
          </ul>
        )}
      </div>
      <form
        className="space-y-3"
        onSubmit={(event) => {
          event.preventDefault();
          if (draft.name.trim() && !save.isPending)
            save.mutate({
              name: draft.name.trim(),
              isActive: draft.isActive,
              publicId: draft.publicId || undefined,
            });
        }}
      >
        <h3 className="text-sm font-semibold">
          {draft.publicId ? "Edit payment method" : "Add payment method"}
        </h3>
        {saved && <SuccessStrip>Payment method saved.</SuccessStrip>}
        {save.error && (
          <p role="alert" className="text-sm text-red-700 dark:text-red-300">
            {save.error.message}
          </p>
        )}
        <Field className="form-label">
          <Label>Method name</Label>
          <Input
            required
            value={draft.name}
            maxLength={80}
            disabled={save.isPending}
            onChange={(event) =>
              setDraft({ ...draft, name: event.target.value })
            }
          />
        </Field>
        <Field className="form-label">
          <Label>Status</Label>
          <Select
            value={String(draft.isActive)}
            disabled={save.isPending}
            onChange={(event) =>
              setDraft({ ...draft, isActive: event.target.value === "true" })
            }
          >
            <option value="true">Active</option>
            <option value="false">Inactive</option>
          </Select>
        </Field>
        <div className="flex flex-wrap gap-2">
          <Button
            className="button primary"
            type="submit"
            disabled={save.isPending || !draft.name.trim()}
          >
            Save payment method
          </Button>
          {draft.publicId && (
            <Button
              className="button secondary"
              disabled={save.isPending}
              onClick={() => {
                setDraft(emptyMethod);
                save.reset();
              }}
            >
              Cancel
            </Button>
          )}
        </div>
      </form>
    </div>
  );
}

export default function PaymentMethodsPanel() {
  const access = useWorkflowAccess();
  if (access.error)
    return (
      <ErrorBanner
        title="Payment method settings are unavailable."
        message={access.error.message}
        onRetry={() => void access.refetch()}
      />
    );
  if (!access.data?.canManage) return null;
  return (
    <Disclosure as="section" className="panel mb-4">
      <DisclosureButton className="group flex w-full items-center justify-between gap-2 p-4 text-left font-semibold">
        Payment methods
        <ChevronDown
          size={16}
          className="transition group-data-open:rotate-180"
          aria-hidden="true"
        />
      </DisclosureButton>
      <DisclosurePanel>
        <PaymentMethodSettings />
      </DisclosurePanel>
    </Disclosure>
  );
}
