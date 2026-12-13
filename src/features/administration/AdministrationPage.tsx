import InstitutionImports from "@/features/administration/InstitutionImports";
import InstitutionConfiguration from "@/features/administration/InstitutionConfiguration";
import WorkflowConfigurationPanel from "@/features/administration/WorkflowConfigurationPanel";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ClipboardCheck, ShieldCheck, UserCog } from "lucide-react";
import { useState } from "react";
import type { AdministrationOverview } from "@/services/api";
import { administrationApi } from "@/features/administration/administrationApi";
import { authApi } from "@/features/auth/authApi";
import {
  ErrorBanner,
  LoadingBlock,
  SuccessStrip,
} from "@/shared/components/AsyncState";
import {
  Button,
  Input,
  Select,
  Textarea,
} from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";
import { date } from "@/shared/utils/format";

type UserDraft = { role: string; isActive: boolean };

export default function AdministrationPage() {
  const client = useQueryClient();
  const [drafts, setDrafts] = useState<Record<string, UserDraft>>({});
  const [success, setSuccess] = useState("");
  const [provisionCsv, setProvisionCsv] = useState(
    "email,display name,role,temporary password\n",
  );
  const [provisionResult, setProvisionResult] = useState<{
    created: number;
    skipped: string[];
  } | null>(null);
  const [mfaCode, setMfaCode] = useState("");
  const [mfaSetup, setMfaSetup] = useState<{
    secret: string;
    otpauthUri: string;
  } | null>(null);
  const query = useQuery({
    queryKey: ["administration-overview"],
    queryFn: administrationApi.administrationOverview,
  });
  const updateMutation = useMutation({
    mutationFn: ({ publicId, draft }: { publicId: string; draft: UserDraft }) =>
      administrationApi.updateUserAccess(publicId, draft),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["administration-overview"] });
      setSuccess("User access updated and recorded in the audit log.");
    },
  });
  const provisionMutation = useMutation({
    mutationFn: administrationApi.provisionUsers,
    onSuccess: async (result) => {
      await client.invalidateQueries({ queryKey: ["administration-overview"] });
      setProvisionCsv("email,display name,role,temporary password\n");
      setProvisionResult({
        created: result.created.length,
        skipped: result.skipped,
      });
      setSuccess(`${result.created.length} user account(s) provisioned.`);
    },
  });
  const mfaPolicyMutation = useMutation({
    mutationFn: administrationApi.updateMfaPolicy,
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["administration-overview"] });
      setSuccess("Mandatory MFA policy updated.");
    },
  });
  const mfaQuery = useQuery({
    queryKey: ["mfa-status"],
    queryFn: authApi.mfaStatus,
  });
  const mfaMutation = useMutation({
    mutationFn: ({
      action,
      code,
    }: {
      action: "enable" | "disable";
      code: string;
    }) =>
      action === "enable" ? authApi.enableMfa(code) : authApi.disableMfa(code),
    onSuccess: async (response) => {
      setMfaCode("");
      setMfaSetup(null);
      setSuccess(response.message);
      await mfaQuery.refetch();
    },
  });
  const error =
    query.error ??
    updateMutation.error ??
    provisionMutation.error ??
    mfaPolicyMutation.error;

  function getDraft(user: AdministrationOverview["users"][number]): UserDraft {
    return (
      drafts[user.publicId] ?? { role: user.role, isActive: user.isActive }
    );
  }

  function setDraft(publicId: string, draft: UserDraft) {
    setDrafts((current) => ({ ...current, [publicId]: draft }));
  }

  async function save(publicId: string, draft: UserDraft) {
    setSuccess("");
    await updateMutation.mutateAsync({ publicId, draft });
  }

  return (
    <>
      <PageHeading
        eyebrow="ADMINISTRATION"
        title="Users, roles & audit"
        description="Manage institution-scoped access and review recent administrative actions. Passwords and secrets are never exposed here."
        actions={
          <span className="workflow-state">
            <ShieldCheck size={15} /> Administrator access required
          </span>
        }
      />
      <InstitutionConfiguration access={query.data} />
      <WorkflowConfigurationPanel />
      <InstitutionImports />
      {error && (
        <ErrorBanner
          title="Administration data is unavailable."
          message={
            error instanceof Error
              ? error.message
              : "Your account may not have administrator access."
          }
          onRetry={() => {
            void query.refetch();
            updateMutation.reset();
            provisionMutation.reset();
            mfaPolicyMutation.reset();
          }}
        />
      )}
      {success && <SuccessStrip>{success}</SuccessStrip>}
      {query.isLoading ? (
        <LoadingBlock />
      ) : query.data ? (
        <div className="grid gap-5 xl:grid-cols-[minmax(0,1.35fr)_minmax(300px,0.65fr)]">
          <section className="panel overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm dark:border-slate-700 dark:bg-slate-900">
            <div className="flex items-start justify-between gap-4 border-b border-slate-200 p-5 dark:border-slate-700">
              <div>
                <p className="eyebrow">ACCESS DIRECTORY</p>
                <h2>Institution users</h2>
              </div>
              <UserCog size={18} />
            </div>
            <div className="divide-y divide-slate-200 dark:divide-slate-700">
              {query.data.users.map((user) => {
                const draft = getDraft(user);
                return (
                  <article
                    className="flex flex-wrap items-center justify-between gap-4 p-4"
                    key={user.publicId}
                  >
                    <div className="min-w-0">
                      <strong className="block text-sm text-slate-800 dark:text-slate-100">
                        {user.displayName}
                      </strong>
                      <span className="mt-1 block text-xs text-slate-500 dark:text-slate-400">
                        {user.email}
                      </span>
                      <span className="mt-1 block text-xs text-slate-500 dark:text-slate-400">
                        MFA: {user.mfaEnabled ? "Enrolled" : "Not enrolled"}
                      </span>
                    </div>
                    <div className="flex flex-wrap items-center gap-3">
                      <Select
                        className="rounded-lg border border-slate-200 bg-white px-3 py-2 text-xs outline-none focus:border-indigo-500 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                        value={draft.role}
                        onChange={(event) =>
                          setDraft(user.publicId, {
                            ...draft,
                            role: event.target.value,
                          })
                        }
                      >
                        {query.data.roles.map((role) => (
                          <option key={role} value={role}>
                            {role.replaceAll("_", " ")}
                          </option>
                        ))}
                      </Select>
                      <label className="flex items-center gap-2 text-xs text-slate-600 dark:text-slate-300">
                        <Input
                          checked={draft.isActive}
                          onChange={(event) =>
                            setDraft(user.publicId, {
                              ...draft,
                              isActive: event.target.checked,
                            })
                          }
                          type="checkbox"
                        />{" "}
                        Active
                      </label>
                      <Button
                        className="rounded-lg bg-indigo-600 px-3 py-2 text-xs font-semibold text-white transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
                        disabled={updateMutation.isPending}
                        onClick={() => void save(user.publicId, draft)}
                      >
                        Save access
                      </Button>
                    </div>
                  </article>
                );
              })}
              {!query.data.users.length && (
                <p className="p-8 text-center text-sm text-slate-500 dark:text-slate-400">
                  No users in this institution.
                </p>
              )}
            </div>
          </section>
          <section className="panel rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
            <div className="mb-5 flex items-start justify-between gap-4">
              <div>
                <p className="eyebrow">AUDIT TRAIL</p>
                <h2>Recent actions</h2>
              </div>
              <ClipboardCheck size={18} />
            </div>
            <div className="space-y-3">
              {query.data.auditEvents.map((event) => (
                <article
                  className="rounded-lg border border-slate-200 p-3 dark:border-slate-700"
                  key={event.publicId}
                >
                  <strong className="block text-xs font-semibold text-slate-800 dark:text-slate-100">
                    {event.action}
                  </strong>
                  <span className="mt-1 block text-xs text-slate-600 dark:text-slate-300">
                    {event.details}
                  </span>
                  <small className="mt-2 block text-[11px] text-slate-500 dark:text-slate-400">
                    {event.actor} · {date(event.occurredAtUtc)}
                  </small>
                </article>
              ))}
              {!query.data.auditEvents.length && (
                <p className="py-8 text-center text-sm text-slate-500 dark:text-slate-400">
                  No administrative actions recorded yet.
                </p>
              )}
            </div>
          </section>
        </div>
      ) : null}
      <section className="panel mt-5 rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div>
            <p className="eyebrow">USER PROVISIONING / IMPORT</p>
            <h2>Create accounts in bulk</h2>
            <p className="mt-1 max-w-3xl text-sm text-slate-500 dark:text-slate-400">
              Paste CSV rows using email, display name, role and a temporary
              password. Passwords are hashed immediately and never returned.
            </p>
          </div>
          <UserCog size={18} />
        </div>
        <Textarea
          className="mt-4 block min-h-32 w-full rounded-lg border border-slate-200 bg-white px-3 py-2 font-mono text-xs outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
          value={provisionCsv}
          onChange={(event) => setProvisionCsv(event.target.value)}
          aria-label="User provisioning CSV"
        />
        <div className="mt-3 flex flex-wrap items-center gap-3">
          <Button
            className="rounded-lg bg-indigo-600 px-3 py-2 text-xs font-semibold text-white transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
            disabled={provisionMutation.isPending || !provisionCsv.trim()}
            onClick={() => void provisionMutation.mutateAsync(provisionCsv)}
          >
            Provision users
          </Button>
          {provisionResult && (
            <span className="text-xs text-slate-600 dark:text-slate-300">
              Created {provisionResult.created}; skipped{" "}
              {provisionResult.skipped.length}.
            </span>
          )}
        </div>
        {provisionResult?.skipped.length ? (
          <ul className="mt-3 space-y-1 text-xs text-amber-700 dark:text-amber-300">
            {provisionResult.skipped.map((item) => (
              <li key={item}>{item}</li>
            ))}
          </ul>
        ) : null}
      </section>
      <section className="panel mt-5 rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div>
            <p className="eyebrow">SECURITY</p>
            <h2>Multi-factor authentication</h2>
            <p className="mt-1 max-w-2xl text-sm text-slate-500 dark:text-slate-400">
              Protect your administrator account with a time-based authenticator
              code.
            </p>
          </div>
          <ShieldCheck size={18} />
        </div>
        {query.data && (
          <div className="mt-5 flex flex-wrap items-center justify-between gap-3 rounded-lg border border-slate-200 p-3 dark:border-slate-700">
            <div>
              <strong className="block text-sm text-slate-800 dark:text-slate-100">
                Mandatory MFA policy
              </strong>
              <span className="text-xs text-slate-500 dark:text-slate-400">
                {query.data.mfaPolicy.required
                  ? "Enabled for this institution"
                  : `${query.data.mfaPolicy.activeUsersWithoutMfa} active user(s) still need enrollment`}
              </span>
            </div>
            <Button
              className="rounded-lg border border-indigo-200 px-3 py-2 text-xs font-semibold text-indigo-700 transition hover:bg-indigo-50 disabled:cursor-not-allowed disabled:opacity-60 dark:border-indigo-900 dark:text-indigo-300 dark:hover:bg-indigo-950"
              disabled={
                mfaPolicyMutation.isPending ||
                (!query.data.mfaPolicy.required &&
                  query.data.mfaPolicy.activeUsersWithoutMfa > 0)
              }
              onClick={() =>
                void mfaPolicyMutation.mutateAsync(
                  !query.data.mfaPolicy.required,
                )
              }
            >
              {query.data.mfaPolicy.required
                ? "Disable mandatory MFA"
                : "Enable mandatory MFA"}
            </Button>
          </div>
        )}
        {mfaQuery.isLoading ? (
          <p className="mt-5 text-sm text-slate-500">
            Loading security status…
          </p>
        ) : mfaQuery.data?.enabled ? (
          <div className="mt-5 flex flex-wrap items-end gap-3">
            <label className="min-w-56 text-xs font-semibold text-slate-600 dark:text-slate-300">
              Current authenticator code
              <Input
                className="mt-2 w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none focus:border-indigo-500 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                inputMode="numeric"
                maxLength={6}
                value={mfaCode}
                onChange={(event) => setMfaCode(event.target.value)}
                placeholder="123456"
              />
            </label>
            <Button
              className="rounded-lg border border-rose-200 px-3 py-2 text-xs font-semibold text-rose-700 transition hover:bg-rose-50 disabled:opacity-60 dark:border-rose-900 dark:text-rose-300"
              disabled={mfaMutation.isPending || mfaCode.length !== 6}
              onClick={() =>
                void mfaMutation.mutateAsync({
                  action: "disable",
                  code: mfaCode,
                })
              }
              type="button"
            >
              Disable MFA
            </Button>
          </div>
        ) : mfaSetup ? (
          <div className="mt-5 grid gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(280px,0.6fr)]">
            <div className="rounded-lg border border-indigo-100 bg-indigo-50 p-4 text-sm text-indigo-950 dark:border-indigo-900 dark:bg-indigo-950/40 dark:text-indigo-100">
              <strong className="block">
                Add this account to your authenticator app
              </strong>
              <p className="mt-2 break-all text-xs opacity-80">
                Secret: {mfaSetup.secret}
              </p>
              <a
                className="mt-2 block break-all text-xs underline"
                href={mfaSetup.otpauthUri}
              >
                Open authenticator setup link
              </a>
            </div>
            <div className="flex flex-wrap items-end gap-3">
              <label className="min-w-56 text-xs font-semibold text-slate-600 dark:text-slate-300">
                Confirm with a 6-digit code
                <Input
                  className="mt-2 w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none focus:border-indigo-500 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                  inputMode="numeric"
                  maxLength={6}
                  value={mfaCode}
                  onChange={(event) => setMfaCode(event.target.value)}
                  placeholder="123456"
                />
              </label>
              <Button
                className="rounded-lg bg-indigo-600 px-3 py-2 text-xs font-semibold text-white transition hover:bg-indigo-700 disabled:opacity-60"
                disabled={mfaMutation.isPending || mfaCode.length !== 6}
                onClick={() =>
                  void mfaMutation.mutateAsync({
                    action: "enable",
                    code: mfaCode,
                  })
                }
                type="button"
              >
                Enable MFA
              </Button>
            </div>
          </div>
        ) : (
          <Button
            className="mt-5 rounded-lg bg-indigo-600 px-3 py-2 text-xs font-semibold text-white transition hover:bg-indigo-700 disabled:opacity-60"
            disabled={mfaQuery.isFetching}
            onClick={async () => setMfaSetup(await authApi.setupMfa())}
            type="button"
          >
            Set up authenticator
          </Button>
        )}
        {mfaMutation.error && (
          <p className="mt-3 text-xs text-rose-600 dark:text-rose-300">
            {mfaMutation.error instanceof Error
              ? mfaMutation.error.message
              : "The authenticator code could not be accepted."}
          </p>
        )}
      </section>
    </>
  );
}
