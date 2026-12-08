import { NextRequest, NextResponse } from "next/server";

// S51: one build serves two planes. ATHERA_PLANE is read at runtime, not build
// time. The customer plane never serves the console; the operator plane serves
// only the console surface, the auth pages and framework assets.
const plane = (process.env.ATHERA_PLANE ?? "customer").toLowerCase() === "operator" ? "operator" : "customer";

function isFrameworkAsset(pathname: string): boolean {
  return (
    pathname.startsWith("/_next/") ||
    pathname === "/favicon.ico" ||
    pathname.startsWith("/api/")
  );
}

function isOperatorPlaneAllowed(pathname: string): boolean {
  if (isFrameworkAsset(pathname)) return true;
  if (pathname.startsWith("/operator")) return true;
  if (pathname === "/login") return true;
  if (pathname === "/setup-account") return true;
  // MFA/passkey setup lives in the security profile.
  if (pathname === "/profile" || pathname.startsWith("/profile/")) return true;
  return false;
}

function notFound(): NextResponse {
  return new NextResponse(null, { status: 404 });
}

export function proxy(request: NextRequest) {
  const { pathname } = request.nextUrl;

  if (plane === "customer" && (pathname === "/operator" || pathname.startsWith("/operator/"))) {
    return notFound();
  }

  if (plane === "operator") {
    if (pathname === "/") {
      return NextResponse.redirect(new URL("/operator", request.url));
    }
    if (!isOperatorPlaneAllowed(pathname)) {
      return notFound();
    }
  }

  const nonce = Buffer.from(crypto.randomUUID()).toString("base64");
  const isDev = process.env.NODE_ENV === "development";
  // Inline style *attributes* (SSR-rendered dynamic styles, e.g. star positions) are not
  // covered by nonces; style-src-attr allows them without weakening nonce-only <style>/<link>.
  // Attribute styles cannot execute script.
  const cspHeader = `
    default-src 'self';
    script-src 'self' 'nonce-${nonce}' 'strict-dynamic'${isDev ? " 'unsafe-eval'" : ""};
    style-src 'self' 'nonce-${nonce}';
    style-src-attr 'unsafe-inline';
    img-src 'self' blob: data:;
    font-src 'self';
    object-src 'none';
    base-uri 'self';
    form-action 'self';
    frame-ancestors 'none';
    ${request.nextUrl.protocol === "https:" ? "upgrade-insecure-requests;" : ""}
  `;
  const contentSecurityPolicyHeaderValue = cspHeader.replace(/\s{2,}/g, " ").trim();

  const requestHeaders = new Headers(request.headers);
  requestHeaders.set("x-nonce", nonce);
  requestHeaders.set("Content-Security-Policy", contentSecurityPolicyHeaderValue);

  const response = NextResponse.next({
    request: {
      headers: requestHeaders,
    },
  });
  response.headers.set("Content-Security-Policy", contentSecurityPolicyHeaderValue);
  response.headers.set("X-Content-Type-Options", "nosniff");
  response.headers.set("Referrer-Policy", "same-origin");
  if (plane === "operator") {
    response.headers.set("Cache-Control", "no-store");
    response.headers.set("X-Robots-Tag", "noindex");
  }
  return response;
}

export const config = {
  matcher: [
    {
      source: "/((?!_next/static|_next/image|favicon.ico).*)",
      missing: [{ type: "header", key: "next-router-prefetch" }],
    },
  ],
};
