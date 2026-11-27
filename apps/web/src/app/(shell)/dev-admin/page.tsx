"use client";

import React, { useCallback, useEffect, useRef, useState } from "react";
import { AlertCircle, Building2, CheckCircle2, Lock, PauseCircle, PlayCircle, UserPlus } from "lucide-react";
import { ConfirmDialog } from "@/components/ConfirmDialog";
import { useSessionUser } from "@/components/AppShell";
import {
  ApiProblemError,
  CreateDevUserResponse,
  DevConsoleWorkspacesResponse,
  createDevConsoleUser,
  fetchDevConsoleWorkspaces,
  updateDevWorkspaceSubscription,
} from "@/lib/api/client";
import { DEV_CONSOLE_MESSAGES } from "@/lib/i18n/devConsoleMessages";
import { useLocale } from "@/lib/i18n/LocaleProvider";

type LoadState = "loading" | "ready" | "error";

export default function DevAdminPage() {
  const user = useSessionUser();
  const { locale } = useLocale();
  const dc = DEV_CONSOLE_MESSAGES[locale];
  const canUse = user.canUseDevConsole === true;

  const [loadState, setLoadState] = useState<LoadState>("loading");
  const [data, setData] = useState<DevConsoleWorkspacesResponse | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [selectedTenantId, setSelectedTenantId] = useState("");
  const [selectedEntityId, setSelectedEntityId] = useState("");
  const [alias, setAlias] = useState("");
  const [displayName, setDisplayName] = useState("");
  const [password, setPassword] = useState("");
  const [roleTemplateCode, setRoleTemplateCode] = useState("");
  const [receipt, setReceipt] = useState<(CreateDevUserResponse & { entityCode: string }) | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [subscriptionError, setSubscriptionError] = useState<string | null>(null);
  const [subscriptionBusy, setSubscriptionBusy] = useState(false);
  const [createBusy, setCreateBusy] = useState(false);
  const [confirmTarget, setConfirmTarget] = useState<{ tenantId: string; workspace: string; nextActive: boolean } | null>(null);
  const requestSeq = useRef(0);

  const load = useCallback(async () => {
    const seq = ++requestSeq.current;
    setLoadState("loading");
    try {
      const next = await fetchDevConsoleWorkspaces();
      if (seq !== requestSeq.current) return;
      setData(next);
      setLoadError(null);
      setLoadState("ready");
    } catch (err) {
      if (seq !== requestSeq.current) return;
      const problem = err as ApiProblemError;
      setLoadError(problem.errorCode ?? "unknown");
      setLoadState("error");
    }
  }, []);

  useEffect(() => {
    if (canUse) {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- initial console scope must be fetched after mount
      void load();
    }
  }, [canUse, load]);

  const workspaces = data?.workspaces ?? [];
  const roleTemplates = data?.roleTemplates ?? [];
  const workspace = workspaces.find((item) => item.tenantId === selectedTenantId) ?? workspaces[0] ?? null;
  const activeTenantId = workspace?.tenantId ?? "";
  const selectedEntity = workspace?.entities.find((entity) => entity.entityId === selectedEntityId) ?? workspace?.entities[0] ?? null;
  const activeEntityId = selectedEntity?.entityId ?? "";
  const effectiveRole = roleTemplateCode || roleTemplates[0] || "";

  function handleWorkspaceChange(nextTenantId: string) {
    setSelectedTenantId(nextTenantId);
    setSelectedEntityId("");
    setAlias("");
    setDisplayName("");
    setPassword("");
    setRoleTemplateCode("");
    setActionError(null);
    setSubscriptionError(null);
    setConfirmTarget(null);
  }

  function errorText(err: unknown): string {
    const problem = err as ApiProblemError;
    return dc.errors[problem.errorCode ?? "unknown"] ?? problem.detail ?? dc.errors.unknown;
  }

  async function handleSubscriptionConfirm() {
    if (!confirmTarget || subscriptionBusy) return;
    const target = confirmTarget;
    setSubscriptionBusy(true);
    setSubscriptionError(null);
    setConfirmTarget(null);
    try {
      await updateDevWorkspaceSubscription(target.tenantId, target.nextActive);
      await load();
    } catch (err) {
      setSubscriptionError(errorText(err));
    } finally {
      setSubscriptionBusy(false);
    }
  }

  async function handleCreate(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!workspace || !workspace.subscriptionActive || !selectedEntity || createBusy || subscriptionBusy) return;

    setCreateBusy(true);
    setActionError(null);
    try {
      const created = await createDevConsoleUser(workspace.tenantId, selectedEntity.entityId, {
        alias: alias.trim(),
        displayName: displayName.trim(),
        password,
        roleTemplateCode: effectiveRole,
      });
      setReceipt({ ...created, entityCode: selectedEntity.code });
      setAlias("");
      setDisplayName("");
      setPassword("");
      await load();
    } catch (err) {
      setActionError(errorText(err));
    } finally {
      setCreateBusy(false);
    }
  }

  if (!canUse) {
    return (
      <div className="mx-auto max-w-3xl">
        <section className="rounded-md border border-hairline bg-surface p-6">
          <div className="flex items-start gap-3">
            <span className="inline-flex h-9 w-9 shrink-0 items-center justify-center rounded-sm bg-warn-wash text-warn">
              <Lock className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
            </span>
            <div>
              <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">
                {dc.forbiddenTitle}
              </h1>
              <p className="mt-2 max-w-2xl text-sm leading-relaxed text-pebble">{dc.forbiddenBody}</p>
            </div>
          </div>
        </section>
      </div>
    );
  }

  if (loadState === "error") {
    return (
      <div className="mx-auto max-w-3xl">
        <section className="rounded-md border border-hairline bg-surface p-6" role="alert">
          <div className="flex items-start gap-3">
            <AlertCircle className="mt-0.5 h-5 w-5 shrink-0 text-danger" strokeWidth={1.75} aria-hidden="true" />
            <div>
              <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">
                {dc.unavailable}
              </h1>
              <p className="mt-2 text-sm leading-relaxed text-pebble">
                {dc.errors[loadError ?? "unknown"] ?? dc.errors.unknown}
              </p>
            </div>
          </div>
          <button
            type="button"
            onClick={() => void load()}
            className="mt-5 inline-flex min-h-11 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline"
          >
            {dc.retry}
          </button>
        </section>
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-4xl space-y-6">
      <div className="border-b border-hairline pb-4">
        <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">{dc.heading}</h1>
        <p className="mt-1 max-w-3xl text-sm leading-relaxed text-pebble">{dc.lead}</p>
      </div>

      {loadState === "loading" && !data ? (
        <section className="rounded-md border border-hairline bg-surface p-6" aria-busy="true">
          <p className="text-sm text-pebble">{dc.loading}</p>
        </section>
      ) : workspaces.length === 0 ? (
        <section className="rounded-md border border-hairline bg-surface p-6">
          <div className="flex items-start gap-3">
            <span className="inline-flex h-9 w-9 shrink-0 items-center justify-center rounded-sm bg-warn-wash text-warn">
              <Building2 className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
            </span>
            <div>
              <h2 className="text-base font-semibold text-ink">{dc.noWorkspaceTitle}</h2>
              <p className="mt-2 text-sm leading-relaxed text-pebble">{dc.noWorkspaceBody}</p>
            </div>
          </div>
        </section>
      ) : workspace ? (
        <>
          <section className="rounded-md border border-hairline bg-surface" aria-labelledby="dev-workspace-heading">
            <div className="border-b border-hairline px-4 py-4 sm:px-6">
              <h2 id="dev-workspace-heading" className="text-base font-semibold text-ink">
                {dc.workspaceLabel}
              </h2>
              <p className="mt-1 text-sm text-pebble">{dc.workspaceHelp}</p>
            </div>

            <div className="grid gap-4 px-4 py-4 sm:grid-cols-[minmax(0,1fr)_auto] sm:items-end sm:px-6">
              <div>
                <label htmlFor="dev-workspace" className="text-sm font-medium text-ink">
                  {dc.workspaceLabel}
                </label>
                <select
                  id="dev-workspace"
                  value={activeTenantId}
                  disabled={subscriptionBusy || createBusy}
                  onChange={(event) => handleWorkspaceChange(event.target.value)}
                  className="mt-1.5 min-h-11 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink disabled:bg-canvas disabled:text-pebble"
                >
                  {workspaces.map((item) => (
                    <option key={item.tenantId} value={item.tenantId}>
                      {item.code} — {item.name}
                    </option>
                  ))}
                </select>
              </div>

              <div className="sm:text-right">
                <span
                  className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-xs font-semibold ${
                    workspace.subscriptionActive
                      ? "bg-ok-wash text-ok"
                      : "bg-warn-wash text-warn"
                  }`}
                >
                  {workspace.subscriptionActive ? (
                    <CheckCircle2 className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                  ) : (
                    <PauseCircle className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" />
                  )}
                  {workspace.subscriptionActive ? dc.subscriptionActive : dc.subscriptionPaused}
                </span>
              </div>
            </div>

            {subscriptionError ? (
              <div role="alert" className="mx-4 mt-4 rounded-sm bg-danger-wash px-3 py-2.5 text-sm text-danger sm:mx-6">
                {subscriptionError}
              </div>
            ) : null}

            <div className="flex flex-wrap items-center justify-between gap-3 border-t border-hairline px-4 py-4 sm:px-6">
              <div className="max-w-2xl">
                <h3 className="text-sm font-semibold text-ink">{dc.subscriptionHeading}</h3>
                <p className="mt-1 text-sm text-pebble">
                  {dc.scopeLabel}: <span className="font-code text-ink">{workspace.code}</span>
                </p>
              </div>
              <button
                type="button"
                disabled={subscriptionBusy || createBusy}
                onClick={() => setConfirmTarget({
                  tenantId: workspace.tenantId,
                  workspace: `${workspace.code} — ${workspace.name}`,
                  nextActive: !workspace.subscriptionActive,
                })}
                className="inline-flex min-h-11 items-center gap-2 rounded-sm border border-hairline bg-surface px-4 text-sm font-semibold text-ink hover:bg-canvas disabled:cursor-not-allowed disabled:opacity-60"
              >
                {workspace.subscriptionActive ? (
                  <PauseCircle className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                ) : (
                  <PlayCircle className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                )}
                {subscriptionBusy
                  ? dc.busySubscription
                  : workspace.subscriptionActive
                    ? dc.pauseAction
                    : dc.resumeAction}
              </button>
            </div>
          </section>

          <section className="rounded-md border border-hairline bg-surface" aria-labelledby="dev-create-heading">
            <div className="border-b border-hairline px-4 py-4 sm:px-6">
              <h2 id="dev-create-heading" className="text-base font-semibold text-ink">
                {dc.createHeading}
              </h2>
              <p className="mt-1 max-w-3xl text-sm leading-relaxed text-pebble">{dc.createLead}</p>
            </div>

            {actionError ? (
              <div role="alert" className="mx-4 mt-4 rounded-sm bg-danger-wash px-3 py-2.5 text-sm text-danger sm:mx-6">
                {actionError}
              </div>
            ) : null}

            {receipt ? (
              <div className="mx-4 mt-4 rounded-sm bg-ok-wash px-3.5 py-3 text-sm text-ok sm:mx-6" aria-live="polite">
                <h3 className="font-semibold">{dc.receiptHeading}</h3>
                <p className="mt-1 leading-relaxed">{dc.receiptBody}</p>
                <dl className="mt-3 grid gap-2 sm:grid-cols-3">
                  <div>
                    <dt className="text-xs font-semibold">{dc.receiptEmail}</dt>
                    <dd className="font-code mt-0.5 break-all">{receipt.email}</dd>
                  </div>
                  <div>
                    <dt className="text-xs font-semibold">{dc.receiptRole}</dt>
                    <dd className="font-code mt-0.5">{receipt.roleTemplateCode}</dd>
                  </div>
                  <div>
                    <dt className="text-xs font-semibold">{dc.receiptEntity}</dt>
                    <dd className="font-code mt-0.5">{receipt.entityCode}</dd>
                  </div>
                </dl>
                <p className="mt-3 leading-relaxed">{dc.receiptNext}</p>
              </div>
            ) : null}

            <form onSubmit={handleCreate} className="px-4 py-4 sm:px-6 sm:py-5">
              <fieldset disabled={createBusy || subscriptionBusy || !workspace.subscriptionActive} className="grid gap-4 sm:grid-cols-2 disabled:opacity-70">
              <div>
                <label htmlFor="dev-entity" className="text-sm font-medium text-ink">
                  {dc.entityLabel}
                </label>
                <select
                  id="dev-entity"
                  value={activeEntityId}
                  disabled={createBusy || subscriptionBusy}
                  onChange={(event) => setSelectedEntityId(event.target.value)}
                  className="mt-1.5 min-h-11 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink disabled:bg-canvas disabled:text-pebble"
                >
                  {workspace.entities.map((entity) => (
                    <option key={entity.entityId} value={entity.entityId}>
                      {entity.code} — {entity.name}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label htmlFor="dev-role" className="text-sm font-medium text-ink">
                  {dc.roleLabel}
                </label>
                <select
                  id="dev-role"
                  value={effectiveRole}
                  disabled={createBusy || subscriptionBusy}
                  onChange={(event) => setRoleTemplateCode(event.target.value)}
                  className="mt-1.5 min-h-11 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink disabled:bg-canvas disabled:text-pebble"
                >
                  {roleTemplates.map((role) => (
                    <option key={role} value={role}>
                      {dc.roleNames[role] ?? role} · {role}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label htmlFor="dev-alias" className="text-sm font-medium text-ink">
                  {dc.aliasLabel}
                </label>
                <input
                  id="dev-alias"
                  value={alias}
                  disabled={createBusy || subscriptionBusy}
                  onChange={(event) => setAlias(event.target.value)}
                  autoComplete="off"
                  required
                  pattern={String.raw`[a-z][a-z0-9\-]{0,31}`}
                  maxLength={32}
                  aria-describedby="dev-alias-help"
                  className="mt-1.5 min-h-11 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink disabled:bg-canvas disabled:text-pebble"
                />
                <p id="dev-alias-help" className="mt-1.5 text-xs leading-relaxed text-pebble">{dc.aliasHelp}</p>
              </div>

              <div>
                <label htmlFor="dev-display-name" className="text-sm font-medium text-ink">
                  {dc.displayNameLabel}
                </label>
                <input
                  id="dev-display-name"
                  value={displayName}
                  disabled={createBusy || subscriptionBusy}
                  onChange={(event) => setDisplayName(event.target.value)}
                  autoComplete="off"
                  required
                  maxLength={160}
                  className="mt-1.5 min-h-11 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink disabled:bg-canvas disabled:text-pebble"
                />
              </div>

              <div className="sm:col-span-2">
                <label htmlFor="dev-password" className="text-sm font-medium text-ink">
                  {dc.passwordLabel}
                </label>
                <input
                  id="dev-password"
                  type="password"
                  value={password}
                  disabled={createBusy || subscriptionBusy}
                  onChange={(event) => setPassword(event.target.value)}
                  autoComplete="new-password"
                  required
                  minLength={12}
                  maxLength={128}
                  className="mt-1.5 min-h-11 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink disabled:bg-canvas disabled:text-pebble"
                />
                <p className="mt-1.5 max-w-2xl text-xs leading-relaxed text-pebble">{dc.passwordHelp}</p>
              </div>

              {!workspace.subscriptionActive ? (
                <p role="status" className="rounded-sm bg-warn-wash px-3 py-2.5 text-sm text-warn sm:col-span-2">
                  {dc.pausedCreateBlocked}
                </p>
              ) : null}

              <div className="flex flex-wrap items-center justify-between gap-3 border-t border-hairline pt-4 sm:col-span-2">
                <p className="max-w-2xl text-xs leading-relaxed text-pebble">{dc.adminGuidance}</p>
                <button
                  type="submit"
                  disabled={createBusy || subscriptionBusy || !workspace.subscriptionActive || !selectedEntity || !effectiveRole}
                  aria-busy={createBusy}
                  className="inline-flex min-h-11 items-center gap-2 rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline disabled:cursor-not-allowed disabled:opacity-60"
                >
                  <UserPlus className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                  {createBusy ? dc.createBusy : dc.createIdle}
                </button>
              </div>
              </fieldset>
            </form>
          </section>
        </>
      ) : null}

      <ConfirmDialog
        open={confirmTarget !== null}
        title={confirmTarget
          ? confirmTarget.nextActive
            ? dc.resumeTitle(confirmTarget.workspace)
            : dc.pauseTitle(confirmTarget.workspace)
          : ""}
        description={confirmTarget
          ? confirmTarget.nextActive
            ? dc.resumeBody(confirmTarget.workspace)
            : dc.pauseBody(confirmTarget.workspace)
          : ""}
        confirmLabel={confirmTarget?.nextActive ? dc.resumeAction : dc.pauseAction}
        onCancel={() => setConfirmTarget(null)}
        onConfirm={() => void handleSubscriptionConfirm()}
      />
    </div>
  );
}
