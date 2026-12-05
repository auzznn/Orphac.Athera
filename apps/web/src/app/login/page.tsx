"use client";

import React, { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { AlertCircle, Building2, Eye, EyeOff, KeyRound, ShieldCheck } from "lucide-react";
import { ApiProblemError, completeMfaLogin, ensureCsrfToken, loginWithPassword } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { AtheraLockupOnNight, StarTrails } from "@/components/StarTrail";

export default function LoginPage() {
  const router = useRouter();
  const { t } = useLocale();

  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [rememberMe, setRememberMe] = useState(false);
  const [showPassword, setShowPassword] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [errorCode, setErrorCode] = useState<string | null>(null);
  const [mfaCode, setMfaCode] = useState("");
  const [mfaMethod, setMfaMethod] = useState<"totp" | "recovery">("totp");
  const [challengePending, setChallengePending] = useState(false);
  const [mfaCodeInvalid, setMfaCodeInvalid] = useState(false);
  const [emailInvalid, setEmailInvalid] = useState(false);
  const [passwordInvalid, setPasswordInvalid] = useState(false);

  useEffect(() => {
    void ensureCsrfToken().catch(() => {
      // Handled at submit time if upstream is unavailable
    });
  }, []);

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setErrorCode(null);

    const missingEmail = !email.trim();
    const missingPassword = !password;
    if (missingEmail || missingPassword) {
      setEmailInvalid(missingEmail);
      setPasswordInvalid(missingPassword);
      setErrorCode("validation_error");
      return;
    }

    setEmailInvalid(false);
    setPasswordInvalid(false);
    setSubmitting(true);
    try {
      await loginWithPassword(email.trim(), password, rememberMe);
      router.replace("/");
      router.refresh();
    } catch (err) {
      const problem = err as ApiProblemError;
      const code = problem.errorCode ?? "unknown";
      setErrorCode(code);
      if (code === "mfa_challenge_required") {
        setChallengePending(true);
        setMfaMethod("totp");
        setMfaCode("");
        setErrorCode(null);
        // Never retain the password once a pending challenge is issued.
        setPassword("");
        setPasswordInvalid(false);
        setEmailInvalid(false);
      } else if (code === "invalid_credentials") {
        setEmailInvalid(true);
        setPasswordInvalid(true);
      }
    } finally {
      setSubmitting(false);
    }
  }

  async function handleMfaSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setErrorCode(null);

    const code = mfaCode.trim();
    if (mfaMethod === "totp" ? !/^\d{6}$/.test(code) : code.length === 0 || code.length > 64) {
      setMfaCodeInvalid(true);
      setErrorCode("mfa_code_required");
      return;
    }

    setMfaCodeInvalid(false);
    setSubmitting(true);
    try {
      await completeMfaLogin(code, mfaMethod);
      router.replace("/");
      router.refresh();
    } catch (err) {
      const problem = err as ApiProblemError;
      setErrorCode(problem.errorCode ?? "unknown");
    } finally {
      setSubmitting(false);
    }
  }

  const resolvedErrorMessage = errorCode
    ? (t.login.errors[errorCode] ?? t.login.errors.unknown)
    : null;

  const securityIcons = [KeyRound, ShieldCheck, Building2];

  return (
    <div className="night-page flex min-h-dvh flex-col bg-canvas text-ink min-[900px]:flex-row">
      <div className="night-sky relative isolate flex h-40 shrink-0 flex-col overflow-hidden text-canvas min-[900px]:h-auto min-[900px]:w-[44%]">
        <StarTrails className="absolute inset-0 -z-10 hidden h-full w-full min-[900px]:block" />
        <header className="flex h-14 items-center gap-3 px-5 min-[900px]:px-8">
          <AtheraLockupOnNight className="h-[22px] w-auto" />
          <span className="hidden rounded-sm border border-night-line px-2 py-0.5 text-xs font-medium text-faint sm:inline-block">
            {t.envLabel}
          </span>
        </header>
        <div className="mt-auto hidden px-8 pb-10 min-[900px]:block">
          <p
            aria-hidden="true"
            className="font-display text-[clamp(3rem,6vw,5.5rem)] font-medium lowercase leading-[0.9] tracking-[-0.045em] text-canvas"
          >
            athera
          </p>
          <h2 className="mt-6 text-sm font-semibold text-canvas">
            {t.login.securityNoteTitle}
          </h2>
          <ul className="mt-3 max-w-md divide-y divide-night-line border-y border-night-line text-sm leading-relaxed text-faint">
            {t.login.securityPoints.map((point, index) => {
              const Icon = securityIcons[index] ?? ShieldCheck;
              return (
                <li key={point} className="flex items-start gap-3 py-3">
                  <Icon
                    className="mt-0.5 h-4 w-4 shrink-0 text-starlight"
                    strokeWidth={1.75}
                    aria-hidden="true"
                  />
                  <span>{point}</span>
                </li>
              );
            })}
          </ul>
          <div className="mt-6 max-w-md">
            <p className="text-xs font-semibold text-canvas">
              {t.login.demoHintTitle}
            </p>
            <p className="mt-1 text-xs leading-relaxed text-faint">
              {t.login.demoHintBody}
            </p>
          </div>
        </div>
      </div>

      <main className="flex flex-1 items-center px-5 py-10 sm:px-8">
        <div className="w-full max-w-[360px] min-[900px]:ml-[8%] max-[899px]:mx-auto">
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img src="/brand/athera-lockup.svg" alt="Athera" width={132} height={28} className="mb-8 h-[24px] w-auto min-[900px]:hidden dark:hidden" />
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img src="/brand/athera-lockup-night.svg" alt="Athera" width={132} height={28} className="mb-8 hidden h-[24px] w-auto min-[900px]:hidden dark:block dark:max-[899px]:block" />
          <h1 className="font-display break-words text-2xl font-medium tracking-[-0.02em] text-ink">
            {t.login.heading}
          </h1>
          <p className="mt-1.5 text-sm text-pebble">
            {t.login.subtitle}
          </p>

          {resolvedErrorMessage ? (
            <div
              id="login-error-banner"
              role="alert"
              className="mt-5 flex items-start gap-2.5 rounded-sm bg-danger-wash px-3.5 py-3 text-sm text-danger"
            >
              <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
              <span>{resolvedErrorMessage}</span>
            </div>
          ) : null}

          {challengePending ? (
            <form method="post" onSubmit={handleMfaSubmit} className="mt-6 space-y-4" noValidate>
              <p className="text-sm leading-relaxed text-pebble">
                {t.login.mfaChallengeBody}
              </p>
              <div role="tablist" className="flex rounded-full bg-hover p-0.5">
                {(["totp", "recovery"] as const).map((m) => (
                  <button
                    key={m}
                    type="button"
                    role="tab"
                    aria-selected={mfaMethod === m}
                    onClick={() => {
                      setMfaMethod(m);
                      setMfaCode("");
                      setMfaCodeInvalid(false);
                      setErrorCode(null);
                    }}
                    className={`h-7 flex-1 rounded-full px-3 text-[13px] font-medium ${
                      mfaMethod === m
                        ? "bg-surface text-ink shadow-sm"
                        : "text-pebble hover:text-ink"
                    }`}
                  >
                    {m === "totp" ? t.login.mfaMethodTotp : t.login.mfaMethodRecovery}
                  </button>
                ))}
              </div>
              <div>
                <label htmlFor="mfaCode" className="block text-[13px] font-medium text-ink">
                  {mfaMethod === "totp" ? t.login.mfaCodeLabel : t.login.mfaRecoveryLabel}
                </label>
                <input
                  id="mfaCode"
                  name="mfaCode"
                  type="text"
                  autoComplete="one-time-code"
                  inputMode={mfaMethod === "totp" ? "numeric" : "text"}
                  pattern={mfaMethod === "totp" ? "\\d{6}" : undefined}
                  maxLength={mfaMethod === "totp" ? 6 : 64}
                  required
                  value={mfaCode}
                  onChange={(e) => {
                    setMfaCode(
                      mfaMethod === "totp" ? e.target.value.replace(/\D/g, "") : e.target.value,
                    );
                    if (mfaCodeInvalid) setMfaCodeInvalid(false);
                  }}
                  aria-invalid={mfaCodeInvalid ? "true" : "false"}
                  placeholder={
                    mfaMethod === "totp"
                      ? t.login.mfaCodePlaceholder
                      : t.login.mfaRecoveryPlaceholder
                  }
                  className="mt-1.5 block h-10 w-full rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink placeholder:text-faint aria-[invalid=true]:border-danger"
                />
              </div>
              <div className="pt-2">
                <button
                  type="submit"
                  disabled={submitting}
                  className="inline-flex h-10 w-full items-center justify-center rounded-sm border border-ink bg-ink px-4 text-sm font-medium text-canvas shadow-primary hover:border-inkline hover:bg-inkline disabled:cursor-not-allowed disabled:opacity-60"
                >
                  {submitting ? t.login.mfaSubmitBusy : t.login.mfaSubmitIdle}
                </button>
              </div>
              <button
                type="button"
                onClick={() => {
                  setChallengePending(false);
                  setErrorCode(null);
                  setMfaCode("");
                  setMfaCodeInvalid(false);
                }}
                className="text-sm font-medium text-pebble underline-offset-2 hover:text-ink hover:underline"
              >
                {t.login.mfaBackToPassword}
              </button>
            </form>
          ) : (
          <form method="post" onSubmit={handleSubmit} className="mt-6 space-y-4" noValidate>
            <div>
              <label htmlFor="email" className="block text-[13px] font-medium text-ink">
                {t.login.emailLabel}
              </label>
              <input
                id="email"
                name="email"
                type="email"
                autoComplete="username"
                required
                value={email}
                onChange={(e) => {
                  setEmail(e.target.value);
                  if (emailInvalid) setEmailInvalid(false);
                }}
                placeholder={t.login.emailPlaceholder}
                aria-invalid={emailInvalid ? "true" : "false"}
                aria-describedby={resolvedErrorMessage ? "login-error-banner" : undefined}
                className="mt-1.5 block h-10 w-full rounded-sm border border-control bg-surface px-3 py-2 text-sm text-ink placeholder:text-faint aria-[invalid=true]:border-danger"
              />
            </div>

            <div>
              <label htmlFor="password" className="block text-[13px] font-medium text-ink">
                {t.login.passwordLabel}
              </label>
              <div className="relative mt-1.5">
                <input
                  id="password"
                  name="password"
                  type={showPassword ? "text" : "password"}
                  autoComplete="current-password"
                  required
                  value={password}
                  onChange={(e) => {
                    setPassword(e.target.value);
                    if (passwordInvalid) setPasswordInvalid(false);
                  }}
                  aria-invalid={passwordInvalid ? "true" : "false"}
                  aria-describedby={resolvedErrorMessage ? "login-error-banner" : undefined}
                  className="block h-10 w-full rounded-sm border border-control bg-surface py-2 pl-3 pr-12 text-sm text-ink placeholder:text-faint aria-[invalid=true]:border-danger"
                />
                <button
                  type="button"
                  onClick={() => setShowPassword((prev) => !prev)}
                  aria-label={showPassword ? t.login.hidePassword : t.login.showPassword}
                  className="absolute right-1 top-1/2 flex h-8 w-8 -translate-y-1/2 items-center justify-center rounded-xs text-pebble hover:bg-hover"
                >
                  {showPassword ? (
                    <EyeOff className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                  ) : (
                    <Eye className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                  )}
                </button>
              </div>
            </div>

            <div className="flex items-center gap-2.5 pt-1">
              <input
                id="rememberMe"
                name="rememberMe"
                type="checkbox"
                checked={rememberMe}
                onChange={(e) => setRememberMe(e.target.checked)}
                className="h-4 w-4 shrink-0 rounded-xs border-control accent-ink"
              />
              <label htmlFor="rememberMe" className="text-sm text-pebble">
                {t.login.rememberLabel}
              </label>
            </div>

            <div className="pt-2">
              <button
                type="submit"
                disabled={submitting}
                className="inline-flex h-10 w-full items-center justify-center rounded-sm border border-ink bg-ink px-4 text-sm font-medium text-canvas shadow-primary hover:border-inkline hover:bg-inkline disabled:cursor-not-allowed disabled:opacity-60"
              >
                {submitting ? t.login.submitBusy : t.login.submitIdle}
              </button>
            </div>
          </form>
          )}
        </div>
      </main>
    </div>
  );
}
