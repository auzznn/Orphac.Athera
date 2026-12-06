// @vitest-environment node
import { afterEach, describe, expect, it, vi } from "vitest";
import { NextRequest } from "next/server";
import { GET, POST } from "@/app/api/[...path]/route";

const MAX_PROXY_REQUEST_BODY_BYTES = 8 * 1024 * 1024;

function params(path: string[]) {
  return { params: Promise.resolve({ path }) };
}

function oversizedStreamingRequest(headers?: HeadersInit): NextRequest {
  const chunk = new Uint8Array(64 * 1024);
  let chunksRemaining = MAX_PROXY_REQUEST_BODY_BYTES / chunk.byteLength + 1;
  const body = new ReadableStream<Uint8Array>({
    pull(controller) {
      if (chunksRemaining === 0) {
        controller.close();
        return;
      }

      chunksRemaining -= 1;
      controller.enqueue(chunk);
    },
  });

  return {
    method: "POST",
    headers: new Headers(headers),
    body,
    nextUrl: new URL("http://127.0.0.1:3200/api/documents/upload"),
  } as unknown as NextRequest;
}

async function expectRejected(path: string[]) {
  const fetchMock = vi.fn();
  vi.stubGlobal("fetch", fetchMock);

  const res = await GET(
    new NextRequest("http://127.0.0.1:3200/api/anything"),
    params(path),
  );

  expect(res.status).toBe(400);
  const body = await res.json();
  expect(body.errorCode).toBe("invalid_api_path");
  expect(fetchMock).not.toHaveBeenCalled();
}

