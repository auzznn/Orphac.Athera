"use client";

import React, { useEffect, useId, useLayoutEffect, useRef, useState } from "react";
import {
  ApiProblemError,
  STEP_UP_REQUIRED_EVENT,
  fetchPasskeyStepUpOptions,
  stepUp,
  type StepUpProof,
} from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";

type StepUpMethod = "password" | "totp" | "passkey";

export function StepUpDialog() {
  const { t } = useLocale();
  const ref = useRef<HTMLDialogElement>(null);
  const titleId = useId();
  const descriptionId = useId();

  const [open, setOpen] = useState(false);
  const [method, setMethod] = useState<StepUpMethod>("password");
  const [password, setPassword] = useState("");
  const [code, setCode] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [succeeded, setSucceeded] = useState(false);

  useEffect(() => {
    function onStepUpRequired() {
      setMethod("password");
      setPassword("");
      setCode("");
      setErrorCode(null);
      setSucceeded(false);
      setOpen(true);
    }

    window.addEventListener(STEP_UP_REQUIRED_EVENT, onStepUpRequired);
    return () => window.removeEventListener(STEP_UP_REQUIRED_EVENT, onStepUpRequired);
  }, []);

  useLayoutEffect(() => {
    const dialog = ref.current!;
    if (open && !dialog.open) dialog.showModal();
    else if (!open && dialog.open) dialog.close();
  }, [open]);

  function close() {
    if (submitting) return;
    setPassword("");
    setCode("");
    setOpen(false);
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitting) return;
    setErrorCode(null);
    const proof: StepUpProof =
      method === "password" ? { method: "password", password } : { method: "totp", code: code.trim() };
    if (proof.method === "password" && !proof.password) return;
    if (proof.method === "totp" && !/^\d{6}$/.test(proof.code)) {
      setErrorCode("invalid_step_up_request");
      return;
    }

    setSubmitting(true);
    try {
      await stepUp(proof);
      setPassword("");
      setCode("");
      setSucceeded(true);
    } catch (err) {
      const problem = err as ApiProblemError;
      setErrorCode(problem.errorCode ?? "unknown");
    } finally {
      setSubmitting(false);
    }
  }

  async function handlePasskey() {
    if (submitting) return;
    setErrorCode(null);
    setSubmitting(true);
    try {
      const { options } = await fetchPasskeyStepUpOptions();
      const publicKey = PublicKeyCredential.parseRequestOptionsFromJSON(JSON.parse(options));
      const credential = (await navigator.credentials.get({ publicKey })) as PublicKeyCredential;
      if (!credential) return;
      await stepUp({ method: "passkey", credential: credential.toJSON() });
      setSucceeded(true);
    } catch (err) {
      if ((err as DOMException)?.name === "NotAllowedError") return;
      const problem = err as ApiProblemError;
      setErrorCode(problem.errorCode ?? "unknown");
    } finally {
      setSubmitting(false);
    }
  }

  const st = t.stepUp;
  const resolvedError = errorCode ? (st.errors[errorCode] ?? st.errors.unknown) : null;

  return (
    <dialog
      ref={ref}
      aria-labelledby={titleId}
      aria-describedby={descriptionId}
      onCancel={(e) => {
        e.preventDefault();
        close();
      }}
      onKeyDown={(e) => {
        if (e.key === "Escape") e.stopPropagation();
      }}
      className="fixed inset-0 m-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-sm overflow-y-auto rounded-md bg-surface p-5 text-ink shadow-drawer backdrop:bg-night/32 dark:backdrop:bg-night/70 sm:p-6"
    >
      <h2 id={titleId} className="text-base font-semibold">
        {st.title}
      </h2>
      {succeeded ? (
        <>
          <p id={descriptionId} className="mt-2 text-sm leading-relaxed text-pebble">
            {st.successBody}
          </p>
          <p className="mt-3 rounded-sm bg-canvas px-3 py-2.5 text-sm font-medium text-ink">
            {st.retryHint}
          </p>
          <div className="mt-6 flex justify-end">
            <button
              type="button"
              onClick={close}
              autoFocus
              className="inline-flex min-h-11 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline"
            >
              {st.close}
            </button>
          </div>
        </>
      ) : (
        <>
          <p id={descriptionId} className="mt-2 text-sm leading-relaxed text-pebble">
            {st.description}
          </p>

          {resolvedError ? (
            <div role="alert" className="mt-3 rounded-sm bg-danger-wash px-3 py-2.5 text-sm text-danger">
              {resolvedError}
            </div>
          ) : null}

          <div role="tablist" aria-label={st.title} className="mt-4 flex rounded-sm border border-hairline">
            {(["password", "totp", "passkey"] as const).map((m) => (
              <button
                key={m}
                type="button"
                role="tab"
                aria-selected={method === m}
                onClick={() => {
                  setMethod(m);
                  setErrorCode(null);
                }}
                className={`min-h-11 flex-1 px-3 py-2 text-sm font-medium ${
                  method === m ? "bg-ink text-canvas" : "bg-surface text-pebble hover:bg-canvas"
                }`}
              >
                {m === "password" ? st.passwordTab : m === "totp" ? st.totpTab : st.passkeyTab}
              </button>
            ))}
          </div>

          <form onSubmit={handleSubmit} className="mt-4 space-y-4" noValidate>
            {method === "password" ? (
              <div>
                <label htmlFor="step-up-password" className="block text-sm font-medium text-ink">
                  {st.passwordLabel}
                </label>
                <input
                  id="step-up-password"
                  type="password"
                  autoComplete="current-password"
                  required
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  className="mt-1.5 block min-h-11 w-full rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink"
                />
              </div>
            ) : method === "totp" ? (
              <div>
                <label htmlFor="step-up-code" className="block text-sm font-medium text-ink">
                  {st.codeLabel}
                </label>
                <input
                  id="step-up-code"
                  type="text"
                  autoComplete="one-time-code"
                  inputMode="numeric"
                  pattern="\d{6}"
                  maxLength={6}
                  required
                  value={code}
                  onChange={(e) => setCode(e.target.value.replace(/\D/g, ""))}
                  placeholder={st.codePlaceholder}
                  className="mt-1.5 block min-h-11 w-full rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink"
                />
              </div>
            ) : (
              <p className="text-sm leading-relaxed text-pebble">{st.passkeyHint}</p>
            )}

            <div className="flex flex-wrap justify-end gap-2 pt-1">
              <button
                type="button"
                onClick={close}
                disabled={submitting}
                className="inline-flex min-h-11 items-center rounded-sm border border-hairline bg-surface px-4 text-sm font-semibold text-ink hover:bg-canvas disabled:opacity-60"
              >
                {st.cancel}
              </button>
              {method === "passkey" ? (
                <button
                  type="button"
                  onClick={() => void handlePasskey()}
                  disabled={submitting}
                  className="inline-flex min-h-11 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline disabled:opacity-60"
                >
                  {submitting ? st.submitBusy : st.submitIdle}
                </button>
              ) : (
                <button
                  type="submit"
                  disabled={submitting}
                  className="inline-flex min-h-11 items-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline disabled:opacity-60"
                >
                  {submitting ? st.submitBusy : st.submitIdle}
                </button>
              )}
            </div>
          </form>
        </>
      )}
    </dialog>
  );
}
