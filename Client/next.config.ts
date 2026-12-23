import type { NextConfig } from "next";

// Next forwards same-origin browser requests to the API. A hosted deployment
// needs its own reachable backend, never the visitor's localhost.
const api = process.env.STEWARDSHIP_API_ORIGIN || (process.env.VERCEL ? "" : "http://127.0.0.1:5186");
if (process.env.VERCEL && (!api || !api.startsWith("https://") ||
    !process.env.NEXT_PUBLIC_TENANT_ID || !process.env.NEXT_PUBLIC_CLIENT_ID ||
    !process.env.NEXT_PUBLIC_API_ID)) {
  throw new Error("Configure the hosted API and Microsoft Entra registration before deploying.");
}

const config: NextConfig = {
  devIndicators: false,
  async rewrites() {
    if (!api) return [];
    const origin = new URL(api).origin;
    return ["/api/budget", "/api/requests", "/api/requests/:id/decision"].map(source => ({
      source,
      destination: origin + source,
    }));
  },
};
export default config;
