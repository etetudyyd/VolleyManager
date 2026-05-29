import type { Metadata } from "next";
import { AppShell } from "@/widgets/app-shell/app-shell";
import "./globals.css";

export const metadata: Metadata = {
  title: {
    default: "WVL - World Volleyball League",
    template: "%s | WVL",
  },
  description: "Панель перегляду даних волейбольних турнірів.",
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="uk">
      <body>
        <AppShell>{children}</AppShell>
      </body>
    </html>
  );
}
