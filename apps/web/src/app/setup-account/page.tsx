"use client";

import React, { useEffect, useState } from "react";
import Link from "next/link";
import { AlertCircle, Eye, EyeOff } from "lucide-react";
import { ApiProblemError, ensureCsrfToken, submitAccountSetup } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { OPERATOR_MESSAGES } from "@/lib/i18n/operatorMessages";

export default function SetupAccountPage() {
  const { locale } = useLocale();
  const copy = OPERATOR_MESSAGES[locale].setupAccount;
  const errors = OPERATOR_MESSAGES[locale].errors;

  const [token, setToken] = useState<string | null>(null);
  const [password, setPassword] = useState("");
  const [confirm, setConfirm] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [mismatch, setMismatch] = useState(false);
  const [done, setDone] = useState(false);

  useEffect(() => {
    void ensureCsrfToken().catch(() => {});
    const hash = window.location.hash;
    const match = hash.match(/^#token=(.+)$/);
    // eslint-disable-next-line react-hooks/set-state-in-effect -- the setup token exists only in the initial URL fragment and must be captured exactly once on mount
    // Keep an already-captured token: React Strict Mode re-runs this effect after the
    // fragment has been stripped, and the second run must not discard it.
    setToken((current) => (match ? decodeURIComponent(match[1]) : (current ?? "")));
    if (hash) {
      window.history.replaceState(null, "", window.location.pathname + window.location.search);
    }
  }, []);

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setErrorCode(null);
    setMismatch(false);
    if (!token) return;
    if (password !== confirm) {
      setMismatch(true);
      return;
    }
    setSubmitting(true);
    try {
      await submitAccountSetup(token, password);
      setDone(true);
      setPassword("");
      setConfirm("");
    } catch (err) {
      setErrorCode((err as ApiProblemError).errorCode ?? "unknown");
    } finally {
      setSubmitting(false);
    }
  }

  const invalid = errorCode === "setup_link_invalid";

  return (
    <main className="flex min-h-dvh items-center justify-center bg-canvas px-4 py-10">
      <div className="w-full max-w-md rounded-md border border-hairline bg-surface p-6 sm:p-8">
        {done ? (
          <div>
            <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">{copy.successTitle}</h1>
            <p className="mt-2 text-sm leading-relaxed text-pebble">{copy.successBody}</p>
            <Link href="/login" className="mt-6 inline-flex min-h-11 items-center rounded-sm bg-ink px-5 text-sm font-semibold text-canvas hover:bg-inkline">
              {copy.signIn}
            </Link>
          </div>
        ) : invalid || token === "" ? (
          <div role="alert">
            <div className="flex items-start gap-3">
              <span className="inline-flex h-9 w-9 shrink-0 items-center justify-center rounded-sm bg-danger-wash text-danger">
                <AlertCircle className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
              </span>
              <div>
                <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">{copy.invalidTitle}</h1>
                <p className="mt-2 text-sm leading-relaxed text-pebble">{token === "" && !invalid ? copy.missingToken : copy.invalidBody}</p>
              </div>
            </div>
          </div>
        ) : (
          <div>
            <h1 className="font-display text-2xl font-medium tracking-[-0.02em] text-ink">{copy.title}</h1>
            <p className="mt-2 text-sm leading-relaxed text-pebble">{copy.lead}</p>
            {errorCode ? (
              <p role="alert" className="mt-4 rounded-sm border border-danger/30 bg-danger-wash px-3 py-2 text-sm text-danger">
                {errors[errorCode] ?? errors.unknown}
              </p>
            ) : null}
            <form onSubmit={handleSubmit} className="mt-6 space-y-4" noValidate={false}>
              <div>
                <label htmlFor="setup-password" className="block text-sm font-medium text-ink">{copy.password}</label>
                <div className="relative mt-1">
                  <input
                    id="setup-password"
                    type={showPassword ? "text" : "password"}
                    autoComplete="new-password"
                    required
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    className="min-h-11 w-full rounded-sm border border-control bg-surface px-3 pr-11 text-sm text-ink focus:border-ink focus:outline-none"
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword((v) => !v)}
                    aria-label={showPassword ? "Hide password" : "Show password"}
                    className="absolute inset-y-0 right-0 inline-flex w-11 items-center justify-center text-pebble hover:text-ink"
                  >
                    {showPassword ? <EyeOff className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" /> : <Eye className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />}
                  </button>
                </div>
              </div>
              <div>
                <label htmlFor="setup-confirm" className="block text-sm font-medium text-ink">{copy.confirmPassword}</label>
                <input
                  id="setup-confirm"
                  type={showPassword ? "text" : "password"}
                  autoComplete="new-password"
                  required
                  value={confirm}
                  onChange={(e) => setConfirm(e.target.value)}
                  className="mt-1 min-h-11 w-full rounded-sm border border-control bg-surface px-3 text-sm text-ink focus:border-ink focus:outline-none"
                />
                {mismatch ? <p role="alert" className="mt-1 text-sm text-danger">{copy.passwordMismatch}</p> : null}
              </div>
              <button
                type="submit"
                disabled={submitting || token === null}
                className="inline-flex min-h-11 w-full items-center justify-center rounded-sm bg-ink px-5 text-sm font-semibold text-canvas hover:bg-inkline disabled:cursor-not-allowed disabled:opacity-50"
              >
                {submitting ? copy.submitting : copy.submit}
              </button>
            </form>
          </div>
        )}
      </div>
    </main>
  );
}
