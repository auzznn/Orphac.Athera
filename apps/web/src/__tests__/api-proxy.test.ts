// @vitest-environment node
import { afterEach, describe, expect, it, vi } from "vitest";
import { NextRequest } from "next/server";
import { GET, POST } from "@/app/api/[...path]/route";

function params(path: string[]) {
  return { params: Promise.resolve({ path }) };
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

describe("API proxy path validation", () => {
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
