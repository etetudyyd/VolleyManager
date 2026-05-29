import Link from "next/link";
import { CalendarDays, Dumbbell, LayoutDashboard, ListChecks, Trophy, UsersRound } from "lucide-react";

const NAVIGATION = [
  { href: "/", label: "Головна", icon: LayoutDashboard },
  { href: "/tournaments", label: "Турніри", icon: Trophy },
  { href: "/teams", label: "Команди", icon: UsersRound },
  { href: "/matches", label: "Матчі", icon: CalendarDays },
  { href: "/players", label: "Гравці", icon: Dumbbell },
];

export function AppShell({ children }: { children: React.ReactNode }) {
  return (
    <div className="min-h-screen">
      <header className="sticky top-0 z-20 border-b border-border bg-surface/95 backdrop-blur">
        <div className="mx-auto flex max-w-7xl flex-col gap-3 px-4 py-3 md:flex-row md:items-center md:justify-between">
          <Link className="focus-ring flex items-center gap-2 rounded-md" href="/">
            <span className="grid size-9 place-items-center rounded-md bg-primary text-primary-foreground">
              <ListChecks aria-hidden size={20} />
            </span>
            <span>
              <span className="block text-base font-semibold">World Volleyball League</span>
              <span className="block text-xs text-muted-foreground">Панель турнірів</span>
            </span>
          </Link>
          <nav className="flex gap-1 overflow-x-auto" aria-label="Головна навігація">
            {NAVIGATION.map((item) => {
              const Icon = item.icon;
              return (
                <Link
                  className="focus-ring inline-flex h-10 items-center gap-2 rounded-md px-3 text-sm font-medium text-muted-foreground hover:bg-muted hover:text-foreground"
                  href={item.href}
                  key={item.href}
                >
                  <Icon aria-hidden size={16} />
                  {item.label}
                </Link>
              );
            })}
          </nav>
        </div>
      </header>
      <main className="mx-auto max-w-7xl px-0 py-5 md:px-4 md:py-6">{children}</main>
    </div>
  );
}
