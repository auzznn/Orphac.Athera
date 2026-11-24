"use client";

import React, { useCallback, useEffect, useState } from "react";
import {
  ApiProblemError,
  changePassword,
  confirmEmailChange,
  confirmMfaReset,
  deletePasskey,
  disableMfa,
  fetchPasskeys,
  fetchPasskeyRegistrationOptions,
  generateRecoveryCodes,
  registerPasskey,
  requestEmailChange,
  resetMfa,
  revokeEmailChange,
  setCsrfToken,
  setupMfa,
  verifyMfa,
  type MfaSetupResponse,
  type PasskeyListResponse,
} from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { formatJakartaDateTime } from "@/lib/i18n/messages";
import { SETTINGS_MESSAGES } from "@/lib/i18n/settingsMessages";
import { useRefreshShell, useSessionUser } from "@/components/AppShell";
import { ConfirmDialog } from "@/components/ConfirmDialog";

type Status = { kind: "ok" | "err"; text: string } | null;

function resolveError(problem: ApiProblemError | unknown, errors: Record<string, string>): string {
  const code = (problem as ApiProblemError)?.errorCode;
  return errors[code ?? "unknown"] ?? errors.unknown;
}

export function AuthenticationPanel() {
  const { locale } = useLocale();
  const st = SETTINGS_MESSAGES[locale];
  const user = useSessionUser();
  const refreshShell = useRefreshShell();

  const [status, setStatus] = useState<Status>(null);
  const ok = (text: string) => setStatus({ kind: "ok", text });
  const err = (e: unknown) => {
    const code = (e as ApiProblemError)?.errorCode;
    setStatus(code === "step_up_required" ? { kind: "ok", text: st.stepUpHint } : { kind: "err", text: resolveError(e, st.errors) });
  };

  // --- password ---
  const [pwCurrent, setPwCurrent] = useState("");
  const [pwNext, setPwNext] = useState("");
  const [pwConfirm, setPwConfirm] = useState("");
  const [pwAck, setPwAck] = useState(false);
  const [pwBusy, setPwBusy] = useState(false);

  async function submitPassword(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (pwNext !== pwConfirm) {
      setStatus({ kind: "err", text: st.password.mismatch });
      return;
    }
    setPwBusy(true);
    try {
      await changePassword(pwCurrent, pwNext);
      setPwCurrent(""); setPwNext(""); setPwConfirm(""); setPwAck(false);
      await refreshShell();
      ok(st.password.done);
    } catch (e2) { err(e2); } finally { setPwBusy(false); }
  }

  // --- email ---
  const [newEmail, setNewEmail] = useState("");
  const [confirmCode, setConfirmCode] = useState("");
  const [revokeCode, setRevokeCode] = useState("");
  const [emailBusy, setEmailBusy] = useState<"request" | "confirm" | "revoke" | null>(null);

  async function submitEmailRequest(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setEmailBusy("request");
    try { await requestEmailChange(newEmail.trim()); ok(st.email.requested); }
    catch (e2) { err(e2); } finally { setEmailBusy(null); }
  }
  async function submitEmailConfirm(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setEmailBusy("confirm");
    try {
      await confirmEmailChange(confirmCode.trim());
      setCsrfToken(null);
      setConfirmCode(""); setNewEmail("");
      await refreshShell();
      ok(st.email.confirmed);
    } catch (e2) { err(e2); } finally { setEmailBusy(null); }
  }
  async function submitEmailRevoke(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setEmailBusy("revoke");
    try {
      await revokeEmailChange(revokeCode.trim());
      setCsrfToken(null);
      setRevokeCode("");
      await refreshShell();
      ok(st.email.revoked);
    } catch (e2) { err(e2); } finally { setEmailBusy(null); }
  }

  // --- authenticator ---
  const [mfaSetup, setMfaSetup] = useState<MfaSetupResponse | null>(null);
  const [mfaReset, setMfaReset] = useState<MfaSetupResponse | null>(null);
  const [totpCode, setTotpCode] = useState("");
  const [resetCode, setResetCode] = useState("");
  const [mfaBusy, setMfaBusy] = useState<"enroll" | "reset" | "verify" | "confirm" | "codes" | null>(null);
  const [disableOpen, setDisableOpen] = useState(false);
  const [codesConfirmOpen, setCodesConfirmOpen] = useState(false);
  const [codes, setCodes] = useState<string[] | null>(null);

  async function startEnroll() {
    setMfaBusy("enroll");
    try { setMfaSetup(await setupMfa()); } catch (e2) { err(e2); } finally { setMfaBusy(null); }
  }
  async function submitVerify(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setMfaBusy("verify");
    try {
      await verifyMfa(totpCode.trim());
      setMfaSetup(null); setTotpCode("");
      await refreshShell();
      ok(st.mfa.enrolled);
    } catch (e2) { err(e2); } finally { setMfaBusy(null); }
  }
  async function startReset() {
    setMfaBusy("reset");
    try { setMfaReset(await resetMfa()); } catch (e2) { err(e2); } finally { setMfaBusy(null); }
  }
  async function submitResetConfirm(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setMfaBusy("confirm");
    try {
      await confirmMfaReset(resetCode.trim());
      setMfaReset(null); setResetCode(""); setCodes(null);
      await refreshShell();
      ok(st.mfa.resetDone);
    } catch (e2) { err(e2); } finally { setMfaBusy(null); }
  }
  async function confirmDisable() {
    setDisableOpen(false);
    try {
      await disableMfa();
      setCodes(null);
      await refreshShell();
      ok(st.mfa.disableDone);
    } catch (e2) { err(e2); }
  }
  async function issueCodes() {
    setCodesConfirmOpen(false);
    setMfaBusy("codes");
    try { setCodes((await generateRecoveryCodes()).codes); } catch (e2) { err(e2); } finally { setMfaBusy(null); }
  }

  // --- passkeys ---
  const [passkeys, setPasskeys] = useState<PasskeyListResponse | null>(null);
  const [passkeyFailed, setPasskeyFailed] = useState(false);
  const [pkBusy, setPkBusy] = useState(false);
  const [pkDelete, setPkDelete] = useState<string | null>(null);
  const webauthnOk = typeof window !== "undefined" && typeof PublicKeyCredential !== "undefined";

  const loadPasskeys = useCallback(async () => {
    try {
      setPasskeys(await fetchPasskeys());
      setPasskeyFailed(false);
    } catch {
      setPasskeyFailed(true);
    }
  }, []);

  useEffect(() => {
    let live = true;
    void (async () => {
      try {
        const list = await fetchPasskeys();
        if (live) setPasskeys(list);
      } catch {
        if (live) setPasskeyFailed(true);
      }
    })();
    return () => { live = false; };
  }, []);

  async function addPasskey() {
    setPkBusy(true);
    try {
      const { options } = await fetchPasskeyRegistrationOptions();
      const publicKey = PublicKeyCredential.parseCreationOptionsFromJSON(JSON.parse(options));
      const credential = (await navigator.credentials.create({ publicKey })) as PublicKeyCredential;
      if (!credential) return;
      await registerPasskey(credential.toJSON());
      await loadPasskeys();
      ok(st.passkeys.registered);
    } catch (e2) {
      if ((e2 as DOMException)?.name === "NotAllowedError") {
        setStatus(null);
      } else {
        err(e2);
      }
    } finally { setPkBusy(false); }
  }

  async function confirmDeletePasskey() {
    const id = pkDelete;
    setPkDelete(null);
    if (!id) return;
    try {
      await deletePasskey(id);
      await loadPasskeys();
      ok(st.passkeys.deleted);
    } catch (e2) { err(e2); }
  }

  const inputCls = "mt-1.5 block min-h-11 w-full rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink";
  const labelCls = "block text-sm font-medium text-ink";
  const btnCls = "inline-flex min-h-11 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline disabled:opacity-60";
  const ghostCls = "inline-flex min-h-11 items-center rounded-sm border border-hairline bg-surface px-4 text-sm font-semibold text-ink hover:bg-canvas disabled:opacity-60";

  return (
    <div className="space-y-6">
      {status ? (
        <div
          role={status.kind === "err" ? "alert" : "status"}
          className={`rounded-sm px-3.5 py-3 text-sm ${status.kind === "err" ? "bg-danger-wash text-danger" : "bg-ok-wash text-ok"}`}
        >
          {status.text}
        </div>
      ) : null}

      <section className="rounded-md border border-hairline bg-surface p-4 sm:p-6" aria-labelledby="auth-pw-heading">
        <h2 id="auth-pw-heading" className="text-sm font-semibold text-ink">{st.password.heading}</h2>
        <p className="mt-1 text-xs leading-relaxed text-pebble">{st.password.summary}</p>
        <form onSubmit={submitPassword} className="mt-4 space-y-4" noValidate>
          <div>
            <label htmlFor="pw-current" className={labelCls}>{st.password.current}</label>
            <input id="pw-current" type="password" autoComplete="current-password" required value={pwCurrent} onChange={(e) => setPwCurrent(e.target.value)} className={inputCls} />
          </div>
          <div className="grid gap-4 sm:grid-cols-2">
            <div>
              <label htmlFor="pw-next" className={labelCls}>{st.password.next}</label>
              <input id="pw-next" type="password" autoComplete="new-password" required value={pwNext} onChange={(e) => setPwNext(e.target.value)} className={inputCls} />
            </div>
            <div>
              <label htmlFor="pw-confirm" className={labelCls}>{st.password.confirm}</label>
              <input id="pw-confirm" type="password" autoComplete="new-password" required value={pwConfirm} onChange={(e) => setPwConfirm(e.target.value)} className={inputCls} />
            </div>
          </div>
          <label className="flex items-start gap-2.5 text-sm text-ink">
            <input type="checkbox" checked={pwAck} onChange={(e) => setPwAck(e.target.checked)} className="mt-1 h-4 w-4" />
            {st.password.ackLabel}
          </label>
          <button type="submit" disabled={pwBusy || !pwAck || !pwCurrent || !pwNext} className={btnCls}>
            {pwBusy ? st.password.submitBusy : st.password.submitIdle}
          </button>
        </form>
      </section>

      <section className="rounded-md border border-hairline bg-surface p-4 sm:p-6" aria-labelledby="auth-email-heading">
        <h2 id="auth-email-heading" className="text-sm font-semibold text-ink">{st.email.heading}</h2>
        <p className="mt-1 text-xs leading-relaxed text-pebble">{st.email.summary}</p>
        <form onSubmit={submitEmailRequest} className="mt-4 flex flex-wrap items-end gap-3" noValidate>
          <div className="min-w-0 flex-1">
            <label htmlFor="email-new" className={labelCls}>{st.email.newLabel}</label>
            <input id="email-new" type="email" autoComplete="off" required value={newEmail} onChange={(e) => setNewEmail(e.target.value)} className={inputCls} />
          </div>
          <button type="submit" disabled={emailBusy !== null || !newEmail.trim()} className={btnCls}>
            {emailBusy === "request" ? st.email.requestBusy : st.email.requestIdle}
          </button>
        </form>
        <div className="mt-4 grid gap-4 sm:grid-cols-2">
          <form onSubmit={submitEmailConfirm} noValidate>
            <label htmlFor="email-confirm-code" className={labelCls}>{st.email.confirmLabel}</label>
            <input id="email-confirm-code" type="text" autoComplete="one-time-code" value={confirmCode} onChange={(e) => setConfirmCode(e.target.value)} className={inputCls} />
            <button type="submit" disabled={emailBusy !== null || !confirmCode.trim()} className={`${ghostCls} mt-3`}>
              {emailBusy === "confirm" ? st.email.confirmBusy : st.email.confirmIdle}
            </button>
          </form>
          <form onSubmit={submitEmailRevoke} noValidate>
            <label htmlFor="email-revoke-code" className={labelCls}>{st.email.revokeLabel}</label>
            <input id="email-revoke-code" type="text" autoComplete="off" value={revokeCode} onChange={(e) => setRevokeCode(e.target.value)} className={inputCls} />
            <button type="submit" disabled={emailBusy !== null || !revokeCode.trim()} className={`${ghostCls} mt-3`}>
              {emailBusy === "revoke" ? st.email.revokeBusy : st.email.revokeIdle}
            </button>
          </form>
        </div>
      </section>

      <section className="rounded-md border border-hairline bg-surface p-4 sm:p-6" aria-labelledby="auth-mfa-heading">
        <div className="flex items-center gap-2.5">
          <h2 id="auth-mfa-heading" className="text-sm font-semibold text-ink">{st.mfa.heading}</h2>
          <span className={`rounded-sm px-2 py-0.5 text-xs font-medium ${user.mfaEnabled ? "bg-ok-wash text-ok" : "bg-canvas text-pebble"}`}>
            {user.mfaEnabled ? st.mfa.enabled : st.mfa.disabled}
          </span>
        </div>

        {!user.mfaEnabled && !mfaSetup ? (
          <button type="button" onClick={startEnroll} disabled={mfaBusy !== null} className={`${btnCls} mt-4`}>
            {mfaBusy === "enroll" ? st.mfa.enrollBusy : st.mfa.enrollIdle}
          </button>
        ) : null}

        {mfaSetup ? (
          <form onSubmit={submitVerify} className="mt-4 space-y-3" noValidate>
            <div>
              <span className={labelCls}>{st.mfa.sharedKeyLabel}</span>
              <code className="mt-1.5 block break-all rounded-sm bg-canvas px-3 py-2 text-xs text-ink">{mfaSetup.sharedKey}</code>
            </div>
            <div>
              <label htmlFor="totp-verify" className={labelCls}>{st.mfa.verifyLabel}</label>
              <input id="totp-verify" type="text" autoComplete="one-time-code" inputMode="numeric" maxLength={6} required value={totpCode} onChange={(e) => setTotpCode(e.target.value.replace(/\D/g, ""))} className={inputCls} />
            </div>
            <button type="submit" disabled={mfaBusy !== null || totpCode.length !== 6} className={btnCls}>
              {mfaBusy === "verify" ? st.mfa.verifyBusy : st.mfa.verifyIdle}
            </button>
          </form>
        ) : null}

        {user.mfaEnabled && !mfaReset ? (
          <div className="mt-4 flex flex-wrap gap-2">
            <button type="button" onClick={startReset} disabled={mfaBusy !== null} className={ghostCls}>
              {mfaBusy === "reset" ? st.mfa.resetBusy : st.mfa.resetIdle}
            </button>
            <button type="button" onClick={() => setCodesConfirmOpen(true)} disabled={mfaBusy !== null} className={ghostCls}>
              {mfaBusy === "codes" ? st.mfa.codesBusy : st.mfa.codesIdle}
            </button>
            <button type="button" onClick={() => setDisableOpen(true)} className={ghostCls}>
              {st.mfa.disableConfirm}
            </button>
          </div>
        ) : null}

        {mfaReset ? (
          <form onSubmit={submitResetConfirm} className="mt-4 space-y-3" noValidate>
            <p className="text-xs leading-relaxed text-pebble">{st.mfa.resetHint}</p>
            <div>
              <span className={labelCls}>{st.mfa.sharedKeyLabel}</span>
              <code className="mt-1.5 block break-all rounded-sm bg-canvas px-3 py-2 text-xs text-ink">{mfaReset.sharedKey}</code>
            </div>
            <div>
              <label htmlFor="totp-reset" className={labelCls}>{st.mfa.resetConfirmLabel}</label>
              <input id="totp-reset" type="text" autoComplete="one-time-code" inputMode="numeric" maxLength={6} required value={resetCode} onChange={(e) => setResetCode(e.target.value.replace(/\D/g, ""))} className={inputCls} />
            </div>
            <button type="submit" disabled={mfaBusy !== null || resetCode.length !== 6} className={btnCls}>
              {mfaBusy === "confirm" ? st.mfa.resetConfirmBusy : st.mfa.resetConfirmIdle}
            </button>
          </form>
        ) : null}

        {codes ? (
          <div className="mt-4 rounded-sm border border-hairline bg-canvas p-4">
            <h3 className="text-sm font-semibold text-ink">{st.mfa.codesTitle}</h3>
            <p className="mt-1 text-xs leading-relaxed text-pebble">{st.mfa.codesHint}</p>
            <ul className="mt-3 grid gap-1.5 sm:grid-cols-2">
              {codes.map((c) => (
                <li key={c} className="rounded-sm bg-surface px-2.5 py-1.5 font-mono text-xs text-ink">{c}</li>
              ))}
            </ul>
            <button type="button" onClick={() => setCodes(null)} className={`${btnCls} mt-4`}>
              {st.mfa.codesDismiss}
            </button>
          </div>
        ) : null}
      </section>

      <section className="rounded-md border border-hairline bg-surface p-4 sm:p-6" aria-labelledby="auth-pk-heading">
        <h2 id="auth-pk-heading" className="text-sm font-semibold text-ink">{st.passkeys.heading}</h2>
        <p className="mt-1 text-xs leading-relaxed text-pebble">{st.passkeys.summary}</p>

        {!webauthnOk ? (
          <p className="mt-3 text-sm text-pebble">{st.passkeys.unsupported}</p>
        ) : passkeys === null && passkeyFailed ? (
          <div className="mt-3 flex items-center gap-3">
            <p className="text-sm text-danger">{st.loadFailed}</p>
            <button type="button" onClick={loadPasskeys} className={ghostCls}>{st.retry}</button>
          </div>
        ) : passkeys === null ? (
          <p className="mt-3 text-sm text-pebble">{st.loading}</p>
        ) : (
          <>
            {!passkeys.configured ? (
              <p className="mt-3 text-sm text-pebble">{st.passkeys.unconfigured}</p>
            ) : null}
            {passkeys.passkeys.length === 0 ? (
              <p className="mt-3 text-sm text-pebble">{st.passkeys.none}</p>
            ) : (
              <ul className="mt-3 divide-y divide-hairline">
                {passkeys.passkeys.map((pk) => (
                  <li key={pk.id} className="flex flex-wrap items-center justify-between gap-2 py-2.5">
                    <div className="min-w-0">
                      <p className="break-words text-sm font-medium text-ink">{pk.name ?? pk.id}</p>
                      <p className="text-xs text-pebble">{st.passkeys.createdLabel}: {formatJakartaDateTime(pk.createdAtUtc, locale)}</p>
                    </div>
                    <button type="button" onClick={() => setPkDelete(pk.id)} className={ghostCls}>
                      {st.passkeys.deleteConfirm}
                    </button>
                  </li>
                ))}
              </ul>
            )}
            <button type="button" onClick={addPasskey} disabled={pkBusy || !passkeys.configured} className={`${btnCls} mt-3`}>
              {pkBusy ? st.passkeys.addBusy : st.passkeys.addIdle}
            </button>
          </>
        )}
      </section>

      <ConfirmDialog
        open={codesConfirmOpen}
        title={st.mfa.codesRotateTitle}
        description={st.mfa.codesRotateBody}
        confirmLabel={st.mfa.codesIdle}
        onCancel={() => setCodesConfirmOpen(false)}
        onConfirm={() => void issueCodes()}
      />
      <ConfirmDialog
        open={disableOpen}
        title={st.mfa.disableTitle}
        description={st.mfa.disableBody}
        confirmLabel={st.mfa.disableConfirm}
        onCancel={() => setDisableOpen(false)}
        onConfirm={confirmDisable}
      />
      <ConfirmDialog
        open={pkDelete !== null}
        title={st.passkeys.deleteTitle}
        description={st.passkeys.deleteBody}
        confirmLabel={st.passkeys.deleteConfirm}
        onCancel={() => setPkDelete(null)}
        onConfirm={confirmDeletePasskey}
      />
    </div>
  );
}
