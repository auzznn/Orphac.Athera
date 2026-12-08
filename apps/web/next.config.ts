import type { NextConfig } from "next";

const previewOrigin = process.env.ATHERA_PREVIEW_ORIGIN;

const nextConfig: NextConfig = {
  poweredByHeader: false,
  reactStrictMode: true,
  allowedDevOrigins: previewOrigin ? [new URL(previewOrigin).hostname] : undefined,
  distDir:
    process.env.NEXT_DIST_DIR === ".next/devconsole-e2e"
      ? ".next/devconsole-e2e"
      : process.env.NEXT_DIST_DIR === ".next/operator-dev"
        ? ".next/operator-dev"
        : ".next",
};

export default nextConfig;
