"use client";

import Link from "next/link";
import { useLocale } from "@/lib/i18n/LocaleProvider";

export default function NotFound() {
  const { t } = useLocale();

  return (
    <main className="flex min-h-dvh items-center justify-center bg-canvas px-4 py-12">
      <section className="w-full max-w-lg rounded-md border border-hairline bg-surface p-6 text-center sm:p-8">
        <h1 className="text-2xl font-semibold text-ink">{t.notFound.title}</h1>
        <p className="mt-3 text-sm leading-6 text-pebble">{t.notFound.body}</p>
        <Link
          href="/"
          className="mt-6 inline-flex min-h-11 items-center justify-center rounded-sm bg-ink px-4 text-sm font-semibold text-canvas hover:bg-inkline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-cobalt"
        >
          {t.notFound.home}
        </Link>
      </section>
    </main>
  );
}
