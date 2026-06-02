import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  // Static export so Azure Static Web Apps can serve the built bundle from `out/`.
  output: "export",
  // SWA hosts the SPA; the .NET API lives on App Service. Disable image
  // optimization (it requires a Node runtime which static export does not have).
  images: { unoptimized: true },
  // Cleaner URLs on SWA.
  trailingSlash: true,
};

export default nextConfig;
