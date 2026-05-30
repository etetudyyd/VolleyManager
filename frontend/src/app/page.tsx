import type { Metadata } from "next";
import { Activity, CalendarClock, CheckCircle2, Clock3, ListChecks, Trophy, UsersRound } from "lucide-react";
import { getMatches, getTournamentTeams, getTournaments } from "@/shared/api/client";
import type { Match, TournamentListItem } from "@/shared/api/types";
import { formatDate, formatDateTime, shortId } from "@/shared/lib/format";
import { Badge } from "@/shared/components/ui/badge";
import { ButtonLink } from "@/shared/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/shared/components/ui/card";
import { ErrorPanel } from "@/shared/components/ui/error-panel";
import { StatusBadge } from "@/shared/components/ui/status-badge";

export const metadata: Metadata = {
  title: "Головна",
  description: "Огляд запланованих і поточних волейбольних турнірів.",
};

export default async function DashboardPage() {
  try {
    const [tournaments, teams, matches] = await Promise.all([
      getTournaments({ pageSize: "50", sortBy: "startsAt", sortDirection: "asc" }),
      getTournamentTeams({ pageSize: "50" }),
      getMatches({ pageSize: "50", sortBy: "scheduledAt", sortDirection: "asc" }),
    ]);

    const now = Date.now();
    const inProgress = tournaments.items.filter((tournament) => tournament.status === "InProgress");
    const planned = tournaments.items
      .filter((tournament) => new Date(tournament.startsAt).getTime() >= now && tournament.status !== "Archived")
      .slice(0, 6);
    const upcomingMatches = matches.items
      .filter((match) => match.scheduledAt && new Date(match.scheduledAt).getTime() >= now)
      .slice(0, 5);

    return (
      <div className="space-y-5 md:space-y-6">
        <section className="grid gap-4 px-4 md:grid-cols-[minmax(0,1fr)_360px] md:px-0">
          <Card className="overflow-hidden">
            <CardHeader className="pb-3">
              <Badge className="w-fit" variant="outline">
                Робочий шаблон
              </Badge>
              <div className="max-w-3xl space-y-3">
                <h1 className="text-2xl font-semibold tracking-normal md:text-4xl">
                  Огляд турнірів, які заплановані або вже тривають
                </h1>
                <CardDescription className="text-base leading-7">
                  Базова панель для організатора: статуси турнірів, найближчі матчі, кількість команд і швидкий перехід до
                  операційних списків.
                </CardDescription>
              </div>
            </CardHeader>
            <CardContent className="flex flex-col gap-2 sm:flex-row">
              <ButtonLink href="/tournaments" variant="outline">
                <Trophy aria-hidden size={16}  />
                Усі турніри
              </ButtonLink>
              <ButtonLink href="/matches" variant="outline">
                <CalendarClock aria-hidden size={16} />
                Календар матчів
              </ButtonLink>
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Стан системи</CardTitle>
              <CardDescription>Дані з локального API для швидкого дебагу.</CardDescription>
            </CardHeader>
            <CardContent className="grid grid-cols-2 gap-3">
              <Metric icon={<Trophy size={18} />} label="Турніри" value={String(tournaments.totalCount)} />
              <Metric icon={<UsersRound size={18} />} label="Команди" value={String(teams.totalCount)} />
              <Metric icon={<Activity size={18} />} label="Тривають" value={String(inProgress.length)} />
              <Metric icon={<Clock3 size={18} />} label="Матчі" value={String(matches.totalCount)} />
            </CardContent>
          </Card>
        </section>

        <section className="grid gap-4 px-4 lg:grid-cols-[minmax(0,1fr)_380px] md:px-0">
          <Card>
            <CardHeader className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
              <div>
                <CardTitle>Заплановані турніри</CardTitle>
                <CardDescription>Найближчі події за датою старту.</CardDescription>
              </div>
              <ButtonLink href="/tournaments?sortBy=startsAt&sortDirection=asc" size="sm" variant="outline">
                Відкрити список
              </ButtonLink>
            </CardHeader>
            <CardContent>
              <div className="grid gap-3 md:grid-cols-2">
                {planned.length > 0 ? (
                  planned.map((tournament) => <TournamentCard key={tournament.id} tournament={tournament} />)
                ) : (
                  <EmptyDashboardBlock text="Запланованих турнірів поки немає." />
                )}
              </div>
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Турніри в процесі</CardTitle>
              <CardDescription>Події, які потребують оперативної уваги.</CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
              {inProgress.length > 0 ? (
                inProgress.map((tournament) => (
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
                <EmptyDashboardBlock text="Зараз немає активних турнірів." />
              )}
            </CardContent>
          </Card>
        </section>

        <section className="grid gap-4 px-4 lg:grid-cols-3 md:px-0">
          <Card className="lg:col-span-2">
            <CardHeader>
              <CardTitle>Найближчі матчі</CardTitle>
              <CardDescription>Розклад, який зручно перевіряти з телефону.</CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
              {upcomingMatches.length > 0 ? (
                upcomingMatches.map((match) => <MatchRow key={match.id} match={match} />)
              ) : (
                <EmptyDashboardBlock text="Найближчих матчів немає." />
              )}
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Що вже підготовлено</CardTitle>
              <CardDescription>Базовий функціонал до появи фінального дизайну.</CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
              {[
                "Сторінки списків з пагінацією та фільтрами",
                "Детальна сторінка турніру за slug",
                "Мобільна структура для швидкого перегляду",
                "API client під Envelope/PaginationResponse",
              ].map((item) => (
                <div className="flex gap-3 rounded-md border border-border p-3 text-sm" key={item}>
                  <CheckCircle2 className="mt-0.5 shrink-0 text-success" size={16} />
                  <span>{item}</span>
                </div>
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

function Metric({ icon, label, value }: { icon: React.ReactNode; label: string; value: string }) {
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
          {shortId(match.homeTournamentTeamId)} - {shortId(match.awayTournamentTeamId)}
        </p>
      </div>
      <div className="flex items-center justify-between gap-3 sm:justify-end">
        <span className="text-sm text-muted-foreground">{match.court ?? "Майданчик не вказано"}</span>
        <StatusBadge status={match.status} />
      </div>
    </div>
  );
}

function InfoLine({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-md bg-muted p-2">
      <p className="text-xs text-muted-foreground">{label}</p>
      <p className="mt-1 font-medium">{value}</p>
    </div>
  );
}

function EmptyDashboardBlock({ text }: { text: string }) {
  return <div className="rounded-lg border border-dashed border-border p-5 text-sm text-muted-foreground">{text}</div>;
}
