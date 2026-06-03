"use client";

import Link from "next/link";
import { Menu, UserRound } from "lucide-react";
import { TeamNotificationsMenu } from "@/features/tournament-teams/team-notifications-menu";
import { AppSidebar } from "@/shared/components/sidebar/app-sidebar";
import { Button } from "@/shared/components/ui/button";
import {
  SidebarInset,
  SidebarProvider,
  SidebarTrigger,
} from "@/shared/components/ui/sidebar";

export function AppShell({ children }: { children: React.ReactNode }) {
  return (
    <SidebarProvider>
      <AppSidebar />
      <SidebarInset>
        <header className="sticky top-0 z-20 border-b border-border bg-surface/95 backdrop-blur">
          <div className="flex h-14 items-center gap-3 px-3 sm:px-4">
            <SidebarTrigger className="size-9 md:size-8">
              <Menu aria-hidden />
            </SidebarTrigger>
            <Link className="focus-ring min-w-0 rounded-md" href="/">
              <span className="block truncate text-sm font-semibold sm:text-base">
                World Volleyball League
              </span>
              <span className="block truncate text-xs text-muted-foreground">
                Панель турнірів
              </span>
            </Link>
            <div className="ml-auto flex items-center gap-2">
              <TeamNotificationsMenu />
              <Button asChild className="hidden sm:inline-flex" size="sm" variant="outline">
                <Link href="/profile"><UserRound /></Link>
              </Button>
            </div>
          </div>
        </header>
        <main className="mx-auto w-full max-w-7xl px-0 py-4 md:px-4 md:py-6">
          {children}
        </main>
      </SidebarInset>
    </SidebarProvider>
  );
}
