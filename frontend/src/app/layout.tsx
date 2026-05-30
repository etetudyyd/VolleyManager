import type { Metadata } from "next";
import { AppShell } from "@/widgets/app-shell/app-shell";
import { cn } from "@/lib/utils";
import { Providers } from "./providers";
import "./globals.css";

export const metadata: Metadata = {
  title: {
    default: "WVL - World Volleyball League",
    template: "%s | WVL",
  },
  description: "Панель перегляду даних волейбольних турнірів.",
  icons: {
    icon: "/wvl-icon.png",
    apple: "/wvl-icon.png",
  },
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html className={cn("font-sans")} lang="uk" suppressHydrationWarning>
      <body suppressHydrationWarning>
        <Providers>
          <AppShell>{children}</AppShell>
        </Providers>
      </body>
    </html>
  );
}
