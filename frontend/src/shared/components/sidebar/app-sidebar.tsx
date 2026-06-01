"use client";

import Link from "next/link";
import {
  CalendarDays,
  Dumbbell,
  LayoutDashboard,
  LogIn,
  UserRound,
  Trophy,
  UsersRound,
  Volleyball,
} from "lucide-react";
import { usePathname } from "next/navigation";

import routes from "@/shared/routes";
import {
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarGroup,
  SidebarGroupContent,
  SidebarHeader,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarSeparator,
  useSidebar,
} from "../ui/sidebar";

const items = [
  { label: "Головна", icon: LayoutDashboard, href: routes.home },
  { label: "Турніри", icon: Trophy, href: routes.tournaments },
  { label: "Команди", icon: UsersRound, href: routes.teams },
  { label: "Матчі", icon: CalendarDays, href: routes.matches },
  { label: "Гравці", icon: Dumbbell, href: routes.players },
  { label: "Вхід", icon: LogIn, href: routes.login },
];

export function AppSidebar() {
  const pathname = usePathname();
  const { setOpenMobile } = useSidebar();

  return (
    <Sidebar collapsible="icon">
      <SidebarHeader className="p-3 group-data-[collapsible=icon]:hidden">
        <Link
          className="flex min-h-12 items-center gap-3 rounded-md px-2 text-sidebar-foreground hover:bg-sidebar-accent hover:text-sidebar-accent-foreground"
          href="/"
          onClick={() => setOpenMobile(false)}
        >
          <span className="grid size-9 shrink-0 place-items-center rounded-md bg-sidebar-primary text-sidebar-primary-foreground">
            <Volleyball aria-hidden className="size-5" />
          </span>
          <span className="min-w-0 group-data-[collapsible=icon]:hidden">
            <span className="block truncate text-sm font-semibold">WVL</span>
            <span className="block truncate text-xs text-sidebar-foreground/70">
              Керування турнірами
            </span>
          </span>
        </Link>
      </SidebarHeader>

      <SidebarContent>
        <SidebarGroup>
          <SidebarGroupContent>
            <SidebarMenu>
              {items.map((item) => {
                const Icon = item.icon;
                const isActive =
                  item.href === "/"
                    ? pathname === item.href
                    : pathname.startsWith(item.href);

                return (
                  <SidebarMenuItem key={item.href}>
                    <SidebarMenuButton
                      asChild
                      isActive={isActive}
                      size="lg"
                      tooltip={item.label}
                    >
                      <Link
                        className="flex w-full items-center gap-2 group-data-[collapsible=icon]:justify-center group-data-[collapsible=icon]:gap-0"
                        href={item.href}
                        onClick={() => setOpenMobile(false)}
                      >
                        <Icon aria-hidden />
                        <span className="group-data-[collapsible=icon]:hidden">
                          {item.label}
                        </span>
                      </Link>
                    </SidebarMenuButton>
                  </SidebarMenuItem>
                );
              })}
            </SidebarMenu>
          </SidebarGroupContent>
        </SidebarGroup>
      </SidebarContent>

      <SidebarSeparator />
      <SidebarFooter className="p-3 text-xs text-sidebar-foreground/70 group-data-[collapsible=icon]:hidden">
        Оптимізовано для швидкої роботи з телефону.
      </SidebarFooter>
    </Sidebar>
  );
}
