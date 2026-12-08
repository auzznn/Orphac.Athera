import type { Metadata } from "next";
import { headers } from "next/headers";
import { Manrope, Urbanist } from "next/font/google";
import "./globals.css";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import { ThemeProvider } from "@/lib/theme/ThemeProvider";

const urbanist = Urbanist({
  weight: ["500", "600"],
  subsets: ["latin"],
  variable: "--font-urbanist",
  display: "swap",
});

const manrope = Manrope({
  weight: ["400", "500", "600"],
  subsets: ["latin"],
  variable: "--font-manrope",
  display: "swap",
});

// Per-request CSP nonces require dynamic rendering for every page.
export const dynamic = "force-dynamic";

export const metadata: Metadata = {
  title: "Athera",
  description: "AI-native ERP for Indonesian businesses.",
};

export default async function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  // The inline bootstrap script (theme/nav before first paint) must carry the
  // per-request nonce; the proxy sets it on x-nonce. Framework scripts are
  // nonced automatically, hand-written ones are not.
  const nonce = (await headers()).get("x-nonce") ?? undefined;
  return (
    <html
      lang="en"
      data-theme="light"
      suppressHydrationWarning
      className={`${urbanist.variable} ${manrope.variable}`}
    >
      <head>
        <script
          nonce={nonce}
          dangerouslySetInnerHTML={{
            __html:
              '(function(){try{var t=localStorage.getItem("athera.theme");if(t==="dark"||t==="light")document.documentElement.setAttribute("data-theme",t);if(localStorage.getItem("athera.shell.navCollapsed")==="1")document.documentElement.setAttribute("data-nav","collapsed")}catch(e){}})()',
          }}
        />
      </head>
      <body>
        <LocaleProvider>
          <ThemeProvider>{children}</ThemeProvider>
        </LocaleProvider>
      </body>
    </html>
  );
}
