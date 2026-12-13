import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { authApi } from "@/features/auth/authApi";
import { portalApi } from "@/features/portals/portalApi";
import type { ApplicantApplication } from "@/services/api";
import { storeAuthSession } from "@/shared/api/client";
import { Button, Input } from "@/shared/components/FormControls";

export function ActivateStudentPanel({
  application,
}: {
  application: ApplicantApplication;
}) {
  const client = useQueryClient();
  const [code, setCode] = useState("");
  const setup = useMutation({ mutationFn: authApi.setupMfa });
  const enable = useMutation({
    mutationFn: authApi.enableMfa,
    onSuccess: async () => {
      setCode("");
      await client.invalidateQueries({
        queryKey: ["applicant-application", application.publicId],
      });
      setup.reset();
    },
  });
  const activate = useMutation({
    mutationFn: () =>
      portalApi.activateStudent(application.publicId, code || undefined),
    onSuccess: (session) => {
      storeAuthSession(session);
      window.location.replace("/app/portal");
    },
  });
  const actionError = activate.error ?? enable.error ?? setup.error;
  const needsSetup = application.requiresAuthenticatorSetup;
  const pending = setup.isPending || enable.isPending || activate.isPending;
  const validCode = /^\d{6}$/.test(code);

  return (
    <div className="grid gap-2 rounded border border-indigo-200 bg-indigo-50 p-3 dark:border-indigo-800 dark:bg-indigo-950">
      <h3 className="font-semibold">Activate student access</h3>
      <p className="text-sm">
        Use this account to open your student portal and check enrollment
        availability.
      </p>
      {needsSetup && !setup.data ? (
        <>
          <p className="text-sm">Your institution requires an authenticator.</p>
          <Button
            type="button"
            className="button secondary justify-self-start"
            disabled={pending}
            onClick={() => setup.mutate()}
          >
            Set up authenticator
          </Button>
        </>
      ) : (
        <form
          className="grid gap-2"
          onSubmit={(event) => {
            event.preventDefault();
            if (needsSetup && validCode) enable.mutate(code);
            else if (
              !needsSetup &&
              (!application.requiresAuthenticatorCode || validCode)
            )
              activate.mutate();
          }}
        >
          {needsSetup && setup.data && (
            <div className="text-sm">
              <p>Add this setup key to your authenticator app.</p>
              <code className="break-all">{setup.data.secret}</code>
            </div>
          )}
          {(needsSetup || application.requiresAuthenticatorCode) && (
            <label className="form-label">
              Authenticator code
              <Input
                className="input"
                value={code}
                onChange={(event) =>
                  setCode(event.target.value.replace(/\D/g, "").slice(0, 6))
                }
                inputMode="numeric"
                autoComplete="one-time-code"
                required
              />
            </label>
          )}
          <Button
            type="submit"
            className="button primary justify-self-start"
            disabled={
              pending ||
              ((needsSetup || application.requiresAuthenticatorCode) &&
                !validCode)
            }
          >
            {needsSetup ? "Enable authenticator" : "Activate student access"}
          </Button>
        </form>
      )}
      {actionError && (
        <p className="text-sm text-red-700 dark:text-red-300" role="alert">
          {actionError.message}
        </p>
      )}
    </div>
  );
}
