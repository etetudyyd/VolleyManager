import type { Metadata } from "next";
import type { ReactNode } from "react";
import { Activity, CalendarClock, CheckCircle2, Clock3, Trophy, UsersRound } from "lucide-react";

import { Badge } from "@/shared/components/ui/badge";
import { ButtonLink } from "@/shared/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/shared/components/ui/card";
import { EmptyState } from "@/shared/components/ui/empty-state";
import { ErrorPanel } from "@/shared/components/ui/error-panel";
import { StatusBadge } from "@/shared/components/ui/status-badge";
import { getMatches, getTournamentTeams, getTournaments } from "@/shared/api/client";
import type { Match, TournamentListItem } from "@/shared/api/types";
import { formatDate, formatDateTime, shortId } from "@/shared/lib/format";

export const metadata: Metadata = {
  title: "Головна",
  description: "Операційна панель VolleyManager для турнірів, команд і матчів.",
};

export default async function DashboardPage() {
  try {
    const [tournaments, teams, matches] = await Promise.all([
      getTournaments({ pageSize: "50", sortBy: "startsAt", sortDirection: "asc" }),
      getTournamentTeams({ pageSize: "50" }),
      getMatches({ pageSize: "50", sortBy: "scheduledAt", sortDirection: "asc" }),
    ]);

    const now = Date.now();
    const activeTournaments = tournaments.items.filter((tournament) => tournament.status === "InProgress");
    const plannedTournaments = tournaments.items
      .filter((tournament) => new Date(tournament.startsAt).getTime() >= now && tournament.status !== "Archived")
      .slice(0, 6);
    const upcomingMatches = matches.items
      .filter((match) => match.scheduledAt && new Date(match.scheduledAt).getTime() >= now)
      .slice(0, 5);

    return (
      <div className="space-y-5 md:space-y-6">
        <section className="grid gap-4 px-4 lg:grid-cols-[minmax(0,1fr)_360px] md:px-0">
          <div className="rounded-lg border border-border bg-card p-5 md:p-6">
            <Badge className="w-fit" variant="outline">Операційна панель</Badge>
            <div className="mt-4 max-w-3xl space-y-3">
              <h1 className="text-2xl font-semibold tracking-normal md:text-4xl">
                Керуйте турнірами, командами та матчами з одного робочого екрану
              </h1>
              <p className="text-base leading-7 text-muted-foreground">
                Швидкий огляд найближчих турнірів, активних подій і календаря матчів. Дані оновлюються з API, тож сторінка одразу показує реальний стан системи.
              </p>
            </div>
            <div className="mt-5 flex flex-col gap-2 sm:flex-row">
              <ButtonLink href="/tournaments" variant="outline">
                <Trophy aria-hidden size={16} />
                Турніри
              </ButtonLink>
              <ButtonLink href="/matches" variant="outline">
                <CalendarClock aria-hidden size={16} />
                Матчі
              </ButtonLink>
              <ButtonLink href="/teams" variant="outline">
                <UsersRound aria-hidden size={16} />
                Команди
              </ButtonLink>
            </div>
          </div>

          <Card>
            <CardHeader>
              <CardTitle>Стан системи</CardTitle>
              <CardDescription>Поточні агрегати з локального API.</CardDescription>
            </CardHeader>
            <CardContent className="grid grid-cols-2 gap-3">
              <Metric icon={<Trophy size={18} />} label="Турніри" value={String(tournaments.totalCount)} />
              <Metric icon={<UsersRound size={18} />} label="Команди" value={String(teams.totalCount)} />
              <Metric icon={<Activity size={18} />} label="Активні" value={String(activeTournaments.length)} />
              <Metric icon={<Clock3 size={18} />} label="Матчі" value={String(matches.totalCount)} />
            </CardContent>
          </Card>
        </section>

        <section className="grid gap-4 px-4 lg:grid-cols-[minmax(0,1fr)_380px] md:px-0">
          <Card>
            <CardHeader className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
              <div>
                <CardTitle>Найближчі турніри</CardTitle>
                <CardDescription>Події, які стартують найближчим часом.</CardDescription>
              </div>
              <ButtonLink href="/tournaments" size="sm" variant="outline">Відкрити список</ButtonLink>
            </CardHeader>
            <CardContent>
              <div className="grid gap-3 md:grid-cols-2">
                {plannedTournaments.length > 0 ? (
                  plannedTournaments.map((tournament) => <TournamentCard key={tournament.id} tournament={tournament} />)
                ) : (
                  <EmptyState title="Немає запланованих турнірів" description="Створіть турнір у розділі «Турніри»." />
                )}
              </div>
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Активні турніри</CardTitle>
              <CardDescription>Події, які потребують уваги організатора.</CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
              {activeTournaments.length > 0 ? (
                activeTournaments.map((tournament) => (
                  <div className="rounded-lg border border-border p-3" key={tournament.id}>
                    <div className="flex items-start justify-between gap-3">
                      <div>
                        <p className="font-medium">{tournament.title}</p>
                        <p className="mt-1 text-sm text-muted-foreground">{formatDate(tournament.startsAt)} - {formatDate(tournament.endsAt)}</p>
                      </div>
                      <StatusBadge status={tournament.status} />
                    </div>
                    <ButtonLink className="mt-3 w-full" href={`/tournaments/${tournament.slug}`} size="sm" variant="secondary">
                      Переглянути
                    </ButtonLink>
                  </div>
                ))
              ) : (
                <EmptyState title="Активних турнірів немає" description="Коли турнір перейде в процес, він з'явиться тут." />
              )}
            </CardContent>
          </Card>
        </section>

        <section className="grid gap-4 px-4 lg:grid-cols-3 md:px-0">
          <Card className="lg:col-span-2">
            <CardHeader>
              <CardTitle>Найближчі матчі</CardTitle>
              <CardDescription>Короткий розклад для швидкої перевірки.</CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
              {upcomingMatches.length > 0 ? (
                upcomingMatches.map((match) => <MatchRow key={match.id} match={match} />)
              ) : (
                <EmptyState title="Матчів у календарі немає" description="Створіть матч у розділі «Матчі»." />
              )}
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Швидкі дії</CardTitle>
              <CardDescription>Найчастіші переходи для оператора.</CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
              {[
                { href: "/tournaments", label: "Створити або знайти турнір" },
                { href: "/teams", label: "Перевірити заявки команд" },
                { href: "/players", label: "Оновити реєстр гравців" },
                { href: "/matches", label: "Внести рахунок матчу" },
              ].map((action) => (
                <ButtonLink className="w-full justify-start" href={action.href} key={action.href} variant="outline">
                  <CheckCircle2 aria-hidden size={16} />
                  {action.label}
                </ButtonLink>
              ))}
            </CardContent>
          </Card>
        </section>
      </div>
    );
  } catch (error) {
    return (
      <div className="px-4 md:px-0">
        <ErrorPanel message={error instanceof Error ? error.message : "Не вдалося завантажити головну сторінку"} />
      </div>
    );
  }
}

