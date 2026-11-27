import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  poweredByHeader: false,
  reactStrictMode: true,
  distDir: process.env.NEXT_DIST_DIR === ".next/devconsole-e2e" ? ".next/devconsole-e2e" : ".next",
};

export default nextConfig;