describe("API proxy", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    vi.unstubAllEnvs();
  });

  it.each([
    { path: [".."] },
    { path: ["auth", "..", "admin"] },
    { path: ["."] },
    { path: [""] },
    { path: ["a/b"] },
    { path: ["a\\b"] },
    { path: ["release..2026"] },
  ])("rejects traversal segment set $path without calling upstream", async ({ path }) => {
    await expectRejected(path);
  });

  it("re-encodes reserved characters in a benign segment and preserves query", async () => {
    vi.stubEnv("ATHERA_API_UPSTREAM", "http://127.0.0.1:5200");
    const upstreamBody = new TextEncoder().encode("{}");
    const fetchMock = vi.fn<(input: unknown) => Promise<Response>>(
      async () => new Response(upstreamBody, { status: 200 }),
    );
    vi.stubGlobal("fetch", fetchMock);

    const res = await GET(
      new NextRequest("http://127.0.0.1:3200/api/workspaces/items?q=1&tag=a%20b"),
      params(["workspaces", "it ems&co"]),
    );

    expect(res.status).toBe(200);
    expect(fetchMock).toHaveBeenCalledTimes(1);
    const target = (fetchMock.mock.calls[0][0] as URL).toString();
    expect(target).toBe("http://127.0.0.1:5200/api/workspaces/it%20ems%26co?q=1&tag=a%20b");
  });

  it("rejects an oversized Content-Length before consuming or forwarding the body", async () => {
    const pipeThrough = vi.fn();
    const request = {
      method: "POST",
      headers: new Headers({ "content-length": String(MAX_PROXY_REQUEST_BODY_BYTES + 1) }),
      body: { pipeThrough },
      nextUrl: new URL("http://127.0.0.1:3200/api/documents/upload"),
    } as unknown as NextRequest;
    const fetchMock = vi.fn();
    vi.stubGlobal("fetch", fetchMock);

    const res = await POST(request, params(["documents", "upload"]));

    expect(res.status).toBe(413);
    expect((await res.json()).errorCode).toBe("request_body_too_large");
    expect(pipeThrough).not.toHaveBeenCalled();
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it("rejects a malformed Content-Length before consuming or forwarding the body", async () => {
    const pipeThrough = vi.fn();
    const request = {
      method: "POST",
      headers: new Headers({ "content-length": "unbounded" }),
      body: { pipeThrough },
      nextUrl: new URL("http://127.0.0.1:3200/api/documents/upload"),
    } as unknown as NextRequest;
    const fetchMock = vi.fn();
    vi.stubGlobal("fetch", fetchMock);

    const res = await POST(request, params(["documents", "upload"]));

    expect(res.status).toBe(400);
    expect((await res.json()).errorCode).toBe("invalid_content_length");
    expect(pipeThrough).not.toHaveBeenCalled();
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it.each([
    { name: "missing Content-Length", headers: undefined },
    { name: "an understated Content-Length", headers: { "content-length": "1" } },
  ])("aborts a streamed body over the limit with $name", async ({ headers }) => {
    const fetchMock = vi.fn<(input: URL, init: RequestInit) => Promise<Response>>(
      async (_input, init) => {
        const reader = (init.body as ReadableStream<Uint8Array>).getReader();
        while (!(await reader.read()).done) {
          // Consume the upstream stream so the proxy's byte limit is exercised.
        }
        return new Response("{}", { status: 200 });
      },
    );
    vi.stubGlobal("fetch", fetchMock);

    const res = await POST(
      oversizedStreamingRequest(headers),
      params(["documents", "upload"]),
    );

    expect(res.status).toBe(413);
    expect((await res.json()).errorCode).toBe("request_body_too_large");
    expect(fetchMock).toHaveBeenCalledTimes(1);
  });

  it("streams an ordinary JSON body to the upstream unchanged", async () => {
    const payload = JSON.stringify({ currentPassword: "old", newPassword: "new" });
    const fetchMock = vi.fn<(input: URL, init: RequestInit) => Promise<Response>>(
      async (_input, init) => {
        expect(await new Response(init.body as BodyInit).text()).toBe(payload);
        return new Response("{}", {
          status: 200,
          headers: { "content-type": "application/json" },
        });
      },
    );
    vi.stubGlobal("fetch", fetchMock);

    const res = await POST(
      new NextRequest("http://localhost/api/auth/password/change", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: payload,
      }),
      params(["auth", "password", "change"]),
    );

    expect(res.status).toBe(200);
    expect(fetchMock).toHaveBeenCalledTimes(1);
    const init = fetchMock.mock.calls[0][1] as RequestInit & { duplex?: string };
    expect(init.duplex).toBe("half");
    expect(new Headers(init.headers).get("content-type")).toBe("application/json");
  });

  it.each([
    ["test-gateway", "192.0.2.12", "192.0.2.12"],
    ["untrusted", "192.0.2.12", null],
    ["test-gateway", "192.0.2.12, 198.51.100.3", null],
    ["test-gateway", "not-an-ip", null],
  ])("only forwards an authenticated, single client address", async (secret, ip, expected) => {
    vi.stubEnv("ATHERA_INGRESS_SECRET", "test-gateway");
    const fetchMock = vi.fn<(input: URL, init: RequestInit) => Promise<Response>>().mockResolvedValue(new Response("{}"));
    vi.stubGlobal("fetch", fetchMock);
    await GET(new NextRequest("http://localhost:3200/api/auth/me", {
      headers: { "x-athera-ingress-secret": secret!, "x-forwarded-for": ip! },
    }), params(["auth", "me"]));
    const headers = new Headers(fetchMock.mock.calls[0][1].headers);
    expect(headers.get("x-forwarded-for")).toBe(expected);
    expect(headers.has("x-athera-ingress-secret")).toBe(false);
  });

  it("passes the abort signal and forwards assistant events without waiting for the stream to close", async () => {
    let stream: ReadableStreamDefaultController<Uint8Array> | undefined;
    const upstream = new Response(new ReadableStream<Uint8Array>({
      start(controller) { stream = controller; },
    }), { headers: { "Content-Type": "text/event-stream" } });
    const fetchMock = vi.fn<(_target: URL, _init: RequestInit) => Promise<Response>>()
      .mockResolvedValue(upstream);
    vi.stubGlobal("fetch", fetchMock);
    const request = new NextRequest("http://localhost/api/workspaces/tenant/entities/entity/assistant/runs", {
      method: "POST", headers: { Accept: "text/event-stream" },
    });
    const response = await POST(request, params(["workspaces", "tenant", "entities", "entity", "assistant", "runs"]));
    expect(fetchMock.mock.calls[0][1].signal).toBe(request.signal);
    expect(response.headers.get("content-type")).toBe("text/event-stream");
    const first = new TextEncoder().encode("data: started\n\n");
    stream!.enqueue(first);
    const reader = response.body!.getReader();
    expect(await reader.read()).toEqual({ done: false, value: first });
    stream!.close();
  });

  it("lets an ordinary business mutation finish if the browser disconnects", async () => {
    const fetchMock = vi.fn<(_target: URL, _init: RequestInit) => Promise<Response>>()
      .mockResolvedValue(new Response(null, { status: 204 }));
    vi.stubGlobal("fetch", fetchMock);
    const response = await POST(new NextRequest("http://localhost/api/business/approve", {
      method: "POST", headers: { Accept: "text/event-stream" },
    }), params(["business", "approve"]));
    expect(response.status).toBe(204);
    expect(fetchMock.mock.calls[0][1].signal).toBeUndefined();
  });

  it("proxies 204 with null body, forwarded set-cookie and no-store", async () => {
    const cookies = ["athera.session=fixture; HttpOnly; Path=/", "athera.csrf=fixture; HttpOnly; Path=/"];
    const headers = new Headers();
    cookies.forEach(c => headers.append("set-cookie", c));
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(new Response(null, {status: 204, headers})));
    const res = await POST(new NextRequest("http://localhost/api/auth/password/change", {method: "POST"}), params(["auth", "password", "change"]));
    expect(res.status).toBe(204);
    expect(res.body).toBeNull();
    expect(res.headers.getSetCookie()).toEqual(cookies);
    expect(res.headers.get("cache-control")).toContain("no-store");
  });
});