function Metric({ icon, label, value }: { icon: ReactNode; label: string; value: string }) {
  return (
    <div className="rounded-lg border border-border p-3">
      <div className="flex items-center gap-2 text-muted-foreground">
        {icon}
        <span className="text-xs uppercase">{label}</span>
      </div>
      <p className="mt-2 text-2xl font-semibold">{value}</p>
    </div>
  );
}

function TournamentCard({ tournament }: { tournament: TournamentListItem }) {
  return (
    <article className="rounded-lg border border-border p-3">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div>
          <h2 className="font-semibold">{tournament.title}</h2>
          <p className="mt-1 font-mono text-xs text-muted-foreground">{tournament.slug}</p>
        </div>
        <StatusBadge status={tournament.status} />
      </div>
      <div className="mt-4 grid grid-cols-2 gap-2 text-sm">
        <InfoLine label="Старт" value={formatDate(tournament.startsAt)} />
        <InfoLine label="Команд" value={String(tournament.maxTeams)} />
      </div>
      <ButtonLink className="mt-4 w-full" href={`/tournaments/${tournament.slug}`} size="sm" variant="outline">
        Деталі турніру
      </ButtonLink>
    </article>
  );
}

function MatchRow({ match }: { match: Match }) {
  return (
    <div className="flex flex-col gap-3 rounded-lg border border-border p-3 sm:flex-row sm:items-center sm:justify-between">
      <div>
        <p className="font-medium">{formatDateTime(match.scheduledAt)}</p>
        <p className="mt-1 font-mono text-xs text-muted-foreground">
          {getMatchSideLabel(match.homeTournamentTeamId, match.homePlaceholder)} - {getMatchSideLabel(match.awayTournamentTeamId, match.awayPlaceholder)}
        </p>
      </div>
      <div className="flex items-center justify-between gap-3 sm:justify-end">
        <span className="text-sm text-muted-foreground">{match.court ?? "Майданчик не вказано"}</span>
        <StatusBadge status={match.status} />
      </div>
    </div>
  );
}

function getMatchSideLabel(teamId: string | null, placeholder: string | null) {
  return teamId ? shortId(teamId) : placeholder ?? "TBD";
}

function InfoLine({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-md bg-muted p-2">
      <p className="text-xs text-muted-foreground">{label}</p>
      <p className="mt-1 font-medium">{value}</p>
    </div>
  );
}
