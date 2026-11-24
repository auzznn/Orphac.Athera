import { createHash, timingSafeEqual } from "node:crypto";
import { isIP } from "node:net";
import { NextRequest, NextResponse } from "next/server";

export const dynamic = "force-dynamic";

const DEFAULT_API_UPSTREAM = "http://127.0.0.1:5200";
const FORWARDED_REQUEST_HEADERS = [
  "accept",
  "content-type",
  "cookie",
  "x-csrf-token",
  "idempotency-key",
  "origin",
  "referer",
] as const;

async function proxyRequest(
  request: NextRequest,
  context: { params: Promise<{ path: string[] }> },
): Promise<Response> {
  const { path } = await context.params;
  if (path.some(segment => !segment || segment === "." || segment.includes("..") || segment.includes("/") || segment.includes("\\"))) {
    return NextResponse.json(
      { status: 400, title: "Invalid API path", errorCode: "invalid_api_path" },
      { status: 400, headers: { "Cache-Control": "no-store, no-cache, private", "Content-Type": "application/problem+json" } },
    );
  }
  const upstreamBase = (process.env.ATHERA_API_UPSTREAM ?? DEFAULT_API_UPSTREAM).replace(/\/$/, "");
  const targetUrl = new URL(`${upstreamBase}/api/${path.map(encodeURIComponent).join("/")}`);
  targetUrl.search = request.nextUrl.search;

  const headers = new Headers();
  for (const name of FORWARDED_REQUEST_HEADERS) {
    const value = request.headers.get(name);
    if (value) {
      headers.set(name, value);
    }
  }

  const userAgent = request.headers.get("user-agent");
  if (userAgent) {
    headers.set("user-agent", userAgent.slice(0, 256));
  }

  // X-Forwarded-For is only trusted from the authenticated gateway holding
  // the shared ingress secret; without it, the client-supplied header is
  // dropped and the API sees the transport peer. Only a single IP literal is
  // forwarded — multi-hop or malformed values are discarded. The secret is
  // never relayed upstream.
  const ingressSecret = process.env.ATHERA_INGRESS_SECRET ?? "";
  if (ingressSecret) {
    const presented = request.headers.get("x-athera-ingress-secret") ?? "";
    const expected = createHash("sha256").update(ingressSecret).digest();
    const actual = createHash("sha256").update(presented).digest();
    if (presented && timingSafeEqual(expected, actual)) {
      const forwarded = (request.headers.get("x-forwarded-for") ?? "")
        .split(",")
        .map(part => part.trim())
        .filter(Boolean);
      if (forwarded.length === 1 && isIP(forwarded[0])) {
        headers.set("x-forwarded-for", forwarded[0]);
      }
    }
  }

  const hasBody = request.method !== "GET" && request.method !== "HEAD";
  const body = hasBody && request.body ? await request.arrayBuffer() : undefined;

  let upstreamResponse: Response;
  try {
    upstreamResponse = await fetch(targetUrl, {
      method: request.method,
      headers,
      body,
      cache: "no-store",
      redirect: "manual",
    });
  } catch {
    return NextResponse.json(
      {
        status: 503,
        title: "API upstream unavailable",
        detail: "The Orphac Athera API service is unreachable.",
        errorCode: "upstream_unavailable",
      },
      {
        status: 503,
        headers: {
          "Cache-Control": "no-store, no-cache, private",
          "Content-Type": "application/problem+json",
        },
      },
    );
  }

  const responseHeaders = new Headers();
  upstreamResponse.headers.forEach((value, key) => {
    const lower = key.toLowerCase();
    if (lower !== "set-cookie" && lower !== "content-encoding" && lower !== "content-length" && lower !== "transfer-encoding") {
      responseHeaders.set(key, value);
    }
  });

  const setCookies = typeof upstreamResponse.headers.getSetCookie === "function"
    ? upstreamResponse.headers.getSetCookie()
    : [];
  for (const cookie of setCookies) {
    responseHeaders.append("set-cookie", cookie);
  }

  responseHeaders.set("Cache-Control", "no-store, no-cache, private");
  responseHeaders.set("Pragma", "no-cache");

  const noBody = request.method === "HEAD" || [204, 205, 304].includes(upstreamResponse.status);
  return new Response(noBody ? null : await upstreamResponse.arrayBuffer(), {
    status: upstreamResponse.status,
    statusText: upstreamResponse.statusText,
    headers: responseHeaders,
  });
}

export const GET = proxyRequest;
export const HEAD = proxyRequest;
export const POST = proxyRequest;
export const PUT = proxyRequest;
export const PATCH = proxyRequest;
export const DELETE = proxyRequest;
