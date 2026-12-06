import { createHash, timingSafeEqual } from "node:crypto";
import { isIP } from "node:net";
import { NextRequest, NextResponse } from "next/server";

export const dynamic = "force-dynamic";

const DEFAULT_API_UPSTREAM = "http://127.0.0.1:5200";
const MAX_PROXY_REQUEST_BODY_BYTES = 8 * 1024 * 1024;
const FORWARDED_REQUEST_HEADERS = [
  "accept",
  "content-type",
  "cookie",
  "x-csrf-token",
  "idempotency-key",
  "origin",
  "referer",
] as const;

function requestBodyProblem(
  status: 400 | 413,
  title: string,
  detail: string,
  errorCode: string,
): Response {
  return NextResponse.json(
    { status, title, detail, errorCode },
    {
      status,
      headers: {
        "Cache-Control": "no-store, no-cache, private",
        "Content-Type": "application/problem+json",
      },
    },
  );
}

function validateDeclaredBodyLength(request: NextRequest): Response | null {
  const rawContentLength = request.headers.get("content-length");
  if (rawContentLength === null) {
    return null;
  }

  if (!/^\d+$/.test(rawContentLength)) {
    return requestBodyProblem(
      400,
      "Invalid Content-Length",
      "Content-Length must be a non-negative decimal byte count.",
      "invalid_content_length",
    );
  }

  const contentLength = Number(rawContentLength);
  if (!Number.isSafeInteger(contentLength) || contentLength > MAX_PROXY_REQUEST_BODY_BYTES) {
    return requestBodyProblem(
      413,
      "Request body too large",
      "Request bodies are limited to 8 MiB.",
      "request_body_too_large",
    );
  }

  return null;
}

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

  const assistantStream = request.method === "POST" && path.length === 6
    && path[0] === "workspaces" && path[2] === "entities"
    && path[4] === "assistant" && path[5] === "runs"
    && headers.get("accept") === "text/event-stream";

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
  const declaredBodyLengthProblem = hasBody ? validateDeclaredBodyLength(request) : null;
  if (declaredBodyLengthProblem) {
    return declaredBodyLengthProblem;
  }

  let streamedBodyTooLarge = false;
  let streamedBodyBytes = 0;
  const body = hasBody && request.body
    ? request.body.pipeThrough(new TransformStream<Uint8Array, Uint8Array>({
        transform(chunk, controller) {
          if (chunk.byteLength > MAX_PROXY_REQUEST_BODY_BYTES - streamedBodyBytes) {
            streamedBodyTooLarge = true;
            controller.error(new Error("Request body exceeds the proxy byte limit."));
            return;
          }

          streamedBodyBytes += chunk.byteLength;
          controller.enqueue(chunk);
        },
      }))
    : undefined;

  let upstreamResponse: Response;
  try {
    const upstreamRequest: RequestInit & { duplex?: "half" } = {
      method: request.method,
      headers,
      body,
      cache: "no-store",
      redirect: "manual",
      ...(assistantStream ? { signal: request.signal } : {}),
    };
    if (body) {
      upstreamRequest.duplex = "half";
    }

    upstreamResponse = await fetch(targetUrl, upstreamRequest);
  } catch {
    if (streamedBodyTooLarge) {
      return requestBodyProblem(
        413,
        "Request body too large",
        "Request bodies are limited to 8 MiB.",
        "request_body_too_large",
      );
    }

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
  const streaming = assistantStream && upstreamResponse.headers.get("content-type")?.startsWith("text/event-stream");
  const responseBody = noBody ? null : streaming ? upstreamResponse.body : await upstreamResponse.arrayBuffer();
  return new Response(responseBody, {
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
