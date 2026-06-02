import type { NextConfig } from "next";

// Static export is gated on NEXT_EXPORT=1 so it only runs for the SWA
// production build. In `npm run dev` the route segment `/runs/[id]/` needs
// to accept dynamic IDs returned by the live API — that's impossible with
// `output: "export"` because it forces every served route to come from
// `generateStaticParams()` at build time.
const useStaticExport = process.env.NEXT_EXPORT === "1";

const nextConfig: NextConfig = {
  ...(useStaticExport ? { output: "export" } : {}),
  // SWA hosts the SPA; the .NET API lives on App Service. Disable image
  // optimization (it requires a Node runtime which static export does not have).
  images: { unoptimized: true },
  // Cleaner URLs on SWA.
  trailingSlash: true,
};

export default nextConfig;
