/** @type {import('next').NextConfig} */
const nextConfig = {
  reactStrictMode: true,
  async rewrites() {
    const apiBaseUrl = process.env.API_BASE_URL ?? "http://localhost:5080/api";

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
