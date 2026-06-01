/** @type {import('next').NextConfig} */
const nextConfig = {
  output: "standalone",
  reactStrictMode: true,
  async rewrites() {
    const apiBaseUrl = process.env.API_BASE_URL ?? "http://localhost:5000/api";

    return [
      {
        source: "/api/teams/:path*",
        destination: `${apiBaseUrl}/tournament-teams/:path*`,
      },
      {
        source: "/api/:path*",
        destination: `${apiBaseUrl}/:path*`,
      },
    ];
  },
};

export default nextConfig;
